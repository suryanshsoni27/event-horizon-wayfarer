using UnityEngine;
using UnityEngine.Rendering;
using F = RoverMesh.Finish;
using M = MotorPanels;

internal sealed partial class CoastViaduct
{
    // The local Crosswind line stops at two elevator platforms on the south side of
    // Sound Bridge. Express traffic has a separate high corridor above the masts.
    sealed class SkyCab
    {
        public Transform hull,
            thrust;
        public bool large;
    }

    const float LandingRail = 27;
    static readonly Vector2 QuayEast = new Vector2(-141, 409);
    static readonly Vector2 QuayWest = new Vector2(-525, 409);
    static readonly F marineGreen = M.Coat(0x54efc3, 0.2f, 0.53f, 0, 3);
    static readonly F litPane = M.Coat(0xffd6a2, 0.15f, 0.56f, 0, 0.64f);
    static readonly F polarGlass = M.Coat(0x163341, 0.47f, 0.92f, 0, 0.18f);
    readonly SkyCab[] aircars = new SkyCab[13];
    float transitSeconds;

    // Discs have deck plating, a rubbed bronze rim, lens lights and a dark service
    // shaft visible from the water. The outer band defines the clearance for the fins.
    void TransferPier(Vector2 site)
    {
        var p = Local(site, LandingRail);
        var up = p.normalized;
        var rotation = Quaternion.LookRotation(
            PlanetExpedition.SurfaceTangent(up, DawnportLayout.Forward),
            up
        );
        var b = new RoverMesh();
        b.Turned(
            Vector3.zero,
            new[]
            {
                new Vector2(4.1f, -32),
                new Vector2(4.1f, -27.45f),
                new Vector2(2.48f, -25.75f),
                new Vector2(2.48f, -20),
                new Vector2(1.88f, -18.3f),
                new Vector2(1.88f, -5),
                new Vector2(4.5f, -1),
                new Vector2(7.75f, -0.93f),
                new Vector2(7.75f, -0.21f),
                new Vector2(7.39f, 0),
                new Vector2(0.001f, 0),
            },
            32,
            beam
        );
        b.Bar(-Y * 27, -Y * 26.51f, 4.25f, bronze, 24);
        b.Bar(-Y * 24, -Y * 20, 2.54f, glazing, 24);
        b.Bar(-Y * 19.19f, -Y * 19, 2.53f, blue, 24);
        b.Bar(-Y * 15, -Y * 6, 1.93f, glazing, 20);
        b.Bar(-Y * 0.72f, -Y * 0.56f, 7.79f, bronze, 32);
        b.Bar(-Y * 0.41f, -Y * 0.29f, 7.79f, blue, 32);
        for (int j = 0; j < 24; j++)
        {
            Vector3 Spoke(int i) => Quaternion.Euler(0, i * 15, 0) * Z;
            var a = Spoke(j);
            var next = Spoke(j + 1);
            b.Face(
                a * 6.8f + Y * 0.012f,
                next * 6.8f + Y * 0.012f,
                next * 7.15f + Y * 0.012f,
                a * 7.15f + Y * 0.012f,
                Y,
                j % 3 == 0 ? M.Ember : M.Ceramic
            );
            b.Lens(a * 7.25f + Y * 0.034f, Y, 0.105f, j % 2 == 0 ? M.White : M.Signal);
            if (j % 3 != 0)
                continue;
            b.Bar(a * 1.8f - Y * 7, a * 6.83f - Y * 0.77f, 0.29f, wall);
            b.Bar(a * 2.43f - Y * 23, a * 1.78f - Y * 5, 0.21f, bronze);
            b.Oval(a * 7.64f - Y * 0.48f, V(0.45f, 0.38f, 0.45f), M.Signal);
        }
        for (int s = -1; s <= 1; s += 2)
        {
            b.Box(X * (1.85f * s) + Y * 0.01f, V(0.18f, 0.025f, 6.7f), M.Ceramic);
            b.Box(X * (2.28f * s) + Y * 0.01f, V(0.06f, 0.024f, 6.7f), M.Signal);
        }
        b.Box(Y * 0.01f, V(3.59f, 0.028f, 0.22f), M.Ceramic);
        Fit(root, "Sound Bridge / elevated ferry landing", b, p, rotation);
        RegisterAirBlock(p - up, rotation, 7.5f, 7.5f, 1);
        RegisterAirBlock(p - up * 31, rotation, 2.64f, 2.64f, 30);
    }

