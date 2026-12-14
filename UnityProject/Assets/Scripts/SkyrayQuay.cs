using System.Collections.Generic;
using UnityEngine;
using F = RoverMesh.Finish;
using M = MotorPanels;

internal sealed partial class CoastViaduct
{
    // Each pier has a loop for the goods carriers, a pedestrian boardwalk and a
    // service strip. All positions are local to the pier, including collisions.
    sealed class Arcade
    {
        public Transform pier,
            carrier;
        public int id;
        public float coffee,
            goodsArc,
            goodsSpeed;
        public readonly List<Bounds> fixtures = new List<Bounds>();
    }

    sealed class StreetCast
    {
        public Arcade stage;
        public readonly float[] offsets = new float[8];
        public readonly DawnportCrowd.Rig[] visitors = new DawnportCrowd.Rig[8];
    }

    internal int ActiveQuayVisitors { get; private set; }
    internal int MovingQuayCarriers { get; private set; }

    readonly List<Arcade> arcades = new List<Arcade>();
    readonly StreetCast[] performers = { new(), new(), new() };
    readonly Arcade[] nearestPiers = new Arcade[3];
    readonly float[] pierDistance = new float[3];
    static readonly string[] vendors =
    {
        "MICA   /   TEA",
        "LOW TIDE",
        "PEARL   /   03",
        "DRIFT",
        "JUNO   /   ICE",
        "GOOD CURRENT",
        "SALT   /   AIR",
        "KELP CLUB",
    };
    static readonly F[] marketDyes =
    {
        M.Coat(0xbd5025, 0.04f, 0.41f),
        M.Coat(0x17838b, 0.08f, 0.37f),
        M.Coat(0xda9b35, 0.03f, 0.32f),
        M.Coat(0x47698f, 0.07f, 0.35f),
    };
    static readonly F linen = M.Coat(0xe9dabc, 0.02f, 0.32f),
        teak = M.Coat(0x985c32, 0.02f, 0.28f);

