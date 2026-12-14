using UnityEngine;

internal sealed partial class RiftBasin
{
    void Limb(Vector3 a, Vector3 b, float baseWidth, float endWidth, int tag = 5)
    {
        Vector3 dir = (b - a).normalized;
        Vector3 u = Vector3.Cross(dir, Vector3.forward);
        if (u.sqrMagnitude < .01f)
            u = Vector3.Cross(dir, Vector3.right);
        u.Normalize();
        Vector3 v = Vector3.Cross(dir, u);
        for (int i = 0; i <= 7; i++)
        {
            float ang = i * (Mathf.PI * 2 / 7);
            var r = u * Mathf.Cos(ang) + v * Mathf.Sin(ang);
            float shade = .77f + .22f * Mathf.Sin(ang * 3);
            int k = Add(a + baseWidth * r, tag, shade);
            Add(b + endWidth * r, tag, shade);
            if (i != 0)
                Quad(k - 2, k, k + 1, k - 1);
        }
    }

    void MarshTree(Vector3 ground, float height)
    {
        Vector3 lean = Ray(Range(0, 6.283f));
        Vector3 fork = ground + height * (Vector3.up * .57f + lean * .107f);
        Vector3 bend = Vector3.Lerp(ground, fork, .43f) - lean * height * .064f;
        Limb(ground, bend, height * .077f, height * .045f);
        Limb(bend, fork, height * .049f, height * .035f);
        for (int j = 0; j < 6; j++)
        {
            Vector3 dir = Ray(j * 2.399963f + height);
            var split = fork + height * (dir * .181f + Vector3.up * Range(.045f, .25f));
            var canopy =
                split + height * (dir * Range(.08f, .19f) + Vector3.up * Range(.066f, .18f));
            Limb(fork, split, height * .034f, .24f);
            Limb(split, canopy, .25f, .093f);
            for (int k = 0; k < 16; k++)
            {
                var along = Ray(k * 2.399963f + j);
                var side = Vector3.Cross(along, Vector3.up);
                float r = Range(.127f, .268f) * height;
                var p = canopy + along * r * .6f + Vector3.up * Range(-.84f, 1.09f);
                var tip = p + along * r * .58f - Vector3.up * Range(.12f, 2.31f);
                float shade = Range(.42f, 1.19f);
                int i = Add(canopy, 6, .38f);
                Add(p - side * r * .34f, 6, shade);
                Add(tip, 6, shade * .59f);
                Add(p + side * r * .34f, 6, shade);
                Quad(i, i + 1, i + 2, i + 3);
                if (k % 6 == 0)
                    Limb(tip, tip - Vector3.up * Range(1.6f, 5.8f) + dir * .62f, .063f, .017f, 6);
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
                Mathf.Lerp(.179f, 1.13f, Mathf.InverseLerp(19, 32, p.magnitude)) * patch * 1.65f;
            for (int i = 0; i < 16; i++)
            {
                var d = Ray(i * 2.4f);
                var side = Vector3.Cross(d, Vector3.up);
                var foot = p + d * Range(.06f, 1.34f);
                foot.y = Height(foot) + .04f;
                float length = h * Range(.6f, 1.5f);
                var elbow = foot + (d * .12f + Vector3.up * .65f) * length;
                var tip = foot + (d * .64f + Vector3.up * .88f) * length;
                int n = Add(foot, 7, .16f);
                Add(elbow + side * .058f * length, 7, patch);
                Add(tip, 7, Range(.85f, 1.24f));
                Add(elbow - side * .058f * length, 7, .93f);
                Quad(n, n + 1, n + 2, n + 3);
            }
        }
    }
}