    // Pressed hull, offset window belt and twin swept booms. +Z is the bow.
    // The short wheelbase variant has a bubble canopy and a rear luggage cowl.
    static RoverMesh SkyBody(bool express, F paint)
    {
        var b = new RoverMesh();
        float rear = express ? -5.65f : -3.7f;
        float prow = express ? 5.9f : 4.42f;
        b.Shell(
            new[]
            {
                new Vector4(0.85f, -0.21f, 0.42f, rear),
                new Vector4(1.34f, -0.66f, 0.58f, rear + 1.3f),
                new Vector4(1.62f, -0.86f, 0.31f, -1.65f),
                new Vector4(1.62f, -0.84f, 0.27f, 1.72f),
                new Vector4(1.42f, -0.57f, 0.22f, prow - 1.5f),
                new Vector4(0.82f, -0.36f, 0.18f, prow - 0.29f),
                new Vector4(0.42f, -0.18f, 0.05f, prow),
            },
            paint,
            0.32f
        );
        b.Shell(
            new[]
            {
                new Vector4(0.86f, 0.31f, 0.42f, rear + 0.32f),
                new Vector4(1.28f, 0.26f, 1.24f, rear + 1.75f),
                new Vector4(1.54f, 0.16f, 1.37f, -1.5f),
                new Vector4(1.54f, 0.14f, 1.28f, 1.5f),
                new Vector4(1.34f, 0.13f, 1.08f, prow - 2.33f),
                new Vector4(0.82f, 0.11f, 0.23f, prow - 0.35f),
            },
            polarGlass,
            0.29f
        );
        b.Shell(
            new[]
            {
                new Vector4(0.88f, 0.39f, 0.54f, rear),
                new Vector4(1.18f, 1.03f, 1.36f, rear + 1.68f),
                new Vector4(1.19f, 1.21f, 1.49f, -1.53f),
                new Vector4(1.2f, 1.11f, 1.37f, 1.14f),
                new Vector4(0.81f, 1.04f, 1.08f, 1.86f),
            },
            express ? M.Ceramic : M.Tub
        );
        b.Shell(
            new[]
            {
                new Vector4(0.78f, -0.59f, -0.28f, rear + 0.49f),
                new Vector4(1.13f, -1.01f, -0.58f, -1.63f),
                new Vector4(0.93f, -0.96f, -0.61f, 1.94f),
                new Vector4(0.42f, -0.41f, -0.28f, prow - 0.25f),
            },
            M.Carbon
        );
        for (int s = -1; s <= 1; s += 2)
        {
            var side = s * X;
            // Wing boxes swept to the duct pivots. Navigation lamps follow the tips.
            M.Panel(
                b,
                Y,
                0.28f,
                paint,
                M.Tub,
                V(s * 1.1f, -0.09f, 1.4f),
                V(s * 2.81f, -0.09f, 0.36f),
                V(s * 2.82f, -0.09f, -1.15f),
                V(s * 1.14f, -0.09f, -2.36f)
            );
            b.Bar(
                side * 1.53f - Y * 0.23f - Z * 1.74f,
                side * 2.87f - Y * 0.06f - Z * 0.54f,
                0.198f,
                M.Satin,
                8
            );
            b.Bar(side * 2.37f, side * 2.91f, 0.192f, M.Tub, 10);
            b.Bar(V(s * 1.57f, 0.11f, -1.77f), V(s * 1.57f, 0.11f, 1.64f), 0.083f, M.Ember);
            b.Bar(V(s * 1.39f, 1.13f, 1.34f), V(s * 1.62f, 0.1f, 1.58f), 0.077f, paint);
            b.Bar(V(s * 1.25f, 1.11f, 1.58f), V(s * 0.92f, 0.18f, prow - 0.44f), 0.057f, M.Tub);
            b.Bar(
                V(s * 1.41f, -0.14f, prow - 1.45f),
                V(s * 0.78f, -0.1f, prow - 0.22f),
                0.068f,
                M.White,
                8
            );
            b.Box(V(s * 0.66f, 0.07f, rear), V(0.37f, 0.15f, 0.075f), M.Tail);
            b.Box(V(s * 0.87f, -1.19f, 0), V(0.22f, 0.16f, 4.65f), M.Carbon);
            for (int k = -1; k <= 1; k += 2)
                b.Bar(
                    V(s * 0.67f, -0.74f, k * 1.3f),
                    V(s * 0.87f, -1.19f, k * 1.65f),
                    0.105f,
                    M.Satin
                );
            if (express)
            {
                for (int j = 0; j < 6; j++)
                {
                    float z = 1.14f - j * 0.83f;
                    float x = z < -1.52f ? 1.545f + (z + 1.51f) * 0.1f : 1.545f;
                    b.Box(
                        V(s * x, 0.682f, z),
                        V(0.084f, 0.47f, 0.66f),
                        j % 3 == 0 ? blue : litPane
                    );
                    b.Bar(
                        V(s * x, 0.3f, z - 0.39f),
                        V(s * (x - 0.15f), 1.24f, z - 0.39f),
                        0.044f,
                        M.Satin
                    );
                }
            }
            var rake = V(s, 0.09f, 0).normalized;
            M.Panel(
                b,
                rake,
                0.22f,
                paint,
                M.Carbon,
                V(s * 1.17f, 0.36f, rear + 2.15f),
                V(s * 1.09f, 0.5f, rear + 0.02f),
                V(s * 1.27f, 2.13f, rear - 0.36f),
                V(s * 1.36f, 2.19f, rear + 0.18f)
            );
            b.Bar(
                V(s * 1.27f, 2.13f, rear - 0.36f),
                V(s * 1.36f, 2.19f, rear + 0.18f),
                0.072f,
                s == 1 ? marineGreen : M.Tail
            );
            b.Lens(V(s * 1.24f, -0.62f, 0.79f), -Y, 0.115f, M.White);
        }
        b.Bar(V(0, 1.41f, -1.19f), V(0, 1.96f, -1.67f), 0.044f, M.Satin);
        b.Oval(V(0, 1.96f, -1.67f), V(0.21f, 0.14f, 0.24f), M.Signal);
        return b;
    }

