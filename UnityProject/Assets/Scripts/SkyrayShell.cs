using UnityEngine;
using F = RoverMesh.Finish;
using M = MotorPanels;

internal sealed partial class PelagosSurveySuit
{
    // Neutral sockets use metres, Y up and -Z forward. One indexed draw per joint.
    internal sealed partial class Tailor
    {
        static readonly F Deep = M.Coat(0x196275, 0.38f, 0.67f),
            Pearl = M.Coat(0xe4e5d9, 0.29f, 0.64f),
            AlloyEdge = M.Coat(0x7199a2, 0.64f, 0.69f),
            Bronze = M.Coat(0xe68b40, 0.58f, 0.61f),
            Ink = M.Coat(0x23353f, 0.28f, 0.46f),
            Lumen = M.Coat(0x4ef2ff, 0.09f, 0.49f, 0, 2.6f),
            Signal = M.Coat(0xff773b, 0.13f, 0.4f, 0, 1.4f),
            Russet = M.Coat(0xad4c27, 0.015f, 0.36f, 3),
            Denim = M.Coat(0x263340, 0.014f, 0.3f, 3),
            Cuff = M.Coat(0x5b3429, 0.035f, 0.32f, 3);

        static readonly Vector4[] yoke =
        {
            R(-0.227f, 0.17f, 0.146f, -0.041f),
            R(-0.172f, 0.174f, 0.143f, -0.024f),
            R(-0.099f, 0.181f, 0.143f, -0.013f),
            R(-0.005f, 0.196f, 0.146f, 0.005f),
            R(0.071f, 0.212f, 0.154f, 0.019f),
            R(0.147f, 0.219f, 0.155f, 0.029f),
            R(0.191f, 0.167f, 0.132f, 0.019f),
            R(0.217f, 0.096f, 0.088f),
        };

        // Concave cut line. Angle varies up the plate to break up the horizontal
        // profile rings. A rolled edge reflects a line of light at grazing angles.
        static void Inlay(
            RoverMesh m,
            Vector4[] profile,
            F coat,
            float mid,
            float sweep,
            float low,
            float high,
            float slope,
            float thickness,
            float lift = 0
        )
        {
            m.Surface(
                22,
                10,
                (u, v) =>
                {
                    float a = 2 * u - 1;
                    float chord = Mathf.Abs(a);
                    float roll = Mathf.Min(Mathf.Min(u, 1 - u), Mathf.Min(v, 1 - v));
                    return Section(
                        profile,
                        Mathf.Lerp(low, high, v) + slope * chord,
                        mid + sweep * a * (0.83f + 0.17f * v),
                        0.78f,
                        lift + 0.002f + thickness * Mathf.SmoothStep(0, 1, Mathf.Clamp01(roll * 11))
                    );
                },
                coat,
                true
            );
        }

        public Mesh Canopy()
        {
            var m = new RoverMesh();
            Vector4[] dome =
            {
                R(-0.104f, 0.088f, 0.104f, -0.011f),
                R(-0.078f, 0.114f, 0.138f, -0.021f),
                R(-0.034f, 0.14f, 0.158f, -0.019f),
                R(0.027f, 0.151f, 0.17f, -0.019f),
                R(0.085f, 0.153f, 0.177f, -0.016f),
                R(0.143f, 0.15f, 0.168f, -0.011f),
                R(0.185f, 0.127f, 0.148f),
                R(0.21f, 0.096f, 0.104f, 0.005f),
                R(0.225f, 0.054f, 0.063f, 0.01f),
                R(0.23f, 0.001f, 0.001f, 0.01f),
            };
            Loft(m, dome, Ink);
            Loft(m, dome, Deep, 0.8f, -180, 180, 0.005f, 0.51f, 1);
            Inlay(m, dome, Pearl, 180, 96, 0.22f, 0.85f, 0.052f, 0.013f);
            // A single iridescent diver's visor with an asymmetric brow channel.
            void Lens(float span, float bottom, float top, float offset, F finish)
            {
                m.Surface(
                    42,
                    12,
                    (u, v) =>
                    {
                        float a = 2 * u - 1,
                            b = a * a;
                        return Section(
                            dome,
                            Mathf.Lerp(bottom + 0.196f * b, top - 0.032f * b, v),
                            a * span,
                            0.73f,
                            offset + 0.02f * (1 - b) * Mathf.Sin(v * Mathf.PI)
                        );
                    },
                    finish,
                    true
                );
            }
            Lens(94, 0.116f, 0.61f, 0.009f, Bronze);
            Lens(92, 0.13f, 0.604f, 0.012f, Ink);
            Lens(88, 0.153f, 0.593f, 0.015f, Glazing);
            Inlay(m, dome, Pearl, 0, 37, 0.608f, 0.98f, 0.018f, 0.006f, 0.006f);
            Inlay(m, dome, Deep, 180, 42, 0.19f, 0.764f, 0.061f, 0.009f, 0.014f);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Bar(
                    V(s * 0.137f, 0.04f, 0.032f),
                    V(s * 0.175f, 0.04f, 0.032f),
                    0.055f,
                    AlloyEdge,
                    20
                );
                m.Lens(V(s * 0.176f, 0.04f, 0.032f), Vector3.right * s, 0.047f, Deep, 20);
                m.Lens(V(s * 0.177f, 0.04f, 0.032f), Vector3.right * s, 0.027f, Bronze, 20);
                m.Lens(V(s * 0.178f, 0.04f, 0.032f), Vector3.right * s, 0.019f, Ink, 20);
                Loft(
                    m,
                    dome,
                    Lumen,
                    0.78f,
                    180 + s * 23 - 19,
                    180 + s * 23 + 19,
                    0.032f,
                    0.397f,
                    0.427f
                );
                Loft(m, dome, Bronze, 0.78f, s * 153 - 5, s * 153 + 5, 0.032f, 0.46f, 0.687f);
                for (int j = 0; j < 3; j++)
                    Loft(
                        m,
                        dome,
                        AlloyEdge,
                        0.77f,
                        124 * s - 9,
                        124 * s + 9,
                        0.019f,
                        0.26f + j * 0.039f,
                        0.28f + j * 0.039f
                    );
            }
            return m.FinishMesh("Skyray / tidal canopy");
        }