    internal void BuildQuayLife(Transform parent, int block, int side)
    {
        var a = new Arcade { pier = parent, id = block + (side < 0 ? 4 : 0) };
        a.coffee = (a.id % 2 == 0 ? 1 : -1) * (a.id % 3 == 0 ? 18 : 6);
        a.goodsArc = a.id * 32.72f;
        a.goodsSpeed = 2.63f + 0.22f * (a.id % 3);
        arcades.Add(a);
        var streets = new RoverMesh();
        var stalls = new RoverMesh();
        var tint = marketDyes[(block + (side > 0 ? 2 : 0)) % 4];
        // The carrier lane is set off with brass rivets and flush blue marker lights.
        foreach (float z in new[] { 1.45f, 3.91f })
        {
            streets.Box(V(0, 0.011f, z), V(71.8f, 0.021f, 0.073f), bronze);
            for (int j = -4; j <= 4; j++)
                streets.Box(V(j * 8, 0.025f, z), V(0.44f, 0.03f, 0.095f), blue);
        }
        for (int j = -8; j <= 8; j++)
            streets.Box(V(j * 4, 0.012f, 2.68f), V(1.33f, 0.018f, 0.057f), linen);
        // Alternating trees and gathering spaces, with clearance
        // to the waterfront kept open even when the café is busiest.
        for (int j = 0; j < 6; j++)
        {
            float x = j * 12 - 30;
            if (x == a.coffee)
            {
                Counter(a, stalls, tint);
                continue;
            }
            if ((j + a.id) % 2 == 0)
            {
                var p = V(x, 0, 9.37f);
                a.fixtures.Add(new Bounds(p + Y * 0.34f, V(4.65f, 0.71f, 2.58f)));
                a.fixtures.Add(new Bounds(p + Y * 2.9f, V(0.96f, 5.8f, 0.94f)));
                streets.Box(p + Y * 0.23f, V(4.49f, 0.51f, 2.45f), wall);
                streets.Box(p + Y * 0.51f, V(4.64f, 0.12f, 2.55f), beam);
                streets.Box(p + Y * 0.59f, V(4.36f, 0.072f, 2.22f), rind);
                float phase = a.id * 1.49f + j * 0.77f;
                FanPalm(streets, p + Y * 0.6f, 5.94f + Mathf.Sin(phase) * 1.25f, phase);
                for (int f = 0; f < 8; f++)
                {
                    var sprout =
                        p
                        + V(
                            (f < 4 ? -1 : 1) * (0.64f + 0.39f * (f % 4)),
                            0.58f,
                            Mathf.Sin(phase + f * 3.81f) * 0.61f
                        );
                    for (int k = 0; k < 8; k++)
                    {
                        var rot = Quaternion.AngleAxis(k * 137.5f + f * 63, Y);
                        var u = rot * X * 0.086f;
                        var p1 =
                            sprout
                            + rot * Z * 0.26f
                            + Y * (0.54f + Mathf.Sin(phase + k + f) * 0.17f);
                        var p2 = p1 + rot * Z * 0.32f + Y * (0.31f - k * 0.05f);
                        streets.Face(sprout, p1 - u, p2, p1 + u, Y, leaf[(k + f) % 3]);
                        streets.Face(sprout, p1 - u, p2, p1 + u, -Y, leaf[k % 3]);
                    }
                }
                for (int r = 0; r < 5; r++)
                    streets.Box(p + V(0, 0.47f, -1.34f - r * 0.108f), V(4.49f, 0.08f, 0.10f), teak);
                for (int r = -1; r <= 1; r++)
                    streets.Bar(
                        p + V(r * 1.83f, 0, -1.08f),
                        p + V(r * 1.83f, 0.44f, -1.65f),
                        0.057f,
                        beam
                    );
            }
            else
            {
                var p = V(x, 0, 9.62f);
                a.fixtures.Add(new Bounds(p + Y * 0.54f, V(3.75f, 1.17f, 2.49f)));
                Canopy(stalls, p, tint, a.id + j);
            }
        }
        for (int j = 0; j < 4; j++)
        {
            var at = V(-31.3f + 20.5f * j, 0, 7.2f);
            a.fixtures.Add(new Bounds(at + Y * 2.22f, V(0.15f, 4.44f, 0.15f)));
            streets.Bar(at, at + Y * 3.47f, 0.061f, beam);
            streets.Bar(at + Y * 3.31f, at + Y * 4.67f, 0.045f, M.Satin);
            streets.Bar(at + Y * 3.31f, at + V(0, 4.41f, -1.02f), 0.057f, beam);
            streets.Box(at + V(0, 4.43f, -0.72f), V(0.26f, 0.12f, 1.52f), beam);
            streets.Box(at + V(0, 4.36f, -0.94f), V(0.18f, 0.045f, 0.94f), M.White);
            streets.Box(at + V(0.34f, 3.38f, 0), V(0.52f, 1.41f, 0.04f), tint);
            for (int s = 0; s < 3; s++)
                streets.Box(
                    at + V(0.34f, 2.97f + 0.15f * s, -0.028f),
                    V(0.52f, 0.05f, 0.02f),
                    linen
                );
        }
        // Short salt-tolerant hedges catch spray along the channel. The gaps
        // align with the ends of the carrier route and pedestrian crossings.
        for (int station = -3; station <= 3; station++)
        {
            if ((station + a.id) % 4 == 0)
                continue;
            var baseP = V(station * 8.4f, 0, 1.35f);
            a.fixtures.Add(new Bounds(baseP + Y * 0.29f, V(4.52f, 0.58f, 0.31f)));
            streets.Box(baseP + Y * 0.255f, V(4.51f, 0.51f, 0.287f), beam);
            streets.Box(baseP + Y * 0.52f, V(4.58f, 0.047f, 0.309f), bronze);
            for (int edge = -1; edge <= 1; edge += 2)
                streets.Box(
                    baseP + V(edge * 2.09f, 0.39f, -0.154f),
                    V(0.19f, 0.05f, 0.03f),
                    M.Signal
                );
            for (int k = 0; k < 15; k++)
            {
                float phase = k * 11.24f + station * 1.8f + a.id * 3.16f;
                var stem = baseP + V((k - 7) * 0.285f, 0.531f, 0);
                for (int f = 0; f < 5; f++)
                {
                    var angle = Quaternion.AngleAxis(phase * 92 + f * 137, Y);
                    var h =
                        stem + Y * (0.26f + 0.13f * Mathf.Sin(phase * 3 + f)) + angle * Z * 0.104f;
                    var sideLeaf = angle * X * 0.084f;
                    var tip = h + angle * Z * 0.168f + Y * 0.12f;
                    streets.Face(stem, h - sideLeaf, tip, h + sideLeaf, Y, leaf[(k + f) % 3]);
                    streets.Face(stem, h - sideLeaf, tip, h + sideLeaf, -Y, leaf[f % 3]);
                }
                if (k % 3 == 0)
                {
                    var key = stem + Y * (0.42f + 0.09f * Mathf.Sin(phase));
                    streets.Bar(key - Y * 0.19f, key, 0.027f, leaf[2], 4);
                    streets.Lens(key, -Z, 0.089f, marketDyes[(a.id % 2) * 2], 6);
                    streets.Lens(key + Y * 0.015f, Y, 0.103f, linen, 6);
                }
            }
        }
        Fit(parent, "Copper walk / harbor palms and route lights", streets, Vector3.zero);
        var detail = Child(parent, "Trading hours");
        visibility.Include(detail);
        ArcadeFrontage(detail, stalls, a.id);
        Fit(detail, "Counter, coffee urns and wind sails", stalls, Vector3.zero);
        Caption(detail, V(a.coffee, 2.81f, 7.43f), vendors[a.id], 4.91f);
        a.carrier = Child(parent, "Shelf runner");
        Fit(a.carrier, "Refrigerated delivery / low profile", Runner(tint), Vector3.zero);
    }

