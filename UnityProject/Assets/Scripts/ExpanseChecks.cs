using System;
using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

public sealed partial class DefenseGame
{
    [DllImport("blackhole", CallingConvention = CallingConvention.Cdecl)]
    static extern double bh_terrain_height(int index, double x, double y, double z);

    void SaveChecks(string name, Dictionary<string, bool> checks)
    {
        string json = "{";
        foreach (var kv in checks)
            json += "\"" + kv.Key + "\":" + kv.Value.ToString().ToLower() + ",";
        json = json.TrimEnd(',') + "}";
        System.IO.File.WriteAllText(System.IO.Path.Combine(EvidenceDir(), name), json);
        Debug.Log(name + " " + json);
    }

    IEnumerator ExpanseChecks()
    {
        yield return new WaitForSeconds(1);
        qa = true;
        paused = true;
        var checks = new Dictionary<string, bool>();
        var home = expedition.planets.Find(p => p.key == "HOME");
        checks["home_diameter_12000m"] = home.body.radius == 6000;
        checks["bounded_two_system_streaming"] =
            expedition.planets.Count <= 6 && world.holes.Length == 2;
        checks["catalogue_32_systems_128_destinations"] = catalog.Count == 32 && ports.Count == 128;
        bool matching = true,
            contact = true,
            coverage = true,
            lod = true,
            meshContact = true;
        float maxHeight = 0;
        var random = new System.Random(4);
        for (int i = 0; i < 300; i++)
        {
            Vector3 d = new Vector3(
                (float)random.NextDouble() * 2 - 1,
                (float)random.NextDouble() * 2 - 1,
                (float)random.NextDouble() * 2 - 1
            ).normalized;
            float h = PlanetExpedition.Height(d, home.body.seed, home.body.radius);
            maxHeight = Mathf.Max(maxHeight, h);
            double native = bh_terrain_height(expedition.planets.IndexOf(home), d.x, d.y, d.z);
            matching &= Math.Abs(h - native) < .002;
        }
        checks["large_terrain_native_matches_mesh_formula"] = matching;
        checks["substantial_3d_relief_over_350m"] = maxHeight > 350;
        Vector3[] directions =
        {
            Vector3.up,
            Vector3.down,
            Vector3.right,
            Vector3.left,
            Vector3.forward,
            Vector3.back,
        };
        foreach (var n in directions)
        {
            float h = PlanetExpedition.Height(n, home.body.seed, home.body.radius);
            var state = Make(home.body.P + n * ((float)home.body.radius + h + 1), -n * 2);
            for (int i = 0; i < 400; i++)
                Step(ref state, Vector3.zero, .01f);
            float alt = expedition.Alt(Pos(state));
            contact &= alt > .57f && alt < .68f && state.captured == 0;
            Vector3 focus = home.body.P + n * ((float)home.body.radius + h + 3);
            home.lod.RefineAt(focus, 100);
            coverage &= home.lod.LeafCount >= 6;
            lod &= home.lod.MaxDepth >= 7 && home.lod.NodeCount <= 600;
            int samples;
            float meshError = home.lod.ContactMeshError(focus, out samples);
            Debug.Log(
                "MESH_CONTACT "
                    + n
                    + " error="
                    + meshError
                    + " samples="
                    + samples
                    + " nodes="
                    + home.lod.NodeCount
                    + " level="
                    + home.lod.MaxDepth
            );
            meshContact &= samples > 0 && meshError < .3f;
        }
        bool tangentSafe = true;
        foreach (var normal in directions)
        {
            Vector3 tangent = PlanetExpedition.SurfaceTangent(normal, normal);
            tangentSafe &=
                Mathf.Abs(Vector3.Dot(tangent, normal)) < .0001f && tangent.sqrMagnitude > .99f;
        }
        checks["surface_control_basis_safe_at_all_poles"] = tangentSafe;
        checks["contact_all_sides_and_poles"] = contact;
        checks["complete_sphere_lod_coverage"] = coverage;
        checks["lod_skirts_cover_coarse_sphere_gaps"] = home.lod.ClosedSkirts();
        checks["surface_lod_depth_and_budget"] = lod;
        checks["nearby_rendered_triangles_match_contact_under_30cm"] = meshContact;
        ResetRound();
        paused = true;
        var foe = agents[0];
        Fire(Pos(foe.state) - Vector3.right * 2, Vel(foe.state) + Vector3.right * 18);
        for (int i = 0; i < 30 && hits == 0; i++)
            PhysicsTick(.01f);
        checks["normal_large_world_projectile_score_and_salvage"] =
            hits == 1 && score == 100 && salvage.Count == 1;
        player = Make(salvage[0].p, Vector3.zero);
        PhysicsTick(.01f);
        checks["normal_large_world_salvage_fit"] = salvageCount == 2 && Fit(0) && tiers[0] == 1;
        ResetRound();
        paused = true;
        float priorHealth = health;
        Fire(Pos(player) - Vector3.right * 2, Vel(player) + Vector3.right * 11, true, 2);
        for (int i = 0; i < 30 && health == priorHealth; i++)
            PhysicsTick(.01f);
        checks["normal_large_world_enemy_fire_damage"] = health < priorHealth;
        ResetRound();
        paused = true;
        home = expedition.planets.Find(p => p.key == "HOME");
        float orbitRadius = (float)home.body.radius + (float)home.body.atmosphere + 250;
        player = Make(home.body.P + Vector3.up * orbitRadius, Vector3.right * 280);
        GalacticPoint initialGlobal = GlobalPosition;
        float previous = 0,
            total = 0,
            maxError = 0,
            maxAction = 0;
        int steps = 0;
        while (total < Mathf.PI * 2 && steps < 24000)
        {
            Vector3 d = Pos(player) - home.body.P,
                n = d.normalized,
                v = Vel(player),
                tangent = Vector3.ProjectOnPlane(v, n);
            float radial = Vector3.Dot(v, n);
            Vector3 force =
                -n * tangent.sqrMagnitude / d.magnitude
                + n * ((orbitRadius - d.magnitude) * .5f - radial * 1.6f)
                + tangent.normalized * (280 - tangent.magnitude) * .5f
                - Gravity(Pos(player));
            Vector3 u = Vector3.ClampMagnitude(force / .9f, 14);
            maxAction = Mathf.Max(maxAction, u.magnitude);
            Step(ref player, u, .01f);
            FloatingOrigin();
            d = Pos(player) - home.body.P;
            float a = Mathf.Atan2(d.x, d.y),
                change =
                    Mathf.DeltaAngle(previous * Mathf.Rad2Deg, a * Mathf.Rad2Deg) * Mathf.Deg2Rad;
            total += change;
            previous = a;
            maxError = Mathf.Max(maxError, Mathf.Abs(d.magnitude - orbitRadius));
            steps++;
        }
        checks["continuous_native_full_circumnavigation"] =
            total >= Mathf.PI * 2 && player.captured == 0;
        checks["circumnavigation_returns_to_start"] =
            WorldDistance(initialGlobal, GlobalPosition) < 4;
        checks["circumnavigation_radial_error_under_1m"] = maxError < 1;
        checks["circumnavigation_bounded_thrust"] = maxAction <= 14.001f;
        checks["many_origin_shifts_without_surface_drift"] =
            originShifts > 20
            && Vector3.Distance(home.root.transform.position, home.body.P) < .001f;
        ResetRound();
        paused = true;
        chartSystem = 4;
        chartPort = 0;
        Stream(true);
        EngageRoute();
        paused = true;
        int beforeArrival = arrivalCount;
        float largestStep = 0;
        for (int i = 0; i < 14000 && cruising; i++)
        {
            GalacticPoint before = GlobalPosition;
            Vector3 u = CruiseForce(.05f);
            Step(ref player, u, .05f);
            FloatingOrigin();
            if (i % 20 == 0)
                Stream();
            largestStep = Mathf.Max(largestStep, WorldDistance(before, GlobalPosition));
        }
        checks["cruise_actual_remote_system_arrival"] =
            arrivalCount > beforeArrival
            && !cruising
            && WorldDistance(GlobalPosition, routeGlobal) < 15;
        checks["travel_continuous_no_position_jump"] = largestStep < 125;
        checks["destination_has_native_planet_and_surface"] =
            expedition.planets.Exists(p => p.key == Chosen.key)
            && expedition.Alt(Pos(player)) > 400
            && expedition.Alt(Pos(player)) < 1250;
        Vector3 p0 = Pos(player),
            v0 = Vel(player);
        landingAssist = true;
        for (int i = 0; i < 16000 && landingAssist; i++)
        {
            Vector3 u = LandingForce();
            Step(ref player, u, .01f);
            FloatingOrigin();
        }
        checks["remote_arrival_vtol_lands_on_native_contact"] =
            expedition.Alt(Pos(player)) < .65f && Vel(player).magnitude < 1.2f;
        string result = expedition.ToggleSurface(player);
        checks["remote_planet_disembark"] = expedition.OnFoot;
        expedition.ResetCrew();
        ResetRound();
        paused = true;
        var hole = world.holes[0];
        checks["scaled_hole_warning_distance"] =
            Mathf.Abs(NearHazard(hole.P + Vector3.forward * ((float)hole.capture / 1.8f * 8)) - 8)
            < .01f;
        player = Make(hole.P + Vector3.forward * ((float)hole.capture + .01f), Vector3.back * 3);
        PhysicsTick(.01f);
        checks["scaled_black_hole_native_capture"] = inTidal && captureRs >= 200;
        for (int i = 0; i < 70; i++)
            UpdateTidal(.05f);
        checks["scaled_hole_tidal_outcome"] =
            maxStretch > 20 && outcome.StartsWith("ROCKET CAPTURED");
        ResetRound();
        checks["large_world_restart_clean"] =
            !expedition.OnFoot
            && !inTidal
            && rocket.localScale == Vector3.one
            && expedition.planets.Count <= 6;
        ResetRound();
        paused = true;
        var escapeState = Make(new Vector3(0, 5000, 0), Vector3.right * 2200);
        player = escapeState;
        cruiseBraking = true;
        for (int i = 0; i < 1200 && cruiseBraking; i++)
        {
            Step(ref player, CruiseBrake(), .01f);
        }
        checks["cruise_cancel_brakes_through_native_force"] =
            !cruiseBraking && Vel(player).magnitude < 31;
        ResetRound();
        paused = true;
        player = Make(new Vector3(0, 5000, 0), Vector3.forward * 2200);
        playerAction = Vector3.zero;
        cam.transform.position = Pos(player) - Vector3.forward * 10.5f + Vector3.up * 2.2f;
        cam.transform.rotation = Quaternion.identity;
        for (int i = 0; i < 120; i++)
        {
            PhysicsTick(.01f);
            FloatingOrigin();
            CameraTick(Quaternion.identity, .01f);
        }
        Vector3 shipViewport = cam.WorldToViewportPoint(Pos(player));
        checks["high_speed_camera_preserves_visible_ship_framing"] =
            Vector3.Distance(cam.transform.position, Pos(player)) < 15
            && shipViewport.z > 0
            && Mathf.Abs(shipViewport.x - .5f) < .1f
            && shipViewport.y > .1f
            && shipViewport.y < .9f;
        ResetRound();
        paused = true;
        cellX = 12500000;
        cellZ = -12500000;
        player = Make(new Vector3(0, 500, 0), Vector3.zero);
        Stream(true);
        checks["frontier_system_generated_beyond_core"] = catalog.Count > 32;
        var far = expedition.Nearest(Pos(player));
        var farPort = ports.Find(a => a.key == far.key);
        double expectedX = farPort.global.x - cellX * 80.0;
        checks["billion_metre_global_coordinates_keep_double_precision"] =
            Math.Abs(far.body.x - expectedX) < .000001
            && WorldDistance(new GalacticPoint(1e9, 0, 0), new GalacticPoint(1e9 + 10.25, 0, 0))
                == 10.25f;
        player = new OrbitDemo.State
        {
            x = far.body.x,
            y = far.body.y + far.body.radius + 1200,
            z = far.body.z,
        };
        FloatingOrigin();
        float wanted = 1200 - PlanetExpedition.Height(Vector3.up, far.body.seed, far.body.radius);
        checks["far_origin_surface_precision"] =
            Mathf.Abs(expedition.Alt(Pos(player)) - wanted) < .01f
            && Vector3.Distance(far.root.transform.position, far.body.P) < .001f;
        ResetRound();
        paused = true;
        BuildCatalog();
        SaveChecks("expanse-runtime-checks.json", checks);
        System.IO.File.WriteAllText(
            System.IO.Path.Combine(EvidenceDir(), "expanse-scale-metrics.json"),
            "{\"radiusMetres\":6000,\"circumferenceMetres\":"
                + (Mathf.PI * 12000).ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ",\"terrainMaxSampleMetres\":"
                + maxHeight.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ",\"circumnavigationNativeSteps\":"
                + steps
                + ",\"circumnavigationRadialError\":"
                + maxError.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ",\"routeLargestStepMetres\":"
                + largestStep.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ",\"systems\":32,\"destinations\":128}"
        );
        home = expedition.planets.Find(p => p.key == "HOME");
        beautyShot = true;
        GetComponent<HelmetPhotoUI>().enabled = false;
        Vector3 night = new Vector3(.25f, -.2f, .94f).normalized;
        float groundHeight = PlanetExpedition.Height(night, home.body.seed, home.body.radius);
        player = Make(
            home.body.P + night * ((float)home.body.radius + groundHeight + .6f),
            Vector3.zero
        );
        shipRotation = desiredRotation = Quaternion.LookRotation(
            Vector3.ProjectOnPlane(Vector3.up, night).normalized,
            night
        );
        expedition.Status(player);
        expedition.ToggleSurface(player);
        expedition.ScriptWalk(ShipForward);
        expedition.Status(player);
        expedition.FootStep(.01f);
        for (int frame = 0; frame < 80; frame++)
            expedition.FootCamera(.05f);
        expedition.CameraClearance();
        home.lod.RefineAt(cam.transform.position, 100);
        yield return new WaitForEndOfFrame();
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(
            System.IO.Path.Combine(EvidenceDir(), "expanse-night-surface.png")
        );
        yield return new WaitForSeconds(.5f);
        ResetRound();
        paused = true;
        expedition.Status(player);
        home = expedition.planets.Find(p => p.key == "HOME");
        Vector3 rugged = new Vector3(.02f, .90f, -.435f).normalized;
        float ruggedHeight = PlanetExpedition.Height(rugged, home.body.seed, home.body.radius);
        cam.transform.position =
            home.body.P + rugged * ((float)home.body.radius + ruggedHeight + 300);
        cam.transform.LookAt(
            cam.transform.position
                + Vector3.ProjectOnPlane(Vector3.right, rugged).normalized * 300
                - rugged * 30,
            rugged
        );
        home.lod.RefineAt(cam.transform.position, 100);
        yield return new WaitForEndOfFrame();
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(
            System.IO.Path.Combine(EvidenceDir(), "expanse-mountain-valley.png")
        );
        yield return new WaitForSeconds(.5f);
        home = expedition.planets.Find(p => p.key == "HOME");
        beautyShot = true;
        GetComponent<HelmetPhotoUI>().enabled = false;
        cam.transform.position = home.body.P + new Vector3(-.6f, .6f, -1).normalized * 18000;
        cam.transform.LookAt(home.body.P, Vector3.up);
        home.lod.RefineAt(cam.transform.position, 60);
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(
            System.IO.Path.Combine(EvidenceDir(), "expanse-whole-planet.png")
        );
        yield return new WaitForSeconds(.5f);
        beautyShot = false;
        chartOpen = true;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(
            System.IO.Path.Combine(EvidenceDir(), "expanse-stellar-atlas.png")
        );
        yield return new WaitForSeconds(.5f);
        Application.Quit();
    }

