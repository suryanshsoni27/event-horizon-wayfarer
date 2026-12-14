using System;
using UnityEngine;

[Serializable]
public sealed class SunwardRun
{
    public enum Leg
    {
        FlightDeck,
        Jet,
        Pad,
        Burn,
        Orbit,
        Relay,
        Suit,
        Link,
        Exposure,
        Homecoming,
    }

    public static readonly Vector3 Hatch = new Vector3(0, 2.65f, 1.1f),
        Probe = new Vector3(0, 2.65f, 13.6f);
    public bool active;
    public Leg leg;
    public int passage,
        gates;
    public float age,
        seconds,
        contact;
    public Vector3 eva,
        drift;
    public bool core,
        guide;
    public Quaternion release = Quaternion.identity;

    public bool Valid(CoastLog coast)
    {
        if (!active)
            return true;
        return coast != null
            && coast.independent
            && coast.skyPatrol
            && (int)leg >= 0
            && leg <= Leg.Homecoming
            && passage >= 0
            && passage <= 3
            && gates >= 0
            && gates <= 3
            && VoyagerState.Finite(age)
            && age >= 0
            && VoyagerState.Finite(seconds)
            && seconds >= 0
            && VoyagerState.Finite(contact)
            && contact >= 0
            && contact <= 1.001f
            && eva.sqrMagnitude < 32 * 32
            && drift.sqrMagnitude < 80
            && Mathf.Abs(Quaternion.Dot(release, release) - 1) < 0.02f
            && (leg < Leg.Link || core);
    }

    public int Chapter =>
        leg <= Leg.Jet ? 1
        : leg <= Leg.Orbit ? 2
        : leg <= Leg.Suit ? 3
        : 4;

    public string ChapterTitle =>
        Chapter switch
        {
            1 => "The ferry pilot",
            2 => "The sky goes quiet",
            3 => "One missing orbit",
            _ => "Umbra's reply",
        };

    public void Advance(Leg destination)
    {
        leg = destination;
        age = 0;
        guide = false;
    }
}
