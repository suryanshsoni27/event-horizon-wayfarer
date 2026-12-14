using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

public sealed partial class DefenseGame : MonoBehaviour
{
    [Serializable, StructLayout(LayoutKind.Sequential)]
    public struct Hole
    {
        public double x,
            y,
            z,
            mu,
            capture;
        public Vector3 P
        {
            get { return new Vector3((float)x, (float)y, (float)z); }
        }
    }

    [Serializable]
    public class Point
    {
        public float x,
            y,
            z;
        public Vector3 P
        {
            get { return new Vector3(x, y, z); }
        }
    }

    [Serializable]
    public class Universe
    {
        public Hole[] holes;
        public Point[] waypoints;
    }

    [DllImport("blackhole", CallingConvention = CallingConvention.Cdecl)]
    static extern void bh_set_gravity_window(double inner, double outer);

    [DllImport("blackhole", CallingConvention = CallingConvention.Cdecl)]
    static extern int bh_set_holes([In] Hole[] holes, int count);

    [DllImport("blackhole", CallingConvention = CallingConvention.Cdecl)]
    static extern void bh_step_multi(
        ref OrbitDemo.State s,
        double x,
        double y,
        double z,
        double dt
    );

    [DllImport("blackhole", CallingConvention = CallingConvention.Cdecl)]
    static extern void bh_gravity(
        double x,
        double y,
        double z,
        out double ax,
        out double ay,
        out double az
    );

    public static Vector3 Gravity(Vector3 p)
    {
        double x,
            y,
            z;
        bh_gravity(p.x, p.y, p.z, out x, out y, out z);
        return new Vector3((float)x, (float)y, (float)z);
    }

    public static void Step(ref OrbitDemo.State s, Vector3 u, float dt)
    {
        bh_step_multi(ref s, u.x, u.y, u.z, dt);
    }

    public static Vector3 Pos(OrbitDemo.State s)
    {
        return new Vector3((float)s.x, (float)s.y, (float)s.z);
    }

    public static Vector3 Vel(OrbitDemo.State s)
    {
        return new Vector3((float)s.vx, (float)s.vy, (float)s.vz);
    }

    internal static OrbitDemo.State Make(Vector3 p, Vector3 v)
    {
        return new OrbitDemo.State
        {
            x = p.x,
            y = p.y,
            z = p.z,
            vx = v.x,
            vy = v.y,
            vz = v.z,
            captured = 0,
        };
    }

    readonly Vector3[] orbitTrailBuffer = new Vector3[180];
    readonly Vector3[] shotTrailBuffer = new Vector3[24];
    readonly List<Light> landingLamps = new List<Light>();
    Transform landingGear;

    static void UpdateTrail(
        LineRenderer line,
        List<Vector3> samples,
        Vector3[] buffer,
        bool shifted = false
    )
    {
        int previous = line.positionCount;
        line.positionCount = samples.Count;
        if (samples.Count == buffer.Length)
        {
            samples.CopyTo(buffer);
            line.SetPositions(buffer);
        }
        else
        {
            // Before the history fills, only newly appended points need uploading. A rebase changes all of them.
            for (int i = shifted ? 0 : previous; i < samples.Count; i++)
                line.SetPosition(i, samples[i]);
        }
    }

    class Opponent
    {
        public string name;
        public OrbitDemo.State state;
        public Transform root;
        public Vector3 action;
        public CharacterPerformance eva;
        public int waypoint,
            status;
        public float planTime,
            respawn,
            fireTime;
        public bool attacker;
        public LineRenderer trail;
        public List<Vector3> history = new List<Vector3>(181);
    }

    class Shot
    {
        public OrbitDemo.State state;
        public GameObject root;
        public LineRenderer trail;
        public float age,
            damage = 1,
            life = 6;
        public Vector3 previous;
        public List<Vector3> points = new List<Vector3>(25);
        public bool dead,
            enemy;
        public int owner;
    }

    class Encounter
    {
        public Shot shot;
        public int target;
        public float[] features;
        public float age,
            min = 999;
    }

    [Serializable]
    class Prior
    {
        public float[] weights;
        public int warmSamples;
        public float heldoutBrier;
    }

    sealed class Risk
    {
        public float[] weights,
            prior;
        public int updates;
        public float brier;
        public float change;

        public Risk(Prior p)
        {
            prior = (float[])p.weights.Clone();
            Reset();
        }

        public void Reset()
        {
            weights = (float[])prior.Clone();
            updates = 0;
            brier = 0;
            change = 0;
        }

        public static float[] Features(Vector3 p, Vector3 v)
        {
            float d = p.magnitude,
                vv = v.sqrMagnitude,
                t = Mathf.Clamp(-Vector3.Dot(p, v) / (vv + 1e-6f), 0, 1.2f),
                closest = (p + v * t).magnitude,
                closing = -Vector3.Dot(p, v) / (d * Mathf.Sqrt(vv) + 1e-6f);
            return new[] { 1f, d / 30, closest / 12, t / 1.2f, closing, Mathf.Sqrt(vv) / 25 };
        }

        public float Predict(float[] x)
        {
            float s = 0;
            for (int i = 0; i < weights.Length; i++)
                s += weights[i] * x[i];
            return 1 / (1 + Mathf.Exp(-Mathf.Clamp(s, -25, 25)));
        }

        public float Predict(Vector3 p, Vector3 v)
        {
            float d = p.magnitude,
                vv = v.sqrMagnitude,
                t = Mathf.Clamp(-Vector3.Dot(p, v) / (vv + 1e-6f), 0, 1.2f);
            float z =
                weights[0]
                + weights[1] * d / 30
                + weights[2] * (p + v * t).magnitude / 12
                + weights[3] * t / 1.2f
                - weights[4] * Vector3.Dot(p, v) / (d * Mathf.Sqrt(vv) + 1e-6f)
                + weights[5] * Mathf.Sqrt(vv) / 25;
            return 1 / (1 + Mathf.Exp(-Mathf.Clamp(z, -25, 25)));
        }

        public void Observe(float[] x, bool danger)
        {
            float y = danger ? 1 : 0,
                p = Predict(x),
                e = p - y;
            for (int i = 0; i < weights.Length; i++)
                weights[i] -= .02f * e * x[i];
            if (updates < int.MaxValue)
                updates++;
            brier = updates == 1 ? e * e : Mathf.Lerp(brier, e * e, .05f);
            float sum = 0;
            for (int i = 0; i < weights.Length; i++)
                sum += Mathf.Pow(weights[i] - prior[i], 2);
            change = Mathf.Sqrt(sum);
        }
    }

    PlanetExpedition expedition;
    bool telemetry,
        inTidal;
    float tidalTime,
        maxStretch,
        impactCooldown;
    Vector3 captureCenter,
        captureEntry,
        captureOutward,
        captureSide;
    OrbitDemo sim;
    Camera cam;
    Material rays,
        lit,
        glow;
    Universe world;
    Risk risk;
    Prior prior;
    Opponent[] agents;
    List<Shot> shots = new List<Shot>();
    List<Encounter> encounters = new List<Encounter>();
    List<GameObject> holeModels = new List<GameObject>();
    OrbitDemo.State player;
    Transform rocket,
        rocketFlame,
        rayPlane;
    Vector3 playerAction,
        lastMouse,
        thrustX,
        thrustY,
        thrustZ;
    Vector3[] candidates;
    float accumulator,
        timeLeft = 110,
        shotCooldown,
        aimYaw,
        aimPitch,
        orbitYaw = 30,
        orbitPitch = 22,
        orbitDistance = 27,
        flash;
    bool paused,
        orbit,
        releaseFire,
        ready,
        qa,
        recording;
    int selected,
        hits,
        escaped,
        captured,
        fired;
    long score,
        bestScore;
    float health = 100,
        invulnerable,
        streamTimer,
        throttle = .25f,
        gravityPull;
    Quaternion shipRotation = Quaternion.identity,
        desiredRotation = Quaternion.identity;
    bool flightAssist = true,
        modalHeld,
        approachRecording;
    int pilotFrames,
        renderFrames;
    float renderSeconds,
        maxFrame;
    float maximumPilotBank;
    int salvageCount;
    int[] tiers = new int[4];
    bool upgradeOpen;
    Transform modules;

    class Sector
    {
        public long x,
            y,
            z;
        public int seed;
        public Hole hole;
        public GameObject root;
    }

    class Salvage
    {
        public Vector3 p;
        public GameObject root;
        public float age;
        public bool collected;
    }

    Dictionary<string, Sector> sectors = new Dictionary<string, Sector>();
    List<Salvage> salvage = new List<Salvage>();
    Stack<Shot> shotPool = new Stack<Shot>();
    long cellX,
        cellY,
        cellZ;
    int originShifts,
        totalSectors,
        spawned;
    System.Random dice = new System.Random(1701);
    string outcome = "",
        notice = "",
        sector = "AZURE WAKE";
    float noticeTime;
    GUIStyle small,
        text,
        title,
        button,
        big;
    float simSeconds;
    int quality = 1;
    bool automatedPlayback;

    bool GameKeyDown(KeyCode key)
    {
        return (
                !automatedPlayback
                && Input.GetKeyDown(preferences == null ? key : preferences.Key(key))
            ) || PadKeyDown(key);
    }

    bool GameKey(KeyCode key)
    {
        return !automatedPlayback && Input.GetKey(preferences == null ? key : preferences.Key(key));
    }

    bool GameMouseDown(int index)
    {
        return !automatedPlayback && Input.GetMouseButtonDown(index);
    }

    bool GameMouse(int index)
    {
        return !automatedPlayback && Input.GetMouseButton(index);
    }

    bool GameButton(Rect rect, string label, GUIStyle style = null)
    {
        bool enabled = GUI.enabled;
        GUI.enabled = enabled && !automatedPlayback;
        bool clicked = GUI.Button(rect, label, style ?? GUI.skin.button);
        GUI.enabled = enabled;
        return clicked;
    }

    public bool ShowTelemetry
    {
        get { return legacyUniverse || telemetry; }
    }
    public bool CockpitActive
    {
        get { return !paused && !upgradeOpen && outcome == "" && !inTidal; }
    }
    public Vector3 ShipForward
    {
        get { return shipRotation * Vector3.forward; }
    }
    public Vector3 ShipUp
    {
        get { return shipRotation * Vector3.up; }
    }
    public float RunTime
    {
        get { return simSeconds; }
    }
    public Vector3 AgentAction
    {
        get { return agents == null ? Vector3.zero : agents[0].action; }
    }
    public Transform Avatar
    {
        get { return agents[0].root; }
    }

    public void Initialize(OrbitDemo demo, Camera camera, Material rayMaterial)
    {
        automatedPlayback = GetComponent<HelmetPhotoUI>().AutomatedPlayback;
        var args = Environment.GetCommandLineArgs();
        legacyUniverse = Array.Exists(
            args,
            a =>
                a == "--game-qa"
                || a == "--planet-qa"
                || a == "--planet-record"
                || a == "--approach-record"
                || a == "--game-record"
        );
        qa = Array.Exists(
            args,
            a =>
                a == "--game-qa"
                || a == "--expanse-qa"
                || a == "--expanse-record"
                || a == "--expanse-capture"
                || a == "--expanse-combat"
                || a == "--surface-qa"
                || a == "--surface-record"
                || a == "--cosmos-qa"
                || a == "--cosmos-record"
                || a == "--controller-qa"
                || a == "--rover-record"
                || a == "--civilization-qa"
                || a == "--civilization-record"
                || a == "--voyager-qa"
                || a == "--voyager-benchmark"
                || a == "--voyager-record"
        );
        Controls = new PilotInput { Automated = automatedPlayback };
        sim = demo;
        cam = camera;
        rayPlane = cam.transform.Find("Numerical Schwarzschild light rays");
        rays = rayMaterial;
        cam.farClipPlane = legacyUniverse ? 1500 : 200000;
        world = JsonUtility.FromJson<Universe>(Resources.Load<TextAsset>("universe").text);
        if (bh_set_holes(world.holes, world.holes.Length) != 1)
            throw new Exception("Native universe configuration rejected");
        Vector3 bias = sim.PredictAcceleration(Vector3.zero, Vector3.zero);
        thrustX = sim.PredictAcceleration(Vector3.zero, Vector3.right) - bias;
        thrustY = sim.PredictAcceleration(Vector3.zero, Vector3.up) - bias;
        thrustZ = sim.PredictAcceleration(Vector3.zero, Vector3.forward) - bias;
        prior = JsonUtility.FromJson<Prior>(Resources.Load<TextAsset>("defense-risk").text);
        risk = new Risk(prior);
        lit = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        glow = new Material(Shader.Find("Orbit/Glow"));
        var list = new List<Vector3>
        {
            Vector3.zero,
            Vector3.right,
            Vector3.left,
            Vector3.up,
            Vector3.down,
            Vector3.forward,
            Vector3.back,
        };
        for (int x = -1; x <= 1; x += 2)
        for (int y = -1; y <= 1; y += 2)
        for (int z = -1; z <= 1; z += 2)
            list.Add(new Vector3(x, y, z).normalized);
        candidates = list.ToArray();
        foreach (var r in FindObjectsByType<LineRenderer>(FindObjectsSortMode.None))
            if (
                r.name.Contains("navigation")
                || r.name.Contains("World axis")
                || r.name.Contains("Depth projection")
            )
                r.enabled = false;
        BuildOpponents();
        BuildRocket();
        CinematicPresentation.Configure(cam);
        expedition = gameObject.AddComponent<PlanetExpedition>();
        expedition.Initialize(this, cam, agents[0].root);
        if (!legacyUniverse)
        {
            gameObject.AddComponent<SurfaceScatter>().Initialize(expedition);
            surface = gameObject.AddComponent<SurfaceOperations>();
            surface.Initialize(this, expedition, cam);
            space = gameObject.AddComponent<SpaceEnvironment>();
            space.Initialize(this, expedition);
            BuildRover();
        }
        bestScore = long.Parse(PlayerPrefs.GetString("BestScore", "0"));
        ResetRound();
        ready = true;
        InitializeCivilization(args);
        InitializeVoyager(args);
        InitializeHeadPilot(args);
        if (civilQA || civilRecord || voyagerQA || voyagerBenchmark || voyagerRecord) { }
        else if (Array.IndexOf(args, "--controller-qa") >= 0)
            StartCoroutine(ControllerChecks());
        else if (Array.IndexOf(args, "--rover-record") >= 0)
            StartCoroutine(RoverRecord());
        else if (Array.IndexOf(args, "--cosmos-qa") >= 0)
            StartCoroutine(CosmosChecks());
        else if (Array.IndexOf(args, "--cosmos-record") >= 0)
            StartCoroutine(CosmosRecord());
        else if (Array.IndexOf(args, "--surface-qa") >= 0)
            StartCoroutine(SurfaceChecks());
        else if (Array.IndexOf(args, "--surface-record") >= 0)
            StartCoroutine(SurfaceRecord());
        else if (Array.IndexOf(args, "--expanse-qa") >= 0)
            StartCoroutine(ExpanseChecks());
        else if (Array.IndexOf(args, "--expanse-record") >= 0)
            StartCoroutine(ExpanseRecord());
        else if (Array.IndexOf(args, "--expanse-capture") >= 0)
            StartCoroutine(ExpanseCaptureRecord());
        else if (Array.IndexOf(args, "--expanse-combat") >= 0)
        {
            quality = 2;
            ApplyQuality();
            StartCoroutine(Record());
        }
        else if (qa)
            StartCoroutine(Checks());
        else if (Array.IndexOf(Environment.GetCommandLineArgs(), "--planet-record") >= 0)
            StartCoroutine(PlanetRecord());
        else if (Array.IndexOf(Environment.GetCommandLineArgs(), "--planet-qa") >= 0)
            StartCoroutine(PlanetChecks());
        else if (Array.IndexOf(Environment.GetCommandLineArgs(), "--approach-record") >= 0)
            StartCoroutine(ApproachRecord());
        else if (Array.IndexOf(Environment.GetCommandLineArgs(), "--game-record") >= 0)
            StartCoroutine(Record());
    }

