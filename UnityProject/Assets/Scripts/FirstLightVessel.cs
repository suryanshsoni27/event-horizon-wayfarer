using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

// The lower deck, crew and ramp share one moving frame aboard the actual cutter.
public sealed class FirstLightVessel : IDisposable
{
    public static readonly Vector3 RampFoot = new Vector3(0, -2.1f, -13.2f),
        Entry = new Vector3(0, 0, -7.0f),
        Engineering = new Vector3(-1.05f, 0, -2.4f),
        Helm = new Vector3(0, 0, 5.0f);
    public const float GateRadius = 17f;
    public Transform DeckFrame { get; }
    public int HullTriangles { get; private set; }
    public int CrewCount => crew.Length;
    public int AnimatedCrew => (crew[0].Poses > 0 ? 1 : 0) + (crew[1].Poses > 0 ? 1 : 0);
    public int WindowTriangles { get; private set; }
    public int ApproachGates => FirstLightVesselRelay.GateOffsets.Length;
    public bool RampDeployed => rampAmount > .94f;
    public Vector3 Dock => routeOrigin;
    public static readonly Vector3 BridgeView = new Vector3(0, 1.62f, 5.1f);
    public static readonly Vector3 AisleView = new Vector3(-1.55f, 1.62f, 2.38f);

    readonly List<Object> resources = new List<Object>();
    readonly DawnportCrowd.Rig[] crew = new DawnportCrowd.Rig[2];
    readonly Transform[] hatches = new Transform[2],
        legs = new Transform[4],
        engines = new Transform[2];
    readonly Transform ramp,
        compass,
        bearing;
    readonly Light[] deckLights = new Light[3];
    readonly Material coach,
        glass,
        exhaust;
    FirstLightVesselRelay relay;
    readonly int quality;
    bool placed,
        aboard,
        rampOpen,
        routeVisible;
    Vector3 routeOrigin;
    Quaternion routeRotation = Quaternion.identity;
    int activeGate;
    float rampAmount,
        throttle,
        clock,
        crewClock;
    static readonly Vector3 engineerWatch = new Vector3(-2.13f, 0, -2.43f),
        pilotWatch = new Vector3(1.47f, 0, 5.15f);
    Vector3 pilotAt = pilotWatch;

    static readonly Vector3[] checks =
    {
        engineerWatch,
        new Vector3(-2.09f, 0, -3.92f),
        new Vector3(-2.04f, 0, -1.43f),
    };
    Vector3 engineerAt = engineerWatch;
    int serviceStop;
    float dwell = 6.1f,
        stride;

    T Keep<T>(T asset)
        where T : Object
    {
        resources.Add(asset);
        return asset;
    }

