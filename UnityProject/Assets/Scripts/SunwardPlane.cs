using UnityEngine;
using F = RoverMesh.Finish;
using M = MotorPanels;

// Petrel. The same folding-wing airframe docks with the accelerator and returns
// to flight when the last stage falls away. +Z is forward in the aerodynamic frame.
internal static class SunwardPlane
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static Vector4 Station(float z, float width, float bottom, float crown) =>
        new Vector4(width, bottom, crown, z);

    static readonly F pearl = M.Coat(0xdadace, 0.36f, 0.64f),
        black = M.Coat(0x101f2c, 0.41f, 0.51f),
        ocean = M.Coat(0x125169, 0.6f, 0.75f),
        copper = M.Coat(0xd57035, 0.58f, 0.58f),
        seal = M.Coat(0x40474a, 0.82f, 0.57f),
        visor = M.Coat(0x0b2938, 0.66f, 0.94f),
        ice = M.Coat(0x69dfff, 0.2f, 0.61f, 0, 2.7f);
    static readonly Vector3 up = Vector3.up,
        back = Vector3.back;

    static Vector2 R(float r, float h) => new Vector2(r, h);

    public static Mesh Body()
    {
        var b = new RoverMesh();
        b.Shell(
            new[]
            {
                Station(-4.72f, 0.64f, -0.25f, 0.09f),
                Station(-3.91f, 1.47f, -0.5f, 0.58f),
                Station(-2.44f, 1.5f, -0.63f, 0.76f),
                Station(-1.02f, 1.4f, -0.7f, 0.81f),
                Station(0.86f, 1.18f, -0.64f, 0.75f),
                Station(2.79f, 0.875f, -0.49f, 0.45f),
                Station(4.95f, 0.4f, -0.25f, 0.13f),
                Station(6.44f, 0.055f, -0.133f, -0.05f),
            },
            pearl,
            0.42f
        );
        b.Shell(
            new[]
            {
                Station(-3.45f, 0.58f, 0.53f, 0.56f),
                Station(-1.28f, 0.654f, 0.66f, 1),
                Station(0.56f, 0.7f, 0.55f, 1.37f),
                Station(1.27f, 0.67f, 0.56f, 1.36f),
                Station(2.53f, 0.51f, 0.38f, 0.795f),
                Station(3.76f, 0.23f, 0.194f, 0.25f),
            },
            ocean,
            0.42f
        );
        b.Surface(
            20,
            20,
            (u, t) =>
            {
                float angle = (u - 0.5f) * Mathf.PI;
                float arc = Mathf.Pow(Mathf.Max(0, Mathf.Sin(t * Mathf.PI)), 0.56f);
                return V(
                    0.78f * arc * Mathf.Sin(angle),
                    0.795f - t * 0.41f + 0.89f * arc * Mathf.Cos(angle),
                    -0.77f + 4.47f * t
                );
            },
            visor,
            true
        );
        for (int j = 0; j <= 1; j++)
        {
            float t = 0.21f + 0.34f * j;
            float a = Mathf.Pow(Mathf.Sin(t * Mathf.PI), 0.56f);
            Vector3 Rim(float r) =>
                V(
                    0.80f * a * Mathf.Sin(r),
                    0.795f - t * 0.41f + 0.9f * a * Mathf.Cos(r),
                    -0.77f + 4.47f * t
                );
            for (int k = -6; k < 6; k++)
                b.Bar(Rim(k * 0.25f), Rim((k + 1) * 0.25f), 0.033f, seal, 6);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            var centre = V(s * 1.45f, -0.026f, -4.14f);
            var axle = Quaternion.Euler(90, 0, 0);
            b.Turned(
                centre,
                new[]
                {
                    R(0.48f, 0),
                    R(0.62f, 0.21f),
                    R(0.71f, 1.08f),
                    R(0.67f, 3.2f),
                    R(0.585f, 4.12f),
                    R(0.38f, 5.73f),
                    R(0.32f, 5.92f),
                    R(0.227f, 5.77f),
                },
                24,
                ocean,
                axle
            );
            b.Lens(centre + Vector3.forward * 5.73f, Vector3.forward, 0.31f, black, 20);
            for (int i = 0; i < 6; i++)
            {
                float t = i * 0.143f;
                float r = 0.552f + 0.15f * t;
                b.Turned(
                    centre,
                    new[]
                    {
                        R(r - 0.071f, t - 0.13f),
                        R(r, t - 0.12f),
                        R(r + 0.014f, t - 0.026f),
                        R(r - 0.03f, t),
                    },
                    24,
                    i == 4 ? copper : seal,
                    axle
                );
            }
            b.Lens(centre + back * 0.128f, back, 0.505f, black, 24);
            b.Lens(centre + back * 0.14f, back, 0.345f, ice, 24);
            for (int k = -2; k < 3; k++)
            {
                var p = centre + V(k * 0.11f, 0, -0.147f);
                b.Bar(p - up * 0.32f, p + up * 0.32f, 0.018f, seal);
            }
            for (int j = 0; j < 10; j++)
            {
                var p = centre + V(0, 0.682f, 1.02f + 0.126f * j);
                b.Box(
                    p,
                    V(0.42f, 0.059f, 0.082f),
                    j == 2 ? copper : seal,
                    Quaternion.Euler(14, 0, 0)
                );
            }
            var pivot = V(s * 1.362f, 0.47f, -3.89f);
            var a = pivot;
            var p1 = pivot + V(s * 1.06f, 1.87f, -0.44f);
            var p2 = p1 + V(0, 0, 0.79f);
            var tail = pivot + V(0, 0, 2.73f);
            var lip = V(s * 0.085f, -0.018f, 0);
            b.Face(a, p1, p2, tail, -lip, pearl);
            b.Face(a + lip, p1 + lip, p2 + lip, tail + lip, lip, ocean);
            b.Face(a, a + lip, p1 + lip, p1, back, copper);
            b.Face(tail, tail + lip, p2 + lip, p2, up, seal);
            b.Bar(p1, p2, 0.081f, copper, 8);
            b.Bar(p1, p1 + Vector3.forward * 0.24f, 0.089f, s < 0 ? M.Run : ice);
            b.Bar(
                centre + V(s * 0.2f, 0.55f, 0.96f),
                centre + V(s * 0.21f, 0.55f, 3.35f),
                0.029f,
                pearl
            );
            b.Bar(V(s * 0.59f, 0.326f, 3.42f), V(s * 0.203f, 0.062f, 5.68f), 0.045f, copper);
        }
        // Split dorsal airbrakes with a flush service spine and cooling slots.
        // Match the slope of the aft fuselage instead of floating decals over it.
        Vector3 Skin(float x, float t, float lift = 0) =>
            V(x, 0.58f + 0.18f * t + lift, -3.91f + 1.47f * t);
        for (int s = -1; s <= 1; s += 2)
        {
            var a = Skin(0.118f * s, 0.03f, 0.018f);
            var h = Skin(0.844f * s, 0.03f, 0.018f);
            var c = Skin(0.861f * s, 1, 0.019f);
            var d = Skin(0.599f * s, 1, 0.019f);
            b.Face(a, h, c, d, up, seal);
            b.Bar(a, d, 0.027f, copper);
            b.Bar(h, c, 0.021f, black);
            for (int j = 0; j < 8; j++)
            {
                float t = 0.093f + j * 0.109f;
                b.Bar(
                    Skin(s * (0.207f + 0.48f * t), t, 0.036f),
                    Skin(0.79f * s, t, 0.036f),
                    0.038f,
                    j == 0 ? M.Signal : M.Carbon,
                    6
                );
            }
            var duct = V(0.817f * s, 0.752f, -2.39f);
            b.Bar(duct, duct + V(-s * 0.056f, 0.065f, 1.39f), 0.043f, seal, 8);
            for (int k = 0; k < 3; k++)
            {
                var led = V(s * (0.21f + k * 0.135f), 0.338f, -4.34f);
                b.Bar(led, led + V(0, 0.085f, 0.142f), 0.034f, k == 0 ? ice : seal);
            }
            b.Bar(V(0.586f * s, 0.717f, 1.094f), V(0.399f * s, 0.458f, 2.866f), 0.043f, copper);
            b.Bar(V(0.397f * s, 0.46f, 2.862f), V(0.199f * s, 0.161f, 4.93f), 0.028f, ocean);
        }
        b.Bar(Skin(0, 0.12f, 0.065f), Skin(0, 0.74f, 0.065f), 0.112f, black);
        b.Lens(Skin(0, 0.2f, 0.176f), up, 0.071f, ice, 16);
        b.Box(V(0, 0.004f, -4.728f), V(1.12f, 0.14f, 0.077f), black);
        b.Box(V(0, 0.004f, -4.778f), V(0.88f, 0.042f, 0.044f), M.Signal);
        return b.FinishMesh("Petrel / hypersonic courier");
    }

    public static Mesh Wing(int s)
    {
        var m = new RoverMesh();
        Vector3 Foil(float t, float u, float high)
        {
            float span = 1 + 4.71f * t;
            float leading = 2.14f - 4.15f * t;
            return V(
                s * span,
                0.096f
                    + 0.115f * t
                    + high * (0.035f + 0.126f * (1 - t)) * (1 + 0.35f * Mathf.Sin(u * Mathf.PI)),
                leading - u * (5.68f - 4.64f * t)
            );
        }
        var panels = new[] { 0, 0.15f, 0.54f, 0.565f, 0.8f, 0.855f, 0.925f, 1 };
        var chords = new[] { 0, 0.061f, 0.31f, 0.64f, 0.77f, 0.808f, 1 };
        for (int j = 0; j < panels.Length - 1; j++)
        {
            float l = panels[j],
                r = panels[j + 1];
            for (int k = 0; k < chords.Length - 1; k++)
            {
                float a = chords[k],
                    b = chords[k + 1];
                F coat =
                    j == 4 ? copper
                    : k == 0 || k == 4 || j == 2 ? seal
                    : j == 6 || k == 5 ? ocean
                    : pearl;
                for (int face = -1; face <= 1; face += 2)
                    m.Face(
                        Foil(l, a, face),
                        Foil(r, a, face),
                        Foil(r, b, face),
                        Foil(l, b, face),
                        up * face,
                        face < 0 ? seal : coat
                    );
            }
            for (int k = 0; k <= 1; k++)
                m.Face(
                    Foil(l, k, -1),
                    Foil(r, k, -1),
                    Foil(r, k, 1),
                    Foil(l, k, 1),
                    k == 1 ? back : -back,
                    seal
                );
            m.Bar(Foil(l, 1, 0), Foil(r, 1, 0), 0.028f, j == 6 ? ice : seal);
        }
        // Recessed control surfaces, actuator fairings, inspection panel
        // and two asymmetric navigation strips on the port and starboard wings.
        Vector3 Skin(float t, float u) => Foil(t, u, 1) + up * 0.009f;
        foreach (float span in new[] { 0.303f, 0.68f })
        {
            m.Bar(Skin(span, 0.14f), Skin(span, 0.79f), 0.012f, M.Carbon, 6);
            m.Bar(Skin(span, 0.71f), Skin(span, 0.98f), 0.041f, seal, 8);
            m.Bar(Skin(span, 0.69f), Skin(span, 0.77f), 0.043f, copper);
        }
        m.Bar(Skin(0.17f, 0.179f), Skin(0.797f, 0.179f), 0.017f, ocean);
        m.Bar(Skin(0.154f, 0.5f), Skin(0.54f, 0.5f), 0.012f, seal);
        m.Lens(Skin(0.415f, 0.339f), up, 0.187f, seal, 16);
        m.Lens(Skin(0.415f, 0.339f) + up * 0.013f, up, 0.141f, M.Satin, 16);
        for (int i = 0; i < 4; i++)
        {
            float x = 0.373f + 0.036f * i;
            m.Bar(Skin(x, 0.59f), Skin(x + 0.023f, 0.741f), 0.038f, i == 0 ? copper : ocean, 6);
        }
        var tip = Foil(1, 0, 0);
        m.Bar(tip, tip + V(0, 0, -1.28f), 0.093f, ocean);
        m.Bar(tip, tip + V(0, 0, -0.21f), 0.102f, s == 1 ? ice : M.Run);
        return m.FinishMesh("Petrel / folding wing");
    }
}