        public Mesh Carapace()
        {
            var m = new RoverMesh();
            Loft(m, yoke, Ink);
            for (int j = 0; j < 3; j++)
            {
                float a = 0.018f + j * 0.108f;
                Inlay(m, yoke, Deep, 0, 79, a, a + 0.10f, 0.076f, 0.009f);
                Inlay(m, yoke, AlloyEdge, 180, 64, a, a + 0.087f, 0.054f, 0.005f);
            }
            Inlay(m, yoke, Deep, 0, 94, 0.324f, 0.805f, 0.116f, 0.019f);
            Inlay(m, yoke, Pearl, 0, 72, 0.512f, 0.77f, 0.115f, 0.022f, 0.009f);
            Inlay(m, yoke, Lumen, 0, 57, 0.465f, 0.49f, 0.136f, 0.01f, 0.014f);
            Inlay(m, yoke, Deep, 180, 88, 0.31f, 0.87f, 0.064f, 0.014f);
            Loft(m, yoke, Bronze, 0.78f, -180, 180, 0.006f, 0.92f, 0.97f);
            for (int s = -1; s <= 1; s += 2)
            {
                Inlay(m, yoke, Bronze, s * 65, 6, 0.37f, 0.895f, 0.018f, 0.012f, 0.024f);
                m.Bar(V(0, -0.204f, 0.155f), V(s * 0.179f, 0.035f, 0.178f), 0.027f, AlloyEdge, 8);
                m.Bar(
                    V(s * 0.037f, -0.193f, 0.158f),
                    V(s * 0.043f, 0.063f, 0.176f),
                    0.023f,
                    Deep,
                    8
                );
                Hose(
                    m,
                    V(s * 0.112f, -0.076f, 0.24f),
                    V(s * 0.037f, -0.145f, 0.256f),
                    V(s * 0.047f, 0.017f, 0.159f),
                    0.013f,
                    Bronze,
                    13
                );
            }
            for (int k = 0; k < 5; k++)
                m.Box(
                    V(0, 0.014f - k * 0.028f, 0.188f),
                    V(0.048f - 0.004f * k, 0.014f, 0.013f),
                    k == 4 ? Signal : Lumen
                );
            Vector4[] seal =
            {
                R(0.167f, 0.132f, 0.118f),
                R(0.196f, 0.138f, 0.125f),
                R(0.222f, 0.116f, 0.103f),
                R(0.249f, 0.095f, 0.094f),
            };
            Loft(m, seal, Ink);
            Loft(m, seal, AlloyEdge, 0.82f, -180, 180, 0.009f, 0.31f, 0.54f);
            Loft(m, seal, Bronze, 0.82f, -180, 180, 0.007f, 0.6f, 0.71f);
            for (int s = -1; s <= 1; s += 2)
            {
                for (int i = 0; i < 4; i++)
                {
                    float a = s * (32 + 6 * i);
                    Loft(m, yoke, Ink, 0.78f, a - 1.7f, a + 1.7f, 0.037f, 0.642f, 0.718f);
                }
                Loft(m, yoke, AlloyEdge, 0.78f, s * 20 - 1, s * 20 + 1, 0.034f, 0.58f, 0.809f);
            }
            return m.FinishMesh("Skyray / reverse chevron");
        }

