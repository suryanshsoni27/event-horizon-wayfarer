using System;
using System.Collections.Generic;
using UnityEngine;

// Planet-relative expedition state survives boarding, streaming and floating-origin shifts.
public sealed partial class SurfaceOperations : MonoBehaviour
{
    [Serializable]
    public sealed class Site
    {
        public string kind;
        public Vector3 local;
        public bool done;

        [NonSerialized]
        public Transform view;
    }

    [Serializable]
    public sealed class Foe
    {
        [NonSerialized]
        public Dragon dragon;

        [NonSerialized]
        internal Echo echo;

        [NonSerialized]
        internal HuntStrike cast;

        [NonSerialized]
        public RiftAnticipation anticipation;

        [NonSerialized]
        public bool glider;

        [NonSerialized]
        internal float skid;
        public int kind,
            contractId,
            burst;
        public float burstClock;
        public float omen,
            nextOmen,
            surge;
        public Vector3 mark;
        public Vector3 local,
            velocity;
        public float hp,
            maxHp,
            cooldown = 2,
            windup,
            stun,
            hurt,
            deadAge;
        public bool attacking,
            relayTarget,
            dead,
            rewarded;

        [NonSerialized]
        public SurfaceArt.CreatureView view;

        [NonSerialized]
        public LineRenderer warning;
    }

    [Serializable]
    public sealed class Expedition
    {
        public string key,
            name;
        public Vector3 anchor;
        public List<Site> sites = new List<Site>();
        public List<Foe> foes = new List<Foe>();
        public bool recorder,
            relay,
            core,
            extracted,
            defending,
            bossSpawned,
            initialSpawned;
        public int scans,
            wave,
            kills;
        public float defense,
            relayHealth = 100,
            age,
            ambient;
    }

    sealed class Acid
    {
        public OrbitDemo.State state;
        public Transform view;
        public float age,
            damage;
    }

    sealed class Effect
    {
        public LineRenderer line;
        public float life,
            total;
    }

    sealed class Pickup
    {
        public Vector3 local;
        public Transform view;
        public float age;
    }

    public readonly Dictionary<string, Expedition> records = new Dictionary<string, Expedition>();
    public Expedition Current { get; private set; }
    public PlanetExpedition.Planet Planet { get; private set; }
    public int Ammo { get; private set; } = 24;
    public float ReloadTime { get; private set; }
    public float PulseCooldown { get; private set; }
    public int ProjectilesFired { get; private set; }
    public int RifleShots { get; private set; }
    public int BlockedShots { get; private set; }
    public int Reloads { get; private set; }
    public bool Inhabited
    {
        get
        {
            return Planet != null
                && SurfaceEcology.Civilization(Planet.key) != SurfaceEcology.Society.Wildlife;
        }
    }
    public int ShotsFired { get; private set; }
    public int WeakHits { get; private set; }
    public int NativeSteps { get; private set; }
    public int Collected { get; private set; }
    public bool Journal;
    public int LiveCount
    {
        get
        {
            int n = 0;
            if (Current != null)
                foreach (var f in Current.foes)
                    if (!f.dead)
                        n++;
            return n;
        }
    }
    public bool Complete
    {
        get { return Current != null && Current.core; }
    }
    public bool ScriptInteract,
        ScriptFire;
    public Vector3 ScriptAim;
    public bool Scripted;
    public float HoldProgress { get; private set; }
    public string Prompt { get; private set; } = "";
    public float ActiveTime { get; private set; }
    DefenseGame game;
    PlanetExpedition ground;
    Camera camera;
    SurfaceArt art;
    Transform root,
        rifle;
    SurfaceFlora flora;
    SurfaceSettlement settlement;
    List<Acid> acids = new List<Acid>();
    List<Effect> effects = new List<Effect>();
    List<Pickup> pickups = new List<Pickup>();
    float cooldown,
        hitMark,
        recoil,
        pulseVisual;
    Site holding;
    AudioSource audioSource;
    AudioClip laserClip,
        hitClip,
        pulseClip,
        alertClip;
    GUIStyle small,
        normal,
        heading;
    bool wasOnFoot;
    int sequence;

    [Serializable]
    public sealed class SavedSurface
    {
        public List<Expedition> expeditions = new List<Expedition>();
        public int ammo = 24;
        public float pulse;

        public bool Validate()
        {
            if (
                expeditions == null
                || expeditions.Count > 128
                || ammo < 0
                || ammo > 24
                || !VoyagerState.Finite(pulse)
            )
                return false;
            var keys = new HashSet<string>();
            foreach (var e in expeditions)
            {
                if (
                    e == null
                    || string.IsNullOrEmpty(e.key)
                    || !keys.Add(e.key)
                    || e.sites == null
                    || e.sites.Count > 12
                    || e.foes == null
                    || e.foes.Count > 40
                    || !VoyagerState.Finite(e.relayHealth)
                )
                    return false;
                foreach (var f in e.foes)
                    if (
                        f == null
                        || f.kind < 0
                        || f.kind > 2
                        || f.burst < 0
                        || f.burst > 3
                        || !VoyagerState.Finite(f.burstClock)
                        || !VoyagerState.Finite(f.omen)
                        || !VoyagerState.Finite(f.nextOmen)
                        || !VoyagerState.Finite(f.surge)
                        || !VoyagerState.Finite(f.mark.sqrMagnitude)
                        || !VoyagerState.Finite(f.hp)
                        || !VoyagerState.Finite(f.local.x)
                        || !VoyagerState.Finite(f.local.y)
                        || !VoyagerState.Finite(f.local.z)
                    )
                        return false;
            }
            return true;
        }
    }

    public SavedSurface Capture()
    {
        return new SavedSurface
        {
            expeditions = new List<Expedition>(records.Values),
            ammo = Ammo,
            pulse = PulseCooldown,
        };
    }

    public void Restore(SavedSurface saved)
    {
        ResetAll();
        foreach (var e in saved.expeditions)
            records[e.key] = e;
        Ammo = saved.ammo;
        PulseCooldown = saved.pulse;
        Scripted = false;
    }

    public bool ContractInputBusy
    {
        get { return HoldProgress > 0 || !string.IsNullOrEmpty(Prompt); }
    }

    public void Initialize(DefenseGame owner, PlanetExpedition expedition, Camera cam)
    {
        game = owner;
        ground = expedition;
        camera = cam;
        art = new SurfaceArt();
        rifle = art.Rifle(ground.Crew);
        if (ground.Motion != null)
            ground.Motion.Performance.BindWeapon(rifle);
        rifle.gameObject.SetActive(false);
        flora = gameObject.AddComponent<SurfaceFlora>();
        flora.Initialize(ground, art);
        gameObject.AddComponent<SurfaceScenery>().Initialize(ground, art);
        settlement = gameObject.AddComponent<SurfaceSettlement>();
        settlement.Initialize(ground, art);
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.volume = .22f;
        if (FindFirstObjectByType<AudioListener>() == null)
            camera.gameObject.AddComponent<AudioListener>();
        laserClip = Tone("Carbine discharge", 900, 100, .11f, .24f);
        hitClip = Tone("Chitin impact", 190, 55, .12f, .35f);
        pulseClip = Tone("Suit shockwave", 90, 28, .5f, .6f);
        alertClip = Tone("Alien warning", 140, 64, .35f, .3f);
    }

