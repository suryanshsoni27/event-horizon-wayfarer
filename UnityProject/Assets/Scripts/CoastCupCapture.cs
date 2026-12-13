using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Capture and benchmark the packaged player through its ordinary input and render loops.
public sealed partial class DefenseGame
{
    [Serializable]
    sealed class CoastRunReport
    {
        public string device,
            failure = "";
        public int width,
            height,
            quality,
            targetFps,
            frames,
            warmupFrames,
            visibleRivalFrames,
            gates,
            place,
            roverTriangles,
            roadTriangles,
            rails;
        public float renderScale,
            fps,
            meanMs,
            p95Ms,
            p99Ms,
            worstMs,
            peakKph,
            drivenMetres;
    }

    void CoastPhoto(string path, bool jpeg)
    {
        var screen = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            File.WriteAllBytes(path, jpeg ? screen.EncodeToJPG(88) : screen.EncodeToPNG());
        }
        finally
        {
            Destroy(screen);
        }
    }

    Vector3 filmReferenceUp;

    void ComposeCoastCamera(Vector3 position, Vector3 look, Vector3 up)
    {
        civilFilmCamera = coastCleanCapture = true;
        civilFilmClearance = 0.57f;
        filmReferenceUp = up;
        civilFilmAt = position;
        civilFilmLook = look;
        cam.transform.SetPositionAndRotation(
            position,
            Quaternion.LookRotation(look - position, up)
        );
    }

    void ComposeCoastShot(string shot)
    {
        bool leavingDirectedShot = civilFilmCamera;
        if (shot != "cockpit")
            roverCameraMode = 0;
        Vector3 p = Pos(player),
            forward = ShipForward,
            up = ShipUp,
            right = shipRotation * Vector3.right;
        if (shot == "grid")
            ComposeCoastCamera(
                p + forward * 6.6f + right * 5.5f + up * 1.35f,
                p + right * 1.15f + up * 0.34f,
                up
            );
        else if (shot == "side")
            ComposeCoastCamera(
                p + right * 6.4f - forward * 1.1f + up * 1.65f,
                p + up * 0.28f + forward * 1.25f,
                up
            );
        else if (shot == "cockpit")
        {
            coastCleanCapture = civilFilmCamera = false;
            roverCameraMode = 1;
        }
        else if (shot == "works" || shot == "beacon")
        {
            float s =
                shot == "works"
                    ? DawnportRallyCourse.GateDistance(2)
                    : DawnportRallyCourse.GateDistance(6);
            Vector3 landmark =
                shot == "works" ? coastDistrict.TideWheelWorld : coastDistrict.LighthouseWorld;
            Vector3 curb = DawnportRallyCourse.World(coastPlanet, s, 0, 1);
            Vector3 cameraAt = DawnportRallyCourse.World(
                coastPlanet,
                s - 30,
                shot == "works" ? 12 : -12,
                6.7f
            );
            Vector3 viewAt = Vector3.Lerp(curb, landmark, 0.55f);
            if (shot == "works")
            {
                cameraAt =
                    landmark + DawnportLayout.Right * 31 - DawnportLayout.Forward * 17 + up * 2;
                viewAt = landmark - up * 2.3f;
            }
            ComposeCoastCamera(cameraAt, viewAt, (curb - coastPlanet.body.P).normalized);
        }
        else if (shot == "turn")
        {
            float s = DawnportRallyCourse.Nearest(
                DawnportLayout.Coordinates(coastPlanet, p - coastPlanet.body.P),
                out _
            );
            Vector3 ahead = DawnportRallyCourse.World(coastPlanet, s + 12, -5.5f, 1.6f);
            ComposeCoastCamera(ahead, p + up * 0.4f, up);
        }
        else
        {
            civilFilmCamera = coastCleanCapture = false;
            if (leavingDirectedShot)
                RoverCamera(2);
        }
    }

    IEnumerator CoastScout()
    {
        foreach (string shot in new[] { "grid", "chase", "cockpit", "works", "beacon" })
        {
            ComposeCoastShot(shot);
            for (int k = 0; k < 10; k++)
                yield return null;
            yield return new WaitForEndOfFrame();
            CoastPhoto(Path.Combine(EvidenceDir(), "coast-" + shot + ".png"), false);
        }
        Application.Quit();
    }

    IEnumerator CoastCupCapture(bool benchmark)
    {
        yield return new WaitForSecondsRealtime(0.6f);
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        NewCampaign(3);
        preferences.quality = 2;
        preferences.motion = true;
        ApplyPreferences();
        var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        var report = new CoastRunReport
        {
            device = SystemInfo.graphicsDeviceName,
            width = Screen.width,
            height = Screen.height,
            quality = preferences.quality,
            targetFps = Application.targetFrameRate,
            renderScale = pipeline == null ? 1 : pipeline.renderScale,
        };
        if (!StartRally())
            report.failure = "The grid could not be opened.";
        if (!benchmark)
            Time.captureDeltaTime = 1f / 24;
        yield return null;
        if (
            report.failure == ""
            && Array.IndexOf(Environment.GetCommandLineArgs(), "--rally-scout") >= 0
        )
        {
            yield return CoastScout();
            yield break;
        }
        var times = new List<float>(480);
        string directory = Path.Combine(EvidenceDir(), "coast-film");
        StreamWriter index = null;
        StormbreakFilmAudio audio = null;
        if (!benchmark)
        {
            Directory.CreateDirectory(directory);
            index = new StreamWriter(Path.Combine(directory, "shots.csv"));
            index.WriteLine("frame,shot,gates,race_seconds,kmh,place");
            audio = new StormbreakFilmAudio(directory, 24);
        }
        var stills = new HashSet<string>();
        var previous = GlobalPosition;
        int resultFrames = 0;
        float lastWall = Time.realtimeSinceStartup;
        for (int i = 0; report.failure == "" && i < 5300; i++)
        {
            if (!TryRallyFrame(out var f))
            {
                report.failure = "Timing transponders unavailable.";
                break;
            }
            if (f.phase == RallyPhase.Retired)
            {
                report.failure = "Driver retired: " + f.reason;
                break;
            }
            InputSystem.QueueStateEvent(pad, RallyDrivingInput());
            string shot = "";
            if (!benchmark)
            {
                if (f.phase == RallyPhase.Countdown)
                    shot = "grid";
                else if (f.phase == RallyPhase.Finished)
                    shot = voyagerPanel == VoyagerPanel.Rally ? "results" : "finish";
                else if (f.elapsed < 5.5f)
                    shot = "race";
                else if (f.lap == 1 && f.progress > 0.16f && f.progress < 0.25f)
                    shot = "works";
                else if (f.lap == 1 && f.progress > 0.49f && f.progress < 0.61f)
                    shot = "cockpit";
                else if (f.lap == 1 && f.progress > 0.34f && f.progress < 0.43f)
                    shot = "side";
                else if (f.lap == 1 && f.progress > 0.69f && f.progress < 0.77f)
                    shot = "beacon";
                else if (f.lap == 2 && f.progress > 0.42f && f.progress < 0.50f)
                    shot = "turn";
                else if (f.lap == 2 && f.progress > 0.88f)
                    shot = "run-in";
                ComposeCoastShot(shot);
            }
            yield return null;
            if (!benchmark)
                yield return new WaitForEndOfFrame();
            bool rolling = f.phase == RallyPhase.Racing;
            float wall = Time.realtimeSinceStartup;
            float ms = 1000 * (wall - lastWall);
            lastWall = wall;
            float movement = WorldDistance(previous, GlobalPosition);
            previous = GlobalPosition;
            if (rolling)
                report.drivenMetres += movement;
            report.gates = voyager.rally.gates;
            report.place = f.place;
            report.peakKph = Mathf.Max(report.peakKph, Vel(player).magnitude * 3.6f);
            if (coastDistrict != null)
            {
                report.roadTriangles = coastDistrict.RoadTriangles;
                report.rails = coastDistrict.BarrierCount;
            }
            report.roverTriangles = roverView.VehicleTriangles;
            if (benchmark)
            {
                if (!rolling || f.elapsed < 3.0f)
                {
                    report.warmupFrames++;
                    continue;
                }
                times.Add(ms);
                foreach (var rival in f.rivals)
                {
                    Vector3 point = cam.WorldToViewportPoint(rival.position);
                    if (
                        point.z > 0
                        && point.x > 0.02f
                        && point.x < 0.98f
                        && point.y > 0.03f
                        && point.y < 0.98f
                    )
                    {
                        report.visibleRivalFrames++;
                        break;
                    }
                }
                report.frames = times.Count;
                if (times.Count >= 420)
                    break;
            }
            else if (shot != "")
            {
                var screen = ScreenCapture.CaptureScreenshotAsTexture();
                try
                {
                    File.WriteAllBytes(
                        Path.Combine(directory, "frame-" + report.frames.ToString("D5") + ".jpg"),
                        screen.EncodeToJPG(87)
                    );
                    if ((shot != "grid" || f.countdown < 1.4f) && stills.Add(shot))
                        File.WriteAllBytes(
                            Path.Combine(EvidenceDir(), "coast-" + shot + ".png"),
                            screen.EncodeToPNG()
                        );
                }
                finally
                {
                    Destroy(screen);
                }
                index.WriteLine(
                    string.Format(
                        CultureInfo.InvariantCulture,
                        "{0},{1},{2},{3:F3},{4:F2},{5}",
                        report.frames,
                        shot,
                        f.gates,
                        f.elapsed,
                        f.speed * 3.6f,
                        f.place
                    )
                );
                audio.Frame();
                report.frames++;
                if (shot == "results" && ++resultFrames == 55)
                    break;
            }
        }
        civilFilmCamera = coastCleanCapture = false;
        if (benchmark && times.Count > 0)
        {
            float sum = 0;
            foreach (float ms in times)
                sum += ms;
            times.Sort();
            report.meanMs = sum / times.Count;
            report.fps = 1000 / report.meanMs;
            report.worstMs = times[times.Count - 1];
            report.p95Ms = times[Mathf.CeilToInt(times.Count * .95f) - 1];
            report.p99Ms = times[Mathf.CeilToInt(times.Count * .99f) - 1];
        }
        if (!benchmark && resultFrames < 55 && report.failure == "")
            report.failure = "No classified finish was captured.";
        index?.Dispose();
        audio?.Dispose();
        Time.captureDeltaTime = 0;
        Controls.TestDevice = null;
        InputSystem.RemoveDevice(pad);
        File.WriteAllText(
            Path.Combine(EvidenceDir(), benchmark ? "coast-performance.json" : "coast-film.json"),
            JsonUtility.ToJson(report, true)
        );
        Application.Quit(report.failure == "" ? 0 : 1);
    }
}
