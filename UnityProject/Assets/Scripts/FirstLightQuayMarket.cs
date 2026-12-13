using UnityEngine;
using F = RoverMesh.Finish;

public sealed partial class FirstLightQuay
{
    // The market bridges the original seafront to the net loft. The two atria are open-sided;
    // their columns and display counters are solid while the passage remains free to walk.
    void BuildQuayMarket()
    {
        var stone = new RoverMesh();
        var deck = new RoverMesh();
        var cafe = new RoverMesh();
        var plaza = Coat(174, 163, 144, .015f, .36f, 9);
        var basalt = Coat(91, 106, 104, .02f, .39f, 9);
        void Patch(float x0, float z0, float x1, float z1, float y, F finish)
        {
            stone.Face(V(x0, y, z0), V(x1, y, z0), V(x1, y, z1), V(x0, y, z1), U, finish);
        }
        Patch(-14.53f, -7.48f, 32.43f, 1.83f, .022f, plaza);
        Patch(-14.53f, 1.83f, 3.75f, 7.01f, .023f, plaza);
        Patch(-14.53f, 6.96f, 32.43f, 25.79f, .022f, plaza);
        Patch(12.62f, 7.29f, 25.77f, 17.29f, .035f, Coat(183, 167, 127, .02f, .49f, 7));
        Patch(12.62f, 7.34f, 25.75f, 7.54f, .038f, GlazedTile);
        Patch(12.62f, 16.99f, 25.75f, 17.20f, .038f, GlazedTile);
        Patch(12.64f, 7.36f, 12.85f, 17.17f, .039f, GlazedTile);
        Patch(14.06f, -7.20f, 14.27f, 1.77f, .029f, basalt);
        Patch(16.83f, -7.20f, 17.04f, 1.77f, .029f, basalt);
        void Wharf(Vector3 at, Vector3 size)
        {
            deck.Box(at - U * .43f, V(size.x, .85f, size.z), HarbourStone);
            SurfaceDeck(at - U * .43f, V(size.x, .85f, size.z));
            for (int k = 0; k < 4; k++)
            for (int i = 0; i < 3; i++)
            {
                var p = at + V(size.x * (-.45f + .30f * k), 0, size.z * (-.45f + .45f * i));
                deck.Bar(p - U * .64f, p - U * 13, .25f, Screen, 10);
                if (k < 3)
                    deck.Bar(p - U * 3.5f, p + X * (size.x * .30f) - U * .67f, .13f, DarkCopper, 8);
            }
        }
        Wharf(V(37.68f, 0, 18.35f), V(16.65f, 0, 22.4f));
        Wharf(V(8.1f, 0, 33.90f), V(14.4f, 0, 20.30f));
        Wharf(V(32.76f, 0, 4.34f), V(3.37f, 0, 5.55f));
        Patch(29.45f, 7.21f, 45.91f, 29.48f, .018f, plaza);
        Patch(.96f, 23.81f, 15.24f, 43.99f, .018f, basalt);
        Patch(32.40f, 1.89f, 34.42f, 6.78f, .036f, Pavement);

        var loft = new Front(V(29.65f, .10f, 18.50f), -X);
        NetLoft(loft);
        var west = new Front(V(8.10f, .04f, 31.95f), -Z);
        AuctionHall(west);
        var bakery = new Front(V(19.30f, 0, 7.06f), -Z);
        Canopy(cafe, bakery, -4.58f, 3.28f, .09f, 3.75f, 1.1f, KelpCanvas);
        Canopy(cafe, bakery, 4.58f, 3.28f, .09f, 3.75f, 1.1f, KelpCanvas);
        PortSign(cafe, bakery, 0, 3.25f, .18f, 4.87f, .83f, 9);
        var wall = new Front(V(25.46f, 0, 12.17f), -X);
        wall.Box(cafe, 0, 1.20f, .04f, 9.34f, .73f, .09f, GlazedTile);
        for (int j = 0; j < 2; j++)
        {
            wall.Box(cafe, 0, .87f + j * .69f, .10f, 9.30f, .036f, .11f, Brass);
            PortSign(cafe, wall, -3.4f + j * 6.69f, 2.29f, .11f, 1.42f, .90f, j == 0 ? 10 : 11);
        }
        // Cups hang by their handles above the service equipment; saucers stay stacked at the pass.
        for (int j = 0; j < 6; j++)
        {
            var at = wall.At(-2.14f + j * .32f, 1.80f, .45f);
            cafe.Bar(at + U * .17f, at, .016f, Brass, 6);
            Mug(cafe, at - U * .11f, j % 2 == 0 ? Celadon : OldLime);
            cafe.Turned(
                wall.At(2.17f, 1.15f + j * .026f, .76f),
                new[]
                {
                    new Vector2(.001f, 0),
                    new Vector2(.14f, .012f),
                    new Vector2(.145f, .028f),
                },
                18,
                OldLime
            );
        }
        CargoCycle(cafe, new Front(V(27.45f, .04f, 1.03f), new Vector3(.99f, 0, .05f)));
        Render(
            stone,
            Root,
            "Salt Exchange / laid flagstones, basalt kerbs and ceramic café paving",
            tradeMaterial
        );
        Render(deck, Root, "East quay / stone landing and braced timber piles", tradeMaterial);
        Render(
            cafe,
            Root,
            "First Light / enamel fascia, scalloped shades and glazed backbar",
            tradeMaterial
        );
    }

