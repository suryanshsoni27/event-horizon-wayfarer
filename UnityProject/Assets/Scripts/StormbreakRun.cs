using System;
using UnityEngine;

// Only the mission clock, decisions and results enter the checkpoint. The flight path can be
// reconstructed from Pelagos and the instant at which the crew finished the power transfer.
[Serializable]
public struct StormbreakRun
{
    public enum Phase
    {
        Idle,
        Corridor,
        Rendezvous,
        Escort,
        Success,
        Failed,
    }

    public enum Failure
    {
        None,
        SignalLost,
        TimeExpired,
        ShipLost,
    }

    public enum Event
    {
        None,
        Gate,
        Contact,
        Linked,
        Rescued,
        Lost,
    }

    public const int GateCount = 3;
    public const float LinkRadius = 22f,
        MaxLinkSpeed = 10f,
        LinkSeconds = 3.25f,
        TimeLimit = 210f;
    public const int RewardAlloy = 90,
        RewardScience = 35;
    public Phase phase;
    public Failure failure;
    public int gate,
        victories,
        lastRank,
        bestRank;
    public float elapsed,
        bestTime,
        link,
        escort,
        integrity,
        exposure;
    public float phaseTime,
        pickupClock,
        convoySpeed;
    public bool IsLive =>
        phase == Phase.Corridor || phase == Phase.Rendezvous || phase == Phase.Escort;

    public void StandDown()
    {
        this = new StormbreakRun
        {
            victories = victories,
            bestRank = bestRank,
            bestTime = bestTime,
        };
    }

    public void Begin()
    {
        StandDown();
        phase = Phase.Corridor;
        integrity = 1;
    }

    public static string RankName(int rank)
    {
        switch (rank)
        {
            case 1:
                return "Bronze";
            case 2:
                return "Silver";
            case 3:
                return "Gold";
            default:
                return "Unranked";
        }
    }

    public static string FailureText(Failure reason)
    {
        switch (reason)
        {
            case Failure.SignalLost:
                return "The relief shuttle lost the approach signal.";
            case Failure.TimeExpired:
                return "The safe approach window closed.";
            case Failure.ShipLost:
                return "Dawnport recovered your escape capsule.";
            default:
                return "";
        }
    }

    public bool Validate()
    {
        if (
            phase < Phase.Idle
            || phase > Phase.Failed
            || failure < Failure.None
            || failure > Failure.ShipLost
            || gate < 0
            || gate > GateCount
            || victories < 0
            || victories > 1000000
            || lastRank < 0
            || lastRank > bestRank
            || bestRank < 0
            || bestRank > 3
            || !InRange(elapsed, TimeLimit)
            || !InRange(phaseTime, elapsed)
            || !InRange(pickupClock, elapsed)
            || !InRange(link, 1)
            || !InRange(escort, 1)
            || !InRange(integrity, 1)
            || !InRange(exposure, 1)
            || !InRange(convoySpeed, 16)
            || !InRange(bestTime, TimeLimit)
            || (victories == 0) != (bestRank == 0)
            || (victories == 0) != (bestTime == 0)
            || (phase == Phase.Failed) != (failure != Failure.None)
        )
            return false;
        switch (phase)
        {
            case Phase.Idle:
                return gate == 0 && elapsed == 0 && link == 0 && escort == 0 && lastRank == 0;
            case Phase.Corridor:
                return gate < GateCount
                    && integrity > 0
                    && link == 0
                    && escort == 0
                    && lastRank == 0;
            case Phase.Rendezvous:
                return gate == GateCount && integrity > 0 && escort == 0 && lastRank == 0;
            case Phase.Escort:
                return gate == GateCount && link == 1 && integrity > 0 && lastRank == 0;
            case Phase.Success:
                return gate == GateCount
                    && escort == 1
                    && integrity > 0
                    && lastRank > 0
                    && victories > 0;
            default:
                return lastRank == 0;
        }
    }

    static bool InRange(float value, float max) => value >= 0 && value <= max;

    public Event Lose(Failure reason)
    {
        if (!IsLive || reason == Failure.None)
            return Event.None;
        phase = Phase.Failed;
        failure = reason;
        return Event.Lost;
    }

