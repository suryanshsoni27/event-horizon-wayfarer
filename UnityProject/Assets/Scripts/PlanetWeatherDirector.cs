using System;
using UnityEngine;
using UnityEngine.Rendering;

// A front belongs to a planet. The near field wraps around the camera in metres so a
// moving pilot flies through the precipitation while the distant bank stays on the horizon.
public sealed class PlanetWeatherDirector : IDisposable
{
    const int MaximumParticles = 1152;

    static readonly int Conditions = Shader.PropertyToID("_WayfarerWeather");
    static readonly int Origin = Shader.PropertyToID("_WayfarerWeatherOrigin");
    static readonly int Across = Shader.PropertyToID("_WayfarerWeatherAcross");
    static readonly int Along = Shader.PropertyToID("_WayfarerWeatherAlong");
    static readonly int Flow = Shader.PropertyToID("_WayfarerWeatherMap");
    static readonly int Airflow = Shader.PropertyToID("_WayfarerWind");
    static readonly int Roofs = Shader.PropertyToID("_QuayRoofs");
    static readonly int Grid = Shader.PropertyToID("_WeatherGrid");
    static readonly int Detail = Shader.PropertyToID("_WeatherDetail");
    static readonly int Horizon = Shader.PropertyToID("_WeatherHorizon");
    static readonly int Shell = Shader.PropertyToID("_WeatherShell");

    GameObject root;
    MeshRenderer bankView,
        fallView;
    Mesh particleMesh,
        bankMesh;
    Material particles,
        bank;
    Light sunlight;
    float clearSun;
    PlanetExpedition.Planet bound;
    Vector3 previousLocal,
        cameraTravel,
        north;
    float front;
    int seed;

    public bool Active => bound != null;
    public float Intensity { get; private set; }
    public SurfaceEcology.Biome Climate { get; private set; }
    public float Phase { get; private set; }
    public Vector3 Wind { get; private set; }
    public int VisibleParticles { get; private set; }
    public bool FrontVisible => Active && bankView != null && bankView.enabled;