    static Vector3 ArchEdge(Front f, float x, float sill, float radius, float t, float z)
    {
        float a = t * Mathf.PI;
        return f.At(x + Mathf.Cos(a) * radius, sill + Mathf.Sin(a) * radius, z);
    }

    // Construct the load-bearing brick spandrel and its projecting cut-stone voussoirs.
    // The hole stays a real opening to the workshop, its tables and the light at the rear.
    static void Arch(
        RoverMesh m,
        Front f,
        float x,
        float spring,
        float r,
        float crown,
        float z,
        F wall
    )
    {
        const int divisions = 17;
        for (int i = 0; i < divisions; i++)
        {
            float a = i / (float)divisions,
                b = (i + 1) / (float)divisions;
            Vector3 p = ArchEdge(f, x, spring, r, a, z),
                q = ArchEdge(f, x, spring, r, b, z);
            float tx = x + Mathf.Cos(a * Mathf.PI) * r,
                ux = x + Mathf.Cos(b * Mathf.PI) * r;
            m.Face(p, q, f.At(ux, crown, z), f.At(tx, crown, z), f.face, wall);
            m.Face(p - f.face * .37f, q - f.face * .37f, q, p, -U, HarbourStone);
            float lip = i == divisions / 2 ? .38f : .24f;
            var ra = ArchEdge(f, x, spring, r + lip, a + .002f, z + .09f);
            var rb = ArchEdge(f, x, spring, r + lip, b - .002f, z + .09f);
            m.Face(
                ArchEdge(f, x, spring, r - .03f, a + .002f, z + .09f),
                ArchEdge(f, x, spring, r - .03f, b - .002f, z + .09f),
                rb,
                ra,
                f.face,
                i == divisions / 2 ? OldLime : HarbourStone
            );
        }
    }

