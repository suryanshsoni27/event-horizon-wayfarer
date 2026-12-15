using UnityEngine;

internal sealed partial class RiftBasin
{
    // Sparse edges and dense islands, with open soil along the central drainage.
    // Coordinates stay in the landing frame so the same clumps survive a retry.
    void Meadows()
    {
        int samples =
            region == 0 ? 24400
            : region == 1 ? 4900
            : 3700;
        int limit =
            fidelity == 0 ? samples / 3
            : fidelity == 1 ? samples / 2
            : samples;
        for (int j = 0; j < limit; j++)
        {
            var p = Ray(j * 2.399963f) * Pick(1.26f, 32.78f);
            float bank = Mathf.PerlinNoise(p.x * .17f + 23, p.z * .17f + 37);
            float edge = Mathf.PerlinNoise(p.x * .73f + 47, p.z * .73f + 10);
            float cluster = bank * .64f + edge * .36f;
            float drive = Mathf.SmoothStep(0, 1, Mathf.Clamp01((cluster - .31f) * 2.65f));
            float proximity = Mathf.InverseLerp(2, 18, p.magnitude);
            if (Pick(.01f, 1.13f) > drive * (.49f + .56f * proximity))
                continue;
            p.y = SupportHeight(p) - .025f;
            float wet =
                region == 0 ? 1
                : region == 1 ? .81f
                : .51f;
            float h = wet * (.095f + drive * .244f) * (.64f + .69f * proximity) * Pick(.47f, 1.21f);
            float vigor = .47f + .74f * bank + .36f * edge;
            var bed = Bed(p);
            if (region == 0 && j % 29 == 0 && drive > .46f)
            {
                Fern(bed, p, h * 2.71f, vigor);
                continue;
            }
            int count = region == 0 ? 7 : 5;
            for (int i = 0; i < count; i++)
            {
                var dir = Ray(i * 2.4f + j);
                var at = p + dir * Pick(.013f, .234f);
                at.y = SupportHeight(at) - .023f;
                float tall = h * Pick(.46f, 1.36f);
                float width = Mathf.Min(.027f, tall * Pick(.043f, .106f));
                var arch = dir * tall * Pick(.17f, .79f) + Vector3.forward * .042f;
                bed.Grass(
                    at,
                    Vector3.up * tall,
                    arch,
                    Vector3.Cross(Vector3.up, dir) * width,
                    vigor * Pick(.73f, 1.09f)
                );
            }
            if (j % 11 == 0 && region != 2)
            {
                var tip = p + Vector3.up * (h * 1.72f) + Vector3.forward * .039f;
                bed.Grass(p, tip - p, Vector3.forward * .009f, Vector3.right * .009f, vigor);
                for (int c = 0; c < 6; c++)
                {
                    var dir = Ray(c * 1.047f + p.z);
                    var at = tip - Vector3.up * (.009f * c);
                    bed.Leaf(
                        at,
                        dir * .092f + Vector3.up * .088f,
                        dir * .02f,
                        Vector3.Cross(Vector3.up, dir) * .037f,
                        3,
                        bank
                    );
                }
            }
        }
    }

    void Fern(Sprays bed, Vector3 foot, float h, float tone)
    {
        for (int arm = 0; arm < 6; arm++)
        {
            var dir = Ray(arm * 2.39996f + foot.z);
            var side = Vector3.Cross(Vector3.up, dir);
            float len = h * Pick(.63f, 1.21f);
            float rise = Pick(.34f, .97f);
            Vector3 stem = foot;
            for (int k = 1; k <= 8; k++)
            {
                float t = k / 8f;
                var next =
                    foot + len * (dir * (t * .88f) + Vector3.up * (t * rise + t * (1 - t) * 1.61f));
                bed.Leaf(
                    stem,
                    next - stem,
                    Vector3.up * .003f,
                    side * (.013f * len),
                    2,
                    tone * .63f
                );
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var span = (.146f + .09f * Mathf.Sin(4.1f * t)) * len;
                    var edge = span * (dir * .56f + side * sign + Vector3.up * (.41f - t));
                    bed.Leaf(
                        next,
                        edge,
                        Vector3.up * (span * .141f),
                        dir * (.041f * len),
                        2,
                        tone * (.67f + .29f * t)
                    );
                }
                stem = next;
            }
        }
    }
}
