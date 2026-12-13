using UnityEngine;
using F = RoverMesh.Finish;

public sealed partial class FirstLightQuay
{
    void BuildPromenade()
    {
        var dock = new RoverMesh();
        var cafe = new RoverMesh();
        var glass = new RoverMesh();
        var small = new RoverMesh();
        dock.Box(V(8.95f, -.26f, 9.175f), V(47.1f, .52f, 33.45f), Stone);
        dock.Box(V(-10.85f, -.23f, 36.7f), V(7.30f, .46f, 25.6f), Oak);
        for (int j = 0; j < 94; j++)
            dock.Box(V(-10.84f, .005f, 24.1f + j * .269f), V(7.14f, .012f, .014f), Screen);
        for (int j = 0; j < 8; j++)
        {
            float z = 23.4f + j * 3.64f;
            for (int s = -1; s <= 1; s += 2)
            {
                float x = -10.85f + s * 3.15f;
                dock.Bar(V(x, -12.9f, z), V(x, -.21f, z), .24f, Walnut, 10);
                dock.Bar(V(x, -3.2f, z), V(x, -.36f, z + 3.4f), .108f, Screen);
            }
        }
        for (int j = 0; j < 5; j++)
        for (int i = 0; i < 7; i++)
        {
            float x = -13.71f + i * 7.45f,
                z = -6.58f + j * 7.79f;
            if (z > 21 || i == 0 || i == 6)
                dock.Box(V(x, -3.95f, z), V(.73f, 8.3f, .73f), Stucco);
        }
        for (int i = 0; i < 5; i++)
            dock.Box(V(-14.31f + i * 10.82f, .012f, 16.0f), V(.024f, .013f, 18.38f), Shale);
        for (int i = 0; i < 5; i++)
            dock.Box(V(8.85f, .013f, -5.64f + i * 7.33f), V(46.8f, .013f, .025f), Shale);
        dock.Box(V(18.24f, .022f, 4.35f), V(28.39f, .044f, 4.70f), Pavement);
        dock.Box(V(17.0f, .048f, 1.93f), V(30.55f, .045f, .13f), Oak);
        dock.Box(V(17.0f, .048f, 6.78f), V(30.55f, .045f, .13f), Oak);
        // The ramp finishes flush with the native surface. The rover turnout is outside the walkway.
        const float bottom = -32,
            top = -7.55f;
        dock.Face(
            V(22.76f, rampEnd, bottom),
            V(28.84f, rampEnd, bottom),
            V(28.84f, 0, top),
            V(22.76f, 0, top),
            U,
            Shale
        );
        for (int j = 0; j <= 24; j++)
        {
            float t = j / 24f,
                z = Mathf.Lerp(bottom, top, t),
                y = Mathf.Lerp(rampEnd, 0, t);
            dock.Box(V(25.8f, y + .015f, z), V(5.99f, .025f, .031f), Chrome);
            if (j % 4 == 0)
                dock.Bar(V(22.81f, y, z), V(22.81f, y + .94f, z), .035f, Iron, 8);
        }
        dock.Bar(V(22.81f, rampEnd + .96f, bottom), V(22.81f, .96f, top), .045f, Oak, 12);
        Rails(dock, V(-14.32f, 0, -7.1f), V(-14.32f, 0, 49.13f));
        Rails(dock, V(-14.27f, 0, 49.18f), V(-7.48f, 0, 49.18f));
        Rails(dock, V(-7.39f, 0, 49.12f), V(-7.39f, 0, 26.02f));
        Rails(dock, V(-7.30f, 0, 25.65f), V(1.02f, 0, 25.65f));
        Rails(dock, V(15.24f, 0, 25.65f), V(27.86f, 0, 25.65f));
        Rails(dock, V(45.90f, 0, 29.45f), V(45.90f, 0, 7.37f));
        Rails(dock, V(45.88f, 0, 29.50f), V(29.27f, 0, 29.50f));
        Rails(dock, V(.96f, 0, 43.99f), V(15.24f, 0, 43.99f));
        Rails(dock, V(.95f, 0, 43.94f), V(.95f, 0, 25.87f));
        Rails(dock, V(15.24f, 0, 43.94f), V(15.24f, 0, 25.87f));
        Rails(dock, V(-14.22f, 0, -7.26f), V(StairWest, 0, -7.26f));
        Rails(dock, V(StairEast, 0, -7.26f), V(20.07f, 0, -7.26f));
        for (int i = 0; i < 4; i++)
        {
            var p = V(-12.67f + i * 10.55f, 0, 23.91f);
            Bench(small, p, 2.40f);
            if (i < 3)
                Planter(small, p + X * 3.37f, 1.78f);
        }
        for (int i = 0; i < 2; i++)
        {
            var p = V(i == 0 ? -12.2f : 12.7f, 0, 20.12f);
            dock.Bar(p, p + U * 4.5f, .087f, Iron, 12);
            dock.Bar(p + U * 4.42f, p + V(.85f, 4.89f, 0), .055f, Iron, 8);
            Cushion(dock, p + V(.91f, 4.86f, 0), V(1.24f, .16f, .49f), .11f, Walnut);
            dock.Box(p + V(.92f, 4.75f, 0), V(1.02f, .03f, .28f), Warm);
        }
        Poster(dock, V(2.32f, 2.25f, 2.02f), Z, 2.14f, .94f, 8);
        dock.Box(V(2.32f, 1.12f, 1.96f), V(.18f, 2.27f, .22f), Iron);
        DrawPier(dock);
        DrawCafe(cafe, glass, small);
        Render(dock, Root, "Harbour / working pier, salt-worn deck and service road");
        Render(cafe, Root, "First Light / open bakery and brass espresso bar");
        Render(small, Root, "Quay / café settings, harbour planting, benches and dock equipment");
        Render(glass, Root, "Café / windbreaks and patisserie vitrine", glazing);
        DrawLaunch();
    }

