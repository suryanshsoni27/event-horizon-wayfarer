using UnityEngine;
using F = RoverMesh.Finish;

public sealed partial class FirstLightQuay
{
    static readonly F BayLeather = Coat(99, 49, 31, .03f, .4f, 3),
        Peacock = Coat(28, 90, 97, .30f, .45f, 6),
        Marigold = Coat(241, 149, 38, .33f, .54f, 6);

    void LineCoach(RoverMesh m)
    {
        var panes = new RoverMesh();
        Cushion(m, U * .31f, V(6.09f, .23f, 1.87f), .25f, Ink);
        Cushion(m, U * .43f, V(5.94f, .06f, 1.87f), .23f, Oak);
        m.Box(U * .16f, V(4.93f, .18f, 1.05f), PaintedIron);
        for (int i = -6; i <= 6; i++)
            m.Box(V(0, .462f, i * .127f), V(5.82f, .005f, .009f), DarkCopper);
        for (int s = -1; s <= 1; s += 2)
        {
            var side = new Front(Z * (s * .926f), Z * s);
            var interior = new Front(Z * (s * .862f), -Z * s);
            // Enamel side panels taper back towards the suspension below the rubbing rail.
            for (int j = -1; j <= 1; j++)
            {
                if (s == -1 && j == 0)
                    continue;
                float c = j * 1.79f,
                    w = j == 0 ? 1.41f : 2.153f;
                m.Surface(
                    3,
                    5,
                    (u, v) =>
                        V(
                            c + (u - .5f) * w,
                            .34f + v * .63f,
                            s * (.967f - .165f * (1 - v) * (1 - v))
                        ),
                    Peacock,
                    flip: s < 0
                );
                side.Box(m, c, .858f, .047f, w, .106f, .035f, Marigold);
                side.Box(m, c, .955f, .042f, w, .046f, .039f, Chrome);
                side.Box(m, c, .61f, -.046f, w, .724f, .09f, Peacock);
                interior.Box(m, c, .72f, .053f, w, .52f, .068f, OldLime);
                interior.Box(m, c, .52f, .11f, w, .114f, .07f, Iron);
                interior.Box(m, c, .99f, .015f, w, .067f, .135f, Walnut);
                interior.Box(m, c, 1.004f, .086f, w, .036f, .026f, Brass);
                float x0 = c - w * .5f,
                    x1 = c + w * .5f;
                panes.Face(
                    side.At(x0, .992f, 0),
                    side.At(x1, .992f, 0),
                    side.At(x1, 2.60f, 0),
                    side.At(x0, 2.60f, 0),
                    side.face,
                    HarborGlass
                );
                side.Box(m, c, 2.29f, 0, w, .048f, .086f, PaintedIron);
            }
            foreach (float x in new[] { -2.85f, -1.82f, -.712f, .712f, 1.82f, 2.85f })
            {
                side.Box(m, x, 1.78f, 0, .078f, 1.68f, .096f, PaintedIron);
                side.Box(m, x, 1.78f, -.053f, .056f, 1.68f, .019f, DistressedBrass);
            }
            side.Box(m, 0, 2.61f, .022f, 5.81f, .223f, .10f, GoldenTile);
            side.Box(m, 0, 2.71f, .062f, 5.78f, .039f, .06f, Cobalt);
            interior.Box(m, 0, 2.578f, .082f, 5.76f, .241f, .13f, Enamel);
            interior.Box(m, 0, 2.517f, .16f, 5.24f, .054f, .037f, HoneyLight);
            interior.Box(m, 0, 2.568f, .16f, 5.78f, .045f, .057f, Iron);
            m.Bar(V(-2.5f, 2.45f, s * .495f), V(2.5f, 2.45f, s * .495f), .023f, Brass, 10);
            for (int i = 0; i < 7; i++)
            {
                var hook = V(-2.31f + i * .77f, 2.45f, .495f * s);
                m.Bar(hook, hook + U * .245f, .022f, DarkCopper, 7);
                if (i == 3)
                    continue;
                m.Bar(hook, hook - U * .125f, .016f, BayLeather);
                var a = hook + V(-.072f, -.235f, 0);
                var b = hook + V(.072f, -.235f, 0);
                m.Bar(hook - U * .125f, a, .014f, GoldenTile);
                m.Bar(hook - U * .125f, b, .014f, GoldenTile);
                m.Bar(a, b, .016f, Walnut, 8);
            }
            for (int k = -1; k <= 1; k += 2)
            {
                var hub = V(k * 1.96f, .19f, s * .61f);
                m.Bar(hub - Z * .16f, hub + Z * .16f, .19f, Ink, 12);
                m.Bar(hub - Z * .169f, hub + Z * .169f, .105f, Brass, 12);
                m.Box(hub + Z * (.15f * s), V(.87f, .065f, .085f), DarkCopper);
                var p = V(k * 2.27f, .46f, s * .523f);
                Cushion(m, p + U * .33f, V(1.02f, .22f, .512f), .083f, Peacock);
                Cushion(m, p + U * .43f, V(1.04f, .107f, .509f), .085f, BayLeather);
                Cushion(m, p + V(0, .683f, .21f * s), V(1.04f, .493f, .104f), .048f, BayLeather);
                m.Box(p + V(0, .735f, .148f * s), V(.98f, .036f, .014f), GoldenTile);
                for (int j = 0; j < 6; j++)
                    m.Box(
                        p + V(-.4f + .16f * j, .68f, .149f * s),
                        V(.009f, .416f, .016f),
                        DarkCopper
                    );
                var pole = V(k * 1.68f, .46f, .521f * s);
                m.Bar(pole, pole + U * 2.02f, .023f, Chrome, 10);
                m.Bar(pole + U * .58f, pole + U * 1.2f, .031f, GoldenTile, 10);
            }
            var end = new Front(X * (s * 2.84f), X * s);
            Cushion(m, X * (s * 2.81f) + U * .72f, V(.588f, .62f, 1.79f), .19f, Peacock);
            end.Box(m, 0, .88f, .293f, 1.53f, .097f, .044f, HoneyLight);
            end.Box(m, 0, .52f, .277f, 1.38f, .091f, .041f, Marigold);
            end.Box(m, 0, 1.01f, .08f, 1.81f, .112f, .38f, Iron);
            end.Box(m, 0, 1.81f, .104f, .036f, 1.55f, .060f, DarkCopper);
            end.Box(m, 0, 2.634f, .02f, 1.86f, .20f, .147f, Peacock);
            panes.Face(
                end.At(-.89f, 1.02f, .17f),
                end.At(.89f, 1.02f, .17f),
                end.At(.89f, 2.63f, .023f),
                end.At(-.89f, 2.63f, .023f),
                end.face,
                HarborGlass
            );
            for (int j = -1; j <= 1; j += 2)
                m.Bar(
                    end.At(j * .868f, 1, .178f),
                    end.At(j * .868f, 2.64f, .035f),
                    .052f,
                    Peacock,
                    8
                );
            var bulkhead = new Front(X * (2.71f * s), -X * s);
            LanternSign(m, bulkhead, 0, 2.389f, .03f, 1.15f, .386f, 12);
            LanternSign(m, bulkhead, 0, .733f, .251f, .69f, .307f, s == 1 ? 13 : 0);
        }
        // Shallow curved insulated shell above the vaulted ceiling.
        m.Surface(
            2,
            14,
            (x, z) =>
                V((x - .5f) * 5.87f, 2.707f + .119f * Mathf.Sin(z * Mathf.PI), (z - .5f) * 1.87f),
            Patina,
            flip: true
        );
        m.Surface(
            2,
            14,
            (x, z) =>
                V((x - .5f) * 5.78f, 2.629f + .103f * Mathf.Sin(z * Mathf.PI), (z - .5f) * 1.78f),
            OldLime
        );
        for (int i = 0; i < 14; i++)
            m.Box(V(-2.6f + .4f * i, 2.684f, 0), V(.039f, .046f, 1.39f), DarkCopper);
        Cushion(m, U * 2.81f, V(3.08f, .146f, 1.34f), .17f, Iron);
        for (int i = 0; i < 12; i++)
            m.Box(V(-1.2f + i * .216f, 2.88f, 0), V(.091f, .071f, 1.13f), Chrome);
        westCar = Render(m, Root, "Line 03 / carriage 19, Daybreak Glass", worksMaterial);
        Render(panes, westCar, "Line 03 / raked panoramic windows", glazing);
        for (int i = 0; i < 2; i++)
        {
            var door = new RoverMesh();
            var d = new Front(-Z * .972f, -Z);
            d.Box(door, 0, .698f, 0, .70f, .51f, .086f, Peacock);
            d.Box(door, 0, .865f, 0, .68f, .075f, .098f, GoldenTile);
            d.Box(door, 0, 2.42f, 0, .702f, .134f, .084f, Peacock);
            d.Box(door, 0, 1.01f, 0, .702f, .13f, .082f, Peacock);
            for (int s = -1; s <= 1; s += 2)
                d.Box(door, s * .331f, 1.71f, 0, .051f, 1.65f, .082f, PaintedIron);
            var glass = new RoverMesh();
            glass.Face(
                d.At(-.31f, 1, 0),
                d.At(.31f, 1, 0),
                d.At(.31f, 2.44f, 0),
                d.At(-.31f, 2.44f, 0),
                d.face,
                HarborGlass
            );
            lineDoors[i] = Render(door, westCar, "Platform sliding leaf", worksMaterial);
            Render(glass, lineDoors[i], "Line 03 / door glazing", glazing);
        }
        var lit = Node(westCar, "Carriage indirect strip", U * 2.44f - Z * .38f)
            .gameObject.AddComponent<Light>();
        lit.type = LightType.Point;
        lit.shadows = LightShadows.None;
        lit.range = 3.87f;
        lit.color = new Color(1, .765f, .56f);
        lit.intensity = 1.82f;
        lamps.Add(lit);
    }
}
