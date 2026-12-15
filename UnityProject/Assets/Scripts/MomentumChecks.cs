using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

internal sealed partial class RiftBasin
{
    internal Vector3 ProbeStand(int index) => root.transform.TransformPoint(anchors[index]);
}

public sealed partial class DefenseGame
{
    SurfaceOperations.Foe LineUp(int stage, int stand, float approach)
    {
        StartTrial(stage);
        var t = rift;
        var rock = basin.ProbeStand(stand);
        var lane = PlanetExpedition.SurfaceTangent(t.up, rock - t.center);
        var foe = surface.Current.foes.Find(f => f.kind == 0);
        foreach (var f in surface.Current.foes)
        {
            // A repeatable starting line. Keep the other actors off this lane.
            f.stun = f == foe ? 1.28f : 4;
            var at = f == foe ? rock - lane * 4.4f : t.center - lane * 15;
            f.local = surface.GroundPoint(at, 1.15f) - surface.Planet.body.P;
            f.velocity = Vector3.zero;
            f.view.root.rotation = Quaternion.LookRotation(-lane, t.up);
        }
        expedition.ResolveStructure(
            surface.GroundPoint(surface.World(foe) - lane * approach, 1.15f)
        );
        expedition.TrialImpulse(Vector3.zero);
        t.mark = foe;
        t.look = lane;
        TrialCamera(t, .02f, true);
        return foe;
    }

    IEnumerator MomentumChecks()
    {
        yield return new WaitForSecondsRealtime(.46f);
        var checks = new Dictionary<string, bool>();
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        preferences.music = 0;
        preferences.quality = 2;
        ApplyPreferences();
        Time.captureDeltaTime = 1f / AtlasRate;
        bool film = Array.IndexOf(Environment.GetCommandLineArgs(), "--momentum-film") >= 0;
        if (film)
            BeginFieldFilm();
        atlasCard = false;
        for (int stage = 0; stage < 3; stage++)
        {
            var foe = LineUp(stage, 0, 3.85f);
            var t = rift;
            var s = t.swing;
            var start = surface.World(foe);
            var hp = foe.hp;
            int broken = basin.Broken;
            bool clean = true;
            float travel = 0,
                closest = 100f;
            int first = -1;
            for (int i = 0; i < 72; i++)
            {
                InputSystem.QueueStateEvent(
                    pad,
                    i == 10 || i == 15 || i == 23 ? Press(GamepadButton.West) : default
                );
                yield return null;
                yield return atlasEnd;
                if (s.landed == 0)
                    clean &= foe.hp == hp;
                else if (first < 0)
                    first = i;
                travel = Mathf.Max(travel, Vector3.Distance(surface.World(foe), start));
                var gap = Vector3
                    .ProjectOnPlane(basin.ProbeStand(0) - surface.World(foe), t.up)
                    .magnitude;
                closest = Mathf.Min(closest, gap);
                if (i == 31 || i == 36 || i == 42)
                    Debug.Log(
                        $"SKID tick={i} gap={gap:F2} speed={foe.velocity.magnitude:F2} skid={foe.skid:F2} travel={travel:F2}"
                    );
                if (film)
                    CaptureFieldFrame();
                else if (i == 13 || i == 30 || i == 36 || i == 43)
                {
                    var image = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(
                        Path.Combine(EvidenceDir(), $"arc{stage}-{i}.jpg"),
                        image.EncodeToJPG(91)
                    );
                    Destroy(image);
                }
            }
            checks["contact_" + stage] =
                clean && first >= 13 && first <= 14 && s.landed == 3 && s.misses == 0;
            checks["queue_" + stage] = s.buffered == 2 && t.combo == 3;
            checks["transfer_" + stage] = travel > 2 && s.crashes == 1 && basin.Broken > broken;
            Debug.Log(
                $"MOMENTUM stage={stage} contact={first} hp={hp}->{foe.hp} landed={s.landed} queued={s.buffered} misses={s.misses} travel={travel:F3} closest={closest:F3} broken={basin.Broken - broken} crashes={s.crashes}"
            );
        }
        if (film)
        {
            atlasAudio.Dispose();
            Debug.Log($"MOMENTUM_FRAMES {atlasFrame}");
        }

        foreach (int fps in new[] { 15, 30, 60, 120 })
        {
            var foe = LineUp(0, 0, 4);
            float dt = 1f / fps;
            PadFeed(pad, default, dt);
            float hp = foe.hp;
            PadFeed(pad, Press(GamepadButton.West), dt);
            var s = rift.swing;
            bool armed = s.Active && foe.hp == hp;
            for (int j = 0; j < fps / 2; j++)
                PadFeed(pad, default, dt);
            checks["cadence_" + fps] =
                armed
                && s.landed == 1
                && hp - foe.hp == 22
                && s.lastContact >= .115f
                && s.lastContact < .1151f + dt;
        }
        var victim = LineUp(0, 0, 4);
        float before = victim.hp;
        PadFeed(pad, default, .02f);
        PadFeed(pad, Press(GamepadButton.West), .02f);
        victim.local += rift.look * 10;
        for (int i = 0; i < 18; i++)
            PadFeed(pad, default, .02f);
        checks["whiff"] = victim.hp == before && rift.swing.misses == 1 && rift.swing.landed == 0;
        victim.local -= rift.look * 10;
        PadFeed(pad, Press(GamepadButton.West), .02f);
        bool started = rift.swing.Active;
        PadFeed(pad, Press(GamepadButton.East), .02f);
        for (int i = 0; i < 18; i++)
            PadFeed(pad, default, .02f);
        checks["guard_cancel"] =
            started && !rift.swing.Active && victim.hp == before && rift.guard > 0;

        var second = LineUp(0, 0, 4);
        PadFeed(pad, default, .02f);
        float untouched = second.hp;
        PadFeed(pad, Press(GamepadButton.West), .02f);
        PadFeed(pad, Press(GamepadButton.RightStick), .02f);
        for (int i = 0; i < 15; i++)
            PadFeed(pad, default, .02f);
        checks["retarget_cancel"] =
            rift.mark != second
            && second.hp == untouched
            && rift.swing.landed == 0
            && !rift.swing.Active;
        var inward = rift.forward * RiftBasin.Radius;
        var across = Vector3.Cross(rift.up, rift.forward);
        checks["rim_strafe"] =
            (RiftBasin.FollowRim(inward, across) - across).sqrMagnitude < .00001f
            && RiftBasin.FollowRim(inward, -rift.forward).sqrMagnitude < .00001f;
        for (int i = 0; i < 6; i++)
        {
            StartTrial(i % 3, i < 3 ? 0 : i - 2);
            invulnerable = 99;
            var giant =
                i < 3
                    ? surface.Spawn(2, rift.center + rift.forward * 10)
                    : surface.Current.foes.Find(f => f.dragon != null);
            if (giant == null)
            {
                checks["encounter_" + i] = false;
                continue;
            }
            surface.ProbeSweep(giant, rift.up, -rift.forward, checks);
            yield return null;
        }
        LeaveTrial();
        Time.captureDeltaTime = 0;
        Controls.TestDevice = null;
        InputSystem.RemoveDevice(pad);
        SaveChecks("momentum-checks.json", checks);
        Application.Quit(checks.ContainsValue(false) ? 1 : 0);
    }
}