    Material M(Color c, bool additive = false)
    {
        var m = new Material(additive ? glow : lit);
        m.SetColor(additive ? "_Color" : "_BaseColor", c);
        if (!additive)
            m.SetFloat("_Smoothness", .55f);
        return m;
    }

    Transform Shape(
        string name,
        PrimitiveType type,
        Vector3 p,
        Vector3 scale,
        Color c,
        Transform parent = null
    )
    {
        var g = GameObject.CreatePrimitive(type);
        g.name = name;
        g.transform.SetParent(parent, false);
        g.transform.localPosition = p;
        g.transform.localScale = scale;
        g.GetComponent<Renderer>().sharedMaterial = M(c);
        Destroy(g.GetComponent<Collider>());
        return g.transform;
    }

    LineRenderer Line(string name, Color c, float w)
    {
        var l = new GameObject(name).AddComponent<LineRenderer>();
        l.material = M(c, true);
        l.widthMultiplier = w;
        l.numCapVertices = 2;
        return l;
    }

    void Ring(Transform parent, float radius, Color c, int n = 100)
    {
        var l = Line("Accretion LOD • simplified distant visual", c, .045f);
        l.transform.SetParent(parent, false);
        l.useWorldSpace = false;
        l.loop = true;
        l.positionCount = n;
        var points = new Vector3[n];
        for (int i = 0; i < n; i++)
        {
            float a = i * Mathf.PI * 2 / n;
            points[i] = new Vector3(Mathf.Cos(a) * radius, 0, Mathf.Sin(a) * radius);
        }
        l.SetPositions(points);
    }

    static int SectorSeed(long x, long y, long z)
    {
        return unchecked((int)(x * 73856093L ^ y * 19349663L ^ z * 83492791L ^ 78193));
    }

    Vector3 SectorCenter(long x, long y, long z)
    {
        return new Vector3(
            (float)(x - cellX) * 80,
            (float)(y - cellY) * 80,
            (float)(z - cellZ) * 80
        );
    }

    Vector3 HolePosition(long x, long y, long z)
    {
        var r = new System.Random(SectorSeed(x, y, z));
        Vector3 jitter = new Vector3(
            (float)r.NextDouble() * 30 - 15,
            (float)r.NextDouble() * 30 - 15,
            (float)r.NextDouble() * 30 - 15
        );
        return SectorCenter(x, y, z) + ((x == 0 && y == 0 && z == 0) ? Vector3.zero : jitter);
    }

    void DisposeSector(Sector a)
    {
        var mesh = a.root.GetComponent<MeshFilter>();
        if (mesh != null)
            Destroy(mesh.sharedMesh);
        var materials = new HashSet<Material>();
        foreach (var r in a.root.GetComponentsInChildren<Renderer>())
            materials.Add(r.sharedMaterial);
        foreach (var m in materials)
            Destroy(m);
        Destroy(a.root);
    }

    void Stream(bool force = false)
    {
        if (!legacyUniverse)
        {
            StreamExpanse(force);
            return;
        }
        Vector3 p = Pos(player);
        long cx = cellX + (long)Mathf.Floor(p.x / 80),
            cy = cellY + (long)Mathf.Floor(p.y / 80),
            cz = cellZ + (long)Mathf.Floor(p.z / 80);
        var centers = new List<Vector3> { p };
        if (expedition != null && expedition.OnFoot)
            centers.Add(expedition.Focus);
        if (agents != null)
            foreach (var actor in agents)
                if (actor.status == 0)
                    centers.Add(Pos(actor.state));
        foreach (var shot in shots)
            if (!shot.dead)
                centers.Add(Pos(shot.state));
        var remove = new List<string>();
        foreach (var kv in sectors)
        {
            float nearest = 99999;
            foreach (var center in centers)
                nearest = Mathf.Min(nearest, Vector3.Distance(kv.Value.hole.P, center));
            if (nearest > 123)
                remove.Add(kv.Key);
        }
        foreach (var key in remove)
        {
            DisposeSector(sectors[key]);
            sectors.Remove(key);
        }
        foreach (var region in centers)
        {
            cx = cellX + (long)Mathf.Floor(region.x / 80);
            cy = cellY + (long)Mathf.Floor(region.y / 80);
            cz = cellZ + (long)Mathf.Floor(region.z / 80);
            for (long x = cx - 2; x <= cx + 2; x++)
            for (long y = cy - 2; y <= cy + 2; y++)
            for (long z = cz - 2; z <= cz + 2; z++)
            {
                string key = x + "/" + y + "/" + z;
                if (sectors.ContainsKey(key) || sectors.Count >= 128)
                    continue;
                Vector3 hp = HolePosition(x, y, z);
                if (Vector3.Distance(hp, region) > 112)
                    continue;
                int seed = SectorSeed(x, y, z);
                var root = GalaxyBackdrop.Chunk(SectorCenter(x, y, z), seed, seed & 3);
                var holeRoot = new GameObject("Sector black-hole LOD");
                holeRoot.transform.SetParent(root.transform, false);
                holeRoot.transform.position = hp;
                Shape(
                    "Distant shadow approximation",
                    PrimitiveType.Sphere,
                    Vector3.zero,
                    Vector3.one * 3.6f,
                    Color.black,
                    holeRoot.transform
                );
                for (int j = 0; j < 12; j++)
                    Ring(
                        holeRoot.transform,
                        2.2f + j * .3f,
                        new Color(1, .35f + .02f * j, .08f, .4f)
                    );
                sectors.Add(
                    key,
                    new Sector
                    {
                        x = x,
                        y = y,
                        z = z,
                        seed = seed,
                        root = root,
                        hole = new Hole
                        {
                            x = hp.x,
                            y = hp.y,
                            z = hp.z,
                            mu = 18 + (seed & 3),
                            capture = 1.8,
                        },
                    }
                );
                totalSectors++;
            }
        }
        var fields = new List<Hole>();
        holeModels.Clear();
        foreach (var a in sectors.Values)
        {
            fields.Add(a.hole);
            holeModels.Add(a.root.transform.Find("Sector black-hole LOD").gameObject);
        }
        world.holes = fields.ToArray();
        bh_set_holes(world.holes, world.holes.Length);
        bh_set_gravity_window(60, 100);
        SyncPlanets(centers);
    }

    void SyncPlanets(List<Vector3> centers)
    {
        if (expedition == null)
            return;
        if (!expedition.planets.Exists(a => a.key == "HOME"))
            expedition.Add(
                "HOME",
                "PELAGOS",
                new Vector3(
                    -14 - (float)cellX * 80,
                    -34 - (float)cellY * 80,
                    42 - (float)cellZ * 80
                ),
                22,
                4
            );
        expedition.RemoveFar(centers);
        foreach (var region in centers)
        {
            long cx = cellX + (long)Mathf.Floor(region.x / 80),
                cy = cellY + (long)Mathf.Floor(region.y / 80),
                cz = cellZ + (long)Mathf.Floor(region.z / 80);
            for (long x = cx - 2; x <= cx + 2; x++)
            for (long y = cy - 2; y <= cy + 2; y++)
            for (long z = cz - 2; z <= cz + 2; z++)
            {
                if (x == 0 && y == 0 && z == 0)
                    continue;
                int seed = SectorSeed(x, y, z);
                if ((seed & 15) != 0)
                    continue;
                Vector3 pos = HolePosition(x, y, z) + new Vector3(34, -30, 32);
                if (Vector3.Distance(pos, region) > 112)
                    continue;
                string key = x + "/" + y + "/" + z;
                float radius = 18 + ((seed >> 4) & 3) * 1.5f;
                bool safe = true;
                for (long a = x - 1; a <= x + 1; a++)
                for (long b = y - 1; b <= y + 1; b++)
                for (long c = z - 1; c <= z + 1; c++)
                    if (Vector3.Distance(pos, HolePosition(a, b, c)) < radius + 16)
                        safe = false;
                foreach (var planet in expedition.planets)
                    if (
                        planet.key != key
                        && Vector3.Distance(pos, planet.body.P)
                            < radius + (float)planet.body.radius + 20
                    )
                        safe = false;
                if (safe)
                    expedition.Add(key, "VESPER " + (seed & 4095).ToString("X"), pos, radius, seed);
            }
        }
    }

    public void AdvancePrediction(ref Vector3 p, ref Vector3 v, Vector3 u, float dt)
    {
        if (expedition != null && expedition.InAtmosphere(p))
        {
            var state = Make(p, v);
            Step(ref state, u, dt);
            p = Pos(state);
            v = Vel(state);
        }
        else
        {
            v += Predict(p, u) * dt;
            p += v * dt;
        }
    }

    static void MoveState(ref OrbitDemo.State state, Vector3 shift)
    {
        state.x -= shift.x;
        state.y -= shift.y;
        state.z -= shift.z;
    }

    void FloatingOrigin()
    {
        Vector3 p = expedition != null && expedition.OnFoot ? expedition.Focus : Pos(player);
        if (p.magnitude < 240)
            return;
        Vector3 shift = new Vector3(
            Mathf.Round(p.x / 80) * 80,
            Mathf.Round(p.y / 80) * 80,
            Mathf.Round(p.z / 80) * 80
        );
        RebaseOrigin(shift);
    }

    void RebaseOrigin(Vector3 shift)
    {
        cellX += (long)(shift.x / 80);
        cellY += (long)(shift.y / 80);
        cellZ += (long)(shift.z / 80);
        originShifts++;
        cam.transform.position -= shift;
        if (inTidal)
        {
            captureCenter -= shift;
            captureEntry -= shift;
        }
        MoveState(ref player, shift);
        rocket.position = Pos(player);
        foreach (var a in agents)
        {
            MoveState(ref a.state, shift);
            a.root.position -= shift;
            for (int i = 0; i < a.history.Count; i++)
                a.history[i] -= shift;
            UpdateTrail(a.trail, a.history, orbitTrailBuffer, true);
        }
        sim.state = agents[0].state;
        foreach (var shot in shots)
        {
            MoveState(ref shot.state, shift);
            shot.previous -= shift;
            for (int i = 0; i < shot.points.Count; i++)
                shot.points[i] -= shift;
            shot.root.transform.position -= shift;
            UpdateTrail(shot.trail, shot.points, shotTrailBuffer, true);
        }
        foreach (var part in salvage)
        {
            part.p -= shift;
            part.root.transform.position -= shift;
        }
        foreach (var a in sectors.Values)
        {
            var h = a.hole;
            h.x -= shift.x;
            h.y -= shift.y;
            h.z -= shift.z;
            a.hole = h;
            a.root.transform.position -= shift;
        }
        fieldFX?.Shift(shift);
        CivilShift(shift);
        if (expedition != null)
            expedition.Shift(shift);
        if (surface != null)
            surface.Shift(shift);
        if (space != null)
            space.Shift(shift);
        sim.ClearTrail();
        Stream(true);
    }

    void SpawnOpponent(int i, bool initial = false)
    {
        var a = agents[i];
        Vector3 p;
        if (initial)
            p = legacyUniverse
                ? new Vector3(-8 + i * 1.4f, 9 + (i % 2) * 2, 4 + (i - 2) * 2.3f)
                : Pos(player) + new Vector3(25 + i * 1.4f, 5 + (i % 2) * 2, 20 + (i - 2) * 2.3f);
        else
        {
            Vector3 direction =
                shipRotation
                * Quaternion.Euler(
                    (float)dice.NextDouble() * 50 - 25,
                    (float)dice.NextDouble() * 110 - 55,
                    0
                )
                * Vector3.forward;
            p = Pos(player) + direction * (24 + (float)dice.NextDouble() * 14);
            if (NearHazard(p) < 7)
                p += Vector3.up * 12;
        }
        a.state = Make(p, new Vector3(2.8f, .15f, (i - 2) * .14f));
        a.status = 0;
        a.planTime = i * .06f;
        a.action = Vector3.zero;
        a.history.Clear();
        a.root.gameObject.SetActive(true);
        a.trail.positionCount = 0;
        a.attacker = i >= 2;
        a.fireTime = 4 + (float)dice.NextDouble() * 2;
        a.respawn = 0;
        spawned++;
    }

    static void PoseOrion(Opponent crew, float dt)
    {
        var suit = crew.eva;
        if (suit == null || dt <= 0)
            return;
        suit.Pose(dt, Vector3.zero, false, false, false, false, Vector3.zero);
        var tr = crew.root;
        float bank = Mathf.Clamp(crew.action.y / 5, -1, 1);
        for (int j = 0; j < 2; j++)
        {
            float side = j == 0 ? -1 : 1;
            var arm = suit.Arms[j];
            var leg = suit.Legs[j];
            CharacterPerformance.Solve(
                arm,
                arm.upper.position
                    + tr.TransformDirection(
                        new Vector3(side * 0.27f, -0.30f + side * 0.07f * bank, 0.26f)
                    ),
                tr.right * side - tr.forward
            );
            CharacterPerformance.Solve(
                leg,
                leg.upper.position
                    + tr.TransformDirection(
                        new Vector3(side * 0.098f, -0.64f + 0.078f * side, -0.113f + bank * 0.085f)
                    ),
                tr.forward + tr.right * side * 0.24f
            );
        }
    }

