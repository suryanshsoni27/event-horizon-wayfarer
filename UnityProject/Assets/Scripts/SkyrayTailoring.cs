using UnityEngine;

internal sealed partial class PelagosSurveySuit
{
    internal sealed partial class Tailor
    {
        public Mesh Jacket()
        {
            var m = new RoverMesh();
            m.Surface(
                40,
                27,
                (u, v) =>
                    Section(
                        yoke,
                        v,
                        u * 360,
                        0.8f,
                        0.01f + 0.004f * Mathf.Sin(v * 32 + 1.5f * Mathf.Sin(u * 12.56f)) * (1 - v)
                    ),
                Russet,
                true,
                true
            );
            Inlay(m, yoke, Cuff, 180, 103, 0.487f, 0.87f, 0.092f, 0.009f, 0.011f);
            Inlay(m, yoke, Webbing, 180, 89, 0.508f, 0.539f, 0.085f, 0.012f, 0.012f);
            Loft(m, yoke, Cuff, 0.8f, -180, 180, 0.014f, 0, 0.098f);
            Vector4[] collar =
            {
                R(0.156f, 0.155f, 0.142f, 0.028f),
                R(0.215f, 0.124f, 0.116f, 0.019f),
                R(0.253f, 0.133f, 0.121f, 0.018f),
            };
            Loft(m, collar, Russet, 0.95f, 23, 337, 0.012f);
            Loft(m, collar, Cuff, 0.95f, 23, 337, 0.013f, 0.9f);
            for (int s = -1; s <= 1; s += 2)
            {
                Inlay(m, yoke, Cuff, s * 35, 30, 0.586f, 0.82f, 0.046f, 0.012f, 0.008f);
                Inlay(m, yoke, Russet, s * 28, 17, 0.318f, 0.54f, 0.017f, 0.008f, 0.009f);
                Inlay(m, yoke, Webbing, s * 28, 18, 0.49f, 0.54f, 0.024f, 0.012f, 0.014f);
                Loft(m, yoke, Cuff, 0.8f, s * 3 - 2, s * 3 + 2, 0.016f, 0, 0.913f);
            }
            Loft(m, yoke, Alloy, 0.8f, -1, 1, 0.019f, 0, 0.91f);
            m.Box(V(0, 0.151f, -0.149f), V(0.012f, 0.032f, 0.009f), Bronze);
            m.Box(V(0.08f, 0.081f, -0.161f), V(0.061f, 0.033f, 0.014f), Ink);
            m.Box(V(0.08f, 0.081f, -0.169f), V(0.045f, 0.007f, 0.003f), Lumen);
            return m.FinishMesh("Quay / waxed storm jacket");
        }

        public Mesh Waist(bool shell)
        {
            var m = new RoverMesh();
            Vector4[] band =
            {
                R(-0.044f, 0.153f, 0.109f),
                R(0.014f, 0.17f, 0.124f),
                R(0.073f, 0.169f, 0.12f),
                R(0.162f, 0.153f, 0.117f),
            };
            Loft(m, band, shell ? Ink : Denim);
            Loft(m, band, shell ? AlloyEdge : Cuff, 0.78f, -180, 180, 0.005f, 0.3f, 0.61f);
            for (int s = -1; s <= 1; s += 2)
            {
                Inlay(m, band, shell ? Deep : Denim, s * 85, 43, 0.03f, 0.64f, 0.093f, 0.014f);
                Inlay(
                    m,
                    band,
                    shell ? Bronze : Webbing,
                    s * 121,
                    6,
                    0.21f,
                    0.62f,
                    0,
                    0.009f,
                    0.015f
                );
            }
            m.Box(V(0, 0.034f, -0.129f), V(0.086f, 0.055f, 0.016f), Ink);
            m.Box(V(0, 0.034f, -0.141f), V(0.068f, 0.024f, 0.009f), shell ? Lumen : Bronze);
            return m.FinishMesh("Quay / utility belt");
        }

        public Mesh Sleeve(int s, bool upper, bool shell)
        {
            var m = new RoverMesh();
            Vector3 Point(float u, float v, float extra)
            {
                float t = u * 2 * Mathf.PI;
                float r = upper
                    ? 0.084f + 0.009f * Mathf.Sin(v * Mathf.PI)
                    : Mathf.Lerp(0.078f, 0.053f, v);
                if (!shell)
                    r += 0.002f * Mathf.Sin(v * 29 + 1.4f * Mathf.Sin(t));
                return V(
                    s * (v * 0.253f - 0.021f),
                    (r + extra) * Mathf.Cos(t),
                    -(r + extra) * Mathf.Sin(t)
                );
            }
            m.Surface(24, 18, (u, v) => Point(u, v, 0), shell ? Ink : Russet, s > 0, true);
            if (shell)
            {
                m.Surface(
                    26,
                    12,
                    (u, v) =>
                    {
                        float a = (2 * u - 1);
                        float t = Mathf.Lerp(upper ? -0.041f : 0.1f, 0.92f - 0.23f * a * a, v);
                        var p = Point(a * 0.289f, t, 0.009f + 0.013f * Mathf.Sin(Mathf.PI * v));
                        if (upper)
                            p.x -= s * 0.024f * (1 - v);
                        return p;
                    },
                    upper ? Pearl : Deep,
                    s > 0
                );
                m.Surface(
                    16,
                    3,
                    (u, v) => Point(Mathf.Lerp(-0.16f, 0.16f, u), 0.426f + v * 0.056f, 0.024f),
                    upper ? Deep : Lumen,
                    s > 0
                );
                if (!upper)
                {
                    m.Bar(
                        V(s * 0.125f, 0.061f, 0.014f),
                        V(s * 0.214f, 0.048f, 0.014f),
                        0.027f,
                        AlloyEdge,
                        12
                    );
                    m.Lens(V(s * 0.215f, 0.048f, 0.014f), Vector3.right * s, 0.02f, Lumen, 12);
                }
            }
            m.Surface(
                26,
                4,
                (u, v) => Point(u, 0.791f + v * 0.146f, 0.006f),
                shell ? Bronze : Cuff,
                s > 0,
                true
            );
            if (shell && upper)
            {
                for (int z = 0; z < 3; z++)
                {
                    m.Surface(
                        12,
                        3,
                        (u, v) =>
                            Point(
                                Mathf.Lerp(-0.095f, 0.095f, u),
                                0.498f + v * 0.024f + 0.061f * z,
                                0.025f
                            ),
                        z == 1 ? Bronze : Deep,
                        s > 0
                    );
                }
            }
            if (!shell && upper)
                m.Surface(
                    16,
                    4,
                    (u, v) => Point(Mathf.Lerp(-0.21f, 0.21f, u), 0.325f + v * 0.121f, 0.007f),
                    Webbing,
                    s > 0
                );
            return m.FinishMesh(shell ? "Skyray / vambrace" : "Quay / rolled sleeve");
        }

