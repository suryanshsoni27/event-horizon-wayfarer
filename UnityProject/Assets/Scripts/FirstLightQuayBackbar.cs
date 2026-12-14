using UnityEngine;
using F = RoverMesh.Finish;

public sealed partial class FirstLightQuay
{
    static void ServiceBar(RoverMesh m, RoverMesh signs)
    {
        // Ash doors surround a refrigerated cabinet and the boiler servicing panel.
        var wall = new Front(V(23.853f, 0, 12.53f), -X);
        wall.Box(m, 0, .08f, .012f, 8.11f, .148f, .047f, Ink);
        wall.Box(m, 0, .994f, .057f, 8.13f, .076f, .127f, SmokedAsh);
        wall.Box(m, 0, .962f, .129f, 8.07f, .021f, .027f, AgedGold);
        for (int j = 0; j < 10; j++)
        {
            float x = (j - 4.5f) * .808f;
            wall.Box(
                m,
                x,
                .546f,
                .047f,
                .794f,
                .802f,
                .076f,
                j == 5 || j == 6 ? BlueStone : Walnut
            );
            wall.Box(m, x, .546f, .089f, .706f, .703f, .017f, j == 5 || j == 6 ? Ink : SmokedAsh);
            if (j == 0 || j == 7 || j == 8)
            {
                for (int k = 0; k < 12; k++)
                    wall.Box(m, x, .25f + k * .046f, .104f, .619f, .025f, .033f, Iron);
            }
            else
            {
                for (int k = 0; k < 7; k++)
                    wall.Box(
                        m,
                        x + (k - 3) * .098f,
                        .548f,
                        .103f,
                        .081f,
                        .684f,
                        .031f,
                        j == 5 || j == 6 ? BlueStone : OldTeak
                    );
            }
            var pull = wall.At(x, .801f, .156f);
            m.Bar(pull - Z * .168f, pull + Z * .168f, .013f, Brass, 8);
            for (int side = -1; side <= 1; side += 2)
                m.Bar(
                    pull + Z * (.145f * side),
                    pull + Z * (.145f * side) + X * .068f,
                    .012f,
                    AgedGold,
                    7
                );
        }
        // Banded copper pots, brewer's cloth and a three-tap chilled drink font.
        var taps = V(24.06f, 1.157f, 11.948f);
        m.Box(taps + U * .017f, V(.305f, .034f, .886f), Ink);
        for (int i = 0; i < 17; i++)
            m.Box(taps + V(0, .04f, (i - 8) * .051f), V(.267f, .022f, .016f), Brass);
        m.Bar(taps + V(.089f, .027f, 0), taps + V(.089f, .529f, 0), .061f, Brass, 12);
        Shaft(m, taps + V(.087f, .50f, -.35f), taps + V(.087f, .50f, .35f), .062f, Brass, 15);
        for (int i = -1; i <= 1; i++)
        {
            var p = taps + V(0, .50f, i * .236f);
            m.Bar(p + X * .051f, p - X * .037f, .03f, Chrome, 10);
            m.Bar(p - X * .037f, p - X * .037f - U * .128f, .018f, Chrome, 8);
            Shaft(m, p - X * .019f, p + V(-.061f, .124f, 0), .021f, i == 0 ? Celadon : OldTeak, 9);
            m.Lens(p - X * .044f, -X, .02f, Ink, 9);
        }
        var pot = V(24.241f, 1.158f, 10.211f);
        Vessel(m, pot, .179f, .29f, AgedGold, .623f);
        Shaft(m, pot + U * .29f, pot + U * .306f, .118f, Brass, 16);
        Shaft(m, pot + U * .297f, pot + U * .349f, .035f, Walnut, 9);
        m.Bar(pot + V(-.115f, .14f, -.048f), pot + V(-.263f, .269f, -.096f), .026f, Brass, 9);

        // The chart recorder rests at +(-.42,.12) from Senn's position.
        // Keep the centre of the serving pad free for the scripted exchange.
        var pad = V(20.846f, 1.098f, 11.482f);
        Cushion(m, pad + U * .003f, V(.453f, .009f, 1.004f), .053f, AgedGold);
        Cushion(m, pad + U * .008f, V(.444f, .008f, .992f), .05f, BlueStone);
        m.Box(pad + V(.0f, .012f, -.442f), V(.334f, .003f, .006f), Brass);
        m.Box(pad + V(.0f, .012f, .442f), V(.334f, .003f, .006f), Brass);

        // Reed blinds over the baking hatch flank the framed chart.
        var hatch = new Front(V(23.35f, 0, 17.011f), -Z);
        hatch.Box(m, 0, .476f, .016f, 4.40f, .959f, .052f, BlueStone);
        hatch.Box(m, 0, .94f, .047f, 4.39f, .112f, .143f, AgedGold);
        for (int side = -1; side <= 1; side += 2)
        {
            hatch.Box(m, side * 1.49f, 1.941f, .041f, 1.106f, 1.743f, .093f, Ink);
            for (int j = 0; j < 19; j++)
                hatch.Box(
                    m,
                    side * 1.49f,
                    1.134f + j * .089f,
                    .091f,
                    1.079f,
                    .077f,
                    .039f,
                    j % 3 == 1 ? SmokedAsh : Walnut
                );
            hatch.Box(m, side * .886f, 1.94f, .081f, .055f, 1.849f, .074f, Brass);
        }
        EnamelPlate(m, signs, hatch.At(.04f, .55f, .071f), -Z, 1.058f, 14);

        // Hangers stay clear of both the counter and the queue's look-at points.
        for (int j = 0; j < 5; j++)
        {
            var p =
                j < 3
                    ? V(12.71f, 2.609f, 8.873f + j * 2.13f)
                    : V(16.09f + (j - 3) * 1.98f, 2.647f, 16.901f);
            var color = j % 2 == 1 ? Clay : Celadon;
            Vessel(m, p, .197f, .188f, color, 1);
            Shaft(m, p + U * .166f, p + U * .193f, .204f, AgedGold, 16);
            m.Lens(p + U * .196f, U, .18f, SmokedAsh, 15);
            for (int k = 0; k < 3; k++)
            {
                var outwards = Quaternion.Euler(0, k * 120 + 15, 0) * X;
                m.Bar(p + outwards * .189f + U * .172f, p + U * .622f, .007f, Ink, 5);
            }
            IslandFerns(m, p + U * .19f, .65f + .07f * Mathf.Cos(j * 2), j, true);
        }
    }

