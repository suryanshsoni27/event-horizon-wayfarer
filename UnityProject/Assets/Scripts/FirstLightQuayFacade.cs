using UnityEngine;
using F = RoverMesh.Finish;

public sealed partial class FirstLightQuay
{
    // Four carried slabs leave the footpath below the tower open. The upper three
    // storeys share a precast frame, with a deeper loggia facing the salt pier.
    void SaltglassArcade(RoverMesh m)
    {
        var panes = new RoverMesh();
        var green = Coat(34, 87, 88, .32f, .52f);
        var shadow = Coat(31, 39, 42, .27f, .41f);
        var clay = Coat(174, 105, 73, .05f, .28f, 2);
        var light = Coat(246, 204, 139, .11f, .35f, 0, .68f);
        for (int floor = 1; floor <= 4; floor++)
        {
            float y = floor * 3.45f;
            var center = V(-.45f, y - .21f, -.2f);
            Cushion(m, center, V(12.35f, .47f, 10.60f), .406f, Stucco);
            Cushion(m, center + U * .091f, V(12.411f, .16f, 10.66f), .426f, green);
            Cushion(m, center - U * .074f, V(12.389f, .031f, 10.654f), .419f, AgedGold);
            m.Box(V(-.45f, y + .027f, 4.67f), V(12.11f, .086f, .89f), SmokedAsh);
            if (floor == 4)
                continue;

            // Face and return walls have different bay rhythms. All the openings are
            // inset into a projecting reveal, with actual shelves behind the glass.
            Cushion(m, V(-.55f, y + 1.51f, .04f), V(10.82f, 3.031f, 8.63f), .213f, clay);
            foreach (int side in new[] { -1, 1 })
            {
                var wall = new Front(V(-.55f, y, .04f + side * 4.315f), Z * side);
                for (int bay = 0; bay < 6; bay++)
                {
                    float x = (bay - 2.5f) * 1.729f;
                    int seed = 17 + bay * 7 + floor * 11 + side * 13;
                    GalleryWindow(m, panes, wall, x, seed, green, shadow, light);
                }
                var block = new Front(V(-.55f + side * 5.41f, y, .04f), X * side);
                for (int bay = 0; bay < 3; bay++)
                    GalleryWindow(
                        m,
                        panes,
                        block,
                        (bay - .47f) * 1.69f * side,
                        floor * 4 + bay * 3 + side + 6,
                        green,
                        shadow,
                        light
                    );
                block.Box(m, -side * 3.247f, 1.57f, .033f, 1.194f, 2.894f, .141f, green);
                for (int k = 0; k < 18; k++)
                    block.Box(
                        m,
                        -side * 3.246f,
                        .58f + .113f * k,
                        .135f,
                        1.114f,
                        .068f,
                        .137f,
                        k % 2 == 1 ? OldTeak : Walnut
                    );
                var pipe = block.At(-side * 3.918f, .041f, .127f);
                m.Bar(pipe, pipe + U * 3.027f, .069f, AgedGold, 8);
                for (int k = 0; k < 2; k++)
                    m.Bar(
                        pipe + U * (.43f + 1.83f * k),
                        pipe + U * (.49f + 1.83f * k),
                        .089f,
                        Ink,
                        9
                    );
            }
            var rail = new Front(V(-.45f, y, 5.063f), Z);
            Shaft(m, rail.At(-5.71f, 1.114f, 0), rail.At(5.71f, 1.114f, 0), .036f, Brass, 10);
            rail.Box(m, 0, .181f, 0, 11.42f, .062f, .054f, Ink);
            for (int j = 0; j < 9; j++)
            {
                float x = -5.691f + j * 1.4228f;
                rail.Box(m, x, .575f, .002f, .044f, 1.03f, .061f, green);
                rail.Box(m, x, .122f, .002f, .083f, .186f, .084f, AgedGold);
                if (j < 8)
                {
                    var p = rail.At(x + .022f, .184f, 0);
                    panes.Face(
                        p,
                        p + X * 1.378f,
                        p + X * 1.378f + U * .903f,
                        p + U * .903f,
                        Z,
                        Enamel
                    );
                }
            }
            // West-facing timber screens slide on paired overhead tracks.
            int left =
                floor == 1 ? 0
                : floor == 2 ? 11
                : 3;
            for (int j = 0; j < 17; j++)
                rail.Box(
                    m,
                    -5.54f + (left + j) * .177f,
                    1.535f,
                    -.389f,
                    .074f,
                    2.92f,
                    .171f,
                    j % 5 == 1 ? OldTeak : Walnut
                );
            rail.Box(m, -4.123f + .177f * left, 2.907f, -.389f, 3.17f, .133f, .213f, Iron);
            rail.Box(m, -4.123f + .177f * left, .177f, -.389f, 3.17f, .143f, .206f, Iron);
            for (int j = 0; j < 2; j++)
            {
                float x = 1.15f + j * 2.461f - .37f * floor;
                rail.Box(m, x, .988f, .182f, 1.51f, .303f, .319f, green);
                rail.Box(m, x, 1.131f, .182f, 1.531f, .033f, .331f, AgedGold);
                rail.Box(m, x, 1.148f, .182f, 1.46f, .017f, .28f, SmokedAsh);
                for (int k = 0; k < 3; k++)
                {
                    var pos = rail.At(x + (k - 1) * .45f, 1.16f, .182f);
                    for (int l = 0; l < 4; l++)
                    {
                        var tip =
                            pos
                            + V(
                                .176f * Mathf.Sin(2 * l + floor),
                                .19f + .054f * k,
                                .196f * Mathf.Cos(3 * l)
                            );
                        var mid = (tip + pos) * .5f + U * .06f;
                        m.Face(
                            pos,
                            mid - X * .078f,
                            tip,
                            mid + X * .078f,
                            Z,
                            k == 1 ? LeafLight : Leaf
                        );
                    }
                }
            }
        }

        // Coffer beams terminate above the supported arcade. Under-slab lights
        // and drains break up the shadow over the street-level lift entry.
        for (int j = 0; j < 14; j++)
        {
            float x = -5.652f + j * .799f;
            m.Box(V(x, 2.972f, 0), V(.118f, .097f, 9.697f), SmokedAsh);
            if (j % 3 == 1)
                m.Box(V(x, 2.918f, .136f), V(.046f, .017f, 8.723f), light);
        }
        foreach (float x in new[] { -5.9f, 4.45f })
        foreach (float z in new[] { -4.8f, 2.30f })
        {
            var p = V(x, 0, z);
            m.Box(p + U * 2.859f, V(.824f, .282f, .91f), green);
            m.Box(p + U * 2.707f, V(.819f, .033f, .906f), Brass);
            m.Box(p + U * .347f, V(.582f, .702f, .679f), BlueStone);
            m.Box(p + U * .677f, V(.603f, .049f, .697f), AgedGold);
            m.Box(p + V(0, 1.698f, .33f), V(.081f, 2.005f, .023f), light);
        }
        Render(panes, Root, "Saltglass / lower loggias and sash glazing", glazing);
    }