    static RoverMesh TiltFans()
    {
        var b = new RoverMesh();
        for (int side = -1; side <= 1; side += 2)
        {
            var axis = side * X * 3.8f;
            b.Turned(
                axis,
                new[]
                {
                    new Vector2(0.81f, -0.45f),
                    new Vector2(0.98f, -0.42f),
                    new Vector2(1.11f, 0.08f),
                    new Vector2(1.06f, 0.38f),
                    new Vector2(0.93f, 0.52f),
                    new Vector2(0.79f, 0.48f),
                    new Vector2(0.71f, 0.28f),
                    new Vector2(0.73f, -0.39f),
                    new Vector2(0.81f, -0.45f),
                },
                18,
                M.Satin
            );
            b.Bar(axis - Y * 0.24f, axis - Y * 0.11f, 1.04f, M.Ember, 18);
            b.Lens(axis + Y * 0.096f, Y, 0.786f, M.Seam, 18);
            b.Lens(axis - Y * 0.3f, -Y, 0.77f, blue, 18);
            b.Lens(axis - Y * 0.32f, -Y, 0.5f, M.White, 18);
            b.Lens(axis - Y * 0.34f, -Y, 0.32f, polarGlass, 18);
            b.Oval(
                axis + X * side * 1.073f,
                V(0.31f, 0.22f, 0.23f),
                side == 1 ? marineGreen : M.Tail
            );
            for (int i = 0; i < 10; i++)
            {
                var direction = Quaternion.Euler(0, 36 * i, 0) * X;
                b.Bar(axis + Y * 0.122f, axis + direction * 0.765f + Y * 0.123f, 0.068f, M.Tub, 4);
            }
            b.Oval(axis + Y * 0.181f, V(0.46f, 0.41f, 0.46f), M.Satin);
        }
        return b;
    }

