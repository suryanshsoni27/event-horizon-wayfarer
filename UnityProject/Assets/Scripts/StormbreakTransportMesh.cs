using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Original metre-scale airframe for the Pelagos rescue service. +Z is the nose, -X is port.
public sealed class StormbreakTransportMesh : IDisposable
{
    const int Alloy = 0,
        Ivory = 1,
        Graphite = 2,
        Canopy = 3,
        SeaLight = 4,
        Vermilion = 5,
        Amber = 6,
        Blue = 7;
    readonly FrontierArt art = new FrontierArt();
    readonly Material hullPaint;
    readonly List<Mesh> sources = new List<Mesh>();
    static readonly Vector3 X = Vector3.right,
        Y = Vector3.up,
        Z = Vector3.forward;
    public Material CableMaterial => art.dark;
    public Material LampMaterial => art.cyan;

    public StormbreakTransportMesh()
    {
        Paint(art.armor, new Color(0.30f, 0.36f, 0.34f), 0.78f, 0.52f);
        Paint(art.porcelain, new Color(0.93f, 0.86f, 0.70f), 0.21f, 0.48f);
        Paint(art.dark, new Color(0.055f, 0.067f, 0.069f), 0.30f, 0.33f);
        Paint(art.solar, new Color(0.045f, 0.125f, 0.15f), 0.46f, 0.47f);
        Paint(art.gold, new Color(0.91f, 0.23f, 0.055f), 0.27f, 0.56f);
        // The entire glazing pass has a lightly smoked tint, with physical crew and instruments underneath.
        art.glass.shader = Resources.Load<Shader>("StormbreakGlazing");
        art.glass.renderQueue = (int)RenderQueue.Transparent - 10;
        Emitter(art.cyan, new Color(0.39f, 0.91f, 0.84f), 2.2f);
        Emitter(art.violet, new Color(1, 0.65f, 0.22f), 2.5f);
        hullPaint = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        hullPaint.SetTexture("_BaseMap", Resources.Load<Texture2D>("WayfarerUI/LanternMark"));
        hullPaint.SetTexture("_BumpMap", Resources.Load<Texture2D>("WayfarerUI/LanternHullNormal"));
        hullPaint.EnableKeyword("_NORMALMAP");
        hullPaint.SetFloat("_BumpScale", 0.82f);
        hullPaint.SetFloat("_Metallic", 0.13f);
        hullPaint.SetFloat("_Smoothness", 0.39f);
    }

    static void Paint(Material m, Color color, float metal, float gloss)
    {
        m.SetColor("_BaseColor", color);
        m.SetColor("_Accent", color);
        m.SetFloat("_Glow", 0);
        m.SetFloat("_Metallic", metal);
        m.SetFloat("_Smoothness", gloss);
        m.SetFloat("_DetailScale", 1.3f);
        m.SetFloat("_Wear", 0.24f);
    }

    static void Emitter(Material m, Color color, float power)
    {
        Paint(m, color, 0.12f, 0.65f);
        m.SetFloat("_Glow", power);
    }

