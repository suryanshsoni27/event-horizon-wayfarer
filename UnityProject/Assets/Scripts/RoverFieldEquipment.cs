using UnityEngine;
using F = RoverMesh.Finish;

internal sealed partial class RoverVehicleArt
{
    static void FieldFootwell(RoverMesh b)
    {
        // The four occupied seats drop into the pressed hull opening. The side liner closes
        // it against the outer shoulders, including under full chassis roll and dive.
        foreach (int s in new[] { -1, 1 })
        {
            var lo0 = P(s * .98f, .592f, -1.69f);
            var lo1 = P(s * .98f, .592f, 1.42f);
            var hi0 = P(s * 1.245f, .874f, -1.69f);
            var hi1 = P(s * 1.26f, .947f, 1.42f);
            b.Face(lo0, lo1, hi1, hi0, -s * X, basalt);
            for (int j = 0; j < 13; j++)
            {
                float z = -1.48f + j * .224f;
                b.Bar(P(s * .27f, .606f, z), P(s * .91f, .606f, z), .011f, grip, 5);
            }
            foreach (float z in new[] { -1.12f, .27f })
            {
                var p = P(s * .53f, 1.014f, z - .09f);
                CastRail(
                    b,
                    new[]
                    {
                        p + P(-.160f, -.17f, .01f),
                        p + P(-.19f, .068f, -.015f),
                        p + P(-.13f, .185f, -.025f),
                    },
                    .024f,
                    basalt
                );
                CastRail(
                    b,
                    new[]
                    {
                        p + P(.160f, -.17f, .01f),
                        p + P(.19f, .068f, -.015f),
                        p + P(.13f, .185f, -.025f),
                    },
                    .024f,
                    basalt
                );
            }
        }
        b.Face(
            P(-1.25f, .874f, -1.69f),
            P(1.25f, .874f, -1.69f),
            P(.98f, .592f, -1.69f),
            P(-.98f, .592f, -1.69f),
            Z,
            basalt
        );
        b.Face(
            P(-.98f, .592f, 1.42f),
            P(.98f, .592f, 1.42f),
            P(1.26f, .947f, 1.42f),
            P(-1.26f, .947f, 1.42f),
            -Z,
            basalt
        );
        Pressing(
            b,
            0,
            new[]
            {
                S(.13f, .59f, .65f, -1.47f),
                S(.17f, .58f, .73f, -1.13f),
                S(.17f, .58f, .75f, .30f),
                S(.14f, .59f, .91f, .98f),
            },
            basalt,
            .55f,
            12
        );
        b.Bar(P(0, .752f, -1.00f), P(0, .774f, .25f), .016f, alloy, 7);
    }

    static void FieldRoof(RoverMesh b)
    {
        // Flush removable hatch with a raised seal, large service number and parallel grab rails.
        Pressing(
            b,
            -.21f,
            new[]
            {
                S(.32f, 2.174f, 2.226f, -.76f),
                S(.49f, 2.18f, 2.260f, -.56f),
                S(.50f, 2.186f, 2.286f, .245f),
                S(.34f, 2.17f, 2.245f, .39f),
            },
            basalt,
            .52f,
            16
        );
        b.Mark(P(-.20f, 2.275f, -.16f), -X * .413f, P(0, .012f, .260f), 0, 2, decals);
        foreach (int s in new[] { -1, 1 })
        {
            CastRail(
                b,
                new[]
                {
                    P(s * .82f, 2.112f, -1.025f),
                    P(s * .885f, 2.219f, -.775f),
                    P(s * .91f, 2.25f, .22f),
                    P(s * .86f, 2.18f, .486f),
                },
                .037f,
                basalt,
                10
            );
            b.Bar(P(s * .91f, 2.22f, -.28f), P(s * .92f, 2.13f, -.28f), .038f, alloy, 8);
        }
        b.Bar(ScannerSocket - Y * .118f, ScannerSocket - Y * .035f, .193f, basalt, 16);
        b.Bar(ScannerSocket - Y * .035f, ScannerSocket + Y * .010f, .148f, ochre, 14);
        b.Bar(P(-.73f, 2.10f, -.87f), P(-.73f, 2.24f, -.87f), .064f, basalt, 8);
        CastRail(
            b,
            new[] { P(-.73f, 2.20f, -.87f), P(-.75f, 2.52f, -1.04f), P(-.78f, 2.79f, -1.19f) },
            .012f,
            alloy,
            6
        );
        // Fair the forward work lamps into the brow and leave both the cabin and bonnet views clear.
        b.Bar(P(-.57f, 2.085f, .878f), P(.57f, 2.085f, .878f), .077f, basalt, 10);
        for (int j = -3; j <= 3; j++)
        {
            Vector3 p = P(j * .153f, 2.077f, .951f);
            b.Lens(p, Z, .038f, light, 12);
        }
    }

