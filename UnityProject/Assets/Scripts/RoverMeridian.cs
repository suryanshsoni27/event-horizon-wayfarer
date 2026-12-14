using UnityEngine;
using F = RoverMesh.Finish;
using M = MotorPanels;
using Rail = MotorPanels.Section;

internal sealed partial class RoverVehicleArt
{
    // The three wheel wells are cut into a common bridge. The upper edge is
    // almost level while the darker return follows suspension travel underneath.
    static void Sponson(RoverMesh m, int s)
    {
        M.Wing(
            m,
            s,
            M.Ceramic,
            M.Tub,
            M.Carbon,
            new Rail(-2.53f, .97f, 1.59f, .14f, .59f),
            new Rail(-2.29f, 1.1f, 1.947f, .18f, .831f),
            new Rail(-2.03f, 1.12f, 2.089f, .28f, .937f),
            new Rail(-1.61f, 1.14f, 2.118f, .384f, .98f),
            new Rail(-1.17f, 1.12f, 2.116f, .39f, .951f),
            new Rail(-.75f, 1.1f, 2.09f, .36f, .829f),
            new Rail(.66f, 1.12f, 2.089f, .36f, .81f),
            new Rail(1.24f, 1.08f, 2.132f, .37f, .949f),
            new Rail(1.591f, 1.13f, 2.133f, .38f, .912f),
            new Rail(1.94f, 1.12f, 2.085f, .29f, .821f),
            new Rail(2.29f, 1.03f, 1.852f, .12f, .674f),
            new Rail(2.548f, .88f, 1.46f, .146f, .559f)
        );
        foreach (float z in new[] { -1.35f, 0, 1.35f })
        {
            float crown = Mathf.Abs(z) < .1f ? 2.103f : 2.147f;
            // Rolled black cavity with six replaceable skid lips and embossed fasteners.
            Vector3 rim(int i, float radius, float offset)
            {
                float a = (i - 6) * .225f;
                return P(
                    s * (crown + offset),
                    -.43f + radius * Mathf.Cos(a),
                    z + radius * Mathf.Sin(a)
                );
            }
            for (int i = 0; i < 12; i++)
            {
                var a = rim(i, .659f, 0);
                var b = rim(i + 1, .659f, 0);
                var c = rim(i + 1, .579f, -.038f);
                var d = rim(i, .579f, -.038f);
                m.Face(a, b, c, d, s * X, i == 0 || i == 11 ? M.Satin : M.Carbon);
                m.Face(
                    d,
                    c,
                    c - s * X * .69f,
                    d - s * X * .69f,
                    P(0, -.43f, z) - (c + d) * .5f,
                    M.Seam
                );
                var top = P(a.x - s * .074f, .46f, a.z);
                var e = P(b.x - s * .074f, .46f, b.z);
                m.Face(a, b, e, top, s * X, M.Carbon);
                if (i % 2 == 1)
                    m.Lens((a + b + c + d) * .25f + s * X * .01f, s * X, .019f, M.Satin, 6);
            }
        }
        // The steps recess into the gaps between tires. A brushed leading edge
        // and fixed wear skids pick up the low sun above each wheel opening.
        foreach (int end in new[] { -1, 1 })
        {
            Vector3 foot(float x, float y, float z) => P(x * s, y, end * z);
            var side = X * s;
            M.Panel(
                m,
                side,
                .128f,
                M.Tub,
                M.Carbon,
                foot(2.116f, .399f, .215f),
                foot(2.116f, .399f, 1.115f),
                foot(2.116f, .169f, .979f),
                foot(2.116f, -.177f, .741f),
                foot(2.116f, -.177f, .601f),
                foot(2.116f, .131f, .363f)
            );
            M.Panel(
                m,
                side,
                .034f,
                M.Seam,
                M.Satin,
                foot(2.131f, .262f, .452f),
                foot(2.131f, .262f, .888f),
                foot(2.131f, -.016f, .726f),
                foot(2.131f, -.016f, .613f)
            );
            for (int j = 0; j < 3; j++)
            {
                float y = .044f + j * .079f;
                m.Bar(
                    foot(2.143f, y, .598f - .043f * j),
                    foot(2.143f, y, .744f + .043f * j),
                    .015f,
                    M.Satin,
                    6
                );
            }
            m.Lens(foot(2.137f, .328f, .395f), side, .019f, M.Satin, 8);
            m.Lens(foot(2.137f, 0.328f, 0.986f), side, .019f, M.Satin, 8);
            m.Bar(foot(2.129f, .326f, .489f), foot(2.129f, .326f, .841f), .018f, M.Ember, 6);
            m.Bar(foot(2.115f, .32f, 1.154f), foot(2.111f, .316f, 1.668f), .021f, M.Satin, 6);
        }
        // Central pressure hatch, sill fasteners and two separate serial plates.
        Vector3 a0 = P(2.124f * s, .63f, -.08f);
        m.Box(a0, P(.046f, .353f, 1.60f), M.Carbon);
        m.Mark(a0 + X * s * .025f, -Z * s * .34f, Y * .144f, 0, 0, M.Stencil);
        for (int i = -1; i <= 1; i += 2)
        {
            var latch = a0 + Z * i * .653f;
            m.Box(latch + s * X * .032f, P(.042f, .154f, .135f), M.Satin);
            m.Box(latch + s * X * .057f, P(.019f, .047f, .154f), M.Ember);
            m.Lens(latch + s * X * .071f, s * X, .016f, M.Seam, 8);
        }
        for (int i = 0; i < 2; i++)
        {
            float k = i == 0 ? -1 : 1;
            Vector3 at(float y, float z) => P(s * 2.14f, y, k * z);
            M.Panel(
                m,
                s * X,
                .077f,
                M.Ember,
                M.Tub,
                at(.45f, .764f),
                at(.809f, 1.165f),
                at(.824f, 1.603f),
                at(.665f, 1.87f),
                at(.402f, 1.74f),
                at(.445f, 1.27f)
            );
            for (int j = 0; j < 4; j++)
            {
                var slot = at(.574f, 1.201f + j * .106f) + s * X * .007f;
                m.Box(slot, P(.032f, .159f, .058f), M.Carbon, Quaternion.Euler(k * 31, 0, 0));
            }
            var sideMarker = at(.531f, 1.872f) - s * X * .045f;
            m.Bar(
                sideMarker - Z * .048f,
                sideMarker + Z * .048f,
                .028f,
                i == 0 ? M.Run : M.Signal,
                7
            );
        }
        // External rub rail and a pair of legible handles just above the shoulder.
        m.Bar(P(2.122f * s, .811f, -.725f), P(2.124f * s, .793f, .684f), .025f, M.Satin, 7);
        m.Bar(P(1.42f * s, 1.041f, -.135f), P(1.42f * s, 1.029f, .188f), .037f, M.Seam, 7);
        m.Bar(P(1.44f * s, 1.049f, -.112f), P(1.44f * s, 1.041f, .147f), .014f, M.Satin, 7);
    }

