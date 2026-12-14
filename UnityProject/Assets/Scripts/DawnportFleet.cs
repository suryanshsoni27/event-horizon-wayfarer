using UnityEngine;
using F = RoverMesh.Finish;
using M = MotorPanels;
using S = MotorPanels.Section;

// Surveyed dimensions fit the original 4.4 m lane headway. Only the body and steering
// assemblies are animated. The fleet shares its contact tires and a single paint material.
internal sealed partial class DawnportFleet : System.IDisposable
{
    readonly Material paint,
        laminate;
    readonly Mesh[] windscreens = new Mesh[4];
    readonly Mesh[] bodies = new Mesh[4];
    readonly MotorFootprint tires = new MotorFootprint(.846f, 1.246f, .377f, 2);
    readonly MotorFootprint skirt = new MotorFootprint(.846f, 1.246f, .377f, 0);
    readonly Mesh tire;
    readonly MaterialPropertyBlock lightState = new MaterialPropertyBlock();
    static readonly int Braking = Shader.PropertyToID("_Brake"),
        Wet = Shader.PropertyToID("_Wet");
    static readonly Vector3 X = Vector3.right,
        Y = Vector3.up,
        Z = Vector3.forward;

    static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

    static Vector4 R(float w, float low, float high, float z) => new Vector4(w, low, high, z);

    static readonly F[] Cars =
    {
        M.Paint(0xfbac2f),
        M.Paint(0x337f83),
        M.Paint(0xda3926),
        M.Paint(0xc2c9c7),
    };
    static readonly string[] names =
    {
        "Gannet / airport wagon",
        "Barge / postal float",
        "Oriel / night fastback",
        "Aster / port express",
    };

    public DawnportFleet()
    {
        paint = new Material(Resources.Load<Shader>("RoverCoachwork"))
        {
            name = "Port motor pool / hardcoat",
        };
        M.Bind(paint);
        laminate = new Material(Resources.Load<Shader>("StormbreakGlazing"));
        laminate.SetFloat("_VehicleGlass", 1);
        laminate.SetFloat("_Tint", .77f);
        tire = RoadWheel();
    }

    public sealed class Car
    {
        public Transform root;
        public Transform[] hubs;
        public MeshRenderer body;
        public float angle,
            lean,
            pitch;
        public bool hover;
    }

    public Car Create(Transform parent, int id)
    {
        MeshRenderer fit(Transform t, Mesh m)
        {
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = m;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = paint;
            return r;
        }
        var c = new Car { hover = id == 1 };
        c.root = new GameObject(names[id]).transform;
        c.root.SetParent(parent, false);
        (c.hover ? skirt : tires).Place(c.root, -.012f);
        var mount = new GameObject("Body isolators").transform;
        mount.SetParent(c.root, false);
        if (!bodies[id])
            bodies[id] = Coach(id, out windscreens[id]);
        c.body = fit(mount, bodies[id]);
        var glass = new GameObject("Transit / laminated canopy").transform;
        glass.SetParent(mount, false);
        var panes = fit(glass, windscreens[id]);
        panes.sharedMaterial = laminate;
        panes.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        if (c.hover)
            return c;
        c.hubs = new Transform[4];
        for (int j = 0; j < 4; j++)
        {
            var hub = new GameObject("Dawnport / hub").transform;
            hub.SetParent(c.root, false);
            hub.localPosition = P((j % 2 == 0 ? -1 : 1) * .846f, .376f, j < 2 ? 1.244f : -1.247f);
            fit(hub, tire);
            c.hubs[j] = hub;
        }
        return c;
    }

    public void Animate(
        Car c,
        float dt,
        float travel,
        float speed,
        float bend,
        bool brake,
        float rain,
        float time
    )
    {
        lightState.SetFloat(Braking, brake ? 1 : 0);
        lightState.SetFloat(Wet, rain * .81f);
        c.body.SetPropertyBlock(lightState);
        float approach = 1 - Mathf.Exp(-dt * 5.8f);
        c.lean = Mathf.Lerp(c.lean, Mathf.Clamp(-bend * speed * .018f, -1.72f, 1.72f), approach);
        var body = c.body.transform;
        c.pitch = Mathf.Lerp(c.pitch, brake ? Mathf.Min(.78f, speed * .42f) : 0, approach);
        body.localRotation = Quaternion.Euler(c.pitch, 0, c.lean);
        if (c.hover)
        {
            body.localPosition = Y * (.081f + .038f * Mathf.Sin(time * 2.1f));
            return;
        }
        c.angle = Mathf.Repeat(c.angle + travel / .377f * Mathf.Rad2Deg, 360);
        for (int i = 0; i < 4; i++)
            c.hubs[i].localRotation = Quaternion.Euler(
                c.angle,
                i < 2 ? Mathf.Clamp(bend, -25, 25) : 0,
                0
            );
    }

