using UnityEngine;
using F = RoverMesh.Finish;

// Original flight hardware. All dimensions are game metres, with axial distances measured from the bell exit.
internal static class AuroraFlightMesh
{
    static readonly Vector3 Y = Vector3.up;

    static F Coat(uint rgb, float metal, float gloss, float glow = 0, float mode = 0) =>
        new F(
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255),
            metal,
            gloss,
            glow,
            mode
        );

    static readonly F ceramic = Coat(0xe4e1d5, .16f, .43f),
        cream = Coat(0xeccf9d, .26f, .48f),
        orange = Coat(0xe4793e, .27f, .48f),
        copper = Coat(0xad6149, .65f, .57f),
        steel = Coat(0x8f9d9b, .74f, .50f),
        carbon = Coat(0x354146, .37f, .40f),
        dark = Coat(0x273238, .47f, .32f),
        bright = Coat(0x94d6dc, .16f, .65f, 1.3f),
        marks = Coat(0xffffff, .19f, .37f, 0, 3);
    internal static readonly Vector2[] MainJets =
    {
        Vector2.zero,
        new Vector2(.66f, .39f),
        new Vector2(-.66f, .39f),
        new Vector2(.66f, -.39f),
        new Vector2(-.66f, -.39f),
    };

    static Vector2 R(float radius, float h) => new Vector2(radius, h);

    static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

    static Vector3 Bearing(float deg) =>
        P(Mathf.Cos(deg * Mathf.Deg2Rad), 0, Mathf.Sin(deg * Mathf.Deg2Rad));

    static void Ring(
        RoverMesh b,
        Vector3 at,
        float radius,
        float h,
        float thickness,
        F finish,
        int sides
    )
    {
        b.Turned(
            at,
            new[]
            {
                R(radius - .03f, h - .02f),
                R(radius, h),
                R(radius, h + thickness),
                R(radius - .035f, h + thickness + .019f),
            },
            sides,
            finish
        );
    }

    static void Bell(RoverMesh b, Vector3 p, float size)
    {
        // The open exit, heat-discolored liner and stepped turbine casing remain visible from the pad.
        Vector2[] shape =
        {
            R(.36f, .025f),
            R(.38f, .055f),
            R(.37f, .11f),
            R(.27f, .32f),
            R(.17f, .57f),
            R(.18f, .72f),
            R(.23f, .82f),
        };
        for (int i = 0; i < shape.Length; i++)
            shape[i] *= size;
        b.Turned(p, shape, 26, copper);
        var liner = new[] { R(.145f, .58f), R(.24f, .31f), R(.346f, .07f), R(.359f, .025f) };
        for (int i = 0; i < liner.Length; i++)
            liner[i] *= size;
        b.Turned(p, liner, 26, dark);
        b.Lens(p + Y * .57f * size, -Y, .145f * size, bright, 16);
        for (int i = 0; i < 3; i++)
            Ring(
                b,
                p,
                .367f * size - i * .027f * size,
                (.065f + i * .064f) * size,
                .014f * size,
                steel,
                24
            );
        for (int j = 0; j < 6; j++)
        {
            Vector3 r = Bearing(j * 60);
            b.Bar(
                p + r * .29f * size + Y * .14f * size,
                p + r * .20f * size + Y * .66f * size,
                .014f * size,
                steel,
                5
            );
        }
    }

    public static Mesh Core()
    {
        var b = new RoverMesh();
        const int slices = 48;
        void Body(F f, params Vector2[] profile) => b.Turned(Vector3.zero, profile, slices, f);
        Body(carbon, R(.99f, .65f), R(1.19f, 1.12f), R(1.33f, 1.62f), R(1.32f, 2.1f));
        Body(ceramic, R(1.31f, 2.0f), R(1.37f, 2.24f), R(1.37f, 6.12f), R(1.33f, 6.45f));
        Body(orange, R(1.331f, 6.43f), R(1.38f, 6.60f), R(1.38f, 8.36f), R(1.32f, 8.52f));
        Body(carbon, R(1.31f, 8.50f), R(1.35f, 8.55f), R(1.35f, 9.03f), R(1.28f, 9.11f));
        Body(ceramic, R(1.28f, 9.09f), R(1.31f, 9.16f), R(1.30f, 11.91f), R(1.30f, 12.08f));
        Body(carbon, R(1.292f, 12.06f), R(1.35f, 12.10f), R(1.35f, 12.35f), R(1.32f, 12.42f));
        Body(
            ceramic,
            R(1.31f, 12.38f),
            R(1.46f, 12.78f),
            R(1.48f, 13.48f),
            R(1.43f, 14.17f),
            R(1.18f, 14.97f),
            R(.83f, 15.52f),
            R(.42f, 15.98f),
            R(.095f, 16.24f),
            R(.008f, 16.27f)
        );
        foreach (float y in new[] { 2.26f, 3.42f, 5.78f, 6.06f })
            Ring(b, Vector3.zero, 1.393f, y, .028f, steel, slices);
        foreach (float y in new[] { 6.64f, 7.13f, 7.97f, 8.32f })
            Ring(b, Vector3.zero, 1.397f, y, .023f, copper, slices);
        foreach (float y in new[] { 9.25f, 11.82f })
            Ring(b, Vector3.zero, 1.331f, y, .039f, steel, slices);
        for (int j = 0; j < 24; j++)
        {
            Vector3 r = Bearing(j * 15);
            b.Bar(r * 1.356f + Y * 8.60f, r * 1.356f + Y * 9.00f, .028f, steel, 5);
            b.Bar(
                r * 1.326f + Y * 1.42f,
                r * 1.339f + Y * 1.93f,
                .044f,
                j % 3 == 0 ? copper : carbon,
                5
            );
        }
        foreach (float angle in new[] { 0f, 90, 180, 270 })
        {
            Vector3 r = Bearing(angle),
                t = Bearing(angle + 90);
            b.CylinderMark(angle, 1.329f, 9.78f, 11.42f, 79, 0, 0, marks);
            b.CylinderMark(angle, 1.398f, 4.0f, 4.75f, 57, 0, 1, marks);
            Vector3 rail = r * 1.415f;
            b.Bar(rail + Y * 1.72f, rail + Y * 5.92f, .039f, steel, 7);
            b.Bar(rail + t * .092f + Y * 2.04f, rail + t * .092f + Y * 5.72f, .032f, copper, 6);
            for (int j = 0; j < 4; j++)
            {
                var q = rail + Y * (2.22f + j * 1.04f);
                b.Bar(q - t * .075f, q + t * .166f, .043f, carbon, 6);
            }
            b.Bar(r * 1.12f + Y * 1.29f, r * .82f + Y * .80f, .065f, carbon);
            Vector3 a = r * 1.25f + Y * 1.61f,
                c = r * 1.27f + Y * 3.03f,
                d = r * 1.96f + Y * .69f,
                e = r * 1.84f + Y * .51f;
            b.Face(a, c, d, e, t, ceramic);
            b.Face(e, d, c, a, -t, ceramic);
            b.Bar(e, d, .034f, orange);
        }
        for (int side = -1; side <= 1; side += 2)
            foreach (float h in new[] { 2.72f, 6.70f })
            {
                var hinge = P(side * 1.33f, h, 0);
                b.Box(hinge, P(.18f, .22f, .49f), carbon);
                b.Bar(
                    hinge + Vector3.forward * .17f,
                    hinge + Vector3.right * side * .44f + Y * .18f,
                    .061f,
                    steel
                );
                b.Bar(
                    hinge + Vector3.back * .17f,
                    hinge + Vector3.right * side * .44f + Y * .18f,
                    .061f,
                    steel
                );
            }
        foreach (var loc in MainJets)
            Bell(b, P(loc.x, 0, loc.y), loc == Vector2.zero ? 1.09f : .93f);
        return b.FinishMesh(
            "AURORA / instrument fairing, two tank stages and five-bell thrust frame"
        );
    }

    public static Mesh Booster()
    {
        var b = new RoverMesh();
        b.Turned(
            Vector3.zero,
            new[] { R(.44f, .64f), R(.59f, 1.1f), R(.66f, 1.58f), R(.66f, 2.10f) },
            32,
            carbon
        );
        b.Turned(
            Vector3.zero,
            new[] { R(.65f, 2.08f), R(.70f, 2.22f), R(.70f, 6.68f), R(.69f, 7.10f) },
            32,
            cream
        );
        b.Turned(
            Vector3.zero,
            new[]
            {
                R(.69f, 7.08f),
                R(.71f, 7.17f),
                R(.70f, 7.86f),
                R(.58f, 8.50f),
                R(.31f, 9.13f),
                R(.05f, 9.56f),
                R(.006f, 9.61f),
            },
            32,
            orange
        );
        foreach (float y in new[] { 2.14f, 3.04f, 5.30f, 6.91f })
            Ring(b, Vector3.zero, .727f, y, .069f, steel, 30);
        foreach (float a in new[] { 45f, 135, 225, 315 })
        {
            Vector3 r = Bearing(a);
            b.Bar(r * .72f + Y * 1.64f, r * .72f + Y * 6.87f, .034f, carbon);
            b.CylinderMark(a, .719f, 3.55f, 4.26f, 63, 0, 2, marks);
        }
        Bell(b, Vector3.zero, 1.30f);
        return b.FinishMesh("AURORA / independent recovery booster");
    }

    public static Mesh Plume(bool core)
    {
        var vertices = new System.Collections.Generic.List<Vector3>();
        var normals = new System.Collections.Generic.List<Vector3>();
        var uv = new System.Collections.Generic.List<Vector2>();
        var tri = new System.Collections.Generic.List<int>();
        var positions = core ? MainJets : new[] { Vector2.zero };
        const int sides = 18,
            rows = 8;
        foreach (var at in positions)
        {
            int first = vertices.Count;
            for (int j = 0; j < rows; j++)
            for (int i = 0; i <= sides; i++)
            {
                float t = (float)j / (rows - 1),
                    a = (float)i / sides;
                Vector3 normal = Bearing(a * 360);
                float radius =
                    (core ? .35f : .44f)
                    * Mathf.Lerp(1, .06f, t)
                    * (.96f + .18f * Mathf.Sin(t * 11));
                vertices.Add(P(at.x, -t, at.y) + normal * radius);
                normals.Add(normal);
                uv.Add(new Vector2(a, t));
                if (i == 0 || j == 0)
                    continue;
                int cur = first + j * (sides + 1) + i,
                    old = cur - sides - 1;
                tri.Add(old - 1);
                tri.Add(old);
                tri.Add(cur);
                tri.Add(old - 1);
                tri.Add(cur);
                tri.Add(cur - 1);
            }
        }
        var m = new Mesh { name = core ? "Coalescing main exhaust" : "Outboard exhaust" };
        m.SetVertices(vertices);
        m.SetNormals(normals);
        m.SetUVs(0, uv);
        m.SetTriangles(tri, 0);
        m.RecalculateBounds();
        m.UploadMeshData(true);
        return m;
    }

    // The back of every flown/previewed player blueprint gets a recessed bell with liner, stepped outer rim
    // and slotted cowl. Its previous exhaust emitter and flight attachment points remain authoritative.
    public static Mesh ShipNozzle()
    {
        var b = new RoverMesh();
        b.Turned(
            Vector3.zero,
            new[]
            {
                R(.12f, -.16f),
                R(.18f, -.12f),
                R(.21f, -.085f),
                R(.245f, 0),
                R(.253f, .025f),
                R(.266f, .03f),
                R(.27f, 0),
                R(.246f, -.07f),
                R(.196f, -.17f),
            },
            28,
            steel
        );
        return b.FinishMesh("Petalled survey-drive sleeve", true);
    }

    public static void DetailShip(
        FrontierArt.Batch b,
        Mesh sleeve,
        float width,
        float length,
        int design
    )
    {
        var aft = Quaternion.Euler(-90, 0, 0);
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 nozzle = P(side * width, -.10f, -length * .532f - .072f);
            b.Add(sleeve, nozzle, Vector3.one * 1.34f, 0, aft);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36 * Mathf.Deg2Rad;
                var radial = P(Mathf.Cos(a), Mathf.Sin(a), 0);
                b.Beam(
                    nozzle + radial * .326f + Vector3.forward * .14f,
                    nozzle + radial * .347f - Vector3.forward * .012f,
                    .036f,
                    i % 2 == 0 ? 2 : 0
                );
            }
            Vector3 root = P(side * (width + .03f), .04f, -length * .18f),
                tip = P(side * (width + .59f), .68f, -length * .44f);
            b.Beam(root, tip, .13f, 0);
            b.Beam(tip, tip + Vector3.back * .23f, .11f, 1);
            b.Beam(
                P(side * .33f, .42f, -length * .32f),
                P(side * (width + .16f), .26f, -length * .42f),
                .085f,
                5
            );
            for (int j = 0; j < 5; j++)
                b.Box(
                    P(side * (width + .11f), .21f, -length * .39f + j * .088f),
                    P(.18f, .024f, .038f),
                    2,
                    Quaternion.Euler(0, side * 14, 0)
                );
            b.Box(
                P(side * (design == 3 ? 2.20f : 1.69f), .04f, -.85f),
                P(.075f, .075f, .24f),
                side < 0 ? 5 : 4
            );
        }
    }
}
