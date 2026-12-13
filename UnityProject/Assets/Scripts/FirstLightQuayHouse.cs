using UnityEngine;
using F = RoverMesh.Finish;

public sealed partial class FirstLightQuay
{
    static F Coat(
        byte r,
        byte g,
        byte b,
        float metal = 0,
        float smooth = .36f,
        float kind = 0,
        float glow = 0
    ) => new F(new Color32(r, g, b, 255), metal, smooth, glow, kind);

    static readonly F Oak = Coat(187, 145, 100, .03f, .41f, 1),
        Walnut = Coat(123, 79, 48, .03f, .43f, 1),
        Screen = Coat(111, 77, 47, .04f, .49f, 1),
        Lime = Coat(224, 218, 201, 0, .28f, 2),
        Clay = Coat(175, 119, 99, 0, .24f, 2),
        Stucco = Coat(170, 180, 168, 0, .25f, 2),
        Cloth = Coat(235, 224, 203, 0, .23f, 3),
        Storm = Coat(70, 109, 108, 0, .24f, 3),
        Canvas = Coat(178, 135, 87, 0, .29f, 3),
        DarkCloth = Coat(57, 74, 77, 0, .26f, 3),
        Rug = Coat(154, 143, 111, 0, .21f, 3),
        Stone = Coat(218, 209, 185, .03f, .54f, 4),
        Shale = Coat(104, 110, 104, .04f, .45f, 4),
        Pavement = Coat(71, 79, 78, .04f, .33f, 4),
        Enamel = Coat(213, 220, 209, .13f, .65f),
        Iron = Coat(51, 62, 63, .54f, .49f),
        Ink = Coat(31, 43, 44, .28f, .42f),
        Brass = Coat(185, 142, 85, .68f, .62f),
        Chrome = Coat(173, 184, 177, .80f, .74f),
        Coral = Coat(192, 88, 65, .18f, .52f),
        Celadon = Coat(120, 166, 150, .12f, .62f),
        Leaf = Coat(71, 102, 66, .01f, .28f),
        LeafLight = Coat(113, 141, 82, .01f, .38f),
        Warm = Coat(255, 199, 128, 0, .54f, 0, 2.7f),
        Aqua = Coat(132, 211, 193, 0, .56f, 0, 1.35f),
        Print = Coat(255, 255, 255, 0, .35f, 5);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static Vector3 Room(float x, float y, float z) => V(x, ApartmentFloor + y, z);

    static Vector3 U => Vector3.up;
    static Vector3 X => Vector3.right;
    static Vector3 Z => Vector3.forward;

    // A chamfered outline avoids hard rectangular highlights on armrests, cushions and millwork.
    static void Cushion(RoverMesh m, Vector3 c, Vector3 size, float corner, F finish)
    {
        float hx = size.x * .5f,
            hz = size.z * .5f,
            hy = size.y * .5f;
        for (int i = 0; i < 32; i++)
        {
            Vector3 Ring(int k, float t)
            {
                int quadrant = (k % 32) / 8;
                float a = quadrant * Mathf.PI * .5f + ((k % 8) / 7f) * Mathf.PI * .5f;
                float x = quadrant == 0 || quadrant == 3 ? 1 : -1,
                    z = quadrant < 2 ? 1 : -1;
                return V(
                    x * (hx - corner) * t + Mathf.Cos(a) * corner * t,
                    0,
                    z * (hz - corner) * t + Mathf.Sin(a) * corner * t
                );
            }
            var a = Ring(i, 1);
            var b = Ring(i + 1, 1);
            if ((b - a).sqrMagnitude < .00001f)
                continue;
            Vector3 lo = c - U * hy,
                hi = c + U * hy;
            m.Face(
                lo + a * .97f,
                lo + b * .97f,
                c + b - U * hy * .48f,
                c + a - U * hy * .48f,
                a + b,
                finish
            );
            m.Face(
                c + a - U * hy * .48f,
                c + b - U * hy * .48f,
                c + b + U * hy * .57f,
                c + a + U * hy * .57f,
                a + b,
                finish
            );
            m.Face(
                c + a + U * hy * .57f,
                c + b + U * hy * .57f,
                hi + b * .95f,
                hi + a * .95f,
                a + b + U * hy,
                finish
            );
            m.Face(hi, hi + a * .95f, hi + b * .95f, hi + b * .48f, U, finish);
        }
    }