    static void FieldRear(RoverMesh b)
    {
        // An inclined ceramic service hatch joins the rear glass to a loaded, lower crash beam.
        Pressing(
            b,
            0,
            new[]
            {
                S(.67f, .12f, .65f, -2.516f),
                S(.82f, .13f, .72f, -2.41f),
                S(.81f, .27f, .79f, -2.13f),
                S(.62f, .53f, .84f, -1.79f),
            },
            reed,
            .45f
        );
        var a = P(-.60f, .20f, -2.526f);
        var c = P(.60f, .20f, -2.526f);
        EdgePlate(
            b,
            new[]
            {
                a + Y * .07f,
                a + P(.085f, .33f, 0),
                c + P(-.084f, .33f, 0),
                c + Y * .07f,
                c - P(.08f, 0, 0),
                a + X * .08f,
            },
            -Z,
            .055f,
            basalt,
            alloy
        );
        b.Mark(P(0, .378f, -2.530f), -X * .456f, Y * .138f, 0, 1, decals);
        b.Bar(P(-.52f, .585f, -2.525f), P(.52f, .585f, -2.525f), .025f, marker, 8);
        CastRail(
            b,
            new[]
            {
                P(-1.16f, .025f, -2.23f),
                P(-.92f, -.013f, -2.49f),
                P(-.72f, -.038f, -2.56f),
                P(.72f, -.038f, -2.56f),
                P(.92f, -.013f, -2.49f),
                P(1.16f, .025f, -2.23f),
            },
            .084f,
            basalt,
            10
        );
        b.Bar(P(-.70f, -.106f, -2.55f), P(.70f, -.106f, -2.55f), .038f, alloy, 10);
        foreach (int s in new[] { -1, 1 })
        {
            // The hot-side heat exchangers taper in plan above each trailing suspension station.
            float x = s * 1.02f;
            Pressing(
                b,
                x,
                new[]
                {
                    S(.21f, .25f, .61f, -2.39f),
                    S(.30f, .31f, .83f, -2.26f),
                    S(.25f, .45f, .94f, -1.93f),
                    S(.15f, .62f, .90f, -1.68f),
                },
                mineral,
                .58f,
                20
            );
            Vector3 Fin(float offset, float t) =>
                P(x + offset, .836f + t * .103f, Mathf.Lerp(-2.248f, -1.95f, t));
            var surfaceNormal = P(0, 1, -.346f).normalized;
            EdgePlate(
                b,
                new[] { Fin(-.159f, .04f), Fin(-.128f, .95f), Fin(.116f, .98f), Fin(.166f, .06f) },
                surfaceNormal,
                .010f,
                vent,
                basalt
            );
            for (int k = 0; k < 5; k++)
            {
                float t = .14f + k * .164f;
                var l = Fin(-.132f, t);
                var h = Fin(.134f, t + .065f);
                b.Face(l, h, h + P(0, .018f, .018f), l + P(0, .018f, .018f), surfaceNormal, basalt);
                b.Bar(l + P(0, .019f, .016f), h + P(0, .019f, .016f), .0055f, alloy, 5);
            }
            Vector3 p = P(x, .49f, -2.402f);
            EdgePlate(
                b,
                new[]
                {
                    p + P(-.214f, -.10f, 0),
                    p + P(-.24f, .065f, 0),
                    p + P(-.178f, .151f, 0),
                    p + P(.17f, .151f, 0),
                    p + P(.245f, .066f, 0),
                    p + P(.211f, -.10f, 0),
                },
                -Z,
                .058f,
                vent,
                basalt
            );
            for (int j = 0; j < 4; j++)
                b.Bar(
                    p + P(-.153f, -.075f + j * .053f, -.016f),
                    p + P(.145f, -.075f + j * .053f, -.016f),
                    .011f,
                    alloy,
                    6
                );
            var lamps = new[]
            {
                p + P(-s * .216f, .134f, -.026f),
                p + P(s * .146f, .138f, -.038f),
                p + P(s * .224f, .048f, -.034f),
                p + P(s * .216f, -.096f, -.020f),
            };
            CastRail(b, lamps, .042f, stop, 10);
            b.Bar(
                p + P(-s * .14f, -.125f, -.02f),
                p + P(s * .035f, -.125f, -.02f),
                .021f,
                reverse,
                8
            );
            var clevis = P(s * .65f, -.13f, -2.566f);
            CastRail(
                b,
                new[]
                {
                    clevis - X * .086f,
                    clevis + P(-.072f, -.117f, -.03f),
                    clevis + P(.072f, -.117f, -.03f),
                    clevis + X * .086f,
                },
                .028f,
                mineral,
                8
            );
            b.Bar(clevis - X * .099f, clevis + X * .099f, .031f, alloy, 8);
        }
        Vector3 Rack(float x, float t) => P(x, .750f + t * .074f, Mathf.Lerp(-2.32f, -1.98f, t));
        EdgePlate(
            b,
            new[]
            {
                Rack(-.378f, 0),
                Rack(-.42f, .17f),
                Rack(-.36f, 1),
                Rack(.36f, 1),
                Rack(.42f, .17f),
                Rack(.378f, 0),
            },
            Y,
            .018f,
            basalt,
            alloy
        );
        for (int i = 0; i < 6; i++)
        {
            float t = .12f + i * .15f;
            var l = Rack(-.32f, t);
            var h = Rack(.32f, t);
            b.Face(l, h, h + P(0, .015f, .022f), l + P(0, .015f, .022f), Y, alloy);
        }
        // A pair of real strapped pressure bottles on the rear deck lie below the observation glass.
        foreach (int s in new[] { -1, 1 })
        {
            float x = s * .60f;
            Vector3 low = P(x, .77f, -2.18f),
                high = P(x, .925f, -1.86f);
            b.Bar(low, high, .120f, s < 0 ? ochre : alloy, 14);
            b.Oval(low, P(.23f, .20f, .19f), s < 0 ? ochre : alloy);
            b.Oval(high, P(.21f, .19f, .21f), s < 0 ? ochre : alloy);
            foreach (float t in new[] { .19f, .73f })
                b.Bar(
                    Vector3.Lerp(low, high, t),
                    Vector3.Lerp(low, high, t + .10f),
                    .129f,
                    basalt,
                    14
                );
        }
    }

