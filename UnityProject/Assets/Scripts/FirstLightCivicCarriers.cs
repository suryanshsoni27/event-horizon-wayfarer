using UnityEngine;
using F = RoverMesh.Finish;

internal sealed partial class FirstLightCivicFurniture
{
    // Keep the survey pivots used by the shipping lanes. The lane deck is 44 mm above the
    // promenade, the vehicle origin 48 mm. The tread crowns meet the pavement under load.
    const float AxleX = .55f,
        AxleY = .285f,
        RearAxle = -.68f,
        FrontAxle = .64f,
        ContactRadius = .290f;
    static readonly F FleetTeal = F(.23f, .52f, .53f, .27f, .50f, 0, -1),
        FleetHoney = F(.85f, .55f, .21f, .23f, .52f, 0, -1),
        Oyster = F(.82f, .80f, .68f, .27f, .50f, 0, -1),
        Graphite = F(.20f, .23f, .24f, .44f, .42f),
        Sidewall = F(.19f, .20f, .195f, .025f, .32f),
        Tread = F(.135f, .15f, .145f, .015f, .29f),
        Alloy = F(.54f, .59f, .58f, .67f, .46f),
        Webbing = F(.81f, .40f, .14f, .025f, .28f),
        Linen = F(.57f, .59f, .46f, .008f, .22f),
        Cushion = F(.23f, .27f, .265f, .015f, .28f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static Vector4 St(float breadth, float bottom, float top, float z) =>
        new Vector4(breadth, bottom, top, z);

    static RoverMesh Vehicle(int livery)
    {
        var b = new RoverMesh();
        F paint = livery == 0 ? FleetTeal : FleetHoney;
        b.Shell(
            new[]
            {
                St(.40f, .23f, .40f, -1.002f),
                St(.48f, .18f, .46f, -.90f),
                St(.48f, .18f, .46f, .87f),
                St(.44f, .25f, .42f, 1.012f),
            },
            Graphite
        );
        b.Shell(
            new[]
            {
                St(.42f, .38f, .59f, -.987f),
                St(.51f, .36f, .64f, -.88f),
                St(.51f, .36f, .65f, -.14f),
                St(.48f, .39f, .67f, .08f),
                St(.50f, .39f, .77f, .68f),
                St(.495f, .38f, .73f, .87f),
                St(.43f, .40f, .65f, .999f),
            },
            paint
        );
        foreach (float z in new[] { RearAxle, FrontAxle })
        {
            b.Bar(V(-AxleX, AxleY, z), V(AxleX, AxleY, z), .072f, Graphite, 12);
            b.Bar(V(-.38f, AxleY, z), V(.38f, AxleY, z), .095f, Iron, 12);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Bar(V(s * .30f, .32f, z + .16f), V(s * .535f, AxleY, z), .038f, Alloy, 8);
                Mudguard(b, s, z, paint);
            }
        }
        for (int s = -1; s <= 1; s += 2)
        {
            b.Box(V(s * .51f, .30f, -.015f), V(.126f, .075f, .53f), Graphite);
            for (int k = 0; k < 5; k++)
                b.Box(V(s * .532f, .342f, -.225f + k * .096f), V(.078f, .012f, .022f), Alloy);
            b.Box(V(s * .506f, .49f, -.005f), V(.037f, .165f, .41f), paint);
            b.Box(V(s * .527f, .505f, .033f), V(.012f, .033f, .225f), Oyster);
            for (int k = 0; k < 3; k++)
                b.Box(
                    V(s * .529f, .489f, -.085f - k * .027f),
                    V(.013f, .062f, .009f),
                    Graphite,
                    Quaternion.Euler(21, 0, 0)
                );
            // Surface-mounted LED clusters have a dark bezel and a separate amber marker.
            b.Box(V(s * .326f, .586f, .975f), V(.230f, .105f, .074f), Rubber);
            b.Box(V(s * .331f, .589f, 1.013f), V(.147f, .046f, .013f), Lamp);
            b.Box(V(s * .416f, .592f, 1.010f), V(.026f, .052f, .015f), Amber);
            b.Box(V(s * .380f, .415f, -.987f), V(.19f, .102f, .054f), Graphite);
            b.Box(V(s * .395f, .422f, -1.017f), V(.105f, .045f, .014f), Brake);
            b.Box(V(s * .313f, .423f, -1.018f), V(.036f, .043f, .013f), Amber);
        }
        b.Box(V(0, .365f, .994f), V(.86f, .092f, .076f), Rubber);
        b.Box(V(0, .347f, -.984f), V(.90f, .083f, .068f), Rubber);
        b.Box(V(0, .531f, .998f), V(.388f, .129f, .035f), Graphite);
        for (int k = 0; k < 6; k++)
            b.Box(V((k - 2.5f) * .055f, .532f, 1.019f), V(.013f, .078f, .011f), Iron);
        CarrierCab(b, paint);
        CarrierLoad(b, livery, paint);
        return b;
    }

