using System.Collections.Generic;
using UnityEngine;
using static GlassCoast;
using F = RoverMesh.Finish;
using M = MotorPanels;

internal sealed partial class CoastViaduct
{
    readonly List<Transform> rotors = new List<Transform>();
    static readonly F glazing = M.Coat(0x214459, .35f, .83f, 8),
        goldGlass = M.Coat(0x69463a, .32f, .81f, 8);
    Font type;
    Material lettering;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    void Atlas(Font changed)
    {
        if (type == changed && lettering)
            lettering.mainTexture = type.material.mainTexture;
    }

    void Caption(Transform t, Vector3 p, string name, float width)
    {
        var anchor = Child(t, "Direction board");
        anchor.localPosition = p;
        var text = anchor.gameObject.AddComponent<TextMesh>();
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.font = type;
        text.fontSize = 64;
        text.characterSize = 1;
        text.text = name;
        var r = text.GetComponent<MeshRenderer>();
        r.sharedMaterial = lettering;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        var size = r.localBounds.size;
        anchor.localScale =
            Vector3.one
            * Mathf.Min(width / Mathf.Max(.01f, size.x), 1.32f / Mathf.Max(.01f, size.y));
    }

    void BuildLandmarks()
    {
        type =
            Resources.Load<Font>("WayfarerUI/BarlowCondensed-SemiBold")
            ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        type.RequestCharactersInTexture(
            "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789 /",
            64,
            FontStyle.Normal
        );
        lettering = Track(new Material(Resources.Load<Shader>("DawnportLettering")));
        Atlas(type);
        Font.textureRebuilt += Atlas;
        for (int id = 0; id < Links.Length; id++)
        {
            var r = Links[id];
            for (int sign = -1; sign <= 1; sign += 2)
            {
                int goal = sign == 1 ? r.B : r.A;
                float s = sign == 1 ? r.Length - 48 : 48;
                if (goal == Harbour)
                    continue;
                if (id != Spur && id != 18 && id != 19)
                    Gallery(id, goal, -sign);
                var mount = Child(root, Stops[goal].Name + " approach");
                visibility.Include(mount);
                mount.localPosition = Deck(id, s);
                mount.localRotation = Facing(id, s) * Quaternion.Euler(0, sign > 0 ? 0 : 180, 0);
                var gate = new RoverMesh();
                for (int j = -1; j <= 1; j += 2)
                {
                    var foot = X * 6.72f * j;
                    gate.Bar(foot, foot + Y * 7.36f, .158f, beam);
                    gate.Bar(foot + Y * 4.8f, foot * .56f + Y * 6.36f, .111f, wall);
                    gate.Bar(foot + Y * 1.1f, foot + Y * 2.4f, .173f, M.Signal);
                }
                gate.Bar(V(-6.7f, 7, 0), V(6.7f, 7, 0), .17f, beam);
                gate.Box(Y * 6.75f, V(11.74f, 1.79f, .43f), beam);
                gate.Box(
                    V(0, 6.71f, -.221f),
                    V(11.47f, 1.38f, .067f),
                    M.Coat(0x123f4a, .14f, .36f)
                );
                gate.Box(V(0, 7.54f, -.258f), V(11.69f, .112f, .092f), blue);
                var reverse = Child(mount, "Outbound sign");
                reverse.localRotation = Quaternion.Euler(0, 180, 0);
                gate.Box(V(0, 6.71f, .221f), V(11.47f, 1.38f, .067f), M.Coat(0x153b4b, .25f, .44f));
                Caption(
                    reverse,
                    V(0, 6.72f, -.31f),
                    Stops[sign == 1 ? r.A : r.B].Name.ToUpperInvariant()
                        + "   /   "
                        + Mathf.RoundToInt(r.Length - 48)
                        + " M",
                    10.58f
                );
                Caption(
                    mount,
                    V(0, 6.72f, -.31f),
                    (goal + 1).ToString("00") + "   /   " + Stops[goal].Name.ToUpperInvariant(),
                    10.66f
                );
                Fit(mount, "Cantilever frame", gate, Vector3.zero);
            }
        }
        Bridge();
        for (int id = 0; id < Harbour; id++)
            District(id);
    }

