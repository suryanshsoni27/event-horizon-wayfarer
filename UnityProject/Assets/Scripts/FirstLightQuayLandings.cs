using UnityEngine;
using F = RoverMesh.Finish;

public sealed partial class FirstLightQuay
{
    // North Pier leaves the full centre lane and the route from the auction to
    // the relief tent clear. Wires terminate on the two corner rail standards.
    void Landings(Front f)
    {
        var m = new RoverMesh();
        var paper = new RoverMesh();
        var copper = Coat(162, 86, 53, .59f, .49f);
        var red = Coat(148, 58, 44, .066f, .34f, 3);
        var yellow = Coat(234, 175, 64, .016f, .36f, 3);
        var green = Coat(22, 88, 86, .06f, .36f, 3);
        var cord = Coat(79, 56, 38, .12f, .31f);
        var lights = Coat(250, 202, 120, .04f, .34f, 0, .92f);

        // Hundreds of kilos of catch hang from this iron-and-copper ceiling truss.
        foreach (float depth in new[] { -.5f, -4.21f, -7.21f })
        {
            f.Box(m, 0, 3.675f, depth, 11.24f, .184f, .163f, BlueStone);
            f.Box(m, 0, 3.59f, depth, 11.26f, .037f, .186f, AgedGold);
            for (int side = -1; side <= 1; side += 2)
                m.Bar(
                    f.At(5.415f * side, 2.86f, depth),
                    f.At(4.57f * side, 3.72f, depth),
                    .061f,
                    BlueStone,
                    8
                );
            for (int j = 0; j < 9; j++)
            {
                float x = -4.88f + j * 1.22f;
                float e = Mathf.Sqrt(1f - (x * x) / (5.82f * 5.82f));
                var hanger = f.At(x, 3.70f, depth);
                m.Bar(hanger, hanger + U * (.12f + 1.683f * e), .034f, copper, 6);
            }
        }
        for (int side = -1; side <= 1; side += 2)
        {
            var foot = f.At(7.08f * side, 0, 6.31f);
            Shaft(m, foot, foot + U * 5.45f, .054f, BlueStone, 9);
            Shaft(m, foot + U * 5.31f, foot + U * 5.455f, .083f, AgedGold, 10);
            Shaft(m, foot, foot + U * .56f, .108f, copper, 8);
            Block(foot + U * 1.73f, V(.187f, 3.51f, .187f));
            m.Oval(foot + U * 5.496f, V(.155f, .201f, .155f), lights);
            m.Bar(foot + U * 5.32f, f.At(side * 5.46f, 3.79f, 0), .016f, Iron, 6);
            var support = f.At(5.47f * side, 0, 0);
            // Port and starboard mooring markers on the iron columns.
            for (int j = 0; j < 3; j++)
                Shaft(
                    m,
                    support + U * (.51f + .291f * j),
                    support + U * (.66f + .291f * j),
                    0.132f,
                    j == 1 ? Cloth
                        : side == 1 ? red
                        : green,
                    10
                );
        }

        // Sag and twist are baked into individual two-sided pennants. Their
        // uneven hems and trim break up the large opening toward the harbor.
        for (int run = 0; run < 2; run++)
        {
            Vector3 Line(float t)
            {
                float s = t * 2 - 1;
                return f.At(
                    (run == 0 ? 7.08f : 5.47f) * s,
                    (run == 0 ? 5.30f : 3.44f) - (run == 0 ? .767f : .451f) * (1 - s * s),
                    (run == 0 ? 6.30f : .01f) + .165f * Mathf.Sin(t * 3.14159f)
                );
            }
            int n = run == 0 ? 22 : 17;
            for (int i = 0; i < n; i++)
            {
                float t = (i + .5f) / n;
                m.Bar(Line((float)i / n), Line((i + 1f) / n), .013f, cord, 5);
                var hook = Line(t);
                if (run == 1 || i % 3 == 1)
                {
                    var lamp = hook - U * (.172f + .041f * Mathf.Sin(i * 4.62f));
                    m.Bar(hook, lamp, .012f, Ink, 5);
                    Shaft(m, lamp - U * .029f, lamp + U * .039f, .042f, copper, 7);
                    m.Oval(lamp - U * .082f, V(.136f, .16f, .136f), lights);
                    continue;
                }
                var color =
                    i % 4 == 0 ? green
                    : i % 4 == 1 ? Cloth
                    : i % 4 == 2 ? red
                    : yellow;
                var corner =
                    hook
                    + f.face * (.11f + .074f * Mathf.Sin(i))
                    - U * (.499f + .156f * Mathf.Sin(i * 4.21f));
                var a = Line(t - .016f);
                var b = Line(t + .016f);
                var c = corner + f.across * .052f;
                var d = corner - f.across * .052f;
                m.Face(a, b, c, d, f.face, color);
                m.Face(a, b, c, d, -f.face, color);
            }
        }

        for (int j = 0; j < 4; j++)
        {
            float x = -4.28f + j * 2.89f;
            var trim = j % 2 == 1 ? red : green;
            var name = f.At(x, 2.58f, -4.14f);
            EnamelPlate(m, paper, name, f.face, 1.47f, j % 2 == 0 ? 6 : 7, .18f);
            for (int side = -1; side <= 1; side += 2)
            {
                var suspension = name + f.across * (side * .54f);
                m.Bar(suspension + U * .37f, suspension + U * 1.08f, .014f, Brass, 7);
                // Four-piece drip pans with narrow drain channels.
                f.Box(m, x + side * 1.236f, 1.058f, -5.09f, .036f, .11f, 1.038f, Chrome);
                f.Box(m, x, 1.033f, -5.10f + side * .524f, 2.504f, .066f, .036f, Chrome);
                for (int row = 0; row < 9; row++)
                    f.Box(
                        m,
                        x + (row * .133f + .10f) * side,
                        .456f,
                        -4.58f,
                        .038f,
                        .739f,
                        .053f,
                        trim
                    );
            }
            f.Box(m, x, .85f, -4.54f, 2.49f, .058f, .065f, AgedGold);
            f.Box(m, x, .097f, -4.55f, 2.47f, .102f, .06f, Ink);
            EnamelPlate(m, paper, f.At(x, .463f, -4.522f), f.face, .88f, j % 2 == 0 ? 6 : 7);
            var scale = f.At(x + 1.012f, 1.002f, -5.36f);
            m.Bar(scale, scale + U * .616f, .023f, Iron, 8);
            var dial = scale + U * .681f;
            Shaft(m, dial - f.face * .055f, dial + f.face * .059f, .201f, copper, 20);
            m.Lens(dial + f.face * .061f, f.face, .178f, Cloth, 20);
            for (int tick = 0; tick < 10; tick++)
            {
                var ray = Quaternion.AngleAxis(-133 + tick * 29, f.face) * U;
                m.Bar(
                    dial + ray * .152f + f.face * .067f,
                    dial + ray * .132f + f.face * .067f,
                    .008f,
                    Iron,
                    5
                );
            }
            var hand = Quaternion.AngleAxis(j * 47 - 66, f.face) * U;
            m.Bar(dial + f.face * .077f, dial + hand * .112f + f.face * .075f, .009f, Coral, 6);
            m.Lens(dial + f.face * .088f, f.face, .017f, Brass, 8);
            f.Box(m, x + 1.01f, 1.065f, -4.91f, .334f, .125f, .421f, Iron);
            m.Lens(f.At(x + 1.01f, 1.132f, -4.91f), U, .181f, Chrome, 16);
            // Net storage rack at the back of the hall, behind the existing worker.
            f.Box(m, x, 1.633f, -7.127f, 2.63f, .103f, .511f, OldTeak);
            f.Box(m, x, .86f, -7.327f, 2.61f, 1.46f, .09f, SmokedAsh);
            for (int k = 0; k < 5; k++)
            {
                float h = 1.691f;
                var floatPos = f.At(x - .79f + .405f * k, h, -7.051f);
                m.Turned(
                    floatPos,
                    new[]
                    {
                        new Vector2(.119f, 0),
                        new Vector2(.153f, .063f),
                        new Vector2(.154f, .301f),
                        new Vector2(.071f, .385f),
                        new Vector2(.057f, .452f),
                        new Vector2(.001f, .457f),
                    },
                    10,
                    (k + j) % 3 == 0 ? yellow : trim
                );
                m.Bar(floatPos + U * .098f, floatPos + U * .182f, .157f, Cloth, 10);
            }
            for (int k = 0; k < 5; k++)
            {
                float phase = j * 2.33f + k * 1.221f;
                float place = x - .882f + .391f * k;
                var catchPos = f.At(place, 1.107f, -5.083f + .084f * Mathf.Sin(phase));
                Glassfin(
                    m,
                    catchPos,
                    Quaternion.Euler(0, Mathf.Sin(phase) * 13 + (k % 2) * 180, 0),
                    .82f + .15f * Mathf.Cos(phase),
                    j % 2 == 0
                );
                if (k < 4)
                    f.Box(m, place + .192f, 1.042f, -5.087f, .019f, .078f, 1, Chrome);
            }
            // Arch braces and a guarded, downward-facing light above every stall.
            RoasterLamp(m, f.At(x, 3.71f, -5.76f), .46f, copper);
        }
        Render(m, Root, "North Pier / glassfin auction, instruments, day marks and loft trusses");
        PrintHouseArt(paper, "North Pier / fishermen's auction cards");
        Lamp(f.At(0, 2.91f, -5.28f), new Color(1, .81f, .55f), 6.47f, 2.29f);
    }

