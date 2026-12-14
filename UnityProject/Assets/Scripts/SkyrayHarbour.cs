using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using F = RoverMesh.Finish;
using M = MotorPanels;

// The Sound runs three counterflow services on planet-relative shipping lanes.
// Position and wake are sampled from the same timetable, even when off screen.
internal sealed partial class CoastViaduct
{
    sealed class SoundBoat
    {
        public Transform hull;
        public Vector3 centre,
            forward;
        public float canal,
            phase,
            elapsed;
        public bool twin;

        public Vector2 At(float seconds)
        {
            const float west = -476,
                east = -196,
                turn = 12;
            // Slow through each 12 metre turning basin. Match position and speed at
            // the transition between each straight and the semi-circular turn.
            const float cruise = 31,
                bend = 10;
            float t = Mathf.Repeat(seconds + phase, 2 * (cruise + bend));
            int sign = t < cruise + bend ? 1 : -1;
            if (sign < 0)
                t -= cruise + bend;
            float end = sign > 0 ? east : west;
            if (t < cruise)
            {
                float u = t / cruise;
                float approach = cruise * Mathf.PI * turn / (bend * (east - west));
                float s = Mathf.Lerp(u * u * (3 - 2 * u), u, approach);
                return new Vector2(end - sign * (east - west) * (1 - s), canal + sign * turn);
            }
            float angle = Mathf.PI * (t - cruise) / bend;
            return new Vector2(
                end + sign * turn * Mathf.Sin(angle),
                canal + sign * turn * Mathf.Cos(angle)
            );
        }
    }

    readonly List<SoundBoat> soundService = new List<SoundBoat>();
    const int WashRows = 21;
    Mesh soundWash;
    MeshRenderer washView;
    Vector3[] washVerts;
    Color32[] washTints;
    Vector3 washPivot;

    internal void BuildHarbourFleet()
    {
        // Hulls are shared across the services. A vessel is one opaque draw,
        // including all glass, railings, navigation lamps and rooftop machinery.
        var commuter = Track(SoundHull(true, M.Paint(0x11757b)));
        var launch = Track(SoundHull(false, M.Ember));
        var tender = Track(SoundHull(false, M.Paint(0x174367)));
        var lanes = new[] { 407f, 483f, 644f };
        for (int j = 0; j < lanes.Length; j++)
        {
            float canal = lanes[j];
            int count = j == 2 ? 3 : 4;
            var probe = new SoundBoat { canal = canal };
            bool navigable = true;
            // Skip a lane if a different world seed lifts a shoal into it.
            for (int k = 0; k < 164; k++)
                if (Terrain(probe.At(k * 0.5f)) > PlanetWater.SeaLevel - 0.46f)
                {
                    navigable = false;
                    break;
                }
            if (!navigable)
                continue;
            for (int i = 0; i < count; i++)
            {
                bool wide = (i + j) % 2 == 0;
                Mesh design = wide ? commuter : (i == 1 ? launch : tender);
                var hull = Child(
                    root,
                    wide ? "Saltglass express / twin hull" : "Harbour service / pilot launch"
                );
                hull.gameObject.AddComponent<MeshFilter>().sharedMesh = design;
                hull.gameObject.AddComponent<MeshRenderer>().sharedMaterial = metal;
                hull.gameObject.SetActive(false);
                soundService.Add(
                    new SoundBoat
                    {
                        hull = hull,
                        canal = canal,
                        twin = wide,
                        phase = 82f * i / count + 6.4f * j + 2.3f,
                    }
                );
            }
        }
        if (soundService.Count == 0)
            return;

        // Shared soft cards use scene depth to dissolve against the actual ocean.
        // Their vertices live alongside the channel to retain precision across rebases.
        int cards = WashRows * 4 * soundService.Count;
        washVerts = new Vector3[cards * 4];
        washTints = new Color32[cards * 4];
        var tex = new Vector2[cards * 4];
        var indices = new int[cards * 6];
        for (int i = 0; i < cards; i++)
        {
            int a = i * 4,
                b = i * 6;
            tex[a] = Vector2.zero;
            tex[a + 1] = Vector2.right;
            tex[a + 2] = Vector2.one;
            tex[a + 3] = Vector2.up;
            indices[b] = a;
            indices[b + 1] = a + 1;
            indices[b + 2] = a + 2;
            indices[b + 3] = a;
            indices[b + 4] = a + 2;
            indices[b + 5] = a + 3;
        }
        washPivot = Local(new Vector2(-336, 527), PlanetWater.SeaLevel);
        var wash = Child(root, "Ferry wakes / coalescing foam");
        wash.localPosition = washPivot;
        soundWash = Track(new Mesh { name = "Pelagos Sound / wash ribbons" });
        soundWash.MarkDynamic();
        soundWash.vertices = washVerts;
        soundWash.colors32 = washTints;
        soundWash.uv = tex;
        soundWash.triangles = indices;
        soundWash.bounds = new Bounds(Vector3.zero, Vector3.one * 600);
        wash.gameObject.AddComponent<MeshFilter>().sharedMesh = soundWash;
        washView = wash.gameObject.AddComponent<MeshRenderer>();
        washView.sharedMaterial = Track(new Material(Shader.Find("Orbit/VoyagerParticle")));
        washView.shadowCastingMode = ShadowCastingMode.Off;
        washView.receiveShadows = false;
        washView.enabled = false;
        TickHarbourFleet(0, Planet.body.P + washPivot, 2);
    }

