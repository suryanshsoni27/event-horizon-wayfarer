using UnityEngine;
using F = RoverMesh.Finish;
using M = MotorPanels;

internal sealed partial class DawnportFleet
{
    static Mesh Canopy(
        RoverMesh b,
        int id,
        float back,
        float rear,
        float front,
        float toe,
        float top,
        float hood,
        F paint,
        F roof
    )
    {
        var glass = new RoverMesh();
        bool coupe = id == 2,
            van = id == 1;
        float baseY =
            coupe ? 0.788f
            : van ? 0.85f
            : 0.86f;
        F trim = id == 3 ? M.Satin : M.Carbon;
        // Bow each laminated sheet across the width and return the surface into
        // the door pillars. All open edges terminate in a separate rubber channel.
        for (int end = -1; end <= 1; end += 2)
        {
            float crown = end > 0 ? front : rear;
            float sill = end > 0 ? toe : back;
            float height =
                end > 0 ? hood + 0.013f
                : van ? 1.103f
                : 0.855f;
            Vector3 a(float u) =>
                P(0.798f * u, height + 0.083f * u * u, sill - end * u * u * 0.169f);
            Vector3 c(float u) =>
                P(0.657f * u, top - 0.047f - 0.024f * u * u, crown - end * u * u * 0.094f);
            Vector3 normal(float u) =>
                P(
                    u * 0.36f,
                    Mathf.Abs(crown - sill) / Mathf.Max(0.25f, top - height),
                    end
                ).normalized;
            for (int j = 0; j < 12; j++)
            {
                float u = (j - 6) / 6f,
                    v = (j - 5) / 6f;
                glass.SmoothFace(
                    a(u),
                    a(v),
                    c(v),
                    c(u),
                    normal(u),
                    normal(v),
                    normal(v),
                    normal(u),
                    M.Window
                );
                b.Bar(a(u), a(v), 0.026f, M.Seam, 6);
                b.Bar(c(u), c(v), 0.031f, roof, 6);
            }
            foreach (int s in new[] { -1, 1 })
            {
                var side = X * s;
                var rake = a(s);
                var edge = c(s);
                b.Bar(rake, edge, end == 1 ? 0.041f : 0.066f, end == 1 ? trim : paint, 8);
                Vector3 p = P(0.801f * s, baseY, (rear + front) * 0.5f);
                Vector3 q = P(0.673f * s, top - 0.043f, p.z);
                var n = (side + Y * 0.265f).normalized;
                var corner = (n + Z * end * 0.25f).normalized;
                glass.SmoothFace(p, rake, edge, q, n, corner, corner, n, M.Window);
                b.Bar(rake, p, 0.029f, trim, 6);
                b.Bar(edge, q, 0.035f, roof, 7);
                if (end == 1 && !coupe)
                {
                    var bottom = Vector3.Lerp(p, rake, 0.16f);
                    var upper = Vector3.Lerp(q, edge, 0.102f);
                    b.Bar(bottom, upper, 0.048f, M.Seam, 7);
                }
                if (end < 0 && !van)
                    M.Panel(
                        b,
                        (side + Y * 0.29f).normalized,
                        0.039f,
                        paint,
                        M.Carbon,
                        rake + side * 0.018f,
                        edge + side * 0.021f,
                        edge + side * 0.024f + Z * 0.144f,
                        rake + Z * (coupe ? 0.638f : 0.366f) + side * 0.018f
                    );
            }
        }
        float joint = (front + rear) * 0.5f;
        b.Shell(
            new[]
            {
                R(0.632f, top - 0.078f, top - 0.009f, rear - 0.018f),
                R(0.685f, top - 0.086f, top + 0.026f, joint),
                R(0.638f, top - 0.08f, top - 0.009f, front + 0.016f),
            },
            roof,
            0.114f
        );
        b.Shell(
            new[]
            {
                R(0.633f, 0.706f, baseY, back),
                R(0.786f, 0.712f, baseY + 0.013f, joint),
                R(0.766f, 0.685f, baseY + 0.032f, toe * 0.67f),
                R(0.638f, hood - 0.066f, hood + 0.036f, toe),
            },
            M.Carbon
        );
        b.Box(
            P(0, baseY + 0.016f, toe * 0.637f),
            P(1.343f, 0.102f, 0.271f),
            M.Seam,
            Quaternion.Euler(6, 0, 0)
        );
        b.Box(P(0, baseY + 0.099f, toe * 0.552f), P(0.305f, 0.109f, 0.028f), M.Tub);
        for (int s = -1; s <= 1; s += 2)
        {
            float z =
                van ? 0.037f
                : coupe ? -0.36f
                : -0.191f;
            var center = P(s * 0.371f, baseY + 0.081f, z);
            b.Box(center, P(0.519f, 0.294f, 0.126f), M.Carbon, Quaternion.Euler(-13, 0, 0));
            b.Box(
                center + P(0, 0.054f, 0.051f),
                P(0.383f, 0.182f, 0.064f),
                M.Tub,
                Quaternion.Euler(-13, 0, 0)
            );
            var head = P(center.x, top - 0.147f, z - 0.058f);
            b.Bar(center, head, 0.026f, M.Satin);
            b.Oval(head, P(0.268f, 0.173f, 0.155f), M.Tub);
            b.Bar(
                P(s * 0.652f, top - 0.036f, rear),
                P(s * 0.652f, top - 0.036f, front),
                0.026f,
                trim
            );
            if (id == 0)
                b.Bar(
                    P(s * 0.525f, top + 0.059f, rear + 0.165f),
                    P(s * 0.525f, top + 0.057f, front - 0.116f),
                    0.023f,
                    M.Satin
                );
        }
        if (coupe)
            b.Shell(
                new[]
                {
                    R(0.441f, top + 0.016f, top + 0.02f, joint - 0.033f),
                    R(0.409f, top + 0.01f, top + 0.026f, joint + 0.054f),
                },
                M.Carbon
            );
        return glass.FinishMesh(names[id] + " / curved light");
    }

