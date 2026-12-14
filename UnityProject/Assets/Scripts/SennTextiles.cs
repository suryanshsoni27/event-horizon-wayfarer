using System;
using UnityEngine;

// Rounded fabric folds share vertices and normals. A repeating dye print follows the
// woven band around the head and neck; the remaining atlas strip labels the recorder.
internal sealed partial class SennWorkwear
{
    void Surface(
        string name,
        Transform parent,
        Transform mount,
        int columns,
        int rows,
        Func<float, float, Vector3> shape,
        Rect uvRect,
        Material material,
        bool reverse = false
    )
    {
        int stride = columns + 1;
        var p = new Vector3[stride * (rows + 1)];
        var uv = new Vector2[p.Length];
        var indices = new int[rows * columns * 6];
        int k = 0;
        for (int row = 0; row <= rows; row++)
        for (int column = 0; column <= columns; column++)
        {
            float u = column / (float)columns,
                v = row / (float)rows;
            int i = row * stride + column;
            p[i] = shape(u, v);
            uv[i] = new Vector2(uvRect.x + u * uvRect.width, uvRect.y + v * uvRect.height);
            if (row == 0 || column == 0)
                continue;
            int a = i - stride - 1,
                b = i - stride,
                c = i,
                d = i - 1;
            indices[k++] = a;
            indices[k++] = reverse ? c : b;
            indices[k++] = reverse ? b : c;
            indices[k++] = a;
            indices[k++] = reverse ? d : c;
            indices[k++] = reverse ? c : d;
        }
        var mesh = new Mesh
        {
            name = name,
            vertices = p,
            uv = uv,
            triangles = indices,
        };
        mesh.RecalculateNormals();
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        pieces.Add(mesh);
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = material;
        if (mount)
            go.transform.SetParent(mount, true);
    }

