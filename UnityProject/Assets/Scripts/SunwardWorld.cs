using System.Collections.Generic;
using UnityEngine;
using L = SunwardRun.Leg;
using M = MotorPanels;
using Object = UnityEngine.Object;

// The flight deck, boosters, wings and orbital service target all share the live
// planetary frame. Only the anchor coordinates are persistent.
internal sealed class SunwardWorld : System.IDisposable
{
    readonly List<Object> assets = new();
    readonly Material paint,
        exhaust;
    readonly Transform root,
        deck,
        pad,
        petrel,
        vehicle,
        recorder;
    readonly Transform[] wings = new Transform[2],
        jetPlumes = new Transform[2];
    readonly AuroraLaunchArt aurora;
    readonly LineRenderer tether;
    readonly Vector3[] cable = new Vector3[15];
    readonly FirstLightVesselRelay relay;
    readonly int quality;
    public bool Separated => aurora.BoostersReleased;
    public float Flame => aurora.PlumeLength;
    static readonly Vector3 up = Vector3.up;

    static Vector3 P(float x, float y, float z) => new Vector3(x, y, z);

    T Keep<T>(T obj)
        where T : Object
    {
        assets.Add(obj);
        return obj;
    }

    Transform Part(Transform parent, string name, Mesh mesh, Material mat = null)
    {
        var t = FirstLightVessel.Node(parent, name);
        FirstLightVessel.Draw(t, Keep(mesh), mat ? mat : paint);
        return t;
    }