    void Bridge()
    {
        // Two splayed A frames with unequal cable fans spanning the shipping channel.
        var b = new RoverMesh();
        var origin = Deck(0, 398);
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? 232 : 564;
            Vector3 foot = Deck(0, s) - origin,
                up = (origin + foot).normalized,
                d = (Deck(0, s, 1) - origin - foot).normalized;
            for (int side = -1; side <= 1; side += 2)
            {
                var outside = side * d;
                var baseP = foot + outside * 10;
                var knuckle = baseP + outside * 4 + up * 22;
                var crown = foot + outside * 2.8f + up * 83;
                b.Bar(baseP - up * 32, baseP + up * 6, 3.28f, wall, 10);
                b.Bar(baseP, knuckle, 2.6f, bronze, 8);
                b.Bar(knuckle, crown, 2.33f, wall, 8);
                b.Bar(knuckle + outside * 2.16f, crown + outside * 2.16f, .57f, bronze, 8);
                b.Bar(knuckle - outside * 2.31f, crown - outside * 2.31f, .119f, blue, 6);
                b.Bar(crown, crown + up * 8, .28f, M.Satin);
                b.Oval(crown + up * 8, Y * .61f + X * .51f + Z * .51f, M.Tail);
                for (int j = 0; j < 13; j++)
                {
                    var head = Vector3.Lerp(knuckle, crown, .31f + .053f * j);
                    for (int dir = -1; dir <= 1; dir += 2)
                    {
                        var anchor = Deck(0, s + dir * (29 + j * 10.58f), side * 7.84f) - origin;
                        b.Bar(head, anchor, .143f, M.Ceramic, 5);
                        b.Bar(anchor, Vector3.Lerp(anchor, head, .082f), .29f, bronze, 6);
                        b.Bar(anchor - up * 2, anchor + up * .66f, .64f, beam, 6);
                    }
                }
            }
            for (int k = 0; k < 2; k++)
                b.Bar(
                    foot - d * 5 + up * (80 + k * 2),
                    foot + d * 5 + up * (80 + k * 2),
                    1.3f,
                    beam,
                    8
                );
        }
        Fit(root, "Sound Bridge / tide red cable stays", b, origin);
    }

    // A chamfered eight-sided curtain wall with structural setbacks and continuous
    // external sill courses. The glazing shader uses facade metres for interiors.
    static readonly Vector2[] corners =
    {
        new Vector2(-.76f, -1),
        new Vector2(.76f, -1),
        new Vector2(1, -.76f),
        new Vector2(1, .76f),
        new Vector2(.76f, 1),
        new Vector2(-.76f, 1),
        new Vector2(-1, .76f),
        new Vector2(-1, -.76f),
    };

    static void Tower(RoverMesh b, Vector3 p, float w, float height, int style, bool detail)
    {
        Vector3 Ring(int k, float y, float lip = 0)
        {
            var c = corners[k % 8];
            float taper = 1 - Mathf.Clamp01(y / height) * ((style % 4) * .066f);
            return p + V(c.x * (w * taper + lip), y, c.y * (w * .79f * taper + lip));
        }
        F trim =
            style % 3 == 1 ? bronze
            : style % 3 == 2 ? wall
            : beam;
        F glass = style % 4 == 0 ? goldGlass : glazing;
        for (int k = 0; k < 8; k++)
        {
            var n = Ring(k, 0) + Ring(k + 1, 0) - p * 2;
            b.Face(Ring(k, -24), Ring(k + 1, -24), Ring(k + 1, 4), Ring(k, 4), n, beam);
            b.Face(Ring(k, 4), Ring(k + 1, 4), Ring(k + 1, height), Ring(k, height), n, glass);
            b.Bar(Ring(k, 3.86f), Ring(k, height + .48f), .32f, trim, 5);
            for (float y = 4; y < height + 1; y += detail ? 6.88f : 13.76f)
            {
                float ledge = style % 3 == 1 ? .83f : .34f;
                var a = Ring(k, y, ledge);
                var c = Ring(k + 1, y, ledge);
                b.Face(a, c, c + Y * .56f, a + Y * .56f, n, trim);
                b.Face(a, c, Ring(k + 1, y), Ring(k, y), -Y, beam);
                b.Face(
                    a + Y * .56f,
                    c + Y * .56f,
                    Ring(k + 1, y + .56f),
                    Ring(k, y + .56f),
                    Y,
                    wall
                );
            }
            b.Face(Ring(k, height), Ring(k + 1, height), p + Y * height, p + Y * height, Y, beam);
            if (detail && k % 2 == 0)
            {
                for (int j = 1; j < 5; j++)
                {
                    Vector3 At(float y) =>
                        Vector3.Lerp(Ring(k, y, .07f), Ring(k + 1, y, .07f), j * .2f);
                    b.Bar(At(4), At(height), .127f, trim, 4);
                }
                b.Bar(
                    Ring(k, 4.2f, .62f),
                    Ring(k + 1, 4.2f, .62f),
                    .103f,
                    style % 2 == 0 ? blue : M.Signal,
                    4
                );
            }
        }
        var roof = p + Y * height;
        b.Box(roof, V(w, .99f, w * .94f), beam);
        for (int j = 0; j < 3; j++)
        {
            var unit = roof + X * ((j - 1) * w * .32f);
            b.Box(unit + Y, V(w * .25f, 2.4f, w * .62f), trim);
            b.Bar(unit + 2 * Y, unit + 2.4f * Y, w * .104f, beam, 8);
        }
        b.Bar(roof, roof + Y * (height * .22f), .23f, beam);
        b.Bar(roof + Y * height * .21f, roof + Y * height * .234f, .24f, M.Run);
    }

    void District(int id)
    {
        var random = new System.Random(902 + id * 31);
        var center = Stops[id].Point;
        bool city = id == 0 || id == 1 || id == 4 || id == 7 || id == 9 || id == 13;
        bool industrial = id == 2 || id == 12 || id == 10;
        var origin = Local(center, levels[id]);
        var orientation = Quaternion.LookRotation(
            PlanetExpedition.SurfaceTangent(origin.normalized, DawnportLayout.Forward),
            origin.normalized
        );
        var inv = Quaternion.Inverse(orientation);
        var block = new RoverMesh();
        var lots = new List<Vector2>();
        int target =
            city ? 24
            : industrial ? 11
            : 6;
        for (int i = 0; i < target * 6 && lots.Count < target; i++)
        {
            float angle = (float)random.NextDouble() * 2 * Mathf.PI;
            float distance = 40 + (float)random.NextDouble() * (city ? 130 : 83);
            Vector2 site = center + new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * distance;
            if (Find(site, out var road) && road.Gap < 23)
                continue;
            if (lots.Exists(a => (a - site).sqrMagnitude < 34 * 34))
                continue;
            if (id == 8 && site.x > 300)
                continue;
            if (id == 0 && site.y < 402)
                continue;
            lots.Add(site);
            float h = Mathf.Max(3.1f, Terrain(site) + .35f);
            var p = inv * (Local(site, h) - origin);
            int j = lots.Count;
            if (h < 6.2f)
            {
                // Tide piers carry the landings, service level, and access catwalks.
                block.Box(p - Y * 3.21f, V(28.4f, 6.8f, 27), wall);
                block.Box(p - Y * .62f, V(29.3f, .95f, 28.3f), beam);
                block.Box(p + Y * .11f, V(29.62f, .52f, 28.61f), wall);
                for (int k = -1; k <= 1; k += 2)
                {
                    block.Bar(
                        p + V(-14.8f, .48f, k * 14),
                        p + V(14.8f, .48f, k * 14),
                        .12f,
                        j % 3 == 0 ? M.Signal : blue
                    );
                    block.Bar(
                        p + V(k * 14.5f, .48f, -14),
                        p + V(k * 14.5f, .48f, 14),
                        .12f,
                        bronze
                    );
                    for (int r = -2; r <= 2; r++)
                    {
                        var f = p + V(k * 14.55f, 0, r * 5.92f);
                        block.Bar(f - Y * 8, f + Y * .78f, .64f, beam);
                        block.Bar(f + Y * .5f, f + Y * .95f, .68f, wall);
                    }
                }
                p += Y * .36f;
            }
            if ((id == 3 || id == 6) && j % 2 == 1)
            {
                Turbine(block, p, origin, orientation, 32 + j * 4);
                continue;
            }
            if ((id == 5 || id == 9) && j <= 3)
            {
                Dish(block, p, j * 2 + 8);
                continue;
            }
            if (industrial && j % 2 == 1)
            {
                Crane(block, p, j % 4 < 2 ? 1 : -1);
                continue;
            }
            if (id == 11 && j == 1)
            {
                for (int k = 0; k < 6; k++)
                    block.Bar(
                        p + Y * k * 8,
                        p + Y * (k + 1) * 8,
                        6 - k * .48f,
                        k % 2 == 0 ? wall : bronze,
                        14
                    );
                block.Bar(p + Y * 47, p + Y * 49, 6, beam, 16);
                block.Bar(p + Y * 49, p + Y * 52, 4, M.White, 16);
                block.Bar(p + Y * 52, p + Y * 53, 5, bronze, 16);
                continue;
            }
            float height =
                4 + 6.88f * (city ? random.Next(4, id == 7 ? 26 : 18) : random.Next(1, 5));
            float width = 9 + (float)random.NextDouble() * 4;
            Tower(block, p, width, height, j + id, distance < 91);
            var basePoint = origin + orientation * p;
            RegisterAirBlock(
                basePoint - orientation * Y * 4,
                orientation,
                width + 0.52f,
                width * 0.79f + 0.52f,
                height + 4.2f,
                ((j + id) % 4) * 0.066f
            );
            RegisterAirBlock(
                basePoint + orientation * Y * height,
                orientation,
                width * 0.5f,
                width * 0.46f,
                2.45f
            );
            if (city && j % 3 != 0)
                RegisterAirBlock(basePoint, orientation, 13.71f, 12.12f, 5.23f);
            if (h < 6.2f)
                RegisterAirBlock(basePoint - orientation * Y * 6, orientation, 14.81f, 14.31f, 6);
            if (city && j % 3 != 0)
            {
                // Offset low retail terraces break up the tower podium.
                var podium = p + Y * 2.42f;
                block.Box(podium, V(25.5f, 4.84f, 22.5f), glazing);
                block.Box(podium + Y * 2.48f, V(27.42f, .62f, 24.23f), j % 3 == 1 ? bronze : wall);
                block.Box(
                    podium + Y * 2.07f,
                    V(26.07f, .29f, 23.16f),
                    j % 4 == 0 ? blue : M.Signal
                );
                for (int sign = -1; sign <= 1; sign += 2)
                for (int k = -2; k <= 2; k++)
                {
                    var column = podium + V(5.78f * k, 0, 11.59f * sign);
                    block.Bar(column - Y * 2.53f, column + Y * 2.37f, .24f, wall);
                }
            }
            if (city && j % 2 == 0)
            {
                var top = p + Y * height * .73f;
                block.Bar(top + X * 2, top + Y * height * .29f + X * 2, 2.1f, wall, 6);
                block.Bar(
                    top + X * 2 + Y * height * .29f,
                    top + Y * height * .30f + X * 2,
                    2.38f,
                    blue
                );
            }
        }
        Fit(root, Stops[id].Name + " / marine district", block, origin, orientation);
    }

    void Turbine(RoverMesh b, Vector3 p, Vector3 origin, Quaternion q, float height)
    {
        b.Bar(p - Y * 8, p + Y * 4, 4, beam, 10);
        b.Bar(p, p + Y * height, 1.51f, wall, 10);
        var c = p + Y * height;
        b.Bar(c - Z * 2, c + Z * 4, 2.15f, M.Ceramic, 10);
        var rotor = Child(root, "Tide wind / direct drive");
        rotor.localPosition = origin + q * (c + Z * 4.6f);
        rotor.localRotation = q * Quaternion.Euler(0, 0, height * 22);
        rotors.Add(rotor);
        var blades = new RoverMesh();
        blades.Oval(Vector3.zero, Vector3.one * 2, bronze);
        for (int i = 0; i < 3; i++)
        {
            var r = Quaternion.Euler(0, 0, i * 120);
            var a = r * Y;
            var l = r * X;
            var tip = a * height * .55f + l * 2;
            blades.Bar(Vector3.zero, a * 5, 1.1f, beam);
            for (int f = -1; f <= 1; f += 2)
                blades.Face(a * 4 - l, a * 6 + l * 2, tip + l * .38f, tip - l * .38f, Z * f, wall);
            blades.Bar(tip - a * 2, tip, .37f, M.Ember, 5);
        }
        Fit(rotor, "Feathered blades", blades, Vector3.zero);
    }

    static void Dish(RoverMesh b, Vector3 p, float w)
    {
        var c = p + Y * (w + 9);
        b.Bar(p - Y * 12, c, 3.7f, wall, 12);
        b.Bar(c - Y * 6, c, 4.1f, beam, 12);
        var r = Quaternion.Euler(25, w * 19, 16);
        Vector3 At(float u, float v)
        {
            float a = u * 2 * Mathf.PI;
            return c + r * (V(Mathf.Cos(a) * v, .45f * v * v, Mathf.Sin(a) * v) * w);
        }
        b.Surface(32, 8, At, M.Ceramic, false, true);
        b.Surface(32, 6, At, beam, true, true);
        var receiver = c + r * Y * w * .91f;
        for (int k = 0; k < 16; k++)
        {
            var rim = At(k / 16f, 1);
            b.Bar(rim, At((k + 1) / 16f, 1), .22f, bronze);
            b.Bar(c - Y, rim, .19f, beam);
            if (k % 4 == 0)
                b.Bar(rim, receiver, .13f, M.Satin);
        }
        b.Oval(receiver, Vector3.one * 1.18f, M.Signal);
    }

    static void Crane(RoverMesh b, Vector3 p, float s)
    {
        b.Box(p - Y * 3, V(29, 7, 25), beam);
        for (int a = -1; a <= 1; a += 2)
        for (int d = -1; d <= 1; d += 2)
        {
            var at = p + V(7 * a, 0, 6 * d);
            b.Bar(at, p + V(4 * a, 26, 5 * d), 1, bronze);
            b.Bar(at, p + V(-4 * a, 21, 5 * d), .54f, bronze);
        }
        for (int k = -1; k <= 1; k += 2)
        {
            var high = p + V(-4 * s, 38, k * 5);
            var end = p + V(24 * s, 26, k * 5);
            b.Bar(p + V(-13 * s, 26, k * 5), end, 1.16f, bronze, 5);
            b.Bar(p + V(-4 * s, 26, k * 5), high, .84f, bronze);
            b.Bar(high, end, .27f, beam);
            b.Bar(high, p + V(-13 * s, 26, k * 5), .3f, beam);
            b.Bar(end, end - Y * 12, .086f, beam);
            b.Bar(end - Y * 12, end - Y * 12 - Z * (k * 5), .6f, M.Signal);
        }
        b.Box(p + Y * 25, V(10, 3, 13), wall);
        b.Box(p + Y * 24, V(10.3f, 1.34f, 13.4f), glazing);
        for (int j = 0; j < 5; j++)
            b.Box(p + V(0, 2.1f, j * 3.1f - 6), V(10.6f, 3.2f, 2.86f), j % 2 == 0 ? bronze : beam);
    }
}
