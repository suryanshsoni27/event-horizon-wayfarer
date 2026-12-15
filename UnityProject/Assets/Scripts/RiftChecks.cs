using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class DefenseGame
{
    GamepadState DemoCommand(Trial t, int i)
    {
        var state = new GamepadState();
        int tick = i % 132;
        if (!t.Orbit && t.Locked)
        {
            float gap = (LockPoint - PilotPoint).magnitude;
            state.leftStick = new Vector2(
                Mathf.Sin(i * .044f) * .68f,
                gap > 12 ? .86f
                    : gap < 5 ? -.41f
                    : .14f
            );
        }
        else if (t.Orbit)
            state.leftStick = new Vector2(Mathf.Cos(i * .024f) * .8f, i < 33 ? .8f : 0);
        if (!t.Locked)
            return state;
        if (t.flux > 99.99f && t.lockout <= 0 && !t.rayHeld && i % 2 == 0)
            return state.WithButton(GamepadButton.LeftShoulder);
        if (
            t.guardDelay <= 0
            && !t.Orbit
            && (t.mark.omen > 0 && t.mark.omen < .43f || t.mark.attacking && t.mark.windup < .42f)
        )
            return state.WithButton(GamepadButton.East);
        if (tick >= 3 && tick < 36)
            state.rightTrigger = 1;
        if (tick == 53 || tick == 62 || tick == 71)
            state = state.WithButton(GamepadButton.West);
        if (tick == 39)
            state = state.WithButton(GamepadButton.South);
        if (tick == 45)
            state = state.WithButton(GamepadButton.East);
        if (tick == 83)
            state = state.WithButton(GamepadButton.North);
        if (tick == 116)
            state = state.WithButton(GamepadButton.RightShoulder);
        return state;
    }

    bool orbitalHudPainted;

    IEnumerator RiftChecks()
    {
        yield return new WaitForSecondsRealtime(.46f);
        var checks = new Dictionary<string, bool>();
        bool beasts = Array.IndexOf(Environment.GetCommandLineArgs(), "--boss-reel") >= 0;
        bool film = beasts || Array.IndexOf(Environment.GetCommandLineArgs(), "--rift-film") >= 0;
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        Time.captureDeltaTime = 1f / AtlasRate;
        preferences.music = 0;
        preferences.quality = 2;
        ApplyPreferences();
        var key = GameObject.Find("Warm key").GetComponent<Light>();
        var originalRotation = key.transform.rotation;
        var originalTint = key.color;
        var pipeline =
            UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline
            as UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset;
        float originalRange = pipeline.shadowDistance;
        int row = Array.IndexOf(HomeRows(), HomeAction.Trials);
        for (int j = 0; j < row; j++)
            RescueButton(pad, GamepadButton.DpadDown);
        RescueButton(pad, GamepadButton.South);
        checks["menu_entry"] = InTrial && GroundActive;
        if (!InTrial)
        {
            FinishWorldChecks(checks, pad);
            yield break;
        }
        orbitalHudPainted = false;
        bool cleanLog = true;
        void OnLog(string message, string trace, LogType type)
        {
            if (type == LogType.Exception || type == LogType.Assert || type == LogType.Error)
                cleanLog = false;
        }
        Application.logMessageReceived += OnLog;
        var frozen = rift.age;
        RescueButton(pad, GamepadButton.Start);
        PadFeed(pad, default, .05f);
        checks["pause_freezes"] = paused && rift.age == frozen;
        RescueButton(pad, GamepadButton.Start);
        if (!film)
        {
            // Exercise loss and retry independently of the winning input run.
            invulnerable = 0;
            GroundDamage(10000);
            PadFeed(pad, default, 1f / 24);
            checks["trial_loss"] = rift.finished && !rift.victory;
            RescueButton(pad, GamepadButton.South);
            checks["clean_retry"] =
                InTrial
                && rift.round == 0
                && rift.age < .1f
                && health > 0
                && surface.LiveCount == 2;
        }
        if (film)
        {
            BeginFieldFilm();
            civilFilmCamera = false;
        }
        int attacks = 0,
            blocks = 0;
        for (int stage = 0; stage < 4; stage++)
        {
            var t = rift;
            if (t == null || t.round != stage)
            {
                checks["round_order"] = false;
                break;
            }
            Debug.Log($"RIFT_MARK {atlasFrame} {t.name} / {t.title}");
            if (stage < 3)
                checks["scenery_" + stage] = basin != null && basin.CheckGrove(stage);
            else
            {
                checks["lighting_restored"] =
                    basin == null
                    && Quaternion.Angle(key.transform.rotation, originalRotation) < .1f
                    && key.color == originalTint
                    && Mathf.Approximately(pipeline.shadowDistance, originalRange);
                Debug.Log(
                    $"HUNT_RESTORE angle={Quaternion.Angle(key.transform.rotation, originalRotation)} tint={key.color == originalTint} range={pipeline.shadowDistance} previous={originalRange}"
                );
            }
            atlasLine = "WAYFARER    /    RIFT TRIALS     +     0" + (stage + 1);
            atlasSubject = t.title;
            int total = 0;
            int highest = 0;
            float maxMonster = 0;
            SurfaceOperations.Foe giant = null;
            float load = 0,
                raised = 0;
            int flinch = 0;
            int first = -1;
            bool bound = false;
            int plantedSteps = 0;
            float settle = 0,
                curl = 0;
            for (int i = 0; i < 1950; i++)
            {
                // Let the first terrestrial signature move resolve. Subsequent moves
                // get the usual guard, interrupt and counter inputs. No changes to AI.
                if (first < 0 && !t.Orbit && t.Locked && t.mark.cast?.armed == true)
                    first = i;
                int takeTick = i - first;
                bool opening = first >= 0 && takeTick < 53;
                var command = t.finished || opening ? default : DemoCommand(t, i);
                bool record = film && (!beasts || (stage < 3 && first >= 0 && takeTick < 144));
                if (beasts)
                {
                    atlasCard = false;
                    t.clean = record && takeTick < 88;
                }
                if (!record && i % 4 != 3 && !t.finished)
                {
                    PadFeed(pad, command, 1f / AtlasRate);
                    continue;
                }
                if (t.Locked && !t.Orbit && t.mark.kind == 2)
                {
                    giant = t.mark;
                    plantedSteps = Mathf.Max(plantedSteps, giant.view.StepsTaken);
                    settle = Mathf.Max(settle, giant.view.PeakSettle);
                    curl = Mathf.Max(curl, giant.view.PeakCurl);
                    if (!bound && giant.view.MaxFlex > .29f)
                        bound = giant.view.CheckBindings();
                    maxMonster = Mathf.Max(maxMonster, giant.view.root.lossyScale.y);
                    load = Mathf.Max(load, giant.view.MaxFlex);
                    raised = Mathf.Max(raised, giant.view.MaxForelift);
                    flinch = Mathf.Max(flinch, giant.view.Responses);
                }
                InputSystem.QueueStateEvent(pad, command);
                atlasNote = t.Orbit
                    ? "The Ark    /    Fleet front"
                    : t.name
                        + "    /    "
                        + (
                            t.wave == 1
                                ? "First contact"
                                : SurfaceEcology.For(surface.Planet, 2).name
                        );
                atlasSubject =
                    t.finished ? (t.victory ? "Sector clear" : "Signal lost")
                    : t.omen > 0 ? OmenNames[stage]
                    : t.talk > 0 ? t.last
                    : t.title;
                if (film && !beasts)
                {
                    // Alternate the clean recording card and the live UI.
                    atlasCard = !(i >= 85 && i <= 191);
                }
                yield return null;
                yield return atlasEnd;
                highest = Mathf.Max(highest, fieldFX?.Vertices ?? 0);
                if (record)
                    CaptureFieldFrame();
                else if (i % 36 == 3 || t.finished)
                {
                    var frame = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(
                        Path.Combine(EvidenceDir(), $"hunt{stage}-{i:D4}.jpg"),
                        frame.EncodeToJPG(90)
                    );
                    Destroy(frame);
                }
                if (i % 120 == 3)
                    Debug.Log(
                        $"RIFT_STEP {stage} f={i} hp={health} foes={t.foeCount} wave={t.wave} pos={PilotPoint} attack={t.attacks} energy={t.flux} dmg={t.total}"
                    );
                if (t.finished)
                {
                    total++;
                    if (total >= (film ? 18 : 1))
                        break;
                }
            }
            if (stage < 3)
            {
                checks["ground_articulation_" + stage] =
                    curl > 3 && settle > .09f && plantedSteps > 0;
                Debug.Log(
                    $"GROUND_SETTLE {stage} curl={curl} settle={settle} plants={plantedSteps} rebound={basin.Rebound}"
                );
                checks["ground_muscles_" + stage] = bound;
                checks["ground_load_" + stage] = load > .29f && flinch > 0;
                checks["ground_move_" + stage] =
                    giant?.cast != null
                    && (int)giant.cast.move == stage
                    && giant.cast.releases > 0
                    && first >= 0
                    && giant.cast.ValidArea(t.up);
                checks["ground_fracture_" + stage] =
                    basin.Broken > 0 && basin.Bounced > 0 && basin.ScarArea > 100;
                Debug.Log(
                    $"GROUND_PROOF {stage} move={giant?.cast?.move} peak={load} lifted={raised} recoil={flinch} frame={first} releases={giant?.cast?.releases} broken={basin.Broken} bounce={basin.Bounced} scar={basin.ScarArea}"
                );
            }
            if (beasts && stage < 3)
                checks["boss_frames_" + stage] = atlasFrame == (stage + 1) * 144 && maxMonster >= 6;
            checks["round_" + stage] = t.victory;
            checks["patterns_" + stage] = t.patterns > 0;
            checks["plasma_" + stage] = highest > 500 && highest <= 24576;
            if (!t.Orbit)
                checks["giant_" + stage] = maxMonster >= 6;
            Debug.Log(
                $"RIFT_END round={stage} duration={t.age} hp={health} attacks={t.attacks} dmg={t.total} win={t.victory} counter={t.perfect} high={highest}"
            );
            attacks |= t.attacks;
            blocks += t.perfect;
            if (!t.victory)
                break;
            if (stage < 3)
                RescueButton(pad, GamepadButton.South);
        }
        checks["all_seven_actions"] = attacks == 127;
        checks["reversal"] = blocks > 0;
        checks["slot_protection"] =
            !File.Exists(CampaignPath(slotSelection))
            && !File.Exists(SkyrayPath)
            && !File.Exists(SunwardPath);
        if (rift != null && rift.finished)
            RescueButton(pad, GamepadButton.East);
        checks["back_home"] = !InTrial && voyagerPanel == VoyagerPanel.Home;
        Application.logMessageReceived -= OnLog;
        checks["orbital_target_hud_drawn"] = orbitalHudPainted;
        checks["no_runtime_errors"] = cleanLog;
        SaveChecks("rift-checks.json", checks);
        if (film)
            EndFieldFilm(!checks.ContainsValue(false));
        else
            FinishWorldChecks(checks, pad);
    }
}
