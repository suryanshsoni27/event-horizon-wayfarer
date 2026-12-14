using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class DefenseGame
{
    IEnumerator BalconyTour(Gamepad pad, Dictionary<string, bool> checks)
    {
        bool check(string label, bool value) => FirstVerify(checks, "terrace_" + label, value);
        var home = Passage.localFeet;
        float yaw = Passage.yaw,
            pitch = Passage.pitch;
        var threshold = new Vector3(-.375f, home.y, 4.16f);
        void wait(int frames)
        {
            for (int i = 0; i < frames; i++)
                PadFeed(pad, default, .05f);
        }
        yield return FirstWalk(pad, firstQuay.World(threshold), .65f, true);
        wait(18);
        if (!check("automatic_door", firstQuay.BalconyOpen > .95f))
            yield break;
        yield return FirstWalk(pad, firstQuay.World(FirstLightQuay.Spot.Balcony), .57f, true);
        FrameStreet(16, 4);
        if (!check("outside", Passage.localFeet.z > 7 && !FirstLightSheltered))
            yield break;
        yield return FirstShot("balcony", 36);
        RescueButton(pad, GamepadButton.DpadDown);
        wait(102);
        if (!check("squall", Passage.squall && Passage.squallWeight > .96f))
            yield break;
        yield return FirstShot("balcony-storm", 60);
        if (
            !check(
                "resume_in_rain",
                SaveCampaign()
                    && LoadCampaign(voyager.slot)
                    && Passage.localFeet.z > 7
                    && Passage.squall
                    && Passage.squallWeight > .95f
            )
        )
            yield break;
        yield return FirstWalk(pad, firstQuay.World(threshold), .68f, true);
        if (!check("indoor_shelter", FirstLightSheltered))
            yield break;
        yield return FirstWalk(pad, firstQuay.World(home), .75f, true);
        wait(24);
        FrameStreet(yaw, pitch);
        yield return FirstShot("from-shelter", 34);
        RescueButton(pad, GamepadButton.DpadDown);
        wait(102);
        check(
            "home_dry",
            !Passage.squall && Passage.squallWeight < .01f && firstQuay.BalconyOpen < .02f
        );
    }
}