    static void Ducts(RoverMesh b, int side)
    {
        foreach (int end in new[] { -1, 1 })
        {
            Vector3 at(float x, float y, float z) => P(side * x, y, end * z);
            M.Panel(
                b,
                Y,
                .064f,
                M.Carbon,
                M.Seam,
                at(1.488f, .976f, 1.16f),
                at(1.95f, .97f, 1.212f),
                at(2.011f, .967f, 1.53f),
                at(1.878f, .929f, 1.826f),
                at(1.55f, .927f, 1.867f)
            );
            for (int i = 0; i < 6; i++)
            {
                float z = 1.22f + i * .101f;
                var p = at(1.731f, 1.015f - i * .009f, z);
                b.Box(
                    p,
                    P(.33f, .043f, .071f),
                    i == 0 ? M.Ember : M.Tub,
                    Quaternion.Euler(end * 19, 0, 0)
                );
            }
        }
        var from = P(side * 1.683f, .865f, -.818f);
        var to = P(side * 1.683f, .851f, .713f);
        b.Bar(from, to, .036f, M.Satin, 8);
        foreach (var point in new[] { from, to })
            b.Bar(point - Y * .107f, point + Y * .03f, .054f, M.Carbon, 8);
    }

    static void FieldNose(RoverMesh b)
    {
        // Horseshoe lamp assembly above a deeply recessed cooling mouth.
        Pressing(
            b,
            0,
            new[]
            {
                S(.84f, .64f, .822f, 1.63f),
                S(.813f, .693f, .84f, 1.84f),
                S(.724f, .61f, .777f, 2.146f),
                S(.603f, .497f, .572f, 2.593f),
            },
            M.Tub,
            .388f,
            20
        );
        Vector3 deck = P(0, .758f, 2.219f);
        b.Mark(deck, X * .335f, P(0, .056f, -.181f), 1, 0, M.Stencil);
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 p(float x, float y, float z) => P(s * x, y, z);
            M.Wing(
                b,
                s,
                M.Ember,
                M.Carbon,
                M.Carbon,
                new Rail(1.752f, .935f, 1.333f, .729f, .861f),
                new Rail(2.058f, .769f, 1.332f, .697f, .809f),
                new Rail(2.551f, .652f, 1.192f, .464f, .631f)
            );
            M.Panel(
                b,
                Z,
                .144f,
                M.Seam,
                M.Tub,
                p(.027f, .463f, 2.72f),
                p(.718f, .523f, 2.696f),
                p(.917f, .401f, 2.647f),
                p(.777f, .061f, 2.658f),
                p(.024f, .018f, 2.783f)
            );
            for (int j = 0; j < 5; j++)
            {
                float t = j * .089f;
                b.Bar(
                    p(.012f, .06f + t, 2.785f - .16f * t),
                    p(.74f + .095f * Mathf.Sin(j * .71f), .082f + t, 2.682f),
                    .023f,
                    M.Tub,
                    6
                );
            }
            var line = new[]
            {
                p(.093f, .506f, 2.752f),
                p(.746f, .557f, 2.717f),
                p(1.256f, .581f, 2.636f),
                p(1.61f, .56f, 2.526f),
                p(1.928f, .536f, 2.235f),
            };
            CastRail(b, line, .081f, M.Carbon, 8);
            for (int i = 0; i < line.Length; i++)
                line[i] += p(.012f, .013f, .075f);
            CastRail(b, line, .026f, M.White, 8);
            var pod = p(1.214f, .297f, 2.633f);
            M.Panel(
                b,
                Z,
                .17f,
                M.Tub,
                M.Carbon,
                p(.891f, .409f, 2.67f),
                p(1.497f, .458f, 2.636f),
                p(1.628f, .262f, 2.581f),
                p(1.47f, .093f, 2.61f),
                p(1.018f, .115f, 2.68f)
            );
            for (int j = 0; j < 3; j++)
            {
                var a = pod + p(j * .154f - .107f, j * .014f, -j * .027f + .033f);
                b.Bar(a - Z * .092f, a + Z * .016f, .075f, M.Seam, 12);
                b.Lens(a + Z * .018f, Z, .062f, M.Satin, 12);
                b.Lens(a + Z * .021f, Z, .051f, j == 2 ? M.Signal : M.White, 12);
            }
            CastRail(
                b,
                new[] { p(1.563f, .12f, 2.61f), p(1.731f, .29f, 2.548f), p(1.69f, .505f, 2.527f) },
                .038f,
                M.White,
                7
            );
            // Multi-piece tow eye on a chamfered recovery shoe.
            Vector3 shoe = p(.881f, -.024f, 2.641f);
            b.Box(shoe, P(.25f, .145f, .224f), M.Carbon);
            CastRail(
                b,
                new[]
                {
                    shoe - X * .073f,
                    shoe - X * .073f + Z * .183f - Y * .075f,
                    shoe + X * .073f + Z * .183f - Y * .075f,
                    shoe + X * .073f,
                },
                .031f,
                M.Ember
            );
            b.Bar(p(1.634f, .082f, 2.439f), p(1.865f, .131f, 2.064f), .076f, M.Carbon, 10);
            for (int j = 0; j < 4; j++)
            {
                var at = p(.123f + j * .146f, -.061f, 2.708f);
                b.Bar(at, at + P(0, -.2f, -.395f), .04f, M.Satin, 6);
            }
        }
        b.Lens(P(0, .509f, 2.77f), Z, .076f, M.Satin, 12);
        b.Lens(P(0, .511f, 2.776f), Z, .058f, M.Seam, 12);
        b.Lens(P(0, .51f, 2.78f), Z, .021f, M.White, 6);
    }

    static void FieldRear(RoverMesh b)
    {
        // A removable cooling cassette under the window. Keep the vent cavity
        // behind the running lights visible at chase-camera distance.
        Pressing(
            b,
            0,
            new[]
            {
                S(1.331f, .241f, .837f, -2.644f),
                S(1.465f, .116f, .905f, -2.423f),
                S(1.37f, .4f, .943f, -2.205f),
                S(1.129f, .784f, .958f, -1.76f),
            },
            M.Tub,
            .35f,
            24
        );
        M.Panel(
            b,
            -Z,
            .083f,
            M.Seam,
            M.Carbon,
            P(-1.209f, .744f, -2.674f),
            P(1.209f, .744f, -2.674f),
            P(1.175f, .221f, -2.674f),
            P(-1.175f, .221f, -2.674f)
        );
        b.Mark(P(0, .463f, -2.701f), -X * .419f, Y * .166f, 0, 0, M.Stencil);
        for (int i = 0; i < 8; i++)
        {
            float z = -2.507f + i * .078f;
            b.Box(
                P(0, .947f + i * .003f, z),
                P(1.452f, .062f, .048f),
                i == 0 ? M.Satin : M.Carbon,
                Quaternion.Euler(18, 0, 0)
            );
        }
        CastRail(
            b,
            new[]
            {
                P(-1.31f, .749f, -2.702f),
                P(-.44f, .693f, -2.728f),
                P(.44f, .693f, -2.728f),
                P(1.31f, .749f, -2.702f),
            },
            .031f,
            M.Run
        );
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 p(float x, float y, float z) => P(s * x, y, -z);
            M.Wing(
                b,
                s,
                M.Ember,
                M.Tub,
                M.Seam,
                new Rail(-2.671f, .899f, 1.455f, .231f, .872f),
                new Rail(-2.306f, .959f, 1.686f, .21f, 1.004f),
                new Rail(-1.822f, .96f, 1.56f, .8f, .968f)
            );
            for (int j = 0; j < 6; j++)
            {
                var at = p(.539f + j * .13f, .414f, 2.702f);
                b.Bar(
                    at - Y * .136f - X * s * .037f,
                    at + Y * .156f + X * s * .037f,
                    .026f,
                    M.Tub,
                    5
                );
            }
            var lampPath = new[]
            {
                p(1.25f, .744f, 2.693f),
                p(1.485f, .747f, 2.638f),
                p(1.772f, .685f, 2.471f),
                p(2.017f, .62f, 2.158f),
            };
            CastRail(b, lampPath, .097f, M.Carbon);
            for (int i = 0; i < lampPath.Length; i++)
                lampPath[i] += p(.067f, .006f, .048f);
            CastRail(b, lampPath, .034f, M.Tail);
            CastRail(
                b,
                new[]
                {
                    p(1.52f, .694f, 2.674f),
                    p(1.438f, .41f, 2.714f),
                    p(1.301f, .317f, 2.724f),
                },
                .052f,
                M.Tail,
                8
            );
            b.Box(p(.79f, .244f, 2.694f), P(.386f, .054f, .053f), reverse);
            b.Box(p(1.12f, .956f, 2.148f), P(.321f, .174f, .639f), M.Carbon);
            for (int j = 0; j < 5; j++)
                b.Box(p(1.12f, 1.049f, 1.907f + j * .124f), P(.278f, .028f, .045f), M.Satin);
            b.Bar(p(.982f, .061f, 2.558f), p(.982f, -.141f, 2.637f), .081f, M.Tub);
            CastRail(
                b,
                new[]
                {
                    p(.868f, -.102f, 2.682f),
                    p(.907f, -.253f, 2.718f),
                    p(1.066f, -.253f, 2.718f),
                    p(1.102f, -.102f, 2.682f),
                },
                .032f,
                M.Ember
            );
            b.Bar(p(.121f, -.179f, 2.681f), p(1.584f, -.079f, 2.45f), .08f, M.Satin, 8);
            for (int i = 0; i < 3; i++)
                b.Box(
                    p(.12f + .202f * i, -.253f, 2.486f),
                    P(.046f, .32f, .57f),
                    M.Carbon,
                    Quaternion.Euler(-16, 0, 0)
                );
        }
    }

    static void FieldRoof(RoverMesh b)
    {
        Vector3 p = P(0, 1.99f, .022f);
        b.Box(p, P(.939f, .078f, 1.197f), M.Carbon);
        b.Mark(p + Y * .042f, -X * .412f, Z * .227f, 1, 0, M.Stencil);
        for (int s = -1; s <= 1; s += 2)
        {
            var from = P(s * .91f, 1.879f, -1.005f);
            var end = P(s * .938f, 1.901f, .761f);
            CastRail(
                b,
                new[]
                {
                    from - Y * .081f,
                    from + Y * .085f + Z * .099f,
                    end + Y * .069f - Z * .12f,
                    end - Y * .076f,
                },
                .032f,
                M.Tub,
                9
            );
            b.Bar(P(s * .931f, 1.851f, .047f), P(s * .926f, 1.98f, .047f), .039f, M.Satin, 7);
        }
        b.Bar(ScannerSocket - Y * .134f, ScannerSocket, .173f, M.Tub, 14);
        b.Bar(ScannerSocket - Y * .047f, ScannerSocket, .164f, M.Ember, 16);
        var visor = P(0, 1.891f, .965f);
        b.Box(visor, P(1.512f, .117f, .156f), M.Carbon, Quaternion.Euler(8, 0, 0));
        for (int j = -5; j <= 5; j++)
            b.Box(
                visor + P(j * .126f, .016f, .076f),
                P(.091f, .043f, .031f),
                Mathf.Abs(j) == 5 ? M.Signal : M.White
            );
        var aft = P(0, 1.853f, -1.224f);
        b.Box(aft, P(1.86f, .112f, .273f), M.Tub, Quaternion.Euler(-7, 0, 0));
        b.Box(aft - Z * .137f, P(.986f, .045f, .028f), M.Tail);
    }
}
