using UnityEngine;

// Survey fitout on the existing rig. All parts are baked into the shared helmet and pack
// streams, with the same shading, shadow and depth passes as the pressure shell.
internal sealed partial class PelagosSurveySuit
{
    static void ServiceOptics(RoverMesh m, Vector4[] shell)
    {
        Vector3 back = Vector3.back;
        // Trace the actual lifted lip of the visor and the two returns of the shell.
        for (int k = 0; k < 2; k++)
        {
            for (int j = 0; j < 32; j++)
            {
                Vector3 sample(int i)
                {
                    float t = i / 16f - 1;
                    float brow = Mathf.Pow(Mathf.Abs(t), 1.7f);
                    return Section(
                        shell,
                        k == 0 ? .238f + .087f * brow : .591f - .07f * brow,
                        t * 77,
                        .8f,
                        .0208f
                    );
                }
                m.Bar(
                    sample(j),
                    sample(j + 1),
                    k == 0 ? .0046f : .0055f,
                    j < 2 || j >= 30 ? Enamel
                        : k == 0 ? Alloy
                        : Graphite,
                    6
                );
            }
        }
        for (int sign = -1; sign <= 1; sign += 2)
        {
            var x = Vector3.right * sign;
            var p = V(.167f * sign, .082f, -.061f);
            var front = V(.57f * sign, 0, -.82f).normalized;
            // Tilt-lock camera outriggers with an annular clamp and a recessed optic.
            m.Bar(p - x * .041f, p + x * .013f, .026f, Graphite, 16);
            p += x * .002f;
            m.Bar(p - front * .023f, p + front * .035f, .023f, Chalk, 18);
            m.Bar(p + front * .021f, p + front * .034f, .0244f, Enamel, 18);
            m.Bar(p + front * .034f, p + front * .040f, .020f, Rubber, 16);
            m.Lens(p + front * .041f, front, .014f, Alloy, 16);
            m.Lens(p + front * .042f, front, .009f, sign < 0 ? Instrument : Glazing, 16);
            var pivot = V(.195f * sign, .014f, .001f);
            for (int j = 0; j < 8; j++)
            {
                float a = j * .25f * Mathf.PI;
                var v = V(0, .028f * Mathf.Sin(a), .028f * Mathf.Cos(a));
                m.Bar(pivot + v, pivot + v + x * .0036f, .0032f, j == 1 ? Enamel : Alloy, 6);
            }
            // Crown seam, embossed service index and catches on the pressure seal.
            Loft(
                m,
                shell,
                Graphite,
                .8f,
                sign * 29 - 1.06f,
                sign * 29 + 1.06f,
                .0088f,
                .602f,
                .964f
            );
            Loft(m, shell, Enamel, .8f, sign * 32 - 1.73f, sign * 32 + 1.73f, .0088f, .619f, .912f);
            for (int j = 0; j < 4; j++)
                Loft(
                    m,
                    shell,
                    j == 3 ? Enamel : Rubber,
                    .8f,
                    sign * 46 - 3.1f,
                    sign * 46 + 3.1f,
                    .010f,
                    .63f + j * .021f,
                    .639f + j * .021f
                );
            var jaw = V(.097f * sign, -.065f, -.17f);
            var q = Quaternion.Euler(0, -sign * 34, 0);
            m.Box(jaw, V(.060f, .031f, .024f), Rubber, q);
            for (int j = -2; j < 3; j++)
            {
                Vector3 slot = jaw + q * V(j * .009f, 0, -.012f);
                m.Bar(slot - Vector3.up * .011f, slot + Vector3.up * .011f, .0026f, Mist, 6);
            }
        }
        var browCam = V(0, .157f, -.193f);
        m.Box(browCam, V(.076f, .024f, .023f), Rubber);
        m.Box(browCam + back * .012f, V(.059f, .014f, .004f), Graphite);
        m.Lens(browCam + back * .0144f, back, .0062f, Glazing, 12);
        for (int j = 0; j < 3; j++)
        {
            var stud = browCam + V(-.016f - j * .006f, 0, -.015f);
            m.Lens(stud, back, .00184f, j == 0 ? Instrument : Alloy, 7);
        }
    }

    static void ChestTelemetry(RoverMesh m)
    {
        Vector3 f = Vector3.back;
        var origin = V(0, -.027f, -.161f);
        m.Box(origin, V(.143f, .117f, .025f), Rubber);
        m.Box(origin + f * .012f, V(.131f, .102f, .009f), Alloy);
        m.Box(origin + V(0, .012f, -.019f), V(.113f, .063f, .008f), Graphite);
        m.Box(origin + V(-.016f, .012f, -.024f), V(.069f, .045f, .006f), Glazing);
        for (int j = 0; j < 6; j++)
        {
            float amount = .031f - .0027f * j;
            m.Box(
                origin + V(-.043f + .0093f * j, .012f, -.028f),
                V(.0052f, amount, .001f),
                j < 4 ? Instrument : Mist
            );
        }
        for (int j = -2; j <= 2; j++)
        {
            var key = origin + V(j * .021f, -.034f, -.019f);
            m.Bar(key, key + f * .008f, .0074f, Rubber, 10);
            m.Lens(key + f * .0088f, f, .0054f, j == 2 ? Enamel : Mist, 10);
        }
        for (int sign = -1; sign <= 1; sign += 2)
        {
            var anchor = V(sign * .116f, -.11f, -.145f);
            var catchPoint = V(sign * .144f, .032f, -.126f);
            Hose(m, anchor, V(sign * .138f, -.064f, -.187f), catchPoint, .0082f, Graphite, 8);
            m.Bar(anchor - f * .013f, anchor + f * .015f, .0143f, Enamel, 12);
            m.Lens(anchor + f * .016f, f, .0088f, Graphite, 9);
        }
    }
}