    public Event Advance(
        StormbreakCourse course,
        float dt,
        Vector3 before,
        Vector3 now,
        Vector3 velocity,
        bool flying
    )
    {
        if (!IsLive || dt <= 0)
            return Event.None;
        elapsed = Mathf.Min(TimeLimit, elapsed + dt);
        phaseTime = Mathf.Min(elapsed, phaseTime + dt);
        if (elapsed >= TimeLimit)
            return Lose(Failure.TimeExpired);
        if ((now - course.Launch).sqrMagnitude > 1800 * 1800)
            return Lose(Failure.SignalLost);
        switch (phase)
        {
            case Phase.Corridor:
                if (!flying || !course.Crossed(gate, before, now, velocity, dt))
                    return Event.None;
                gate++;
                if (gate < GateCount)
                    return Event.Gate;
                phase = Phase.Rendezvous;
                phaseTime = 0;
                return Event.Contact;
            case Phase.Rendezvous:
                var contact = course.Contact(elapsed);
                bool matched = flying && CanLink(contact, now, velocity);
                link = Mathf.Clamp01(link + dt * (matched ? 1 : -1.35f) / LinkSeconds);
                if (link < 1)
                    return Event.None;
                pickupClock = elapsed;
                convoySpeed = contact.velocity.magnitude;
                phase = Phase.Escort;
                phaseTime = 0;
                return Event.Linked;
            default:
                return EscortStep(course, dt, now, flying);
        }
    }

    Event EscortStep(StormbreakCourse course, float dt, Vector3 now, bool flying)
    {
        var transport = course.Convoy(pickupClock, escort, convoySpeed);
        float storm = StormStrength();
        bool covered =
            flying
            && (now - transport.dock).sqrMagnitude
                <= FormationRadius(storm) * FormationRadius(storm);
        // The pilot gets a few seconds to rejoin after every missed turn. The shuttle throttles
        // back when the link drops instead of leaving a recovering pilot further and further behind.
        exposure = Mathf.MoveTowards(
            exposure,
            covered ? 0 : 1,
            dt * (covered ? 0.48f : 0.23f + storm * 0.07f)
        );
        integrity = Mathf.Clamp01(
            integrity + dt * (covered ? 0.007f : -(0.027f + 0.043f * storm) * exposure)
        );
        if (integrity <= 0)
            return Lose(Failure.SignalLost);
        float targetSpeed = covered ? Mathf.Lerp(9.5f, 14, escort) : 3.2f;
        convoySpeed = Mathf.MoveTowards(convoySpeed, targetSpeed, dt * 2.2f);
        escort = Mathf.Min(1, escort + dt * convoySpeed / Mathf.Max(1, transport.pathRate));
        if (escort < 1 || !covered)
            return Event.None;
        phase = Phase.Success;
        if (victories < 1000000)
            victories++;
        lastRank =
            integrity >= 0.82f && elapsed <= 112 ? 3
            : integrity >= 0.50f && elapsed <= 165 ? 2
            : 1;
        bestRank = Mathf.Max(bestRank, lastRank);
        bestTime = bestTime > 0 ? Mathf.Min(bestTime, elapsed) : elapsed;
        return Event.Rescued;
    }

    public static bool CanLink(
        StormbreakCourse.Flight transport,
        Vector3 position,
        Vector3 velocity
    ) =>
        (position - transport.dock).sqrMagnitude <= LinkRadius * LinkRadius
        && (velocity - transport.velocity).sqrMagnitude <= MaxLinkSpeed * MaxLinkSpeed;

    public static float FormationRadius(float storm) => Mathf.Lerp(53, 32, storm);

    public float StormStrength()
    {
        if (phase == Phase.Success || phase == Phase.Idle)
            return 0;
        if (phase != Phase.Escort && phase != Phase.Failed)
            return 0.22f + 0.16f * Mathf.Sin(elapsed * 0.17f);
        float first = Mathf.Clamp01(1 - Mathf.Abs(escort - 0.31f) / 0.16f);
        float second = Mathf.Clamp01(1 - Mathf.Abs(escort - 0.74f) / 0.21f);
        float crest = Mathf.Max(first * 0.82f, second);
        return Mathf.Lerp(0.20f, 1, crest * crest * (3 - 2 * crest));
    }
}