    AudioClip Tone(string name, float start, float end, float duration, float noise)
    {
        int n = (int)(22050 * duration);
        var a = new float[n];
        var random = new System.Random(131);
        float phase = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)n;
            phase += Mathf.Lerp(start, end, t) * Mathf.PI * 2 / 22050;
            a[i] =
                (Mathf.Sin(phase) * (.7f) + ((float)random.NextDouble() * 2 - 1) * noise)
                * Mathf.Pow(1 - t, 2)
                * Mathf.Min(1, t * 30);
        }
        var clip = AudioClip.Create(name, n, 1, 22050, false);
        clip.SetData(a, 0);
        return clip;
    }

    void Sound(AudioClip clip, float volume = 1)
    {
        if (audioSource != null)
            audioSource.PlayOneShot(clip, volume * game.EffectsVolume);
    }

    public Vector3 World(Site site)
    {
        return Planet.body.P + site.local;
    }

    public Vector3 World(Foe foe)
    {
        return Planet.body.P + foe.local;
    }

    public Vector3 Up(Vector3 p)
    {
        return (p - Planet.body.P).normalized;
    }

    public Vector3 GroundPoint(Vector3 p, float clearance = 0)
    {
        Vector3 d = (p - Planet.body.P).normalized;
        Vector3 q =
            Planet.body.P
            + d
                * (
                    (float)Planet.body.radius
                    + PlanetExpedition.Height(d, Planet.body.seed, Planet.body.radius)
                    + clearance
                );
        float alt = ground.Alt(q);
        if (alt < clearance)
            q += d * (clearance - alt);
        return q;
    }

    Vector3 Offset(Vector3 anchor, Vector3 tangent, float x, float z)
    {
        Vector3 up = Up(anchor),
            side = Vector3.Cross(up, tangent).normalized;
        return GroundPoint(anchor + side * x + tangent * z);
    }

    Site AddSite(string kind, Vector3 p)
    {
        Vector3 n = (p - Planet.body.P).normalized;
        var s = new Site
        {
            kind = kind,
            local =
                n
                * (
                    (float)Planet.body.radius
                    + PlanetExpedition.Height(n, Planet.body.seed, Planet.body.radius)
                ),
        };
        Current.sites.Add(s);
        return s;
    }

    // Keep approaches and objective-to-objective walking corridors free of large generated props.
    public bool ReservedApproach(PlanetExpedition.Planet p, Vector3 local, float radius)
    {
        if (
            p != null
            && game.DawnportEnabled
            && (
                DawnportLayout.Reserves(p, local, radius)
                || p.storySite != null && p.storySite.Reserved(local, radius)
            )
        )
            return true;
        if (p == null || !records.TryGetValue(p.key, out var e))
            return false;
        if (Vector3.Distance(local, e.anchor) < 8 + radius)
            return true;
        foreach (var site in e.sites)
        {
            if (DefenseGame.SegmentDistance(local, e.anchor, site.local) < 2.6f + radius)
                return true;
            foreach (var other in e.sites)
                if (
                    site != other
                    && DefenseGame.SegmentDistance(local, site.local, other.local) < 2.6f + radius
                )
                    return true;
        }
        return false;
    }

    public void Sync()
    {
        if (ground.OnFoot)
        {
            var p = ground.Nearest(ground.Focus);
            if (p == null)
                return;
            if (!wasOnFoot || Planet != p)
            {
                Detach();
                Planet = p;
                if (!records.TryGetValue(p.key, out var state))
                {
                    Vector3 landing = ground.Focus - p.body.P;
                    if (
                        game.DawnportEnabled
                        && p.key != "HOME"
                        && p.storySite != null
                        && Vector3.Distance(landing, p.storySite.Center) < 75
                    )
                        landing = p.storySite.Point(new Vector2(91, -39), 1.15f);
                    state = new Expedition
                    {
                        key = p.key,
                        name = p.name,
                        anchor = game.DawnportEnabled
                            ? DawnportLayout.ExpeditionAnchor(p, landing)
                            : landing,
                    };
                    records.Add(p.key, state);
                    Current = state;
                    Vector3 t = ExpeditionHeading(state.anchor);
                    Vector3 anchor = p.body.P + state.anchor;
                    AddSite("RECORDER", Offset(anchor, t, -13, 21));
                    AddSite("SPECIMEN", Offset(anchor, t, 13, 26));
                    AddSite("SPECIMEN", Offset(anchor, t, 29, 13));
                    AddSite("SPECIMEN", Offset(anchor, t, 31, 36));
                    AddSite("RELAY", Offset(anchor, t, 4, 45));
                    AddSite("NEST", Offset(anchor, t, -28, 69));
                }
                else
                    Current = state;
                Current.name = p.name;
                Attach();
                game.GroundNotice(
                    Current.extracted ? "Expedition complete / explore or return to the stars."
                    : Inhabited
                        ? SurfaceEcology.SocietyName(Planet.key)
                            + " / O mission log / take cover from armed patrols"
                    : "DISTRESS BEACON / O mission log / E interact / LMB carbine / Q shockwave"
                );
            }
        }
        else if (wasOnFoot)
        {
            if (Current != null && Current.core && !Current.extracted)
            {
                Current.extracted = true;
                game.GroundReward(1000, 8);
                game.GroundHeal(35);
                game.GroundNotice(
                    "EXPEDITION EXTRACTED / +1000 score / +8 parts / crew resupplied"
                );
            }
            Detach();
            Current = null;
            Planet = null;
        }
        wasOnFoot = ground.OnFoot;
        rifle.gameObject.SetActive(ground.OnFoot && !game.InDawnportSafety);
        if (!ground.OnFoot)
        {
            HoldProgress = 0;
            Prompt = "";
            Journal = false;
        }
    }

    void Attach()
    {
        SurfaceScatter.Current?.Refresh();
        if (Inhabited)
            settlement.Bind(Planet, Current.anchor, game.ShipForward);
        root = new GameObject("EXPEDITION / " + Current.name).transform;
        root.SetParent(Planet.root.transform, false);
        foreach (var s in Current.sites)
        {
            s.view = Inhabited
                ? art.TechnologySite(root, s.kind, SurfaceEcology.For(Planet, 0))
                : art.Site(root, s.kind, SurfaceEcology.Climate(Planet.key));
            s.view.localPosition = s.local;
            s.view.rotation = Quaternion.FromToRotation(Vector3.up, s.local.normalized);
            if (s.done)
                s.view.localScale = Vector3.one * .85f;
        }
        foreach (var f in Current.foes)
            if (!f.dead)
                CreateView(f);
        if (!Current.initialSpawned)
        {
            Current.initialSpawned = true;
            Vector3 anchor = Planet.body.P + Current.anchor;
            Vector3 t = ExpeditionHeading(Current.anchor);
            Spawn(0, Offset(anchor, t, -21, 36));
            Spawn(1, Offset(anchor, t, 31, 49));
        }
    }

    Vector3 ExpeditionHeading(Vector3 anchor)
    {
        Vector3 heading =
            game.DawnportEnabled && DawnportLayout.Near(Planet, anchor, 225)
                ? DawnportLayout.Forward
                : game.ShipForward;
        return PlanetExpedition.SurfaceTangent(anchor.normalized, heading);
    }

    void Detach()
    {
        if (root != null)
            Destroy(root.gameObject);
        root = null;
        grit = null;
        if (Current != null)
            foreach (var f in Current.foes)
            {
                f.view = null;
                f.echo = null;
                f.cast = null;
                f.warning = null;
            }
        foreach (var a in acids)
            if (a.view != null)
                Destroy(a.view.gameObject);
        acids.Clear();
        foreach (var e in effects)
            if (e.line != null)
                Destroy(e.line.gameObject);
        effects.Clear();
        foreach (var p in pickups)
            if (p.view != null)
                Destroy(p.view.gameObject);
        pickups.Clear();
        holding = null;
        HoldProgress = 0;
    }

    public void ResetAll()
    {
        Detach();
        if (settlement != null)
            settlement.Clear();
        records.Clear();
        Current = null;
        Planet = null;
        wasOnFoot = false;
        Ammo = 24;
        ReloadTime = PulseCooldown = cooldown = ActiveTime = 0;
        RifleShots =
            BlockedShots =
            Reloads =
            ProjectilesFired =
            ShotsFired =
            WeakHits =
            NativeSteps =
            Collected =
                0;
        Journal = false;
        ScriptInteract = ScriptFire = false;
        ScriptAim = Vector3.zero;
    }

    public SurfaceEcology.Species Species(Foe foe)
    {
        return SurfaceEcology.For(Planet, foe.kind);
    }

    // Resolve the same native boulder clearance as a crew body before creating a creature view.
    public Vector3 CreaturePoint(Vector3 p)
    {
        Vector3 q = GroundPoint(p, 1.15f);
        for (int i = 0; i < 6; i++)
        {
            if (SurfaceScatter.Current != null)
                q = SurfaceScatter.Current.Clearance(q, 1.15f);
            q = GroundPoint(q, 1.15f);
        }
        return q;
    }

    public Foe Spawn(int kind, Vector3 p, bool relayTarget = false)
    {
        if (Current == null || kind < 0 || kind > 2 || LiveCount >= 10 || Current.foes.Count >= 20)
            return null;
        var f = new Foe
        {
            kind = kind,
            maxHp = SurfaceEcology.For(Planet, kind).health,
            relayTarget = relayTarget,
            cooldown = 1.5f + (sequence++ % 4) * .4f,
        };
        f.hp = f.maxHp;
        f.local = CreaturePoint(p) - Planet.body.P;
        f.maxHp *= game.ThreatHealth;
        f.hp = f.maxHp;
        Current.foes.Add(f);
        if (root != null)
            CreateView(f);
        return f;
    }

    internal float HuntSize(Foe f)
    {
        if (f.dragon != null)
            return Species(f).biome switch
            {
                SurfaceEcology.Biome.Arid => game.RealmBattle ? 5.45f : 3.85f,
                SurfaceEcology.Biome.Frozen => game.RealmBattle ? 5.12f : 3.65f,
                _ => game.RealmBattle ? 4.74f : 3.42f,
            };
        if (Species(f).humanoid)
            return 1;
        if (f.kind == 2)
            return Species(f).biome switch
            {
                SurfaceEcology.Biome.Arid => game.ArenaBattle ? 6.83f : 4.35f,
                SurfaceEcology.Biome.Frozen => game.ArenaBattle ? 6.55f : 4.24f,
                _ => game.ArenaBattle ? 6.15f : 4.05f,
            };
        return game.ArenaBattle ? (f.kind == 0 ? 1.74f : 1.59f) : 1.21f;
    }

    internal Vector3 Thorax(Foe f)
    {
        Vector3 at = World(f);
        return at + Up(at) * ((HuntSize(f) - 1) * 1.08f);
    }

    void CreateView(Foe f)
    {
        EquipDragon(f);
        f.view = art.Creature(root, Species(f), f.dragon != null, f.glider);
        if (f.dragon != null || f.glider)
            f.view.AdaptToNest((int)Planet.body.seed);
        f.view.root.name = CreatureName(f);
        if (f.kind == 1 && f.attacking && !Species(f).humanoid && !f.relayTarget)
            f.mark = ground.Focus - Planet.body.P;
        if (f.kind == 2 && !Species(f).humanoid)
        {
            f.cast = f.view.cast = new HuntStrike(Species(f).biome, f.dragon != null);
            f.omen = 0;
        }
        if (game.ArenaBattle && !Species(f).humanoid)
        {
            var site = Planet.storySite;
            f.view.SetHabitat(
                site.Rotation * RiftBasin.LocalSun((int)Species(f).biome),
                (int)Species(f).biome
            );
        }
        f.view.instinct = Mathf.Repeat(
            (Planet.story?.Seed ?? 0) % 97 * 0.0103f + f.kind * 0.12f + f.maxHp * 0.0007f,
            1
        );
        float size = HuntSize(f);
        float sole = Species(f).humanoid ? .005f : .061f * size;
        var floor = game.PawSurface;
        f.view.floor = floor;
        f.view.Contact = floor == null ? p => GroundPoint(p, sole) : p => floor.Footing(p, sole);
        f.view.root.localScale = Vector3.one * size;
        f.view.root.position = Thorax(f);
        f.warning = NewLine("Alien attack telegraph", new Color(1, .22f, .05f), .06f);
        f.warning.transform.SetParent(f.view.root, false);
        f.warning.loop = true;
        f.warning.positionCount = 36;
        f.warning.enabled = false;
    }

    LineRenderer NewLine(string name, Color c, float width)
    {
        var l = new GameObject(name).AddComponent<LineRenderer>();
        l.sharedMaterial = art.BeamMaterial(c);
        l.startColor = l.endColor = c;
        l.widthMultiplier = width;
        l.numCapVertices = 3;
        l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return l;
    }

    void Beam(Vector3 a, Vector3 b, Color c, float width = .055f, float life = .12f)
    {
        if (effects.Count >= 20)
        {
            Destroy(effects[0].line.gameObject);
            effects.RemoveAt(0);
        }
        var l = NewLine("Carbine / fading energy trace", c, width);
        l.positionCount = 2;
        l.SetPositions(new[] { a, b });
        effects.Add(
            new Effect
            {
                line = l,
                life = life,
                total = life,
            }
        );
    }

    public void Shift(Vector3 delta)
    {
        if (Current != null)
            foreach (var f in Current.foes)
            {
                if (f.view != null)
                    f.view.Shift(delta);
                if (f.warning != null)
                {
                    var p = new Vector3[f.warning.positionCount];
                    f.warning.GetPositions(p);
                    for (int i = 0; i < p.Length; i++)
                        p[i] -= delta;
                    f.warning.SetPositions(p);
                }
            }
        foreach (var a in acids)
        {
            a.state.x -= delta.x;
            a.state.y -= delta.y;
            a.state.z -= delta.z;
            if (a.view != null)
                a.view.position -= delta;
        }
        foreach (var e in effects)
        {
            var points = new Vector3[e.line.positionCount];
            e.line.GetPositions(points);
            for (int i = 0; i < points.Length; i++)
                points[i] -= delta;
            e.line.SetPositions(points);
        }
    }

    public void Tick(float dt, bool active)
    {
        Sync();
        if (Current == null)
            return;
        var eye = camera.transform.position;
        float lens = Mathf.Tan(camera.fieldOfView * .5f * Mathf.Deg2Rad) * 1.732f;
        foreach (var f in Current.foes)
            f.view?.SelectDetail(eye, lens);
        // Visuals follow aim even during pause; all encounter and weapon timers use gameplay time.
        Vector3 up = Up(ground.Focus);
        Vector3 aim =
            Scripted && ScriptAim.sqrMagnitude > .1f
                ? (ScriptAim - camera.transform.position).normalized
                : camera.transform.forward;
        bool armed = !game.InDawnportSafety;
        ground.CombatPose(
            armed,
            ReloadTime,
            HoldProgress > 0,
            armed ? aim : Vector3.zero,
            armed && (Scripted ? ScriptFire : game.CrewFire || game.CrewAim)
        );
        if (ground.Motion == null)
        {
            rifle.position =
                ground.Focus + up * .16f + Vector3.Cross(up, aim).normalized * .43f + aim * .38f;
            rifle.rotation = Quaternion.LookRotation(aim, up);
            rifle.position -= aim * recoil * .09f;
        }
        if (!active)
            return;
        ActiveTime += dt;
        cooldown = Mathf.Max(0, cooldown - dt);
        hitMark = Mathf.Max(0, hitMark - dt);
        recoil = Mathf.Max(0, recoil - dt * 9);
        PulseCooldown = Mathf.Max(0, PulseCooldown - dt);
        pulseVisual = Mathf.Max(0, pulseVisual - dt);
        if (ReloadTime > 0)
        {
            ReloadTime = Mathf.Max(0, ReloadTime - dt);
            if (ReloadTime == 0)
                Ammo = 24;
        }
        if (armed && !Scripted)
        {
            if (game.CrewReload)
                Reload();
            if (game.CrewPulse)
                Pulse();
            if (!game.GroundFireBlocked && game.CrewFire)
                Shoot(camera.transform.position, camera.transform.forward);
        }
        else if (armed && ScriptFire)
            Shoot(camera.transform.position, aim);
        Interact(
            armed && !game.StoryUsesInteract && (Scripted ? ScriptInteract : game.CrewInteract),
            dt
        );
        for (int i = effects.Count - 1; i >= 0; i--)
        {
            var e = effects[i];
            e.life -= dt;
            e.line.widthMultiplier = .055f * Mathf.Max(0, e.life / e.total);
            if (e.life <= 0)
            {
                Destroy(e.line.gameObject);
                effects.RemoveAt(i);
            }
        }
    }

    public Transform Weapon
    {
        get { return rifle; }
    }

    public void LatePose() { /* The manually evaluated performance graph owns the final weapon pose. */
    }

    public void Reload()
    {
        if (ReloadTime > 0 || Ammo == 24)
            return;
        ReloadTime = 1.45f;
        game.GroundNotice("RELOADING / 1.45s");
    }

    public void Resupply()
    {
        Ammo = 24;
        ReloadTime = 0;
    }

    public float RayLimit(Vector3 origin, Vector3 direction, float length)
    {
        direction.Normalize();
        for (float d = .4f; d < length; d += .45f)
            if (ground.Alt(origin + direction * d) < .08f)
                return Mathf.Max(0, d - .45f);
        return length;
    }

    public bool Shoot(Vector3 origin, Vector3 direction)
    {
        if (Current == null || cooldown > 0 || ReloadTime > 0)
            return false;
        if (Ammo == 0)
        {
            Reload();
            return false;
        }
        Ammo--;
        ShotsFired++;
        cooldown = .145f;
        recoil = 1;
        ground.Recoil();
        Sound(laserClip);
        direction = game.AssistedAim(origin, direction, true);
        direction.Normalize();
        float length = RayLimit(origin, direction, 100),
            near = length;
        Foe target = null;
        bool weak = false;
        foreach (var f in Current.foes)
        {
            if (f.dead)
                continue;
            if (Species(f).humanoid)
            {
                if (HumanRayHit(f, origin, direction, near, out float hit, out bool head))
                {
                    near = hit;
                    target = f;
                    weak = head;
                }
                continue;
            }
            Vector3 center = Thorax(f) + Up(World(f)) * .12f,
                offset = center - origin;
            float t = Vector3.Dot(offset, direction),
                radius = Species(f).humanoid ? .65f : HuntSize(f) * 1.05f;
            if (t <= 0 || t >= near || Vector3.Cross(offset, direction).magnitude > radius)
                continue;
            near = t;
            target = f;
            weak =
                Vector3.Dot(origin - center, f.view != null ? f.view.root.forward : -direction)
                    > .05f
                && Vector3.Dot(origin + direction * t - center, Up(center)) > .12f;
        }
        Vector3 end = origin + direction * near;
        Vector3 muzzle = rifle.position + direction * .8f;
        Vector3 barrelRay = end - muzzle;
        float cover = RayLimit(muzzle, barrelRay.normalized, barrelRay.magnitude);
        if (cover < barrelRay.magnitude - .55f)
        {
            end = muzzle + barrelRay.normalized * cover;
            target = null;
        }
        Beam(muzzle, end, new Color(.25f, 1, 1));
        if (target != null)
        {
            float damage = target.kind == 2 ? 21 : 28;
            if (weak)
            {
                damage *= 1.6f;
                WeakHits++;
            }
            Damage(target, damage, weak);
            hitMark = .18f;
            Sound(hitClip, .8f);
        }
        return true;
    }

    public void Damage(
        Foe f,
        float amount,
        bool headshot = false,
        Vector3? contact = null,
        Vector3 incoming = default
    )
    {
        if (f.dead)
            return;
        f.hp = Mathf.Max(0, f.hp - amount);
        f.hurt = .18f;
        if (!Species(f).humanoid)
            f.view?.Flinch(amount, headshot, incoming);
        if (!Species(f).humanoid)
        {
            var point = contact ?? World(f);
            game.Plasma.Emit(
                f.hp <= 0 ? RiftEffects.Shape.Break : RiftEffects.Shape.Impact,
                point,
                point,
                Up(point),
                Strain(Species(f)),
                f.hp <= 0 ? 2.7f : .54f,
                .34f
            );
        }
        if (Species(f).humanoid && f.view != null)
            f.view.humanoid.Hit(headshot);
        if (Species(f).humanoid)
            f.stun = Mathf.Max(f.stun, .10f);
        if (f.hp > 0)
            return;
        f.dead = true;
        f.cast?.Cancel();
        if (f.cast != null)
            CallBeast(f, true);
        Current.kills++;
        if (!f.rewarded)
        {
            f.rewarded = true;
            game.GroundReward(f.kind == 2 ? 500 : 75, f.kind == 2 ? 4 : 1);
            Drop(f.dragon == null && !f.glider ? World(f) : GroundPoint(World(f), 1.15f));
        }
        if (f.kind == 2)
            game.GroundNotice(
                CreatureName(f)
                    + (
                        Inhabited
                            ? " DEFEATED / recover the command cipher"
                            : " DEFEATED / recover the brood core at the nest"
                    )
            );
    }

    void Drop(Vector3 p)
    {
        if (pickups.Count >= 12)
            return;
        var t = art.FieldMedgel(root, Up(p));
        Vector3 local = GroundPoint(p, .5f) - Planet.body.P;
        t.localPosition = local;
        pickups.Add(new Pickup { local = local, view = t });
    }

    public void Pulse()
    {
        if (Current == null || PulseCooldown > 0)
            return;
        PulseCooldown = 8;
        pulseVisual = .5f;
        Sound(pulseClip);
        game.Plasma.Emit(
            RiftEffects.Shape.Rift,
            ground.Focus,
            ground.Focus,
            Up(ground.Focus),
            RiftEffects.Cyan,
            8,
            .53f
        );
        foreach (var f in Current.foes)
            if (!f.dead && Vector3.Distance(World(f), ground.Focus) < 9)
            {
                Damage(f, f.kind == 2 ? 35 : 44);
                f.omen = f.surge = 0;
                f.stun = 2;
                f.attacking = false;
                f.windup = 0;
                f.burst = 0;
            }
        Vector3 up = Up(ground.Focus),
            t = PlanetExpedition.SurfaceTangent(up, Vector3.forward),
            s = Vector3.Cross(up, t);
        var l = NewLine("Suit shockwave", new Color(.1f, .9f, 1), .12f);
        l.loop = true;
        l.positionCount = 64;
        for (int i = 0; i < 64; i++)
        {
            float a = i * Mathf.PI / 32;
            l.SetPosition(i, ground.Focus + up * .1f + (t * Mathf.Cos(a) + s * Mathf.Sin(a)) * 8);
        }
        effects.Add(
            new Effect
            {
                line = l,
                life = .45f,
                total = .45f,
            }
        );
        game.GroundNotice("SHOCKWAVE / nearby creatures stunned / 8s recharge");
    }

    public Site Objective
    {
        get
        {
            if (Current == null)
                return null;
            if (!Current.recorder)
                return Current.sites[0];
            if (Current.scans < 3)
            {
                Site best = null;
                float d = float.MaxValue;
                foreach (var s in Current.sites)
                    if (s.kind == "SPECIMEN" && !s.done)
                    {
                        float n = (World(s) - ground.Focus).sqrMagnitude;
                        if (n < d)
                        {
                            d = n;
                            best = s;
                        }
                    }
                return best;
            }
            if (!Current.relay)
                return Current.sites[4];
            if (!Current.core)
                return Current.sites[5];
            return null;
        }
    }

    bool CanUse(Site s, out string reason)
    {
        reason = "";
        if (s.done)
        {
            reason = "DATA SECURED";
            return false;
        }
        if (s.kind == "SPECIMEN" && !Current.recorder)
        {
            reason = (
                Inhabited ? "Recover the security log first" : "Recover the flight recorder first"
            );
            return false;
        }
        if (s.kind == "RELAY" && (!Current.recorder || Current.scans < 3))
        {
            reason = (
                Inhabited
                    ? "Relay locked / recover security log and decrypt 3 archives"
                    : "Relay locked / recover recorder and scan 3 specimens"
            );
            return false;
        }
        if (s.kind == "RELAY" && Current.defending)
        {
            reason = "DEFEND RELAY / stay within 24m";
            return false;
        }
        if (s.kind == "NEST")
        {
            if (!Current.relay)
            {
                reason = (
                    Inhabited
                        ? "Command server sealed / complete relay uplink"
                        : "Nest sealed / complete relay uplink"
                );
                return false;
            }
            foreach (var f in Current.foes)
                if (f.kind == 2 && !f.dead)
                {
                    reason = "Defeat the " + SurfaceEcology.For(Planet, 2).name;
                    return false;
                }
            if (!Current.bossSpawned)
            {
                reason = (
                    Inhabited
                        ? "Approach command / armed commander detected"
                        : "Approach the nest / Warden detected"
                );
                return false;
            }
        }
        return true;
    }

    public void Interact(bool held, float dt)
    {
        Prompt = "";
        Site nearest = null;
        float distance = 4.4f;
        foreach (var s in Current.sites)
        {
            float d = Vector3.Distance(ground.Focus, World(s) + Up(World(s)) * .8f);
            if (d < distance)
            {
                nearest = s;
                distance = d;
            }
        }
        if (nearest == null)
        {
            holding = null;
            HoldProgress = 0;
            return;
        }
        bool usable = CanUse(nearest, out string reason);
        Prompt = usable
            ? "HOLD E / "
                + (
                    nearest.kind == "SPECIMEN" ? (Inhabited ? "DECRYPT ARCHIVE" : "SCAN SPECIMEN")
                    : nearest.kind == "RECORDER"
                        ? (Inhabited ? "RECOVER SECURITY LOG" : "RECOVER FLIGHT RECORDER")
                    : nearest.kind == "RELAY" ? "RESTART & DEFEND RELAY"
                    : Inhabited ? "RECOVER COMMAND CIPHER"
                    : "RECOVER BROOD CORE"
                )
            : reason;
        Vector3 target = World(nearest) + Up(World(nearest)) * .9f;
        bool visible =
            RayLimit(
                ground.Focus + Up(ground.Focus) * .45f,
                (target - ground.Focus).normalized,
                distance
            )
            >= distance - .9f;
        if (!usable || !held || !visible)
        {
            holding = null;
            HoldProgress = 0;
            return;
        }
        if (holding != nearest)
        {
            holding = nearest;
            HoldProgress = 0;
        }
        HoldProgress += dt / (nearest.kind == "SPECIMEN" ? 1.8f : 1.3f);
        if (HoldProgress < 1)
            return;
        HoldProgress = 0;
        holding = null;
        if (nearest.kind == "RELAY")
        {
            Current.defending = true;
            Current.defense = 0;
            Current.wave = 0;
            Current.relayHealth = 100;
            game.GroundNotice("UPLINK STARTED / defend the relay for 24 seconds");
            return;
        }
        nearest.done = true;
        if (nearest.kind == "RECORDER")
        {
            Current.recorder = true;
            game.GroundReward(250, 2);
            game.GroundNotice(
                (
                    Inhabited
                        ? "SECURITY LOG SECURED / +250 / decrypt three research archives"
                        : "FLIGHT RECORDER SECURED / +250 / scan three alien specimens"
                )
            );
        }
        else if (nearest.kind == "SPECIMEN")
        {
            Current.scans++;
            game.GroundReward(150, 1);
            game.GroundNotice(
                (Inhabited ? "ARCHIVE " : "SPECIMEN ") + Current.scans + " / 3 SECURED / +150"
            );
        }
        else
        {
            Current.core = true;
            game.GroundReward(400, 3);
            game.GroundNotice(
                (
                    Inhabited
                        ? "COMMAND CIPHER SECURED / return to your ship and press J to extract"
                        : "BROOD CORE SECURED / return to your ship and press J to extract"
                )
            );
        }
        Sound(pulseClip, .45f);
    }

    public void Step(float dt)
    {
        if (Current == null || !ground.OnFoot || game.InDawnportSafety)
            return;
        Current.age += dt;
        var relay = Current.sites[4];
        if (
            Current.relay
            && !Current.bossSpawned
            && Vector3.Distance(ground.Focus, World(Current.sites[5])) < 32
        )
        {
            var boss = Spawn(
                2,
                World(Current.sites[5])
                    + PlanetExpedition.SurfaceTangent(Up(ground.Focus), game.ShipForward) * 4
            );
            if (boss != null)
            {
                Current.bossSpawned = true;
                game.GroundNotice(
                    CreatureName(boss)
                        + (
                            Inhabited
                                ? " / armored security commander / use cover and Q pulse"
                                : " / exposed organs take extra damage / Q staggers nearby foes"
                        )
                );
                Sound(alertClip);
            }
        }
        if (Current.defending)
        {
            if (Current.relayHealth <= 0)
            {
                Current.defending = false;
                game.GroundNotice("UPLINK LOST / clear the hostiles, hold E at the relay to retry");
            }
            else if (Vector3.Distance(ground.Focus, World(relay)) < 24)
            {
                Current.defense += dt;
                if (Current.wave < game.RelayWaves && Current.defense >= Current.wave * 8)
                {
                    int wave = Current.wave++;
                    Vector3 t = PlanetExpedition.SurfaceTangent(Up(World(relay)), game.ShipForward);
                    Spawn(wave == 1 ? 1 : 0, Offset(World(relay), t, -14 - wave * 2, 13), true);
                    Spawn(wave == 2 ? 1 : 0, Offset(World(relay), t, 15, -12 - wave), true);
                    Sound(alertClip, .6f);
                }
                if (Current.defense >= game.RelayDuration)
                {
                    Current.defending = false;
                    Current.relay = true;
                    relay.done = true;
                    game.GroundReward(400, 3);
                    game.GroundHeal(25);
                    game.GroundNotice(
                        (
                            Inhabited
                                ? "RELAY ONLINE / +400 / command server located"
                                : "RELAY ONLINE / +400 / suit repaired / Warden nest located"
                        )
                    );
                }
            }
        }
        // Ambient patrols are finite: an expedition is clearable, including when revisited.
        for (int i = Current.foes.Count - 1; i >= 0; i--)
        {
            var f = Current.foes[i];
            if (f.dead)
            {
                f.deadAge += dt;
                if (f.view != null)
                {
                    if (f.dragon != null || f.glider)
                        SettleDragon(f, dt);
                    f.view.Animate(Current.age, 0, 0, 0, true);
                    if (f.deadAge > 5)
                    {
                        Destroy(f.view.root.gameObject);
                        f.view = null;
                    }
                }
                if (f.deadAge > 5)
                    Current.foes.RemoveAt(i);
                continue;
            }
            var species = Species(f);
            Vector3 p = World(f),
                up = Up(p);
            f.hurt = Mathf.Max(0, f.hurt - dt);
            f.stun = Mathf.Max(0, f.stun - dt);
            f.cooldown -= dt;
            f.nextOmen = Mathf.Max(0, f.nextOmen - dt);
            Vector3 target = ground.Focus;
            if (f.cast != null)
            {
                f.cast.releaseAge += dt;
                if (f.stun > 0 || (f.cast.armed && f.omen <= 0))
                    f.cast.Cancel();
                else if (f.cast.Travelling)
                    AdvanceSweep(f, up);
            }
            if (f.echo != null)
                AdvanceEcho(f, dt);
            if (f.dead)
                continue;
            if (f.dragon != null && f.view != null)
            {
                DragonStep(f, target, dt);
                continue;
            }
            if (f.glider && f.view != null)
            {
                SentryStep(f, target, dt);
                continue;
            }
            bool relayAttack = f.relayTarget && Current.defending;
            if (relayAttack)
                target = World(relay) + up * 1.15f;
            Vector3 d = Vector3.ProjectOnPlane(target - p, up);
            float range = d.magnitude;
            float attackRange =
                f.kind == 2 && !species.humanoid
                    ? Mathf.Max(species.range, HuntSize(f) * 1.61f)
                    : species.range;
            bool awakened = Current.age > 6 && (range < 46 || relayAttack || f.kind == 2);
            Vector3 desired = Vector3.zero;
            bool screening = false;
            if (species.humanoid)
            {
                desired = SoldierStep(f, p, target, up, d, range, awakened, dt, i);
            }
            else if (awakened && CoverFlank(f, species, p, up, range, ref desired))
            {
                screening = true;
                // The escort cuts off a side escape instead of occupying the bill's landing point.
            }
            else if (awakened && PredatorStep(f, species, p, up, range, dt, ref desired))
            {
                // The marked strike owns locomotion until the lunge finishes.
            }
            else if (awakened && f.stun <= 0)
            {
                if (f.attacking)
                {
                    f.windup -= dt;
                    if (f.windup <= 0)
                    {
                        f.attacking = false;
                        if (f.view != null)
                            f.view.Strike();
                        f.cooldown = species.cooldown;
                        if (f.kind == 1)
                        {
                            var mouth = f.view != null ? f.view.Mouth : p + up * .55f;
                            if (relayAttack)
                                AcidShot(mouth, target, species);
                            else
                                Volley(mouth, f.mark + Planet.body.P, up, species, false);
                            game.Plasma.Emit(
                                RiftEffects.Shape.Corona,
                                mouth,
                                mouth,
                                up,
                                Strain(species),
                                .74f,
                                .36f
                            );
                        }
                        else if (range < attackRange + .6f)
                        {
                            game.Plasma.Emit(
                                RiftEffects.Shape.Rift,
                                p + d * .62f,
                                p,
                                up,
                                Strain(species),
                                attackRange * .62f,
                                .38f
                            );
                            if (relayAttack)
                                Current.relayHealth -= f.kind == 2 ? 22 : 12;
                            else
                                game.GroundDamage(species.damage);
                        }
                    }
                }
                else if (range < attackRange && f.cooldown <= 0)
                {
                    f.attacking = true;
                    f.windup = species.windup;
                    if (f.kind == 1 && !relayAttack)
                        f.mark = target - Planet.body.P;
                }
                else if (range > attackRange * .8f)
                {
                    desired =
                        d.normalized
                        * species.speed
                        * (f.kind == 2 && f.hp < f.maxHp * .4f ? 1.25f : 1);
                }
            }
            if (
                !species.humanoid
                && !screening
                && awakened
                && !f.attacking
                && f.stun <= 0
                && f.omen <= 0
                && f.surge <= 0
            )
            {
                if (f.kind == 1 && range < 10)
                    desired = -d.normalized * species.speed;
                else if (
                    f.kind == 0
                    && species.biome == SurfaceEcology.Biome.Temperate
                    && range > 5
                )
                    desired =
                        (
                            desired
                            + Vector3.Cross(up, d.normalized)
                                * Mathf.Sin(Current.age * .6f + i)
                                * 1.2f
                        ).normalized * species.speed;
                else if (
                    f.kind == 0
                    && species.biome == SurfaceEcology.Biome.Arid
                    && range > 6
                    && range < 18
                    && f.cooldown <= 0
                )
                    desired = d.normalized * species.speed * 1.65f;
            }
            // Local obstacle steering uses the same collision height as the player's boots.
            if (desired.sqrMagnitude > .1f)
            {
                Vector3 ahead = p + desired.normalized * 1.7f;
                if (ground.Alt(ahead) < .55f)
                {
                    Vector3 side = Vector3.Cross(up, desired).normalized;
                    desired =
                        (desired.normalized + side * ((i % 2 == 0) ? 1.8f : -1.8f)).normalized
                        * desired.magnitude;
                }
            }
            Vector3 force =
                Vector3.ClampMagnitude((desired - Vector3.ProjectOnPlane(f.velocity, up)) * 6, 16)
                - up * 2;
            var state = new OrbitDemo.State
            {
                x = p.x,
                y = p.y,
                z = p.z,
                vx = f.velocity.x,
                vy = f.velocity.y,
                vz = f.velocity.z,
            };
            PlanetExpedition.StepMode(ref state, force, dt, 2);
            NativeSteps++;
            f.local = DefenseGame.Pos(state) - Planet.body.P;
            f.velocity = DefenseGame.Vel(state);
            if (f.skid > 0)
            {
                f.skid -= dt;
                game.SkidContact(f, p, World(f));
                if (f.dead)
                    continue;
            }
            if (f.view != null)
            {
                f.view.root.position = Thorax(f);
                if (d.sqrMagnitude > .01f)
                    f.view.root.rotation = Quaternion.Slerp(
                        f.view.root.rotation,
                        Quaternion.LookRotation(
                            f.cast?.armed == true ? f.cast.forward : d.normalized,
                            up
                        ),
                        dt * (f.kind == 2 && !species.humanoid ? 3.8f : 7)
                    );
                f.view.Aim(target);
                f.view.travel = f.velocity;
                f.view.bound = f.anticipation?.Bound ?? 0;
                if (f.view.humanoid != null)
                    f.view.humanoid.velocity = f.velocity;
                f.view.Animate(
                    Current.age,
                    Vector3.ProjectOnPlane(f.velocity, up).magnitude,
                    f.omen > 0
                            ? (
                                f.cast != null
                                    ? f.cast.Windup
                                    : 1 - f.omen / WarningSpan(f, species)
                            )
                        : f.attacking ? 1 - f.windup / species.windup
                        : 0,
                    f.hurt,
                    false
                );
                if (f.kind == 2 && !species.humanoid)
                    Footfall(f, false);
                f.warning.enabled = f.attacking;
                if (f.attacking && species.humanoid)
                {
                    f.warning.loop = false;
                    f.warning.positionCount = 2;
                    f.warning.SetPosition(0, SoldierMuzzle(f));
                    f.warning.SetPosition(1, target + up * .12f);
                }
                else if (f.attacking)
                {
                    var warningCenter = f.kind == 1 && !relayAttack ? f.mark + Planet.body.P : p;
                    float radius =
                        f.kind == 1
                            ? (species.biome == SurfaceEcology.Biome.Arid ? 3.2f : 1.5f)
                            : attackRange;
                    Vector3 t = PlanetExpedition.SurfaceTangent(up, Vector3.forward),
                        side = Vector3.Cross(up, t);
                    for (int j = 0; j < 36; j++)
                    {
                        float a = j * Mathf.PI / 18;
                        f.warning.SetPosition(
                            j,
                            GroundPoint(
                                warningCenter + (t * Mathf.Cos(a) + side * Mathf.Sin(a)) * radius,
                                .12f
                            )
                        );
                    }
                }
            }
        }
        for (int i = acids.Count - 1; i >= 0; i--)
        {
            var a = acids[i];
            Vector3 before = DefenseGame.Pos(a.state);
            PlanetExpedition.StepMode(ref a.state, Vector3.zero, dt, 1);
            a.age += dt;
            Vector3 p = DefenseGame.Pos(a.state);
            a.view.position = p;
            bool hit = DefenseGame.SegmentDistance(ground.Focus, before, p) < .7f;
            if (hit)
                game.GroundDamage(a.damage);
            bool tower =
                Current.defending
                && DefenseGame.SegmentDistance(World(relay) + Up(World(relay)), before, p) < 1.5f;
            if (tower)
                Current.relayHealth -= 9;
            if (hit || tower || a.age > 5 || a.state.captured != 0)
            {
                Destroy(a.view.gameObject);
                acids.RemoveAt(i);
            }
        }
        for (int i = pickups.Count - 1; i >= 0; i--)
        {
            var p = pickups[i];
            p.age += dt;
            p.view.localPosition =
                p.local + Up(Planet.body.P + p.local) * Mathf.Sin(Current.age * 3) * .1f;
            p.view.Rotate(0, 0, dt * 38);
            if (Vector3.Distance(ground.Focus, Planet.body.P + p.local) < 2.8f)
            {
                game.GroundHeal(18);
                Collected++;
                Destroy(p.view.gameObject);
                pickups.RemoveAt(i);
            }
            else if (p.age > 90)
            {
                Destroy(p.view.gameObject);
                pickups.RemoveAt(i);
            }
        }
    }

    void AcidShot(Vector3 p, Vector3 target, SurfaceEcology.Species species)
    {
        if (acids.Count >= 24)
            return;
        ProjectilesFired++;
        float speed =
            species.biome == SurfaceEcology.Biome.Arid ? 16
            : species.biome == SurfaceEcology.Biome.Frozen ? 10
            : 12;
        Vector3 v = (target + Up(target) * .3f - p).normalized * speed + Up(p) * 1.3f;
        var t = art.Piece(
            species.name + " / native ballistic projectile",
            root,
            PrimitiveType.Sphere,
            Vector3.zero,
            Vector3.one * (species.biome == SurfaceEcology.Biome.Frozen ? .36f : .25f),
            art.BeamMaterial(species.organ)
        );
        t.position = p;
        acids.Add(
            new Acid
            {
                view = t,
                damage = species.damage,
                state = new OrbitDemo.State
                {
                    x = p.x,
                    y = p.y,
                    z = p.z,
                    vx = v.x,
                    vy = v.y,
                    vz = v.z,
                },
            }
        );
    }

    void Styles()
    {
        if (small != null)
            return;
        small = new GUIStyle(GUI.skin.label)
        {
            fontSize = 17,
            normal = { textColor = new Color(.7f, .84f, .85f) },
        };
        normal = new GUIStyle(small) { fontSize = 21 };
        heading = new GUIStyle(normal) { fontSize = 30, fontStyle = FontStyle.Bold };
    }

    void Box(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }

    void Text(float x, float y, string s, GUIStyle style = null)
    {
        GUI.Label(new Rect(x, y, 740, 50), game.ControlHints(s), style ?? small);
    }

    internal string TaskLine(int n)
    {
        if (Current == null)
            return "";
        return n == 0
                ? (Inhabited ? "01  SECURITY LOG  /  " : "01  RECORDER  /  ")
                    + (
                        Current.recorder ? "SECURED"
                        : Inhabited ? "recover at terminal"
                        : "recover at the wreck"
                    )
            : n == 1
                ? (Inhabited ? "02  ARCHIVES  /  " : "02  BIOLOGY  /  ")
                    + Current.scans
                    + (Inhabited ? " of 3 decrypted" : " of 3 specimens scanned")
            : n == 2
                ? "03  RELAY  /  "
                    + (
                        Current.relay ? "ONLINE"
                        : Current.defending
                            ? Current.defense.ToString("F0")
                                + " / "
                                + game.RelayDuration.ToString("F0")
                                + "s • relay "
                                + Mathf.CeilToInt(Current.relayHealth)
                                + "%"
                        : "restart and defend"
                    )
            : (Inhabited ? "04  COMMAND  /  " : "04  WARDEN  /  ")
                + (
                    Current.core ? "CORE SECURED"
                    : Inhabited ? "commander + cipher"
                    : "guardian + brood core"
                );
    }

    public void Draw(bool overlay)
    {
        if (Current == null || !ground.OnFoot)
            return;
        Styles();
        if (Journal)
        {
            Box(new Rect(290, 180, 1020, 630), new Color(.015f, .035f, .055f, .98f));
            Text(330, 210, "EXPEDITION / " + Current.name, heading);
            Text(330, 268, SurfaceEcology.SocietyName(Planet.key), normal);
            Text(
                335,
                302,
                SurfaceEcology.For(Planet, 0).name
                    + " / "
                    + SurfaceEcology.For(Planet, 1).name
                    + " / "
                    + SurfaceEcology.For(Planet, 2).name
            );
            for (int i = 0; i < 4; i++)
                Text(335, 350 + i * 62, TaskLine(i), normal);
            Text(
                335,
                620,
                Current.core
                    ? "EXTRACT / return within 6m of your ship and press J"
                    : (
                        Inhabited
                            ? "Hold E near terminals. Decrypt all three archives to unlock the relay."
                            : "Hold E near a site. The relay unlocks after all three specimen scans."
                    )
            );
            Text(335, 654, SurfaceEcology.For(Planet, 0).tactic);
            Text(335, 688, SurfaceEcology.For(Planet, 1).tactic);
            Text(
                335,
                722,
                (
                    Inhabited
                        ? "Amber aim lines warn of gunfire. Cover blocks bullets. Q interrupts a burst."
                        : "Exposed organs take extra damage. Rings warn of attacks. Q staggers nearby foes."
                )
            );
            Text(
                335,
                755,
                "O / Esc closes • Boarding suspends encounters • R on the death screen starts a new run"
            );
            return;
        }
        if (overlay)
            return;
        Box(new Rect(42, 145, 455, 180), new Color(.012f, 0.03f, .05f, .87f));
        Text(
            59,
            159,
            (
                Inhabited
                    ? "OCCUPIED SETTLEMENT"
                    : SurfaceEcology.Climate(Planet.key).ToString().ToUpperInvariant()
                        + " EXPEDITION"
            ),
            normal
        );
        for (int i = 0; i < 4; i++)
            Text(60, 196 + i * 29, TaskLine(i));
        var site = Objective;
        if (site != null)
            Mark(
                World(site) + Up(World(site)) * 2,
                site.kind + (site.kind == "SPECIMEN" ? " / " + Current.scans + " OF 3" : ""),
                new Color(.2f, 1, .9f)
            );
        else
            Mark(game.GroundShipPosition, "EXTRACT / YOUR SHIP / J", new Color(.3f, 1, .7f));
        foreach (var f in Current.foes)
            if (!f.dead && f.view != null && Vector3.Distance(World(f), ground.Focus) < 65)
            {
                Vector3 p = camera.WorldToScreenPoint(
                    World(f) + Up(World(f)) * (f.kind == 2 ? 3.6f : 1.4f)
                );
                if (p.z <= 0)
                    continue;
                float x = p.x / Screen.width * 1600,
                    y = 1000 - p.y / Screen.height * 1000;
                if (x < 50 || x > 1550 || y < 125 || y > 805)
                    continue;
                float w = f.kind == 2 ? 260 : 90;
                Box(new Rect(x - w / 2, y, w, 5), new Color(.1f, .08f, .1f, .8f));
                Box(
                    new Rect(x - w / 2, y, w * f.hp / f.maxHp, 5),
                    f.kind == 2 ? new Color(1, .46f, .16f) : new Color(.8f, .15f, .31f)
                );
                if (f.kind == 2 || Vector3.Distance(World(f), ground.Focus) < 28)
                    GUI.Label(new Rect(x - 140, y - 31, 320, 30), CreatureName(f), small);
            }
        Color cross = hitMark > 0 ? new Color(1, .5f, .12f) : new Color(.55f, 1, 1, .85f);
        float gap = 6 + recoil * 5;
        Box(new Rect(800 - gap - 12, 499, 12, 2), cross);
        Box(new Rect(800 + gap, 499, 12, 2), cross);
        Box(new Rect(799, 500 - gap - 12, 2, 12), cross);
        Box(new Rect(799, 500 + gap, 2, 12), cross);
        if (hitMark > 0)
        {
            Text(826, 510, "HIT", small);
        }
        Box(new Rect(680, 803, 420, 74), new Color(.012f, .03f, .05f, .9f));
        Text(
            702,
            814,
            "PULSE CARBINE  " + (ReloadTime > 0 ? "RELOADING…" : Ammo + " / 24"),
            normal
        );
        Text(
            703,
            847,
            (game.PadMode ? "CIRCLE / PULSE  " : "Q / SHOCKWAVE  ")
                + (PulseCooldown > 0 ? PulseCooldown.ToString("F1") + "s" : "READY")
                + (game.PadMode ? "    L1 / MISSIONS" : "    O / MISSION LOG")
        );
        if (Current.defending)
        {
            Box(new Rect(575, 184, 530, 65), new Color(.07f, .025f, .02f, .9f));
            Text(
                593,
                194,
                "DEFEND RELAY  "
                    + Current.defense.ToString("F0")
                    + " / "
                    + game.RelayDuration.ToString("F0")
                    + "s  •  "
                    + Mathf.CeilToInt(Current.relayHealth)
                    + "%",
                normal
            );
            Text(
                593,
                226,
                Vector3.Distance(ground.Focus, World(Current.sites[4])) < 24
                    ? "UPLINK ACTIVE / repel the three waves"
                    : "UPLINK PAUSED / return within 24m"
            );
        }
        if (Prompt != "")
        {
            Box(new Rect(530, 638, 650, 75), new Color(.01f, .03f, .045f, .94f));
            Text(552, 647, Prompt, normal);
            Box(new Rect(552, 687, 600, 5), new Color(.15f, .25f, .3f));
            Box(new Rect(552, 687, 600 * Mathf.Clamp01(HoldProgress), 5), new Color(.2f, 1, .85f));
        }
    }

    void Mark(Vector3 point, string label, Color color)
    {
        Vector3 p = camera.WorldToScreenPoint(point);
        if (p.z <= 0)
            return;
        float x = Mathf.Clamp(p.x / Screen.width * 1600, 520, 1420),
            y = Mathf.Clamp(1000 - p.y / Screen.height * 1000, 280, 590);
        Box(new Rect(x - 3, y - 3, 6, 6), color);
        GUI.Label(
            new Rect(x - 130, y + 11, 400, 45),
            label + " / " + Vector3.Distance(ground.Focus, point).ToString("F0") + "m",
            small
        );
    }

    void OnDestroy()
    {
        Detach();
        foreach (var voice in beastClips)
            if (voice)
                Destroy(voice);
        if (gritSurface)
            Destroy(gritSurface);
        if (footfall)
            Destroy(footfall);
        if (art != null)
            art.Dispose();
        foreach (var clip in new[] { laserClip, hitClip, pulseClip, alertClip })
            if (clip != null)
                Destroy(clip);
    }
}
