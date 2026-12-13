using System;
using UnityEngine;

public enum QuayInterval
{
    Freight,
    Caution,
    Clearing,
    Walk,
    Finishing,
}

public enum QuayShift
{
    NightWatch,
    FirstShift,
    DockShift,
    Lunch,
    SecondShift,
    Supper,
}

internal enum QuayAct
{
    Street,
    Pour,
    Receive,
    Cup,
    Carry,
    Load,
    Inspect,
    Rest,
}

internal enum QuayStop
{
    Home,
    SouthCurb,
    NorthCurb,
    CafeDoor,
    QueueBack,
    QueueNext,
    Counter,
    Bar,
    Awning,
    Boardwalk,
    Warehouse,
    Crane,
    Street,
    Terrace,
    CafeExit,
    HomeCover,
    RampHead,
    RampFoot,
    BarAisle,
    LobbyWalk,
}

[Serializable]
public sealed class FirstLightCivicState
{
    [Serializable]
    public sealed class Resident
    {
        public Vector2 position,
            velocity,
            heading;
        public int node,
            next,
            itinerary,
            ticket;
        public float dwell,
            gait;
        public bool cup,
            cargo,
            shelter,
            crossing;
    }

    public int version,
        served,
        deliveries,
        nextTicket,
        pedestrianPhases,
        vehiclePasses;
    public float minutes = 372,
        elapsed,
        phaseTime,
        service;
    public QuayInterval interval;
    public Resident[] people;
    public float[] cartDistance,
        cartSpeed;

    static bool Finite(float n) => !float.IsNaN(n) && !float.IsInfinity(n);

    static bool VectorOK(Vector2 v) =>
        Finite(v.x) && Finite(v.y) && Mathf.Abs(v.x) < 2048 && Mathf.Abs(v.y) < 2048;

    public static bool Valid(FirstLightCivicState state) => state == null || state.Validate();

    public bool Validate()
    {
        if (version == 0)
            return (people == null || people.Length == 0)
                && (cartDistance == null || cartDistance.Length == 0)
                && (cartSpeed == null || cartSpeed.Length == 0);
        if (
            version != 1
            || people == null
            || people.Length != FirstLightCivic.Count
            || cartDistance == null
            || cartSpeed == null
            || cartDistance.Length != 2
            || cartSpeed.Length != 2
            || !Finite(minutes)
            || minutes < 0
            || minutes >= 1440
            || !Finite(elapsed)
            || elapsed < 0
            || !Finite(phaseTime)
            || phaseTime < 0
            || !Finite(service)
            || service < 0
            || !Enum.IsDefined(typeof(QuayInterval), interval)
            || nextTicket < 0
            || served < 0
            || deliveries < 0
            || pedestrianPhases < 0
            || vehiclePasses < 0
        )
            return false;
        foreach (var a in people)
            if (
                a == null
                || !VectorOK(a.position)
                || !VectorOK(a.velocity)
                || !VectorOK(a.heading)
                || a.node < 0
                || a.node >= FirstLightCivic.StopCount
                || a.next < 0
                || a.next >= FirstLightCivic.StopCount
                || a.itinerary < 0
                || a.ticket < 0
                || a.ticket > nextTicket
                || !Finite(a.dwell)
                || a.dwell < 0
                || !Finite(a.gait)
            )
                return false;
        for (int i = 0; i < 2; i++)
            if (
                !Finite(cartDistance[i])
                || cartDistance[i] < 0
                || cartDistance[i] >= FirstLightCivic.Circuit
                || !Finite(cartSpeed[i])
                || cartSpeed[i] < 0
                || cartSpeed[i] > 10
            )
                return false;
        return true;
    }
}