    void Rails(RoverMesh m, Vector3 start, Vector3 end)
    {
        var d = end - start;
        int count = Mathf.CeilToInt(d.magnitude / 2.35f);
        for (int j = 0; j <= count; j++)
        {
            Vector3 p = start + d * (j / (float)count);
            m.Bar(p - U * .055f, p + U * 1.03f, .040f, Iron, 8);
        }
        m.Bar(start + U * 1.04f, end + U * 1.04f, .045f, Oak, 12);
        for (int i = 0; i < 3; i++)
            m.Bar(start + U * (.24f + i * .23f), end + U * (.24f + i * .23f), .012f, Chrome, 6);
        Block(
            (start + end) * .5f + U * .60f,
            V(Mathf.Max(.13f, Mathf.Abs(d.x)), 1.26f, Mathf.Max(.13f, Mathf.Abs(d.z)))
        );
    }

    void Bench(RoverMesh m, Vector3 p, float length)
    {
        for (int z = 0; z < 4; z++)
            m.Box(p + V(0, .48f, -.24f + z * .14f), V(length, .063f, .105f), Oak);
        for (int y = 0; y < 3; y++)
            m.Box(p + V(0, .68f + y * .134f, -.32f), V(length, .094f, .075f), Oak);
        for (int s = -1; s <= 1; s += 2)
        {
            float x = s * (length * .37f);
            m.Bar(p + V(x, 0, .25f), p + V(x, .47f, .18f), .037f, Iron);
            m.Bar(p + V(x, 0, -.27f), p + V(x, .97f, -.32f), .038f, Iron);
        }
        Block(p + U * .49f, V(length, .96f, .59f));
    }

    void Planter(RoverMesh m, Vector3 p, float l)
    {
        Cushion(m, p + U * .24f, V(l, .48f, .76f), .19f, Shale);
        for (int i = 0; i < 3; i++)
            Plant(m, p + V(-.43f + i * .43f, .36f, 0), .71f + (i % 2) * .19f);
        Block(p + U * .37f, V(l, .73f, .79f));
    }

