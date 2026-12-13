using System;
using UnityEngine;
using UnityEngine.Rendering;

// The run owns all flight and checkpoint state. This scene is reconstructed from its public pose.
public sealed class StormbreakArt : IDisposable
{
    readonly StormbreakTransportMesh mesh = new StormbreakTransportMesh();
    readonly Transform scene,
        ship,
        boom,
        plug,
        dock,
        port,
        activeGate,
        nextGate;
    readonly Transform[] ducts = new Transform[2],
        fans = new Transform[2];
    readonly LineRenderer cable;
    readonly Renderer shield;
    readonly Renderer[] navigation;
    readonly MaterialPropertyBlock navPulse = new MaterialPropertyBlock();
    static readonly int GlowId = Shader.PropertyToID("_Glow");
    readonly Material shieldMaterial,
        vaporMaterial;
    readonly ParticleSystem vapor;
    readonly Light deckLight,
        searchlight;
    float cableFraction,
        flightClock,
        bladeAngle,
        finaleTime,
        ventCount,
        bank;
    Vector3 previousHeading;
    StormbreakRun.Phase previousPhase;
    bool hasFrame;
    int puff;
    public bool Visible => ship != null && ship.gameObject.activeInHierarchy;
    public int VisibleGates =>
        (activeGate.gameObject.activeInHierarchy ? 1 : 0)
        + (nextGate.gameObject.activeInHierarchy ? 1 : 0);
    public float CableReach { get; private set; }
    public float EngineTilt { get; private set; }
    public int HullTriangles { get; }
    public Vector3 TransportPosition => ship.position;

    public StormbreakArt()
    {
        scene = new GameObject("Stormbreak / rescue operation").transform;
        ship = Child(scene, "LANTERN 07");
        mesh.Hull(ship);
        for (int i = 0; i < 2; i++)
        {
            ducts[i] = mesh.Nacelle(ship);
            ducts[i].localPosition = new Vector3(i == 0 ? -3.26f : 3.26f, 0.34f, 0.28f);
            fans[i] = mesh.Fan(ducts[i]);
        }
        navigation = mesh.RunningLights(ship).GetComponentsInChildren<Renderer>();
        boom = mesh.CouplingArm(ship);
        boom.localPosition = new Vector3(-1.68f, -0.31f, -2.48f);
        plug = mesh.Plug(ship);
        cable = Child(ship, "Shield power umbilical").gameObject.AddComponent<LineRenderer>();
        cable.useWorldSpace = false;
        cable.positionCount = 13;
        cable.startWidth = 0.105f;
        cable.endWidth = 0.083f;
        cable.numCornerVertices = 2;
        cable.numCapVertices = 2;
        cable.sharedMaterial = mesh.CableMaterial;
        cable.generateLightingData = true;
        cable.shadowCastingMode = ShadowCastingMode.Off;
        cable.enabled = false;
        activeGate = mesh.Gate(scene, false);
        nextGate = mesh.Gate(scene, true);
        dock = mesh.DockLights(scene);
        port = mesh.PortSignals(scene);
        deckLight = LightOnShip(
            "Port power coupling lamp",
            new Vector3(-1.85f, 0.85f, -2.24f),
            new Color(1, 0.70f, 0.34f),
            LightType.Point,
            7.5f,
            5
        );
        searchlight = LightOnShip(
            "Approach searchlight",
            new Vector3(0, -1.14f, 4.08f),
            new Color(0.93f, 0.93f, 0.79f),
            LightType.Spot,
            39,
            25
        );
        searchlight.spotAngle = 46;
        searchlight.innerSpotAngle = 23;
        searchlight.transform.localRotation = Quaternion.LookRotation(
            new Vector3(0, -0.39f, 0.92f)
        );

        var shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shell.name = "Field shield / charge front";
        var collider = shell.GetComponent<Collider>();
        collider.enabled = false;
        UnityEngine.Object.Destroy(collider);
        shell.transform.SetParent(ship, false);
        shell.transform.localPosition = Vector3.forward * -0.10f;
        shell.transform.localScale = new Vector3(11.24f, 5.35f, 16.82f);
        shield = shell.GetComponent<Renderer>();
        shieldMaterial = new Material(Shader.Find("Orbit/StormbreakShield"));
        shield.sharedMaterial = shieldMaterial;
        shield.shadowCastingMode = ShadowCastingMode.Off;
        shield.receiveShadows = false;
        vaporMaterial = new Material(Shader.Find("Orbit/VoyagerParticle"));
        vapor = CreateVent();
        foreach (var filter in ship.GetComponentsInChildren<MeshFilter>())
        {
            if (filter.transform == shell.transform)
                continue;
            var m = filter.sharedMesh;
            for (int k = 0; k < m.subMeshCount; k++)
                HullTriangles += (int)m.GetIndexCount(k) / 3;
        }
        scene.gameObject.SetActive(false);
    }