    // The asymmetrical envelope leaves time to see the bank arrive, peak and break apart.
    public static float Forecast(int seed, float campaignSeconds)
    {
        int offset = seed & 65535;
        float period = 145 + offset % 60;
        float cycle = Mathf.Repeat(campaignSeconds / period + (offset % 997) / 997f, 1);
        float rising = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.075f, 0.36f, cycle));
        float falling = Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0.64f, 0.94f, cycle));
        float peak = 0.77f + 0.15f * Mathf.Sin(cycle * 17 + offset % 13);
        return rising * falling * peak;
    }

    public static int ParticleBudget(
        SurfaceEcology.Biome climate,
        int quality,
        bool fullMotion,
        float intensity
    )
    {
        float fall = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.13f, 0.93f, intensity));
        int capacity;
        switch (climate)
        {
            case SurfaceEcology.Biome.Arid:
                capacity =
                    quality <= 0 ? 40
                    : quality == 1 ? 68
                    : 108;
                break;
            case SurfaceEcology.Biome.Frozen:
                capacity =
                    quality <= 0 ? 280
                    : quality == 1 ? 600
                    : 960;
                break;
            default:
                capacity =
                    quality <= 0 ? 360
                    : quality == 1 ? 760
                    : MaximumParticles;
                break;
        }
        return Mathf.Clamp(
            Mathf.RoundToInt(capacity * fall * (fullMotion ? 1 : 0.31f) / 4) * 4,
            0,
            capacity
        );
    }

    public void Tick(
        Camera camera,
        PlanetExpedition.Planet planet,
        VoyagerSettings settings,
        float campaignSeconds,
        float dt,
        float rescueStorm = 0,
        float localForecast = -1,
        bool sheltered = false,
        bool useQuayRoofs = false
    )
    {
        if (planet == null || camera == null || settings == null || planet.body.radius <= 100)
        {
            Clear();
            return;
        }
        float radius = (float)planet.body.radius;
        Vector3 local = camera.transform.position - planet.body.P;
        float radialAltitude = local.magnitude - radius;
        float ceiling = Mathf.Min((float)planet.body.atmosphere * 0.93f, 720);
        // Reject deep space before evaluating the terrain height function.
        if (radialAltitude > ceiling + radius * 0.25f || !camera.isActiveAndEnabled)
        {
            Clear();
            return;
        }
        Vector3 up = local.normalized;
        var climate = SurfaceEcology.Climate(planet.key);
        float elevation = PlanetExpedition.Height(up, planet.body.seed, radius);
        float aboveGround = radialAltitude - elevation;
        bool underwater =
            climate == SurfaceEcology.Biome.Temperate
            && elevation < PlanetWater.SeaLevel
            && radialAltitude < PlanetWater.SeaLevel - 0.12f;
        if (underwater || aboveGround < -2.5f || aboveGround >= ceiling)
        {
            Clear();
            return;
        }

        bool changed = bound != planet;
        if (changed)
        {
            if (root == null)
                Create();
            bound = planet;
            Climate = climate;
            seed = planet.story?.Seed ?? (int)planet.body.seed;
            previousLocal = local;
            cameraTravel = new Vector3(
                local.x * 0.42f - local.z * 0.29f,
                radialAltitude,
                local.z * 0.53f + local.y * 0.21f
            );
            north = planet.storySite != null ? planet.storySite.Forward : Vector3.forward;
            Phase = Mathf.Repeat(campaignSeconds + (seed & 255), 32768);
            root.SetActive(true);
        }
        float advance = Mathf.Clamp(dt, 0, 0.25f);
        if (advance > 0 || changed)
        {
            float requested = Mathf.Max(
                localForecast >= 0 ? Mathf.Clamp01(localForecast) : Forecast(seed, campaignSeconds),
                Mathf.Clamp01(rescueStorm)
            );
            front = changed
                ? requested
                : Mathf.Lerp(front, requested, 1 - Mathf.Exp(-advance * 0.80f));
            if (!changed)
                Phase = Mathf.Repeat(Phase + advance * (settings.motion ? 1 : 0.44f), 32768);
        }
        float altitudeFade =
            1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(ceiling * 0.55f, ceiling, aboveGround));
        Intensity = front * altitudeFade;
        Vector3 along = PlanetExpedition.SurfaceTangent(up, north);
        Vector3 across = Vector3.Cross(up, along).normalized;
        Vector3 travel = local - previousLocal;
        cameraTravel += new Vector3(
            Vector3.Dot(travel, across),
            Vector3.Dot(travel, up),
            Vector3.Dot(travel, along)
        );
        previousLocal = local;
        float gust = 0.70f + 0.30f * Mathf.Sin(Phase * 0.31f + (seed & 7));
        Vector3 windDirection = (across * (0.80f + 0.13f * gust) + along * 0.53f).normalized;
        Wind = windDirection * (1.2f + 12 * Intensity * (0.70f + 0.30f * gust));

        root.transform.SetPositionAndRotation(
            camera.transform.position,
            Quaternion.LookRotation(along, up)
        );
        float bankDistance = Mathf.Min(520, camera.farClipPlane * 0.76f);
        bankView.transform.localScale = Vector3.one * bankDistance;
        bankView.enabled = Intensity > 0.025f;
        Shader.SetGlobalVector(
            Conditions,
            new Vector4(Intensity, (float)climate, Phase, settings.motion ? 1 : 0)
        );
        Shader.SetGlobalVector(Origin, camera.transform.position);
        Shader.SetGlobalVector(
            Across,
            new Vector4(across.x, across.y, across.z, cameraTravel.x / 550)
        );
        Shader.SetGlobalVector(Along, new Vector4(along.x, along.y, along.z, cameraTravel.z / 550));
        Shader.SetGlobalVector(
            Airflow,
            new Vector4(windDirection.x, windDirection.y, windDirection.z, Wind.magnitude)
        );
        // The grid offset is planet-relative and survives movement of the floating origin.
        particles.SetVector(
            Grid,
            new Vector4(
                cameraTravel.x,
                cameraTravel.y,
                cameraTravel.z,
                Mathf.Clamp(aboveGround, 0, 18)
            )
        );
        bank.SetFloat(Detail, settings.quality);
        // Small worlds show appreciable horizon dip even at ordinary jet altitude.
        bank.SetFloat(
            Horizon,
            Mathf.Acos(Mathf.Clamp01(radius / (radius + Mathf.Max(0, radialAltitude))))
        );
        float cameraRadius = radius + radialAltitude;
        float ceilingGap = Mathf.Max(74, Mathf.Min(420, radius * .046f) - radialAltitude);
        bank.SetVector(
            Shell,
            new Vector4(
                cameraRadius,
                ceilingGap * (2 * cameraRadius + ceilingGap),
                camera.farClipPlane * .8f,
                0
            )
        );
        particles.SetFloat(Roofs, useQuayRoofs ? 1 : 0);
        int count =
            sheltered && !useQuayRoofs
                ? 0
                : ParticleBudget(climate, settings.quality, settings.motion, Intensity);
        if (changed || count != VisibleParticles)
        {
            VisibleParticles = count;
            fallView.enabled = count > 0;
            if (count > 0)
                particleMesh.SetSubMesh(
                    0,
                    new SubMeshDescriptor(0, count * 6),
                    MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices
                );
        }
        if (sunlight != null)
            sunlight.intensity =
                clearSun * (1 - Intensity * (climate == SurfaceEcology.Biome.Arid ? 0.23f : 0.42f));
    }

    void Create()
    {
        root = new GameObject("Planet weather / moving front");
        root.SetActive(false);
        particles = new Material(Resources.Load<Shader>("WeatherParticles"));
        bank = new Material(Resources.Load<Shader>("WeatherBank"));
        Shader.SetGlobalTexture(Flow, Resources.Load<Texture2D>("WeatherFlow"));
        Shader.SetGlobalTexture("_WayfarerWeatherSky", Resources.Load<Texture2D>("WeatherSky"));
        bankMesh = BankMesh();
        particleMesh = ParticleMesh();
        bankView = Layer("Cloud bank", bankMesh, bank);
        fallView = Layer("Precipitation and drifting dust", particleMesh, particles);
        var key = GameObject.Find("Warm key");
        if (key != null)
        {
            sunlight = key.GetComponent<Light>();
            if (sunlight != null)
                clearSun = sunlight.intensity;
        }
    }

    MeshRenderer Layer(string label, Mesh mesh, Material material)
    {
        var go = new GameObject(label);
        go.transform.SetParent(root.transform, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = go.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        renderer.lightProbeUsage = LightProbeUsage.Off;
        renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        renderer.allowOcclusionWhenDynamic = false;
        return renderer;
    }

    static Mesh BankMesh()
    {
        const int around = 40,
            rings = 10;
        var vertices = new Vector3[(around + 1) * (rings + 1)];
        var indices = new int[around * rings * 6];
        int face = 0;
        for (int j = 0; j <= rings; j++)
        {
            float lift = Mathf.Lerp(-0.40f, Mathf.PI * 0.5f, (float)j / rings);
            for (int i = 0; i <= around; i++)
            {
                float a = i * 2 * Mathf.PI / around;
                int v = j * (around + 1) + i;
                vertices[v] = new Vector3(
                    Mathf.Sin(a) * Mathf.Cos(lift),
                    Mathf.Sin(lift),
                    Mathf.Cos(a) * Mathf.Cos(lift)
                );
                if (j == rings || i == around)
                    continue;
                indices[face++] = v;
                indices[face++] = v + 1;
                indices[face++] = v + around + 1;
                indices[face++] = v + 1;
                indices[face++] = v + around + 2;
                indices[face++] = v + around + 1;
            }
        }
        var mesh = new Mesh
        {
            name = "Local sky / curved weather bank",
            vertices = vertices,
            triangles = indices,
        };
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh ParticleMesh()
    {
        var vert = new Vector3[MaximumParticles * 4];
        var uv = new Vector2[vert.Length];
        var colors = new Color32[vert.Length];
        var triangles = new int[MaximumParticles * 6];
        var rng = new System.Random(9173);
        for (int i = 0; i < MaximumParticles; i++)
        {
            var location = new Vector3(
                (float)rng.NextDouble(),
                (float)rng.NextDouble(),
                (float)rng.NextDouble()
            );
            var motion = new Color32(
                (byte)rng.Next(256),
                (byte)rng.Next(256),
                (byte)rng.Next(256),
                255
            );
            int v = i * 4,
                n = i * 6;
            for (int j = 0; j < 4; j++)
            {
                vert[v + j] = location;
                colors[v + j] = motion;
                uv[v + j] = new Vector2((j == 1 || j == 2) ? 1 : 0, j >= 2 ? 1 : 0);
            }
            triangles[n] = v;
            triangles[n + 1] = v + 1;
            triangles[n + 2] = v + 2;
            triangles[n + 3] = v;
            triangles[n + 4] = v + 2;
            triangles[n + 5] = v + 3;
        }
        var mesh = new Mesh
        {
            name = "Precipitation / repeating local volume",
            vertices = vert,
            uv = uv,
            colors32 = colors,
            triangles = triangles,
        };
        mesh.bounds = new Bounds(Vector3.zero, new Vector3(125, 70, 125));
        mesh.MarkDynamic();
        return mesh;
    }

    public void Clear()
    {
        if (bound == null)
            return;
        bound = null;
        Intensity = front = 0;
        Wind = Vector3.zero;
        VisibleParticles = 0;
        // Unity may destroy the separate weather scene object before the game during teardown.
        if (root != null)
            root.SetActive(false);
        Shader.SetGlobalVector(Conditions, Vector4.zero);
        Shader.SetGlobalVector(Airflow, Vector4.zero);
        if (sunlight != null)
            sunlight.intensity = clearSun;
    }

    public void Dispose()
    {
        Clear();
        if (root != null)
            UnityEngine.Object.Destroy(root);
        if (bank != null)
            UnityEngine.Object.Destroy(bank);
        if (particles != null)
            UnityEngine.Object.Destroy(particles);
        if (bankMesh != null)
            UnityEngine.Object.Destroy(bankMesh);
        if (particleMesh != null)
            UnityEngine.Object.Destroy(particleMesh);
    }
}
