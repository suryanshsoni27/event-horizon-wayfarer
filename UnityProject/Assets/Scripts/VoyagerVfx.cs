using UnityEngine;

public sealed class VoyagerVfx : MonoBehaviour
{
    public static VoyagerVfx Current { get; private set; }
    readonly ParticleSystem[] impacts = new ParticleSystem[12];
    readonly ParticleSystem.Particle[] buffer = new ParticleSystem.Particle[256];
    ParticleSystem dust,
        aircraftWake;
    uint wakeSeed = 4171;
    const string WashKeyword = "WAYFARER_CUTTER_WASH";
    const uint WashParticle = 0xD07577A1u;
    static readonly int WashOrigin = Shader.PropertyToID("_CutterWashOrigin"),
        WashAxis = Shader.PropertyToID("_CutterWashAxis"),
        WashTime = Shader.PropertyToID("_CutterWashTime"),
        WindId = Shader.PropertyToID("_WayfarerWind");
    PlanetExpedition expedition;
    Vector3 washCentre;
    float washRadius,
        washPhase,
        washCarry;
    bool washActive,
        washParticles;
    public float FirstLightWashStrength { get; private set; }
    public Vector3 FirstLightWashCentre => washCentre;
    Material material;
    int next;

    public void Initialize()
    {
        Current = this;
        expedition = GetComponent<PlanetExpedition>();
        Shader.DisableKeyword(WashKeyword);
        material = new Material(Shader.Find("Orbit/VoyagerParticle"));
        for (int i = 0; i < impacts.Length; i++)
            impacts[i] = System("Pooled impact " + i, 96);
        dust = System("Surface dust / tires and boots", 180);
        aircraftWake = System("Lift jet surface wash and wing vortices", 200);
        var size = aircraftWake.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 0.45f, 1, 1.6f));
        var main = dust.main;
        main.startLifetime = .9f;
        main.startSize = new ParticleSystem.MinMaxCurve(.15f, .55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(.8f, 2.2f);
        main.startColor = new Color(.40f, .32f, .22f, .25f);
    }

    ParticleSystem System(string name, int limit)
    {
        var root = new GameObject(name);
        root.transform.SetParent(transform, false);
        var ps = root.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.loop = true;
        main.maxParticles = limit;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.15f, .6f);
        main.startSize = new ParticleSystem.MinMaxCurve(.045f, .22f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2, 11);
        var emission = ps.emission;
        emission.enabled = false;
        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = .15f;
        var color = ps.colorOverLifetime;
        color.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(Color.white, 0),
                new GradientColorKey(new Color(.65f, .75f, .9f), 1),
            },
            new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0, 1) }
        );
        color.color = gradient;
        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.sortMode = ParticleSystemSortMode.Distance;
        ps.Play();
        return ps;
    }

    public void Impact(Vector3 point, Color color)
    {
        var ps = impacts[next++ % impacts.Length];
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        ps.transform.position = point;
        var main = ps.main;
        main.startColor = color;
        ps.Play();
        ps.Emit(30);
    }

    public void Surface(Vector3 point, Vector3 up, bool moving, float intensity)
    {
        if (dust == null)
            return;
        dust.transform.position = point;
        dust.transform.rotation = Quaternion.FromToRotation(Vector3.up, up);
        if (moving)
            dust.Emit(Mathf.Clamp(Mathf.RoundToInt(intensity * 2), 1, 5));
    }

    // A local sequence makes the visuals reproducible without advancing gameplay random state.
    float WakeVariation()
    {
        wakeSeed = unchecked(1664525u * wakeSeed + 1013904223u);
        return (wakeSeed >> 8) / 16777216f;
    }

    public void FirstLightDownwash(
        Vector3 ship,
        Vector3 ground,
        Vector3 up,
        float thrust,
        float delta,
        int quality,
        bool fullMotion
    )
    {
        if (!fullMotion || aircraftWake == null || thrust <= .015f || up.sqrMagnitude < .81f)
        {
            ClearFirstLightDownwash();
            return;
        }
        up.Normalize();
        float height = Mathf.Max(0, Vector3.Dot(ship - ground, up));
        float target =
            Mathf.Clamp01(thrust) * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2, 34, height)));
        if (target < .009f)
        {
            StopWashField();
            return;
        }
        if (delta <= 0)
            return;
        float dt = Mathf.Min(delta, .12f);
        washCentre = ground + Vector3.ProjectOnPlane(ship - ground, up);
        washRadius = Mathf.Min(33, 17.2f + height * .51f + 5.3f * target);
        FirstLightWashStrength = Mathf.MoveTowards(FirstLightWashStrength, target, dt * 4.5f);
        washPhase = Mathf.Repeat(washPhase + dt, 512);
        if (!washActive)
        {
            Shader.EnableKeyword(WashKeyword);
            washActive = true;
        }
        PushWashCentre();
        Shader.SetGlobalVector(WashAxis, new Vector4(up.x, up.y, up.z, FirstLightWashStrength));
        Shader.SetGlobalFloat(WashTime, washPhase);

        float rate =
            quality <= 0 ? 23
            : quality == 1 ? 45
            : 72;
        washCarry += dt * rate * FirstLightWashStrength;
        int emit = Mathf.FloorToInt(washCarry);
        if (emit <= 0)
            return;
        washCarry -= emit;
        var planet = expedition == null ? null : expedition.Nearest(ground);
        bool coastal =
            planet != null && SurfaceEcology.Climate(planet.key) == SurfaceEcology.Biome.Temperate;
        bool nearSea =
            coastal
            && Mathf.Abs(
                (ground - planet.body.P).magnitude
                    - (float)planet.body.radius
                    - PlanetWater.SeaLevel
            ) < 6;
        Vector3 tangent = Vector3
            .Cross(up, Mathf.Abs(up.y) < .85f ? Vector3.up : Vector3.right)
            .normalized;
        Vector3 side = Vector3.Cross(up, tangent),
            wind = Shader.GetGlobalVector(WindId);
        for (int i = 0; i < emit; i++)
        {
            float angle = WakeVariation() * Mathf.PI * 2,
                fraction = WakeVariation();
            var ray = tangent * Mathf.Cos(angle) + side * Mathf.Sin(angle);
            var at = washCentre + ray * (1.9f + fraction * (4.2f + .14f * height));
            bool wet = false;
            if (nearSea)
            {
                var local = at - planet.body.P;
                var radial = local.normalized;
                wet =
                    PlanetExpedition.Height(radial, planet.body.seed, planet.body.radius)
                    < PlanetWater.SeaLevel + .055f;
                if (wet)
                    at =
                        planet.body.P + radial * ((float)planet.body.radius + PlanetWater.SeaLevel);
            }
            float speed = 3.4f + FirstLightWashStrength * (4.8f + 5.1f * WakeVariation());
            var colour = wet
                ? new Color(.76f, .84f, .83f, .34f)
                : new Color(.55f, .49f, .38f, .30f);
            if (fraction > .68f && wet)
                colour = new Color(.87f, .90f, .86f, .45f);
            aircraftWake.Emit(
                new ParticleSystem.EmitParams
                {
                    position = at + up * (.15f + .21f * WakeVariation()),
                    velocity =
                        ray * speed
                        + up
                            * (wet ? 1.5f + 2.75f * WakeVariation() : .8f + 1.55f * WakeVariation())
                        + wind * .19f,
                    startSize = (wet ? .27f : .53f) + fraction * (wet ? .85f : 1.25f),
                    startLifetime = .63f + .76f * fraction,
                    startColor = colour,
                    randomSeed = WashParticle,
                    rotation = angle * Mathf.Rad2Deg,
                    applyShapeToPosition = false,
                },
                1
            );
        }
        washParticles = true;
    }

    void PushWashCentre() =>
        Shader.SetGlobalVector(
            WashOrigin,
            new Vector4(washCentre.x, washCentre.y, washCentre.z, washRadius)
        );

    void StopWashField()
    {
        if (!washActive)
            return;
        Shader.DisableKeyword(WashKeyword);
        Shader.SetGlobalVector(WashAxis, Vector4.zero);
        Shader.SetGlobalVector(WashOrigin, Vector4.zero);
        Shader.SetGlobalFloat(WashTime, 0);
        washCentre = Vector3.zero;
        FirstLightWashStrength = washRadius = washCarry = washPhase = 0;
        washActive = false;
    }

    public void ClearFirstLightDownwash()
    {
        StopWashField();
        if (!washParticles || aircraftWake == null)
            return;
        int count = aircraftWake.GetParticles(buffer),
            keep = 0;
        for (int i = 0; i < count; i++)
            if (buffer[i].randomSeed != WashParticle)
                buffer[keep++] = buffer[i];
        if (keep < count)
            aircraftWake.SetParticles(buffer, keep);
        washParticles = false;
    }

    public void FlightWake(
        Transform ship,
        Vector3 position,
        Vector3 velocity,
        Vector3 up,
        Vector3 wind,
        float clearance,
        bool water,
        SurfaceEcology.Biome climate,
        float humidity,
        float power,
        int quality
    )
    {
        if (washActive)
            return;
        Vector3 forward = PlanetExpedition.SurfaceTangent(up, ship.forward);
        Vector3 right = Vector3.Cross(up, forward);
        if (clearance >= 0 && clearance < 13 && power > 0.07f)
        {
            float pressure = (1 - clearance / 13) * power;
            int count = Mathf.CeilToInt(pressure * (quality == 0 ? 4 : 9));
            Color color =
                water ? new Color(0.71f, 0.84f, 0.84f)
                : climate == SurfaceEcology.Biome.Frozen ? new Color(0.82f, 0.87f, 0.92f)
                : climate == SurfaceEcology.Biome.Arid ? new Color(0.63f, 0.40f, 0.22f)
                : new Color(0.42f, 0.40f, 0.32f);
            color.a = 0.16f + 0.24f * pressure;
            for (int i = 0; i < count; i++)
            {
                float a = WakeVariation() * 2 * Mathf.PI;
                Vector3 outward = forward * Mathf.Cos(a) + right * Mathf.Sin(a);
                var particle = new ParticleSystem.EmitParams
                {
                    position =
                        position
                        - up * clearance
                        + up * 0.30f
                        + outward * (1.4f + WakeVariation() * 2.2f),
                    velocity =
                        outward * (2.4f + pressure * 7.3f)
                        + up * (0.55f + WakeVariation())
                        + wind * 0.18f,
                    startSize = 0.72f + WakeVariation() * 1.2f,
                    startLifetime = 0.70f + WakeVariation() * 0.55f,
                    startColor = color,
                    applyShapeToPosition = false,
                };
                aircraftWake.Emit(particle, 1);
            }
        }
        float speed = velocity.magnitude;
        float pressureDrop =
            Mathf.Clamp01(Vector3.Cross(velocity.normalized, ship.forward).magnitude * 1.8f)
            * Mathf.InverseLerp(9, 22, speed)
            * humidity;
        if (pressureDrop < 0.055f || speed < 7)
            return;
        for (int side = -1; side <= 1; side += 2)
        {
            var vapor = new ParticleSystem.EmitParams
            {
                position = position + ship.right * side * 1.66f - ship.forward * 0.65f,
                velocity = wind * 0.29f + velocity * 0.17f - ship.right * side * 0.65f,
                startSize = 0.26f + 0.37f * pressureDrop,
                startLifetime = 0.35f + 0.65f * pressureDrop,
                startColor = new Color(0.83f, 0.90f, 0.94f, 0.35f * pressureDrop),
                applyShapeToPosition = false,
            };
            aircraftWake.Emit(vapor, 1);
        }
    }

    public void Shift(Vector3 shift)
    {
        if (washActive)
        {
            washCentre -= shift;
            PushWashCentre();
        }
        ShiftSystem(dust, shift);
        ShiftSystem(aircraftWake, shift);
        foreach (var ps in impacts)
            ShiftSystem(ps, shift);
    }

    void ShiftSystem(ParticleSystem ps, Vector3 shift)
    {
        if (ps == null)
            return;
        int count = ps.GetParticles(buffer);
        for (int i = 0; i < count; i++)
            buffer[i].position -= shift;
        ps.SetParticles(buffer, count);
        ps.transform.position -= shift;
    }

    void OnDestroy()
    {
        if (Current == this)
        {
            ClearFirstLightDownwash();
            Current = null;
        }
        if (material != null)
            Destroy(material);
    }
}

