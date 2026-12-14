using UnityEngine;
using F = RoverMesh.Finish;
using M = MotorPanels;

// Survey 06 is a pressure-bodied overland carrier. It uses the same six native wheel stations,
// shell articulation, four crew seats and camera offsets as the deployable flight vehicle.
internal sealed partial class RoverVehicleArt
{
    static readonly F chalk = Coat(0xd9d8c4, .24f, .49f, 0, -1),
        mineral = Coat(0xc96334, .30f, .49f, 0, -1),
        ochre = Coat(0xe5ae50, .27f, .51f, 0, -1),
        reed = Coat(0x486e67, .29f, .52f, 0, -1),
        basalt = Coat(0x394748, .33f, .36f, 0, -1),
        grip = Coat(0x353b38, .025f, .34f),
        contact = Coat(0x454a43, .03f, .31f),
        vent = Coat(0x19272a, .12f, .32f),
        stop = Coat(0xff4335, .07f, .66f, 4.2f, 1),
        marker = Coat(0xf76737, .07f, .65f, .97f);

    public static readonly Vector3 ScannerSocket = new Vector3(.69f, 1.991f, -.67f);
    public static readonly Vector3 WiperAxis = new Vector3(0, .66f, .75f).normalized;
    public static Vector3 WiperSocket => EndPoint(true, -.61f, .114f) + WiperAxis * .045f;
    Mesh scanner,
        wiper;

