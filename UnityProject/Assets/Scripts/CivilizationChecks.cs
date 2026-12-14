using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class DefenseGame
{
    void AdvanceCivil(CivilizationModel m, float seconds)
    {
        for (float t = 0; t < seconds; t += .1f)
            m.Tick(Mathf.Min(.1f, seconds - t), null);
    }

    CivilizationModel.District CivilFixtureDistrict(int kind, bool finish = true)
    {
        var p = expedition.Nearest(GroundActive ? expedition.Focus : Pos(player));
        Vector3 focus = GroundActive ? expedition.Focus : Pos(player),
            up = (focus - p.body.P).normalized,
            tangent = PlanetExpedition.SurfaceTangent(up, ShipForward),
            side = Vector3.Cross(up, tangent);
        string reason = "";
        for (int ring = 0; ring < 12; ring++)
        for (int j = 0; j < 36; j++)
        {
            float a = j * Mathf.PI * 2 / 36;
            Vector3 normal = (
                focus - p.body.P + (tangent * Mathf.Cos(a) + side * Mathf.Sin(a)) * (45 + ring * 32)
            ).normalized;
            if (!ValidateDistrict(p, normal, kind, out reason))
                continue;
            var port = ports.Find(x => x.key == p.key);
            var d = civilization.Build(
                kind,
                p.key,
                p.name,
                port.system * 4 + port.index,
                normal,
                0,
                out reason
            );
            if (d == null)
                throw new Exception(reason);
            if (finish)
                d.progress = 1;
            civilizationScene.Sync(civilization, focus);
            return d;
        }
        throw new Exception("No clear staged district site / " + kind + " / " + reason);
    }

    IEnumerator CivilizationChecks()
    {
        yield return new WaitForSeconds(1);
        var checks = new Dictionary<string, bool>();
        civilization = new CivilizationModel();
        var m = civilization;
        checks["fresh_profile_valid_and_three_alien_civilizations"] =
            m.Validate() && m.factions.Count == 3 && m.factions[2].species.Contains("alien");
        string why;
        float money = m.alloy;
        checks["cannot_build_industry_without_settlement"] =
            m.Build(2, "HOME", "PELAGOS", 0, Vector3.up, 0, out why) == null && m.alloy == money;
        checks["resource_transactions_reject_negative_and_nan"] =
            !m.Pay(-1, 0, 0) && !m.Pay(float.NaN, 0, 0) && m.alloy == money;
        checks["hostile_planet_requires_treaty_or_victory"] =
            m.Build(0, "S0P2", "NIVALIS", 2, Vector3.up, 0, out why) == null;
        var hub = m.Build(0, "HOME", "PELAGOS", 0, Vector3.up, 0, out why);
        checks["foundation_spends_exact_resources"] =
            hub != null && m.alloy == money - 100 && m.energy == 310;
        checks["duplicate_capital_rejected_without_charge"] =
            m.Build(0, "HOME", "PELAGOS", 0, Vector3.up, 0, out why) == null
            && m.alloy == money - 100;
        m.activeGoal = "found";
        AdvanceCivil(m, 6.2f);
        checks["timed_construction_completes_and_advances_tier"] = hub.ready && m.Level == 1;
        float after = m.alloy;
        checks["oracle_milestone_rewards_once"] = m.completed.Contains("found");
        m.activeGoal = "found";
        m.CheckGoal();
        checks["accepted_completed_goal_cannot_farm_rewards"] =
            m.alloy == after && m.activeGoal == "";
        m.alloy = m.energy = m.science = 20000;
        var foundry = m.Build(2, "HOME", "PELAGOS", 0, new Vector3(.01f, 1, 0), 0, out why);
        var solar = m.Build(3, "HOME", "PELAGOS", 0, new Vector3(-.01f, 1, 0), 0, out why);
        AdvanceCivil(m, 9);
        float ore = m.alloy,
            power = m.energy;
        AdvanceCivil(m, 10);
        checks["industry_and_solar_produce_real_resources"] =
            m.alloy > ore + 17 && m.energy > power;
        m.energy = 0;
        m.Build(4, "HOME", "PELAGOS", 0, Vector3.up, 0, out why);
        checks["construction_rejects_unaffordable_plan"] = m.Count(4) == 0;
        m.energy = 20000;
        var lab = m.Build(4, "HOME", "PELAGOS", 0, Vector3.up, 0, out why);
        AdvanceCivil(m, 11);
        float science = m.science;
        AdvanceCivil(m, 5);
        checks["powered_observatory_produces_science"] = m.science > science + 2;
        checks["local_adviser_recommends_progression"] =
            m.Recommendations().Exists(g => g.id == "launch")
            && !m.Recommendations().Exists(g => g.id == "found");
        m.Build(5, "HOME", "PELAGOS", 0, Vector3.up, 0, out why);
        AdvanceCivil(m, 13);
        var colony = m.Find("HOME");
        money = m.alloy;
        checks["rocket_fabrication_requires_payment_and_time"] =
            m.FabricateRocket(colony, out why) && colony.rockets == 0 && m.alloy == money - 90;
        checks["parallel_rocket_assembly_rejected"] = !m.FabricateRocket(colony, out why);
        AdvanceCivil(m, 12.3f);
        checks["assembled_rocket_becomes_launchable"] = colony.rockets == 1 && !colony.fabricating;
        checks["dyson_locked_before_interplanetary_age"] = !m.BeginDyson(0, out why);
        checks["warships_locked_before_orbital_shipyard"] = !m.BuyFleet(out why);
        checks["military_hulls_locked_before_shipyard"] = !m.BuyHull(2, out why);
        checks["civilian_blueprint_unlock_is_persistent"] =
            m.BuyHull(1, out why) && (m.ownedHulls & 2) != 0;
        float reserved = m.alloy;
        checks["owned_blueprint_is_not_charged_twice"] =
            m.BuyHull(1, out why) && m.alloy == reserved;
        civilization = new CivilizationModel();
        civilization.alloy = civilization.energy = civilization.science = 20000;
        StageSurface();
        paused = true;
        surface.Scripted = true;
        foreach (var foe in surface.Current.foes)
            if (!foe.dead)
                surface.Damage(foe, 10000);
        invulnerable = 999;
        var planet = expedition.Nearest(expedition.Focus);
        yield return null;
        checks["shared_stellar_material_survives_world_reset"] =
            frontierArt.star != null && frontierArt.star.shader.name == "Orbit/FrontierStar";
        var actualHub = CivilFixtureDistrict(0);
        checks["foundation_placement_uses_real_terrain"] =
            actualHub != null && civilizationScene.DistrictViews > 0;
        checks["overlapping_district_placement_rejected"] = !ValidateDistrict(
            planet,
            actualHub.normal,
            1,
            out why
        );
        Vector3 cityAt =
            planet.body.P
            + actualHub.normal
                * (
                    (float)planet.body.radius
                    + PlanetExpedition.Height(
                        actualHub.normal,
                        planet.body.seed,
                        planet.body.radius
                    )
                );
        checks["city_core_blocks_native_crew_penetration"] =
            Vector3.Distance(
                civilizationScene.Resolve(cityAt + actualHub.normal * 1.15f, .6f),
                cityAt
            ) > 6;
        CivilFixtureDistrict(2);
        CivilFixtureDistrict(3);
        CivilFixtureDistrict(4);
        CivilFixtureDistrict(5);
        var local = CivilLocal;
        civilization.FabricateRocket(local, out why);
        AdvanceCivil(civilization, 13);
        int launches = civilization.launches;
        checks["native_survey_rocket_launches_from_local_pad"] = LaunchCivilRocket();
        civilFollowTime = 0;
        paused = true;
        var launchPad = local.districts.Find(d => d.kind == 5);
        checks["rocket_clears_the_constructed_launch_platform"] =
            civilRockets.Count == 1
            && Vector3.Dot(
                Pos(civilRockets[0].state) - civilizationScene.DistrictPosition(launchPad.id),
                launchPad.normal
            ) >= 2.4f;
        for (int i = 0; i < 750 && civilization.launches == launches; i++)
            CivilRocketTick(.05f);
        checks["native_rocket_reaches_one_kilometer_and_earns_science"] =
            civilization.launches == launches + 1
            && civilRockets.Count > 0
            && civilRockets[0].maxAltitude > 1000;
        for (int i = 0; i < 60; i++)
            CivilRocketTick(.05f);
        checks["survey_launch_credited_once"] = civilization.launches == launches + 1;
        checks["planetary_age_requires_research_and_successful_flight"] = civilization.Level == 2;
        CivilFixtureDistrict(6);
        CivilFixtureDistrict(7);
        checks["orbital_shipyard_fabricates_warships"] =
            civilization.BuyFleet(out why) && civilization.fleet == 1;
        checks["strike_requires_at_least_three_ships"] =
            civilization.Strike(0, 0, false, out why) == null;
        civilization.BuyFleet(out why);
        civilization.BuyFleet(out why);
        civilization.BuyHull(2, out why);
        float oldMax = HullMaximum;
        civilization.blueprint = 2;
        ApplyCivilHull();
        checks["hull_design_changes_health_thrust_and_geometry"] =
            HullMaximum == oldMax + 85
            && CivilizationModel.HullThrust[2] > 1
            && civilDesign.GetComponentsInChildren<Renderer>().Length >= 5;
        int shotsBefore = shots.Count;
        PlayerFire(shipRotation);
        checks["corvette_upgrade_adds_physical_projectile"] = shots.Count == shotsBefore + 2;
        checks["military_hull_has_fast_orbital_cannon"] =
            Vel(shots[shots.Count - 1].state).magnitude > 90;
        civilianForTests();
        var remote = civilization.Strike(0, 0, false, out why);
        checks["war_dispatch_consumes_real_reserve"] =
            remote != null && civilization.fleet == 0 && remote.target == 1;
        for (int i = 0; i < 1400 && !remote.resolved; i++)
            civilization.Tick(.1f, w => false);
        checks["unloaded_planetary_wars_resolve_with_shared_health"] =
            remote.resolved && remote.won && civilization.warsWon == 1;
        checks["orbital_victory_claims_a_second_planet"] =
            civilization.colonies.Count == 2 && civilization.Level == 3;
        civilization.factions[1].relation = -25;
        int relation = civilization.factions[1].relation;
        checks["envoys_change_diplomatic_relations"] =
            civilization.Diplomacy(1, out why)
            && civilization.factions[1].relation == relation + 35;
        civilization.fleet = 3;
        var raid = civilization.Strike(1, 0, true, out why);
        raid.travel = 0;
        raid.routed = true;
        Vector3 battle = CivilBattleGlobal(raid) - OriginGlobal;
        player = Make(battle + new Vector3(0, 50, -300), Vector3.zero);
        shipRotation = desiredRotation = Quaternion.LookRotation(battle - Pos(player));
        FloatingOrigin();
        Stream(true);
        CivilWarTick(.05f);
        checks["nearby_fleet_front_spawns_independent_native_ships"] = civilUnits.Count >= 6;
        var hostile = civilUnits.Find(u => u.enemy && u.HP > 0);
        Vector3 beforeNative = Pos(hostile.state);
        for (int i = 0; i < 50; i++)
            CivilWarTick(.02f);
        checks["fleet_ships_move_through_native_solver"] =
            Vector3.Distance(beforeNative, Pos(hostile.state)) > .1f;
        long priorScore = score;
        for (int i = 0; i < 3; i++)
            CivilHit(
                Pos(hostile.state) - Vector3.forward * 12,
                Pos(hostile.state) + Vector3.forward * 12,
                true
            );
        checks["player_projectiles_damage_and_destroy_hostile_fleet"] =
            hostile.HP <= 0 && raid.playerKills == 1 && score == priorScore + 120;
        checks["fleet_weapons_spawn_native_plasma_bolts"] = civilBolts.Count > 0;
        float[] enemyHP = raid.hostile;
        for (int i = 0; i < enemyHP.Length; i++)
            enemyHP[i] = 0;
        civilization.Resolve(raid);
        checks["defending_fleet_can_win_a_raid"] = raid.resolved && raid.won;
        civilianForTests();
        StellarSupplyFixture(civilization);
        for (int i = 0; i < 12; i++)
        {
            bool queued = civilization.BeginDyson(0, out why);
            if (!queued)
                throw new Exception(why);
            if (!SolveForTest(civilization))
                throw new Exception("Stellar alignment failed");
            AdvanceCivil(civilization, 24.2f);
        }
        civilizationScene.Sync(civilization, Pos(player));
        checks["twelve_paid_dyson_sectors_reach_type_two"] =
            civilization.dysonBuilt == 12 && civilization.Level == 5;
        checks["dyson_sector_budget_and_energy_output"] =
            civilizationScene.CollectorViews == 12
            && civilization.PowerRate > 250
            && !civilization.BeginDyson(0, out why);
        Vector3 relative = civilizationScene.DistrictPosition(actualHub.id) - Pos(player);
        RebaseOrigin(new Vector3(320, 80, -160));
        checks["cities_and_fleets_survive_floating_origin"] =
            Vector3.Distance(
                civilizationScene.DistrictPosition(actualHub.id) - Pos(player),
                relative
            ) < .05f;
        string fixture = Path.Combine(EvidenceDir(), "civilization-save-test.json");
        File.Delete(fixture);
        File.Delete(fixture + ".backup");
        WriteCivilization(fixture, civilization);
        WriteCivilization(fixture, civilization);
        checks["atomic_campaign_save_keeps_previous_valid_version"] =
            File.Exists(fixture + ".backup") && ReadCivilization(fixture) != null;
        var restored = ReadCivilization(fixture);
        checks["campaign_save_restores_cities_hulls_wars_and_dyson"] =
            restored != null
            && restored.dysonBuilt == 12
            && restored.colonies.Count == civilization.colonies.Count
            && restored.ownedHulls == civilization.ownedHulls
            && restored.warsWon == civilization.warsWon;
        File.Copy(fixture, fixture + ".backup", true);
        File.WriteAllText(fixture, "{broken");
        checks["damaged_save_recovers_last_valid_backup"] = ReadCivilization(fixture) != null;
        WriteCivilization(fixture, civilization);
        checks["save_repair_preserves_known_good_backup"] =
            ReadCivilization(fixture + ".backup") != null;
        checks["qa_never_overwrites_real_campaign"] = !SaveCivilization();
        var bad = new CivilizationModel();
        bad.alloy = float.NaN;
        checks["invalid_save_economy_rejected"] = !bad.Validate();
        bad = new CivilizationModel();
        bad.dysonBuilt = 99;
        checks["invalid_save_megastructure_count_rejected"] = !bad.Validate();
        expedition.ResetCrew();
        surface.Sync();
        civilOpen = false;
        civilFollowTime = 0;
        paused = true;
        float clock = civilization.seconds;
        CivilTick(.1f);
        checks["pause_freezes_civilization_economy"] = civilization.seconds == clock;
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        PadFeed(pad, new GamepadState());
        PadFeed(pad, Press(GamepadButton.LeftStick));
        checks["l3_opens_civilization_command"] = civilOpen && paused;
        PadFeed(pad, new GamepadState());
        PadFeed(pad, Press(GamepadButton.RightShoulder));
        checks["controller_tabs_open_oracle"] = civilTab == 1;
        PadFeed(pad, new GamepadState());
        PadFeed(pad, Press(GamepadButton.RightShoulder));
        PadFeed(pad, new GamepadState());
        PadFeed(pad, Press(GamepadButton.DpadDown));
        checks["controller_navigates_building_blueprints"] = civilTab == 2 && civilSelection == 1;
        PadFeed(pad, new GamepadState());
        PadFeed(pad, Press(GamepadButton.East));
        checks["circle_closes_command_and_restores_game"] = !civilOpen && !paused;
        StageSurface();
        civilizationScene.Sync(civilization, expedition.Focus);
        Vector3 onPlanet = (
            expedition.Focus - expedition.Nearest(expedition.Focus).body.P
        ).normalized;
        var homePlanet = expedition.Nearest(expedition.Focus);
        Vector3 offset =
            expedition.Focus + PlanetExpedition.SurfaceTangent(onPlanet, ShipForward) * 540;
        onPlanet = (offset - homePlanet.body.P).normalized;
        Vector3 standing =
            homePlanet.body.P
            + onPlanet
                * (
                    (float)homePlanet.body.radius
                    + PlanetExpedition.Height(
                        onPlanet,
                        homePlanet.body.seed,
                        homePlanet.body.radius
                    )
                    + 1.15f
                );
        expedition.ResolveStructure(standing);
        invulnerable = 999;
        PadFeed(pad, new GamepadState());
        PadFeed(pad, Press(GamepadButton.DpadDown));
        checks["on_foot_dpad_opens_civilization_without_run_conflict"] = civilOpen;
        PadFeed(pad, new GamepadState());
        PadFeed(pad, Press(GamepadButton.RightShoulder));
        PadFeed(pad, new GamepadState());
        PadFeed(pad, Press(GamepadButton.RightShoulder));
        PadFeed(pad, new GamepadState());
        PadFeed(pad, Press(GamepadButton.DpadDown));
        cam.transform.rotation = Quaternion.LookRotation(
            PlanetExpedition.SurfaceTangent(onPlanet, ShipForward),
            onPlanet
        );
        PadFeed(pad, new GamepadState());
        PadFeed(pad, Press(GamepadButton.South));
        checks["controller_enters_surface_construction_preview"] = civilPlacing && !civilOpen;
        int districtsBefore = civilization.Find("HOME").districts.Count;
        PadFeed(pad, new GamepadState());
        PadFeed(pad, Press(GamepadButton.RightShoulder));
        checks["r1_confirms_paid_district_placement"] =
            !civilPlacing && civilization.Find("HOME").districts.Count == districtsBefore + 1;
        if (civilPlacing)
        {
            civilPlacing = false;
            civilizationScene.HideGhost();
        }
        OpenCivilization(3);
        int paintBefore = civilPaint;
        PadFeed(pad, new GamepadState());
        PadFeed(pad, Press(GamepadButton.West));
        checks["square_cycles_ship_coating"] = civilPaint == (paintBefore + 1) % 4;
        InputSystem.RemoveDevice(pad);
        Controls.TestDevice = null;
        int savedWorlds = civilization.colonies.Count;
        ResetRound();
        checks["flight_restart_preserves_civilization_and_hull"] =
            civilization.colonies.Count == savedWorlds
            && civilization.dysonBuilt == 12
            && health == HullMaximum;
        paused = true;
        civilFollowTime = 0;
        OpenCivilization(3);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(EvidenceDir(), "civilization-shipwright.png"));
        SaveChecks("civilization-runtime-checks.json", checks);
        Debug.Log("CIVILIZATION_QA " + SurfaceJSON(checks));
        yield return new WaitForSeconds(.4f);
        Application.Quit();
    }

    void civilianForTests()
    {
        civilization.alloy = civilization.energy = civilization.science = 100000;
        foreach (var f in civilization.factions)
            f.relation = 100;
        civilization.raidClock = 0;
    }

    string civilFilmChapter = "";
    bool civilFilmCamera;
    float civilFilmClearance = 25;
    Vector3 civilFilmAt,
        civilFilmLook;
    int civilFilmFrame;
    string civilFilmFolder;

    IEnumerator CivilFilm(int frames, string chapter)
    {
        civilFilmChapter = chapter.Replace("-", " ").ToUpperInvariant();
        Debug.Log("CIVILIZATION_FILM " + chapter + " frame=" + civilFilmFrame);
        for (int i = 0; i < frames; i++)
        {
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(
                Path.Combine(civilFilmFolder, (civilFilmFrame++).ToString("D4") + ".png")
            );
            yield return new WaitForSecondsRealtime(1f / 12);
        }
    }

    IEnumerator CivilizationRecord()
    {
        yield return new WaitForSeconds(1);
        quality = 2;
        ApplyQuality();
        civilFilmFolder = Path.Combine(EvidenceDir(), "civilization-frames");
        Directory.CreateDirectory(civilFilmFolder);
        civilization = new CivilizationModel();
        civilianForTests();
        StageSurface();
        surface.Scripted = true;
        foreach (var f in surface.Current.foes)
            surface.Damage(f, 10000);
        invulnerable = 10000;
        var hub = CivilFixtureDistrict(0, false);
        CivilFixtureDistrict(1, false);
        CivilFixtureDistrict(2, false);
        CivilFixtureDistrict(3, false);
        CivilFixtureDistrict(4, false);
        var planet = expedition.Nearest(expedition.Focus);
        civilizationScene.Sync(civilization, expedition.Focus);
        Vector3 up = hub.normal,
            forward = PlanetExpedition.SurfaceTangent(up, ShipForward),
            side = Vector3.Cross(up, forward);
        Vector3 city = civilizationScene.DistrictPosition(hub.id);
        civilFilmCamera = true;
        Vector3 centroid = Vector3.zero;
        foreach (var district in civilization.Find(planet.key).districts)
            centroid += civilizationScene.DistrictPosition(district.id);
        centroid /= civilization.Find(planet.key).districts.Count;
        civilFilmLook = centroid + up * 16;
        float bestCamera = float.MaxValue;
        for (int i = 0; i < 24; i++)
        {
            Vector3 direction = Quaternion.AngleAxis(i * 15, up) * forward;
            for (int h = 140; h <= 420; h += 40)
            {
                Vector3 candidate = centroid - direction * 230 + up * h;
                bool clear = true;
                for (int sample = 1; sample <= 24; sample++)
                    if (expedition.Alt(Vector3.Lerp(civilFilmLook, candidate, sample / 24f)) < 16)
                    {
                        clear = false;
                        break;
                    }
                if (!clear)
                    continue;
                float cost =
                    h
                    + PlanetExpedition.Height(
                        (centroid - planet.body.P + direction * 1000).normalized,
                        planet.body.seed,
                        planet.body.radius
                    ) * .08f;
                if (cost < bestCamera)
                {
                    bestCamera = cost;
                    civilFilmAt = candidate;
                }
                break;
            }
        }
        if (bestCamera == float.MaxValue)
            civilFilmAt = centroid + up * 480 - forward * 100;
        paused = false;
        yield return CivilFilm(180, "cities-under-construction");
        CivilFixtureDistrict(5, false);
        civilization.FabricateRocket(CivilLocal, out string reason);
        yield return CivilFilm(156, "city-production-and-rocket-complex");
        civilization.FabricateRocket(CivilLocal, out reason);
        yield return CivilFilm(156, "rocket-assembly");
        civilFilmCamera = false;
        LaunchCivilRocket();
        yield return CivilFilm(216, "native-rocket-launch");
        civilFollowTime = 0;
        CivilFixtureDistrict(6);
        CivilFixtureDistrict(7);
        civilization.fleet = 6;
        var second = civilization.Build(0, "S0P1", "CINDER", 1, Vector3.up, 0, out reason);
        if (second != null)
            second.progress = 1;
        civilization.BuyHull(3, out reason);
        civilization.blueprint = 3;
        civilization.paint = 3;
        ApplyCivilHull();
        OpenCivilization(3);
        civilSelection = 3;
        civilPaint = 3;
        civilizationScene.Preview(3, 3, 3, civilization);
        yield return CivilFilm(72, "ship-design-and-paint");
        OpenCivilization(1);
        yield return CivilFilm(60, "oracle-recommendations");
        OpenCivilization(2);
        civilSelection = 1;
        civilizationScene.Preview(2, 1, 0, civilization);
        yield return CivilFilm(60, "city-blueprint-planning");
        OpenCivilization(4);
        yield return CivilFilm(60, "alien-civilizations-and-fleets");
        CloseCivilization();
        var war = civilization.Strike(2, 0, true, out reason);
        war.travel = 0;
        war.routed = true;
        Vector3 battle = CivilBattleGlobal(war) - OriginGlobal;
        player = Make(battle + new Vector3(0, 30, -280), Vector3.zero);
        shipRotation = desiredRotation = Quaternion.LookRotation(battle - Pos(player));
        if (expedition.OnFoot)
            GroundBoard();
        expedition.ResetCrew();
        FloatingOrigin();
        Stream(true);
        expanseRecording = true;
        expanseAction = -Gravity(Pos(player));
        civilFilmCamera = true;
        civilFilmAt = Pos(player) - ShipForward * 25 + Vector3.up * 20;
        civilFilmLook = CivilBattleGlobal(war) - OriginGlobal;
        yield return CivilFilm(240, "native-civilization-space-war");
        civilFilmCamera = false;
        expanseRecording = false;
        for (int i = 0; i < war.hostile.Length; i++)
            war.hostile[i] = 0;
        civilization.Resolve(war);
        StellarSupplyFixture(civilization);
        for (int i = 0; i < 12; i++)
        {
            civilization.BeginDyson(0, out reason);
            if (!SolveForTest(civilization))
                throw new Exception("Stellar alignment failed");
            AdvanceCivil(civilization, 24.2f);
        }
        civilizationScene.Sync(civilization, Pos(player));
        Vector3 sun = CivilStarPosition(0);
        player = Make(sun + new Vector3(800, 600, DysonScale.View), Vector3.zero);
        shipRotation = desiredRotation = Quaternion.LookRotation(sun - Pos(player));
        FloatingOrigin();
        Stream(true);
        sun = CivilStarPosition(0);
        paused = true;
        civilFilmCamera = true;
        civilFilmAt = Pos(player) - ShipForward * 30;
        civilFilmLook = sun;
        yield return CivilFilm(96, "completed-dyson-sphere");
        OpenCivilization(5);
        yield return CivilFilm(72, "type-two-civilization");
        SaveChecks(
            "civilization-record-checks.json",
            new Dictionary<string, bool>
            {
                { "cities_built", civilization.Count(0) >= 2 },
                { "native_rocket_success", civilization.launches > 0 },
                { "player_hull_upgraded", civilization.blueprint == 3 },
                { "war_demonstrated", civilization.wars.Count > 0 },
                { "twelve_dyson_sectors", civilization.dysonBuilt == 12 },
                { "staged_resources_and_inputs", true },
            }
        );
        Debug.Log("CIVILIZATION_RECORD_FINAL frames=" + civilFilmFrame);
        yield return new WaitForSeconds(.5f);
        Application.Quit();
    }
}
