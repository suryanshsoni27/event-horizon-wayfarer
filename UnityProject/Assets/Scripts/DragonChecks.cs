using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class DefenseGame
{
    void RealmShot(string name)
    {
        var frame = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(EvidenceDir(), name + ".jpg"), frame.EncodeToJPG(96));
        Destroy(frame);
    }

    // Exhaustively instantiate each actual archive and nest, including two sites beyond
    // the first circuit. Boss victories are exercised separately with controller input.
    IEnumerator RealmSweep()
    {
        yield return new WaitForSecondsRealtime(.55f);
        var checks = new Dictionary<string, bool>();
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        preferences.music = 0;
        Time.captureDeltaTime = 1f / AtlasRate;
        bool air = true,
            guards = true,
            floor = true,
            interrupt = true,
            gliders = true;
        var keys = new HashSet<string>();
        for (int i = 1; i <= 32; i++)
        {
            StartTrial(realm: i);
            if (!RealmBattle)
            {
                air = false;
                break;
            }
            var foe = rift.mark;
            if (i <= 30)
                keys.Add(surface.Planet.key);
            int expected = 1 + (i > 1 ? 1 : 0) + (i > 4 ? 1 : 0);
            guards &= surface.LiveCount == expected;
            for (int j = 0; j < 90; j++)
                PadFeed(pad, default, 1f / AtlasRate);
            bool inAir = foe.dragon != null && foe.dragon.height > 3 && foe.omen > 0 && !foe.dead;
            air &= inAir;
            if (!inAir)
                Debug.Log(
                    $"BAD_APPROACH {i} height={foe.dragon?.height} windup={foe.omen} state={foe.dragon?.state}"
                );
            if (i > 4)
            {
                var ray = surface.Current.foes.Find(f => f.glider);
                gliders &=
                    ray != null
                    && ray.view.fins?.Length == 2
                    && expedition.Alt(surface.World(ray)) > 1.4f;
            }
            floor &=
                expedition.Alt(cam.transform.position) > .2f
                && VoyagerState.Finite(foe.local.sqrMagnitude);
            StrikeMark(10, .58f);
            for (int j = 0; j < 30; j++)
                PadFeed(pad, default, 1f / AtlasRate);
            interrupt &=
                foe.omen == 0
                && foe.dragon.state == SurfaceOperations.Dragon.Motion.Rest
                && foe.dragon.height < .6f
                && foe.echo == null
                && !foe.cast.armed
                && foe.cast.releases == 0;
            Debug.Log(
                $"REALM_SWEEP {i} {surface.Planet.key} guards={surface.LiveCount} flight={air} floor={floor} interrupt={interrupt}"
            );
            yield return null;
            yield return atlasEnd;
            if (i == 7 || i == 30 || i == 31)
                RealmShot("roost-" + i);
            if (i >= 7 && i <= 9)
            {
                var ray = surface.Current.foes.Find(f => f.glider);
                if (ray != null)
                {
                    rift.mark = ray;
                    var root = ray.view.root;
                    var hull = ray.view.torso.GetComponentInChildren<MeshFilter>();
                    ray.view.SelectDetail(root.position + root.up * 120, 1);
                    long reduced = hull.sharedMesh.GetIndexCount(0);
                    ray.view.SelectDetail(root.position, 1);
                    checks["sentry_lod_" + i] = reduced * 2 < hull.sharedMesh.GetIndexCount(0);
                    // QA detail camera on the live actor. Regular play always uses the chase rig.
                    yield return null;
                    cam.transform.position = root.TransformPoint(new Vector3(1.16f, .62f, 3.38f));
                    cam.transform.LookAt(root.position, root.up);
                    yield return atlasEnd;
                    RealmShot("sentry-" + i);
                }
            }
        }
        checks["all_thirty_instantiated"] = keys.Count == 30 && RealmBattle && rift.realm == 32;
        checks["formation"] = guards;
        checks["ray_escorts"] = gliders;
        checks["all_fly"] = air;
        checks["camera_ground_clearance"] = floor;
        checks["stagger_lands"] = interrupt;
        var covered = terrainBelowBasin;
        bool inside = covered && covered.BasinCoversTerrain && cam.farClipPlane <= 238;
        if (InTrial)
            LeaveTrial();
        checks["terrain_return"] =
            inside
            && !covered.BasinCoversTerrain
            && terrainBelowBasin == null
            && cam.farClipPlane > 238;
        StageEcology(0, "S6P0");
        var resident = surface.Current.foes.Find(f => f.kind == 2 && !f.dead);
        for (int i = 0; i < 174; i++)
            surface.Step(.01f);
        checks["expedition_dragon"] = resident?.dragon != null && resident.dragon.height > 3;
        bool saved = SaveCampaign() && LoadCampaign(3);
        paused = true;
        var restored = surface.Current?.foes.Find(f => f.kind == 2 && !f.dead);
        checks["restored_flight"] =
            saved
            && restored?.dragon != null
            && restored.view?.wings != null
            && restored.omen == 0
            && Mathf.Abs(restored.hp - resident.hp) < .01f;
        Controls.TestDevice = null;
        InputSystem.RemoveDevice(pad);
        SaveChecks("roosts.json", checks);
        Application.Quit(checks.ContainsValue(false) ? 1 : 0);
    }

    // End-of-frame wall times from the live Metal player. Avoid fixed steps,
    // screenshots and file IO in the sampling loop. Each boss gets a fresh run.
    IEnumerator HuntProfile()
    {
        yield return new WaitForSecondsRealtime(.5f);
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        Time.captureDeltaTime = 0;
        preferences.quality = 2;
        preferences.music = 0;
        ApplyPreferences();
        var eof = new WaitForEndOfFrame();
        var samples = new double[8192];
        var clock = new float[8192];
        var impulses = new int[8192];
        bool captureCounters =
            Array.IndexOf(Environment.GetCommandLineArgs(), "--hunt-counters") >= 0;
        var timing = new FrameTiming[1];
        var text = new System.Text.StringBuilder("realm,seconds,wall_ms,impacts\n");
        bool valid = true;
        for (int j = 1; j <= 3; j++)
        {
            double beforeEntry = Time.realtimeSinceStartupAsDouble;
            StartTrial(realm: j);
            double afterEntry = Time.realtimeSinceStartupAsDouble;
            Application.targetFrameRate = -1;
            if (!RealmBattle || basin == null)
            {
                valid = false;
                break;
            }
            var boss = rift.mark;
            using var counters = captureCounters ? new GlassCounters() : null;
            double gpu = 0,
                cpu = 0;
            int gpuCount = 0,
                cpuCount = 0;
            int n = 0;
            yield return eof;
            double prev = Time.realtimeSinceStartupAsDouble,
                startTime = prev;
            Debug.Log(
                $"HUNT_ENTRY realm={j} setup_ms={1000 * (afterEntry - beforeEntry):F2} through_frame_ms={1000 * (prev - beforeEntry):F2}"
            );
            while (rift.age < 8.6f && n < samples.Length && !rift.finished)
            {
                GamepadState input = default;
                if (rift.age > 5.3f)
                    input.leftStick = new Vector2(.63f, -.36f);
                InputSystem.QueueStateEvent(pad, input);
                if (captureCounters)
                    FrameTimingManager.CaptureFrameTimings();
                yield return null;
                yield return eof;
                double now = Time.realtimeSinceStartupAsDouble;
                if (captureCounters && rift.age >= 1.5f)
                {
                    counters.Sample();
                    if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
                    {
                        if (timing[0].gpuFrameTime > 0)
                        {
                            gpu += timing[0].gpuFrameTime;
                            gpuCount++;
                        }
                        if (timing[0].cpuFrameTime > 0)
                        {
                            cpu += timing[0].cpuFrameTime;
                            cpuCount++;
                        }
                    }
                }
                samples[n] = 1000 * (now - prev);
                clock[n] = rift.age;
                impulses[n++] = basin.Impacts;
                prev = now;
                if (now - startTime > 45)
                {
                    valid = false;
                    break;
                }
            }
            Debug.Log(
                $"HUNT_PROFILE realm={j} width={Screen.width} height={Screen.height} scale={preferences.PresentationScale} preset={preferences.DisplayPreset} seconds={rift.age} samples={n} released={boss.cast.releases} broken={basin.Broken} impacts={basin.Impacts}"
            );
            if (captureCounters)
            {
                counters.Save(Path.Combine(EvidenceDir(), "render-" + j + ".csv"));
                Debug.Log(
                    FormattableString.Invariant(
                        $"HUNT_TIMINGS realm={j} cpuSamples={cpuCount} cpuTotal={cpu:F3} gpuSamples={gpuCount} gpuTotal={gpu:F3}"
                    )
                );
            }
            valid &= n > 10 && boss.cast.releases > 0 && basin.Impacts > 0;
            for (int i = 0; i < n; i++)
                text.AppendLine(
                    FormattableString.Invariant($"{j},{clock[i]:F4},{samples[i]:F4},{impulses[i]}")
                );
        }
        Controls.TestDevice = null;
        InputSystem.RemoveDevice(pad);
        File.WriteAllText(Path.Combine(EvidenceDir(), "hunt-profile.csv"), text.ToString());
        Application.Quit(valid ? 0 : 1);
    }

    IEnumerator DragonChecks()
    {
        yield return new WaitForSecondsRealtime(.52f);
        var checks = new Dictionary<string, bool>();
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        Time.captureDeltaTime = 1f / AtlasRate;
        preferences.music = 0;
        preferences.quality = 2;
        ApplyPreferences();
        bool film = Array.IndexOf(Environment.GetCommandLineArgs(), "--realm-film") >= 0;
        int saved = PlayerPrefs.GetInt(DragonRecord, 0);
        var planets = new HashSet<string>();
        bool routes = true;
        for (int j = 1; j <= 60; j++)
        {
            var site = ports[RealmIndex(j)];
            if (j == 31)
                planets.Clear();
            routes &=
                planets.Add(site.key)
                && !site.hole
                && DragonAtlas.Nest(site.key)
                && site.index == (j - 1) % 3
                && !SurfaceEcology.For(site.key, 2).humanoid;
        }
        checks["thirty_wild_worlds_each_circuit"] = routes && RealmIndex(31) != RealmIndex(1);
        int row = Array.IndexOf(HomeRows(), HomeAction.Realms);
        for (int i = 0; i < row; i++)
            RescueButton(pad, GamepadButton.DpadDown);
        yield return null;
        yield return atlasEnd;
        RealmShot("realm-home");
        RescueButton(pad, GamepadButton.South);
        checks["controller_starts_realm"] = RealmBattle && rift.realm == 1 && GroundActive;
        if (RealmBattle)
        {
            RescueButton(pad, GamepadButton.Start);
            float age = rift.age;
            PadFeed(pad, default, .08f);
            checks["freeze"] = paused && age == rift.age;
            RescueButton(pad, GamepadButton.Start);
            invulnerable = 0;
            GroundDamage(10000);
            PadFeed(pad, default, .04f);
            checks["knockout"] = rift.finished && !rift.victory;
            RescueButton(pad, GamepadButton.South);
            checks["retry_same_roost"] = rift.realm == 1 && !rift.finished && health > 0;
        }
        if (film)
        {
            BeginFieldFilm();
            atlasCard = civilFilmCamera = false;
        }
        for (int level = 1; level <= 3 && RealmBattle; level++)
        {
            var t = rift;
            var dragon = surface.Current.foes.Find(f => f.dragon != null);
            checks["world_" + level] =
                dragon != null
                && t.realm == level
                && surface.Planet.key == ports[RealmIndex(level)].key;
            if (dragon == null)
                break;
            if (level > 1)
                checks["pact_" + level] = level == 2 ? t.empowered : !t.empowered && t.flux >= 68;
            float peak = 0,
                spread = 0;
            bool landed = false;
            bool footprint = true;
            bool completed = false;
            float maxSpan = 0;
            float load = 0;
            int flinch = 0;
            bool separate =
                dragon
                    .view.skull.GetChild(0)
                    .GetComponent<MeshFilter>()
                    .sharedMesh.name.EndsWith(" / anatomy 14")
                && dragon
                    .view.jaw.GetChild(0)
                    .GetComponent<MeshFilter>()
                    .sharedMesh.name.EndsWith(" / anatomy 15")
                && dragon
                    .view.torso.GetChild(0)
                    .GetComponent<MeshFilter>()
                    .sharedMesh.name.EndsWith(" / anatomy 13");
            checks["air_anatomy_" + level] = separate;
            Vector3[] first = null;
            var start = dragon.view.wings[0].localRotation;
            bool bound = false;
            float settle = 0,
                curl = 0;
            Debug.Log($"REALM_START {level} {t.name} frame={atlasFrame}");
            for (int i = 0; i < 1800 && !t.finished; i++)
            {
                // Let the first echo finish before the charged stagger. The roost
                // sweep exercises the complementary interrupted dive on every world.
                int engage =
                    level == 1 ? 128
                    : level == 3 ? 130
                    : 119;
                GamepadState state = i < engage ? default : DemoCommand(t, i - engage);
                bool record = film && i < 276;
                if (film)
                    t.clean = record && (i < 74 || i >= 104 && i < 161);
                if (!record && i % 4 != 3)
                    PadFeed(pad, state, 1f / AtlasRate);
                else
                {
                    InputSystem.QueueStateEvent(pad, state);
                    yield return null;
                    yield return atlasEnd;
                    if (record)
                        CaptureFieldFrame();
                    if (i % 24 == 11 || i == 3 || i == 63 || i == 87 || i == 111)
                        RealmShot($"realm{level}-{i:D4}");
                }
                if (dragon.view != null && !dragon.dead)
                {
                    load = Mathf.Max(load, dragon.view.MaxFlex);
                    settle = Mathf.Max(settle, dragon.view.PeakSettle);
                    curl = Mathf.Max(curl, dragon.view.PeakCurl);
                    if (!bound && load > .29f)
                        bound = dragon.view.CheckBindings();
                    flinch = Mathf.Max(flinch, dragon.view.Responses);
                    var wing = dragon.view.wings;
                    // Same homologous wrist landmark on all three sails, in world units.
                    var wrist = new Vector3(1.585f, .32f, .96f);
                    maxSpan = Mathf.Max(
                        maxSpan,
                        Vector3.Distance(
                            wing[0].TransformPoint(new Vector3(-wrist.x, wrist.y, wrist.z)),
                            wing[1].TransformPoint(wrist)
                        )
                    );
                    var echo = dragon.echo;
                    if (echo != null && dragon.dragon.dives == 1)
                    {
                        first ??= (Vector3[])echo.nodes.Clone();
                        footprint &=
                            echo.count == (level == 3 ? 8 : 5)
                            && echo.biome == (SurfaceEcology.Biome)(level - 1);
                        for (int node = 0; node < echo.count; node++)
                        {
                            var center = first[node];
                            footprint &=
                                echo.Contains(center, t.up, node)
                                && !echo.Contains(center + t.up * 6, t.up, node)
                                && !echo.Contains(center + t.forward * 3, t.up, node)
                                && center == echo.nodes[node];
                        }
                        completed |= echo.fired == echo.count && echo.count > 0;
                    }
                    peak = Mathf.Max(peak, dragon.dragon.height);
                    spread = Mathf.Max(
                        spread,
                        Quaternion.Angle(start, dragon.view.wings[0].localRotation)
                    );
                    landed |= dragon.dragon.dives > 0 && dragon.dragon.height < .23f;
                }
            }
            Debug.Log(
                $"REALM_END {level} {t.name} peak={peak} stroke={spread} dives={dragon.dragon.dives} landed={landed} hp={health} clear={t.victory}"
            );
            checks["air_articulation_" + level] = curl > 8 && settle > .09f;
            Debug.Log($"AIR_SETTLE {level} curl={curl} settle={settle} rebound={basin.Rebound}");
            checks["air_muscles_" + level] = bound;
            checks["air_load_" + level] = load > .29f && flinch > 0;
            checks["air_fracture_" + level] =
                basin.Broken > 0 && basin.Bounced > 0 && basin.ScarArea > 100;
            checks["air_move_" + level] =
                (int)dragon.cast.move == level + 2
                && dragon.cast.releases > 0
                && dragon.cast.ValidArea(t.up);
            Debug.Log(
                $"AIR_PROOF {level} move={dragon.cast.move} peak={load} recoil={flinch} broken={basin.Broken} bounce={basin.Bounced} scar={basin.ScarArea}"
            );
            checks["regional_impacts_" + level] =
                basin != null && basin.Impacts >= (level == 3 ? 8 : 5);
            checks["anchored_echo_" + level] = first != null && footprint;
            checks["echo_complete_" + level] = completed;
            checks["wrist_span_" + level] = maxSpan > 13;
            Debug.Log(
                $"TITAN {level} max wrist span={maxSpan:F2} echo={completed} footprint={footprint}"
            );
            checks["real_flight_" + level] = peak > 6 && spread > 35;
            checks["dive_lands_" + level] = landed;
            checks["nest_guard_" + level] = t.reinforced;
            checks["clear_" + level] = t.victory && BestRealm == level;
            yield return null;
            yield return atlasEnd;
            RealmShot($"realm{level}-result");
            if (!t.victory)
                break;
            if (level < 3)
                RescueButton(pad, level == 1 ? GamepadButton.North : GamepadButton.South);
        }
        if (RealmBattle && rift.finished)
            RescueButton(pad, GamepadButton.East);
        checks["camera_restored"] = outsideFarPlane == 0 && cam.farClipPlane > 238;
        checks["return_home"] = !InTrial && voyagerPanel == VoyagerPanel.Home;
        checks["record_isolation"] =
            saved == PlayerPrefs.GetInt(DragonRecord, 0)
            && !File.Exists(CampaignPath(1))
            && !File.Exists(CampaignPath(2))
            && !File.Exists(CampaignPath(3));
        Controls.TestDevice = null;
        InputSystem.RemoveDevice(pad);
        SaveChecks("realm-checks.json", checks);
        if (film)
            EndFieldFilm(!checks.ContainsValue(false));
        else
            Application.Quit(checks.ContainsValue(false) ? 1 : 0);
    }
}
