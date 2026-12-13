using System.Collections.Generic;
using UnityEngine;

public sealed partial class DefenseGame
{
    enum FieldAction
    {
        None,
        ReadLog,
        Launch,
        Recover,
        SignA,
        SignB,
    }

    StoryStation storyStation;
    PlanetStory.Visit storyVisit;
    FieldAction fieldAction;
    float fieldHold;
    bool fieldLatched,
        storyPhoto;
    public bool StoryUsesInteract => fieldAction != FieldAction.None;

    PlanetStory.Visit FindVisit(PlanetStory story) =>
        voyager?.chronicles?.Find(v => v.key == story.Key);

    void ClearStorySite()
    {
        storyStation?.Dispose();
        storyStation = null;
        storyVisit = null;
        fieldAction = FieldAction.None;
        fieldHold = 0;
        fieldLatched = false;
    }

    void StoryTick(float dt, bool active)
    {
        if (voyager == null || !campaignStarted)
            return;
        Vector3 focus = GroundActive ? expedition.Focus : Pos(player);
        var planet = expedition.Nearest(focus);
        float radius = storyStation == null ? 335 : 395;
        if (
            planet?.storySite == null
            || (focus - planet.body.P - planet.storySite.Center).sqrMagnitude > radius * radius
        )
        {
            if (storyStation != null)
                ClearStorySite();
            return;
        }
        if (storyStation == null || storyStation.Planet != planet)
        {
            ClearStorySite();
            storyStation = new StoryStation(planet);
            storyVisit = FindVisit(planet.story);
        }
        if (!active || surface?.Journal == true || civilPlacing || HelmetPhotoUI.BlocksControls)
            return;
        int stage = storyVisit?.stage ?? 0;
        storyStation.Tick(dt, stage, focus);
        bool held = GroundActive && CrewInteract;
        var next = GroundActive ? NearbyFieldAction(focus, stage) : FieldAction.None;
        if (next != fieldAction || !held)
            fieldHold = 0;
        fieldAction = next;
        if (!held)
            fieldLatched = false;
        if (next == FieldAction.None)
        {
            fieldLatched = held;
            return;
        }
        if (!held || fieldLatched)
            return;
        fieldHold += dt;
        if (fieldHold < 0.65f)
            return;
        fieldHold = 0;
        fieldLatched = true;
        if (preferences.toggleInteract)
            interactionToggle = false;
        PerformFieldAction(next);
    }

    FieldAction NearbyFieldAction(Vector3 focus, int stage)
    {
        if (stage >= 3)
            return FieldAction.None;
        if (stage == 2)
        {
            if (Vector3.Distance(focus, storyStation.World(StoryLanding.Left, 1.1f)) < 2.9f)
                return FieldAction.SignA;
            if (Vector3.Distance(focus, storyStation.World(StoryLanding.RightDesk, 1.1f)) < 2.9f)
                return FieldAction.SignB;
            return FieldAction.None;
        }
        if (stage == 1 && storyStation.InFlight)
            return FieldAction.None;
        if (stage == 1 && storyStation.SampleReady)
            return Vector3.Distance(focus, storyStation.SampleWorld) < 3
                ? FieldAction.Recover
                : FieldAction.None;
        Vector2 target = stage == 0 ? StoryLanding.Log : StoryLanding.Launcher;
        return Vector3.Distance(focus, storyStation.World(target, 1.1f)) < 2.9f
            ? (stage == 0 ? FieldAction.ReadLog : FieldAction.Launch)
            : FieldAction.None;
    }

    void PerformFieldAction(FieldAction action)
    {
        var story = storyStation.Planet.story;
        var tale = story.Text;
        switch (action)
        {
            case FieldAction.ReadLog:
                if (voyager.chronicles == null)
                    voyager.chronicles = new List<PlanetStory.Visit>();
                storyVisit = new PlanetStory.Visit { key = story.Key, stage = 1 };
                voyager.chronicles.Add(storyVisit);
                Toast(tale.brief);
                break;
            case FieldAction.Launch:
                storyStation.Launch();
                voyagerAudio?.Cue("success", storyStation.World(StoryLanding.Launcher, 1.5f));
                return;
            case FieldAction.Recover:
                storyStation.Recovered();
                storyVisit.stage = 2;
                Toast(tale.evidence);
                break;
            case FieldAction.SignA:
            case FieldAction.SignB:
                storyVisit.stage = action == FieldAction.SignA ? 3 : 4;
                civilization.science = Mathf.Min(1000000, civilization.science + 25);
                Toast(storyVisit.stage == 3 ? tale.endA : tale.endB);
                break;
            default:
                return;
        }
        storyStation.Tick(0, storyVisit.stage);
        voyagerAudio?.Cue("success", expedition.Focus);
        SaveCampaign();
    }