    static void Glassfin(RoverMesh m, Vector3 center, Quaternion q, float size, bool silver)
    {
        var skin = silver ? Coat(62, 136, 154, .29f, .59f) : Coat(205, 111, 49, .21f, .47f);
        var fin = silver ? Celadon : Coral;
        Vector3 At(float x, float y, float z) => center + q * V(x, y, z) * size;
        Vector2 Slice(float r, float t) => new Vector2(r, t * size);
        m.Turned(
            center,
            new[]
            {
                Slice(.004f, -.291f),
                Slice(.073f, -.221f),
                Slice(.097f, -.128f),
                Slice(.107f, -.016f),
                Slice(.082f, .139f),
                Slice(.049f, .196f),
                Slice(.019f, .304f),
            },
            10,
            skin,
            q * Quaternion.Euler(90, 0, 0)
        );
        for (int side = -1; side <= 1; side += 2)
        {
            var tip = At(side * .129f, .008f, .449f);
            var root = At(0, .01f, .291f);
            m.Face(root, At(.031f * side, 0, .266f), tip, At(0, 0, .385f), U, fin);
            var flank = At(.092f * side, .058f, -.017f);
            m.Face(
                flank,
                At(.128f * side, .027f, .051f),
                At(.176f * side, .04f, .113f),
                At(.091f * side, .051f, .092f),
                U,
                fin
            );
            var eye = At(.04f * side, .066f, -.228f);
            m.Lens(eye, U, .022f, Brass, 8);
            m.Lens(eye + U * .001f, U, .013f, Ink, 8);
        }
    }
}
