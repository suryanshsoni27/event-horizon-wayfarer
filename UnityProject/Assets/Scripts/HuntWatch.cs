using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class DefenseGame
{
    // Stress the live mixed pack in realm seven. Time is simulated with
    // controller input between rendered frames. This is not an FPS profile.
    IEnumerator HuntWatch()
    {
        yield return new WaitForSecondsRealtime(.5f);
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        Time.captureDeltaTime = .05f;
        preferences.music = 0;
        preferences.quality = 2;
        ApplyPreferences();
        bool quick = Array.IndexOf(Environment.GetCommandLineArgs(), "--watch-short") >= 0;
        float duration = quick ? 32 : 600;
        var results = new Dictionary<string, bool>();
        StartTrial(realm: 7);
        var t = rift;
        var boss = t.mark;
        boss.hp = boss.maxHp * .54f;
        invulnerable = duration + 10;
        PadFeed(pad, default, .05f);
        int samples = 0,
            framed = 0,
            group = 0,
            edge = 0,
            probes = 0,
            buried = 0,
            offFloor = 0;
        float worst = 0,
            maxRange = 0;
        bool valid = true,
            bound = true;
        int passes = 0;
        while (t.age < duration && !t.finished && passes < duration * 21)
        {
            var toCenter = Vector3.ProjectOnPlane(t.center - PilotPoint, t.up);
            float d = toCenter.magnitude;
            maxRange = Mathf.Max(maxRange, d);
            var normal = toCenter.normalized;
            var tangent = Vector3.Cross(t.up, normal);
            var phase = t.age % 28;
            var motion =
                phase < 4 ? -normal
                : phase < 13 ? tangent
                : phase < 16 ? normal
                : phase < 22 ? -tangent
                : (normal * .51f + tangent).normalized;
            var input = new GamepadState
            {
                leftStick = new Vector2(
                    Vector3.Dot(motion, Vector3.Cross(t.up, t.look)),
                    Vector3.Dot(motion, t.look)
                ),
            };
            if (++passes % 10 != 0)
                PadFeed(pad, input, .05f);
            else
            {
                InputSystem.QueueStateEvent(pad, input);
                yield return null;
                yield return atlasEnd;
                if (passes % 1200 == 0)
                    Debug.Log(
                        $"WATCH_SAMPLE elapsed={t.age:F2} max_range={maxRange:F2} releases={boss.cast.releases} framed={framed}/{samples}"
                    );
            }
            if (passes % 4 != 0)
                continue;
            samples++;
            if (surface.LiveCount >= 5)
                group++;
            if (d > 19)
                edge++;
            var boot = cam.WorldToViewportPoint(PilotPoint - t.up * 1.03f);
            var helmet = cam.WorldToViewportPoint(PilotPoint + t.up * .94f);
            if (
                boot.z > 0
                && helmet.z > 0
                && boot.x > .02f
                && boot.x < .98f
                && boot.y >= 0
                && helmet.y <= 1
            )
                framed++;
            valid &=
                VoyagerState.Finite(boot.sqrMagnitude) && VoyagerState.Finite(d) && !t.finished;
            foreach (var actor in surface.Current.foes)
            {
                var view = actor.view;
                if (actor.dead || view?.skin == null)
                    continue;
                valid &= VoyagerState.Finite(actor.local.sqrMagnitude);
                for (int j = 0; j < view.feet.Count; j++)
                {
                    if (!view.planted[j])
                        continue;
                    for (int side = 0; side < 3; side++)
                    {
                        bound &= view.skin.rig.toes[3 * j + side].sqrMagnitude > .00001f;
                        float h = basin.HeightAboveFloor(view.DigitPoint(j, side));
                        worst = Mathf.Min(worst, h);
                        if (h < -.06f)
                            buried++;
                        if (h > .22f)
                            offFloor++;
                        probes++;
                    }
                }
            }
        }
        results["duration"] = t.age >= duration;
        results["pack"] = samples > 0 && group == samples;
        results["bounds"] = edge > 0 && maxRange < 24;
        results["finite"] = valid;
        results["contacts"] = bound && probes > 1000;
        results["clearance"] = probes > 0 && buried < probes * .01f;
        results["frame"] = framed >= samples * .98f;
        results["surviving_casts"] = boss.cast.releases >= (quick ? 2 : 30);
        Debug.Log(
            $"HUNT_WATCH seconds={t.age:F2} passes={passes} samples={samples} framed={framed} group={group} edge={edge} radius={maxRange:F3} probes={probes} buried={buried} raised={offFloor} min={worst:F3} releases={boss.cast.releases}"
        );
        LeaveTrial();
        Time.captureDeltaTime = 0;
        Controls.TestDevice = null;
        InputSystem.RemoveDevice(pad);
        SaveChecks("watch-checks.json", results);
        Application.Quit(results.ContainsValue(false) ? 1 : 0);
    }
}