        public Mesh Turbine()
        {
            var m = new RoverMesh();
            Vector4[] turbine =
            {
                R(-0.304f, 0.064f, 0.064f),
                R(-0.289f, 0.068f, 0.068f),
                R(-0.23f, 0.077f, 0.072f),
                R(-0.16f, 0.089f, 0.088f),
                R(-0.09f, 0.095f, 0.098f),
                R(0.046f, 0.083f, 0.085f),
                R(0.104f, 0.061f, 0.067f, -0.011f),
                R(0.124f, 0.05f, 0.05f, -0.018f),
            };
            Loft(m, turbine, Ink, 0.94f);
            Inlay(m, turbine, Deep, 180, 162, 0.265f, 0.949f, 0.049f, 0.012f);
            Inlay(m, turbine, Pearl, 180, 52, 0.49f, 0.861f, 0.072f, 0.013f, 0.01f);
            for (int k = 0; k < 3; k++)
                Loft(
                    m,
                    turbine,
                    k == 0 ? Bronze : AlloyEdge,
                    0.92f,
                    -180,
                    180,
                    0.004f,
                    0.012f + 0.09f * k,
                    0.056f + 0.09f * k
                );
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45;
                Loft(m, turbine, AlloyEdge, 0.88f, a - 17, a + 17, 0.019f, 0.27f, 0.42f);
            }
            Loft(m, turbine, Lumen, 0.84f, -180, 180, 0.016f, 0.447f, 0.474f);
            for (int j = 0; j < 4; j++)
                Loft(
                    m,
                    turbine,
                    j == 0 ? Bronze : Deep,
                    0.78f,
                    156,
                    204,
                    0.029f,
                    0.56f + j * 0.055f,
                    0.588f + j * 0.055f
                );
            m.Lens(V(0, -0.305f, 0), Vector3.down, 0.063f, AlloyEdge, 24);
            m.Lens(V(0, -0.306f, 0), Vector3.down, 0.049f, Lumen, 24);
            m.Lens(V(0, 0.124f, -0.018f), Vector3.up, 0.051f, Bronze, 20);
            m.Lens(V(0, 0.126f, -0.018f), Vector3.up, 0.044f, Ink, 20);
            for (int j = -2; j <= 2; j++)
                m.Bar(
                    V(-0.034f, 0.129f, j * 0.014f - 0.018f),
                    V(0.034f, 0.129f, j * 0.014f - 0.018f),
                    0.003f,
                    AlloyEdge
                );
            return m.FinishMesh("Skyray / twin nacelle");
        }

        public Mesh Vane(int s)
        {
            var m = new RoverMesh();
            // Offset spar pivots aft of the shoulder and folds against the turbine.
            Vector3[] perimeter =
            {
                V(0, 0, 0),
                V(0.032f * s, 0.022f, 0.018f),
                V(0.086f * s, -0.111f, 0.057f),
                V(0.102f * s, -0.397f, 0.102f),
                V(0.076f * s, -0.382f, 0.091f),
                V(-0.018f * s, -0.156f, 0.026f),
            };
            var offset = Vector3.forward * 0.022f;
            for (int i = 0; i < 6; i++)
            {
                var a = perimeter[i];
                var b = perimeter[(i + 1) % 6];
                m.Face(
                    a,
                    b,
                    b + offset,
                    a + offset,
                    Vector3.Cross(offset, b - a) * s,
                    i == 2 ? Bronze : Ink
                );
            }
            for (int i = 0; i < 2; i++)
            {
                var o = offset * i;
                var n = i == 0 ? Vector3.back : Vector3.forward;
                m.Face(
                    perimeter[0] + o,
                    perimeter[1] + o,
                    perimeter[2] + o,
                    perimeter[5] + o,
                    n,
                    Pearl
                );
                m.Face(
                    perimeter[2] + o,
                    perimeter[3] + o,
                    perimeter[4] + o,
                    perimeter[5] + o,
                    n,
                    Deep
                );
            }
            m.Bar(perimeter[2] + offset, perimeter[3] + offset, 0.006f, Lumen);
            m.Bar(perimeter[5] + offset, perimeter[4] + offset, 0.007f, AlloyEdge);
            return m.FinishMesh("Skyray / split tail");
        }
    }
}
