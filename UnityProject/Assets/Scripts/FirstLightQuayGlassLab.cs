using UnityEngine;

// Retired optics and the cooling circuit frame the press, leaving a wide public aisle.
public sealed partial class FirstLightQuay
{
    void CoolingCircuit(RoverMesh m, Vector3 at, int side)
    {
        Vector3 P(float x, float h, float z) => at + V(side * x, h, z);
        // A pair of overhead supply lines feeds the two kilns. Expansion loops and unions
        // frame the valve wheels rather than running a single pipe through the gallery.
        for (int k = 0; k < 2; k++)
        {
            float h = 4.11f + k * .53f;
            float x = 3.56f + k * .58f;
            var bend = P(x, h, -4.51f);
            var foot = P(x, .13f, -4.51f);
            m.Bar(foot, bend, .161f, DarkCopper, 12);
            m.Bar(bend, P(x, h, -8.81f), .161f, Brass, 12);
            m.Bar(P(x, h, -8.81f), P(8, h, -8.81f), .161f, DarkCopper, 12);
            for (int j = 0; j < 5; j++)
            {
                var p = foot + U * (.11f + j * .86f);
                m.Bar(p, p + U * .12f, .222f, PaintedIron, 12);
                m.Bar(p + U * .058f, p + U * .083f, .237f, GoldenTile, 12);
            }
            m.Oval(bend, V(.43f, .43f, .43f), Patina);
            m.Oval(P(x, h, -8.81f), V(.43f, .43f, .43f), Patina);
            m.Box(foot, V(.54f, .26f, .54f), Patina);
            var spindle = foot + U * (1.27f + .40f * k);
            m.Bar(spindle, spindle + Z * .31f, .086f, Iron, 10);
            var hub = spindle + Z * .304f;
            for (int j = 0; j < 16; j++)
            {
                var a = Quaternion.AngleAxis(j * 22.5f, Z) * X * .233f;
                var b = Quaternion.AngleAxis((j + 1) * 22.5f, Z) * X * .233f;
                m.Bar(hub + a, hub + b, .025f, Marigold);
                if (j % 4 == 0)
                    m.Bar(hub, hub + a, .023f, Patina);
            }
        }
        Block(P(3.88f, 2, -4.51f), V(1.25f, 4, .94f));
        var station = P(5.5f, 0, .51f);
        Block(station + U * .53f, V(3.66f, 1.06f, 1.36f));
        for (int j = -1; j <= 1; j += 2)
        {
            var basePost = station + X * 1.49f * j;
            m.Box(basePost + U * .43f, V(.18f, .84f, 1.16f), BluedSteel);
            m.Box(basePost + U * .05f, V(.33f, .10f, 1.38f), Patina);
            m.Box(basePost + U * .75f, V(.27f, .19f, 1.29f), Brass);
            m.Bar(basePost + V(0, 0, -.47f), basePost + V(0, 2.04f, -.47f), .064f, Chrome, 8);
        }
        Cushion(m, station + U * .91f, V(3.71f, .19f, 1.38f), .106f, PaintedIron);
        Cushion(m, station + U * 1.02f, V(3.55f, .034f, 1.26f), .037f, Oak);
        var label = new Front(station - Z * .46f, Z);
        label.Box(m, 0, 1.86f, 0, 3.18f, .42f, .16f, Patina);
        LanternSign(m, label, 0, 1.86f, .09f, 1.91f, .39f, side < 0 ? 4 : 5, false);
        for (int j = 0; j < 8; j++)
        {
            var bottom = station + V((j - 3.5f) * .39f, 1.035f, j % 2 == 0 ? .17f : -.19f);
            var finish =
                j % 3 == 0 ? FerryGlass
                : side < 0 ? Patina
                : HoneyGlass;
            m.Bar(bottom, bottom + U * .046f, .17f, DarkCopper, 12);
            m.Turned(
                bottom,
                new[]
                {
                    new Vector2(.14f, .046f),
                    new Vector2(.162f, .137f),
                    new Vector2(.08f, .232f),
                    new Vector2(.037f, .28f),
                    new Vector2(.044f, .346f),
                },
                14,
                finish
            );
            m.Bar(bottom + U * .344f, bottom + U * .378f, .067f, Brass, 12);
            m.Lens(bottom + U * .38f, U, .058f, Ink, 12);
        }
        for (int j = 0; j < 4; j++)
        {
            var p = P(3.02f + j * .55f, .018f, 1.46f);
            m.Box(p, V(.056f, .013f, .386f), GoldenTile, Quaternion.Euler(0, 38, 0));
        }
    }

    static void GoldPressTrim(RoverMesh m, Vector3 press)
    {
        var feed = new Front(press, Z);
        feed.Box(m, 0, .57f, .914f, 2.39f, .174f, .056f, BluedSteel);
        for (int j = -13; j <= 13; j++)
            feed.Box(
                m,
                j * .0831f,
                .55f,
                .953f,
                .019f,
                .14f,
                .021f,
                j % 4 == 0 ? HoneyLight : Chrome
            );
        for (int side = -1; side <= 1; side += 2)
        {
            var p = press + X * .91f * side + Z * .45f;
            m.Bar(p + U * .86f, p + U * .97f, .112f, DarkCopper, 14);
            m.Lens(p + U * .971f, U, .073f, side < 0 ? Ember : FerryGlass, 14);
            m.Bar(p + U * .973f, p + U * .982f, .062f, OpalLight, 14);
        }
        for (int i = 0; i < 40; i++)
        {
            var turn = Quaternion.AngleAxis(i * 9, U);
            var centre = press + turn * Z * .775f;
            m.Box(
                centre + U * .937f,
                V(.089f, .017f, .046f),
                i % 5 == 0 ? OpalLight : DarkCopper,
                turn
            );
            if (i % 5 == 0)
            {
                m.Bar(centre + U * .95f, centre + U * .975f, .044f, Brass, 6);
                m.Lens(centre + U * .976f, U, .042f, Chrome, 6);
            }
        }
    }
}