    static void Vessel(
        RoverMesh m,
        Vector3 basePoint,
        float radius,
        float h,
        F finish,
        float mouth = .90f
    )
    {
        m.Turned(
            basePoint,
            new[]
            {
                new Vector2(.001f, .001f),
                new Vector2(radius * .70f, .001f),
                new Vector2(radius * .92f, h * .10f),
                new Vector2(radius, h * .68f),
                new Vector2(radius * mouth, h * .94f),
                new Vector2(radius * mouth, h),
                new Vector2(radius * mouth * .82f, h),
                new Vector2(radius * mouth * .75f, h * .83f),
                new Vector2(.001f, h * .80f),
            },
            18,
            finish
        );
    }

    static void Mug(RoverMesh m, Vector3 p, F finish)
    {
        Vessel(m, p, .065f, .109f, finish);
        m.Turned(
            p + U * .105f,
            new[] { new Vector2(.001f, 0), new Vector2(.049f, .001f) },
            16,
            Coat(62, 43, 31, 0, .63f)
        );
        for (int k = 0; k < 9; k++)
        {
            float a = k * Mathf.PI / 9,
                b = (k + 1) * Mathf.PI / 9;
            m.Bar(
                p + V(.052f + .060f * Mathf.Sin(a), .060f + .039f * Mathf.Cos(a), 0),
                p + V(.052f + .060f * Mathf.Sin(b), .060f + .039f * Mathf.Cos(b), 0),
                .008f,
                finish,
                7
            );
        }
    }

    static void Book(RoverMesh m, Vector3 p, float width, float length, float turn, F jacket)
    {
        var q = Quaternion.Euler(0, turn, 0);
        m.Box(p + U * .037f, V(width - .012f, .05f, length - .016f), Lime, q);
        m.Box(p + U * .006f, V(width, .010f, length), jacket, q);
        m.Box(p + U * .069f, V(width, .008f, length), jacket, q);
        m.Box(p + q * V(-width * .48f, .036f, 0), V(.018f, .064f, length), jacket, q);
    }

    static void Plant(RoverMesh m, Vector3 p, float height)
    {
        Vessel(m, p, height * .22f, height * .39f, Stone);
        var root = p + U * (height * .32f);
        for (int j = 0; j < 10; j++)
        {
            float a = j * 2.39996f;
            var outwards = V(Mathf.Cos(a), 0, Mathf.Sin(a));
            var cross = Vector3.Cross(U, outwards);
            Vector3 stem =
                root + U * (height * (.26f + (j % 3) * .09f)) + outwards * (height * .13f);
            m.Bar(root, stem, .009f * height, Leaf, 5);
            Vector3 mid = stem + U * (.21f * height) + outwards * (height * .16f),
                tip = stem + outwards * (.38f * height) + U * (height * (.20f + .06f * (j % 4)));
            var l = mid + cross * (height * .083f);
            var r = mid - cross * (height * .083f);
            m.Face(stem, l, tip, mid, upOut(outwards), j % 3 == 0 ? LeafLight : Leaf);
            m.Face(stem, mid, tip, r, upOut(outwards), j % 3 == 0 ? LeafLight : Leaf);
        }
        Vector3 upOut(Vector3 v) => U * .65f - v * .2f;
    }

    static void Poster(
        RoverMesh m,
        Vector3 pos,
        Vector3 normal,
        float width,
        float height,
        int tile,
        bool frame = true
    )
    {
        var right = Vector3.Cross(U, normal).normalized;
        if (frame)
        {
            var q = Quaternion.LookRotation(normal);
            m.Box(pos - normal * .034f, V(width + .11f, height + .11f, .086f), Walnut, q);
            m.Box(pos + normal * .013f, V(width + .030f, height + .030f, .014f), Brass, q);
        }
        m.Mark(
            pos + normal * .03f,
            right * width * .5f,
            U * height * .5f,
            tile % 4,
            tile / 4,
            Print
        );
    }

