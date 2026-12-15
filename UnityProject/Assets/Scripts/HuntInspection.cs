using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

// Only dispatched from the existing --voyager-qa entry point. Each subject
// is the live boss, encountered through the regular fight with controller input.
public sealed partial class DefenseGame
{
    static int ChangedPixels(Texture2D a, Texture2D b)
    {
        var first = a.GetPixels32();
        var second = b.GetPixels32();
        int count = 0;
        for (int i = 0; i < first.Length; i++)
        {
            var x = first[i];
            var y = second[i];
            if (Math.Abs(x.r - y.r) + Math.Abs(x.g - y.g) + Math.Abs(x.b - y.b) > 45)
                count++;
        }
        return count;
    }

    IEnumerator StudyHunts()
    {
        yield return new WaitForSecondsRealtime(.55f);
        var tests = new Dictionary<string, bool>();
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        preferences.music = 0;
        preferences.quality = 2;
        ApplyPreferences();
        Time.captureDeltaTime = 1f / AtlasRate;
        var wait = new WaitForEndOfFrame();
        var rest = new Vector4[SurfaceArt.PredatorRig.Capacity];
        for (int i = 0; i < rest.Length; i++)
            rest[i].w = 1;
        var zero = new Vector4[SurfaceArt.PredatorRig.Capacity];
        for (int level = 0; level < 6; level++)
        {
            bool sky = level >= 3;
            StartTrial(level % 3, sky ? level - 2 : 0);
            var t = rift;
            t.clean = true;
            SurfaceOperations.Foe actor = null;
            for (int j = 0; j < 1200 && !t.finished; j++)
            {
                if (t.Locked && t.mark.cast?.armed == true && t.mark.cast.Windup >= .57f)
                {
                    actor = t.mark;
                    break;
                }
                PadFeed(
                    pad,
                    sky || t.mark?.cast?.armed == true ? default : DemoCommand(t, j),
                    1f / AtlasRate
                );
            }
            tests["found_" + level] = actor != null;
            if (actor == null)
                continue;
            var view = actor.view;
            var skin = view.skin;
            var filter = skin.surface.GetComponent<MeshFilter>();
            view.SelectDetail(view.root.position + view.root.forward * 350, 1);
            tests["distant_" + level] = filter.sharedMesh == skin.rig.shapes[1];
            view.SelectDetail(view.root.position, 1);
            tests["connected_" + level] =
                filter.sharedMesh == skin.rig.shapes[0]
                && skin.rig.connected[0] > 5000
                && skin.rig.connected[1] > 1500
                && view.CheckBindings();
            var q = skin.surface.transform;
            float span = surface.HuntSize(actor);
            Vector3 center = Vector3.Lerp(view.hips[1].position, view.feet[1].position, .4f);
            Vector3 eye =
                center
                + view.root.TransformDirection(
                    sky ? new Vector3(2.73f, -.79f, 2.18f) : new Vector3(2.76f, .46f, 1.61f)
                ) * span;
            var floor = surface.GroundPoint(eye, 1.5f);
            if (Vector3.Dot(floor - eye, t.up) > 0)
                eye = floor;
            Quaternion look = Quaternion.LookRotation(center - eye, t.up);
            var matrix = q.localToWorldMatrix;
            var original = new MaterialPropertyBlock();
            skin.surface.GetPropertyBlock(original);
            var neutral = new MaterialPropertyBlock();
            skin.surface.GetPropertyBlock(neutral);
            neutral.SetVectorArray("_JointReal", rest);
            neutral.SetVectorArray("_JointDual", zero);
            var noPerformance = new MaterialPropertyBlock();
            skin.surface.GetPropertyBlock(noPerformance);
            var joints = noPerformance.GetVectorArray("_JointReal");
            var offsets = noPerformance.GetVectorArray("_JointDual");
            // Preserve the four-bone legs while neutralising only the Blender clip and shoulder glide.
            for (int i = skin.rig.FirstMover; i < skin.rig.pivot.Length; i++)
            {
                joints[i] = rest[i];
                offsets[i] = Vector4.zero;
            }
            noPerformance.SetVectorArray("_JointReal", joints);
            noPerformance.SetVectorArray("_JointDual", offsets);
            var still = new Texture2D[4];
            float savedTime = Time.timeScale;
            Time.timeScale = 0;
            // Two identical control frames measure any temporal rendering noise.
            for (int j = -1; j < still.Length; j++)
            {
                yield return null;
                cam.transform.SetPositionAndRotation(eye, look);
                cam.fieldOfView = 47;
                skin.surface.SetPropertyBlock(
                    j == 3 ? noPerformance
                    : j == 2 ? neutral
                    : original
                );
                yield return wait;
                if (j >= 0)
                    still[j] = ScreenCapture.CaptureScreenshotAsTexture();
            }
            skin.surface.SetPropertyBlock(original);
            yield return StudyPortrait(view, level, tests);
            Time.timeScale = savedTime;
            int noise = ChangedPixels(still[0], still[1]),
                change = ChangedPixels(still[1], still[2]);
            int axial = ChangedPixels(still[1], still[3]);
            tests["spine_" + level] =
                axial > noise + Screen.width * Screen.height / 1600 && skin.rig.clip != null;
            tests["pixels_" + level] =
                change > noise + Screen.width * Screen.height / 300
                && matrix == q.localToWorldMatrix;
            File.WriteAllBytes(
                Path.Combine(EvidenceDir(), "shoulder-" + level + ".jpg"),
                still[1].EncodeToJPG(96)
            );
            Debug.Log(
                $"HUNT_SKIN {level} move={actor.cast.move} bones={skin.rig.pivot.Length} continuous={skin.rig.connected[0]} noise={noise} changed={change} axial={axial} stable={matrix == q.localToWorldMatrix}"
            );
            foreach (var frame in still)
                Destroy(frame);
            yield return null;
        }
        Controls.TestDevice = null;
        InputSystem.RemoveDevice(pad);
        SaveChecks("rig-checks.json", tests);
        Application.Quit(tests.ContainsValue(false) ? 1 : 0);
    }

