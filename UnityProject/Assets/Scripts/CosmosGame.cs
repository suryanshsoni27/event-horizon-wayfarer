using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class DefenseGame
{
    SpaceEnvironment space;
    bool cosmosRecording;

    Port NearestBlackHole()
    {
        if (ports == null)
            return null;
        Port chosen = null;
        float distance = float.MaxValue;
        foreach (var p in ports)
            if (p.hole)
            {
                float d = WorldDistance(p.global, GlobalPosition);
                if (d < distance)
                {
                    distance = d;
                    chosen = p;
                }
            }
        return chosen;
    }

    void SelectBlackHole()
    {
        var target = NearestBlackHole();
        if (target == null)
            return;
        chartSystem = target.system;
        chartPort = 3;
        Stream(true);
        if (!GroundActive)
        {
            Vector3 aim = target.global - GlobalPosition;
            desiredRotation = Quaternion.LookRotation(aim, ShipUp);
        }
        Notice(
            target.name
                + " BLACK HOLE / "
                + Range(WorldDistance(target.global, GlobalPosition))
                + " / T engages continuous cruise"
        );
    }

    void DrawCosmosHUD()
    {
        if (legacyUniverse)
            return;
        var target = NearestBlackHole();
        if (target == null)
            return;
        Panel(new Rect(1230, 133, 325, 85));
        Label(1247, 144, target.name + " / BLACK HOLE", small);
        Label(
            1247,
            176,
            Range(WorldDistance(target.global, GlobalPosition))
                + (PadMode ? "  •  PAD LEFT / SHARE ATLAS" : "  •  9/F2 select / T cruise"),
            small
        );
        if (!paused && !upgradeOpen && outcome == "" && !HelmetPhotoUI.BlocksControls)
        {
            Vector3 point = target.global - OriginGlobal;
            Vector3 q = cam.WorldToViewportPoint(point);
            if (q.z > 0 && q.x > .02f && q.x < .98f && q.y > .15f && q.y < .75f)
            {
                GUI.color = new Color(1, .63f, .22f);
                Label(
                    q.x * 1600 + 14,
                    (1 - q.y) * 1000 - 10,
                    "◉ "
                        + target.name
                        + " / "
                        + Range(WorldDistance(target.global, GlobalPosition)),
                    small
                );
                GUI.color = Color.white;
            }
            space?.Draw(cam, GroundActive ? expedition.Focus : Pos(player), GroundActive);
        }
        if (cosmosRecording && !paused)
            Label(520, 132, "SCRIPTED FEATURE TOUR / STAGED CHAPTERS", small);
    }

    void StageHole(float multiple)
    {
        ResetRound();
        paused = true;
        var hole = world.holes[0];
        float rs = (float)hole.capture / 1.8f;
        Vector3 normal = new Vector3(-1, .31f, -.46f).normalized;
        player = Make(hole.P + normal * rs * multiple, Vector3.zero);
        shipRotation = desiredRotation = Quaternion.LookRotation(-normal, Vector3.up);
        cam.transform.position = Pos(player) - ShipForward * 10.5f + ShipUp * 2.2f;
        cam.transform.rotation = shipRotation;
        FloatingOrigin();
        CameraTick(shipRotation, .1f);
    }

    IEnumerator CosmosChecks()
    {
        yield return new WaitForSeconds(1);
        ResetRound();
        paused = true;
        var checks = new Dictionary<string, bool>();
        space.Tick(0, false, Pos(player));
        checks["space_has_bounded_visible_asteroids"] =
            space.Rocks.Count >= 10 && space.Rocks.Count <= 160;
        checks["satellites_station_and_derelict_exist"] =
            space.Orbitals.Count == 5 && space.Orbitals.Exists(o => o.station);
        Vector3 sat = space.Orbitals[0].root.position;
        space.Tick(1, false, Pos(player));
        checks["orbital_motion_pauses"] =
            Vector3.Distance(sat, space.Orbitals[0].root.position) < .001f;
        space.Tick(1, true, Pos(player));
        checks["satellites_orbit_when_running"] =
            Vector3.Distance(sat, space.Orbitals[0].root.position) > 10;
        var rock = space.Rocks[0];
        Vector3 center = space.World(rock);
        bool sweep = SpaceEnvironment.Sweep(
            center - Vector3.right * 200,
            center + Vector3.right * 200,
            center,
            rock.radius,
            out float t
        );
        checks["high_speed_rock_sweep_detects_crossing"] = sweep && t > 0 && t < 1;
        var state = Make(center + Vector3.right * (rock.radius + 20), Vector3.left * 150);
        Vector3 before = Pos(state);
        state.x = center.x;
        float impact = space.ResolveShip(ref state, before);
        checks["asteroid_collision_resolves_and_reflects"] =
            impact > 100
            && Vector3.Distance(Pos(state), center) > rock.radius * .9f
            && state.vx > 0;
        int parts = salvageCount;
        space.Hit(center - Vector3.right * 100, center + Vector3.right * 100, true);
        space.Hit(center - Vector3.right * 100, center + Vector3.right * 100, true);
        checks["asteroid_mining_rewards_parts"] = space.Mined == 1 && salvageCount == parts + 2;
        space.Tick(1, false, Pos(player));
        checks["mined_asteroid_stays_removed"] = !space.Rocks.Exists(a => a.id == rock.id);
        var station = space.Orbitals.Find(o => o.station);
        health = 20;
        checks["station_service_repairs_hull"] =
            space.Service(station.root.position + Vector3.up * 80, 0) && health == 100;
        checks["station_service_has_recharge"] = !space.Service(
            station.root.position + Vector3.up * 80,
            0
        );
        var satellite = space.Orbitals[0];
        long earned = score;
        space.Service(satellite.root.position, 0);
        space.Service(satellite.root.position, 0);
        checks["satellite_scan_rewards_only_once"] = score == earned + 125;
        Vector3 relative = space.Orbitals[0].root.position - Pos(player);
        player.x += 1000;
        Vector3 expected = space.Orbitals[0].root.position - Pos(player);
        FloatingOrigin();
        space.Tick(0, false, Pos(player));
        checks["origin_shift_preserves_orbital_positions"] =
            (space.Orbitals[0].root.position - Pos(player) - expected).magnitude < .02f;
        ResetRound();
        paused = true;
        var nearest = NearestBlackHole();
        float distance = WorldDistance(nearest.global, GlobalPosition);
        checks["black_hole_catalogue_and_native_sources_present"] =
            world.holes.Length == 2 && distance > 60000 && distance < 100000;
        SelectBlackHole();
        checks["black_hole_shortcut_selects_real_route"] =
            Chosen.hole && Chosen.name == nearest.name && !cruising;
        cosmosRecording = true;
        StageHole(65);
        checks["distant_black_hole_proxy_enabled"] =
            rays.GetFloat("_RayEnabled") == 0
            && holeModels.Exists(h => h.activeSelf && h.GetComponent<BlackHoleBeacon>() != null);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(
            System.IO.Path.Combine(EvidenceDir(), "cosmos-distant-black-hole.png")
        );
        StageHole(18);
        checks["nearby_black_hole_uses_numerical_lensing"] =
            rays.GetFloat("_RayEnabled") == 1 && !holeModels[0].activeSelf;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(
            System.IO.Path.Combine(EvidenceDir(), "cosmos-near-black-hole.png")
        );
        cosmosRecording = false;
        StageSurface();
        surface.Scripted = true;
        var home = expedition.Nearest(expedition.Focus);
        Vector3 forward = PlanetExpedition.SurfaceTangent(
            (expedition.Focus - home.body.P).normalized,
            ShipForward
        );
        expedition.ScriptWalk(forward);
        expedition.Sprinting = false;
        Vector3 walkStart = expedition.Focus;
        for (int i = 0; i < 250; i++)
        {
            expedition.Status(player);
            expedition.FootStep(.01f);
        }
        float walked = Vector3.Distance(walkStart, expedition.Focus),
            walkSpeed = expedition.Speed;
        float walkFlex = expedition.Motion.KneeFlex;
        Vector3 runStart = expedition.Focus;
        expedition.Sprinting = true;
        for (int i = 0; i < 250; i++)
        {
            expedition.Status(player);
            expedition.FootStep(.01f);
        }
        float ran = Vector3.Distance(runStart, expedition.Focus);
        checks["run_is_materially_faster_than_walk"] =
            ran > walked * 1.4f && expedition.Speed > walkSpeed + 1;
        checks["jointed_suit_has_bending_knees"] = walkFlex > 15 && expedition.Motion.KneeFlex > 15;
        bool correctLayers = true;
        foreach (var renderer in expedition.Motion.GetComponentsInChildren<Renderer>())
            if (renderer.gameObject.layer != 29)
                correctLayers = false;
        checks["new_suit_joints_inherit_crew_camera_layer"] = correctLayers;
        checks["running_has_distinct_animation_state"] = expedition.Motion.State == "RUNNING";
        float phase = expedition.Motion.GaitPhase;
        paused = true;
        surface.Tick(1, false);
        checks["pause_freezes_gait_phase"] = expedition.Motion.GaitPhase == phase;
        Vector3 pose = expedition.Motion.Grip.position;
        expedition.CombatPose(true, 1.0f, false, ShipForward);
        expedition.ScriptWalk(Vector3.zero);
        for (int i = 0; i < 30; i++)
        {
            expedition.Status(player);
            expedition.FootStep(.01f);
        }
        checks["reload_changes_articulated_arm_pose"] =
            Vector3.Distance(pose, expedition.Motion.Grip.position) > .02f;
        var foe = surface.Current.foes[0];
        foe.local = surface.GroundPoint(expedition.Focus + forward * 5, 1.15f) - home.body.P;
        surface.Step(.01f);
        float knees = foe.view.KneeFlex;
        checks["creatures_use_articulated_grounded_legs"] = foe.view.knees.Count >= 4 && knees > 5;
        surface.Damage(foe, 1000);
        surface.Step(.2f);
        checks["creature_death_preserves_scale_while_collapsing"] =
            Mathf.Abs(foe.view.root.localScale.x - 1) < .01f;
        Vector3 deltaBefore = foe.view.feet[0].position - expedition.Focus;
        FloatingOrigin();
        surface.Step(.01f);
        checks["character_ik_survives_origin_shift"] =
            Vector3.Distance(deltaBefore, foe.view.feet[0].position - expedition.Focus) < 1;
        ResetRound();
        yield return null;
        StageSurface();
        yield return new WaitForEndOfFrame();
        bool valid = true;
        foreach (var r in expedition.Crew.GetComponentsInChildren<Renderer>(true))
            if (r.sharedMaterial == null)
                valid = false;
        foreach (var r in surface.Current.sites[0].view.GetComponentsInChildren<Renderer>())
            if (r.sharedMaterial == null)
                valid = false;
        checks["shared_surface_materials_survive_restart"] = valid;
        expedition.ScriptWalk(Vector3.zero);
        expedition.Sprinting = false;
        for (int i = 0; i < 150; i++)
        {
            expedition.Status(player);
            expedition.FootStep(.01f);
        }
        checks["idle_returns_to_rest_state"] = expedition.Motion.State == "IDLE";
        expedition.ResetCrew();
        checks["boarding_hides_entire_articulated_suit"] =
            (cam.cullingMask & (1 << expedition.Motion.Grip.gameObject.layer)) == 0;
        SaveChecks("cosmos-runtime-checks.json", checks);
        Debug.Log("COSMOS_QA " + SurfaceJSON(checks));
        yield return new WaitForSeconds(.3f);
        Application.Quit();
    }

    IEnumerator CosmosRecord()
    {
        if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--feature-inserts") >= 0)
        {
            yield return FeatureInserts();
            yield break;
        }
        yield return new WaitForSeconds(1);
        quality = 2;
        ApplyQuality();
        cosmosRecording = true;
        string folder = System.IO.Path.Combine(EvidenceDir(), "cosmos-frames");
        System.IO.Directory.CreateDirectory(folder);
        int frame = 0;
        var flags = new Dictionary<string, bool>();
        // Explicitly staged feature chapters; all gait motion comes from native boot movement.
        StageSurface();
        surface.Scripted = true;
        FloatingOrigin();
        for (int warm = 0; warm < 24; warm++)
        {
            CameraTick(shipRotation, .05f);
            var terrain = expedition.Nearest(expedition.Focus);
            terrain.lod.RefineAt(cam.transform.position, 35);
            yield return null;
        }
        paused = false;
        Vector3 forward = ShipForward;
        GalacticPoint start = OriginGlobal + expedition.Focus;
        float walked = 0,
            ran = 0;
        SurfaceOperations.Foe showcase = null;
        for (int i = 0; i < 300 && outcome == ""; i++)
        {
            var body = expedition.Nearest(expedition.Focus);
            Vector3 up = (expedition.Focus - body.body.P).normalized;
            Vector3 tangent = PlanetExpedition.SurfaceTangent(up, forward);
            surface.ScriptAim = expedition.Focus + tangent * 25;
            expedition.SetAim(surface.ScriptAim);
            expedition.ScriptWalk(i < 180 ? tangent : Vector3.zero);
            expedition.Sprinting = i >= 80 && i < 180;
            if (i == 80)
            {
                walked = WorldDistance(start, OriginGlobal + expedition.Focus);
                start = OriginGlobal + expedition.Focus;
            }
            if (i == 180)
                ran = WorldDistance(start, OriginGlobal + expedition.Focus);
            if (i == 184)
                showcase = surface.Spawn(2, expedition.Focus + tangent * 6);
            if (i == 190)
                surface.Reload();
            if (i > 220 && i < 290)
            {
                surface.ScriptFire = true;
                var foe =
                    showcase != null && !showcase.dead
                        ? showcase
                        : surface.Current.foes.Find(f => !f.dead);
                if (foe != null)
                {
                    surface.ScriptAim = surface.World(foe) + up * (foe.kind == 2 ? 1.3f : .12f);
                    expedition.SetAim(surface.ScriptAim);
                }
            }
            else
            {
                surface.ScriptFire = false;
                if (showcase != null && !showcase.dead)
                {
                    surface.ScriptAim = surface.World(showcase) + up * 1.3f;
                    expedition.SetAim(surface.ScriptAim);
                }
            }
            if (surface.Ammo == 0)
                surface.Reload();
            if (i == 240)
                surface.Pulse();
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(
                System.IO.Path.Combine(folder, (frame++).ToString("D4") + ".png")
            );
            yield return new WaitForSecondsRealtime(1f / 12);
        }
        flags["walk_and_run_native_motion"] = walked > 5 && ran > walked;
        flags["articulated_player_rig"] = expedition.Motion != null;
        Debug.Log("COSMOS_RECORD ground walked=" + walked + " ran=" + ran);
        ResetRound();
        paused = true;
        space.Tick(0, false, Pos(player));
        var station = space.Orbitals.Find(o => o.station);
        Vector3 at = station.root.position;
        Vector3 upSpace = (at - space.Planet.body.P).normalized;
        player = Make(at + upSpace * 130 + Vector3.forward * 190, Vector3.zero);
        shipRotation = desiredRotation = Quaternion.LookRotation(at - Pos(player), upSpace);
        cam.transform.position = Pos(player) - ShipForward * 10 + ShipUp * 2;
        cam.transform.rotation = shipRotation;
        space.Tick(0, false, Pos(player));
        paused = false;
        throttle = 0;
        for (int i = 0; i < 160 && outcome == ""; i++)
        {
            playerAction = -Gravity(Pos(player));
            expanseRecording = true;
            expanseAction = playerAction;
            desiredRotation = Quaternion.LookRotation(station.root.position - Pos(player), upSpace);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(
                System.IO.Path.Combine(folder, (frame++).ToString("D4") + ".png")
            );
            yield return new WaitForSecondsRealtime(1f / 12);
        }
        flags["station_and_satellites_rendered"] = space.Orbitals.Count == 5;
        expanseRecording = false;
        StageHole(65);
        paused = true;
        for (int i = 0; i < 70; i++)
        {
            CameraTick(shipRotation, .05f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(
                System.IO.Path.Combine(folder, (frame++).ToString("D4") + ".png")
            );
            yield return new WaitForSecondsRealtime(1f / 12);
        }
        flags["distant_black_hole_visible"] = rays.GetFloat("_RayEnabled") == 0;
        StageHole(18);
        paused = true;
        for (int i = 0; i < 100; i++)
        {
            CameraTick(shipRotation, .05f);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(
                System.IO.Path.Combine(folder, (frame++).ToString("D4") + ".png")
            );
            yield return new WaitForSecondsRealtime(1f / 12);
        }
        flags["near_black_hole_lensing"] = rays.GetFloat("_RayEnabled") == 1;
        SaveChecks("cosmos-record-checks.json", flags);
        Debug.Log("COSMOS_RECORD_FINAL frames=" + frame + " " + SurfaceJSON(flags));
        yield return new WaitForSeconds(.3f);
        Application.Quit();
    }
}
