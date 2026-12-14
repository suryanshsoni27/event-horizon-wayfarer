using UnityEngine;

internal sealed partial class PelagosSurveySuit
{
    static void Helmet(RoverMesh m)
    {
        Vector4[] shell =
        {
            R(-.113f, .100f, .112f, -.015f),
            R(-.093f, .145f, .153f, -.014f),
            R(-.054f, .162f, .178f, -.015f),
            R(.004f, .170f, .190f, -.018f),
            R(.068f, .170f, .196f, -.022f),
            R(.125f, .165f, .188f, -.018f),
            R(.165f, .151f, .173f, -.010f),
            R(.202f, .124f, .144f, -.003f),
            R(.225f, .085f, .098f, .006f),
            R(.237f, .043f, .050f, .006f),
            R(.241f, .002f, .003f, .006f),
        };
        Loft(m, shell, Graphite, .80f);
        // Three separate crown pressings. Their returned edges leave a narrow
        // graphite expansion seam around the visor opening and along the crown.
        foreach (int side in new[] { -1, 1 })
        {
            float mid = side * 125;
            m.Surface(
                19,
                10,
                (u, v) =>
                {
                    float a = mid + Mathf.Lerp(-54, 54, u);
                    float top = Mathf.Lerp(.93f, .985f, Mathf.Sin(u * Mathf.PI));
                    float bottom =
                        .32f + .13f * Mathf.Pow(Mathf.Max(0, Mathf.Cos(a * Mathf.Deg2Rad)), 2);
                    return Section(
                        shell,
                        Mathf.Lerp(bottom, top, v),
                        a,
                        .80f,
                        .004f + .006f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI)
                    );
                },
                Chalk,
                true
            );
            Loft(m, shell, Enamel, .80f, mid - 11, mid - 2, .012f, .44f, .89f);
        }
        Loft(m, shell, Chalk, .80f, -70, 70, .007f, .57f, 1);
        // The glass is a curved, pressure-formed surface with a dropped brow at
        // the temples. The layered gasket deliberately extends beyond its edges.
        void Visor(RoverMesh.Finish finish, float angle, float lift, float depth)
        {
            m.Surface(
                36,
                12,
                (u, v) =>
                {
                    float side = 2 * u - 1,
                        brow = Mathf.Pow(Mathf.Abs(side), 1.7f);
                    float h = Mathf.Lerp(
                        .228f + .087f * brow + lift,
                        .595f - .07f * brow - lift,
                        v
                    );
                    var p = Section(shell, h, side * angle, .82f, depth);
                    p.z -= .012f * Mathf.Sin(u * Mathf.PI) * Mathf.Sin(v * Mathf.PI);
                    return p;
                },
                finish,
                true
            );
        }
        Visor(Rubber, 81, 0, .013f);
        Visor(Glazing, 77, .018f, .018f);
        ServiceOptics(m, shell);
        Loft(m, shell, Mist, .8f, -69, 69, .014f, .101f, .199f);
        Loft(m, shell, Rubber, .82f, -180, 180, .006f, .04f, .09f);
        for (int sign = -1; sign <= 1; sign += 2)
        {
            var side = Vector3.right * sign;
            Vector3 p = V(sign * .164f, .014f, .001f);
            m.Bar(p, p + side * .022f, .052f, Rubber, 32);
            m.Bar(p + side * .022f, p + side * .029f, .044f, Mist, 32);
            m.Lens(p + side * .030f, side, .036f, Graphite, 24);
            m.Lens(p + side * .031f, side, .014f, Alloy, 14);
            m.Lens(p + side * .032f, side, .007f, Instrument, 12);
            var valve = V(sign * .103f, -.059f, .116f);
            m.Bar(valve, valve + V(sign * .013f, -.008f, .018f), .021f, Alloy, 16);
        }
        Loft(m, shell, Rubber, .80f, 120, 240, .003f, .17f, .30f);
        for (int i = 0; i < 4; i++)
            Loft(
                m,
                shell,
                i == 2 ? Enamel : Mist,
                .80f,
                135,
                225,
                .011f,
                .183f + i * .029f,
                .194f + i * .029f
            );
        // Chamfered service plate on the nape. A shallow cutline marks the
        // removable rear panel, clear of the helmet-to-collar articulation.
        for (int side = -1; side <= 1; side += 2)
        {
            float a = 180 + side * 17;
            Loft(m, shell, Graphite, .80f, a - 1.5f, a + 1.5f, .013f, .44f, .74f);
        }
    }

    static void Torso(RoverMesh m)
    {
        Vector4[] chest =
        {
            R(-.190f, .158f, .115f, -.005f),
            R(-.151f, .183f, .126f, -.008f),
            R(-.048f, .201f, .145f, -.002f),
            R(.020f, .208f, .142f, .001f),
            R(.068f, .170f, .126f, .005f),
            R(.099f, .115f, .103f, .006f),
        };
        Loft(m, chest, Canvas, .75f);
        ChestTelemetry(m);
        for (int side = -1; side <= 1; side += 2)
        {
            float mid = side * 40;
            Loft(m, chest, Mist, .74f, mid - 34, mid + 34, .008f, .35f, .86f);
            Loft(m, chest, Webbing, .74f, mid - 4, mid + 4, .014f, 0, .96f);
            m.Box(V(side * .113f, -.103f, -.134f), V(.047f, .032f, .017f), Alloy);
        }
        // Backpack centre of mass sits close to the spine. Two scalloped outer
        // cheeks protect the heat exchanger and separate its removable lid.
        Vector4[] pack =
        {
            R(-.256f, .095f, .060f, .196f),
            R(-.238f, .132f, .077f, .197f),
            R(-.205f, .154f, .093f, .192f),
            R(-.137f, .169f, .096f, .189f),
            R(-.014f, .179f, .097f, .185f),
            R(.066f, .170f, .088f, .181f),
            R(.112f, .143f, .068f, .176f),
            R(.128f, .109f, .049f, .171f),
            R(.132f, .012f, .012f, .169f),
        };
        Loft(m, pack, Graphite, .48f);
        for (int side = -1; side <= 1; side += 2)
        {
            float mid = side * 112;
            Loft(m, pack, Chalk, .48f, mid - 32, mid + 32, .005f, .10f, .90f);
            Loft(m, pack, Enamel, .48f, mid - 33, mid + 33, .007f, .61f, .69f);
            Vector3 a = V(side * .131f, .105f, .173f),
                b = V(side * .179f, .153f, .123f),
                c = V(side * .073f, .114f, .067f);
            Hose(m, a, b, c, .014f, Rubber, 10);
            m.Bar(a, a + V(side * .008f, .021f, -.006f), .021f, Alloy, 16);
            Vector3 p = V(side * .126f, -.190f, .266f);
            m.Box(p, V(.030f, .061f, .017f), Rubber, Quaternion.Euler(-7, side * 12, side * 8));
            m.Box(p + Vector3.back * -.012f, V(.029f, .023f, .011f), Alloy);
        }
        Loft(m, pack, Mist, .48f, 147, 213, .003f, .24f, .77f);
        for (int j = 0; j < 5; j++)
        {
            float y = .040f + j * .010f;
            m.Bar(
                V(-.092f, y, .276f - j * .0008f),
                V(.092f, y, .276f - j * .0008f),
                .0037f,
                Graphite,
                6
            );
        }
        // The woven flight badge is mapped once on the recessed back panel.
        m.Surface(
            10,
            8,
            (u, v) =>
            {
                float x = (.5f - u) * .186f,
                    y = Mathf.Lerp(-.155f, .026f, v);
                return V(
                    x,
                    y,
                    .291f - .012f * Mathf.Pow(x / .093f, 2) - .004f * Mathf.Pow((v - .5f) * 2, 2)
                );
            },
            Badge,
            true
        );
        m.Box(V(0, -.187f, .284f), V(.133f, .025f, .012f), Rubber);
        for (int j = 0; j < 4; j++)
            m.Box(
                V(-.039f + j * .026f, -.187f, .292f),
                V(.015f, .007f, .005f),
                j < 3 ? Instrument : Graphite
            );
        for (int j = 0; j < 6; j++)
            m.Bar(
                V(-.095f, -.216f + j * .005f, .262f),
                V(.095f, -.216f + j * .005f, .262f),
                .002f,
                Alloy,
                6
            );
        Vector4[] neck =
        {
            R(.063f, .114f, .112f),
            R(.081f, .137f, .129f),
            R(.090f, .135f, .129f),
            R(.102f, .11f, .105f),
        };
        Loft(m, neck, Graphite, .93f);
        Loft(m, neck, Alloy, .93f, -180, 180, .002f, .31f, .55f);
    }

    static void Belt(RoverMesh m)
    {
        Vector4[] waist =
        {
            R(.004f, .145f, .107f),
            R(.018f, .164f, .117f),
            R(.068f, .167f, .120f),
            R(.08f, .155f, .108f),
        };
        Loft(m, waist, Rubber, .72f);
        Loft(m, waist, Webbing, .72f, -176, 176, .004f, .31f, .69f);
        m.Box(V(0, .046f, -.126f), V(.075f, .039f, .018f), Graphite);
        for (int side = -1; side <= 1; side += 2)
        {
            m.Oval(V(side * .149f, .032f, .064f), V(.092f, .102f, .133f), Canvas);
            m.Bar(V(side * .181f, .072f, .023f), V(side * .181f, .065f, .095f), .007f, Webbing, 8);
        }
    }
}
