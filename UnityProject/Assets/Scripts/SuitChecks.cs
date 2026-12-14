using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class DefenseGame
{
    // Play through the front end, real input polling, native movement and renderer.
    // No substitute camera, hidden kit selection, teleport or test-only environment.
    IEnumerator SuitChecks()
    {
        yield return new WaitForSecondsRealtime(0.45f);
        var checks = new Dictionary<string, bool>();
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        preferences.quality = 2;
        ApplyPreferences();
        Time.captureDeltaTime = 1f / 30;
        bool route = Array.IndexOf(Environment.GetCommandLineArgs(), "--bell-line") >= 0;
        bool profile = Array.IndexOf(Environment.GetCommandLineArgs(), "--suit-profile") >= 0;
        bool record = Array.IndexOf(Environment.GetCommandLineArgs(), "--suit-reel") >= 0;
        string clips = Path.Combine(EvidenceDir(), "frames");
        if (record)
            Directory.CreateDirectory(clips);
        int frame = 0;
        void Button(GamepadButton b) => RescueButton(pad, b);
        IEnumerator Run(int count, GamepadState input, string name)
        {
            for (int i = 0; i < count; i++)
            {
                InputSystem.QueueStateEvent(pad, input);
                yield return null;
                yield return new WaitForEndOfFrame();
                bool key = i == count - 1 && name != null;
                if (key || record)
                {
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    var data = tex.EncodeToJPG(95);
                    if (key)
                    {
                        Debug.Log(
                            $"SUIT_MARK {name} frame {frame} kit {expedition.Outfit} flying {expedition.Jets} alt {expedition.Altitude:F2} speed {expedition.Speed:F2} leg {Travel?.bellLeg} chart {causeway?.Chart(expedition.Focus)}"
                        );
                        File.WriteAllBytes(Path.Combine(EvidenceDir(), name + ".jpg"), data);
                    }
                    if (record)
                        File.WriteAllBytes(
                            Path.Combine(clips, frame.ToString("D5") + ".jpg"),
                            data
                        );
                    Destroy(tex);
                }
                frame++;
            }
        }
        // Feedback pilot for the recording. Steering is expressed only through
        // stick positions and trigger pressure, including during the return leg.
        IEnumerator Approach(Vector3 goal, string label, int max = 235, bool steer = true)
        {
            int near = 0;
            for (int k = 0; k < max; k++)
            {
                var here = expedition.Focus - causeway.Planet.body.P;
                var up = here.normalized;
                var across = PlanetExpedition.SurfaceTangent(up, cam.transform.right);
                var forward = Vector3.Cross(across, up);
                Vector3 delta = goal - here;
                float vertical = goal.magnitude - here.magnitude;
                Vector3 planar = Vector3.ProjectOnPlane(delta, up);
                float range = planar.magnitude;
                float rate = Vector3.Dot(expedition.FootVelocity, planar.normalized);
                float angle = Vector3.SignedAngle(forward, planar, up);
                var input = new GamepadState();
                bool fast = range > 42 && rate * rate < Mathf.Max(1, range - 3) * 99;
                float power = Mathf.Clamp01(range * 0.149f);
                if (range > 0.55f)
                    input.leftStick =
                        new Vector2(
                            Vector3.Dot(across, planar.normalized),
                            Vector3.Dot(forward, planar.normalized)
                        ) * power;
                if (steer && range > 16 && Mathf.Abs(angle) > 4)
                    input.rightStick = new Vector2(Mathf.Clamp(angle * 0.024f, -1, 1), 0);
                input.rightTrigger = fast ? 1 : 0;
                if (vertical > 1.15f)
                    input = input.WithButton(GamepadButton.South);
                if (vertical < -0.9f)
                    input.leftTrigger = Mathf.Clamp01(-vertical * 0.17f);
                if (range < 1.3f && Mathf.Abs(vertical) < 2.1f && expedition.Speed < 4)
                    near++;
                else
                    near = 0;
                yield return Run(1, input, null);
                if (near >= 2)
                    break;
            }
            yield return Run(6, default, label);
        }

        int row = Array.IndexOf(HomeRows(), HomeAction.Skyray);
        for (int k = 0; k < row; k++)
            Button(GamepadButton.DpadDown);
        yield return Run(record ? 24 : 2, default, "menu");
        Button(GamepadButton.South);
        yield return Run(record ? 28 : 10, default, "street");
        checks["flight_entry"] = GroundActive && SkyPatrol && expedition.Outfit == FieldKit.Skyray;
        if (!checks["flight_entry"])
        {
            FinishWorldChecks(checks, pad);
            yield break;
        }
        var rig = expedition.Motion.Wardrobe;
        var legacy = Path.Combine(EvidenceDir(), "legacy-drive.json");
        if (File.Exists(legacy))
        {
            var prior = CampaignFiles.Read<CampaignCheckpoint>(legacy, c => c.Validate());
            checks["previous_release_save"] =
                prior != null
                && prior.crew.outfit == 0
                && !prior.crew.flying
                && prior.campaign.coast.independent
                && !prior.campaign.coast.skyPatrol;
        }
        var missingFields = JsonUtility.FromJson<PlanetExpedition.SavedCrew>(
            "{\"onFoot\":true,\"yaw\":34}"
        );
        checks["old_crew_keeps_astronaut"] =
            missingFields.onFoot && missingFields.outfit == 0 && !missingFields.flying;
        var saved = expedition.Capture();
        saved.outfit = 999;
        checks["invalid_kit_rejected"] = !saved.Validate();
        Button(GamepadButton.DpadRight);
        yield return Run(record ? 28 : 3, default, "shell");
        Button(GamepadButton.DpadDown);
        yield return Run(record ? 34 : 3, default, "astronaut");
        checks["astronaut_preview"] =
            fitting && rig.Wearing == FieldKit.Astronaut && rig.Parts(FieldKit.Astronaut) >= 13;
        Button(GamepadButton.DpadDown);
        yield return Run(record ? 31 : 3, default, "jacket");
        checks["street_preview"] =
            fitting && rig.Wearing == FieldKit.Street && rig.Parts(FieldKit.Street) >= 12;
        Button(GamepadButton.South);
        checks["select_does_not_launch"] =
            !fitting && !expedition.Jets && rig.Wearing == FieldKit.Street;
        yield return Run(record ? 37 : 12, new GamepadState { leftStick = Vector2.up }, "walk");
        Button(GamepadButton.DpadRight);
        Button(GamepadButton.DpadDown);
        yield return Run(
            record ? 25 : 4,
            new GamepadState { rightStick = new Vector2(0.76f, 0) },
            "turn"
        );
        yield return Run(
            record ? 35 : 4,
            new GamepadState { rightStick = new Vector2(0.76f, 0) },
            "pack"
        );
        Button(GamepadButton.South);
        checks["powered_kit_equipped"] =
            rig.Wearing == FieldKit.Skyray && rig.Parts(FieldKit.Skyray) >= 17 && !expedition.Jets;
        if (route)
        {
            Button(GamepadButton.RightShoulder);
            checks["opt_in_bell_line"] = Travel.bellLeg == 1;
        }
        yield return Run(10, new GamepadState { leftStick = Vector2.up }, "run");
        yield return Run(
            20,
            new GamepadState { leftStick = Vector2.up }.WithButton(GamepadButton.South),
            "takeoff"
        );
        checks["thrust"] = expedition.Jets && rig.Burning && expedition.VerticalSpeed > 2;
        yield return Run(31, default, "hover");
        checks["neutral_hover"] =
            expedition.Jets
            && Mathf.Abs(expedition.VerticalSpeed) < 0.45f
            && expedition.Altitude > 1;
        if (profile)
        {
            Time.captureDeltaTime = 0;
            yield return FirstProfile("skyray-tidegate");
            Time.captureDeltaTime = 1f / 30;
        }
        var start = expedition.Focus;
        var boost = new GamepadState { rightTrigger = 1, leftStick = Vector2.up };
        if (record)
            Button(GamepadButton.RightStick);
        yield return Run(45, boost, "sprint");
        checks["boost_to_glide"] = expedition.FlightLean > 0.62f && expedition.Speed > 36;
        yield return Run(65, boost, "bridge");
        checks["free_range"] = Vector3.Distance(start, expedition.Focus) > 100;
        checks["district_and_ferries"] =
            causeway.SoundWharves == 8 && causeway.SoundTowers > 90 && causeway.HarbourSailings > 0;
        yield return Run(
            12,
            new GamepadState { rightTrigger = 1, leftStick = Vector2.up }.WithButton(
                GamepadButton.South
            ),
            "lift"
        );
        yield return Run(
            20,
            new GamepadState { leftStick = new Vector2(0.81f, 0.7f), rightTrigger = 1 },
            "bank"
        );
        yield return Run(40, boost, "open-sea");
        yield return Run(49, default, "braking");
        if (profile)
        {
            Time.captureDeltaTime = 0;
            yield return FirstProfile("skyray-quay");
            Time.captureDeltaTime = 1f / 30;
        }
        checks["release_returns_to_hover"] = expedition.FlightLean < 0.1f && expedition.Speed < 1;
        yield return Run(10, new GamepadState { leftTrigger = 1 }, "descend");
        checks["manual_descent"] = expedition.VerticalSpeed < -1;
        yield return Run(17, default, "air");
        Button(GamepadButton.DpadRight);
        checks["no_midair_swap"] = !fitting && expedition.Jets;
        Button(GamepadButton.East);
        yield return Run(116, default, "water");
        checks["water_interlock"] = expedition.Jets && expedition.Skimming;
        checks["promenade_active"] =
            causeway.ActiveQuayVisitors > 0 && causeway.MovingQuayCarriers > 0;
        yield return Run(36, new GamepadState { rightTrigger = 1, leftStick = Vector2.up }, "skim");
        yield return Run(
            40,
            new GamepadState { rightTrigger = 1 }.WithButton(GamepadButton.South),
            "roofs"
        );
        yield return Run(51, Press(GamepadButton.South), "skyline");
        if (record)
            Button(GamepadButton.RightStick);
        if (route)
        {
            checks["bridge_channel_and_ferry"] = Travel.bellLeg == 4;
            var bell = causeway.BellRoute[4];
            var quay = causeway.BellRoute[5];
            var east = PlanetExpedition.SurfaceTangent(bell.normalized, DawnportLayout.Right);
            var north = PlanetExpedition.SurfaceTangent(bell.normalized, DawnportLayout.Forward);
            yield return Approach(bell + east * 32, "chime", 200, false);
            yield return Approach(bell - east * 22, "through");
            checks["flew_through_exchange"] = Travel.bellLeg == 5;
            yield return Approach(bell - east * 28 - north * 86, "turnaround");
            yield return Approach(quay + quay.normalized * 19 - north * 28, "approach");
            yield return Approach(quay + quay.normalized * 4, "loom");
            Button(GamepadButton.East);
            yield return Run(62, default, "feet");
            checks["landed_on_quay"] =
                Travel.bellLeg == 0
                && Travel.bellRuns == 1
                && Travel.bestBell > 0
                && !expedition.Jets
                && (expedition.Focus - causeway.Planet.body.P - quay).magnitude < 9;
        }
        else
        {
            yield return Run(
                21,
                new GamepadState { leftStick = Vector2.left, rightTrigger = 1 },
                "sweep"
            );
            yield return Run(45, default, "high");
            Button(GamepadButton.East);
            yield return Run(116, default, "feet");
        }
        checks["touchdown"] = !expedition.Jets && !rig.Burning && expedition.Altitude < 0.3f;
        if (route)
        {
            checks["working_water_transport"] = causeway.HarbourMetres > 12;
            Debug.Log(
                $"SUIT_DISTRICT {causeway.SoundTowers} high rises, {causeway.SoundWharves} wharves, {causeway.ActiveQuayVisitors} active pedestrians, {causeway.HarbourSailings} boats"
            );
            Button(GamepadButton.DpadUp);
            yield return Run(
                record ? 68 : 24,
                new GamepadState { rightStick = Vector2.right * 0.59f },
                "promenade"
            );
            checks["evening"] = Travel.sky == 1;
            Vector3 chest = expedition.Focus + expedition.Crew.up * 0.44f;
            var sight = causeway.ClearShopView(chest, cam.transform.position);
            checks["promenade_unoccluded"] =
                Vector3.Distance(sight, cam.transform.position) < 0.02f
                && Vector3.Distance(chest, sight) > 1.2f;
        }
        record = false;
        Button(GamepadButton.DpadRight);
        Button(GamepadButton.DpadDown);
        Button(GamepadButton.East);
        checks["cancel_restores_kit"] = !fitting && expedition.Outfit == FieldKit.Skyray;
        yield return Run(12, Press(GamepadButton.South), "relaunch");
        var point = expedition.Focus;
        checks["save_flight"] = expedition.Jets && SaveCampaign();
        checks["isolated_slot"] =
            File.Exists(SkyrayPath)
            && !File.Exists(DrivePath)
            && !File.Exists(CampaignPath(voyager.slot));
        checks["restore_in_flight"] =
            LoadCampaign(voyager.slot, true, true)
            && SkyPatrol
            && GroundActive
            && expedition.Jets
            && expedition.Outfit == FieldKit.Skyray
            && Vector3.Distance(expedition.Focus, point) < 0.07f;
        yield return Run(20, default, "reload");
        checks["restored_hover"] =
            expedition.Jets && rig.Burning && Mathf.Abs(expedition.VerticalSpeed) < 1;
        if (route)
            checks["best_time_persists"] =
                Travel.bellRuns == 1 && Travel.bestBell > 0 && Travel.bellLeg == 0;
        var fromHead = CampaignFiles.Read<CampaignCheckpoint>(SkyrayPath, item => item.Validate());
        checks["valid_save_envelope"] = fromHead != null && fromHead.crew.flying;
        FinishWorldChecks(checks, pad);
    }
}
