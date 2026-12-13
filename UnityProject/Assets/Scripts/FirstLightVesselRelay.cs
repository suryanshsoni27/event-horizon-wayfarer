using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static FirstLightVesselGeometry;
using F = RoverMesh.Finish;
using Object = UnityEngine.Object;

// Spindle receives the same transform as its navigational targets. Sentries and boulders are
// distinct physical objects around an intentionally unobstructed three-leg flight corridor.
internal sealed class FirstLightVesselRelay : IDisposable
{
    internal static readonly Vector3[] GateOffsets =
    {
        new Vector3(-28, 9, -365),
        new Vector3(24, -5, -226),
        new Vector3(-12, 8, -95),
    };
    readonly Transform root,
        radar,
        tug,
        moonlet;
    readonly Renderer[] gateLamps = new Renderer[3];
    readonly List<Object> resources = new List<Object>();
    readonly List<Vector4> solids = new List<Vector4>(68);
    readonly MaterialPropertyBlock lamps = new MaterialPropertyBlock();
    readonly Material coating;
    int litGate = -1;
    static readonly Quaternion Upright = Quaternion.Euler(90, 0, 0);
    static readonly F flashing = new F(new Color32(255, 172, 83, 255), .12f, .56f, 3.25f, 1),
        solarCell = new F(new Color32(48, 89, 117, 255), .31f, .76f),
        sail = new F(new Color32(171, 166, 131, 255), .53f, .60f);