    static Transform Child(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    Light LightOnShip(
        string name,
        Vector3 local,
        Color color,
        LightType kind,
        float range,
        float power
    )
    {
        var light = Child(ship, name).gameObject.AddComponent<Light>();
        light.transform.localPosition = local;
        light.type = kind;
        light.range = range;
        light.color = color;
        light.intensity = power;
        light.shadows = LightShadows.None;
        return light;
    }

    ParticleSystem CreateVent()
    {
        var ps = Child(ship, "Starboard shield manifold / coolant")
            .gameObject.AddComponent<ParticleSystem>();
        var main = ps.main;
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 60;
        main.maxParticles = 70;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startSpeed = 0;
        main.startLifetime = 2.4f;
        var emit = ps.emission;
        emit.enabled = false;
        var shape = ps.shape;
        shape.enabled = false;
        var growth = ps.sizeOverLifetime;
        growth.enabled = true;
        growth.size = new ParticleSystem.MinMaxCurve(
            1,
            new AnimationCurve(
                new Keyframe(0, 0.15f),
                new Keyframe(0.37f, 0.66f),
                new Keyframe(1, 1.15f)
            )
        );
        var fade = ps.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(0.74f, 0.78f, 0.75f), 0),
                new GradientColorKey(new Color(0.63f, 0.61f, 0.58f), 1),
            },
            new[]
            {
                new GradientAlphaKey(0, 0),
                new GradientAlphaKey(0.83f, 0.17f),
                new GradientAlphaKey(0.38f, 0.59f),
                new GradientAlphaKey(0, 1),
            }
        );
        fade.color = gradient;
        var r = ps.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = vaporMaterial;
        r.renderMode = ParticleSystemRenderMode.Billboard;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
        ps.useAutoRandomSeed = false;
        ps.randomSeed = 1707;
        return ps;
    }

    static Quaternion CourseRotation(Vector3 heading, Vector3 up)
    {
        if (up.sqrMagnitude < 0.01f)
            up = Vector3.up;
        up.Normalize();
        if (heading.sqrMagnitude < 0.01f || Vector3.Cross(heading, up).sqrMagnitude < 0.005f)
            heading = PlanetExpedition.SurfaceTangent(up, Vector3.forward);
        return Quaternion.LookRotation(heading, up);
    }

    public void Step(
        StormbreakFrame frame,
        Vector3 pilot,
        float dt,
        int quality,
        bool reducedFlashes
    )
    {
        bool live = frame.phase != StormbreakRun.Phase.Idle;
        if (scene.gameObject.activeSelf != live)
            scene.gameObject.SetActive(live);
        if (!live)
        {
            hasFrame = false;
            return;
        }
        bool first = !hasFrame;
        bool entering = first || frame.phase != previousPhase;
        bool escort = frame.phase == StormbreakRun.Phase.Escort;
        bool alongside = frame.phase == StormbreakRun.Phase.Rendezvous;
        bool success = frame.phase == StormbreakRun.Phase.Success,
            failed = frame.phase == StormbreakRun.Phase.Failed;
        if (first || (entering && frame.phase == StormbreakRun.Phase.Corridor))
        {
            flightClock = frame.elapsed;
            bladeAngle = frame.elapsed * 220;
            bank = 0;
            finaleTime = 0;
            cableFraction = alongside && frame.link > 0 ? 1 : 0;
            ventCount = 0;
            puff = 0;
            vapor.Clear(true);
        }
        dt = Mathf.Clamp(dt, 0, 0.10f);
        flightClock += dt;
        if (entering)
            finaleTime = 0;
        if (success || failed)
            finaleTime = Mathf.Min(14, finaleTime + dt);
        var course = CourseRotation(frame.forward, frame.up);
        Vector3 up = course * Vector3.up,
            forward = course * Vector3.forward,
            right = course * Vector3.right;
        float gust = reducedFlashes ? 0.10f : frame.storm;
        Vector3 location =
            frame.transport
            + up
                * (
                    Mathf.Sin(flightClock * 1.18f) * 0.14f
                    + Mathf.Sin(flightClock * 2.07f) * gust * 0.20f
                );
        if (success)
        {
            // ATC takes over once the escort reaches the arrival lane. Follow a gentle climbing break.
            float u = Mathf.SmoothStep(0, 1, Mathf.Clamp01(finaleTime / 7));
            location +=
                forward * (4 * finaleTime + 0.89f * finaleTime * finaleTime)
                + right * (19 * u)
                + up * (0.21f * finaleTime * finaleTime);
            course =
                Quaternion.AngleAxis(19 * u, up) * course * Quaternion.Euler(-8 * u, 0, -10 * u);
        }
        float turn = first || dt <= 0 ? 0 : Vector3.SignedAngle(previousHeading, forward, up) / dt;
        if (dt > 0)
            bank = Mathf.Lerp(bank, Mathf.Clamp(-turn * 0.23f, -12, 12), 1 - Mathf.Exp(-5 * dt));
        previousHeading = forward;
        float shudder =
            (1 - frame.integrity) * 2
            + gust
                * (Mathf.Sin(flightClock * 2.1f) * 1.42f + Mathf.Sin(flightClock * 3.07f) * 0.6f);
        ship.SetPositionAndRotation(
            location,
            course * Quaternion.Euler(0.5f * Mathf.Sin(flightClock), 0, bank + shudder)
        );
        float toPilot = Vector3.Distance(location, pilot);
        ship.gameObject.SetActive(toPilot < 2400);
        float speed = frame.transportVelocity.magnitude;
        float tilt = success
            ? Mathf.Lerp(21, 71, Mathf.Clamp01(finaleTime / 4))
            : Mathf.Lerp(9, 61, Mathf.InverseLerp(2, 16, speed));
        if (first)
            EngineTilt = tilt;
        else
            EngineTilt = Mathf.Lerp(EngineTilt, tilt, 1 - Mathf.Exp(-2.3f * dt));
        bladeAngle = Mathf.Repeat(
            bladeAngle + dt * (reducedFlashes ? 155 : 332) + dt * speed * 4,
            360
        );
        for (int i = 0; i < 2; i++)
        {
            float stagger =
                (i == 1 && !escort && !success) ? 3.5f * Mathf.Sin(flightClock * 1.9f) : 0;
            ducts[i].localRotation = Quaternion.Euler(EngineTilt + stagger, 0, 0);
            fans[i].localRotation = Quaternion.Euler(0, i == 0 ? bladeAngle : -bladeAngle, 0);
        }

        bool corridor = frame.phase == StormbreakRun.Phase.Corridor;
        GatePose(activeGate, corridor, frame.objective, frame.gateForward, up, frame.gateRadius);
        GatePose(
            nextGate,
            corridor && frame.hasNextGate,
            frame.nextGate,
            frame.nextGateForward,
            up,
            frame.gateRadius
        );
        dock.gameObject.SetActive(alongside || (escort && toPilot < 145));
        if (dock.gameObject.activeSelf)
            dock.SetPositionAndRotation(frame.dock, CourseRotation(forward, up));
        port.gameObject.SetActive(success || (escort && frame.escort > 0.65f));
        if (port.gameObject.activeSelf)
            port.SetPositionAndRotation(frame.port, CourseRotation(forward, up));
        UpdateLink(frame, pilot, dt, alongside);
        UpdateShield(frame, quality, toPilot, reducedFlashes);
        float signal = reducedFlashes
            ? 1.45f
            : 1.2f + 1.1f * Mathf.SmoothStep(0, 1, 0.5f + 0.5f * Mathf.Cos(flightClock * 2.86f));
        navPulse.SetFloat(GlowId, signal);
        foreach (var lens in navigation)
            lens.SetPropertyBlock(navPulse);
        deckLight.enabled = quality > 0 && toPilot < 95;
        deckLight.intensity =
            failed ? 3
            : alongside ? 7
            : 4;
        searchlight.enabled = quality == 2 && toPilot < 150;
        Smoke(
            quality,
            toPilot,
            failed ? 1
                : alongside ? 1 - frame.link
                : escort || success ? 0
                : 0.82f,
            dt
        );
        previousPhase = frame.phase;
        hasFrame = true;
    }

    static void GatePose(
        Transform gate,
        bool visible,
        Vector3 position,
        Vector3 heading,
        Vector3 up,
        float radius
    )
    {
        gate.gameObject.SetActive(visible);
        if (!visible)
            return;
        gate.SetPositionAndRotation(position, CourseRotation(heading, up));
        gate.localScale = Vector3.one * (Mathf.Max(radius, 1) / 36f);
    }

    void UpdateLink(StormbreakFrame f, Vector3 pilot, float dt, bool rendezvous)
    {
        bool withinPocket =
            rendezvous
            && f.distance < StormbreakRun.LinkRadius * 1.3f
            && (f.linkReady || f.link > 0);
        float target = withinPocket ? 1 : 0;
        cableFraction = Mathf.MoveTowards(
            cableFraction,
            target,
            dt * (withinPocket ? 1.45f : 2.8f)
        );
        float extension = Mathf.SmoothStep(0, 1, cableFraction);
        boom.localRotation = Quaternion.Euler(
            0,
            Mathf.Lerp(-76, 0, rendezvous ? Mathf.Max(0.32f, extension) : extension),
            0
        );
        Vector3 hook = ship.InverseTransformPoint(
            boom.TransformPoint(new Vector3(-1.57f, -0.25f, 0))
        );
        Vector3 towardShip = (ship.position - pilot).normalized;
        Vector3 end = ship.InverseTransformPoint(pilot + towardShip * 1.20f + ship.up * 0.12f);
        Vector3 direction = end - hook;
        float length = direction.magnitude * extension;
        end = hook + direction.normalized * length;
        CableReach = length;
        bool connected = length > 0.12f;
        cable.enabled = connected;
        plug.gameObject.SetActive(connected);
        if (!connected)
            return;
        float slack = Mathf.Min(1.22f, 0.16f + length * 0.052f) * extension;
        for (int i = 0; i < cable.positionCount; i++)
        {
            float t = (float)i / (cable.positionCount - 1);
            cable.SetPosition(
                i,
                Vector3.Lerp(hook, end, t) - Vector3.up * (4 * t * (1 - t) * slack)
            );
        }
        plug.localPosition = end;
        plug.localRotation = Quaternion.FromToRotation(Vector3.down, (end - hook).normalized);
    }

    void UpdateShield(StormbreakFrame f, int quality, float distance, bool reducedFlashes)
    {
        bool online =
            f.phase == StormbreakRun.Phase.Escort || f.phase == StormbreakRun.Phase.Success;
        float charge =
            online ? 1
            : f.phase == StormbreakRun.Phase.Rendezvous ? f.link
            : 0;
        shield.enabled = charge > 0.025f && distance < (quality == 0 ? 120 : 350);
        if (!shield.enabled)
            return;
        shieldMaterial.SetFloat("_Charge", charge);
        shieldMaterial.SetFloat("_Clock", flightClock);
        shieldMaterial.SetFloat("_Strain", Mathf.Clamp01(f.exposure + f.storm * 0.27f));
        shieldMaterial.SetFloat("_Motion", reducedFlashes ? 0 : 1);
    }

    void Smoke(int quality, float distance, float damage, float dt)
    {
        if (dt <= 0)
            return;
        if (distance > 250 || quality == 0)
        {
            if (vapor.particleCount > 0)
                vapor.Clear();
            return;
        }
        ventCount += dt * damage * (quality == 2 ? 10 : 5);
        int count = Mathf.FloorToInt(ventCount);
        ventCount -= count;
        for (int i = 0; i < count; i++)
        {
            float a = ++puff * 2.39996f;
            var spit = new ParticleSystem.EmitParams
            {
                position = new Vector3(1.13f + Mathf.Cos(a) * 0.12f, 1.06f, -3.85f),
                velocity = new Vector3(
                    0.21f + Mathf.Sin(a) * 0.52f,
                    0.83f + Mathf.Cos(a) * 0.29f,
                    -2.9f - Mathf.Abs(Mathf.Sin(a)) * 1.4f
                ),
                startColor = new Color(0.72f, 0.70f, 0.66f, 0.29f),
                startSize = 1.1f + Mathf.Abs(Mathf.Sin(a)) * 0.63f,
                startLifetime = 1.6f + Mathf.Abs(Mathf.Cos(a)) * 0.8f,
                rotation = a * 25,
            };
            vapor.Emit(spit, 1);
        }
        vapor.Simulate(dt, false, false, false);
    }

    public void Dispose()
    {
        if (scene != null)
            UnityEngine.Object.Destroy(scene.gameObject);
        UnityEngine.Object.Destroy(shieldMaterial);
        UnityEngine.Object.Destroy(vaporMaterial);
        mesh.Dispose();
    }
}
