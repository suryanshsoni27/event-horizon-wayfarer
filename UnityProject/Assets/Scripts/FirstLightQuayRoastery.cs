using UnityEngine;
using F = RoverMesh.Finish;

public sealed partial class FirstLightQuay
{
    // The upper floor is a drying loft. The copper roasting flue runs all the
    // way from the drum behind the pass to the capped chimney on the roof.
    void Daybreak(RoverMesh m)
    {
        var loft = new RoverMesh();
        var signs = new RoverMesh();
        var vapour = new RoverMesh();
        var loftPane = new RoverMesh();
        var teal = Coat(33, 91, 88, .34f, .45f);
        var wine = Coat(152, 62, 33, .47f, .54f);
        var lit = Coat(245, 199, 108, .09f, .35f, 0, .85f);
        var center = V(19.34f, 3.75f, 12.28f);
        const float w = 10.28f,
            d = 7.1f;
        Cushion(loft, center + U * .17f, V(12.89f, .38f, 9.68f), 1.17f, BlueStone);
        Cushion(loft, center + U * .39f, V(12.96f, .077f, 9.76f), 1.19f, AgedGold);
        Cushion(loft, center + U * 2.85f, V(13.54f, .28f, 10.37f), 1.52f, teal);
        Cushion(loft, center + U * 2.706f, V(13.40f, .069f, 10.18f), 1.44f, lit);
        Cushion(loft, center + U * 3.03f, V(13.28f, .136f, 10.13f), 1.38f, AgedGold);
        Cushion(loft, center + U * 3.16f, V(12.77f, .191f, 9.52f), 1.21f, BlueStone);
        // Two semicircular ventilator ridges have individual louver caps.
        for (int sign = -1; sign <= 1; sign += 2)
        {
            var ridge = center + V(0, 3.27f, sign * 1.65f);
            for (int i = 0; i < 10; i++)
            {
                float a = i * Mathf.PI / 10,
                    b = (i + 1) * Mathf.PI / 10;
                Vector3 Crown(float angle, float side) =>
                    ridge + V(side * 4.76f, Mathf.Sin(angle) * .81f, Mathf.Cos(angle) * 1.24f);
                loft.Face(
                    Crown(a, -1),
                    Crown(b, -1),
                    Crown(b, 1),
                    Crown(a, 1),
                    Crown(a, 0) - ridge,
                    i < 4 ? Ink : teal
                );
                if (i < 3)
                    loft.Bar(Crown(a, -1), Crown(a, 1), .047f, Brass, 6);
                foreach (int s in new[] { -1, 1 })
                    loft.Face(
                        Crown(a, s),
                        Crown(b, s),
                        ridge + X * (4.76f * s) - Z * .04f,
                        ridge + X * (4.76f * s) + Z * .04f,
                        X * s,
                        teal
                    );
            }
        }
        for (int j = 0; j < 4; j++)
        {
            var face = Quaternion.Euler(0, 90 * j, 0) * Z;
            var right = Vector3.Cross(U, face);
            float width = (j % 2 == 0 ? w : d),
                depth = (j % 2 == 0 ? d : w);
            var f = new Front(center + face * (depth * .5f + 1.12f), face);
            int count = j % 2 == 0 ? 9 : 6;
            float pitch = width / count;
            f.Box(loft, 0, 1.55f, -.65f, width, 2.34f, .13f, SmokedAsh);
            f.Box(loft, 0, 1.55f, -.48f, width, 2.34f, .13f, Ink);
            for (int k = 0; k < count; k++)
            {
                float x = (k - (count - 1) * .50f) * pitch;
                var gap = f.At(x, 1.55f, -.09f);
                f.Box(loft, x - pitch * .5f, 1.55f, -.095f, .106f, 2.34f, .27f, teal);
                f.Box(loft, x - pitch * .5f, 1.55f, .047f, .044f, 2.34f, .026f, AgedGold);
                // Shelves inside the backlit curved clerestory. Stagger the drying racks.
                f.Box(
                    loft,
                    x,
                    2.29f,
                    -.327f,
                    pitch - .09f,
                    .27f,
                    .023f,
                    (k + 2 * j) % 4 == 0 ? OldTeak : lit
                );
                if ((k + 3 * j) % 3 != 1)
                {
                    f.Box(loft, x, 1.38f, -.223f, pitch - .07f, .068f, .23f, OldTeak);
                    for (int bag = 0; bag < 4; bag++)
                        f.Box(
                            loft,
                            x - .336f + bag * .219f,
                            1.555f,
                            -.196f,
                            .192f,
                            .28f + .04f * (bag % 2),
                            .13f,
                            (bag + j) % 3 == 1 ? Clay : Canvas
                        );
                }
                var edge = right * (pitch * .5f - .04f);
                loftPane.Face(
                    gap - edge - U * 1.15f,
                    gap + edge - U * 1.15f,
                    gap + edge + U * 1.15f,
                    gap - edge + U * 1.15f,
                    face,
                    Enamel
                );
                if (k % 3 == 2)
                    for (int b = 0; b < 5; b++)
                        f.Box(
                            loft,
                            x,
                            1.92f + b * .149f,
                            .076f,
                            pitch - .05f,
                            .086f,
                            .152f,
                            OldTeak
                        );
            }
            f.Box(loft, 0, .492f, .021f, width, .139f, .12f, teal);
            f.Box(loft, 0, 2.105f, -.011f, width, .052f, .095f, teal);
            // Fluted round masonry corners follow the curved soffit profile.
            var corner = center + face * (depth * .5f) + right * (width * .5f);
            for (int i = 0; i < 10; i++)
            {
                Vector3 radial(float t) =>
                    face * Mathf.Cos(t * Mathf.PI / 20) + right * Mathf.Sin(t * Mathf.PI / 20);
                var a = corner + radial(i) * 1.134f;
                var b = corner + radial(i + 1) * 1.134f;
                loft.Face(a + U * .4f, b + U * .4f, b + U * 2.73f, a + U * 2.73f, radial(i), teal);
                loft.Bar(a + U * .4f, a + U * 2.73f, .034f, i % 5 == 0 ? Brass : OldTeak, 7);
            }
        }
        var sideSign = V(12.46f, 4.88f, 12.31f);
        EnamelPlate(loft, signs, sideSign, -X, 3.79f, 0, .25f);
        for (int j = -1; j <= 1; j += 2)
            loft.Bar(
                sideSign + Z * (1.44f * j),
                sideSign + Z * (1.44f * j) + X * .65f,
                .068f,
                Brass
            );
        var chimney = V(24.28f, 6.91f, 14.61f);
        Shaft(loft, chimney, chimney + U * 1.90f, .231f, wine, 18);
        for (int j = 0; j < 4; j++)
            Shaft(
                loft,
                chimney + U * (.23f + j * .52f),
                chimney + U * (.293f + j * .52f),
                .266f,
                Iron,
                16
            );
        loft.Turned(
            chimney + U * 1.82f,
            new[]
            {
                new Vector2(.351f, 0),
                new Vector2(.35f, .073f),
                new Vector2(.125f, .224f),
                new Vector2(.001f, .225f),
            },
            20,
            teal
        );
        Render(loft, Root, "Daybreak / glass drying loft, oak racks and copper chimney");
        Render(loftPane, Root, "Daybreak / high windows", glazing);

        // Framed blades on both open sides can be read from the street and fish hall.
        foreach (float x in new[] { 12.65f, 25.85f })
        foreach (float z in new[] { 7.44f, 17.10f })
        {
            var p = V(x, 0, z);
            m.Box(p + U * .28f, V(.302f, .56f, .302f), teal);
            m.Box(p + U * .57f, V(.32f, .050f, .32f), Brass);
            m.Box(p + U * 3.07f, V(.39f, .255f, .39f), teal);
            m.Box(p + U * 2.94f, V(.385f, .057f, .385f), Brass);
            m.Box(p + V(-.13f, 1.72f, 0), V(.023f, 2.31f, .031f), Brass);
            m.Bar(p + U * 2.37f, p + U * 3.196f + Z * (z < 10 ? .93f : -.93f), .058f, teal, 8);
            m.Bar(p + U * 2.394f, p + U * 3.196f + X * (x < 20 ? .93f : -.93f), .058f, teal, 8);
        }
        foreach (float z in new[] { 7.55f, 16.90f })
        {
            m.Box(V(19, 3.14f, z), V(13.63f, .14f, .23f), teal);
            m.Box(V(19, 3.069f, z), V(13.46f, .036f, .057f), lit);
        }
        m.Box(V(12.267f, 3.46f, 12.28f), V(.104f, .311f, 10.92f), BlueStone);
        m.Box(V(12.206f, 3.37f, 12.28f), V(.032f, .057f, 10.92f), AgedGold);
        m.Box(V(12.65f, 3.136f, 12.28f), V(.261f, .135f, 10.97f), teal);
        var blade = V(12.65f, 2.678f, 15.46f);
        EnamelPlate(m, signs, blade - X * .048f, -X, 1.436f, 2, .18f);
        EnamelPlate(m, signs, blade + X * 0.048f, X, 1.436f, 2, .18f);
        for (int side = -1; side <= 1; side += 2)
        {
            var tip = blade + Z * (side * .414f);
            m.Bar(tip, tip + U * .54f, .017f, Brass, 7);
        }

        // The suspended menu floats above the working aisle, behind the actor marks.
        for (int j = 0; j < 2; j++)
        {
            var board = V(22.49f, 2.59f, 10.90f + j * 2.09f);
            EnamelPlate(m, signs, board, -X, 1.926f, 3 + j, .32f);
            m.Box(board + U * .522f, V(.19f, .043f, 1.95f), SmokedAsh);
            m.Box(board + V(-.086f, .498f, 0), V(.043f, .034f, 1.91f), lit);
            for (int s = -1; s <= 1; s += 2)
                m.Bar(
                    board + Z * (s * .66f) + U * .44f,
                    board + Z * (s * .66f) + U * .68f,
                    .018f,
                    Brass,
                    7
                );
        }
        for (int j = 0; j < 4; j++)
        {
            var p = V(19.22f, 3.215f, 9.85f + j * 1.66f);
            RoasterLamp(m, p, .39f + .048f * (j % 2), wine);
        }
        for (int j = 0; j < 3; j++)
            RoasterLamp(m, V(14.04f, 3.25f, 8.96f + j * 3.22f), .38f, teal);
        for (int j = 0; j < 2; j++)
        {
            m.Box(V(24.77f, 1.747f + j * .55f, 12.17f), V(.035f, .033f, 4.97f), lit);
            m.Box(V(24.81f, 1.793f + j * .55f, 12.17f), V(.093f, .085f, 4.99f), SmokedAsh);
        }
        // Condiments, pastry tickets and a reclaimed ship's boiler, now roasting beans.
        CoffeeEquipment(m, signs, vapour);
        ServiceBar(m, signs);
        PrintHouseArt(signs, "Daybreak / seasonal offerings and west pier blade signs");
        var steam = Own(new Material(Resources.Load<Shader>("FirstLight/SaltglassVapour")));
        var mesh = Render(vapour, Root, "Daybreak / steam release and extraction", steam);
        var renderer = mesh.GetComponent<MeshRenderer>();
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Lamp(V(20.94f, 2.25f, 10.29f), new Color(1, .79f, .54f), 3.67f, 1.94f);
    }