    public SunwardWorld(int tier)
    {
        quality = tier;
        root = FirstLightVessel.Node(null, "Sunward / Pelagos express");
        paint = Keep(new Material(Resources.Load<Shader>("RoverCoachwork")));
        paint.SetTexture("_Marks", Resources.Load<Texture2D>("WayfarerUI/FirstLightFlightMarks"));
        exhaust = Keep(new Material(Resources.Load<Shader>("AuroraPlume")));
        deck = Part(root, "Flight deck / North Channel", Platform(false));
        pad = Part(root, "Breakwater / launch complex", Platform(true));
        petrel = Part(root, "Petrel / flight article", SunwardPlane.Body());
        for (int i = 0; i < 2; i++)
        {
            int s = i == 0 ? -1 : 1;
            wings[i] = Part(petrel, "Sweep wing", SunwardPlane.Wing(s));
            var p = jetPlumes[i] = Part(petrel, "Jet core", AuroraFlightMesh.Plume(false), exhaust);
            p.localRotation = Quaternion.Euler(90, 0, 0);
            p.localPosition = P(s * 1.45f, -0.026f, -4.295f);
            p.GetComponent<Renderer>().shadowCastingMode = UnityEngine
                .Rendering
                .ShadowCastingMode
                .Off;
        }
        vehicle = AuroraLaunchArt.Create(root, 0);
        vehicle.localScale = Vector3.one * 1.55f;
        aurora = vehicle.GetComponent<AuroraLaunchArt>();
        recorder = Part(root, "Spindle / free clock", ClockPod());
        relay = new FirstLightVesselRelay(paint, quality);
        var cord = FirstLightVessel.Node(root, "Service umbilical");
        tether = cord.gameObject.AddComponent<LineRenderer>();
        tether.sharedMaterial = Keep(new Material(Shader.Find("Universal Render Pipeline/Lit")));
        tether.sharedMaterial.SetColor("_BaseColor", new Color(0.98f, 0.53f, 0.19f));
        tether.sharedMaterial.EnableKeyword("_EMISSION");
        tether.sharedMaterial.SetColor("_EmissionColor", new Color(0.54f, 0.24f, 0.042f));
        tether.useWorldSpace = true;
        tether.positionCount = cable.Length;
        tether.widthMultiplier = 0.031f;
        tether.enabled = false;
        tether.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    static Mesh Platform(bool launch)
    {
        var m = new RoverMesh();
        var stripe = M.Coat(0xfb9a34, 0.34f, 0.61f);
        var slab = M.Coat(0x3a4c54, 0.36f, 0.37f);
        var trim = M.Coat(0xaba9a2, 0.51f, 0.56f);
        float r = launch ? 20 : 11;
        m.Turned(
            Vector3.zero,
            new[]
            {
                new Vector2(r * 0.7f, -4),
                new Vector2(r, -1.15f),
                new Vector2(r, -0.3f),
                new Vector2(r - 0.31f, 0),
                new Vector2(0.02f, 0),
            },
            44,
            slab
        );
        for (int j = 0; j < 36; j++)
        {
            float a = j * Mathf.PI / 18,
                b = (j + 1) * Mathf.PI / 18;
            var u = P(Mathf.Cos(a), 0, Mathf.Sin(a));
            var v = P(Mathf.Cos(b), 0, Mathf.Sin(b));
            m.Bar(u * r - up * 0.55f, v * r - up * 0.55f, 0.13f, j % 3 == 0 ? M.Signal : trim);
            m.Bar(u * r * 0.78f, v * r * 0.78f, 0.076f, j % 2 == 0 ? stripe : trim);
            m.Bar(u * r * 0.49f, v * r * 0.49f, 0.044f, trim);
            if (j % 3 != 0)
                continue;
            m.Bar(u * (r - 0.4f), u * (r - 0.4f) + up * 0.43f, 0.138f, slab);
            m.Bar(u * (r - 0.4f) + up * 0.43f, u * (r - 0.4f) + up * 0.6f, 0.14f, M.White);
            if (j % 2 != 0)
                continue;
            m.Bar(u * r * 0.54f - up * 47, u * r * 0.54f - up * 1.4f, 0.66f, slab, 12);
            m.Bar(u * r * 0.54f - up * 14, u * r * 0.85f - up, 0.29f, trim);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            var basePoint = P(4.45f * s, 0, 0);
            m.Bar(basePoint - P(0, 0, 4.6f), basePoint + P(0, 0, 4.6f), 0.071f, stripe);
            if (!launch)
            {
                m.Box(P(1.41f * s, 0.49f, -1.17f), P(0.64f, 0.99f, 2.43f), trim);
                m.Box(P(1.41f * s, 0.46f, -2.42f), P(0.51f, 0.66f, 0.18f), stripe);
                continue;
            }
            m.Bar(P(s * 1.95f, 0, 0), P(s * 1.95f, 1.8f, 0), 0.69f, M.Carbon, 10);
            for (int k = 0; k < 2; k++)
            {
                var mast = P(s * 2.25f, 0, 5.8f + k * 3.1f);
                m.Bar(mast, mast + up * 31, 0.33f, trim, 8);
                m.Bar(mast + up * 31, mast + up * 31.8f, 0.21f, M.Run);
                for (int j = 0; j < 7; j++)
                {
                    m.Bar(
                        mast + up * (j * 4.1f),
                        mast + up * ((j + 1) * 4.1f) - Vector3.right * (4.5f * s),
                        0.134f,
                        stripe,
                        6
                    );
                    if (k == 0)
                        m.Bar(
                            mast + up * (j * 4.1f),
                            mast + up * ((j + 1) * 4.1f) + Vector3.forward * 3.1f,
                            0.138f,
                            trim,
                            6
                        );
                }
            }
        }
        if (launch)
            for (int j = 0; j < 7; j++)
            {
                m.Box(P(0, 0.1f + j * 4.1f, 7.39f), P(5.56f, 0.34f, 4.3f), slab);
                m.Box(
                    P(0, 0.1f + j * 4.1f, 5.19f),
                    P(4.83f, 0.093f, 0.19f),
                    j % 2 == 0 ? M.White : M.Signal
                );
            }
        return m.FinishMesh(launch ? "Breakwater / booster gantry" : "North Channel / flight deck");
    }

    static Mesh ClockPod()
    {
        var m = new RoverMesh();
        m.Turned(
            Vector3.zero,
            new[]
            {
                new Vector2(0.02f, -0.61f),
                new Vector2(0.43f, -0.45f),
                new Vector2(0.48f, 0.31f),
                new Vector2(0.41f, 0.59f),
                new Vector2(0.018f, 0.59f),
            },
            18,
            M.Ceramic
        );
        for (int s = -1; s <= 1; s += 2)
        {
            m.Bar(up * (0.29f * s), up * (0.37f * s), 0.496f, M.Signal, 18);
            m.Bar(P(s * 0.45f, 0, 0), P(s * 0.91f, 0, 0), 0.075f, M.Satin);
            for (int j = 0; j < 4; j++)
                m.Box(
                    P(s * (0.84f + j * 0.332f), 0, 0),
                    P(0.31f, 0.085f, 0.84f),
                    M.Coat(0x2a4766, 0.68f, 0.76f)
                );
            m.Bar(P(s * 0.39f, 0.18f, -0.21f), P(s * 0.67f, 0.18f, -0.21f), 0.048f, M.Ember);
            m.Bar(P(s * 0.67f, 0.18f, -0.21f), P(s * 0.67f, -0.19f, -0.21f), 0.048f, M.Ember);
        }
        m.Lens(P(0, 0, -0.49f), Vector3.back, 0.133f, M.White, 14);
        return m.FinishMesh("Chronometer / drift recovery");
    }

    internal bool Contact(Vector3 previous, Vector3 at, out Vector3 hit, out Vector3 normal) =>
        relay.Sweep(previous, at, 1.5f, out hit, out normal);

    internal void Place(
        SunwardRun f,
        Vector3 berth,
        Quaternion heading,
        Vector3 apron,
        Quaternion vertical,
        Vector3 at,
        Quaternion flight,
        Vector3 spindle,
        Quaternion approach,
        float thrust
    )
    {
        var leg = f.leg;
        bool powered = leg == L.Burn || leg == L.Pad;
        bool station = leg >= L.Orbit && leg <= L.Link;
        deck.gameObject.SetActive(leg <= L.Jet);
        pad.gameObject.SetActive(leg <= L.Burn && (at - apron).sqrMagnitude < 2200 * 2200);
        deck.SetPositionAndRotation(berth, heading);
        pad.SetPositionAndRotation(apron, vertical);
        vehicle.gameObject.SetActive(leg <= L.Burn || leg == L.Orbit && f.age < 2.3f);
        Quaternion bank =
            leg == L.Burn ? flight * Quaternion.Euler(90, 0, 0)
            : leg == L.Orbit ? f.release * Quaternion.Euler(90, 0, 0)
            : vertical;
        Vector3 stage =
            leg == L.Burn ? at
            : leg == L.Orbit ? at - f.release * P(0, 3.25f + f.age * 10, 15 + f.age * f.age * 39)
            : apron + vertical * up * 2;
        vehicle.SetPositionAndRotation(stage, bank);
        if (leg == L.Burn)
            aurora.Power(f.age, (at - apron).magnitude, thrust * 128, quality);
        if (leg == L.FlightDeck)
            petrel.SetPositionAndRotation(berth + heading * up * 1.68f, heading);
        else if (powered)
            petrel.SetPositionAndRotation(
                stage + bank * P(0, 15, -3.25f),
                bank * Quaternion.Euler(-90, 0, 0)
            );
        else
            petrel.SetPositionAndRotation(at, flight);
        float sweep = powered ? 65 : Mathf.Lerp(0, 15, thrust);
        if (leg == L.Orbit)
            sweep = Mathf.SmoothStep(65, 0, Mathf.Clamp01(f.age * 1.27f));
        exhaust.SetFloat("_Clock", f.seconds);
        exhaust.SetFloat("_Air", station || leg >= L.Exposure ? 0.05f : 0.8f);
        for (int i = 0; i < 2; i++)
        {
            wings[i].localRotation = Quaternion.Euler(0, 0, (i == 0 ? -1 : 1) * sweep);
            var engine = jetPlumes[i];
            engine.gameObject.SetActive(leg != L.FlightDeck && !powered && thrust > 0.025f);
            engine.localScale = P(0.59f, 1.7f + 5.6f * thrust, 0.59f);
        }
        relay.Place(spindle, approach, station, f.gates);
        if (station)
            relay.Tick(f.seconds, Time.deltaTime);
        bool suit = leg == L.Suit;
        recorder.gameObject.SetActive(suit && !f.core);
        tether.enabled = suit;
        if (!suit)
            return;
        var target = at + approach * SunwardRun.Probe;
        recorder.SetPositionAndRotation(
            target,
            approach * Quaternion.Euler(0, 0, 11 * Mathf.Sin(f.seconds))
        );
        Vector3 a = at + approach * SunwardRun.Hatch,
            b = at + approach * (f.eva + new Vector3(0, 0.17f, -0.19f));
        for (int j = 0; j < cable.Length; j++)
        {
            float t = j / (cable.Length - 1f);
            cable[j] =
                Vector3.Lerp(a, b, t) + approach * P(0.8f, -0.86f, 0) * Mathf.Sin(t * Mathf.PI);
        }
        tether.SetPositions(cable);
    }

    public void Dispose()
    {
        if (root)
            Object.Destroy(root.gameObject);
        relay.Dispose();
        foreach (var obj in assets)
            if (obj)
                Object.Destroy(obj);
    }
}
