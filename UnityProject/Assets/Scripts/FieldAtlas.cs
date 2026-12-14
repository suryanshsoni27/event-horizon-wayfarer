using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// Opt-in recording rig. Visits the same catalog, landing sites and actors as
// field expeditions. Never enabled by a regular player or a live save.
public sealed partial class DefenseGame
{
    const int AtlasRate = 24;
    string atlasLine,
        atlasSubject,
        atlasNote;
    int atlasIndex,
        atlasFrame;
    bool atlasCard;
    StormbreakFilmAudio atlasAudio;
    string atlasPath;
    readonly WaitForEndOfFrame atlasEnd = new WaitForEndOfFrame();

    int AtlasArg(string flag, int fallback)
    {
        var args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, flag);
        return index >= 0 && index + 1 < args.Length && int.TryParse(args[index + 1], out int n)
            ? n
            : fallback;
    }

    void BeginFieldFilm()
    {
        preferences.music = 0;
        preferences.quality = 2;
        ApplyPreferences();
        Time.captureDeltaTime = 1f / AtlasRate;
        atlasPath = Path.Combine(EvidenceDir(), "frames");
        Directory.CreateDirectory(atlasPath);
        atlasAudio = new StormbreakFilmAudio(atlasPath, AtlasRate);
        atlasFrame = 0;
        atlasCard = true;
        civilFilmCamera = true;
        civilFilmClearance = 0.55f;
    }

    void AtlasPrint()
    {
        GUI.depth = -3;
        GUI.matrix = Matrix4x4.TRS(
            Vector3.zero,
            Quaternion.identity,
            new Vector3(Screen.width / 1600f, Screen.height / 900f, 1)
        );
        Color bg = new Color(0.008f, 0.027f, 0.045f, 0.89f);
        var lineColor = new Color(0.47f, 0.93f, 0.90f);
        if (atlasSubject == null)
            return;
        VBox(new Rect(46, 701, 593, 151), bg);
        VBox(new Rect(46, 701, 4, 151), fieldAmber);
        FlightText(new Rect(71, 714, 552, 36), atlasLine, 21, lineColor, true);
        FlightText(new Rect(69, 745, 552, 59), atlasSubject, 42, fieldIvory, true);
        FlightText(new Rect(72, 806, 552, 41), atlasNote, 20, fieldIvory);
        if (atlasIndex > 0)
        {
            VBox(new Rect(71, 845, 541, 2), new Color(1, 1, 1, 0.18f));
            VBox(new Rect(71, 845, 541 * atlasIndex / 96f, 2), lineColor);
        }
    }

    void CaptureFieldFrame()
    {
        atlasAudio.Frame();
        var tex = ScreenCapture.CaptureScreenshotAsTexture();
        try
        {
            File.WriteAllBytes(
                Path.Combine(atlasPath, atlasFrame.ToString("D6") + ".jpg"),
                tex.EncodeToJPG(92)
            );
            atlasFrame++;
        }
        finally
        {
            Destroy(tex);
        }
    }

    void EndFieldFilm(bool valid)
    {
        atlasAudio.Dispose();
        atlasCard = civilFilmCamera = storyPhoto = false;
        Debug.Log($"ATLAS_FINISHED frames={atlasFrame} valid={valid}");
        Application.Quit(valid ? 0 : 1);
    }

    IEnumerator FieldAtlas()
    {
        yield return new WaitForSecondsRealtime(0.45f);
        BeginFieldFilm();
        int start = Mathf.Clamp(AtlasArg("--planet-index", 0), 0, 95);
        int count = Mathf.Clamp(AtlasArg("--planet-count", 24), 1, 96 - start);
        int half = Mathf.Clamp(AtlasArg("--shot-frames", 78), 6, 144);
        NewCampaign(3);
        storyPhoto = true;
        civilFilmCamera = true;
        var names = new HashSet<string>();
        using (var catalogFile = new StreamWriter(Path.Combine(EvidenceDir(), "atlas.tsv")))
        {
            catalogFile.WriteLine("index\tframe\tsystem\tplanet\tsite\tregion\tactivity");
            for (int id = start; id < start + count; id++)
            {
                var port = ports[id / 3 * 4 + id % 3];
                ArriveAtStory(port);
                if (
                    storyStation == null
                    || storyStation.Planet.key != port.key
                    || !names.Add(port.name)
                    || !GroundActive
                    || surface.Current == null
                    || surface.Current.key != port.key
                )
                {
                    Debug.LogError("Planetary visit failed at " + port.name);
                    EndFieldFilm(false);
                    yield break;
                }
                surface.Scripted = true;
                invulnerable = 10000;
                var story = port.story;
                var site = storyStation.Planet.storySite;
                var up = site.Up;
                var front = site.Forward;
                var right = site.Right;
                int system = port.system;
                string star = catalog[system].name;
                int role = (system + port.index + 2) % 3;
                bool wildlife = !surface.Inhabited && (system % 4 != 3 || id % 3 == 1);
                bool pursuit = wildlife && ((system + id % 3) % 4 == 2 || system % 5 == 4);
                string activity =
                    wildlife ? SurfaceEcology.For(port.key, role).name
                    : surface.Inhabited ? SurfaceEcology.SocietyName(port.key)
                    : story.Text.title;
                atlasIndex = id + 1;
                atlasLine = $"WAYFARER     /     {star}     +     {id + 1:00}  OF  96";
                atlasSubject = story.Text.name;
                atlasNote = story.Text.place + "    /    " + story.Region;
                catalogFile.WriteLine(
                    $"{id + 1}\t{atlasFrame}\t{star}\t{port.name}\t{story.Text.place}\t{story.Region}\t{activity}"
                );
                catalogFile.Flush();
                Debug.Log($"ATLAS_PLANET {id + 1} {atlasFrame} {port.name} {activity}");
                chapterBanner = toastTime = 0;
                float side = story.Seed % 2 == 0 ? 1 : -1;
                MoveSurveyCrew(storyStation.World(new Vector2(-1, -17), 1.15f));
                expedition.ScriptWalk(front);
                Vector3 monument = storyStation.World(StoryLanding.Monument, 3.4f);
                int orbit = (id * 7 + system) % 5;
                for (int k = -6; k < half; k++)
                {
                    float t = Mathf.Clamp01(k / (half - 1f));
                    Vector3 offset = orbit switch
                    {
                        0 => right * side * Mathf.Lerp(18, 5, t)
                            - front * Mathf.Lerp(31, 14, t)
                            + up * Mathf.Lerp(12, 4, t),
                        1 => Quaternion.AngleAxis(side * (-58 + t * 85), up) * (-front * 18)
                            + up * (5.5f + 6 * t),
                        2 => right * side * Mathf.Lerp(5, 27, t) - front * 13 + up * (2.7f + 9 * t),
                        3 => Quaternion.AngleAxis(side * (70 - t * 46), up) * (-front * 28)
                            + up * (18 - 13 * t),
                        _ => right * side * Mathf.Lerp(29, 9, t)
                            - front * (21 + 9 * t)
                            + up * (9 + 10 * t),
                    };
                    civilFilmAt = monument + offset;
                    civilFilmLook = monument + up * 0.5f;
                    if (system % 4 == 2 && port.index == 0 || orbit == 4 && system % 3 == 0)
                    {
                        var place = storyStation.World(new Vector2(0, -8), 3);
                        civilFilmLook = Vector3.Lerp(place, monument, t);
                        civilFilmAt =
                            place
                            + right * side * (42 - 34 * t)
                            + up * (33 - 26 * t)
                            - front * (35 - 39 * t);
                    }
                    yield return null;
                    yield return atlasEnd;
                    if (k >= 0)
                        CaptureFieldFrame();
                }
                atlasNote = surface.Inhabited
                    ? SurfaceEcology.SocietyName(port.key).Split('/')[0].Trim()
                        + "    /    "
                        + story.Text.name
                    : activity;
                expedition.ScriptWalk(Vector3.zero);
                SurfaceOperations.Foe actor = null;
                if (wildlife)
                {
                    // A staged encounter on the local terrain with real creature AI.
                    Vector3 focus = storyStation.World(new Vector2(2, 3), 1.15f);
                    MoveSurveyCrew(focus - front * 7);
                    actor = surface.Spawn(role, focus + front * (role == 2 ? 5 : 2));
                    if (actor == null)
                    {
                        EndFieldFilm(false);
                        yield break;
                    }
                    actor.view.root.rotation = Quaternion.LookRotation(-front, up);
                    actor.cooldown = 0.14f;
                    surface.Current.age = 7;
                }
                else
                {
                    MoveSurveyCrew(storyStation.World(new Vector2(0, -14), 1.15f));
                    expedition.ScriptWalk(front);
                }
                for (int k = 0; k < half; k++)
                {
                    float t = k / (half - 1f);
                    if (actor != null)
                    {
                        var target = actor.view.root;
                        float scale = role == 2 ? 1.9f : 1;
                        float angle = side * Mathf.Lerp(50 + (story.Seed % 23), 8, t);
                        Vector3 face = Quaternion.AngleAxis(angle, up) * target.forward;
                        Vector3 look = target.position + target.forward * (0.47f * scale);
                        civilFilmAt =
                            look + (face * (4.8f - t * 1.32f) + up * (0.81f - 1.06f * t)) * scale;
                        civilFilmLook = look + up * 0.08f;
                        if (pursuit)
                        {
                            Vector3 pilot = expedition.Focus;
                            var middle = Vector3.Lerp(pilot, look, 0.57f);
                            float track = Vector3.Distance(pilot, look) * 0.47f + 3.4f;
                            civilFilmAt =
                                middle
                                + right * side * (track + 1.48f * scale)
                                - front * (3 - 2.5f * t)
                                + up * (0.8f + t * 1.6f);
                            civilFilmLook = middle;
                        }
                    }
                    else
                    {
                        Vector3 pilot = expedition.Focus;
                        civilFilmAt =
                            pilot
                            - front * 5
                            + right * side * (3.1f - 2.3f * t)
                            + up * (1.4f + 0.81f * t);
                        civilFilmLook = pilot + front * 3.8f + up * 0.22f;
                    }
                    yield return null;
                    yield return atlasEnd;
                    CaptureFieldFrame();
                }
                expedition.ScriptWalk(Vector3.zero);
                if ((id + 1) % 6 == 0)
                    yield return Resources.UnloadUnusedAssets();
            }
        }
        EndFieldFilm(names.Count == count);
    }
}
