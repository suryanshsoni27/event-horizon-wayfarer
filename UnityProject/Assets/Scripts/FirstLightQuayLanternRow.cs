using UnityEngine;
using F = RoverMesh.Finish;

public sealed partial class FirstLightQuay
{
    void LanternRow()
    {
        var street = new RoverMesh();
        var view = new RoverMesh();
        // The two runs of hillside terraces have stepped plinths, independently recessed bays
        // and matching windows on the return walls. The track spans the last pair at roof height.
        for (int side = 0; side < 2; side++)
        {
            float x = side == 0 ? StairWest : StairEast;
            var facing = side == 0 ? X : -X;
            for (int i = 0; i < 3; i++)
            {
                float z = StairStart - (i + .5f) * 17 / 3;
                var f = new Front(V(x, LanternHeight(z), z), facing);
                var masonry =
                    i == 0 ? (side == 0 ? Aubergine : OchreBrick)
                    : i == 1 ? (side == 0 ? GlazedTile : PortBrick)
                    : Limestone;
                int print = side == 0 ? 2 + i : new[] { 5, 15, 13 }[i];
                var depth = side == 0 ? 7.25f : 4.03f;
                Residence(street, f, 17 / 3f, depth, i == 2 ? 1 : 2, print, masonry, true);
                if (i == 0)
                {
                    var end = new Front(
                        V(x + (side == 0 ? -1 : 1) * depth * .5f, 0, StairStart - .24f),
                        Z
                    );
                    for (int level = 0; level < 3; level++)
                    for (int j = 0; j < (side == 0 ? 3 : 2); j++)
                        Window(
                            street,
                            end,
                            (j - (side == 0 ? 1 : .5f)) * 2.0f,
                            1.22f + level * 3.06f,
                            .35f,
                            1.24f,
                            1.95f,
                            j + level
                        );
                    LanternSign(
                        street,
                        end,
                        0,
                        3.86f,
                        .4f,
                        depth * .79f,
                        1.05f,
                        side == 0 ? 3 : 5,
                        false
                    );
                    end.Box(street, 0, 9.95f, .26f, depth + .12f, .11f, .35f, DarkCopper);
                }
            }
        }
        // Return facades frame the square and hide neighbouring utility roofs. Every block
        // has a distinct trade at street height and individually dressed housing above it.
        var runs = new[]
        {
            (new Front(V(-15, PlazaLevel, -28.0f), X), 7f, 7f, 3, 2, OchreBrick),
            (new Front(V(-15, PlazaLevel, -35f), X), 7f, 7f, 2, 5, Aubergine),
            (new Front(V(StairEast, PlazaLevel, -28.0f), -X), 7f, 4.17f, 2, 15, GlazedTile),
            (new Front(V(StairEast, PlazaLevel, -35f), -X), 7f, 4.17f, 3, 4, Limestone),
            (new Front(V(-11, PlazaLevel, ExchangeFront), Z), 8f, 7f, 2, 3, PortBrick),
            (new Front(V(10.75f, PlazaLevel, ExchangeFront), Z), 13.5f, 6.5f, 3, 6, GlazedTile),
            (new Front(V(-10.5f, PlazaLevel, Landing), -Z), 9f, 6.4f, 2, 13, NightTile),
            (new Front(V(-1.5f, PlazaLevel, Landing), -Z), 9f, 6.4f, 1, 5, PortBrick),
            (new Front(V(7, PlazaLevel, Landing), -Z), 8f, 6.4f, 2, 4, OchreBrick),
        };
        foreach (var (f, w, d, upper, print, masonry) in runs)
            Residence(view, f, w, d, upper, print, masonry, false);
        var stall = new Front(V(-15, PlazaLevel, -28.0f), X);
        Canopy(view, stall, 0, 3.41f, .12f, 6.21f, 1.87f, KelpCanvas);
        Canopy(
            view,
            new Front(V(-15, PlazaLevel, -35), X),
            0,
            3.56f,
            .15f,
            6.36f,
            1.82f,
            RustCanvas
        );
        Lamp(stall.At(-1.76f, 2.69f, .78f), new Color(1, .61f, .32f), 7.61f, 5.92f);
        var station = new Front(V(10.75f, PlazaLevel, ExchangeFront), Z);
        station.Box(view, 0, 3.47f, .93f, 12.90f, .16f, 2.13f, Patina);
        station.Box(view, 0, 3.31f, 1.94f, 12.97f, .23f, .19f, DistressedBrass);
        station.Box(view, 0, 3.18f, 1.83f, 12.34f, .046f, .042f, HoneyLight);
        for (int i = 0; i < 6; i++)
        {
            float x = -6.1f + i * 2.44f;
            view.Bar(
                station.At(x, 4.24f, .14f),
                station.At(x, 3.47f, 1.86f),
                .047f,
                DistressedBrass,
                7
            );
        }
        LanternSign(view, station, 0, 2.67f, 1.73f, 3.71f, .71f, 6);
        LanternSign(view, station, -4.20f, 1.75f, .38f, 2.26f, 1.52f, 7);
        Lamp(station.At(1, 2.96f, 1.21f), new Color(.84f, .92f, 1), 8.28f, 6.10f);
        Render(
            street,
            Root,
            "Lantern Steps / hillside printmakers and family restaurants",
            lanternFinish
        );
        Render(
            view,
            Root,
            "Upper plaza / optician, theatre, bookbinder and rail concourse",
            lanternFinish
        );
    }

