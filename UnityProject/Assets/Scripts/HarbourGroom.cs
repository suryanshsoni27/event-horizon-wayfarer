using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Narrow, tapered fiber strips lie over the existing fitted hair foundation.
// Everything for a principal is in one small, head-bound mesh and one pass.
internal sealed class HarbourGroom : IDisposable
{
    readonly Mesh mesh;
    readonly Material material;
    readonly Transform host;
    readonly List<Vector3> p = new List<Vector3>(5600);
    readonly List<Vector3> n = new List<Vector3>(5600);
    readonly List<Vector4> ribbon = new List<Vector4>(5600);
    readonly List<int> faces = new List<int>(18000);

    public HarbourGroom(Transform model, Transform head, Vector3 eye, int identity)
    {
        bool senn = identity == FirstLightCivic.FirstId,
            oran = identity == 78;
        material = new Material(Resources.Load<Shader>("HarbourTresses"));
        material.color =
            oran ? new Color(.156f, .104f, .082f)
            : senn ? new Color(.214f, .122f, .084f)
            : new Color(.397f, .322f, .277f);

        // Fan the strands back from the forehead under Senn's head wrap,
        // along Oran's headset and over the rolled crown on Daya's left.
        int strands =
            senn ? 218
            : oran ? 205
            : 276;
        var rng = new System.Random(4711 + identity);
        float R() => (float)rng.NextDouble();
        const float tau = 2 * Mathf.PI;
        for (int i = 0; i < strands; i++)
        {
            float azimuth = (i + R() * .7f) / strands * tau;
            float bend =
                senn ? .40f
                : oran ? -.31f
                : .47f;
            float front = Mathf.Cos(azimuth);
            float angleA =
                (
                    oran ? 1.16f
                    : senn ? 1.01f
                    : 1.16f
                )
                + .38f * (1 - front)
                + (oran ? .045f : .061f) * Mathf.Sin(azimuth * 5)
                + .035f * R();
            float puff =
                oran ? .004f + R() * .006f
                : senn ? .005f + R() * .007f
                : .006f + R() * .011f;
            bool fine = i % 6 == 1;
            float width = fine ? .00042f : (.0021f + R() * .0027f);
            float seed = R() * tau;
            Vector3 Path(float t)
            {
                float part = (!oran && !senn) ? .40f * Mathf.Sin(azimuth + .73f) : 0;
                float a = azimuth + bend * t * t + part * t + .018f * Mathf.Sin(seed + 12 * t);
                float polar = Mathf.Lerp(angleA, -.18f, t);
                // The actual head is flatter on top than a hemisphere. Taper the
                // crown through a superellipse so the fibers meet both temples.
                float Convex(float v) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), .78f);
                float radial = Convex(Mathf.Sin(polar)),
                    top = Convex(Mathf.Cos(polar));
                float loft = Mathf.Sin(t * Mathf.PI);
                float ring = puff * (.38f + .62f * loft) + .0018f * Mathf.Sin(seed + 11 * t);
                float thick = Mathf.Lerp(
                    -.009f,
                    ring,
                    Mathf.SmoothStep(0, 1, Mathf.Clamp01(t * 8))
                );
                if (fine)
                    thick += .006f * loft;
                float sweep =
                    oran ? -.005f
                    : senn ? .004f
                    : .012f;
                return new Vector3(
                    Mathf.Sin(a) * (.081f + thick) * radial + sweep * loft,
                    eye.y + .006f + (.112f + thick) * top,
                    .009f - (.110f + thick * .87f) * Mathf.Cos(a) * radial
                );
            }
            Lock(
                Path,
                12,
                width,
                seed,
                senn ? 1.4f
                    : oran ? .39f
                    : .6f,
                fine ? .83f : .13f
            );
        }
        if (!oran)
        {
            for (int side = -1; side <= 1; side += 2)
            for (int i = 0; i < (senn ? 16 : 44); i++)
            {
                float a = (i + R()) * tau / 44;
                float seed = R() * tau;
                float length = senn ? .078f + .016f * R() : .138f + .035f * R() + .014f * side;
                bool fine = i % 4 == 0;
                Vector3 Path(float t)
                {
                    float frizz = (senn ? .003f : .004f) * Mathf.Sin(t * 17 + a * 2);
                    float tuck = .008f * Mathf.Sin(Mathf.PI * t);
                    float x = .070f + Mathf.Cos(a) * .014f + frizz + tuck + .009f * t;
                    float z =
                        .041f + Mathf.Sin(a) * .041f + .034f * t + .002f * Mathf.Sin(t * 21 + seed);
                    return new Vector3(x * side, eye.y + .054f - t * length, z);
                }
                Lock(Path, 14, fine ? .00043f : (senn ? .0027f : .0046f), seed, .54f, .78f);
            }
        }
        mesh = new Mesh { name = "Harbour / combed crown and temple flyaways" };
        mesh.SetVertices(p);
        mesh.SetNormals(n);
        mesh.SetUVs(0, ribbon);
        mesh.SetTriangles(faces, 0);
        mesh.RecalculateBounds();
        host = new GameObject(mesh.name).transform;
        host.SetParent(model, false);
        host.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var render = host.gameObject.AddComponent<MeshRenderer>();
        render.sharedMaterial = material;
        render.shadowCastingMode = ShadowCastingMode.Off;
        host.SetParent(head, true);
        p.Clear();
        p.TrimExcess();
        n.Clear();
        n.TrimExcess();
        ribbon.Clear();
        ribbon.TrimExcess();
        faces.Clear();
        faces.TrimExcess();
    }

    void Lock(
        Func<float, Vector3> path,
        int segments,
        float width,
        float seed,
        float helix,
        float weight
    )
    {
        var center = path(0);
        var basis = Vector3.right;
        for (int k = 0; k <= segments; k++)
        {
            float t = (float)k / segments;
            var tip = path(t);
            var tangent = (k == segments ? tip - center : path(t + 1f / segments) - tip).normalized;
            if (k == 0)
                basis = Mathf.Abs(tangent.x) > .94f ? Vector3.forward : Vector3.right;
            basis = Vector3.ProjectOnPlane(basis, tangent).normalized;
            var widthAxis =
                Quaternion.AngleAxis((seed + helix * t * 5) * Mathf.Rad2Deg, tangent) * basis;
            float halfWidth = width * Mathf.Sqrt(Mathf.Max(.0001f, 1 - t * t));
            int v = p.Count;
            for (int s = -1; s <= 1; s += 2)
            {
                p.Add(tip + widthAxis * (halfWidth * s));
                n.Add(tangent);
                ribbon.Add(new Vector4(s, t, seed, weight));
            }
            if (k > 0)
            {
                faces.Add(v - 2);
                faces.Add(v - 1);
                faces.Add(v);
                faces.Add(v - 1);
                faces.Add(v + 1);
                faces.Add(v);
            }
            center = tip;
        }
    }

    public void Dispose()
    {
        UnityEngine.Object.Destroy(mesh);
        UnityEngine.Object.Destroy(material);
        if (host)
            UnityEngine.Object.Destroy(host.gameObject);
    }
}