    IEnumerator StudyPortrait(
        SurfaceArt.CreatureView view,
        int level,
        Dictionary<string, bool> tests
    )
    {
        // Observe the in-game material under one fixed camera. Change a single key per pair.
        var skull = view.skull.GetChild(0);
        var face = skull.GetComponent<Renderer>();
        var jaw = view.jaw.GetChild(0).GetComponent<Renderer>();
        var natural = new MaterialPropertyBlock();
        face.GetPropertyBlock(natural);
        var form = natural.GetVector("_Expression");
        var eye = natural.GetVector("_Pupil");
        // Pack actors are not in a committed attack here. Measure the full range
        // of both keys in a separate, frozen pose after the live tracking pass.
        bool pack = level >= 6;
        var savedBlock = new MaterialPropertyBlock();
        face.GetPropertyBlock(savedBlock);
        if (pack)
        {
            tests["pack_live_" + level] = form.w > 0 && VoyagerState.Finite(form.w);
            form.w = 1;
            eye.z = 0;
            natural.SetVector("_Expression", form);
            natural.SetVector("_Pupil", eye);
        }
        var mesh = skull.GetComponent<MeshFilter>();
        bool Morphs(Mesh m) =>
            m.GetVertexAttributeDimension(UnityEngine.Rendering.VertexAttribute.TexCoord1) == 4
            && m.GetVertexAttributeDimension(UnityEngine.Rendering.VertexAttribute.TexCoord2) == 4;
        var close = mesh.sharedMesh;
        view.SelectDetail(view.root.position + view.root.forward * 350, 1);
        tests["portrait_tiers_" + level] =
            Morphs(close)
            && mesh.sharedMesh != close
            && Morphs(mesh.sharedMesh)
            && face.sharedMaterial.IsKeywordEnabled("WF_FACE")
            && face.sharedMaterial == jaw.sharedMaterial
            && form.w > .2f;
        view.SelectDetail(view.root.position, 1);
        var focus = skull.TransformPoint(0, .093f, level >= 3 && !pack ? 1.63f : 1.45f);
        var camera = focus + skull.TransformVector(.65f, .27f, 1.89f);
        var look = Quaternion.LookRotation(focus - camera, skull.up);
        var wait = new WaitForEndOfFrame();
        var original = skull.localToWorldMatrix;
        var probe = new MaterialPropertyBlock();
        face.GetPropertyBlock(probe);
        var capture = new Texture2D[4];
        for (int j = -1; j < 4; j++)
        {
            yield return null;
            cam.transform.SetPositionAndRotation(camera, look);
            cam.fieldOfView = 42;
            if (j <= 1)
                face.SetPropertyBlock(natural);
            else
            {
                var current = form;
                current.w = 0;
                probe.SetVector("_Expression", current);
                var blink = eye;
                blink.z = j == 3 ? 1 : 0;
                probe.SetVector("_Pupil", blink);
                face.SetPropertyBlock(probe);
            }
            yield return wait;
            if (j >= 0)
                capture[j] = ScreenCapture.CaptureScreenshotAsTexture();
        }
        face.SetPropertyBlock(savedBlock);
        int baseline = ChangedPixels(capture[0], capture[1]);
        int snarl = ChangedPixels(capture[1], capture[2]);
        int shut = ChangedPixels(capture[2], capture[3]);
        tests["snarl_" + level] =
            original == skull.localToWorldMatrix
            && snarl > baseline + Screen.width * Screen.height / 550;
        tests["blink_" + level] = shut > baseline + Screen.width * Screen.height / 4800;
        Debug.Log(
            $"HUNT_FACE {level} tension={form.w} eyelid={eye.z} noise={baseline} snarl={snarl} blink={shut}"
        );
        string[] names = { "control", "portrait", "relaxed", "blink" };
        for (int i = 0; i < capture.Length; i++)
        {
            if (i != 0)
                File.WriteAllBytes(
                    Path.Combine(EvidenceDir(), names[i] + "-" + level + ".jpg"),
                    capture[i].EncodeToJPG(96)
                );
            Destroy(capture[i]);
        }
    }
}