    void DrawPier(RoverMesh m)
    {
        var p = V(-12.85f, 0, 27.2f);
        m.Box(p + U * .20f, V(1.41f, .4f, 1.47f), Shale);
        m.Turned(
            p + U * .4f,
            new[]
            {
                new Vector2(.48f, 0),
                new Vector2(.44f, .23f),
                new Vector2(.27f, .31f),
                new Vector2(.25f, 3.53f),
            },
            14,
            Iron
        );
        m.Bar(p + U * 3.81f, p + V(3.74f, 4.55f, .0f), .11f, Coral, 9);
        m.Bar(p + U * 2.53f, p + V(3.65f, 4.49f, 0), .080f, Ink, 8);
        m.Bar(p + V(3.68f, 4.46f, 0), p + V(3.68f, 1.49f, 0), .012f, Chrome, 5);
        Vessel(m, p + V(3.68f, 1.26f, 0), .087f, .23f, Brass);
        Block(p + U * 1.78f, V(1.20f, 3.56f, 1.18f));
        // Wound hawser and crossed cleats give the deck machinery a readable human scale.
        for (int j = 0; j < 3; j++)
        {
            var cleat = V(-8.02f, .036f, 31.6f + j * 6.24f);
            m.Bar(cleat, cleat + U * .28f, .102f, Iron, 10);
            m.Bar(cleat - X * .32f + U * .27f, cleat + X * .32f + U * .27f, .074f, Iron, 10);
            var coil = cleat + X * (-.69f) - Z * .50f;
            for (int k = 0; k < 50; k++)
            {
                float a = k * .30f,
                    b = (k + 1) * .30f;
                float radius = .14f + .005f * k;
                m.Bar(
                    coil + V(radius * Mathf.Cos(a), .045f, radius * Mathf.Sin(a)),
                    coil
                        + V(
                            (radius + .005f) * Mathf.Cos(b),
                            .045f,
                            (radius + .005f) * Mathf.Sin(b)
                        ),
                    .022f,
                    Canvas,
                    5
                );
            }
        }
        for (int k = 0; k < 32; k++)
        {
            float a = k * Mathf.PI / 16,
                b = (k + 1) * Mathf.PI / 16;
            var c = V(-14.25f, 1.02f, 37.1f);
            m.Bar(
                c + V(.08f, .32f * Mathf.Sin(a), .32f * Mathf.Cos(a)),
                c + V(.08f, .32f * Mathf.Sin(b), .32f * Mathf.Cos(b)),
                .075f,
                k % 8 < 3 ? Cloth : Coral,
                8
            );
        }
        for (int side = -1; side <= 1; side += 2)
        {
            var bracket = V(-14.30f, 1.01f, 35.13f + side * .37f);
            m.Bar(bracket, bracket + U * .97f, .032f, Iron, 8);
        }
        Poster(m, V(-14.23f, 1.78f, 35.13f), X, 1.07f, .59f, 15);
    }

