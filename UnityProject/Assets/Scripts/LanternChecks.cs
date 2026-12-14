using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using Beat = FirstLightBeat;

// Optional, isolated diagnostic entry. Release acceptance also runs both trips from the real
// Umbra decision checkpoint after the ordinary apartment, driving and flight route.
public sealed partial class DefenseGame
{
    bool recordingLantern;

    void StartLanternFilm()
    {
        firstFilming = true;
        Time.captureDeltaTime = 1f / 24;
        Directory.CreateDirectory(FirstFilmDir);
        firstFilmLog = new StreamWriter(Path.Combine(FirstFilmDir, "shots.csv"));
        firstFilmLog.WriteLine("frame,shot");
        firstFilmSound = new StormbreakFilmAudio(FirstFilmDir, 24);
    }

    void FrameStreet(float yaw, float pitch)
    {
        Passage.yaw = Mathf.DeltaAngle(0, yaw);
        Passage.pitch = pitch;
        newInteriorCamera = true;
        previousWalkForward = firstQuay.Root.TransformDirection(
            Quaternion.Euler(0, yaw, 0) * Vector3.forward
        );
        FocusFirstLightInterior(0);
    }

    IEnumerator ReturnShot(string id, int frames, bool clean = true)
    {
        yield return FirstShot(id, frames, clean);
    }

    IEnumerator ReturnSpeechShot(string id)
    {
        float length = dialogue.LocalReply
            ? dialogue.Caption.end - dialogue.Caption.begin
            : dialogue.Length;
        int frames = Mathf.CeilToInt(length * 24) + 3;
        yield return ReturnShot(id, frames, false);
    }