    static void Headlamps(RoverMesh b, int s, int id, float hood)
    {
        Vector3 v(float x, float y, float z) => P(x * s, y, z);
        bool coupe = id == 2,
            van = id == 1;
        float h = hood - 0.113f;
        var outer = v(0.722f, h, 2.062f);
        var inner = v(
            van ? 0.117f
                : coupe ? 0.426f
                : 0.275f,
            h - 0.026f,
            2.077f
        );
        var edge = v(0.891f, h + 0.053f, 1.829f);
        b.Bar(inner, outer, 0.072f, M.Seam, 8);
        b.Bar(outer, edge, 0.072f, M.Seam, 8);
        b.Bar(inner + Z * 0.067f, outer + Z * 0.067f, 0.019f, M.White, 7);
        b.Bar(outer + Z * 0.067f, edge + X * s * 0.064f, 0.019f, M.White, 7);
        var under = outer + Z * 0.069f;
        if (id == 0 || van)
            b.Bar(
                under,
                under + v(0.03f, van ? -0.277f : -0.123f, -0.03f),
                0.018f,
                van ? M.White : M.Signal,
                6
            );
        if (coupe || id == 3)
            b.Bar(inner + P(0, -0.038f, 0.059f), outer + P(0, -0.038f, 0.061f), 0.01f, M.White, 6);
        // Recessed sensor plinth connects the lamp clusters without blank paint across the mask.
        float innerEdge =
            van ? 0.13f
            : coupe ? 0.449f
            : 0.286f;
        b.Bar(v(0.002f, h - 0.03f, 2.066f), v(innerEdge, h - 0.026f, 2.076f), 0.048f, M.Tub, 6);
        b.Bar(v(0.047f, h - 0.031f, 2.11f), v(innerEdge, h - 0.026f, 2.119f), 0.009f, M.Satin, 5);
        if (s > 0)
        {
            b.Lens(P(0, h - 0.029f, 2.123f), Z, 0.057f, M.Satin, 10);
            b.Lens(P(0, h - 0.029f, 2.126f), Z, 0.043f, M.Seam, 10);
            b.Lens(P(0, h - 0.029f, 2.13f), Z, 0.021f, id == 3 ? M.White : M.Signal, 6);
        }
        float bottom = coupe ? 0.218f : 0.289f;
        M.Panel(
            b,
            Z,
            0.122f,
            M.Seam,
            M.Carbon,
            v(0.399f, bottom, 2.089f),
            v(0.512f, h - 0.094f, 2.089f),
            v(0.737f, h - 0.078f, 2.089f),
            v(0.759f, bottom + 0.021f, 2.089f)
        );
        b.Bar(
            v(0.419f, bottom + 0.007f, 2.1f),
            v(0.771f, bottom + 0.024f, 2.1f),
            0.012f,
            coupe ? M.Ember : M.Satin,
            6
        );
        for (int j = 0; j < (coupe ? 3 : 2); j++)
        {
            var lens = v(0.57f + j * 0.058f, h - 0.124f, 2.103f);
            b.Lens(lens, Z, 0.031f, M.Satin, 12);
            b.Lens(lens + Z * 0.004f, Z, 0.021f, j == 0 ? M.Signal : M.White, 8);
        }
        for (int k = 0; k < 3; k++)
        {
            float y = bottom + 0.013f + k * 0.038f;
            if (y < h - 0.125f)
                b.Bar(v(0.065f, y, 2.075f), v(0.417f, y + 0.028f, 2.075f), 0.014f, M.Seam, 5);
        }
        // A narrow chamfer over each lamp catches the moving sunlight along the hood.
        var left = v(0.34f, hood - 0.041f, 1.975f);
        var right = v(0.653f, hood - 0.006f, 1.971f);
        b.Face(
            left,
            right,
            v(0.694f, hood + 0.149f, 1.397f),
            v(0.424f, hood + 0.123f, 1.396f),
            Y,
            id == 3 ? M.Tub : Cars[id]
        );
    }
}
