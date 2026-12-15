using UnityEngine;

internal sealed partial class RiftBasin
{
    // Spine, twiner and recurved barbs. The same pooled mesh rises at every
    // resolved root impact. The whole length shares normal and position rings.
    static Vector3 Tendril(Vector3 ground, float height, float angle, float t)
    {
        float spin = angle + t * (1.176f + .147f * Mathf.Sin(3 * angle + 1));
        float reach = .48f + .34f * Mathf.Sin(3.46f * t) - .19f * t * t * t;
        var p = Ray(spin) * reach;
        p.y = height * (1.57f * t + .113f * Mathf.Sin(t * 3.12f)) - .24f;
        return Vector3.Lerp(ground, p, Mathf.Clamp01(.65f + 3.4f * t));
    }

    void Briar(Vector3 start, float height, float angle)
    {
        const int slices = 24;
        var sweep = Ray(angle);
        for (int i = 0; i <= slices; i++)
        {
            float t = i / (float)slices;
            var center = Tendril(start, height, angle, t);
            var axis = (
                Tendril(start, height, angle, t + .01f) - Tendril(start, height, angle, t - .01f)
            ).normalized;
            var side = Vector3.Cross(axis, sweep).normalized;
            sweep = Vector3.Cross(side, axis);
            float width =
                .004f + .143f * Mathf.Pow(1 - t, .86f) * (1 + .093f * Mathf.Cos(t * 31 + angle));
            AddWhorl(center, axis, sweep, width, 12, i, 8, t, angle + 3.6f * t, .137f);
        }
        for (int k = 0; k < 7; k++)
        {
            float f = .067f + .12f * k + .016f * Mathf.Cos(angle * 7 + k);
            float yaw = angle + f + .61f * (k % 2 == 0 ? 1 : -1);
            var axis = Ray(yaw);
            var heel = Tendril(start, height, angle, f);
            float length = (.39f - .21f * f) * (.93f + .31f * Mathf.Cos(k + angle * 4.51f));
            var a = heel + axis * .071f;
            var b = heel + axis * (length * .74f) + Vector3.up * .066f;
            var c = heel + axis * (length * .481f) + Vector3.up * (length * 1.24f);
            int pieces = 9;
            for (int j = 0; j <= pieces; j++)
            {
                float t = j / (float)pieces;
                var u = Vector3.Lerp(a, b, t);
                var v = Vector3.Lerp(b, c, t);
                float radius = (.013f + .074f * (1 - f)) * (.024f + Mathf.Pow(1 - t, 1.26f));
                AddWhorl(
                    Vector3.Lerp(u, v, t),
                    (v - u).normalized,
                    Ray(yaw + 1.570796f),
                    radius,
                    7,
                    j,
                    9,
                    t,
                    k,
                    .069f
                );
            }
        }
        for (int arm = 0; arm < 2; arm++)
        {
            int steps = arm == 0 ? 30 : 17;
            var p = start;
            for (int j = 0; j <= steps; j++)
            {
                float t = j / (float)steps;
                float phase = t * (arm == 0 ? 16 : 8) + angle;
                var radial = Ray(phase);
                float v = arm == 0 ? t * .87f : t * .46f;
                var at = Tendril(start, height, angle, v) + radial * ((1 - v) * .138f);
                if (arm == 1)
                    at += Ray(angle - .78f) * Mathf.Sin(t * 2.74f) * .211f;
                var tangent = j == 0 ? Vector3.up : (at - p).normalized;
                AddWhorl(at, tangent, radial, .026f * (1 - .91f * t), 5, j, 8, t, phase, .033f);
                p = at;
            }
        }
    }

    void AddWhorl(
        Vector3 at,
        Vector3 axis,
        Vector3 across,
        float width,
        int sides,
        int row,
        int tag,
        float t,
        float phase,
        float furrow
    )
    {
        var b = Vector3.Cross(axis, across).normalized;
        var a = Vector3.Cross(b, axis);
        for (int j = 0; j < sides; j++)
        {
            float theta = 6.2831853f * j / sides;
            float scale = 1 + furrow * Mathf.Sin(4 * theta + phase);
            var spoke = a * Mathf.Cos(theta) + b * Mathf.Sin(theta);
            var index = Add(at + spoke * (width * scale), tag, t);
            int prev = j == 0 ? index + sides - 1 : index - 1;
            if (row > 0)
                Quad(prev - sides, index - sides, index, prev);
        }
    }
}
