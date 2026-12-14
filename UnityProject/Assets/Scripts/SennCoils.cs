using System.Collections.Generic;
using UnityEngine;

// Fit the hair to this particular actor’s actual forehead and crown. Its shallow
// coil relief and the tapered edge remain attached through the full set of head poses.
internal sealed partial class SennWorkwear
{
    void Coiffure(Animator rig)
    {
        SkinnedMeshRenderer anatomy = null;
        foreach (var candidate in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            if (candidate.sharedMesh && candidate.sharedMesh.subMeshCount >= 4)
            {
                anatomy = candidate;
                break;
            }
        if (!anatomy)
            return;
        var source = anatomy.sharedMesh;
        var rest = model.worldToLocalMatrix * anatomy.localToWorldMatrix;
        var vertices = source.vertices;
        var normals = source.normals;
        var triangles = source.GetTriangles(1);
        var points = new List<Vector3>();
        var surface = new List<Vector3>();
        var tex = new List<Vector2>();
        var indices = new List<int>();
        float Hairline(Vector3 p) =>
            1.623f + .078f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.065f, -.070f, p.z));
        for (int i = 0; i < triangles.Length; i += 3)
        {
            int ia = triangles[i],
                ib = triangles[i + 1],
                ic = triangles[i + 2];
            var a = rest.MultiplyPoint3x4(vertices[ia]);
            var b = rest.MultiplyPoint3x4(vertices[ib]);
            var c = rest.MultiplyPoint3x4(vertices[ic]);
            if (a.y < Hairline(a) || b.y < Hairline(b) || c.y < Hairline(c))
                continue;
            var na = rest.MultiplyVector(normals[ia]).normalized;
            var nb = rest.MultiplyVector(normals[ib]).normalized;
            var nc = rest.MultiplyVector(normals[ic]).normalized;
            int start = points.Count;
            // The portrait has already subdivided each source triangle four ways.
            const int steps = 2;
            float angleA = Mathf.Atan2(a.x, a.z - .011f) / (2 * Mathf.PI);
            for (int row = 0; row <= steps; row++)
            for (int col = 0; col <= steps - row; col++)
            {
                float v = row / (float)steps,
                    u = col / (float)steps;
                Vector3 n = ((1 - u - v) * na + u * nb + v * nc).normalized;
                Vector3 p = (1 - u - v) * a + u * b + v * c;
                float azimuth = Mathf.Atan2(p.x, p.z - .011f) / (2 * Mathf.PI);
                azimuth = angleA + Mathf.DeltaAngle(angleA * 360, azimuth * 360) / 360;
                float height = (p.y - 1.645f) / .127f;
                float ridge =
                    .5f
                    + .5f
                        * Mathf.Sin(
                            azimuth * 290
                                + height * 6.5f
                                + Mathf.Sin(height * 21 + azimuth * 10) * 1.5f
                        );
                float lift = .004f + .003f * ridge + .0009f * Mathf.Sin(p.x * 760 + p.y * 470);
                points.Add(p + n * lift);
                surface.Add(n);
                tex.Add(new Vector2(azimuth + .5f, height));
                int at = points.Count - 1;
                if (row > 0)
                {
                    int above = at - (steps - row + 2);
                    indices.Add(above);
                    indices.Add(above + 1);
                    indices.Add(at);
                    if (col > 0)
                    {
                        indices.Add(above);
                        indices.Add(at);
                        indices.Add(at - 1);
                    }
                }
            }
        }
        if (points.Count == 0)
            return;
        var mesh = new Mesh { name = "Senn / close set crown coils" };
        mesh.SetVertices(points);
        mesh.SetNormals(surface);
        mesh.SetUVs(0, tex);
        mesh.SetTriangles(indices, 0);
        mesh.RecalculateTangents();
        mesh.RecalculateBounds();
        pieces.Add(mesh);
        coils = new Material(Shader.Find("Universal Render Pipeline/Lit"))
        {
            name = "Senn / espresso curls with warm reflected light",
        };
        coils.SetTexture("_BaseMap", Resources.Load<Texture2D>("FirstLight/SennCoils"));
        coils.SetTexture("_BumpMap", Resources.Load<Texture2D>("FirstLight/SennCoilsNormal"));
        coils.SetColor("_BaseColor", new Color(.650f, .58f, .526f));
        coils.SetFloat("_BumpScale", .525f);
        coils.EnableKeyword("_NORMALMAP");
        coils.SetFloat("_Smoothness", .385f);
        coils.SetFloat("_Cull", 0);
        var go = new GameObject("Senn / tightly coiled crop");
        go.transform.SetParent(model, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = coils;
        go.transform.SetParent(rig.GetBoneTransform(HumanBodyBones.Head), true);
    }
}