    internal void BuildSkyTransit()
    {
        TransferPier(QuayEast);
        TransferPier(QuayWest);
        Mesh Store(RoverMesh shape, string label)
        {
            Triangles += shape.Triangles;
            return Track(shape.FinishMesh(label));
        }
        var shuttle = Store(SkyBody(true, M.Paint(0x237483)), "Crosswind / passenger cabin");
        var postal = Store(SkyBody(false, M.Ember), "Courier / thermoplastic shell");
        var pearl = Store(SkyBody(false, M.Ceramic), "Quay taxi / ivory");
        var tilt = Store(TiltFans(), "Crosswind / pivot fans");

        // Geometry and coatings are shared across the whole fleet. The fan axis
        // goes through the common hinge, allowing both nacelles to tilt in one draw.
        Transform Instance(Transform parent, Mesh part, bool local)
        {
            var t = Child(parent, part.name);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = part;
            var r = t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial = metal;
            r.shadowCastingMode = local ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.lightProbeUsage = LightProbeUsage.Off;
            return t;
        }

        for (int i = 0; i < aircars.Length; i++)
        {
            bool large = i < 2 || i >= 5 && i % 2 == 1;
            var aircraft = new SkyCab { large = large };
            aircraft.hull = Instance(
                root,
                large ? shuttle
                    : i % 4 == 0 ? postal
                    : pearl,
                i < 5
            );
            aircraft.thrust = Instance(aircraft.hull, tilt, i < 5);
            aircraft.hull.localScale = Vector3.one * (large ? (i < 2 ? 1 : 1.56f) : 0.64f);
            aircraft.hull.gameObject.SetActive(false);
            aircars[i] = aircraft;
        }
    }

    void SkyPosition(
        SkyCab vessel,
        Vector3 local,
        float yaw,
        float pitch,
        float bank,
        float tilt,
        Vector3 focus,
        int quality
    )
    {
        float range =
            quality <= 0 ? 405
            : quality == 1 ? 590
            : 795;
        if (vessel.large)
            range *= 1.38f;
        var go = vessel.hull.gameObject;
        if (go.activeSelf)
            range += 48;
        bool nearby = (local - focus).sqrMagnitude < range * range;
        if (nearby != go.activeSelf)
            go.SetActive(nearby);
        if (!nearby)
            return;
        var up = local.normalized;
        var tangent = PlanetExpedition.SurfaceTangent(up, DawnportLayout.Forward);
        vessel.hull.localPosition = local;
        vessel.hull.localRotation =
            Quaternion.LookRotation(tangent, up) * Quaternion.Euler(pitch, yaw, -bank);
        vessel.thrust.localRotation = Quaternion.Euler(tilt, 0, 0);
    }

