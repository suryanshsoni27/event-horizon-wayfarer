using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Opt-in only. Follow each live encounter from a second angle while its AI and
// animation run normally. The foreground and other actors remain in the scene.
public sealed partial class DefenseGame
{
    IEnumerator InspectBodies()
    {
        yield return new WaitForSecondsRealtime(.55f);
        bool film = Array.IndexOf(Environment.GetCommandLineArgs(), "--body-film") >= 0;
        var checks = new Dictionary<string, bool>();
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        Time.captureDeltaTime = 1f / AtlasRate;
        preferences.quality = 2;
        preferences.music = 0;
        ApplyPreferences();
        var folder = Path.Combine(EvidenceDir(), "bodies");
        Directory.CreateDirectory(folder);
        int sequence = 0;
        bool clean = true;
        void Log(string msg, string trace, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert)
                clean = false;
        }
        Application.logMessageReceived += Log;
        for (int stage = 0; stage < 12; stage++)
        {
            int region = stage / 4,
                kind = Math.Min(stage % 4, 2);
            bool sky = stage % 4 == 3;
            string label = (3 * region + kind) + (sky ? "d" : "");
            StartTrial(region, sky ? region + 1 : 0);
            var t = rift;
            t.clean = true;
            SurfaceOperations.Foe actor = null;
            for (int j = 0; j < 1400 && !t.finished; j++)
            {
                if (kind == 2 && t.Locked && t.mark.cast?.armed == true)
                {
                    actor = t.mark;
                    break;
                }
                if (kind < 2 && j == 5)
                {
                    actor = surface.Current.foes.Find(x => x.kind == kind && !x.dead);
                    break;
                }
                PadFeed(pad, sky || kind < 2 ? default : DemoCommand(t, j), 1f / AtlasRate);
            }
            var view = actor?.view;
            checks["actor_" + label] = view?.skin != null && view.species.Id == 3 * region + kind;
            if (view?.skin == null)
                continue;
            var rig = view.skin.rig;
            int frames = kind == 2 ? 60 : 36;
            float size = surface.HuntSize(actor);
            var origin = view.root;
            var up = t.up;
            var forward = Vector3.ProjectOnPlane(origin.forward, up).normalized;
            CheckFit();
            bool valid = true;
            float maxSlide = 0,
                maxMotion = 0;
            for (int i = 0; i < frames && !t.finished; i++)
            {
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return null;
                if (actor.dead || !origin)
                {
                    valid = false;
                    break;
                }
                float u = i / (float)(frames - 1);
                float angle =
                    Mathf.Lerp(1.37f, .46f, Mathf.SmoothStep(0, 1, u))
                    * (kind == 1 || region == 1 || (sky && region == 0) ? -1 : 1);
                // Track the scorpion along its tail side, clear of the pack behind it.
                if (region == 1 && kind == 0)
                    angle = Mathf.Lerp(-1.82f, -1.17f, Mathf.SmoothStep(0, 1, u));
                Vector3 side = Vector3.Cross(up, forward);
                Vector3 outward = forward * Mathf.Cos(angle) + side * Mathf.Sin(angle);
                float radius =
                    sky && region == 2 ? Mathf.Lerp(6.47f, 5.47f, u)
                    : sky ? Mathf.Lerp(7.81f, 6.97f, u)
                    : kind == 2 && region == 0 ? Mathf.Lerp(4.81f, 4.24f, u)
                    : kind == 2 ? Mathf.Lerp(5.76f, 5.27f, u)
                    : 5.08f;
                Vector3 center = origin.position + forward * size * (sky ? .19f : .094f);
                float altitude = sky ? Mathf.Lerp(1.26f, .4f, u) : Mathf.Lerp(1.53f, .41f, u);
                if (sky)
                    center += up * size * .20f;
                else if (kind == 2)
                    center += up * size * (.22f * Mathf.Sin(Mathf.PI * u));
                Vector3 eye = center + (outward * radius + up * altitude) * size;
                Vector3 floor = surface.GroundPoint(eye, .52f);
                if (Vector3.Dot(floor - eye, up) > 0)
                    eye = floor;
                cam.transform.SetPositionAndRotation(
                    eye,
                    Quaternion.LookRotation(center - eye, up)
                );
                cam.fieldOfView =
                    sky && region == 2 ? 63
                    : sky ? 54
                    : kind == 2 && region == 0 ? 58
                    : kind == 2 ? 50
                    : 47;
                view.SelectDetail(eye, 1);
                yield return atlasEnd;
                if (film || i == 2 || i == frames / 2 || i == frames - 2)
                {
                    var shot = ScreenCapture.CaptureScreenshotAsTexture();
                    var jpeg = shot.EncodeToJPG(94);
                    if (film)
                        File.WriteAllBytes(
                            Path.Combine(folder, sequence.ToString("D6") + ".jpg"),
                            jpeg
                        );
                    if (i == 2 || i == frames / 2 || i == frames - 2)
                        File.WriteAllBytes(
                            Path.Combine(EvidenceDir(), $"form-{label}-{i:D2}.jpg"),
                            jpeg
                        );
                    Destroy(shot);
                }
                sequence++;
                maxMotion = Mathf.Max(view.skin.Excursion, maxMotion);
                for (int k = 0; k < view.feet.Count; k++)
                {
                    var limb = rig.limbs[k];
                    float a =
                        Vector3.Distance(view.hips[k].position, view.knees[k].position) / size;
                    float b =
                        Vector3.Distance(view.knees[k].position, view.feet[k].position) / size;
                    valid &= Mathf.Abs(a - limb.upper) < .002f && Mathf.Abs(b - limb.lower) < .002f;
                    if (view.planted[k] && !actor.dead)
                        maxSlide = Mathf.Max(
                            maxSlide,
                            Vector3.Distance(view.feet[k].position, view.plants[k]) / size
                        );
                }
            }
            checks["bone_lengths_" + label] = valid;
            checks["contact_" + label] = maxSlide < .006f;
            if (kind == 2)
                checks["attack_motion_" + label] = maxMotion > .021f;
            Debug.Log(
                $"BODY_INSPECT {label} motion={maxMotion} contact_error={maxSlide} skeleton={rig.pivot.Length} valid={valid}"
            );

            if (kind < 2)
            {
                var saved = Time.timeScale;
                Time.timeScale = 0;
                yield return StudyPortrait(view, 6 + 2 * region + kind, checks);
                Time.timeScale = saved;
            }

            void CheckFit()
            {
                var mesh = view.skin.surface.GetComponent<MeshFilter>();
                view.SelectDetail(origin.position + forward * size * 90, 1);
                bool far = mesh.sharedMesh == rig.shapes[1] && rig.connected[1] > 1500;
                view.SelectDetail(origin.position, 1);
                checks["assembly_" + label] =
                    rig.clip != null
                    && rig.contact > 0
                    && rig.limbs.Length == view.feet.Count
                    && far
                    && mesh.sharedMesh == rig.shapes[0]
                    && rig.connected[0] > 6000;
            }
        }
        Application.logMessageReceived -= Log;
        checks["all_frames"] = sequence == 576;
        checks["no_errors"] = clean;
        Controls.TestDevice = null;
        InputSystem.RemoveDevice(pad);
        SaveChecks("body-checks.json", checks);
        Application.Quit(checks.ContainsValue(false) ? 1 : 0);
    }
}