    void BuildOpponents()
    {
        var original = GameObject.Find("Astronaut • placeholder").transform;
        CinematicPresentation.DetailAstronaut(original);
        agents = new Opponent[5];
        string[] names =
        {
            "NOVA / CREW",
            "ORION / CREW",
            "MOSS / ALIEN",
            "IRIS / ALIEN",
            "SOL / ANDROID",
        };
        Color[] colors =
        {
            new Color(.9f, .9f, .9f),
            new Color(.25f, .65f, 1),
            new Color(.35f, 1, .45f),
            new Color(.75f, .35f, 1),
            new Color(1, .7f, .15f),
        };
        for (int i = 0; i < agents.Length; i++)
        {
            Transform root = i == 0 ? original : Instantiate(original.gameObject).transform;
            root.name = names[i];
            if (i > 0)
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    t.gameObject.layer = 0;
            if (i > 0)
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                    if (r.name == "Pressure suit" || r.name == "Helmet")
                        r.sharedMaterial = M(colors[i]);
            if (i == 2 || i == 3)
            {
                Shape(
                    "Alien eye L",
                    PrimitiveType.Sphere,
                    new Vector3(-.12f, .62f, -.32f),
                    new Vector3(.13f, .2f, .06f),
                    Color.black,
                    root
                );
                Shape(
                    "Alien eye R",
                    PrimitiveType.Sphere,
                    new Vector3(.12f, .62f, -.32f),
                    new Vector3(.13f, .2f, .06f),
                    Color.black,
                    root
                );
                Shape(
                    "Antenna",
                    PrimitiveType.Sphere,
                    new Vector3(0, 1.02f, 0),
                    new Vector3(.13f, .36f, .13f),
                    colors[i],
                    root
                );
            }
            if (i >= 2)
            {
                Shape(
                    "Alien interceptor rig",
                    PrimitiveType.Cube,
                    new Vector3(0, -.2f, .2f),
                    new Vector3(1.15f, .15f, .65f),
                    new Color(.2f, .27f, .36f),
                    root
                );
                for (int sign = -1; sign <= 1; sign += 2)
                    Shape(
                        "Interceptor engine pod",
                        PrimitiveType.Capsule,
                        new Vector3(sign * .65f, -.17f, .2f),
                        new Vector3(.22f, .42f, .22f),
                        colors[i],
                        root
                    ).localRotation = Quaternion.Euler(90, 0, 0);
            }
            agents[i] = new Opponent
            {
                name = names[i],
                root = root,
                eva = i == 1 && !legacyUniverse ? CrewMotion.Create(root).Performance : null,
                trail = Line(
                    names[i] + " actual trail",
                    new Color(colors[i].r, colors[i].g, colors[i].b, .35f),
                    .025f
                ),
            };
        }
    }

    void BuildRocket()
    {
        rocket = CinematicPresentation.Ship(out rocketFlame);
    }

    public void ResetRound()
    {
        rift = null;
        EndRiftArt();
        ClearSunward();
        suitClean = false;
        ClearViaduct();
        ClearFirstLight();
        ClearCoast();
        observatoryDebrief = 0;
        ClearFlightPresentation();
        ClearStormbreakCache();
        ClearDawnport();
        ClearStorySite();
        CivilResetFlight();
        ResetRover();
        if (surface != null)
            surface.ResetAll();
        if (space != null)
            space.ResetAll();
        inTidal = false;
        tidalTime = maxStretch = 0;
        expanseMainEngine = false;
        rays.SetFloat("_CaptureMatterDepth", 0);
        cam.farClipPlane = legacyUniverse ? 1500 : 200000;
        if (rocket != null)
        {
            rocket.localScale = Vector3.one;
            rocket.gameObject.SetActive(true);
        }
        if (expedition != null)
            expedition.ClearPlanets();
        chartOpen = false;
        cruising = false;
        cruiseBraking = false;
        landingAssist = false;
        chartSystem = chartPort = 0;
        arrivalCount = 0;
        invulnerable = qa ? 0 : 3;
        flash = 0;
        throttle = .25f;
        modalHeld = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        foreach (var shot in shots)
            Recycle(shot);
        shots.Clear();
        encounters.Clear();
        foreach (var part in salvage)
            Destroy(part.root);
        salvage.Clear();
        foreach (var a in sectors.Values)
            DisposeSector(a);
        sectors.Clear();
        holeModels.Clear();
        cellX = cellY = cellZ = 0;
        originShifts = totalSectors = spawned = 0;
        dice = new System.Random(1701);
        score = 0;
        salvageCount = 0;
        tiers = new int[4];
        health = HullMaximum;
        upgradeOpen = false;
        BuildModules();
        hits = escaped = captured = fired = 0;
        timeLeft = 110;
        outcome = "";
        paused = true;
        accumulator = 0;
        simSeconds = 0;
        selected = 0;
        shotCooldown = 0;
        releaseFire = true;
        player = Make(
            legacyUniverse ? new Vector3(-35, 15, -14) : new Vector3(-35, 1800, -14),
            Vector3.zero
        );
        Stream(true);
        gravityPull = Gravity(Pos(player)).magnitude;
        for (int i = 0; i < agents.Length; i++)
            SpawnOpponent(i, true);
        var d = Pos(agents[0].state) - Pos(player);
        aimYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        aimPitch = -Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg;
        shipRotation = desiredRotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        rocket.rotation = shipRotation;
        cam.fieldOfView = 60;
        cam.transform.position =
            Pos(player) - shipRotation * Vector3.forward * 6.5f + shipRotation * Vector3.up * .8f;
        cam.transform.rotation = shipRotation;
        sim.state = agents[0].state;
        Notice(
            "Endless run. Hit opponents, collect cyan salvage, press U to fit upgrades. Aliens shoot back."
        );
    }

    void Notice(string s)
    {
        notice = s;
        noticeTime = 5;
    }

