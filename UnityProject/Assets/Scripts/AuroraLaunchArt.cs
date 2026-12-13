using UnityEngine;
using UnityEngine.Rendering;

// Visual state follows the native flight age, altitude and measured speed. Rocket position,
// flight rewards, storage and deserialization stay in the colony simulation.
public sealed class AuroraLaunchArt : MonoBehaviour
{
    static Mesh core,
        booster,
        coreGas,
        sideGas;
    static Material hull,
        gas,
        vapor;
    static int users;
    readonly Transform[] pods = new Transform[2],
        flames = new Transform[3];
    readonly Renderer[] jets = new Renderer[3];
    readonly MaterialPropertyBlock conditions = new MaterialPropertyBlock();
    static readonly int ClockId = Shader.PropertyToID("_Clock"),
        AirId = Shader.PropertyToID("_Air");
    ParticleSystem dust;
    Light burnLight;
    float lastAge,
        launchAltitude,
        carry;
    int puff;
    bool ignition;
    public float PlumeLength { get; private set; }
    public bool BoostersReleased { get; private set; }
    public int ActiveGroundParticles => dust == null ? 0 : dust.particleCount;
    public int VehicleTriangles { get; private set; }
    public const float SeparationTime = 6.4f;
    static Vector3 Y => Vector3.up;

    static Transform Part(Transform parent, string name, int layer)
    {
        var t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.gameObject.layer = layer;
        return t;
    }

    public static Transform Create(Transform parent, int layer)
    {
        if (users++ == 0)
        {
            hull = new Material(Resources.Load<Shader>("RoverCoachwork"));
            hull.SetTexture("_Marks", Resources.Load<Texture2D>("WayfarerUI/AuroraHullMarks"));
            gas = new Material(Resources.Load<Shader>("AuroraPlume"));
            vapor = new Material(Shader.Find("Orbit/VoyagerParticle"));
            core = AuroraFlightMesh.Core();
            booster = AuroraFlightMesh.Booster();
            coreGas = AuroraFlightMesh.Plume(true);
            sideGas = AuroraFlightMesh.Plume(false);
        }
        var root = Part(parent, "AURORA / survey rocket", layer);
        var view = root.gameObject.AddComponent<AuroraLaunchArt>();
        view.Draw(Part(root, "Pressure shell / flight article A-03", layer), core, hull);
        for (int i = 0; i < 2; i++)
        {
            var pod = Part(
                root,
                i == 0 ? "Port strap-on booster" : "Starboard strap-on booster",
                layer
            );
            view.pods[i] = pod;
            pod.localPosition = Vector3.right * ((i == 0 ? -1 : 1) * 1.91f);
            view.Draw(pod, booster, hull);
        }
        view.VehicleTriangles = (int)(core.GetIndexCount(0) + 2 * booster.GetIndexCount(0)) / 3;
        return root;
    }

    MeshRenderer Draw(Transform t, Mesh mesh, Material material)
    {
        t.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = t.gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        return renderer;
    }

    void Ignite(float age, float altitude)
    {
        ignition = true;
        lastAge = age;
        launchAltitude = altitude;
        for (int i = 0; i < 3; i++)
        {
            var t = Part(i == 0 ? transform : pods[i - 1], "Live engine plume", gameObject.layer);
            t.localPosition = Y * .09f;
            flames[i] = t;
            jets[i] = Draw(t, i == 0 ? coreGas : sideGas, gas);
            jets[i].shadowCastingMode = ShadowCastingMode.Off;
            jets[i].receiveShadows = false;
        }
        burnLight = Part(transform, "Ignition wash", gameObject.layer)
            .gameObject.AddComponent<Light>();
        burnLight.type = LightType.Point;
        burnLight.range = 20;
        burnLight.color = new Color(1, .52f, .27f);
        burnLight.shadows = LightShadows.None;
        burnLight.transform.localPosition = -Y;
        if (age < 3.8f)
            CreateDust();
    }