    static void RoasterLamp(RoverMesh m, Vector3 p, float drop, F shade)
    {
        Shaft(m, p, p + U * .06f, .091f, Iron, 10);
        m.Bar(p, p - U * drop, .012f, Ink, 6);
        var bottom = p - U * (drop + .368f);
        Shaft(m, bottom + U * .28f, bottom + U * .404f, .068f, AgedGold, 11);
        m.Turned(
            bottom,
            new[]
            {
                new Vector2(.32f, .003f),
                new Vector2(.321f, .039f),
                new Vector2(.283f, .055f),
                new Vector2(.212f, .112f),
                new Vector2(.185f, .220f),
                new Vector2(.123f, .295f),
                new Vector2(.06f, .31f),
            },
            20,
            shade
        );
        Shaft(m, bottom - U * .023f, bottom + U * .009f, .318f, AgedGold, 20);
        m.Lens(bottom - U * .024f, -U, .291f, Frosted, 20);
        m.Oval(bottom - U * .017f, V(.161f, .144f, .161f), Warm);
        for (int n = 0; n < 12; n++)
        {
            var ray = Quaternion.Euler(0, n * 30, 0) * X;
            m.Bar(
                bottom + ray * .217f + U * .118f,
                bottom + ray * .181f + U * .242f,
                .007f,
                Brass,
                4
            );
        }
    }