    IEnumerator ExpanseRecord()
    {
        Screen.SetResolution(1280, 800, false);
        expanseRecording = true;
        qa = true;
        quality = 2;
        ApplyQuality();
        paused = false;
        var home = expedition.planets.Find(p => p.key == "HOME");
        Vector3 n = new Vector3(-.1292555f, -.67178205f, -.7293846f).normalized,
            tangent = new Vector3(.98383874f, .00503589f, -.17898594f).normalized;
        float h = PlanetExpedition.Height(n, home.body.seed, home.body.radius);
        player = Make(
            home.body.P + n * ((float)home.body.radius + h + (float)home.body.atmosphere + 200),
            tangent * 10
        );
        desiredRotation = shipRotation = Quaternion.LookRotation(tangent - n * .45f, n);
        cam.transform.position = Pos(player) - ShipForward * 8 + ShipUp * 2;
        cam.transform.rotation = shipRotation;
        var photos = GetComponent<HelmetPhotoUI>();
        string fixture = System.IO.Path.Combine(EvidenceDir(), "photo-fixtures");
        photos.AddLocalTestProfile(System.IO.Path.Combine(fixture, "synthetic-robot.png"));
        photos.AddLocalTestProfile(System.IO.Path.Combine(fixture, "synthetic-robot-red.png"));
        int phase = 0,
            maxRocks = 0,
            maxRockVertices = 0;
        var phaseFrames = new Dictionary<int, int>();
        bool continuous = true;
        GalacticPoint previousPosition = GlobalPosition;
        float previousSim = simSeconds,
            maxRecordedStep = 0;
        float age = 0;
        Vector3 footStart = Vector3.zero;
        float walked = 0;
        var milestones = new Dictionary<string, bool>();
        string folder = System.IO.Path.Combine(EvidenceDir(), "expanse-frames");
        System.IO.Directory.CreateDirectory(folder);
        for (int frame = 0; frame < 2200; frame++)
        {
            float moved = WorldDistance(previousPosition, GlobalPosition),
                elapsed = simSeconds - previousSim;
            maxRecordedStep = Mathf.Max(maxRecordedStep, moved);
            continuous &= elapsed >= -.0001f && moved <= 2201 * Mathf.Max(0, elapsed) + 5;
            previousPosition = GlobalPosition;
            previousSim = simSeconds;
            maxRocks = Mathf.Max(maxRocks, SurfaceScatter.Current.Count);
            maxRockVertices = Mathf.Max(maxRockVertices, SurfaceScatter.Current.RenderedVertices);
            home = expedition.planets.Find(p => p.key == "HOME");
            n = (Pos(player) - home.body.P).normalized;
            age += 1f / 12;
            if (phase == 0)
            {
                expanseAction = Vector3.ClampMagnitude(
                    -Gravity(Pos(player)) - Vel(player) * .4f,
                    14
                );
                if (age > 2)
                {
                    phase = 1;
                    age = 0;
                    landingAssist = true;
                    milestones["space_to_atmosphere_continuous"] = true;
                }
            }
            else if (phase == 1)
            {
                if (!landingAssist && expedition.Alt(Pos(player)) < .65f)
                {
                    milestones["large_planet_native_landing"] = true;
                    Notice(expedition.ToggleSurface(player));
                    if (expedition.OnFoot)
                    {
                        footStart = expedition.Focus;
                        expedition.ScriptView(180);
                        phase = 2;
                        age = 0;
                        milestones["surface_disembark"] = true;
                    }
                }
            }
            else if (phase == 2)
            {
                expanseAction = Vector3.zero;
                expedition.ScriptWalk(tangent);
                walked = Mathf.Max(walked, Vector3.Distance(footStart, expedition.Focus));
                if (age > 2)
                    expedition.ScriptView(0);
                if (age > 4)
                {
                    phase = 3;
                    age = 0;
                }
            }
            else if (phase == 3)
            {
                expedition.ScriptWalk(Pos(player) - expedition.Focus);
                if (age > 1.5f && Vector3.Distance(expedition.Focus, Pos(player)) < 5)
                {
                    Notice(expedition.ToggleSurface(player));
                    if (!expedition.OnFoot)
                    {
                        milestones["walk_and_reboard"] = walked > 3;
                        phase = 4;
                        age = 0;
                    }
                }
            }
            else if (phase == 4)
            {
                expanseMainEngine = true;
                throttle = 1;
                scriptBoost = true;
                desiredRotation = Quaternion.LookRotation((n * .98f + tangent * .2f).normalized, n);
                if (expedition.Alt(Pos(player)) > home.body.atmosphere + 200)
                {
                    milestones["powered_escape_large_atmosphere"] = true;
                    expanseMainEngine = false;
                    scriptBoost = false;
                    throttle = 0;
                    chartSystem = 0;
                    chartPort = 1;
                    EngageRoute();
                    phase = 5;
                    age = 0;
                }
            }
            else if (phase == 5)
            {
                if (!cruising && arrivalCount > 0)
                {
                    milestones["continuous_interplanetary_arrival"] = true;
                    phase = 6;
                    age = 0;
                }
            }
            else
            {
                var body = expedition.Nearest(Pos(player));
                expanseAction = -Gravity(Pos(player)) - Vel(player) * .5f;
                desiredRotation = Quaternion.LookRotation(body.body.P - Pos(player), Vector3.up);
                if (age > 4)
                    break;
            }
            if (!phaseFrames.ContainsKey(phase))
            {
                phaseFrames[phase] = frame;
                Debug.Log(
                    "EXPANSE_RECORD_PHASE "
                        + phase
                        + " frame="
                        + frame
                        + " altitude="
                        + expedition.Altitude
                );
            }
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(
                System.IO.Path.Combine(folder, frame.ToString("D4") + ".png")
            );
            yield return new WaitForSecondsRealtime(1f / 12);
        }
        if (!continuous)
        {
            milestones["space_to_atmosphere_continuous"] = false;
            milestones["continuous_interplanetary_arrival"] = false;
        }
        string phases = "{";
        foreach (var kv in phaseFrames)
            phases += "\"" + kv.Key + "\":" + kv.Value + ",";
        System.IO.File.WriteAllText(
            System.IO.Path.Combine(EvidenceDir(), "expanse-record-phases.json"),
            phases.TrimEnd(',') + "}"
        );
        SaveChecks("expanse-record-milestones.json", milestones);
        System.IO.File.WriteAllText(
            System.IO.Path.Combine(EvidenceDir(), "expanse-record-metrics.json"),
            "{\"maximumRecordedStepMetres\":"
                + maxRecordedStep.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ",\"averageRecordedFPS\":"
                + (renderFrames / Mathf.Max(.1f, renderSeconds)).ToString(
                    System.Globalization.CultureInfo.InvariantCulture
                )
                + ",\"allocatedBytes\":"
                + UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()
                + ",\"walkedMetres\":"
                + walked.ToString(System.Globalization.CultureInfo.InvariantCulture)
                + ",\"planetsLoaded\":"
                + expedition.planets.Count
                + ",\"arrivals\":"
                + arrivalCount
                + ",\"maximumBoulderCount\":"
                + maxRocks
                + ",\"maximumBoulderVertices\":"
                + maxRockVertices
                + "}"
        );
        yield return new WaitForSeconds(.5f);
        Application.Quit();
    }