    // Sweeping a rounded rectangle through authored sections gives each metal stamping real
    // longitudinal camber. Derivative normals stay continuous around the rolled shoulders.
    static void Pressing(
        RoverMesh b,
        float x,
        Vector4[] profile,
        F finish,
        float exponent = .52f,
        int sides = 24,
        bool passengerWell = false
    )
    {
        Vector3 Point(int station, float angle)
        {
            var p = profile[station];
            float u = Mathf.Cos(angle),
                v = Mathf.Sin(angle);
            return P(
                x + p.x * Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), exponent),
                (p.y + p.z) * .5f
                    + (p.z - p.y) * .5f * Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), exponent),
                p.w
            );
        }
        Vector3 Normal(int station, float angle)
        {
            var p = profile[station];
            float u = Mathf.Cos(angle),
                v = Mathf.Sin(angle);
            float nx = Mathf.Sign(u) * Mathf.Pow(Mathf.Abs(u), 2 - exponent) / p.x;
            float ny = Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), 2 - exponent) * 2 / (p.z - p.y);
            Vector3 tangent =
                Point(Mathf.Min(station + 1, profile.Length - 1), angle)
                - Point(Mathf.Max(station - 1, 0), angle);
            return P(nx, ny, -(nx * tangent.x + ny * tangent.y) / tangent.z).normalized;
        }
        for (int k = 0; k < profile.Length - 1; k++)
        for (int j = 0; j < sides; j++)
        {
            float a = j * 2 * Mathf.PI / sides,
                c = (j + 1) * 2 * Mathf.PI / sides;
            if (passengerWell && profile[k].w >= -1.70f && profile[k + 1].w <= 1.42f)
            {
                float middle = (a + c) * .5f;
                if (
                    Mathf.Sin(middle) > 0
                    && Mathf.Pow(Mathf.Abs(Mathf.Cos(middle)), exponent) < .89f
                )
                    continue;
            }
            b.SmoothFace(
                Point(k, a),
                Point(k, c),
                Point(k + 1, c),
                Point(k + 1, a),
                Normal(k, a),
                Normal(k, c),
                Normal(k + 1, c),
                Normal(k + 1, a),
                finish
            );
        }
        foreach (int k in new[] { 0, profile.Length - 1 })
        {
            Vector3 centre = P(x, (profile[k].y + profile[k].z) * .5f, profile[k].w);
            for (int j = 0; j < sides; j += 2)
                b.Face(
                    centre,
                    Point(k, j * 2 * Mathf.PI / sides),
                    Point(k, (j + 1) * 2 * Mathf.PI / sides),
                    Point(k, (j + 2) * 2 * Mathf.PI / sides),
                    k == 0 ? -Z : Z,
                    finish
                );
        }
    }

    static void CastRail(RoverMesh b, Vector3[] path, float radius, F material, int sides = 8)
    {
        for (int i = 1; i < path.Length; i++)
            b.Bar(path[i - 1], path[i], radius, material, sides);
    }

    static void EdgePlate(
        RoverMesh b,
        Vector3[] points,
        Vector3 normal,
        float thickness,
        F face,
        F edge
    )
    {
        normal.Normalize();
        Vector3 centre = Vector3.zero;
        foreach (var p in points)
            centre += p;
        centre /= points.Length;
        Vector3 back = -normal * thickness;
        for (int i = 0; i < points.Length; i++)
        {
            var a = points[i];
            var c = points[(i + 1) % points.Length];
            var mid = (a + c) * .5f;
            b.Face(centre, a, mid, c, normal, face);
            b.Face(a, a + back, c + back, c, mid - centre, edge);
        }
    }

    Mesh BuildFieldBody()
    {
        var b = new RoverMesh();
        // A projecting apron and flared haunches make a single pressure hull over
        // the native wheelbase. The seats and the clear canopy fit inside the rim.
        Pressing(
            b,
            0,
            new[]
            {
                S(1.16f, -.31f, -.04f, -2.65f),
                S(1.43f, -.41f, .29f, -2.37f),
                S(1.52f, -.385f, .27f, -1.62f),
                S(1.44f, -.36f, .28f, .55f),
                S(1.54f, -.29f, .34f, 1.98f),
                S(1.27f, -.11f, .35f, 2.57f),
                S(.95f, .05f, .20f, 2.73f),
            },
            M.Carbon,
            .48f
        );
        Pressing(
            b,
            0,
            new[]
            {
                S(1.27f, -.005f, .674f, -2.56f),
                S(1.49f, .008f, .846f, -2.31f),
                S(1.56f, .14f, .914f, -1.70f),
                S(1.572f, .161f, .997f, -.69f),
                S(1.53f, .162f, 1.005f, .56f),
                S(1.47f, .19f, .918f, 1.42f),
                S(1.423f, .156f, .843f, 1.78f),
                S(1.4f, .13f, .705f, 2.31f),
                S(1.28f, .17f, .601f, 2.56f),
                S(.95f, .23f, .491f, 2.685f),
            },
            M.Ceramic,
            .318f,
            32,
            true
        );
        FieldCanopy(b, false);
        MeridianInterior(b);
        FieldNose(b);
        FieldRear(b);
        foreach (int s in new[] { -1, 1 })
        {
            Sponson(b, s);
            Ducts(b, s);
        }
        FieldRoof(b);
        return Save(b, "Meridian 06 / pressurised six-wheel expedition carrier");
    }

    static readonly float[] sillZ =  { -1.89f, -1.52f, -1.18f, -.38f, -.23f, .81f, 1.75f },
        roofZ =  { -1.24f, -1.09f, -.84f, -.225f, -.097f, .53f, .94f },
        sillWidth =  { 1.28f, 1.396f, 1.42f, 1.435f, 1.439f, 1.392f, 1.247f },
        topWidth =  { .947f, 1.019f, 1.069f, 1.114f, 1.115f, 1.092f, .98f },
        sillY =  { .84f, .89f, .94f, .975f, .979f, .947f, .843f },
        topY =  { 1.715f, 1.793f, 1.837f, 1.877f, 1.878f, 1.844f, 1.769f };

    static Vector3 SidePoint(int side, int k, float v) =>
        P(
            side * (Mathf.Lerp(sillWidth[k], topWidth[k], v) + .034f * Mathf.Sin(v * Mathf.PI)),
            Mathf.Lerp(sillY[k], topY[k], v),
            Mathf.Lerp(sillZ[k], roofZ[k], v)
        );

    static Vector3 EndPoint(bool front, float u, float v)
    {
        var p = SidePoint(1, front ? 6 : 0, v);
        float arch = 1 - u * u;
        return P(
            p.x * u,
            p.y + .086f * arch * v,
            p.z + (front ? 1 : -1) * arch * (.105f + .04f * Mathf.Sin(v * Mathf.PI))
        );
    }

    static void FieldCanopy(RoverMesh b, bool glassOnly)
    {
        // The roof and all window boundaries evaluate the same curved edges.
        float[] rows = { 0, .078f, .145f, .487f, .828f, .901f, .962f, 1 };
        foreach (int s in new[] { -1, 1 })
            for (int k = 0; k < 6; k++)
            for (int j = 0; j < rows.Length - 1; j++)
            {
                bool pane = (k == 2 || k == 4 || k == 5) && (j == 2 || j == 3);
                if (pane != glassOnly)
                    continue;
                F finish =
                    pane ? enamel
                    : k == 0 ? M.Tub
                    : k == 1 && j < 6 ? M.Ceramic
                    : j == 5 ? M.Ember
                    : j == 6 ? M.Carbon
                    : j == 0 ? M.Tub
                    : M.Seam;
                Vector3 a = SidePoint(s, k, rows[j]),
                    c = SidePoint(s, k + 1, rows[j]);
                Vector3 d = SidePoint(s, k + 1, rows[j + 1]),
                    e = SidePoint(s, k, rows[j + 1]);
                b.Face(a, c, d, e, X * s, finish);
                if (!pane)
                    b.Face(e, d, c, a, -X * s, M.Carbon);
            }
        foreach (bool front in new[] { true, false })
        {
            for (int i = 0; i < 24; i++)
            for (int j = 0; j < rows.Length - 1; j++)
            {
                float u = i / 12f - 1,
                    v = (i + 1) / 12f - 1;
                float edge = Mathf.Abs((u + v) * .5f);
                bool pane = edge < (front ? .94f : .775f) && (j == 2 || j == 3);
                if (pane != glassOnly)
                    continue;
                var a = EndPoint(front, u, rows[j]);
                var c = EndPoint(front, v, rows[j]);
                var d = EndPoint(front, v, rows[j + 1]);
                var e = EndPoint(front, u, rows[j + 1]);
                F trim =
                    j == 0 ? M.Tub
                    : j == 5 && edge > .77f ? M.Ember
                    : j == 6 ? M.Carbon
                    : M.Seam;
                b.Face(a, c, d, e, front ? Z : -Z, pane ? enamel : trim);
                if (!pane)
                    b.Face(e, d, c, a, front ? -Z : Z, M.Carbon);
            }
        }
        if (glassOnly)
            return;
        Vector3 canopy(int k, float u) =>
            P(
                topWidth[k] * u,
                topY[k] + .086f * (1 - u * u),
                roofZ[k]
                    + (
                        k == 0 ? -.105f
                        : k == 6 ? .105f
                        : 0
                    ) * (1 - u * u)
            );
        for (int k = 0; k < 6; k++)
        for (int i = 0; i < 24; i++)
        {
            float u = i / 12f - 1,
                v = (i + 1) / 12f - 1,
                t = Mathf.Abs((u + v) * .5f);
            F skin =
                t > .90f ? M.Tub
                : t > .84f ? M.Ember
                : t < .62f ? M.Carbon
                : M.Ceramic;
            var a = canopy(k, u);
            var c = canopy(k, v);
            var d = canopy(k + 1, v);
            var e = canopy(k + 1, u);
            b.Face(a, c, d, e, Y, skin);
            b.Face(a - Y * .032f, c - Y * .032f, d - Y * .032f, e - Y * .032f, -Y, M.Seam);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            // Separate door seals, sill return, inset sliding release and wing cameras.
            for (int k = 0; k < 6; k++)
            {
                var a = SidePoint(s, k, 0);
                var e = SidePoint(s, k + 1, 0);
                b.Face(a, e, e - Y * .181f, a - Y * .181f, s * X, M.Tub);
                b.Face(e, a, a - Y * .19f, e - Y * .19f, -s * X, M.Carbon);
                b.Bar(a, e, .022f, M.Seam, 6);
            }
            for (int j = 0; j < rows.Length - 1; j++)
            {
                b.Bar(SidePoint(s, 6, rows[j]), SidePoint(s, 6, rows[j + 1]), .036f, M.Tub, 7);
                b.Bar(SidePoint(s, 2, rows[j]), SidePoint(s, 2, rows[j + 1]), .023f, M.Seam, 7);
            }
            var arm = SidePoint(s, 5, .24f);
            b.Bar(arm, arm + P(s * .369f, .075f, -.045f), .033f, M.Carbon, 7);
            var pod = arm + P(s * .35f, .1f, -.04f);
            b.Oval(pod, P(.152f, .066f, .14f), M.Tub);
            b.Lens(pod - Z * .132f, -Z, .047f, M.Window, 12);
            b.Bar(pod + P(-.09f, .006f, .102f), pod + P(.09f, .006f, .102f), .011f, M.Signal, 6);
        }
    }
}