    void NetLoft(Front f)
    {
        var shell = new RoverMesh();
        const float width = 16.2f,
            depth = 9.42f,
            spring = 2.28f;
        f.Box(shell, 0, .015f, -depth * .44f, width + .27f, .12f, depth + 1.12f, HarbourStone);
        f.Box(shell, 0, 4.79f, -depth + .13f, width, 9.58f, .30f, PortBrick);
        FrontBounds(f, 0, 2.5f, -depth + .13f, width, 5, .30f);
        for (int side = -1; side <= 1; side += 2)
        {
            f.Box(shell, side * width * .495f, 4.44f, -depth * .52f, .25f, 8.88f, depth, PortBrick);
            FrontBounds(f, side * width * .495f, 2.05f, -depth * .52f, .25f, 4.1f, depth);
            for (int j = 0; j < 3; j++)
                Window(
                    shell,
                    new Front(f.At(side * width * .498f, 0, -1.8f - j * 2.7f), f.across * side),
                    0,
                    5.15f,
                    0,
                    1.31f,
                    2.00f,
                    side + j + 3
                );
        }
        const int bays = 3;
        float spacing = width / bays;
        for (int j = 0; j <= bays; j++)
        {
            float x = -width * .5f + j * spacing;
            f.Box(shell, x, 2.23f, 0, .49f, 4.46f, .62f, PortBrick);
            f.Box(shell, x, .40f, .036f, .68f, .80f, .77f, HarbourStone);
            f.Box(shell, x, spring, .085f, .69f, .19f, .76f, OldLime);
            FrontBounds(f, x, 1.90f, 0, .52f, 3.80f, .63f);
        }
        f.Box(shell, 0, 4.96f, -.10f, width + .36f, .29f, .57f, HarbourStone);
        f.Box(shell, 0, 6.85f, -.19f, width + .06f, 3.65f, .39f, PortBrick);
        f.Box(shell, 0, 4.71f, -depth * .5f, width, .18f, depth, Walnut);
        for (int j = 0; j < bays; j++)
        {
            float x = (j + .5f) * spacing - width * .5f;
            Arch(shell, f, x, spring, spacing * .452f, 4.91f, .05f, PortBrick);
            Window(shell, f, x - .87f, 5.59f, .045f, 1.25f, 1.89f, j + 3);
            Window(shell, f, x + .87f, 5.59f, .045f, 1.25f, 1.89f, j + 12);
            PortSign(shell, f, x, 3.22f, -depth + .46f, 2.19f, .96f, j == 1 ? 1 : 8);
            for (int k = 0; k < 4; k++)
            {
                var rack = f.At(x - 1.66f + k * 1.07f, 0, -depth + 1.45f);
                shell.Bar(rack, rack + U * 2.38f, .06f, PaintedIron, 8);
                if (k == 3)
                    continue;
                shell.Bar(
                    rack + U * 2.2f,
                    rack + f.across * 1.20f + U * 2.2f,
                    .057f,
                    PaintedIron,
                    8
                );
                for (int h = 0; h < 8; h++)
                {
                    var a = rack + f.across * (.045f + h * .145f) + U * 2.16f;
                    var b = a - f.face * .31f - U * (1.12f + .26f * Mathf.Sin(h * .64f + j));
                    shell.Bar(a, b, .015f, h % 3 == 0 ? CreamCanvas : Canvas, 5);
                    if (h % 2 == 0)
                        shell.Oval(a - U * .35f, V(.14f, .22f, .14f), j % 2 == 0 ? Coral : OldLime);
                }
            }
            Crate(shell, f, x - .86f, -depth + 2.14f, .02f, 1.04f);
            Crate(shell, f, x - .80f, -depth + 2.12f, .56f, .9f);
            if (j == 0)
                Crate(shell, f, x + .74f, -depth + 2.74f, .02f, 1.11f);
            FrontBounds(f, x, 1.18f, -depth + 1.77f, spacing - .71f, 2.36f, 2.24f);
        }
        PortSign(shell, f, 0, 8.37f, .28f, 6.8f, 1.10f, 1);
        BarrelRoof(shell, f, width, depth, 8.77f, 2.65f, Patina);
        // An insulated copper apron seats the vault directly onto its projecting masonry cornice.
        f.Box(shell, 0, 8.71f, -depth * .5f, width + .48f, .39f, depth + .77f, DarkCopper);
        f.Box(shell, 0, 8.53f, -depth * .5f, width + .31f, .20f, depth + .52f, OldLime);
        const float rw = 5.45f,
            rh = 1.82f;
        for (int j = 0; j < 20; j++)
        {
            float a = j * Mathf.PI / 20,
                b = (j + 1) * Mathf.PI / 20;
            Vector3 Rim(float u) => f.At(Mathf.Cos(u) * rw, 8.91f + Mathf.Sin(u) * rh, .412f);
            var q = Rim(a);
            var h = Rim(b);
            var floorA = f.At(Mathf.Cos(a) * rw, 8.91f, .412f);
            var floorB = f.At(Mathf.Cos(b) * rw, 8.91f, .412f);
            if ((q - floorA).sqrMagnitude > .0001f)
                shell.Face(floorA, q, h, floorB, f.face, j % 7 == 0 ? LampGlass : HarborGlass);
            shell.Bar(q + f.face * .025f, h + f.face * .025f, .067f, DarkCopper, 8);
            if (j % 3 == 1)
                shell.Bar(f.At(0, 8.91f, .46f), q + f.face * .046f, .046f, Weatherboard, 6);
        }
        f.Box(shell, 0, 8.86f, .423f, rw * 2 + .26f, .13f, .16f, DarkCopper);

        // The exterior stair reaches the occupied drying loft through a door in its southern wall.
        var flank = new Front(f.At(-width * .506f, 0, -depth * .52f), -f.across);
        var low = flank.At(-3.84f, .13f, 1.42f);
        var top = flank.At(2.66f, 3.12f, 1.42f);
        const int steps = 17;
        for (int j = 0; j < steps; j++)
        {
            float t = (j + 1) / (float)steps;
            var q = Vector3.Lerp(low, top, t);
            shell.Box(q, V(.43f, .10f, 1.16f), Weatherboard, flank.turn);
            if (j % 4 == 0)
            {
                var p = q + flank.face * .55f;
                shell.Bar(p, p + U * .96f, .035f, PaintedIron, 7);
            }
        }
        for (int j = -1; j <= 1; j += 2)
        {
            var side = flank.face * (j * .51f);
            flank.Beam(
                shell,
                low + side - U * .12f,
                top + side - U * .12f,
                .12f,
                .19f,
                PaintedIron
            );
            flank.Beam(
                shell,
                low + side + U * .98f,
                top + side + U * .98f,
                .065f,
                .065f,
                DarkCopper
            );
        }
        flank.Box(shell, 3.10f, 3.06f, 1.01f, 1.18f, .16f, 2.04f, Weatherboard);
        flank.Box(shell, 2.99f, 4.07f, .10f, 1.04f, 1.99f, .19f, DarkCopper);
        flank.Box(shell, 2.99f, 4.06f, .22f, .85f, 1.79f, .05f, PaintedIron);
        flank.Box(shell, 2.99f, 4.32f, .26f, .61f, .76f, .035f, HarborGlass);
        PortSign(shell, flank, -1.85f, 2.63f, .24f, 2.69f, .72f, 8);
        tradeRamps.Add(
            new WharfRamp
            {
                start = low + U * .05f,
                end = top + U * .05f,
                side = flank.face,
                width = 1.16f,
            }
        );
        FrontBounds(flank, 3.10f, 3.06f, 1.01f, 1.18f, .16f, 2.04f, true);
        var stack = f.At(-4.3f, 10.1f, -depth * .60f);
        shell.Turned(
            stack,
            new[]
            {
                new Vector2(.44f, 0),
                new Vector2(.32f, 1.9f),
                new Vector2(.39f, 2.00f),
                new Vector2(.39f, 2.2f),
            },
            14,
            DarkCopper
        );
        Render(
            shell,
            Root,
            "Saltglass Net Loft / pilastered working arcade and copper barrel vault",
            tradeMaterial
        );
    }