    void DrawCafe(RoverMesh m, RoverMesh glass, RoverMesh props)
    {
        // The open corner carries the real order counter. The shelter and service bar frame
        // sightlines toward the shore without covering the controlled pedestrian crossing.
        m.Box(V(19.34f, 3.46f, 12.28f), V(14.23f, .37f, 11.04f), Walnut);
        m.Box(V(19.34f, 3.70f, 12.28f), V(14.42f, .10f, 11.23f), Celadon);
        for (int j = 0; j < 28; j++)
            m.Box(V(12.54f + j * .496f, 3.245f, 12.4f), V(.074f, .15f, 10.71f), Oak);
        foreach (float x in new[] { 12.65f, 25.85f })
        foreach (float z in new[] { 7.44f, 17.10f })
            Solid(m, V(x, 1.64f, z), V(.25f, 3.28f, .25f), Iron);
        Solid(m, V(25.57f, 1.40f, 12.16f), V(.16f, 2.80f, 9.59f), Clay);
        Solid(m, V(23.35f, 1.46f, 17.10f), V(4.49f, 2.92f, .16f), Lime);
        for (int j = 0; j < 22; j++)
            m.Box(V(25.42f, 1.69f, 7.80f + j * .419f), V(.08f, 2.93f, .079f), Walnut);
        m.Box(V(18.98f, 3.07f, 7.07f), V(8.2f, .81f, .15f), Ink);
        Poster(m, V(18.98f, 3.10f, 6.965f), -Z, 3.74f, .74f, 6, false);
        for (int j = 0; j < 4; j++)
        {
            var p = V(18.09f + j * 1.77f, 3.22f, 12.75f);
            m.Bar(p, p - U * .68f, .013f, Ink);
            m.Turned(
                p - U * .89f,
                new[]
                {
                    new Vector2(.3f, 0),
                    new Vector2(.28f, .08f),
                    new Vector2(.11f, .23f),
                    new Vector2(.034f, .28f),
                },
                20,
                Coral
            );
            m.Oval(p - U * .883f, V(.42f, .064f, .42f), Warm);
        }
        var counter = V(20.42f, 0, 12.56f);
        Cushion(m, counter + U * .51f, V(1.13f, .98f, 6.07f), .19f, Walnut);
        Cushion(m, counter + U * 1.030f, V(1.37f, .13f, 6.36f), .20f, Stone);
        for (int j = 0; j < 43; j++)
            m.Box(counter + V(-.57f, .51f, -2.84f + j * .136f), V(.064f, .85f, .063f), Oak);
        m.Bar(
            counter + V(-.716f, .20f, -2.80f),
            counter + V(-.716f, .20f, 2.80f),
            .029f,
            Brass,
            12
        );
        Block(counter + U * .56f, V(1.36f, 1.12f, 6.14f));
        Solid(m, V(24.57f, .53f, 12.53f), V(1.42f, 1.05f, 8.15f), Walnut);
        m.Box(V(24.57f, 1.105f, 12.53f), V(1.49f, .104f, 8.22f), Stone);
        for (int j = 0; j < 2; j++)
        {
            var shelf = V(25.06f, 1.79f + j * .55f, 12.48f);
            m.Box(shelf, V(.62f, .065f, 6.96f), Oak);
            for (int k = 0; k < 11; k++)
            {
                var p = shelf + V(-.08f, .036f, -3.0f + k * .577f);
                if (j == 0 && k % 2 == 0)
                    Mug(m, p, k % 3 == 0 ? Celadon : Cloth);
                else
                    Vessel(
                        m,
                        p,
                        .095f + (k % 2) * .019f,
                        .18f + (k % 3) * .062f,
                        k % 3 == 0 ? Ink
                            : k % 3 == 1 ? Cloth
                            : Canvas,
                        .81f
                    );
            }
        }
        Espresso(m, V(20.40f, 1.095f, 12.96f));
        // Glass vitrine with a real pastry rack, croissants and a second setting above it.
        var pastry = V(20.38f, 1.101f, 14.83f);
        m.Box(pastry + U * .021f, V(.84f, .044f, 1.22f), Brass);
        m.Box(pastry + U * .30f, V(.80f, .025f, 1.18f), Chrome);
        for (int a = -1; a <= 1; a += 2)
        for (int b = -1; b <= 1; b += 2)
            m.Bar(
                pastry + V(a * .405f, .02f, b * .60f),
                pastry + V(a * .405f, .55f, b * .60f),
                .013f,
                Brass,
                6
            );
        glass.Face(
            pastry + V(-.41f, 0, -.60f),
            pastry + V(-.41f, 0, .60f),
            pastry + V(-.41f, .55f, .60f),
            pastry + V(-.41f, .55f, -.60f),
            -X,
            Enamel
        );
        glass.Face(
            pastry + V(-.41f, .55f, -.60f),
            pastry + V(.41f, .55f, -.60f),
            pastry + V(.41f, .55f, .60f),
            pastry + V(-.41f, .55f, .60f),
            U,
            Enamel
        );
        for (int j = 0; j < 8; j++)
        for (int k = 0; k < 5; k++)
        {
            float a = k * .56f + .42f;
            var p =
                pastry
                + V(
                    ((j % 2) - .5f) * .33f + .082f * Mathf.Cos(a),
                    .069f + (j / 4) * .284f,
                    .29f * (j % 4 - 1.5f) + .055f * Mathf.Sin(a)
                );
            m.Oval(p, V(.10f, .071f + .017f * Mathf.Sin(a), .084f), k % 2 == 0 ? Canvas : Oak);
        }
        Poster(m, V(25.40f, 2.31f, 9.03f), -X, 1.85f, 1.05f, 7);
        Poster(m, V(23.47f, 1.96f, 16.98f), -Z, 1.37f, .88f, 3);
        var register = V(20.43f, 1.10f, 10.54f);
        m.Box(register + U * .095f, V(.32f, .19f, .34f), Ink);
        m.Box(register + U * .25f, V(.30f, .22f, .025f), Iron, Quaternion.Euler(-19, 0, 0));
        for (int j = 0; j < 3; j++)
        {
            Bistro(props, V(11.22f + j * 2.82f, 0, 19.87f), j);
            Bistro(props, V(9.47f + j * 2.66f, 0, 11.35f), j + 1);
        }
        Planter(props, V(12.75f, 0, 17.26f), 1.96f);
        Planter(props, V(16.10f, 0, 17.24f), 1.85f);
        Lamp(V(19.86f, 2.40f, 12.85f), new Color(1, .76f, .50f), 5.5f, 3.0f);
        Lamp(V(24.35f, 2.8f, 15.46f), new Color(1, .78f, .57f), 4.9f, 2.4f);
    }