    static void Counter(Arcade a, RoverMesh m, F tint)
    {
        var p = V(a.coffee, 0, 9.71f);
        a.fixtures.Add(new Bounds(p + Y * 1.49f, V(6.85f, 3.1f, 3.31f)));
        m.Box(p + V(0, 1.41f, 1.56f), V(6.7f, 2.86f, 0.23f), beam);
        m.Box(p + V(0, 0.48f, -1.22f), V(6.6f, 0.97f, 0.78f), tint);
        m.Box(p + V(0, 1.02f, -1.22f), V(6.93f, 0.13f, 0.94f), linen);
        for (int i = 0; i < 5; i++)
            m.Box(p + V(0, 0.2f + 0.15f * i, -1.62f), V(6.51f, 0.036f, 0.062f), teak);
        for (int s = -1; s <= 1; s += 2)
        {
            for (int r = -1; r <= 1; r += 2)
            {
                var pier = p + V(s * 3.24f, 0, r * 1.35f);
                m.Bar(pier, pier + Y * 3.05f, 0.096f, beam);
                m.Bar(pier + Y * 2.25f, pier + V(-s * 0.78f, 2.93f, 0), 0.06f, bronze);
            }
            m.Box(p + V(s * 1.59f, 1.74f, 1.38f), V(2.65f, 1.22f, 0.096f), M.Carbon);
            for (int r = 0; r < 5; r++)
            {
                float w = 0.39f + 0.9f * Mathf.Abs(Mathf.Cos(r * 2.65f + s));
                m.Box(
                    p + V(s * 1.59f - 0.99f + w / 2, 1.38f + r * 0.17f, 1.31f),
                    V(w, 0.04f, 0.025f),
                    r == 4 ? M.Signal : linen
                );
            }
            var urn = p + V(s * 2.27f, 1.09f, -1.22f);
            m.Turned(
                urn,
                new[]
                {
                    new Vector2(0.24f, 0),
                    new Vector2(0.24f, 0.063f),
                    new Vector2(0.19f, 0.089f),
                    new Vector2(0.2f, 0.59f),
                    new Vector2(0.23f, 0.63f),
                    new Vector2(0.071f, 0.71f),
                    new Vector2(0, 0.71f),
                },
                12,
                M.Satin
            );
            m.Bar(urn + Y * 0.24f, urn + V(0, 0.24f, -0.32f), 0.031f, beam);
            for (int i = 0; i < 4; i++)
                m.Bar(
                    urn + X * (-s * (0.41f + i * 0.18f)),
                    urn + X * (-s * (0.41f + i * 0.18f)) + Y * 0.22f,
                    0.072f,
                    linen
                );
        }
        m.Box(p + Y * 3.11f, V(7.42f, 0.21f, 4.43f), tint);
        m.Box(p + V(0, 2.8f, -2.11f), V(6.92f, 0.56f, 0.22f), beam);
        m.Box(p + V(0, 2.51f, -2.18f), V(6.9f, 0.044f, 0.11f), M.Signal);
        for (int r = -3; r <= 3; r++)
            m.Box(
                p + V(r * 0.97f, 3.25f, 0),
                V(0.91f, 0.074f, 3.81f),
                M.Tub,
                Quaternion.Euler(-5, 0, 0)
            );
    }

