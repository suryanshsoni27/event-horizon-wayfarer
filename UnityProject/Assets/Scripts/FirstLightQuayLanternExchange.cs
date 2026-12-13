using UnityEngine;
using F = RoverMesh.Finish;

public sealed partial class FirstLightQuay
{
    // The original tide office was built around a suspended room-sized radio. The roof antenna,
    // public hall, switchboard and archive all share the same north-facing, metre-scale frontage.
    void SignalExchange()
    {
        var stone = new RoverMesh();
        var desk = new RoverMesh();
        var hall = new Front(V(-1.5f, PlazaLevel, ExchangeFront), Z);
        hall.Box(stone, 0, -2.83f, -3.69f, 11, 5.66f, 7.38f, Limestone);
        hall.Box(stone, 0, 3.65f, -7.14f, 11, 7.3f, .36f, GlazedTile);
        FrontBounds(hall, 0, 3.65f, -7.14f, 11, 7.3f, .36f);
        hall.Box(stone, 0, 7.32f, -3.51f, 11, .32f, 7.36f, NightTile);
        for (int side = -1; side <= 1; side += 2)
        {
            hall.Box(stone, side * 5.37f, 3.8f, -3.63f, .32f, 7.62f, 7.38f, Limestone);
            FrontBounds(hall, side * 5.37f, 3.8f, -3.63f, .32f, 7.62f, 7.38f);
            hall.Box(stone, side * 4.47f, 3.67f, -0.23f, 2.06f, 7.34f, .56f, NightTile);
            FrontBounds(hall, side * 4.47f, 3.67f, -0.23f, 2.06f, 7.34f, .56f);
            for (int j = 0; j < 3; j++)
            {
                var footing = hall.At(side * (3.58f + j * .64f), 0, .24f);
                stone.Turned(
                    footing,
                    new[]
                    {
                        new Vector2(.33f, 0),
                        new Vector2(.32f, .48f),
                        new Vector2(.23f, .70f),
                        new Vector2(.15f, .93f),
                        new Vector2(.147f, 6.69f),
                        new Vector2(.28f, 7.11f),
                    },
                    10,
                    j == 0 ? DistressedBrass : Limestone
                );
                stone.Bar(
                    footing + U * 1.18f + Z * .153f,
                    footing + U * 6.63f + Z * .153f,
                    .026f,
                    HoneyLight,
                    6
                );
            }
            var wall = new Front(hall.At(5.185f * side, 0, -3.43f), -X * side);
            wall.Box(stone, 0, .71f, .013f, 6.76f, 1.36f, .09f, GlazedTile);
            wall.Box(stone, 0, 1.40f, .036f, 6.77f, .106f, .13f, Brass);
            LanternSign(stone, wall, 1.17f, 2.39f, .071f, 2.63f, 1.53f, side < 0 ? 14 : 11, false);
            LanternSign(stone, wall, -1.75f, 2.39f, .071f, 2.44f, 1.53f, side < 0 ? 7 : 13, false);
            for (int i = 0; i < 4; i++)
                Window(stone, wall, -2.47f + i * 1.67f, 3.87f, .04f, 1.32f, 2.72f, i + side + 5);
        }
        Arch(stone, hall, 0, 3.24f, 3.43f, 7.24f, .078f, NightTile);
        // A radial clerestory is divided by brass rays. The openings beneath it are traversable.
        hall.Box(stone, 0, 3.43f, -0.08f, 7.26f, .36f, .44f, DarkCopper);
        for (int j = 0; j < 22; j++)
        {
            Vector3 Point(int tick, float radius) =>
                hall.At(
                    Mathf.Cos(tick * Mathf.PI / 22) * radius,
                    3.24f + Mathf.Sin(tick * Mathf.PI / 22) * radius,
                    -0.16f
                );
            Vector3 p = Point(j, 3.43f),
                q = Point(j + 1, 3.43f);
            stone.Face(
                Point(j, .21f),
                Point(j + 1, .21f),
                q,
                p,
                Z,
                j % 4 == 0 ? LampGlass : GlazedTile
            );
            stone.Bar(Point(j, .28f) + Z * .117f, p + Z * .117f, .044f, DistressedBrass, 7);
            for (int line = 1; line <= 3; line++)
            {
                float radius = 3.4f - line * .84f;
                stone.Bar(
                    Point(j, radius) + Z * .126f,
                    Point(j + 1, radius) + Z * .126f,
                    line == 2 ? .064f : .035f,
                    line == 1 ? HoneyLight : DistressedBrass,
                    6
                );
            }
        }
        LanternSign(stone, hall, 0, 3.93f, .26f, 6.91f, 1.08f, 0);
        hall.Box(stone, 0, 7.21f, -3.45f, 11.57f, .31f, 8.46f, DistressedBrass);
        hall.Box(stone, 0, 7.52f, -3.51f, 11.94f, .30f, 8.68f, Patina);
        for (int i = 0; i < 10; i++)
        {
            float z = -0.78f - i * .643f;
            hall.Box(stone, 0, 6.96f, z, 10.4f, .33f, .13f, Oak);
        }
        hall.Box(stone, 0, 7.84f, -3.72f, 10.97f, .61f, 7.65f, HarbourStone);
        ReceiverCrown(stone, hall.At(0, 8.13f, -3.49f));
        RelayCounter(desk, hall);
        for (int i = 0; i < 3; i++)
        {
            var kit = new RoverMesh();
            DeskService(kit, hall, i);
            serviceKit[i] = Render(
                kit,
                Root,
                i == 1 ? "Parcel desk / emergency distribution"
                    : i == 2 ? "Night archive / hydrophone restoration"
                    : "Night desk / outgoing transmissions",
                lanternFinish
            );
        }
        Render(
            stone,
            Root,
            "Signal exchange / fanlight, copper receiver and public gallery",
            lanternFinish
        );
        Render(
            desk,
            Root,
            "Signal exchange / routing board, teleprinter and map cases",
            lanternFinish
        );
        Lamp(hall.At(-2.23f, 2.40f, -2.9f), new Color(1, .65f, .35f), 5.86f, 3.34f);
        Lamp(hall.At(1.61f, 2.65f, -2.1f), new Color(.78f, .93f, 1), 6.35f, 3.75f);
    }

