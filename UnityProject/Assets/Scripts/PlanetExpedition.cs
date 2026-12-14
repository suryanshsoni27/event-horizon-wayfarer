using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

public sealed partial class PlanetExpedition : MonoBehaviour
{
    [StructLayout(LayoutKind.Sequential)]
    public struct Body
    {
        public double x,
            y,
            z,
            mu,
            radius,
            atmosphere,
            seed;
        public Vector3 P
        {
            get { return new Vector3((float)x, (float)y, (float)z); }
        }
    }

    public class Planet
    {
        public string key,
            name;
        public Body body;
        public GameObject root;
        public Material atmosphere;
        public PlanetTerrainLOD lod;
        public PlanetStory story;
        public StoryLanding storySite;
        public DawnportHeadlandView headland;
        public List<Material> owned = new List<Material>();
    }

    [DllImport("blackhole", CallingConvention = CallingConvention.Cdecl)]
    static extern int bh_set_planets([In] Body[] bodies, int count);

    [DllImport("blackhole", CallingConvention = CallingConvention.Cdecl)]
    static extern void bh_step_world(
        ref OrbitDemo.State state,
        double x,
        double y,
        double z,
        double dt,
        int mode
    );

    public static void StepMode(ref OrbitDemo.State state, Vector3 action, float dt, int mode)
    {
        bh_step_world(ref state, action.x, action.y, action.z, dt, mode);
    }

    public int LandscapeVersion;
    public bool RegionalGravity;

    public static int SurfaceSeed(int seed, float radius, int landscapeVersion) =>
        Math.Abs(seed % 29) + (landscapeVersion > 0 && radius > 100 ? 1000 : 0);

    public List<Planet> planets = new List<Planet>();
    public bool OnFoot;
    public bool NativeFallback;
    public float Altitude = 999,
        Density,
        VerticalSpeed;
    public string PlanetName = "DEEP SPACE";
    public int Navigation;
    public bool navigationVisible = true;
    Light helmetTorch;
    DefenseGame game;
    Camera main;
    Transform crew;
    Transform[] buddies = new Transform[3];
    OrbitDemo.State foot;
    OrbitDemo.State[] buddyStates = new OrbitDemo.State[3];
    Vector3 footMove,
        footHeading = Vector3.forward;
    float bootRelease;
    float footYaw,
        footPitch = 14;
    bool jump;
    public bool Sprinting,
        RunToggle;
    public CrewMotion Motion { get; private set; }
    CrewMotion[] buddyMotion = new CrewMotion[3];
    public Vector3 FootVelocity
    {
        get { return DefenseGame.Vel(foot); }
    }

    public void CombatPose(
        bool armed,
        float reload,
        bool interacting,
        Vector3 aim,
        bool firing = false
    )
    {
        if (Motion != null)
        {
            Motion.Armed = armed;
            Motion.Reload = reload;
            Motion.Interacting = interacting;
            Motion.Aim = aim;
            Motion.Firing = firing;
        }
    }

    public void Recoil()
    {
        if (Motion != null)
            Motion.Kick();
    }

    public void SetAim(Vector3 target)
    {
        var body = Nearest(Focus);
        if (body == null)
            return;
        Vector3 up = (Focus - body.body.P).normalized,
            d = (target - Focus).normalized;
        footHeading = SurfaceTangent(up, d);
        footYaw = 0;
        footPitch = Mathf.Clamp(
            -Mathf.Asin(Mathf.Clamp(Vector3.Dot(d, up), -1, 1)) * Mathf.Rad2Deg,
            -60,
            65
        );
    }

    public float Speed
    {
        get { return DefenseGame.Vel(foot).magnitude; }
    }

    public void ScriptView(float yaw)
    {
        footYaw = yaw;
    }

    public void ScriptWalk(Vector3 direction)
    {
        footMove = Vector3.ClampMagnitude(direction, 1);
    }

    public Vector3 Focus
    {
        get { return DefenseGame.Pos(foot); }
    }
    public Transform[] Companions
    {
        get { return buddies; }
    }
    public Transform Crew
    {
        get { return crew; }
    }

    public void ResolveStructure(Vector3 point)
    {
        if (!OnFoot)
            return;
        Vector3 delta = point - Focus;
        if (delta.sqrMagnitude < .000001f)
            return;
        foot.x = point.x;
        foot.y = point.y;
        foot.z = point.z;
        Vector3 n = delta.normalized,
            v = DefenseGame.Vel(foot);
        v -= n * Mathf.Min(0, Vector3.Dot(v, n));
        foot.vx = v.x;
        foot.vy = v.y;
        foot.vz = v.z;
        crew.position = point;
    }