    static void Canopy(RoverMesh m, Vector3 p, F tint, int seed)
    {
        // A stretched two-tone petal roof, with a wire return on the underside.
        m.Bar(p, p + Y * 3.54f, 0.052f, beam);
        Vector3 Hem(float theta, float radial)
        {
            float c = Mathf.Cos(theta);
            float s = Mathf.Sin(theta);
            float drop =
                radial * radial * 0.42f + radial * (0.19f + 0.1f * Mathf.Cos(seed + theta * 3));
            return p + V(c * radial * 2.53f, 3.42f - drop, s * radial * 1.91f);
        }
        for (int k = 0; k < 12; k++)
        {
            float start = k * 2 * Mathf.PI / 12;
            float end = (k + 1) * 2 * Mathf.PI / 12;
            var dye = (seed + k) % 3 == 0 ? linen : tint;
            for (int j = 0; j < 3; j++)
            {
                var a = Hem(start, Mathf.Max(0.014f, j / 3f));
                var b = Hem(end, Mathf.Max(0.014f, j / 3f));
                var c = Hem(end, (j + 1) / 3f);
                var d = Hem(start, (j + 1) / 3f);
                m.Face(a, b, c, d, Y, dye);
                m.Face(a, b, c, d, -Y, dye);
                if (j == 2)
                    m.Face(c, d, d - Y * 0.111f, c - Y * 0.111f, d - p, linen);
            }
            m.Bar(p + Y * 3.17f, Hem(start, 1), 0.012f, bronze, 4);
        }
        m.Turned(
            p,
            new[]
            {
                new Vector2(0.33f, 0),
                new Vector2(0.33f, 0.06f),
                new Vector2(0.09f, 0.096f),
                new Vector2(0.09f, 0.77f),
                new Vector2(0.83f, 0.77f),
                new Vector2(0.83f, 0.858f),
                new Vector2(0.81f, 0.88f),
                new Vector2(0.045f, 0.88f),
            },
            14,
            teak
        );
        for (int sign = -1; sign <= 1; sign += 2)
        {
            var cup = p + X * sign * 0.51f + Y * 0.88f;
            m.Bar(cup, cup + Y * 0.16f, 0.055f, linen, 9);
            m.Lens(cup + Y * 0.156f, Y, 0.049f, rind);
            var chair = p + X * sign * 1.13f;
            for (int rail = -1; rail <= 1; rail += 2)
            {
                m.Bar(chair + Z * rail * 0.84f, chair + V(0, 0.443f, rail * 0.84f), 0.066f, beam);
            }
            for (int j = 0; j < 4; j++)
                m.Box(chair + V((j - 1.5f) * 0.14f, 0.47f, 0), V(0.13f, 0.095f, 2.11f), teak);
            m.Box(chair + X * sign * 0.23f + Y * 0.69f, V(0.09f, 0.49f, 2.07f), tint);
        }
    }

