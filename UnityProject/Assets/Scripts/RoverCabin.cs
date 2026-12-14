using UnityEngine;
using F = RoverMesh.Finish;
using M = MotorPanels;

internal sealed partial class RoverVehicleArt
{
    static void MeridianInterior(RoverMesh b)
    {
        b.Box(P(0, .322f, -.09f), P(2.37f, .071f, 3.1f), M.Carbon);
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 p(float x, float y, float z) => P(x * s, y, z);
            // Insulated bolsters and a stitched shoulder cushion on each crew couch.
            foreach (float z in new[] { .57f, -.82f })
            {
                var at = p(.53f, .48f, z);
                b.Box(at, P(.544f, .169f, .53f), seat);
                var spine = at + P(0, .302f, -.33f);
                var lean = Quaternion.Euler(-11, 0, 0);
                b.Box(spine, P(.551f, .64f, .151f), M.Carbon, lean);
                for (int i = 0; i < 6; i++)
                    b.Box(
                        spine + lean * P(0, -.208f + i * .084f, .069f),
                        P(.391f, .077f, .079f),
                        seat,
                        lean
                    );
                foreach (float x in new[] { -.244f, .244f })
                {
                    var pin = spine + lean * P(x, .01f, .144f);
                    b.Bar(pin - lean * Y * .271f, pin + lean * Y * .26f, .058f, M.Tub, 10);
                    b.Bar(pin + lean * Y * .03f, pin + lean * Y * .083f, .061f, M.Ember, 10);
                }
                b.Box(spine + lean * Y * .411f, P(.339f, .227f, .148f), M.Tub, lean);
            }
            for (int k = 0; k < 6; k++)
            {
                var a = SidePoint(s, k, .073f) - s * X * .039f;
                var c = SidePoint(s, k + 1, .073f) - s * X * .039f;
                b.Face(a, c, c - Y * .68f, a - Y * .68f, -X * s, M.Carbon);
                b.Bar(a, c, .041f, M.Tub, 7);
                b.Bar(
                    a - X * s * .017f - Y * .049f,
                    c - X * s * .017f - Y * .049f,
                    .0042f,
                    blue,
                    5
                );
            }
            var rail = p(1.126f, .797f, .859f);
            CastRail(
                b,
                new[]
                {
                    rail,
                    rail - X * s * .082f - Z * .061f,
                    rail - X * s * .082f - Z * .454f,
                    rail - Z * .5f,
                },
                .028f,
                M.Satin
            );
        }
        b.Box(P(0, .498f, -.118f), P(.384f, .347f, 2.641f), M.Tub);
        Pressing(
            b,
            0,
            new[]
            {
                S(.97f, .732f, 1.014f, 1.022f),
                S(1.196f, .686f, 1.107f, 1.167f),
                S(1.21f, .562f, 1.083f, 1.44f),
                S(1.079f, .571f, .912f, 1.672f),
            },
            M.Carbon,
            .371f,
            20
        );
        // Floating instrument rail tilted toward the crew.
        var q = Quaternion.Euler(15, 0, 0);
        Vector3 position = P(-.124f, 1.201f, 1.239f);
        Vector3 point(float x, float y, float front) => position + q * P(x, y, -front);
        void part(float x, float y, float front, float w, float h, float depth, F f) =>
            b.Box(point(x, y, front), P(w, h, depth), f, q);
        part(0, -.028f, 0, 1.774f, .282f, .128f, M.Carbon);
        part(0, -.015f, .064f, 1.768f, .241f, .015f, M.Tub);
        part(0, .116f, .071f, 1.791f, .037f, .123f, M.Carbon);
        part(0, .091f, .078f, 1.714f, .009f, .012f, blue);
        part(0, -.146f, .075f, 1.722f, .016f, .024f, M.Satin);
        part(0, -.011f, .081f, 1.7f, .196f, .021f, M.Seam);
        void screen(float x, float w, int index)
        {
            b.Mark(
                point(x, -.014f, .095f),
                -(q * X) * w,
                q * Y * .089f,
                index % 4,
                index / 4,
                M.Print
            );
        }
        screen(-.683f, .145f, 4);
        screen(.058f, .209f, 6);
        screen(.516f, .275f, 5);
        for (int j = 0; j < 28; j++)
        {
            // The shader illuminates segments through the current signed wheel speed.
            float a = Mathf.Lerp(-2.28f, 2.28f, j / 27f);
            var dir = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0);
            var glow = new F(
                new Color32(102, 230, 222, 255),
                .05f,
                .59f,
                1.19f,
                -8 - (j + 1) * .01f
            );
            var start = point(-.398f, -.019f, .1f);
            b.Bar(
                start + q * dir * .064f,
                start + q * dir * (j % 3 == 0 ? .095f : .085f),
                .0044f,
                glow,
                5
            );
        }
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * .862f;
            b.Bar(point(x, -.032f, .065f), point(x, -.032f, .124f), .063f, M.Satin, 18);
            b.Lens(point(x, -.032f, .126f), q * (-Z), .048f, M.Seam, 16);
            b.Lens(point(x, -.032f, .128f), q * (-Z), .021f, side < 0 ? M.Ember : blue, 12);
        }
        for (int i = 0; i < 7; i++)
        {
            var x = -.14f + i * .069f;
            part(x, -.181f, .069f, .057f, .044f, .051f, i == 0 ? M.Ember : M.Tub);
            part(x, -.178f, .098f, .027f, .005f, .011f, i == 0 ? M.Signal : blue);
        }
        b.Bar(P(-.53f, .951f, 1.16f), P(-.53f, 1.049f, .99f), .056f, M.Tub, 12);
        b.Face(
            P(-1.186f, .895f, -1.706f),
            P(1.186f, .895f, -1.706f),
            P(1.18f, .32f, -1.706f),
            P(-1.18f, .32f, -1.706f),
            Z,
            M.Carbon
        );
    }

    static void MeridianYoke(RoverMesh b)
    {
        // Flattened lower rim, paired paddles and lit steering index.
        Vector3 sample(float a) =>
            P(.232f * Mathf.Cos(a), Mathf.Clamp(.175f * Mathf.Sin(a), -.127f, .149f), 0);
        for (int j = 0; j < 44; j++)
        {
            float a = j * Mathf.PI / 22f;
            var p = sample(a);
            var c = sample(a + Mathf.PI / 22f);
            b.Bar(
                p,
                c,
                Mathf.Abs(p.x) > .186f ? .024f : .017f,
                j == 10 || j == 11 ? M.Ember : M.Carbon,
                8
            );
        }
        for (int s = -1; s <= 1; s += 2)
        {
            b.Bar(P(s * .052f, -.028f, 0), P(s * .222f, .013f, 0), .028f, M.Satin, 9);
            b.Box(P(s * .143f, .005f, -.019f), P(.083f, .078f, .031f), M.Tub);
            for (int j = 0; j < 3; j++)
                b.Box(
                    P(s * .14f, .023f - j * .017f, -.036f),
                    P(.038f, .006f, .004f),
                    j == 1 ? blue : M.Satin
                );
            b.Bar(P(s * .06f, -.04f, 0), P(s * .039f, -.121f, 0), .015f, M.Carbon, 7);
        }
        b.Bar(Z * .061f, -Z * .046f, .088f, M.Carbon, 12);
        b.Lens(-Z * .047f, -Z, .085f, M.Tub, 14);
        b.Lens(-Z * .049f, -Z, .063f, M.Seam, 16);
        b.Mark(-Z * .05f, -X * .054f, Y * .026f, 1, 0, M.Stencil);
    }
}