    void Lamp(Vector3 position, Color color, float range, float power)
    {
        var light = Node(Root, "Practical light", position).gameObject.AddComponent<Light>();
        light.type = LightType.Point;
        light.color = color;
        light.range = range;
        light.intensity = power;
        light.shadows = LightShadows.None;
        lamps.Add(light);
    }

    void BuildHouse()
    {
        var exterior = new RoverMesh();
        var room = new RoverMesh();
        var furniture = new RoverMesh();
        var glass = new RoverMesh();
        // Board-formed concrete footings give the lower four storeys a different scale from the glass penthouse.
        foreach (float x in new[] { -5.9f, 4.45f })
        foreach (float z in new[] { -4.8f, 2.30f })
        {
            exterior.Box(V(x, 6.12f, z), V(.56f, 16.05f, .65f), Stucco);
            Block(V(x, 1.5f, z), V(.56f, 4.6f, .65f));
        }
        for (int floor = 1; floor <= 4; floor++)
        {
            float y = floor * 3.45f;
            exterior.Box(V(-.45f, y - .21f, -.2f), V(12.35f, .47f, 10.60f), Stucco);
            exterior.Box(V(-.45f, y - .041f, 5.18f), V(12.45f, .095f, .18f), Iron);
            if (floor == 4)
                continue;
            exterior.Box(V(-.55f, y + 1.45f, .04f), V(10.82f, 2.91f, 8.63f), Clay);
            for (int i = 0; i < 6; i++)
            {
                exterior.Box(V(-5.14f + i * 1.77f, y + 1.7f, 4.385f), V(1.54f, 1.68f, .10f), Iron);
                exterior.Box(
                    V(-5.14f + i * 1.77f, y + 1.7f, 4.455f),
                    V(1.39f, 1.51f, .05f),
                    Celadon
                );
            }
            for (int i = 0; i < 21; i++)
                exterior.Box(V(-5.6f + i * .15f, y + 1.46f, 4.66f), V(.055f, 2.51f, .15f), Screen);
            exterior.Bar(V(-6.40f, y + 1.02f, 5.15f), V(5.53f, y + 1.02f, 5.15f), .042f, Brass, 10);
        }
        room.Box(Room(-.05f, -.10f, .65f), V(13.0f, .20f, 13.34f), Oak);
        room.Box(Room(-.08f, 3.78f, -.02f), V(13.35f, .31f, 11.86f), Lime);
        var seam = Coat(136, 107, 77, .02f, .35f, 1);
        for (int j = 0; j < 53; j++)
        {
            float x = -6.43f + j * .238f;
            room.Box(Room(x, .0033f, .20f), V(.0042f, .0031f, 11.13f), seam);
            // Stagger the butt joints of full-length oak boards between the doors and window.
            for (
                float z = -5.25f + (j * 1.27f % 2.78f);
                z < 5.55f;
                z += 2.78f + .16f * Mathf.Sin(j)
            )
                room.Box(Room(x + .119f, .0034f, z), V(.238f, .0032f, .0045f), seam);
        }
        for (int j = 0; j < 20; j++)
            room.Box(Room(-6.2f + j * .65f, 3.585f, -.1f), V(.049f, .10f, 11.13f), Oak);
        Solid(room, Room(-6.48f, 1.78f, -.02f), V(.22f, 3.57f, 11.18f), Lime);
        Solid(room, Room(-.39f, 1.78f, -5.55f), V(12.38f, 3.57f, .22f), Clay);
        Solid(room, Room(5.55f, 1.80f, 1.90f), V(.20f, 3.60f, 7.15f), Lime);
        Solid(room, Room(5.55f, 1.80f, -4.52f), V(.20f, 3.6f, 2.09f), Lime);
        room.Box(Room(5.55f, 3.15f, -2.56f), V(.26f, .84f, 1.92f), Oak);
        room.Box(Room(5.55f, 1.36f, -3.53f), V(.26f, 2.72f, .11f), Brass);
        room.Box(Room(5.55f, 1.36f, -1.64f), V(.26f, 2.72f, .11f), Brass);
        room.Box(Room(-6.32f, .082f, 0), V(.12f, .16f, 10.91f), Walnut);
        room.Box(Room(-.47f, .082f, -5.39f), V(11.94f, .16f, .12f), Walnut);
        room.Box(Room(-.3f, 3.28f, 5.42f), V(12.3f, .59f, .36f), Lime);
        room.Box(Room(-.40f, .105f, 5.5f), V(12.28f, .21f, .41f), Oak);
        for (int j = 0; j < 6; j++)
        {
            float x = -6.20f + j * 2.33f;
            room.Box(Room(x, 1.59f, 5.52f), V(.065f, 3.14f, .145f), Ink);
            if (j < 5)
                glass.Face(
                    Room(x + .035f, .19f, 5.52f),
                    Room(x + 2.295f, .19f, 5.52f),
                    Room(x + 2.295f, 3.07f, 5.52f),
                    Room(x + .035f, 3.07f, 5.52f),
                    Z,
                    Enamel
                );
        }
        Block(Room(-.40f, 1.5f, 5.56f), V(12.18f, 3.2f, .10f));
        for (int j = 0; j < 9; j++)
            room.Bar(
                Room(-6.33f + j * 1.53f, .02f, 7.15f),
                Room(-6.33f + j * 1.53f, 1.03f, 7.15f),
                .027f,
                Iron
            );
        room.Bar(Room(-6.45f, 1.06f, 7.15f), Room(5.92f, 1.06f, 7.15f), .041f, Brass, 12);
        // Framed survey print and genuine weight-bearing maple picture ledges.
        Poster(room, Room(-6.33f, 1.96f, -.70f), X, 1.90f, 1.32f, 3);
        Poster(room, Room(5.41f, 1.88f, 1.85f), -X, 2.58f, 1.46f, 0);
        Poster(room, Room(.30f, 1.99f, -5.42f), Z, 1.04f, 1.38f, 2);
        room.Box(Room(-.36f, 3.42f, -5.34f), V(11.86f, .042f, .10f), Warm);
        room.Box(Room(5.37f, 3.43f, 1.97f), V(.08f, .044f, 6.87f), Warm);
        Bedroom(furniture);
        LivingRoom(furniture);
        Study(furniture);
        Render(exterior, Root, "Saltglass / stacked coastal residences");
        Render(room, Root, "Suite 05 / ash floor, mineral plaster and clerestory");
        Render(furniture, Root, "Suite 05 / bespoke furniture, bedding and personal effects");
        Render(glass, Root, "Seaward laminated glazing", glazing);
        Lamp(Room(-4.95f, 1.72f, -3.65f), new Color(1, .72f, .47f), 5.3f, 2.8f);
        Lamp(Room(.4f, 2.85f, 4.77f), new Color(.83f, .90f, 1), 8.0f, 3.6f);
        Lamp(Room(3.26f, 1.73f, -3.04f), new Color(1, .77f, .52f), 4.7f, 2.45f);
    }