        public Mesh Trousers(int s, bool upper, bool shell)
        {
            var m = new RoverMesh();
            var profile = upper
                ? new[]
                {
                    R(-0.41f, 0.069f, 0.08f),
                    R(-0.323f, 0.072f, 0.079f),
                    R(-0.226f, 0.083f, 0.095f, -0.008f),
                    R(-0.125f, 0.091f, 0.104f, -0.004f),
                    R(-0.052f, 0.092f, 0.096f),
                    R(-0.008f, 0.081f, 0.087f),
                }
                : new[]
                {
                    R(-0.426f, 0.057f, 0.066f),
                    R(-0.316f, 0.068f, 0.075f),
                    R(-0.15f, 0.077f, 0.084f, 0.006f),
                    R(-0.058f, 0.069f, 0.076f),
                    R(0.016f, 0.063f, 0.069f),
                };
            m.Surface(
                26,
                18,
                (u, v) =>
                    Section(
                        profile,
                        v,
                        u * 360,
                        0.89f,
                        shell ? 0 : 0.004f * Mathf.Sin(v * 32 + Mathf.Sin(6.28f * u) * 2)
                    ),
                shell ? Ink : Denim,
                true,
                true
            );
            if (shell)
            {
                Inlay(m, profile, Deep, 0, 84, 0.021f, 0.801f, 0.058f, 0.008f);
                Inlay(
                    m,
                    profile,
                    upper ? Pearl : AlloyEdge,
                    s * 80,
                    52,
                    0.26f,
                    0.804f,
                    0.077f,
                    0.013f,
                    0.007f
                );
                Inlay(
                    m,
                    profile,
                    Pearl,
                    0,
                    60,
                    upper ? 0 : 0.69f,
                    upper ? 0.23f : 0.988f,
                    0,
                    0.008f,
                    0.006f
                );
                Inlay(m, profile, Deep, 180, 47, 0.18f, 0.836f, 0.062f, 0.013f);
                Loft(m, profile, upper ? Bronze : Lumen, 0.83f, 157, 203, 0.016f, 0.35f, 0.418f);
            }
            else if (upper)
            {
                Inlay(m, profile, Denim, s * 90, 43, 0.25f, 0.69f, 0.055f, 0.017f, 0.002f);
                Inlay(m, profile, Cuff, s * 90, 46, 0.62f, 0.71f, 0.031f, 0.013f, 0.011f);
            }
            else
                Loft(m, profile, Cuff, 0.86f, -180, 180, 0.006f, 0.09f, 0.22f);
            return m.FinishMesh(shell ? "Skyray / articulated plate" : "Quay / work denim");
        }

        public Mesh Sole(bool shell)
        {
            var m = new RoverMesh();
            Vector4[] shoe =
            {
                R(-0.076f, 0.069f, 0.133f, -0.043f),
                R(-0.057f, 0.074f, 0.146f, -0.043f),
                R(-0.019f, 0.072f, 0.141f, -0.042f),
                R(0.008f, 0.071f, 0.119f, -0.027f),
                R(0.106f, 0.07f, 0.082f),
            };
            Loft(m, shoe, Ink, 0.58f);
            Loft(m, shoe, shell ? Deep : Cuff, 0.58f, -180, 180, 0.004f, 0.38f);
            Loft(m, shoe, shell ? Pearl : Webbing, 0.58f, -68, 68, 0.006f, 0.402f, 0.69f);
            Loft(m, shoe, shell ? Bronze : Denim, 0.64f, -180, 180, 0.007f, 0.83f, 0.915f);
            for (int j = 0; j < 4; j++)
            {
                float z = -0.143f + j * 0.078f;
                m.Box(V(0, -0.077f, z), V(0.101f, 0.014f, 0.038f), Ink);
                Loft(
                    m,
                    shoe,
                    shell ? AlloyEdge : Cuff,
                    0.64f,
                    -38,
                    38,
                    0.008f,
                    0.59f + j * 0.05f,
                    0.612f + j * 0.05f
                );
            }
            m.Lens(V(0, -0.076f, 0), Vector3.down, 0.055f, AlloyEdge, 18);
            m.Lens(V(0, -0.077f, 0), Vector3.down, 0.043f, shell ? Lumen : Ink, 18);
            return m.FinishMesh("Quay / ankle boot");
        }
    }
}