    public Transform Hull(Transform parent)
    {
        var b = new FrontierArt.Batch();
        // Each station is half-width, half-height, height offset, distance along the spine.
        Vector4[] pressure =
        {
            new Vector4(0.56f, 0.48f, 0.10f, -6.65f),
            new Vector4(1.27f, 0.85f, 0.13f, -5.88f),
            new Vector4(1.63f, 1.09f, 0.12f, -4.62f),
            new Vector4(1.81f, 1.26f, 0.09f, -2.9f),
            new Vector4(1.83f, 1.28f, 0.06f, -0.5f),
            new Vector4(1.80f, 1.21f, 0, 1.75f),
            new Vector4(1.56f, 0.99f, -0.10f, 3.85f),
            new Vector4(1.16f, 0.75f, -0.20f, 5.48f),
            new Vector4(0.72f, 0.50f, -0.21f, 6.60f),
            new Vector4(0.19f, 0.21f, -0.20f, 7.16f),
        };
        b.Add(
            Loft(
                "Ventral keel",
                new[]
                {
                    new Vector4(0.44f, 0.20f, -0.52f, -6.30f),
                    new Vector4(1.03f, 0.48f, -0.79f, -3.75f),
                    new Vector4(1.49f, 0.41f, -1.02f, -0.65f),
                    new Vector4(1.29f, 0.38f, -0.89f, 2.92f),
                    new Vector4(0.69f, 0.23f, -0.58f, 5.88f),
                    new Vector4(0.20f, 0.13f, -0.32f, 7.02f),
                },
                16,
                0.65f
            ),
            Vector3.zero,
            Vector3.one,
            Blue
        );

        // The crown tapers independently of the nose. External glazing bars follow its compound curvature.
        Vector4[] cockpit =
        {
            new Vector4(0.86f, 0.23f, 1.12f, 0.68f),
            new Vector4(1.43f, 0.56f, 1.02f, 1.47f),
            new Vector4(1.54f, 0.76f, 0.87f, 2.72f),
            new Vector4(1.49f, 0.83f, 0.60f, 3.86f),
            new Vector4(1.22f, 0.73f, 0.35f, 5.02f),
            new Vector4(0.70f, 0.39f, 0.25f, 6.12f),
            new Vector4(0.34f, 0.13f, 0.18f, 6.57f),
        };
        b.Add(
            Loft("Laminated flight glazing", cockpit, 24, 0.72f),
            Vector3.zero,
            Vector3.one,
            Canopy
        );
        AddFlightDeck(b, cockpit);

        // Crown panel, rescue-red upper spine and armored aerials.
        b.Add(
            Loft(
                "Service fairing",
                new[]
                {
                    new Vector4(0.45f, 0.1f, 1.05f, -5.48f),
                    new Vector4(0.92f, 0.25f, 1.22f, -3.56f),
                    new Vector4(0.88f, 0.23f, 1.26f, -0.5f),
                    new Vector4(0.55f, 0.13f, 1.29f, 0.95f),
                },
                16,
                0.65f
            ),
            Vector3.zero,
            Vector3.one,
            Vermilion
        );
        b.Box(new Vector3(0, 1.53f, -2.4f), new Vector3(0.5f, 0.065f, 1.95f), Ivory);
        b.Box(new Vector3(0, 1.54f, -2.4f), new Vector3(1.35f, 0.067f, 0.5f), Ivory);
        for (int j = 0; j < 6; j++)
            b.Box(
                new Vector3(0, 1.4f, -4.54f + j * 0.16f),
                new Vector3(0.74f, 0.055f, 0.07f),
                Graphite,
                Quaternion.Euler(-7, 0, 0)
            );
        b.Beam(new Vector3(0.37f, 1.3f, -3.6f), new Vector3(0.37f, 2.06f, -3.96f), 0.07f, Alloy);
        b.Beam(
            new Vector3(-0.58f, 1.31f, -1.13f),
            new Vector3(-0.58f, 1.60f, -1.22f),
            0.11f,
            Graphite
        );
        for (int sign = -1; sign <= 1; sign += 2)
        {
            AddOutrigger(b, sign);
            AddTail(b, sign);
            AddCabin(b, sign);
            for (int j = 0; j < 2; j++)
            {
                float z = j == 0 ? -3.2f : 2.2f;
                b.Beam(
                    new Vector3(sign * 1.1f, -0.78f, z),
                    new Vector3(sign * 1.58f, -1.68f, z + 0.21f),
                    0.18f,
                    Alloy
                );
                b.Box(
                    new Vector3(sign * 1.58f, -1.74f, z),
                    new Vector3(0.43f, 0.20f, 0.68f),
                    Graphite
                );
                b.Beam(
                    new Vector3(sign * 1.1f, -0.94f, z - 0.58f),
                    new Vector3(sign * 1.58f, -1.62f, z + 0.15f),
                    0.09f,
                    Ivory
                );
            }
            b.Beam(
                new Vector3(sign * 1.57f, -1.78f, -3.86f),
                new Vector3(sign * 1.57f, -1.78f, 2.42f),
                0.13f,
                Alloy
            );
            b.Beam(
                new Vector3(sign * 1.57f, -1.78f, 2.42f),
                new Vector3(sign * 1.57f, -1.58f, 2.9f),
                0.13f,
                Alloy
            );
            b.Orb(
                new Vector3(sign * 0.59f, -0.33f, 6.56f),
                new Vector3(0.38f, 0.24f, 0.19f),
                Graphite
            );
            b.Orb(
                new Vector3(sign * 0.59f, -0.32f, 6.66f),
                new Vector3(0.27f, 0.16f, 0.10f),
                Amber
            );
        }
        b.Orb(new Vector3(0, -0.98f, 4.05f), new Vector3(0.85f, 0.65f, 0.81f), Alloy);
        b.Orb(new Vector3(0, -1.03f, 4.36f), new Vector3(0.35f, 0.34f, 0.29f), Canopy);
        b.Box(new Vector3(0, 0, -6.57f), new Vector3(1.25f, 0.78f, 0.25f), Graphite);
        for (int i = -2; i <= 2; i++)
            b.Box(new Vector3(0.20f * i, 0, -6.72f), new Vector3(0.065f, 0.56f, 0.10f), Alloy);
        Transform hull = art.Render(parent, b, "LANTERN 07 / rescue airframe");
        AddPressureHull(hull, pressure);
        return hull;
    }

