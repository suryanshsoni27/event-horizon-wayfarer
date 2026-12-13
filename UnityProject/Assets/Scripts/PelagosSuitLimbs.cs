using UnityEngine;

internal sealed partial class PelagosSurveySuit
{
    // Neutral arm sockets point across the body in the bind pose. Turning the
    // fabric loops into that axis keeps the elbows and wrists free to deform.
    static void Arm(RoverMesh m, int side, bool upper)
    {
        float length = upper ? .225f : .218f;
        float girth = upper ? .084f : .069f;
        Vector3 Sleeve(float u, float t, float extra)
        {
            float a = u * 2 * Mathf.PI;
            float taper = upper
                ? Mathf.Lerp(.84f, 1.02f, Mathf.Sin(Mathf.PI * Mathf.Pow(t, .66f)))
                : Mathf.Lerp(1.05f, .76f, t);
            float fold =
                Mathf.Sin(t * Mathf.PI * 10 + .6f * Mathf.Sin(a * 2)) * Mathf.Sin(t * Mathf.PI);
            float r = girth * taper + fold * .0057f + extra;
            return V(side * (t * length - .017f), r * Mathf.Cos(a), -r * .94f * Mathf.Sin(a));
        }
        m.Surface(28, 22, (u, v) => Sleeve(u, v, 0), Canvas, side > 0, true);
        if (upper)
        {
            m.Surface(
                24,
                12,
                (u, v) =>
                {
                    float a = Mathf.Lerp(-1.9f, 1.91f, u);
                    float t = Mathf.Lerp(0, .85f - .23f * Mathf.Pow(2 * u - 1, 2), v);
                    var p = Sleeve(a / (2 * Mathf.PI), t, .009f + .014f * Mathf.Sin(v * Mathf.PI));
                    p.y += .008f * Mathf.Sin(v * Mathf.PI);
                    return p;
                },
                Mist,
                side > 0
            );
            m.Surface(
                16,
                4,
                (u, v) => Sleeve(Mathf.Lerp(-.20f, .20f, u), Mathf.Lerp(.52f, .60f, v), .027f),
                Enamel,
                side > 0
            );
        }
        else
        {
            m.Surface(
                24,
                9,
                (u, v) => Sleeve(Mathf.Lerp(-.31f, .31f, u), Mathf.Lerp(.11f, .75f, v), .011f),
                Chalk,
                side > 0
            );
            for (int j = 0; j < 3; j++)
            {
                float t = .78f + j * .061f;
                m.Surface(
                    26,
                    3,
                    (u, v) => Sleeve(u, t + v * .047f, .006f),
                    j == 1 ? Enamel : Graphite,
                    side > 0,
                    true
                );
            }
            if (side > 0)
            {
                m.Box(V(side * .093f, .082f, 0), V(.082f, .016f, .055f), Graphite);
                m.Box(V(side * .093f, .091f, 0), V(.062f, .004f, .036f), Glazing);
                for (int i = 0; i < 3; i++)
                    m.Box(
                        V(side * .084f, .094f, -.008f + i * .008f),
                        V(.028f - i * .005f, .002f, .003f),
                        Instrument
                    );
            }
        }
    }

    static void Thigh(RoverMesh m, int side)
    {
        Vector4[] leg =
        {
            R(-.342f, .062f, .069f),
            R(-.300f, .072f, .080f, -.005f),
            R(-.238f, .080f, .088f, -.009f),
            R(-.146f, .088f, .100f, -.004f),
            R(-.065f, .085f, .095f),
            R(-.022f, .071f, .080f),
        };
        m.Surface(
            28,
            20,
            (u, v) =>
            {
                float fold =
                    .0055f
                    * Mathf.Sin(v * 31.4f + 1.1f * Mathf.Sin(u * 12.57f))
                    * Mathf.Sin(v * Mathf.PI);
                return Section(leg, v, u * 360, .92f, fold);
            },
            Canvas,
            true,
            true
        );
        Loft(m, leg, Graphite, .92f, -180, 180, .004f, .60f, .66f);
        float mid = side * 82;
        Loft(m, leg, Mist, .87f, mid - 47, mid + 39, .009f, .24f, .73f);
        Loft(m, leg, Webbing, .86f, mid - 48, mid + 39, .012f, .58f, .65f);
    }

    static void Shin(RoverMesh m)
    {
        Vector4[] calf =
        {
            R(-.319f, .052f, .058f),
            R(-.277f, .061f, .069f),
            R(-0.218f, 0.071f, 0.081f, 0.005f),
            R(-.139f, .078f, .089f, .008f),
            R(-.064f, .072f, .077f),
            R(-.013f, .069f, .073f, -.005f),
            R(.023f, .059f, .058f),
        };
        m.Surface(
            28,
            22,
            (u, v) =>
                Section(
                    calf,
                    v,
                    u * 360,
                    .88f,
                    .006f * Mathf.Sin(v * 43 + Mathf.Sin(u * 6.28f)) * Mathf.Sin(v * Mathf.PI)
                ),
            Canvas,
            true,
            true
        );
        Loft(m, calf, Graphite, .87f, -65, 65, .009f, .26f, .84f);
        Loft(m, calf, Chalk, .84f, -53, 53, .014f, .33f, .76f);
        Loft(m, calf, Enamel, .87f, -180, 180, .006f, .17f, .235f);
        Loft(m, calf, Mist, .86f, -61, 61, .014f, .76f, .99f);
    }

    static void Boot(RoverMesh m)
    {
        Vector4[] shoe =
        {
            R(-.076f, .064f, .126f, -.037f),
            R(-.069f, .072f, .142f, -.039f),
            R(-.046f, .073f, .146f, -.042f),
            R(-.019f, .071f, .140f, -.041f),
            R(.008f, .071f, .116f, -.027f),
            R(.045f, .062f, .076f, -.004f),
            R(.061f, .054f, .060f),
        };
        Loft(m, shoe, Rubber, .56f);
        Loft(m, shoe, Graphite, .56f, -180, 180, .001f, .17f, .36f);
        Loft(m, shoe, Chalk, .65f, -71, 71, .004f, .41f, .77f);
        for (int i = 0; i < 6; i++)
        {
            float z = -.154f + i * .043f;
            m.Box(V(0, -.075f, z), V(.118f, .015f, .025f), Rubber);
        }
    }
}