public sealed partial class SurfaceOperations
{
    internal void ProbeSweep(Foe f, Vector3 up, Vector3 heading, Dictionary<string, bool> tests)
    {
        var start = ground.Focus;
        var across = Vector3.Cross(up, heading);
        var cast = f.cast;
        string key = cast.move.ToString();
        bool timed = true,
            frozen = true,
            learns = true;
        for (int round = 0; round < 4; round++)
        {
            ground.ResolveStructure(start);
            CommitHunt(f, start, heading, up);
            learns &= round == 2 ? cast.read.Lead > 2.5f : cast.read.Lead == 0;
            var first = cast.points[0];
            if (round < 3)
                ground.ResolveStructure(
                    GroundPoint(start + across * (round == 2 ? -11 : 11), 1.15f)
                );
            else
                ground.ResolveStructure(GroundPoint(Planet.body.P + first, 1.15f));
            ReleaseHunt(f, up);
            timed &= cast.fired == 1;
            for (int step = 1; step <= 35; step++)
            {
                if (round == 3 && cast.Travelling)
                    ground.ResolveStructure(
                        GroundPoint(Planet.body.P + cast.points[cast.fired], 1.15f)
                    );
                cast.releaseAge = step * .01f;
                AdvanceSweep(f, up);
                frozen &= cast.points[0] == first;
                timed &= cast.fired == cast.count || cast.releaseAge < cast.Interval * cast.fired;
            }
            timed &= cast.fired == cast.count && cast.hits == (round == 3 ? 1 : 0);
        }
        tests["sweep_" + key] = timed;
        tests["commit_" + key] = frozen && learns;
        ground.ResolveStructure(start);
        CommitHunt(f, start, heading, up);
        ground.ResolveStructure(GroundPoint(start + across * 11, 1.15f));
        ReleaseHunt(f, up);
        int countAtCancel = cast.fired;
        cast.Cancel();
        ground.ResolveStructure(start);
        AdvanceSweep(f, up);
        tests["cancel_" + key] = countAtCancel == 1 && !cast.Travelling && cast.hits == 1;
        ground.ResolveStructure(start);
    }
}
