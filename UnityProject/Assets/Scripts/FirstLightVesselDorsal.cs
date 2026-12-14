using UnityEngine;

// Share the hull draw and existing material. Keep equipment off the hatch and bridge sightlines.
internal static partial class FirstLightVesselGeometry
{
    static void UpperDeck(RoverMesh m)
    {
        Vector3 centre = P(0, 3.018f, -.92f);
        // Forward rendezvous target and segmented seal.
        Vector3 hatch = centre + Z * 3.79f;
        m.Turned(
            hatch,
            new[]
            {
                R(1.026f, -.044f),
                R(1.014f, .056f),
                R(.931f, .12f),
                R(.873f, .13f),
                R(.858f, .051f),
                R(.001f, .051f),
            },
            48,
            dark
        );
        m.Turned(
            hatch,
            new[]
            {
                R(.814f, .055f),
                R(.767f, .129f),
                R(.686f, .143f),
                R(.648f, .114f),
                R(.001f, .114f),
            },
            48,
            steel
        );
        m.Lens(hatch + Y * .115f, Y, .598f, ivory, 40);
        for (int i = 0; i < 24; i++)
        {
            var q = Quaternion.Euler(0, 15f * i, 0);
            var clamp = hatch + q * Z * .917f + Y * .134f;
            m.Box(clamp, P(.211f, .045f, .128f), i % 3 == 0 ? rust : steel, q);
            m.Bar(clamp + Y * .022f, clamp + Y * .044f, .025f, rubber, 6);
            if (i % 6 == 0)
            {
                var latch = hatch + q * Z * .58f + Y * .153f;
                m.Box(latch, P(.255f, .055f, .21f), dark, q);
                m.Box(latch + Y * .031f, P(.125f, .012f, .051f), gold, q);
            }
        }
        m.Bar(hatch + Y * .131f - X * .38f, hatch + Y * .131f + X * .38f, .022f, teal, 8);
        m.Bar(hatch + Y * .131f - Z * .38f, hatch + Y * .131f + Z * .38f, .022f, teal, 8);
        m.Lens(hatch + Y * .156f, Y, .092f, blue, 12);
        // Replaceable ribbed radiator packs and copper coolant runs.
        m.Box(centre, P(1.07f, .092f, 5.29f), dark);
        for (int i = -2; i <= 2; i++)
        {
            var plate = centre + Z * i * 1.03f;
            m.Box(plate + Y * .064f, P(.94f, .06f, .982f), i == -2 ? teal : rib);
            for (int j = -2; j <= 2; j++)
                Girder(
                    m,
                    plate + P(-.407f, .102f, j * .174f),
                    plate + P(.407f, .102f, j * .174f),
                    .045f,
                    .084f,
                    steel
                );
        }
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 side = X * s;
            for (int i = 0; i <= 4; i++)
            {
                Vector3 p = P(s * 1.42f, 3.022f, -4.76f + i * 1.466f);
                m.Box(p, P(1.15f, .112f, 1.38f), dark);
                m.Box(p + Y * .071f, P(1.08f, .053f, 1.314f), i == 3 ? teal : rib);
                for (int j = 0; j < 9; j++)
                {
                    Vector3 vane = p + P(.033f * s, .125f, j * .141f - .544f);
                    m.Box(
                        vane,
                        P(.84f, .050f, .096f),
                        i % 2 == 0 ? steel : dark,
                        Quaternion.Euler(23, 0, 0)
                    );
                }
                m.Box(p - side * .476f + Y * .122f, P(.071f, .04f, 1.273f), i == 0 ? rust : ivory);
            }
            for (int i = 0; i < 3; i++)
            {
                var start = P(s * (.59f + .082f * i), 3.103f, -5.16f);
                m.Bar(start, start + Z * 6.872f, .035f, i == 1 ? gold : copper, 10);
                m.Bar(start, start + P(0, -.115f, -.21f), .036f, steel, 9);
                m.Bar(start + Z * 6.872f, start + Z * 7.02f - Y * .117f, .033f, steel, 9);
            }
            for (int i = 0; i < 8; i++)
                m.Box(P(.683f * s, 3.118f, -5.02f + i * .927f), P(.347f, .102f, .079f), rubber);
            var rail = P(s * 2.205f, 3.141f, -5.48f);
            m.Bar(rail, rail + Z * 9.93f, .067f, steel, 10);
            for (int i = 0; i < 11; i++)
            {
                var attach = rail + Z * (.986f * i);
                m.Bar(attach - Y * .169f, attach + Y * .063f, .091f, dark, 7);
                if (i % 5 == 0)
                    m.Lens(attach + Y * .065f, Y, .065f, s == 1 ? star : port, 8);
            }
            var pod = P(1.19f * s, 3.066f, 5.33f);
            m.Box(pod, P(.76f, .179f, 1.6f), dark);
            m.Bar(pod, pod + Y * .242f, .324f, steel, 18);
            m.Lens(pod + Y * .244f, Y, .259f, rubber, 18);
            m.Bar(pod + Y * .258f - Z * .27f, pod + Y * .258f + Z * .27f, .067f, ivory, 10);
            m.Bar(pod + Y * .298f, pod + Y * .642f - s * X * .068f - Z * .14f, .044f, steel, 8);
            m.Lens(pod + Y * .65f - s * X * .068f - Z * .14f, Y, .048f, port, 8);
            var jamb = P(s * 1.248f, 1.35f, -7.844f);
            m.Box(jamb, P(.146f, 2.315f, .082f), rib);
            for (int i = -3; i <= 3; i++)
                m.Box(
                    jamb + Y * (i * .273f) - Z * .05f,
                    P(.063f, .18f, .028f),
                    i == 3 ? blue : gold
                );
        }
        Vector3 aft = P(0, 3.006f, -6.436f);
        m.Box(aft, P(2.057f, .129f, 1.56f), teal);
        m.Box(aft + Y * .106f, P(1.742f, .086f, 1.337f), rubber);
        for (int k = -5; k <= 5; k++)
            m.Box(
                aft + P(.15f * k, .192f, 0),
                P(.078f, .123f, 1.12f),
                k == 0 ? gold : steel,
                Quaternion.Euler(0, 0, 20)
            );
        m.Bar(aft + P(-1, .095f, -.81f), aft + P(1, .095f, -.81f), .058f, lamp, 9);
    }
}