    void Residence(
        RoverMesh m,
        Front f,
        float w,
        float d,
        int upper,
        int sign,
        F masonry,
        bool stepped
    )
    {
        float roof = 3.96f + upper * 3.04f;
        int bays = Mathf.Max(2, Mathf.RoundToInt(w / 2.84f));
        // A deep foundation reaches the downhill grade. The upper wall sits on a continuous
        // lintel with a real recess for the goods behind each shop window.
        f.Box(m, 0, -3.76f, -d * .5f, w, 7.50f, d, HarbourStone);
        f.Box(m, 0, roof * .5f, -d * .5f - .31f, w, roof, d - .57f, masonry);
        FrontBounds(f, 0, roof * .5f - 1, -d * .5f, w, roof + 2, d);
        f.Box(m, 0, 3.54f, -0.16f, w + .15f, .44f, .96f, NightTile);
        f.Box(m, 0, 3.86f, -0.16f, w + .31f, .15f, 1.12f, Limestone);
        f.Box(m, 0, 3.99f, .22f, w + .15f, .079f, .28f, DistressedBrass);
        f.Box(m, 0, (roof + 4) * .5f, -0.34f, w, roof - 4, .67f, masonry);
        f.Box(m, 0, roof - .09f, -d * .5f, w + .21f, .24f, d + .72f, Limestone);
        f.Box(m, 0, roof + .19f, -d * .5f, w + .36f, .25f, d + .90f, Patina);
        for (int flank = -1; flank <= 1; flank += 2)
        {
            f.Box(m, flank * (w * .5f - .16f), roof * .5f, -0.24f, .29f, roof, .68f, Limestone);
            f.Box(m, flank * (w * .5f - .20f), 1.52f, .067f, .34f, 3.38f, .12f, PaintedIron);
        }
        for (int j = 0; j < bays; j++)
        {
            float bay = w / bays;
            float x = (j + .5f) * bay - w * .5f;
            bool entry = j == bays - 1;
            float floor = stepped ? LanternHeight(f.At(x, 0, 0).z) - f.foot.y : 0;
            float tall = 3.12f - floor;
            f.Box(m, x, 3.10f - tall * .5f, -0.38f, bay - .14f, tall, .33f, PaintedIron);
            f.Box(
                m,
                x,
                3.08f - tall * .5f,
                -0.19f,
                bay - .33f,
                tall - .15f,
                .075f,
                entry ? HarborGlass : LampGlass
            );
            f.Box(m, x, floor + .15f, -0.06f, bay - .03f, .29f, .28f, NightTile);
            if (entry)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    float frame = x + side * (bay * .5f - .21f);
                    f.Box(m, frame, (3.09f + floor) * .5f, .021f, .085f, tall, .122f, DarkCopper);
                    f.Box(
                        m,
                        x + side * .13f,
                        1.10f + floor,
                        .041f,
                        .047f,
                        .55f,
                        .14f,
                        DistressedBrass
                    );
                }
                f.Box(m, x, (3.08f + floor) * .5f, -0.065f, .074f, tall, .14f, DarkCopper);
                f.Box(m, x, 2.54f, -0.06f, bay - .26f, .08f, .14f, DarkCopper);
                f.Box(m, x, floor + .41f, -0.031f, bay - .44f, .48f, .088f, masonry);
            }
            else
            {
                f.Box(m, x, floor + .51f, -0.06f, bay - .16f, .90f, .52f, GlazedTile);
                f.Box(m, x, floor + .95f, .014f, bay - .13f, .086f, .54f, Oak);
                if (sign == 13 || sign == 6)
                    LanternSign(
                        m,
                        f,
                        x,
                        1.90f + floor * .52f,
                        .015f,
                        bay - .55f,
                        1.54f,
                        sign == 13 ? (j == 0 ? 13 : 14)
                            : j == 0 ? 5
                            : j == 1 ? 11
                            : j == 2 ? 13
                            : 14,
                        false
                    );
                else
                    Showcase(m, f, x, floor, bay, sign);
                f.Box(m, x, 2.47f, .032f, bay - .25f, .057f, .076f, Brass);
            }
            for (int level = 0; level < upper; level++)
            {
                float y = 4.59f + level * 3.04f;
                int variation = sign + level * 7 + j;
                Window(
                    m,
                    f,
                    x,
                    y,
                    .011f,
                    Mathf.Min(1.68f, bay - .67f),
                    1.91f,
                    variation,
                    (variation % 5 == 0 || variation % 7 == 0) && !stepped
                );
                if ((variation + sign) % 3 == 1 || sign == 6 && level == 0 && j % 2 == 0)
                    WindowGarden(m, f, x, y, variation);
                if (variation % 4 == 0)
                {
                    // Split shutters project at a small angle and cast distinct afternoon shadows.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var rotation = f.turn * Quaternion.Euler(0, side * -17f, 0);
                        m.Box(
                            f.At(x + side * .986f, y + .92f, .18f),
                            V(.31f, 1.92f, .07f),
                            Cobalt,
                            rotation
                        );
                    }
                }
            }
        }
        if (sign == 6 || sign == 3 || sign == 15)
            DryingLine(m, f, 0, upper == 3 ? 9.05f : 6.57f, Mathf.Min(6.1f, w - .68f), sign);
        if (sign == 2 || sign == 3 || sign == 6 || sign == 15)
            RooftopReceiver(m, f, roof, d);
        if (sign != 6)
            LanternSign(m, f, 0, 3.37f, .28f, w * .74f, .73f, sign);
        // Roofs carry air intakes, hoods and grated equipment screens, all in the frontage batch.
        for (int unit = 0; unit < 1 + sign % 2; unit++)
        {
            float x = unit == 0 ? -w * .23f : w * .26f;
            var p = f.At(x, roof + .38f, -d * .46f);
            f.Box(m, x, roof + .85f, -d * .46f, 1.29f, 1.24f, 1.07f, Weatherboard);
            for (int j = 0; j < 5; j++)
                f.Box(m, x, roof + .58f + j * .125f, -d * .46f + .54f, 1.16f, .074f, .084f, Ink);
            m.Bar(p + U * .95f, p + U * 1.76f, .29f, DarkCopper, 9);
            m.Bar(p + U * 1.73f, p + U * 1.85f, .40f, Patina, 10);
        }
    }

    static void Showcase(RoverMesh m, Front f, float x, float floor, float width, int sign)
    {
        float space = Mathf.Min(2.3f, width - .54f);
        for (int item = 0; item < 8; item++)
        {
            float at = x + space * ((item + .5f) / 8f - .5f);
            float y = floor + 1.01f;
            float h = .21f + .071f * ((item + sign) % 4);
            if (sign == 3)
            {
                f.Box(
                    m,
                    at,
                    y + h * .5f,
                    .02f,
                    space / 9.8f,
                    h,
                    .193f,
                    item % 2 == 0 ? Aubergine : NightTile
                );
                f.Box(m, at, y + h * .60f, .122f, space / 10.4f, .032f, .017f, Brass);
            }
            else if (sign == 2)
            {
                m.Oval(
                    f.At(at, y + .093f, .05f),
                    V(.20f, h * .57f, .19f),
                    item % 3 == 1 ? Coral : GoldenTile
                );
                m.Oval(f.At(at + .014f, y + .20f, .04f), V(.07f, .034f, .12f), LeafLight);
            }
            else
                m.Turned(
                    f.At(at, y, .04f),
                    new[]
                    {
                        new Vector2(.060f, 0),
                        new Vector2(.082f, h * .21f),
                        new Vector2(.078f, h * .64f),
                        new Vector2(.045f, h * .78f),
                        new Vector2(.045f, h),
                    },
                    8,
                    item % 3 == 1 ? NightTile : GlazedTile
                );
        }
    }
}