    static void FieldNose(RoverMesh b)
    {
        // Recessed projector lamps and the skid shoe occupy separate depths from the hood.
        foreach (int s in new[] { -1, 1 })
        {
            var inner = P(s * .545f, .57f, 2.461f);
            var outer = P(s * 1.08f, .546f, 2.249f);
            Vector3 towards = (Z + s * X * .31f + Y * .15f).normalized;
            EdgePlate(
                b,
                new[]
                {
                    inner + Y * .018f,
                    outer + Y * .071f,
                    outer - Y * .074f,
                    Vector3.Lerp(outer, inner, .30f) - Y * .135f,
                    inner - Y * .115f,
                },
                towards,
                .08f,
                vent,
                mineral
            );
            var path = new[]
            {
                inner + Y * .026f,
                Vector3.Lerp(inner, outer, .76f) + Y * .066f,
                outer + Y * .065f,
                outer - Y * .030f,
            };
            CastRail(b, path, .026f, light, 8);
            for (int j = 0; j < 3; j++)
            {
                var p = Vector3.Lerp(inner, outer, .18f + .25f * j) - Y * .045f + towards * .015f;
                b.Bar(p - towards * .025f, p, .046f, alloy, 10);
                b.Lens(p + towards * .003f, towards, .035f, light, 14);
            }
            CastRail(
                b,
                new[]
                {
                    P(s * .39f, -.03f, 2.59f),
                    P(s * .83f, -.035f, 2.52f),
                    P(s * 1.11f, .04f, 2.33f),
                    P(s * 1.17f, .15f, 2.17f),
                },
                .061f,
                basalt,
                9
            );
            CastRail(
                b,
                new[]
                {
                    P(s * .61f, .77f, 1.54f),
                    P(s * .61f, .78f, 1.77f),
                    P(s * .51f, .647f, 2.12f),
                },
                .018f,
                basalt
            );
        }
        b.Face(
            P(-.72f, -.15f, 2.40f),
            P(.72f, -.15f, 2.40f),
            P(.91f, .10f, 2.54f),
            P(-.91f, .10f, 2.54f),
            Z,
            alloy
        );
        b.Box(P(0, .286f, 2.551f), P(.83f, .22f, .058f), vent);
        for (int j = 0; j < 3; j++)
            b.Bar(
                P(-.38f, .215f + j * .059f, 2.585f),
                P(.38f, .215f + j * .059f, 2.585f),
                .013f,
                alloy,
                7
            );
    }