    static void Mudguard(RoverMesh b, int side, float axle, F paint)
    {
        // Continuous rolled lip, return face and inner wheel well. The outside face reveals
        // the tyre, its pressed rim and the chassis through the exact same suspension opening.
        const float lo = -1.73f,
            hi = 1.73f;
        Vector3 P(float x, float radius, float angle) =>
            V(side * x, AxleY + Mathf.Cos(angle) * radius, axle + Mathf.Sin(angle) * radius);
        for (int k = 0; k < 18; k++)
        {
            float a = Mathf.Lerp(lo, hi, k / 18f),
                z = Mathf.Lerp(lo, hi, (k + 1) / 18f);
            var n = V(0, Mathf.Cos((a + z) * .5f), Mathf.Sin((a + z) * .5f));
            b.SmoothFace(
                P(.465f, .347f, a),
                P(.626f, .347f, a),
                P(.626f, .347f, z),
                P(.465f, .347f, z),
                V(0, Mathf.Cos(a), Mathf.Sin(a)),
                V(side * .22f, Mathf.Cos(a), Mathf.Sin(a)).normalized,
                V(side * .22f, Mathf.Cos(z), Mathf.Sin(z)).normalized,
                V(0, Mathf.Cos(z), Mathf.Sin(z)),
                paint
            );
            b.Face(
                P(.626f, .347f, a),
                P(.652f, .333f, a),
                P(.652f, .333f, z),
                P(.626f, .347f, z),
                Vector3.right * side + n,
                paint
            );
            b.Face(
                P(.652f, .333f, a),
                P(.652f, .310f, a),
                P(.652f, .310f, z),
                P(.652f, .333f, z),
                Vector3.right * side,
                Graphite
            );
            b.Face(
                P(.652f, .310f, a),
                P(.46f, .310f, a),
                P(.46f, .310f, z),
                P(.652f, .310f, z),
                -n,
                Rubber
            );
        }
        foreach (float a in new[] { lo, hi })
            b.Face(
                P(.46f, .310f, a),
                P(.652f, .310f, a),
                P(.626f, .347f, a),
                P(.465f, .347f, a),
                V(0, -1, Mathf.Sign(a)),
                Graphite
            );
    }

    static void CarrierCab(RoverMesh b, F paint)
    {
        // The forward compartment has a low step, the operator's inspection station, a
        // rake to its windscreen and glazing separate from the pressed steelwork.
        b.Shell(
            new[]
            {
                St(.438f, .625f, .672f, -.055f),
                St(.464f, .625f, .688f, .12f),
                St(.451f, .668f, .745f, .78f),
                St(.392f, .655f, .712f, .887f),
            },
            Graphite
        );
        b.Shell(
            new[]
            {
                St(.436f, 1.296f, 1.337f, -.099f),
                St(.495f, 1.305f, 1.363f, -.015f),
                St(.488f, 1.299f, 1.360f, .580f),
                St(.444f, 1.285f, 1.326f, .696f),
            },
            Oyster,
            .14f
        );
        b.Box(V(0, .82f, -.021f), V(.84f, .30f, .063f), paint, Quaternion.Euler(3, 0, 0));
        b.Box(V(0, .779f, .633f), V(.784f, .095f, .183f), Graphite, Quaternion.Euler(11, 0, 0));
        b.Oval(V(-.10f, .685f, .215f), V(.48f, .094f, .37f), Cushion);
        b.Box(V(-.10f, .814f, .089f), V(.421f, .271f, .103f), Cushion, Quaternion.Euler(-10, 0, 0));
        b.Bar(V(-.12f, .765f, .625f), V(-.12f, .872f, .483f), .026f, Graphite, 8);
        Vector3 steering = V(-.12f, .881f, .47f);
        for (int k = 0; k < 16; k++)
        {
            Vector3 Rim(float a) =>
                steering + V(.108f * Mathf.Cos(a), .069f * Mathf.Sin(a), -.083f * Mathf.Sin(a));
            float a = k * Mathf.PI / 8;
            b.Bar(Rim(a), Rim(a + Mathf.PI / 8), .012f, Rubber);
            if (k % 5 == 0)
                b.Bar(steering, Rim(a), .008f, Graphite);
        }
        b.Box(V(.235f, .848f, .61f), V(.19f, .105f, .035f), Rubber, Quaternion.Euler(-22, 0, 0));
        b.Box(V(.235f, .850f, .585f), V(.15f, .068f, .009f), Sea, Quaternion.Euler(-22, 0, 0));
        for (int s = -1; s <= 1; s += 2)
        {
            b.Bar(V(s * .441f, .727f, .816f), V(s * .450f, 1.297f, .611f), .028f, Graphite, 10);
            b.Bar(V(s * .453f, .661f, -.021f), V(s * .450f, 1.309f, -.054f), .030f, Graphite, 10);
            b.Bar(V(s * .455f, .778f, -.025f), V(s * .455f, .813f, .786f), .019f, Graphite, 8);
            b.Bar(V(s * .456f, .679f, .054f), V(s * .459f, .803f, .059f), .018f, Alloy, 8);
            b.Bar(V(s * .461f, 1.011f, .680f), V(s * .531f, 1.041f, .646f), .014f, Graphite);
            b.Box(V(s * .539f, 1.046f, .652f), V(.045f, .106f, .071f), Graphite);
            b.Box(V(s * .539f, 1.046f, .613f), V(.038f, .083f, .009f), Alloy);
        }
        b.Bar(V(-.44f, .753f, .814f), V(.44f, .753f, .814f), .022f, Graphite, 10);
        // A wiper, passenger grab and roof marker give a human scale to the front-quarter view.
        b.Bar(V(-.247f, .770f, .819f), V(.047f, 1.032f, .727f), .010f, Iron);
        b.Bar(V(-.029f, .940f, .761f), V(.151f, 1.144f, .687f), .010f, Rubber);
        b.Box(V(.324f, 1.316f, .639f), V(.087f, .026f, .037f), Amber);
    }