public sealed partial class DefenseGame
{
    VoyagerVfx voyagerVfx;
    static Mesh coronaMesh;
    float dustClock;

    void CreateStellarCorona(Transform sun)
    {
        if (voyager == null || sun == null || sun.Find("Stellar corona") != null)
            return;
        if (coronaMesh == null)
        {
            coronaMesh = new Mesh { name = "Shared solar corona billboard" };
            coronaMesh.vertices = new[]
            {
                new Vector3(-.5f, -.5f, 0),
                new Vector3(.5f, -.5f, 0),
                new Vector3(.5f, .5f, 0),
                new Vector3(-.5f, .5f, 0),
            };
            coronaMesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            coronaMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };
            coronaMesh.bounds = new Bounds(Vector3.zero, Vector3.one * 8);
        }
        var root = new GameObject("Stellar corona");
        root.transform.SetParent(sun, false);
        root.AddComponent<MeshFilter>().sharedMesh = coronaMesh;
        var renderer = root.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = new Material(Shader.Find("Orbit/StellarCorona"));
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    void VoyagerVisualTick(float dt)
    {
        if (voyagerVfx == null)
        {
            voyagerVfx = gameObject.AddComponent<VoyagerVfx>();
            voyagerVfx.Initialize();
        }
        dustClock -= dt;
        if (dustClock > 0 || paused)
            return;
        dustClock = .06f;
        Vector3 at = GroundActive ? expedition.Focus : Pos(player);
        var p = expedition.Nearest(at);
        if (p == null)
            return;
        if (expedition.Jets)
        {
            if (preferences.motion)
                voyagerVfx.FlightWake(
                    expedition.Crew,
                    at,
                    expedition.FootVelocity,
                    (at - p.body.P).normalized,
                    flightWeather?.Wind ?? Vector3.zero,
                    expedition.JetClearance + 1.15f,
                    expedition.Skimming,
                    SurfaceEcology.Climate(p.key),
                    0,
                    expedition.Skimming ? 0.68f : 0.23f,
                    quality
                );
            return;
        }
        if (
            !GroundActive
            && !RoverReady
            && !cruising
            && flightWeather != null
            && flightWeather.Active
        )
        {
            Vector3 radial = at - p.body.P;
            float altitude = expedition.Alt(at);
            float seaClearance = radial.magnitude - (float)p.body.radius - PlanetWater.SeaLevel;
            bool water =
                flightWeather.Climate == SurfaceEcology.Biome.Temperate && seaClearance < altitude;
            voyagerVfx.FlightWake(
                rocket,
                at,
                Vel(player),
                radial.normalized,
                flightWeather.Wind,
                water ? seaClearance : altitude,
                water,
                flightWeather.Climate,
                flightWeather.Climate == SurfaceEcology.Biome.Arid ? 0 : flightWeather.Intensity,
                Mathf.Max(throttle, landingAssist ? 0.76f : 0) * (preferences.motion ? 1 : 0.5f),
                quality
            );
        }
        Vector3 up = (at - p.body.P).normalized;
        float speed = GroundActive ? expedition.Speed : Vel(player).magnitude;
        bool moving = (GroundActive || RoverReady) && expedition.Alt(at) < 2 && speed > .9f;
        voyagerVfx.Surface(at - up * (GroundActive ? 1.05f : .8f), up, moving, speed * .25f);
    }
}