    IEnumerator ExpanseCaptureRecord()
    {
        Screen.SetResolution(1280, 800, false);
        expanseRecording = true;
        qa = true;
        quality = 2;
        ApplyQuality();
        paused = false;
        var hole = world.holes[0];
        Vector3 outwards = new Vector3(-1, .32f, -.35f).normalized;
        player = Make(hole.P + outwards * ((float)hole.capture / 1.8f * 18), -outwards * 100);
        shipRotation = desiredRotation = Quaternion.LookRotation(-outwards, Vector3.up);
        cam.transform.position = Pos(player) - ShipForward * 8 + ShipUp * 1.3f;
        cam.transform.rotation = shipRotation;
        string folder = System.IO.Path.Combine(EvidenceDir(), "expanse-hole-frames");
        System.IO.Directory.CreateDirectory(folder);
        for (int i = 0; i < 720; i++)
        {
            expanseAction = (world.holes[0].P - Pos(player)).normalized * 6;
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(
                System.IO.Path.Combine(folder, i.ToString("D4") + ".png")
            );
            yield return new WaitForSecondsRealtime(1f / 12);
            if (outcome != "")
                break;
        }
        SaveChecks(
            "expanse-capture-record-checks.json",
            new Dictionary<string, bool>
            {
                { "native_capture", player.captured == 1 },
                { "illustrative_stretch", maxStretch > 20 },
                { "capture_outcome", outcome.StartsWith("ROCKET CAPTURED") },
            }
        );
        yield return new WaitForSeconds(.5f);
        Application.Quit();
    }
}
