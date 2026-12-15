using UnityEngine;

internal sealed partial class RiftBasin
{
    // One taper shared between the flared roots, twisting trunk and upper crotch.
    void Timber(
        Vector3 a,
        Vector3 bend,
        Vector3 b,
        float width,
        float end,
        int sides,
        int cuts,
        float fluting
    )
    {
        Vector3 forward = (b - a).normalized;
        var across = Vector3
            .Cross(forward, Mathf.Abs(forward.y) > .88f ? Vector3.right : Vector3.up)
            .normalized;
        float phase = Pick(0, 6.28f);
        for (int j = 0; j <= cuts; j++)
        {
            float t = (float)j / cuts;
            Vector3 first = Vector3.Lerp(a, bend, t),
                last = Vector3.Lerp(bend, b, t);
            Vector3 center = Vector3.Lerp(first, last, t);
            Vector3 tangent = (last - first).normalized;
            var e = Vector3.Cross(tangent, across).normalized;
            across = Vector3.Cross(e, tangent);
            float w = Mathf.Lerp(width, end, t * (1.42f - .42f * t));
            for (int s = 0; s < sides; s++)
            {
                float angle = s * 6.2831853f / sides + .31f * t + phase;
                float channel =
                    Mathf.Cos(angle * 5 + t * 1.27f) + .47f * Mathf.Sin(angle * 3 - t * .71f);
                var r = across * Mathf.Cos(angle) + e * Mathf.Sin(angle);
                int i = Add(
                    center + w * (1 + fluting * channel) * r,
                    5,
                    (.73f + .22f * t) * (.92f + .16f * channel)
                );
                int prev = s == 0 ? i + sides - 1 : i - 1;
                if (j > 0)
                    Quad(prev - sides, i - sides, i, prev);
            }
        }
    }

    void MarshTree(Vector3 ground, float height)
    {
        var bed = Bed(ground, true);
        Vector3 lean = Ray(Range(0, 6.283f));
        Vector3 fork = ground + height * (Vector3.up * .56f + lean * .109f);
        var waist = ground + height * (Vector3.up * .27f - lean * .116f);
        Timber(ground, waist, fork, height * .096f, height * .036f, 16, 9, .162f);
        for (int k = 0; k < 7; k++)
        {
            var outwards = Ray(k * 2.39996f + ground.x);
            var ankle = ground + outwards * height * Pick(.13f, .286f);
            ankle.y = Mathf.Min(ground.y, SupportHeight(ankle)) - 1.2f;
            var s = Vector3.Lerp(ground, waist, .55f);
            Timber(
                s,
                ground + outwards * height * .092f + Vector3.up * 1.15f,
                ankle,
                height * .041f,
                .08f,
                7,
                5,
                .13f
            );
        }
        // Keep the original draws on the site stream so authored cut sites and the
        // next ridge retain their locations. Additional twigs use a separate seed.
        for (int j = 0; j < 6; j++)
        {
            Vector3 dir = Ray(j * 2.399963f + height);
            var split = fork + height * (dir * .181f + Vector3.up * Range(.045f, .25f));
            var crown =
                split + height * (dir * Range(.08f, .19f) + Vector3.up * Range(.066f, .18f));
            var crook = Vector3.Lerp(fork, split, .37f) + Vector3.up * (height * .053f);
            Timber(fork, crook, split, height * .032f, height * .014f, 8, 4, .097f);
            Timber(
                split,
                Vector3.Lerp(split, crown, .7f) - dir * .74f,
                crown,
                height * .016f,
                .077f,
                6,
                4,
                .119f
            );
            for (int k = 0; k < 16; k++)
            {
                var along = Ray(k * 2.399963f + j);
                var side = Vector3.Cross(along, Vector3.up);
                float radius = Range(.127f, .268f) * height;
                var p = crown + along * radius * .58f + Vector3.up * Range(-.84f, 1.09f);
                var tip = p + along * radius * .51f - Vector3.up * Range(.12f, 2.31f);
                float shade = Range(.42f, 1.19f);
                float fall = k % 6 == 0 ? Range(1.6f, 5.8f) : 0;
                ProjectCrown(p, radius * .69f, .72f);
                ProjectCrown(tip, radius * .37f, .59f);
                if (fidelity < 2 && k % 2 == 1)
                    continue;
                var stem = Vector3.Lerp(crown, split, k % 4 == 0 ? .77f : .03f);
                float tw = Pick(.025f, .066f);
                Timber(stem, p, tip, tw, .014f, 3, 2, 0);
                for (int l = 0; l < 4; l++)
                {
                    float t = .21f + l * .255f;
                    var at = Vector3.Lerp(Vector3.Lerp(stem, p, t), Vector3.Lerp(p, tip, t), t);
                    for (int u = -1; u <= 1; u += 2)
                    {
                        var spray =
                            (
                                along * .41f
                                + side * (u * Pick(.53f, 1.09f))
                                + Vector3.up * Pick(-.46f, .37f)
                            )
                            * radius
                            * .384f;
                        bed.Leaf(
                            at,
                            spray,
                            Vector3.up * radius * .066f,
                            Vector3.Cross(Vector3.up, spray) * .277f,
                            0,
                            shade * Pick(.71f, 1.21f)
                        );
                        if (fidelity >= 2)
                        {
                            var s =
                                spray * .71f
                                + along * (radius * .184f)
                                + Vector3.up * Pick(-.32f, .41f);
                            bed.Leaf(
                                at,
                                s,
                                Vector3.up * .19f,
                                Vector3.Cross(Vector3.up, s) * .23f,
                                0,
                                shade * Pick(.65f, 1.26f)
                            );
                        }
                    }
                }
                if (fall <= 0)
                    continue;
                var vine = tip + dir * .55f - Vector3.up * fall;
                Timber(
                    tip,
                    tip - Vector3.up * fall * .61f + side * .127f,
                    vine,
                    .029f,
                    .008f,
                    3,
                    4,
                    0
                );
                for (int m = 0; m < 12; m++)
                {
                    var r = Ray(m * 2.39996f + k);
                    bed.Leaf(
                        Vector3.Lerp(tip, vine, m / 12f),
                        r * .19f - Vector3.up * Pick(.34f, 1.07f),
                        r * .071f,
                        Vector3.Cross(Vector3.up, r) * .081f,
                        0,
                        shade * .78f
                    );
                }
            }
        }
    }

    void Understory()
    {
        for (int j = 0; j < 560; j++)
        {
            var p = Ray(Range(0, 6.28f)) * Range(6, 32);
            float patch = Mathf.PerlinNoise(37 + p.x * .19f, 79 + p.z * .19f);
            if (patch < .4f)
                continue;
            float h =
                Mathf.Lerp(.33f, 1.37f, Mathf.InverseLerp(16, 32, p.magnitude)) * patch * 1.52f;
            var bed = Bed(p);
            for (int i = 0; i < 16; i++)
            {
                var d = Ray(i * 2.4f);
                var side = Vector3.Cross(d, Vector3.up);
                var foot = p + d * Range(.06f, 1.34f);
                foot.y = SupportHeight(foot) - .027f;
                float length = h * Range(.6f, 1.5f);
                var tone = Range(.85f, 1.24f);
                var edge = (d * .85f + Vector3.up * Pick(.23f, .92f)) * length;
                bed.Leaf(foot, edge, Vector3.up * (length * .39f), side * .19f * length, 2, tone);
            }
        }
    }
}