    static RoverMesh CarrierWindows()
    {
        var b = new RoverMesh();
        b.Face(
            V(-.442f, .751f, .817f),
            V(.442f, .751f, .817f),
            V(.449f, 1.298f, .611f),
            V(-.449f, 1.298f, .611f),
            Vector3.forward,
            Oyster
        );
        for (int s = -1; s <= 1; s += 2)
        {
            // Open side windows behind a quarter light expose the control station and through-view.
            b.Face(
                V(s * .454f, .809f, .510f),
                V(s * .442f, .804f, .796f),
                V(s * .449f, 1.296f, .611f),
                V(s * .452f, 1.303f, .504f),
                Vector3.right * s,
                Oyster
            );
        }
        return b;
    }

    static void CarrierLoad(RoverMesh b, int livery, F paint)
    {
        b.Shell(
            new[]
            {
                St(.44f, .59f, .672f, -.978f),
                St(.496f, .59f, .688f, -.917f),
                St(.494f, .60f, .688f, -.133f),
                St(.454f, .603f, .686f, -.075f),
            },
            Alloy,
            .12f
        );
        for (int s = -1; s <= 1; s += 2)
        {
            foreach (float z in new[] { -.90f, -.26f })
                b.Bar(V(s * .46f, .665f, z), V(s * .46f, .879f, z), .016f, Alloy, 8);
            b.Bar(V(s * .46f, .866f, -.919f), V(s * .46f, .866f, -.157f), .020f, Alloy, 8);
        }
        if (livery == 0)
        {
            // Insulated refrigerated fish box with a gasketed lid, latch and two webbing belts.
            b.Shell(
                new[]
                {
                    St(.329f, .690f, .952f, -.89f),
                    St(.382f, .689f, .978f, -.836f),
                    St(.382f, .689f, .978f, -.267f),
                    St(.326f, .690f, .945f, -.211f),
                },
                Linen,
                .13f
            );
            b.Shell(
                new[]
                {
                    St(.330f, .947f, .977f, -.904f),
                    St(.393f, .959f, 1.006f, -.852f),
                    St(.392f, .959f, 1.006f, -.253f),
                    St(.333f, .947f, .975f, -.198f),
                },
                Graphite,
                .13f
            );
            b.Shell(
                new[]
                {
                    St(.327f, .970f, .997f, -.904f),
                    St(.390f, .985f, 1.033f, -.851f),
                    St(.390f, .985f, 1.033f, -.253f),
                    St(.326f, .970f, .997f, -.198f),
                },
                Oyster,
                .13f
            );
            foreach (float z in new[] { -.752f, -.35f })
            {
                b.Box(V(0, 1.035f, z), V(.716f, .009f, .029f), Webbing);
                for (int s = -1; s <= 1; s += 2)
                {
                    b.Box(V(s * .382f, .841f, z), V(.017f, .293f, .029f), Webbing);
                    b.Bar(V(s * .356f, 1.037f, z), V(s * .385f, .990f, z), .016f, Webbing);
                    b.Box(V(s * .395f, .864f, z), V(.015f, .054f, .046f), Alloy);
                }
            }
            for (int s = -1; s <= 1; s += 2)
            {
                b.Box(V(s * .383f, .867f, -.54f), V(.014f, .094f, .18f), Graphite);
                b.Bar(V(s * .395f, .888f, -.612f), V(s * .395f, .888f, -.467f), .014f, Alloy, 8);
            }
        }
        else
        {
            // The line crew carries its shore-power reel on a welded A-frame. Axle and outer
            // cheeks are transverse, so the black cable layers are readable from either curb.
            Vector3 middle = V(0, .903f, -.55f);
            for (int s = -1; s <= 1; s += 2)
            {
                b.Bar(V(s * .31f, .690f, -.84f), middle + V(s * .31f, .044f, 0), .023f, paint, 8);
                b.Bar(V(s * .31f, .690f, -.26f), middle + V(s * .31f, .044f, 0), .023f, paint, 8);
            }
            b.Bar(middle - Vector3.right * .351f, middle + Vector3.right * .351f, .042f, Alloy, 12);
            b.Bar(
                middle - Vector3.right * .237f,
                middle + Vector3.right * .237f,
                .172f,
                Rubber,
                24
            );
            for (int k = 0; k < 11; k++)
            {
                float x = -.22f + k * .044f;
                b.Bar(
                    middle + V(x - .016f, 0, 0),
                    middle + V(x + .016f, 0, 0),
                    .178f,
                    Graphite,
                    24
                );
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var disc = middle + V(s * .25f, 0, 0);
                b.Bar(disc - V(.012f, 0, 0), disc + V(.012f, 0, 0), .205f, paint, 24);
                b.Lens(disc + V(s * .013f, 0, 0), Vector3.right * s, .205f, paint, 24);
                b.Lens(disc + V(s * .018f, 0, 0), Vector3.right * s, .065f, Iron, 16);
                for (int k = 0; k < 6; k++)
                {
                    float a = k * Mathf.PI / 3;
                    b.Lens(
                        disc + V(s * .017f, .132f * Mathf.Cos(a), .132f * Mathf.Sin(a)),
                        Vector3.right * s,
                        .024f,
                        Graphite,
                        8
                    );
                }
                b.Lens(middle + V(s * .353f, 0, 0), Vector3.right * s, .042f, Alloy, 12);
            }
        }
    }