    static void GalleryWindow(
        RoverMesh m,
        RoverMesh panes,
        Front wall,
        float x,
        int seed,
        F frame,
        F shadow,
        F lit
    )
    {
        wall.Box(m, x, 1.57f, .08f, 1.533f, 2.256f, .181f, shadow);
        for (int edge = -1; edge <= 1; edge += 2)
        {
            wall.Box(m, x + edge * .736f, 1.57f, .173f, .069f, 2.319f, .344f, frame);
            wall.Box(m, x, 1.57f + edge * 1.116f, .178f, 1.571f, .097f, .348f, frame);
        }
        wall.Box(m, x + .21f, 1.57f, .339f, .049f, 2.248f, .064f, frame);
        wall.Box(m, x, 2.227f, .313f, 1.504f, .051f, .109f, AgedGold);
        if (seed % 5 == 1 || seed % 7 == 2)
        {
            wall.Box(m, x, 2.446f, .176f, 1.432f, .389f, .022f, lit);
            wall.Box(m, x, 1.125f, .22f, 1.442f, .081f, .107f, OldTeak);
            wall.Box(m, x - .289f, 1.288f, .23f, .677f, .261f, .084f, OldTeak);
        }
        else if (seed % 3 != 1)
        {
            float draw = .396f + (seed % 6) * .304f;
            wall.Box(
                m,
                x,
                2.571f - draw * .5f,
                .211f,
                1.41f,
                draw,
                .035f,
                seed % 2 == 1 ? Canvas : Celadon
            );
            wall.Box(m, x, 2.57f - draw, .226f, 1.414f, .039f, .064f, Walnut);
        }
        var p = wall.At(x, 1.57f, .289f);
        var edgeSpan = wall.across * .71f;
        panes.Face(
            p - edgeSpan - U * 1.065f,
            p + edgeSpan - U * 1.065f,
            p + edgeSpan + U * 1.065f,
            p - edgeSpan + U * 1.065f,
            wall.face,
            Enamel
        );
    }
}
