using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Diagnostic recording uses the real planner, physics, charged-action and damage paths.
// It only stages the initial encounter and camera. No moves or outcomes are prescribed to the NPC.
public sealed partial class DefenseGame
{
    bool mindFlightHold;

    string Projection(Vector3 p)
    {
        var v = cam.WorldToViewportPoint(p);
        return FormattableString.Invariant(
            $"{v.x * Screen.width:F2},{(1 - v.y) * Screen.height:F2}"
        );
    }

    IEnumerator MindCapture()
    {
        yield return new WaitForSecondsRealtime(0.55f);
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        var checks = new Dictionary<string, bool>();
        BeginFieldFilm();
        atlasCard = civilFilmCamera = false;
        mindFlightHold = true;
        NewCampaign(1, 0, true);
        expedition.ResetCrew();
        ResetRover();
        surface.Sync();
        var up = new Vector3(0, 0.644f, -0.765f).normalized;
        var home = ports[0];
        player = Make(home.global - OriginGlobal + up * (home.radius * 1.85f), Vector3.zero);
        shipRotation = desiredRotation = Quaternion.identity;
        FloatingOrigin();
        Stream(true);
        expedition.Status(player);
        landingAssist = cruising = cruiseBraking = false;
        playerAction = Vector3.zero;
        var start = Pos(player) + Vector3.right * 15;
        var actor = agents[1];
        foreach (var a in agents)
        {
            a.root.gameObject.SetActive(a == actor);
            a.trail.enabled = false;
            a.status = a == actor ? 0 : 2;
            a.respawn = 100;
        }
        actor.state = Make(start, new Vector3(3.2f, 3.95f, 0.17f));
        actor.attacker = false;
        actor.root.position = start;
        rocket.position = Pos(player);
        rocket.gameObject.SetActive(false);
        CameraTick(shipRotation, 0);
        cam.fieldOfView = 48;
        var eye = start + new Vector3(2.56f, 1.05f, -8.27f);
        cam.transform.SetPositionAndRotation(
            eye,
            Quaternion.LookRotation(new Vector3(0, -0.012f, 1), Vector3.up)
        );
        ResizeRayPlane();
        var original = Plan(actor, 1);
        var comparison = new Opponent
        {
            state = actor.state,
            action = original,
            attacker = actor.attacker,
        };
        var routes = new Vector3[candidates.Length, 32];
        var before = risk.updates;
        float previous = risk.change;
        checks["outside_atmosphere"] = !expedition.InAtmosphere(start);
        Fire(start + new Vector3(11.65f, 4.33f, 0), new Vector3(-8.6f, 0, 0));
        var pulse = shots[shots.Count - 1];
        var first = Plan(actor, 1, routes);
        int choice = Array.FindIndex(candidates, c => (c * 5 - first).sqrMagnitude < 0.001f);
        int priorChoice = Array.FindIndex(
            candidates,
            c => (c * 5 - original).sqrMagnitude < 0.001f
        );
        actor.action = first;
        checks["responded_to_danger"] = first != original;
        Debug.Log(
            $"MIND_PLAN {start} calm={original} threat={first} row={choice} samples={prior.warmSamples}"
        );
        string ProjectPath(Vector3 p) =>
            FormattableString.Invariant($"{Projection(p)},{cam.WorldToViewportPoint(p).z:F4}");
        using (var log = new StreamWriter(Path.Combine(EvidenceDir(), "paths.csv")))
        {
            log.WriteLine("path,point,chosen,unopposed,x,y,depth");
            for (int i = 0; i < candidates.Length; i++)
            {
                log.WriteLine($"{i},0,{i == choice},{i == priorChoice},{ProjectPath(start)}");
                for (int j = 0; j < 32; j++)
                    log.WriteLine(
                        $"{i},{j + 1},{i == choice},{i == priorChoice},{ProjectPath(routes[i, j])}"
                    );
            }
        }
        checks["routes_logged"] =
            choice >= 0 && priorChoice >= 0 && choice != priorChoice && candidates.Length == 15;
        var minActual = 1000f;
        var minCalm = 1000f;
        using (var log = new StreamWriter(Path.Combine(EvidenceDir(), "orion.csv")))
        {
            log.WriteLine("frame,step,x,y,pulseX,pulseY,refX,refY,updates,delta,nearest,unopposed");
            for (int i = 0; i < 173; i++)
            {
                if (i > 0)
                {
                    if ((i - 1) % 35 == 0)
                    {
                        actor.action = Plan(actor, 1);
                        comparison.action = Plan(comparison, 1, ignoreEncounters: true);
                    }
                    PhysicsTick(0.01f);
                    Step(ref comparison.state, comparison.action, 0.01f);
                    minActual = Mathf.Min(
                        minActual,
                        Vector3.Distance(Pos(pulse.state), Pos(actor.state))
                    );
                    minCalm = Mathf.Min(
                        minCalm,
                        Vector3.Distance(Pos(pulse.state), Pos(comparison.state))
                    );
                }
                pulse.root.transform.position = Pos(pulse.state);
                pulse.root.transform.rotation = Quaternion.LookRotation(Vel(pulse.state));
                pulse.points.Add(Pos(pulse.state));
                if (pulse.points.Count > 24)
                    pulse.points.RemoveAt(0);
                UpdateTrail(pulse.trail, pulse.points, shotTrailBuffer);
                actor.root.position = Pos(actor.state);
                actor.root.rotation = Quaternion.Slerp(
                    actor.root.rotation,
                    Quaternion.Euler(0, -32, -11 + actor.action.y * 4),
                    i == 0 ? 1 : 0.11f
                );
                PoseOrion(actor, 0.01f);
                cam.transform.position = eye + new Vector3(i * 0.012f, i * 0.009f, 0);
                ResizeRayPlane();
                StepFlightPresentation(0.01f);
                yield return null;
                yield return atlasEnd;
                log.WriteLine(
                    FormattableString.Invariant(
                        $"{atlasFrame},{i},{Projection(Pos(actor.state))},{Projection(Pos(pulse.state))},{Projection(Pos(comparison.state))},{risk.updates - before},{risk.change - previous:F7},{minActual:F4},{minCalm:F4}"
                    )
                );
                CaptureFieldFrame();
            }
        }
        checks["orion_escaped"] = actor.status == 0 && minActual > minCalm + 0.1f;
        checks["online_risk_update"] = risk.updates > before && risk.change > previous;
        Debug.Log(
            $"MIND_NEAR actual={minActual} reference={minCalm} updates={risk.updates - before} weightDelta={risk.change - previous}"
        );
        mindFlightHold = false;
        StartTrial(1);
        var t = rift;
        t.clean = true;
        surface.PrepareHunt();
        var beast = surface.Spawn(2, t.center + t.forward * 7);
        t.mark = beast;
        beast.view.root.rotation = Quaternion.LookRotation(-t.forward, t.up);
        beast.cooldown = beast.nextOmen = 45;
        Acquire(t, false);
        TrialCamera(t, 0, true);
        var firstHp = beast.hp;
        using (var log = new StreamWriter(Path.Combine(EvidenceDir(), "fight.csv")))
        {
            log.WriteLine(
                "frame,pass,tick,hp,side,samples,predicted,observed,offset,steps,missed,px,py,bx,by"
            );
            for (int j = 0; j < 5; j++)
            {
                int charge = j == 4 ? 32 : 23;
                var hp = beast.hp;
                var count = beast.anticipation?.Dodges ?? 0;
                for (int i = -6; i < charge + 14; i++)
                {
                    var state = new GamepadState();
                    if (i >= -4 && i < charge)
                    {
                        state.leftStick = new Vector2(j == 3 ? -0.69f : 0.69f, 0);
                        if (i >= 0)
                            state.rightTrigger = 1;
                    }
                    InputSystem.QueueStateEvent(pad, state);
                    yield return null;
                    yield return atlasEnd;
                    var h = beast.anticipation;
                    log.WriteLine(
                        FormattableString.Invariant(
                            $"{atlasFrame},{j + 1},{i},{beast.hp:F2},{h?.Side ?? 0},{h?.Samples ?? 0},{h?.Prediction ?? 0:F4},{h?.Observed ?? 0:F4},{h?.Offset ?? 0:F3},{h?.Dodges ?? 0},{h?.Missed ?? false},{Projection(PilotPoint)},{Projection(surface.Thorax(beast))}"
                        )
                    );
                    CaptureFieldFrame();
                }
                var m = beast.anticipation;
                Debug.Log(
                    $"MIND_TRIAL {j + 1} hp={beast.hp} side={m?.Side} samples={m?.Samples} prediction={m?.Prediction} outcome={m?.Observed} moves={m?.Dodges} offset={m?.Offset} missed={m?.Missed}"
                );
                checks["pass_" + (j + 1)] =
                    m != null
                    && (
                        j == 2
                            ? m.Missed && m.Dodges > count && beast.hp == hp
                            : !m.Missed
                                && beast.hp < hp
                                && (j == 4 ? m.Dodges > count : m.Dodges == count)
                    );
            }
        }
        checks["survives_repeat"] = firstHp > beast.hp && !beast.dead;
        checks["campaign_isolation"] = !File.Exists(CampaignPath(1));
        SaveChecks("mind-checks.json", checks);
        Controls.TestDevice = null;
        InputSystem.RemoveDevice(pad);
        EndFieldFilm(!checks.ContainsValue(false));
    }
}
