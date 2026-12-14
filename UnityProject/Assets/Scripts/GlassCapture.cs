using System;
using System.Collections;
using System.IO;
using Unity.Profiling;
using UnityEngine;

// Reference marks for the running player. These use the live quay, materials, clock and crowd.
// No separate lighting rig, scene, actor substitutes or postprocessing in the capture path.
public sealed partial class DefenseGame
{
    bool captureGlass;

    [Serializable]
    sealed class GlassMark
    {
        public string id;
        public Vector3 eye,
            aim;
        public float fov,
            minutes,
            front;
    }

    IEnumerator GlassView(
        string id,
        Vector3 eye,
        Vector3 aim,
        float fov,
        float minutes,
        float front
    )
    {
        var mark = new GlassMark
        {
            id = id,
            eye = eye,
            aim = aim,
            fov = fov,
            minutes = minutes,
            front = front,
        };
        var previous = firstWeatherOverride;
        firstWeatherOverride = front;
        firstLightClean = true;
        for (int i = 0; i < 4; i++)
        {
            yield return null;
            var root = firstQuay.Root;
            var pos = firstQuay.World(eye);
            cam.transform.SetPositionAndRotation(
                pos,
                Quaternion.LookRotation(firstQuay.World(aim) - pos, root.up)
            );
            cam.fieldOfView = fov;
            firstSun?.Tick(minutes, front);
            yield return new WaitForEndOfFrame();
        }
        var texture = ScreenCapture.CaptureScreenshotAsTexture();
        string path = Path.Combine(EvidenceDir(), "glass-" + id);
        File.WriteAllBytes(path + ".jpg", texture.EncodeToJPG(95));
        File.WriteAllText(path + ".json", JsonUtility.ToJson(mark, true));
        Destroy(texture);
        firstWeatherOverride = previous;
        firstLightClean = false;
        newInteriorCamera = true;
    }

