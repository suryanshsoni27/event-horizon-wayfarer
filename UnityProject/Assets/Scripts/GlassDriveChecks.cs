using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static GlassCoast;

// Runs inside Orbit with the same input, cameras and native contact as ordinary play.
// All files, including both kinds of saves, are redirected by --voyager-qa.
public sealed partial class DefenseGame
{
    IEnumerator GlassChecks()
    {
        yield return new WaitForSecondsRealtime(.45f);
        var checks = new Dictionary<string, bool>();
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        preferences.quality = 2;
        ApplyPreferences();
        Time.captureDeltaTime = 1f / 30;
        bool record = Array.IndexOf(Environment.GetCommandLineArgs(), "--coast-reel") >= 0;
        bool measure =
            Array.IndexOf(Environment.GetCommandLineArgs(), "--coast-profile") >= 0 && !record;
        int frame = 0;
        string clips = Path.Combine(EvidenceDir(), "frames");
        if (record)
            Directory.CreateDirectory(clips);
        void Capture(string shot = null)
        {
            if (!record && shot == null)
                return;
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            var data = tex.EncodeToJPG(95);
            if (shot != null)
                Debug.Log($"COAST_MARK {shot} {frame}");
            if (shot != null)
                File.WriteAllBytes(Path.Combine(EvidenceDir(), shot + ".jpg"), data);
            if (record)
                File.WriteAllBytes(Path.Combine(clips, (frame++).ToString("D5") + ".jpg"), data);
            Destroy(tex);
        }
        int row = Array.IndexOf(HomeRows(), HomeAction.Drive);
        for (int i = 0; i < row; i++)
            RescueButton(pad, GamepadButton.DpadDown);
        yield return new WaitForEndOfFrame();
        Capture("entry");
        RescueButton(pad, GamepadButton.South);
        for (int k = 0; k < 9; k++)
            yield return null;
        checks["main_menu_free_drive"] =
            OnCoast && InCompact && Travel.car == 0 && voyagerPanel == VoyagerPanel.None;
        if (!OnCoast)
        {
            FinishWorldChecks(checks, pad);
            yield break;
        }
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "--coast-roads") >= 0)
        {
            yield return SweepCoast(checks);
            FinishWorldChecks(checks, pad);
            yield break;
        }
        if (measure)
        {
            Time.captureDeltaTime = 0;
            yield return FirstProfile("glass-departure");
            Time.captureDeltaTime = 1f / 30;
        }
        var home = causeway.Planet;
        int gaps = 0,
            samples = 0;
        float peakSlope = 0,
            highestStep = 0;
        foreach (var link in Links)
        {
            int id = Array.IndexOf(Links, link);
            for (int lane = -1; lane <= 1; lane++)
            {
                float previous = 0;
                for (float s = 0; s < link.Length; s += 2)
                {
                    Vector3 point = causeway.Deck(id, s, 3 * lane);
                    float h = point.magnitude - (float)home.body.radius;
                    samples++;
                    if (
                        !causeway.Sample(point + home.body.P, out var contact, out var norm)
                        || (contact - point - home.body.P).magnitude > .15f
                        || h + .025f
                            < PlanetExpedition.Height(point, home.body.seed, home.body.radius)
                    )
                    {
                        if (gaps < 6)
                            Debug.Log(
                                $"COAST_QA discontinuity on {id} at {s} / {lane} height {h:F2} diff {(contact - point - home.body.P).magnitude:F2}"
                            );
                        gaps++;
                    }
                    peakSlope = Mathf.Max(peakSlope, Vector3.Angle(norm, point.normalized));
                    if (s > 0)
                        highestStep = Mathf.Max(highestStep, Mathf.Abs(h - previous));
                    previous = h;
                }
            }
        }
        Debug.Log(
            $"COAST_QA {Total:F0} m / {samples} road samples, {gaps} failures, slope {peakSlope:F2}, rise per 2m {highestStep:F3}, {causeway.Triangles} static triangles"
        );
        checks["all_lanes_continuous_and_above_ground"] =
            gaps == 0 && peakSlope < 13 && highestStep < .5f;
        bool connected = true;
        for (int i = 0; i < Stops.Length; i++)
        for (int j = 0; j < Stops.Length; j++)
        {
            int cur = i;
            for (int z = 0; z < Stops.Length && cur != j; z++)
            {
                int step = Next(cur, j);
                if (step < 0)
                {
                    connected = false;
                    break;
                }
                cur = Links[step].Other(cur);
            }
            if (cur != j)
                connected = false;
        }
        checks["all_pairs_route"] = connected;
        checks["bad_records_rejected"] =
            !new CoastLog { target = Stops.Length }.Valid()
            && !new CoastLog { elapsed = float.NaN }.Valid()
            && !new CoastLog { car = 7 }.Valid();
        // A launch lane must remain open while a radial departure between
        // the same two roads hits the seawall.
        var centre = Stops[0].Point;
        Vector2 corner = new Vector2(-.7071f, .7071f);
        Vector3 AtCorner(float d) =>
            home.body.P
            + DawnportLayout.Direction((float)home.body.radius, centre + corner * d)
                * causeway.Deck(0, 0, 0, .95f).magnitude;
        checks["apron_catches_car_at_open_water"] = causeway.Rail(
            AtCorner(14.4f),
            AtCorner(15.3f),
            1.1f,
            out _,
            out _
        );
        checks["exit_to_bridge_stays_open"] = !causeway.Rail(
            home.body.P + causeway.Deck(0, 14, 2, .95f),
            home.body.P + causeway.Deck(0, 15, 2, .95f),
            1.1f,
            out _,
            out _
        );
        yield return new WaitForEndOfFrame();
        Capture("departure");
        RescueButton(pad, GamepadButton.RightShoulder);
        checks["loaded_ferry_manifests"] = Travel.origin == 0 && Travel.target == 1;
        float startTraffic = causeway.TrafficMetres;
        int elapsed = 0;
        while (elapsed < (record ? 1470 : 900) && OnCoast)
        {
            float travel = Vector2.Distance(Stops[1].Point, causeway.Chart(Pos(player)));
            if (travel < 31 && Vel(player).magnitude < .47f)
                break;
            bool braking = travel < Vel(player).sqrMagnitude / 54 + 17;
            var command = new GamepadState { rightTrigger = braking ? 0 : 1 };
            if (braking)
                command = command.WithButton(GamepadButton.South);
            InputSystem.QueueStateEvent(pad, command);
            if (!record)
            {
                for (int n = 0; n < 3; n++)
                    PadFeed(pad, command, .013f);
            }
            yield return null;
            yield return new WaitForEndOfFrame();
            if (elapsed % 80 == 0)
                Debug.Log(
                    $"COAST_QA step {elapsed} {causeway.Chart(Pos(player))} left {travel:F1} speed {Vel(player).magnitude:F1} ground {roverOnRoad}"
                );
            Capture(
                elapsed == 48 ? "bridge"
                : elapsed == 182 ? "crossing"
                : elapsed == 269 ? "arrival"
                : null
            );
            elapsed++;
        }
        PadFeed(pad, default);
        yield return new WaitForEndOfFrame();
        Capture("quay");
        checks["drove_across_bridge_on_controller"] =
            NearbyStop(causeway.Chart(Pos(player))) == 1 && Travel.metres > 630;
        checks["district_traffic_continues"] = causeway.TrafficMetres - startTraffic > 4000;
        RescueButton(pad, GamepadButton.RightShoulder);
        checks["paid_out_freight"] = Travel.earned > 0 && Travel.deliveries == 1;
        int count = 0;
        for (int i = 0; i < 4; i++)
        {
            RescueButton(pad, GamepadButton.West);
            for (int j = 0; j < 3; j++)
                yield return null;
            if (Travel.car == (i + 1) % 4)
                count++;
            yield return new WaitForEndOfFrame();
            Capture("vehicle-" + Travel.car);
        }
        checks["four_vehicle_choices"] = count == 4;
        RescueButton(pad, GamepadButton.North);
        yield return null;
        checks["step_onto_bridge"] = GroundActive;
        RescueButton(pad, GamepadButton.North);
        yield return null;
        checks["board_again"] = !GroundActive && RoverReady;
        int earned = Travel.earned;
        checks["independent_checkpoint"] =
            SaveCampaign()
            && LoadCampaign(voyager.slot, true)
            && GlassSession
            && Travel.earned == earned
            && Travel.car == 0;
        for (int i = 0; i < 5; i++)
            yield return null;
        checks["retains_road_after_reloading"] = OnCoast && roverOnRoad;
        checks["campaign_untouched"] = !File.Exists(CampaignPath(voyager.slot));
        if (causeway == null)
        {
            FinishWorldChecks(checks, pad);
            yield break;
        }
        home = causeway.Planet;
        RescueButton(pad, GamepadButton.East);
        checks["change_to_blue_hour"] = Travel.sky == 1;
        foreach (int link in new[] { 7, 3, 8, 9, 12, 17, 15 })
        {
            if (link == 9 || link == 15)
                RescueButton(pad, GamepadButton.East);
            PlaceDriver(link, Links[link].Length - 119, 1);
            for (int j = 0; j < (record ? 82 : 13); j++)
            {
                InputSystem.QueueStateEvent(pad, new GamepadState { rightTrigger = 1 });
                yield return null;
                yield return new WaitForEndOfFrame();
                Capture(j == 11 ? "district-" + link : null);
            }
            PadFeed(pad, default);
        }
        checks["back_to_live_weather"] = Travel.sky == 0;
        // Use the actual in-car observatory. The camera visits the three live
        // subjects via pad bindings with no camera override from this harness.
        PlaceDriver(0, 25, 1);
        yield return null;
        Vector3 parked = Pos(player);
        RescueButton(pad, GamepadButton.LeftShoulder);
        checks["station_opens_with_left_shoulder"] = WatchingSky && stationLens == 0;
        for (int shot = 0; shot < 5; shot++)
        {
            if (shot != 0)
                RescueButton(pad, GamepadButton.RightShoulder);
            checks["channel_" + shot] = stationLens == shot;
            if (shot == 2)
                checks["umbra_uses_live_lensing"] = rays.GetFloat("_RayEnabled") > .5f;
            if (shot == 3)
                checks["ice_band_in_live_system"] = expedition.planets.Exists(p =>
                    p.key == "S0P2" && p.root.GetComponentInChildren<NivalisRings>() != null
                );
            yield return new WaitForEndOfFrame();
            Capture("station-" + shot);
            RescueButton(pad, GamepadButton.West);
            if (measure && (shot == 1 || shot == 2))
            {
                Time.captureDeltaTime = 0;
                yield return FirstProfile(shot == 1 ? "glass-pelagos" : "glass-umbra");
                Time.captureDeltaTime = 1f / 30;
            }
            int n = record ? 146 : 12;
            for (int i = 0; i < n; i++)
            {
                if (record)
                {
                    // Recorded as real right-stick and trigger inputs, including
                    // controller dead zone. Release before advancing the channel.
                    float u = i / (float)n;
                    float ease = Mathf.Sin(u * Mathf.PI);
                    var look = RescueStick(
                        new Vector2(
                            (
                                shot == 3 ? -.18f
                                : shot == 4 ? .061f
                                : .12f
                            ) * ease,
                            shot == 2 ? .074f * ease : 0
                        )
                    );
                    InputSystem.QueueStateEvent(
                        pad,
                        new GamepadState { rightStick = look, rightTrigger = .28f * ease }
                    );
                }
                yield return null;
                yield return new WaitForEndOfFrame();
                Capture(i == n / 2 ? "sky-" + shot : null);
            }
        }
        var old = cam.transform.rotation;
        PadFeed(
            pad,
            new GamepadState { rightStick = new Vector2(.67f, .27f), rightTrigger = .81f },
            .07f
        );
        checks["manual_orbit_and_zoom"] =
            Quaternion.Angle(old, cam.transform.rotation) > .08f && scopeRange > 0;
        RescueButton(pad, GamepadButton.LeftShoulder);
        yield return null;
        checks["back_in_same_vehicle"] =
            !WatchingSky
            && OnCoast
            && (Pos(player) - parked).magnitude < .1f
            && (cam.transform.position - Pos(player)).magnitude < 16;
        yield return new WaitForEndOfFrame();
        Capture("return");
        Debug.Log($"COAST_QA frames {frame}");
        FinishWorldChecks(checks, pad);
    }

    // Test each road between its two aprons. The rig is staged only at the
    // entrance. Steering, braking, grade changes, rails and contact go through
    // the production 100 Hz vehicle integrator all the way to the next dock.
    IEnumerator SweepCoast(Dictionary<string, bool> checks)
    {
        for (int id = 0; id < Links.Length; id++)
        {
            Link link = Links[id];
            Travel.car = id % 4;
            PlaceDriver(id, 8, 1);
            int limit = Mathf.CeilToInt(link.Length * 11 + 1400);
            float gap = 0,
                trip = 0;
            bool reached = false;
            for (int i = 0; i < limit; i++)
            {
                Vector3 at = Pos(player);
                if (!causeway.Locate(at, out var mark) || mark.Id != id)
                    break;
                if (mark.S >= link.Length - 9)
                {
                    reached = true;
                    break;
                }
                gap = Mathf.Max(gap, Mathf.Abs(mark.Side - 2.76f));
                Vector3 up = (at - causeway.Planet.body.P).normalized;
                float speed = Vel(player).magnitude;
                float look = Mathf.Clamp(speed * .43f + 3, 5, 11);
                Vector3 target =
                    causeway.Deck(id, mark.S + look, 2.76f, .95f) + causeway.Planet.body.P;
                Vector3 lateral = Vector3.ProjectOnPlane(
                    Vel(player) - ShipForward * Vector3.Dot(Vel(player), ShipForward),
                    up
                );
                Vector3 aim = Vector3.ProjectOnPlane(target - at - lateral * .17f, up);
                float error = Vector3.SignedAngle(ShipForward, aim, up) * Mathf.Deg2Rad;
                float steerLimit = Mathf.Lerp(32, 12, Mathf.InverseLerp(3, 23, speed));
                roverSteer = Mathf.Clamp(
                    Mathf.Atan2(5.7f * Mathf.Sin(error), Mathf.Max(2, aim.magnitude))
                        * Mathf.Rad2Deg
                        / steerLimit,
                    -1,
                    1
                );
                roverDrive = 16 / GearLimit[Travel.car];
                roverBrake = false;
                RoverStep(.01f);
                trip += Vector3.Distance(at, Pos(player));
                if (i % 10 == 9)
                    causeway.Tick(.1f, Pos(player), quality, 0, true, false);
            }
            checks["driven_segment_" + id] = reached && gap < 3.6f;
            Debug.Log(
                $"COAST_DRIVE {id} {reached} metres={trip:F1} laneError={gap:F2} position={causeway.Chart(Pos(player))}"
            );
            roverBrake = true;
            roverDrive = roverSteer = 0;
            yield return null;
        }
    }
}
