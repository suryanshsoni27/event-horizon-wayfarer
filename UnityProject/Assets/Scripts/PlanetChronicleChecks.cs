using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public sealed partial class DefenseGame
{
    void ArriveAtStory(Port port)
    {
        expedition.ResetCrew();
        surface.Sync();
        ResetRover();
        cruising = landingAssist = cruiseBraking = paused = false;
        chartSystem = port.system;
        chartPort = port.index;
        var site = port.story.Landing(
            port.radius,
            PlanetExpedition.SurfaceSeed(port.seed, port.radius, expedition.LandscapeVersion)
        );
        player = Make(
            port.global - OriginGlobal + site.Point(StoryLanding.Pad, 0.65f),
            Vector3.zero
        );
        shipRotation = desiredRotation = site.Rotation;
        FloatingOrigin();
        Stream(true);
        rocket.SetPositionAndRotation(Pos(player), shipRotation);
        expedition.Status(player);
        GroundBoard();
        invulnerable = 10000;
        chapterBanner = toastTime = 0;
        StoryTick(0, true);
    }

    void MoveSurveyCrew(Vector3 at)
    {
        var site = storyStation.Planet.storySite;
        var crew = expedition.Capture();
        crew.onFoot = true;
        crew.foot = Make(at, Vector3.zero);
        crew.heading = site.Forward;
        crew.yaw = 0;
        crew.pitch = 7;
        expedition.Restore(crew);
        expedition.SetAim(at + site.Forward * 20);
        expedition.Status(player);
        surface.Sync();
        StoryTick(0, true);
    }

    void AtFieldDesk(Vector2 location)
    {
        MoveSurveyCrew(storyStation.World(location - Vector2.up * 1.45f, 1.15f));
    }

    IEnumerator StoryScreenshot(string name, int frames)
    {
        for (int i = 0; i < frames; i++)
            yield return null;
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(EvidenceDir(), name + ".png"));
        yield return new WaitForSecondsRealtime(0.18f);
    }

    IEnumerator ChronicleChecks()
    {
        yield return new WaitForSecondsRealtime(1);
        NewCampaign(3);
        preferences.quality = 2;
        ApplyPreferences();
        var checks = new Dictionary<string, bool>();
        var names = new HashSet<string>();
        var titles = new HashSet<string>();
        var sites = new HashSet<string>();
        var briefings = new HashSet<string>();
        var relics = new HashSet<string>();
        var objects = new HashSet<string>();
        var readings = new HashSet<string>();
        var resolutions = new HashSet<string>();
        var forms = new HashSet<int>();
        var regions = new HashSet<string>();
        var gravity = new HashSet<float>();
        int holes = 0;
        bool named = true,
            dry = true,
            reserved = true;
        foreach (var p in ports)
        {
            var s = p.story;
            if (p.hole)
            {
                if (s == null)
                    holes++;
                continue;
            }
            var t = s.Text;
            named &= t.id == p.system * 3 + p.index && p.name == t.name.ToUpperInvariant();
            relics.Add(t.relic);
            objects.Add(t.exhibit);
            names.Add(t.name);
            titles.Add(t.title);
            sites.Add(t.place);
            briefings.Add(t.brief);
            readings.Add(t.evidence);
            resolutions.Add(t.endA);
            resolutions.Add(t.endB);
            forms.Add(s.Form);
            regions.Add(s.Region);
            gravity.Add(s.Gravity);
            var site = s.Landing(
                p.radius,
                PlanetExpedition.SurfaceSeed(p.seed, p.radius, expedition.LandscapeVersion)
            );
            foreach (
                var point in new[]
                {
                    StoryLanding.Pad,
                    StoryLanding.Log,
                    StoryLanding.Monument,
                    StoryLanding.Launcher,
                    StoryLanding.Left,
                    StoryLanding.RightDesk,
                }
            )
            {
                var ground = site.Point(point);
                dry &= ground.magnitude > p.radius;
                reserved &= site.Reserved(ground, 0);
            }
        }
        checks["all_96_catalog_destinations_have_unique_names"] = named && names.Count == 96;
        checks["all_96_have_distinct_titles_places_and_openings"] =
            titles.Count == 96 && sites.Count == 96 && briefings.Count == 96;
        checks["all_96_have_unique_evidence_and_192_written_endings"] =
            readings.Count == 96 && resolutions.Count == 192;
        checks["named_museum_pieces_on_all_planets"] = relics.Count == 96 && objects.Count == 9;
        checks["all_32_black_holes_keep_separate_atlas_destinations"] =
            holes == 32 && ports[3].name == "UMBRA";
        checks["twelve_geologies_and_six_landmark_families"] =
            regions.Count == 12 && forms.Count == 6;
        checks["gravity_varies_between_charted_planets"] =
            gravity.Count > 25 && expedition.RegionalGravity;
        checks["charted_story_desks_and_pads_above_sea_level"] = dry;
        checks["all_story_routes_reserved_for_walkers_and_rovers"] = reserved;
        var f = PlanetStory.For("-34/892", 2);
        checks["frontier_name_story_and_identity_survive_slot_reuse"] =
            f.Text.name == PlanetStory.For("-34/892", 2).Text.name
            && f.Key != PlanetStory.For("-35/892", 2).Key
            && f.Text.name != PlanetStory.For("-34/893", 2).Text.name
            && f.Text.name != PlanetStory.For("-34/892", 1).Text.name;
        var visit = new PlanetStory.Visit { key = f.Key, stage = 2 };
        checks["old_saves_and_valid_frontier_visits_accepted"] =
            PlanetStory.ValidVisits(null)
            && PlanetStory.ValidVisits(new List<PlanetStory.Visit> { visit });
        checks["duplicate_unknown_and_invalid_journal_entries_rejected"] =
            !PlanetStory.ValidVisits(new List<PlanetStory.Visit> { visit, visit })
            && !PlanetStory.ValidVisits(
                new List<PlanetStory.Visit>
                {
                    new PlanetStory.Visit { key = "CORE32:9", stage = 1 },
                }
            )
            && !PlanetStory.ValidVisits(
                new List<PlanetStory.Visit>
                {
                    new PlanetStory.Visit { key = f.Key, stage = 8 },
                }
            );
        var pad = InputSystem.AddDevice<Gamepad>();
        Controls.TestDevice = pad;
        for (int i = 0; i < 6; i++)
        {
            var port = ports[(i / 3) * 4 + i % 3];
            ArriveAtStory(port);
            var st = storyStation;
            checks["ship_crew_and_named_site_" + i] =
                GroundActive
                && st != null
                && surface.Current != null
                && surface.Current.name == port.name
                && st.Planet.story.Text.place == port.story.Text.place;
            if (st == null)
                continue;
            var site = st.Planet.storySite;
            checks["native_gravity_matches_atlas_" + i] =
                Mathf.Abs(
                    (float)(st.Planet.body.mu / (port.radius * port.radius)) - port.story.Gravity
                ) < 0.001f;
            var mat = st.Planet.owned.Find(m =>
                m != null && m.shader.name == "Orbit/PlanetSurface"
            );
            checks["regional_material_and_contact_" + i] =
                mat != null
                && mat.GetFloat("_RegionDetail") == 1
                && (
                    st.Resolve(st.World(StoryLanding.Monument, 3), 0.45f)
                    - st.World(StoryLanding.Monument, 3)
                ).sqrMagnitude > 1;
            var rockground = st.World(new Vector2(8, 30), 0.10f);
            checks["walkable_scanned_rock_surfaces_" + i] =
                st.OutcropCount == 5
                && (
                    (st.Resolve(rockground, 0.46f) - rockground).magnitude > 0.6f
                    || (
                        st.Resolve(st.World(new Vector2(15, 24), 0.1f), 0.46f)
                        - st.World(new Vector2(15, 24), 0.1f)
                    ).magnitude > 0.6f
                );
            AtFieldDesk(StoryLanding.Log);
            if (i < 3)
            {
                HoldPortAction(pad);
                checks["witness_log_uses_normal_controller_binding_" + i] = storyVisit?.stage == 1;
                AtFieldDesk(StoryLanding.Left);
                HoldPortAction(pad);
                checks["decision_cannot_bypass_investigation_" + i] = storyVisit?.stage == 1;
                AtFieldDesk(StoryLanding.Launcher);
                HoldPortAction(pad);
                checks["launcher_uses_native_fixed_steps_" + i] = st.InFlight && st.NativeSteps > 0;
                if (i == 0)
                {
                    bool reloaded = SaveCampaign() && LoadCampaign(3);
                    StoryTick(0, true);
                    st = storyStation;
                    checks["midflight_reload_keeps_testimony_and_resets_launcher"] =
                        reloaded
                        && storyVisit?.stage == 1
                        && st != null
                        && !st.InFlight
                        && !st.SampleReady;
                    AtFieldDesk(StoryLanding.Launcher);
                    HoldPortAction(pad);
                }
                Vector3 start = st.SampleWorld,
                    local = start - st.Root.position;
                if (i == 1)
                    RebaseOrigin(new Vector3(320, -80, 240));
                checks["capsule_position_stays_relative_to_planet_" + i] =
                    Vector3.Distance(local, st.SampleWorld - st.Root.position) < 0.05f;
                float rise = 0;
                for (int j = 0; j < 900 && st.InFlight; j++)
                {
                    PadFeed(pad, new GamepadState(), 0.025f);
                    rise = Mathf.Max(
                        rise,
                        Vector3.Dot(st.SampleWorld - st.Root.position - local, site.Up)
                    );
                }
                checks["capsule_rises_and_lands_on_native_terrain_" + i] =
                    st.SampleReady && st.NativeSteps > 80 && rise > 1;
                if (st.SampleReady)
                {
                    MoveSurveyCrew(st.SampleWorld + site.Up * 0.82f);
                    HoldPortAction(pad);
                }
                checks["recovery_reveals_evidence_and_both_terminals_" + i] =
                    storyVisit?.stage == 2 && st.LeftLit && st.RightLit;
                if (i == 1 && storyVisit?.stage == 2)
                {
                    surface.Journal = true;
                    yield return StoryScreenshot("chronicle-journal", 6);
                    surface.Journal = false;
                }
                float science = civilization.science;
                bool chooseA = i != 1;
                AtFieldDesk(chooseA ? StoryLanding.Left : StoryLanding.RightDesk);
                HoldPortAction(pad);
                HoldPortAction(pad);
                checks["one_payout_and_chosen_ending_" + i] =
                    storyVisit?.stage == (chooseA ? 3 : 4)
                    && Mathf.Abs(civilization.science - science - 25) < 0.01f
                    && st.LeftLit == chooseA
                    && st.RightLit != chooseA;
                bool restored = LoadCampaign(3);
                StoryTick(0, true);
                checks["return_to_site_remembers_the_choice_" + i] =
                    restored
                    && storyVisit?.stage == (chooseA ? 3 : 4)
                    && storyStation.LeftLit == chooseA;
            }
            if (storyStation == null)
                continue;
            AtFieldDesk(StoryLanding.Log);
            chapterBanner = toastTime = 0;
            civilFilmCamera = storyPhoto = true;
            civilFilmAt = storyStation.World(new Vector2(-15, 8), 3.35f);
            civilFilmLook = storyStation.World(StoryLanding.Monument, 3.7f);
            civilFilmClearance = 1.5f;
            yield return StoryScreenshot("chronicle-landmark-" + i, 36);
            checks["field_archivist_animates_at_site_" + i] = storyStation.ArchivistPoses > 0;
            mat = storyStation.Planet.owned.Find(m =>
                m != null && m.shader.name == "Orbit/PlanetSurface"
            );
            checks["scanned_climate_maps_or_temperate_meadow_" + i] =
                i % 3 == 0
                || mat != null
                    && mat.GetFloat("_FieldGround") == 1
                    && mat.GetTexture("_GrassNormal")?.name
                        == (i % 3 == 1 ? "riverbed_surface" : "wind_snow_surface");
            if (i == 0)
            {
                var exhibit = StoryLanding.Log + new Vector2(-2.1f, 0);
                civilFilmAt = storyStation.World(exhibit + new Vector2(-1.55f, -2.15f), 1.65f);
                civilFilmLook = storyStation.World(exhibit, 1.37f);
                civilFilmClearance = 1.05f;
                yield return StoryScreenshot("chronicle-relic", 14);
            }
            civilFilmCamera = storyPhoto = false;
            if (i == 3)
                yield return StoryScreenshot("chronicle-gameplay", 18);
        }
        var expected = ports[1];
        chartSystem = 0;
        chartPort = 1;
        ArriveAtStory(expected);
        expedition.ResetCrew();
        surface.Sync();
        var layout = expected.story.Landing(
            expected.radius,
            PlanetExpedition.SurfaceSeed(
                expected.seed,
                expected.radius,
                expedition.LandscapeVersion
            )
        );
        var padSurface = layout.Point(StoryLanding.Pad);
        player = Make(
            expected.global - OriginGlobal - layout.Up * (expected.radius + 3800),
            Vector3.zero
        );
        EngageRoute();
        checks["atlas_plots_clear_approach_to_the_named_field_station"] =
            cruising
            && WorldDistance(
                routeGlobal,
                expected.global + padSurface + padSurface.normalized * 330
            ) < 0.05f;
        cruising = false;
        chartOpen = true;
        paused = true;
        chapterBanner = toastTime = 0;
        yield return StoryScreenshot("chronicle-atlas", 12);
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "--chronicles-film") >= 0)
            yield return ChronicleTour(pad);
        InputSystem.RemoveDevice(pad);
        Controls.TestDevice = null;
        Controls.Poll();
        var report = SurfaceJSON(checks);
        File.WriteAllText(Path.Combine(EvidenceDir(), "chronicles-runtime-checks.json"), report);
        Debug.Log("PLANET_CHRONICLES_QA " + report);
        Application.Quit();
    }
}