    static double TerrainHash(int x, int y, int z, uint seed)
    {
        unchecked
        {
            uint h =
                (uint)x * 374761393u
                + (uint)y * 668265263u
                + (uint)z * 2246822519u
                + seed * 3266489917u;
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xffffff) / 16777215.0;
        }
    }

    static double TerrainNoise(double x, double y, double z, uint seed)
    {
        int ix = (int)Math.Floor(x),
            iy = (int)Math.Floor(y),
            iz = (int)Math.Floor(z);
        x -= ix;
        y -= iy;
        z -= iz;
        x = x * x * (3 - 2 * x);
        y = y * y * (3 - 2 * y);
        z = z * z * (3 - 2 * z);
        double value = 0;
        for (int dx = 0; dx < 2; dx++)
        for (int dy = 0; dy < 2; dy++)
        for (int dz = 0; dz < 2; dz++)
            value +=
                TerrainHash(ix + dx, iy + dy, iz + dz, seed)
                * (dx != 0 ? x : 1 - x)
                * (dy != 0 ? y : 1 - y)
                * (dz != 0 ? z : 1 - z);
        return value;
    }

    public static float Height(
        Vector3 direction,
        double seed,
        double radius = 22,
        bool includeMicro = true
    )
    {
        double norm = Math.Sqrt(
            (double)direction.x * direction.x
                + (double)direction.y * direction.y
                + (double)direction.z * direction.z
        );
        if (norm < 1e-10)
            return 0;
        double x = direction.x / norm,
            y = direction.y / norm,
            z = direction.z / norm,
            s = seed >= 1000 ? seed - 1000 : seed;
        if (radius < 100)
            return (float)
                Math.Max(
                    -.25,
                    .70 * Math.Sin(x * 4 + s) * Math.Cos(z * 5 - s * .5)
                        + .45 * Math.Sin(y * 9 + z * 3)
                        + .20 * Math.Sin(x * 21 + y * 17 + z * 11)
                        + .08 * Math.Sin(x * 57 + z * 41)
                );
        double c =
                Math.Sin(x * 3.7 + s) * Math.Cos(z * 4.1 - s * .4)
                + .5 * Math.Sin(y * 5.2 + x * 2.3 + s * .2)
                + .12 * Math.Sin(x * 17 + y * 9) * Math.Cos(z * 19 + x * 5)
                + .045 * Math.Sin(x * 61 + z * 43) * Math.Cos(y * 53),
            mask = Math.Max(0, Math.Min(1, (c + .15) / .85));
        mask = mask * mask * (3 - 2 * mask);
        double ridgeNoise = TerrainNoise(x * 8 + s * .7, y * 8, z * 8, (uint)s) * 2 - 1,
            ridge = Math.Pow(1 - ridgeNoise * ridgeNoise, 6);
        double h =
            (c + .12) * 32
            + mask
                * (
                    ridge * 100
                    + 12 * (TerrainNoise(x * 41, y * 41, z * 41, (uint)s + 7) - .5)
                    + 3 * (TerrainNoise(x * 137, y * 137, z * 137, (uint)s + 17) - .5)
                );
        if (seed >= 1000)
        {
            double alpine = Math.Max(0, Math.Min(1, (h - 48) / 70));
            alpine = alpine * alpine * (3 - 2 * alpine);
            double crest =
                1 - Math.Abs(TerrainNoise(x * 53 + s * .3, y * 53, z * 53, (uint)s + 31) * 2 - 1);
            double cut = TerrainNoise(x * 151, y * 151, z * 151, (uint)s + 53) - .5;
            h += alpine * (32 * Math.Pow(crest, 4) + 8 * cut);
        }
        if (includeMicro)
            h += mask * .32 * Math.Sin(x * 1801 + y * 1511) * Math.Sin(z * 1733 + y * 997);
        return (float)Math.Max(0, h * (radius / 1200));
    }

    [Serializable]
    public sealed class SavedCrew
    {
        public int outfit;
        public bool flying;
        public bool onFoot,
            running;
        public OrbitDemo.State foot;
        public OrbitDemo.State[] companions = new OrbitDemo.State[3];
        public Vector3 heading;
        public float yaw,
            pitch;

        public bool Validate()
        {
            if (
                outfit < 0
                || outfit > (int)FieldKit.Skyray
                || (flying && (!onFoot || outfit != (int)FieldKit.Skyray))
                || companions == null
                || companions.Length != 3
                || !CampaignCheckpoint.ValidState(foot)
                || !VoyagerState.Finite(yaw)
                || !VoyagerState.Finite(pitch)
                || !VoyagerState.Finite(heading.x)
                || !VoyagerState.Finite(heading.y)
                || !VoyagerState.Finite(heading.z)
            )
                return false;
            foreach (var b in companions)
                if (!CampaignCheckpoint.ValidState(b))
                    return false;
            return true;
        }
    }

    public SavedCrew Capture()
    {
        return new SavedCrew
        {
            onFoot = OnFoot,
            outfit = (int)Outfit,
            flying = Jets,
            running = RunToggle,
            foot = foot,
            companions = (OrbitDemo.State[])buddyStates.Clone(),
            heading = footHeading,
            yaw = footYaw,
            pitch = footPitch,
        };
    }

    public void Restore(SavedCrew saved)
    {
        ResetCrew();
        foot = saved.foot;
        buddyStates = (OrbitDemo.State[])saved.companions.Clone();
        footHeading = saved.heading;
        footYaw = saved.yaw;
        footPitch = saved.pitch;
        RunToggle = saved.running;
        OnFoot = saved.onFoot;
        Equip((FieldKit)saved.outfit);
        if (saved.flying && Outfit == FieldKit.Skyray)
            Jets = true;
        if (OnFoot)
        {
            main.cullingMask |= 1 << 29;
            crew.position = Focus;
            crew.gameObject.SetActive(true);
            crew.localScale = Vector3.one * 1.3f;
            for (int i = 0; i < 3; i++)
            {
                buddies[i].position = DefenseGame.Pos(buddyStates[i]);
                buddies[i].localScale = Vector3.one * 1.3f;
            }
        }
    }

    public void Initialize(DefenseGame owner, Camera camera, Transform template)
    {
        game = owner;
        main = camera;
        crew = Instantiate(template.gameObject).transform;
        crew.name = "PLAYER CREW / selected local portrait";
        foreach (var t in crew.GetComponentsInChildren<Transform>(true))
            t.gameObject.layer = 29;
        var old = crew.Find("Runtime-only helmet photo");
        if (old != null)
        {
            old.SetParent(null);
            Destroy(old.gameObject);
        }
        GetComponent<HelmetPhotoUI>().AttachCrewAvatar(crew);
        for (int i = 0; i < 3; i++)
        {
            buddies[i] = Instantiate(crew.gameObject).transform;
            buddies[i].name = "Surface crew companion " + (i + 1);
            buddies[i].gameObject.SetActive(false);
        }
        if (game.ModernSurface)
        {
            Motion = CrewMotion.Create(crew);
            for (int i = 0; i < 3; i++)
                buddyMotion[i] = CrewMotion.Create(buddies[i]);
        }
        var torch = new GameObject("Helmet surface torch");
        torch.transform.SetParent(crew, false);
        torch.transform.localPosition = new Vector3(0, .6f, -.4f);
        torch.transform.localRotation = Quaternion.Euler(20, 180, 0);
        helmetTorch = torch.AddComponent<Light>();
        helmetTorch.type = LightType.Spot;
        helmetTorch.range = 28;
        helmetTorch.spotAngle = 70;
        helmetTorch.innerSpotAngle = 35;
        helmetTorch.intensity = 120;
        helmetTorch.color = new Color(1, .90f, .73f);
        helmetTorch.cullingMask = ~(1 << 29);
        helmetTorch.enabled = false;
        main.cullingMask &= ~(1 << 29);
    }

    public void ResetCrew()
    {
        CutPower();
        OnFoot = false;
        Sprinting = RunToggle = false;
        footMove = Vector3.zero;
        if (Motion != null)
            Motion.ResetPose();
        main.cullingMask &= ~(1 << 29);
        if (crew != null)
            crew.localScale = Vector3.one * 1.3f;
        foreach (var b in buddies)
            if (b != null)
                b.gameObject.SetActive(false);
    }

    public Planet Nearest(Vector3 p)
    {
        Planet result = null;
        float d = 1e9f;
        foreach (var a in planets)
        {
            float alt = (p - a.body.P).magnitude - (float)a.body.radius;
            if (alt < d)
            {
                d = alt;
                result = a;
            }
        }
        return result;
    }

    public float Alt(Vector3 p)
    {
        var a = Nearest(p);
        if (a == null)
            return 999;
        float distance = (p - a.body.P).magnitude,
            alt = distance - (float)a.body.radius;
        if (alt < a.body.atmosphere + a.body.radius * .15)
            alt -= Height(p - a.body.P, a.body.seed, a.body.radius);
        alt = SurfaceScatter.Current != null ? SurfaceScatter.Current.Altitude(p, alt) : alt;
        return game != null ? game.CityAltitude(p, alt) : alt;
    }

    public bool InAtmosphere(Vector3 p)
    {
        var a = Nearest(p);
        return a != null
            && (
                a.body.radius > 100
                    ? (
                        (p - a.body.P).magnitude - a.body.radius < a.body.atmosphere + 2
                        || Alt(p) < 3
                    )
                    : Alt(p) < a.body.atmosphere + 2
            );
    }

    public void NativeBodies()
    {
        var data = new Body[planets.Count];
        for (int i = 0; i < data.Length; i++)
            data[i] = planets[i].body;
        bh_set_planets(data, data.Length);
    }

    public void Add(
        string key,
        string name,
        Vector3 p,
        float radius,
        int seed,
        PlanetStory story = null
    )
    {
        if (planets.Exists(a => a.key == key) || planets.Count >= 8)
            return;
        float airHeight = radius > 100 ? radius * .13f : 8;
        var body = new Body
        {
            x = p.x,
            y = p.y,
            z = p.z,
            mu =
                radius
                * radius
                * (
                    story != null && RegionalGravity ? story.Gravity
                    : radius > 100 ? 2.4
                    : .4
                ),
            radius = radius,
            atmosphere = airHeight,
            seed = SurfaceSeed(seed, radius, LandscapeVersion),
        };
        var root = new GameObject("PLANET / " + name);
        root.transform.position = p;
        var mat = new Material(Shader.Find("Orbit/PlanetSurface"));
        mat.SetFloat("_Radius", radius);
        mat.SetFloat("_Seed", (float)(body.seed % 1000));
        mat.SetFloat("_Climate", (int)SurfaceEcology.Climate(key));
        mat.SetColor(
            "_Land",
            seed % 3 == 0 ? new Color(.42f, .27f, .16f)
                : seed % 3 == 1 ? new Color(.19f, .26f, .13f)
                : new Color(.34f, .36f, .36f)
        );
        mat.SetColor("_Ocean", new Color(.009f, .065f, .09f));
        mat.SetTexture("_GrassTex", Resources.Load<Texture2D>("Surfaces/grass_diff"));
        mat.SetTexture("_RockTex", Resources.Load<Texture2D>("Surfaces/rock_diff"));
        mat.SetTexture("_GrassNormal", Resources.Load<Texture2D>("Surfaces/grass_normal"));
        mat.SetTexture("_RockNormal", Resources.Load<Texture2D>("Surfaces/rock_normal"));
        story?.Paint(mat);
        if (key == "HOME" && radius > 100)
            DawnportLayout.PaintTerrain(mat);
        PlanetTerrainLOD lod = null;
        if (radius > 100)
        {
            lod = root.AddComponent<PlanetTerrainLOD>();
            lod.Initialize(body, mat);
        }
        else
        {
            var terrain = new GameObject("Spherical terrain / native matched surface");
            terrain.transform.SetParent(root.transform, false);
            terrain.AddComponent<MeshFilter>().sharedMesh = TerrainMesh(body, 64);
            terrain.AddComponent<MeshRenderer>().sharedMaterial = mat;
        }
        var shell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        shell.name = "Integrated atmosphere";
        shell.GetComponent<MeshFilter>().sharedMesh = ShellMesh();
        Destroy(shell.GetComponent<Collider>());
        shell.transform.SetParent(root.transform, false);
        float visualAirHeight = radius > 100 ? radius * .20f : airHeight;
        shell.transform.localScale = Vector3.one * (radius + visualAirHeight) * 2;
        var air = new Material(Shader.Find("Orbit/Atmosphere"));
        air.SetFloat("_GroundRadius", radius);
        air.SetFloat("_AtmosRadius", radius + visualAirHeight);
        air.SetVector("_PlanetCenter", p);
        air.SetColor(
            "_Tint",
            SurfaceEcology.Climate(key) == SurfaceEcology.Biome.Arid ? new Color(.48f, .32f, .18f)
                : SurfaceEcology.Climate(key) == SurfaceEcology.Biome.Frozen
                    ? new Color(.30f, .48f, .65f)
                : new Color(.26f, .40f, .48f)
        );
        if (story != null)
            air.SetColor("_Tint", Color.Lerp(air.GetColor("_Tint"), story.Pigment, .19f));
        shell.GetComponent<Renderer>().sharedMaterial = air;
        shell.GetComponent<Renderer>().shadowCastingMode = UnityEngine
            .Rendering
            .ShadowCastingMode
            .Off;
        if (radius > 100)
        {
            var clouds = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            clouds.name = "Weather / moving cloud layer";
            clouds.GetComponent<MeshFilter>().sharedMesh = ShellMesh();
            Destroy(clouds.GetComponent<Collider>());
            clouds.transform.SetParent(root.transform, false);
            clouds.transform.localScale = Vector3.one * (radius + radius * .021f) * 2;
            var cm = new Material(Shader.Find("Orbit/Clouds"));
            cm.SetFloat("_Seed", (float)body.seed);
            cm.SetFloat(
                "_Coverage",
                SurfaceEcology.Climate(key) == SurfaceEcology.Biome.Arid ? .22f
                    : SurfaceEcology.Climate(key) == SurfaceEcology.Biome.Frozen ? .7f
                    : 1
            );
            if (story != null)
            {
                cm.SetFloat(
                    "_Coverage",
                    cm.GetFloat("_Coverage") * (.79f + (story.Seed % 29) * .009f)
                );
                cm.SetFloat("_Seed", story.Seed % 997);
            }
            clouds.GetComponent<Renderer>().sharedMaterial = cm;
            clouds.GetComponent<Renderer>().shadowCastingMode = UnityEngine
                .Rendering
                .ShadowCastingMode
                .Off;
        }
        var entry = new Planet
        {
            key = key,
            name = name,
            body = body,
            root = root,
            atmosphere = air,
            lod = lod,
            story = story,
            storySite = story?.Landing(radius, (int)body.seed),
        };
        entry.owned.Add(mat);
        entry.owned.Add(air);
        foreach (var r in root.GetComponentsInChildren<Renderer>())
            if (r.name == "Weather / moving cloud layer")
                entry.owned.Add(r.sharedMaterial);
        if (key == "S0P2" && radius > 100)
            NivalisRings.Attach(root, radius);
        planets.Add(entry);
        if (key == "HOME" && radius > 100)
            entry.headland = DawnportHeadlandView.Attach(entry);
        if (radius > 100 && SurfaceEcology.Climate(key) == SurfaceEcology.Biome.Temperate)
            PlanetWater.Attach(entry);
        NativeBodies();
    }

    public void RemoveExcept(HashSet<string> keys)
    {
        for (int i = planets.Count - 1; i >= 0; i--)
        {
            var a = planets[i];
            if (keys.Contains(a.key))
                continue;
            DisposePlanet(a);
            planets.RemoveAt(i);
        }
        NativeBodies();
    }

    void DisposePlanet(Planet a)
    {
        if (a.lod == null)
            foreach (var mf in a.root.GetComponentsInChildren<MeshFilter>())
                if (mf.name.Contains("terrain"))
                    Destroy(mf.sharedMesh);
        foreach (var m in a.owned)
            if (m != null)
                Destroy(m);
        Destroy(a.root);
    }

    public void RemoveFar(List<Vector3> centers)
    {
        for (int i = planets.Count - 1; i >= 0; i--)
        {
            var a = planets[i];
            if (a.key == "HOME")
                continue;
            float d = 99999;
            foreach (var p in centers)
                d = Mathf.Min(d, Vector3.Distance(p, a.body.P));
            if (d < 140)
                continue;
            DisposePlanet(a);
            planets.RemoveAt(i);
        }
        NativeBodies();
    }

    public void ClearPlanets()
    {
        foreach (var a in planets)
            DisposePlanet(a);
        planets.Clear();
        NativeBodies();
        ResetCrew();
    }

    public void Shift(Vector3 shift)
    {
        foreach (var a in planets)
        {
            var b = a.body;
            b.x -= shift.x;
            b.y -= shift.y;
            b.z -= shift.z;
            a.body = b;
            a.root.transform.position = b.P;
            a.atmosphere.SetVector("_PlanetCenter", b.P);
        }
        foot.x -= shift.x;
        foot.y -= shift.y;
        foot.z -= shift.z;
        if (crew != null)
            crew.position -= shift;
        if (Motion != null)
            Motion.Shift(shift);
        Motion?.Wardrobe?.Wake?.Shift(shift);
        for (int i = 0; i < 3; i++)
        {
            buddyStates[i].x -= shift.x;
            buddyStates[i].y -= shift.y;
            buddyStates[i].z -= shift.z;
            if (buddies[i] != null)
                buddies[i].position -= shift;
            if (buddyMotion[i] != null)
                buddyMotion[i].Shift(shift);
        }
        NativeBodies();
    }

    public void Status(OrbitDemo.State ship)
    {
        if (helmetTorch != null)
            helmetTorch.enabled =
                OnFoot && Vector3.Dot(crew.up, new Vector3(-.25f, .2f, -.94f).normalized) < .2f;
        Vector3 p = OnFoot ? Focus : DefenseGame.Pos(ship),
            v = OnFoot ? DefenseGame.Vel(foot) : DefenseGame.Vel(ship);
        var a = Nearest(p);
        if (a == null)
        {
            Altitude = 999;
            Density = 0;
            PlanetName = "DEEP SPACE";
            NativeFallback = false;
            return;
        }
        float centerAltitude = game.VehicleGroundClearance(a, p);
        Altitude =
            centerAltitude
            - (
                OnFoot ? 1.15f
                : game.RoverDeployed ? .95f
                : .6f
            );
        VerticalSpeed = Vector3.Dot(v, (p - a.body.P).normalized);
        float airAltitude =
            a.body.radius > 100 ? (p - a.body.P).magnitude - (float)a.body.radius : centerAltitude;
        float t = Mathf.Clamp01(
            ((float)a.body.atmosphere - airAltitude) / Mathf.Max(2, (float)a.body.atmosphere * .2f)
        );
        Density =
            airAltitude >= a.body.atmosphere
                ? 0
                : Mathf.Exp(-Mathf.Max(0, airAltitude) / ((float)a.body.atmosphere * .3f))
                    * t
                    * t
                    * (3 - 2 * t);
        PlanetName = a.name;
        NativeFallback = InAtmosphere(p);
        foreach (var planet in planets)
            planet.atmosphere.SetVector("_PlanetCenter", planet.body.P);
        if (!OnFoot && crew != null)
        {
            crew.position = DefenseGame.Pos(ship);
            crew.rotation = Quaternion.LookRotation(-game.ShipForward, game.ShipUp);
        }
    }

    public string ToggleSurface(OrbitDemo.State ship)
    {
        if (OnFoot)
        {
            if (Vector3.Distance(Focus, DefenseGame.Pos(ship)) > 6)
                return "Return within 6u of your ship to reboard.";
            ResetCrew();
            return "Crew boarded. Raise the nose, throttle up and boost to climb.";
        }
        var a = Nearest(DefenseGame.Pos(ship));
        if (
            a == null
            || game.VehicleGroundClearance(a, DefenseGame.Pos(ship))
                > (game.RoverDeployed ? 1.35f : .95f)
            || DefenseGame.Vel(ship).magnitude > 1.5f
        )
            return "Land and settle below 1.5u/s before disembarking (hold Space to brake).";
        Vector3 up = (DefenseGame.Pos(ship) - a.body.P).normalized,
            side = Vector3.Cross(up, game.ShipForward).normalized;
        if (side.sqrMagnitude < .1f)
            side = Vector3.right;
        Vector3 p = DefenseGame.Pos(ship) + side * (game.RoverDeployed ? 3.4f : 2.5f) + up * .65f;
        if (game.RoverDeployed)
        {
            p -= up * (game.VehicleGroundClearance(a, p) - 1.15f);
            if (SurfaceScatter.Current != null)
                p = SurfaceScatter.Current.Clearance(p, 1.15f);
        }
        crew.localScale = Vector3.one * 1.3f;
        foreach (var b in buddies)
            b.localScale = Vector3.one * 1.3f;
        crew.gameObject.SetActive(true);
        crew.position = p;
        foot = new OrbitDemo.State
        {
            x = p.x,
            y = p.y,
            z = p.z,
        };
        footHeading = SurfaceTangent(up, game.ShipForward);
        OnFoot = true;
        main.cullingMask |= 1 << 29;
        footYaw = 0;
        footPitch = game.ModernSurface ? 8 : 14;
        for (int i = 0; i < 3; i++)
        {
            Vector3 b = p + side * ((i % 2 == 0 ? 1 : -1) * (i + 2) * 1.4f);
            buddyStates[i] = new OrbitDemo.State
            {
                x = b.x,
                y = b.y,
                z = b.z,
            };
        }
        return "Surface exploration: WASD walk, mouse/arrows look, Space hop, J near ship to board.";
    }

    public static Vector3 SurfaceTangent(Vector3 up, Vector3 hint)
    {
        Vector3 tangent = Vector3.ProjectOnPlane(hint, up);
        if (tangent.sqrMagnitude < .001f)
            tangent = Vector3.ProjectOnPlane(
                Mathf.Abs(up.y) < .9f ? Vector3.up : Vector3.forward,
                up
            );
        return tangent.normalized;
    }

    public void InputTick(float dt)
    {
        if (!OnFoot)
            return;
        var pad = game.Controls;
        bool keys = !GetComponent<HelmetPhotoUI>().AutomatedPlayback;
        System.Func<KeyCode, bool> key = k => keys && game.KeyHeld(k);
        float dx = keys ? Input.GetAxisRaw("Mouse X") * 2 * game.MouseLookX : 0,
            dy = keys ? Input.GetAxisRaw("Mouse Y") * 2 * game.MouseLookY : 0;
        footYaw +=
            dx
            + ((key(KeyCode.RightArrow) ? 1 : 0) - (key(KeyCode.LeftArrow) ? 1 : 0)) * 60 * dt
            + pad.Look.x * 105 * dt;
        if (keys && game.KeyPressed(KeyCode.CapsLock) || pad.Down(PilotInput.Button.L3))
            RunToggle = !RunToggle;
        Sprinting = key(KeyCode.LeftShift) || key(KeyCode.RightShift) || RunToggle;
        footPitch = Mathf.Clamp(
            footPitch
                - dy
                + ((key(KeyCode.DownArrow) ? 1 : 0) - (key(KeyCode.UpArrow) ? 1 : 0)) * 40 * dt
                - pad.Look.y * 80 * dt,
            game.ModernSurface ? -60 : -12,
            65
        );
        var a = Nearest(Focus);
        Vector3 up = a == null ? Vector3.up : (Focus - a.body.P).normalized,
            baseForward = SurfaceTangent(up, footHeading);
        footHeading = baseForward;
        Vector3 forward = Quaternion.AngleAxis(footYaw, up) * baseForward,
            right = Vector3.Cross(up, forward).normalized;
        footMove = Vector3.ClampMagnitude(
            forward * ((key(KeyCode.W) ? 1 : 0) - (key(KeyCode.S) ? 1 : 0) + pad.Move.y)
                + right * ((key(KeyCode.D) ? 1 : 0) - (key(KeyCode.A) ? 1 : 0) + pad.Move.x),
            1
        );
        if (FlightInput(keys))
            return;
        if (
            (keys && game.KeyPressed(KeyCode.Space) || pad.Down(PilotInput.Button.Cross))
            && Altitude < .2f
        )
            jump = true;
    }

    public void SeatCrew(Transform vehicle, float deployment, bool compact = false)
    {
        if (OnFoot)
            return;
        main.cullingMask |= 1 << 29;
        var photos = GetComponent<HelmetPhotoUI>();
        for (int i = 0; i < 4; i++)
        {
            var person = i == 0 ? crew : buddies[i - 1];
            person.gameObject.SetActive(true);
            person.localScale = Vector3.one * .90f;
            Vector3 local = new Vector3(i % 2 == 0 ? -.53f : .53f, .924f, i < 2 ? .57f : -.82f);
            if (compact)
            {
                person.localScale = Vector3.one * .69f;
                local = new Vector3(local.x * .78f, -.48f, local.z * .86f);
            }
            person.position = vehicle.TransformPoint(local);
            person.rotation = vehicle.rotation * Quaternion.Euler(0, 180, 0);
            if (i > 0)
                photos.BindCompanion(person, i);
            var motion = i == 0 ? Motion : buddyMotion[i - 1];
            if (motion != null)
                motion.SeatPose(i == 0);
        }
    }

    public void FootStep(float dt)
    {
        if (!OnFoot)
            return;
        Vector3 up = (Focus - Nearest(Focus).body.P).normalized,
            v = DefenseGame.Vel(foot),
            tangent = Vector3.ProjectOnPlane(v, up);
        if (Jets)
        {
            JetStep(up, v, tangent, dt);
            return;
        }
        Vector3 traction =
            Altitude < 1.2f
                ? Vector3.ClampMagnitude(
                    (footMove * (game.ModernSurface ? (Sprinting ? 6.4f : 2.35f) : 2.2f) - tangent)
                        * (game.ModernSurface ? 10 : 6),
                    game.ModernSurface ? 30 : 12
                )
                : Vector3.zero;
        if (jump)
        {
            v += up * (game.ModernSurface ? 3.2f : 1.5f);
            foot.vx = v.x;
            foot.vy = v.y;
            foot.vz = v.z;
            jump = false;
            bootRelease = .65f;
        }
        bootRelease = Mathf.Max(0, bootRelease - dt);
        if (Altitude < 1.5f && bootRelease <= 0)
            traction -= up * 2;
        StepMode(ref foot, traction, dt, 2);
        crew.position = Focus;
        if (game.ModernSurface)
        {
            Vector3 facing = Quaternion.AngleAxis(footYaw, up) * SurfaceTangent(up, footHeading);
            crew.rotation = Quaternion.Slerp(
                crew.rotation,
                Quaternion.LookRotation(-facing, up),
                1 - Mathf.Exp(-14 * dt)
            );
            Motion.Pose(
                dt,
                DefenseGame.Vel(foot),
                Sprinting,
                this,
                Altitude < .25f && bootRelease <= 0
            );
        }
        else
        {
            Animate(crew, DefenseGame.Vel(foot).magnitude);
            if (footMove.sqrMagnitude > .1f)
                crew.rotation = Quaternion.Slerp(
                    crew.rotation,
                    Quaternion.LookRotation(-footMove.normalized, up),
                    dt * 12
                );
            else
                crew.rotation = Quaternion.LookRotation(SurfaceTangent(up, crew.forward), up);
        }
        if (suitBlend > 0)
            FoldToStand(dt, up);
        var photos = GetComponent<HelmetPhotoUI>();
        for (int i = 0; i < 3; i++)
        {
            bool active = i < Mathf.Max(photos.RosterCount - 1, game.RoverDeployed ? 3 : 0);
            buddies[i].gameObject.SetActive(active);
            if (!active)
                continue;
            photos.BindCompanion(buddies[i], i + 1);
            Vector3 desired =
                    Focus
                    + crew.right * (i % 2 == 0 ? 1 : -1) * (2 + i * .6f)
                    - crew.forward * (2 + i),
                p = DefenseGame.Pos(buddyStates[i]),
                velocity = DefenseGame.Vel(buddyStates[i]);
            Vector3 delta = Vector3.ProjectOnPlane(desired - p, up);
            Vector3 force = Vector3.ClampMagnitude(
                (
                    delta.normalized * Mathf.Min(2, delta.magnitude)
                    - Vector3.ProjectOnPlane(velocity, up)
                ) * 5,
                12
            );
            force -= up * 2;
            StepMode(ref buddyStates[i], force, dt, 2);
            buddies[i].position = DefenseGame.Pos(buddyStates[i]);
            if (buddyMotion[i] != null)
                buddyMotion[i]
                    .Pose(
                        dt,
                        DefenseGame.Vel(buddyStates[i]),
                        false,
                        this,
                        Alt(buddies[i].position) < 1.5f
                    );
            else
                Animate(buddies[i], DefenseGame.Vel(buddyStates[i]).magnitude);
            buddies[i].rotation = Quaternion.LookRotation(
                -SurfaceTangent(up, velocity.sqrMagnitude > .05f ? velocity : crew.forward),
                up
            );
        }
    }

    public void CameraClearance()
    {
        if (SurfaceScatter.Current != null)
            main.transform.position = SurfaceScatter.Current.Clearance(
                main.transform.position,
                .3f
            );
        var a = Nearest(main.transform.position);
        if (a == null)
            return;
        Vector3 d = main.transform.position - a.body.P;
        float surface = (float)a.body.radius + Height(d, a.body.seed, a.body.radius) + .28f;
        if (d.magnitude < surface)
            main.transform.position = a.body.P + d.normalized * surface;
    }

    public void FootCamera(float dt)
    {
        if (game.ModernSurface)
        {
            var body = Nearest(Focus);
            Vector3 up0 = (Focus - body.body.P).normalized,
                f = SurfaceTangent(up0, footHeading);
            footHeading = f;
            f = Quaternion.AngleAxis(footYaw, up0) * f;
            Vector3 side = Vector3.Cross(up0, f).normalized,
                aim = Quaternion.AngleAxis(footPitch, side) * f;
            if (Jets)
            {
                JetCamera(dt, up0, side, aim);
                return;
            }
            bool aiming = game.CrewAim && !game.InDawnportSafety,
                running = Sprinting && Speed > 2;
            float range =
                aiming ? 3
                : running ? 6
                : 5.4f;
            Vector3 goal0 =
                Focus
                + up0 * 1.05f
                - aim * range
                + side
                    * (
                        aiming ? .85f
                        : running ? 1.6f
                        : 1.4f
                    );
            main.transform.position = Vector3.Lerp(
                main.transform.position,
                goal0,
                1 - Mathf.Exp(-14 * dt)
            );
            var shoulder = Focus + up0 * 0.44f;
            var clear = game.ClearFlightView(shoulder, main.transform.position);
            bool blocked = (clear - main.transform.position).sqrMagnitude > 0.001f;
            main.transform.position = clear;
            if (blocked)
            {
                // Centre the pilot as the shoulder offset collapses near a wall.
                var target = shoulder - clear;
                if (target.sqrMagnitude > 0.01f)
                    aim = Vector3.Slerp(aim, target.normalized, 0.72f);
            }
            main.transform.rotation = Quaternion.Slerp(
                main.transform.rotation,
                Quaternion.LookRotation(aim, up0),
                1 - Mathf.Exp(-16 * dt)
            );
            main.fieldOfView = Mathf.Lerp(
                main.fieldOfView,
                game.CameraFov(
                    aiming ? 51
                    : running ? 71
                    : 64
                ),
                1 - Mathf.Exp(-8 * dt)
            );
            return;
        }
        var a = Nearest(Focus);
        Vector3 up = (Focus - a.body.P).normalized,
            forward = SurfaceTangent(up, footHeading);
        footHeading = forward;
        forward = Quaternion.AngleAxis(footYaw, up) * forward;
        Vector3 behind =
            Quaternion.AngleAxis(footPitch, Vector3.Cross(up, forward)) * -forward * 5 + up * 1.5f;
        Vector3 goal = Focus + behind;
        main.transform.position = Vector3.Lerp(
            main.transform.position,
            goal,
            1 - Mathf.Exp(-10 * dt)
        );
        main.transform.rotation = Quaternion.Slerp(
            main.transform.rotation,
            Quaternion.LookRotation(Focus + up * .65f - main.transform.position, up),
            1 - Mathf.Exp(-10 * dt)
        );
    }

    static void Animate(Transform root, float speed)
    {
        float amount = Mathf.Clamp01(speed / 2);
        foreach (Transform part in root)
        {
            float side = part.localPosition.x < 0 ? -1 : 1,
                swing = Mathf.Sin(Time.time * 7 + side * Mathf.PI * .5f) * 18 * amount;
            if (part.name == "Boot")
                part.localRotation = Quaternion.Euler(swing, 0, 0);
            else if (part.name == "Glove and arm")
                part.localRotation = Quaternion.Euler(-swing * .7f, 0, side * 22);
        }
    }

    static Mesh shellMesh;

    static Mesh ShellMesh()
    {
        if (shellMesh != null)
            return shellMesh;
        int n = 64;
        var v = new List<Vector3>();
        var normals = new List<Vector3>();
        var tr = new List<int>();
        for (int face = 0; face < 6; face++)
        {
            int start = v.Count;
            for (int y = 0; y <= n; y++)
            for (int x = 0; x <= n; x++)
            {
                Vector3 d = PlanetTerrainLOD.Direction(face, 2f * x / n - 1, 2f * y / n - 1);
                v.Add(d * .5f);
                normals.Add(d);
                if (x < n && y < n)
                {
                    int i = start + y * (n + 1) + x;
                    tr.AddRange(new[] { i, i + 1, i + n + 1, i + 1, i + n + 2, i + n + 1 });
                }
            }
        }
        shellMesh = new Mesh { name = "Shared smooth cube-sphere shell / 64 subdivisions" };
        shellMesh.SetVertices(v);
        shellMesh.SetNormals(normals);
        shellMesh.SetTriangles(tr, 0);
        shellMesh.RecalculateBounds();
        return shellMesh;
    }

    static Mesh TerrainMesh(Body body, int n)
    {
        var verts = new List<Vector3>();
        var tris = new List<int>();
        Vector3[] normals =
        {
            Vector3.right,
            Vector3.left,
            Vector3.up,
            Vector3.down,
            Vector3.forward,
            Vector3.back,
        };
        foreach (var normal in normals)
        {
            Vector3 a = new Vector3(normal.y, normal.z, normal.x),
                b = Vector3.Cross(normal, a);
            int start = verts.Count;
            for (int y = 0; y <= n; y++)
            for (int x = 0; x <= n; x++)
            {
                Vector3 dir = (normal + a * (2f * x / n - 1) + b * (2f * y / n - 1)).normalized;
                verts.Add(dir * ((float)body.radius + Height(dir, body.seed, body.radius)));
                if (x < n && y < n)
                {
                    int i = start + y * (n + 1) + x;
                    tris.AddRange(new[] { i, i + 1, i + n + 1, i + 1, i + n + 2, i + n + 1 });
                }
            }
        }
        var mesh = new Mesh();
        mesh.name = "Deterministic cube-sphere terrain";
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }
}
