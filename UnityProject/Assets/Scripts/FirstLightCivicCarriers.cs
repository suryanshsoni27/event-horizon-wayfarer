using UnityEngine;
using F = RoverMesh.Finish;
using M = MotorPanels;
using S = MotorPanels.Section;

internal sealed partial class FirstLightCivicFurniture
{
    // Keep the survey pivots used by the shipping lanes. The lane deck is 44 mm above the
    // promenade, the vehicle origin 48 mm. The tread crowns meet the pavement under load.
    const float AxleX = .55f,
        AxleY = .285f,
        RearAxle = -.68f,
        FrontAxle = .64f,
        ContactRadius = .290f;
    static readonly F FleetTeal = M.Paint(0x19978d),
        FleetHoney = M.Paint(0xf3a12b),
        Oyster = F(.82f, .80f, .68f, .27f, .50f, 0, -1),
        Graphite = F(.20f, .23f, .24f, .44f, .42f),
        Sidewall = M.Sidewall,
        Tread = F(.135f, .15f, .145f, .015f, .29f),
        Alloy = F(.54f, .59f, .58f, .67f, .46f),
        Webbing = F(.81f, .40f, .14f, .025f, .28f),
        Linen = F(.57f, .59f, .46f, .008f, .22f);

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
            b.Box(V(s * .367f, .453f, -.987f), V(.212f, .15f, .054f), M.Carbon);
            b.Box(V(s * .375f, .484f, -1.017f), V(.168f, .042f, .013f), Brake);
            b.Box(V(s * .319f, .422f, -1.018f), V(.059f, .027f, .013f), Amber);
            b.Bar(V(s * .14f, .302f, -.976f), V(s * .442f, .387f, -.959f), .027f, M.Satin, 8);
        }
        CarrierCab(b, paint, livery);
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

    // Autonomous working vehicles. The taller cold-chain pod wraps around a removable
    // strapped crate. The line tender has a short cab so a loaded power reel clears it.
    static void CarrierCab(RoverMesh b, F paint, int livery)
    {
        bool cold = livery == 0;
        float top = cold ? 1.36f : 1.22f;
        float rear = cold ? -.77f : -.024f;
        float front = cold ? .317f : .398f;
        Vector3 right = Vector3.right,
            up = Vector3.up,
            nose = Vector3.forward;
        b.Shell(
            new[]
            {
                St(.44f, .177f, .324f, .73f),
                St(.544f, .155f, .347f, .91f),
                St(.495f, .184f, .354f, 1.063f),
                St(.378f, .24f, .314f, 1.112f),
            },
            M.Carbon
        );
        b.Shell(
            new[]
            {
                St(.473f, .364f, .782f, .58f),
                St(.556f, .324f, .725f, .863f),
                St(.545f, .316f, .665f, 1.00f),
                St(.446f, .397f, .578f, 1.075f),
            },
            paint
        );
        b.Shell(
            new[]
            {
                St(.494f, .395f, .611f, .976f),
                St(.526f, .384f, .598f, 1.026f),
                St(.446f, .417f, .56f, 1.093f),
            },
            M.Seam
        );
        for (int j = 0; j < 3; j++)
            b.Bar(
                V(-.188f, .425f + j * .043f, 1.10f),
                V(.188f, .425f + j * .043f, 1.10f),
                .01f,
                M.Tub,
                6
            );
        b.Mark(V(0, .344f, 1.08f), right * .138f, up * .056f, livery, 3, M.Stencil);
        b.Mark(V(0, .475f, -1.012f), -right * .174f, up * .076f, livery, 3, M.Stencil);
        b.Shell(
            new[]
            {
                St(.422f, .60f, .93f, -.07f),
                St(.47f, .62f, top - .009f, .065f),
                St(.488f, .66f, top, front),
                St(.50f, .67f, .864f, .80f),
                St(.437f, .682f, .724f, .884f),
            },
            M.Window,
            .144f
        );
        if (cold)
        {
            b.Shell(
                new[]
                {
                    St(.403f, .641f, 1.097f, -.963f),
                    St(.524f, .632f, 1.261f, -.82f),
                    St(.524f, .643f, 1.328f, -.379f),
                    St(.528f, .64f, 1.324f, .038f),
                    St(.462f, .657f, 1.268f, .13f),
                },
                M.Ceramic,
                .138f
            );
            b.Box(V(0, .917f, -.956f), V(.732f, .358f, .049f), M.Tub);
            b.Box(V(0, .921f, -.983f), V(.65f, .262f, .024f), paint);
            for (int j = 0; j < 4; j++)
                b.Bar(
                    V(-.268f, .865f + j * .041f, -1.002f),
                    V(.268f, .865f + j * .041f, -1.002f),
                    .009f,
                    M.Seam,
                    6
                );
        }
        b.Shell(
            new[]
            {
                St(.418f, top - .106f, top - .032f, rear - .048f),
                St(.5f, top - .046f, top + .021f, rear + .044f),
                St(.511f, top - .04f, top + .018f, front),
                St(.439f, top - .063f, top + .007f, front + .101f),
            },
            cold ? paint : M.Carbon
        );
        b.Bar(
            V(-.365f, top - .031f, front + .105f),
            V(.365f, top - .031f, front + .105f),
            .011f,
            cold ? M.White : M.Signal,
            8
        );
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 point(float x, float y, float z) => V(s * x, y, z);
            var outwards = right * s;
            M.Wing(
                b,
                s,
                paint,
                paint,
                M.Tub,
                new S(-.951f, .353f, .527f, .597f, .675f),
                new S(-.708f, .341f, .602f, .616f, .741f),
                new S(-.054f, .327f, .572f, .562f, .772f),
                new S(.598f, .315f, .608f, .612f, .788f),
                new S(.822f, .277f, .611f, .565f, .738f),
                new S(1.011f, .33f, .533f, .48f, .634f)
            );
            b.Bar(
                point(.476f, top - .012f, front + .018f),
                point(.493f, .79f, .832f),
                .023f,
                M.Carbon,
                8
            );
            b.Bar(point(.483f, top - .033f, .026f), point(.499f, .71f, -.025f), .032f, paint, 8);
            b.Bar(point(.471f, .573f, 1.078f), point(.272f, .572f, 1.11f), .016f, M.White, 8);
            b.Bar(
                point(.478f, .567f, 1.07f),
                point(.493f, .441f, 1.064f),
                .016f,
                cold ? M.White : M.Signal,
                8
            );
            b.Lens(point(.377f, .483f, 1.099f), nose, .041f, M.Satin, 12);
            b.Lens(point(.377f, .483f, 1.103f), nose, .03f, M.White, 12);
            M.Panel(
                b,
                outwards,
                .061f,
                M.Tub,
                M.Seam,
                point(.571f, .38f, -.263f),
                point(.571f, .557f, -.293f),
                point(.571f, .623f, -.188f),
                point(.571f, .625f, .211f),
                point(.571f, .395f, .267f)
            );
            b.Mark(
                point(.575f, .493f, -.022f),
                -s * nose * .192f,
                up * .083f,
                livery,
                3,
                M.Stencil
            );
            if (cold)
            {
                M.Panel(
                    b,
                    outwards,
                    .041f,
                    paint,
                    M.Seam,
                    point(.537f, .763f, -.767f),
                    point(.537f, 1.17f, -.743f),
                    point(.537f, 1.258f, -.354f),
                    point(.537f, 1.243f, -.066f),
                    point(.537f, .767f, -.13f)
                );
                b.Mark(
                    point(.543f, .986f, -.435f),
                    -s * nose * .248f,
                    up * .126f,
                    livery,
                    3,
                    M.Stencil
                );
                b.Bar(point(.541f, 1.165f, -.686f), point(.541f, 1.165f, -.18f), .012f, M.White, 6);
            }
            else
            {
                b.Bar(point(.494f, .705f, -.902f), point(.494f, 1.118f, -.061f), .03f, M.Carbon, 8);
                b.Bar(point(.496f, .722f, -.902f), point(.496f, .783f, -.066f), .048f, paint, 8);
            }
        }
        if (!cold)
        {
            b.Bar(V(-.414f, top + .052f, .125f), V(.414f, top + .052f, .125f), .045f, M.Tub, 8);
            foreach (float x in new[] { -.324f, -.205f, .205f, .324f })
                b.Lens(V(x, top + .052f, .167f), nose, .032f, M.Signal, 10);
        }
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
