using System.Collections.Generic;
using UnityEngine;

public sealed partial class DefenseGame
{
    void AddStormbreakRuleChecks(Dictionary<string, bool> checks)
    {
        const float dt = 0.05f;
        var planet = new PlanetExpedition.Planet
        {
            key = "HOME",
            body = new PlanetExpedition.Body { radius = 6000, seed = 1004 },
        };
        var course = new StormbreakCourse(planet);
        var run = new StormbreakRun();
        checks["older_campaign_defaults_to_available_rescue"] =
            run.Validate() && run.phase == StormbreakRun.Phase.Idle;
        run.Begin();
        var g = course.Beacon(0);
        var n = course.GateForward(0);
        var rim = Vector3.Cross(g.normalized, n).normalized * (StormbreakCourse.GateRadius(0) + 3);
        checks["gate_requires_order_direction_opening_and_real_motion"] =
            !course.Crossed(0, g + n, g - n, -n * 40, dt)
            && !course.Crossed(0, g - n + rim, g + n + rim, n * 40, dt)
            && !course.Crossed(0, g - n * 100, g + n * 100, n * 40, dt)
            && !course.Crossed(0, g, g, Vector3.zero, dt)
            && run.Advance(course, dt, course.Beacon(1) - n, course.Beacon(1) + n, n * 40, true)
                == StormbreakRun.Event.None;
        run.Advance(course, 0, g - n, g + n, n * 40, true);
        checks["zero_simulation_time_freezes_the_run"] = run.elapsed == dt && run.gate == 0;
        run.Advance(course, dt, g - n, g + n, n * 40, false);
        checks["landing_or_rover_cannot_clear_a_flight_beacon"] = run.gate == 0;
        for (int i = 0; i < StormbreakRun.GateCount; i++)
        {
            g = course.Beacon(i);
            n = course.GateForward(i);
            run.Advance(course, dt, g - n, g + n, n * 40, true);
        }
        checks["three_swept_gates_unlock_rendezvous"] =
            run.phase == StormbreakRun.Phase.Rendezvous && run.gate == 3 && run.Validate();
        for (int i = 0; i < 32; i++)
        {
            var f = course.Contact(run.elapsed + dt);
            run.Advance(course, dt, f.dock, f.dock, f.velocity + f.forward * 25, true);
        }
        checks["fast_flyby_cannot_transfer_shield_power"] = run.link == 0;
        for (int i = 0; i < 28; i++)
            MatchCoupler(ref run, course, dt);
        float partial = run.link;
        var checkpoint = JsonUtility.FromJson<StormbreakRun>(JsonUtility.ToJson(run));
        checks["rendezvous_checkpoint_restores_clock_and_partial_transfer"] =
            checkpoint.Validate()
            && Mathf.Approximately(checkpoint.link, partial)
            && Mathf.Approximately(checkpoint.elapsed, run.elapsed);
        var leaving = course.Contact(run.elapsed);
        run.Advance(
            course,
            dt,
            leaving.dock,
            leaving.dock + leaving.up * 50,
            leaving.velocity,
            true
        );
        checks["separating_from_coupler_reduces_transfer"] = run.link > 0 && run.link < partial;
        for (int i = 0; i < 85 && run.phase == StormbreakRun.Phase.Rendezvous; i++)
            MatchCoupler(ref run, course, dt);
        var pickup = course.Contact(run.pickupClock);
        var initial = course.Convoy(run.pickupClock, run.escort, run.convoySpeed);
        checks["escort_starts_at_the_actual_moving_shuttle"] =
            run.phase == StormbreakRun.Phase.Escort
            && Vector3.Distance(initial.position, pickup.position) < 0.02f
            && Vector3.Dot(initial.forward, pickup.forward) > 0.999f;
        checks["escort_clearance_over_native_terrain"] = StormbreakClearance(planet);
        planet.body = new PlanetExpedition.Body { radius = 6000, seed = 4 };
        checks["old_terrain_variant_keeps_safe_flight_corridor"] = StormbreakClearance(planet);
        var stranded = run;
        for (int i = 0; i < 80; i++)
            stranded.Advance(course, dt, course.Launch, course.Launch, Vector3.zero, true);
        var recovering = stranded;
        float battered = recovering.integrity,
            disconnected = recovering.exposure;
        for (int i = 0; i < 30; i++)
            FlyFormation(ref recovering, course, dt);
        checks["formation_restores_shield_and_reduces_exposure"] =
            battered < 1 && recovering.integrity > battered && recovering.exposure < disconnected;
        for (int i = 0; i < 1500 && stranded.IsLive; i++)
            stranded.Advance(course, dt, course.Launch, course.Launch, Vector3.zero, true);
        checks["abandoned_shuttle_loses_signal_without_awarding_rescue"] =
            stranded.phase == StormbreakRun.Phase.Failed
            && stranded.failure == StormbreakRun.Failure.SignalLost
            && stranded.victories == 0
            && stranded.Validate();
        var timer = run;
        timer.elapsed = StormbreakRun.TimeLimit - dt / 2;
        timer.Advance(course, dt, course.Launch, course.Launch, Vector3.zero, true);
        checks["closing_weather_window_causes_recoverable_failure"] =
            timer.failure == StormbreakRun.Failure.TimeExpired && timer.Validate();
        timer.Begin();
        checks["retry_rearms_corridor_and_shuttle"] =
            timer.phase == StormbreakRun.Phase.Corridor
            && timer.gate == 0
            && timer.integrity == 1
            && timer.elapsed == 0
            && timer.Validate();
        var peak = run;
        peak.escort = 0.74f;
        checks["second_squall_physically_tightens_relay_range"] =
            StormbreakRun.FormationRadius(peak.StormStrength())
            < StormbreakRun.FormationRadius(run.StormStrength()) - 12;
        int payouts = 0;
        for (int i = 0; i < 2400 && run.IsLive; i++)
            if (
                FlyFormation(ref run, course, dt) == StormbreakRun.Event.Rescued
                && run.victories == 1
            )
                payouts++;
        var final = course.Convoy(run.pickupClock, run.escort, run.convoySpeed);
        checks["escorted_six_survivors_reach_dawnport_and_earn_rank"] =
            run.phase == StormbreakRun.Phase.Success
            && run.victories == 1
            && run.lastRank > 0
            && run.bestTime > 0
            && Vector3.Distance(final.position, course.Port) < 0.01f
            && run.Validate();
        for (int i = 0; i < 15; i++)
            if (
                FlyFormation(ref run, course, dt) == StormbreakRun.Event.Rescued
                && run.victories == 1
            )
                payouts++;
        checks["terminal_run_cannot_emit_duplicate_completion"] =
            payouts == 1 && run.victories == 1;
        int rank = run.bestRank;
        float best = run.bestTime;
        run.StandDown();
        run.Begin();
        checks["replay_retains_best_result_and_victory_count"] =
            run.victories == 1
            && run.bestRank == rank
            && run.bestTime == best
            && run.lastRank == 0
            && run.Validate();
        var broken = run;
        broken.link = float.NaN;
        var impossible = run;
        impossible.phase = StormbreakRun.Phase.Success;
        var corrupt = run;
        corrupt.gate = 7;
        checks["invalid_and_nonfinite_rescue_saves_rejected"] =
            !broken.Validate() && !impossible.Validate() && !corrupt.Validate();
    }

    static void MatchCoupler(ref StormbreakRun run, StormbreakCourse course, float dt)
    {
        var f = course.Contact(run.elapsed + dt);
        run.Advance(course, dt, f.dock - f.velocity * dt, f.dock, f.velocity, true);
    }

    static StormbreakRun.Event FlyFormation(
        ref StormbreakRun run,
        StormbreakCourse course,
        float dt
    )
    {
        var f = course.Convoy(run.pickupClock, run.escort, run.convoySpeed);
        return run.Advance(course, dt, f.dock - f.velocity * dt, f.dock, f.velocity, true);
    }

    static bool StormbreakClearance(PlanetExpedition.Planet planet)
    {
        var course = new StormbreakCourse(planet);
        for (int direction = 0; direction < 8; direction++)
        for (int step = 0; step <= 24; step++)
        {
            var p = course.Convoy(direction * 4.5f, step / 24f, 12).position;
            float height =
                p.magnitude
                - (float)planet.body.radius
                - PlanetExpedition.Height(p.normalized, planet.body.seed, planet.body.radius);
            if (height < 29)
                return false;
        }
        return true;
    }
}