    static Mesh SoundHull(bool twin, F stripe)
    {
        var m = new RoverMesh();
        var trim = M.Coat(0xcbd7d6, 0.33f, 0.72f);
        var bridge = M.Coat(0x193644, 0.51f, 0.91f, 0, 0.34f);
        var planks = M.Coat(0xad8656, 0.04f, 0.42f);
        var starboard = M.Coat(0x43ecaf, 0.12f, 0.44f, 0, 1.95f);
        float width = twin ? 2.51f : 1.43f,
            length = twin ? 7.64f : 4.35f,
            deck = twin ? 1.27f : 0.80f;
        // Chin and sheer are lofted independently. The twin hulls carry their
        // own rubbing strakes and meet at a single bridgedeck above the water.
        float pontoon = twin ? 0.72f : width;
        for (int i = 0; i < (twin ? 2 : 1); i++)
        {
            float offset = twin ? (i == 0 ? 1 : -1) * (width - pontoon) : 0;
            Vector3 Hull(float u, float t, float lip)
            {
                float a = u * Mathf.PI * 2;
                float prow = Mathf.Pow(t, 4);
                float top = deck + prow * 0.46f;
                float y =
                    0.5f
                    + Mathf.Sign(Mathf.Cos(a)) * Mathf.Pow(Mathf.Abs(Mathf.Cos(a)), 0.44f) * 0.5f;
                float x = Mathf.Sign(Mathf.Sin(a)) * Mathf.Pow(Mathf.Abs(Mathf.Sin(a)), 0.62f);
                float half = pontoon * (1 - 0.99f * prow) * (0.70f + 0.30f * y) + lip;
                return V(
                    offset + x * half,
                    Mathf.Lerp(-0.49f, top, y),
                    length * (t * 1.96f - 0.96f - 0.16f * prow * (1 - y))
                );
            }
            m.Surface(20, 22, (u, t) => Hull(u, t, 0), stripe, true, true);
            for (int k = 0; k < 20; k++)
                m.Face(
                    Hull(k / 20f, 0, 0),
                    Hull((k + 1) / 20f, 0, 0),
                    V(offset, 0.24f, -length * 0.96f),
                    V(offset, 0.24f, -length * 0.96f),
                    -Z,
                    stripe
                );
            for (int s = -1; s <= 1; s += 2)
            {
                float side = s > 0 ? 0.25f : 0.75f;
                m.Surface(
                    5,
                    18,
                    (u, t) => Hull(side + s * Mathf.Lerp(-0.164f, -0.03f, u), t, 0.02f),
                    M.Ceramic,
                    s > 0
                );
                m.Surface(
                    3,
                    18,
                    (u, t) => Hull(side + s * Mathf.Lerp(-0.07f, -0.04f, u), t, 0.04f),
                    M.Carbon,
                    s > 0
                );
            }
        }
        void Enclosure(float midZ, float halfZ, float w, float y, float h, F finish)
        {
            m.Shell(
                new[]
                {
                    new Vector4(w * 0.87f, y, y + h * 0.88f, midZ - halfZ),
                    new Vector4(w, y, y + h, midZ - halfZ * 0.86f),
                    new Vector4(w, y, y + h, midZ + halfZ * 0.69f),
                    new Vector4(w * 0.78f, y, y + h * 0.93f, midZ + halfZ * 0.91f),
                    new Vector4(w * 0.71f, y, y + h * 0.14f, midZ + halfZ),
                },
                finish,
                0.09f
            );
        }
        Enclosure(-0.09f * length, 0.84f * length, width, deck - 0.29f, 0.29f, trim);
        Enclosure(-0.09f * length, 0.82f * length, width * 0.94f, deck, 0.045f, planks);
        float cabin = twin ? 4.95f : 2.09f,
            ridge = twin ? 2.28f : 1.38f;
        Enclosure(0, cabin, width * 0.87f, deck, 0.67f, M.Ceramic);
        Enclosure(-0.04f, cabin * 0.977f, width * 0.84f, deck + 0.57f, ridge - 0.57f, bridge);
        float roof = deck + ridge;
        Enclosure(-0.25f, cabin * 1.02f, width * 0.91f, roof - 0.04f, 0.17f, M.Ceramic);
        Enclosure(-0.25f, cabin * 1.01f, width * 0.925f, roof - 0.075f, 0.056f, stripe);
        for (int s = -1; s <= 1; s += 2)
        {
            float side = s * width;
            for (int i = 0; i < (twin ? 8 : 4); i++)
            {
                float z = Mathf.Lerp(-0.82f, 0.64f, (float)i / (twin ? 7 : 3)) * cabin;
                m.Bar(
                    V(side * 0.84f, deck + 0.53f, z),
                    V(side * 0.84f, roof, z - 0.21f),
                    0.054f,
                    trim,
                    5
                );
            }
            m.Bar(
                V(side * 0.94f, deck + 0.57f, -length * 0.86f),
                V(side * 0.94f, deck + 0.57f, length * 0.44f),
                0.04f,
                M.Satin
            );
            for (int i = 0; i < 8; i++)
            {
                float z = length * (-0.86f + i * 1.3f / 7);
                m.Bar(
                    V(side * 0.94f, deck, z),
                    V(side * 0.94f, deck + 0.57f, z),
                    0.034f,
                    M.Satin,
                    5
                );
            }
            m.Bar(
                V(side * 0.94f, deck + 0.57f, length * 0.44f),
                V(side * 0.49f, deck + 0.69f, length * 0.761f),
                0.04f,
                M.Satin
            );
            m.Bar(
                V(side * 0.49f, deck + 0.69f, length * 0.761f),
                V(side * 0.49f, deck, length * 0.68f),
                0.034f,
                M.Satin
            );
            m.Box(
                V(side * 0.84f, roof + 0.16f, 0),
                V(0.14f, 0.126f, 0.34f),
                s < 0 ? M.Tail : starboard
            );
            m.Box(V(side * 0.63f, deck + 0.13f, cabin * 0.89f), V(0.38f, 0.09f, 0.09f), M.White);
            m.Box(V(side * 0.71f, deck - 0.15f, -length * 0.95f), V(0.32f, 0.12f, 0.1f), M.Tail);
            if (twin)
            {
                m.Box(V(side * 0.46f, roof + 0.16f, -1.53f), V(1.31f, 0.105f, 5.86f), M.Tub);
                for (int i = 0; i < 8; i++)
                {
                    float z = -4.1f + i * 0.70f;
                    m.Box(V(side * 0.46f, roof + 0.217f, z), V(1.22f, 0.025f, 0.626f), bridge);
                }
                // Open stern boarding area, two rows of benches and mooring fenders.
                for (int i = 0; i < 2; i++)
                {
                    m.Box(
                        V(side * 0.52f, deck + 0.35f, -5.44f - i * 0.66f),
                        V(1.36f, 0.34f, 0.37f),
                        stripe
                    );
                    m.Box(
                        V(side * 0.52f, deck + 0.59f, -5.64f - i * 0.66f),
                        V(1.36f, 0.44f, 0.07f),
                        trim
                    );
                }
                for (int i = 0; i < 3; i++)
                {
                    float z = -4.97f + i * 4.55f;
                    m.Bar(V(side, deck + 0.36f, z), V(side * 1.03f, deck - 0.31f, z), 0.025f, trim);
                    m.Oval(V(side * 1.04f, deck - 0.48f, z), V(0.27f, 0.57f, 0.27f), M.Sidewall);
                }
            }
            else
            {
                m.Box(V(side * 0.48f, deck + 0.28f, -3.14f), V(0.84f, 0.35f, 0.53f), M.Ceramic);
                m.Bar(
                    V(side * 0.52f, 0.16f, -4.24f),
                    V(side * 0.52f, 0.81f, -4.05f),
                    0.22f,
                    M.Tub,
                    8
                );
            }
        }
        if (twin)
        {
            Enclosure(2.38f, 1.43f, 1.37f, roof + 0.1f, 0.98f, bridge);
            Enclosure(2.32f, 1.55f, 1.48f, roof + 1.04f, 0.17f, trim);
        }
        m.Bar(V(0, roof, 0), V(0, roof + 1.91f, -0.64f), 0.067f, M.Satin);
        m.Bar(V(-0.61f, roof + 1.17f, -0.4f), V(0.61f, roof + 1.17f, -0.4f), 0.08f, M.Ceramic);
        m.Oval(V(0, roof + 1.91f, -0.64f), V(0.19f, 0.20f, 0.19f), M.Signal);
        return m.FinishMesh(twin ? "Vela / electric catamaran" : "Pipit / harbour launch");
    }