    static RoverMesh Wheel()
    {
        var b = new RoverMesh();
        Vector2 R(float x, float radius) => new Vector2(x, radius);
        b.TireRing(
            new[]
            {
                R(-.077f, .134f),
                R(-.094f, .153f),
                R(-.103f, .193f),
                R(-.098f, .227f),
                R(-.083f, .257f),
                R(-.061f, .280f),
                R(-.035f, .284f),
                R(.035f, .284f),
                R(.061f, .280f),
                R(.083f, .257f),
                R(.098f, .227f),
                R(.103f, .193f),
                R(.094f, .153f),
                R(.077f, .134f),
            },
            32,
            Sidewall
        );
        Vector3 P(float x, float radius, float a) =>
            V(x, Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
        for (int k = 0; k < 24; k++)
        for (int s = -1; s <= 1; s += 2)
        {
            float a = (k + (s < 0 ? .43f : 0)) * Mathf.PI / 12;
            b.Face(
                P(s * .002f, ContactRadius, a - .061f),
                P(s * .060f, .284f, a + .049f),
                P(s * .060f, .284f, a + .140f),
                P(s * .002f, ContactRadius, a + .037f),
                V(0, Mathf.Cos(a), Mathf.Sin(a)),
                Tread
            );
            b.Face(
                P(s * .060f, .284f, a + .049f),
                P(s * .090f, .250f, a + .147f),
                P(s * .090f, .250f, a + .215f),
                P(s * .060f, .284f, a + .140f),
                V(s * .53f, Mathf.Cos(a), Mathf.Sin(a)),
                Tread
            );
        }
        for (int s = -1; s <= 1; s += 2)
        {
            var axis = Vector3.right * s;
            b.Lens(axis * .091f, axis, .161f, Graphite, 24);
            b.Lens(axis * .096f, axis, .141f, Alloy, 24);
            b.Lens(axis * .101f, axis, .102f, Graphite, 20);
            b.Lens(axis * .108f, axis, .063f, Alloy, 16);
            for (int j = 0; j < 5; j++)
            {
                float a = j * Mathf.PI * .4f;
                b.Lens(P(s * .102f, .121f, a), axis, .017f, Graphite, 8);
                b.Lens(P(s * .111f, .080f, a), axis, .010f, Silver, 6);
            }
        }
        return b;
    }
}
