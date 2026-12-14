using System.Collections.Generic;
using UnityEngine;

// Tailored fastenings share a skinned garment's renderer, bone palette and draw call.
// Project the pattern onto the sewn surface in bind space. The interpolated weights
// keep the raised cord and zipped pockets in contact when the spine or shoulders bend.
internal static class HarbourBindings
{
    const int Tape = 1,
        Brass = 2,
        Zipper = 3,
        Inlay = 4;

    struct Panel
    {
        public Vector3 p,
            ab,
            ac;
        public float inv;
        public int a,
            b,
            c;
    }

    public static void Sew(
        int id,
        Matrix4x4 toModel,
        List<int> triangles,
        List<Vector3> points,
        List<Vector2> uv,
        List<Vector4> pattern,
        List<BoneWeight> bone
    )
    {
        if (id != 78 && id != 67)
            return;
        var local = toModel.inverse;
        var panels = new List<Panel>();
        for (int j = 0; j < triangles.Count; j += 3)
        {
            int a = triangles[j],
                b = triangles[j + 1],
                c = triangles[j + 2];
            Vector3 p = toModel.MultiplyPoint3x4(points[a]);
            if (Mathf.Abs(p.x) > .245f || p.y < .85f || p.y > 1.55f || p.z > .015f)
                continue;
            Vector3 u = toModel.MultiplyPoint3x4(points[b]) - p,
                v = toModel.MultiplyPoint3x4(points[c]) - p;
            float det = u.x * v.y - v.x * u.y;
            if (Mathf.Abs(det) < 1e-9f)
                continue;
            panels.Add(
                new Panel
                {
                    p = p,
                    ab = u,
                    ac = v,
                    inv = 1 / det,
                    a = a,
                    b = b,
                    c = c,
                }
            );
        }

        var joints = new int[12];
        var strengths = new float[12];
        int count = 0;
        void Weight(int joint, float strength)
        {
            if (strength <= 0)
                return;
            int at = 0;
            while (at < count && joints[at] != joint)
                at++;
            if (at == count)
            {
                strengths[at] = 0;
                joints[at] = joint;
                count++;
            }
            strengths[at] += strength;
            while (at > 0 && strengths[at] > strengths[at - 1])
            {
                (strengths[at], strengths[at - 1]) = (strengths[at - 1], strengths[at]);
                (joints[at], joints[at - 1]) = (joints[at - 1], joints[at]);
                at--;
            }
        }
        void Blend(BoneWeight w, float k)
        {
            Weight(w.boneIndex0, w.weight0 * k);
            Weight(w.boneIndex1, w.weight1 * k);
            Weight(w.boneIndex2, w.weight2 * k);
            Weight(w.boneIndex3, w.weight3 * k);
        }

        int Vertex(Vector2 at, float depth, float side, float distance, int kind)
        {
            float z = 1,
                alpha = 0,
                beta = 0;
            Panel found = default;
            for (int j = 0; j < panels.Count; j++)
            {
                var p = panels[j];
                float x = at.x - p.p.x,
                    y = at.y - p.p.y;
                float a = (x * p.ac.y - y * p.ac.x) * p.inv;
                if (a < -.0001f || a > 1.0001f)
                    continue;
                float b = (p.ab.x * y - p.ab.y * x) * p.inv;
                if (b < -.0001f || a + b > 1.0001f)
                    continue;
                float d = p.p.z + a * p.ab.z + b * p.ac.z;
                if (d < z)
                {
                    z = d;
                    alpha = a;
                    beta = b;
                    found = p;
                }
            }
            if (z > 0)
                return -1;
            count = 0;
            Blend(bone[found.a], 1 - alpha - beta);
            Blend(bone[found.b], alpha);
            Blend(bone[found.c], beta);
            if (count == 0)
                return -1;
            for (int j = count; j < 4; j++)
            {
                joints[j] = 0;
                strengths[j] = 0;
            }
            float inv = 1 / (strengths[0] + strengths[1] + strengths[2] + strengths[3]);
            bone.Add(
                new BoneWeight
                {
                    boneIndex0 = joints[0],
                    boneIndex1 = joints[1],
                    boneIndex2 = joints[2],
                    boneIndex3 = joints[3],
                    weight0 = strengths[0] * inv,
                    weight1 = strengths[1] * inv,
                    weight2 = strengths[2] * inv,
                    weight3 = strengths[3] * inv,
                }
            );
            points.Add(local.MultiplyPoint3x4(new Vector3(at.x, at.y, z - depth)));
            uv.Add(new Vector2(side, distance));
            pattern.Add(new Vector4(side, distance, 0, -kind));
            return points.Count - 1;
        }
        void Tri(int a, int b, int c)
        {
            if (a < 0 || b < 0 || c < 0)
                return;
            triangles.Add(a);
            triangles.Add(b);
            triangles.Add(c);
        }
        var prev = new int[5];
        var next = new int[5];
        void Binding(
            int kind,
            float width,
            float rise,
            float x,
            float y,
            float endX,
            float endY,
            float bow = 0
        )
        {
            Vector2 a = new Vector2(x, y),
                delta = new Vector2(endX, endY) - a;
            a.y += id == 78 ? .087f : .062f;
            Vector2 normal = new Vector2(-delta.y, delta.x).normalized;
            float len = delta.magnitude;
            int steps = Mathf.Max(3, Mathf.CeilToInt(len / .0125f));
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                Vector2 p = a + t * delta + normal * (t * (1 - t) * 4 * bow);
                for (int j = 0; j < 5; j++)
                {
                    float s = (j - 2) * .5f;
                    next[j] = Vertex(
                        p + normal * (s * width * .5f),
                        rise - Mathf.Min(.0035f, rise) * s * s,
                        s,
                        t * len,
                        kind
                    );
                    if (i == 0 || j == 0)
                        continue;
                    Tri(prev[j - 1], prev[j], next[j]);
                    Tri(prev[j - 1], next[j], next[j - 1]);
                }
                (next, prev) = (prev, next);
            }
        }
        if (id == 78)
        {
            // Exchange coverall. Braided yoke, waterproof gusset, insulated zipper
            // tape, and the exposed return of a brass pocket fastener.
            for (int side = -1; side <= 1; side += 2)
            {
                Binding(
                    Tape,
                    .022f,
                    .006f,
                    .037f * side,
                    1.394f,
                    .150f * side,
                    1.446f,
                    -.014f * side
                );
                Binding(
                    Inlay,
                    .004f,
                    .008f,
                    .040f * side,
                    1.393f,
                    .149f * side,
                    1.443f,
                    -.014f * side
                );
                Binding(
                    Tape,
                    .012f,
                    .004f,
                    .149f * side,
                    1.401f,
                    .126f * side,
                    1.018f,
                    .008f * side
                );
            }
            Binding(Tape, .030f, .006f, 0, 1.01f, 0, 1.394f);
            Binding(Zipper, .009f, .008f, 0, 1.011f, 0, 1.394f);
            Binding(Brass, .012f, .012f, .004f, 1.345f, 0, 1.385f);
            Binding(Tape, .033f, .005f, .034f, 1.294f, .127f, 1.303f);
            Binding(Zipper, .006f, .008f, .038f, 1.292f, .124f, 1.301f);
            Binding(Brass, .010f, .012f, .101f, 1.281f, .114f, 1.30f);
        }
        else
        {
            // Roll the canvas back into the collar and gloves. A single sampled
            // palette per tube leaves no gap at the cut edges of the shared rig.
            void RolledEdge(Vector3 origin, Vector3 axis, bool neck)
            {
                float best = float.MaxValue;
                int anchor = 0;
                for (int i = 0; i < points.Count; i++)
                {
                    float d = (origin - toModel.MultiplyPoint3x4(points[i])).sqrMagnitude;
                    if (d < best)
                    {
                        best = d;
                        anchor = i;
                    }
                }
                var rotate = Quaternion.FromToRotation(Vector3.up, axis);
                const int slices = 36;
                Vector3 Edge(int j, float y, float r)
                {
                    float a = j * 2 * Mathf.PI / slices;
                    float front = Mathf.Max(0, -Mathf.Cos(a));
                    float k = neck ? 1 : 0;
                    float loose = .0014f * Mathf.Sin(8 * a + 17 * y);
                    return local.MultiplyPoint3x4(
                        origin
                            + rotate
                                * new Vector3(
                                    (r + loose) * Mathf.Sin(a),
                                    y - k * front * front * (.014f - .42f * y),
                                    (r + loose) * Mathf.Cos(a) * (1 + .036f * k)
                                )
                    );
                }
                void Fold(float low, float lowWidth, float high, float highWidth, int kind)
                {
                    for (int j = 0; j <= slices; j++)
                    {
                        int at = points.Count;
                        for (int h = 0; h < 2; h++)
                        {
                            points.Add(h == 0 ? Edge(j, low, lowWidth) : Edge(j, high, highWidth));
                            uv.Add(new Vector2((float)j / slices, h));
                            pattern.Add(new Vector4((h - .5f) * .78f, j * .0125f, 0, -kind));
                            bone.Add(bone[anchor]);
                        }
                        if (j > 0)
                        {
                            Tri(at - 2, at, at + 1);
                            Tri(at - 2, at + 1, at - 1);
                        }
                    }
                }
                if (neck)
                {
                    Fold(-.069f, .120f, -.041f, .100f, Tape);
                    Fold(-.041f, .100f, -.035f, .097f, Inlay);
                    Fold(-.035f, .097f, -.010f, .076f, Tape);
                    Fold(-.010f, .076f, -.006f, .074f, Brass);
                    Fold(-.006f, .074f, .003f, .067f, Tape);
                    Fold(.003f, .067f, .002f, .050f, Tape);
                    Fold(.002f, .050f, -.018f, .044f, Tape);
                }
                else
                {
                    Fold(-.044f, .032f, -.031f, .046f, Tape);
                    Fold(-.031f, .046f, -.013f, .045f, Tape);
                    Fold(-.013f, .045f, -.007f, .045f, Inlay);
                    Fold(-.007f, .045f, .025f, .041f, Tape);
                    Fold(.025f, .041f, .028f, .039f, Brass);
                    Fold(.028f, .039f, .032f, .025f, Tape);
                }
            }
            RolledEdge(new Vector3(0, 1.493f, .035f), Vector3.up, true);
            for (int sign = -1; sign <= 1; sign += 2)
                RolledEdge(new Vector3(sign * .591f, 1.417f, .055f), sign * Vector3.right, false);

            // Daya's harness sits above the storm coat and branches into individual
            // hardware loops, including a nickel-edged strap return.
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * .123f;
                Binding(Tape, .042f, .007f, x, 1.117f, x, 1.454f, -.003f * side);
                Binding(Brass, .007f, .012f, x - .025f, 1.264f, x + .025f, 1.264f);
                Binding(Brass, .007f, .012f, x - .025f, 1.225f, x + .025f, 1.225f);
                for (int s = -1; s <= 1; s += 2)
                    Binding(Brass, .007f, .012f, x + .023f * s, 1.225f, x + .023f * s, 1.265f);
                Binding(Inlay, .008f, .010f, x, 1.324f, x, 1.422f);
            }
            Binding(Tape, .019f, .004f, 0, 1.029f, 0, 1.400f);
            Binding(Zipper, .0075f, .006f, 0, 1.029f, 0, 1.400f);
            Binding(Brass, .013f, .010f, -.013f, 1.354f, 0, 1.394f);
        }
    }
}
