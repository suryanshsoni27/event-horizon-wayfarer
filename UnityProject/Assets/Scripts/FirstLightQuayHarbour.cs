using UnityEngine;

public sealed partial class FirstLightQuay
{
    Transform ferry;
    Vector3 ferryEast,
        ferryNorth,
        ferryBerth;

    Vector3 Waterline(Vector2 chart)
    {
        var normal = DawnportLayout.Direction((float)planet.body.radius, chart);
        return Local(planet.body.P + normal * ((float)planet.body.radius + PlanetWater.SeaLevel));
    }

    void BuildSeaMarks()
    {
        // The residence sits above the quay. Offshore navigation marks are tall enough to
        // break the visible horizon through the actual window, on the same spherical ocean.
        BuildTideArch();
        var beacon = new RoverMesh();
        var p = Waterline(Anchor + new Vector2(29, 96));
        for (int i = 0; i < 4; i++)
        {
            float a = Mathf.PI * .25f + i * Mathf.PI * .5f,
                b = a + Mathf.PI * .5f;
            Vector3 r = V(Mathf.Cos(a), 0, Mathf.Sin(a)),
                next = V(Mathf.Cos(b), 0, Mathf.Sin(b));
            beacon.Bar(p + r * 3.35f - U * 1.7f, p + r * 2.76f + U * 4.5f, .31f, Iron, 12);
            beacon.Bar(p + r * 3.15f + U * .30f, p + next * 2.8f + U * 3.84f, .13f, Coral, 9);
        }
        beacon.Turned(
            p + U * 3.75f,
            new[]
            {
                new Vector2(2.72f, 0),
                new Vector2(3.58f, .52f),
                new Vector2(3.58f, .77f),
                new Vector2(.001f, .78f),
            },
            28,
            Stucco
        );
        for (int j = 0; j < 4; j++)
            beacon.Turned(
                p + U * (4.37f + j * 2.20f),
                new[] { new Vector2(1.83f - j * .16f, 0), new Vector2(1.69f - j * .16f, 2.24f) },
                28,
                j % 2 == 0 ? Coral : Enamel
            );
        beacon.Turned(
            p + U * 13.1f,
            new[]
            {
                new Vector2(1.36f, 0),
                new Vector2(2.12f, .25f),
                new Vector2(2.12f, .48f),
                new Vector2(.001f, .49f),
            },
            24,
            Iron
        );
        var cap = p + U * 13.56f;
        for (int j = 0; j < 12; j++)
        {
            float a = j * Mathf.PI / 6,
                b = (j + 1) * Mathf.PI / 6;
            Vector3 x = V(Mathf.Cos(a), 0, Mathf.Sin(a)),
                y = V(Mathf.Cos(b), 0, Mathf.Sin(b));
            beacon.Bar(cap + x * 2.02f, cap + x * 2.02f + U * .91f, .035f, Chrome, 7);
            beacon.Bar(cap + x * 2.02f + U * .91f, cap + y * 2.02f + U * .91f, .036f, Chrome, 7);
            if (j % 3 == 0)
                beacon.Bar(cap + x * 1.02f, cap + x * 1.02f + U * 2.04f, .082f, Ink, 8);
        }
        beacon.Oval(cap + U * 1.13f, V(1.11f, 1.34f, 1.11f), Aqua);
        beacon.Turned(
            cap + U * 2.01f,
            new[]
            {
                new Vector2(1.44f, 0),
                new Vector2(1.42f, .10f),
                new Vector2(.43f, .67f),
                new Vector2(.035f, .70f),
            },
            22,
            Coral
        );
        beacon.Bar(cap + U * 2.64f, cap + U * 4.1f, .04f, Iron, 8);
        for (int j = 0; j < 14; j++)
            beacon.Bar(
                p + V(-.27f, 4.49f + j * .57f, -1.98f + j * .036f),
                p + V(.27f, 4.49f + j * .57f, -1.98f + j * .036f),
                .024f,
                Iron,
                6
            );
        Render(beacon, Root, "Seaward tide beacon / service platform and lantern");
        var body = new RoverMesh();
        for (int s = -1; s <= 1; s += 2)
        {
            var at = V(s * 3.04f, 0, 0);
            var hull = new[]
            {
                new Vector4(1.02f, -.68f, 1.45f, -12.6f),
                new Vector4(1.46f, -.91f, 1.66f, -9.96f),
                new Vector4(1.44f, -.85f, 1.81f, 6.85f),
                new Vector4(.97f, -.55f, 1.99f, 11.95f),
                new Vector4(.11f, -.20f, 2.12f, 14.45f),
            };
            var part = new RoverMesh();
            part.Shell(hull, Enamel, .23f);
            var strake = new[]
            {
                new Vector4(1.04f, .35f, .61f, -12.56f),
                new Vector4(1.48f, .35f, .63f, -9.96f),
                new Vector4(1.46f, .39f, .65f, 6.85f),
                new Vector4(.99f, .48f, .73f, 11.95f),
                new Vector4(.135f, .62f, .85f, 14.43f),
            };
            part.Shell(strake, Coral);
            if (ferry == null)
                ferry = Node(Root, "First Light / inbound island ferry", Vector3.zero);
            Render(part, ferry, "Ferry / wave-piercing hull").localPosition = at;
        }
        Cushion(body, V(0, 1.66f, 0), V(8.54f, .65f, 23.92f), 1.10f, Enamel);
        for (int j = 0; j < 2; j++)
        {
            float y = 2.02f + 2.35f * j;
            float length = j == 0 ? 16.8f : 10.2f;
            float z = j == 0 ? -.75f : 1.47f;
            Cushion(
                body,
                V(0, y + .48f, z),
                V(j == 0 ? 7.41f : 6.34f, .96f, length),
                .69f,
                j == 0 ? Celadon : Enamel
            );
            Cushion(
                body,
                V(0, y + 2.25f, z),
                V(j == 0 ? 7.91f : 6.87f, .23f, length + .65f),
                .62f,
                Iron
            );
            float half = j == 0 ? 3.58f : 3.04f;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 a = V(side * half, y + .94f, z - length * .46f),
                    b = V(side * half, y + .94f, z + length * .46f);
                body.Face(a, b, b + U * 1.21f, a + U * 1.21f, X * side, Ink);
                for (int k = 0; k < 7; k++)
                {
                    var win = Vector3.Lerp(a, b, (k + .5f) / 7);
                    body.Box(
                        win + U * .62f + X * (side * .034f),
                        V(.057f, 1.08f, length * .108f),
                        Coat(91, 121, 127, .48f, .84f)
                    );
                }
            }
            body.Box(V(0, y + 1.52f, z + length * .45f), V(half * 1.89f, 1.23f, .07f), Ink);
        }
        var mast = V(0, 6.68f, .95f);
        body.Bar(mast, mast + U * 2.47f, .09f, Chrome, 10);
        body.Box(mast + U * 1.76f, V(2.36f, .21f, .35f), Enamel);
        body.Oval(mast + U * 2.42f, V(.23f, .19f, .23f), Warm);
        for (int k = 0; k < 8; k++)
        for (int side = -1; side <= 1; side += 2)
        {
            var a = V(side * 4.05f, 1.95f, -10.7f + k * 2.84f);
            body.Bar(a, a + U * .88f, .039f, Iron, 6);
            if (k < 7)
                body.Bar(a + U * .88f, a + U * .88f + Z * 2.84f, .045f, Enamel, 6);
        }
        Render(body, ferry, "Island ferry / saloons and wheelhouse");
        ferryBerth = Waterline(Anchor + new Vector2(37, 150));
        ferryEast = (Waterline(Anchor + new Vector2(38, 150)) - ferryBerth);
        ferryNorth = Waterline(Anchor + new Vector2(37, 151)) - ferryBerth;
        Sail(0);
    }

    // A breached tidal headland keeps a visible, recognisable bearing from the apartment,
    // the café and the harbour approach. The open throat is modelled through the stone.
    void BuildTideArch()
    {
        var rock = new RoverMesh();
        var headland = Waterline(Anchor + new Vector2(55, 169));
        var section = new Vector2[]
        {
            new Vector2(-20, -2),
            new Vector2(-21, 4),
            new Vector2(-20, 12),
            new Vector2(-18, 20),
            new Vector2(-16, 27),
            new Vector2(-12, 32),
            new Vector2(-6, 34),
            new Vector2(1, 33),
            new Vector2(8, 32),
            new Vector2(15, 28),
            new Vector2(19, 22),
            new Vector2(20, 16),
            new Vector2(21, 9),
            new Vector2(23, -2),
        };
        const int sides = 12;
        Vector3 Arch(int j, int k)
        {
            var spine = section[j];
            var tangent = (
                section[Mathf.Min(j + 1, section.Length - 1)] - section[Mathf.Max(0, j - 1)]
            ).normalized;
            var radial = new Vector2(-tangent.y, tangent.x);
            float angle = (k % sides) * Mathf.PI * 2 / sides;
            float facet =
                1
                + .13f * Mathf.Sin(j * .7f + Mathf.Cos(angle) * 3.71f)
                + .095f * Mathf.Cos(j * .62f + Mathf.Sin(angle) * 4.38f);
            float crest = Mathf.Sin(j * Mathf.PI / (section.Length - 1));
            float dw =
                (5.15f + 1.64f * Mathf.Cos(j * .82f) + 2.25f * (1 - crest))
                * Mathf.Cos(angle)
                * facet;
            var p = spine + radial * dw;
            return headland
                + V(
                    p.x,
                    p.y,
                    Mathf.Sin(angle) * (7.2f + 1.6f * Mathf.Cos(j * .59f)) * facet
                        + 2.6f * Mathf.Sin(j * .49f)
                        + dw * .22f
                );
        }
        for (int j = 0; j < section.Length - 1; j++)
        for (int k = 0; k < sides; k++)
        {
            Vector3 a = Arch(j, k),
                b = Arch(j + 1, k),
                c = Arch(j + 1, k + 1),
                d = Arch(j, k + 1);
            var mid = Vector2.Lerp(section[j], section[j + 1], .5f);
            var center = headland + V(mid.x, mid.y, 2.6f * Mathf.Sin((j + .5f) * .49f));
            rock.Face(a, b, c, d, (a + b + c + d) * .25f - center, Shale);
        }
        // Bedding planes have different dip, slope and abrasion on the exposed face.
        // Broad low aprons connect the arch legs while leaving a navigable channel into the bay.
        void Stack(float x, float z, float width, float depth, float height, int seed)
        {
            const int corners = 19,
                levels = 9;
            var basePoint = Waterline(Anchor + new Vector2(55 + x, 169 + z));
            Vector3 Ring(int band, int face)
            {
                float h = band / (float)levels;
                float a = Mathf.PI * 2 * (face % corners) / corners;
                float rough =
                    1
                    + .12f * Mathf.Sin(a * 3 + seed)
                    + .091f * Mathf.Cos(a * 5 + seed * .8f)
                    + .055f * Mathf.Sin(a * 2 + band * .65f + seed);
                float shelf = band % 3 == 1 ? 1.07f : 1;
                float taper = (1 - .51f * h - .30f * h * h) * shelf;
                float dx = width * Mathf.Cos(a) * taper * rough,
                    dz = depth * Mathf.Sin(a) * taper * rough;
                return basePoint
                    + V(
                        dx + h * width * .25f,
                        h * (height + 2)
                            - 2
                            + dx * .060f
                            + dz * .05f
                            + h * .61f * Mathf.Sin(a * 3 + seed),
                        dz + h * depth * .10f
                    );
            }
            for (int band = 0; band < levels; band++)
            for (int face = 0; face < corners; face++)
            {
                var a = Ring(band, face);
                var b = Ring(band, face + 1);
                var c = Ring(band + 1, face + 1);
                var d = Ring(band + 1, face);
                var n = Vector3.ProjectOnPlane((a + b) * .5f - basePoint, U);
                rock.Face(a, b, c, d, n, Shale);
                if (band != levels - 1)
                    continue;
                var top = basePoint + V(width * .25f, height + .045f, depth * .10f);
                rock.Face(d, c, top, Vector3.Lerp(c, top, .998f), U, Shale);
            }
        }
        Stack(-27, 3, 16, 14, 30, 7);
        Stack(-39, 4, 14, 13, 18, 16);
        Stack(-51, 0, 15, 9, 7, 83);
        Stack(-23, -5, 17, 11, 9, 12);
        Stack(24, 3, 12, 12, 17, 31);
        Stack(36, 2, 13, 9, 8, 32);
        Stack(50, 0, 7, 6, 5, 34);
        Stack(-75, 16, 13, 12, 16, 54);
        var stone = Own(new Material(Resources.Load<Shader>("PlanetRock")));
        stone.SetTexture("_BaseMap", Resources.Load<Texture2D>("Surfaces/rock_diff"));
        stone.SetTexture("_BumpMap", Resources.Load<Texture2D>("Surfaces/rock_normal"));
        Render(
            rock,
            Root,
            "Needle Gate / sandstone sea arch and eroded tidal stacks",
            stone,
            collision: true
        );
    }

    void Sail(float time)
    {
        if (ferry == null)
            return;
        float a = time * .018f;
        ferry.localPosition =
            ferryBerth
            + ferryEast * (43 * Mathf.Sin(a))
            + ferryNorth * (10.4f * (1 - Mathf.Cos(a)))
            + U * .12f * Mathf.Sin(time * .56f);
        ferry.localRotation = Quaternion.Euler(
            .62f * Mathf.Sin(time * .42f),
            Mathf.Atan2(43 * Mathf.Cos(a), 10.4f * Mathf.Sin(a)) * Mathf.Rad2Deg,
            .84f * Mathf.Cos(time * .38f)
        );
    }
}