    static RoverMesh Runner(F paint)
    {
        var m = new RoverMesh();
        m.Shell(
            new[]
            {
                new Vector4(0.276f, 0.18f, 0.37f, -0.631f),
                new Vector4(0.357f, 0.11f, 0.48f, -0.48f),
                new Vector4(0.354f, 0.11f, 0.46f, 0.42f),
                new Vector4(0.322f, 0.13f, 0.34f, 0.61f),
                new Vector4(0.244f, 0.18f, 0.29f, 0.656f),
            },
            paint
        );
        m.Shell(
            new[]
            {
                new Vector4(0.21f, 0.43f, 0.71f, -0.48f),
                new Vector4(0.32f, 0.43f, 0.94f, -0.378f),
                new Vector4(0.32f, 0.43f, 0.94f, 0.19f),
                new Vector4(0.283f, 0.43f, 0.81f, 0.305f),
            },
            M.Ceramic
        );
        m.Box(V(0, 0.82f, -0.05f), V(0.661f, 0.061f, 0.609f), M.Seam);
        m.Box(V(0, 0.49f, 0.437f), V(0.41f, 0.139f, 0.153f), M.Carbon);
        for (int s = -1; s <= 1; s += 2)
        {
            foreach (int axle in new[] { -1, 1 })
            {
                var hub = V(0, 0.16f, axle * 0.372f);
                m.Bar(hub + X * 0.285f * s, hub + X * 0.412f * s, 0.159f, M.Sidewall, 12);
                m.Lens(hub + X * 0.413f * s, s * X, 0.122f, M.Satin, 12);
                m.Lens(hub + X * 0.414f * s, s * X, 0.092f, M.Tub, 12);
                m.Lens(hub + X * 0.415f * s, s * X, 0.052f, paint, 9);
            }
            m.Lens(V(s * 0.113f, 0.486f, 0.518f), Z, 0.049f, blue);
            m.Box(V(s * 0.19f, 0.279f, -0.638f), V(0.122f, 0.058f, 0.022f), M.Run);
            for (int j = 0; j < 3; j++)
                m.Box(
                    V(s * 0.325f, 0.61f, -0.2f + j * 0.12f),
                    V(0.018f, 0.18f, 0.061f),
                    paint,
                    Quaternion.Euler(20, 0, 0)
                );
        }
        m.Bar(V(0, 0.937f, 0), V(0, 1.11f, 0), 0.035f, beam);
        m.Bar(V(0, 1.044f, 0), V(0, 1.11f, 0), 0.08f, M.Signal, 9);
        m.Lens(V(0, 1.11f, 0), Y, 0.08f, beam, 9);
        return m;
    }

    // Stadium paths use arc length, so the handoff from straight to curve has
    // continuous heading and the distance-driven leg cycles don't reverse.
    static Vector3 ArcadeLoop(float distance, float half, float z, out Vector2 direction)
    {
        const float r = 0.625f;
        float pass = 2 * half + r * Mathf.PI;
        float t = Mathf.Repeat(distance, pass * 2);
        float sign = t < pass ? 1 : -1;
        if (sign < 0)
            t -= pass;
        float bend = Mathf.Clamp01((t - 2 * half) / (Mathf.PI * r)) * Mathf.PI;
        direction = new Vector2(sign * Mathf.Cos(bend), sign * Mathf.Sin(bend));
        return V(sign * (Mathf.Min(t - half, half) + r * Mathf.Sin(bend)), 0, z - r * direction.x);
    }

