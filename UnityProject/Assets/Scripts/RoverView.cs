using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class RoverView : MonoBehaviour
{
    // These anchors are used by the native ground-contact and floating-origin paths.
    public readonly Transform[] mounts = new Transform[6],
        steering = new Transform[6],
        tires = new Transform[6];
    public readonly Vector3[] anchors = new Vector3[6];
    readonly Transform[] arms = new Transform[6],
        dampers = new Transform[6],
        pistons = new Transform[6];
    internal delegate bool RoadSample(
        PlanetExpedition.Planet planet,
        Vector3 point,
        out Vector3 floor,
        out Vector3 up
    );
    internal RoadSample RoadSampler { private get; set; }
    readonly float[] travel = new float[6];
    readonly Dictionary<Renderer, bool> flightRenderers = new Dictionary<Renderer, bool>();
    readonly List<Renderer> search = new List<Renderer>();
    readonly MaterialPropertyBlock lamps = new MaterialPropertyBlock();
    static readonly int LeftId = Shader.PropertyToID("_TravelL"),
        RightId = Shader.PropertyToID("_TravelR");
    static readonly int DriveId = Shader.PropertyToID("_Drive");
    static readonly int BrakeId = Shader.PropertyToID("_Brake"),
        ReverseId = Shader.PropertyToID("_Reverse"),
        WetId = Shader.PropertyToID("_Wet");
    RoverVehicleArt art;
    Transform deck,
        yoke,
        surveyHead,
        windshieldWiper;
    float surveyPhase,
        wiperPhase = 1;
    MeshRenderer shell,
        contactShade;
    Light headlight;
    TextMesh dash;
    Material dashInk;
    int lastDashSpeed = int.MinValue;
    bool inCabin;
    readonly List<Renderer> hiddenDriver = new List<Renderer>();
    ParticleSystem trail;
    Material sprayMaterial;
    float spin,
        lastSpeed,
        roll,
        pitch,
        refresh,
        emission,
        slip;
    int id,
        surface,
        quality = 1,
        sprayWheel;
    bool built,
        braking,
        stowed;
    public int VehicleTriangles { get; private set; }
    public int ContactWheels { get; private set; }
    public float SuspensionTravel { get; private set; }
    public float SteerDegrees { get; private set; }
    public bool BrakeLamps { get; private set; }
    public int Livery => id - 1;
    public int TrailParticles => trail == null ? 0 : trail.particleCount;

    static Transform Node(Transform parent, string label)
    {
        var t = new GameObject(label).transform;
        t.SetParent(parent, false);
        return t;
    }

    MeshRenderer Surface(Transform t, Mesh mesh, Material material)
    {
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = t.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        VehicleTriangles += (int)mesh.GetIndexCount(0) / 3;
        return r;
    }

    public void Build()
    {
        for (int i = 0; i < anchors.Length; i++)
            anchors[i] = new Vector3(i % 2 == 0 ? -1.80f : 1.80f, -.43f, 1.35f - i / 2 * 1.35f);
        gameObject.SetActive(false);
    }

    public static RoverView CreateRival(Transform parent, int livery)
    {
        var view = Node(parent, "Coast Cup / rival rover").gameObject.AddComponent<RoverView>();
        view.id = 1 + Mathf.Clamp(livery, 0, 2);
        view.Build();
        return view;
    }

    void Assemble()
    {
        if (built)
            return;
        built = true;
        art = RoverVehicleArt.Acquire();
        bool player = id == 0;
        contactShade = art.footprint.Place(transform, -.95f);
        deck = Node(transform, "Sprung chassis / cabin");
        shell = Surface(deck, art.Body(id), art.paint);
        var panes = Surface(
            Node(deck, "Laminated windshield, doors and skylight"),
            art.Glazing(player),
            art.window
        );
        panes.shadowCastingMode = ShadowCastingMode.Off;
        if (player)
        {
            surveyHead = Node(deck, "Ranging head / steer-and-scan gimbal");
            surveyHead.localPosition = RoverVehicleArt.ScannerSocket;
            Surface(surveyHead, art.Scanner(), art.paint);
            windshieldWiper = Node(deck, "Pantograph rain wiper");
            windshieldWiper.localPosition = RoverVehicleArt.WiperSocket;
            Surface(windshieldWiper, art.Wiper(), art.paint);
            yoke = Node(deck, "Driver steering wheel");
            yoke.localPosition = new Vector3(-.53f, 1.056f, .974f);
            Surface(yoke, art.steeringRim, art.paint);
            dash = Node(deck, "Driver / digital speedometer").gameObject.AddComponent<TextMesh>();
            dash.transform.SetLocalPositionAndRotation(
                new Vector3(-.066f, 1.219f, 1.136f),
                Quaternion.Euler(15, 0, 0)
            );
            dash.font = Resources.Load<Font>("WayfarerUI/BarlowCondensed-SemiBold");
            dash.fontSize = 64;
            dash.characterSize = .0118f;
            dash.anchor = TextAnchor.MiddleCenter;
            dash.color = new Color(.47f, .97f, .88f);
            var display = dash.GetComponent<MeshRenderer>();
            dashInk = new Material(Resources.Load<Shader>("DawnportLettering"));
            RefreshDashFont(dash.font);
            Font.textureRebuilt += RefreshDashFont;
            display.sharedMaterial = dashInk;
            display.shadowCastingMode = ShadowCastingMode.Off;
            display.receiveShadows = false;
            headlight = Node(deck, "LED driving beam").gameObject.AddComponent<Light>();
            headlight.type = LightType.Spot;
            headlight.color = new Color(.83f, .94f, 1);
            headlight.range = 25;
            headlight.intensity = 12;
            headlight.spotAngle = 65;
            headlight.innerSpotAngle = 34;
            headlight.shadows = LightShadows.None;
            headlight.transform.localPosition = new Vector3(0, .47f, 2.86f);
            headlight.transform.localRotation = Quaternion.Euler(8, 0, 0);
            CreateTrail();
        }
        var wheelMesh = art.Wheel(player);
        for (int i = 0; i < anchors.Length; i++)
        {
            mounts[i] = Node(transform, "Wheel station " + (i + 1));
            steering[i] = Node(mounts[i], "Steering knuckle");
            tires[i] = Node(steering[i], "Beadlock wheel and chevron tread");
            Surface(tires[i], wheelMesh, art.paint);
            if (!player)
                continue;
            arms[i] = Node(transform, "Triangulated folding wishbone");
            Surface(arms[i], art.arm, art.paint);
            dampers[i] = Node(transform, "Damped coil-over");
            Surface(dampers[i], art.barrel, art.paint);
            pistons[i] = Node(transform, "Sliding shock piston");
            Surface(pistons[i], art.piston, art.paint);
        }
    }

    void RefreshDashFont(Font updated)
    {
        if (dash != null && updated == dash.font)
            dashInk.mainTexture = updated.material.mainTexture;
    }

    public void SetCabinView(Transform driver, bool inside)
    {
        if (inside == inCabin)
            return;
        inCabin = inside;
        if (inside && driver != null)
        {
            foreach (var renderer in driver.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer.forceRenderingOff)
                    continue;
                renderer.forceRenderingOff = true;
                hiddenDriver.Add(renderer);
            }
        }
        else
        {
            foreach (var renderer in hiddenDriver)
                if (renderer != null)
                    renderer.forceRenderingOff = false;
            hiddenDriver.Clear();
        }
    }

    public void SetDrivingState(bool brake, float slip, int surface, int quality)
    {
        braking = brake;
        this.slip = Mathf.Clamp01(slip);
        this.surface = surface;
        this.quality = quality;
    }

    // Positions are in the same local-world frame as the active camera and are never integrated here.
    public void PoseRival(
        Vector3 position,
        Vector3 forward,
        Vector3 up,
        float speed,
        float steer,
        bool braking,
        float dt,
        bool visible
    )
    {
        if (!visible)
        {
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
            return;
        }
        transform.SetPositionAndRotation(
            position,
            forward.sqrMagnitude > .00001f && Vector3.Cross(forward, up).sqrMagnitude > .00001f
                ? Quaternion.LookRotation(forward, up)
                : transform.rotation
        );
        this.braking = braking;
        Pose(1, steer, speed, dt, null, true);
    }

    public void Pose(
        float fraction,
        float steer,
        float speed,
        float dt,
        PlanetExpedition terrain,
        bool active
    )
    {
        if (fraction <= .001f)
        {
            if (gameObject.activeSelf)
                ResetView();
            return;
        }
        bool first = !gameObject.activeSelf;
        if (first)
            gameObject.SetActive(true);
        Assemble();
        float step = active ? Mathf.Clamp(dt, 0, .1f) : 0;
        float t = Mathf.SmoothStep(0, 1, fraction);
        float open = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.10f, .96f, fraction));
        float follow = first ? 1 : 1 - Mathf.Exp(-step * 16);
        if (id == 0)
            StowFlight(fraction > .30f, step);
        if (active)
            spin = Mathf.Repeat(spin + speed * step / .52f * Mathf.Rad2Deg, 360);
        SteerDegrees = Mathf.Clamp(steer, -1, 1) * 32;
        float change = (speed - lastSpeed) / Mathf.Max(.012f, step);
        if (step > 0)
            lastSpeed = speed;
        float speedFactor = Mathf.Clamp01(Mathf.Abs(speed) / 11);
        roll = Mathf.Lerp(roll, Mathf.Clamp(steer * speedFactor * 2.7f, -2.7f, 2.7f), follow);
        pitch = Mathf.Lerp(pitch, Mathf.Clamp(-.12f * change, -1.9f, 2.1f), follow);
        deck.localPosition = new Vector3(0, Mathf.Lerp(-.22f, 0, open), 0);
        deck.localScale = new Vector3(
            Mathf.Lerp(.48f, 1, open),
            Mathf.Lerp(.085f, 1, open),
            Mathf.Lerp(.67f, 1, open)
        );
        deck.localRotation = Quaternion.Euler(pitch * open, 0, roll * open);
        if (dash != null)
        {
            int kph = Mathf.RoundToInt(speed * 3.6f);
            if (lastDashSpeed != kph)
            {
                dash.text = (kph < 0 ? "R  " : "") + Mathf.Abs(kph) + "  KM/H";
                lastDashSpeed = kph;
            }
        }
        if (yoke != null)
        {
            yoke.localRotation = Quaternion.Euler(-13, 0, -steer * 76);
            surveyPhase = Mathf.Repeat(
                surveyPhase + step * (.64f + speedFactor * .32f),
                2 * Mathf.PI
            );
            float bearing = steer * 32 + Mathf.Sin(surveyPhase) * (1 - speedFactor * .56f) * 36;
            surveyHead.localRotation = Quaternion.Euler(0, bearing * open, 0);
            wiperPhase =
                surface == 3 && open > .8f
                    ? Mathf.Repeat(wiperPhase + step * (.68f + .20f * speedFactor), 1)
                    : Mathf.MoveTowards(wiperPhase, 1, step * .95f);
            float wipe = (1 - Mathf.Cos(wiperPhase * 2 * Mathf.PI)) * .5f;
            windshieldWiper.localRotation =
                Quaternion.LookRotation(RoverVehicleArt.WiperAxis, Vector3.up)
                * Quaternion.AngleAxis(Mathf.Lerp(-76f, 5f, wipe), Vector3.forward);
        }
        // Quay asphalt and race decking can be metres above the native terrain.
        // Use the very same road resolver used for longitudinal forces.
        var planet =
            terrain != null && RoadSampler != null ? terrain.Nearest(transform.position) : null;
        ContactWheels = 0;
        SuspensionTravel = 0;
        for (int i = 0; i < 6; i++)
        {
            int side = i % 2 == 0 ? -1 : 1;
            var stored = new Vector3(anchors[i].x * .35f, -.055f, anchors[i].z * .68f);
            Vector3 p = Vector3.Lerp(stored, anchors[i], t);
            float offset = 0;
            if (terrain != null)
            {
                Vector3 point = transform.TransformPoint(p);
                float clearance =
                    planet != null
                    && RoadSampler(planet, point, out Vector3 road, out Vector3 roadUp)
                        ? Vector3.Dot(point - road, roadUp.normalized)
                        : terrain.Alt(point);
                offset = Mathf.Clamp(.52f - clearance, -.21f, .23f);
            }
            travel[i] = Mathf.Lerp(travel[i], offset * t, follow);
            p.y += travel[i];
            SuspensionTravel = Mathf.Max(SuspensionTravel, Mathf.Abs(travel[i]));
            if (terrain == null || offset > -.20f)
                ContactWheels++;
            mounts[i].localPosition = p;
            mounts[i].localScale = Vector3.one * Mathf.Lerp(.34f, 1, t);
            float rowSteer =
                i < 2 ? SteerDegrees
                : i >= 4 ? -.32f * SteerDegrees
                : 0;
            steering[i].localRotation = Quaternion.Euler(0, rowSteer, side * (1 - t) * 62);
            tires[i].localRotation = Quaternion.Euler(spin, 0, 0);
            if (id != 0)
                continue;
            Vector3 root = Vector3.Lerp(
                stored,
                new Vector3(side * 1.06f, -.16f, anchors[i].z + .08f),
                t
            );
            Vector3 axle = p + new Vector3(-side * .16f, .015f, 0);
            Span(arms[i], root, axle, t);
            Vector3 top = Vector3.Lerp(
                stored + Vector3.up * .1f,
                new Vector3(side * 1.12f, .38f, anchors[i].z + .16f),
                t
            );
            Vector3 join = Vector3.Lerp(
                top,
                axle,
                Mathf.Clamp(.47f / Mathf.Max(.08f, Vector3.Distance(top, axle)), .40f, .86f)
            );
            Span(dampers[i], top, join, t);
            Span(pistons[i], join, axle, t);
        }
        contactShade.enabled = t > .91f && ContactWheels >= 2;
        BrakeLamps = braking && t > .70f;
        lamps.SetFloat(BrakeId, BrakeLamps ? 1 : 0);
        lamps.SetFloat(ReverseId, speed < -.3f ? 1 : 0);
        lamps.SetFloat(
            WetId,
            surface == 3 ? .78f
                : surface == 2 ? .23f
                : 0
        );
        if (id == 0)
        {
            lamps.SetFloat(DriveId, Mathf.Clamp01(Mathf.Abs(speed) / 22.5f));
            lamps.SetVector(
                LeftId,
                new Vector4(travel[0], travel[2], travel[4], SteerDegrees / 32)
            );
            lamps.SetVector(RightId, new Vector4(travel[1], travel[3], travel[5], 0));
        }
        shell.SetPropertyBlock(lamps);
        if (headlight != null)
            headlight.enabled = quality > 0 && fraction > .75f;
        Spray(speed, t, step);
    }

    static void Span(Transform beam, Vector3 from, Vector3 to, float size)
    {
        Vector3 delta = to - from;
        if (delta.sqrMagnitude < .000001f)
        {
            beam.localScale = Vector3.zero;
            return;
        }
        beam.localPosition = from;
        beam.localRotation = Quaternion.LookRotation(delta, Vector3.up);
        beam.localScale = new Vector3(
            Mathf.Lerp(.35f, 1, size),
            Mathf.Lerp(.35f, 1, size),
            delta.magnitude
        );
    }

    void StowFlight(bool hide, float dt)
    {
        if (!hide)
        {
            if (stowed)
                RestoreFlight();
            return;
        }
        refresh -= dt;
        if (stowed && refresh > 0)
            return;
        stowed = true;
        refresh = .6f;
        var flight = transform.parent;
        if (flight == null)
            return;
        // Preserve aircraft paint/modules and renderer state across upgrades, checkpoint loads and retraction.
        foreach (Transform child in flight)
        {
            if (child == transform)
                continue;
            search.Clear();
            child.GetComponentsInChildren(true, search);
            foreach (var r in search)
            {
                if (!flightRenderers.ContainsKey(r))
                    flightRenderers.Add(r, r.forceRenderingOff);
                r.forceRenderingOff = true;
            }
        }
    }

    void RestoreFlight()
    {
        foreach (var entry in flightRenderers)
            if (entry.Key != null)
                entry.Key.forceRenderingOff = entry.Value;
        flightRenderers.Clear();
        search.Clear();
        stowed = false;
        refresh = 0;
    }

    void CreateTrail()
    {
        trail = Node(transform, "Wheel spray / tire contact")
            .gameObject.AddComponent<ParticleSystem>();
        trail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = trail.main;
        main.playOnAwake = false;
        main.loop = false;
        main.maxParticles = 72;
        main.startSpeed = 0;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        var emissionModule = trail.emission;
        emissionModule.enabled = false;
        var shape = trail.shape;
        shape.enabled = false;
        var fade = trail.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) },
            new[]
            {
                new GradientAlphaKey(0, 0),
                new GradientAlphaKey(1, .16f),
                new GradientAlphaKey(0, 1),
            }
        );
        fade.color = gradient;
        sprayMaterial = new Material(Shader.Find("Orbit/VoyagerParticle"));
        var r = trail.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = sprayMaterial;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.receiveShadows = false;
    }

    void Spray(float speed, float fraction, float dt)
    {
        if (trail == null || dt <= 0 || fraction < .97f || ContactWheels < 2)
            return;
        float v = Mathf.Abs(speed);
        if (v < 1.9f)
            return;
        float surfaceScale = surface == 0 ? .22f : 1;
        emission += dt * (5 + v * (.72f + slip * 1.25f)) * surfaceScale * (quality == 0 ? .40f : 1);
        while (emission >= 1)
        {
            emission--;
            int k = sprayWheel++ % 2 + (speed < 0 ? 0 : 4);
            float wobble = Mathf.Sin(sprayWheel * 2.36f);
            var p = new ParticleSystem.EmitParams
            {
                position = mounts[k].localPosition + new Vector3(0, -.39f, -.03f),
                velocity = new Vector3(
                    (k % 2 == 0 ? -1 : 1) * (.44f + wobble * .22f),
                    .75f + slip * .72f,
                    -speed * .48f
                ),
                startLifetime = surface == 3 ? .41f : .63f,
                startSize = surface == 3 ? .24f : .34f + slip * .2f,
                startColor =
                    surface == 3 ? new Color(.72f, .84f, .88f, .46f)
                    : surface == 2 ? new Color(.85f, .93f, 1, .65f)
                    : new Color(.58f, .47f, .32f, .52f),
            };
            trail.Emit(p, 1);
        }
    }

    Renderer[] compactMask;
    bool compact;

    internal void Compact(bool value)
    {
        if (value == compact)
            return;
        compact = value;
        if (value)
            compactMask = GetComponentsInChildren<Renderer>(true);
        if (compactMask != null)
            foreach (var r in compactMask)
                if (r)
                    r.forceRenderingOff = value;
    }

    public void ResetView()
    {
        Compact(false);
        if (stowed)
            RestoreFlight();
        if (trail != null)
            trail.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        spin = lastSpeed = pitch = roll = emission = 0;
        surveyPhase = 0;
        wiperPhase = 1;
        BrakeLamps = false;
        System.Array.Clear(travel, 0, travel.Length);
        gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        SetCabinView(null, false);
        if (stowed)
            RestoreFlight();
        if (dashInk != null)
        {
            Font.textureRebuilt -= RefreshDashFont;
            Destroy(dashInk);
        }
        if (sprayMaterial != null)
            Destroy(sprayMaterial);
        art?.Dispose();
    }
}
