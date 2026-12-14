using System;
using System.Collections.Generic;
using UnityEngine;

// An actor keeps the original rig and UV layout. Only the exposed upper-body surface
// gets a curved refinement pass, with normals, joints and both UV sets carried across
// each shared edge. No subdivision or vertex allocations occur during animation.
internal static class HarbourPortrait
{
    public static bool Featured(int identity) =>
        identity == FirstLightCivic.FirstId || identity == 67 || identity == 78;

    public static void SetSkin(Material material, Vector3 eye, bool female, int id)
    {
        float height = female ? 1.77505f : 1.81959f;
        material.SetVector(
            "_EyePlane",
            new Vector4(eye.x, eye.y + (female ? .008407f : .009510f), eye.z, height)
        );
        float age =
            id == 67 ? .92f
            : id == 78 ? .70f
            : id == 12 ? .37f
            : Mathf.Repeat(id * .4397f, 1);
        material.SetVector(
            "_Features",
            new Vector4(female ? 1 : 0, age, Mathf.Repeat(id * .6272f, 1), id == 12 ? .66f : .33f)
        );
    }

    static float G(float t, float r) => Mathf.Exp(-t * t / (r * r));

    static Vector3 Fit(Vector3 p, Vector3 eye, int id)
    {
        Vector3 q = p - eye;
        float x = Mathf.Abs(q.x),
            y = q.y;
        float front = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.044f, -.010f, q.z));
        float sign = Mathf.Sign(q.x);
        if (y > -.163f && y < .107f && x < .136f)
        {
            float jaw = G(y + .077f, .033f) * G(x - .05f, .043f);
            float chin = G(y + .097f, .019f) * G(x, .032f);
            float cheeks = G(y + .034f, .023f) * G(x - .045f, .027f);
            float temple = G(y - .008f, .043f) * G(x - .072f, .015f);
            float ridge = G(y - .017f, .018f) * G(x - .027f, .04f);
            float nose = G(y + .034f, .021f) * G(x, .014f) * Mathf.InverseLerp(-.019f, -.041f, q.z);
            float mouth = G(y + .07f, .014f) * G(x, .035f);
            float neck = G(y + .134f, .026f);
            float asymmetry = q.x * 16;
            if (id == 78)
            {
                p.x += (jaw * .0038f + temple * .0018f - cheeks * .0016f + neck * .0025f) * sign;
                p.y += front * (-chin * .0063f + .0025f * cheeks + .00095f * mouth * sign);
                p.z += front * (-ridge * .0019f + cheeks * .001f - nose * .0048f - chin * .0038f);
            }
            else if (id == 67)
            {
                p.x += (jaw * .0057f + cheeks * .0035f + neck * .004f) * sign;
                p.y += front * (-chin * .0038f - .0018f * cheeks - .00175f * mouth * asymmetry);
                p.z += front * (-.0052f * cheeks + .004f * nose - .004f * jaw - .0015f * ridge);
            }
            else
            {
                p.x += sign * (.0038f * cheeks - .0019f * jaw + .0019f * temple - .001f * neck);
                p.y += front * (.0025f * chin + .00145f * cheeks + mouth * .0023f * asymmetry);
                p.z += front * (-.002f * cheeks + .003f * nose - .0008f * chin - .0012f * mouth);
            }
            p.x += front * (nose * .0011f + chin * .0009f);
            // Bring upper and lower eyelids into contact with a slightly less open
            // palpebral fissure while preserving the limbal boundary.
            float lids = G(x - .034f, .016f) * G(y, .011f) * front;
            float canthus = Mathf.SmoothStep(
                0,
                1,
                Mathf.InverseLerp(.007f, .018f, Mathf.Abs(x - .034f))
            );
            float aperture = G(y + .001f, .009f) * G(x - .034f, .023f) * front;
            p.y += (-.00065f - y * .052f) * lids - (y + .002f) * .51f * canthus * aperture;
            p.y += .00058f * G(y - .003f, .0036f) * G(x - .034f, .009f) * front;
            p.z -= .00095f * lids;
        }
        return p;
    }

    static void OralArch(
        Vector3 eye,
        bool female,
        Matrix4x4 toModel,
        List<int> indices,
        List<Vector3> verts,
        List<Vector2> uv,
        List<Vector4> pattern,
        List<BoneWeight> bone
    )
    {
        Vector3 lips = eye + new Vector3(0, female ? -.07158f : -.07658f, 0);
        int closest = 0;
        float best = float.MaxValue;
        for (int i = 0; i < verts.Count; i++)
        {
            var p = toModel.MultiplyPoint3x4(verts[i]);
            float d = (p - (lips + Vector3.back * .024f)).sqrMagnitude;
            if (best > d)
            {
                best = d;
                closest = i;
            }
        }
        if (best > .0004f)
            return;
        var local = toModel.inverse;
        // A shallow elliptical dental arch sits between the two inner lip surfaces.
        // Rounded enamel corners and a recessed tongue share the face draw call.
        void Strip(float centre, float halfWidth, bool tongue)
        {
            int slices = tongue ? 16 : 6;
            for (int i = 0; i <= slices; i++)
            {
                float a = i * 2f / slices - 1;
                float x = centre + halfWidth * a;
                float setback = x * x * 21 + (tongue ? .013f : .0011f * a * a);
                float z = (female ? -.017f : -.014f) + setback;
                float y = tongue
                    ? -.005f - .0019f * a * a
                    : -.0027f + .0009f * a * a + .071f * Mathf.Abs(x);
                int v = verts.Count;
                for (int j = 0; j < 3; j++)
                {
                    float b = j * .5f;
                    var p =
                        lips
                        + new Vector3(
                            x,
                            y + (tongue ? -.008f : .007f) * b,
                            z + .0035f * (b - .5f) * (b - .5f)
                        );
                    verts.Add(local.MultiplyPoint3x4(p));
                    bone.Add(bone[closest]);
                    uv.Add(new Vector2(tongue ? -2 : -1, b));
                    pattern.Add(new Vector4(a, b, 0, tongue ? -6 : -5));
                    if (j == 0 || i == 0)
                        continue;
                    void Tri(int x0, int x1, int x2)
                    {
                        indices.Add(x0);
                        indices.Add(tongue ? x2 : x1);
                        indices.Add(tongue ? x1 : x2);
                    }
                    Tri(v + j - 4, v + j - 3, v + j);
                    Tri(v + j - 4, v + j, v + j - 1);
                }
            }
        }
        for (int side = -1; side <= 1; side += 2)
        {
            Strip(side * .0039f, .00385f, false);
            Strip(side * .01088f, .00296f, false);
            Strip(side * .01635f, .00236f, false);
        }
        Strip(0, .017f, true);
    }

    public static Mesh Refine(SkinnedMeshRenderer skin, Transform model, Vector3 eye, int id)
    {
        Mesh source = skin.sharedMesh;
        var materialSpace = model.worldToLocalMatrix * skin.localToWorldMatrix;
        var inverse = materialSpace.inverse;
        var v = new List<Vector3>(source.vertexCount * 2);
        var n = new List<Vector3>(source.vertexCount * 2);
        var uv = new List<Vector2>(source.vertexCount * 2);
        var tag = new List<Vector4>(source.vertexCount * 2);
        var bone = new List<BoneWeight>(source.boneWeights);
        source.GetVertices(v);
        source.GetNormals(n);
        source.GetUVs(0, uv);
        source.GetUVs(2, tag);
        if (
            n.Count != v.Count
            || uv.Count != v.Count
            || tag.Count != v.Count
            || bone.Count != v.Count
        )
            return UnityEngine.Object.Instantiate(source);

        var split = new Dictionary<ulong, int>();
        var weld = new Dictionary<Vector3Int, int>();
        var joint = new int[8];
        var weights = new float[8];
        int length;
        void Add(int k, float weight)
        {
            if (weight <= 0)
                return;
            int at = 0;
            while (at < length && joint[at] != k)
                at++;
            if (at == length)
            {
                joint[at] = k;
                weights[at] = 0;
                length++;
            }
            weights[at] += weight;
            while (at > 0 && weights[at] > weights[at - 1])
            {
                (joint[at], joint[at - 1]) = (joint[at - 1], joint[at]);
                (weights[at], weights[at - 1]) = (weights[at - 1], weights[at]);
                at--;
            }
        }
        void Mix(BoneWeight a, float factor)
        {
            Add(a.boneIndex0, a.weight0 * factor);
            Add(a.boneIndex1, a.weight1 * factor);
            Add(a.boneIndex2, a.weight2 * factor);
            Add(a.boneIndex3, a.weight3 * factor);
        }

        void Interpolate(int a, int b, float fraction)
        {
            length = 0;
            Mix(bone[a], 1 - fraction);
            Mix(bone[b], fraction);
            float s = 0;
            for (int j = 0; j < 4; j++)
            {
                if (j >= length)
                {
                    weights[j] = 0;
                    joint[j] = 0;
                }
                s += weights[j];
            }
            float t = 1 / Mathf.Max(s, .00001f);
            bone.Add(
                new BoneWeight
                {
                    boneIndex0 = joint[0],
                    boneIndex1 = joint[1],
                    boneIndex2 = joint[2],
                    boneIndex3 = joint[3],
                    weight0 = weights[0] * t,
                    weight1 = weights[1] * t,
                    weight2 = weights[2] * t,
                    weight3 = weights[3] * t,
                }
            );
        }

        int Edge(int a, int b)
        {
            if (Mathf.Min(tag[a].y, tag[b].y) < .575f)
                return -1;
            ulong key = ((ulong)Math.Min(a, b) << 32) | (uint)Math.Max(a, b);
            if (split.TryGetValue(key, out var existing))
                return existing;
            int k = v.Count;
            split.Add(key, k);
            // Quadratic tangent-plane projection. Hair and skin seams use the
            // same physical point even when two distinct UV islands meet.
            Vector3 chord = v[b] - v[a];
            var midpoint = (v[a] + v[b]) * .5f;
            var offset =
                (n[b] * Vector3.Dot(n[b], chord) - n[a] * Vector3.Dot(n[a], chord)) * .125f;
            var anchor = Vector3Int.RoundToInt(materialSpace.MultiplyPoint3x4(midpoint) * 200000);
            bool seam = weld.TryGetValue(anchor, out var twin);
            Vector3 p = seam
                ? v[twin]
                : midpoint + Vector3.ClampMagnitude(offset, chord.magnitude * .17f);
            if (!seam)
                weld.Add(anchor, k);
            v.Add(p);
            n.Add((n[a] + n[b]).normalized);
            uv.Add((uv[a] + uv[b]) * .5f);
            tag.Add((tag[a] + tag[b]) * .5f);
            Interpolate(a, b, .5f);
            return k;
        }

        var sets = new List<int>[source.subMeshCount];
        for (int j = 0; j < sets.Length; j++)
        {
            var src = source.GetTriangles(j);
            var dst = sets[j] = new List<int>(src.Length * 3);
            void Triangle(int a, int b, int c)
            {
                dst.Add(a);
                dst.Add(b);
                dst.Add(c);
            }
            for (int t = 0; t < src.Length; t += 3)
            {
                int a = src[t],
                    b = src[t + 1],
                    c = src[t + 2];
                int ab = Edge(a, b),
                    bc = Edge(b, c),
                    ca = Edge(c, a);
                if (ab >= 0 && bc >= 0 && ca >= 0)
                {
                    Triangle(a, ab, ca);
                    Triangle(b, bc, ab);
                    Triangle(c, ca, bc);
                    Triangle(ab, bc, ca);
                }
                else if (ab >= 0)
                {
                    Triangle(a, ab, c);
                    Triangle(ab, b, c);
                }
                else if (bc >= 0)
                {
                    Triangle(b, bc, a);
                    Triangle(bc, c, a);
                }
                else if (ca >= 0)
                {
                    Triangle(c, ca, b);
                    Triangle(ca, a, b);
                }
                else
                    Triangle(a, b, c);
            }
        }

        for (int i = 0; i < v.Count; i++)
        {
            Vector3 local = materialSpace.MultiplyPoint3x4(v[i]);
            Vector3 p = Fit(local, eye, id);
            float x = Mathf.Abs(local.x);
            if (tag[i].y > .51f && tag[i].y < .83f && x < .33f)
            {
                float radius = G(local.y - 1.16f, .235f);
                float tailor = G(local.x, .22f) * radius;
                float fold =
                    .003f * Mathf.Sin(local.y * 77 + Mathf.Sin(local.x * 24) * 1.38f)
                    + .0017f * Mathf.Sin(local.y * 159 + local.x * 34);
                p += materialSpace.MultiplyVector(n[i]).normalized * (fold * tailor);
                // Ease the stretched shoulder contour into the forearm of the shirt.
                float shoulder = G(x - .252f, .077f) * G(local.y - 1.423f, .084f);
                p.y -= shoulder * (id == 78 ? .013f : .006f);
            }
            // Ease the shoulder and front panels into a continuous storm-shell
            // silhouette instead of tracking the source suit's contours.
            if (id == 67 && local.z < -.014f && x < .212f && local.y > .95f && local.y < 1.424f)
            {
                float blend =
                    Mathf.InverseLerp(.95f, 1.112f, local.y)
                    * Mathf.InverseLerp(1.424f, 1.322f, local.y)
                    * Mathf.InverseLerp(.212f, .148f, x);
                float coat = -.139f - .014f * G(local.y - 1.294f, .108f) + 1.74f * x * x;
                p.z = Mathf.Lerp(p.z, coat, blend * .77f);
            }
            v[i] = inverse.MultiplyPoint3x4(p);
        }
        // The importer classifies whole triangles by their strongest joint. This
        // leaves sawteeth where a glove meets a sleeve and at a high neckline.
        // Re-cut those curves through the cloth. Both sides of each physical seam
        // use exactly one interpolated vertex, including its UV and weight data.
        split.Clear();
        int Join(int a, int b, float fa, float fb)
        {
            if (Mathf.Abs(fa) < 1e-6f)
                return a;
            if (Mathf.Abs(fb) < 1e-6f)
                return b;
            ulong key = ((ulong)Mathf.Min(a, b) << 32) | (uint)Mathf.Max(a, b);
            if (split.TryGetValue(key, out int resultIndex))
                return resultIndex;
            resultIndex = v.Count;
            split[key] = resultIndex;
            float fraction = fa / (fa - fb);
            v.Add(Vector3.Lerp(v[a], v[b], fraction));
            uv.Add(Vector2.Lerp(uv[a], uv[b], fraction));
            tag.Add(Vector4.Lerp(tag[a], tag[b], fraction));
            Interpolate(a, b, fraction);
            return resultIndex;
        }

        var finished = new List<int>[3];
        for (int j = 0; j < 3; j++)
            finished[j] = new List<int>(sets[j].Count);
        float wrist =
            id == 78 ? .672f
            : id == 67 ? .596f
            : .436f;
        float neck =
            id == 78 ? 1.553f
            : id == 67 ? 1.494f
            : 1.501f;
        int handLayer = id == 67 ? 2 : 1;
        var faceIds = new int[3];
        var distance = new float[3];
        var poly = new int[4];
        for (int j = 0; j < 3; j++)
        for (int k = 0; k < sets[j].Count; k += 3)
        {
            var sourceFace = sets[j];
            var centre = materialSpace.MultiplyPoint3x4(
                (v[sourceFace[k]] + v[sourceFace[k + 1]] + v[sourceFace[k + 2]]) / 3
            );
            bool wristCut = Mathf.Abs(centre.x) > .35f;
            bool collarCut = Mathf.Abs(centre.x) < .170f && centre.y > 1.34f;
            if (!wristCut && !collarCut)
            {
                finished[j].Add(sourceFace[k]);
                finished[j].Add(sourceFace[k + 1]);
                finished[j].Add(sourceFace[k + 2]);
                continue;
            }
            for (int m = 0; m < 3; m++)
            {
                faceIds[m] = sourceFace[k + m];
                var p = materialSpace.MultiplyPoint3x4(v[faceIds[m]]);
                distance[m] = wristCut
                    ? Mathf.Abs(p.x) - wrist
                    : p.y
                        - neck
                        - Mathf.Max(0, Mathf.Abs(p.x) - (id == 78 ? .064f : .053f)) * 1.92f
                        - .013f * Mathf.Clamp01((p.z - .018f) * 15);
            }
            for (int d = 0; d < 2; d++)
            {
                var buffer = finished[
                    d == 0 ? 0
                    : wristCut ? handLayer
                    : 1
                ];
                int count = 0;
                for (int m = 0; m < 3; m++)
                {
                    int next = (m + 1) % 3;
                    bool keep = (distance[m] > 0) == (d == 1);
                    bool keepNext = (distance[next] > 0) == (d == 1);
                    if (keep)
                        poly[count++] = faceIds[m];
                    if (keep != keepNext)
                        poly[count++] = Join(
                            faceIds[m],
                            faceIds[next],
                            distance[m],
                            distance[next]
                        );
                }
                for (int m = 2; m < count; m++)
                {
                    if (poly[0] == poly[m - 1] || poly[0] == poly[m] || poly[m] == poly[m - 1])
                        continue;
                    buffer.Add(poly[0]);
                    buffer.Add(poly[m - 1]);
                    buffer.Add(poly[m]);
                }
            }
        }
        for (int j = 0; j < 3; j++)
            sets[j] = finished[j];

        HarbourBindings.Sew(id, materialSpace, sets[0], v, uv, tag, bone);
        OralArch(eye, id != 78, materialSpace, sets[1], v, uv, tag, bone);
        var result = new Mesh
        {
            name = "Harbour portrait / refined skin " + id,
            bindposes = source.bindposes,
        };
        result.SetVertices(v);
        result.SetUVs(0, uv);
        result.SetUVs(2, tag);
        result.boneWeights = bone.ToArray();
        result.subMeshCount = sets.Length;
        for (int j = 0; j < sets.Length; j++)
            result.SetTriangles(sets[j], j, false);
        result.RecalculateNormals();
        // Weld shading across UV boundaries, including the newly rounded shoulder seams.
        result.GetNormals(n);
        var average = new Vector3[n.Count];
        var indices = new int[n.Count];
        weld.Clear();
        for (int i = 0; i < v.Count; i++)
        {
            var point = Vector3Int.RoundToInt(materialSpace.MultiplyPoint3x4(v[i]) * 50000);
            if (!weld.TryGetValue(point, out var k))
            {
                k = i;
                weld.Add(point, k);
            }
            indices[i] = k;
            average[k] += n[i];
        }
        for (int i = 0; i < v.Count; i++)
        {
            var smooth = average[indices[i]].normalized;
            if (smooth.sqrMagnitude > .1f)
                n[i] = smooth;
        }
        result.SetNormals(n);
        result.RecalculateTangents();
        result.RecalculateBounds();
        return result;
    }
}
