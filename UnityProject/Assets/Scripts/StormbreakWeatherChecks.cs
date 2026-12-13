using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public sealed partial class DefenseGame
{
    // Pick actual intervals from this world's forecast so comparisons can be rendered
    // at the same camera pose without waiting several in-game minutes.
    static float WeatherInterval(int seed, bool storm)
    {
        float best = storm ? -1 : 2,
            clock = 0;
        for (int second = 0; second < 240; second += 2)
        {
            float intensity = PlanetWeatherDirector.Forecast(seed, second);
            if (storm ? intensity > best : intensity < best)
            {
                best = intensity;
                clock = second;
            }
        }
        return clock;
    }

    IEnumerator PhotographForecast(
        PlanetExpedition.Planet planet,
        float time,
        float request,
        string file,
        string filmLocation = null
    )
    {
        for (int i = 0; i < 28; i++)
        {
            yield return null;
            flightWeather.Tick(cam, planet, preferences, time, 0.25f, request);
        }
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(EvidenceDir(), file + ".png"));
        if (filmLocation != null)
            yield return CaptureWorldCutaway(filmLocation, planet, time, request);
        yield return new WaitForSecondsRealtime(0.18f);
    }

    void CheckFieldAudio(Dictionary<string, bool> checks)
    {
        var mix = voyagerAudio;
        float master = preferences.master,
            music = preferences.music,
            effects = preferences.effects;
        preferences.master = 0.51f;
        preferences.effects = preferences.music = 1;
        checks["sound_four_original_stereo_beds_and_five_cues"] =
            mix.FieldBedCount == 4 && mix.FieldCueCount == 5;
        var climate = SurfaceEcology.Biome.Temperate;
        for (int i = 0; i < 10; i++)
            mix.FieldMix(true, 1, climate, StormbreakRun.Phase.Corridor, 0.6f, 0.25f);
        float approachGain = mix.FieldScoreGain;
        for (int i = 0; i < 10; i++)
            mix.FieldMix(true, 1, climate, StormbreakRun.Phase.Escort, 1, 0.25f);
        checks["sound_storm_escort_builds_tension"] =
            approachGain > 0
            && mix.FieldScoreGain > approachGain * 1.4f
            && mix.FieldWeatherGain > 0.25f;
        preferences.effects = 0;
        mix.FieldMix(true, 1, climate, StormbreakRun.Phase.Escort, 1, 0.03f);
        bool effectsMuted = mix.FieldWeatherGain == 0 && mix.FieldScoreGain > 0;
        preferences.effects = 1;
        preferences.music = 0;
        mix.FieldMix(true, 1, climate, StormbreakRun.Phase.Escort, 1, 0.03f);
        checks["sound_weather_music_and_master_follow_options"] =
            effectsMuted
            && mix.FieldWeatherGain > 0
            && mix.FieldScoreGain == 0
            && Mathf.Approximately(AudioListener.volume, preferences.master);
        bool all = true;
        foreach (
            string cue in new[]
            {
                "field-radio",
                "field-gate",
                "field-link",
                "field-win",
                "field-fail",
            }
        )
        {
            mix.Cue(cue, cam.transform.position);
            all &= mix.LastFieldCue == cue;
        }
        checks["sound_all_cockpit_cues_route_through_voice_pool"] = all;
        mix.FieldMix(false, 1, climate, StormbreakRun.Phase.Escort, 1, 0);
        checks["sound_pause_silences_field_and_score"] =
            mix.FieldWeatherGain == 0 && mix.FieldScoreGain == 0;
        preferences.master = master;
        preferences.music = music;
        preferences.effects = effects;
        mix.FieldMix(false, 0, climate, StormbreakRun.Phase.Idle, 0, 0);
    }

    IEnumerator CheckPlanetWeather(Dictionary<string, bool> checks)
    {
        NewCampaign(3);
        CheckFieldAudio(checks);
        int previousQuality = preferences.quality;
        bool previousMotion = preferences.motion;
        preferences.quality = 2;
        preferences.motion = true;
        ApplyPreferences();

        for (int i = 0; i < 3; i++)
        {
            ArriveAtStory(ports[i]);
            var planet = storyStation.Planet;
            int seed = planet.story.Seed;
            float quiet = WeatherInterval(seed, false),
                peak = WeatherInterval(seed, true);
            string climate = SurfaceEcology.Climate(planet.key).ToString().ToLowerInvariant();

            AtFieldDesk(StoryLanding.Log);
            chapterBanner = toastTime = 0;
            storyPhoto = civilFilmCamera = true;
            civilFilmAt = storyStation.World(new Vector2(-13 + i * 1.8f, 7), 3.0f + i * 0.4f);
            civilFilmLook = storyStation.World(StoryLanding.Monument, 4.7f);
            civilFilmClearance = 1.3f;
            for (int frame = 0; frame < 12; frame++)
                yield return null;
            float liveTime = flightWeather.Phase;
            for (int frame = 0; frame < 5; frame++)
                yield return null;
            checks["weather_runs_in_live_camera_" + climate] =
                flightWeather.Active
                && flightWeather.Climate == (SurfaceEcology.Biome)i
                && flightWeather.Phase > liveTime;
            checks["weather_has_clear_and_storm_intervals_" + climate] =
                PlanetWeatherDirector.Forecast(seed, quiet) < 0.01f
                && PlanetWeatherDirector.Forecast(seed, peak) > 0.68f;

            yield return PhotographForecast(
                planet,
                quiet,
                0,
                "stormbreak-weather-" + climate + "-clear"
            );
            // Pelagos exercises an emergency storm during a clear interval. The desert and
            // glacier reach their banks and precipitation through the natural forecast.
            float eventStrength = i == 0 ? 1 : 0,
                clock = i == 0 ? quiet : peak;
            yield return PhotographForecast(
                planet,
                clock,
                eventStrength,
                "stormbreak-weather-" + climate,
                climate
            );
            for (int settle = 0; settle < 28; settle++)
                flightWeather.Tick(cam, planet, preferences, clock, 0.25f, eventStrength);
            int high = flightWeather.VisibleParticles;
            float level = flightWeather.Intensity;
            checks["weather_front_and_physical_wind_" + climate] =
                flightWeather.FrontVisible
                && high > 30
                && flightWeather.Wind.magnitude > 6
                && level > 0.65f;
            preferences.quality = 0;
            flightWeather.Tick(cam, planet, preferences, clock, 0, eventStrength);
            int low = flightWeather.VisibleParticles;
            preferences.motion = false;
            flightWeather.Tick(cam, planet, preferences, clock, 0, eventStrength);
            checks["weather_quality_and_reduced_motion_budget_" + climate] =
                high > low
                && low > flightWeather.VisibleParticles
                && flightWeather.VisibleParticles > 0
                && Shader.GetGlobalVector("_WayfarerWeather").w == 0;
            float frozenTime = flightWeather.Phase;
            flightWeather.Tick(cam, planet, preferences, clock + 120, 0, 0);
            checks["weather_freezes_in_pause_" + climate] =
                flightWeather.Phase == frozenTime
                && Mathf.Approximately(level, flightWeather.Intensity);
            preferences.quality = 2;
            preferences.motion = true;
            if (i == 0)
            {
                Vector4 before = Shader.GetGlobalVector("_WayfarerWeatherAcross");
                RebaseOrigin(new Vector3(320, -160, 240));
                flightWeather.Tick(cam, planet, preferences, clock, 0, eventStrength);
                Vector4 after = Shader.GetGlobalVector("_WayfarerWeatherAcross");
                checks["weather_tracks_the_floating_origin"] =
                    (after - before).sqrMagnitude < 0.0001f && flightWeather.FrontVisible;

                Vector3 saved = cam.transform.position;
                bool seaFound = false;
                for (int d = 0; d < 150; d++)
                {
                    float y = 1 - 2 * (d + 0.5f) / 150,
                        angle = d * 2.399963f;
                    float ring = Mathf.Sqrt(1 - y * y);
                    Vector3 up = new Vector3(ring * Mathf.Cos(angle), y, ring * Mathf.Sin(angle));
                    float bed = PlanetExpedition.Height(up, planet.body.seed, planet.body.radius);
                    if (bed > PlanetWater.SeaLevel - 0.4f)
                        continue;
                    float submerged = (bed + PlanetWater.SeaLevel) * 0.5f;
                    cam.transform.position =
                        planet.body.P + up * ((float)planet.body.radius + submerged);
                    seaFound = true;
                    break;
                }
                flightWeather.Tick(cam, planet, preferences, clock, 0.03f, 1);
                checks["weather_clears_under_temperate_water"] =
                    seaFound
                    && !flightWeather.Active
                    && !flightWeather.FrontVisible
                    && flightWeather.VisibleParticles == 0;
                cam.transform.position = saved;
                flightWeather.Tick(cam, planet, preferences, clock, 0.03f, 1);
            }
            Vector3 position = cam.transform.position;
            cam.transform.position =
                planet.body.P
                + (position - planet.body.P).normalized * ((float)planet.body.radius * 2);
            flightWeather.Tick(cam, planet, preferences, clock, 0.03f, 1);
            checks["weather_stops_in_space_" + climate] =
                !flightWeather.Active
                && !flightWeather.FrontVisible
                && Shader.GetGlobalVector("_WayfarerWeather").x == 0;
            cam.transform.position = position;
            storyPhoto = civilFilmCamera = false;
        }
        preferences.quality = previousQuality;
        preferences.motion = previousMotion;
        ApplyPreferences();
    }
}