    internal int HarbourSailings => soundService.Count;
    internal float HarbourMetres { get; private set; }

    internal void TickHarbourFleet(float dt, Vector3 focus, int quality)
    {
        if (!soundWash)
            return;
        Vector3 camera = focus - Planet.body.P;
        int first = 0;
        int rows =
            quality == 0 ? 10
            : quality == 1 ? 16
            : WashRows;
        float visibilityRange =
            quality == 0 ? 395
            : quality == 1 ? 590
            : 845;
        float wakeRange =
            quality == 0 ? 160
            : quality == 1 ? 288
            : 447;
        foreach (var boat in soundService)
        {
            float t = boat.elapsed = Mathf.Repeat(boat.elapsed + dt, 82);
            var point = boat.At(t);
            Vector3 centre = Local(point, PlanetWater.SeaLevel);
            float sqDistance = (camera - centre).sqrMagnitude;
            float range = visibilityRange + (boat.hull.gameObject.activeSelf ? 36 : 0);
            bool visible = sqDistance < range * range;
            if (boat.hull.gameObject.activeSelf != visible)
                boat.hull.gameObject.SetActive(visible);
            if (!visible)
                continue;

            Vector3 radial = centre.normalized;
            Vector3 prior = Local(boat.At(t - 0.18f), PlanetWater.SeaLevel);
            Vector3 after = Local(boat.At(t + 0.18f), PlanetWater.SeaLevel);
            Vector3 forward = PlanetExpedition.SurfaceTangent(radial, after - prior);
            boat.centre = centre;
            boat.forward = forward;
            float bend = Vector3.SignedAngle(centre - prior, after - centre, radial);
            // Both heave and roll complete whole cycles before the timetable loops.
            float pulse = t * (Mathf.PI * 60 / 82) + boat.phase;
            float speed = Vector3.Distance(after, prior) / 0.36f;
            HarbourMetres += speed * dt;
            float buoyancy = boat.twin ? 0.048f : 0.079f;
            boat.hull.SetLocalPositionAndRotation(
                centre + radial * (buoyancy * Mathf.Sin(pulse) - 0.064f),
                Quaternion.LookRotation(forward, radial)
                    * Quaternion.Euler(
                        0.59f * Mathf.Cos(pulse) - speed * (boat.twin ? 0.04f : 0.13f),
                        0,
                        0.92f * Mathf.Sin(pulse * (22f / 30)) - bend * 0.88f
                    )
            );
            if (sqDistance > wakeRange * wakeRange)
                continue;
            float visibility = 1 - Smooth(wakeRange * 0.72f, wakeRange, Mathf.Sqrt(sqDistance));
            // Trace both propulsors and diverging bow wash along earlier positions.
            // Slower passage at the turnaround compresses the wake into a shorter arc.
            float half = boat.twin ? 2.48f : 1.38f;
            float length = boat.twin ? 7.64f : 4.35f;
            float force = Mathf.InverseLerp(1.5f, 10, speed);
            for (int row = 0; row < rows; row++)
            {
                float u = (float)row / (rows - 1);
                float past = t - u * (boat.twin ? 2.53f : 1.98f);
                var p = Local(boat.At(past), PlanetWater.SeaLevel);
                Vector3 axis = PlanetExpedition.SurfaceTangent(
                    p.normalized,
                    Local(boat.At(past + 0.1f), PlanetWater.SeaLevel) - p
                );
                Vector3 across = Vector3.Cross(p.normalized, axis);
                float ripple = Mathf.Sin(33 * u - pulse * 2);
                Vector3 at = p - washPivot + p.normalized * (0.11f + 0.048f * ripple);
                float width = (0.51f + u) * (1 + 0.11f * ripple);
                float alpha = (1 - u) * visibility * (0.35f + 0.61f * force);
                float depth = (1.31f + 0.26f * ripple + 0.55f * u) * (WashRows / (float)rows);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 outward = across * s;
                    Vector3 shoulder =
                        at
                        + axis * (length * (0.52f - u * 0.1f))
                        + outward * (half * 0.86f + u * (2.1f + 4.3f * force) + 0.18f * ripple);
                    Vector3 prop =
                        at - axis * length * 0.96f + outward * (half * 0.65f + u * 1.38f);
                    FoamCard(
                        ref first,
                        shoulder,
                        axis * depth - outward * 0.43f,
                        across * width,
                        alpha
                    );
                    FoamCard(ref first, prop, axis * depth, across * width * 1.64f, alpha * 0.77f);
                }
            }
        }
        washView.enabled = first > 0;
        if (first == 0)
            return;
        // Collapse unused vertices without changing mesh topology or allocating.
        System.Array.Clear(washVerts, first, washVerts.Length - first);
        soundWash.SetVertices(
            washVerts,
            0,
            washVerts.Length,
            MeshUpdateFlags.DontRecalculateBounds
        );
        soundWash.colors32 = washTints;
    }

    // A tapered capsule sheds the pilot around a moving bow. Only tangential
    // contact is permitted. A moving ferry never becomes a walkable floor.
    internal Vector3 ClearFerries(Vector3 world)
    {
        Vector3 local = world - Planet.body.P;
        foreach (var boat in soundService)
        {
            var delta = local - boat.centre;
            if (delta.sqrMagnitude > 144 || !boat.hull.gameObject.activeSelf)
                continue;
            var up = boat.centre.normalized;
            float height = Vector3.Dot(delta, up);
            float top = boat.twin ? 6.66f : 5.21f;
            if (height < -0.55f || height >= top)
                continue;
            float deck = boat.twin ? 2.24f : 1.72f;
            float cabin = Smooth(deck, top, height);
            float reach = Mathf.Lerp(boat.twin ? 5.42f : 3.08f, 0, cabin);
            float breadth = Mathf.Lerp(boat.twin ? 3.29f : 2.13f, 0.83f, cabin);
            var outboard =
                delta
                - height * up
                - boat.forward * Mathf.Clamp(Vector3.Dot(delta, boat.forward), -reach, reach);
            float distance = outboard.magnitude;
            if (distance >= breadth)
                continue;
            var direction =
                distance > 0.002f ? outboard / distance : Vector3.Cross(up, boat.forward);
            return world + direction * (breadth - distance);
        }
        return world;
    }

    void FoamCard(ref int first, Vector3 p, Vector3 along, Vector3 across, float alpha)
    {
        var tint = new Color32(196, 240, 235, (byte)(Mathf.Clamp01(alpha) * 255));
        washVerts[first] = p - along - across;
        washVerts[first + 1] = p - along + across;
        washVerts[first + 2] = p + along + across;
        washVerts[first + 3] = p + along - across;
        for (int i = 0; i < 4; i++)
            washTints[first++] = tint;
    }
}