    void Bedroom(RoverMesh m)
    {
        var c = Room(-4.43f, 0, -3.64f);
        Cushion(m, c + U * .22f, V(2.80f, .38f, 2.85f), .16f, Walnut);
        Cushion(m, c + U * .54f, V(2.65f, .38f, 2.66f), .16f, Cloth);
        Block(c + U * .39f, V(2.57f, .80f, 2.59f));
        Cushion(m, c + V(0, .83f, -1.28f), V(2.99f, 1.48f, .21f), .09f, Storm);
        for (int i = 0; i < 17; i++)
            m.Bar(
                c + V(-1.33f + i * .166f, .82f, -1.159f),
                c + V(-1.33f + i * .166f, 1.46f, -1.159f),
                .009f,
                DarkCloth,
                5
            );
        for (int i = 0; i < 2; i++)
        {
            var p = c + V(i == 0 ? -.62f : .62f, .77f, -.71f);
            Cushion(m, p, V(1.14f, .23f, .55f), .18f, Cloth);
            Cushion(m, p + V(0, .125f, .08f), V(.74f, .20f, .40f), .14f, i == 0 ? Canvas : Storm);
        }
        // The quilt drapes over the sides, with stitched channels, a folded hem and restrained creasing.
        Vector3 Quilt(float x, float z)
        {
            float side = Mathf.InverseLerp(1.13f, 1.47f, Mathf.Abs(x));
            float hem = Mathf.InverseLerp(.94f, 1.47f, z);
            return c
                + V(
                    x * (1 - .057f * side),
                    .776f
                        + .031f * Mathf.Sin(x * 14 + z * 3.7f)
                        + .022f * Mathf.Sin(z * 15 + x * 3.9f)
                        - Mathf.Max(side * .37f, hem * .45f),
                    z - .08f * hem
                );
        }
        for (int i = 0; i < 24; i++)
        for (int j = 0; j < 19; j++)
        {
            float a = Mathf.Lerp(-1.47f, 1.47f, i / 24f),
                b = Mathf.Lerp(-1.47f, 1.47f, (i + 1) / 24f),
                z = Mathf.Lerp(-.40f, 1.47f, j / 19f),
                zz = Mathf.Lerp(-.40f, 1.47f, (j + 1) / 19f);
            m.Face(Quilt(a, z), Quilt(b, z), Quilt(b, zz), Quilt(a, zz), U, j < 3 ? Storm : Cloth);
            if (j == 3 || j == 16)
                m.Bar(Quilt(a, z) + U * .006f, Quilt(b, z) + U * .006f, .006f, Canvas, 4);
        }
        var table = c + V(1.96f, 0, -.91f);
        Cushion(m, table + U * .42f, V(.76f, .80f, .71f), .09f, Oak);
        m.Box(table + V(0, .57f, .356f), V(.55f, .022f, .045f), Brass);
        Vessel(m, table + U * .83f, .12f, .15f, Brass);
        m.Bar(table + U * .95f, table + U * 1.33f, .023f, Brass);
        m.Turned(
            table + U * 1.29f,
            new[]
            {
                new Vector2(.25f, 0),
                new Vector2(.28f, .028f),
                new Vector2(.13f, .27f),
                new Vector2(.080f, .28f),
            },
            22,
            Cloth
        );
        m.Oval(table + U * 1.28f, V(.15f, .049f, .15f), Warm);
        Book(m, table + V(-.12f, .835f, .14f), .22f, .29f, -12, Storm);
    }