    static void ReceiverCrown(RoverMesh m, Vector3 center)
    {
        m.Turned(
            center,
            new[]
            {
                new Vector2(3.35f, 0),
                new Vector2(3.39f, .24f),
                new Vector2(3.15f, .50f),
                new Vector2(3.15f, 2.28f),
                new Vector2(3.36f, 2.40f),
                new Vector2(3.29f, 2.64f),
                new Vector2(2.23f, 3.08f),
                new Vector2(1.31f, 3.46f),
                new Vector2(.39f, 3.61f),
            },
            24,
            Patina
        );
        for (int i = 0; i < 18; i++)
        {
            var spin = Quaternion.Euler(0, i * 20, 0);
            var d = spin * Z;
            m.Box(
                center + d * 3.157f + U * 1.37f,
                V(.85f, 1.58f, .11f),
                i % 4 == 2 ? LampGlass : HarborGlass,
                spin
            );
            m.Bar(
                center + d * 3.24f + U * 2.68f,
                center + d * .42f + U * 3.64f,
                .034f,
                DistressedBrass,
                6
            );
            m.Bar(
                center + d * 3.24f + U * .51f,
                center + d * 3.24f + U * 2.25f,
                .030f,
                DistressedBrass,
                6
            );
        }
        var basePole = center + U * 3.56f;
        m.Bar(basePole, basePole + U * 6.48f, .133f, PaintedIron, 10);
        for (int i = 0; i < 5; i++)
        {
            float radius = 2.44f - .43f * i;
            float level = .69f + i * .93f;
            m.Turned(
                basePole + U * level,
                new[]
                {
                    new Vector2(radius - .11f, -0.051f),
                    new Vector2(radius, -0.05f),
                    new Vector2(radius, .05f),
                    new Vector2(radius - .11f, .05f),
                    new Vector2(radius - .11f, -0.051f),
                },
                24,
                i % 2 == 0 ? DistressedBrass : OpalLight
            );
            m.Bar(
                basePole + U * level - X * radius,
                basePole + U * level + X * radius,
                .055f,
                DarkCopper,
                7
            );
            m.Bar(
                basePole + U * level - Z * radius,
                basePole + U * level + Z * radius,
                .055f,
                DarkCopper,
                7
            );
        }
        m.Oval(basePole + U * 6.52f, V(.24f, .40f, .24f), HoneyLight);
    }