    void Textiles(Animator animator)
    {
        var head = animator.GetBoneTransform(HumanBodyBones.Head);
        var neck = animator.GetBoneTransform(HumanBodyBones.Neck);
        var headPrint = new Rect(.004f, .328f, .992f, .663f);
        Surface(
            "Senn / block-printed folded headband",
            model,
            head,
            72,
            10,
            (u, v) =>
            {
                float a = u * 2 * Mathf.PI,
                    s = Mathf.Sin(a),
                    c = Mathf.Cos(a);
                float folded =
                    .002f * Mathf.Sin(v * 16 + .5f * Mathf.Sin(a * 2))
                    + .0015f * Mathf.Sin(a * 7 + .8f * v);
                float edge = .010f * (-c) + .008f * s;
                float y = 1.678f + edge + v * (.038f + .006f * Mathf.Cos(a * 2 + .8f));
                float cap = Mathf.Sin(v * Mathf.PI);
                return new Vector3(
                    s * (.091f + folded + .003f * cap),
                    y,
                    .014f + c * (.111f + folded + .004f * cap)
                );
            },
            headPrint,
            detailTextile
        );
        Surface(
            "Senn / soft rolled collar",
            model,
            neck,
            58,
            9,
            (u, v) =>
            {
                float a = u * 2 * Mathf.PI,
                    s = Mathf.Sin(a),
                    c = Mathf.Cos(a);
                float drape = Mathf.Max(0, -c) * (.035f + .006f * s);
                float y = Mathf.Lerp(1.439f - drape, 1.535f - .30f * drape, v);
                float edge = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.75f, 1, v));
                float folds = .005f * Mathf.Sin(v * 15 + 1.3f * Mathf.Sin(a * 3));
                return new Vector3(
                    s * (Mathf.Lerp(.119f, .065f, v) + folds - .018f * edge),
                    y,
                    .009f + c * (Mathf.Lerp(.148f, .079f, v) + folds - .018f * edge)
                );
            },
            headPrint,
            detailTextile
        );
        for (int side = -1; side <= 1; side += 2)
        {
            int sign = side;
            var arm = animator.GetBoneTransform(
                side < 0 ? HumanBodyBones.RightLowerArm : HumanBodyBones.LeftLowerArm
            );
            // Unity's import can mirror the side prefix; select the actual bind-side elbow.
            var other = animator.GetBoneTransform(
                side < 0 ? HumanBodyBones.LeftLowerArm : HumanBodyBones.RightLowerArm
            );
            if (model.InverseTransformPoint(arm.position).x * sign < 0)
                arm = other;
            Surface(
                "Senn / double roll sleeve",
                model,
                arm,
                32,
                8,
                (u, v) =>
                {
                    float a = u * 2 * Mathf.PI;
                    float wrinkle = .004f * Mathf.Sin(v * 12 + .85f * Mathf.Sin(3 * a));
                    return new Vector3(
                        sign * (.394f + .107f * v + .003f * Mathf.Sin(a)),
                        1.415f + Mathf.Cos(a) * (.072f + wrinkle - .008f * v),
                        .056f + Mathf.Sin(a) * (.070f + wrinkle - .008f * v)
                    );
                },
                new Rect(.932f, .036f, .058f, .865f),
                canvas,
                side < 0
            );
            Surface(
                "Senn / returned cuff lining",
                model,
                arm,
                32,
                5,
                (u, v) =>
                {
                    float a = u * 2 * Mathf.PI;
                    float rim = .004f * Mathf.Sin(12 + .85f * Mathf.Sin(3 * a));
                    return new Vector3(
                        sign * (.501f + .003f * Mathf.Sin(a) - .014f * v),
                        1.415f + Mathf.Cos(a) * Mathf.Lerp(.064f + rim, .033f, v),
                        .056f + Mathf.Sin(a) * Mathf.Lerp(.062f + rim, .033f, v)
                    );
                },
                new Rect(.929f, .089f, .060f, .614f),
                canvas,
                side < 0
            );
        }
    }

    void DeckPlate(Transform instrument)
    {
        Surface(
            "Pier seven / printed dial face",
            instrument,
            null,
            1,
            1,
            (u, v) =>
                new Vector3(Mathf.Lerp(.073f, -.073f, u), .0315f, Mathf.Lerp(.043f, -.043f, v)),
            new Rect(.006f, .012f, .982f, .289f),
            detailTextile,
            true
        );
    }

    static void RecorderHousing(RoverMesh m)
    {
        const int segments = 24;
        Vector3 Case(int i, float y, float trim)
        {
            float a = i * 2 * Mathf.PI / segments;
            float s = Mathf.Sin(a),
                c = Mathf.Cos(a);
            return new Vector3(
                Mathf.Sign(s) * Mathf.Pow(Mathf.Abs(s), .28f) * (.085f - trim),
                y,
                Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), .28f) * (.054f - trim)
            );
        }
        for (int i = 0; i < segments; i++)
        {
            float a = (i + .5f) * 2 * Mathf.PI / segments;
            Vector3 n = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
            void Ring(float y0, float r0, float y1, float r1, RoverMesh.Finish coat) =>
                m.Face(
                    Case(i, y0, r0),
                    Case(i + 1, y0, r0),
                    Case(i + 1, y1, r1),
                    Case(i, y1, r1),
                    n,
                    coat
                );
            Ring(-.023f, .006f, -.017f, 0, Coal);
            Ring(-.017f, 0, -.006f, 0, Coal);
            Ring(-.006f, 0, -.002f, -.001f, Alloy);
            Ring(-.002f, -.001f, .020f, 0, Enamel);
            Ring(.020f, 0, .029f, .006f, Enamel);
            var d = Case(i, .029f, .006f);
            var e = Case(i + 1, .029f, .006f);
            m.Face(
                d,
                e,
                Vector3.Lerp(e, Vector3.up * .029f, .999f),
                Vector3.Lerp(d, Vector3.up * .029f, .999f),
                Vector3.up,
                Enamel
            );
        }
    }
}
