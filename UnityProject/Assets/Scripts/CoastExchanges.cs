using System.Collections.Generic;
using UnityEngine;
using static GlassCoast;
using F = RoverMesh.Finish;
using M = MotorPanels;

internal sealed partial class CoastViaduct
{
    // The apron is wide enough to unload at either entrance. The gallery and
    // porters are surveyed on the outer edge beyond the protected driving lane.
    readonly List<Transform> galleries = new List<Transform>();
    readonly DawnportCrowd.Rig[] porters = new DawnportCrowd.Rig[6];
    Transform gallery;
    static readonly F rind = M.Coat(0x675443, .03f, .26f);
    static readonly F[] leaf =
    {
        M.Coat(0x57754a, .02f, .33f),
        M.Coat(0x2a6259, .03f, .37f),
        M.Coat(0x698952, .02f, .42f),
    };

    static void FanPalm(RoverMesh b, Vector3 p, float h, float twist)
    {
        Vector3 head = p + Y * h + X * Mathf.Cos(twist) * .64f + Z * Mathf.Sin(twist) * .47f;
        Vector3 mid = (p + head) * .5f + X * Mathf.Sin(twist) * .32f;
        b.Bar(p, mid, .24f, rind, 7);
        b.Bar(mid, head, .16f, rind, 7);
        for (int i = 0; i < 15; i++)
        {
            var rot = Quaternion.AngleAxis(i * 137.508f + twist * 77, Y);
            float spread =
                (2.43f + .52f * Mathf.Cos(i * 4.34f + twist)) * Mathf.Clamp(h * .19f, .71f, 1.29f);
            var direction = rot * Z;
            var across = rot * X;
            Vector3 Stem(float u) =>
                head
                + direction * (spread * u)
                + Y * (u * (3.36f - i * .09f) - u * u * (2.14f + i * .11f));
            // Each rachis has drooping paired pinnae, with open space between
            // the tips. The three shades follow leaf age rather than facet index.
            var shade = leaf[(i * 7 + (int)Mathf.Abs(twist * 5)) % 3];
            for (int j = 0; j < 13; j++)
            {
                float t = j / 13f;
                var a = Stem(t);
                var c = Stem(t + 1 / 13f);
                if ((j & 1) == 0)
                    b.Bar(a, Stem(Mathf.Min(1, t + 2 / 13f)), 0.017f, leaf[2], 4);
                float phase = Mathf.Sin(j * 0.96f + twist);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float span = (0.12f + 0.47f * Mathf.Sin(t * Mathf.PI)) * (1 + phase * 0.113f);
                    var tilt =
                        across * sign * (span + 0.06f)
                        + direction * (0.35f + 0.14f * t)
                        - Y * (0.06f + span * 0.54f + phase * 0.037f);
                    var d = a + tilt;
                    var e = Vector3.Lerp(a, c, 0.24f) + tilt + direction * 0.032f;
                    b.Face(a, c, e, d, Y, shade);
                    b.Face(a, c, e, d, -Y, leaf[(i + 1) % 3]);
                }
            }
        }
    }

    void Gallery(int id, int node, int direction)
    {
        var l = Links[id];
        float s = direction == 1 ? 42 : l.Length - 42;
        var t = Child(root, Stops[node].Name + " / porters' walk");
        visibility.Include(t);
        galleries.Add(t);
        t.localPosition = Deck(id, s, direction * 11.76f, .11f);
        t.localRotation = Facing(id, s) * Quaternion.Euler(0, direction == 1 ? 0 : 180, 0);
        var b = new RoverMesh();
        var trim = (
            node % 3 == 0 ? bronze
            : node % 3 == 1 ? M.Coat(0x2d7278, .24f, .42f)
            : M.Coat(0xcc9533, .34f, .51f)
        );
        b.Box(-Y * .48f, V(8.2f, .92f, 42), wall);
        b.Box(-Y * 1.24f, V(8, .61f, 40), beam);
        for (int i = -2; i <= 2; i++)
        {
            Vector3 baseP = Z * (i * 9);
            b.Bar(baseP - Y * 1.23f, baseP - Y * 15, 1.28f, beam, 8);
            b.Box(baseP - X * 4 - Y * .55f, V(.33f, .92f, 8.93f), trim);
            b.Bar(baseP - X * 4, baseP - X * 4 + Y * 1.08f, .067f, beam, 5);
            b.Bar(baseP - X * 4 - Z * 4.5f + Y, baseP - X * 4 + Z * 4.5f + Y, .076f, M.Satin, 5);
            if (i == 0 || i == 1)
            {
                var foot = baseP + X * 2.4f;
                b.Box(foot + Y * 1.83f, V(3.1f, 3.76f, 8.92f), glazing);
                b.Box(foot + Y * .54f, V(3.3f, 1.1f, 8.86f), beam);
                b.Box(foot + Y * 3.11f - X * .54f, V(4.87f, .19f, 8.9f), trim);
                b.Box(foot + Y * 3.83f - X * 1.12f, V(6.43f, .28f, 9.04f), wall);
                b.Box(foot + Y * 3.57f - X * 4.2f, V(.13f, .17f, 8.91f), M.White);
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 sill = foot - X * 1.68f + Z * (k * 3);
                    b.Bar(sill, sill + Y * 3.88f, .095f, beam);
                    b.Bar(sill + Y * 2.62f, sill - X * 1.47f + Y * 3.8f, .078f, beam);
                    b.Box(sill + Y * 1.2f, V(.81f, .14f, 2.68f), wall);
                    b.Box(sill + Y * 4.35f + X, V(1.65f, .93f, 1.9f), beam);
                    for (int j = -3; j <= 3; j++)
                        b.Box(
                            sill + Y * (4.34f + j * .108f) + X * .14f,
                            V(.12f, .051f, 1.67f),
                            M.Satin
                        );
                }
                continue;
            }
            b.Box(baseP + X * 1.42f + Y * .26f, V(3.51f, .65f, 5.6f), beam);
            b.Box(baseP + X * 1.42f + Y * .61f, V(3.34f, .16f, 5.36f), rind);
            FanPalm(b, baseP + X * 1.41f + Y * .68f, 5.65f + Mathf.Sin(node + i * 5), node + i);
            for (int k = 0; k < 4; k++)
            {
                Vector3 bin = baseP + Z * 3.47f + X * (k * 1.36f - 1.61f) + Y * .76f;
                b.Box(bin, V(1.24f, 1.59f, 1.41f), k % 2 == 0 ? trim : beam);
                b.Box(bin + Y * .81f, V(1.34f, .14f, 1.49f), wall);
                for (int sign = -1; sign <= 1; sign += 2)
                    b.Box(bin + X * .49f * sign - Z * .72f, V(.11f, 1.53f, .053f), M.Satin);
            }
        }
        b.Box(V(.23f, 4.56f, -4.55f), V(6.23f, 1.54f, .29f), beam);
        b.Box(V(.23f, 5.37f, -4.68f), V(6.36f, .125f, .11f), M.Signal);
        Caption(t, V(.23f, 4.61f, -4.71f), "FREIGHT    /    " + (node + 1).ToString("00"), 5.67f);
        Fit(t, "Freight arcade / awnings, citrus palms and containers", b, Vector3.zero);
    }

    void PreparePorters()
    {
        if (porters[0] != null)
            return;
        var lib = PerformanceLibrary.Current;
        var lit = Shader.Find("Universal Render Pipeline/Lit");
        var eyes = Track(new Material(lit));
        eyes.SetTexture("_BaseMap", lib.eyes);
        var hair = Track(new Material(lit));
        hair.SetTexture("_BaseMap", lib.hairColor);
        hair.SetColor("_BaseColor", new Color(.18f, .115f, .075f));
        var cloth = Track(
            ProductionMaterials.Create(new Color(.14f, .19f, .22f), .03f, .36f, fabric: true)
        );
        for (int i = 0; i < porters.Length; i++)
        {
            int id = 18 + i;
            bool female = DawnportWorkwear.Female(id);
            var face = Track(new Material(lit));
            face.SetTexture("_BaseMap", female ? lib.skinFemaleDeep : lib.skinMale);
            face.SetTexture("_BumpMap", female ? lib.normalFemale : lib.normalMale);
            face.EnableKeyword("_NORMALMAP");
            var uniform = Track(
                ProductionMaterials.Create(
                    i % 3 == 0 ? new Color(.62f, .27f, .095f)
                        : i % 3 == 1 ? new Color(.12f, .38f, .36f)
                        : new Color(.35f, .37f, .41f),
                    .04f,
                    .31f,
                    fabric: true
                )
            );
            porters[i] = new DawnportCrowd.Rig(
                root,
                id,
                uniform,
                face,
                cloth,
                eyes,
                hair,
                trousers: cloth
            );
        }
    }

    void ShiftChange(float dt, Vector3 focus, float rain)
    {
        float closest = 133 * 133;
        Transform next = null;
        foreach (var dock in galleries)
        {
            float distance = (dock.position - focus).sqrMagnitude;
            if (distance < closest)
            {
                closest = distance;
                next = dock;
            }
        }
        if (gallery != next)
        {
            gallery = next;
            if (gallery)
                PreparePorters();
            foreach (var porter in porters)
                if (porter != null)
                {
                    if (gallery)
                        porter.Root.SetParent(gallery, false);
                    else
                        porter.Root.gameObject.SetActive(false);
                }
        }
        if (!gallery || !gallery.gameObject.activeInHierarchy)
            return;
        var observer = gallery.InverseTransformPoint(focus);
        for (int k = 0; k < porters.Length; k++)
        {
            float a = clock * (.196f + k * .012f) + k * 5.14f;
            float run = Mathf.Lerp(6.2f, 3.1f, rain);
            float z =
                k < 2 ? Mathf.Sin(a) * run + (k == 0 ? -9.1f : 7.4f)
                : k == 2 ? -2.7f
                : k == 3 ? 0
                : k == 4 ? 5
                : 6.33f;
            var p = V(
                k < 2 ? -2.6f
                    : k < 4 ? -.35f
                    : -1.13f,
                0,
                z
            );
            Vector2 heading =
                k < 2 ? new Vector2(.04f, Mathf.Cos(a))
                : k < 4 ? Vector2.right
                : k == 4 ? Vector2.up
                : Vector2.down;
            porters[k]
                .Render(
                    p,
                    heading,
                    k < 2 ? Mathf.Abs(Mathf.Cos(a)) * run * (.196f + k * .012f) : 0,
                    clock + k * .77f,
                    k >= 4,
                    dt,
                    (observer - p).magnitude
                );
        }
    }
}
