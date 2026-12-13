using System;
using System.Collections.Generic;
using UnityEngine;

// Only the field station within approach range gets meshes, lights and animated instruments.
public sealed class StoryStation : IDisposable
{
    const int Metal = 0,
        Enamel = 1,
        Dark = 2,
        Glass = 3,
        Teal = 4,
        Copper = 5,
        Violet = 6,
        Solar = 7;
    readonly FrontierArt art = new FrontierArt();
    readonly List<Bounds> solids = new List<Bounds>();
    readonly Transform rotor,
        probe,
        lampA,
        lampB;
    readonly Light workLight;
    readonly FieldArchivist archivist;
    readonly StoryOutcrops rocks;
    public int OutcropCount => rocks.Count;
    public int ArchivistPoses => archivist.Poses;
    readonly int form;
    float phase;
    Vector3 probeLocal,
        probeVelocity;
    float flightTime;
    public readonly PlanetExpedition.Planet Planet;
    public readonly Transform Root;
    public bool InFlight { get; private set; }
    public bool SampleReady { get; private set; }
    public int NativeSteps { get; private set; }
    public Vector3 SampleWorld => Planet.body.P + probeLocal;
    public bool LeftLit => lampA.gameObject.activeSelf;
    public bool RightLit => lampB.gameObject.activeSelf;

    public StoryStation(PlanetExpedition.Planet planet)
    {
        Planet = planet;
        form = planet.story.Form;
        Root = new GameObject(planet.story.Text.place).transform;
        Root.SetParent(planet.root.transform, false);
        Root.SetLocalPositionAndRotation(planet.storySite.Center, planet.storySite.Rotation);
        art.porcelain.SetColor(
            "_BaseColor",
            Color.Lerp(new Color(0.78f, 0.75f, 0.64f), planet.story.Pigment, 0.45f)
        );
        art.glass.SetColor(
            "_BaseColor",
            Color.Lerp(planet.story.Pigment, new Color(0.17f, 0.27f, 0.31f), 0.55f)
        );
        art.glass.SetFloat("_ClearCoat", 0.86f);
        var frame = new FrontierArt.Batch();
        var moving = new FrontierArt.Batch();
        Vector3 monument = Local(StoryLanding.Monument);
        var pedestal = monument + Vector3.up * 0.13f;
        float footing = monument.y - 0.6f;
        for (int i = 0; i < 12; i++)
        {
            Vector3 rim = Around(i, 12) * 3.8f;
            footing = Mathf.Min(
                footing,
                Local(StoryLanding.Monument + new Vector2(rim.x, rim.z)).y - 0.24f
            );
        }
        float deck = pedestal.y + 0.75f;
        frame.Cylinder(
            new Vector3(monument.x, (footing + deck) / 2, monument.z),
            3.8f,
            deck - footing,
            Metal
        );
        frame.Ring(pedestal + Vector3.up * 0.83f, 3.57f, 0.13f, Copper, 32);
        solids.Add(new Bounds(monument + Vector3.up * 3.5f, new Vector3(6.4f, 8, 6.4f)));
        Vector3 axis;
        switch (form)
        {
            case 0:
                axis = Tidewheel(frame, moving, monument);
                break;
            case 1:
                axis = Conservatory(frame, moving, monument);
                break;
            case 2:
                axis = Kiln(frame, moving, monument);
                break;
            case 3:
                axis = SunSail(frame, moving, monument);
                break;
            case 4:
                axis = ListeningArray(frame, moving, monument);
                break;
            default:
                axis = Mirror(frame, moving, monument);
                break;
        }
        rotor = art.Render(Root, moving, "Field instrument");
        rotor.localPosition = axis;
        Desk(frame, StoryLanding.Log, Teal);
        Desk(frame, StoryLanding.Launcher, Copper);
        Desk(frame, StoryLanding.Left, Teal);
        Desk(frame, StoryLanding.RightDesk, Copper);
        var exhibit = Local(StoryLanding.Log + new Vector2(-2.1f, 0));
        StoryExhibit.Build(frame, exhibit, planet.story);
        Vector3 lampPost = exhibit + new Vector3(-0.99f, 0, 0.38f);
        frame.Beam(lampPost, lampPost + Vector3.up * 2.64f, 0.07f, Metal);
        frame.Beam(
            lampPost + Vector3.up * 2.6f,
            lampPost + new Vector3(0.75f, 2.6f, 0),
            0.08f,
            Metal
        );
        frame.Box(
            lampPost + new Vector3(0.73f, 2.52f, 0),
            new Vector3(0.38f, 0.12f, 0.24f),
            Enamel
        );
        frame.Box(
            lampPost + new Vector3(0.73f, 2.445f, 0),
            new Vector3(0.30f, 0.035f, 0.21f),
            Copper
        );
        var lamp = new GameObject("Exhibit task light").AddComponent<Light>();
        lamp.transform.SetParent(Root, false);
        lamp.transform.localPosition = lampPost + new Vector3(0.73f, 2.37f, 0);
        lamp.type = LightType.Point;
        lamp.range = 5;
        lamp.intensity = 7;
        lamp.color = new Color(1, 0.83f, 0.66f);
        solids.Add(new Bounds(exhibit + Vector3.up * 0.43f, new Vector3(2.1f, 0.86f, 1.05f)));
        DressSurvey(frame, planet.story.Seed);
        art.Render(Root, frame, "Station structures");
        lampA = Lamp(StoryLanding.Left, Teal, "Record A");
        lampB = Lamp(StoryLanding.RightDesk, Copper, "Record B");
        var sampler = new FrontierArt.Batch();
        sampler.Orb(Vector3.zero, new Vector3(0.62f, 0.40f, 0.62f), Enamel);
        sampler.Cylinder(Vector3.up * 0.11f, 0.26f, 0.24f, Metal);
        sampler.Ring(Vector3.up * 0.22f, 0.22f, 0.055f, Teal, 16);
        for (int k = 0; k < 3; k++)
        {
            Vector3 d = Around(k, 3);
            sampler.Beam(d * 0.14f, d * 0.43f - Vector3.up * 0.18f, 0.075f, Metal);
            sampler.Orb(d * 0.43f - Vector3.up * 0.18f, new Vector3(0.16f, 0.07f, 0.16f), Copper);
        }
        probe = art.Render(Root, sampler, "Field sampler");
        workLight = new GameObject("Station work light").AddComponent<Light>();
        workLight.transform.SetParent(Root, false);
        workLight.transform.localPosition = monument + new Vector3(0, 4, -3);
        workLight.type = LightType.Point;
        workLight.color = Color.Lerp(planet.story.Pigment, Color.white, 0.45f);
        workLight.range = 16;
        workLight.intensity = 4;
        rocks = new StoryOutcrops(this);
        archivist = new FieldArchivist(this);
        Tick(0, 0);
    }