    void AddPressureHull(Transform hull, Vector4[] stations)
    {
        const int sides = 32;
        var skin = Grid(
            "Weathered pressure shell",
            stations.Length,
            sides,
            false,
            false,
            (row, col) =>
            {
                float angle = 2 * Mathf.PI * col / sides;
                var station = stations[row];
                Vector3 pt = Section(station, angle, 0.58f);
                // Recess only the roof beneath the cockpit, leaving the nose and cheek contours continuous.
                float cockpit =
                    Mathf.InverseLerp(0.65f, 2.0f, pt.z) * Mathf.InverseLerp(6.59f, 5.18f, pt.z);
                pt.y -= 0.97f * cockpit * Mathf.Pow(Mathf.Max(0, Mathf.Cos(angle)), 1.4f);
                return pt;
            }
        );
        var uv = skin.uv;
        for (int i = 0; i < uv.Length; i++)
            uv[i] = new Vector2(uv[i].y, uv[i].x);
        skin.uv = uv;
        skin.RecalculateTangents();
        var jacket = new GameObject("Riveted shell / Dawnport rescue livery");
        jacket.transform.SetParent(hull, false);
        jacket.AddComponent<MeshFilter>().sharedMesh = skin;
        jacket.AddComponent<MeshRenderer>().sharedMaterial = hullPaint;
    }

    // A fitted narrow ribbon follows the glazing surface with a raised chamfer. No overlapping canopy sheets.
    void CockpitFrame(
        FrontierArt.Batch b,
        int segments,
        Func<float, float, Vector3> profile,
        int material
    )
    {
        var vertices = new Vector3[(segments + 1) * 3];
        var normals = new Vector3[vertices.Length];
        var uv = new Vector2[vertices.Length];
        var triangles = new List<int>(segments * 12);
        for (int step = 0; step <= segments; step++)
        {
            float t = (float)step / segments;
            var center = profile(t, 0);
            var across = profile(t, 1) - profile(t, -1);
            var along = profile(Mathf.Min(1, t + 0.01f), 0) - profile(Mathf.Max(0, t - 0.01f), 0);
            var normal = Vector3.Cross(along, across).normalized;
            var radial = new Vector3(center.x, center.y - .29f, 0);
            if (Vector3.Dot(normal, radial) < 0)
                normal = -normal;
            for (int edge = 0; edge < 3; edge++)
            {
                int v = 3 * step + edge;
                vertices[v] = profile(t, edge - 1) + normal * (edge == 1 ? .072f : .029f);
                normals[v] = normal;
                uv[v] = new Vector2(t, edge * .5f);
            }
            if (step == 0)
                continue;
            for (int edge = 0; edge < 2; edge++)
            {
                int a = (step - 1) * 3 + edge,
                    c = a + 3;
                if (
                    Vector3.Dot(
                        Vector3.Cross(vertices[c] - vertices[a], vertices[a + 1] - vertices[a]),
                        normal
                    ) > 0
                )
                    triangles.AddRange(new[] { a, c, a + 1, a + 1, c, c + 1 });
                else
                    triangles.AddRange(new[] { a, a + 1, c, a + 1, c + 1, c });
            }
        }
        b.Add(
            Own("Flight deck frame", vertices, normals, uv, triangles),
            Vector3.zero,
            Vector3.one,
            material
        );
    }