    IEnumerator LanternRoute(
        Gamepad pad,
        Dictionary<string, bool> checks,
        bool relief,
        bool profile
    )
    {
        string route = relief ? "relief" : "wire";
        bool check(string name, bool ok) => FirstVerify(checks, route + "_" + name, ok);
        void use() => RescueButton(pad, GamepadButton.RightShoulder);
        IEnumerator visit(Vector3 p, float reach = 1.12f) =>
            FirstWalk(pad, firstQuay.World(p), reach, true);
        if (relief)
        {
            // Public return uses the Pause route after loading the completed record.
            RescueButton(pad, GamepadButton.Start);
            RescueButton(pad, GamepadButton.DpadUp);
            if (
                !check(
                    "pause_selects_return_from_saved_ending",
                    voyagerPanel == VoyagerPanel.Pause && voyagerSelection == 14
                )
            )
                yield break;
            RescueButton(pad, GamepadButton.South);
        }
        else
        {
            if (!check("invitation_has_voiced_call", returnOffer && dialogue?.Ready == true))
                yield break;
            yield return ReturnSpeechShot("wire-call");
            use();
        }
        for (int i = 0; i < 20; i++)
            PadFeed(pad, default, .04f);
        if (
            !check(
                "arrival_retains_choice_and_places_pilot_on_quay",
                Passage.Returning
                    && Passage.returnPhase == 0
                    && Passage.PublicBand == relief
                    && firstQuay != null
            )
        )
            yield break;
        var f = Passage;
        if (
            !check(
                "different_shift_and_market",
                !firstQuay.SupplyGridLive
                    && (
                        relief
                            ? firstQuay.ReliefCount > 0 && dawnport.Civic.CafeOpen
                            : firstQuay.WireReelPresent && !dawnport.Civic.CafeOpen
                    )
            )
        )
            yield break;
        FrameStreet(-10, 4);
        yield return ReturnShot(route + "-arrival", 47);
        yield return FirstWalk(pad, FirstObjective(), 1.38f, true);
        FrameStreet(90, 4);
        use();
        for (int i = 0; i < 5; i++)
            PadFeed(pad, default, .04f);
        if (
            !check(
                "senn_voices_branch_brief",
                f.returnPhase == 1
                    && dialogue?.Ready == true
                    && dialogue.Senn
                    && conversationCamera
                    && dawnport.Civic.StewardSeen
            )
        )
            yield break;
        yield return ReturnSpeechShot(route + "-senn");
        PadFeed(pad, new GamepadState { rightStick = new Vector2(.6f, 0) }, .05f);
        PadFeed(pad, default, .05f);
        if (
            !check("ordinary_look_releases_conversation", !conversationCamera && f.returnPhase == 1)
        )
            yield break;
        if (!relief)
        {
            yield return visit(new Vector3(-11, 0, 36.55f), .85f);
            for (int i = 0; i < 10; i++)
                PadFeed(pad, default, .04f);
            FrameStreet(0, 4);
            yield return ReturnShot("wire-winch", 49);
            yield return FirstWalk(pad, FirstObjective(), .98f, true);
            use();
            if (
                !check(
                    "wire_removed_from_davit",
                    f.returnPhase == 2 && !firstQuay.WireReelPresent && dialogue?.Ready == true
                )
            )
                yield break;
            yield return ReturnSpeechShot("wire-reel");
        }
        yield return visit(new Vector3(14.52f, 0, -5.40f), .7f);
        FrameStreet(180, -7);
        if (
            !check(
                "stair_entrance_reachable",
                Mathf.Abs(f.localFeet.x - 14.5f) < 2 && f.localFeet.z < -3.5f
            )
        )
            yield break;
        PadFeed(pad, new GamepadState { leftStick = new Vector2(0, .94f) }, .06f);
        yield return ReturnShot(route + "-stairs", 79);
        PadFeed(pad, default, .05f);
        yield return visit(new Vector3(14.4f, 5.1f, -27.5f), 1);
        FrameStreet(232, -4);
        if (
            !check(
                "climbed_to_inhabited_plaza",
                f.localFeet.y > 4.9f
                    && residents.Count >= 12
                    && residents.Travel > 1
                    && residents.MovingCount > 0
            )
        )
            yield break;
        Debug.Log(
            $"LANTERN_ROSTER {route} residents={residents.Count} walking={residents.MovingCount} talkingPairs={residents.PairCount} travel={residents.Travel:F1}"
        );
        yield return ReturnShot(route + "-plaza", 64);
        if (profile)
            yield return FirstProfile(route + "-plaza");
        yield return visit(new Vector3(8.7f, 5.1f, -32f), .79f);
        FrameStreet(187, 5);
        use();
        PadFeed(pad, default, .045f);
        if (
            !check(
                "answer_from_named_local",
                residents.LastSpeakerIndex > 0
                    && dialogue?.Ready == true
                    && dialogue.LocalReply
                    && dialogue.Caption.speaker == residents.LastSpeakerName
                    && dialogue.Cue == (relief ? "evacuate" : "static")
                    && dialogue.Clock >= dialogue.Caption.begin - .05f
            )
        )
            yield break;
        Debug.Log(
            $"LANTERN_REPLY {dialogue.Cue} {dialogue.Caption.speaker} at {dialogue.Clock:F2}"
        );
        yield return ReturnSpeechShot(route + "-resident");
        yield return FirstWalk(pad, FirstObjective(), .94f, true);
        FrameStreet(180, 5);
        use();
        for (int i = 0; i < 6; i++)
            PadFeed(pad, default, .045f);
        if (
            !check(
                "exchange_keeper_and_desk",
                f.returnPhase == 2
                    && dialogue?.Ready == true
                    && dialogue.Oran
                    && (relief ? conversationCamera : f.atPanel)
            )
        )
            yield break;
        if (relief)
        {
            if (!check("oran_presents_cell", returnCargo.Visible && returnCargo.Offering))
                yield break;
            yield return ReturnSpeechShot("relief-oran");
            if (
                !firstFilming
                && Array.IndexOf(Environment.GetCommandLineArgs(), "--glass-tour") >= 0
            )
            {
                for (int i = 0; i < 450 && ReceivingCell && dialogue.Clock < 2.72f; i++)
                {
                    PadFeed(pad, default, Time.unscaledDeltaTime);
                    yield return null;
                }
                Debug.Log(
                    $"EXCHANGE wrist={returnCargo.GripError:F3} palm={returnCargo.PalmGap:F3} delta={returnCargo.HandleOffset} reach={returnCargo.ReachOffset} clerk={residents.ClerkGap:F3} clock={dialogue.Clock:F2} feet={Passage.localFeet}"
                );
                bool contact =
                    returnCargo.JointGrip
                    && returnCargo.GripError < .18f
                    && returnCargo.PalmGap < .065f
                    && residents.ClerkGap < .065f;
                yield return FirstShot("contact", 5);
                if (!check("both_grips", contact))
                    yield break;
                for (int i = 0; i < 270 && ReceivingCell; i++)
                {
                    PadFeed(pad, default, Time.unscaledDeltaTime);
                    yield return null;
                }
                if (
                    !check(
                        "received_under_load",
                        !returnCargo.Offering
                            && !returnCargo.Exchanging
                            && returnCargo.GripError < .23f
                    )
                )
                    yield break;
                yield return FirstShot("received", 5);
            }
            PadFeed(pad, new GamepadState { rightStick = new Vector2(.51f, 0) }, .05f);
            PadFeed(pad, default, .025f);
            yield return visit(new Vector3(11, 5.1f, -27), 1.2f);
            FrameStreet(65, 8);
            if (
                !check(
                    "hands_reach_carried_cell",
                    returnCargo.Visible && returnCargo.GripError < .23f
                )
            )
                yield break;
            yield return ReturnShot("relief-cell", 39);
            yield return visit(new Vector3(5.25f, 0, 14.7f), .93f);
            for (int i = 0; i < 10; i++)
                PadFeed(pad, default, .04f);
            FrameStreet(0, 5);
            yield return ReturnShot("relief-clinic", 46);
            yield return FirstWalk(pad, FirstObjective(), 1.04f, true);
            use();
            PadFeed(pad, default, .05f);
        }
        if (!check("control_console_opens", f.atPanel && f.circuit == 0))
            yield break;
        yield return ReturnSpeechShot(route + "-panel");
        use();
        if (!check("wrong_setting_does_not_advance", f.circuit == 0 && f.atPanel))
            yield break;
        RescueButton(pad, GamepadButton.LeftShoulder);
        if (
            !check(
                "can_back_out_with_cargo",
                !f.atPanel && f.returnPhase == 2 && returnCargo.Visible
            )
        )
            yield break;
        use();
        for (int j = 0; j < 3; j++)
        {
            for (int step = 0; step < 6 && f.dial != f.PanelTarget; step++)
            {
                RescueButton(pad, GamepadButton.DpadRight);
                if (firstFilming)
                    yield return ReturnShot(route + "-adjust" + j + "-" + step, 5, false);
            }
            use();
            if (!check("locked_" + (j + 1), f.circuit == j + 1))
                yield break;
            if (j == 0)
            {
                int dial = f.dial;
                if (
                    !check(
                        "panel_checkpoint_restores_choice_phase_and_tuning",
                        SaveCampaign()
                            && LoadCampaign(voyager.slot)
                            && Passage.atPanel
                            && Passage.circuit == 1
                            && Passage.dial == dial
                            && Passage.PublicBand == relief
                    )
                )
                    yield break;
                f = Passage;
                for (int k = 0; k < 14; k++)
                    PadFeed(pad, default, .04f);
            }
        }
        if (
            !check(
                "actual_market_powered",
                firstQuay.SupplyGridLive
                    && f.returnPhase == 3
                    && !f.atPanel
                    && !firstQuay.WireReelPresent
            )
        )
            yield break;
        yield return ReturnSpeechShot(route + "-live");
        PadFeed(pad, new GamepadState { rightStick = new Vector2(.55f, 0) }, .05f);
        PadFeed(pad, default, .05f);
        yield return visit(new Vector3(11, 0, 14.7f), 1);
        FrameStreet(-39, 2);
        yield return ReturnShot(route + "-market", 82);
        yield return FirstWalk(pad, FirstObjective(), 1.35f, true);
        FrameStreet(90, 4);
        float before = relief ? civilization.alloy : civilization.science;
        use();
        float paid = relief ? civilization.alloy : civilization.science;
        if (
            !check(
                "branch_reward_is_earned",
                f.returnPhase == 4
                    && paid == Mathf.Min(1000000, before + (relief ? 30 : 45))
                    && dialogue.Senn
            )
        )
            yield break;
        yield return ReturnSpeechShot(route + "-answer");
        PadFeed(pad, new GamepadState { rightStick = new Vector2(.52f, 0) }, .05f);
        PadFeed(pad, default, .03f);
        use();
        if (
            !check(
                "repeat_conversation_protected",
                (relief ? civilization.alloy : civilization.science) == paid
                    && dialogue.Cue == (relief ? "publicMemory" : "privateMemory")
            )
        )
            yield break;
        if (
            !check(
                "completed_visit_persists",
                LoadCampaign(voyager.slot)
                    && Passage.Returning
                    && Passage.returnPhase == 4
                    && firstQuay.SupplyGridLive
            )
        )
            yield break;
        yield return visit(new Vector3(8.7f, 5.1f, -32f), .79f);
        FrameStreet(187, 5);
        use();
        PadFeed(pad, default, .045f);
        if (
            !check(
                "residents_remember_result_after_reload",
                dialogue?.LocalReply == true
                    && dialogue.Ready
                    && dialogue.Caption.speaker == residents.LastSpeakerName
                    && dialogue.Cue == (relief ? "reopen" : "reply")
            )
        )
            yield break;
        Debug.Log(
            $"LANTERN_REPLY {dialogue.Cue} {dialogue.Caption.speaker} at {dialogue.Clock:F2}"
        );
        yield return ReturnSpeechShot(route + "-news");
        FirstLightMenu();
        if (
            !check(
                "return_to_rover_preserves_story",
                !FirstLightActive
                    && RoverReady
                    && Passage.returnPhase == 4
                    && Passage.PublicBand == relief
            )
        )
            yield break;
    }
}