    Material quayEyes,
        quayHair,
        quayTrim;
    readonly Material[] quayFaces = new Material[4],
        quayCoats = new Material[6];

    DawnportCrowd.Rig NewVisitor(int id)
    {
        var lib = PerformanceLibrary.Current;
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        if (!quayEyes)
        {
            quayEyes = Track(new Material(lit));
            quayEyes.SetTexture("_BaseMap", lib.eyes);
            quayHair = Track(new Material(lit));
            quayHair.SetTexture("_BaseMap", lib.hairColor);
            quayHair.SetTexture("_BumpMap", lib.hairNormal);
            quayHair.EnableKeyword("_NORMALMAP");
            quayHair.SetColor("_BaseColor", new Color(0.168f, 0.104f, 0.081f));
            quayTrim = Track(
                ProductionMaterials.Create(
                    new Color(0.15f, 0.175f, 0.22f),
                    0.027f,
                    0.319f,
                    fabric: true
                )
            );
            Color32[] dye =
            {
                new Color32(178, 79, 51, 255),
                new Color32(224, 205, 162, 255),
                new Color32(39, 113, 121, 255),
                new Color32(69, 86, 109, 255),
                new Color32(189, 143, 68, 255),
                new Color32(123, 71, 95, 255),
            };
            for (int k = 0; k < dye.Length; k++)
                quayCoats[k] = Track(
                    ProductionMaterials.Create(dye[k], 0.03f, 0.35f, fabric: true)
                );
        }
        bool female = DawnportWorkwear.Female(id);
        bool warm = (id / 2) % 2 == 0;
        int tint = (female ? 0 : 2) + (warm ? 1 : 0);
        if (!quayFaces[tint])
        {
            var face = quayFaces[tint] = Track(new Material(lit));
            face.SetTexture(
                "_BaseMap",
                female
                    ? (warm ? lib.skinFemaleDeep : lib.skinFemale)
                    : (warm ? lib.skinMaleDeep : lib.skinMale)
            );
            face.SetTexture("_BumpMap", female ? lib.normalFemale : lib.normalMale);
            face.EnableKeyword("_NORMALMAP");
            face.SetFloat("_Smoothness", 0.3f);
        }
        return new DawnportCrowd.Rig(
            root,
            id,
            quayCoats[(id * 7 + id / 6) % 6],
            quayFaces[tint],
            quayTrim,
            quayEyes,
            quayHair,
            trousers: quayTrim
        );
    }