    void AddFlightDeck(FrontierArt.Batch b, Vector4[] cockpit)
    {
        Vector3 Glass(float z, float angle)
        {
            int span = 0;
            while (span < cockpit.Length - 2 && cockpit[span + 1].w < z)
                span++;
            Vector4 a = cockpit[span],
                c = cockpit[span + 1];
            return Section(
                Vector4.Lerp(a, c, Mathf.InverseLerp(a.w, c.w, z)),
                angle * Mathf.Deg2Rad,
                .72f
            );
        }
        foreach (float position in new[] { 1.44f, 2.63f, 4.10f, 5.33f })
        {
            float sweep = position < 3 ? .13f : -.24f;
            CockpitFrame(
                b,
                18,
                (t, e) =>
                {
                    float angle = Mathf.Lerp(-97, 97, t);
                    return Glass(
                        position + sweep * Mathf.Abs(Mathf.Sin(angle * Mathf.Deg2Rad)) + e * .072f,
                        angle
                    );
                },
                Ivory
            );
        }
        foreach (float side in new[] { -1f, 1f })
        {
            // The armored sill, upper quarterlight and front post split specular reflections across the panes.
            CockpitFrame(
                b,
                16,
                (t, e) => Glass(Mathf.Lerp(1.18f, 6.42f, t), side * 82 + e * 3.3f),
                Graphite
            );
            CockpitFrame(
                b,
                10,
                (t, e) =>
                    Glass(Mathf.Lerp(1.48f, 5.46f, t), side * Mathf.Lerp(51, 34, t) + e * 2.0f),
                Alloy
            );
        }
        CockpitFrame(b, 20, (t, e) => Glass(Mathf.Lerp(1.14f, 6.40f, t), e * 2.45f), Alloy);
        b.Box(new Vector3(0, .38f, 3.05f), new Vector3(2.42f, .19f, 2.61f), Graphite);
        // Two visible flight crew, sized for the recessed deck. The shoulders carry rescue orange.
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * .59f;
            b.Box(
                new Vector3(x, .86f, 2.53f),
                new Vector3(.62f, .79f, .22f),
                Blue,
                Quaternion.Euler(-10, 0, 0)
            );
            b.Box(new Vector3(x, 1.14f, 2.51f), new Vector3(.43f, .30f, .22f), Graphite);
            b.Orb(new Vector3(x, .82f, 2.87f), new Vector3(.51f, .59f, .36f), Vermilion);
            b.Orb(new Vector3(x, 1.18f, 2.88f), new Vector3(.42f, .45f, .38f), Ivory);
            b.Orb(new Vector3(x, 1.21f, 2.99f), new Vector3(.386f, .19f, .23f), Blue);
            b.Beam(
                new Vector3(x - .18f, .99f, 3.02f),
                new Vector3(x + .09f, .67f, 3.03f),
                .056f,
                Graphite
            );
            b.Box(
                new Vector3(x, .71f, 3.93f),
                new Vector3(.88f, .18f, .48f),
                Blue,
                Quaternion.Euler(-14, 0, 0)
            );
            b.Box(
                new Vector3(x, .817f, 3.94f),
                new Vector3(.42f, .035f, .19f),
                SeaLight,
                Quaternion.Euler(-14, 0, 0)
            );
        }
        b.Box(new Vector3(0, .57f, 4.46f), new Vector3(1.83f, .26f, .43f), Graphite);
    }

    void AddOutrigger(FrontierArt.Batch b, int s)
    {
        var plan = new[]
        {
            new Vector2(s * 1.02f, -1.17f),
            new Vector2(s * 3.12f, -0.65f),
            new Vector2(s * 3.56f, 0.31f),
            new Vector2(s * 3.27f, 1.23f),
            new Vector2(s * 1.12f, 0.89f),
        };
        b.Add(
            Plate("Tapered rotor pylon", plan, 0.23f, 0.49f),
            Vector3.zero,
            Vector3.one,
            Vermilion
        );
        b.Beam(
            new Vector3(s * 1.31f, -0.77f, -0.75f),
            new Vector3(s * 3.21f, 0.18f, 0.08f),
            0.21f,
            Alloy
        );
        b.Beam(
            new Vector3(s * 1.41f, -0.55f, 0.92f),
            new Vector3(s * 3.13f, 0.17f, 0.5f),
            0.16f,
            Graphite
        );
        b.Cylinder(
            new Vector3(s * 2.50f, 0.34f, 0.28f),
            0.43f,
            0.58f,
            Graphite,
            Quaternion.Euler(0, 0, 90)
        );
        for (int k = 0; k < 3; k++)
            b.Box(
                new Vector3(s * (2.04f + k * 0.25f), 0.50f, -0.01f + k * 0.057f),
                new Vector3(0.075f, 0.033f, 0.95f),
                Ivory,
                Quaternion.Euler(0, s * 6, 0)
            );
    }

    void AddTail(FrontierArt.Batch b, int s)
    {
        var fair = new[]
        {
            new Vector4(0.25f, 0.26f, 0, -6.86f),
            new Vector4(0.40f, 0.44f, 0, -6.4f),
            new Vector4(0.48f, 0.46f, 0, -4.63f),
            new Vector4(0.39f, 0.3f, 0, -3.99f),
        };
        b.Add(
            Loft("Auxiliary jet jacket", fair, 16, 0.76f),
            new Vector3(s * 1.14f, 0.08f, 0),
            Vector3.one,
            Graphite
        );
        b.Cylinder(
            new Vector3(s * 1.14f, 0.07f, -6.75f),
            0.31f,
            0.31f,
            Alloy,
            Quaternion.Euler(90, 0, 0)
        );
        b.Cylinder(
            new Vector3(s * 1.14f, 0.07f, -6.918f),
            0.235f,
            0.051f,
            Blue,
            Quaternion.Euler(90, 0, 0)
        );
        b.Cylinder(
            new Vector3(s * 1.14f, 0.07f, -6.951f),
            0.145f,
            0.032f,
            SeaLight,
            Quaternion.Euler(90, 0, 0)
        );
        var fin = new[]
        {
            new Vector2(0, -3.70f),
            new Vector2(1.82f, -5.98f),
            new Vector2(2.00f, -6.94f),
            new Vector2(1.78f, -7.13f),
            new Vector2(0, -6.31f),
        };
        Quaternion tilt = Quaternion.Euler(0, 0, s * 68);
        b.Add(
            Plate("Canted stabiliser", fin, -0.08f, 0.08f),
            new Vector3(s * 1.0f, 0.55f, 0),
            Vector3.one,
            Ivory,
            s < 0 ? Quaternion.Euler(0, 0, 112) : tilt
        );
        for (int j = 0; j < 4; j++)
            b.Box(
                new Vector3(s * 1.45f, 0.38f, -5.68f + j * 0.24f),
                new Vector3(0.19f, 0.15f, 0.11f),
                Alloy
            );
    }

    void AddCabin(FrontierArt.Batch b, int s)
    {
        // Raised orange frame, four individually seated passenger windows and a recessed coupling pocket.
        b.Box(new Vector3(s * 1.72f, 0.11f, -1.47f), new Vector3(0.24f, 1.29f, 3.48f), Vermilion);
        b.Box(new Vector3(s * 1.87f, 0.31f, -1.45f), new Vector3(0.08f, 0.78f, 3.12f), Graphite);
        for (int j = 0; j < 4; j++)
        {
            float z = -2.60f + j * 0.77f;
            b.Box(new Vector3(s * 1.924f, 0.33f, z), new Vector3(0.054f, 0.56f, 0.63f), Canopy);
            b.Box(new Vector3(s * 1.955f, 0.13f, z), new Vector3(0.02f, 0.055f, 0.48f), Amber);
        }
        b.Box(new Vector3(s * 1.837f, -0.38f, -1.53f), new Vector3(0.06f, 0.12f, 2.75f), Ivory);
        b.Box(new Vector3(s * 1.56f, 0.40f, -4.45f), new Vector3(0.13f, 1.03f, 1.04f), Vermilion);
        b.Box(new Vector3(s * 1.635f, 0.40f, -4.45f), new Vector3(0.031f, 0.68f, 0.19f), Ivory);
        b.Box(new Vector3(s * 1.639f, 0.40f, -4.45f), new Vector3(0.033f, 0.19f, 0.68f), Ivory);
        // A raised, louvred heat exchanger sits aft of the door; the forward skin carries the unit identifier.
        b.Box(new Vector3(s * 1.45f, -.24f, -4.85f), new Vector3(.12f, .46f, .65f), Graphite);
        for (int vane = 0; vane < 5; vane++)
            b.Box(
                new Vector3(s * 1.52f, -.23f, -5.12f + vane * .12f),
                new Vector3(.09f, .32f, .051f),
                Alloy,
                Quaternion.Euler(15, 0, 0)
            );
    }

    public Transform Nacelle(Transform parent)
    {
        var b = new FrontierArt.Batch();
        var sleeve = new[]
        {
            new Vector2(1.20f, 0.29f),
            new Vector2(1.28f, 0.39f),
            new Vector2(1.47f, 0.36f),
            new Vector2(1.55f, 0.20f),
            new Vector2(1.53f, -0.18f),
            new Vector2(1.44f, -0.35f),
            new Vector2(1.29f, -0.33f),
            new Vector2(1.20f, -0.21f),
        };
        b.Add(Lathe("Aerodynamic lift duct", sleeve, 48), Vector3.zero, Vector3.one, Vermilion);
        b.Add(
            Lathe(
                "Inner compressor lip",
                new[]
                {
                    new Vector2(1.175f, 0.31f),
                    new Vector2(1.21f, 0.32f),
                    new Vector2(1.221f, 0.29f),
                    new Vector2(1.219f, -0.22f),
                    new Vector2(1.171f, -0.20f),
                },
                48
            ),
            Vector3.zero,
            Vector3.one,
            Graphite
        );
        for (int j = 0; j < 4; j++)
        {
            float a = (j * 90 + 45) * Mathf.Deg2Rad;
            Vector3 ray = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
            b.Beam(ray * 0.27f - Y * 0.15f, ray * 1.22f - Y * 0.25f, 0.085f, Alloy);
            b.Box(
                ray * 1.421f + Y * 0.375f,
                new Vector3(0.12f, 0.067f, 0.24f),
                Ivory,
                Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0)
            );
        }
        b.Cylinder(Y * -0.08f, 0.29f, 0.45f, Graphite);
        b.Cylinder(Y * -0.33f, 0.19f, 0.08f, SeaLight);
        return art.Render(parent, b, "Azimuth lift duct");
    }

    public Transform Fan(Transform parent)
    {
        var b = new FrontierArt.Batch();
        var blade = Plate(
            "Swept compressor vane",
            new[]
            {
                new Vector2(0.16f, -0.035f),
                new Vector2(0.67f, -0.04f),
                new Vector2(1.15f, -0.28f),
                new Vector2(1.16f, -0.05f),
                new Vector2(0.51f, 0.18f),
                new Vector2(0.16f, 0.12f),
            },
            -0.021f,
            0.026f
        );
        for (int j = 0; j < 9; j++)
            b.Add(blade, Y * 0.065f, Vector3.one, Alloy, Quaternion.Euler(0, 40 * j, 0));
        b.Orb(Y * 0.11f, new Vector3(0.52f, 0.31f, 0.52f), Ivory);
        return art.Render(parent, b, "Compressor impeller");
    }

    public Transform CouplingArm(Transform parent)
    {
        var b = new FrontierArt.Batch();
        b.Cylinder(Vector3.zero, 0.23f, 0.57f, Graphite, Quaternion.Euler(90, 0, 0));
        for (int j = -1; j <= 1; j += 2)
        {
            b.Beam(
                new Vector3(0, 0, j * 0.17f),
                new Vector3(-1.60f, -0.25f, j * 0.12f),
                0.105f,
                Ivory
            );
            b.Beam(
                new Vector3(-0.19f, 0.20f, j * 0.13f),
                new Vector3(-1.16f, -0.17f, j * 0.13f),
                0.088f,
                Vermilion
            );
        }
        b.Cylinder(new Vector3(-1.57f, -0.24f, 0), 0.18f, 0.32f, Alloy, Quaternion.Euler(90, 0, 0));
        b.Cylinder(
            new Vector3(-0.66f, 0.03f, 0),
            0.23f,
            0.35f,
            Graphite,
            Quaternion.Euler(90, 0, 0)
        );
        return art.Render(parent, b, "Auxiliary umbilical boom");
    }

    public Transform Plug(Transform parent)
    {
        var b = new FrontierArt.Batch();
        b.Cylinder(Vector3.zero, 0.21f, 0.40f, Graphite);
        b.Cylinder(Y * 0.12f, 0.24f, 0.13f, Vermilion);
        b.Cylinder(-Y * 0.22f, 0.17f, 0.075f, SeaLight);
        return art.Render(parent, b, "Magnetic power coupling");
    }

    public Transform Gate(Transform parent, bool standby)
    {
        // Breaks in the illuminated arc preserve the horizon and ship silhouette during approach.
        // The operating radius is applied at runtime. The pods face the entry side of the corridor.
        var b = new FrontierArt.Batch();
        int emit = standby ? Alloy : SeaLight;
        const float radius = 36;
        for (int pod = 0; pod < 4; pod++)
        {
            float center = 45 + 90 * pod;
            Vector3 radial = Dial(center),
                tangent = Dial(center + 90);
            Vector3 at = radial * radius;
            var orientation = Quaternion.LookRotation(Z, radial);
            b.Add(
                ProductionGeometry.PressureHull,
                at,
                new Vector3(1.4f, 2.6f, 1.35f),
                Graphite,
                orientation
            );
            b.Box(at + radial * 0.65f, new Vector3(1.64f, 0.91f, 1.38f), Vermilion, orientation);
            b.Box(
                at - Z * 0.69f + radial * 0.65f,
                new Vector3(1.05f, 0.30f, 0.11f),
                standby ? Ivory : Amber,
                orientation
            );
            b.Cylinder(
                at + radial * 1.41f,
                0.24f,
                1.07f,
                Alloy,
                Quaternion.FromToRotation(Y, radial)
            );
            b.Orb(at + radial * 1.95f, new Vector3(0.36f, 0.36f, 0.36f), emit);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 anchor = at + tangent * sign * 0.53f;
                b.Beam(
                    anchor - Z * 0.72f,
                    at + radial * 1.93f + tangent * sign * 2 - Z * 0.68f,
                    0.26f,
                    Ivory
                );
                b.Beam(
                    at + radial * 1.93f + tangent * sign * 2 - Z * 0.69f,
                    at + radial * 2.88f + tangent * sign * 3 - Z * 0.68f,
                    0.20f,
                    emit
                );
                for (int i = 0; i < 4; i++)
                {
                    Vector3 a = Dial(center + sign * (1.75f + i * 4.2f)) * radius;
                    Vector3 c = Dial(center + sign * (5.28f + i * 4.2f)) * radius;
                    b.Beam(a, c, standby ? 0.18f : 0.33f, emit);
                }
            }
        }
        Transform gate = art.Render(
            parent,
            b,
            standby ? "Outer approach repeaters" : "Active approach repeaters"
        );
        foreach (var renderer in gate.GetComponentsInChildren<Renderer>())
        {
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
        return gate;
    }

    public Transform DockLights(Transform parent)
    {
        var b = new FrontierArt.Batch();
        for (int s = -1; s <= 1; s += 2)
        for (int i = 0; i < 3; i++)
        {
            float x = s * (2.60f + i * 0.35f),
                z = 1.6f - i * 3.25f;
            Vector3 tip = new Vector3(x, -0.85f, z);
            b.Beam(tip, tip + new Vector3(s * 0.7f, 0, -1.20f), 0.15f, SeaLight);
            b.Beam(tip, tip + new Vector3(-s * 0.36f, 0, -0.73f), 0.14f, SeaLight);
            b.Orb(tip + Y * 0.24f, Vector3.one * 0.30f, Amber);
        }
        return art.Render(parent, b, "Port docking lane");
    }

    public Transform PortSignals(Transform parent)
    {
        var b = new FrontierArt.Batch();
        for (int s = -1; s <= 1; s += 2)
        for (int j = 0; j < 3; j++)
        {
            Vector3 at = new Vector3(s * (9 + j * 1.5f), 0, -2 - j * 8);
            b.Cylinder(at, 0.49f, 0.20f, Graphite);
            b.Beam(at, at + Y * 0.97f, 0.16f, Vermilion);
            b.Orb(at + Y * 1.04f, new Vector3(0.46f, 0.25f, 0.46f), SeaLight);
        }
        return art.Render(parent, b, "Dawnport arrival lane");
    }

    public Transform RunningLights(Transform parent)
    {
        var b = new FrontierArt.Batch();
        b.Orb(new Vector3(-4.73f, 0.55f, 0.28f), new Vector3(0.22f, 0.22f, 0.42f), Amber);
        b.Orb(new Vector3(4.73f, 0.55f, 0.28f), new Vector3(0.22f, 0.22f, 0.42f), SeaLight);
        b.Orb(new Vector3(0, 1.54f, -3.43f), new Vector3(0.22f, 0.105f, 0.22f), Amber);
        return art.Render(parent, b, "Navigation lamps");
    }

    static Vector3 Dial(float degrees)
    {
        float a = degrees * Mathf.Deg2Rad;
        return new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
    }

    static Vector3 Section(Vector4 station, float angle, float shape)
    {
        float sin = Mathf.Sin(angle),
            cos = Mathf.Cos(angle);
        return new Vector3(
            station.x * Mathf.Sign(sin) * Mathf.Pow(Mathf.Abs(sin), shape),
            station.z + station.y * Mathf.Sign(cos) * Mathf.Pow(Mathf.Abs(cos), shape),
            station.w
        );
    }

    Mesh Loft(string name, Vector4[] stations, int sides, float shape) =>
        Grid(
            name,
            stations.Length,
            sides,
            false,
            false,
            (v, u) => Section(stations[v], 2 * Mathf.PI * u / sides, shape)
        );

    Mesh Lathe(string name, Vector2[] profile, int sides) =>
        Grid(
            name,
            profile.Length,
            sides,
            true,
            true,
            (v, u) =>
            {
                float theta = u * 2 * Mathf.PI / sides;
                return new Vector3(
                    Mathf.Cos(theta) * profile[v].x,
                    profile[v].y,
                    Mathf.Sin(theta) * profile[v].x
                );
            }
        );

    // Seam vertices share analytic neighbours for shading and have separately unwrapped UVs.
    Mesh Grid(
        string name,
        int rows,
        int sides,
        bool closesProfile,
        bool reverse,
        Func<int, int, Vector3> sample
    )
    {
        int height = closesProfile ? rows + 1 : rows;
        var verts = new Vector3[height * (sides + 1)];
        var normals = new Vector3[verts.Length];
        var uv = new Vector2[verts.Length];
        var triangles = new List<int>((height - 1) * sides * 6);
        for (int v = 0; v < height; v++)
        for (int u = 0; u <= sides; u++)
        {
            int row = v % rows,
                col = u % sides,
                i = v * (sides + 1) + u;
            int previous = closesProfile ? (row + rows - 1) % rows : Mathf.Max(0, row - 1);
            int next = closesProfile ? (row + 1) % rows : Mathf.Min(rows - 1, row + 1);
            verts[i] = sample(row, col);
            Vector3 along = sample(next, col) - sample(previous, col);
            Vector3 across =
                sample(row, (col + 1) % sides) - sample(row, (col + sides - 1) % sides);
            normals[i] = (
                reverse ? Vector3.Cross(across, along) : Vector3.Cross(along, across)
            ).normalized;
            uv[i] = new Vector2((float)u / sides, (float)v / (height - 1));
            if (v == height - 1 || u == sides)
                continue;
            int right = i + 1,
                above = i + sides + 1;
            if (reverse)
            {
                triangles.Add(i);
                triangles.Add(right);
                triangles.Add(above);
                triangles.Add(right);
                triangles.Add(above + 1);
                triangles.Add(above);
            }
            else
            {
                triangles.Add(i);
                triangles.Add(above);
                triangles.Add(right);
                triangles.Add(right);
                triangles.Add(above);
                triangles.Add(above + 1);
            }
        }
        return Own(name, verts, normals, uv, triangles);
    }

    Mesh Plate(string name, Vector2[] outline, float low, float high)
    {
        // Convex plate with a lower bevel, flat faces and separate face normals.
        Vector2 center = Vector2.zero;
        foreach (var pt in outline)
            center += pt;
        center /= outline.Length;
        var vertices = new List<Vector3>();
        var normals = new List<Vector3>();
        var uv = new List<Vector2>();
        var tris = new List<int>();
        Vector3 Point(int i, float y)
        {
            Vector2 p = Vector2.Lerp(center, outline[i], y == low ? 0.93f : 1);
            return new Vector3(p.x, y, p.y);
        }
        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 toward)
        {
            if (Vector3.Dot(Vector3.Cross(b - a, c - a), toward) < 0)
            {
                var t = b;
                b = c;
                c = t;
            }
            Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
            int first = vertices.Count;
            foreach (var p in new[] { a, b, c })
            {
                vertices.Add(p);
                normals.Add(normal);
                uv.Add(new Vector2(p.x, p.z));
            }
            tris.Add(first);
            tris.Add(first + 1);
            tris.Add(first + 2);
        }
        for (int i = 0; i < outline.Length; i++)
        {
            int j = (i + 1) % outline.Length;
            Vector3 a = Point(i, low),
                b = Point(j, low),
                c = Point(j, high),
                d = Point(i, high);
            Vector3 toward = (a + b) * 0.5f - new Vector3(center.x, low, center.y);
            Face(a, b, c, toward);
            Face(a, c, d, toward);
            Face(new Vector3(center.x, high, center.y), d, c, Y);
            Face(new Vector3(center.x, low, center.y), a, b, -Y);
        }
        return Own(name, vertices.ToArray(), normals.ToArray(), uv.ToArray(), tris);
    }

    Mesh Own(string name, Vector3[] positions, Vector3[] normals, Vector2[] uv, List<int> triangles)
    {
        var mesh = new Mesh
        {
            name = name,
            vertices = positions,
            normals = normals,
            uv = uv,
        };
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateBounds();
        sources.Add(mesh);
        return mesh;
    }

    public void Dispose()
    {
        foreach (var mesh in sources)
            UnityEngine.Object.Destroy(mesh);
        UnityEngine.Object.Destroy(hullPaint);
        art.Dispose();
    }
}
