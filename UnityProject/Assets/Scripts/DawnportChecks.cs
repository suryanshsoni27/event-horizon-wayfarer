using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class DefenseGame
{
    bool dawnportPhoto;

    void PlacePortCrew(Vector2 p, Vector3 view)
    {
        var crew = expedition.Capture();
        crew.onFoot = true;
        crew.foot = Make(dawnport.World(p, 1.15f), Vector3.zero);
        crew.heading = -DawnportLayout.Forward;
        crew.yaw = 0;
        crew.pitch = 7;
        expedition.Restore(crew);
        expedition.SetAim(expedition.Focus + view * 20);
        expedition.Status(player);
        surface.Sync();
        cam.transform.position = expedition.Focus - view * 5 + DawnportLayout.Up * 2;
        cam.transform.rotation = Quaternion.LookRotation(view, DawnportLayout.Up);
    }

    IEnumerator CaptureDawnport(
        string filename,
        Vector2 from,
        float height,
        Vector2 at,
        float targetHeight
    )
    {
        dawnportPhoto = true;
        civilFilmCamera = true;
        civilFilmAt = dawnport.World(from, height);
        civilFilmLook = dawnport.World(at, targetHeight);
        civilFilmClearance = 1.6f;
        for (int frame = 0; frame < 55; frame++)
            yield return null;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(EvidenceDir(), filename));
        yield return new WaitForSecondsRealtime(.2f);
        dawnportPhoto = civilFilmCamera = false;
    }

    void HoldPortAction(Gamepad pad)
    {
        PadFeed(pad, new GamepadState(), .03f);
        for (int i = 0; i < 24; i++)
            PadFeed(pad, Press(GamepadButton.RightShoulder), .03f);
        PadFeed(pad, new GamepadState(), .03f);
    }

    IEnumerator DawnportChecks()
    {
        yield return new WaitForSeconds(1);
        var checks = new Dictionary<string, bool>();
        NewCampaign(3);
        preferences.quality = 2;
        ApplyPreferences();
        var home = expedition.Nearest(Pos(player));
        checks["new_campaign_opens_over_dawnport_pad"] =
            home.key == "HOME"
            && Vector2.Distance(
                DawnportLayout.Coordinates(home, Pos(player) - home.body.P),
                DawnportLayout.LandingPad
            ) < 1
            && expedition.Altitude > 55
            && expedition.Altitude < 110
            && landingAssist;
        float descentStart = simSeconds;
        for (int i = 0; landingAssist && i < 1400; i++)
        {
            Tick(.02f);
            if (i % 35 == 0)
                yield return null;
        }
        checks["normal_vtol_reaches_native_landing_pad"] =
            !landingAssist
            && health > 0
            && expedition.Alt(Pos(player)) < 1.05f
            && Vel(player).magnitude < 1.5f
            && simSeconds - descentStart < 28;
        checks["dawnport_streams_during_descent"] =
            dawnport != null && dawnport.Architecture.SolidCount >= 25;
        var terrain = home.owned.Find(m => m != null && m.shader.name == "Orbit/PlanetSurface");
        checks["dawnport_terrain_sampler_loads_paving"] =
            terrain != null
            && terrain.GetFloat("_Dawnport") == 1
            && terrain.GetTexture("_PortPaving") != null;
        checks["arrival_area_reserved_from_boulders"] = surface.ReservedApproach(
            home,
            DawnportLayout.Ground(home, DawnportLayout.LandingPad),
            3
        );
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        PadFeed(pad, new GamepadState(), .02f);
        PadFeed(pad, Press(GamepadButton.DpadDown), .02f);
        for (int i = 0; i < 80; i++)
            PadFeed(pad, new GamepadState(), .02f);
        checks["dawnport_landing_supports_six_wheel_deployment"] = RoverReady;
        PadFeed(pad, Press(GamepadButton.North), .02f);
        PadFeed(pad, new GamepadState(), .02f);
        checks["normal_rover_exit_starts_expedition"] = GroundActive && surface.Current != null;
        checks["opening_recorder_stays_outside_dawnport"] = !dawnport.Safe(
            surface.World(surface.Current.sites[0])
        );
        Vector3 before = expedition.Focus;
        expedition.SetAim(dawnport.World(DawnportLayout.NoticeBoard, 1.8f));
        for (int i = 0; i < 120; i++)
        {
            PadFeed(
                pad,
                new GamepadState { leftStick = Vector2.up }.WithButton(GamepadButton.LeftStick),
                .03f
            );
            if (i % 20 == 0)
                yield return null;
        }
        checks["controller_runs_toward_port_with_native_contacts"] =
            Vector3.Distance(before, expedition.Focus) > 8;

        PlacePortCrew(DawnportLayout.NoticeBoard + Vector2.up * 1.5f, -DawnportLayout.Forward);
        for (int i = 0; i < 18; i++)
            PadFeed(pad, new GamepadState(), .03f);
        checks["ultra_streams_forty_eight_unique_residents"] =
            dawnport.Crowd.Population == 48 && dawnport.Crowd.AnimatedCount >= 42;
        checks["residents_walk_and_traffic_moves"] =
            dawnport.Crowd.Travel > 20 && dawnport.TrafficTravel > 20;
        float travel = dawnport.Crowd.Travel;
        float traffic = dawnport.TrafficTravel;
        OpenVoyager(VoyagerPanel.Pause);
        PadFeed(pad, new GamepadState(), .1f);
        checks["pause_freezes_resident_and_traffic_simulation"] =
            dawnport.Crowd.Travel == travel && dawnport.TrafficTravel == traffic;
        BackVoyager();
        checks["pause_back_resumes_the_expedition"] = !paused && voyagerPanel == VoyagerPanel.None;
        int shots = surface.ShotsFired;
        PadFeed(pad, new GamepadState { rightTrigger = 1 }, .05f);
        checks["safe_district_holsters_carbine_and_blocks_fire"] =
            InDawnportSafety
            && surface.ShotsFired == shots
            && !surface.Weapon.gameObject.activeSelf;
        PadFeed(pad, new GamepadState(), .03f);
        HoldPortAction(pad);
        checks["r1_accepts_dispatch_job_in_actual_campaign"] =
            voyager.dawnport.accepted && voyager.dawnport.completed == 0;

        Vector2 outside = new Vector2(3, 84);
        PlacePortCrew(outside, DawnportLayout.Forward);
        var progress = voyager.dawnport;
        HoldPortAction(pad);
        checks["holding_interact_at_distance_cannot_skip_objective"] =
            voyager.dawnport.stop == progress.stop;

        while (voyager.dawnport.completed < DawnportJobs.Jobs.Length)
        {
            int index = voyager.dawnport.completed;
            if (!voyager.dawnport.accepted)
            {
                PlacePortCrew(
                    DawnportLayout.NoticeBoard + Vector2.up * 1.5f,
                    -DawnportLayout.Forward
                );
                HoldPortAction(pad);
                if (!voyager.dawnport.accepted)
                    break;
            }
            bool failed = false;
            foreach (var stop in DawnportJobs.Jobs[index].Stops)
            {
                int old = voyager.dawnport.stop;
                if (stop.Drive)
                {
                    PlacePortCrew(stop.Position, DawnportLayout.Forward);
                    HoldPortAction(pad);
                    checks["foot_travel_cannot_clear_rover_checkpoint_" + old] =
                        voyager.dawnport.stop == old;
                    expedition.ResetCrew();
                    wheelsRequested = true;
                    wheelDeployment = 1;
                    player = Make(dawnport.World(stop.Position, .95f), DawnportLayout.Forward * 2);
                    PadFeed(pad, new GamepadState { rightTrigger = .6f }, .03f);
                }
                else
                {
                    PlacePortCrew(stop.Position + Vector2.up * 1.2f, -DawnportLayout.Forward);
                    HoldPortAction(pad);
                }
                if (voyager.dawnport.stop != old + 1)
                {
                    failed = true;
                    Debug.LogWarning(
                        "DAWNPORT JOB BLOCKED " + index + " step " + old + " / " + dawnportPrompt
                    );
                    break;
                }
            }
            if (failed)
                break;
            bool checkpoint = SaveCampaign() && LoadCampaign(3);
            Tick(.03f);
            checks["dispatch_progress_survives_reload_" + index] =
                checkpoint
                && voyager.dawnport.accepted
                && voyager.dawnport.completed == index
                && voyager.dawnport.stop == DawnportJobs.Jobs[index].Stops.Length;
            PlacePortCrew(DawnportLayout.NoticeBoard + Vector2.up * 1.5f, -DawnportLayout.Forward);
            float oldAlloy = civilization.alloy,
                oldEnergy = civilization.energy,
                oldScience = civilization.science;
            HoldPortAction(pad);
            var job = DawnportJobs.Jobs[index];
            checks["job_paid_exact_reward_" + index] =
                voyager.dawnport.completed == index + 1
                && !voyager.dawnport.accepted
                && civilization.alloy == oldAlloy + job.Alloy
                && civilization.energy == oldEnergy + job.Energy
                && civilization.science == oldScience + job.Science;
            if (voyager.dawnport.completed <= index)
                break;
        }
        checks["all_four_dispatch_jobs_finish"] =
            voyager.dawnport.completed == DawnportJobs.Jobs.Length;
        PlacePortCrew(DawnportLayout.Garage + Vector2.up * 1.3f, -DawnportLayout.Forward);
        health = HullMaximum - 18;
        voyager.shield = 0;
        float serviceAlloy = civilization.alloy;
        HoldPortAction(pad);
        checks["garage_repairs_hull_and_shields_once"] =
            health == HullMaximum
            && voyager.shield == voyager.ShieldMax
            && civilization.alloy == serviceAlloy - 12;

        Vector3 barrier = dawnport.World(new Vector2(-32, 33), 2.8f);
        Vector3 resolved = dawnport.Architecture.Resolve(barrier, .45f);
        checks["solid_towers_keep_walking_character_out"] =
            Vector3.Distance(barrier, resolved) > 3
            && Vector3.Distance(resolved, dawnport.Architecture.Resolve(resolved, .44f)) < .05f;
        Vector3 outsideWall = dawnport.World(new Vector2(-32, 46), 2.5f);
        Vector3 insideWall = dawnport.World(new Vector2(-32, 32), 2.5f);
        checks["third_person_camera_stops_before_facade"] =
            Vector3.Distance(
                outsideWall,
                dawnport.Architecture.ClearCamera(outsideWall, insideWall)
            ) < 6;
        var dispatch = dawnport.Architecture.Root.Find("DISPATCH").GetComponent<MeshRenderer>();
        Vector3 signSide = dispatch.transform.position + DawnportLayout.Forward * .75f;
        dawnport.Architecture.UpdateKioskLabels(signSide + DawnportLayout.Forward * 2.5f);
        // The old overlay disappeared within 3.5 metres. A fitted, depth-tested label now
        // remains physically on the plaque when approached. Measure its actual projected size.
        float pixelsPerMetreAtOne =
            cam.pixelHeight / (2 * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad));
        Vector3 inkSize = Vector3.Scale(dispatch.localBounds.size, dispatch.transform.lossyScale);
        float closeWidth = pixelsPerMetreAtOne * Mathf.Abs(inkSize.x) / 3.25f;
        bool fittedClose =
            dispatch.enabled && closeWidth >= 28 && closeWidth <= cam.pixelWidth * .32f;
        dawnport.Architecture.UpdateKioskLabels(
            dispatch.transform.position - DawnportLayout.Forward * 3
        );
        bool opaqueBack = !dispatch.enabled;
        dawnport.Architecture.UpdateKioskLabels(signSide + DawnportLayout.Forward * 4);
        float readableHeight = pixelsPerMetreAtOne * Mathf.Abs(inkSize.y) / 4.75f;
        checks["dispatch_sign_remains_readable_without_filling_camera"] =
            fittedClose && opaqueBack && dispatch.enabled && readableHeight >= 8;
        Debug.Log(
            $"Dispatch plaque: close width {closeWidth:F1} px, street glyph height {readableHeight:F1} px, front {dispatch.enabled}, solid back {opaqueBack}."
        );
        Vector3 signFocus = signSide + DawnportLayout.Forward * 2;
        checks["dispatch_panel_blocks_third_person_camera"] =
            Vector3.Distance(
                signFocus,
                dawnport.Architecture.ClearCamera(signFocus, signSide - DawnportLayout.Forward * 2)
            ) < 3;
        var portBefore = dawnport.World(DawnportLayout.NoticeBoard, 1.15f);
        var focus = expedition.Focus;
        RebaseOrigin(new Vector3(320, -80, 240));
        checks["origin_shift_preserves_port_and_resident_coordinates"] =
            Vector3.Distance(
                dawnport.World(DawnportLayout.NoticeBoard, 1.15f) - expedition.Focus,
                portBefore - focus
            ) < .025f;
        foreach (var preset in new[] { 0, 1, 2 })
        {
            preferences.quality = preset;
            ApplyPreferences();
            for (int i = 0; i < 15; i++)
                PadFeed(pad, new GamepadState(), .03f);
            checks["resident_budget_follows_quality_" + preset] =
                dawnport.Crowd.Population
                == (
                    preset == 0 ? 24
                    : preset == 1 ? 36
                    : 48
                );
        }
        checks["dawnport_checkpoint_validation_accepts_complete_state"] = CaptureCampaign()
            .Validate();
        var invalid = voyager.dawnport;
        invalid.accepted = true;
        checks["dawnport_checkpoint_rejects_invalid_job"] = !invalid.Validate();
        PlacePortCrew(DawnportLayout.NoticeBoard + Vector2.up * 1.5f, -DawnportLayout.Forward);
        float paid = civilization.alloy;
        HoldPortAction(pad);
        checks["completed_jobs_never_pay_twice"] =
            civilization.alloy == paid
            && voyager.dawnport.completed == DawnportJobs.Jobs.Length
            && !voyager.dawnport.accepted;
        PlacePortCrew(new Vector2(34, 151), DawnportLayout.Forward);
        civilFilmCamera = true;
        civilFilmAt = dawnport.World(new Vector2(34, 151), 450);
        civilFilmLook = expedition.Focus;
        civilFilmClearance = 400;
        for (int i = 0; i < 8; i++)
            yield return null;
        checks["native_terrain_contacts_follow_crew_with_camera_above"] =
            SurfaceScatter.Current.BoundPlanet == dawnport.Planet;
        civilFilmCamera = false;
        InputSystem.RemoveDevice(pad);
        Controls.TestDevice = null;
        Controls.Poll();

        PlacePortCrew(new Vector2(-7.8f, 73), -DawnportLayout.Forward);
        yield return CaptureDawnport(
            "dawnport-approach.png",
            new Vector2(0, 140),
            42,
            new Vector2(0, 38),
            6
        );
        yield return CaptureDawnport(
            "dawnport-street.png",
            new Vector2(3.15f, 81),
            2.8f,
            new Vector2(-3, 34),
            4.0f
        );
        yield return CaptureDawnport(
            "dawnport-market.png",
            new Vector2(-12, 67),
            1.95f,
            new Vector2(-18, 56),
            1.2f
        );
        PlacePortCrew(new Vector2(-8, 82), -DawnportLayout.Forward);
        chapterBanner = toastTime = 0;
        for (int i = 0; i < 24; i++)
            yield return null;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(EvidenceDir(), "dawnport-play.png"));
        yield return new WaitForSecondsRealtime(.25f);

        expedition.ResetCrew();
        ResetRover();
        chartSystem = chartPort = 0;
        var port = ports[0];
        Vector3 padNormal = DawnportLayout.Direction(port.radius, DawnportLayout.LandingPad);
        home = expedition.Nearest(Pos(player));
        player = Make(home.body.P - padNormal * 8100, Vector3.zero);
        EngageRoute();
        Vector3 last = Pos(player);
        float routeClearance = float.MaxValue;
        foreach (var waypoint in routeWaypoints)
        {
            Vector3 point = waypoint - OriginGlobal;
            routeClearance = Mathf.Min(
                routeClearance,
                SegmentDistance(home.body.P, last, point) - port.radius
            );
            last = point;
        }
        checks["atlas_routes_to_dawnport_from_far_side_of_pelagos"] =
            cruising
            && routeWaypoints.Count > 4
            && routeClearance > 250
            && WorldDistance(routeGlobal, port.global + padNormal * (port.radius + 350)) < .02f;
        paused = true;

        string report = SurfaceJSON(checks);
        File.WriteAllText(Path.Combine(EvidenceDir(), "dawnport-runtime-checks.json"), report);
        Debug.Log("DAWNPORT_QA " + report);
        yield return new WaitForSecondsRealtime(.4f);
        Application.Quit();
    }

    IEnumerator DawnportBenchmark()
    {
        yield return new WaitForSeconds(1);
        NewCampaign(3);
        preferences.quality =
            Array.IndexOf(Environment.GetCommandLineArgs(), "--ultra") >= 0 ? 2 : 1;
        ApplyPreferences();
        health = HullMaximum;
        landingAssist = false;
        player = Make(
            DawnportLayout.Ground(expedition.Nearest(Pos(player)), DawnportLayout.LandingPad, .6f)
                + expedition.Nearest(Pos(player)).body.P,
            Vector3.zero
        );
        ToggleWheels();
        for (int i = 0; i < 150; i++)
            RoverStep(.01f);
        GroundBoard();
        DawnportTick(.01f, true);
        PlacePortCrew(new Vector2(-7.8f, 78), -DawnportLayout.Forward);
        chapterBanner = toastTime = 0;
        float[] times = new float[360];
        float crowdStart = dawnport.Crowd.Travel,
            trafficStart = dawnport.TrafficTravel;
        var start = expedition.Focus;
        for (int i = 0; i < 450; i++)
        {
            Vector3 target = dawnport.World(new Vector2(-7.8f, 11), 1.15f);
            expedition.ScriptWalk((target - expedition.Focus).normalized);
            yield return null;
            if (i == 89)
            {
                crowdStart = dawnport.Crowd.Travel;
                trafficStart = dawnport.TrafficTravel;
                start = expedition.Focus;
            }
            if (i >= 90)
                times[i - 90] = Time.unscaledDeltaTime * 1000;
        }
        Array.Sort(times);
        float sum = 0;
        foreach (float sample in times)
            sum += sample;
        var report = new DawnportFrameReport
        {
            device = SystemInfo.graphicsDeviceName,
            width = Screen.width,
            height = Screen.height,
            quality = quality,
            residents = dawnport.Crowd.Population,
            samples = times.Length,
            fps = 1000 * times.Length / sum,
            p95Ms = times[341],
            worstMs = times[times.Length - 1],
            travelledMetres = Vector3.Distance(start, expedition.Focus),
            crowdMetres = dawnport.Crowd.Travel - crowdStart,
            trafficMetres = dawnport.TrafficTravel - trafficStart,
        };
        File.WriteAllText(
            Path.Combine(EvidenceDir(), "dawnport-performance.json"),
            JsonUtility.ToJson(report, true)
        );
        Application.Quit();
    }

    [Serializable]
    sealed class DawnportFrameReport
    {
        public string device;
        public int width,
            height,
            quality,
            residents,
            samples;
        public float fps,
            p95Ms,
            worstMs,
            travelledMetres,
            crowdMetres,
            trafficMetres;
    }
}
