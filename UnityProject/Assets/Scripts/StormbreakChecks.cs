using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class DefenseGame
{
    const int RescueCaptureFps = 24;
    RescueFilm worldCutawayFilm;

    // These inputs are generated only by the packaged QA coroutine. They enter through
    // Unity's gamepad device; game code owns the flight, collisions and every mission decision.
    GamepadState RescuePilot(StormbreakFrame f, ref bool reapproach)
    {
        Vector3 position = Pos(player),
            velocity = Vel(player);
        bool corridor = f.phase == StormbreakRun.Phase.Corridor;
        Vector3 delta = f.objective - position;
        Vector3 desiredVelocity;
        if (corridor)
        {
            float ahead = Vector3.Dot(position - f.objective, f.gateForward);
            if (ahead > 2)
                reapproach = true;
            if (ahead < -28)
                reapproach = false;
            Vector3 target = delta + f.gateForward * (reapproach ? -52 : 23);
            desiredVelocity = Vector3.ClampMagnitude(target * .7f, 23);
        }
        else
        {
            float gain = f.phase == StormbreakRun.Phase.Rendezvous ? .58f : .78f;
            desiredVelocity = f.transportVelocity + Vector3.ClampMagnitude(delta * gain, 20);
        }
        Vector3 correction = desiredVelocity - velocity;
        Vector3 guide = desiredVelocity + Vector3.ClampMagnitude(correction, 10) * .65f;
        Vector3 up = (position - rescuePlanet.body.P).normalized;
        if (guide.sqrMagnitude < 1)
            guide = f.forward;
        Vector3 look = Quaternion.Inverse(desiredRotation) * guide.normalized;
        float yawError = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
        float pitchError = Mathf.Asin(Mathf.Clamp(look.y, -1, 1)) * Mathf.Rad2Deg;
        Vector3 acceleration =
            correction * 1.7f
            + velocity * (.025f * expedition.Density * velocity.magnitude)
            + up * (.50f * Vector3.Dot(velocity, up));
        Vector3 local = Quaternion.Inverse(shipRotation) * acceleration;
        float brake = local.z < -1.25f && velocity.magnitude > 1.3f ? 1 : 0;
        var state = new GamepadState
        {
            rightStick = RescueStick(new Vector2(yawError * .057f, pitchError * .064f)),
            leftStick = RescueStick(new Vector2(local.x, local.y) / 3.15f),
            rightTrigger = local.z > .1f ? Mathf.Lerp(.07f, 1, Mathf.Clamp01(local.z / 8.1f)) : 0,
            leftTrigger = brake,
        };
        Vector3 levelUp = Vector3.ProjectOnPlane(up, ShipForward);
        float roll = Vector3.SignedAngle(ShipUp, levelUp, ShipForward);
        if (roll > 4)
            state = state.WithButton(GamepadButton.LeftShoulder);
        if (roll < -4)
            state = state.WithButton(GamepadButton.RightShoulder);
        return state;
    }

    Vector2 RescueStick(Vector2 command)
    {
        float size = command.magnitude;
        return size < .013f
            ? Vector2.zero
            : command / size * Mathf.Lerp(preferences.deadzone, 1, Mathf.Clamp01(size));
    }

    void RescueButton(Gamepad pad, GamepadButton key)
    {
        PadFeed(pad, default);
        PadFeed(pad, Press(key));
        PadFeed(pad, default);
    }

    sealed class RescueFilm : IDisposable
    {
        readonly string folder;
        readonly StreamWriter index;
        readonly StormbreakFilmAudio audio;
        public int Count { get; private set; }

        public RescueFilm(string evidence, string directory = "stormbreak-film")
        {
            folder = Path.Combine(evidence, directory);
            Directory.CreateDirectory(folder);
            index = new StreamWriter(Path.Combine(folder, "index.csv"));
            index.WriteLine("frame,leg,mission_time,gate,link,escort,integrity,storm");
            audio = new StormbreakFilmAudio(folder, RescueCaptureFps);
        }

        public void Write(Texture2D screen, string leg, StormbreakFrame f)
        {
            File.WriteAllBytes(
                Path.Combine(folder, "frame-" + Count.ToString("D6") + ".jpg"),
                screen.EncodeToJPG(88)
            );
            index.WriteLine(
                string.Format(
                    CultureInfo.InvariantCulture,
                    "{0},{1},{2:F3},{3},{4:F4},{5:F4},{6:F4},{7:F4}",
                    Count,
                    leg,
                    f.elapsed,
                    f.gate,
                    f.link,
                    f.escort,
                    f.integrity,
                    f.storm
                )
            );
            audio.Frame();
            Count++;
        }

        public void Dispose()
        {
            index.Dispose();
            audio.Dispose();
        }
    }

    // Capture the same composited frame for game footage and the corresponding QA still.
    void CaptureRescueScreen(
        RescueFilm film,
        string leg,
        string photo,
        StormbreakFrame? recorded = null
    )
    {
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            if (photo != null)
                File.WriteAllBytes(
                    Path.Combine(EvidenceDir(), "stormbreak-" + photo + ".png"),
                    tex.EncodeToPNG()
                );
            if (film != null)
            {
                StormbreakFrame f;
                if (recorded.HasValue)
                    f = recorded.Value;
                else
                    TryStormbreakFrame(out f);
                film.Write(tex, leg, f);
            }
        }
        finally
        {
            Destroy(tex);
        }
    }

    IEnumerator CaptureRescuePanel(RescueFilm film, string name, int filmFrames)
    {
        int frames = film == null ? 1 : filmFrames;
        for (int i = 0; i < frames; i++)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            CaptureRescueScreen(film, name, i == 0 ? name : null);
        }
    }

    IEnumerator CaptureWorldCutaway(
        string location,
        PlanetExpedition.Planet planet = null,
        float forecastClock = 0,
        float forecastStrength = 0
    )
    {
        if (worldCutawayFilm == null)
            yield break;
        const float dt = 1f / RescueCaptureFps;
        Vector3 start = civilFilmAt;
        Vector3 forward = (civilFilmLook - start).normalized;
        var body = planet ?? expedition.Nearest(start);
        Vector3 right = Vector3.Cross((start - body.body.P).normalized, forward).normalized;
        bool wasFilming = civilFilmCamera,
            wasHidden = storyPhoto;
        civilFilmCamera = storyPhoto = true;
        try
        {
            for (int i = 0; i < 2 * RescueCaptureFps; i++)
            {
                float progress = Mathf.SmoothStep(0, 1, i / (2f * RescueCaptureFps - 1));
                civilFilmAt = start + (right * 1.12f + forward * .80f) * progress;
                yield return null;
                if (planet != null)
                {
                    // The normal camera and inhabitants have ticked. Keep this recorded forecast over
                    // the station and apply its real sound mix before rendering the same frame.
                    flightWeather.Tick(
                        cam,
                        planet,
                        preferences,
                        forecastClock + i * dt,
                        dt,
                        forecastStrength
                    );
                    voyagerAudio.FieldMix(
                        true,
                        flightWeather.Intensity,
                        flightWeather.Climate,
                        StormbreakRun.Phase.Idle,
                        forecastStrength,
                        dt
                    );
                }
                yield return new WaitForEndOfFrame();
                CaptureRescueScreen(
                    worldCutawayFilm,
                    location,
                    null,
                    new StormbreakFrame
                    {
                        elapsed = worldCutawayFilm.Count * dt,
                        storm = flightWeather == null ? 0 : flightWeather.Intensity,
                    }
                );
            }
        }
        finally
        {
            civilFilmAt = start;
            civilFilmCamera = wasFilming;
            storyPhoto = wasHidden;
        }
    }

    void TestRescueCheckpoint(Gamepad pad, Dictionary<string, bool> checks)
    {
        var elapsed = voyager.stormbreak.elapsed;
        var where = GlobalPosition;
        RescueButton(pad, GamepadButton.Start);
        for (int i = 0; i < 30; i++)
            PadFeed(pad, default, .1f);
        checks["options_pauses_the_ship_and_operation_clock"] =
            voyagerPanel == VoyagerPanel.Pause
            && paused
            && voyager.stormbreak.elapsed == elapsed
            && WorldDistance(where, GlobalPosition) < .01f;
        RescueButton(pad, GamepadButton.DpadDown);
        RescueButton(pad, GamepadButton.South);
        var saved = ReadCampaign(voyager.slot);
        var earlier = voyager;
        RescueButton(pad, GamepadButton.DpadDown);
        RescueButton(pad, GamepadButton.South);
        checks["gamepad_save_and_load_restores_actual_gate_checkpoint"] =
            saved != null
            && saved.campaign.stormbreak.gate == 1
            && saved.campaign.stormbreak.elapsed == elapsed
            && voyager != earlier
            && !paused
            && !VoyagerMenuOpen
            && voyager.stormbreak.gate == 1
            && Mathf.Abs(voyager.stormbreak.elapsed - elapsed) < .01f
            && WorldDistance(where, GlobalPosition) < .02f;
    }

    [Serializable]
    sealed class RescuePilotReport
    {
        public string phase,
            failure,
            device;
        public int inputSamples,
            gates,
            heroFrames,
            filmFrames,
            rank;
        public float elapsed,
            flightMetres,
            maxStep,
            minClearance = 100000,
            movingLinkSeconds,
            maxRelativeWhileLinked,
            peakStorm,
            lowestIntegrity = 1,
            realCaptureSeconds;
    }

    IEnumerator StormbreakChecks()
    {
        yield return new WaitForSecondsRealtime(1);
        var checks = new Dictionary<string, bool>();
        var report = new RescuePilotReport { device = SystemInfo.graphicsDeviceName };
        AddStormbreakRuleChecks(checks);
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        PadFeed(pad, default);
        preferences.quality = 2;
        ApplyPreferences();
        bool filming = Array.IndexOf(Environment.GetCommandLineArgs(), "--stormbreak-film") >= 0;
        float began = Time.realtimeSinceStartup;
        Time.captureDeltaTime = 1f / RescueCaptureFps;
        RescueFilm film = filming ? new RescueFilm(EvidenceDir()) : null;
        // Select the rescue departure beside the story opening using the title controls.
        RescueButton(pad, GamepadButton.DpadDown);
        checks["empty_record_selects_fly_stormbreak"] =
            voyagerPanel == VoyagerPanel.Home
            && ReadCampaign(slotSelection) == null
            && HomeRows()[voyagerSelection] == HomeAction.Operation;
        yield return CaptureRescuePanel(film, "title", 48);
        RescueButton(pad, GamepadButton.South);
        checks["cross_opens_operation_briefing"] =
            voyagerPanel == VoyagerPanel.Stormbreak && !campaignStarted;
        yield return CaptureRescuePanel(film, "briefing", 48);
        RescueButton(pad, GamepadButton.South);
        bool launched = TryStormbreakFrame(out var launch);
        checks["cross_launches_manual_flight_over_dawnport"] =
            launched
            && StormbreakActive
            && !landingAssist
            && !paused
            && !VoyagerMenuOpen
            && launch.phase == StormbreakRun.Phase.Corridor
            && launch.gate == 0
            && launch.distance > 75
            && launch.distance < 155
            && DawnportServicePrice == 12;

        float currentAlloy = civilization.alloy,
            currentScience = civilization.science;
        bool reapproach = false,
            checkpoint = false,
            coupled = false,
            shielded = false,
            firstGateArt = false,
            portServiceBeforeRescue = DawnportServicePrice == 12,
            hudPhotographed = false,
            linkPhotographed = false,
            escortPhotographed = false,
            heroStarted = false;
        int previousGate = 0;
        float nextDiagnostic = 0;
        var previous = GlobalPosition;
        var previousStage = StormbreakRun.Phase.Idle;
        while (StormbreakActive && report.inputSamples < 7800 && TryStormbreakFrame(out var f))
        {
            if (f.gate != previousGate)
            {
                report.gates += f.gate == previousGate + 1 ? 1 : 0;
                reapproach = false;
                previousGate = f.gate;
            }
            if (f.gate == 1 && !checkpoint)
            {
                TestRescueCheckpoint(pad, checks);
                checkpoint = true;
                if (!TryStormbreakFrame(out f))
                    break;
            }
            if (f.phase != previousStage || f.elapsed >= nextDiagnostic)
            {
                Debug.Log(
                    "STORMBREAK_PILOT "
                        + f.phase
                        + " gate="
                        + f.gate
                        + " t="
                        + f.elapsed.ToString("F1")
                        + " gap="
                        + f.distance.ToString("F1")
                        + " approach="
                        + f.relativeSpeed.ToString("F1")
                        + " link="
                        + f.link.ToString("F2")
                        + " escort="
                        + f.escort.ToString("F2")
                        + " integrity="
                        + f.integrity.ToString("F2")
                        + " v="
                        + Vel(player).magnitude.ToString("F1")
                );
                nextDiagnostic = f.elapsed + 10;
                previousStage = f.phase;
            }
            var controls = RescuePilot(f, ref reapproach);
            firstGateArt |=
                f.phase == StormbreakRun.Phase.Corridor
                && flightFrameVisible
                && flightRescueArt != null
                && flightRescueArt.VisibleGates == 2;
            if (
                f.phase == StormbreakRun.Phase.Rendezvous
                && f.linkReady
                && f.link > 0
                && f.transportVelocity.magnitude > 1
            )
            {
                report.movingLinkSeconds += 1f / RescueCaptureFps;
                report.maxRelativeWhileLinked = Mathf.Max(
                    report.maxRelativeWhileLinked,
                    f.relativeSpeed
                );
            }
            coupled |= flightRescueArt != null && flightRescueArt.CableReach > 1 && f.link > .18f;
            shielded |=
                f.phase == StormbreakRun.Phase.Escort
                && f.inFormation
                && flightWeather != null
                && flightWeather.Active
                && flightWeather.VisibleParticles > 0
                && f.storm > .67f;
            if (f.phase == StormbreakRun.Phase.Escort)
                report.peakStorm = Mathf.Max(report.peakStorm, f.storm);
            report.lowestIntegrity = Mathf.Min(report.lowestIntegrity, f.integrity);
            report.minClearance = Mathf.Min(report.minClearance, expedition.Alt(Pos(player)));
            if (f.phase == StormbreakRun.Phase.Rendezvous && f.link >= .22f)
                heroStarted = true;
            bool hero = heroStarted && report.heroFrames < 48;
            if (hero)
            {
                float u = report.heroFrames / 47f;
                Vector3 right = Vector3.Cross(f.up, f.forward).normalized;
                civilFilmCamera = stormbreakCleanCapture = true;
                civilFilmClearance = 1.2f;
                civilFilmAt =
                    f.transport
                    + f.up * 4
                    - right * 10
                    + f.forward * Mathf.Lerp(10, 3, Mathf.SmoothStep(0, 1, u));
                civilFilmLook = f.transport - f.forward * .8f;
            }
            else
                civilFilmCamera = stormbreakCleanCapture = false;
            string leg =
                hero ? "hero"
                : f.phase == StormbreakRun.Phase.Corridor ? "corridor"
                : f.phase == StormbreakRun.Phase.Rendezvous ? "rendezvous"
                : f.escort >= .87f ? "approach"
                : "escort";
            string photo = null;
            if (
                !hudPhotographed
                && f.phase == StormbreakRun.Phase.Corridor
                && f.gate == 0
                && f.distance < 104
            )
            {
                photo = "hud";
                hudPhotographed = true;
            }
            if (
                !linkPhotographed
                && !hero
                && f.phase == StormbreakRun.Phase.Rendezvous
                && f.link > .03f
            )
            {
                photo = "rendezvous";
                linkPhotographed = true;
            }
            if (!escortPhotographed && f.phase == StormbreakRun.Phase.Escort && f.storm > .74f)
            {
                photo = "escort";
                escortPhotographed = true;
            }
            if (hero && report.heroFrames == 24)
                photo = "hero";
            currentAlloy = civilization.alloy;
            currentScience = civilization.science;
            if (filming || hero)
            {
                InputSystem.QueueStateEvent(pad, controls);
                yield return null;
                yield return new WaitForEndOfFrame();
                if (filming || photo != null)
                    CaptureRescueScreen(film, leg, photo);
            }
            else
            {
                PadFeed(pad, controls, 1f / RescueCaptureFps);
                if (photo != null || report.inputSamples % 28 == 0)
                {
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    if (photo != null)
                        CaptureRescueScreen(null, leg, photo);
                }
            }
            if (hero)
                report.heroFrames++;
            float movement = WorldDistance(previous, GlobalPosition);
            report.flightMetres += movement;
            report.maxStep = Mathf.Max(report.maxStep, movement);
            previous = GlobalPosition;
            report.inputSamples++;
        }
        civilFilmCamera = stormbreakCleanCapture = false;
        var finished = voyager.stormbreak;
        report.phase = finished.phase.ToString();
        report.failure = finished.failure.ToString();
        report.rank = finished.lastRank;
        report.elapsed = finished.elapsed;
        bool won = finished.phase == StormbreakRun.Phase.Success;
        checks["crossed_all_three_beacons_using_normal_gamepad_flight"] =
            report.gates == 3
            && firstGateArt
            && report.inputSamples > 200
            && report.flightMetres > 685
            && report.maxStep < 5
            && report.minClearance > 8;
        checks["velocity_matched_to_moving_coupler_and_animated_power_transfer"] =
            report.movingLinkSeconds > 2.3f
            && report.maxRelativeWhileLinked <= StormbreakRun.MaxLinkSpeed
            && coupled
            && report.heroFrames == 48;
        checks["escorted_lantern_through_actual_weather_to_safe_approach"] =
            won
            && finished.escort == 1
            && shielded
            && report.peakStorm > .96f
            && report.lowestIntegrity > 0;
        checks["first_rescue_awards_crew_payout_and_garage_discount"] =
            won
            && finished.victories == 1
            && finished.lastRank > 0
            && portServiceBeforeRescue
            && DawnportServicePrice == 6
            && Mathf.Abs(civilization.alloy - currentAlloy - StormbreakRun.RewardAlloy) < .3f
            && Mathf.Abs(civilization.science - currentScience - StormbreakRun.RewardScience) < .3f;
        var disk = ReadCampaign(voyager.slot);
        checks["winning_ranking_survives_automatic_checkpoint"] =
            won
            && disk != null
            && disk.campaign.stormbreak.victories == 1
            && disk.campaign.stormbreak.bestTime == finished.bestTime
            && disk.campaign.stormbreak.bestRank == finished.bestRank;
        for (int i = 0; i < 170 && !VoyagerMenuOpen; i++)
        {
            if (filming)
            {
                InputSystem.QueueStateEvent(pad, default(GamepadState));
                yield return null;
                yield return new WaitForEndOfFrame();
                if (!VoyagerMenuOpen)
                    CaptureRescueScreen(film, "approach", null);
            }
            else
                PadFeed(pad, default, .06f);
        }
        checks["debrief_opens_from_gameplay"] = won && voyagerPanel == VoyagerPanel.Stormbreak;
        yield return CaptureRescuePanel(film, "result", 72);
        report.realCaptureSeconds = Time.realtimeSinceStartup - began;
        report.filmFrames = film == null ? 0 : film.Count;
        film?.Dispose();
        Time.captureDeltaTime = 0;
        File.WriteAllText(
            Path.Combine(EvidenceDir(), "stormbreak-pilot.json"),
            JsonUtility.ToJson(report, true)
        );
        float bestBeforeFailure = finished.bestTime;
        int victoriesBeforeFailure = finished.victories;
        if (won)
        {
            RescueButton(pad, GamepadButton.DpadDown);
            RescueButton(pad, GamepadButton.South);
            yield return CheckRescueReplay(pad, checks, finished);
            bestBeforeFailure = voyager.stormbreak.bestTime;
            victoriesBeforeFailure = voyager.stormbreak.victories;
            RescueButton(pad, GamepadButton.DpadDown);
            RescueButton(pad, GamepadButton.South);
        }
        // Fly straight past the return route on a replay. Native flight or the actual storm
        // window ends the attempt, exercising a real failure, debrief and retry.
        var straight = new GamepadState { rightTrigger = 1 }.WithButton(GamepadButton.South);
        for (int i = 0; i < 2500 && StormbreakActive; i++)
        {
            PadFeed(pad, straight, .1f);
            if (i % 45 == 0)
                yield return null;
        }
        for (int i = 0; i < 100 && !VoyagerMenuOpen; i++)
            PadFeed(pad, default, .09f);
        var failed = voyager.stormbreak;
        checks["a_missed_return_fails_replay_and_keeps_campaign_record"] =
            failed.phase == StormbreakRun.Phase.Failed
            && failed.failure != StormbreakRun.Failure.None
            && failed.victories == victoriesBeforeFailure
            && voyagerPanel == VoyagerPanel.Stormbreak;
        RescueButton(pad, GamepadButton.South);
        checks["retry_relaunches_from_failure_with_fresh_integrity"] =
            TryStormbreakFrame(out var retry)
            && retry.phase == StormbreakRun.Phase.Corridor
            && retry.integrity == 1
            && retry.elapsed < 1
            && retry.gate == 0
            && voyager.stormbreak.bestTime == bestBeforeFailure;
        // Exercise the collision-to-defeat dispatch independently after the genuine controller flight.
        health = 0;
        outcome = "SURFACE IMPACT / RUN OVER";
        PadFeed(pad, default, .05f);
        checks["fatal_hull_recovered_by_rescue_tug_before_generic_defeat"] =
            voyager.stormbreak.phase == StormbreakRun.Phase.Failed
            && voyager.stormbreak.failure == StormbreakRun.Failure.ShipLost
            && voyagerPanel != VoyagerPanel.Defeat
            && health > 0
            && !inTidal
            && outcome == "";
        for (int i = 0; i < 100 && !VoyagerMenuOpen; i++)
            PadFeed(pad, default, .09f);
        RescueButton(pad, GamepadButton.DpadDown);
        RescueButton(pad, GamepadButton.South);
        checks["leave_operation_returns_to_manual_campaign_with_service_discount"] =
            !VoyagerMenuOpen
            && !paused
            && voyager.stormbreak.phase == StormbreakRun.Phase.Idle
            && !StormbreakActive
            && DawnportServicePrice == 6;
        CheckRemoteRescueDeployment(pad, checks);
        if (filming)
        {
            Time.captureDeltaTime = 1f / RescueCaptureFps;
            worldCutawayFilm = new RescueFilm(EvidenceDir(), "stormbreak-world-film");
        }
        yield return CheckStormbreakPort(checks, pad);
        Controls.TestDevice = null;
        InputSystem.RemoveDevice(pad);
        yield return CheckPlanetWeather(checks);
        worldCutawayFilm?.Dispose();
        worldCutawayFilm = null;
        Time.captureDeltaTime = 0;
        SaveChecks("stormbreak-runtime-checks.json", checks);
        Application.Quit();
    }

    IEnumerator CheckRescueReplay(Gamepad pad, Dictionary<string, bool> checks, StormbreakRun first)
    {
        bool reapproach = false;
        int gate = 0;
        float alloy = civilization.alloy,
            science = civilization.science;
        for (int i = 0; i < 4500 && StormbreakActive && TryStormbreakFrame(out var frame); i++)
        {
            if (frame.gate != gate)
                reapproach = false;
            gate = frame.gate;
            alloy = civilization.alloy;
            science = civilization.science;
            PadFeed(pad, RescuePilot(frame, ref reapproach), .05f);
            if (i % 45 == 0)
                yield return null;
        }
        var replay = voyager.stormbreak;
        checks["a_winning_replay_updates_records_without_repeating_the_grant"] =
            replay.phase == StormbreakRun.Phase.Success
            && replay.victories == first.victories + 1
            && replay.bestTime <= first.bestTime
            && replay.bestRank >= first.bestRank
            && Mathf.Abs(civilization.alloy - alloy) < .3f
            && Mathf.Abs(civilization.science - science) < .3f;
        for (int i = 0; i < 100 && !VoyagerMenuOpen; i++)
            PadFeed(pad, default, .09f);
    }

    void CheckRemoteRescueDeployment(Gamepad pad, Dictionary<string, bool> checks)
    {
        int finishedSlot = voyager.slot;
        NewCampaign(2);
        // The crew starts this independent relocation fixture at an inhabited station in the next star system.
        // Only the launch UI may bring them back to the relief corridor.
        var remote = ports[5];
        ArriveAtStory(remote);
        var before = GlobalPosition;
        var log = surface.Current;
        bool onSite = GroundActive && log != null;
        // An unextracted core would normally award the boarding bonus.
        if (onSite)
            log.core = true;
        int scans = log == null ? -1 : log.scans;
        long previousScore = score;
        float cash = civilization.alloy;
        RescueButton(pad, GamepadButton.Start);
        RescueButton(pad, GamepadButton.North);
        RescueButton(pad, GamepadButton.South);
        checks["remote_landing_party_can_accept_dispatch_without_spurious_extraction"] =
            onSite
            && TryStormbreakFrame(out var launch)
            && launch.phase == StormbreakRun.Phase.Corridor
            && !GroundActive
            && !RoverDeployed
            && !VoyagerMenuOpen
            && WorldDistance(before, GlobalPosition) > 10000
            && rescuePlanet.key == "HOME"
            && launch.distance < 155
            && surface.records.TryGetValue(remote.key, out var prior)
            && prior.scans == scans
            && prior.core
            && !prior.extracted
            && score == previousScore
            && Mathf.Abs(civilization.alloy - cash) < .1f;
        LoadCampaign(finishedSlot);
    }
}
