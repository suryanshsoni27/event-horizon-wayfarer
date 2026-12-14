using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Profiling;
using Beat = FirstLightBeat;

public sealed partial class DefenseGame
{
    [Serializable]
    sealed class FirstLightProfile
    {
        public string scene,
            device;
        public int width,
            height,
            quality,
            frames,
            cpuSamples,
            gpuSamples;
        public float fps,
            p95Ms,
            p99Ms,
            worstMs,
            medianMs,
            slowestPercentFps,
            meanCpuMs,
            meanGpuMs;
        public long unityAllocatedBytes;
    }

    int firstFilmFrame;
    bool firstFilming;
    StormbreakFilmAudio firstFilmSound;
    StreamWriter firstFilmLog;
    string FirstFilmDir => Path.Combine(EvidenceDir(), "frames");

    IEnumerator FirstShot(string id, int length = 45, bool clean = true)
    {
        firstLightClean = clean;
        int count = firstFilming ? length : 5;
        for (int i = 0; i < count; i++)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            if (!firstFilming && i != count / 2)
                continue;
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            if (i == count / 2)
                File.WriteAllBytes(
                    Path.Combine(EvidenceDir(), "firstlight-" + id + ".png"),
                    tex.EncodeToPNG()
                );
            if (firstFilming)
            {
                File.WriteAllBytes(
                    Path.Combine(FirstFilmDir, "frame-" + firstFilmFrame.ToString("D5") + ".jpg"),
                    tex.EncodeToJPG(89)
                );
                firstFilmLog.WriteLine(firstFilmFrame + "," + id);
                firstFilmSound.Frame();
                firstFilmFrame++;
            }
            Destroy(tex);
        }
        firstLightClean = false;
        if (captureGlass)
            yield return GlassFrames(id);
    }

    IEnumerator FirstProfile(string label)
    {
        using var counters = new GlassCounters();
        var samples = new float[180];
        var timing = new FrameTiming[1];
        var report = new FirstLightProfile
        {
            scene = label,
            device = SystemInfo.graphicsDeviceName,
            quality = quality,
            width = Screen.width,
            height = Screen.height,
            frames = samples.Length,
        };
        double total = 0,
            cpu = 0,
            gpu = 0;
        for (int i = -45; i < samples.Length; i++)
        {
            FrameTimingManager.CaptureFrameTimings();
            yield return null;
            if (i < 0)
                continue;
            counters.Sample();
            samples[i] = Time.unscaledDeltaTime * 1000;
            total += samples[i];
            if (FrameTimingManager.GetLatestTimings(1, timing) == 0)
                continue;
            if (timing[0].cpuFrameTime > 0)
            {
                cpu += timing[0].cpuFrameTime;
                report.cpuSamples++;
            }
            if (timing[0].gpuFrameTime > 0)
            {
                gpu += timing[0].gpuFrameTime;
                report.gpuSamples++;
            }
        }
        counters.Save(Path.Combine(EvidenceDir(), "counters-" + label + ".csv"));
        File.WriteAllLines(
            Path.Combine(EvidenceDir(), "frames-" + label + ".csv"),
            Array.ConvertAll(
                samples,
                x => x.ToString("R", System.Globalization.CultureInfo.InvariantCulture)
            )
        );
        Array.Sort(samples);
        report.medianMs = (samples[89] + samples[90]) * .5f;
        report.slowestPercentFps = 2000 / (samples[178] + samples[179]);
        report.fps = (float)(samples.Length * 1000 / total);
        report.p95Ms = samples[Mathf.CeilToInt(samples.Length * .95f) - 1];
        report.p99Ms = samples[Mathf.CeilToInt(samples.Length * .99f) - 1];
        report.worstMs = samples[samples.Length - 1];
        report.meanCpuMs = report.cpuSamples > 0 ? (float)(cpu / report.cpuSamples) : 0;
        report.meanGpuMs = report.gpuSamples > 0 ? (float)(gpu / report.gpuSamples) : 0;
        report.unityAllocatedBytes = Profiler.GetTotalAllocatedMemoryLong();
        File.WriteAllText(
            Path.Combine(EvidenceDir(), "timing-" + label + ".json"),
            JsonUtility.ToJson(report, true)
        );
    }

    // Test driver plans on the actual floor and sweeps the same body through the real solids.
    // Only joystick samples move the player. A missing connection becomes a test failure.
    List<Vector3> FirstWalkRoute(Vector3 from, Vector3 to, float reach)
    {
        const float step = .66f;
        var nodes = new List<Vector3> { from };
        var parent = new List<int> { -1 };
        var open = new Queue<int>();
        open.Enqueue(0);
        var seen = new HashSet<Vector2Int> { Vector2Int.zero };
        Vector2Int[] dirs = { Vector2Int.up, Vector2Int.right, Vector2Int.down, Vector2Int.left };
        while (open.Count > 0 && nodes.Count < 14500)
        {
            int index = open.Dequeue();
            var point = nodes[index];
            if (Vector3.Distance(point, to) < reach)
            {
                var path = new List<Vector3>();
                while (index > 0)
                {
                    path.Add(nodes[index]);
                    index = parent[index];
                }
                path.Reverse();
                return path;
            }
            var cell = new Vector2Int(
                Mathf.RoundToInt((point.x - from.x) / step),
                Mathf.RoundToInt((point.z - from.z) / step)
            );
            foreach (var direction in dirs)
            {
                var next = cell + direction;
                if (seen.Contains(next))
                    continue;
                Vector3 dest = new Vector3(from.x + next.x * step, point.y, from.z + next.y * step);
                Vector3 a = firstQuay.World(point + Vector3.up * .8f),
                    b = firstQuay.World(dest + Vector3.up * .8f);
                if (firstQuay.Constrain(a, b, .32f, out _))
                    continue;
                if (!firstQuay.TryFloor(firstQuay.World(dest), out var surface, out _))
                    continue;
                dest = firstQuay.Local(surface);
                if (Mathf.Abs(dest.y - point.y) > .65f)
                    continue;
                seen.Add(next);
                parent.Add(index);
                open.Enqueue(nodes.Count);
                nodes.Add(dest);
            }
        }
        Debug.LogWarning(
            "First Light route unavailable from " + from + " to " + to + " examined " + nodes.Count
        );
        return new List<Vector3>();
    }

    IEnumerator FirstWalk(Gamepad pad, Vector3 target, float range, bool quay)
    {
        Vector3 dest = quay ? firstQuay.Local(target) : firstVessel.Local(target);
        var path = quay
            ? FirstWalkRoute(Passage.localFeet, dest, range)
            : new List<Vector3> { new Vector3(0, 0, dest.z), dest };
        var timer = 0;
        for (int node = 0; node < path.Count && timer < 2400; node++)
        {
            for (int tick = 0; tick < 60 && timer++ < 2400; tick++)
            {
                Vector3 diff = path[node] - Passage.localFeet;
                diff.y = 0;
                if (diff.magnitude < (quay ? .18f : .43f))
                    break;
                var dir = Quaternion.Euler(0, -Passage.yaw, 0) * diff.normalized;
                PadFeed(
                    pad,
                    new GamepadState
                    {
                        leftStick =
                            new Vector2(dir.x, dir.z) * Mathf.Clamp(diff.magnitude * 1.6f, .47f, 1),
                    },
                    .05f
                );
                if (timer % 14 == 0)
                {
                    PadFeed(pad, default, 0);
                    yield return null;
                }
            }
        }
        PadFeed(pad, default, .055f);
    }

    bool FirstVerify(Dictionary<string, bool> checks, string label, bool condition)
    {
        checks[label] = condition;
        if (condition)
            Debug.Log("First Light passed " + label);
        else
        {
            Debug.LogError(
                "First Light failed "
                    + label
                    + " at "
                    + Passage?.beat
                    + " feet "
                    + Passage?.localFeet
                    + " range "
                    + (
                        FirstLightActive
                            ? Vector3.Distance(
                                Passage.InQuay || Passage.OnDeck ? FirstFeet
                                    : GroundActive ? expedition.Focus
                                    : Pos(player),
                                FirstObjective()
                            )
                            : 0
                    )
                    + " paused "
                    + paused
                    + " panel "
                    + voyagerPanel
                    + " chart "
                    + (dawnport != null ? dawnport.Coordinates(Pos(player)) : Vector2.zero)
                    + " native altitude "
                    + expedition.Alt(Pos(player))
                    + " velocity "
                    + Vel(player)
                    + " targets "
                    + Passage?.gates
            );
            SaveChecks("firstlight-checks.json", checks);
            Application.Quit(2);
        }
        return condition;
    }

    IEnumerator FirstLightChecks()
    {
        yield return new WaitForSecondsRealtime(.65f);
        var checks = new Dictionary<string, bool>();
        FirstLightCivicChecks.Run(checks);
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        PadFeed(pad, default);
        var args = Environment.GetCommandLineArgs();
        captureGlass = Array.IndexOf(args, "--glass-qa") >= 0;
        firstFilming = Array.IndexOf(args, "--firstlight-film") >= 0;
        bool profile = Array.IndexOf(args, "--firstlight-profile") >= 0;
        recordingLantern = Array.IndexOf(args, "--lantern-film") >= 0;
        bool motor = Array.IndexOf(args, "--motor-qa") >= 0;
        if (recordingLantern || captureGlass || motor)
            preferences.music = 0;
        bool probe = Array.IndexOf(args, "--lantern-preview") >= 0;
        bool lantern = recordingLantern || probe || Array.IndexOf(args, "--lantern-qa") >= 0;
        preferences.presentationPreset = 0;
        preferences.quality =
            Array.IndexOf(args, "--firstlight-performance") >= 0 ? 0
            : Array.IndexOf(args, "--glass-balanced") >= 0 ? 1
            : 2;
        ApplyPreferences();
        if (firstFilming)
        {
            Time.captureDeltaTime = 1f / 24;
            Directory.CreateDirectory(FirstFilmDir);
            firstFilmLog = new StreamWriter(Path.Combine(FirstFilmDir, "shots.csv"));
            firstFilmLog.WriteLine("frame,shot");
            firstFilmSound = new StormbreakFilmAudio(FirstFilmDir, 24);
        }
        bool check(string name, bool ok) => FirstVerify(checks, name, ok);
        if (Array.IndexOf(args, "--lantern-legacy") >= 0)
        {
            // The harness copies one real, completed pre-Lantern record into a private QA slot.
            if (
                !check(
                    "prior_record_opens",
                    !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BH_EVIDENCE"))
                        && LoadCampaign(1)
                        && CanVisitLantern
                        && Passage.returnPhase == 0
                )
            )
                yield break;
            int recorded = Passage.disposition;
            RescueButton(pad, GamepadButton.Start);
            RescueButton(pad, GamepadButton.DpadUp);
            RescueButton(pad, GamepadButton.South);
            if (
                !check(
                    "completed_record_reopens_market",
                    Passage.Returning
                        && Passage.disposition == recorded
                        && (
                            Passage.PublicBand
                                ? firstQuay.ReliefCount == 4
                                : firstQuay.WireReelPresent
                        )
                )
            )
                yield break;
            yield return FirstWalk(pad, FirstObjective(), 1.35f, true);
            RescueButton(pad, GamepadButton.RightShoulder);
            if (
                !check(
                    "prior_record_has_voiced_return",
                    Passage.returnPhase == 1
                        && dialogue?.Ready == true
                        && dialogue.Cue == (recorded == 1 ? "publicBrief" : "privateBrief")
                )
            )
                yield break;
            yield return FirstShot("legacy-senn", 5, false);
            if (
                !check(
                    "prior_record_round_trip",
                    SaveCampaign()
                        && LoadCampaign(1)
                        && Passage.Returning
                        && Passage.returnPhase == 1
                        && Passage.disposition == recorded
                )
            )
                yield break;
            SaveChecks("firstlight-checks.json", checks);
            Controls.TestDevice = null;
            InputSystem.RemoveDevice(pad);
            Application.Quit(0);
            yield break;
        }
        var presets = new VoyagerSettings();
        var names = new HashSet<string>();
        for (int k = 0; k < 5; k++)
        {
            names.Add(presets.PresentationName);
            presets.CyclePresentation(1);
        }
        check(
            "five_unique_quality_profiles_with_legacy_default",
            names.Count == 5 && presets.quality == 1 && presets.Validate()
        );
        void tap(GamepadButton key) => RescueButton(pad, key);
        bool stage(Beat at) => Passage?.beat == at;
        if (
            !check(
                "fresh_title_defaults_to_first_light",
                HomeRows()[voyagerSelection] == HomeAction.NewCampaign
            )
        )
            yield break;
        tap(GamepadButton.South);
        if (
            !check(
                "cross_wakes_at_saltglass_while_rover_is_parked",
                stage(Beat.Wake) && RoverReady && firstQuay.SolidCount > 15 && !GroundActive
            )
        )
            yield break;
        var helmet = expedition.Motion.Performance.Art.HeadSocket.Find("Tide Service Helmet");
        var pack = expedition.Motion.Performance.Art.ChestSocket.Find("Tide Service Pack");
        if (
            !check(
                "pilot_wears_articulated_tide_suit_and_embroidered_pack",
                helmet
                    && pack
                    && helmet.GetComponent<MeshFilter>().sharedMesh.vertexCount > 128
                    && pack.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_Patch")
            )
        )
            yield break;
        var furniture = new[] { "Settee", "LoungeChair", "ParlourPlant" };
        foreach (var furnishing in furniture)
        {
            var piece = firstQuay.Root.Find(furnishing);
            if (
                !check(
                    "saltglass_imported_" + furnishing.ToLowerInvariant(),
                    piece
                        && piece.GetComponent<MeshFilter>().sharedMesh.vertexCount > 256
                        && piece.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_BaseMap")
                )
            )
                yield break;
        }
        if (probe)
        {
            foreach (bool relief in new[] { true, false })
            {
                if (!relief)
                    BeginFirstLight();
                Passage.Advance(Beat.Choice);
                FinishFirstLight(relief ? 1 : 2);
                if (relief)
                    LoadCampaign(voyager.slot);
                yield return LanternRoute(pad, checks, relief, profile);
            }
            SaveChecks("firstlight-checks.json", checks);
            Application.Quit(0);
            yield break;
        }
        bool deckDiagnostic = Array.IndexOf(args, "--firstlight-deck-diagnostic") >= 0;
        if (deckDiagnostic)
            StartFirstDeck();
        else
        {
            yield return FirstShot("apartment", 55);
            if (profile)
                yield return FirstProfile("apartment");
            if (Array.IndexOf(args, "--glass-tour") >= 0)
                yield return BalconyTour(pad, checks);
            tap(GamepadButton.RightShoulder);
            if (!check("shutters_respond_to_context_button", Passage.blinds))
                yield break;
            yield return FirstWalk(pad, FirstObjective(), 1.38f, true);
            tap(GamepadButton.RightShoulder);
            if (!check("walk_and_collect_tide_ledger", stage(Beat.LiftLobby)))
                yield break;
            yield return FirstShot("ledger", 36, false);
            yield return FirstWalk(pad, FirstObjective(), 1.07f, true);
            tap(GamepadButton.RightShoulder);
            if (!check("walk_into_animated_lift", stage(Beat.Descend)))
                yield break;
            for (int i = 0; i < 72; i++)
                PadFeed(pad, default, .05f);
            float midway = Passage.lift;
            Vector3 cabin = Passage.localFeet;
            if (
                !check(
                    "mid_lift_slot_survives_reload",
                    midway > .1f
                        && midway < .8f
                        && SaveCampaign()
                        && LoadCampaign(voyager.slot)
                        && Mathf.Abs(Passage.lift - midway) < .001f
                        && Vector3.Distance(Passage.localFeet, cabin) < .045f
                )
            )
                yield break;
            tap(GamepadButton.Start);
            float frozen = Passage.elapsed;
            for (int i = 0; i < 6; i++)
                PadFeed(pad, default, .05f);
            if (
                !check(
                    "options_freezes_local_clock_and_lift",
                    VoyagerMenuOpen && Passage.elapsed == frozen
                )
            )
                yield break;
            tap(GamepadButton.East);
            yield return FirstShot("lift", 39);
            for (int i = 0; i < 210 && stage(Beat.Descend); i++)
                PadFeed(pad, default, .05f);
            if (
                !check(
                    "lift_reaches_walkable_promenade",
                    stage(Beat.Cafe) && firstQuay.LiftHeight < .03f
                )
            )
                yield break;
            Vector3 crossing =
                dawnport.Civic.CrossingWorld()
                - firstQuay.Root.forward * 2.9f
                - firstQuay.Root.right * 2;
            yield return FirstWalk(pad, crossing, 1.1f, true);
            float bearing = Passage.yaw;
            Passage.yaw = 34;
            newInteriorCamera = true;
            yield return FirstShot("crossing", 50);
            if (motor)
            {
                if (
                    !check(
                        "six_different_traffic_bodies_with_correct_wheel_stations",
                        FleetAssembled()
                    )
                )
                    yield break;
                yield return MotorFleet();
            }
            Passage.yaw = bearing;
            yield return FirstWalk(pad, FirstObjective(), 1.35f, true);
            yield return FirstShot("cafe", 55);
            if (profile)
                yield return FirstProfile("cafe");
            tap(GamepadButton.RightShoulder);
            if (!check("cross_quay_and_collect_recording", stage(Beat.MotorPool)))
                yield break;
            PadFeed(pad, default, .045f);
            var eyes = cam.WorldToViewportPoint(dawnport.Civic.StewardEyes);
            if (
                !check(
                    "r1_frames_the_living_steward_across_the_counter",
                    sennCameraLive
                        && dawnport.Civic.StewardSeen
                        && eyes.z > 0
                        && eyes.x > .08f
                        && eyes.x < .92f
                        && eyes.y > .12f
                        && eyes.y < .96f
                )
            )
                yield break;
            if (!firstFilming)
                for (int i = 0; i < 29; i++)
                    PadFeed(pad, default, .055f);
            yield return FirstShot("senn", 104);
            PadFeed(pad, new GamepadState { rightStick = new Vector2(.5f, 0) }, .05f);
            if (
                !check(
                    "right_stick_returns_the_camera_to_free_exploration",
                    !sennCameraLive && stage(Beat.MotorPool)
                )
            )
                yield break;
            PadFeed(pad, default, .05f);
            if (Array.IndexOf(args, "--glass-tour") >= 0)
                yield return GlassworksChecks(pad, checks);
            yield return FirstWalk(pad, FirstObjective(), 3.35f, true);
            tap(GamepadButton.RightShoulder);
            if (
                !check(
                    "walk_down_ramp_and_enter_deployed_rover",
                    stage(Beat.Waterfront) && RoverReady
                )
            )
                yield break;
            yield return FirstShot("rover", 43);
            if (motor)
            {
                if (profile)
                    yield return FirstProfile("rover");
                if (!check("six_meridian_tires_on_the_raised_quay", roverView.ContactWheels == 6))
                    yield break;
                yield return MotorBody();
            }
            // Inspect the fitted wheels from the street, then switch to the driver's seat.
            // These are the ordinary orbit stick and view-cycle actions available to players.
            for (int i = 0; i < 32; i++)
                PadFeed(pad, new GamepadState { rightStick = new Vector2(.88f, 0) }, .05f);
            PadFeed(pad, default, .05f);
            if (
                !check(
                    "parked_survey_coach_can_be_viewed_in_profile",
                    roverCameraMode == 0 && Mathf.Abs(Mathf.DeltaAngle(0, roverCameraYaw)) > 74
                )
            )
                yield break;
            yield return FirstShot("survey", 51);
            tap(GamepadButton.RightStick);
            if (!check("r3_puts_the_player_at_the_harbour_driving_controls", roverCameraMode == 1))
                yield break;
            yield return FirstShot("cab", 43);
            if (motor && profile)
                yield return FirstProfile("cab");
            tap(GamepadButton.RightStick);
            tap(GamepadButton.RightStick);
            Vector3 from = Pos(player);
            for (int i = 0; i < 1200; i++)
            {
                var delta = FirstObjective() - Pos(player);
                float d = delta.magnitude;
                if ((i % 200) == 0)
                {
                    bool road = FirstLightQuay.SampleQuayRoad(
                        dawnport.Planet,
                        Pos(player),
                        out var floor,
                        out var normal
                    );
                    Debug.Log(
                        $"First Light drive {i} chart {dawnport.Coordinates(Pos(player))} speed {Vel(player).magnitude} road {road} grip {roverOnRoad} chassis {Vector3.Distance(floor, Pos(player))} bank {Vector3.Angle(normal, (Pos(player) - dawnport.Planet.body.P).normalized)} pedal {roverDrive} control {Controls.R2} steer {roverSteer} foot {GroundActive} angle {Vector3.SignedAngle(ShipForward, Vector3.ProjectOnPlane(delta, ShipUp), ShipUp)}"
                    );
                }
                if (d < 12)
                    break;
                float angle = Vector3.SignedAngle(
                    ShipForward,
                    Vector3.ProjectOnPlane(delta, ShipUp),
                    ShipUp
                );
                PadFeed(
                    pad,
                    new GamepadState
                    {
                        rightTrigger = d > 23 ? .84f : .38f,
                        leftStick = new Vector2(Mathf.Clamp(angle / 30, -1, 1), 0),
                    },
                    .05f
                );
                if (i % 16 == 0)
                    yield return null;
                if (Vector3.Distance(from, Pos(player)) > 12 && !checks.ContainsKey("driving_view"))
                {
                    checks["driving_view"] = true;
                    yield return FirstShot("road", 39);
                    if (motor)
                    {
                        tap(GamepadButton.RightStick);
                        yield return FirstShot("moving-cab", 31);
                        tap(GamepadButton.RightStick);
                        tap(GamepadButton.RightStick);
                    }
                }
            }
            for (int i = 0; i < 100 && Vel(player).magnitude > .62f; i++)
                PadFeed(pad, Press(GamepadButton.South), .05f);
            if (Vector3.Distance(Pos(player), FirstObjective()) > 18)
                yield return FirstShot("blocked-drive", 8, false);
            PadFeed(pad, default, .04f);
            tap(GamepadButton.RightShoulder);
            if (
                !check(
                    "native_rover_drive_brake_and_disembark_at_berth",
                    Vector3.Distance(from, Pos(player)) > 32 && GroundActive && stage(Beat.Airlock)
                )
            )
                yield break;
            if (motor)
            {
                SaveChecks("firstlight-checks.json", checks);
                Application.Quit(0);
                yield break;
            }
            for (
                int i = 0;
                i < 720 && Vector3.Distance(expedition.Focus, FirstObjective()) > 2.25f;
                i++
            )
            {
                var up = (expedition.Focus - dawnport.Planet.body.P).normalized;
                var dir = Vector3
                    .ProjectOnPlane(FirstObjective() - expedition.Focus, up)
                    .normalized;
                var crew = expedition.Capture();
                var ahead =
                    Quaternion.AngleAxis(crew.yaw, up)
                    * PlanetExpedition.SurfaceTangent(up, crew.heading);
                PadFeed(
                    pad,
                    new GamepadState
                    {
                        leftStick = new Vector2(
                            Vector3.Dot(Vector3.Cross(up, ahead), dir),
                            Vector3.Dot(ahead, dir)
                        ),
                    },
                    .055f
                );
                if (i % 16 == 0)
                    yield return null;
            }
            PadFeed(pad, default, .04f);
            tap(GamepadButton.RightShoulder);
        }
        if (!check("walk_aboard_via_real_ramp", stage(Beat.Bridge)))
            yield break;
        yield return FirstWalk(
            pad,
            firstVessel.World(FirstLightVessel.Engineering + Vector3.right * .6f),
            1,
            false
        );
        yield return FirstShot("crew", 50);
        yield return FirstWalk(pad, FirstObjective(), 1, false);
        yield return FirstShot("bridge", 54);
        tap(GamepadButton.RightShoulder);
        if (
            !check(
                "helm_starts_native_climb",
                stage(Beat.Launch) && !RoverDeployed && !GroundActive && Passage.checkedCoil
            )
        )
            yield break;
        bool manual = Passage.guided;
        tap(GamepadButton.RightShoulder);
        manual &= !Passage.guided;
        tap(GamepadButton.RightShoulder);
        if (!check("flight_assist_yields_and_reengages", manual && Passage.guided))
            yield break;
        PadFeed(pad, default, .05f);
        if (
            !check(
                "low_altitude_thrusters_couple_to_the_wind_field",
                VoyagerVfx.Current != null && VoyagerVfx.Current.FirstLightWashStrength > 0
            )
        )
            yield break;
        yield return FirstShot("takeoff", 55);
        for (int i = 0; i < 2500 && !stage(Beat.Station); i++)
        {
            PadFeed(pad, default, .06f);
            if (i % 16 == 0)
                yield return null;
            if (
                stage(Beat.Approach)
                && expedition.Alt(Pos(player)) > 4200
                && !checks.ContainsKey("planet_observation_camera")
            )
            {
                tap(GamepadButton.DpadDown);
                checks["planet_observation_camera"] = Passage.watchPlanet;
                yield return FirstShot("pelagos", 46);
                tap(GamepadButton.DpadDown);
            }
            if (
                stage(Beat.Approach)
                && Passage.gates == 1
                && !checks.ContainsKey("approach_capture")
            )
            {
                checks["approach_capture"] = true;
                yield return FirstShot("approach", 57);
            }
        }
        if (
            !check(
                "climb_orbit_all_three_gates_and_dock",
                stage(Beat.Station) && Passage.gates == 3 && expedition.Alt(Pos(player)) > 4000
            )
        )
            yield break;
        yield return FirstShot("station", 56);
        tap(GamepadButton.LeftShoulder);
        if (!check("leave_the_flight_seat_at_relay", Passage.cabinWatch))
            yield break;
        Vector3 local = Passage.localFeet,
            origin = firstVessel.DeckFrame.position;
        for (int i = 0; i < 65; i++)
            PadFeed(pad, default, .055f);
        if (
            !check(
                "boots_hold_relative_to_moving_cabin",
                Vector3.Distance(local, Passage.localFeet) < .05f
                    && Vector3.Distance(origin, firstVessel.DeckFrame.position) > .05f
            )
        )
            yield break;
        tap(GamepadButton.RightShoulder);
        tap(GamepadButton.RightShoulder);
        if (!check("relay_jump_starts", stage(Beat.Jump)))
            yield break;
        for (int i = 0; i < 12; i++)
            PadFeed(pad, default, .06f);
        tap(GamepadButton.RightShoulder);
        if (!check("crossing_can_be_cancelled", stage(Beat.Station)))
            yield break;
        tap(GamepadButton.RightShoulder);
        for (int i = 0; i < 200 && stage(Beat.Jump); i++)
            PadFeed(pad, default, .06f);
        if (
            !check(
                "umbra_reached_in_close_orbit",
                stage(Beat.Receiver)
                    && Vector3.Distance(Pos(player), FirstObjective()) / ports[3].radius < 20
            )
        )
            yield break;
        if (
            !check(
                "cutter_survives_transfer_and_downwash_stays_at_home",
                firstVessel.DeckFrame.gameObject.activeInHierarchy
                    && displacedHull != null
                    && !Shader.IsKeywordEnabled("WAYFARER_CUTTER_WASH")
            )
        )
            yield break;
        yield return FirstShot("umbra", 56);
        for (int i = 0; i < 300 && stage(Beat.Receiver); i++)
            PadFeed(pad, default, .05f);
        if (!check("receiver_decodes_the_tidally_delayed_message", stage(Beat.Choice)))
            yield break;
        yield return FirstShot("signal", 52, false);
        var decisionCheckpoint = File.ReadAllBytes(CampaignPath(voyager.slot));
        float science = civilization.science;
        tap(GamepadButton.RightShoulder);
        if (
            !check(
                "public_warning_changes_service_price_and_science",
                stage(Beat.Complete)
                    && Passage.disposition == 1
                    && DawnportServicePrice == 6
                    && civilization.science >= science + 24
            )
        )
            yield break;
        float received = civilization.science;
        FinishFirstLight(1);
        if (
            !check(
                "replay_cannot_duplicate_payment_and_ending_restores",
                civilization.science == received
                    && LoadCampaign(voyager.slot)
                    && Passage.disposition == 1
            )
        )
            yield break;
        FirstLightMenu();
        if (!check("earned_cutter_can_be_stored_and_requipped", Passage.hangared))
            yield break;
        FirstLightMenu();
        if (
            !check(
                "cutter_ownership_restores_with_the_loadout",
                !Passage.hangared && LoadCampaign(voyager.slot) && !Passage.hangared
            )
        )
            yield break;
        if (recordingLantern)
            StartLanternFilm();
        if (lantern)
            yield return LanternRoute(pad, checks, true, profile);
        // Replay only the isolated test slot to verify the mutually exclusive alternative.
        File.WriteAllBytes(CampaignPath(voyager.slot), decisionCheckpoint);
        if (!LoadCampaign(voyager.slot))
            yield break;
        tap(GamepadButton.LeftShoulder);
        if (
            !check(
                "private_recording_rewards_research_and_retains_port_tariff",
                stage(Beat.Complete)
                    && Passage.disposition == 2
                    && DawnportServicePrice == 12
                    && civilization.science >= science + 36
            )
        )
            yield break;
        if (lantern)
            yield return LanternRoute(pad, checks, false, profile);
        SaveChecks("firstlight-checks.json", checks);
        firstFilmSound?.Dispose();
        firstFilmLog?.Dispose();
        Controls.TestDevice = null;
        InputSystem.RemoveDevice(pad);
        Time.captureDeltaTime = 0;
        Application.Quit(0);
    }
}
