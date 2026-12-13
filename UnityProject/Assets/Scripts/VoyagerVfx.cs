using UnityEngine;

public sealed class VoyagerVfx : MonoBehaviour
{
    public static VoyagerVfx Current { get; private set; }
    readonly ParticleSystem[] impacts = new ParticleSystem[12];
    readonly ParticleSystem.Particle[] buffer = new ParticleSystem.Particle[256];
    ParticleSystem dust,
        aircraftWake;
    uint wakeSeed = 4171;
    Material material;
    int next;

    public void Initialize()
    {
        Current = this;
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
            Current = null;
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
