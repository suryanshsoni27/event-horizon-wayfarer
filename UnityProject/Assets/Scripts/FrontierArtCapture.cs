using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class DefenseGame
{
    bool worldReel;
    int worldFrames;
    string worldFrameDir;
    StormbreakFilmAudio worldAudio;
    StreamWriter worldShots;

    IEnumerator WorldShot(string label, int length, Action<float> compose)
    {
        int frames = worldReel ? length : 18;
        for (int i = 0; i < frames; i++)
        {
            compose(i / (float)Mathf.Max(1, frames - 1));
            yield return null;
            yield return new WaitForEndOfFrame();
            bool still = i == (label == "launch" ? Mathf.Min(13, frames / 2) : frames / 2);
            if (!worldReel && !still)
                continue;
            var image = ScreenCapture.CaptureScreenshotAsTexture();
            try
            {
                if (still)
                    File.WriteAllBytes(
                        Path.Combine(EvidenceDir(), "frontier-" + label + ".png"),
                        image.EncodeToPNG()
                    );
                if (worldReel)
                {
                    File.WriteAllBytes(
                        Path.Combine(worldFrameDir, "frame-" + worldFrames.ToString("D5") + ".jpg"),
                        image.EncodeToJPG(88)
                    );
                    worldShots.WriteLine(worldFrames + "," + label);
                    worldAudio.Frame();
                    worldFrames++;
                }
            }
            finally
            {
                Destroy(image);
            }
        }
    }

    IEnumerator FrontierArtChecks()
    {
        yield return new WaitForSecondsRealtime(0.6f);
        worldReel = Array.IndexOf(Environment.GetCommandLineArgs(), "--world-art-film") >= 0;
        var checks = new Dictionary<string, bool>();
        if (worldReel)
        {
            worldFrameDir = Path.Combine(EvidenceDir(), "world-film");
            Directory.CreateDirectory(worldFrameDir);
            worldShots = new StreamWriter(Path.Combine(worldFrameDir, "shots.csv"));
            worldShots.WriteLine("frame,shot");
            worldAudio = new StormbreakFilmAudio(worldFrameDir, 24);
        }
        Time.captureDeltaTime = 1f / 24;
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        preferences.quality = 2;
        ApplyPreferences();
        var home = HomeRows();
        int row = Array.IndexOf(home, HomeAction.Umbra);
        for (int i = 0; i < row; i++)
            RescueButton(pad, GamepadButton.DpadDown);
        RescueButton(pad, GamepadButton.South);
        checks["selected_umbra_survey_via_controller"] =
            voyager.umbraSurvey && voyagerPanel == VoyagerPanel.None && !paused;
        checks["native_close_orbit_and_live_light_solver"] =
            TrySurveyTarget(out _, out _, out float radius)
            && radius > 12
            && radius < 22
            && Vel(player).magnitude > 1
            && rays.GetFloat("_RayEnabled") > 0.5f;
        checks["packed_accretion_map_in_player"] =
            Shader.GetGlobalTexture("_WayfarerAccretion")?.width >= 1024;
        var site = ports[3];
        var start = GlobalPosition;
        yield return WorldShot(
            "umbra",
            114,
            t =>
            {
                Vector3 center = site.global - OriginGlobal;
                Vector3 observer = new Vector3(-.88f, .09f + .15f * t, -.55f).normalized;
                Vector3 eye = center + observer * site.radius * Mathf.Lerp(10.2f, 13.0f, t);
                ComposeCoastCamera(eye, center + Vector3.up * site.radius * .31f, Vector3.up);
            }
        );
        civilFilmCamera = coastCleanCapture = false;
        CameraTick(shipRotation, 1);
        float before = civilization.science;
        GamepadState TrackTarget()
        {
            if (!TrySurveyTarget(out _, out var target, out _))
                return default;
            Vector3 look = Quaternion.Inverse(desiredRotation) * (target - Pos(player)).normalized;
            float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Asin(Mathf.Clamp(look.y, -1, 1)) * Mathf.Rad2Deg;
            return new GamepadState
            {
                rightStick = RescueStick(new Vector2(yaw * .067f, pitch * .075f)),
            };
        }
        yield return WorldShot(
            "spectrum",
            89,
            t => InputSystem.QueueStateEvent(pad, TrackTarget())
        );
        for (int i = 0; i < 1000 && voyager.umbraSurvey; i++)
        {
            PadFeed(pad, TrackTarget(), .025f);
            if (i % 40 == 0)
                yield return null;
        }
        checks["controller_exposed_three_spectra_in_moving_orbit"] =
            voyager.umbraPublished
            && voyager.umbraPlate == 3
            && !voyager.umbraSurvey
            && WorldDistance(start, GlobalPosition) > 35
            && civilization.science >= before + 34.95f;
        checks["survey_publication_persists"] =
            SaveCampaign() && LoadCampaign(voyager.slot) && voyager.umbraPublished;
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "--umbra-only") >= 0)
        {
            FinishWorldChecks(checks, pad);
            yield break;
        }

        NewCampaign(3);
        bool onGrid = StartRally();
        for (int i = 0; i < 4; i++)
            yield return null;
        RescueButton(pad, GamepadButton.RightStick);
        int inCabin = roverCameraMode;
        Vector3 cabPoint = cam.transform.position - Pos(player);
        RescueButton(pad, GamepadButton.RightStick);
        int onHood = roverCameraMode;
        RescueButton(pad, GamepadButton.RightStick);
        checks["controller_cycles_cabin_bonnet_and_chase"] =
            onGrid
            && inCabin == 1
            && onHood == 2
            && roverCameraMode == 0
            && cabPoint.magnitude < 3.0f;
        checks["six_contact_wheels_and_modelled_vehicle"] =
            roverView.ContactWheels == 6
            && roverView.VehicleTriangles > 4000
            && roverView.tires.Length == 6;
        checks["coast_has_drivable_mesh_and_physical_set_pieces"] =
            coastDistrict != null
            && coastDistrict.RoadTriangles > 300
            && coastDistrict.BarrierCount > 30
            && coastDistrict.MovementCount >= 2;
        AbandonRally();
        NewCampaign(3);
        for (int i = 0; i < 7; i++)
            yield return null;
        PlacePortCrew(new Vector2(-5, 60), -DawnportLayout.Forward);
        for (int i = 0; i < 28; i++)
            yield return null;
        checks["port_citizens_present_at_street_level"] =
            dawnport != null && dawnport.Crowd.Population >= 36 && dawnport.Crowd.AnimatedCount > 0;
        yield return WorldShot(
            "harbor",
            83,
            t =>
            {
                ComposeCoastCamera(
                    dawnport.World(new Vector2(-8 + t * 4, 69), 2.55f),
                    dawnport.World(new Vector2(1, 48), 1.64f),
                    DawnportLayout.Up
                );
            }
        );
        checks["street_portrait_tracks_live_named_skeleton"] = false;
        int citizenId = -1;
        int cameraSide = 1;
        yield return WorldShot(
            "citizen",
            95,
            t =>
            {
                if (
                    dawnport.Crowd.TryPortraitShot(
                        2,
                        ref citizenId,
                        ref cameraSide,
                        t,
                        out var at,
                        out var look,
                        out var up
                    )
                )
                {
                    ComposeCoastCamera(at, look, up);
                    checks["street_portrait_tracks_live_named_skeleton"] = true;
                }
            }
        );
        civilFilmCamera = coastCleanCapture = false;

        for (int i = 1; i <= 2; i++)
        {
            int climate = i;
            ArriveAtStory(ports[i]);
            AtFieldDesk(StoryLanding.Log);
            var planet = expedition.Nearest(expedition.Focus);
            for (int k = 0; k < 26; k++)
                yield return null;
            checks[
                climate == 1
                    ? "arid_planet_and_authored_site_stream"
                    : "frozen_planet_and_authored_site_stream"
            ] = storyStation != null && (int)SurfaceEcology.Climate(planet.key) == climate;
            var scenery = SurfaceScenery.Current;
            checks[
                climate == 1
                    ? "cinder_scanned_rock_and_arid_cover"
                    : "nivalis_scanned_rock_and_frozen_cover"
            ] =
                scenery != null
                && scenery.ProvinceFormations > 0
                && scenery.ScannedOutcrops > 0
                && scenery.GroundCoverPatches > 0
                && scenery.ProvinceRegion == planet.story.Region;
            yield return WorldShot(
                climate == 1 ? "cinder" : "nivalis",
                83,
                t =>
                {
                    var view = new Vector2(-23 + 6 * t, 13);
                    var eye = storyStation.World(view, 4.3f);
                    ComposeCoastCamera(
                        eye,
                        storyStation.World(StoryLanding.Monument, 3.6f),
                        (eye - planet.body.P).normalized
                    );
                }
            );
            coastCleanCapture = civilFilmCamera = false;
        }
        var launchPlanet = StageEcology(0);
        civilization.alloy = civilization.science = civilization.energy = 20000;
        CivilFixtureDistrict(0);
        CivilFixtureDistrict(2);
        CivilFixtureDistrict(3);
        CivilFixtureDistrict(4);
        var padDistrict = CivilFixtureDistrict(5);
        var colony = CivilLocal;
        bool fabricated = civilization.FabricateRocket(colony, out _);
        AdvanceCivil(civilization, 13);
        paused = false;
        bool launched = LaunchCivilRocket();
        checks["fabricated_and_launched_native_survey_vehicle"] =
            fabricated && launched && civilFollow != null;
        if (launched && civilFollow != null)
        {
            var live = civilFollow;
            Vector3 up = padDistrict.normal,
                along = PlanetExpedition.SurfaceTangent(up, CinematicPresentation.DirectionToSun),
                side = Vector3.Cross(up, along);
            Vector3 origin = live.root.position - launchPlanet.body.P;
            float initial = live.maxAltitude;
            yield return WorldShot(
                "launch",
                119,
                t =>
                {
                    if (live.root == null)
                        return;
                    Vector3 at = live.root.position,
                        startPad = launchPlanet.body.P + origin;
                    Vector3 eye = startPad + along * 21 - side * 12 + up * (5.8f + t * 1.2f);
                    ComposeCoastCamera(eye, at + up * 6.0f, up);
                }
            );
            yield return WorldShot(
                "ascent",
                69,
                t =>
                {
                    if (live.root == null)
                        return;
                    Vector3 at = live.root.position;
                    ComposeCoastCamera(
                        at + along * 22 + side * (12 - 3 * t) + up * 3.8f,
                        at + up * 7.6f,
                        up
                    );
                }
            );
            checks["launcher_nozzles_light_in_flight"] =
                live.art != null && live.art.PlumeLength > 0 && live.art.VehicleTriangles > 500;
            if (worldReel)
                checks["strap_on_boosters_separated_in_powered_flight"] =
                    live.art != null && live.art.BoostersReleased;
            checks["rocket_gains_altitude_during_shots"] = live.maxAltitude > initial + 1;
        }
        FinishWorldChecks(checks, pad);
    }

    void FinishWorldChecks(Dictionary<string, bool> checks, Gamepad pad)
    {
        coastCleanCapture = civilFilmCamera = false;
        worldShots?.Dispose();
        worldAudio?.Dispose();
        Time.captureDeltaTime = 0;
        Controls.TestDevice = null;
        InputSystem.RemoveDevice(pad);
        SaveChecks("frontier-art-checks.json", checks);
        Application.Quit(checks.ContainsValue(false) ? 1 : 0);
    }
}
