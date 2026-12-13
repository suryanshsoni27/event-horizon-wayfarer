using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class DefenseGame
{
    IEnumerator CheckStormbreakPort(Dictionary<string, bool> checks, Gamepad pad)
    {
        // The flight is already complete. Stage the pedestrian at the service desk to exercise
        // the everyday price, settlement props, residents and weather independently of the pilot.
        if (voyager.stormbreak.IsLive)
            StopStormbreak();
        CloseVoyager();
        StartStormbreak();
        StopStormbreak();
        SetDawnportArrival();
        for (int i = 0; i < 4; i++)
            Tick(0.03f);
        if (dawnport == null)
        {
            checks["rescue_crew_welcomed_on_return_to_port"] = false;
            yield break;
        }
        PlacePortCrew(DawnportLayout.Garage + Vector2.up * 1.1f, -DawnportLayout.Forward);
        for (int i = 0; i < 20; i++)
            PadFeed(pad, default, 0.03f);
        checks["rescue_crew_welcomed_on_return_to_port"] =
            dawnport.Architecture.LanternWelcomed
            && dawnport.Crowd.Talk(0, true) != dawnport.Crowd.Talk(0);
        health = Mathf.Max(1, HullMaximum - 7);
        float alloy = civilization.alloy;
        HoldPortAction(pad);
        checks["garage_charges_the_earned_relief_rate"] =
            DawnportServicePrice == 6
            && health == HullMaximum
            && Mathf.Abs(alloy - civilization.alloy - 6) < 0.3f;
        for (int i = 0; i < 150; i++)
            dawnport.Tick(0.10f, expedition.Focus, Vector3.zero, false, 2, 0.96f);
        int sheltered = dawnport.Crowd.ShelteringCount;
        dawnport.Tick(0.10f, expedition.Focus, Vector3.zero, false, 2, 0.55f);
        checks["market_residents_shelter_through_a_front"] =
            sheltered >= 2 && dawnport.Crowd.ShelteringCount > 0;
        dawnport.Tick(0.10f, expedition.Focus, Vector3.zero, false, 2, 0.14f);
        checks["market_residents_resume_their_routes_after_rain"] =
            dawnport.Crowd.ShelteringCount == 0;
        chapterBanner = toastTime = 0;
        yield return CaptureDawnport(
            "stormbreak-relief-garage.png",
            new Vector2(19, 86),
            3.6f,
            new Vector2(21.5f, 77.5f),
            2.5f
        );
        yield return CaptureWorldCutaway("harbor");
    }
}