    // The low retaining-wall planters and hanging herb pots share this curved,
    // two-sided frond profile with a raised midrib and a windward droop.
    static void IslandFerns(RoverMesh m, Vector3 p, float scale, int seed, bool hanging)
    {
        var cool = Coat(32, 87, 55, .018f, .364f);
        var lime = Coat(127, 163, 69, .01f, .347f);
        for (int j = 0; j < 14; j++)
        {
            float phase = j * 2.39996f + seed * 3.842f;
            float span = scale * (.32f + .157f * Mathf.Sin(phase * 3.11f));
            var outwards = V(Mathf.Cos(phase), 0, Mathf.Sin(phase));
            var lateral = Vector3.Cross(outwards, U);
            var light =
                j % 4 == 1 ? lime
                : j % 2 == 0 ? LeafLight
                : Leaf;
            float length = hanging
                ? (.45f + .13f * Mathf.Sin(phase * 1.3f))
                : (.51f + .32f * Mathf.Cos(phase * 4.41f));
            Vector3 Point(float t, float k)
            {
                float arch = hanging
                    ? .249f * Mathf.Sin(t * 3.14159f) - length * t * t * t
                    : length * t + .21f * Mathf.Sin(t * 3.14159f);
                float radius = hanging
                    ? span * (.31f + .61f * Mathf.Sin(t * 2.32f)) + .137f * t
                    : span * (.14f + .861f * t);
                float width = (.003f + .066f * Mathf.Sin(t * 3.14159f)) * scale;
                return p
                    + outwards * radius
                    + U * (scale * arch - width * .35f * Mathf.Abs(k))
                    + lateral * (width * k + scale * .03f * t);
            }
            for (int row = 0; row < 4; row++)
            {
                float a = row * .25f,
                    b = a + .25f;
                for (int k = -1; k < 1; k++)
                {
                    var p0 = Point(a, k);
                    var p1 = Point(a, k + 1);
                    var p2 = Point(b, k + 1);
                    var p3 = Point(b, k);
                    var normal = Vector3.Cross(p1 - p0, p3 - p0);
                    m.Face(p0, p1, p2, p3, normal, light);
                    m.Face(p0, p1, p2, p3, -normal, cool);
                }
            }
        }
    }
}