    static void Espresso(RoverMesh m, Vector3 p)
    {
        Cushion(m, p + U * .06f, V(.79f, .12f, 1.15f), .10f, Ink);
        Cushion(m, p + V(.11f, .30f, 0), V(.55f, .42f, 1.08f), .13f, Celadon);
        Cushion(m, p + V(-.044f, .515f, 0), V(.72f, .12f, 1.15f), .10f, Chrome);
        for (int j = 0; j < 3; j++)
        {
            float z = -0.32f + j * .32f;
            m.Bar(p + V(-.27f, .451f, z), p + V(-.27f, .330f, z), .059f, Chrome, 12);
            m.Bar(p + V(-.27f, .324f, z), p + V(-.43f, .30f, z + .042f), .019f, Ink, 9);
            m.Lens(p + V(-.35f, .507f, z), -X, .037f, j == 1 ? Aqua : Cloth, 14);
            Mug(m, p + V(-.25f, .126f, z), Cloth);
            Mug(m, p + V(.05f, .58f, z), j % 2 == 0 ? Cloth : Celadon);
        }
        m.Bar(p + V(-.22f, .40f, .50f), p + V(-.32f, .16f, .62f), .018f, Chrome, 9);
    }

    void Bistro(RoverMesh m, Vector3 p, int variation)
    {
        m.Bar(p, p + U * .74f, .055f, Iron, 10);
        m.Turned(
            p,
            new[] { new Vector2(.29f, 0), new Vector2(.29f, .045f), new Vector2(.085f, .087f) },
            18,
            Iron
        );
        m.Turned(
            p + U * .73f,
            new[]
            {
                new Vector2(.001f, 0),
                new Vector2(.45f, 0),
                new Vector2(.48f, .036f),
                new Vector2(.46f, .065f),
                new Vector2(.001f, .066f),
            },
            24,
            variation % 2 == 0 ? Oak : Stone
        );
        Mug(m, p + V(.16f, .797f, .07f), Celadon);
        Vessel(m, p + V(-.16f, .797f, -.07f), .04f, .10f, Clay);
        Block(p + U * .46f, V(.91f, .9f, .91f));
        for (int s = -1; s <= 1; s += 2)
        {
            var c = p + V(s * .79f, 0, s * .15f);
            Cushion(m, c + U * .45f, V(.53f, .10f, .49f), .095f, Canvas);
            m.Box(c + V(s * .22f, .72f, 0), V(.057f, .30f, .42f), Oak);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                m.Bar(
                    c + V(x * .24f, 0, z * .21f),
                    c + V(x * .18f, .46f, z * .15f),
                    .021f,
                    Iron,
                    7
                );
            Block(c + U * .43f, V(.48f, .87f, .47f));
        }
    }

    void DrawLaunch()
    {
        Vector2 at = new Vector2(-17.5f, 46.4f);
        var normal = DawnportLayout.Direction((float)planet.body.radius, Anchor + at);
        berth = Local(
            planet.body.P + normal * ((float)planet.body.radius + PlanetWater.SeaLevel + .04f)
        );
        var m = new RoverMesh();
        var pane = new RoverMesh();
        m.Shell(
            new[]
            {
                new Vector4(.045f, -.11f, .82f, 3.72f),
                new Vector4(.85f, -.46f, .78f, 2.84f),
                new Vector4(1.25f, -.61f, .67f, .93f),
                new Vector4(1.22f, -.58f, .65f, -2.70f),
                new Vector4(.99f, -.32f, .57f, -3.41f),
            },
            Celadon,
            .20f
        );
        Cushion(m, V(0, .60f, -.11f), V(2.33f, .20f, 5.47f), .27f, Oak);
        m.Box(V(0, 1.03f, .09f), V(1.75f, .61f, 2.56f), Cloth);
        Cushion(m, V(0, 2.13f, 0), V(2.12f, .14f, 2.97f), .22f, Enamel);
        for (int i = -1; i <= 1; i += 2)
        for (int j = -1; j <= 1; j += 2)
            m.Bar(V(i * .82f, 1.3f, j * 1.15f), V(i * .74f, 2.1f, j * 1.03f), .043f, Iron, 9);
        for (int i = -1; i <= 1; i += 2)
            pane.Face(
                V(-.82f, 1.29f, i * 1.16f),
                V(.82f, 1.29f, i * 1.16f),
                V(.74f, 2.08f, i * 1.03f),
                V(-.74f, 2.08f, i * 1.03f),
                Z * i,
                Enamel
            );
        m.Bar(V(0, 2.12f, .27f), V(0, 2.82f, .24f), .023f, Chrome, 8);
        m.Lens(V(0, 2.79f, .29f), Z, .076f, Warm, 12);
        launch = Node(Root, "Moored harbour launch", berth);
        Render(m, launch, "Harbour tender / varnished deck and wheelhouse");
        Render(pane, launch, "Harbour tender glazing", glazing);
    }
}
