using UnityEngine;
using F = RoverMesh.Finish;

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

    public static readonly Vector3 ScannerSocket = new Vector3(.69f, 2.282f, -.64f);
    public static readonly Vector3 WiperAxis = new Vector3(0, .48f, .88f).normalized;
    public static Vector3 WiperSocket => EndPoint(true, -.65f, .18f) + WiperAxis * .045f;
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
        Pressing(
            b,
            0,
            new[]
            {
                S(.71f, -.32f, -.06f, -2.48f),
                S(1.13f, -.40f, .15f, -2.25f),
                S(1.27f, -.41f, .36f, -1.65f),
                S(1.31f, -.36f, .42f, -.22f),
                S(1.32f, -.34f, .46f, 1.28f),
                S(1.11f, -.18f, .40f, 2.21f),
                S(.68f, -.03f, .31f, 2.53f),
            },
            basalt
        );
        Pressing(
            b,
            0,
            new[]
            {
                S(.77f, .03f, .50f, -2.48f),
                S(1.20f, .095f, .76f, -2.22f),
                S(1.34f, .18f, .85f, -1.69f),
                S(1.32f, .22f, .96f, -.66f),
                S(1.33f, .22f, .98f, .55f),
                S(1.27f, .19f, .89f, 1.41f),
                S(1.14f, .17f, .77f, 1.97f),
                S(.88f, .19f, .55f, 2.43f),
                S(.62f, .24f, .43f, 2.56f),
            },
            chalk,
            .47f,
            passengerWell: true
        );
        Pressing(
            b,
            0,
            new[]
            {
                S(.60f, .69f, .78f, 1.37f),
                S(.86f, .70f, .89f, 1.60f),
                S(.78f, .59f, .79f, 1.98f),
                S(.55f, .45f, .56f, 2.37f),
                S(.41f, .43f, .47f, 2.45f),
            },
            mineral
        );
        FieldCanopy(b, false);
        CabinInterior(b, 0, true, 2.05f);
        FieldFootwell(b);
        FieldRear(b);
        FieldNose(b);
        foreach (int side in new[] { -1, 1 })
        {
            Fairings(b, side);
            FieldSide(b, side);
        }
        FieldRoof(b);
        return Save(b, "WAYFARER 06 / all-terrain survey carrier");
    }

    // Each pair gives a lower sill and roof endpoint. The shorter upper span sweeps the
    // windshields forward and aft while retaining room for both occupied rows.
    static readonly float[] sillZ =  { -1.79f, -1.04f, -.69f, .10f, 1.56f },
        roofZ =  { -1.20f, -.96f, -.64f, .08f, .92f },
        sillWidth =  { 1.12f, 1.26f, 1.29f, 1.30f, 1.16f },
        topWidth =  { .87f, .99f, 1.025f, 1.045f, .91f },
        sillY =  { .82f, .90f, .94f, .96f, .91f },
        topY =  { 1.98f, 2.09f, 2.12f, 2.14f, 1.99f };

    static Vector3 SidePoint(int s, int k, float v)
    {
        return P(
            s * (Mathf.Lerp(sillWidth[k], topWidth[k], v) + .057f * Mathf.Sin(v * Mathf.PI)),
            Mathf.Lerp(sillY[k], topY[k], v),
            Mathf.Lerp(sillZ[k], roofZ[k], v)
        );
    }

    static Vector3 EndPoint(bool front, float u, float v)
    {
        int k = front ? 4 : 0;
        Vector3 edge = SidePoint(1, k, v);
        float brow = 1 - u * u;
        return P(
            edge.x * u,
            edge.y + .105f * brow * v,
            edge.z + (front ? 1 : -1) * brow * (.05f + .045f * Mathf.Sin(v * Mathf.PI))
        );
    }

    static void FieldCanopy(RoverMesh b, bool glassOnly)
    {
        float[] bands = { 0, .12f, .18f, .80f, .86f, .96f, 1 };
        foreach (int s in new[] { -1, 1 })
        {
            for (int k = 0; k < sillZ.Length - 1; k++)
            {
                for (int j = 0; j < bands.Length - 1; j++)
                {
                    bool glass = k != 1 && j == 2;
                    if (glass != glassOnly)
                        continue;
                    float v = bands[j],
                        w = bands[j + 1];
                    var a = SidePoint(s, k, v);
                    var c = SidePoint(s, k + 1, v);
                    var d = SidePoint(s, k + 1, w);
                    var e = SidePoint(s, k, w);
                    F finish =
                        k == 1 ? mineral
                        : j == 1 || j == 3 ? vent
                        : j == 0 ? reed
                        : chalk;
                    b.Face(a, c, d, e, s * X, glass ? enamel : finish);
                    if (!glass && j >= 2)
                        b.Face(e, d, c, a, -s * X, basalt);
                }
            }
            if (!glassOnly)
            {
                // A distinct central door post and real external release sit between the two occupants.
                b.Bar(SidePoint(s, 3, .16f), SidePoint(s, 3, .83f), .046f, basalt, 10);
                b.Bar(SidePoint(s, 1, .04f), SidePoint(s, 1, .97f), .034f, alloy, 8);
                b.Bar(SidePoint(s, 0, .04f), SidePoint(s, 0, .96f), .039f, basalt, 8);
                b.Bar(SidePoint(s, 4, .04f), SidePoint(s, 4, .96f), .042f, basalt, 8);
            }
        }
        float[] across = { -1, -.86f, -.79f, -.72f, -.55f, 0, .55f, .72f, .79f, .86f, 1 };
        foreach (bool front in new[] { false, true })
        {
            float[] rows = front
                ? new[] { 0, .115f, .16f, .85f, .90f, 1 }
                : new[] { 0, .13f, .245f, .30f, .76f, .82f, .93f, 1 };
            for (int i = 0; i < across.Length - 1; i++)
            for (int j = 0; j < rows.Length - 1; j++)
            {
                float u = across[i],
                    v = rows[j],
                    end = across[i + 1],
                    hi = rows[j + 1],
                    lateral = Mathf.Abs((u + end) * .5f);
                bool window = front ? lateral < .86f && j == 2 : lateral < .72f && j == 3;
                if (window != glassOnly)
                    continue;
                bool seal = front
                    ? lateral < .87f && j >= 1 && j <= 3
                    : lateral < .79f && j >= 2 && j <= 4;
                F finish =
                    seal ? vent
                    : lateral > .79f && lateral < .86f ? mineral
                    : j == 0 ? reed
                    : chalk;
                var a = EndPoint(front, u, v);
                var c = EndPoint(front, end, v);
                var d = EndPoint(front, end, hi);
                var e = EndPoint(front, u, hi);
                Vector3 n = front ? Z : -Z;
                b.Face(a, c, d, e, n, window ? enamel : finish);
                if (!window)
                    b.Face(e, d, c, a, -n, basalt);
            }
        }
        if (glassOnly)
            return;
        // The pressure roof has a soft transverse curvature, crisp drip rails and a continuous
        // orange shoulder. Its crown frames the six wheels even in the default high chase camera.
        float[] width = { -1, -.91f, -.76f, -.68f, -.42f, 0, .42f, .68f, .76f, .91f, 1 };
        Vector3 Roof(int k, float u) =>
            P(
                topWidth[k] * u,
                topY[k] + .105f * (1 - u * u),
                roofZ[k]
                    + (
                        k == 0 ? -.05f
                        : k == roofZ.Length - 1 ? .05f
                        : 0
                    ) * (1 - u * u)
            );
        for (int k = 0; k < roofZ.Length - 1; k++)
        for (int i = 0; i < width.Length - 1; i++)
        {
            float u = width[i],
                w = width[i + 1],
                side = Mathf.Abs((u + w) * .5f);
            F finish =
                side > .91f ? basalt
                : side > .76f ? mineral
                : side > .68f ? ochre
                : chalk;
            var a = Roof(k, u);
            var c = Roof(k, w);
            var d = Roof(k + 1, w);
            var e = Roof(k + 1, u);
            var na = (Y + X * .22f * u).normalized;
            var nc = (Y + X * .22f * w).normalized;
            b.SmoothFace(a, c, d, e, na, nc, nc, na, finish);
            b.Face(e - Y * .024f, d - Y * .024f, c - Y * .024f, a - Y * .024f, -Y, basalt);
        }
    }

    static void FieldSide(RoverMesh b, int s)
    {
        Vector3 FacePoint(float y, float z) => P(s * (1.353f - .050f * Mathf.Abs(z) / 2), y, z);
        Vector3[] blade =
        {
            FacePoint(.19f, -1.61f),
            FacePoint(.37f, -1.77f),
            FacePoint(.66f, -1.39f),
            FacePoint(.69f, .36f),
            FacePoint(.77f, .81f),
            FacePoint(.58f, 1.28f),
            FacePoint(.23f, 1.05f),
        };
        EdgePlate(b, blade, s * X, .059f, reed, basalt);
        b.Mark(FacePoint(.475f, -.31f) + s * X * .026f, -s * Z * .58f, Y * .17f, 0, 0, decals);
        CastRail(
            b,
            new[]
            {
                P(s * 1.18f, -.07f, -1.73f),
                P(s * 1.44f, -.115f, -1.26f),
                P(s * 1.45f, -.115f, 1.11f),
                P(s * 1.22f, .01f, 1.53f),
            },
            .059f,
            alloy
        );
        for (int j = 0; j < 5; j++)
        {
            float z = -.87f + j * .395f;
            b.Bar(P(s * 1.21f, -.052f, z), P(s * 1.43f, -.107f, z + .11f), .031f, basalt, 7);
        }
        var runner = new[]
        {
            P(s * 1.43f, .22f, -1.20f),
            P(s * 1.44f, .19f, -.85f),
            P(s * 1.45f, .17f, .71f),
            P(s * 1.40f, .23f, 1.10f),
        };
        CastRail(b, runner, .022f, ochre);
        foreach (float z in new[] { -.86f, .52f })
        {
            Vector3 p = FacePoint(.775f, z);
            CastRail(
                b,
                new[]
                {
                    p + P(0, 0, -.10f),
                    p + P(s * .064f, .030f, -.07f),
                    p + P(s * .064f, .030f, .09f),
                    p + P(0, 0, .11f),
                },
                .023f,
                basalt
            );
        }
        CastRail(
            b,
            new[]
            {
                P(s * 1.12f, 1.04f, 1.13f),
                P(s * 1.34f, 1.17f, 1.04f),
                P(s * 1.40f, 1.20f, 1.03f),
            },
            .033f,
            basalt
        );
        b.Oval(P(s * 1.42f, 1.20f, 1.04f), P(.25f, .15f, .167f), mineral);
        b.Face(
            P(s * 1.42f - .097f, 1.15f, .997f),
            P(s * 1.42f + .097f, 1.15f, .997f),
            P(s * 1.42f + .089f, 1.239f, .997f),
            P(s * 1.42f - .089f, 1.239f, .997f),
            -Z,
            chrome
        );
    }

    static void Fairings(RoverMesh b, int s)
    {
        // Three removable shoulders, each with a rolled accent and a replaceable rubber edge.
        for (int row = 0; row < 3; row++)
        {
            float hub = 1.35f - row * 1.35f;
            float[] axleX = { 1.20f, 1.38f, 1.53f, 1.75f, 1.90f, 1.98f, 1.993f };
            float[] radii = { .70f, .78f, .79f, .76f, .704f, .643f, .595f };
            Vector3 Bend(float a, int k)
            {
                a *= Mathf.Deg2Rad;
                return P(
                    s * axleX[k],
                    -.43f + Mathf.Cos(a) * radii[k],
                    hub + Mathf.Sin(a) * radii[k]
                );
            }
            Vector3 Out(float a, int k)
            {
                a *= Mathf.Deg2Rad;
                float lateral = Mathf.Clamp01((k - 2) * .245f);
                return P(
                    s * lateral,
                    Mathf.Cos(a) * (1 - lateral),
                    Mathf.Sin(a) * (1 - lateral)
                ).normalized;
            }
            for (int i = 0; i < 12; i++)
            for (int k = 0; k < axleX.Length - 1; k++)
            {
                float a = -63f + 10.5f * i,
                    c = a + 10.5f;
                F finish =
                    k >= 5 ? grip
                    : k == 4 ? basalt
                    : k == 3 ? mineral
                    : row == 1 ? reed
                    : chalk;
                b.SmoothFace(
                    Bend(a, k),
                    Bend(c, k),
                    Bend(c, k + 1),
                    Bend(a, k + 1),
                    Out(a, k),
                    Out(c, k),
                    Out(c, k + 1),
                    Out(a, k + 1),
                    finish
                );
            }
            foreach (float angle in new[] { -63f, 63f })
                for (int k = 0; k < axleX.Length - 1; k++)
                {
                    var a = Bend(angle, k);
                    var c = Bend(angle, k + 1);
                    b.Face(a, c, c - Y * .066f, a - Y * .066f, Mathf.Sign(angle) * Z, basalt);
                }
            for (int i = 0; i < 5; i++)
            {
                var p = Bend(-49f + i * 24.5f, 5) + s * X * .012f;
                b.Lens(p, s * X, .014f, alloy, 7);
            }
        }
    }
}
