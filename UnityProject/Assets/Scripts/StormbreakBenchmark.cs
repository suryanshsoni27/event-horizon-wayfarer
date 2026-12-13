using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed partial class DefenseGame
{
    [Serializable]
    sealed class StormbreakFrameTimes
    {
        public string device,
            scene = "Pelagos / second squall",
            failure = "";
        public int width,
            height,
            quality,
            targetFps,
            warmupFrames,
            frames,
            visibleShipFrames,
            visibleRainFrames,
            hullTriangles,
            minVisibleParticles = int.MaxValue,
            maxVisibleParticles;
        public float renderScale,
            fps,
            meanMs,
            p95Ms,
            worstMs,
            transportMetres,
            playerMetres,
            minStorm = 1,
            peakStorm,
            minWeather = 1,
            peakWeather,
            meanWeather,
            meanVisibleParticles;
    }

    void FlyBenchmarkFormation(StormbreakFrame f)
    {
        // Stage the pilot beside the transport. Mission physics, weather, rendering and AI keep updating.
        Vector3 right = Vector3.Cross(f.up, f.forward).normalized;
        player = Make(f.dock - f.forward * 1.5f, f.transportVelocity);
        shipRotation = desiredRotation = Quaternion.LookRotation(f.forward, f.up);
        rocket.SetPositionAndRotation(Pos(player), shipRotation);
        civilFilmAt = f.transport - right * 13.8f - f.forward * 16.7f + f.up * 6.1f;
        civilFilmLook = f.transport + f.forward * 3.1f - f.up * 0.3f;
    }

    IEnumerator StormbreakBenchmark()
    {
        yield return new WaitForSecondsRealtime(1);
        NewCampaign(3);
        preferences.quality = 2;
        preferences.motion = true;
        ApplyPreferences();
        var pipeline = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        var report = new StormbreakFrameTimes
        {
            device = SystemInfo.graphicsDeviceName,
            width = Screen.width,
            height = Screen.height,
            quality = preferences.quality,
            targetFps = Application.targetFrameRate,
            renderScale = pipeline == null ? 1 : pipeline.renderScale,
        };
        if (!StartStormbreak())
            report.failure = "Dispatch could not launch.";
        StormbreakFrame f = default;
        // Traverse the three real planes with velocity; the game decides when to advance.
        for (int gate = 0; gate < StormbreakRun.GateCount && report.failure == ""; gate++)
        {
            if (!TryStormbreakFrame(out f) || f.phase != StormbreakRun.Phase.Corridor)
            {
                report.failure = "Corridor unavailable.";
                break;
            }
            player = Make(f.objective - f.gateForward * 1.65f, f.gateForward * 23);
            for (
                int i = 0;
                i < 35
                    && voyager.stormbreak.phase == StormbreakRun.Phase.Corridor
                    && voyager.stormbreak.gate == gate;
                i++
            )
                Tick(0.02f);
            if (voyager.stormbreak.gate <= gate)
                report.failure = "Approach gate did not register.";
        }
        civilFilmCamera = true;
        civilFilmClearance = 2;
        // Fly the normal link and escort into the active weather front before the timed render.
        for (int i = 0; report.failure == "" && i < 3400; i++)
        {
            if (!TryStormbreakFrame(out f) || !voyager.stormbreak.IsLive)
            {
                report.failure = "Rescue ended before its weather front.";
                break;
            }
            if (f.phase == StormbreakRun.Phase.Escort && f.escort >= 0.62f)
                break;
            FlyBenchmarkFormation(f);
            Tick(0.025f);
            if (i % 48 == 0)
                yield return null;
        }
        if (report.failure == "" && f.escort < 0.62f)
            report.failure = "Convoy did not reach the second squall.";
        // No synthetic frame delta or direct weather override is used in the warm-up or measurement.
        for (int i = 0; report.failure == "" && i < 160; i++)
        {
            if (!TryStormbreakFrame(out f) || f.phase != StormbreakRun.Phase.Escort)
            {
                report.failure = "Convoy left the measured leg during warm-up.";
                break;
            }
            FlyBenchmarkFormation(f);
            yield return null;
            report.warmupFrames++;
            if (
                report.warmupFrames >= 75
                && flightWeather != null
                && flightWeather.Intensity >= 0.67f
            )
                break;
        }
        var times = new float[210];
        float sum = 0,
            particles = 0,
            weather = 0;
        if (report.failure == "" && TryStormbreakFrame(out f))
        {
            Vector3 shipStart = f.transport - rescuePlanet.body.P,
                pilotStart = Pos(player) - rescuePlanet.body.P;
            for (int i = 0; i < times.Length; i++)
            {
                if (!TryStormbreakFrame(out f) || f.phase != StormbreakRun.Phase.Escort)
                {
                    report.failure = "Convoy left the measured leg.";
                    break;
                }
                FlyBenchmarkFormation(f);
                yield return null;
                var art = flightRescueArt;
                var front = flightWeather;
                if (art != null && art.Visible)
                {
                    var screen = cam.WorldToViewportPoint(art.TransportPosition);
                    if (
                        screen.z > 0
                        && screen.x > 0.07f
                        && screen.x < 0.93f
                        && screen.y > 0.07f
                        && screen.y < 0.93f
                    )
                        report.visibleShipFrames++;
                    report.hullTriangles = art.HullTriangles;
                }
                int drops = front != null ? front.VisibleParticles : 0;
                float intensity = front != null ? front.Intensity : 0;
                if (
                    front != null
                    && front.Active
                    && front.FrontVisible
                    && front.Climate == SurfaceEcology.Biome.Temperate
                    && drops > 0
                )
                    report.visibleRainFrames++;
                report.minVisibleParticles = Math.Min(report.minVisibleParticles, drops);
                report.maxVisibleParticles = Math.Max(report.maxVisibleParticles, drops);
                report.minStorm = Mathf.Min(report.minStorm, f.storm);
                report.peakStorm = Mathf.Max(report.peakStorm, f.storm);
                report.minWeather = Mathf.Min(report.minWeather, intensity);
                report.peakWeather = Mathf.Max(report.peakWeather, intensity);
                particles += drops;
                weather += intensity;
                times[i] = Time.unscaledDeltaTime * 1000;
                sum += times[i];
                report.frames++;
            }
            report.transportMetres = Vector3.Distance(shipStart, f.transport - rescuePlanet.body.P);
            report.playerMetres = Vector3.Distance(pilotStart, Pos(player) - rescuePlanet.body.P);
        }
        if (report.frames > 0)
        {
            Array.Sort(times, 0, report.frames);
            report.meanMs = sum / report.frames;
            report.fps = 1000 / report.meanMs;
            report.p95Ms = times[Mathf.CeilToInt(report.frames * 0.95f) - 1];
            report.worstMs = times[report.frames - 1];
            report.meanVisibleParticles = particles / report.frames;
            report.meanWeather = weather / report.frames;
        }
        else
            report.minVisibleParticles = 0;
        civilFilmCamera = false;
        File.WriteAllText(
            Path.Combine(EvidenceDir(), "stormbreak-performance.json"),
            JsonUtility.ToJson(report, true)
        );
        Application.Quit();
    }
}