    // Pool by *pier* rather than by pedestrian. Two neighboring groups don't
    // swap clothes whenever the player crosses the bisector of their streets.
    internal void TickQuayLife(float dt, Vector3 focus, int quality)
    {
        ActiveQuayVisitors = MovingQuayCarriers = 0;
        int count =
            quality <= 0 ? 1
            : quality == 1 ? 2
            : 3;
        for (int i = 0; i < performers.Length; i++)
        {
            nearestPiers[i] = null;
            pierDistance[i] = 145 * 145;
        }
        foreach (var a in arcades)
        {
            float d = (a.pier.position - focus).sqrMagnitude;
            bool show = d < 330 * 330;
            if (a.carrier.gameObject.activeSelf != show)
                a.carrier.gameObject.SetActive(show);
            float cruise = 2.63f + 0.22f * (a.id % 3);
            if (show && d < 40 * 40)
            {
                // The near-field optical strip brakes before a walker, even
                // during a turnaround. Don't stop for somebody flying overhead.
                var local = a.pier.InverseTransformPoint(focus);
                if (local.y > -0.3f && local.y < 2.2f && local.z < 5 && local.z > 0.4f)
                {
                    local.y = 0;
                    for (int j = 0; j < 5; j++)
                    {
                        var path = ArcadeLoop(a.goodsArc + j * 0.71f, 34, 2.68f, out _);
                        if ((path - local).sqrMagnitude < 1.28f)
                        {
                            cruise = Mathf.Min(cruise, Mathf.Max(0, j - 1) * 1.2f);
                            break;
                        }
                    }
                }
            }
            a.goodsSpeed = Mathf.MoveTowards(
                a.goodsSpeed,
                cruise,
                dt * (cruise < a.goodsSpeed ? 7 : 2.2f)
            );
            a.goodsArc = Mathf.Repeat(a.goodsArc + a.goodsSpeed * dt, 136 + 1.25f * Mathf.PI);
            if (!a.pier.gameObject.activeInHierarchy)
                continue;
            if (show)
            {
                a.carrier.localPosition = ArcadeLoop(a.goodsArc, 34, 2.68f, out var f);
                a.carrier.localRotation = Quaternion.LookRotation(V(f.x, 0, f.y));
                if (a.goodsSpeed > 0.01f)
                    MovingQuayCarriers++;
            }
            for (int i = 0; i < count; i++)
            {
                if (d >= pierDistance[i])
                    continue;
                for (int j = count - 1; j > i; j--)
                {
                    pierDistance[j] = pierDistance[j - 1];
                    nearestPiers[j] = nearestPiers[j - 1];
                }
                nearestPiers[i] = a;
                pierDistance[i] = d;
                break;
            }
        }
        foreach (var cast in performers)
        {
            if (cast.stage == null || System.Array.IndexOf(nearestPiers, cast.stage) >= 0)
                continue;
            cast.stage = null;
            foreach (var r in cast.visitors)
                r?.Root.gameObject.SetActive(false);
        }
        int budget = 1;
        foreach (var street in nearestPiers)
        {
            if (street == null)
                continue;
            int group = 0;
            while (group < performers.Length && performers[group].stage != street)
                group++;
            if (group == performers.Length)
            {
                group = 0;
                while (group < performers.Length && performers[group].stage != null)
                    group++;
                if (group == performers.Length)
                    continue;
            }
            var cast = performers[group];
            bool changed = cast.stage != street;
            cast.stage = street;
            var local = street.pier.InverseTransformPoint(focus);
            int visible =
                quality <= 0 ? 4
                : quality == 1 ? 6
                : 8;
            for (int i = 0; i < cast.visitors.Length; i++)
            {
                var r = cast.visitors[i];
                if (i >= visible)
                {
                    r?.Root.gameObject.SetActive(false);
                    continue;
                }
                if (r == null)
                {
                    if (budget == 0)
                        continue;
                    // Never allocate an entire crowd on the frame a district streams in.
                    r = cast.visitors[i] = NewVisitor(132 + group * cast.visitors.Length + i);
                    budget--;
                }
                if (r.Root.parent != street.pier)
                {
                    r.Root.SetParent(street.pier, false);
                    cast.offsets[i] = 0;
                }
                float speed = 1.21f + street.id * 0.019f;
                float arc = clock * speed + street.id * 17.68f;
                bool speaking = false;
                Vector3 p;
                Vector2 dir;
                if (i < 2)
                {
                    // Alternating vendor and customer gestures.
                    p = V(street.coffee + (i == 0 ? 0.17f : -0.16f), 0, i == 0 ? 9.56f : 7.29f);
                    dir = i == 0 ? Vector2.down : Vector2.up;
                    speaking = Mathf.Repeat(clock + street.id * 2.3f - i * 3.4f, 7.9f) < 2.7f;
                    speed = 0;
                }
                else
                {
                    arc += (i - 2) * 23.11f + Mathf.Sin(i * 4.1f) * 4.42f;
                    p = ArcadeLoop(arc, 31, 5.46f, out dir);
                    // Step around the pilot when they land in a lane.
                    float sidestep = 0;
                    Vector2 left = new Vector2(-dir.y, dir.x);
                    if (local.y > -0.15f && local.y < 2.5f)
                    {
                        var to = new Vector2(local.x - p.x, local.z - p.z);
                        float along = Vector2.Dot(to, dir);
                        float across = Vector2.Dot(to, left);
                        if (along > -0.83f && along < 2.94f && Mathf.Abs(across) < 0.82f)
                        {
                            sidestep =
                                Mathf.Clamp(0.82f - Mathf.Abs(across), 0, 0.81f)
                                * (across > 0.04f ? -1 : 1);
                        }
                    }
                    float oldOffset = cast.offsets[i];
                    float nextOffset = cast.offsets[i] = Mathf.MoveTowards(
                        oldOffset,
                        sidestep,
                        dt * 1.05f
                    );
                    p += V(left.x, 0, left.y) * nextOffset;
                    dir = (
                        dir + left * ((nextOffset - oldOffset) / Mathf.Max(0.001f, dt * speed))
                    ).normalized;
                }
                if (changed || r.Poses == 0)
                    r.Root.localRotation = Quaternion.LookRotation(V(dir.x, 0, dir.y));
                r.Render(
                    p,
                    dir,
                    speed,
                    arc / 1.58f + i * 0.37f,
                    speaking,
                    dt,
                    (p - local).magnitude,
                    surfaceNormal: street.pier.up
                );
                if (r.Root.gameObject.activeInHierarchy)
                    ActiveQuayVisitors++;
            }
        }
    }

