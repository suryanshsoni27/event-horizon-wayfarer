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

    // Additive fields let pre-Lantern saves enter at phase zero with the original Umbra choice.
    public bool onShore,
        atPanel;
    public int returnPhase,
        circuit,
        dial;
    public float shoreSeconds;
    public bool Returning => beat == FirstLightBeat.Complete && onShore;
    public bool PublicBand => disposition == 1;
    public bool Active =>
        Returning || beat > FirstLightBeat.Unstarted && beat < FirstLightBeat.Complete;
    public bool InQuay =>
        Returning || beat >= FirstLightBeat.Wake && beat <= FirstLightBeat.MotorPool;
    public bool OnDeck => beat == FirstLightBeat.Bridge || cabinWatch;
    public float LocalMinutes =>
        beat == FirstLightBeat.Complete
            ? (PublicBand ? 997f : 1251f) + Mathf.Min(shoreSeconds * .048f, 42f)
            : Mathf.Repeat(372f + elapsed * .15f, 1440);

    public int PanelTarget =>
        PublicBand
            ? (
                circuit == 0 ? 2
                : circuit == 1 ? 5
                : 1
            )
            : (
                circuit == 0 ? 4
                : circuit == 1 ? 1
                : 3
            );

    public void TurnDial(int direction)
    {
        if (!atPanel || direction == 0)
            return;
        dial = (dial + (direction > 0 ? 1 : 5)) % 6;
    }

    public bool ConnectCircuit()
    {
        if (!Returning || returnPhase != 2 || !atPanel || dial != PanelTarget)
            return false;
        if (++circuit == 3)
        {
            atPanel = false;
            returnPhase = 3;
        }
        return true;
    }

    public bool CloseReturn()
    {
        if (!Returning || returnPhase != 3 || circuit != 3)
            return false;
        returnPhase = 4;
        return true;
    }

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
            && (!cabinWatch || beat == FirstLightBeat.Station)
            && returnPhase >= 0
            && returnPhase <= 4
            && dial >= 0
            && dial < 6
            && circuit >= 0
            && circuit <= 3
            && bounded(shoreSeconds, 0, 10000000)
            && (
                beat == FirstLightBeat.Complete
                || (!onShore && returnPhase == 0 && shoreSeconds == 0)
            )
            && (!atPanel || Returning && returnPhase == 2)
            && (
                returnPhase < 2 ? circuit == 0
                : returnPhase == 2 ? circuit < 3
                : circuit == 3
            );
    }
}