    internal static Transform Node(Transform parent, string name)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        return t;
    }

    internal static MeshRenderer Draw(Transform node, Mesh mesh, Material mat)
    {
        node.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = node.gameObject.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        return r;
    }

    Transform Art(Transform parent, string name, Mesh model, Material mat)
    {
        var t = Node(parent, name);
        Draw(t, Keep(model), mat);
        return t;
    }

    public FirstLightVessel(int quality)
    {
        this.quality = Mathf.Clamp(quality, 0, 2);
        DeckFrame = Node(null, "FIRST LIGHT / player survey cutter");
        coach = Keep(new Material(Resources.Load<Shader>("RoverCoachwork")));
        coach.SetTexture("_Marks", Resources.Load<Texture2D>("WayfarerUI/FirstLightFlightMarks"));
        glass = Keep(new Material(Resources.Load<Shader>("StormbreakGlazing")));
        Mesh shell = FirstLightVesselGeometry.Hull();
        HullTriangles = (int)shell.GetIndexCount(0) / 3;
        Art(DeckFrame, "Load shell, drive nacelles and landing outriggers", shell, coach);
        Art(
            DeckFrame,
            "Pressurized walking deck and bridge",
            FirstLightVesselGeometry.Cabin(),
            coach
        );
        var panes = FirstLightVesselGeometry.Panes();
        WindowTriangles = (int)panes.GetIndexCount(0) / 3;
        var glassPart = Art(DeckFrame, "Observation and flight deck glazing", panes, glass);
        glassPart.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        ramp = Art(DeckFrame, "Telescoping boarding ramp", FirstLightVesselGeometry.Ramp(), coach);
        ramp.localPosition = new Vector3(0, 0, -7.8f);
        var door = Keep(FirstLightVesselGeometry.Hatch());
        for (int i = 0; i < 2; i++)
        {
            hatches[i] = Node(DeckFrame, "Aft pressure door leaf");
            Draw(hatches[i], door, coach);
        }
        compass = Art(
            DeckFrame,
            "Helm / bearing repeater",
            FirstLightVesselGeometry.Pointer(false),
            coach
        );
        bearing = Art(
            DeckFrame,
            "Survey table / contact marker",
            FirstLightVesselGeometry.Pointer(true),
            coach
        );
        exhaust = Keep(new Material(Resources.Load<Shader>("AuroraPlume")));
        var gas = Keep(AuroraFlightMesh.Plume(false));
        for (int side = 0; side < 2; side++)
        {
            int sign = side == 0 ? -1 : 1;
            engines[side] = Node(DeckFrame, "Impulse drive / live exhaust");
            engines[side].localPosition = new Vector3(sign * 3.52f, .22f, -7.68f);
            engines[side].localRotation = Quaternion.Euler(90, 0, 0);
            var jet = Draw(engines[side], gas, exhaust);
            jet.shadowCastingMode = ShadowCastingMode.Off;
            jet.receiveShadows = false;
            var leg = Keep(FirstLightVesselGeometry.LandingLeg(sign));
            for (int j = 0; j < 2; j++)
            {
                var t = legs[side * 2 + j] = Node(DeckFrame, "Hydraulic landing outrigger");
                t.localPosition = new Vector3(sign * 2.17f, -.53f, j == 0 ? -4.67f : 4.05f);
                Draw(t, leg, coach);
            }
        }
        AddDeckLight(0, new Vector3(-.85f, 2.58f, -2.4f), new Color(1, .74f, .53f), 4.4f, 8);
        AddDeckLight(1, new Vector3(.15f, 2.62f, 4.15f), new Color(.77f, .91f, 1), 4.8f, 9);
        AddDeckLight(2, new Vector3(1.0f, 1.95f, -6.74f), new Color(.56f, 1, .88f), 2.1f, 6);
        CreateCrew();
        DeckFrame.gameObject.SetActive(false);
    }

    void AddDeckLight(int i, Vector3 p, Color color, float intensity, float range)
    {
        var t = Node(DeckFrame, "Practical cabin luminaire");
        t.localPosition = p;
        var lamp = t.gameObject.AddComponent<Light>();
        lamp.type = LightType.Point;
        lamp.intensity = intensity;
        lamp.range = range;
        lamp.color = color;
        lamp.shadows = LightShadows.None;
        deckLights[i] = lamp;
    }

    void CreateCrew()
    {
        var lib = PerformanceLibrary.Current;
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        var eyes = Keep(new Material(shader));
        eyes.SetTexture("_BaseMap", lib.eyes);
        var hair = Keep(new Material(shader));
        hair.SetTexture("_BaseMap", lib.hairColor);
        hair.SetColor("_BaseColor", new Color(.23f, .18f, .14f));
        var trim = Keep(
            ProductionMaterials.Create(new Color(.105f, .13f, .14f), .05f, .32f, fabric: true)
        );
        int[] identities = { 9, 12 };
        for (int i = 0; i < 2; i++)
        {
            int id = identities[i];
            bool female = DawnportWorkwear.Female(id);
            var skin = Keep(new Material(shader));
            skin.SetTexture(
                "_BaseMap",
                female
                    ? (i == 0 ? lib.skinFemaleDeep : lib.skinFemale)
                    : (i == 0 ? lib.skinMaleDeep : lib.skinMale)
            );
            skin.SetTexture("_BumpMap", female ? lib.normalFemale : lib.normalMale);
            skin.EnableKeyword("_NORMALMAP");
            var uniform = Keep(
                ProductionMaterials.Create(
                    i == 0 ? new Color(.59f, .26f, .10f) : new Color(.12f, .35f, .40f),
                    .05f,
                    .34f,
                    fabric: true
                )
            );
            var rig = crew[i] = new DawnportCrowd.Rig(
                DeckFrame,
                id,
                uniform,
                skin,
                trim,
                eyes,
                hair,
                seated: i == 1,
                trousers: trim
            );
            rig.Root.name = i == 0 ? "Mara Venn / propulsion engineer" : "Iri Saye / watch pilot";
            rig.Root.localPosition = i == 0 ? engineerWatch : pilotWatch;
            rig.Root.localRotation = Quaternion.LookRotation(
                i == 0 ? new Vector3(-.75f, 0, .45f) : Vector3.forward
            );
            if (i == 1)
            {
                // Retarget the seated performer's pelvis to the actual cushion once. The animation
                // retains its head turns, speaking motion and weight shifts for the rest of the watch.
                rig.Render(pilotWatch, Vector2.up, 0, 0, false, .04f, 0);
                var hips = rig
                    .Root.GetComponentInChildren<Animator>()
                    .GetBoneTransform(HumanBodyBones.Hips);
                if (hips != null)
                    pilotAt += new Vector3(1.47f, .715f, 5.30f) - Local(hips.position);
                rig.Root.localPosition = pilotAt;
            }
        }
    }

    public Vector3 World(Vector3 local) => DeckFrame.TransformPoint(local);

    public Vector3 Local(Vector3 world) => DeckFrame.InverseTransformPoint(world);

    public Vector3 CrewEyes(int index) => crew[Mathf.Clamp(index, 0, 1)].Eyes;

    public Vector3 Gate(int index) =>
        routeOrigin
        + routeRotation
            * FirstLightVesselRelay.GateOffsets[Mathf.Clamp(index, 0, ApproachGates - 1)];

    public void SetThrust(float normalized) => throttle = Mathf.Clamp01(normalized);

    public void Place(
        Vector3 deckOrigin,
        Quaternion rotation,
        bool visible,
        bool aboard,
        bool rampOpen
    )
    {
        DeckFrame.SetPositionAndRotation(deckOrigin, rotation);
        if (DeckFrame.gameObject.activeSelf != visible)
            DeckFrame.gameObject.SetActive(visible);
        this.aboard = aboard;
        this.rampOpen = rampOpen;
        if (!placed)
        {
            rampAmount = rampOpen ? 1 : 0;
            PlaceRamp();
            placed = true;
        }
    }

    public void SetApproach(
        Vector3 stationOrigin,
        Quaternion approachRotation,
        bool visible,
        int activeGate
    )
    {
        routeOrigin = stationOrigin;
        routeRotation = approachRotation;
        this.activeGate = Mathf.Clamp(activeGate, 0, 3);
        routeVisible = visible;
        if (visible && relay == null)
            relay = new FirstLightVesselRelay(coach, quality);
        if (relay != null)
            relay.Place(stationOrigin, approachRotation, visible, this.activeGate);
    }

    // Feet move in deck coordinates. Doorways, lockers and the forward consoles occupy real floor space.
    public Vector3 MoveDeck(Vector3 localFeet, Vector3 localDelta)
    {
        Vector2 p = new Vector2(localFeet.x, localFeet.z);
        Vector2 d = Vector2.ClampMagnitude(new Vector2(localDelta.x, localDelta.z), 24);
        int steps = Mathf.Max(1, Mathf.CeilToInt(d.magnitude / .21f));
        d /= steps;
        for (int i = 0; i < steps; i++)
        {
            if (ClearFloor(p.x + d.x, p.y))
                p.x += d.x;
            if (ClearFloor(p.x, p.y + d.y))
                p.y += d.y;
        }
        float floor =
            p.y >= -7.8f ? 0 : Mathf.Lerp(0, -2.1f, Mathf.InverseLerp(-7.8f, -13.2f, p.y));
        return new Vector3(p.x, floor, p.y);
    }

    bool ClearFloor(float x, float z)
    {
        if (z < (rampOpen ? -13.36f : -7.26f) || z > 6.17f)
            return false;
        float w =
            z < -7.63f ? 1.01f
            : z < -5.86f ? 1.52f
            : z < 1.50f ? 2.39f
            : 2.65f;
        if (
            Mathf.Abs(x) > w
            || (Mathf.Abs(z + 5.47f) < .35f || Mathf.Abs(z - 1.48f) < .36f) && Mathf.Abs(x) > 1.03f
        )
            return false;
        if (z > -5.17f && z < .64f && (x > 1.60f || x < -1.56f))
            return false;
        if (z > 4.24f && z < 5.92f && Mathf.Abs(x) > 1.00f)
            return false;
        return !(z > 5.95f && Mathf.Abs(x) > 1.10f);
    }

    void PlaceRamp()
    {
        float t = Mathf.SmoothStep(0, 1, rampAmount);
        for (int i = 0; i < legs.Length; i++)
            legs[i].localRotation = Quaternion.Euler(0, 0, (i < 2 ? -1 : 1) * (1 - t) * 71f);
        ramp.localRotation = Quaternion.Euler(Mathf.Lerp(86, -21.25f, t), 0, 0);
        ramp.localScale = new Vector3(1, 1, Mathf.Lerp(.425f, 1, t));
        for (int i = 0; i < 2; i++)
            hatches[i].localPosition = new Vector3(
                (i == 0 ? -1 : 1) * Mathf.Lerp(.57f, 1.79f, t),
                1.15f,
                -7.64f
            );
    }

    public void Tick(float dt, float missionTime, Vector3 viewer)
    {
        dt = Mathf.Clamp(dt, 0, .12f);
        clock += dt;
        if (routeVisible && relay != null)
            relay.Tick(missionTime, dt);
        if (!DeckFrame.gameObject.activeSelf)
            return;
        float amount = Mathf.MoveTowards(rampAmount, rampOpen ? 1 : 0, dt * .81f);
        if (amount != rampAmount)
        {
            rampAmount = amount;
            PlaceRamp();
        }
        Vector3 eye = Local(viewer);
        bool close = aboard || eye.sqrMagnitude < 78 * 78;
        for (int i = 0; i < deckLights.Length; i++)
            deckLights[i].enabled = close && (quality > 0 || i == 1);
        Vector3 bearingLocal = routeVisible
            ? Local(activeGate < 3 ? Gate(activeGate) : Dock)
            : Vector3.forward;
        float az = Mathf.Atan2(bearingLocal.x, bearingLocal.z) * Mathf.Rad2Deg;
        compass.localPosition = new Vector3(0, .979f, 6.77f);
        compass.localRotation = Quaternion.Euler(0, az, 0);
        bearing.localPosition = new Vector3(-2.18f, 1.093f, -.52f);
        bearing.localRotation = Quaternion.Euler(0, az, 0);
        exhaust.SetFloat("_Clock", clock);
        exhaust.SetFloat("_Air", routeVisible ? .10f : .88f);
        for (int i = 0; i < engines.Length; i++)
        {
            engines[i].gameObject.SetActive(!rampOpen);
            if (!rampOpen)
                engines[i].localScale = new Vector3(
                    .95f,
                    1.30f + throttle * 5.4f + .085f * Mathf.Sin(clock * 18 + i),
                    .95f
                );
        }
        crewClock += dt;
        if (!close && crewClock < .24f)
            return;
        float delta = crewClock;
        crewClock = 0;
        Vector3 oldEngineer = engineerAt;
        bool interrupted = aboard && Vector3.Distance(eye, engineerAt) < 2.5f;
        if (!interrupted)
        {
            if (dwell > 0)
                dwell -= delta;
            else
            {
                engineerAt = Vector3.MoveTowards(engineerAt, checks[serviceStop], delta * .69f);
                if ((engineerAt - checks[serviceStop]).sqrMagnitude < .0005f)
                {
                    serviceStop = (serviceStop + 1) % checks.Length;
                    dwell = 4.7f + serviceStop * .8f;
                }
            }
        }
        Vector3 motion = engineerAt - oldEngineer;
        float speed = delta > .001f ? motion.magnitude / delta : 0;
        stride += motion.magnitude / .86f;
        for (int i = 0; i < 2; i++)
        {
            var at = i == 0 ? engineerAt : pilotAt;
            Vector2 heading = i == 0 ? new Vector2(-.75f, .44f) : new Vector2(-.04f, 1);
            float distance = Vector3.Distance(eye, at);
            bool talk = aboard && distance < 2.35f;
            if (talk && i == 0)
                heading = new Vector2(eye.x - at.x, eye.z - at.z);
            else if (i == 0)
                heading = Vector2.Lerp(
                    heading,
                    new Vector2(.56f, .74f),
                    .42f + .40f * Mathf.Sin(clock * .27f + 1.5f)
                );
            if (i == 0 && speed > .04f)
                heading = new Vector2(motion.x, motion.z);
            crew[i].Render(at, heading, i == 0 ? speed : 0, stride, talk, delta, distance);
        }
    }

    public bool TryApproachContact(
        Vector3 from,
        Vector3 to,
        float radius,
        out Vector3 hit,
        out Vector3 normal
    )
    {
        if (routeVisible && relay != null)
            return relay.Sweep(from, to, radius, out hit, out normal);
        hit = to;
        normal = Vector3.zero;
        return false;
    }

    public void Dispose()
    {
        for (int i = 0; i < crew.Length; i++)
            crew[i]?.Dispose();
        relay?.Dispose();
        if (DeckFrame != null)
            Object.Destroy(DeckFrame.gameObject);
        foreach (var obj in resources)
            if (obj != null)
                Object.Destroy(obj);
        resources.Clear();
    }
}