    IEnumerator GlassFrames(string id)
    {
        if (firstQuay == null || !Passage.InQuay)
            yield break;
        switch (id)
        {
            case "apartment":
                yield return GlassView(
                    "home",
                    new Vector3(-4.41f, 16.5f, -4.4f),
                    new Vector3(-.37f, 15.03f, 5.52f),
                    61,
                    373,
                    .035f
                );
                yield return GlassView(
                    "horizon",
                    new Vector3(-.38f, 16.03f, 8.24f),
                    new Vector3(39, 9, 132),
                    63,
                    379,
                    .035f
                );
                yield return GlassView(
                    "panes",
                    new Vector3(-2.77f, 16.02f, 2.8f),
                    new Vector3(26, 12, 114),
                    55,
                    401,
                    .96f
                );
                yield return GlassView(
                    "storm",
                    new Vector3(-.38f, 16.03f, 8.24f),
                    new Vector3(39, 9, 132),
                    63,
                    401,
                    .96f
                );
                break;
            case "balcony-storm":
                var foot = Passage.localFeet;
                yield return GlassView(
                    "pilot",
                    foot + new Vector3(.93f, 1.62f, 1.18f),
                    foot + new Vector3(0, 1.44f, 0),
                    40,
                    401,
                    .96f
                );
                break;
            case "from-shelter":
                yield return GlassView(
                    "rivulets",
                    new Vector3(-2.53f, 16.02f, 4.51f),
                    new Vector3(28, 13, 112),
                    56,
                    401,
                    .96f
                );
                break;
            case "glassworks":
                yield return GlassView(
                    "foundry",
                    Passage.localFeet + new Vector3(2.21f, 2, 2.2f),
                    Passage.localFeet + new Vector3(-1.5f, 1.9f, -8),
                    65,
                    420,
                    .8f
                );
                break;
            case "crossing":
                yield return GlassView(
                    "street",
                    new Vector3(10, 1.65f, 4),
                    new Vector3(17, 2.4f, 14),
                    64,
                    376,
                    .1f
                );
                yield return GlassView(
                    "rain",
                    new Vector3(10, 1.65f, 4),
                    new Vector3(17, 2.4f, 14),
                    64,
                    396,
                    .95f
                );
                break;
            case "cafe":
                yield return GlassView(
                    "cafe",
                    new Vector3(15.1f, 1.66f, 8.0f),
                    new Vector3(20.8f, 1.44f, 12.44f),
                    65,
                    378,
                    .25f
                );
                yield return GlassView(
                    "quay",
                    new Vector3(6, 1.75f, 17),
                    new Vector3(-4, 2.3f, 33),
                    62,
                    378,
                    .25f
                );
                break;
            case "wire-senn":
                yield return GlassView(
                    "senn",
                    new Vector3(19.60f, 1.65f, 11.6f),
                    new Vector3(21.4f, 1.43f, 11.4f),
                    40,
                    1251,
                    .37f
                );
                break;
            case "relief-oran":
                yield return GlassView(
                    "oran",
                    new Vector3(-1.71f, 6.745f, -40.85f),
                    new Vector3(-1.5f, 6.49f, -42.03f),
                    48.5f,
                    997,
                    .125f
                );
                break;
            case "wire-resident":
                yield return GlassView(
                    "daya",
                    new Vector3(8.3f, 6.77f, -31.62f),
                    new Vector3(9.19f, 6.58f, -32.73f),
                    44,
                    1251,
                    .37f
                );
                break;
            case "relief-stairs":
                yield return GlassView(
                    "stair",
                    new Vector3(14.5f, 1.78f, -3),
                    new Vector3(14.45f, 6.75f, -24),
                    60,
                    997,
                    .125f
                );
                break;
            case "wire-plaza":
            case "relief-plaza":
                bool night = id == "wire-plaza";
                yield return GlassView(
                    night ? "square-night" : "square",
                    new Vector3(14.85f, 6.9f, -27.2f),
                    new Vector3(1, 8, -39),
                    65,
                    night ? 1251 : 997,
                    night ? .37f : .125f
                );
                break;
            case "wire-market":
            case "relief-market":
                bool quiet = id == "wire-market";
                yield return GlassView(
                    quiet ? "receivers" : "relief",
                    new Vector3(12, 1.8f, 13),
                    new Vector3(5.25f, 1.5f, 19.5f),
                    62,
                    quiet ? 1251 : 997,
                    quiet ? .37f : .125f
                );
                break;
        }
    }

    // Zero samples means that the counter was unavailable to this standalone player.
    sealed class GlassCounters : IDisposable
    {
        readonly string[] names =
        {
            "Draw Calls Count",
            "SetPass Calls Count",
            "Triangles Count",
            "GC Allocated In Frame",
            "Batches Count",
            "Main Thread",
            "Render Thread",
            "Shadow Casters Count",
        };
        readonly ProfilerRecorder[] counters;
        readonly long[] totals;
        readonly int[] counts;

        public GlassCounters()
        {
            counters = new ProfilerRecorder[names.Length];
            totals = new long[names.Length];
            counts = new int[names.Length];
            for (int i = 0; i < names.Length; i++)
            {
                var category =
                    i == 3 ? ProfilerCategory.Memory
                    : i == 5 || i == 6 ? ProfilerCategory.Internal
                    : ProfilerCategory.Render;
                counters[i] = ProfilerRecorder.StartNew(category, names[i]);
            }
        }

        public void Sample()
        {
            for (int i = 0; i < counters.Length; i++)
                if (counters[i].Valid && counters[i].Count > 0)
                {
                    totals[i] += counters[i].LastValue;
                    counts[i]++;
                }
        }

        public void Save(string path)
        {
            using var file = new StreamWriter(path);
            file.WriteLine("counter,reportedFrames,total");
            for (int i = 0; i < names.Length; i++)
                file.WriteLine($"{names[i]},{counts[i]},{totals[i]}");
        }

        public void Dispose()
        {
            for (int i = 0; i < counters.Length; i++)
                if (counters[i].Valid)
                    counters[i].Dispose();
        }
    }
}
