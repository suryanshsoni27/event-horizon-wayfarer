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
        var rest = new Vector4[33];
        for (int i = 0; i < rest.Length; i++)
            rest[i].w = 1;
        var zero = new Vector4[33];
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
            var still = new Texture2D[3];
            float savedTime = Time.timeScale;
            Time.timeScale = 0;
            // Two identical control frames measure any temporal rendering noise.
            for (int j = -1; j < 3; j++)
            {
                yield return null;
                cam.transform.SetPositionAndRotation(eye, look);
                cam.fieldOfView = 47;
                skin.surface.SetPropertyBlock(j == 2 ? neutral : original);
                yield return wait;
                if (j >= 0)
                    still[j] = ScreenCapture.CaptureScreenshotAsTexture();
            }
            skin.surface.SetPropertyBlock(original);
            Time.timeScale = savedTime;
            int noise = ChangedPixels(still[0], still[1]),
                change = ChangedPixels(still[1], still[2]);
            tests["pixels_" + level] =
                change > noise + Screen.width * Screen.height / 300
                && matrix == q.localToWorldMatrix;
            File.WriteAllBytes(
                Path.Combine(EvidenceDir(), "shoulder-" + level + ".jpg"),
                still[1].EncodeToJPG(96)
            );
            Debug.Log(
                $"HUNT_SKIN {level} move={actor.cast.move} bones={skin.rig.pivot.Length} continuous={skin.rig.connected[0]} noise={noise} changed={change} stable={matrix == q.localToWorldMatrix}"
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
}