    public Mesh Scanner()
    {
        if (scanner != null)
            return scanner;
        var b = new RoverMesh();
        b.Turned(
            Vector3.zero,
            new[]
            {
                new Vector2(.123f, 0),
                new Vector2(.155f, .03f),
                new Vector2(.156f, .13f),
                new Vector2(.127f, .165f),
            },
            20,
            basalt
        );
        b.Bar(P(-.182f, .139f, 0), P(.184f, .139f, 0), .075f, alloy, 10);
        Pressing(
            b,
            0,
            new[]
            {
                S(.137f, .10f, .228f, -.147f),
                S(.20f, .095f, .245f, -.083f),
                S(.185f, .098f, .242f, .10f),
                S(.162f, .12f, .224f, .154f),
            },
            chalk,
            .63f,
            16
        );
        b.Bar(P(.045f, .168f, .131f), P(.045f, .168f, .203f), .056f, basalt, 16);
        b.Lens(P(.045f, .168f, .206f), Z, .043f, blue, 16);
        b.Lens(P(-.090f, .17f, .157f), Z, .024f, amber, 12);
        b.Lens(P(0, .161f, -.151f), -Z, .040f, blue, 12);
        return scanner = Save(b, "Survey 06 / articulated dual-band survey head");
    }

    public Mesh Wiper()
    {
        if (wiper != null)
            return wiper;
        var b = new RoverMesh();
        b.Bar(-Z * .012f, Z * .014f, .049f, basalt, 14);
        b.Bar(P(.011f, .0f, .01f), P(.062f, .53f, .010f), .014f, alloy);
        b.Bar(P(-.020f, .0f, .015f), P(.032f, .53f, .016f), .011f, basalt);
        b.Bar(P(.042f, .49f, .012f), P(.06f, .85f, .017f), .019f, grip);
        b.Bar(P(.012f, .32f, .021f), P(.082f, 1.07f, .018f), .018f, grip);
        return wiper = Save(b, "Survey 06 / wet-weather pantograph and rubber blade");
    }
}