// Flight geometry is planet-relative. No world-space Unity transform lives in a checkpoint.
public sealed class StormbreakCourse
{
    public readonly struct Flight
    {
        public readonly Vector3 position,
            forward,
            up,
            velocity,
            dock;
        public readonly float pathRate;

        public Flight(Vector3 position, Vector3 tangent, float speed)
        {
            this.position = position;
            pathRate = tangent.magnitude;
            forward = tangent / Mathf.Max(0.0001f, pathRate);
            Vector3 right = Vector3.Cross(position.normalized, forward).normalized;
            up = Vector3.Cross(forward, right).normalized;
            velocity = forward * speed;
            dock = position - right * 15 - forward * 4;
        }
    }

    readonly Vector3[] gates;
    readonly Vector3[] normals;
    readonly Vector3 holding,
        finalApproach;
    public readonly Vector3 Launch,
        Port;

    public StormbreakCourse(PlanetExpedition.Planet planet)
    {
        Launch = Over(planet, -4, 116, 80);
        gates = new[]
        {
            Over(planet, -12, 237, 89),
            Over(planet, -72, 354, 100),
            Over(planet, -18, 483, 110),
        };
        normals = new Vector3[gates.Length];
        for (int i = 0; i < gates.Length; i++)
            normals[i] = (gates[i] - (i == 0 ? Launch : gates[i - 1])).normalized;
        holding = Over(planet, 66, 550, 115);
        finalApproach = Over(planet, 116, 228, 81);
        Port = Over(planet, 36, 111, 62);
    }

    static Vector3 Over(PlanetExpedition.Planet planet, float x, float z, float clearance) =>
        DawnportLayout.Ground(planet, new Vector2(x, z), clearance);

    public Vector3 Beacon(int index) => gates[index];

    public Vector3 GateForward(int index) => normals[index];

    public static float GateRadius(int index) => 36 - index * 2;

    public bool Crossed(int index, Vector3 before, Vector3 after, Vector3 velocity, float dt)
    {
        Vector3 normal = normals[index],
            movement = after - before;
        float advance = Vector3.Dot(movement, normal);
        float from = Vector3.Dot(before - gates[index], normal);
        if (
            from >= 0
            || from + advance < 0
            || Vector3.Dot(velocity, normal) < 0.6f
            || movement.sqrMagnitude > Mathf.Pow(2 + velocity.magnitude * dt * 1.4f, 2)
        )
            return false;
        Vector3 atPlane = before + movement * (-from / advance);
        float radius = GateRadius(index);
        return (atPlane - gates[index]).sqrMagnitude <= radius * radius;
    }

    public Flight Contact(float clock)
    {
        float angle = clock * 0.17f;
        Vector3 east = DawnportLayout.Right,
            north = DawnportLayout.Forward,
            up = DawnportLayout.Up;
        Vector3 position =
            holding
            + east * (13 * Mathf.Sin(angle))
            + north * (19 * Mathf.Cos(angle))
            + up * (1.5f * Mathf.Sin(angle * 2));
        Vector3 velocity =
            east * (2.21f * Mathf.Cos(angle))
            - north * (3.23f * Mathf.Sin(angle))
            + up * (0.51f * Mathf.Cos(angle * 2));
        return new Flight(position, velocity, velocity.magnitude);
    }

    public Flight Convoy(float pickup, float t, float speed)
    {
        var start = Contact(pickup);
        Vector3 a = start.position,
            b = a + start.forward * 76,
            c = finalApproach,
            d = Port;
        float s = 1 - t;
        Vector3 p = s * s * s * a + 3 * s * s * t * b + 3 * s * t * t * c + t * t * t * d;
        Vector3 tangent = 3 * (s * s * (b - a) + 2 * s * t * (c - b) + t * t * (d - c));
        return new Flight(p, tangent, speed);
    }
}

public struct StormbreakFrame
{
    public StormbreakRun.Phase phase;
    public Vector3 transport,
        forward,
        up,
        transportVelocity,
        objective,
        nextGate,
        gateForward,
        nextGateForward,
        dock,
        port;
    public bool hasNextGate,
        inFormation,
        linkReady;
    public int gate;
    public float gateRadius,
        link,
        escort,
        integrity,
        storm,
        elapsed,
        distance,
        relativeSpeed,
        exposure,
        formationRadius,
        timeLeft;
}