    internal Vector3 ClearShopView(Vector3 target, Vector3 eye)
    {
        Vector3 offset = eye - target;
        float range = offset.magnitude;
        if (range < 0.01f)
            return eye;
        var direction = offset / range;
        foreach (var a in arcades)
        {
            if ((a.pier.position - target).sqrMagnitude > 50 * 50)
                continue;
            var ray = new Ray(
                a.pier.InverseTransformPoint(target),
                a.pier.InverseTransformDirection(direction)
            );
            void Clip(Bounds bounds)
            {
                bounds.Expand(0.46f);
                if (bounds.IntersectRay(ray, out var travel) && travel > 0.01f)
                    range = Mathf.Min(range, Mathf.Max(0.42f, travel - 0.09f));
            }
            foreach (var fixture in a.fixtures)
                Clip(fixture);
            Clip(new Bounds(V(a.coffee, 2.92f, 9.71f), V(7.45f, 0.91f, 4.56f)));
            for (int j = 0; j < 6; j++)
            {
                float x = j * 12 - 30;
                if (x != a.coffee && (j + a.id) % 2 == 1)
                    Clip(new Bounds(V(x, 3.1f, 9.62f), V(5.04f, 0.98f, 3.82f)));
            }
        }
        return target + direction * range;
    }

    internal Vector3 QuayObstacles(Vector3 world)
    {
        foreach (var a in arcades)
        {
            if ((a.pier.position - world).sqrMagnitude > 45 * 45)
                continue;
            var p = a.pier.InverseTransformPoint(world);
            if (p.y < 0 || p.y > 7 || p.z < 0.71f || p.z > 12.5f)
                continue;
            foreach (var bounds in a.fixtures)
            {
                if (p.y >= bounds.max.y + 1.14f)
                    continue;
                var d = p - bounds.center;
                float dx = bounds.extents.x + 0.39f - Mathf.Abs(d.x);
                float dz = bounds.extents.z + 0.39f - Mathf.Abs(d.z);
                if (dx <= 0 || dz <= 0)
                    continue;
                if (dx < dz)
                    p.x += Mathf.Sign(d.x) * dx;
                else
                    p.z += Mathf.Sign(d.z) * dz;
            }
            world = a.pier.TransformPoint(p);
        }
        return world;
    }

    internal void DisposeQuayLife()
    {
        foreach (var cast in performers)
        foreach (var r in cast.visitors)
            r?.Dispose();
    }
}