    static void CoffeeEquipment(RoverMesh m, RoverMesh signs, RoverMesh vapour)
    {
        // Servicing sightlines from the queue. Keep the area around Senn's hands clear.
        var oxblood = Coat(124, 47, 31, .43f, .53f);
        var p = V(24.28f, 1.157f, 14.61f);
        var drum = p + U * .531f;
        Cushion(m, p + U * .059f, V(.784f, .118f, 1.096f), .056f, Iron);
        for (int side = -1; side <= 1; side += 2)
            m.Box(p + V(0, .273f, .269f * side), V(.601f, .384f, .096f), Ink);
        Shaft(m, drum - X * .29f, drum + X * .34f, .39f, oxblood, 32);
        for (int j = 0; j < 3; j++)
            Shaft(
                m,
                drum + X * (-.32f + j * .30f),
                drum + X * (-.27f + j * .30f),
                .403f,
                Brass,
                32
            );
        Shaft(m, drum - X * .35f, drum - X * .303f, .331f, OldTeak, 28);
        m.Lens(drum - X * .354f, -X, .285f, BlueStone, 28);
        for (int i = 0; i < 12; i++)
        {
            var ray = Quaternion.Euler(i * 30, 0, 0) * U;
            m.Lens(drum - X * .356f + ray * .305f, -X, .014f, Chrome, 8);
            if (i % 3 == 0)
                m.Bar(
                    drum - X * .366f + ray * .047f,
                    drum - X * .366f + ray * .266f,
                    .016f,
                    AgedGold,
                    8
                );
        }
        Shaft(m, drum - X * .425f, drum - X * .346f, .061f, Chrome, 16);
        m.Bar(drum - X * .423f, drum - X * .43f + U * .218f, .021f, Brass, 8);
        Shaft(m, drum - X * .52f + U * .218f, drum - X * .417f + U * .218f, .028f, Walnut, 10);
        // Bellmouth intake, flue and a thin gauge tube.
        m.Turned(
            drum,
            new[]
            {
                new Vector2(.18f, .33f),
                new Vector2(.18f, .456f),
                new Vector2(.124f, .511f),
                new Vector2(.124f, 1.61f),
            },
            18,
            AgedGold
        );
        for (int j = 0; j < 3; j++)
            Shaft(
                m,
                drum + U * (.57f + j * .399f),
                drum + U * (.613f + j * .399f),
                .143f,
                Iron,
                18
            );
        var valve = drum + V(-.16f, .72f, .22f);
        m.Bar(valve, valve + V(.16f, 0, -.222f), .039f, Chrome, 8);
        Shaft(m, valve - X * .03f, valve + X * .043f, .114f, Brass, 18);
        m.Lens(valve - X * .031f, -X, .097f, Cloth, 18);
        m.Bar(valve - X * .04f, valve + V(-.04f, .066f, -.026f), .008f, Coral, 5);
        var boilerSpout = drum + V(-.224f, .578f, -.316f);
        m.Bar(boilerSpout, boilerSpout + V(.211f, 0, .31f), .022f, Chrome, 8);
        Vent(vapour, boilerSpout, .58f, .79f, 1);
        EnamelPlate(m, signs, p + V(-.40f, .062f, 0), -X, .201f, 14, .10f);

        // Grind to order. The stepped hopper profile aligns to the saucer tray.
        var mill = V(20.30f, 1.095f, 13.915f);
        Cushion(m, mill + U * .028f, V(.48f, .056f, .312f), .055f, Iron);
        var bowl = mill + X * .074f;
        m.Turned(
            bowl,
            new[]
            {
                new Vector2(.116f, .051f),
                new Vector2(.123f, .072f),
                new Vector2(.099f, .107f),
                new Vector2(.098f, .285f),
                new Vector2(.128f, .301f),
                new Vector2(.132f, .368f),
                new Vector2(.105f, .403f),
                new Vector2(.06f, .416f),
            },
            18,
            Celadon
        );
        Shaft(m, bowl + U * .404f, bowl + U * .459f, .10f, Chrome, 15);
        m.Turned(
            bowl,
            new[]
            {
                new Vector2(.059f, .449f),
                new Vector2(.134f, .538f),
                new Vector2(.134f, .618f),
                new Vector2(.122f, .625f),
                new Vector2(.001f, .626f),
            },
            20,
            SmokedAsh
        );
        Shaft(m, bowl + U * .627f, bowl + U * .655f, .142f, AgedGold, 20);
        m.Bar(mill + V(-.164f, .218f, 0), bowl + U * .33f, .035f, Chrome, 8);
        Vessel(m, mill + V(-.127f, .058f, 0), .066f, .109f, Chrome);
        for (int j = 0; j < 3; j++)
        {
            var bag = V(24.12f, 1.157f, 12.60f + j * .395f);
            Cushion(m, bag + U * .172f, V(.233f, .351f, .326f), .061f, Canvas);
            m.Box(bag + U * .374f, V(.133f, .071f, .307f), Canvas);
            m.Box(bag + U * .415f, V(.085f, .033f, .331f), OldTeak);
            EnamelPlate(m, signs, bag + V(-.119f, .204f, 0), -X, .265f, 5);
        }

        // Patisserie cards and a drip tray cast in fluted bronze under the till.
        for (int j = 0; j < 2; j++)
        {
            var card = V(19.858f, 1.18f, 14.585f + .54f * j);
            m.Box(card - U * .079f, V(.139f, .017f, .209f), AgedGold);
            m.Bar(card - U * .07f, card, .01f, Ink, 6);
            EnamelPlate(m, signs, card - X * .015f, -X, .19f, j == 0 ? 4 : 5);
        }
        var tray = V(20.28f, 1.108f, 9.942f);
        m.Box(tray, V(.54f, .025f, .38f), Ink);
        for (int j = 0; j < 13; j++)
            m.Box(tray + V(-.245f + j * .041f, .017f, 0), V(.016f, .016f, .364f), Brass);
        Mug(m, tray + V(-.16f, .025f, .04f), Cloth);
        for (int j = 0; j < 2; j++)
            Vessel(
                m,
                tray + V(.093f, .026f, -.09f + j * .18f),
                .061f,
                .093f + j * .1f,
                j == 1 ? Celadon : Chrome
            );
        for (int j = 0; j < 4; j++)
        {
            var decanter = V(24.06f, 1.157f, 8.803f + j * .271f);
            Vessel(m, decanter, .116f, .266f + j * .044f, j == 2 ? Ink : OldTeak, .60f);
            Shaft(
                m,
                decanter + U * (.248f + j * .044f),
                decanter + U * (.31f + j * .044f),
                .063f,
                Brass,
                12
            );
        }
        Vent(vapour, tray + V(-.16f, .13f, .04f), .297f, .331f, 2);
        Vent(vapour, V(20.151f, 1.334f, 12.64f), .288f, .36f, 3);
        Vent(vapour, V(20.08f, 1.269f, 13.58f), .378f, .577f, 4);
        m.Box(V(19.801f, 1.005f, 12.57f), V(.024f, .028f, 5.827f), Frosted);
        m.Box(V(19.814f, .159f, 12.57f), V(.024f, .061f, 5.84f), Brass);
        EnamelPlate(m, signs, V(19.788f, .574f, 12.874f), -X, 1.25f, 0, .104f);
    }