    void CreateDust()
    {
        dust = Part(transform, "Pad-local dust front", gameObject.layer)
            .gameObject.AddComponent<ParticleSystem>();
        dust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = dust.main;
        m.playOnAwake = false;
        m.loop = false;
        m.maxParticles = 150;
        m.simulationSpace = ParticleSystemSimulationSpace.Local;
        var em = dust.emission;
        em.enabled = false;
        var shape = dust.shape;
        shape.enabled = false;
        var fade = dust.colorOverLifetime;
        fade.enabled = true;
        var grad = new Gradient();
        grad.SetKeys(
            new[]
            {
                new GradientColorKey(new Color(.86f, .81f, .72f), 0),
                new GradientColorKey(new Color(.69f, .71f, .68f), 1),
            },
            new[]
            {
                new GradientAlphaKey(0, 0),
                new GradientAlphaKey(.87f, .12f),
                new GradientAlphaKey(.38f, .58f),
                new GradientAlphaKey(0, 1),
            }
        );
        fade.color = grad;
        var size = dust.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .27f, 1, 1.50f));
        var renderer = dust.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = vapor;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    public void Power(float age, float altitude, float speed, int quality)
    {
        if (!ignition)
            Ignite(age, altitude);
        float dt = Mathf.Clamp(age - lastAge, 0, .1f);
        lastAge = age;
        float air = Mathf.Exp(-Mathf.Max(0, altitude) / 520);
        float run = Mathf.SmoothStep(.09f, 1, Mathf.Clamp01((age + .025f) / .55f));
        PlumeLength =
            run
            * (5.4f + Mathf.Clamp(speed * .065f, 0, 7.3f) + 3 * (1 - air))
            * (1 + .026f * Mathf.Sin(age * 31));
        conditions.SetFloat(ClockId, age);
        conditions.SetFloat(AirId, air);
        for (int i = 0; i < 3; i++)
        {
            float power =
                i == 0
                    ? 1
                    : 1
                        - Mathf.SmoothStep(
                            0,
                            1,
                            Mathf.InverseLerp(SeparationTime - .18f, SeparationTime + .27f, age)
                        );
            var flame = flames[i];
            if (flame.gameObject.activeSelf != (power > .01f))
                flame.gameObject.SetActive(power > .01f);
            if (power <= .01f)
                continue;
            flame.localScale = new Vector3(
                .90f + .25f * (1 - air),
                PlumeLength * power * (i == 0 ? 1 : .79f),
                .90f + .25f * (1 - air)
            );
            jets[i].SetPropertyBlock(conditions);
        }
        float t = Mathf.Max(0, age - SeparationTime);
        BoostersReleased = t > 0;
        for (int i = 0; i < 2; i++)
        {
            int sign = i == 0 ? -1 : 1;
            var pod = pods[i];
            if (pod.gameObject.activeSelf != (t < 4.7f))
                pod.gameObject.SetActive(t < 4.7f);
            if (t >= 4.7f)
                continue;
            // Spent boosters peel away, then fall aft relative to the still-accelerating core.
            pod.localPosition = new Vector3(
                sign * (1.91f + 1.6f * t + .29f * t * t),
                -7.8f * t * t,
                .21f * t * t
            );
            pod.localRotation = Quaternion.Euler(4 * t, 0, -sign * (5.1f * t + 1.9f * t * t));
        }
        burnLight.enabled = quality > 0 && age < 4.2f;
        burnLight.intensity = 69 * run * (1 - Mathf.InverseLerp(2.1f, 4.2f, age));
        GroundCloud(age, altitude, quality, dt);
    }

    void GroundCloud(float age, float altitude, int quality, float dt)
    {
        if (dust == null || dt <= 0 || !dust.gameObject.activeSelf)
            return;
        dust.transform.localPosition = -Y * (1.65f + Mathf.Max(0, altitude - launchAltitude));
        if (age < 3.6f)
        {
            float rate =
                quality == 0 ? 16
                : quality == 1 ? 32
                : 52;
            carry += dt * rate * (1 - Mathf.InverseLerp(1.2f, 3.6f, age));
            while (carry >= 1)
            {
                carry--;
                puff++;
                float angle = puff * 2.39996f;
                var ray = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                float fraction = Mathf.Repeat(puff * .618034f, 1);
                dust.Emit(
                    new ParticleSystem.EmitParams
                    {
                        position = ray * (.68f + 1.7f * fraction) + Y * (.35f + fraction * .26f),
                        velocity = ray * (4 + 6 * fraction) + Y * (1.1f + 1.8f * fraction),
                        startSize = 3.1f + 2.9f * fraction,
                        startLifetime = 1.9f + 1.4f * fraction,
                        startColor = new Color(.82f, .84f, .81f, .54f),
                        rotation = angle * Mathf.Rad2Deg,
                    },
                    1
                );
            }
        }
        dust.Simulate(dt, false, false, false);
        if (age > 7.4f && dust.gameObject.activeSelf)
            dust.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        if (--users > 0)
            return;
        foreach (var m in new[] { core, booster, coreGas, sideGas })
            if (m != null)
                Destroy(m);
        foreach (var m in new[] { hull, gas, vapor })
            if (m != null)
                Destroy(m);
    }
}
