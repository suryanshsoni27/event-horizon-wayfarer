using System;
using UnityEngine;

public enum FirstLightBeat
{
    Unstarted,
    Wake,
    LiftLobby,
    Descend,
    Cafe,
    MotorPool,
    Waterfront,
    Airlock,
    Bridge,
    Launch,
    Approach,
    Station,
    Jump,
    Receiver,
    Choice,
    Complete,
}

[Serializable]
public class FirstLightVoyage
{
    public int version = 1;
    public FirstLightBeat beat;
    public Vector3 localFeet,
        dockOffset;
    public float yaw,
        pitch,
        elapsed,
        weatherStart,
        beatTime,
        exposure,
        lift;
    public int gates,
        disposition;
    public bool blinds,
        checkedCoil,
        guided = true,
        cabinWatch,
        sprint,
        hangared,
        watchPlanet;

    public bool Active => beat > FirstLightBeat.Unstarted && beat < FirstLightBeat.Complete;
    public bool InQuay => beat >= FirstLightBeat.Wake && beat <= FirstLightBeat.MotorPool;
    public bool OnDeck => beat == FirstLightBeat.Bridge || cabinWatch;
    public float LocalMinutes => Mathf.Repeat(372f + elapsed * .15f, 1440);

    public void Advance(FirstLightBeat next)
    {
        beat = next;
        beatTime = 0;
    }

    public bool Valid()
    {
        bool bounded(float value, float lo, float hi) =>
            float.IsFinite(value) && value >= lo && value <= hi;
        return bounded(dockOffset.x, -20, 20)
            && bounded(dockOffset.y, -20, 20)
            && bounded(dockOffset.z, -20, 20)
            && version == 1
            && beat >= FirstLightBeat.Unstarted
            && beat <= FirstLightBeat.Complete
            && bounded(localFeet.x, -400, 400)
            && bounded(localFeet.y, -150, 150)
            && bounded(localFeet.z, -400, 400)
            && bounded(yaw, -360, 360)
            && bounded(pitch, -78, 78)
            && bounded(elapsed, 0, 10000000)
            && bounded(weatherStart, 0, 10000000)
            && bounded(beatTime, 0, 10000000)
            && bounded(lift, 0, 1)
            && bounded(exposure, 0, 15)
            && gates >= 0
            && gates <= 3
            && disposition >= 0
            && disposition <= 2
            && (beat == FirstLightBeat.Complete ? disposition != 0 : disposition == 0)
            && (!cabinWatch || beat == FirstLightBeat.Station);
    }
}