    // Intersecting plumes are view-weighted in SaltglassVapour. One mesh and
    // one transparent draw for all sources, with no particle system or CPU tick.
    static void Vent(RoverMesh vapour, Vector3 p, float w, float h, int seed)
    {
        var axis = Quaternion.Euler(0, seed * 37, 0);
        for (int j = 0; j < 2; j++)
        {
            var v = axis * (j == 0 ? X : Z) * (w * .5f);
            vapour.Face(
                p - v,
                p + v,
                p + v + U * h,
                p - v + U * h,
                Vector3.Cross(v, U),
                Coat((byte)(seed * 44), 0, 0)
            );
        }
    }

    static void QuaySeat(RoverMesh m, Vector3 p, int side, int variation)
    {
        float tilt = ((variation * 17 + side * 7) % 29) - 9;
        var q = Quaternion.Euler(0, -90 * side + tilt, 0);
        Vector3 At(float x, float y, float z) => p + q * V(x, y, z);
        var cover = variation switch
        {
            0 => BlueStone,
            1 => Clay,
            2 => Celadon,
            _ => OldTeak,
        };
        var frame = variation % 2 == 1 ? Ink : SmokedAsh;
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
        {
            var foot = At(.223f * x, .012f, .224f * z);
            var knee = At(.167f * x, .427f, .148f * z);
            m.Bar(foot, knee, .023f, frame, 7);
            Shaft(m, foot - U * .011f, foot + U * .041f, .025f, AgedGold, 7);
            if (z < 0)
            {
                m.Bar(knee, At(x * .191f, .834f, -.185f), .018f, frame, 7);
                m.Bar(At(.191f * x, .221f, -.18f), At(.192f * x, .22f, .178f), .014f, Brass, 6);
            }
        }
        // Rounded upholstered pads and a steam-bent backrest with visible edge lipping.
        m.Turned(
            p,
            new[]
            {
                new Vector2(.001f, .376f),
                new Vector2(.216f, .381f),
                new Vector2(.245f, .412f),
                new Vector2(.245f, .448f),
                new Vector2(.231f, .479f),
                new Vector2(.153f, .491f),
                new Vector2(.001f, .493f),
            },
            16,
            cover
        );
        Shaft(m, p + U * .408f, p + U * .416f, .246f, Brass, 16);
        Vector3 Arc(float a, float y, float r = .259f) =>
            At(Mathf.Sin(a) * r, y, -Mathf.Cos(a) * r - .013f);
        for (int k = 0; k < 12; k++)
        {
            float a = -1.18f + .19666f * k,
                b = a + .19666f;
            var ra = q * V(Mathf.Sin(a), 0, -Mathf.Cos(a));
            var rb = q * V(Mathf.Sin(b), 0, -Mathf.Cos(b));
            float Top(float angle) => .892f - .083f * angle * angle + .024f * (variation % 2);
            float Base(float angle) => Top(angle) - .137f;
            m.SmoothFace(
                Arc(a, Base(a)),
                Arc(b, Base(b)),
                Arc(b, Top(b)),
                Arc(a, Top(a)),
                ra,
                rb,
                rb,
                ra,
                OldTeak
            );
            m.SmoothFace(
                Arc(a, Base(a), .235f),
                Arc(b, Base(b), .235f),
                Arc(b, Top(b), .235f),
                Arc(a, Top(a), .235f),
                -ra,
                -rb,
                -rb,
                -ra,
                cover
            );
            m.Face(
                Arc(a, Top(a)),
                Arc(b, Top(b)),
                Arc(b, Top(b), .235f),
                Arc(a, Top(a), .235f),
                U,
                OldTeak
            );
            m.Face(
                Arc(a, Base(a)),
                Arc(b, Base(b)),
                Arc(b, Base(b), .235f),
                Arc(a, Base(a), .235f),
                -U,
                OldTeak
            );
            if (k == 0 || k == 11)
            {
                float t = k == 0 ? a : b;
                m.Face(
                    Arc(t, Base(t)),
                    Arc(t, Top(t)),
                    Arc(t, Top(t), .235f),
                    Arc(t, Base(t), .235f),
                    q * X * t,
                    OldTeak
                );
            }
            if (k % 2 == 1)
                m.Lens(Arc(a, Top(a) - .057f) + ra * .002f, ra, .009f, Brass, 7);
        }
    }

