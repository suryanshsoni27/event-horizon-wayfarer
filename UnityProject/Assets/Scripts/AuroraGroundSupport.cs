using UnityEngine;
using F = RoverMesh.Finish;

// LC-03 is one static draw. Landings, ladders, rails and plumbing are built at crew scale.
internal static class AuroraGroundSupport
{
    public const float IgnitionHeight = 2.5f;
    static readonly Vector3 X = Vector3.right,
        Y = Vector3.up,
        Z = Vector3.forward;

    static F Material(uint rgb, float metal, float gloss, float emission = 0, float mode = 0) =>
        new F(
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255),
            metal,
            gloss,
            emission,
            mode
        );

    static readonly F concrete = Material(0xa6a59c, .04f, .27f, 0, 4),
        pad = Material(0x8e9189, .05f, .28f, 0, 4),
        black = Material(0x303735, .07f, .29f),
        soot = Material(0x545449, .07f, .35f, 0, 4),
        web = Material(0x4b6068, .45f, .41f),
        edge = Material(0x859193, .50f, .44f),
        rust = Material(0xad5841, .29f, .41f),
        ocher = Material(0xd8a35d, .20f, .42f),
        white = Material(0xd8d6c7, .21f, .46f),
        pipe = Material(0xb3b9ac, .67f, .57f),
        glass = Material(0x546e74, .55f, .84f),
        light = Material(0xe5efd5, .06f, .66f, 2.6f),
        red = Material(0xf15c44, .06f, .46f, 3.0f),
        decal = Material(0xffffff, .16f, .42f, 0, 3);

    static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

    static Vector2 R(float radius, float height) => new Vector2(radius, height);

    static Vector3 Ray(float angle) =>
        P(Mathf.Cos(angle * Mathf.Deg2Rad), 0, Mathf.Sin(angle * Mathf.Deg2Rad));

    public static Mesh Build()
    {
        var b = new RoverMesh();
        Yard(b);
        LaunchTable(b);
        ServiceTower(b, P(6.9f, 0, -4.3f));
        TankFarm(b);
        ControlRoom(b, P(-4.6f, 0, -14.3f));
        for (int i = 0; i < 3; i++)
            Floodlights(
                b,
                i == 0 ? P(-16, 0, 5)
                    : i == 1 ? P(15, 0, 6)
                    : P(5, 0, -18)
            );
        return b.FinishMesh(
            "LC-03 / concrete flameway, mobile launcher, service tower and LOX farm"
        );
    }

    static void Yard(RoverMesh b)
    {
        b.Turned(
            Vector3.zero,
            new[] { R(25, -12), R(25, -.42f), R(24.6f, -.21f), R(.02f, -.21f) },
            72,
            pad
        );
        for (int x = -4; x <= 4; x++)
        for (int z = -4; z <= 4; z++)
        {
            var at = P(x * 4.58f, -.12f, z * 4.58f);
            if (at.sqrMagnitude > 21.8f * 21.8f)
                continue;
            if (x == 0 && Mathf.Abs(z) < 4)
                b.Box(at - Y * .017f, P(4.52f, .22f, 4.53f), soot);
            else
                b.Box(at, P(4.55f, .28f, 4.55f), (Mathf.Abs(x + z) % 3) == 1 ? pad : concrete);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            // Descending flame plates carry exhaust between the retaining walls toward open ground.
            b.Box(P(side * 2.45f, .40f, 1.4f), P(.44f, .86f, 26.2f), pad);
            b.Box(P(side * 2.46f, .84f, 1.4f), P(.53f, .07f, 26.3f), edge);
            for (int k = 0; k < 8; k++)
                b.Box(P(side * 3.04f, .045f, -11 + k * 3.2f), P(.12f, .024f, 1.62f), ocher);
            for (int z = 0; z < 5; z++)
                b.Box(P(side * 12.0f, .049f, 1 + z * 3.25f), P(.15f, .022f, 1.9f), white);
            for (int i = 0; i < 3; i++)
            {
                float h = 1.1f - i * .27f;
                b.Box(
                    P(0, h, side * (1.17f + i * 1.41f)),
                    P(4.4f, .14f, 1.49f),
                    black,
                    Quaternion.Euler(side * 11, 0, 0)
                );
            }
            for (int k = 0; k < 9; k++)
            {
                var bay = P(side * (6.1f + k * .68f), .052f, 11.8f);
                b.Box(bay, P(.24f, .031f, 1.62f), ocher, Quaternion.Euler(0, side * 28, 0));
            }
        }
        for (int k = 0; k < 6; k++)
        {
            b.Box(P(0, .10f, 6.1f + k * .77f), P(4.4f, .11f, .19f), web);
            b.Box(P(0, .10f, -6.1f - k * .77f), P(4.4f, .11f, .19f), web);
        }
    }

    static void Girder(
        RoverMesh b,
        Vector3 a,
        Vector3 c,
        float height,
        float width,
        F core,
        F flange
    )
    {
        Vector3 length = c - a;
        Quaternion rotation = Quaternion.LookRotation(
            length,
            Mathf.Abs(length.normalized.y) > .9f ? Z : Y
        );
        Vector3 at = (a + c) * .5f,
            lift = rotation * Y * (height * .41f);
        b.Box(at, P(width * .28f, height * .84f, length.magnitude), core, rotation);
        var cover = P(width, height * .18f, length.magnitude);
        b.Box(at + lift, cover, flange, rotation);
        b.Box(at - lift, cover, flange, rotation);
    }

    static void Rail(RoverMesh b, Vector3 a, Vector3 c)
    {
        b.Bar(a + Y * .98f, c + Y * .98f, .042f, ocher);
        b.Bar(a + Y * .50f, c + Y * .50f, .027f, edge, 5);
        int posts = Mathf.CeilToInt((c - a).magnitude / 1.75f);
        for (int i = 0; i <= posts; i++)
        {
            Vector3 foot = Vector3.Lerp(a, c, (float)i / posts);
            b.Bar(foot, foot + Y * 1.0f, .041f, edge, 5);
        }
    }

    static void LaunchTable(RoverMesh b)
    {
        for (int i = 0; i < 8; i++)
        {
            Vector3 a = Ray(22.5f + i * 45),
                c = Ray(67.5f + i * 45);
            Girder(b, a * 3.77f + Y * 1.88f, c * 3.77f + Y * 1.88f, .57f, .38f, web, edge);
            b.Face(
                a * 3.90f + Y * 2.20f,
                c * 3.90f + Y * 2.20f,
                c * 2.72f + Y * 2.20f,
                a * 2.72f + Y * 2.20f,
                Y,
                black
            );
            var at = a * 3.67f;
            b.Box(at + Y * .15f, P(.95f, .29f, .94f), concrete);
            Girder(b, at + Y * .24f, at + Y * 1.88f, .42f, .46f, web, edge);
            b.Bar(at + Y * .39f, c * 3.67f + Y * 1.64f, .084f, edge);
            if ((i & 1) == 0)
            {
                Vector3 rad = Ray(45 + i * 45),
                    tangent = Ray(135 + i * 45);
                Vector3 elbow = rad * 3.37f + Y * 2.41f,
                    clamp = rad * 2.35f + Y * 2.61f;
                b.Box(elbow, P(.58f, .36f, .53f), rust, Quaternion.LookRotation(rad));
                b.Bar(elbow + tangent * .17f, clamp + tangent * .17f, .112f, edge, 8);
                b.Bar(elbow - tangent * .17f, clamp - tangent * .17f, .112f, edge, 8);
            }
        }
        Stair(b, P(8.0f, .08f, 2.1f), P(3.35f, 2.21f, 1.74f), 1.06f, 12);
        for (int s = -1; s <= 1; s += 2)
        {
            Vector3 head = P(s * 3.36f, .78f, -3.10f),
                valve = P(s * 3.36f, 1.34f, -5.85f);
            b.Bar(head, P(head.x, .78f, valve.z), .21f, pipe, 12);
            b.Bar(P(head.x, .78f, valve.z), valve, .18f, pipe, 10);
            b.Turned(valve, new[] { R(.34f, 0), R(.34f, .09f), R(.13f, .09f) }, 14, rust);
        }
    }

    static void Stair(RoverMesh b, Vector3 bottom, Vector3 top, float width, int steps)
    {
        var forward = Vector3.ProjectOnPlane(top - bottom, Y).normalized;
        var right = Vector3.Cross(Y, forward);
        var rotation = Quaternion.LookRotation(forward);
        float run = Vector3.ProjectOnPlane(top - bottom, Y).magnitude / steps;
        for (int i = 0; i <= steps; i++)
        {
            var step = Vector3.Lerp(bottom, top, (float)i / steps);
            b.Box(step, P(width, .075f, run + .04f), edge, rotation);
        }
        foreach (int sign in new[] { -1, 1 })
        {
            Vector3 offset = right * sign * width * .50f;
            b.Bar(bottom + offset - Y * .08f, top + offset - Y * .08f, .072f, web);
            Rail(b, bottom + offset, top + offset);
        }
    }

    static void ServiceTower(RoverMesh b, Vector3 origin)
    {
        const float width = 1.72f,
            depth = 1.56f,
            bay = 3.24f;
        Vector3[] corners =
        {
            P(-width, 0, -depth),
            P(width, 0, -depth),
            P(width, 0, depth),
            P(-width, 0, depth),
        };
        for (int k = 0; k < 4; k++)
        {
            var a = origin + corners[k];
            var c = origin + corners[(k + 1) % 4];
            b.Box(a + Y * .20f, P(.98f, .40f, .95f), concrete);
            Girder(b, a + Y * .39f, a + Y * 19.84f, .38f, .38f, web, edge);
            for (int i = 0; i < 6; i++)
            {
                float h = .43f + i * bay;
                Girder(b, a + Y * h, c + Y * h, .32f, .23f, web, (i == 1 || i == 4) ? rust : edge);
                b.Bar(a + Y * (h + .15f), c + Y * (h + bay - .17f), .093f, web);
                b.Bar(c + Y * (h + .15f), a + Y * (h + bay - .17f), .093f, web);
                foreach (var p in new[] { a, c })
                    b.Box(p + Y * h, P(.49f, .46f, .49f), web);
            }
        }
        // Cathodic gray pipe, smaller return lines, orange insulation clamps, and manifold controls.
        for (int i = 0; i < 4; i++)
        {
            float radius =
                i == 0 ? .235f
                : i == 1 ? .17f
                : .093f;
            var q = origin + P(.90f - i * .48f, .28f, -1.83f);
            b.Bar(q, q + Y * (18.0f - i * .37f), radius, i < 2 ? pipe : ocher, 10);
            for (int k = 0; k < 6; k++)
                b.Bar(
                    q + Y * (1.2f + k * 3.08f),
                    q + Y * (1.32f + k * 3.08f),
                    radius + .041f,
                    web,
                    9
                );
        }
        for (int k = 0; k < 6; k++)
        {
            float h = .47f + k * bay;
            var deck = origin + Y * h;
            b.Box(deck, P(4.37f, .17f, 4.15f), web);
            const float lip = 2.02f;
            // The stairs switch direction every deck on the outside of the structure.
            Vector3 a = deck + P(1.84f, .09f, -1.65f),
                c = deck + P(1.84f, bay + .09f, 1.65f);
            if ((k & 1) != 0)
            {
                a.z += 3.30f;
                c.z -= 3.30f;
            }
            if (k < 5)
                Stair(b, a + X * .62f, c + X * .62f, .87f, 14);
            Rail(b, deck + P(-lip, .10f, lip), deck + P(lip, .10f, lip));
            Rail(b, deck + P(-lip, .10f, -lip), deck + P(lip, .10f, -lip));
        }
        SwingArm(b, origin, 8.0f, 4.66f);
        SwingArm(b, origin, 14.16f, 4.45f);
        var house = origin + P(0, 18.75f, 0);
        b.Box(house, P(4.40f, 1.68f, 3.89f), white);
        b.Box(house + Y * .87f, P(4.63f, .16f, 4.07f), web);
        b.Box(house + P(0, .22f, 1.96f), P(3.75f, .58f, .06f), glass);
        b.Mark(house + P(0, -.23f, 1.99f), X * 1.20f, Y * .52f, 1, 0, decal);
        b.Mark(house + P(0, 0, -1.97f), -X * 1.32f, Y * .62f, 1, 0, decal);
        b.Bar(house + Y * 1.0f, house + Y * 3.11f, .077f, edge, 8);
        b.Oval(house + Y * 3.17f, P(.22f, .23f, .22f), red);
        var crane = origin + P(1.15f, 20.1f, 0);
        var end = crane + P(4.05f, 1.19f, -.25f);
        Girder(b, crane, end, .46f, .44f, rust, ocher);
        b.Bar(end, end - Y * 2.35f, .037f, web, 5);
        b.Box(end - Y * 2.44f, P(.20f, .26f, .26f), ocher);
        b.Mark(origin + P(.12f, 11.88f, 1.63f), X * 1.55f, Y * .70f, 1, 0, decal);
    }

    static void SwingArm(RoverMesh b, Vector3 tower, float h, float length)
    {
        // Offset radial arms stop outside the swept envelope of the three-stage stack.
        Vector3 basePoint = tower + P(-1.64f, h, .66f);
        Vector3 direction = P(-.85f, 0, .52f).normalized,
            sideways = Vector3.Cross(Y, direction);
        Vector3 end = basePoint + direction * length;
        var rotation = Quaternion.LookRotation(direction);
        b.Box((basePoint + end) * .5f, P(1.16f, .18f, length), web, rotation);
        foreach (int sign in new[] { -1, 1 })
        {
            var offset = sideways * sign * .49f;
            b.Bar(basePoint + offset + Y * .93f, end + offset + Y * .93f, .086f, ocher);
            for (int j = 0; j < 4; j++)
            {
                var a = Vector3.Lerp(basePoint, end, j * .25f) + offset;
                var c = Vector3.Lerp(basePoint, end, (j + 1) * .25f) + offset;
                b.Bar(a + Y * .10f, c + Y * .90f, .058f, edge);
                b.Bar(c + Y * .10f, c + Y * .93f, .051f, edge);
            }
        }
        b.Bar(basePoint + Y * 1.56f, end + Y * .18f, .082f, edge);
        b.Box(end + Y * .51f, P(.76f, .87f, .21f), rust, rotation);
        b.Box(end + Y * .49f + direction * .12f, P(.51f, .57f, .052f), black, rotation);
    }

    static void TankFarm(RoverMesh b)
    {
        for (int row = 0; row < 2; row++)
        {
            Vector3 origin = P(-12.5f - row * 3.35f, 2.03f, -5.0f + row * .85f);
            var horizontal = Quaternion.Euler(90, 0, 0);
            b.Turned(
                origin,
                new[]
                {
                    R(.05f, -4.93f),
                    R(.69f, -4.73f),
                    R(1.13f, -4.30f),
                    R(1.30f, -3.76f),
                    R(1.30f, 3.75f),
                    R(1.14f, 4.23f),
                    R(.74f, 4.64f),
                    R(.05f, 4.92f),
                },
                32,
                white,
                horizontal
            );
            foreach (float station in new[] { -3.0f, -1.57f, 1.52f, 3.1f })
                b.Turned(
                    origin,
                    new[] { R(1.316f, station), R(1.316f, station + .082f) },
                    28,
                    edge,
                    horizontal
                );
            foreach (int s in new[] { -1, 1 })
            {
                var plinth = origin + Z * (s * 2.87f) - Y * 1.44f;
                b.Box(plinth, P(2.91f, 1.03f, .71f), concrete);
                b.Box(plinth + Y * .56f, P(2.42f, .12f, .81f), web);
            }
            var tip = origin + Z * 4.63f;
            b.Bar(tip, tip + Z * 1.21f, .205f, pipe, 12);
            b.Bar(tip + Z * 1.21f, tip + Z * 1.21f - Y * 1.56f, .205f, pipe, 12);
            b.Box(tip + Z * .81f + Y * .29f, P(.38f, .38f, .29f), rust);
            b.Mark(origin + P(0, .02f, 4.96f), X * .69f, Y * .39f, 1, 2, decal);
            b.Mark(origin + P(1.31f, .11f, .06f), -Z * 1.12f, Y * .54f, 1, 2, decal);
        }
        for (int k = 0; k < 3; k++)
        {
            float z = 2.6f + k * .46f,
                rad = k == 0 ? .215f : .14f;
            b.Bar(P(-15.75f, .50f, z), P(-3.60f, .50f, z), rad, k == 0 ? pipe : edge, 10);
            for (int j = 0; j < 5; j++)
                b.Bar(
                    P(-14.5f + j * 2.02f, .50f, z),
                    P(-14.39f + j * 2.02f, .50f, z),
                    rad + .047f,
                    web,
                    8
                );
        }
    }

    static void ControlRoom(RoverMesh b, Vector3 origin)
    {
        var baseAt = origin + Y * .42f;
        b.Box(baseAt, P(9.1f, .85f, 4.7f), concrete);
        b.Box(origin + Y * 2.04f, P(8.24f, 2.53f, 3.9f), white);
        b.Box(origin + P(0, 2.32f, 1.98f), P(7.62f, .86f, .08f), glass);
        b.Box(origin + P(0, 2.83f, 2.07f), P(8.30f, .12f, .70f), web);
        for (int i = 0; i < 8; i++)
            b.Box(origin + P(-3.83f + i * 1.09f, 2.30f, 2.04f), P(.075f, 1.04f, .10f), web);
        b.Box(origin + Y * 3.35f, P(8.55f, .19f, 4.25f), web);
        b.Box(origin + P(2.3f, 3.84f, -.21f), P(2.52f, .83f, 1.59f), edge);
        for (int i = 0; i < 9; i++)
            b.Box(origin + P(1.27f + i * .253f, 3.89f, .60f), P(.075f, .49f, .05f), black);
        b.Mark(origin + P(-.12f, 1.45f, 1.97f), X * 1.42f, Y * .40f, 1, 1, decal);
    }

    static void Floodlights(RoverMesh b, Vector3 at)
    {
        b.Box(at + Y * .22f, P(1.26f, .44f, 1.18f), concrete);
        b.Bar(at + Y * .37f, at + Y * 6.72f, .098f, edge, 8);
        b.Bar(at + P(-.72f, 6.6f, 0), at + P(.72f, 6.6f, 0), .084f, web, 6);
        for (int side = -1; side <= 1; side += 2)
        {
            var box = at + P(side * .50f, 6.73f, 0);
            b.Box(box, P(.77f, .36f, .35f), web);
            b.Box(box + P(0, -.06f, .183f), P(.64f, .20f, .021f), light);
        }
    }
}