    static void BarrelRoof(
        RoverMesh m,
        Front f,
        float w,
        float depth,
        float y,
        float rise,
        F finish
    )
    {
        // An elliptical vault gives a distinct profile from the quay and the landing approach.
        Vector3 Surface(float t, float z) =>
            f.At(Mathf.Cos(t * Mathf.PI) * (w * .5f + .24f), y + Mathf.Sin(t * Mathf.PI) * rise, z);
        for (int k = 0; k < 26; k++)
        {
            float a = k / 26f,
                b = (k + 1) / 26f;
            float front = .35f,
                back = -depth - .32f;
            Vector3 p = Surface(a, front),
                q = Surface(b, front),
                v = Surface(a, back),
                s = Surface(b, back);
            m.Face(p, q, s, v, U + (p + q - f.At(0, y, front) * 2) * .20f, finish);
            m.Face(
                f.At((Vector3.Dot(p - f.foot, f.across)), y - .03f, front),
                p,
                q,
                f.At(Vector3.Dot(q - f.foot, f.across), y - .03f, front),
                f.face,
                Weatherboard
            );
            for (int j = 0; j < 6; j++)
            {
                float z = Mathf.Lerp(front, back, j / 5f);
                m.Bar(Surface(a, z) + U * .035f, Surface(b, z) + U * .035f, .048f, DarkCopper, 6);
            }
        }
    }