    void SoundCrossing(int i, float seconds, Vector3 focus, int quality)
    {
        bool liner = i < 2;
        float halfCycle = liner ? 31 : 21;
        // Opposite pairs meet in the wide mid-channel. Staggering the
        // low pair would bring their wingtips together near the turns.
        float offset =
            liner ? i + 0.164f
            : i == 2 ? 0.49f
            : i == 3 ? 1.49f
            : 0.99f;
        float t = seconds / halfCycle + offset;
        bool west = Mathf.Repeat(t, 2) < 1;
        float direction = west ? -1 : 1;
        float phase = Mathf.Repeat(t, 1);
        // VTOL exchange. Slew while hovering, depart in a dedicated altitude
        // lane, level out, brake, then descend onto the opposite perch.
        float h = Mathf.Min(phase, 1 - phase);
        float airborne = Smooth(0.026f, 0.209f, h);
        float cruise = Smooth(0.128f, 0.31f, h);
        float u = Smooth(0.139f, 0.86f, phase);
        float arc = Mathf.Sin(u * Mathf.PI);
        float turn = Smooth(0.046f, 0.145f, phase);
        float yaw = 90 * direction + (turn - 1) * 180;
        float bank = direction * 24 * Mathf.Sin(turn * Mathf.PI);
        float pitch = (phase - 0.5f) * (-8) * Mathf.Sin(cruise * Mathf.PI);
        // Account for the lateral bow in the route. Blend the heading correction
        // in only away from the stops, where the full tangent is well defined.
        float bend = liner ? (west ? 11 : 1) : direction * (-5);
        yaw -=
            direction
            * cruise
            * Mathf.Atan2(Mathf.PI * bend * Mathf.Cos(Mathf.PI * u), liner ? 384 : 314)
            * Mathf.Rad2Deg;
        bank += direction * bend * 0.62f * arc;
        Vector2 p = Vector2.Lerp(QuayEast, QuayWest, west ? u : 1 - u);
        float altitude;
        if (liner)
        {
            p.y += arc * bend;
            altitude = LandingRail + 1.27f + airborne * (west ? 29 : 18) + arc * 4.2f;
        }
        else
        {
            // Taxis turn back before the pylons. A lower outbound lane leaves
            // the passenger liners' departure and arrival columns unobstructed.
            p.x = Mathf.Lerp(-333, p.x, 0.818f);
            p.y += 6 + arc * bend;
            altitude = 24.2f + 2.3f * Mathf.Sin(phase * 2 * Mathf.PI) + direction * 3.7f * arc;
            if (i == 4)
                altitude += 58;
        }
        SkyPosition(aircars[i], Local(p, altitude), yaw, pitch, bank, cruise * 70, focus, quality);
    }

    void Overflight(int i, float seconds, Vector3 focus, int quality)
    {
        // Four independent elliptical routes between the quays, the industrial
        // apron and the outer settlements. Helms follow the analytic tangent.
        int lane = (i - 5) / 2;
        float a = seconds * (0.036f + lane * 0.007f) + lane * 1.73f + (i % 2) * Mathf.PI;
        var centre = lane switch
        {
            0 => new Vector2(-482, 772),
            1 => new Vector2(163, 125),
            2 => new Vector2(-539, -291),
            _ => new Vector2(326, 867),
        };
        float along = 633 + 37 * lane;
        float across = 379 + lane * 31;
        float tilt = lane * 1.79f;
        var axis = new Vector2(Mathf.Cos(tilt), Mathf.Sin(tilt));
        var normal = new Vector2(-axis.y, axis.x);
        var p = centre + axis * (along * Mathf.Cos(a)) + normal * (across * Mathf.Sin(a));
        var v = normal * (across * Mathf.Cos(a)) - axis * (along * Mathf.Sin(a));
        float yaw = Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
        float bank = -Mathf.Lerp(13, 3, Mathf.Abs(Mathf.Sin(a)));
        var local = Local(p, 263 + lane * 24 + 5 * Mathf.Sin(2 * a));
        SkyPosition(aircars[i], local, yaw, -2, bank, 74, focus, quality);
    }

    internal void TickSkyTransit(float dt, Vector3 focus, int quality)
    {
        if (!HasSound)
            return;
        transitSeconds += dt;
        var eye = focus - Planet.body.P;
        for (int i = 0; i < aircars.Length; i++)
        {
            if (i < 5)
                SoundCrossing(i, transitSeconds, eye, quality);
            else
                Overflight(i, transitSeconds, eye, quality);
        }
    }
}