    static void BreakfastTable(RoverMesh m, Vector3 p, int variation)
    {
        if (variation == 0 || variation == 3)
        {
            Book(m, p + V(.128f, 0, -.054f), .23f, .30f, 12, variation == 0 ? Coral : BlueStone);
            Mug(m, p + V(-.23f, 0, .08f), Celadon);
            if (variation == 3)
                Mug(m, p + V(-.084f, 0, -.215f), Ink);
            return;
        }
        var plate = p + V(-.134f, 0, .083f);
        m.Turned(
            plate,
            new[]
            {
                new Vector2(.001f, .004f),
                new Vector2(.114f, .004f),
                new Vector2(.169f, .03f),
                new Vector2(.164f, .041f),
                new Vector2(.109f, .023f),
                new Vector2(.001f, .023f),
            },
            17,
            Cloth
        );
        if (variation == 2)
        {
            for (int j = 0; j < 5; j++)
            {
                float t = j * .597f;
                m.Oval(
                    plate + V(.081f * Mathf.Cos(t), .058f, .074f * Mathf.Sin(t) - .04f),
                    V(.071f, .048f + Mathf.Sin(t) * .029f, .074f),
                    j % 2 == 1 ? Canvas : OldTeak
                );
            }
            Mug(m, p + V(.154f, 0, -.12f), Coral);
        }
        else
        {
            Vessel(m, p + V(.12f, 0, .10f), .061f, .19f, Celadon, .4f);
            Mug(m, p + V(-.05f, 0, -.244f), Cloth);
        }
        m.Bar(p + V(-.308f, .014f, .127f), p + V(-.341f, .017f, -.087f), .006f, Chrome, 6);
        m.Oval(p + V(-.299f, .014f, .157f), V(.043f, .01f, .067f), Chrome);
    }
}