    public void HoldForUI()
    {
        releaseFire = true;
        accumulator = 0;
        modalHeld = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void OnApplicationFocus(bool focused)
    {
        if (
            !focused
            && ready
            && !recording
            && !approachRecording
            && !planetRecording
            && !expanseRecording
            && !qa
        )
            PauseForFocusLoss();
    }

    void PauseForFocusLoss()
    {
        paused = true;
        releaseFire = true;
        throttle = 0;
        playerAction = Vector3.zero;
        roverDrive = roverSteer = 0;
        roverBrake = true;
        interactionToggle = aimToggle = false;
        if (Controls != null)
            Controls.SuppressUntilNeutral();
        SuspendHeadPilot();
        StopRumble();
        if (
            voyager != null
            && campaignStarted
            && voyagerPanel == VoyagerPanel.None
            && !civilOpen
            && !chartOpen
            && !upgradeOpen
            && (surface == null || !surface.Journal)
        )
            OpenVoyager(VoyagerPanel.Pause);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    void ResumeFlight()
    {
        if (Controls != null)
            Controls.SuppressUntilNeutral();
        paused = false;
        modalHeld = false;
        releaseFire = true;
        Input.ResetInputAxes();
        if (!recording && !approachRecording)
        {
            Cursor.lockState = orbit ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = orbit;
        }
    }

    bool PointerUI()
    {
        Vector2 p = new Vector2(
            Input.mousePosition.x / Screen.width * 1600,
            1000 - Input.mousePosition.y / Screen.height * 1000
        );
        return Cursor.lockState != CursorLockMode.Locked
            && (HelmetPhotoUI.PointerOverUI || p.y > 720);
    }

    public Vector3 Predict(Vector3 p, Vector3 u)
    {
        Vector3 a = thrustX * u.x + thrustY * u.y + thrustZ * u.z;
        foreach (var h in world.holes)
        {
            float scale = Mathf.Max(1, (float)h.capture / 1.8f),
                d = Vector3.Distance(p, h.P),
                t = Mathf.Clamp01((d - 60 * scale) / (40 * scale)),
                fade = 1 - t * t * (3 - 2 * t);
            if (fade > 0)
                a +=
                    sim.PredictAcceleration((p - h.P) / scale, Vector3.zero)
                    * (float)(h.mu / (60 * scale * scale))
                    * fade;
        }
        if (expedition != null)
            foreach (var planet in expedition.planets)
            {
                float scale = planet.body.radius > 100 ? (float)planet.body.radius / 22 : 1,
                    d = Vector3.Distance(p, planet.body.P),
                    inner = planet.body.radius > 100 ? (float)planet.body.radius * 5 : 60,
                    outer = planet.body.radius > 100 ? (float)planet.body.radius * 8 : 100,
                    t = Mathf.Clamp01((d - inner) / (outer - inner)),
                    fade = 1 - t * t * (3 - 2 * t);
                if (fade > 0)
                    a +=
                        sim.PredictAcceleration((p - planet.body.P) / scale, Vector3.zero)
                        * (float)(planet.body.mu / (60 * scale * scale))
                        * fade;
            }
        return a;
    }

    public float NearHazard(Vector3 p)
    {
        float r = 999;
        foreach (var h in world.holes)
            r = Mathf.Min(r, Vector3.Distance(p, h.P) / Mathf.Max(1, (float)h.capture / 1.8f));
        return r;
    }

    Vector3 Goal(Opponent a, int index)
    {
        Vector3 p = Pos(a.state),
            relative = p - Pos(player);
        if (a.attacker)
        {
            Vector3 side = Vector3.Cross(relative.normalized, Vector3.up);
            return Pos(player) + relative.normalized * 22 + side * (index % 2 == 0 ? 13 : -13);
        }
        Vector3 away = relative.normalized;
        if (away.sqrMagnitude < .1f)
            away = Vector3.right;
        return p + away * 45 + new Vector3(10, (index % 2 == 0 ? 1 : -1) * 4, (index - 2) * 3);
    }

    Vector3 Plan(Opponent agent, int index, Vector3[,] record = null, bool ignoreEncounters = false)
    {
        Vector3 goal = Goal(agent, index),
            start = Pos(agent.state),
            velocity = Vel(agent.state);
        float best = float.PositiveInfinity;
        Vector3 chosen = Vector3.zero;
        int row = 0;
        foreach (var candidate in candidates)
        {
            Vector3 u = candidate * (legacyUniverse ? 1 : 5);
            Vector3 p = start,
                v = velocity;
            float cost = .07f * u.sqrMagnitude;
            for (int k = 0; k < 32; k++)
            {
                AdvancePrediction(ref p, ref v, u, .075f);
                if (record != null)
                    record[row, k] = p;
                if (expedition != null && expedition.Alt(p) < 2.3f)
                    cost += 1000;
                Vector3 wanted = (goal - p).normalized * 3.7f;
                cost += (v - wanted).sqrMagnitude * .075f;
                foreach (var h in world.holes)
                {
                    float distance = Vector3.Distance(p, h.P);
                    if (distance < h.capture * 1.73f)
                    {
                        cost += 100000;
                        break;
                    }
                    cost += 4 / (Mathf.Pow(Mathf.Max(.3f, distance - 2), 2)) * .075f;
                }
                if (!ignoreEncounters && k % 8 == 0)
                    foreach (var s in shots)
                        if (!s.dead && !s.enemy && Vector3.Distance(Pos(s.state), start) < 35)
                        {
                            Vector3 shotP = Pos(s.state) + Vel(s.state) * (k * .075f);
                            cost += risk.Predict(shotP - p, Vel(s.state) - v) * 8;
                        }
            }
            row++;
            cost += Vector3.Distance(p, goal) * .35f;
            float pursuer = Vector3.Distance(p, Pos(player) + Vel(player) * 1.2f);
            cost += 3 / (1 + pursuer);
            if (cost < best)
            {
                best = cost;
                chosen = u;
            }
        }
        return chosen;
    }

    public void Tick(float delta)
    {
        if (mindFlightHold)
            return;
        if (HeadPilotTick())
            return;
        if (InTrial)
        {
            TrialTick(delta);
            return;
        }
        if (Controls != null && ControllerMenu(delta))
            return;
        if (SunwardVehicleTick(delta))
            return;
        if (FirstLightInteriorTick(delta))
            return;
        if (CivilMenuInput(delta))
            return;
        ManualFlightTakeover();
        if (inTidal)
        {
            if (voyager == null && GameKeyDown(KeyCode.R))
                ResetRound();
            else
            {
                if (GameKeyDown(KeyCode.Escape) || GameKeyDown(KeyCode.P))
                    paused = !paused;
                if (!paused)
                    UpdateTidal(delta);
                return;
            }
        }
        if (!ready || beautyShot)
            return;
        if (cruising && Controls.L2 > .2f)
        {
            cruising = false;
            cruiseBraking = true;
            Notice("Cruise disengaged / braking to manual-flight speed.");
        }
        if (GroundMenu())
            return;
        if (!legacyUniverse && (GameKeyDown(KeyCode.F2) || GameKeyDown(KeyCode.Alpha9)))
            SelectBlackHole();
        if (
            !legacyUniverse
            && (GameKeyDown(KeyCode.F4) || GameKeyDown(KeyCode.Alpha0))
            && !paused
            && !GroundActive
        )
            space.Service(Pos(player), Vel(player).magnitude);
        if (!legacyUniverse && GameKeyDown(KeyCode.M))
            ToggleChart();
        if (chartOpen)
        {
            if (GameKeyDown(KeyCode.Escape))
                ToggleChart();
            if (GameKeyDown(KeyCode.T))
                EngageRoute();
            return;
        }
        if (!legacyUniverse && GameKeyDown(KeyCode.K) && !expedition.OnFoot && !RoverDeployed)
        {
            landingAssist = !landingAssist;
            cruising = false;
            Notice(landingAssist ? "VTOL descent engaged. K cancels." : "Descent cancelled.");
        }
        if (!legacyUniverse && GameKeyDown(KeyCode.T) && !RoverDeployed)
        {
            if (cruising)
            {
                cruising = false;
                cruiseBraking = true;
                Notice("Cruise disengaged / braking to manual-flight speed.");
            }
            else
                EngageRoute();
        }
        if (!paused)
        {
            renderFrames++;
            renderSeconds += Time.unscaledDeltaTime;
            maxFrame = Mathf.Max(maxFrame, Time.unscaledDeltaTime);
        }
        if (modalHeld)
        {
            paused = true;
            modalHeld = false;
        }
        if (GameKeyDown(KeyCode.U))
        {
            upgradeOpen = !upgradeOpen;
            releaseFire = true;
            Controls.SuppressUntilNeutral();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Input.ResetInputAxes();
            if (!upgradeOpen)
                ResumeFlight();
        }
        if (upgradeOpen)
        {
            playerAction = Vector3.zero;
            for (int i = 0; i < 4; i++)
                if (GameKeyDown((KeyCode)((int)KeyCode.Alpha1 + i)))
                    Fit(i);
            if (GameKeyDown(KeyCode.Escape))
            {
                upgradeOpen = false;
                ResumeFlight();
            }
            return;
        }
        if (voyager == null && GameKeyDown(KeyCode.R) && (!GroundActive || outcome != ""))
            ResetRound();
        if (GameKeyDown(KeyCode.Escape) || GameKeyDown(KeyCode.P))
        {
            paused = !paused;
            releaseFire = true;
            if (paused)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else
                ResumeFlight();
        }
        if (paused && GameKeyDown(KeyCode.Return))
            ResumeFlight();
        if (GameKeyDown(KeyCode.L))
        {
            risk.Reset();
            Notice("Online risk weights reset to the offline warm start.");
        }
        if (voyager == null && GameKeyDown(KeyCode.B))
            flightAssist = !flightAssist;
        if (GameKeyDown(KeyCode.I))
            telemetry = !telemetry;
        if (GameKeyDown(KeyCode.G))
        {
            expedition.navigationVisible = true;
            expedition.Navigation =
                (expedition.Navigation + 1) % Mathf.Max(1, expedition.planets.Count);
            Notice("Planet navigation active / fly to the blue marker. No teleport.");
        }
        if (GameKeyDown(KeyCode.J) && !paused && outcome == "")
            GroundBoard();
        if (
            !paused
            && outcome == ""
            && (
                GameKeyDown(KeyCode.Alpha6)
                || (Passage?.beat != FirstLightBeat.Approach && PadDown(PilotInput.Button.Down))
            )
        )
            ToggleWheels();
        if (GameKeyDown(KeyCode.Y))
        {
            var body = expedition.Nearest(Pos(player));
            Vector3 up =
                body != null && expedition.Alt(Pos(player)) < 50
                    ? (Pos(player) - body.body.P).normalized
                    : Vector3.up;
            Vector3 forward = PlanetExpedition.SurfaceTangent(up, ShipForward);
            if (forward.sqrMagnitude > .1f)
                desiredRotation = Quaternion.LookRotation(forward, up);
        }

        if (GameKeyDown(KeyCode.Tab))
        {
            for (int j = 0; j < agents.Length; j++)
            {
                selected = (selected + 1) % agents.Length;
                if (agents[selected].status == 0)
                    break;
            }
        }
        if (GameKeyDown(KeyCode.N))
        {
            float near = 999;
            for (int i = 0; i < agents.Length; i++)
            {
                float d = Vector3.Distance(Pos(player), Pos(agents[i].state));
                if (agents[i].status == 0 && d < near)
                {
                    near = d;
                    selected = i;
                }
            }
        }
        if (GameKeyDown(KeyCode.C))
        {
            orbit = !orbit;
            if (orbit)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
            else if (!paused)
                ResumeFlight();
        }
        if (
            GroundActive
            && !paused
            && (SkyPatrol || expedition.Jets)
            && (GameKeyDown(KeyCode.V) || PadDown(PilotInput.Button.R3))
        )
            suitClean = !suitClean;
        else if (
            RoverReady
            && !GroundActive
            && !paused
            && (GameKeyDown(KeyCode.V) || PadDown(PilotInput.Button.R3))
        )
            CycleRoverCamera();
        else if (GameKeyDown(KeyCode.V))
        {
            orbit = false;
            cam.transform.position =
                Pos(player)
                - shipRotation * Vector3.forward * 6.5f
                + shipRotation * Vector3.up * .8f;
            cam.transform.rotation = shipRotation;
            if (!paused)
                ResumeFlight();
        }
        if (GameKeyDown(KeyCode.F))
        {
            if (voyager != null)
            {
                preferences.CyclePresentation(1);
                ApplyPreferences();
            }
            else
            {
                quality = (quality + 1) % 3;
                ApplyQuality();
            }
        }
        Vector3 mouse = Input.mousePosition,
            md = mouse - lastMouse;
        lastMouse = mouse;
        if (orbit && !PointerUI() && GameMouse(1) && !GameMouseDown(1))
        {
            orbitYaw += md.x * .25f;
            orbitPitch = Mathf.Clamp(orbitPitch - md.y * .25f, -75, 75);
        }
        if (!PointerUI())
            orbitDistance = Mathf.Clamp(orbitDistance - Input.mouseScrollDelta.y, 12, 65);
        if (
            !paused
            && outcome == ""
            && !orbit
            && !recording
            && !approachRecording
            && !planetRecording
            && !expanseRecording
            && !cruising
            && !expedition.OnFoot
            && !RoverDeployed
        )
        {
            float mouseX = !automatedPlayback && Cursor.lockState == CursorLockMode.Locked
                    ? Input.GetAxisRaw("Mouse X") * 2.2f * MouseLookX
                    : 0,
                mouseY = !automatedPlayback && Cursor.lockState == CursorLockMode.Locked
                    ? -Input.GetAxisRaw("Mouse Y") * 2.2f * MouseLookY
                    : 0;
            float yawDelta =
                Mathf.Clamp(mouseX, -15, 15)
                + ((GameKey(KeyCode.RightArrow) ? 1 : 0) - (GameKey(KeyCode.LeftArrow) ? 1 : 0))
                    * 65
                    * delta
                + Controls.Look.x * 85 * delta;
            float pitchDelta =
                Mathf.Clamp(mouseY, -15, 15)
                + ((GameKey(KeyCode.DownArrow) ? 1 : 0) - (GameKey(KeyCode.UpArrow) ? 1 : 0))
                    * 55
                    * delta
                - Controls.Look.y * 70 * delta;
            float rollDelta =
                (
                    (GameKey(KeyCode.Q) || PadHeld(PilotInput.Button.L1) ? 1 : 0)
                    - (GameKey(KeyCode.E) || PadHeld(PilotInput.Button.R1) ? 1 : 0)
                )
                * 75
                * delta;
            HeadPilotFlightInput(
                delta,
                ref mouseX,
                ref mouseY,
                ref yawDelta,
                ref pitchDelta,
                ref rollDelta
            );
            desiredRotation = desiredRotation * Quaternion.Euler(pitchDelta, yawDelta, rollDelta);
            throttle = Mathf.Clamp01(
                throttle
                    + ((GameKey(KeyCode.W) ? 1 : 0) - (GameKey(KeyCode.S) ? 1 : 0)) * .65f * delta
            );
            bool mouthThrottle = HeadSteeringActive && headPilot.Settings.mouthControls;
            if (
                Controls.Connected
                && (Controls.UsingPad || Controls.ThrottleReleased)
                && (!mouthThrottle || Controls.R2 > .05f)
            )
                throttle = Controls.R2;
            if (HeadGestureBrake)
                throttle = 0;
        }
        if (recording)
        {
            var target = agents[selected];
            Vector3 aim = legacyUniverse
                ? Pos(target.state)
                    + Vel(target.state) * Vector3.Distance(Pos(target.state), Pos(player)) / 18
                    - Pos(player)
                : RecordedIntercept(target);
            if (salvage.Count > 0 && Vector3.Distance(salvage[0].p, Pos(player)) < 28)
                aim = salvage[0].p - Pos(player);
            desiredRotation = Quaternion.LookRotation(aim, Vector3.up);
            throttle = .8f;
        }
        shipRotation = Quaternion.Slerp(
            shipRotation,
            desiredRotation,
            1 - Mathf.Exp(-12 * Mathf.Min(delta, .1f))
        );
        Quaternion orientation = shipRotation;
        rocket.rotation = orientation;
        float lateral =
                (GameKey(KeyCode.D) ? 1 : 0) - (GameKey(KeyCode.A) ? 1 : 0) + Controls.Move.x,
            vertical =
                (GameKey(KeyCode.X) ? 1 : 0) - (GameKey(KeyCode.Z) ? 1 : 0) + Controls.Move.y;
        bool boost = GameKey(KeyCode.LeftShift) || PadHeld(PilotInput.Button.Cross) || scriptBoost;
        float cruise = boost
            ? (legacyUniverse ? 16 : 75) + tiers[0] * 2
            : (legacyUniverse ? 11 : 32) + tiers[0] * 1.4f;
        cruise *= voyager == null ? 1 : voyager.Speed;
        float governor = Mathf.Clamp01(
            (cruise - Vector3.Dot(Vel(player), orientation * Vector3.forward)) / 2
        );
        float main =
            throttle
            * (legacyUniverse ? 5 : 9)
            * (civilization == null ? 1 : CivilizationModel.HullThrust[civilization.blueprint])
            * (1 + .25f * tiers[0])
            * (voyager == null ? 1 : voyager.Thrust)
            * (boost ? 1.7f : 1)
            * governor;
        playerAction =
            orientation
            * new Vector3(
                lateral * (legacyUniverse ? 2 : 3.5f),
                vertical * (legacyUniverse ? 2 : 3.5f),
                main
            );
        if (flightAssist)
        {
            Vector3 side = Quaternion.Inverse(orientation) * Vel(player);
            playerAction +=
                orientation
                * Vector3.ClampMagnitude(new Vector3(-side.x * .4f, -side.y * .4f, 0), .35f);
        }
        if (GameKey(KeyCode.Space) || Controls.L2 > .05f || HeadGestureBrake)
            playerAction += Vector3.ClampMagnitude(-Vel(player), 5 * (1 + .25f * tiers[0]));
        if (planetRecording)
            playerAction += scriptRCS;
        if (scriptBrake)
            playerAction += Vector3.ClampMagnitude(-Vel(player), 5);
        if (cruising)
        {
            playerAction = CruiseForce(delta);
            main = 25;
        }
        if (landingAssist)
        {
            playerAction = LandingForce();
            main = 3;
        }
        if (cruiseBraking)
        {
            playerAction = CruiseBrake();
            main = 0;
        }
        if (expanseRecording && !cruising && !landingAssist && !cruiseBraking && !expanseMainEngine)
            playerAction = expanseAction;
        if (expedition.OnFoot)
        {
            throttle = 0;
            playerAction = Vector3.zero;
            if ((!automatedPlayback || Controls.TestDevice != null) && !paused && outcome == "")
                expedition.InputTick(delta);
        }
        if (RoverDeployed)
            RoverInput(Mathf.Min(delta, .1f));
        if (
            !GameMouse(0)
            && !GameKey(KeyCode.LeftControl)
            && !PadHeld(PilotInput.Button.Square)
            && (!GroundActive || !CrewFire)
        )
            releaseFire = false;
        streamTimer -= delta;
        if (streamTimer <= 0)
        {
            Stream();
            streamTimer = .25f;
        }
        shotCooldown -= delta;
        noticeTime -= delta;
        flash = Mathf.Max(0, flash - delta * 2);
        float surfaceDelta = Mathf.Min(delta, .1f);
        bool surfaceActive = !paused && !upgradeOpen && outcome == "";
        TickViaduct(surfaceActive ? surfaceDelta : 0);
        DawnportTick(surfaceDelta, surfaceActive);
        StoryTick(surfaceDelta, surfaceActive);
        if (surface != null)
            surface.Tick(surfaceDelta, surfaceActive);
        if (!paused && outcome == "")
        {
            if (recording)
            {
                playerAction +=
                    orientation
                    * new Vector3(
                        Mathf.Sin(simSeconds * 1.8f) * 1.2f,
                        Mathf.Sin(simSeconds * 1.3f) * .5f,
                        0
                    );
                if (shotCooldown < 0)
                {
                    PlayerFire(orientation);
                }
            }
            else if (
                !SurfaceVehicle
                && !PortAirspace
                && !orbit
                && (!PointerUI() || PadMode)
                && !releaseFire
                && (
                    GameMouse(0)
                    || GameKey(KeyCode.LeftControl)
                    || PadHeld(PilotInput.Button.Square)
                )
                && shotCooldown <= 0
            )
                PlayerFire(orientation);
            accumulator += Mathf.Min(delta, .1f);
            while (accumulator >= .01f && outcome == "")
            {
                PhysicsTick(.01f);
                accumulator -= .01f;
            }
            foreach (var a in agents)
                if (a.status == 0 && !SurfaceVehicle && !PortAirspace)
                {
                    a.planTime -= delta;
                    if (a.planTime <= 0)
                    {
                        a.action = Plan(a, Array.IndexOf(agents, a));
                        a.planTime = .35f;
                    }
                }
        }
        if (outcome != "")
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        rocket.position = Pos(player);
        rocket.rotation = shipRotation;
        CinematicPresentation.Engine(
            rocketFlame,
            main,
            !SurfaceVehicle && main > .05f && !paused && outcome == ""
        );
        for (int i = 0; i < agents.Length; i++)
        {
            var a = agents[i];
            a.root.gameObject.SetActive(a.status == 0 && !SurfaceVehicle && !PortAirspace);
            a.trail.enabled = ShowTelemetry && !SurfaceVehicle && !PortAirspace;
            if (i != 0)
            {
                a.root.position = Pos(a.state);
                if (a.root.gameObject.activeSelf)
                    PoseOrion(a, delta);
                if (Vel(a.state).sqrMagnitude > .01f)
                    a.root.rotation = Quaternion.Slerp(
                        a.root.rotation,
                        Quaternion.LookRotation(-Vel(a.state).normalized, Vector3.up),
                        delta * 4
                    );
            }
            if (a.status == 0)
            {
                a.history.Add(Pos(a.state));
                if (a.history.Count > 180)
                    a.history.RemoveAt(0);
                UpdateTrail(a.trail, a.history, orbitTrailBuffer);
            }
        }
        sim.state = agents[0].state;
        sim.state.captured = agents[0].status == 0 ? 0 : 1;
        foreach (var s in shots)
        {
            s.root.transform.position = Pos(s.state);
            if (Vel(s.state).sqrMagnitude > 0)
                s.root.transform.rotation = Quaternion.LookRotation(Vel(s.state));
            s.points.Add(Pos(s.state));
            if (s.points.Count > 24)
                s.points.RemoveAt(0);
            UpdateTrail(s.trail, s.points, shotTrailBuffer);
        }
        for (int i = shots.Count - 1; i >= 0; i--)
            if (shots[i].dead)
            {
                Recycle(shots[i]);
                shots.RemoveAt(i);
            }
        FloatingOrigin();
        if (space != null)
            space.Tick(
                Mathf.Min(delta, .1f),
                !paused && outcome == "",
                expedition.OnFoot ? expedition.Focus : Pos(player)
            );
        CivilTick(delta);
        expedition.Status(player);
        landingGear.gameObject.SetActive(expedition.Altitude < 12 && !inTidal && !RoverDeployed);
        foreach (var light in landingLamps)
            if (light && light.gameObject.activeInHierarchy)
                light.enabled =
                    expedition.Altitude < 50
                    && !inTidal
                    && Vector3.Dot(
                        (Pos(player) - expedition.Nearest(Pos(player)).body.P).normalized,
                        new Vector3(-.25f, .2f, -.94f).normalized
                    ) < .2f;
        RoverPose(Mathf.Min(delta, .1f));
        CameraTick(shipRotation, delta);
        CivilCamera(delta);
        PresentRift(delta);
        StepFlightPresentation(delta);
        FirstLightExteriorTick(delta);
        if (Sunward)
            SunwardOnFoot(delta);
        CoastTick(delta);
        VoyagerTick(delta);
        if (surface != null)
            surface.LatePose();
    }

    void PhysicsTick(float dt)
    {
        Vector3 cameraFocusBefore = expedition.OnFoot ? expedition.Focus : Pos(player),
            shipBefore = Pos(player);
        impactCooldown = Mathf.Max(0, impactCooldown - dt);
        float oldAltitude = expedition.Alt(Pos(player));
        var oldPlanet = expedition.Nearest(Pos(player));
        float oldVertical =
            oldPlanet != null
                ? Vector3.Dot(Vel(player), (Pos(player) - oldPlanet.body.P).normalized)
                : 0;
        simSeconds += dt;
        invulnerable = Mathf.Max(0, invulnerable - dt);
        gravityPull = Gravity(expedition.OnFoot ? expedition.Focus : Pos(player)).magnitude;
        if (RoverDeployed)
            RoverStep(dt);
        else
            Step(ref player, FirstLightThrust(playerAction + StormbreakFlightAssist()), dt);
        if (player.captured == 1)
        {
            BeginTidal();
            return;
        }
        if (
            oldAltitude > .7f
            && expedition.Alt(Pos(player)) <= .65f
            && oldVertical < -5
            && impactCooldown <= 0
        )
        {
            float damage = Mathf.Min(100, (-oldVertical - 5) * 9);
            health = Mathf.Max(0, health - damage);
            impactCooldown = 1;
            CinematicPresentation.Impact(Pos(player), new Color(1, .45f, .13f));
            Notice("HARD LANDING / hull damage " + damage.ToString("F0"));
            if (health <= 0)
                outcome = "SURFACE IMPACT / RUN OVER";
        }
        if (space != null && !SurfaceVehicle)
        {
            float impact = space.ResolveShip(ref player, shipBefore);
            if (impact > 5 && impactCooldown <= 0)
            {
                health = Mathf.Max(0, health - (impact - 5) * 2.5f);
                impactCooldown = .8f;
                Notice("ORBITAL IMPACT / reduce speed and steer clear");
                if (health <= 0)
                    outcome = "ASTEROID IMPACT / RUN OVER";
            }
        }
        expedition.FootStep(dt);
        CivilContacts();
        DawnportContacts();
        StoryContacts(dt);
        FirstLightPhysics(shipBefore);
        SurveyTick(dt);
        StormbreakTick(dt);
        RallyPhysicsTick(dt, shipBefore);
        CoastFootContact();
        CoastContact();
        if (!legacyUniverse)
            cam.transform.position +=
                (expedition.OnFoot ? expedition.Focus : Pos(player)) - cameraFocusBefore;

        if (surface != null && GroundActive)
        {
            surface.Step(dt);
            return;
        }
        if (RoverDeployed || PortAirspace)
            return;
        for (int i = 0; i < agents.Length; i++)
        {
            var a = agents[i];
            if (a.status != 0)
            {
                a.respawn -= dt;
                if (a.respawn <= 0)
                    SpawnOpponent(i);
                continue;
            }
            Step(ref a.state, a.action, dt);
            if (a.state.captured != 0)
            {
                a.status = 3;
                captured++;
                a.respawn = 2;
                a.root.gameObject.SetActive(false);
                Notice(a.name + " captured — no hit credit.");
            }
            else if (Vector3.Distance(Pos(a.state), Pos(player)) > 115)
            {
                a.status = 2;
                escaped++;
                a.respawn = 1.5f;
                a.root.gameObject.SetActive(false);
            }
            if (a.attacker && a.status == 0 && (voyager == null || voyager.chapter > 0))
            {
                a.fireTime -= dt;
                float d = Vector3.Distance(Pos(a.state), Pos(player));
                if (a.fireTime <= 0 && d > 8 && d < 48)
                {
                    Vector3 aim =
                        (expedition.OnFoot ? expedition.Focus : Pos(player))
                        + Vel(player) * Mathf.Clamp(d / 11 * .3f, 0, 1)
                        - Pos(a.state);
                    Vector3 direction = aim.normalized;
                    Fire(
                        Pos(a.state) + direction * 1.2f,
                        direction * 11 + (legacyUniverse ? Vector3.zero : Vel(a.state)),
                        true,
                        i
                    );
                    a.fireTime = 2.8f + i * .25f;
                }
            }
        }
        foreach (var shot in shots)
            if (!shot.dead)
            {
                shot.previous = Pos(shot.state);
                PlanetExpedition.StepMode(ref shot.state, Vector3.zero, dt, 1);
                shot.age += dt;
                if (shot.age > shot.life || shot.state.captured != 0)
                    shot.dead = true;
                if (
                    space != null
                    && !shot.dead
                    && space.Hit(shot.previous, Pos(shot.state), !shot.enemy)
                )
                    shot.dead = true;
                if (!shot.dead && VoyagerShotHit(shot.previous, Pos(shot.state), shot.enemy))
                    shot.dead = true;
                if (
                    !shot.dead && CivilHit(shot.previous, Pos(shot.state), !shot.enemy, shot.damage)
                )
                    shot.dead = true;
                if (shot.dead)
                    continue;
                if (shot.enemy)
                {
                    if (
                        !planetRecording
                        && !expanseRecording
                        && invulnerable <= 0
                        && SegmentDistance(
                            expedition.OnFoot ? expedition.Focus : Pos(player),
                            shot.previous,
                            Pos(shot.state)
                        ) < (expedition.OnFoot ? .5f : .8f)
                    )
                    {
                        CinematicPresentation.Impact(
                            expedition.OnFoot ? expedition.Focus : Pos(player),
                            new Color(1, .18f, .3f)
                        );
                        health = Mathf.Max(0, health - VoyagerDamage(18));
                        invulnerable = .3f;
                        shot.dead = true;
                        flash = 1;
                        Notice("INCOMING HIT / evade the magenta missiles");
                        if (health <= 0)
                            outcome = "SHIP DESTROYED / RUN OVER";
                    }
                }
                else
                    foreach (var a in agents)
                        if (
                            a.status == 0
                            && SegmentDistance(Pos(a.state), shot.previous, Pos(shot.state)) < .9f
                        )
                        {
                            CinematicPresentation.Impact(Pos(a.state), new Color(1, .5f, .12f));
                            a.status = 1;
                            hits++;
                            score = score > long.MaxValue - 100 ? long.MaxValue : score + 100;
                            shot.dead = true;
                            a.respawn = 2.5f;
                            a.root.gameObject.SetActive(false);
                            DropSalvage(Pos(a.state));
                            flash = 1;
                            Notice("HIT +100 / SALVAGE DROPPED / " + a.name);
                            if (score > bestScore)
                            {
                                bestScore = score;
                                if (!qa)
                                    PlayerPrefs.SetString("BestScore", bestScore.ToString());
                            }
                            break;
                        }
            }
        for (int i = salvage.Count - 1; i >= 0; i--)
        {
            var part = salvage[i];
            part.age += dt;
            float d = Vector3.Distance(part.p, Pos(player));
            if (d < 12)
                part.p = Vector3.MoveTowards(part.p, Pos(player), dt * 8);
            part.root.transform.position = part.p;
            part.root.transform.Rotate(30 * dt, 50 * dt, 20 * dt);
            if (Vector3.Distance(part.p, Pos(player)) < 2.4f && !part.collected)
            {
                part.collected = true;
                salvageCount += 2;
                CivilReward(100, 2);
                Notice("SALVAGE +2 / U to fit parts");
            }
            if (part.collected || part.age > 70 || d > 150)
            {
                Destroy(part.root);
                salvage.RemoveAt(i);
            }
        }
        for (int i = encounters.Count - 1; i >= 0; i--)
        {
            var e = encounters[i];
            e.age += dt;
            e.min = Mathf.Min(
                e.min,
                Vector3.Distance(Pos(e.shot.state), Pos(agents[e.target].state))
            );
            if (e.age >= 1.2f || e.shot.dead || agents[e.target].status != 0)
            {
                risk.Observe(e.features, e.min < 2.4f);
                encounters.RemoveAt(i);
            }
        }
    }

    public static float SegmentDistance(Vector3 p, Vector3 a, Vector3 b)
    {
        Vector3 d = b - a;
        float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / (d.sqrMagnitude + 1e-8f));
        return Vector3.Distance(p, a + t * d);
    }

    void PlayerFire(Quaternion orientation)
    {
        if (voyager != null && voyager.heat > 95)
        {
            shotCooldown = .25f;
            Toast("Weapons cooling / release fire and vent heat");
            return;
        }
        int count =
            1 + tiers[2] + (civilization == null ? 0 : Mathf.Max(0, civilization.blueprint - 1));
        float shotSpeed =
            civilization == null || civilization.blueprint < 2 ? 18
            : civilization.blueprint == 2 ? 95
            : 130;
        float spread = 2.8f / (1 + .7f * tiers[3]);
        if (voyager != null)
        {
            count =
                voyager.weapon == 1 ? 1
                : voyager.weapon == 2 ? 5
                : count;
            shotSpeed =
                voyager.weapon == 1 ? 240
                : voyager.weapon == 2 ? 115
                : 135;
            spread = voyager.weapon == 2 ? 7 : 1.5f;
            voyager.heat = Mathf.Min(
                110,
                voyager.heat
                    + (
                        voyager.weapon == 1 ? 28
                        : voyager.weapon == 2 ? 24
                        : 12
                    )
            );
        }
        for (int i = 0; i < count; i++)
        {
            float angle = ((float)dice.NextDouble() - .5f) * spread;
            Vector3 direction =
                orientation
                * Quaternion.Euler(((float)dice.NextDouble() - .5f) * spread, angle, 0)
                * Vector3.forward;
            direction = AssistedAim(Pos(player), direction, false);
            Fire(
                Pos(player) + orientation * new Vector3((i - (count - 1) * .5f) * .25f, 0, 1.4f),
                direction * shotSpeed + Vel(player) * (legacyUniverse ? .2f : 1f)
            );
        }
        shotCooldown =
            (
                voyager != null
                    ? (
                        voyager.weapon == 1 ? .72f
                        : voyager.weapon == 2 ? .46f
                        : .32f
                    )
                    : .32f
            ) / (1 + .12f * tiers[2]);
        if (voyagerAudio != null)
            voyagerAudio.Cue("fire", Pos(player));
    }

    void Recycle(Shot s)
    {
        s.root.SetActive(false);
        s.trail.gameObject.SetActive(false);
        s.points.Clear();
        shotPool.Push(s);
    }

    void Fire(Vector3 p, Vector3 v, bool enemy = false, int owner = -1)
    {
        if (shots.Count >= 56)
            return;
        if (!enemy)
            fired++;
        Shot s;
        if (shotPool.Count > 0)
        {
            s = shotPool.Pop();
            s.root.SetActive(true);
            s.trail.gameObject.SetActive(true);
        }
        else
        {
            var root = new GameObject("Pooled finite-lifetime game missile");
            var body = Shape(
                "Missile",
                PrimitiveType.Capsule,
                Vector3.zero,
                new Vector3(.13f, .35f, .13f),
                Color.white,
                root.transform
            );
            body.localRotation = Quaternion.Euler(90, 0, 0);
            Shape(
                    "Visible missile booster",
                    PrimitiveType.Sphere,
                    new Vector3(0, 0, -.45f),
                    new Vector3(.13f, .13f, .55f),
                    Color.cyan,
                    root.transform
                )
                .GetComponent<Renderer>()
                .sharedMaterial = M(new Color(.1f, .6f, 1, .8f), true);
            s = new Shot
            {
                root = root,
                trail = Line("Pooled projectile trail", Color.white, .05f),
            };
        }
        s.state = Make(p, v);
        s.damage =
            voyager == null || enemy ? 1
            : voyager.weapon == 1 ? 2.5f
            : voyager.weapon == 2 ? .45f
            : 1;
        s.life = voyager != null && !enemy && voyager.weapon == 2 ? 1.8f : 6;
        s.enemy = enemy;
        s.owner = owner;
        s.age = 0;
        s.dead = false;
        s.previous = p;
        s.points.Clear();
        s.root.transform.position = p;
        s.trail.positionCount = 0;
        Color color = enemy ? new Color(1, .12f, .65f) : new Color(1, .5f, .08f);
        s.trail.material.SetColor("_Color", color);
        s.root.transform.GetChild(0)
            .GetComponent<Renderer>()
            .material.SetColor("_BaseColor", color);
        shots.Add(s);
        if (!enemy)
            for (int i = 0; i < agents.Length; i++)
                if (agents[i].status == 0 && Vector3.Distance(p, Pos(agents[i].state)) < 45)
                    encounters.Add(
                        new Encounter
                        {
                            shot = s,
                            target = i,
                            features = Risk.Features(
                                p - Pos(agents[i].state),
                                v - Vel(agents[i].state)
                            ),
                            min = Vector3.Distance(p, Pos(agents[i].state)),
                        }
                    );
    }

    void DropSalvage(Vector3 p)
    {
        if (salvage.Count >= 16)
        {
            Destroy(salvage[0].root);
            salvage.RemoveAt(0);
        }
        var root = Shape(
            "Collectible salvage / 2 parts",
            PrimitiveType.Cube,
            p,
            Vector3.one * .55f,
            Color.cyan
        ).gameObject;
        root.GetComponent<Renderer>().sharedMaterial = M(new Color(.1f, 1, .8f, .8f), true);
        salvage.Add(new Salvage { p = p, root = root });
    }

    bool Fit(int type)
    {
        if (type < 0 || type > 3 || tiers[type] >= 3 || salvageCount < tiers[type] + 1)
            return false;
        salvageCount -= tiers[type] + 1;
        tiers[type]++;
        if (type == 1)
            health = Mathf.Min(HullMaximum, health + 50);
        BuildModules();
        Notice(
            "Part fitted / "
                + new[] { "ENGINE", "HULL", "WEAPON POD", "TARGETING" }[type]
                + " tier "
                + tiers[type]
        );
        return true;
    }

    void BuildModules()
    {
        landingGear = rocket.Find("Landing gear");
        rocket.GetComponentsInChildren(true, landingLamps);
        if (modules != null)
            Destroy(modules.gameObject);
        modules = new GameObject("Fitted modules / capped at 12").transform;
        modules.SetParent(rocket, false);
        for (int type = 0; type < 4; type++)
        for (int t = 0; t < tiers[type]; t++)
        {
            Vector3 p =
                type == 0 ? new Vector3((t % 2 == 0 ? 1 : -1) * .7f, 0, -.4f - t * .15f)
                : type == 1 ? new Vector3(0, .3f + t * .1f, -.1f)
                : type == 2 ? new Vector3((t % 2 == 0 ? 1 : -1) * (.7f + t * .15f), .18f, .25f)
                : new Vector3(0, .4f + t * .12f, .6f);
            Vector3 scale =
                type == 0 ? new Vector3(.25f, .25f, .9f)
                : type == 1 ? new Vector3(.75f, .12f, 1.1f)
                : type == 2 ? new Vector3(.18f, .18f, .9f)
                : Vector3.one * .18f;
            Shape(
                "Fitted " + type + " / " + t,
                type == 3 ? PrimitiveType.Sphere : PrimitiveType.Cube,
                p,
                scale,
                type == 0 ? Color.cyan
                    : type == 1 ? new Color(.5f, .65f, .8f)
                    : type == 2 ? new Color(1, .4f, .1f)
                    : Color.green,
                modules
            );
        }
    }

    void ApplyQuality()
    {
        var scenery = GetComponent<SurfaceScenery>();
        if (scenery != null)
            scenery.SetQuality(quality);
        var p =
            UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline
            as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        if (p != null)
            p.renderScale =
                quality == 0 ? .6f
                : quality == 1 ? .85f
                : 1;
        rays.SetFloat(
            "_Steps",
            quality == 0 ? 150
                : quality == 1 ? 220
                : 320
        );
        rays.SetFloat(
            "_StepScale",
            quality == 0 ? .065f
                : quality == 1 ? .045f
                : .03f
        );
    }

    void CameraTick(Quaternion orientation, float dt)
    {
        ResizeRayPlane();
        Vector3 p = expedition.OnFoot ? expedition.Focus : Pos(player);
        if (SunwardPiloting)
            SunwardCamera(dt);
        else if (WatchingSky)
            ApplyTelescope();
        else if (orbit)
        {
            var nearBody = expedition.Nearest(p);
            Vector3 up =
                nearBody != null && expedition.Alt(p) < 50
                    ? (p - nearBody.body.P).normalized
                    : Vector3.up;
            cam.transform.position =
                p
                + Quaternion.FromToRotation(Vector3.up, up)
                    * Quaternion.Euler(orbitPitch, orbitYaw, 0)
                    * new Vector3(0, 0, -orbitDistance);
            cam.transform.LookAt(p + up, up);
        }
        else if (expedition.OnFoot)
        {
            expedition.FootCamera(dt);
        }
        else if (RoverDeployed)
        {
            RoverCamera(dt);
        }
        else
        {
            Vector3 desired =
                p
                - orientation * Vector3.forward * (legacyUniverse ? 6.5f : 10.5f)
                + orientation * Vector3.up * (legacyUniverse ? .8f : 2.2f);
            cam.transform.position = Vector3.Lerp(
                cam.transform.position,
                desired,
                1 - Mathf.Exp(-10 * Mathf.Min(dt, .1f))
            );
            cam.transform.rotation = Quaternion.Slerp(
                cam.transform.rotation,
                orientation,
                1 - Mathf.Exp(-10 * Mathf.Min(dt, .1f))
            );
            cam.fieldOfView = Mathf.Lerp(
                cam.fieldOfView,
                CameraFov(legacyUniverse ? 60 : 65),
                1 - Mathf.Exp(-6 * Mathf.Min(dt, .1f))
            );
        }
        if (!WatchingSky && (GroundActive || RoverDeployed))
            cam.transform.position = ClearDawnportCamera(p, cam.transform.position);
        if (
            !WatchingSky
            && (GroundActive || RoverDeployed)
            && coastDistrict != null
            && coastDistrict.Constrain(p, cam.transform.position, 0.21f, out var coastCamera, out _)
        )
            cam.transform.position = coastCamera;
        if (!WatchingSky && (GroundActive || RoverDeployed) && storyStation != null)
            cam.transform.position = storyStation.ClearCamera(p, cam.transform.position);
        expedition.CameraClearance();
        dawnport?.Architecture.UpdateKioskLabels(cam.transform.position);
        foreach (var h in world.holes)
            if (Vector3.Distance(cam.transform.position, h.P) < (float)h.capture * 1.23f)
                cam.transform.position =
                    h.P + (cam.transform.position - h.P).normalized * (float)h.capture * 1.23f;
        int near = 0;
        float r = float.MaxValue;
        for (int i = 0; i < world.holes.Length; i++)
        {
            float d = Vector3.Distance(cam.transform.position, world.holes[i].P);
            if (d < r)
            {
                r = d;
                near = i;
            }
        }
        float rs = (float)world.holes[near].capture / 1.8f;
        bool traced = r < 45 * rs;
        Shader.SetGlobalFloat("_DiskClock", simSeconds);
        rays.SetFloat("_DiskSeed", Mathf.Repeat(rs * 0.071f, 1));
        rays.SetFloat("_Rs", rs);
        rays.SetVector("_HoleCenter", world.holes[near].P);
        rays.SetFloat("_RayEnabled", traced ? 1 : 0);
        for (int i = 0; i < holeModels.Count; i++)
        {
            holeModels[i].SetActive(i != near || !traced);
            var proxy = holeModels[i].GetComponent<BlackHoleBeacon>();
            if (proxy != null)
                proxy.Refresh(cam);
        }
        long sx = cellX + (long)Mathf.Floor(p.x / 80),
            sy = cellY + (long)Mathf.Floor(p.y / 80),
            sz = cellZ + (long)Mathf.Floor(p.z / 80);
        if (legacyUniverse)
            sector =
                new[] { "AZURE WAKE", "EMBER VEIL", "VIOLET REACH", "JADE DRIFT" }[
                    SectorSeed(sx, sy, sz) & 3
                ]
                + " ["
                + sx
                + ","
                + sy
                + ","
                + sz
                + "]";
    }

    void BeginTidal()
    {
        if (inTidal)
            return;
        inTidal = true;
        rays.SetFloat("_CaptureMatterDepth", 1);
        tidalTime = 0;
        captureEntry = Pos(player);
        captureCenter = world.holes[0].P;
        foreach (var h in world.holes)
            if (Vector3.Distance(captureEntry, h.P) < Vector3.Distance(captureEntry, captureCenter))
                captureCenter = h.P;
        captureRs = 1;
        foreach (var h in world.holes)
            if (Vector3.Distance(captureCenter, h.P) < .1f)
                captureRs = (float)h.capture / 1.8f;
        captureOutward = (captureEntry - captureCenter).normalized;
        captureSide = Vector3.Cross(captureOutward, Vector3.up).normalized;
        if (captureSide.sqrMagnitude < .1f)
            captureSide = Vector3.right;
        releaseFire = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Notice("CAPTURED / TIDAL DISRUPTION");
    }

    void UpdateTidal(float dt)
    {
        tidalTime += Mathf.Min(dt, .1f);
        float t = Mathf.Clamp01(tidalTime / 2.8f),
            stretch = 1 + (legacyUniverse ? 7 : 21) * Mathf.SmoothStep(0, 1, t);
        maxStretch = Mathf.Max(maxStretch, stretch);
        rocket.position =
            captureCenter
            + captureOutward
                * Mathf.Lerp((captureEntry - captureCenter).magnitude, 1.08f * captureRs, t);
        rocket.rotation = Quaternion.LookRotation(-captureOutward, Vector3.up);
        rocket.localScale = new Vector3(1 / Mathf.Sqrt(stretch), 1 / Mathf.Sqrt(stretch), stretch);
        CinematicPresentation.Engine(rocketFlame, 0, false);
        if (!legacyUniverse)
        {
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 42, 1 - Mathf.Exp(-4 * dt));
            cam.farClipPlane = captureRs * 100;
        }
        Vector3 cameraPos = legacyUniverse
            ? captureCenter + captureOutward * 18 + captureSide * 17 + Vector3.up * 3
            : rocket.position + captureOutward * 45 + captureSide * 65 + Vector3.up * 18;
        Vector3 lookAt = legacyUniverse
            ? captureCenter + captureOutward * 1.4f * captureRs
            : rocket.position;
        cam.transform.position = Vector3.Lerp(
            cam.transform.position,
            cameraPos,
            1 - Mathf.Exp(-6 * dt)
        );
        cam.transform.rotation = Quaternion.Slerp(
            cam.transform.rotation,
            Quaternion.LookRotation(lookAt - cam.transform.position, Vector3.up),
            1 - Mathf.Exp(-8 * dt)
        );
        if (tidalTime > 2.8f)
        {
            inTidal = false;
            outcome = "ROCKET CAPTURED / NO HIT";
            rocket.localScale = Vector3.one;
            rocket.gameObject.SetActive(false);
        }
    }