    void RelayCounter(RoverMesh m, Front f)
    {
        var desk = f.At(0, 0, -2.72f);
        Cushion(m, desk + U * .50f, V(7.24f, 1.01f, .76f), .18f, NightTile);
        Cushion(m, desk + U * 1.064f, V(7.42f, .118f, .87f), .16f, Oak);
        FrontBounds(f, 0, .57f, -2.72f, 7.4f, 1.13f, .87f);
        for (int i = 0; i < 45; i++)
            f.Box(m, -3.39f + .154f * i, .54f, -2.325f, .035f, .85f, .047f, DistressedBrass);
        f.Box(m, 0, .97f, -2.30f, 6.96f, .038f, .065f, HoneyLight);
        // Inked parcel forms and the original punched tape spool.
        Book(m, desk + V(1.21f, 1.127f, .012f), .42f, .31f, 7, Aubergine);
        Mug(m, desk + V(-1.23f, 1.128f, .022f), GlazedTile);
        for (int side = -1; side <= 1; side += 2)
        {
            var lamp = desk + V(side * 2.85f, 1.124f, -0.16f);
            m.Bar(lamp, lamp + U * .05f, .165f, DistressedBrass, 12);
            m.Bar(lamp + U * .047f, lamp + U * .42f, .021f, DistressedBrass, 7);
            m.Bar(lamp + U * .42f, lamp + U * .55f + Z * .25f, .024f, DarkCopper, 7);
            var shade = lamp + U * .45f + Z * .25f;
            m.Turned(
                shade,
                new[]
                {
                    new Vector2(.162f, 0),
                    new Vector2(.161f, .034f),
                    new Vector2(.051f, .137f),
                    new Vector2(.01f, .139f),
                },
                18,
                Patina
            );
            m.Bar(shade - U * .026f, shade, .126f, HoneyLight, 14);
            var sorter = f.At(side * 3.37f, 0, -6.41f);
            m.Box(sorter + U * 1.61f, V(2.95f, 3.22f, 1), Walnut);
            for (int j = 0; j < 6; j++)
            for (int k = 0; k < 4; k++)
            {
                var tray = sorter + V(k * .70f - 1.05f, .33f + j * .51f, .54f);
                bool open = (j * 3 + k + side * 2) % 7 == 0;
                m.Box(tray, V(.657f, .46f, .09f), open ? Ink : Oak);
                if (!open)
                {
                    m.Box(tray + Z * .055f, V(.24f, .094f, .021f), Brass);
                    m.Box(tray + Z * .073f, V(.184f, .057f, .012f), CreamCanvas);
                    m.Box(tray + V(0, -0.099f, .080f), V(.19f, .034f, .068f), DarkCopper);
                }
                else
                    for (int parcel = 0; parcel < 4; parcel++)
                        m.Box(
                            tray + V(.014f * parcel, -0.181f + parcel * .073f, .068f),
                            V(.40f, .054f, .14f),
                            parcel % 2 == 0 ? CreamCanvas : Canvas
                        );
            }
        }
        f.Box(m, 0, 1.67f, -6.56f, 3.72f, 3.34f, .81f, Ink);
        LanternSign(m, f, 0, 2.34f, -6.102f, 3.15f, 1.37f, 12);
        for (int row = 0; row < 5; row++)
        for (int i = 0; i < 17; i++)
            f.Box(
                m,
                -1.5f + i * .188f,
                .43f + .214f * row,
                -6.11f,
                .105f,
                .087f,
                .072f,
                (i * 3 + row) % 8 == 0 ? HoneyLight
                    : (i + row) % 6 == 1 ? OpalLight
                    : DarkCopper
            );
        for (int i = 0; i < 3; i++)
        {
            var p = f.At((i - 1) * 2.9f, 2.86f, -3.615f);
            m.Bar(p + U * .15f, p + U * 4.17f, .021f, DarkCopper);
            m.Turned(
                p,
                new[]
                {
                    new Vector2(.40f, 0),
                    new Vector2(.38f, .079f),
                    new Vector2(.15f, .24f),
                    new Vector2(.034f, .28f),
                },
                18,
                Patina
            );
            m.Bar(p - U * .043f, p, .33f, HoneyLight, 14);
        }
    }

    static void DeskService(RoverMesh m, Front f, int route)
    {
        LanternSign(m, f, 0, .58f, -2.242f, 2.87f, .62f, 8 + route);
        LanternSign(m, f, 0, 4.30f, -6.86f, 4.81f, 1.43f, 8 + route);
        if (route == 0)
            return;
        for (int side = -1; side <= 1; side += 2)
        {
            var basePoint = f.At(side * 2.07f, 1.125f, -2.75f);
            if (route == 1)
            {
                for (int i = 0; i < 3; i++)
                {
                    var p = basePoint + V((i % 2) * .042f, .108f + .224f * i, 0);
                    m.Box(p, V(.75f, .212f, .45f), i == 1 ? CreamCanvas : Canvas);
                    foreach (float x in new[] { -0.21f, .21f })
                        m.Box(p + X * x, V(.051f, .221f, .46f), RustCanvas);
                    m.Box(p + Z * .232f, V(.28f, .122f, .016f), OldLime);
                    m.Box(p + Z * .243f, V(.034f, .10f, .008f), Coral);
                    m.Box(p + Z * .245f, V(.10f, .034f, .008f), Coral);
                }
                continue;
            }
            // A pair of field decks with independently threaded reels flank the archive console.
            m.Box(basePoint + U * .32f, V(1.03f, .64f, .45f), PaintedIron);
            m.Box(basePoint + U * .32f + Z * .23f, V(.95f, .54f, .027f), NightTile);
            for (int reel = 0; reel < 2; reel++)
            {
                var p = basePoint + V(reel == 0 ? -0.218f : .218f, .37f, .245f);
                m.Bar(p, p + Z * .047f, .201f, DarkCopper, 20);
                m.Bar(p + Z * .047f, p + Z * .071f, .17f, Ink, 20);
                m.Bar(p + Z * .071f, p + Z * .081f, .051f, Brass, 12);
                for (int arm = 0; arm < 3; arm++)
                {
                    var spoke = Quaternion.AngleAxis(120 * arm, Z) * X;
                    m.Bar(p + Z * .078f, p + Z * .078f + spoke * .171f, .016f, OldLime, 5);
                }
            }
            for (int j = 0; j < 6; j++)
                m.Box(
                    basePoint + V(-0.35f + .134f * j, .10f, .26f),
                    V(.087f, .048f, .035f),
                    j == 0 ? Coral
                        : j == 4 ? OpalLight
                        : Chrome
                );
        }
    }
}
