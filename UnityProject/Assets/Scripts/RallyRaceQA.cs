using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class DefenseGame
{
    // QA/film only. The same virtual stick and triggers used by a human pass through the input
    // system and native six-wheel contact solver. No race, pose or velocity is written here.
    GamepadState RallyDrivingInput()
    {
        if (!RallyActive || !FindRallyPlanet())
            return default;
        Vector3 at = Pos(player),
            v = Vel(player),
            up = (at - rallyPlanet.body.P).normalized;
        Vector2 xy = RallyPlane(rallyPlanet, at);
        float s = DawnportRallyCourse.Nearest(xy, out float lateral),
            speed = v.magnitude;
        float look = Mathf.Clamp(5.5f + speed * .40f, 5.5f, 14f);
        Vector2 first = DawnportRallyCourse.Tangent(s),
            apex = DawnportRallyCourse.Tangent(s + 13);
        float turn = -Vector2.SignedAngle(first, apex) * Mathf.Deg2Rad / 13f;
        float next =
            -Vector2.SignedAngle(apex, DawnportRallyCourse.Tangent(s + 30)) * Mathf.Deg2Rad / 17f;
        float targetLane = Mathf.Clamp(turn * 54 - next * 19, -2.2f, 2.2f);
        // Leave room for a rival who already holds the center of the road.
        var run = voyager.rally;
        float raceDistance = RaceDistance(run.gates, s);
        foreach (var rival in run.drivers)
        {
            float gap = rival.metres - raceDistance;
            if (gap < -1 || gap > 14 || Mathf.Abs(rival.lane - targetLane) > 2.8f)
                continue;
            float side =
                Mathf.Abs(lateral - rival.lane) > .5f ? Mathf.Sign(lateral - rival.lane)
                : rival.lane < 0 ? 1
                : -1;
            targetLane = Mathf.Clamp(rival.lane + 3.45f * side, -4.0f, 4.0f);
        }
        Vector3 target = DawnportRallyCourse.World(rallyPlanet, s + look, targetLane, .95f);
        Vector3 lateralDrift =
            v - ShipForward * Vector3.Dot(v, ShipForward) - up * Vector3.Dot(v, up);
        Vector3 aim = Vector3.ProjectOnPlane(target - at - lateralDrift * .30f, up);
        float error = Vector3.SignedAngle(ShipForward, aim, up) * Mathf.Deg2Rad;
        float steerLimit = Mathf.Lerp(32, 12, Mathf.InverseLerp(3, 23, speed));
        float steer =
            Mathf.Atan2(2 * 2.85f * Mathf.Sin(error), Mathf.Max(2, aim.magnitude))
            * Mathf.Rad2Deg
            / steerLimit;
        float curvature = Mathf.Max(Mathf.Abs(turn), Mathf.Abs(next) * .85f);
        float demand = Mathf.Min(23, Mathf.Sqrt(11.2f / Mathf.Max(.001f, curvature)));
        if (Mathf.Abs(lateral) > 4.7f || Mathf.Abs(error) > 1.05f)
            demand = Mathf.Min(demand, 10.5f);
        float engine = Mathf.Clamp01(
            (demand + .012f * speed * speed + (demand - speed) * .72f) / 22.5f
        );
        return new GamepadState
        {
            leftStick = RescueStick(new Vector2(Mathf.Clamp(steer, -1, 1), 0)),
            rightTrigger = speed > demand + 1.4f ? 0 : Mathf.Lerp(.07f, 1, engine),
            leftTrigger = speed > demand + 1.4f ? .70f : 0,
        };
    }

    [Serializable]
    sealed class CoastCupDriveReport
    {
        public int inputs,
            gates,
            place,
            finishes,
            wins,
            lowestPlace = 1,
            highestPlace = 4;
        public string phase,
            reason;
        public float seconds,
            firstLap,
            secondLap,
            travel,
            maxStep,
            peakSpeed,
            maxLateral,
            minRivalSpeed = 99,
            maxRivalSpeed,
            largestSteer,
            firstPrizeAlloy,
            firstPrizeScience;
    }

    IEnumerator RallyProofPicture(string name)
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        var screenshot = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            File.WriteAllBytes(
                Path.Combine(EvidenceDir(), "rally-" + name + ".png"),
                screenshot.EncodeToPNG()
            );
        }
        finally
        {
            Destroy(screenshot);
        }
    }

    void AddRallyRuleProofs(Dictionary<string, bool> c)
    {
        int gate = 2;
        float s = DawnportRallyCourse.GateDistance(gate);
        var point = DawnportRallyCourse.Point(s);
        var tangent = DawnportRallyCourse.Tangent(s);
        var margin = CourseRight(tangent) * (DawnportRallyCourse.HalfWidth(s) + 2);
        c["timing_loop_requires_real_forward_swept_crossing"] =
            CrossedRallyGate(gate, point - tangent * .1f, point + tangent * .1f, 5, .04f)
            && !CrossedRallyGate(gate, point + tangent * .1f, point - tangent * .1f, 5, .04f)
            && !CrossedRallyGate(gate, point, point, 0, .1f)
            && !CrossedRallyGate(gate, point - tangent * 20, point + tangent * 20, 5, .04f)
            && !CrossedRallyGate(
                gate,
                point + margin - tangent * .1f,
                point + margin + tangent * .1f,
                5,
                .04f
            )
            && !CrossedRallyGate(gate + 1, point - tangent * .1f, point + tangent * .1f, 5, .04f);
        var legacy = JsonUtility.FromJson<VoyagerState>("{\"slot\":1}");
        c["legacy_save_opens_rally_without_inventing_records"] =
            legacy.rally.Validate()
            && legacy.rally.phase == RallyPhase.Idle
            && legacy.rally.finishes == 0;
        var test = new RallyRecord();
        test.Begin();
        var corrupt = JsonUtility.FromJson<RallyRecord>(JsonUtility.ToJson(test));
        corrupt.drivers[1].lane = float.NaN;
        c["damaged_rival_checkpoint_rejected"] = test.Validate() && !corrupt.Validate();
        var zeroDriver = test;
        zeroDriver.drivers = null;
        c["missing_competition_field_rejected"] = !zeroDriver.Validate();
        test.phase = RallyPhase.Racing;
        for (int i = 0; i < RallyRecord.FinalGateCount; i++)
        {
            test.elapsed += 3;
            test.Cross(3);
        }
        c["classified_finish_awards_membership_once"] =
            test.Validate()
            && test.lastPlace == 3
            && test.rewardAlloy == RallyRecord.FinishAward
            && test.wins == 0
            && test.bestLap > 0;
        test.Begin();
        test.phase = RallyPhase.Racing;
        for (int i = 0; i < RallyRecord.FinalGateCount; i++)
        {
            test.elapsed += 2.5f;
            test.Cross(1);
        }
        var original = test;
        test.Cross(1);
        c["first_later_win_only_adds_championship_prize"] =
            test.Validate()
            && test.rewardAlloy == RallyRecord.WinAward
            && test.rewardScience == RallyRecord.ScienceAward
            && test.finishes == original.finishes
            && test.wins == 1
            && test.bestPlace == 1;
        test.Begin();
        test.Retire(RallyRetirement.LeftCourse);
        test.StandDown();
        c["withdrawal_preserves_all_time_records"] =
            test.Validate()
            && test.finishes == 2
            && test.wins == 1
            && test.bestRace == original.bestRace;
    }

    void CheckRallyReload(Gamepad pad, Dictionary<string, bool> checks)
    {
        var before = voyager.rally;
        float clock = before.elapsed;
        var at = GlobalPosition;
        float rival = before.drivers[0].metres;
        RescueButton(pad, GamepadButton.Start);
        for (int i = 0; i < 16; i++)
            PadFeed(pad, default, .08f);
        checks["pause_freezes_grid_clock_and_rival_distances"] =
            VoyagerMenuOpen
            && paused
            && voyager.rally.elapsed == clock
            && voyager.rally.drivers[0].metres == rival
            && WorldDistance(at, GlobalPosition) < .01f;
        RescueButton(pad, GamepadButton.DpadDown);
        RescueButton(pad, GamepadButton.South);
        var disk = ReadCampaign(voyager.slot);
        RescueButton(pad, GamepadButton.DpadDown);
        RescueButton(pad, GamepadButton.South);
        checks["normal_save_and_load_restores_both_sides_of_the_race"] =
            disk != null
            && disk.campaign.rally.gates == before.gates
            && voyager.rally.gates == before.gates
            && RallyActive
            && !VoyagerMenuOpen
            && WorldDistance(at, GlobalPosition) < .02f
            && Mathf.Abs(voyager.rally.elapsed - clock) < .005f
            && Mathf.Abs(voyager.rally.drivers[0].metres - rival) < .01f;
    }

    IEnumerator DriveCoastCup(
        Gamepad pad,
        CoastCupDriveReport report,
        Dictionary<string, bool> checks,
        bool proofs
    )
    {
        var previous = GlobalPosition;
        int previousGate = voyager.rally.gates;
        float nextLog = 0;
        bool reloaded = false,
            actionPhoto = false,
            apexPhoto = false;
        float previousAlloy = civilization.alloy,
            previousScience = civilization.science;
        for (int i = 0; i < 9000 && RallyActive; i++)
        {
            var run = voyager.rally;
            if (!TryRallyFrame(out var f))
                break;
            if (proofs && run.gates >= 3 && !reloaded)
            {
                CheckRallyReload(pad, checks);
                reloaded = true;
            }
            previousAlloy = civilization.alloy;
            previousScience = civilization.science;
            var input = RallyDrivingInput();
            PadFeed(pad, input, 1f / 25);
            report.inputs++;
            if (i % 27 == 0)
                yield return null;
            if (proofs && !actionPhoto && run.gates == 2)
            {
                actionPhoto = true;
                yield return RallyProofPicture("coast");
            }
            if (proofs && !apexPhoto && run.gates >= 11)
            {
                apexPhoto = true;
                yield return RallyProofPicture("last-lap");
            }
            float move = WorldDistance(previous, GlobalPosition);
            previous = GlobalPosition;
            report.travel += move;
            report.maxStep = Mathf.Max(report.maxStep, move);
            report.peakSpeed = Mathf.Max(report.peakSpeed, Vel(player).magnitude);
            report.lowestPlace = Mathf.Max(report.lowestPlace, f.place);
            report.highestPlace = Mathf.Min(report.highestPlace, f.place);
            var xy = RallyPlane(rallyPlanet, Pos(player));
            float s = DawnportRallyCourse.Nearest(xy, out float lateral);
            report.maxLateral = Mathf.Max(report.maxLateral, Mathf.Abs(lateral));
            if (f.elapsed > 3)
                foreach (var opponent in f.rivals)
                {
                    if (!opponent.finished)
                        report.minRivalSpeed = Mathf.Min(report.minRivalSpeed, opponent.speed);
                    report.maxRivalSpeed = Mathf.Max(report.maxRivalSpeed, opponent.speed);
                    report.largestSteer = Mathf.Max(report.largestSteer, Mathf.Abs(opponent.steer));
                }
            if (voyager.rally.gates > previousGate)
            {
                report.gates += voyager.rally.gates - previousGate;
                previousGate = voyager.rally.gates;
                if (previousGate == 1 + DawnportRallyCourse.GateCount)
                    report.firstLap = voyager.rally.lastLap;
            }
            if (proofs && f.elapsed >= nextLog)
            {
                Debug.Log(
                    "COAST_CUP_PILOT t="
                        + f.elapsed.ToString("F1")
                        + " gates="
                        + f.gates
                        + " of "
                        + RallyRecord.FinalGateCount
                        + " lane="
                        + lateral.ToString("F1")
                        + " s="
                        + s.ToString("F1")
                        + " place="
                        + f.place
                        + " velocity="
                        + f.speed.ToString("F1")
                );
                nextLog = f.elapsed + 12;
            }
        }
        var finish = voyager.rally;
        report.phase = finish.phase.ToString();
        report.reason = finish.reason.ToString();
        report.seconds = finish.elapsed;
        report.place = finish.lastPlace;
        report.secondLap = finish.lastLap;
        report.finishes = finish.finishes;
        report.wins = finish.wins;
        report.firstPrizeAlloy = civilization.alloy - previousAlloy;
        report.firstPrizeScience = civilization.science - previousScience;
    }

    [Serializable]
    sealed class PortCitizenReport
    {
        public int residents,
            visibleRoles,
            heldEquipment,
            atWork,
            interacting,
            sheltering;
        public float minimumEyeHeight = 10,
            maximumEyeHeight;
    }

    IEnumerator CheckPortCitizens(Dictionary<string, bool> c)
    {
        var report = new PortCitizenReport();
        SetDawnportArrival();
        for (int i = 0; i < 5; i++)
            Tick(.03f);
        if (dawnport != null)
        {
            PlacePortCrew(new Vector2(-11, 65), -DawnportLayout.Forward);
            var crowd = dawnport.Crowd;
            for (int i = 0; i < 150; i++)
            {
                dawnport.Tick(.1f, expedition.Focus, Vector3.zero, false, 2, i < 35 ? .2f : .92f);
                report.residents = Mathf.Max(report.residents, crowd.Population);
                report.visibleRoles = Mathf.Max(report.visibleRoles, crowd.VisibleOccupations);
                report.heldEquipment = Mathf.Max(report.heldEquipment, crowd.EquipmentInHandCount);
                report.atWork = Mathf.Max(report.atWork, crowd.WorkingCount);
                report.interacting = Mathf.Max(report.interacting, crowd.SocialCount);
                report.sheltering = Mathf.Max(report.sheltering, crowd.ShelteringCount);
                if (i % 25 == 0)
                    yield return null;
            }
            for (int role = 0; role < 6; role++)
                if (crowd.TryPortrait(role, out var feet, out var eyes, out var forward))
                {
                    float height = Vector3.Dot(
                        (feet - dawnport.Planet.body.P).normalized,
                        eyes - feet
                    );
                    report.minimumEyeHeight = Mathf.Min(report.minimumEyeHeight, height);
                    report.maximumEyeHeight = Mathf.Max(report.maximumEyeHeight, height);
                }
        }
        c["port_walks_six_occupations_on_existing_high_quality_crowd_budget"] =
            report.residents == DawnportCrowd.MaxResidents
            && report.visibleRoles == 6
            && report.minimumEyeHeight > 1.28f
            && report.maximumEyeHeight < 2.05f;
        c["occupation_tools_meet_animated_wrists_during_work"] =
            report.heldEquipment >= 5 && report.atWork >= 1;
        c["residents_face_and_talk_to_neighbors_at_shared_shelter_or_stops"] =
            report.sheltering >= 2 && report.interacting >= 2;
        File.WriteAllText(
            Path.Combine(EvidenceDir(), "rally-citizens.json"),
            JsonUtility.ToJson(report, true)
        );
    }

    IEnumerator RallyChecks()
    {
        yield return new WaitForSecondsRealtime(1);
        var c = new Dictionary<string, bool>();
        AddRallyRuleProofs(c);
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        PadFeed(pad, default);
        preferences.quality = 2;
        ApplyPreferences();
        bool home = voyagerPanel == VoyagerPanel.Home;
        int rallyRow = Array.IndexOf(HomeRows(), HomeAction.Rally);
        for (int i = 0; i < rallyRow; i++)
            RescueButton(pad, GamepadButton.DpadDown);
        RescueButton(pad, GamepadButton.South);
        c["championship_entry_accessible_from_a_fresh_title"] =
            home && voyagerPanel == VoyagerPanel.Rally && !campaignStarted;
        yield return RallyProofPicture("briefing");
        RescueButton(pad, GamepadButton.South);
        var start = GlobalPosition;
        var push = new GamepadState { rightTrigger = 1 };
        for (int i = 0; i < 12; i++)
            PadFeed(pad, push, .05f);
        c["starting_lights_hold_all_four_cars_without_a_jump_start"] =
            TryRallyFrame(out var grid)
            && grid.phase == RallyPhase.Countdown
            && grid.rivals.Length == 3
            && grid.countdown > 1
            && grid.countdown < 3
            && WorldDistance(start, GlobalPosition) < .08f
            && grid.gates == 0
            && RoverReady
            && !GroundActive;
        yield return RallyProofPicture("grid");
        var first = new CoastCupDriveReport();
        yield return DriveCoastCup(pad, first, c, true);
        var won = voyager.rally;
        c["two_full_laps_classified_via_native_tires_and_ordered_timing_lines"] =
            won.phase == RallyPhase.Finished
            && first.gates == RallyRecord.FinalGateCount
            && first.travel > 1500
            && first.maxStep < 6
            && first.peakSpeed > 15
            && first.firstLap > 25
            && first.secondLap > 25
            && first.inputs > 1000;
        c["rival_field_brakes_for_corners_and_drives_distinct_lines"] =
            first.maxRivalSpeed - first.minRivalSpeed > 3
            && first.largestSteer > .22f
            && first.maxRivalSpeed > 15;
        c["coast_cup_can_be_won_through_the_default_gamepad_controls"] =
            won.lastPlace == 1
            && won.wins == 1
            && won.rewardAlloy == RallyRecord.FinishAward + RallyRecord.WinAward
            && Mathf.Abs(first.firstPrizeAlloy - won.rewardAlloy) < .3f
            && Mathf.Abs(first.firstPrizeScience - won.rewardScience) < .3f;
        var checkpoint = ReadCampaign(voyager.slot);
        c["classification_and_lap_times_saved_with_the_trophy"] =
            checkpoint != null
            && checkpoint.campaign.rally.Validate()
            && won.phase == RallyPhase.Finished
            && checkpoint.campaign.rally.finishes == 1
            && checkpoint.campaign.rally.bestRace == won.bestRace
            && checkpoint.campaign.rally.bestLap == won.bestLap;
        for (int i = 0; i < 100 && !VoyagerMenuOpen; i++)
            PadFeed(pad, default, .07f);
        c["ordinary_finish_opens_result_screen"] = voyagerPanel == VoyagerPanel.Rally;
        yield return RallyProofPicture("results");
        File.WriteAllText(
            Path.Combine(EvidenceDir(), "rally-driving.json"),
            JsonUtility.ToJson(first, true)
        );
        if (VoyagerMenuOpen)
        {
            RescueButton(pad, GamepadButton.DpadDown);
            RescueButton(pad, GamepadButton.South);
        }
        var replay = new CoastCupDriveReport();
        yield return DriveCoastCup(pad, replay, c, false);
        c["full_race_replay_updates_pb_without_repeating_any_prize"] =
            voyager.rally.phase == RallyPhase.Finished
            && voyager.rally.finishes == 2
            && voyager.rally.bestRace <= won.bestRace
            && voyager.rally.bestLap <= won.bestLap
            && voyager.rally.rewardAlloy == 0
            && voyager.rally.rewardScience == 0
            && Mathf.Abs(replay.firstPrizeAlloy) < .3f
            && Mathf.Abs(replay.firstPrizeScience) < .3f;
        for (int i = 0; i < 100 && !VoyagerMenuOpen; i++)
            PadFeed(pad, default, .07f);
        RescueButton(pad, GamepadButton.DpadDown);
        RescueButton(pad, GamepadButton.South);
        for (int i = 0; i < 45; i++)
            PadFeed(pad, Press(GamepadButton.South), .09f);
        RescueButton(pad, GamepadButton.North);
        PadFeed(pad, default, .05f);
        Debug.Log(
            "COAST_CUP_DISMOUNT phase="
                + voyager.rally.phase
                + " panel="
                + voyagerPanel
                + " foot="
                + GroundActive
                + " speed="
                + Vel(player).magnitude
                + " clearance="
                + expedition.Alt(Pos(player))
                + " message="
                + notice
        );
        c["leaving_the_rover_retires_without_erasing_classifications"] =
            voyager.rally.phase == RallyPhase.Retired
            && voyager.rally.reason == RallyRetirement.LeftRover
            && voyager.rally.finishes == 2;
        bool restarted = StartRally();
        c["retired_driver_can_rejoin_a_fresh_grid"] =
            restarted
            && RallyActive
            && RoverReady
            && !GroundActive
            && voyager.rally.gates == 0
            && voyager.rally.countdown == 3;
        AbandonRally();
        PadFeed(pad, default, .02f);
        c["abandon_returns_working_rover_to_free_roam_with_race_records"] =
            !RallyActive
            && RoverReady
            && voyager.rally.phase == RallyPhase.Idle
            && voyager.rally.finishes == 2
            && voyager.rally.bestLap > 0;
        yield return CheckPortCitizens(c);
        Controls.TestDevice = null;
        InputSystem.RemoveDevice(pad);
        SaveChecks("rally-runtime-checks.json", c);
        Application.Quit();
    }
}