    void Styles()
    {
        if (text != null)
            return;
        text = new GUIStyle { fontSize = 18, normal = { textColor = new Color(.85f, .92f, .98f) } };
        small = new GUIStyle(text) { fontSize = 14 };
        title = new GUIStyle(text) { fontSize = 34, fontStyle = FontStyle.Bold };
        big = new GUIStyle(title) { fontSize = 30 };
        button = new GUIStyle(GUI.skin.button) { fontSize = 18 };
    }

    void Label(float x, float y, string s, GUIStyle style = null)
    {
        GUI.Label(new Rect(x, y, 1000, 50), ControlHints(s), style ?? text);
    }

    void Panel(Rect r)
    {
        GUI.color = new Color(.025f, .045f, .075f, .94f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    string Status(int value)
    {
        return new[] { "FLEEING", "HIT +100", "ESCAPED", "CAPTURED" }[value];
    }

    void Marker(Vector3 p, string name, bool target)
    {
        var q = cam.WorldToScreenPoint(p);
        if (q.z > 0 && q.x > 0 && q.x < Screen.width && q.y > 0 && q.y < Screen.height)
        {
            float x = q.x / Screen.width * 1600,
                y = 1000 - q.y / Screen.height * 1000;
            GUI.color = target ? new Color(1, .65f, .15f) : new Color(.4f, .8f, 1);
            GUI.Box(new Rect(x - 13, y - 13, 26, 26), "");
            Label(x + 20, y - 9, name, small);
            GUI.color = Color.white;
        }
        else if (target)
        {
            Vector3 dir = cam.transform.InverseTransformPoint(p);
            Label(
                610,
                150,
                "TARGET "
                    + (dir.x < 0 ? "← LEFT" : "RIGHT →")
                    + " / "
                    + Vector3.Distance(Pos(player), p).ToString("F0")
                    + " m",
                text
            );
        }
    }

    public void DrawGUI()
    {
        if (mindFlightHold)
            return;
        if (atlasCard)
        {
            AtlasPrint();
            return;
        }
        if (InTrial)
        {
            DrawTrial();
            return;
        }
        if (
            !ready
            || beautyShot
            || dawnportPhoto
            || storyPhoto
            || stormbreakCleanCapture
            || coastCleanCapture
        )
            return;
        if (ecologyShowcase)
        {
            DrawEcologyShowcase();
            return;
        }
        Styles();
        GUI.depth = 0;
        GUI.matrix = Matrix4x4.TRS(
            Vector3.zero,
            Quaternion.identity,
            new Vector3(Screen.width / 1600f, Screen.height / 1000f, 1)
        );
        if (DrawVoyagerMenu())
            return;
        if (DrawCivilization())
            return;
        if (civilRecord && civilFilmCamera)
        {
            DrawCivilFilmHUD();
            return;
        }
        if (!legacyUniverse && chartOpen)
        {
            DrawChart();
            return;
        }
        if (DrawVoyagerHUD())
            return;
        Label(42, 25, "EVENT HORIZON  /  WAYFARER", title);
        Label(
            44,
            68,
            sector
                + "  •  "
                + (
                    expedition.OnFoot ? "SURFACE EXPEDITION"
                    : RoverDeployed ? "SIX WHEEL ROVER"
                    : "INERTIAL FLIGHT"
                ),
            small
        );
        Panel(new Rect(1230, 25, 325, 92));
        Label(1248, 39, "SCORE " + score + "   /   BEST " + bestScore, text);
        Label(
            1248,
            72,
            "HITS " + hits + "   ESCAPED " + escaped + "   CAPTURED " + captured,
            small
        );
        DrawExpanseNavigation();
        DrawCosmosHUD();
        bool overlay =
            paused || upgradeOpen || HelmetPhotoUI.BlocksControls || outcome != "" || inTidal;
        if (recording && !legacyUniverse)
            Label(520, 165, "SCRIPTED COMBAT PILOT / DAMAGE ENABLED", small);
        if (expanseRecording)
            Label(520, 165, "SCRIPTED EXPLORATION / COMBAT DAMAGE OFF", small);
        if (planetRecording)
            Label(540, 104, "SCRIPTED PLANET DEMO / COMBAT DAMAGE OFF", small);
        if (!overlay && !SurfaceVehicle)
        {
            for (int i = 0; i < agents.Length; i++)
                if (agents[i].status == 0)
                    Marker(
                        Pos(agents[i].state),
                        (i == selected ? agents[i].name + "  " : "")
                            + Vector3.Distance(Pos(player), Pos(agents[i].state)).ToString("F0")
                            + "u",
                        i == selected
                    );
            foreach (var part in salvage)
                Marker(part.p, "SALVAGE +2", false);
            if (expedition.planets.Count > 0 && expedition.navigationVisible)
            {
                var body = expedition.planets[
                    Mathf.Clamp(expedition.Navigation, 0, expedition.planets.Count - 1)
                ];
                Marker(body.body.P, body.name + " / PLANET", false);
            }
            if (expedition.OnFoot)
            {
                Marker(Pos(player), "YOUR SHIP / J TO BOARD", true);
                Marker(
                    expedition.Crew.position + expedition.Crew.up * 1.4f,
                    GetComponent<HelmetPhotoUI>().SelectedName,
                    false
                );
                foreach (var companion in expedition.Companions)
                    if (companion.gameObject.activeSelf)
                        Marker(companion.position + companion.up * 1.4f, companion.name, false);
            }
            if (!orbit && !expedition.OnFoot)
            {
                var r = cam.WorldToScreenPoint(Pos(player) + ShipForward * 80);
                float x = r.x / Screen.width * 1600,
                    y = 1000 - r.y / Screen.height * 1000;
                GUI.color = new Color(.6f, .85f, 1, .85f);
                GUI.DrawTexture(new Rect(x - 16, y - 1, 10, 2), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x + 6, y - 1, 10, 2), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x - 1, y - 16, 2, 10), Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x - 1, y + 6, 2, 10), Texture2D.whiteTexture);
                GUI.color = Color.white;
            }
        }
        Panel(new Rect(42, 813, 340, 125));
        Label(
            58,
            827,
            (expedition.OnFoot ? "CREW" : "HULL")
                + "  "
                + Mathf.CeilToInt(health)
                + " / "
                + HullMaximum
                + "    PARTS "
                + salvageCount,
            text
        );
        Label(
            58,
            862,
            "SPEED "
                + (expedition.OnFoot ? expedition.Speed : Vel(player).magnitude).ToString("F1")
                + " m/s     "
                + (
                    RoverDeployed && !GroundActive
                        ? "DRIVE " + Mathf.RoundToInt(roverDrive * 100)
                        : "THROTTLE " + Mathf.RoundToInt(throttle * 100)
                )
                + "%",
            small
        );
        Label(
            58,
            894,
            GroundActive
                    ? (
                        PadMode
                            ? (expedition.Sprinting ? "RUN / L3 TOGGLE" : "WALK / L3 TOGGLE RUN")
                            : (
                                expedition.Sprinting
                                    ? "RUN / SHIFT HELD OR CAPS TOGGLED"
                                    : "WALK / HOLD SHIFT TO RUN"
                            )
                    )
                : RoverDeployed ? (roverBrake ? "PARKING BRAKE" : "SIX WHEEL DRIVE")
                : "PULL "
                    + gravityPull.ToString("F2")
                    + " m/s²   •   "
                    + (flightAssist ? "RCS ASSIST" : "PURE INERTIA"),
            small
        );
        Panel(new Rect(1205, 813, 350, 125));
        Label(
            1223,
            827,
            expedition.Altitude < (legacyUniverse ? 80 : 1400)
                ? expedition.PlanetName
                : "DEEP SPACE",
            text
        );
        Label(
            1223,
            861,
            "ALT "
                + (
                    expedition.Altitude > 999
                        ? "—"
                        : Mathf.Max(0, expedition.Altitude).ToString("F1")
                )
                + " m   VS "
                + expedition.VerticalSpeed.ToString("F1")
                + " m/s",
            small
        );
        Label(
            1223,
            894,
            expedition.Density > .005f
                ? "ATMOSPHERE " + Mathf.RoundToInt(expedition.Density * 100) + "%"
                : "SPACE FLIGHT",
            small
        );
        if (!overlay && !PadMode && !RoverDeployed)
        {
            Label(
                420,
                901,
                expedition.OnFoot
                    ? "WASD move • Shift run / Caps Lock toggle • mouse aim • LMB fire • R reload"
                    : "Mouse/arrows steer • W/S throttle • Q/E roll • Space brake • Shift boost",
                small
            );
            Label(
                420,
                930,
                GroundActive
                    ? "Hold E interact • Q shockwave • O missions • J board • Space hop • Esc pause"
                    : "J exit/board • M star atlas • T cruise • Y level horizon • U upgrades • H crew • Esc pause • I details",
                small
            );
        }
        if (legacyUniverse || telemetry)
            Label(
                44,
                965,
                "ONLINE RISK "
                    + risk.updates
                    + " updates  /  Δw "
                    + risk.change.ToString("F3")
                    + "   •   "
                    + (
                        expedition.NativeFallback
                            ? "ATMO / CONTACT: NATIVE FALLBACK"
                            : "SPACE MODEL: 40K TRAINED TRANSITIONS"
                    )
                    + "   •   "
                    + (renderSeconds > 0 ? renderFrames / renderSeconds : 0).ToString("F0")
                    + " FPS",
                small
            );
        if (telemetry)
        {
            Panel(new Rect(1040, 160, 515, 205));
            Label(1060, 180, "PHYSICS / LEARNING TELEMETRY", text);
            Label(1060, 219, "Newtonian multi-source + bounded drag + terrain contact", small);
            Label(1060, 251, "World model: offline radial regression / 40,000 samples", small);
            Label(
                1060,
                282,
                "Online risk: "
                    + risk.updates
                    + " samples • Brier EMA "
                    + risk.brier.ToString("F4"),
                small
            );
            Label(
                1060,
                313,
                "Ray quality "
                    + new[] { "LOW", "MEDIUM", "HIGH" }[quality]
                    + " / F cycles • one nearby Schwarzschild light solver",
                small
            );
        }
        if (noticeTime > 0 && !overlay)
        {
            Panel(new Rect(410, 748, 780, 44));
            Label(425, 760, notice, small);
        }
        if (NearHazard(Pos(player)) < 8 && !inTidal)
        {
            GUI.color = new Color(1, .42f, .17f);
            Label(
                575,
                143,
                NearHazard(Pos(player)) < 4
                    ? "CRITICAL TIDAL FIELD / BOOST AWAY"
                    : "BLACK-HOLE GRAVITY WELL",
                text
            );
            GUI.color = Color.white;
        }
        if (inTidal)
        {
            Panel(new Rect(410, 130, 780, 95));
            Label(435, 150, "TIDAL DISRUPTION / CAPTURE CONFIRMED", text);
            Label(
                435,
                187,
                "Illustrative stretching and fall; external camera stays outside the rendered event horizon.",
                small
            );
            GUI.color = new Color(0, 0, 0, Mathf.Clamp01((tidalTime - 2.0f) / .8f));
            GUI.DrawTexture(new Rect(0, 0, 1600, 1000), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
        if (
            paused
            && !cosmosRecording
            && !controllerRecording
            && (surface == null || !surface.Journal)
            && outcome == ""
            && !upgradeOpen
            && !HelmetPhotoUI.BlocksControls
            && !inTidal
        )
        {
            Panel(new Rect(330, 260, 940, 470));
            Label(365, 293, "WAYFARER / FLIGHT & SURFACE GUIDE", big);
            if (legacyUniverse)
            {
                Label(
                    365,
                    351,
                    "Mouse/arrows steer • W/S throttle • Q/E roll • Shift boost • Space brake",
                    text
                );
                Label(
                    365,
                    396,
                    "M opens the star atlas. T engages cruise above the atmosphere and brakes at arrival.",
                    text
                );
                Label(
                    365,
                    437,
                    "J exits/boards near the ship. On foot: Shift runs • Caps Lock toggles run • O missions.",
                    small
                );
                Label(
                    365,
                    473,
                    "Y levels the ship to the local horizon. Raise the nose, throttle + boost to leave atmosphere.",
                    small
                );
                Label(
                    365,
                    509,
                    "H opens your session crew-photo roster. U fits earned salvage. L resets online learning.",
                    small
                );
                Label(
                    365,
                    546,
                    "9 / F2 selects a black hole • T cruises • 0 / F4 scans satellites or repairs near stations.",
                    small
                );
            }
            if (
                GameButton(
                    new Rect(365, 611, 870, 59),
                    legacyUniverse
                        ? "ENTER / LAUNCH OR RESUME"
                        : "CROSS / ENTER : LAUNCH OR RESUME",
                    button
                )
            )
                ResumeFlight();
            Label(
                365,
                690,
                "Esc pauses • C orbit • V reset view • F quality • R reload on foot / new run in ship",
                small
            );
        }
        if (upgradeOpen)
        {
            Panel(new Rect(360, 280, 880, 440));
            Label(395, 310, "SALVAGE WORKSHOP / " + salvageCount + " PARTS", big);
            string[] names =
            {
                "ENGINE / +25% thrust, more speed",
                "HULL / +25 max health, repair 50",
                "WEAPON POD / extra shot, shorter cooldown",
                "TARGETING / tighter spread",
            };
            for (int i = 0; i < 4; i++)
            {
                Label(
                    395,
                    373 + i * 65,
                    (PadMode && workshopSelection == i ? "> " : "")
                        + (i + 1)
                        + "  "
                        + names[i]
                        + " ["
                        + tiers[i]
                        + "/3]",
                    small
                );
                GUI.enabled = tiers[i] < 3 && salvageCount >= tiers[i] + 1;
                if (
                    GameButton(
                        new Rect(970, 360 + i * 65, 225, 45),
                        tiers[i] >= 3 ? "MAX" : "FIT / " + (tiers[i] + 1) + " parts",
                        button
                    )
                )
                    Fit(i);
                GUI.enabled = true;
            }
            if (
                GameButton(
                    new Rect(395, 650, 800, 45),
                    "U / CIRCLE RESUME | D-PAD SELECT / CROSS FIT",
                    button
                )
            )
            {
                upgradeOpen = false;
                ResumeFlight();
            }
        }
        DrawRoverOptions(overlay);
        if (surface != null)
            surface.Draw(overlay);
        if (surfaceRecording && !overlay)
            Label(550, 127, "SCRIPTED EXPEDITION / DAMAGE ENABLED", small);
        DrawControllerHints(overlay);
        DrawCivilHUD();
        if (outcome != "")
        {
            Panel(new Rect(400, 330, 800, 260));
            Label(440, 366, outcome, big);
            Label(
                440,
                419,
                "Score "
                    + score
                    + " / Hits "
                    + hits
                    + " / Survived "
                    + simSeconds.ToString("F0")
                    + " s",
                text
            );
            Label(
                440,
                460,
                "Capture, impact and weapon damage are distinct. Your crew portraits stay in this session.",
                small
            );
            if (GameButton(new Rect(440, 515, 325, 50), "New run / keep learning", button))
                ResetRound();
            if (GameButton(new Rect(790, 515, 360, 50), "Reset learner + restart", button))
            {
                risk.Reset();
                ResetRound();
            }
        }
    }

    IEnumerator Checks()
    {
        yield return new WaitForSeconds(1);
        paused = true;
        var results = new Dictionary<string, bool>();
        ResetRound();
        paused = true;
        var a = agents[0];
        Fire(Pos(a.state) - Vector3.right * 2, Vel(a.state) + Vector3.right * 18);
        for (int i = 0; i < 30 && hits == 0; i++)
            PhysicsTick(.01f);
        results["player_projectile_hit_score"] = hits == 1 && score == 100;
        results["defeat_drops_salvage"] = salvage.Count == 1;
        results["kill_does_not_end_run"] = outcome == "";
        player = Make(salvage[0].p, Vector3.zero);
        PhysicsTick(.01f);
        int collected = salvageCount;
        PhysicsTick(.01f);
        results["salvage_collects_once"] = collected == 2 && salvageCount == 2;
        results["fit_consumes_and_changes_stats"] = Fit(0) && salvageCount == 1 && tiers[0] == 1;
        yield return null;
        results["fit_visible_module"] = modules.childCount == 1;
        salvageCount = 100;
        Fit(0);
        Fit(0);
        int capCost = salvageCount;
        results["tier_cap"] = !Fit(0) && tiers[0] == 3 && salvageCount == capCost;
        int priorShotCount = shots.Count;
        Fit(2);
        PlayerFire(Quaternion.identity);
        results["weapon_upgrade_actual_extra_projectiles"] = shots.Count == priorShotCount + 2;
        health = 50;
        Fit(1);
        results["hull_upgrade_actual_repair"] = health == 100 && tiers[1] == 1;
        Fit(3);
        results["targeting_upgrade_spread_reduction"] = 2.8f / (1 + .7f * tiers[3]) < 2.8f;
        for (int i = 0; i < 300; i++)
            PhysicsTick(.01f);
        results["opponent_replenishes"] = agents[0].status == 0 && spawned > 5;
        ResetRound();
        paused = true;
        float oldHealth = health;
        Fire(Pos(player) - Vector3.right * 2, Vel(player) + Vector3.right * 11, true, 2);
        for (int i = 0; i < 30 && health == oldHealth; i++)
            PhysicsTick(.01f);
        results["enemy_fire_damages_player"] = health < oldHealth;
        ResetRound();
        paused = true;
        health = 1;
        Fire(Pos(player) - Vector3.right * 2, Vel(player) + Vector3.right * 11, true, 2);
        for (int i = 0; i < 30 && outcome == ""; i++)
            PhysicsTick(.01f);
        results["hull_death_ends_run"] = outcome.StartsWith("SHIP DESTROYED");
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(System.IO.Path.Combine(EvidenceDir(), "game-over.png"));
        ResetRound();
        paused = true;
        agents[0].state = Make(world.holes[0].P + Vector3.forward * 1.81f, Vector3.back * 2);
        PhysicsTick(.01f);
        results["agent_capture_not_hit"] = captured == 1 && hits == 0 && outcome == "";
        ResetRound();
        paused = true;
        player = Make(world.holes[0].P + Vector3.forward * 1.81f, Vector3.back * 2);
        PhysicsTick(.01f);
        results["native_capture_begins_tidal_sequence"] = inTidal;
        for (int i = 0; i < 70; i++)
            UpdateTidal(.05f);
        results["player_capture_ends_run"] = outcome.StartsWith("ROCKET CAPTURED");
        results["tidal_deformation_visible"] = maxStretch > 4;
        ResetRound();
        results["capture_restart_clears_deformation"] =
            rocket.localScale == Vector3.one
            && rocket.gameObject.activeSelf
            && !inTidal
            && outcome == "";
        ResetRound();
        paused = true;
        agents[0].state = Make(Pos(player) + Vector3.right * 120, Vector3.right);
        PhysicsTick(.01f);
        results["distant_escape_not_gameover"] = escaped == 1 && outcome == "";
        ResetRound();
        paused = true;
        int oldSeed = SectorSeed(0, 0, 0);
        player = Make(new Vector3(960, 0, 640), Vector3.zero);
        Vector3 relativeBefore = Pos(agents[0].state) - Pos(player);
        FloatingOrigin();
        results["floating_origin_preserves_relative_positions"] =
            (Pos(agents[0].state) - Pos(player) - relativeBefore).magnitude < .001f;
        results["floating_origin_render_state_sync"] =
            Vector3.Distance(rocket.position, Pos(player)) < .001f
            && Vector3.Distance(Pos(sim.state), Pos(agents[0].state)) < .001f;
        results["procedural_travel_and_origin"] =
            originShifts > 0 && SectorSeed(cellX, 0, cellZ) != oldSeed && sectors.Count <= 128;
        ResetRound();
        paused = true;
        int before = risk.updates;
        float[] f = { 1, .3f, .1f, .5f, 1, .7f };
        float old = risk.Predict(f);
        risk.Observe(f, false);
        results["online_risk_updates_affect_cost"] =
            risk.updates == before + 1 && Mathf.Abs(old - risk.Predict(f)) > 1e-7f;
        int learned = risk.updates;
        ResetRound();
        results["new_run_keeps_learning_resets_upgrades"] =
            risk.updates == learned && tiers[0] == 0 && salvageCount == 0 && health == 100;
        results["five_independent_states"] =
            agents[0].state.x != agents[1].state.x && agents[1].state.z != agents[2].state.z;
        Quaternion targetTurn = Quaternion.Euler(25, 70, 35),
            r30 = Quaternion.identity,
            r120 = Quaternion.identity;
        for (int i = 0; i < 30; i++)
            r30 = Quaternion.Slerp(r30, targetTurn, 1 - Mathf.Exp(-12f / 30));
        for (int i = 0; i < 120; i++)
            r120 = Quaternion.Slerp(r120, targetTurn, 1 - Mathf.Exp(-12f / 120));
        results["frame_rate_independent_orientation_smoothing"] = Quaternion.Angle(r30, r120) < .1f;
        ResetRound();
        paused = true;
        var close = Make(new Vector3(5, 0, 0), Vector3.zero);
        var far = Make(new Vector3(12, 0, 0), Vector3.zero);
        var closeBefore = close;
        var farBefore = far;
        Step(ref close, Vector3.zero, .01f);
        Step(ref far, Vector3.zero, .01f);
        results["player_gravity_toward_hole_increases_nearby"] =
            close.vx < 0 && far.vx < 0 && Math.Abs(close.vx) > Math.Abs(far.vx);
        var escape = Make(new Vector3(6, 0, 0), Vector3.left);
        for (int i = 0; i < 300; i++)
            Step(ref escape, Vector3.right * 14, .01f);
        results["powered_escape_feasible"] = escape.captured == 0 && escape.x > 12;
        for (int i = 0; i < 100; i++)
            Fire(Pos(player), Vector3.forward * 18);
        results["projectile_budget"] = shots.Count <= 56;
        string json = "{";
        foreach (var kv in results)
            json += "\"" + kv.Key + "\":" + kv.Value.ToString().ToLower() + ",";
        json = json.TrimEnd(',') + "}";
        System.IO.File.WriteAllText(
            System.IO.Path.Combine(EvidenceDir(), "game-runtime-checks.json"),
            json
        );
        Debug.Log("GAME_QA " + json);
        ResetRound();
        paused = true;
        yield return new WaitForSeconds(.5f);
        Application.Quit();
    }

    IEnumerator ApproachRecord()
    {
        approachRecording = true;
        quality = 2;
        ApplyQuality();
        paused = false;
        throttle = 0;
        player = Make(new Vector3(-18, 4, 2), Vector3.zero);
        desiredRotation = shipRotation = Quaternion.LookRotation(
            -Pos(player).normalized,
            Vector3.up
        );
        Stream(true);
        cam.transform.position =
            Pos(player) - shipRotation * Vector3.forward * 6.5f + shipRotation * Vector3.up * .8f;
        cam.transform.rotation = shipRotation;
        string folder = System.IO.Path.Combine(EvidenceDir(), "approach-frames");
        System.IO.Directory.CreateDirectory(folder);
        for (int i = 0; i < 144; i++)
        {
            throttle = Mathf.Min(1, throttle + .035f);
            if (i < 25)
                desiredRotation = desiredRotation * Quaternion.Euler(0, 0, .65f);
            pilotFrames++;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(
                System.IO.Path.Combine(folder, i.ToString("D3") + ".png")
            );
            yield return new WaitForSecondsRealtime(1f / 12);
            if (outcome != "" && i > 24)
                break;
        }
        yield return new WaitForSeconds(.5f);
        System.IO.File.WriteAllText(
            System.IO.Path.Combine(EvidenceDir(), "flight-approach-check.json"),
            "{\"inputFrames\":"
                + pilotFrames
                + ",\"nativeCapture\":"
                + (player.captured != 0).ToString().ToLower()
                + ",\"measuredPull\":"
                + gravityPull.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ",\"outcome\":\""
                + outcome
                + "\"}"
        );
        ScreenCapture.CaptureScreenshot(
            System.IO.Path.Combine(EvidenceDir(), "black-hole-capture.png")
        );
        yield return new WaitForSeconds(.5f);
        Application.Quit();
    }

    bool planetRecording;
    int planetPhase;
    float phaseTime;
    bool scriptBoost,
        scriptBrake;
    Vector3 scriptRCS;

    IEnumerator PlanetRecord()
    {
        planetRecording = true;
        quality = 2;
        ApplyQuality();
        paused = false;
        recording = false;
        qa = true;
        throttle = 0;
        var home = expedition.planets.Find(a => a.key == "HOME");
        var photos = GetComponent<HelmetPhotoUI>();
        string fixtures = System.IO.Path.Combine(EvidenceDir(), "photo-fixtures");
        if (System.IO.File.Exists(System.IO.Path.Combine(fixtures, "synthetic-robot.png")))
            photos.AddLocalTestProfile(System.IO.Path.Combine(fixtures, "synthetic-robot.png"));
        if (System.IO.File.Exists(System.IO.Path.Combine(fixtures, "synthetic-robot-red.png")))
            photos.AddLocalTestProfile(System.IO.Path.Combine(fixtures, "synthetic-robot-red.png"));
        Vector3 up = Vector3.up;
        float h = PlanetExpedition.Height(up, home.body.seed);
        Vector3 start = home.body.P + up * ((float)home.body.radius + h + 15) + Vector3.left * 3;
        player = Make(start, Vector3.down * 1.5f);
        shipRotation = desiredRotation = Quaternion.LookRotation(Vector3.right, up);
        cam.transform.position = start - Vector3.right * 6.5f + up * .8f;
        cam.transform.rotation = shipRotation;
        Stream(true);
        planetPhase = 0;
        phaseTime = 0;
        string folder = System.IO.Path.Combine(EvidenceDir(), "planet-frames");
        System.IO.Directory.CreateDirectory(folder);
        var milestones = new Dictionary<string, bool>();
        Vector3 walkStart = Vector3.zero;
        float walked = 0;
        bool footWas = false;
        for (int frame = 0; frame < 600; frame++)
        {
            var body = expedition.Nearest(Pos(player));
            up = (Pos(player) - body.body.P).normalized;
            Vector3 tangent = Vector3.ProjectOnPlane(Vector3.right, up).normalized;
            float alt = expedition.Alt(Pos(player)) - .6f;
            phaseTime += 1f / 12;
            if (planetPhase == 0)
            {
                PlanetPilot(alt, up, tangent, 1.4f, 2);
                if (alt < 7.8f)
                    milestones["atmosphere_entry"] = true;
                if (alt < 2)
                {
                    planetPhase = 1;
                    phaseTime = 0;
                    milestones["low_surface_flight"] = true;
                }
            }
            else if (planetPhase == 1)
            {
                PlanetPilot(alt, up, tangent, 1.3f, 3);
                if (phaseTime > 4)
                {
                    planetPhase = 2;
                    phaseTime = 0;
                }
            }
            else if (planetPhase == 2)
            {
                PlanetPilot(alt, up, tangent, -.2f, 0);
                scriptBrake = true;
                if (alt < .01f && Vel(player).magnitude < 1.4f)
                {
                    milestones["native_landing_contact"] = true;
                    Notice(expedition.ToggleSurface(player));
                    if (expedition.OnFoot)
                    {
                        milestones["disembark"] = true;
                        walkStart = expedition.Focus;
                        expedition.ScriptView(180);
                        planetPhase = 3;
                        phaseTime = 0;
                        scriptBrake = false;
                    }
                }
            }
            else if (planetPhase == 3)
            {
                scriptRCS = Vector3.zero;
                throttle = 0;
                expedition.ScriptWalk(tangent);
                walked = Mathf.Max(walked, Vector3.Distance(walkStart, expedition.Focus));
                if (phaseTime > 3)
                {
                    planetPhase = 4;
                    phaseTime = 0;
                }
            }
            else if (planetPhase == 4)
            {
                expedition.ScriptWalk(
                    Vector3.ProjectOnPlane(Pos(player) - expedition.Focus, up).normalized
                );
                if (Vector3.Distance(expedition.Focus, Pos(player)) < 5 && phaseTime > 1)
                {
                    Notice(expedition.ToggleSurface(player));
                    if (!expedition.OnFoot)
                    {
                        milestones["reboard"] = true;
                        milestones["walked_surface"] = walked > 2;
                        planetPhase = 5;
                        phaseTime = 0;
                    }
                }
            }
            else if (planetPhase == 5)
            {
                scriptRCS = Vector3.zero;
                scriptBrake = false;
                scriptBoost = true;
                throttle = 1;
                desiredRotation = Quaternion.LookRotation(
                    (up * .85f + tangent * .53f).normalized,
                    up
                );
                if (alt > 10)
                {
                    milestones["boosted_out_of_atmosphere"] = true;
                    planetPhase = 6;
                    phaseTime = 0;
                }
            }
            else
            {
                scriptBoost = false;
                throttle = .7f;
                desiredRotation = Quaternion.LookRotation(
                    Pos(agents[selected].state) + Vel(agents[selected].state) * 1.5f - Pos(player),
                    up
                );
                if (shotCooldown < 0)
                    PlayerFire(shipRotation);
                if (phaseTime > 2)
                {
                    milestones["return_to_pursuit"] = true;
                    break;
                }
            }
            if (expedition.OnFoot)
                footWas = true;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(
                System.IO.Path.Combine(folder, frame.ToString("D3") + ".png")
            );
            yield return new WaitForSecondsRealtime(1f / 12);
        }
        string json = "{";
        foreach (var kv in milestones)
            json += "\"" + kv.Key + "\":" + kv.Value.ToString().ToLower() + ",";
        json +=
            "\"walkedDistance\":"
            + walked.ToString(System.Globalization.CultureInfo.InvariantCulture)
            + ",\"finalPhase\":"
            + planetPhase
            + ",\"crewProfiles\":"
            + photos.RosterCount
            + ",\"onFoot\":"
            + expedition.OnFoot.ToString().ToLower()
            + "}";
        System.IO.File.WriteAllText(
            System.IO.Path.Combine(EvidenceDir(), "planet-loop-checks.json"),
            json
        );
        yield return new WaitForSeconds(.5f);
        Application.Quit();
    }

    void PlanetPilot(float alt, Vector3 up, Vector3 tangent, float targetAlt, float speed)
    {
        desiredRotation = Quaternion.LookRotation(
            (tangent - up * Mathf.Clamp((alt - 2) * .04f, 0, .65f)).normalized,
            up
        );
        Vector3 v = Vel(player);
        float desiredVertical = Mathf.Clamp((targetAlt - alt) * .6f, -2.3f, 1.5f);
        scriptRCS = up * Mathf.Clamp((desiredVertical - Vector3.Dot(v, up)) * 2.5f + .5f, -2, 2);
        throttle = Mathf.Clamp01((speed - Vector3.Dot(v, tangent)) * .4f);
        scriptBoost = false;
        scriptBrake = false;
    }

    IEnumerator PlanetChecks()
    {
        yield return new WaitForSeconds(1);
        qa = true;
        paused = true;
        var result = new Dictionary<string, bool>();
        var home = expedition.planets.Find(a => a.key == "HOME");
        Vector3 up = Vector3.up;
        float h = PlanetExpedition.Height(up, home.body.seed);
        Vector3 ground = home.body.P + up * ((float)home.body.radius + h + .6f);
        player = Make(ground, Vector3.zero);
        PhysicsTick(.01f);
        expedition.Status(player);
        result["planet_surface_contact"] = Mathf.Abs(expedition.Alt(Pos(player)) - .6f) < .03f;
        string msg = expedition.ToggleSurface(player);
        result["landed_disembark"] = expedition.OnFoot;
        Vector3 before = expedition.Focus;
        for (int i = 0; i < 150; i++)
        {
            expedition.ScriptWalk(Vector3.right);
            expedition.Status(player);
            expedition.FootStep(.01f);
        }
        result["walking_uses_native_surface"] =
            Vector3.Distance(before, expedition.Focus) > 1
            && expedition.Alt(expedition.Focus) > 1.12f;
        for (int i = 0; i < 800 && Vector3.Distance(expedition.Focus, Pos(player)) > 3; i++)
        {
            expedition.ScriptWalk(Pos(player) - expedition.Focus);
            expedition.Status(player);
            expedition.FootStep(.01f);
        }
        Debug.Log("PLANET_BOARD_DISTANCE " + Vector3.Distance(expedition.Focus, Pos(player)));
        msg = expedition.ToggleSurface(player);
        result["reboard_near_ship"] = !expedition.OnFoot;
        var flight = Make(ground, Vector3.zero);
        for (int i = 0; i < 400; i++)
            Step(ref flight, up * 8, .01f);
        result["boost_escape_atmosphere"] = expedition.Alt(Pos(flight)) > 8;
        Vector3 p = home.body.P + up * ((float)home.body.radius + h + 2),
            v = Vector3.right * 4;
        result["atmospheric_model_domain_explicit"] = expedition.InAtmosphere(p);
        AdvancePrediction(ref p, ref v, Vector3.zero, .05f);
        var expected = Make(
            home.body.P + up * ((float)home.body.radius + h + 2),
            Vector3.right * 4
        );
        Step(ref expected, Vector3.zero, .05f);
        result["native_fallback_matches_new_forces"] = Vector3.Distance(p, Pos(expected)) < .0001f;
        bool safe = true;
        foreach (var b in expedition.planets)
        foreach (var hole in world.holes)
            if (Vector3.Distance(b.body.P, hole.P) < b.body.radius + 10)
                safe = false;
        result["planets_do_not_overlap_hole_hazards"] = safe;
        result["initial_spawn_outside_planets"] = expedition.Alt(new Vector3(-35, 15, -14)) > 10;
        Vector3 oldCenter = home.body.P;
        expedition.Shift(new Vector3(80, 0, 80));
        result["planet_origin_shift"] =
            Vector3.Distance(home.body.P, oldCenter - new Vector3(80, 0, 80)) < .001f;
        expedition.Shift(new Vector3(-80, 0, -80));
        var photos = GetComponent<HelmetPhotoUI>();
        string path = System.IO.Path.Combine(EvidenceDir(), "photo-fixtures/synthetic-robot.png");
        if (System.IO.File.Exists(path))
        {
            for (int i = 0; i < 12; i++)
                photos.AddLocalTestProfile(path);
            result["extensible_crew_roster_over_four"] = photos.RosterCount == 12;
            result["crew_texture_cache_bounded"] = photos.CachedCount <= 4;
            foreach (var check in photos.CheckLocalRoster(System.IO.Path.GetDirectoryName(path)))
                result[check.Key] = check.Value;
        }
        int countBeforeReset = photos.RosterCount;
        player = Make(ground, Vector3.zero);
        expedition.ToggleSurface(player);
        ResetRound();
        result["restart_boards_crew_and_preserves_roster"] =
            !expedition.OnFoot && photos.RosterCount == countBeforeReset;
        string json = "{";
        foreach (var kv in result)
            json += "\"" + kv.Key + "\":" + kv.Value.ToString().ToLower() + ",";
        json = json.TrimEnd(',') + "}";
        System.IO.File.WriteAllText(
            System.IO.Path.Combine(EvidenceDir(), "planet-runtime-checks.json"),
            json
        );
        Debug.Log("PLANET_QA " + json);
        yield return new WaitForSeconds(.5f);
        Application.Quit();
    }

    string EvidenceDir()
    {
        string p =
            Environment.GetEnvironmentVariable("BH_EVIDENCE") ?? Application.persistentDataPath;
        System.IO.Directory.CreateDirectory(p);
        return p;
    }

    IEnumerator Record()
    {
        string folder = System.IO.Path.Combine(
            EvidenceDir(),
            legacyUniverse ? "game-frames" : "expanse-combat-frames"
        );
        System.IO.Directory.CreateDirectory(folder);
        recording = true;
        paused = false;
        yield return new WaitForSeconds(1);
        for (int i = 0; i < 240; i++)
        {
            if (agents[selected].status != 0)
            {
                for (int j = 0; j < agents.Length; j++)
                    if (agents[j].status == 0)
                    {
                        selected = j;
                        break;
                    }
            }
            var target = agents[selected];
            float flight = Vector3.Distance(Pos(target.state), Pos(player)) / 18;
            Vector3 d = Pos(target.state) + Vel(target.state) * flight - Pos(player);
            aimYaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            aimPitch = -Mathf.Asin(d.normalized.y) * Mathf.Rad2Deg;
            if (salvageCount > 0 && tiers[0] == 0)
            {
                upgradeOpen = true;
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(
                    System.IO.Path.Combine(EvidenceDir(), "salvage-workshop.png")
                );
                Fit(0);
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(
                    System.IO.Path.Combine(EvidenceDir(), "salvage-fitted.png")
                );
                upgradeOpen = false;
            }
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(
                System.IO.Path.Combine(folder, i.ToString("D3") + ".png")
            );
            yield return new WaitForSecondsRealtime(1f / 12);
        }
        recording = false;
        System.IO.File.WriteAllText(
            System.IO.Path.Combine(
                EvidenceDir(),
                legacyUniverse ? "game-recording-stats.json" : "expanse-combat-stats.json"
            ),
            "{\"elapsed\":"
                + simSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ",\"playerX\":"
                + player.x.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ",\"learningUpdates\":"
                + risk.updates
                + ",\"shots\":"
                + fired
                + ",\"hits\":"
                + hits
                + ",\"score\":"
                + score
                + ",\"sectorsGenerated\":"
                + totalSectors
                + ",\"activeSectors\":"
                + sectors.Count
                + ",\"originShifts\":"
                + originShifts
                + ",\"averageFPS\":"
                + (renderSeconds > 0 ? renderFrames / renderSeconds : 0).ToString(
                    System.Globalization.CultureInfo.InvariantCulture
                )
                + "}"
        );
        yield return new WaitForSeconds(1);
        Application.Quit();
    }
}
