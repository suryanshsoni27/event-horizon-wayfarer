using System;
using System.Collections.Generic;
using UnityEngine;
using F = RoverMesh.Finish;

// The four rally vehicles share the running gear, materials and glazing, while each team
// has a different body, aero equipment and a painted registration readable in a chase camera.
internal sealed class RoverVehicleArt : IDisposable
{
    static RoverVehicleArt library;
    int users;
    readonly List<Mesh> owned = new List<Mesh>();
    readonly Mesh[] bodies = new Mesh[4],
        wheels = new Mesh[2],
        glass = new Mesh[2];
    public readonly Material paint,
        window;
    public readonly Mesh arm,
        barrel,
        piston,
        steeringRim;
    static readonly Vector3 X = Vector3.right,
        Y = Vector3.up,
        Z = Vector3.forward;

    static F Coat(uint rgb, float metal, float gloss, float glow = 0, float action = 0) =>
        new F(
            new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255),
            metal,
            gloss,
            glow,
            action
        );

    static readonly F enamel = Coat(0xe0d9c6, .20f, .44f),
        graphite = Coat(0x344046, .38f, .43f),
        black = Coat(0x23292b, .05f, .26f),
        tire = Coat(0x323539, .025f, .30f),
        tread = Coat(0x282c2e, .02f, .27f),
        alloy = Coat(0x939f9f, .72f, .46f),
        chrome = Coat(0xc9d0c2, .76f, .65f),
        seat = Coat(0x394444, .01f, .26f),
        amber = Coat(0xf7b74d, .12f, .50f, 2.0f),
        light = Coat(0xd3f2f7, .21f, .72f, 2.8f),
        tail = Coat(0xff3d32, .09f, .61f, 3.8f, 1),
        reverse = Coat(0xd6eeff, .14f, .68f, 2.8f, 2),
        blue = Coat(0x98dde0, .12f, .64f, 1.2f),
        decals = Coat(0xffffff, .13f, .38f, 0, 3);
    static readonly F[] color =
    {
        Coat(0xe0b456, .25f, .51f),
        Coat(0x3174ad, .25f, .56f),
        Coat(0xc15c33, .23f, .42f),
        Coat(0x80c8ac, .20f, .58f),
    };

    static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

    static Vector4 S(float width, float floor, float roof, float z) =>
        new Vector4(width, floor, roof, z);

    public static RoverVehicleArt Acquire()
    {
        if (library == null)
            library = new RoverVehicleArt();
        library.users++;
        return library;
    }

    RoverVehicleArt()
    {
        paint = new Material(Resources.Load<Shader>("RoverCoachwork"));
        paint.SetTexture("_Marks", Resources.Load<Texture2D>("WayfarerUI/CoastRoverMarks"));
        window = new Material(Resources.Load<Shader>("StormbreakGlazing"));
        var b = new RoverMesh();
        b.Bar(P(-.21f, 0, 0), P(0, 0, 1), .049f, graphite);
        b.Bar(P(.21f, 0, 0), P(0, 0, 1), .049f, graphite);
        b.Bar(P(-.20f, .035f, .1f), P(.20f, .035f, .1f), .033f, alloy);
        arm = Save(b, "Tubular wishbone");
        b = new RoverMesh();
        b.Bar(Vector3.zero, Z, .063f, black, 8);
        b.Bar(-Z * .02f, Z * .13f, .092f, graphite, 8);
        for (int j = 0; j < 6; j++)
            b.Bar(Z * (.15f + j * .135f), Z * (.20f + j * .135f), .079f, color[0], 8);
        barrel = Save(b, "Gas damper / coil and collar");
        b = new RoverMesh();
        b.Bar(Vector3.zero, Z, .039f, chrome, 8);
        piston = Save(b, "Polished damper piston");
        b = new RoverMesh();
        for (int i = 0; i < 14; i++)
        {
            float a = i * Mathf.PI / 7,
                c = (i + 1) * Mathf.PI / 7;
            b.Bar(
                P(Mathf.Cos(a) * .19f, Mathf.Sin(a) * .19f, 0),
                P(Mathf.Cos(c) * .19f, Mathf.Sin(c) * .19f, 0),
                .019f,
                black,
                5
            );
        }
        b.Bar(-X * .17f, X * .17f, .023f, alloy);
        b.Bar(Vector3.zero, -Y * .17f, .022f, alloy);
        steeringRim = Save(b, "Yoke / steering control");
    }

    Mesh Save(RoverMesh b, string name)
    {
        var m = b.FinishMesh(name);
        owned.Add(m);
        return m;
    }

    public Mesh Body(int id) => bodies[id] != null ? bodies[id] : bodies[id] = BuildBody(id);

    public Mesh Wheel(bool detailed)
    {
        int i = detailed ? 0 : 1;
        return wheels[i] != null ? wheels[i] : wheels[i] = BuildWheel(detailed);
    }

    public Mesh Glazing(bool detailed)
    {
        int i = detailed ? 0 : 1;
        if (glass[i] != null)
            return glass[i];
        var b = new RoverMesh();
        Cabin(b, 0, true, detailed);
        return glass[i] = Save(b, "Laminated rover windshield and panoramic side glass");
    }

    Mesh BuildWheel(bool detail)
    {
        var b = new RoverMesh();
        int steps = detail ? 34 : 22;
        Vector2 R(float x, float r) => new Vector2(x, r);
        b.TireRing(
            new[]
            {
                R(-.207f, .225f),
                R(-.222f, .30f),
                R(-.215f, .395f),
                R(-.182f, .465f),
                R(-.111f, .496f),
                R(.111f, .496f),
                R(.182f, .465f),
                R(.215f, .395f),
                R(.222f, .30f),
                R(.207f, .225f),
            },
            steps,
            tire
        );
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2[] ring =
            {
                R(side * .091f, .04f),
                R(side * .128f, .08f),
                R(side * .154f, .14f),
                R(side * .176f, .193f),
                R(side * .205f, .213f),
                R(side * .221f, .243f),
                R(side * .21f, .266f),
            };
            if (side > 0)
                Array.Reverse(ring);
            b.TireRing(ring, steps, alloy);
            var bead = new[]
            {
                R(side * .213f, .28f),
                R(side * .231f, .295f),
                R(side * .223f, .318f),
            };
            if (side > 0)
                Array.Reverse(bead);
            b.TireRing(bead, steps, graphite);
            b.Bar(P(side * .12f, 0, 0), P(side * .232f, 0, 0), .084f, graphite, 10);
            for (int j = 0; j < (detail ? 8 : 6); j++)
            {
                float a = j * 2 * Mathf.PI / (detail ? 8 : 6);
                var turn = Quaternion.Euler(a * Mathf.Rad2Deg, 0, 0);
                b.Box(
                    P(side * .204f, 0, 0) + turn * Y * .167f,
                    new Vector3(.04f, .084f, .037f),
                    graphite,
                    turn
                );
                if (detail)
                    b.Bar(
                        P(side * .207f, 0, 0) + turn * Y * .232f,
                        P(side * .224f, 0, 0) + turn * Y * .232f,
                        .014f,
                        chrome,
                        5
                    );
            }
        }
        int pairs = detail ? 25 : 17;
        for (int j = 0; j < pairs; j++)
        for (int side = -1; side <= 1; side += 2)
        {
            var turn = Quaternion.Euler((j + (side < 0 ? .37f : 0)) * 360 / pairs, 0, 0);
            var slant = Quaternion.Euler(0, side * 22, 0);
            b.Box(turn * P(side * .09f, .50f, 0), P(.195f, .041f, .085f), tread, turn * slant);
            if (detail && j % 2 == 0)
                b.Box(
                    turn * P(side * .17f, .466f, .007f),
                    P(.082f, .048f, .090f),
                    tire,
                    turn * Quaternion.Euler(0, side * 14, -side * 25)
                );
        }
        return Save(
            b,
            detail
                ? "Beadlock trail tire / compound chevron tread"
                : "Competition tire / light tread"
        );
    }

    Mesh BuildBody(int id)
    {
        var b = new RoverMesh();
        bool detailed = id == 0;
        F paintColor = color[id],
            shell = id == 0 ? enamel : paintColor;
        b.Shell(
            new[]
            {
                S(.81f, -.34f, -.01f, -2.38f),
                S(1.24f, -.40f, .21f, -1.76f),
                S(1.30f, -.35f, .29f, 1.48f),
                S(.95f, -.16f, .35f, 2.36f),
            },
            graphite,
            .26f
        );
        b.Shell(
            new[]
            {
                S(.90f, .00f, .49f, -2.32f),
                S(1.30f, .07f, .67f, -1.68f),
                S(1.28f, .10f, .84f, -1.12f),
                S(1.27f, .14f, .85f, 1.1f),
                S(1.23f, .11f, .72f, 1.80f),
                S(.93f, .18f, .51f, 2.44f),
            },
            shell
        );
        b.Shell(
            new[]
            {
                S(.93f, .27f, .53f, 1.23f),
                S(.98f, .45f, .77f, 1.57f),
                S(.87f, .42f, .67f, 2.06f),
                S(.66f, .38f, .47f, 2.43f),
            },
            paintColor,
            .26f
        );
        Cabin(b, id, false, detailed);
        Fascia(b, id);
        for (int side = -1; side <= 1; side += 2)
        {
            Fender(b, side, shell, paintColor);
            float s = side;
            b.Box(P(s * 1.29f, .03f, -.16f), P(.20f, .13f, 2.64f), black);
            b.Bar(P(s * 1.39f, .085f, -1.35f), P(s * 1.39f, .085f, 1.36f), .049f, alloy);
            b.Bar(P(s * 1.11f, -.19f, -1.83f), P(s * 1.54f, .03f, -1.29f), .054f, alloy);
            b.Box(P(s * 1.295f, .51f, -.02f), P(.055f, .44f, 1.45f), graphite);
            b.Mark(P(s * 1.327f, .52f, -.09f), -s * Z * .62f, Y * .19f, id, 0, decals);
            b.Box(P(s * 1.20f, .82f, .70f), P(.09f, .065f, .27f), black);
            b.Bar(P(s * .96f, 1.03f, 1.0f), P(s * 1.33f, 1.16f, .98f), .035f, graphite);
            b.Box(P(s * 1.37f, 1.16f, 1.00f), P(.24f, .13f, .13f), shell);
            b.Box(P(s * 1.37f, 1.16f, .925f), P(.19f, .091f, .018f), chrome);
            b.Box(P(s * 1.02f, .28f, -2.28f), P(.55f, .19f, .17f), black);
            b.Box(P(s * 1.02f, .31f, -2.374f), P(.43f, .046f, .038f), tail);
            b.Box(P(s * 1.178f, .23f, -2.36f), P(.079f, .10f, .033f), tail);
            b.Box(P(s * .84f, .22f, -2.376f), P(.09f, .043f, .028f), reverse);
            b.Box(
                P(s * .82f, .51f, 2.24f),
                P(.55f, .15f, .24f),
                graphite,
                Quaternion.Euler(0, s * 17, 0)
            );
            for (int j = 0; j < 3; j++)
                b.Box(
                    P(s * (.67f + j * .135f), .52f, 2.368f - j * .047f),
                    P(.095f, .068f, .030f),
                    light,
                    Quaternion.Euler(0, s * 17, 0)
                );
            b.Box(P(s * 1.23f, .48f, 1.79f), P(.050f, .056f, .24f), amber);
            b.Bar(P(s * .66f, -.05f, -2.39f), P(s * .66f, -.22f, -2.45f), .053f, paintColor, 7);
            if (detailed)
            {
                b.Box(P(s * 1.24f, .38f, -1.71f), P(.10f, .29f, .47f), graphite);
                for (int j = 0; j < 6; j++)
                    b.Bar(
                        P(s * 1.303f, .28f, -1.94f + j * .07f),
                        P(s * 1.303f, .48f, -1.87f + j * .07f),
                        .013f,
                        alloy,
                        4
                    );
                b.Bar(P(s * .81f, -.13f, 2.26f), P(s * .81f, -.04f, 2.45f), .046f, paintColor);
                for (int j = 0; j < 4; j++)
                    b.Box(P(s * 1.25f, .68f, -1.34f + j * .65f), P(.063f, .085f, .06f), chrome);
            }
        }
        b.Box(P(0, .35f, -2.325f), P(1.32f, .39f, .10f), graphite);
        b.Mark(P(0, .36f, -2.387f), -X * .48f, Y * .158f, id, 1, decals);
        b.Box(P(0, .015f, -2.40f), P(1.86f, .13f, .16f), alloy);
        b.Box(P(0, .25f, 2.39f), P(1.22f, .26f, .16f), black);
        for (int i = -3; i <= 3; i++)
            b.Box(
                P(i * .142f, .259f, 2.484f),
                P(.048f, .19f, .051f),
                alloy,
                Quaternion.Euler(0, 0, 16)
            );
        // The hood stamp and two recessed vent banks are visible from above on the ridge switchbacks.
        b.Mark(P(0, .735f, 1.79f), -X * .34f, P(0, -.035f, .159f), id, 2, decals);
        for (int s = -1; s <= 1; s += 2)
        for (int j = 0; j < 4; j++)
        {
            float z = 1.56f + j * .12f;
            b.Box(
                P(s * .64f, .771f - j * .022f, z),
                P(.22f, .026f, .045f),
                graphite,
                Quaternion.Euler(9, s * 12, 0)
            );
        }
        if (!detailed)
        {
            // Opponents never stow the running gear. Bake the links into their body draw and
            // retain six individually animated wheel hubs, reducing each rival to eight renderers.
            for (int i = 0; i < 6; i++)
            {
                int s = i % 2 == 0 ? -1 : 1;
                float z = 1.35f - i / 2 * 1.35f;
                var axle = P(s * 1.65f, -.40f, z);
                b.Bar(P(s * 1.06f, -.16f, z - .16f), axle, .048f, graphite, 5);
                b.Bar(P(s * 1.06f, -.16f, z + .27f), axle, .048f, graphite, 5);
                Vector3 top = P(s * 1.12f, .35f, z + .16f),
                    collar = Vector3.Lerp(top, axle, .55f);
                b.Bar(top, collar, .075f, color[id], 6);
                b.Bar(collar, axle, .036f, alloy, 6);
            }
        }
        Gear(b, id);
        return Save(
            b,
            "Coast Cup / " + new[] { "Wayfarer 06", "Bluefin 17", "Cinder 42", "Mistral 08" }[id]
        );
    }

    static void Fender(RoverMesh b, int s, F main, F accent)
    {
        // Three separately folded fenders echo the physical tire radius. Their outer
        // shoulders roll over into a dark sacrificial lip, with daylight between each pair.
        for (int station = 0; station < 3; station++)
        {
            float hub = 1.35f - station * 1.35f;
            Vector3 Bend(float angle, float x, float radius)
            {
                float a = angle * Mathf.Deg2Rad;
                return P(s * x, -.43f + radius * Mathf.Cos(a), hub + radius * Mathf.Sin(a));
            }
            for (int step = 0; step < 8; step++)
            {
                float a = -61 + step * 15.25f,
                    c = a + 15.25f;
                Vector3 ai = Bend(a, 1.28f, .75f),
                    ci = Bend(c, 1.28f, .75f);
                Vector3 am = Bend(a, 1.67f, .72f),
                    cm = Bend(c, 1.67f, .72f);
                Vector3 ao = Bend(a, 1.945f, .655f),
                    co = Bend(c, 1.945f, .655f);
                Vector3 at = Bend(a, 1.972f, .596f),
                    ct = Bend(c, 1.972f, .596f);
                Vector3 inward = Bend((a + c) * .5f, 0, 1) - P(0, -.43f, hub);
                b.Face(ai, ci, cm, am, inward, main);
                b.Face(am, cm, co, ao, inward + s * X * .35f, main);
                b.Face(ao, co, ct, at, s * X, graphite);
                b.Face(at, ct, ci - Y * .10f, ai - Y * .10f, -inward, black);
                if (step == 0 || step == 7)
                {
                    float angle = step == 0 ? a : c;
                    var inside = Bend(angle, 1.30f, .67f);
                    b.Face(
                        Bend(angle, 1.28f, .75f),
                        Bend(angle, 1.67f, .72f),
                        Bend(angle, 1.945f, .655f),
                        inside,
                        Mathf.Sign(angle) * Z,
                        graphite
                    );
                }
            }
            for (int k = -1; k <= 1; k++)
            {
                var point = Bend(k * 43, 1.967f, .644f);
                b.Lens(point, s * X, .019f, alloy, 6);
            }
        }
    }

    static void Fascia(RoverMesh b, int id)
    {
        // Lens housings protrude beyond the broad pressure tub in both side and three-quarter views.
        for (int s = -1; s <= 1; s += 2)
        {
            var inner = P(s * .56f, .59f, 2.526f);
            var outer = P(s * 1.08f, .57f, 2.395f);
            Vector3 toward = (Z + s * X * .22f).normalized;
            b.Face(
                inner + Y * .02f,
                outer + Y * .055f,
                outer - Y * .17f,
                inner - Y * .18f,
                toward,
                black
            );
            b.Bar(inner + Y * .023f, outer + Y * .062f, .024f, light, 7);
            b.Bar(outer + Y * .064f, outer - Y * .086f, .022f, light, 7);
            for (int j = 0; j < 3; j++)
            {
                var p = Vector3.Lerp(inner, outer, .25f + .23f * j) - Y * .049f + toward * .022f;
                b.Bar(p - toward * .031f, p, .048f, alloy, 10);
                b.Lens(p + toward * .004f, toward, .035f, light, 12);
            }
            b.Bar(P(s * .50f, -.071f, 2.58f), P(s * .98f, -.01f, 2.545f), .053f, graphite, 8);
            b.Bar(P(s * .98f, -.01f, 2.545f), P(s * 1.13f, .22f, 2.39f), .052f, graphite, 8);
            Vector3 eye = P(s * .66f, .033f, 2.581f);
            b.Bar(eye - X * .075f, eye - X * .075f - Y * .10f, .024f, color[id]);
            b.Bar(eye - X * .075f - Y * .10f, eye + X * .075f - Y * .10f, .024f, color[id]);
            b.Bar(eye + X * .075f - Y * .10f, eye + X * .075f, .024f, color[id]);
        }
        b.Face(
            P(-.68f, -.19f, 2.35f),
            P(.68f, -.19f, 2.35f),
            P(.87f, .08f, 2.60f),
            P(-.87f, .08f, 2.60f),
            Z,
            alloy
        );
        for (int j = -2; j <= 2; j++)
            b.Box(
                P(j * .21f, -.012f, 2.529f),
                P(.086f, .062f, .020f),
                graphite,
                Quaternion.Euler(-44, 0, 0)
            );
        b.Box(P(0, .36f, 2.544f), P(.92f, .159f, .037f), graphite);
        for (int k = 0; k < 3; k++)
            b.Box(P(0, .307f + k * .045f, 2.57f), P(.82f, .010f, .026f), alloy);
        for (int s = -1; s <= 1; s += 2)
        {
            var path = new[]
            {
                P(s * .24f, .739f, 1.25f),
                P(s * .28f, .781f, 1.57f),
                P(s * .33f, .679f, 2.06f),
                P(s * .38f, .497f, 2.43f),
            };
            for (int j = 0; j < path.Length - 1; j++)
            {
                float width = id == 1 ? .080f : .041f;
                var a = path[j];
                var c = path[j + 1];
                b.Face(
                    a - X * width,
                    a + X * width,
                    c + X * width,
                    c - X * width,
                    Y,
                    id == 0 ? graphite : enamel
                );
            }
        }
    }

    static void Cabin(RoverMesh b, int id, bool glazing, bool detailed)
    {
        float low = .90f,
            high = detailed ? 2.04f : 1.51f;
        Vector3 Point(int side, int corner, bool roof)
        {
            float z = roof ? (corner == 0 ? -1.23f : .82f) : (corner == 0 ? -1.71f : 1.52f);
            return P(side * (roof ? .88f : 1.16f), roof ? high : low, z);
        }
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 rear = Point(side, 0, false),
                front = Point(side, 1, false),
                a = Point(side, 0, true),
                c = Point(side, 1, true);
            if (glazing)
            {
                b.Face(rear, front, c, a, side * X, enamel);
                continue;
            }
            b.Bar(rear, a, .068f, graphite, 7);
            b.Bar(front, c, .074f, graphite, 7);
            b.Bar(a, c, .062f, color[id], 7);
            b.Bar(rear, front, .059f, alloy, 7);
            b.Bar(P(side * 1.16f, low, .11f), P(side * .88f, high, -.08f), .040f, black);
            b.Bar(rear, Vector3.Lerp(a, c, .43f), .039f, graphite);
        }
        for (int end = 0; end < 2; end++)
        {
            Vector3 loL = Point(-1, end, false),
                loR = Point(1, end, false),
                hiL = Point(-1, end, true),
                hiR = Point(1, end, true);
            if (glazing)
                b.Face(loL, loR, hiR, hiL, end == 0 ? -Z : Z, enamel);
            else
            {
                b.Bar(hiL, hiR, .063f, graphite, 7);
                b.Bar(loL, loR, .055f, graphite, 7);
                if (end == 1)
                    b.Bar(
                        Vector3.Lerp(loL, loR, .52f),
                        Vector3.Lerp(hiL, hiR, .52f),
                        .027f,
                        graphite
                    );
            }
        }
        if (glazing)
        {
            b.Face(
                Point(-1, 0, true),
                Point(1, 0, true),
                Point(1, 1, true),
                Point(-1, 1, true),
                Y,
                enamel
            );
            return;
        }
        b.Box(P(0, high + .046f, .74f), P(1.93f, .10f, .29f), id == 0 ? enamel : color[id]);
        b.Box(P(0, high + .045f, -1.19f), P(1.91f, .099f, .19f), graphite);
        b.Box(P(0, .855f, -.12f), P(2.11f, .065f, 2.87f), graphite);
        b.Box(P(0, low + .06f, 1.19f), P(1.87f, .16f, .33f), black);
        if (detailed)
        {
            Quaternion face = Quaternion.Euler(15, 0, 0);
            b.Box(P(-.07f, 1.22f, 1.20f), P(.50f, .20f, .08f), graphite, face);
            b.Box(P(-.07f, 1.222f, 1.157f), P(.455f, .158f, .012f), black, face);
            for (int i = 0; i < 5; i++)
            {
                float x = .38f + i * .083f;
                b.Bar(P(x, 1.011f, 1.12f), P(x, 1.042f, 1.09f), .019f, alloy);
                b.Box(P(x, 1.053f, 1.088f), P(.046f, .026f, .034f), i == 4 ? color[2] : black);
            }
        }
        b.Box(
            P(-.53f, low + .151f, 1.19f),
            P(.45f, .037f, .16f),
            blue,
            Quaternion.Euler(-18, 0, 0)
        );
        for (int side = -1; side <= 1; side += 2)
        {
            for (int j = 0; j < 4; j++)
                b.Box(
                    P(side * (.31f + j * .14f), high + .080f, .906f),
                    P(.096f, .055f, .036f),
                    light
                );
            for (int row = 0; row < (detailed ? 2 : 1); row++)
            {
                float z = row == 0 ? .57f : -.82f;
                b.Box(P(side * .53f, .68f, z), P(.55f, .16f, .56f), seat);
                b.Box(
                    P(side * .53f, .91f, z - .30f),
                    P(.55f, .59f, .14f),
                    seat,
                    Quaternion.Euler(-10, 0, 0)
                );
                b.Box(P(side * .53f, 1.15f, z - .35f), P(.38f, .22f, .12f), graphite);
                if (!detailed)
                {
                    // Opponents have a seated driver and navigator beneath their own greenhouse.
                    b.Oval(P(side * .52f, 1.0f, z), P(.47f, .50f, .33f), color[id]);
                    b.Oval(P(side * .52f, 1.30f, z), P(.39f, .38f, .35f), enamel);
                    b.Oval(P(side * .52f, 1.31f, z + .139f), P(.33f, .154f, .14f), graphite);
                    b.Bar(
                        P(side * .52f - .145f, 1.14f, z + .16f),
                        P(side * .52f + .02f, .90f, z + .16f),
                        .028f,
                        black
                    );
                }
            }
        }
    }

    static void Gear(RoverMesh b, int id)
    {
        float roof = id == 0 ? 2.04f : 1.51f;
        if (id == 0 || id == 2)
        {
            // Rear service drawer, two recovery boards, a tubular roof rack and telescopic radio mast.
            b.Box(P(0, .64f, -1.95f), P(1.50f, .23f, .49f), graphite);
            for (int j = 0; j < 2; j++)
            {
                b.Box(P(.39f, .79f + j * .05f, -1.94f), P(.63f, .055f, .35f), color[id]);
                for (int i = 0; i < 5; i++)
                    b.Box(P(.15f + i * .114f, .849f, -1.948f), P(.055f, .028f, .27f), black);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                b.Bar(
                    P(side * .81f, roof + .13f, -1.16f),
                    P(side * .81f, roof + .13f, -.36f),
                    .029f,
                    alloy
                );
                b.Bar(
                    P(side * .81f, roof + .01f, -1.16f),
                    P(side * .81f, roof + .13f, -1.16f),
                    .025f,
                    graphite
                );
            }
            for (int j = 0; j < 4; j++)
                b.Bar(
                    P(-.81f, roof + .13f, -1.16f + j * .242f),
                    P(.81f, roof + .13f, -1.16f + j * .242f),
                    .026f,
                    alloy
                );
            Vector3 radioHousing = new Vector3(0.40f, 0.16f, 0.46f);
            b.Box(P(-.50f, roof + .202f, -.75f), radioHousing, graphite);
            b.Bar(
                P(-.66f, roof + .25f, -.90f),
                P(-.68f, roof + (id == 0 ? .76f : .58f), -1.10f),
                .014f,
                alloy,
                5
            );
        }
        if (id == 1 || id == 3)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 low = P(s * .85f, .54f, -1.87f),
                    high = P(s * .89f, id == 1 ? 1.08f : 1.25f, -2.18f);
                b.Bar(low, high, .060f, graphite);
                if (id == 1)
                {
                    b.Face(
                        low + Z * .34f,
                        high + Z * .12f,
                        high - Z * .11f,
                        low - Z * .13f,
                        s * X,
                        color[id]
                    );
                    b.Face(
                        low + Z * .34f,
                        low - Z * .13f,
                        high - Z * .11f,
                        high + Z * .12f,
                        -s * X,
                        color[id]
                    );
                }
            }
            if (id == 3)
            {
                b.Box(
                    P(0, 1.28f, -2.14f),
                    P(2.77f, .09f, .38f),
                    graphite,
                    Quaternion.Euler(-7, 0, 0)
                );
                for (int s = -1; s <= 1; s += 2)
                    b.Box(P(s * 1.36f, 1.30f, -2.16f), P(.055f, .28f, .48f), color[id]);
            }
        }
        if (id == 2)
        {
            b.Bar(P(.93f, .81f, .97f), P(.94f, 1.84f, .80f), .092f, graphite, 8);
            b.Box(P(.94f, 1.84f, .74f), P(.27f, .19f, .33f), black);
            b.Box(P(.94f, 1.86f, .91f), P(.22f, .10f, .027f), alloy);
        }
    }

    public void Dispose()
    {
        if (--users > 0)
            return;
        foreach (var m in owned)
            UnityEngine.Object.Destroy(m);
        UnityEngine.Object.Destroy(paint);
        UnityEngine.Object.Destroy(window);
        library = null;
    }
}