    void LivingRoom(RoverMesh m)
    {
        var rug = Room(-1.65f, .024f, 1.5f);
        m.Box(rug, V(5.23f, .035f, 3.44f), Rug);
        var warp = Coat(178, 151, 112, 0, .20f, 3);
        var clayYarn = Coat(132, 105, 79, 0, .21f, 3);
        var waveYarn = Coat(108, 122, 112, 0, .20f, 3);
        void Weave(Vector2 start, Vector2 end, float width, F colour)
        {
            var t = (end - start).normalized;
            var cross = new Vector2(-t.y, t.x) * (width * .5f);
            Vector3 OnCloth(Vector2 q) => rug + V(q.x, .020f, q.y);
            m.Face(
                OnCloth(start - cross),
                OnCloth(end - cross),
                OnCloth(end + cross),
                OnCloth(start + cross),
                U,
                colour
            );
        }
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i < 93; i++)
            {
                var p = rug + V(-2.52f + i * .0548f, .015f, side * 1.70f);
                var q =
                    p
                    + V(.012f * Mathf.Sin(i * 1.8f), -.015f, side * (.090f + .018f * Mathf.Cos(i)));
                Weave(
                    new Vector2(-2.53f + i * .0548f, side * 1.63f),
                    new Vector2(-2.52f + i * .0548f, side * 1.67f),
                    .016f,
                    warp
                );
                m.Bar(p, q, .0065f, Cloth, 4);
            }
            for (int i = 0; i < 3; i++)
            {
                float dz = 1.52f - .094f * i,
                    dx = 2.42f - .094f * i;
                var tint = i == 1 ? warp : waveYarn;
                Weave(
                    new Vector2(-dx, side * dz),
                    new Vector2(dx, side * dz),
                    i == 1 ? .076f : .024f,
                    tint
                );
                Weave(
                    new Vector2(side * dx, -dz),
                    new Vector2(side * dx, dz),
                    i == 1 ? .076f : .024f,
                    tint
                );
            }
            for (int j = 0; j < 8; j++)
            {
                float x = -1.94f + j * .55f;
                var center = new Vector2(x, side * .99f);
                Vector2 a = center + Vector2.left * .238f,
                    b = center + Vector2.up * .18f,
                    c = center + Vector2.right * .238f,
                    d = center + Vector2.down * .18f;
                var yarn = j % 2 == 0 ? clayYarn : waveYarn;
                Weave(a, b, .029f, yarn);
                Weave(b, c, .029f, yarn);
                Weave(c, d, .029f, yarn);
                Weave(d, a, .029f, yarn);
                Weave(center - Vector2.right * .092f, center + Vector2.right * .092f, .037f, warp);
            }
        }
        var sofa = Room(-4.81f, 0, 1.68f);
        Cushion(m, sofa + U * .30f, V(1.19f, .41f, 3.22f), .20f, DarkCloth);
        Cushion(m, sofa + V(-.40f, .82f, 0), V(.32f, .87f, 3.10f), .14f, Storm);
        for (int i = 0; i < 3; i++)
        {
            Cushion(m, sofa + V(.075f, .55f, (i - 1) * .94f), V(.99f, .27f, .90f), .14f, Storm);
            Cushion(
                m,
                sofa + V(-.21f, .86f, (i - 1) * .93f),
                V(.31f, .55f, .86f),
                .11f,
                i == 0 ? Canvas : Storm
            );
        }
        for (int side = -1; side <= 1; side += 2)
            Cushion(m, sofa + V(.045f, .66f, side * 1.46f), V(1.08f, .42f, .22f), .09f, Storm);
        // A folded wool throw follows the seat, rounds the armrest and hangs down its outer face.
        Vector3 Throw(float u, float t)
        {
            float z,
                y;
            if (t < .36f)
            {
                float v = t / .36f;
                z = Mathf.Lerp(-.78f, -1.33f, v);
                y = .706f + .186f * Mathf.SmoothStep(0, 1, v);
            }
            else if (t < .59f)
            {
                float v = (t - .36f) / .23f;
                z = Mathf.Lerp(-1.33f, -1.60f, v);
                y = .896f + .028f * Mathf.Sin(v * Mathf.PI);
            }
            else
            {
                float v = (t - .59f) / .41f;
                z = -1.60f - .057f * Mathf.Sin(v * Mathf.PI);
                y = Mathf.Lerp(.89f, .30f, v);
            }
            float folds =
                Mathf.Sin(u * 18 + t * 3.8f) * .026f + Mathf.Sin(u * 29 - t * 5.2f) * .009f;
            return sofa
                + V(
                    -.26f + u * .70f + t * .052f,
                    y + folds,
                    z + folds * t + .024f * Mathf.Cos(u * 16) * (1 - t)
                );
        }
        for (int i = 0; i < 15; i++)
        for (int j = 0; j < 20; j++)
        {
            float a = i / 15f,
                b = (i + 1) / 15f,
                t = j / 20f,
                h = (j + 1) / 20f;
            var dye =
                j == 1 || j == 3 || j == 17 || j == 19 ? warp
                : j == 2 || j == 18 ? clayYarn
                : Cloth;
            m.Face(Throw(a, t), Throw(b, t), Throw(b, h), Throw(a, h), j < 12 ? U : -Z, dye);
        }
        Block(sofa + U * .52f, V(1.14f, 1.10f, 3.09f));
        var coffee = Room(-1.8f, 0, 1.59f);
        Cushion(m, coffee + U * .44f, V(1.51f, .12f, 1.97f), .35f, Stone);
        m.Bar(coffee + V(.36f, .05f, .42f), coffee + V(.24f, .38f, .29f), .11f, Walnut, 12);
        m.Bar(coffee + V(-.39f, .05f, -.54f), coffee + V(-.27f, .38f, -.43f), .12f, Walnut, 12);
        Block(coffee + U * .35f, V(1.42f, .7f, 1.82f));
        Book(m, coffee + V(-.12f, .51f, -.28f), .48f, .37f, 9, Clay);
        Book(m, coffee + V(-.10f, .59f, -.27f), .39f, .32f, -4, DarkCloth);
        Mug(m, coffee + V(.31f, .51f, .37f), Celadon);
        Vessel(m, coffee + V(-.19f, .52f, .48f), .12f, .14f, Oak);
        var chair = Room(3.13f, 0, 3.28f);
        Cushion(m, chair + U * .54f, V(.98f, .32f, .94f), .26f, Canvas);
        Cushion(m, chair + V(.04f, .91f, .38f), V(.94f, .60f, .21f), .10f, Canvas);
        for (int i = -1; i <= 1; i += 2)
        for (int j = -1; j <= 1; j += 2)
            m.Bar(
                chair + V(i * .47f, .05f, j * .42f),
                chair + V(i * .34f, .48f, j * .29f),
                .039f,
                Walnut,
                9
            );
        Block(chair + U * .59f, V(.92f, 1.16f, .91f));
        Plant(m, Room(-5.76f, 0, 4.27f), 1.43f);
    }

    void Study(RoverMesh m)
    {
        Vector3 desk = Room(2.24f, 0, -3.16f);
        Cushion(m, desk + U * .84f, V(3.28f, .16f, .99f), .16f, Oak);
        for (int x = -1; x <= 1; x += 2)
        for (int z = -1; z <= 1; z += 2)
            m.Bar(
                desk + V(x * 1.37f, .05f, z * .40f),
                desk + V(x * 1.27f, .77f, z * .32f),
                .037f,
                Brass,
                10
            );
        Block(desk + U * .57f, V(3.17f, 1.03f, .91f));
        var pass = desk + V(.19f, .934f, .27f);
        m.Box(pass, V(.22f, .021f, .14f), Ink);
        m.Mark(pass + U * .013f, X * .101f, -Z * .061f, 0, 3, Print);
        for (int j = 0; j < 18; j++)
        {
            float a = j * .26f,
                b = (j + 1) * .26f;
            m.Bar(
                pass + V(.19f + .11f * Mathf.Cos(a), .007f, .02f + .065f * Mathf.Sin(a)),
                pass + V(.19f + .11f * Mathf.Cos(b), .007f, .02f + .065f * Mathf.Sin(b)),
                .006f,
                Coral,
                5
            );
        }
        m.Box(desk + V(-.65f, .94f, -.07f), V(.69f, .045f, .49f), Ink);
        m.Mark(desk + V(-.65f, .967f, -.07f), X * .30f, -Z * .20f, 1, 2, Print);
        Mug(m, desk + V(.91f, .93f, .12f), Cloth);
        Vessel(m, desk + V(1.14f, .93f, -.20f), .078f, .15f, Celadon);
        for (int i = 0; i < 5; i++)
            m.Bar(
                desk + V(1.12f + i * .012f, 1.05f, -.19f),
                desk + V(1.10f + i * .019f, 1.15f + (i % 3) * .011f, -.17f),
                .004f,
                i % 2 == 0 ? Brass : Walnut,
                6
            );
        for (int i = 0; i < 2; i++)
        {
            var shelf = Room(2.21f, 1.51f + i * .63f, -5.24f);
            m.Box(shelf, V(3.40f, .079f, .37f), Oak);
            for (int j = 0; j < 9; j++)
                m.Box(
                    shelf + V(-1.17f + j * .125f, .16f + (j % 4) * .021f, 0),
                    V(.10f, .25f + (j % 4) * .042f, .22f),
                    j % 3 == 0 ? Storm
                        : j % 3 == 1 ? Canvas
                        : Clay
                );
            Vessel(m, shelf + V(.72f, .045f, .012f), .12f, .29f, i == 1 ? Celadon : Cloth, .58f);
            Vessel(m, shelf + V(1.06f, .045f, -.018f), .08f, .18f, Iron, .62f);
        }
    }
}