    void StoryContacts(float dt)
    {
        if (storyStation == null)
            return;
        storyStation.Step(dt);
        if (GroundActive)
            expedition.ResolveStructure(storyStation.Resolve(expedition.Focus, 0.46f));
        Vector3 before = Pos(player);
        if ((before - storyStation.Root.position).sqrMagnitude > 75 * 75)
            return;
        Vector3 resolved = storyStation.Resolve(before, RoverDeployed ? 1.3f : 1.06f);
        if ((resolved - before).sqrMagnitude < 0.000001f)
            return;
        Vector3 normal = (resolved - before).normalized,
            vel = Vel(player);
        player = Make(resolved, vel - normal * Mathf.Min(0, Vector3.Dot(vel, normal)));
    }

    void DrawStoryPreview(Port destination)
    {
        var story = destination.story;
        var t = story.Text;
        int stage = FindVisit(story)?.stage ?? 0;
        Panel(new Rect(130, 583, 750, 198));
        VText(
            new Rect(151, 591, 710, 31),
            story.Region.ToUpperInvariant()
                + "   ·   "
                + (expedition.RegionalGravity ? story.Gravity : 2.4f).ToString("F2")
                + " m/s²",
            VoyagerFont.Small,
            vCyan,
            false
        );
        VText(new Rect(151, 621, 710, 47), t.title, VoyagerFont.Heading, vWhite, false);
        VText(new Rect(151, 674, 703, 79), t.brief, VoyagerFont.Small, vWhite, false);
        VText(
            new Rect(151, 747, 708, 32),
            t.place
                + "   /   "
                + (
                    stage >= 3 ? "Recorded"
                    : stage == 0 ? "Unexplored"
                    : "In progress"
                ),
            VoyagerFont.Small,
            vGold,
            false
        );
    }

    string FieldActionName(FieldAction action, PlanetStory.Tale t)
    {
        switch (action)
        {
            case FieldAction.ReadLog:
                return "Inspect " + t.relic;
            case FieldAction.Launch:
                return "Launch survey capsule";
            case FieldAction.Recover:
                return "Recover the field reading";
            case FieldAction.SignA:
                return t.actA;
            case FieldAction.SignB:
                return t.actB;
            default:
                return "";
        }
    }

    bool DrawStoryHUD()
    {
        if (storyStation == null || (!GroundActive && !RoverDeployed) || paused || outcome != "")
            return false;
        var t = storyStation.Planet.story.Text;
        int stage = storyVisit?.stage ?? 0;
        Vector3 focus = GroundActive ? expedition.Focus : Pos(player);
        float distance = Vector3.Distance(storyStation.Root.position, focus);
        if (distance > 115)
            return false;
        string objective;
        if (stage == 2)
        {
            VMarker(storyStation.World(StoryLanding.Left, 2.4f), t.actA, vCyan);
            VMarker(storyStation.World(StoryLanding.RightDesk, 2.4f), t.actB, vGold);
            objective =
                "Read the evidence in your journal. Choose a terminal to sign your decision.";
        }
        else if (stage >= 3)
            objective = stage == 3 ? t.endA : t.endB;
        else
        {
            bool sample = stage == 1 && (storyStation.InFlight || storyStation.SampleReady);
            Vector3 at = sample
                ? storyStation.SampleWorld
                : storyStation.World(stage == 0 ? StoryLanding.Log : StoryLanding.Launcher, 1.75f);
            string marker =
                stage == 0 ? t.relic.ToUpperInvariant()
                : sample ? "SURVEY CAPSULE"
                : "FIELD LAUNCHER";
            VMarker(at, marker, vGold);
            objective =
                stage == 0 ? "Visit the witness log at " + t.place
                : storyStation.InFlight ? "Follow the capsule until it touches down."
                : sample ? "Recover the reading from the capsule."
                : "Send a capsule from the field launcher.";
            objective += "   " + Range(Vector3.Distance(focus, at));
        }
        VBox(new Rect(1008, 127, 554, 193), new Color(0.012f, 0.033f, 0.050f, 0.94f));
        VText(
            new Rect(1027, 138, 515, 29),
            "PLANET STORY  /  " + storyStation.Planet.name,
            VoyagerFont.Small,
            vCyan,
            false
        );
        VText(new Rect(1027, 173, 516, 40), t.title, VoyagerFont.Body, vWhite, false);
        VText(new Rect(1027, 222, 512, 84), objective, VoyagerFont.Small, vWhite, false);
        if (fieldAction != FieldAction.None)
        {
            string key = PadMode ? ControlHints("R1") : preferences.Key(KeyCode.E).ToString();
            VBox(new Rect(486, 589, 630, 80), new Color(0.01f, 0.027f, 0.04f, 0.96f));
            VText(
                new Rect(511, 602, 580, 42),
                (preferences.toggleInteract ? "Press " : "Hold ")
                    + key
                    + "  /  "
                    + FieldActionName(fieldAction, t),
                VoyagerFont.Body,
                vWhite,
                false
            );
            VBar(new Rect(512, 653, 575, 4), fieldHold / 0.65f, vCyan);
        }
        return true;
    }

