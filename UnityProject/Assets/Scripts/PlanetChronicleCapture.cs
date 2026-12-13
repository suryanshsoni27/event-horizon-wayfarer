using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed partial class DefenseGame
{
    IEnumerator ChronicleFrame(string folder, int frame)
    {
        yield return null;
        yield return new WaitForEndOfFrame();
        var capture = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(
            Path.Combine(folder, frame.ToString("D4") + ".jpg"),
            capture.EncodeToJPG(88)
        );
        Destroy(capture);
    }

    IEnumerator ChronicleTour(Gamepad pad)
    {
        chartOpen = false;
        NewCampaign(3);
        string folder = Path.Combine(EvidenceDir(), "frames");
        Directory.CreateDirectory(folder);
        int frame = 0;
        Time.captureDeltaTime = 1f / 24;
        for (int i = 0; i < 6; i++)
        {
            ArriveAtStory(ports[(i / 3) * 4 + i % 3]);
            AtFieldDesk(StoryLanding.Log);
            chapterBanner = toastTime = 0;
            storyPhoto = civilFilmCamera = true;
            civilFilmClearance = 1.2f;
            for (int j = 0; j < 54; j++)
            {
                float u = Mathf.SmoothStep(0, 1, j / 53f);
                Vector2 camera = Vector2.Lerp(new Vector2(-15.5f, 7), new Vector2(-6.5f, 14), u);
                civilFilmAt = storyStation.World(camera, Mathf.Lerp(4.5f, 2.5f, u));
                civilFilmLook = storyStation.World(StoryLanding.Monument, 3.4f);
                yield return ChronicleFrame(folder, frame++);
            }
            if (i == 0)
            {
                Vector2 exhibit = StoryLanding.Log + new Vector2(-2.1f, 0);
                for (int j = 0; j < 48; j++)
                {
                    float u = j / 47f;
                    civilFilmAt = storyStation.World(
                        exhibit + new Vector2(-1.67f + u * 0.85f, -2.48f),
                        1.65f
                    );
                    civilFilmLook = storyStation.World(exhibit, 1.44f);
                    yield return ChronicleFrame(folder, frame++);
                }
            }
        }
        ArriveAtStory(ports[1]);
        AtFieldDesk(StoryLanding.Log);
        HoldPortAction(pad);
        AtFieldDesk(StoryLanding.Launcher);
        chapterBanner = toastTime = 0;
        civilFilmAt = storyStation.World(StoryLanding.Launcher + new Vector2(-3.15f, -3), 2.5f);
        civilFilmLook = storyStation.World(StoryLanding.Launcher, 1.65f);
        for (int i = 0; i < 16; i++)
            yield return ChronicleFrame(folder, frame++);
        HoldPortAction(pad);
        for (int i = 0; i < 135; i++)
        {
            civilFilmLook = Vector3.Lerp(civilFilmLook, storyStation.SampleWorld, 0.28f);
            yield return ChronicleFrame(folder, frame++);
        }
        if (storyStation.SampleReady)
        {
            MoveSurveyCrew(storyStation.SampleWorld + storyStation.Planet.storySite.Up * 0.82f);
            HoldPortAction(pad);
            AtFieldDesk(StoryLanding.RightDesk);
            HoldPortAction(pad);
        }
        civilFilmCamera = storyPhoto = false;
        surface.Journal = true;
        chapterBanner = toastTime = 0;
        for (int i = 0; i < 66; i++)
            yield return ChronicleFrame(folder, frame++);
        surface.Journal = false;
        Time.captureDeltaTime = 0;
    }

    [Serializable]
    sealed class FieldFrameSet
    {
        public string device;
        public int width,
            height,
            quality;
        public List<FieldFrameSample> locations = new List<FieldFrameSample>();
    }

    [Serializable]
    sealed class FieldFrameSample
    {
        public string planet;
        public int frames;
        public float fps,
            p95Ms,
            travelMetres;
    }

    IEnumerator ChronicleBenchmark()
    {
        yield return new WaitForSecondsRealtime(1);
        NewCampaign(3);
        preferences.quality = 2;
        ApplyPreferences();
        var report = new FieldFrameSet
        {
            device = SystemInfo.graphicsDeviceName,
            width = Screen.width,
            height = Screen.height,
            quality = preferences.quality,
        };
        for (int j = 0; j < 3; j++)
        {
            ArriveAtStory(ports[j]);
            var site = storyStation.Planet.storySite;
            MoveSurveyCrew(storyStation.World(new Vector2(-3, -21), 1.15f));
            for (int i = 0; i < 75; i++)
                yield return null;
            Vector3 start = expedition.Focus;
            var times = new float[210];
            float sum = 0;
            for (int i = 0; i < times.Length; i++)
            {
                expedition.ScriptWalk(site.Forward);
                yield return null;
                times[i] = Time.unscaledDeltaTime * 1000;
                sum += times[i];
            }
            Array.Sort(times);
            report.locations.Add(
                new FieldFrameSample
                {
                    planet = storyStation.Planet.story.Text.name,
                    frames = times.Length,
                    fps = 1000 * times.Length / sum,
                    p95Ms = times[Mathf.CeilToInt(times.Length * 0.95f) - 1],
                    travelMetres = Vector3.Distance(start, expedition.Focus),
                }
            );
            expedition.ScriptWalk(Vector3.zero);
        }
        File.WriteAllText(
            Path.Combine(EvidenceDir(), "chronicles-performance.json"),
            JsonUtility.ToJson(report, true)
        );
        Application.Quit();
    }
}