    Vector3 Local(Vector2 point, float height = 0) => Planet.storySite.InFrame(point, height);

    public Vector3 World(Vector2 point, float height = 0) =>
        Planet.body.P + Planet.storySite.Point(point, height);

    static Vector3 Around(int n, int count)
    {
        float angle = n * 2 * Mathf.PI / count;
        return new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
    }

    static Vector3 Tidewheel(FrontierArt.Batch b, FrontierArt.Batch wheel, Vector3 p)
    {
        Vector3 hub = p + Vector3.up * 5.4f;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 bearing = hub + Vector3.right * side * 1.45f;
            b.Beam(p + new Vector3(side * 2.8f, 0, -2.9f), bearing, 0.44f, Metal);
            b.Beam(p + new Vector3(side * 2.8f, 0, 2.9f), bearing, 0.44f, Metal);
            b.Cylinder(bearing, 0.61f, 0.50f, Copper, Quaternion.Euler(0, 0, 90));
        }
        wheel.Cylinder(Vector3.zero, 0.52f, 2.85f, Metal, Quaternion.Euler(0, 0, 90));
        for (int i = 0; i < 20; i++)
        {
            float a = i * Mathf.PI / 10,
                next = (i + 1) * Mathf.PI / 10;
            Vector3 r = new Vector3(0, Mathf.Cos(a), Mathf.Sin(a)),
                s = new Vector3(0, Mathf.Cos(next), Mathf.Sin(next));
            for (int k = -1; k <= 1; k += 2)
            {
                Vector3 rim = Vector3.right * k * 0.84f;
                wheel.Beam(rim + r * 3.66f, rim + s * 3.66f, 0.14f, Metal);
                if (i % 2 == 0)
                    wheel.Beam(rim + r * 0.35f, rim + r * 3.62f, 0.09f, Copper);
            }
            wheel.Box(
                r * 3.70f,
                new Vector3(1.87f, 0.16f, 0.80f),
                i % 4 == 0 ? Copper : Enamel,
                Quaternion.Euler(a * Mathf.Rad2Deg, 0, 0)
            );
        }
        return hub;
    }

    static Vector3 Conservatory(FrontierArt.Batch b, FrontierArt.Batch vent, Vector3 p)
    {
        Vector3 center = p + Vector3.up * 1.2f;
        for (int ring = 0; ring < 4; ring++)
        {
            float y = ring * 1.35f,
                r = 3.32f * Mathf.Sqrt(1 - Mathf.Pow(ring / 4.1f, 2));
            b.Ring(center + Vector3.up * y, r, 0.12f, Metal, 18);
            for (int k = 0; k < 12; k++)
            {
                float nr = 3.32f * Mathf.Sqrt(1 - Mathf.Pow((ring + 1) / 4.1f, 2));
                Vector3 lo = center + Around(k, 12) * r + Vector3.up * y;
                Vector3 hi = center + Around(k, 12) * nr + Vector3.up * (y + 1.35f);
                b.Beam(lo, hi, 0.10f, Copper);
                if (ring < 3)
                    b.Beam(
                        lo,
                        center + Around(k + 1, 12) * nr + Vector3.up * (y + 1.35f),
                        0.065f,
                        Enamel
                    );
            }
        }
        b.Orb(center + Vector3.up * 1.15f, new Vector3(6.10f, 6.96f, 6.10f), Glass);
        for (int k = 0; k < 6; k++)
            vent.Box(
                Around(k, 6) * 0.76f,
                new Vector3(1.35f, 0.12f, 0.51f),
                Teal,
                Quaternion.Euler(9, -k * 60, 0)
            );
        return center + Vector3.up * 5.48f;
    }

    static Vector3 Kiln(FrontierArt.Batch b, FrontierArt.Batch fan, Vector3 p)
    {
        for (int k = 0; k < 3; k++)
        {
            Vector3 basePoint = p + Around(k, 3) * 1.78f;
            float h = 5.8f + k * 1.66f;
            b.Cylinder(basePoint + Vector3.up * (h / 2), 0.85f, h, Enamel);
            for (int n = 1; n <= 5; n++)
                b.Ring(
                    basePoint + Vector3.up * (n * h / 5),
                    n == 5 ? 0.98f : 0.86f,
                    0.12f,
                    Metal,
                    16
                );
            b.Cylinder(basePoint + Vector3.up * (h + 0.04f), 0.65f, 0.11f, Dark);
            b.Cylinder(basePoint + Vector3.up * (h + 0.12f), 0.38f, 0.06f, Copper);
            b.Beam(basePoint + Vector3.up * 2, p + new Vector3(0, 3.2f, 0), 0.32f, Metal);
        }
        for (int k = 0; k < 8; k++)
            fan.Box(
                Around(k, 8) * 0.93f,
                new Vector3(1.55f, 0.12f, 0.54f),
                Copper,
                Quaternion.Euler(13, -k * 45, 0)
            );
        return p + Vector3.up * 4.0f;
    }

    static Vector3 SunSail(FrontierArt.Batch b, FrontierArt.Batch sails, Vector3 p)
    {
        b.Cylinder(p + Vector3.up * 3.05f, 0.52f, 6.6f, Metal);
        for (int k = 0; k < 3; k++)
        {
            Vector3 d = Around(k, 3);
            b.Beam(p + d * 2.92f, p + Vector3.up * 5.1f, 0.24f, Copper);
            Quaternion q = Quaternion.Euler(0, -k * 120, 0) * Quaternion.Euler(0, 0, 23);
            sails.Beam(Vector3.zero, q * (Vector3.right * 4.9f), 0.15f, Metal);
            for (int v = 1; v <= 5; v++)
            {
                float width = (6 - v) * 0.42f;
                sails.Box(
                    q * new Vector3(v * 0.8f, 0.07f, 0),
                    new Vector3(0.76f, 0.105f, width + 0.31f),
                    v == 5 ? Copper : Solar,
                    q
                );
                sails.Box(
                    q * new Vector3(v * 0.8f, 0.15f, width * 0.4f),
                    new Vector3(0.66f, 0.035f, 0.034f),
                    Teal,
                    q
                );
            }
        }
        return p + Vector3.up * 6.25f;
    }

    static Vector3 ListeningArray(FrontierArt.Batch b, FrontierArt.Batch rings, Vector3 p)
    {
        for (int k = 0; k < 5; k++)
        {
            Vector3 d = Around(k, 5);
            b.Beam(p + d * 3.1f, p + Vector3.up * 6.2f + d * 0.50f, 0.26f, Enamel);
            b.Cylinder(p + d * 2.32f + Vector3.up * 3.4f, 0.19f, 5.4f, Metal);
            b.Orb(p + d * 2.32f + Vector3.up * 6.12f, new Vector3(0.45f, 0.72f, 0.45f), Teal);
        }
        for (int i = 0; i < 3; i++)
            rings.Ring(
                Vector3.up * (0.62f * i),
                2.50f - i * 0.43f,
                0.16f,
                i == 1 ? Teal : Metal,
                32
            );
        rings.Orb(Vector3.zero, new Vector3(1.28f, 2.04f, 1.28f), Glass);
        return p + Vector3.up * 6.12f;
    }

    static Vector3 Mirror(FrontierArt.Batch b, FrontierArt.Batch dish, Vector3 p)
    {
        for (int k = 0; k < 3; k++)
            b.Beam(p + Around(k, 3) * 2.67f, p + Vector3.up * 4.65f, 0.46f, Metal);
        for (int k = 0; k < 16; k++)
        {
            Vector3 d = Around(k, 16);
            dish.Beam(Vector3.zero, d * 3.3f + Vector3.up * 0.9f, 0.10f, Copper);
            for (int t = 1; t <= 3; t++)
            {
                Quaternion turn =
                    Quaternion.Euler(0, -k * 22.5f, 0) * Quaternion.Euler(0, 0, t * 7);
                dish.Box(
                    d * t * 0.97f + Vector3.up * (0.105f * t * t),
                    new Vector3(1.0f, 0.10f, 0.34f * t),
                    Glass,
                    turn
                );
            }
        }
        dish.Ring(Vector3.up * 0.92f, 3.26f, 0.13f, Enamel, 32);
        dish.Cylinder(Vector3.up * 1.1f, 0.11f, 2.24f, Metal);
        dish.Orb(Vector3.up * 2.24f, Vector3.one * 0.39f, Teal);
        return p + Vector3.up * 4.9f;
    }

    void Desk(FrontierArt.Batch b, Vector2 point, int light)
    {
        Vector3 p = Local(point);
        b.Cylinder(p + Vector3.up * 0.14f, 0.77f, 0.54f, Dark);
        b.Box(p + Vector3.up * 0.63f, new Vector3(0.88f, 1.1f, 0.60f), Enamel);
        var tilt = Quaternion.Euler(-17, 0, 0);
        b.Box(p + Vector3.up * 1.24f, new Vector3(1.06f, 0.57f, 0.36f), Metal, tilt);
        b.Box(p + new Vector3(0, 1.26f, -0.185f), new Vector3(0.85f, 0.38f, 0.045f), Glass, tilt);
        for (int row = 0; row < 3; row++)
            b.Box(
                p + new Vector3(-0.06f, 1.13f + row * 0.09f, -0.20f - row * 0.027f),
                new Vector3(0.48f + row * 0.08f, 0.024f, 0.035f),
                light,
                tilt
            );
        solids.Add(new Bounds(p + Vector3.up * 0.72f, new Vector3(1.05f, 1.5f, 0.73f)));
    }

    void DressSurvey(FrontierArt.Batch b, int seed)
    {
        var dice = new System.Random(seed);
        for (int i = 0; i < 18; i++)
        {
            float side = i % 2 == 0 ? 1 : -1;
            float x = side * (17 + (float)dice.NextDouble() * 8);
            float z = -14 + (float)dice.NextDouble() * 56;
            Vector3 p = Local(new Vector2(x, z));
            float h = 0.8f + (float)dice.NextDouble() * 2.3f;
            if (form / 2 == 0)
            {
                // Reed floats and survey stakes trace the edge of the original landing.
                for (int j = 0; j < 4; j++)
                {
                    Vector3 stem = p + Around(j, 4) * 0.38f;
                    b.Beam(stem, stem + new Vector3(0.16f * j, h * 0.76f, 0.12f), 0.045f, Metal);
                    b.Orb(
                        stem + new Vector3(0.16f * j, h * 0.80f, 0.12f),
                        new Vector3(0.12f, 0.48f, 0.12f),
                        Copper
                    );
                }
            }
            else if (form / 2 == 1)
            {
                for (int j = 0; j < 3; j++)
                    b.Box(
                        p + new Vector3(0, j * h * 0.14f, 0),
                        new Vector3(1.38f - j * 0.22f, h * 0.21f, 0.94f - j * 0.12f),
                        j == 1 ? Copper : Enamel,
                        Quaternion.Euler(2, i * 21, 3)
                    );
            }
            else
            {
                for (int j = 0; j < 3; j++)
                {
                    Vector3 d = Around(j, 3) * 0.43f;
                    b.Add(
                        ProductionGeometry.PressureHull,
                        p + d + Vector3.up * h * 0.36f,
                        new Vector3(0.46f, h * 0.80f, 0.52f),
                        j == 0 ? Glass : Enamel,
                        Quaternion.Euler(j * 6, 0, j * 8)
                    );
                }
            }
        }
        for (int k = -1; k <= 1; k += 2)
        {
            Vector3 b0 = Local(new Vector2(k * 7, -28));
            b.Cylinder(b0 + Vector3.up * 0.25f, 0.23f, 0.56f, Metal);
            b.Orb(b0 + Vector3.up * 0.58f, new Vector3(0.32f, 0.15f, 0.32f), Teal);
        }
    }

    Transform Lamp(Vector2 desk, int material, string name)
    {
        var b = new FrontierArt.Batch();
        b.Cylinder(Vector3.up * 1.59f, 0.23f, 0.17f, material);
        b.Ring(Vector3.up * 1.67f, 0.32f, 0.035f, material, 16);
        var lamp = art.Render(Root, b, name);
        lamp.localPosition = Local(desk);
        return lamp;
    }

    public Vector3 Resolve(Vector3 focus, float radius) =>
        rocks.Ground(StructureContacts.Resolve(Root, solids, focus, radius), radius);

    public Vector3 ClearCamera(Vector3 focus, Vector3 camera)
    {
        var eye = focus + Planet.storySite.Up * 0.8f;
        return rocks.ClearCamera(eye, StructureContacts.ClearCamera(Root, solids, eye, camera));
    }

    public void Launch()
    {
        var layout = Planet.storySite;
        probeLocal = layout.Point(StoryLanding.Launcher, 1.95f);
        probeVelocity = layout.Up * 5.1f + layout.Forward * 3.65f + layout.Right * 1.12f;
        flightTime = 0;
        InFlight = true;
        SampleReady = false;
    }

    public void Step(float dt)
    {
        if (!InFlight)
            return;
        var state = DefenseGame.Make(Planet.body.P + probeLocal, probeVelocity);
        PlanetExpedition.StepMode(ref state, Vector3.zero, dt, 1);
        probeLocal = DefenseGame.Pos(state) - Planet.body.P;
        probeVelocity = DefenseGame.Vel(state);
        NativeSteps++;
        flightTime += dt;
        if (state.captured != 0 || flightTime > 16)
        {
            InFlight = false;
            SampleReady = state.captured == 2;
            if (SampleReady)
            {
                Vector3 normal = probeLocal.normalized;
                probeLocal =
                    normal
                    * (
                        (float)Planet.body.radius
                        + PlanetExpedition.Height(normal, Planet.body.seed, Planet.body.radius)
                        + 0.31f
                    );
            }
        }
    }

    public void Recovered()
    {
        SampleReady = false;
    }

    public void Tick(float dt, int stage, Vector3? visitor = null)
    {
        if (visitor.HasValue)
            archivist.Tick(dt, stage, visitor.Value);
        phase = Mathf.Repeat(
            phase
                + dt
                    * (
                        stage == 3 ? 1.8f
                        : stage == 4 ? 0.27f
                        : 0.72f
                    ),
            360
        );
        rotor.localRotation =
            form == 0 ? Quaternion.Euler(phase * 13, 0, 0)
            : form == 5 ? Quaternion.Euler(0, phase * 7, 0) * Quaternion.Euler(25, 0, 0)
            : form == 4 ? Quaternion.Euler(0, phase * 7, 10 + 5 * Mathf.Sin(phase * 0.3f))
            : Quaternion.Euler(0, phase * (form == 2 ? 55 : 12), 0);
        lampA.gameObject.SetActive(stage == 2 || stage == 3);
        lampB.gameObject.SetActive(stage == 2 || stage == 4);
        workLight.color =
            stage == 3 ? new Color(0.43f, 0.94f, 0.85f)
            : stage == 4 ? new Color(1, 0.60f, 0.25f)
            : Color.Lerp(Planet.story.Pigment, Color.white, 0.45f);
        probe.gameObject.SetActive(stage == 1);
        if (stage == 1)
        {
            if (InFlight || SampleReady)
                probe.position = SampleWorld;
            else
                probe.localPosition = Local(StoryLanding.Launcher, 1.68f);
        }
    }

    public void Dispose()
    {
        if (Root != null)
            UnityEngine.Object.Destroy(Root.gameObject);
        rocks.Dispose();
        art.Dispose();
    }
}