    static void Crate(RoverMesh m, Front f, float x, float z, float y, float w)
    {
        for (int j = 0; j < 4; j++)
        {
            float row = y + .07f + j * .135f;
            for (int side = -1; side <= 1; side += 2)
            {
                f.Box(m, x, row, z + side * w * .35f, w, .104f, .056f, Weatherboard);
                f.Box(m, x + side * w * .47f, row, z, .055f, .104f, w * .70f, Walnut);
            }
        }
        for (int a = -1; a <= 1; a += 2)
        for (int b = -1; b <= 1; b += 2)
            f.Box(m, x + a * w * .43f, y + .28f, z + b * w * .32f, .075f, .57f, .075f, Walnut);
    }

    void AuctionHall(Front f)
    {
        var market = new RoverMesh();
        const float width = 11.65f,
            depth = 7.65f;
        f.Box(market, 0, 1.78f, -depth + .14f, width, 3.55f, .28f, GlazedTile);
        FrontBounds(f, 0, 1.78f, -depth + .14f, width, 3.55f, .28f);
        foreach (float side in new[] { -1f, 1f })
        {
            for (int j = 0; j < 3; j++)
            {
                float z = -j * depth * .48f;
                var p = f.At(side * width * .47f, .06f, z);
                market.Bar(p, p + U * 3.68f, .115f, PaintedIron, 10);
                market.Turned(
                    p,
                    new[]
                    {
                        new Vector2(.22f, 0),
                        new Vector2(.19f, .20f),
                        new Vector2(.13f, .49f),
                    },
                    10,
                    DarkCopper
                );
                FrontBounds(f, side * width * .47f, 1.85f, z, .26f, 3.7f, .26f);
            }
        }
        BarrelRoof(market, f, width, depth, 3.78f, 1.75f, Patina);
        Canopy(market, f, 0, 3.58f, .18f, width - .55f, 1.41f, RustCanvas);
        PortSign(market, f, 0, 4.16f, .44f, 5.24f, 1.01f, 2);
        for (int j = 0; j < 4; j++)
        {
            float x = -4.28f + j * 2.89f;
            f.Box(market, x, .46f, -5.1f, 2.48f, .85f, 1.04f, GlazedTile);
            f.Box(market, x, .93f, -5.1f, 2.62f, .14f, 1.15f, OldLime);
            for (int k = 0; k < 4; k++)
            {
                var fish = f.At(x - .74f + k * .49f, 1.06f, -5.02f + .10f * Mathf.Sin(k));
                market.Oval(fish, V(.19f, .14f, .53f), k % 2 == 0 ? HarborGlass : Chrome);
                market.Face(
                    fish - Z * .20f,
                    fish - X * .11f - Z * .37f,
                    fish + X * .09f - Z * .37f,
                    fish + X * .045f - Z * .21f,
                    U,
                    PaintedIron
                );
            }
            FrontBounds(f, x, .52f, -5.1f, 2.6f, 1.04f, 1.17f);
            if (j % 2 == 0)
                Crate(market, f, x - .21f, -6.22f, 0, .84f);
        }
        Render(
            market,
            Root,
            "North Pier / fish exchange, landings tables and cast-iron canopy",
            tradeMaterial
        );
    }
}