    void DrawStoryJournal(PlanetExpedition.Planet planet)
    {
        var profile = planet.story;
        var tale = profile.Text;
        int stage = FindVisit(profile)?.stage ?? 0;
        VBox(new Rect(64, 85, 1472, 827), new Color(0.014f, 0.030f, 0.044f, 0.98f));
        VText(
            new Rect(100, 104, 1350, 40),
            planet.name + "   /   FIELD JOURNAL",
            VoyagerFont.Heading,
            vWhite,
            false
        );
        VText(
            new Rect(102, 161, 1360, 37),
            profile.Region.ToUpperInvariant()
                + "   ·   "
                + (planet.body.mu / (planet.body.radius * planet.body.radius)).ToString("F2")
                + " m/s²",
            VoyagerFont.Small,
            vCyan,
            false
        );
        VBox(new Rect(895, 218, 2, 598), new Color(0.14f, 0.26f, 0.30f));
        VText(new Rect(101, 218, 767, 52), tale.title, VoyagerFont.Heading, vWhite, false);
        VText(new Rect(101, 280, 758, 38), tale.place, VoyagerFont.Body, vGold, false);
        VText(new Rect(101, 333, 748, 112), tale.brief, VoyagerFont.Body, vWhite, false);
        VText(
            new Rect(101, 462, 750, 39),
            stage < 2 ? "FIELD OBJECTIVE" : "RECOVERED READING",
            VoyagerFont.Small,
            vCyan,
            false
        );
        string progress =
            stage == 0 ? "Inspect " + tale.relic + " beside the witness log."
            : stage == 1 ? "Launch the survey capsule, watch its descent and retrieve its reading."
            : tale.evidence;
        VText(new Rect(101, 507, 750, 124), progress, VoyagerFont.Body, vWhite, false);
        if (stage >= 2)
        {
            VText(
                new Rect(101, 654, 752, 34),
                stage == 2 ? "TWO POSSIBLE DECISIONS" : "SIGNED RECORD",
                VoyagerFont.Small,
                vCyan,
                false
            );
            VText(
                new Rect(101, 697, 749, 118),
                stage == 2 ? tale.actA + "   /   " + tale.actB
                    : stage == 3 ? tale.endA
                    : tale.endB,
                VoyagerFont.Body,
                vWhite,
                false
            );
        }
        else
        {
            Vector3 radial = (expedition.Focus - planet.body.P).normalized;
            Vector3 forward = PlanetExpedition.SurfaceTangent(radial, cam.transform.forward);
            Vector3 target = Vector3.ProjectOnPlane(planet.storySite.Up, radial);
            float turn = Vector3.SignedAngle(forward, target, radial);
            string bearing =
                Mathf.Abs(turn) < 12
                    ? "straight ahead"
                    : Mathf.Abs(turn).ToString("F0") + "° " + (turn > 0 ? "right" : "left");
            float angle = Vector3.Angle(radial, planet.storySite.Up) * Mathf.Deg2Rad;
            VText(
                new Rect(101, 677, 756, 111),
                "Field station  /  "
                    + Range(angle * (float)planet.body.radius)
                    + " along the surface, "
                    + bearing
                    + " from your camera heading. The atlas plots an orbital approach.",
                VoyagerFont.Small,
                vGold,
                false
            );
        }
        VText(new Rect(930, 220, 550, 50), "Expedition", VoyagerFont.Heading);
        for (int i = 0; i < 4; i++)
            VText(
                new Rect(930, 292 + i * 61, 550, 55),
                surface.TaskLine(i),
                VoyagerFont.Small,
                vWhite
            );
        VText(
            new Rect(930, 558, 545, 76),
            SurfaceEcology.SocietyName(planet.key),
            VoyagerFont.Small,
            vCyan,
            false
        );
        VText(
            new Rect(930, 637, 545, 146),
            SurfaceEcology.For(planet, 0).tactic + "  " + SurfaceEcology.For(planet, 1).tactic,
            VoyagerFont.Small,
            vWhite,
            false
        );
        VText(
            new Rect(100, 842, 1360, 49),
            PadMode ? "L1 or Circle  /  Close journal" : "O or Esc  /  Close journal",
            VoyagerFont.Small,
            vGold
        );
    }
}