    static Vector3 Rad(float degrees) =>
        new Vector3(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad), 0);

    T Own<T>(T v)
        where T : Object
    {
        resources.Add(v);
        return v;
    }

    Transform Mount(Transform p, string name, RoverMesh b)
    {
        var node = FirstLightVessel.Node(p, name);
        FirstLightVessel.Draw(node, Own(b.FinishMesh(name)), coating);
        return node;
    }

    public FirstLightVesselRelay(Material coach, int quality)
    {
        coating = coach;
        root = FirstLightVessel.Node(null, "SPINDLE / Pelagos orbital relay and approach");
        BuildStation();
        radar = BuildDish();
        tug = BuildTug();
        BuildGates();
        BuildDebris(quality);
        moonlet = FirstLightVessel.Node(root, "Spindle shepherd / cratered moonlet");
        var moonRock = Own(new Material(Shader.Find("Orbit/Asteroid")));
        moonRock.SetTexture("_Rock", Resources.Load<Texture2D>("Surfaces/rock_diff"));
        moonRock.SetTexture("_RockNormal", Resources.Load<Texture2D>("Surfaces/rock_normal"));
        FirstLightVessel.Draw(moonlet, Own(FirstLightVesselMoon.Build()), moonRock);
        moonlet.localPosition = P(-104, 63, 318);
        moonlet.localScale = Vector3.one * 39f;
        solids.Add(new Vector4(-104, 63, 318, 38.5f));
        root.gameObject.SetActive(false);
    }

    static void Tube(
        RoverMesh b,
        Vector3 p,
        float length,
        float radius,
        F paint,
        Quaternion direction
    )
    {
        var profile = new[]
        {
            R(.03f, 0),
            R(radius * .77f, 0.075f * length),
            R(radius, .15f * length),
            R(radius, .85f * length),
            R(radius * .78f, .94f * length),
            R(.04f, length),
        };
        b.Turned(p, profile, 22, paint, direction);
    }

    void BuildStation()
    {
        var b = new RoverMesh();
        Vector3 center = P(0, 0, 32f);
        b.Turned(
            center,
            new[]
            {
                R(12.8f, -2.5f),
                R(14.19f, -3.43f),
                R(16.85f, -3.47f),
                R(18.04f, -2.22f),
                R(18.04f, 2.38f),
                R(16.82f, 3.57f),
                R(14.20f, 3.49f),
                R(12.85f, 2.53f),
                R(12.80f, -2.50f),
            },
            72,
            ivory,
            Upright
        );
        b.Turned(
            center,
            new[] { R(17.93f, -1.08f), R(18.21f, -.91f), R(18.21f, .79f), R(17.98f, .90f) },
            72,
            teal,
            Upright
        );
        for (int j = 0; j < 30; j++)
        {
            float a = j * 12;
            Vector3 r = Rad(a),
                t = Rad(a + 90);
            var at = center + r * 15.49f - Z * 3.50f;
            var angle = Quaternion.AngleAxis(a, Z);
            b.Box(at, P(1.88f, .83f, .15f), dark, angle);
            for (int w = 0; w < 3; w++)
                b.Box(
                    at + t * (w - 1) * .23f - Z * .095f,
                    P(1.29f, .121f, .052f),
                    j % 4 == 0 ? lamp : blue,
                    angle
                );
            b.Bar(center + r * 17.95f - Z * 2.04f, center + r * 17.95f + Z * 2.10f, .088f, rib, 7);
            if (j % 2 == 0)
                solids.Add(new Vector4(at.x, at.y, 32, 2.51f));
        }
        foreach (int side in new[] { -1, 1 })
        {
            // Two triangulated transfer booms hold the solar fields clear of the pressure torus.
            var baseAt = center + X * side * 15;
            for (int k = 0; k < 7; k++)
            {
                float x = k * 3.05f;
                foreach (int zSide in new[] { -1, 1 })
                {
                    Vector3 a = baseAt + P(side * x, -.71f, zSide * .82f),
                        c = baseAt + P(side * (x + 3.05f), .71f, zSide * .82f);
                    b.Bar(a, c, .115f, steel);
                    b.Bar(a + Y * 1.42f, c - Y * 1.42f, .115f, steel);
                    b.Bar(a, c - Y * 1.42f, .148f, rib);
                    b.Bar(a + Y * 1.42f, c, .148f, rib);
                }
            }
            for (int wing = 0; wing < 2; wing++)
            {
                float x = side * (27.4f + wing * 11.2f);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var mid = center + P(x, sign * 6.39f, 1.03f);
                    b.Box(mid, P(10.33f, 10.92f, .31f), sail);
                    for (int col = 0; col < 5; col++)
                    for (int row = 0; row < 8; row++)
                    {
                        var q = mid + P((col - 2) * 2.01f, (row - 3.5f) * 1.33f, -.20f);
                        b.Box(q, P(1.94f, 1.27f, .12f), solarCell);
                        if ((row & 1) == 0)
                            b.Box(q - Z * .071f, P(.025f, 1.18f, .018f), steel);
                    }
                }
            }
            var p = P(side * 8.5f, -2, 7.5f);
            Tube(b, p, 20.45f, 1.36f, ivory, Upright);
            for (int j = 0; j < 5; j++)
            {
                float z = 2.9f + j * 3.95f;
                b.Turned(p, new[] { R(1.40f, z), R(1.40f, z + .24f) }, 22, rib, Upright);
                b.Box(p + P(-side * .98f, 1.1f, z), P(.36f, .17f, .42f), blue);
            }
            b.Box(P(side * 8.5f, -.48f, 8.29f), P(.68f, .72f, 1.37f), rust);
            b.Box(P(side * 8.5f, -.47f, 7.59f), P(.47f, .47f, .07f), lamp);
            b.Bar(P(side * 8.5f, -2, 12.3f), P(side * 14f, -7.85f, 30.0f), .36f, rib);
            b.Bar(P(side * 8.5f, -2, 18.2f), P(side * 13.2f, 7.85f, 31.8f), .29f, steel);
        }
        // Four cylindrical stores and their webbed restraint belts break the station's silhouette.
        foreach (int x in new[] { -1, 1 })
        foreach (int row in new[] { 0, 1 })
        {
            var p = center + P(x * 6.5f, -17.9f - row * 3.28f, -3.1f);
            Tube(b, p, 10.8f, 1.56f, row == 0 ? rust : ivory, Upright);
            for (int j = 0; j < 3; j++)
                b.Turned(
                    p,
                    new[] { R(1.58f, 2.3f + j * 2.67f), R(1.58f, 2.53f + j * 2.67f) },
                    20,
                    steel,
                    Upright
                );
            b.Bar(p + P(0, .36f, 1.95f), center + P(x * 7.4f, -12.6f, .01f), .22f, rib);
        }
        b.Box(center + P(0, 16.2f, -3.66f), P(11.6f, 3.16f, .52f), rib);
        b.Mark(center + P(0, 16.2f, -3.94f), -X * 5.52f, Y * 1.40f, 0, 2, screen);
        b.Bar(center + P(-1.80f, 17.14f, .2f), center + P(0, 23.82f, .2f), .24f, rib);
        b.Bar(center + P(1.80f, 17.14f, .2f), center + P(0, 23.82f, .2f), .24f, rib);
        Mount(root, "Occupied pressure torus, photovoltaic wings and transfer docks", b);
    }

    Transform BuildDish()
    {
        var b = new RoverMesh();
        b.Turned(
            Vector3.zero,
            new[]
            {
                R(.11f, -.4f),
                R(1.2f, -.26f),
                R(2.4f, .08f),
                R(4.2f, .99f),
                R(4.22f, 1.15f),
                R(2.43f, .33f),
                R(1.2f, .02f),
                R(.10f, -.04f),
            },
            36,
            ivory,
            Quaternion.identity
        );
        for (int j = 0; j < 8; j++)
        {
            float a = j * Mathf.PI / 4;
            var r = P(Mathf.Cos(a), 0, Mathf.Sin(a));
            b.Bar(r * 3.97f + Y * .92f, Y * 2.81f, .05f, steel);
            b.Bar(r * 4.09f + Y * .97f, Y * .03f, .075f, rib);
        }
        b.Oval(Y * 2.84f, P(.48f, .49f, .51f), gold);
        var t = Mount(root, "Tracking high-gain antenna", b);
        t.localPosition = P(0, 23.8f, 32);
        return t;
    }

    Transform BuildTug()
    {
        var b = new RoverMesh();
        b.Shell(
            new[]
            {
                new Vector4(.63f, -.48f, .46f, -2.42f),
                new Vector4(.93f, -.56f, .83f, -1.05f),
                new Vector4(.83f, -.46f, .88f, 1.08f),
                new Vector4(.36f, -.21f, .45f, 2.27f),
            },
            rust
        );
        b.Box(P(0, .67f, .87f), P(1.53f, .53f, 1.09f), rib);
        b.Box(P(0, .73f, 1.42f), P(1.16f, .26f, .05f), blue);
        for (int s = -1; s <= 1; s += 2)
        {
            b.Bar(P(s * 1.17f, -.17f, -1.92f), P(s * 1.17f, -.17f, 1.41f), .34f, ivory, 12);
            b.Lens(P(s * 1.17f, -.17f, -1.93f), -Z, .28f, blue, 12);
        }
        return Mount(root, "Spindle maintenance tender / orbital traffic", b);
    }

    void BuildGates()
    {
        for (int i = 0; i < 3; i++)
        {
            var p = FirstLightVessel.Node(root, "Spindle / approach sensor 0" + (i + 1));
            p.localPosition = GateOffsets[i];
            var b = new RoverMesh();
            var lightMesh = new RoverMesh();
            for (int arm = 0; arm < 4; arm++)
            {
                float ang = 45 + arm * 90;
                Vector3 r = Rad(ang),
                    t = Rad(ang + 90);
                var instrument = r * 18.85f;
                var rotation = Quaternion.AngleAxis(ang, Z);
                b.Box(instrument, P(3.05f, 2.30f, 1.54f), rib, rotation);
                b.Box(instrument - Z * .83f, P(2.69f, 1.88f, .19f), ivory, rotation);
                b.Box(instrument - Z * .96f, P(1.82f, .89f, .17f), dark, rotation);
                lightMesh.Box(instrument - Z * 1.07f, P(1.60f, .52f, .10f), flashing, rotation);
                for (int j = 0; j < 7; j++)
                {
                    float phase = ang - 25 + j * 7.12f;
                    Vector3 a = Rad(phase),
                        c = Rad(phase + 7.12f);
                    b.Bar(a * 18.0f, c * 18.0f, .13f, steel);
                    b.Bar(a * 19.20f + Z * .62f, c * 19.20f + Z * .62f, .11f, steel);
                    b.Bar(a * 18.0f, c * 19.20f + Z * .62f, .082f, rib);
                    if (j % 2 == 0)
                        lightMesh.Bar(
                            a * 17.67f - Z * .10f,
                            c * 17.67f - Z * .10f,
                            .105f,
                            flashing,
                            8
                        );
                }
                float q = arm % 2 == 0 ? 2.41f : 1.49f;
                b.Bar(instrument + t * q, instrument + t * (q + .71f) + r * .49f, .12f, rust);
                solids.Add(
                    new Vector4(
                        p.localPosition.x + instrument.x,
                        p.localPosition.y + instrument.y,
                        p.localPosition.z,
                        1.34f
                    )
                );
            }
            b.Box(P(0, 21.8f, .2f), P(7.80f, 2.58f, .49f), rib);
            b.Mark(P(0, 21.8f, -.065f), -X * 3.72f, Y * 1.12f, i + 1, 2, screen);
            Mount(p, "Independent sensor stations", b);
            gateLamps[i] = Mount(p, "Acquisition lamps", lightMesh).GetComponent<Renderer>();
        }
    }

    void BuildDebris(int quality)
    {
        var template = Resources.Load<GameObject>("FieldGeology/granite_lod1");
        var stone = template.GetComponentInChildren<MeshFilter>().sharedMesh;
        var m = Own(new Material(Shader.Find("Universal Render Pipeline/Lit")));
        m.SetTexture("_BaseMap", Resources.Load<Texture2D>("FieldGeology/granite_diff"));
        m.SetTexture("_BumpMap", Resources.Load<Texture2D>("FieldGeology/granite_nor_gl"));
        m.EnableKeyword("_NORMALMAP");
        m.SetFloat("_Smoothness", .27f);
        m.SetColor("_BaseColor", new Color(.64f, .65f, .61f));
        var pieces = new List<CombineInstance>();
        var rng = new System.Random(2381);
        float Next() => (float)rng.NextDouble();
        float baseRadius = Mathf.Max(.1f, stone.bounds.extents.magnitude);
        for (int i = 0; i < 24; i++)
        {
            var course = GateOffsets[i % 3];
            float a = Next() * Mathf.PI * 2,
                range = Mathf.Lerp(48, 115, Next());
            var at =
                course
                + P(Mathf.Cos(a) * range, Mathf.Sin(a) * range * .81f, Mathf.Lerp(-38, 33, Next()));
            float size = Mathf.Lerp(2.0f, 8.0f, Next());
            var scale =
                P(size * (.80f + Next() * .4f), size * (.65f + Next() * .42f), size) / baseRadius;
            var rotation = Quaternion.Euler(Next() * 320, Next() * 320, Next() * 320);
            {
                var trs = Matrix4x4.TRS(
                    at - rotation * Vector3.Scale(stone.bounds.center, scale),
                    rotation,
                    scale
                );
                pieces.Add(new CombineInstance { mesh = stone, transform = trs });
                solids.Add(new Vector4(at.x, at.y, at.z, size * .65f));
            }
        }
        var mesh = Own(
            new Mesh
            {
                name = "Scanned stone / outer transfer debris",
                indexFormat = IndexFormat.UInt32,
            }
        );
        mesh.CombineMeshes(pieces.ToArray());
        mesh.RecalculateBounds();
        var renderer = FirstLightVessel.Draw(
            FirstLightVessel.Node(root, "Transfer debris field"),
            mesh,
            m
        );
        renderer.shadowCastingMode = quality > 0 ? ShadowCastingMode.On : ShadowCastingMode.Off;
    }

    public void Place(Vector3 origin, Quaternion rotation, bool visible, int active)
    {
        root.SetPositionAndRotation(origin, rotation);
        if (root.gameObject.activeSelf != visible)
            root.gameObject.SetActive(visible);
        if (litGate == active)
            return;
        litGate = active;
        for (int i = 0; i < 3; i++)
        {
            lamps.SetFloat(
                "_Brake",
                i == active ? 1
                    : i < active ? .035f
                    : .19f
            );
            gateLamps[i].SetPropertyBlock(lamps);
        }
    }

    public void Tick(float time, float dt)
    {
        moonlet.localRotation = Quaternion.Euler(7, time * .39f, 13);
        radar.localRotation = Quaternion.Euler(-53, Mathf.Sin(time * .13f) * 43, 19);
        float phase = time * .067f;
        tug.localPosition = P(
            25 * Mathf.Sin(phase) - 21,
            4.4f + Mathf.Sin(phase * 1.52f) * 5.7f,
            28 + 29 * Mathf.Cos(phase)
        );
        tug.localRotation = Quaternion.LookRotation(
            P(25 * Mathf.Cos(phase), 8.66f * Mathf.Cos(phase * 1.52f), -29 * Mathf.Sin(phase))
        );
    }

    public bool Sweep(
        Vector3 worldFrom,
        Vector3 worldTo,
        float radius,
        out Vector3 hit,
        out Vector3 normal
    )
    {
        var a = root.InverseTransformPoint(worldFrom);
        var d = root.InverseTransformPoint(worldTo) - a;
        float d2 = d.sqrMagnitude,
            earliest = 2;
        Vector3 contact = default,
            n = default;
        foreach (var s in solids)
        {
            Vector3 center = P(s.x, s.y, s.z),
                offset = a - center;
            float r = s.w + radius;
            float cc = offset.sqrMagnitude - r * r,
                t = 0;
            if (cc > 0)
            {
                if (d2 < .000001f)
                    continue;
                float b = Vector3.Dot(offset, d),
                    disc = b * b - d2 * cc;
                if (disc < 0 || b >= 0)
                    continue;
                t = (-b - Mathf.Sqrt(disc)) / d2;
                if (t < 0 || t > 1)
                    continue;
            }
            if (t >= earliest)
                continue;
            earliest = t;
            n = (a + d * t - center).normalized;
            if (n.sqrMagnitude < .5f)
                n = d2 > .00001f ? -d.normalized : Y;
            contact = center + n * (r + .035f);
        }
        hit = earliest <= 1 ? root.TransformPoint(contact) : worldTo;
        normal = earliest <= 1 ? root.TransformDirection(n) : Vector3.zero;
        return earliest <= 1;
    }

    public void Dispose()
    {
        if (root != null)
            Object.Destroy(root.gameObject);
        foreach (var obj in resources)
            if (obj != null)
                Object.Destroy(obj);
        resources.Clear();
    }
}
