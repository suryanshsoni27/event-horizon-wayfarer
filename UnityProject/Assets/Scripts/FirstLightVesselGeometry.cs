using UnityEngine;
using F = RoverMesh.Finish;

// Cutter sections share a metric coordinate system and a PBR atlas. No engine-room or bridge window
// is backed by an opaque hull face. The interior can be viewed from the external dock or flight camera.
internal static partial class FirstLightVesselGeometry
{
    internal static readonly Vector3 X = Vector3.right,
        Y = Vector3.up,
        Z = Vector3.forward;

    internal static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

    internal static Vector2 R(float r, float y) => new Vector2(r, y);

    static Vector4 S(float half, float low, float high, float z) => new Vector4(half, low, high, z);

    static F Finish(uint rgb, float metal, float gloss, float emission = 0, float mark = 0) =>
        new F(
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255),
            metal,
            gloss,
            emission,
            mark
        );

    internal static readonly F ivory = Finish(0xd9d4c3, 0.22f, 0.52f),
        steel = Finish(0x879597, 0.66f, 0.53f),
        rib = Finish(0x4b5d60, 0.46f, 0.42f),
        dark = Finish(0x273234, 0.29f, 0.31f),
        rubber = Finish(0x353d3b, 0.03f, 0.32f),
        rust = Finish(0xbe6847, 0.24f, 0.44f),
        gold = Finish(0xc99c60, 0.42f, 0.50f),
        teal = Finish(0x477b79, 0.37f, 0.49f),
        ink = Finish(0xf4f1e0, 0.11f, 0.36f, 0, 3),
        screen = Finish(0xffffff, 0.06f, 0.41f, 1.05f, 3),
        lamp = Finish(0xffddb0, 0.05f, 0.70f, 2.1f),
        blue = Finish(0x85dfd9, 0.10f, 0.67f, 1.9f),
        port = Finish(0xfc694f, 0.04f, 0.58f, 2.1f),
        star = Finish(0x88e5b2, 0.05f, 0.58f, 2.2f),
        copper = Finish(0xa86b53, 0.66f, 0.42f),
        seat = Finish(0x4f5850, 0.04f, 0.34f),
        canvas = Finish(0x9a9178, 0.04f, 0.37f);
    static readonly float[] stations =
    {
        -7.80f,
        -5.52f,
        -2.76f,
        0.04f,
        2.03f,
        4.87f,
        7.21f,
        8.10f,
    };
    static readonly float[] widths = { 2.12f, 2.99f, 3.26f, 3.32f, 3.42f, 3.43f, 3.06f, 2.52f };

    internal static void Girder(RoverMesh b, Vector3 a, Vector3 c, float h, float w, F finish)
    {
        Vector3 axis = c - a;
        Quaternion rot = Quaternion.LookRotation(
            axis,
            Mathf.Abs(axis.normalized.y) > 0.87f ? Z : Y
        );
        b.Box((a + c) * 0.5f, P(w, h, axis.magnitude), finish, rot);
    }

    static void SkinPanel(
        RoverMesh b,
        Vector3 a,
        Vector3 c,
        Vector3 d,
        Vector3 e,
        Vector3 outward,
        F outside,
        F inside
    )
    {
        b.Face(a, c, d, e, outward, outside);
        Vector3 bias = outward.normalized * 0.027f;
        b.Face(e - bias, d - bias, c - bias, a - bias, -outward, inside);
    }

    static void SidePanel(RoverMesh b, int s, int k, bool panes)
    {
        float z = stations[k],
            end = stations[k + 1],
            w = widths[k],
            next = widths[k + 1];
        Vector3 low0 = P(s * w, 0.56f, z),
            low1 = P(s * next, 0.56f, end),
            rail0 = P(s * (w - 0.07f), 0.99f, z),
            rail1 = P(s * (next - 0.07f), 0.99f, end),
            top0 = P(s * (w - 0.49f), 2.70f, z),
            top1 = P(s * (next - 0.49f), 2.70f, end),
            roof0 = P(s * (w - 0.68f), 2.98f, z),
            roof1 = P(s * (next - 0.68f), 2.98f, end),
            normal = s * X;
        bool window = k == 0 || k >= 4 || (s < 0 && k == 2);
        if (panes)
        {
            if (window)
                SkinPanel(b, rail0, rail1, top1, top0, normal, ivory, ivory);
            return;
        }
        SkinPanel(
            b,
            P(s * (w - 0.12f), -0.02f, z),
            P(s * (next - 0.12f), -0.02f, end),
            low1,
            low0,
            normal,
            k == 1 || k == 3 ? teal : ivory,
            rib
        );
        SkinPanel(b, low0, low1, rail1, rail0, normal, ivory, steel);
        SkinPanel(b, top0, top1, roof1, roof0, normal, ivory, rib);
        if (!window)
            SkinPanel(b, rail0, rail1, top1, top0, normal, ivory, rib);
        else
        {
            Girder(b, rail0, rail1, 0.105f, 0.16f, dark);
            Girder(b, top0, top1, 0.12f, 0.15f, dark);
            if (k >= 4)
                Girder(
                    b,
                    Vector3.Lerp(rail0, rail1, 0.56f),
                    Vector3.Lerp(top0, top1, 0.47f),
                    0.072f,
                    0.065f,
                    rib
                );
        }
        Girder(b, low0, roof0, 0.12f, 0.18f, steel);
        b.Bar(rail0 - normal * 0.09f, top0 - normal * 0.09f, 0.058f, rib);
        Girder(b, low0 + Y * 0.035f, low1 + Y * 0.035f, 0.083f, 0.115f, k == 0 ? rust : teal);
    }

    static void Front(RoverMesh b, bool panes)
    {
        Vector3[] sill =
        {
            P(-2.63f, 0.86f, 8.01f),
            P(-1.04f, 0.86f, 8.91f),
            P(1.04f, 0.86f, 8.91f),
            P(2.63f, 0.86f, 8.01f),
        };
        Vector3[] brow =
        {
            P(-2.10f, 2.75f, 7.94f),
            P(-0.91f, 2.75f, 8.13f),
            P(0.91f, 2.75f, 8.13f),
            P(2.10f, 2.75f, 7.94f),
        };
        for (int j = 0; j < 3; j++)
        {
            Vector3 outward = ((sill[j] + sill[j + 1]) * 0.5f - P(0, 0.86f, 5.8f)).normalized;
            if (panes)
                SkinPanel(b, sill[j], sill[j + 1], brow[j + 1], brow[j], outward, ivory, ivory);
            else
            {
                SkinPanel(
                    b,
                    sill[j] - Y * 0.93f,
                    sill[j + 1] - Y * 0.93f,
                    sill[j + 1],
                    sill[j],
                    outward,
                    ivory,
                    rib
                );
                Girder(b, sill[j], sill[j + 1], 0.16f, 0.17f, dark);
                Girder(b, brow[j], brow[j + 1], 0.14f, 0.19f, rib);
                Girder(b, brow[j], sill[j], 0.10f, 0.10f, steel);
                if (j == 2)
                    Girder(b, brow[j + 1], sill[j + 1], 0.10f, 0.10f, steel);
            }
        }
    }

    public static Mesh Hull()
    {
        var b = new RoverMesh();
        b.Shell(
            new[]
            {
                S(1.87f, -0.88f, -0.065f, -7.89f),
                S(2.95f, -1.39f, -0.065f, -5.62f),
                S(3.27f, -1.36f, -0.065f, 0.10f),
                S(3.37f, -1.12f, -0.065f, 4.81f),
                S(2.66f, -0.82f, -0.065f, 8.03f),
                S(0.96f, -0.51f, -0.08f, 8.95f),
            },
            ivory,
            0.16f
        );
        b.Shell(
            new[]
            {
                S(1.54f, -1.05f, -0.81f, -7.4f),
                S(2.53f, -1.60f, -1.29f, -5.44f),
                S(2.43f, -1.53f, -1.28f, 0.90f),
                S(1.23f, -0.85f, -0.68f, 7.20f),
            },
            rib,
            0.22f
        );
        for (int k = 0; k < stations.Length - 1; k++)
        {
            float z = stations[k],
                end = stations[k + 1],
                w = widths[k] - 0.68f,
                next = widths[k + 1] - 0.68f;
            SkinPanel(
                b,
                P(-w, 2.98f, z),
                P(w, 2.98f, z),
                P(next, 2.98f, end),
                P(-next, 2.98f, end),
                Y,
                ivory,
                rib
            );
            Girder(b, P(-w, 2.985f, z), P(w, 2.985f, z), 0.055f, 0.075f, steel);
            foreach (int s in new[] { -1, 1 })
                SidePanel(b, s, k, false);
        }
        Front(b, false);
        UpperDeck(b);
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * 3.52f;
            // Swept wingboxes carry the engine mass outside the pressure vessel.
            Wingbox(b, side);
            Vector3 a = P(side * 2.76f, -0.40f, -5.51f),
                c = P(side * 5.90f, -0.30f, -6.85f),
                d = P(side * 5.52f, 0.12f, -4.06f),
                e = P(side * 2.92f, 0.29f, 1.19f);
            SkinPanel(b, a, c, d, e, Y, teal, rib);
            Girder(b, c, d, 0.22f, 0.17f, ivory);
            b.Box(P(x, 0.47f, -5.22f), P(1.04f, 0.87f, 4.25f), rib);
            // The engine shells and rims use the real nacelle offsets.
            foreach (var h in new[] { -0.31f, 0.71f })
            {
                b.Bar(
                    P(x - side * 0.34f, h, -7.48f),
                    P(x - side * 0.28f, h, -2.89f),
                    0.061f,
                    steel,
                    8
                );
                b.Bar(
                    P(x + side * 0.51f, h, -6.94f),
                    P(x + side * 0.37f, h, -3.38f),
                    0.052f,
                    copper,
                    8
                );
            }
            var noz = P(x, 0.22f, -7.82f);
            b.Turned(
                noz,
                new[]
                {
                    R(0.61f, 0),
                    R(0.67f, 0.13f),
                    R(0.69f, 0.57f),
                    R(0.72f, 1.28f),
                    R(0.70f, 3.10f),
                    R(0.53f, 4.38f),
                    R(0.18f, 5.44f),
                    R(0.008f, 5.53f),
                },
                28,
                ivory,
                Quaternion.Euler(90, 0, 0)
            );
            b.Turned(
                noz,
                new[] { R(0.55f, 0.04f), R(0.52f, 0.19f), R(0.32f, 0.53f) },
                28,
                copper,
                Quaternion.Euler(90, 0, 0)
            );
            b.Lens(noz + Z * 0.55f, -Z, 0.32f, blue, 22);
            for (int j = 0; j < 14; j++)
            {
                float angle = 2 * Mathf.PI * j / 14;
                var rad = P(Mathf.Cos(angle), Mathf.Sin(angle), 0);
                b.Bar(
                    noz + rad * 0.668f + Z * 0.12f,
                    noz + rad * 0.71f + Z * 0.93f,
                    0.035f,
                    rib,
                    5
                );
            }
            for (int k = 0; k < 7; k++)
                b.Box(
                    P(x + side * 0.665f, 0.36f, -5.47f + k * 0.30f),
                    P(0.10f, 0.56f, 0.09f),
                    rib,
                    Quaternion.Euler(-17, 0, 0)
                );
            b.Box(P(side * 2.56f, 0.36f, 7.95f), P(0.44f, 0.27f, 0.26f), rib);
            b.Lens(P(side * 2.56f, 0.37f, 8.10f), Z, 0.103f, lamp, 12);
            b.Oval(P(side * 5.68f, -0.04f, -5.52f), P(0.21f, 0.17f, 0.51f), side < 0 ? port : star);
            b.Mark(P(side * 3.29f, 0.74f, -1.30f), -side * Z * 1.12f, Y * 0.21f, 0, 0, ink);
            b.Mark(P(side * 3.21f, 1.71f, -4.15f), -side * Z * 0.79f, Y * 0.35f, 1, 0, ink);
            b.Bar(P(side * 1.5f, 3.08f, -6.06f), P(side * 1.5f, 3.08f, 0.24f), 0.075f, steel, 8);
            for (int q = 0; q < 8; q++)
                b.Box(
                    P(side * 0.87f, 3.05f, -4.94f + q * 0.27f),
                    P(0.91f, 0.11f, 0.071f),
                    dark,
                    Quaternion.Euler(0, side * 8, 0)
                );
        }
        // Rear bulkhead is deliberately split around the fully usable pressure hatch.
        foreach (int s in new[] { -1, 1 })
            b.Box(P(s * 1.66f, 1.31f, -7.69f), P(1.03f, 2.62f, 0.23f), ivory);
        b.Box(P(0, 2.72f, -7.70f), P(4.16f, 0.49f, 0.24f), rib);
        b.Mark(P(0, 2.72f, -7.84f), -X * 0.82f, Y * 0.19f, 2, 0, screen);
        return b.FinishMesh("First Light / survey cutter pressure hull");
    }

    public static Mesh Panes()
    {
        var b = new RoverMesh();
        for (int k = 0; k < stations.Length - 1; k++)
            foreach (int s in new[] { -1, 1 })
                SidePanel(b, s, k, true);
        Front(b, true);
        return b.FinishMesh("First Light / two-sided pressure glass");
    }

    static void DoorFrame(RoverMesh b, float z, int col, int row)
    {
        foreach (int s in new[] { -1, 1 })
        {
            b.Box(P(s * 2.1f, 1.34f, z), P(1.83f, 2.67f, 0.22f), dark);
            b.Box(P(s * 1.21f, 1.16f, z), P(0.16f, 2.32f, 0.32f), ivory);
            b.Box(P(s * 1.085f, 1.13f, z), P(0.06f, 1.85f, 0.19f), blue);
            b.Bar(P(s * 1.42f, 0.22f, z - 0.21f), P(s * 1.42f, 2.23f, z - 0.21f), 0.039f, gold);
            for (int k = 0; k < 5; k++)
                b.Box(P(s * 2.11f, 0.37f + k * 0.46f, z - 0.13f), P(0.95f, 0.09f, 0.08f), rib);
        }
        b.Box(P(0, 2.65f, z), P(5.24f, 0.53f, 0.27f), rib);
        b.Mark(P(0, 2.65f, z - 0.146f), -X * 0.86f, Y * 0.205f, col, row, screen);
        b.Mark(P(0, 2.65f, z + 0.146f), X * 0.86f, Y * 0.205f, col, row, screen);
    }

    static void Chair(RoverMesh b, float x)
    {
        var p = P(x, 0, 5.17f);
        b.Bar(p + Y * 0.05f, p + Y * 0.44f, 0.13f, steel, 12);
        b.Box(p + Y * 0.46f, P(0.72f, 0.14f, 0.70f), dark);
        b.Box(p + Y * 0.54f, P(0.62f, 0.10f, 0.65f), seat);
        var recline = Quaternion.Euler(-8, 0, 0);
        b.Box(p + P(0, 0.875f, -0.31f), P(0.61f, 0.65f, 0.115f), dark, recline);
        for (int j = 0; j < 4; j++)
            b.Box(
                p + P(0, 0.65f + j * 0.143f, -0.22f - j * 0.018f),
                P(0.50f, 0.10f, 0.10f),
                seat,
                recline
            );
        for (int j = 0; j < 3; j++)
            b.Bar(
                p + P(-0.13f, 0.68f + j * 0.067f, -0.352f - j * 0.012f),
                p + P(0.13f, 0.68f + j * 0.067f, -0.352f - j * 0.012f),
                0.014f,
                steel,
                6
            );
        if (x > 0)
            b.Mark(p + P(0, 1.035f, -0.398f), -X * 0.176f, recline * Y * 0.074f, 1, 3, ink);
        foreach (int s in new[] { -1, 1 })
        {
            // Split upper supports leave the pilot's head and shoulders visible from the passage.
            b.Bar(
                p + P(s * 0.23f, 1.07f, -0.39f),
                p + P(s * 0.257f, 1.34f, -0.38f),
                0.029f,
                steel,
                8
            );
            b.Oval(p + P(s * 0.253f, 1.32f, -0.315f), P(0.133f, 0.235f, 0.19f), seat);
            b.Bar(p + P(s * 0.28f, 0.40f, 0.11f), p + P(s * 0.42f, 0.85f, 0.01f), 0.047f, steel);
            b.Box(p + P(s * 0.42f, 0.84f, 0.01f), P(0.12f, 0.10f, 0.43f), dark);
        }
    }

    static void Console(RoverMesh b, float x, int tile)
    {
        const float z = 6.91f;
        b.Box(P(x, 0.38f, z), P(1.26f, 0.74f, 0.64f), rib);
        b.Box(P(x, 0.87f, z), P(1.46f, 0.19f, 0.87f), ivory);
        var face = Quaternion.Euler(-17, 0, 0);
        b.Box(P(x, 1.22f, z + 0.16f), P(1.20f, 0.61f, 0.13f), dark, face);
        b.Mark(P(x, 1.23f, z + 0.083f), -X * 0.539f, face * Y * 0.252f, tile, 1, screen);
        for (int j = 0; j < 8; j++)
            b.Box(
                P(x - 0.53f + j * 0.15f, 0.975f, z - 0.23f),
                P(0.092f, 0.035f, 0.095f),
                j % 3 == 0 ? blue
                    : j == 7 ? gold
                    : dark
            );
        b.Bar(P(x + 0.46f, 0.98f, z - 0.13f), P(x + 0.46f, 1.18f, z - 0.20f), 0.042f, rubber);
    }

    static void EngineeringBay(RoverMesh b)
    {
        b.Box(P(-2.76f, 0.58f, -2.73f), P(0.86f, 1.10f, 4.16f), dark);
        b.Box(P(-2.57f, 1.12f, -2.73f), P(1.10f, 0.12f, 4.18f), steel);
        b.Box(P(-2.96f, 1.83f, -2.75f), P(0.19f, 1.31f, 4.17f), ivory);
        b.Mark(P(-2.852f, 1.85f, -2.55f), -Z * 0.80f, Y * 0.39f, 1, 1, screen);
        b.Mark(P(-2.845f, 2.37f, -2.54f), -Z * 0.62f, Y * 0.116f, 0, 3, ink);
        for (int j = 0; j < 4; j++)
        {
            float z = -4.40f + j * 0.32f;
            b.Bar(P(-2.69f, 1.25f, z), P(-2.69f, 2.38f, z), 0.076f, j % 2 == 0 ? copper : steel, 9);
            foreach (float h in new[] { 1.42f, 1.94f, 2.20f })
                b.Bar(P(-2.69f, h, z), P(-2.69f, h + 0.094f, z), 0.094f, rib, 8);
            b.Lens(P(-2.492f, 1.37f, z), X, 0.065f, j % 2 == 0 ? gold : blue, 9);
        }
        for (int i = 0; i < 5; i++)
            b.Box(
                P(-2.30f, 0.52f, -4.17f + i * 0.72f),
                P(0.11f, 0.65f, 0.57f),
                i % 2 == 0 ? teal : rib
            );
        b.Mark(P(-2.236f, 0.53f, -3.44f), -Z * 0.245f, Y * 0.194f, 2, 3, ink);
        // Mechanical isolation levers point from the bulkhead into the accessible standing bay.
        for (int k = 0; k < 3; k++)
        {
            var a = P(-2.59f, 1.20f, -1.66f + k * 0.26f);
            b.Bar(a, a + P(0.23f, 0.21f, 0.01f), 0.024f, steel, 7);
            b.Bar(
                a + P(0.20f, 0.19f, -0.067f),
                a + P(0.20f, 0.19f, 0.067f),
                0.040f,
                k == 1 ? rust : rubber,
                8
            );
        }
        b.Box(P(-2.29f, 0.99f, -0.49f), P(1.00f, 0.16f, 1.01f), rib);
        b.Lens(P(-2.18f, 1.08f, -0.52f), Y, 0.36f, dark, 28);
        for (int j = 0; j < 20; j++)
        {
            float a = j * Mathf.PI / 10;
            var n = P(Mathf.Cos(a), 0, Mathf.Sin(a));
            b.Bar(
                P(-2.18f, 1.092f, -0.52f) + n * 0.31f,
                P(-2.18f, 1.092f, -0.52f) + n * 0.36f,
                0.008f,
                blue,
                4
            );
        }
    }

    static void Berths(RoverMesh b)
    {
        for (int j = 0; j < 2; j++)
        {
            float z = -3.87f + j * 2.32f;
            for (int tier = 0; tier < 2; tier++)
            {
                float h = 0.42f + tier * 0.99f;
                b.Box(P(2.45f, h, z), P(1.08f, 0.13f, 2.20f), steel);
                b.Box(P(2.45f, h + 0.14f, z), P(1.01f, 0.17f, 2.08f), canvas);
                b.Box(P(2.43f, h + 0.26f, z + 0.78f), P(0.86f, 0.13f, 0.42f), ivory);
                b.Box(
                    P(2.44f, h + 0.23f, z - 0.25f),
                    P(0.99f, 0.07f, 1.17f),
                    tier == 0 ? teal : seat
                );
                for (int k = 0; k < 4; k++)
                    b.Box(
                        P(2.39f, h + 0.274f, z - 0.71f + k * 0.14f),
                        P(0.90f, 0.016f, 0.020f),
                        rib
                    );
                b.Bar(
                    P(1.94f, h + 0.26f, z - 0.94f),
                    P(1.94f, h + 0.44f, z - 0.74f),
                    0.028f,
                    steel
                );
                b.Bar(
                    P(1.94f, h + 0.44f, z - 0.74f),
                    P(1.94f, h + 0.44f, z - 0.18f),
                    0.028f,
                    steel
                );
            }
            b.Box(P(2.86f, 2.49f, z + 0.34f), P(0.14f, 0.12f, 0.75f), lamp);
            foreach (int s in new[] { -1, 1 })
                b.Bar(P(1.94f, 0.05f, z + s * 1.06f), P(1.94f, 2.37f, z + s * 1.06f), 0.044f, rib);
        }
        for (int k = 0; k < 4; k++)
            b.Bar(
                P(1.85f, 0.35f + k * 0.31f, -2.88f),
                P(1.85f, 0.35f + k * 0.31f, -2.30f),
                0.031f,
                steel
            );
        b.Mark(P(1.89f, 0.38f, -4.18f), Z * 0.41f, Y * 0.11f, 1, 3, ink);
    }

    public static Mesh Cabin()
    {
        var b = new RoverMesh();
        for (int i = 0; i < 14; i++)
        {
            float z = -7.48f + i * 1.13f;
            float width =
                z < -5.6f ? 1.84f
                : z > 7 ? 2.24f
                : 2.70f;
            b.Box(P(0, -0.036f, z), P(width * 2, 0.072f, 1.105f), i % 4 == 0 ? rib : rubber);
            for (int k = 0; k < 6; k++)
                b.Box(P(0, 0.008f, z - 0.43f + k * 0.16f), P(1.38f, 0.010f, 0.018f), rib);
            foreach (int s in new[] { -1, 1 })
            {
                b.Box(P(s * 0.92f, 0.011f, z), P(0.045f, 0.012f, 1.06f), i % 4 == 1 ? lamp : gold);
                if (i % 2 == 0)
                    b.Box(P(s * 1.15f, 0.013f, z + 0.22f), P(0.19f, 0.014f, 0.095f), teal);
            }
        }
        for (int k = 0; k < 7; k++)
        {
            float z = stations[k],
                w = widths[k] - 0.58f;
            foreach (int s in new[] { -1, 1 })
            {
                var p = P(s * w, 2.65f, z);
                var bend = P(s * (w - 0.29f), 2.88f, z);
                Girder(b, p, bend, 0.16f, 0.17f, steel);
                Girder(b, bend, P(s * 0.32f, 2.88f, z), 0.15f, 0.14f, ivory);
                b.Bar(p, P(s * (w + 0.27f), 0.37f, z), 0.054f, steel);
                if (k % 2 == 0)
                    b.Box(P(s * 0.98f, 2.86f, z + 0.51f), P(0.17f, 0.071f, 0.86f), lamp);
            }
        }
        foreach (int s in new[] { -1, 1 })
        {
            b.Bar(P(s * 1.47f, 2.76f, -6.98f), P(s * 1.47f, 2.76f, 1.10f), 0.051f, gold, 8);
            for (int k = 0; k < 9; k++)
            {
                float z = -6.67f + k * 0.88f;
                b.Box(P(s * 1.47f, 2.82f, z), P(0.16f, 0.16f, 0.09f), rib);
                b.Box(
                    P(s * 2.06f, 0.86f, -6.80f + k * 0.19f),
                    P(0.075f, 0.35f, 0.076f),
                    s < 0 ? ivory : teal
                );
            }
        }
        DoorFrame(b, -5.47f, 3, 0);
        DoorFrame(b, 1.48f, 0, 1);
        EngineeringBay(b);
        Berths(b);
        Chair(b, -1.47f);
        Chair(b, 1.47f);
        Console(b, -1.52f, 3);
        Console(b, 1.52f, 2);
        b.Box(P(0, 0.48f, 6.83f), P(1.31f, 0.87f, 0.80f), dark);
        b.Box(P(0, 0.929f, 6.80f), P(1.46f, 0.082f, 0.94f), teal);
        b.Lens(P(0, 0.979f, 6.77f), Y, 0.29f, rubber, 30);
        for (int k = 0; k < 24; k++)
        {
            float a = k * Mathf.PI / 12;
            var n = P(Mathf.Sin(a), 0, Mathf.Cos(a));
            b.Bar(
                P(0, 0.986f, 6.77f) + n * 0.23f,
                P(0, 0.986f, 6.77f) + n * 0.28f,
                0.008f,
                steel,
                4
            );
        }
        foreach (int s in new[] { -1, 1 })
        {
            var panel = P(s * 2.57f, 1.04f, 3.62f);
            b.Box(panel, P(0.68f, 0.14f, 1.50f), rib);
            b.Box(panel + Y * 0.33f, P(0.47f, 0.49f, 1.1f), dark);
            b.Mark(
                panel + P(-s * 0.240f, 0.36f, 0),
                s * Z * 0.48f,
                Y * 0.19f,
                s < 0 ? 1 : 3,
                1,
                screen
            );
            b.Box(P(s * 2.38f, 0.15f, 2.46f), P(0.44f, 0.27f, 0.52f), teal);
            b.Mark(P(s * 2.29f, 0.16f, 2.19f), -X * 0.143f, Y * 0.09f, 1, 0, ink);
        }
        return b.FinishMesh(
            "First Light / furnished bridge, pressure locks, berths and engineering"
        );
    }

    public static Mesh Ramp()
    {
        var b = new RoverMesh();
        b.Box(P(0, -0.075f, -2.88f), P(2.39f, 0.16f, 5.76f), dark);
        for (int i = 0; i < 23; i++)
        {
            float z = -0.10f - i * 0.248f;
            b.Box(P(0, 0.011f, z), P(2.05f, 0.058f, 0.109f), i % 4 == 0 ? steel : rib);
            foreach (int s in new[] { -1, 1 })
                b.Box(P(s * 1.12f, 0.05f, z), P(0.078f, 0.061f, 0.20f), i % 5 == 0 ? blue : gold);
        }
        return b.FinishMesh("First Light / extending non-slip boarding tread");
    }

    public static Mesh Hatch()
    {
        var b = new RoverMesh();
        b.Box(Vector3.zero, P(1.15f, 2.30f, 0.13f), ivory);
        foreach (int s in new[] { -1, 1 })
        {
            b.Box(P(0, -0.24f, s * 0.073f), P(0.93f, 1.00f, 0.065f), teal);
            b.Box(P(0, 0.56f, s * 0.073f), P(0.94f, 0.37f, 0.052f), dark);
            b.Box(P(0, 0.59f, s * 0.11f), P(0.65f, 0.075f, 0.032f), blue);
            b.Bar(P(0.31f, 0.01f, s * 0.11f), P(0.31f, 0.33f, s * 0.11f), 0.033f, gold);
        }
        return b.FinishMesh("First Light / pressure hatch leaf");
    }

    public static Mesh Pointer(bool chart)
    {
        var b = new RoverMesh();
        float length = chart ? 0.25f : 0.21f;
        b.Bar(P(0, 0.017f, -length * 0.61f), P(0, 0.017f, length), 0.014f, chart ? blue : gold, 6);
        b.Bar(
            P(-0.040f, 0.017f, length * 0.63f),
            P(0, 0.017f, length),
            0.011f,
            chart ? blue : gold,
            6
        );
        b.Bar(
            P(0.040f, 0.017f, length * 0.63f),
            P(0, 0.017f, length),
            0.011f,
            chart ? blue : gold,
            6
        );
        return b.FinishMesh("First Light / live course needle");
    }

    public static Mesh LandingLeg(int side)
    {
        var b = new RoverMesh();
        var foot = P(side * 0.77f, -1.54f, 0);
        b.Box(foot, P(0.64f, 0.11f, 0.99f), rubber);
        b.Box(foot + Y * 0.075f, P(0.49f, 0.072f, 0.75f), steel);
        b.Bar(foot + Y * 0.1f, Vector3.zero, 0.12f, steel, 10);
        b.Bar(foot + Y * 0.33f, Vector3.zero, 0.16f, rib, 12);
        b.Bar(foot + P(0, 0.12f, 0.30f), P(side * 0.31f, -0.02f, 0.56f), 0.075f, copper, 8);
        b.Bar(foot + P(0, 0.12f, -0.32f), P(side * 0.14f, -0.12f, -0.56f), 0.069f, steel, 8);
        b.Bar(-Z * 0.35f, Z * 0.35f, 0.17f, rib, 10);
        for (int k = 0; k < 5; k++)
            b.Box(foot + P(0, -0.059f, -0.35f + k * 0.17f), P(0.51f, 0.055f, 0.055f), rubber);
        return b.FinishMesh("First Light / actuated landing strut and isolator");
    }

    static void Wingbox(RoverMesh b, int side)
    {
        // Sections store lateral centre, half-width, thickness and distance along the ship.
        var sections = new[]
        {
            new Vector4(4.28f, 1.23f, 0.25f, -6.76f),
            new Vector4(4.24f, 1.57f, 0.47f, -5.36f),
            new Vector4(4.20f, 1.35f, 0.40f, -4.03f),
            new Vector4(3.77f, 1.14f, 0.33f, -2.16f),
            new Vector4(3.12f, 0.58f, 0.14f, 0.65f),
            new Vector4(2.94f, 0.19f, 0.09f, 1.65f),
        };
        var section = new[]
        {
            new Vector2(-1, -0.42f),
            new Vector2(-0.80f, -1),
            new Vector2(0.77f, -1),
            new Vector2(1, -0.32f),
            new Vector2(1, 0.36f),
            new Vector2(0.72f, 1),
            new Vector2(-0.76f, 1),
            new Vector2(-1, 0.38f),
        };
        Vector3 Point(Vector4 station, int vertex)
        {
            Vector2 q = section[vertex];
            return P(side * (station.x + q.x * station.y), -0.13f + q.y * station.z, station.w);
        }
        for (int j = 0; j < sections.Length - 1; j++)
        for (int k = 0; k < section.Length; k++)
        {
            int next = (k + 1) % section.Length;
            Vector2 normal = section[k] + section[next];
            b.Face(
                Point(sections[j], k),
                Point(sections[j], next),
                Point(sections[j + 1], next),
                Point(sections[j + 1], k),
                P(side * normal.x, normal.y, 0),
                k == 3 ? rust
                    : k == 4 || k == 5 ? teal
                    : rib
            );
        }
        for (int j = 0; j < 2; j++)
        {
            var station = sections[j == 0 ? 0 : sections.Length - 1];
            var center = P(side * station.x, -0.13f, station.w);
            for (int k = 0; k < 8; k += 2)
                b.Face(
                    center,
                    Point(station, k),
                    Point(station, (k + 1) % 8),
                    Point(station, (k + 2) % 8),
                    j == 0 ? -Z : Z,
                    dark
                );
        }
        for (int k = 0; k < 6; k++)
        {
            var a = P(side * (4.34f + k * 0.107f), 0.34f, -5.53f);
            b.Bar(a, a + P(-side * 0.22f, -0.013f, 1.14f), 0.038f, steel, 6);
        }
        b.Mark(
            P(side * 4.68f, 0.358f, -5.62f),
            side > 0 ? X * 0.41f : -X * 0.41f,
            side > 0 ? -Z * 0.22f : Z * 0.22f,
            1,
            0,
            ink
        );
    }
}