    static Mesh Coach(int id, out Mesh windscreen)
    {
        var b = new RoverMesh();
        bool van = id == 1,
            coupe = id == 2,
            taxi = id == 0;
        F paint = Cars[id],
            roof = van ? M.Ceramic
            : taxi ? M.Seam
            : paint;
        float top =
            van ? 1.72f
            : coupe ? 1.269f
            : taxi ? 1.529f
            : 1.414f;
        float hood =
            van ? .823f
            : coupe ? .622f
            : .733f;
        float rear =
            van ? -.127f
            : coupe ? -.713f
            : taxi ? -1.27f
            : -.92f;
        float front =
            van ? .71f
            : coupe ? .169f
            : taxi ? .369f
            : .288f;
        float back =
            van ? -.27f
            : coupe ? -1.734f
            : -1.824f;
        float toe =
            van ? 1.601f
            : coupe ? 1.25f
            : 1.315f;
        if (!van)
            Saloon(b, paint, coupe, taxi, hood);
        else
        {
            b.Shell(
                new[]
                {
                    R(.757f, .217f, .40f, -2.035f),
                    R(.924f, .143f, .434f, -1.75f),
                    R(.856f, .126f, .404f, .65f),
                    R(.925f, .178f, .365f, 1.67f),
                    R(.733f, .198f, .304f, 2.077f),
                },
                M.Carbon
            );
            b.Shell(
                new[]
                {
                    R(.75f, .302f, .752f, -2.027f),
                    R(.935f, .336f, .886f, -1.751f),
                    R(.94f, .354f, .929f, -1.27f),
                    R(.903f, .281f, .883f, -.41f),
                    R(.894f, .302f, .837f, .638f),
                    R(.943f, .294f, hood + .075f, 1.299f),
                    R(.922f, .257f, hood, 1.773f),
                    R(.721f, .283f, hood - .068f, 2.032f),
                },
                paint,
                .134f
            );
        }
        windscreen = Canopy(b, id, back, rear, front, toe, top, hood, paint, roof);
        if (van)
        {
            b.Shell(
                new[]
                {
                    R(.852f, .556f, 1.638f, -1.977f),
                    R(.91f, .548f, 1.842f, -1.784f),
                    R(.91f, .556f, 1.838f, -.322f),
                    R(.864f, .614f, 1.662f, -.141f),
                },
                paint,
                .10f
            );
            b.Box(P(0, 1.242f, -1.981f), P(1.436f, 1.036f, .05f), M.Tub);
            b.Mark(P(0, 1.289f, -2.01f), -X * .528f, Y * .237f, 3, 1, M.Stencil);
            b.Box(P(0, .216f, .002f), P(1.27f, .128f, 3.044f), M.Tub);
        }
        if (taxi)
        {
            b.Shell(
                new[]
                {
                    R(.37f, top - .01f, top + .13f, -.51f),
                    R(.354f, top + .008f, top + .166f, -.396f),
                    R(.289f, top - .009f, top + .1f, -.239f),
                },
                M.Tub
            );
            b.Box(P(0, top + .091f, -.237f), P(.49f, .056f, .012f), M.Signal);
            b.Box(P(0, top + .05f, -.52f), P(.571f, .058f, .018f), M.Signal);
        }
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 v(float x, float y, float z) => P(x * s, y, z);
            var side = X * s;
            if (van)
            {
                b.Box(v(.917f, 1.311f, -1.098f), P(.024f, .655f, 1.383f), M.Tub);
                b.Mark(v(.935f, 1.312f, -1.104f), -s * Z * .61f, Y * .255f, 1, 2, M.Stencil);
                M.Wing(
                    b,
                    s,
                    M.Ceramic,
                    M.Tub,
                    M.Carbon,
                    new S(-1.875f, .72f, .924f, .198f, .383f),
                    new S(-1.496f, .71f, 1.015f, .14f, .58f),
                    new S(1.528f, .71f, 1.022f, .14f, .583f),
                    new S(1.881f, .71f, .956f, .197f, .446f)
                );
                b.Bar(v(1.02f, .292f, -1.54f), v(1.022f, .292f, 1.524f), .027f, M.White, 6);
                for (int j = 0; j < 7; j++)
                    b.Bar(
                        v(1.03f, .394f, .8f - j * .21f),
                        v(1.03f, .494f, .871f - j * .21f),
                        .029f,
                        M.Seam,
                        5
                    );
            }
            if (!van && !coupe)
                b.Mark(v(.944f, .514f, .075f), -Z * s * .332f, Y * .137f, id, 2, M.Stencil);
            var stem = v(.957f, coupe ? .857f : .993f, .755f);
            b.Bar(stem - v(.217f, .09f, -.043f), stem, .018f, M.Carbon, 6);
            b.Oval(stem, P(.234f, .098f, .159f), paint);
            b.Lens(stem - Z * .076f, -Z, .041f, M.Window, 10);
            b.Bar(stem + Z * .059f, stem + side * .089f + Z * .044f, .009f, M.Signal, 5);
            Headlamps(b, s, id, hood);
            b.Bar(v(.74f, .726f, -2.028f), v(.907f, .746f, -1.805f), .048f, M.Tail, 7);
            b.Bar(v(.788f, .693f, -2.053f), v(.001f, .67f, -2.052f), .029f, M.Run, 6);
        }
        b.Box(P(0, .331f, 2.058f), P(.866f, .165f, .064f), M.Carbon);
        b.Mark(P(0, .321f, 2.094f), X * .151f, Y * .067f, id, 2, M.Stencil);
        b.Mark(P(0, .465f, -2.049f), -X * .204f, Y * .091f, id, 2, M.Stencil);
        return b.FinishMesh(names[id]);
    }

    static Mesh RoadWheel()
    {
        var b = new RoverMesh();
        b.TireRing(
            new[]
            {
                new Vector2(-.137f, .219f),
                new Vector2(-.142f, .313f),
                new Vector2(-.111f, .37f),
                new Vector2(.09f, .377f),
                new Vector2(.119f, .371f),
                new Vector2(.143f, .31f),
                new Vector2(.144f, .234f),
            },
            24,
            M.Sidewall
        );
        for (int s = -1; s <= 1; s += 2)
        {
            var axis = X * s;
            b.Lens(axis * .136f, axis, .239f, M.Seam, 32);
            b.Lens(axis * .138f, axis, .18f, M.Tub, 28);
            b.Lens(axis * .151f, axis, .091f, M.Carbon, 16);
            b.Lens(axis * .156f, axis, .047f, M.Satin, 16);
            b.Lens(axis * .159f, axis, .039f, M.Seam, 16);
            b.Lens(axis * .16f, axis, .021f, M.Ember, 10);
            Vector3 at(float a, float r, float x) => P(x * s, r * Mathf.Cos(a), r * Mathf.Sin(a));
            for (int i = 0; i < 36; i++)
            {
                float t = i * Mathf.PI / 18f,
                    u = t + Mathf.PI / 18f;
                b.Face(
                    at(t, .212f, .143f),
                    at(u, .212f, .143f),
                    at(u, .228f, .15f),
                    at(t, .228f, .15f),
                    axis,
                    M.Satin
                );
                b.Face(
                    at(t, .238f, .148f),
                    at(u, .238f, .148f),
                    at(u, .245f, .148f),
                    at(t, .245f, .148f),
                    axis,
                    M.Tub
                );
                if (i % 6 != 0)
                    continue;
                var joint = at(t + .064f, .128f, .158f);
                b.Bar(at(t, .063f, .147f), joint, .024f, M.Satin, 5);
                b.Bar(joint, at(t + .44f, .221f, .144f), .013f, M.Satin, 5);
                b.Bar(joint, at(t + .125f, .221f, .142f), .011f, M.Satin, 5);
                b.Lens(at(t, .065f, .162f), axis, .008f, M.Satin, 6);
            }
        }
        return b.FinishMesh("Coastal / fan wheel");
    }

    public void Dispose()
    {
        foreach (var m in bodies)
            if (m)
                Object.Destroy(m);
        tires.Dispose();
        skirt.Dispose();
        if (tire)
            Object.Destroy(tire);
        if (paint)
            Object.Destroy(paint);
        foreach (var m in windscreens)
            if (m)
                Object.Destroy(m);
        if (laminate)
            Object.Destroy(laminate);
    }
}
