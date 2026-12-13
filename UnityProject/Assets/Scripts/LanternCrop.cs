using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A close-fitting crop is clipped from the head mesh in its rest pose. The three
// silhouettes share their meshes across the district; each actor keeps a hair tint.
internal static class LanternCrop
{
    static readonly Mesh[] styles = new Mesh[3];

    public static void Fit(
        Transform model,
        Transform head,
        SkinnedMeshRenderer[] skins,
        Vector3 eyes,
        Material material,
        bool female,
        bool dispatcher
    )
    {
        int style =
            dispatcher ? 2
            : female ? 1
            : 0;
        if (!styles[style])
        {
            foreach (var skin in skins)
            {
                if (skin.sharedMesh.subMeshCount < 3)
                    continue;
                styles[style] = Tailor(skin, model, model.InverseTransformPoint(eyes), style);
                break;
            }
        }
        if (!styles[style])
            return;
        var dress = new GameObject("Lantern Steps / fitted curls");
        dress.transform.SetParent(model, false);
        dress.AddComponent<MeshFilter>().sharedMesh = styles[style];
        var renderer = dress.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        dress.transform.SetParent(head, true);
    }

    static Mesh Tailor(SkinnedMeshRenderer skin, Transform model, Vector3 eye, int style)
    {
        var map = model.worldToLocalMatrix * skin.localToWorldMatrix;
        var original = skin.sharedMesh;
        var vertices = original.vertices;
        var normals = original.normals;
        var indices = original.GetTriangles(1);
        var hair = new List<Vector3>();
        var surface = new List<Vector3>();
        var uv = new List<Vector2>();
        var faces = new List<int>();
        float thickness =
            style == 2 ? 0.007f
            : style == 1 ? 0.013f
            : 0.010f;
        float Edge(Vector3 p)
        {
            float front = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.071f, -0.065f, p.z));
            float temple = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.06f, 0.091f, Mathf.Abs(p.x)));
            float line = eye.y - 0.048f + 0.112f * front - 0.038f * temple;
            return p.y - line;
        }
        for (int i = 0; i < indices.Length; i += 3)
        {
            int first = hair.Count;
            if (map.MultiplyPoint3x4(vertices[indices[i]]).y < eye.y - 0.20f)
                continue;
            var start = map.MultiplyPoint3x4(vertices[indices[i]]);
            float reference = Mathf.Atan2(start.x, start.z - 0.014f) / (2 * Mathf.PI);
            void Add(Vector3 p, Vector3 n, float d)
            {
                float azimuth = Mathf.Atan2(p.x, p.z - 0.014f) / (2 * Mathf.PI);
                float u = reference + Mathf.DeltaAngle(reference * 360, azimuth * 360) / 360;
                float t = Mathf.Clamp01((p.y - eye.y + 0.04f) / 0.145f);
                float curl = 0.0017f * Mathf.Sin(azimuth * 151 + t * 10);
                float crown = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.003f, 0.044f, d));
                hair.Add(p + n * (0.0023f + crown * (thickness + curl)));
                surface.Add(n);
                uv.Add(new Vector2(u + 0.5f, t));
            }
            for (int j = 0; j < 3; j++)
            {
                int a = indices[i + j],
                    b = indices[i + (j + 1) % 3];
                var p = map.MultiplyPoint3x4(vertices[a]);
                var q = map.MultiplyPoint3x4(vertices[b]);
                var n = map.MultiplyVector(normals[a]).normalized;
                var m = map.MultiplyVector(normals[b]).normalized;
                float d = Edge(p),
                    e = Edge(q);
                if (d >= 0)
                    Add(p, n, d);
                if ((d >= 0) == (e >= 0))
                    continue;
                float t = d / (d - e);
                Add(Vector3.Lerp(p, q, t), Vector3.Lerp(n, m, t).normalized, 0);
            }
            for (int k = first + 2; k < hair.Count; k++)
            {
                faces.Add(first);
                faces.Add(k - 1);
                faces.Add(k);
            }
        }
        if (faces.Count == 0)
            return null;
        var result = new Mesh { name = "Lantern Steps / clipped crop " + style };
        result.SetVertices(hair);
        result.SetNormals(surface);
        result.SetUVs(0, uv);
        result.SetTriangles(faces, 0);
        result.RecalculateTangents();
        result.RecalculateBounds();
        return result;
    }

    public static void Clear()
    {
        foreach (var mesh in styles)
            if (mesh)
                Object.Destroy(mesh);
        System.Array.Clear(styles, 0, styles.Length);
    }
}
