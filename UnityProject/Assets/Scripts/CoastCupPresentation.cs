using System;
using UnityEngine;

// The circuit is part of Pelagos even when no competition is running.
public sealed partial class DefenseGame
{
    RallyDistrict coastDistrict;
    PlanetExpedition.Planet coastPlanet;
    Texture2D rallyMap,
        rallyKeyArt;
    bool rallyFromHome,
        coastCleanCapture;
    float coastResultWait;
    int previousCount = -1,
        previousTimingGate = -1;
    RallyPhase coastHeardPhase;
    static readonly Color coastInk = new Color(0.018f, 0.035f, 0.046f, 0.91f),
        coastGold = new Color(1, 0.80f, 0.27f),
        coastMint = new Color(0.36f, 0.94f, 0.77f);
    static readonly Color[] teamInk =
    {
        new Color(0.25f, 0.76f, 1),
        new Color(1, 0.39f, 0.23f),
        new Color(0.88f, 0.80f, 0.45f),
    };

    void ClearCoast()
    {
        coastDistrict?.Dispose();
        coastDistrict = null;
        coastPlanet = null;
        ClearRallyPresentation();
        previousCount = previousTimingGate = -1;
        coastHeardPhase = RallyPhase.Idle;
        coastResultWait = 0;
    }

    void CoastTick(float delta)
    {
        if (!campaignStarted || voyager == null || expedition == null)
            return;
        Vector3 focus = GroundActive ? expedition.Focus : Pos(player);
        var planet = expedition.Nearest(focus);
        float dt = paused || VoyagerMenuOpen || outcome != "" ? 0 : Mathf.Clamp(delta, 0, 0.1f);
        if (DawnportRallyCourse.Near(planet, focus, coastDistrict == null ? 480 : 550))
        {
            if (planet != coastPlanet || coastDistrict == null)
            {
                coastDistrict?.Dispose();
                coastPlanet = planet;
                coastDistrict = new RallyDistrict(planet);
            }
            coastDistrict.Tick(focus, dt, quality, RallyActive, flightWeather?.Intensity ?? 0);
        }
        else if (coastDistrict != null)
        {
            coastDistrict.Dispose();
            coastDistrict = null;
            coastPlanet = null;
        }
        RallyPresentationTick(dt);
        var run = voyager.rally;
        if (run.phase == RallyPhase.Countdown)
        {
            int count = Mathf.CeilToInt(run.countdown);
            if (count > 0 && count != previousCount)
                voyagerAudio?.Cue("count", Pos(player));
            previousCount = count;
        }
        if (run.phase == RallyPhase.Racing)
        {
            if (coastHeardPhase == RallyPhase.Countdown)
                voyagerAudio?.Cue("start", Pos(player));
            else if (run.gates > 1 && previousTimingGate >= 0 && run.gates != previousTimingGate)
                voyagerAudio?.Cue("timing", Pos(player));
            previousTimingGate = run.gates;
        }
        if (RallyTerminal(run.phase))
        {
            if (coastHeardPhase != run.phase && dt > 0)
                voyagerAudio?.Cue("success", Pos(player));
            if (!VoyagerMenuOpen && dt > 0)
            {
                coastResultWait += dt;
                if (coastResultWait >= 2.6f)
                {
                    rallyFromHome = false;
                    OpenVoyager(VoyagerPanel.Rally);
                    coastResultWait = 0;
                }
            }
        }
        else
            coastResultWait = 0;
        coastHeardPhase = run.phase;
    }

    void CoastFootContact()
    {
        if (!GroundActive || coastDistrict == null)
            return;
        Vector3 p = expedition.Focus;
        if (coastDistrict.Constrain(p, p, 0.42f, out var clear, out _))
        {
            expedition.ResolveStructure(clear);
            p = clear;
        }
        if (!DawnportRallyCourse.RoadPoint(coastPlanet, p, out var ground))
            return;
        Vector3 up = (p - coastPlanet.body.P).normalized;
        float lift = 1.15f - Vector3.Dot(p - ground, up);
        if (lift > 0)
            expedition.ResolveStructure(p + up * lift);
    }

    bool AtCoastGrid()
    {
        if (
            coastDistrict == null
            || RallyActive
            || StormbreakActive
            || !GroundActive && !RoverReady
        )
            return false;
        Vector3 focus = GroundActive ? expedition.Focus : Pos(player);
        return (GroundActive || Vel(player).sqrMagnitude < 2.25f)
            && (focus - DawnportRallyCourse.World(coastPlanet, 0, 0, 1)).sqrMagnitude < 17 * 17;
    }

    static bool RallyTerminal(RallyPhase phase) =>
        phase == RallyPhase.Finished || phase == RallyPhase.Retired;

    void OpenRallyEntry()
    {
        if (FirstLightOperationsBusy())
            return;
        rallyFromHome = voyagerPanel == VoyagerPanel.Home;
        OpenVoyager(VoyagerPanel.Rally);
    }

    RallyRecord EntryRecord()
    {
        if (!rallyFromHome)
            return voyager.rally;
        if (!slotsCached)
            RefreshSlotCache();
        var checkpoint = slotCache[slotSelection - 1];
        return checkpoint == null ? default : checkpoint.campaign.rally;
    }

    int RallyEntryRows() => EntryRecord().IsLive ? 3 : 2;

    void BackRallyEntry()
    {
        if (rallyFromHome)
            OpenVoyager(VoyagerPanel.Home);
        else if (RallyTerminal(voyager.rally.phase))
        {
            AbandonRally();
            CloseVoyager();
        }
        else
            OpenVoyager(VoyagerPanel.Pause);
    }

    void RallyEntryPrimary()
    {
        var record = EntryRecord();
        int choice = voyagerSelection;
        bool terminal = RallyTerminal(record.phase);
        if (!record.IsLive && !terminal && choice == 1)
        {
            BackRallyEntry();
            return;
        }
        if (rallyFromHome)
        {
            if (slotCache[slotSelection - 1] == null)
                NewCampaign(slotSelection, newCampaignScenario);
            else if (!LoadCampaign(slotSelection))
            {
                Toast("This campaign record could not be loaded.");
                return;
            }
            rallyFromHome = false;
        }
        if (record.IsLive && choice == 2 || terminal && choice == 0)
        {
            AbandonRally();
            CloseVoyager();
            return;
        }
        if (record.IsLive && choice == 0 || StartRally(record.IsLive || terminal))
        {
            CloseVoyager();
            chapterBanner = toastTime = 0;
            coastResultWait = 0;
        }
        else if (voyagerPanel != VoyagerPanel.Rally)
            OpenVoyager(VoyagerPanel.Rally);
    }

    static string RaceClock(float seconds)
    {
        int hundredths = Mathf.Max(0, Mathf.FloorToInt(seconds * 100));
        return (hundredths / 6000).ToString()
            + ":"
            + (hundredths / 100 % 60).ToString("00")
            + "."
            + (hundredths % 100).ToString("00");
    }

    static string FinishPlace(int place) =>
        place == 1 ? "1st"
        : place == 2 ? "2nd"
        : place == 3 ? "3rd"
        : "4th";

    void DrawRallyEntry()
    {
        var run = EntryRecord();
        bool finished = run.phase == RallyPhase.Finished,
            retired = run.phase == RallyPhase.Retired;
        FlightBackdrop(true);
        FlightKicker("PELAGOS    /    DAWNPORT MOTOR CLUB");
        FlightText(
            new Rect(65, 100, 820, 148),
            finished ? FinishPlace(run.lastPlace).ToUpperInvariant() + " PLACE"
                : retired ? "RETIRED"
                : "COAST CUP",
            110,
            fieldIvory,
            true
        );
        string description =
            finished ? "Two laps classified. Your result is on the club timing board."
            : retired ? RetirementText(run.reason)
            : "The dock crews race two laps of the service road after shift. Pass the tideworks, climb to the lighthouse, then brake for home.";
        FlightText(new Rect(75, 263, 595, 130), description, 27, fieldIvory);
        VBox(new Rect(75, 401, 595, 2), new Color(0.30f, 0.42f, 0.45f));
        FlightText(
            new Rect(75, 422, 600, 37),
            finished ? "RACE TIME    /    BEST LAP" : "TWO LAPS    /    THREE RIVALS",
            22,
            coastGold,
            true
        );
        FlightText(
            new Rect(76, 471, 621, 80),
            finished
                ? RaceClock(run.elapsed) + "    /    " + RaceClock(run.fastestThisRun)
                : "1.59 km   •   Standing start",
            37,
            fieldIvory,
            true
        );
        string briefing =
            finished
                ? (
                    run.rewardAlloy > 0
                        ? "+" + run.rewardAlloy + " alloy     +" + run.rewardScience + " science"
                        : "Personal best    " + RaceClock(run.bestRace)
                )
            : run.IsLive ? "Your race is saved at its current position."
            : PadMode
                ? ControlHints(
                    "R2 accelerates. L2 brakes or reverses. Left stick steers. Cross is the handbrake. R3 changes the view."
                )
            : preferences.Key(KeyCode.W)
                + " accelerates. "
                + preferences.Key(KeyCode.S)
                + " brakes or reverses. "
                + preferences.Key(KeyCode.A)
                + " / "
                + preferences.Key(KeyCode.D)
                + " steer. "
                + preferences.Key(KeyCode.Space)
                + " is the handbrake. V changes the view.";
        FlightText(new Rect(77, 550, 590, 85), briefing, 22, fieldIce);
        int count = RallyEntryRows();
        for (int i = 0; i < count; i++)
        {
            string label =
                run.IsLive
                    ? (
                        i == 0 ? "Resume race"
                        : i == 1 ? "Restart on the grid"
                        : "Withdraw to free roam"
                    )
                : finished || retired ? (i == 0 ? "Return to the coast" : "Race again")
                : (i == 0 ? "Join the starting grid" : "Back");
            if (FlightButton(new Rect(75, 662 + i * 61, 493, 52), label, voyagerSelection == i))
            {
                voyagerSelection = i;
                RallyEntryPrimary();
                return;
            }
        }
        VBox(new Rect(975, 653, 540, 202), coastInk);
        FlightText(new Rect(1004, 675, 485, 43), "CLUB RECORD", 24, coastGold, true);
        FlightText(
            new Rect(1004, 730, 485, 80),
            run.finishes == 0
                ? "First classified finish earns 50 alloy. A first win adds 75 alloy and 20 science."
                : "Best finish   "
                    + FinishPlace(run.bestPlace)
                    + "     •     "
                    + run.wins
                    + " wins\nFastest race   "
                    + RaceClock(run.bestRace),
            24,
            fieldIvory
        );
        if (toastTime > 0)
            FlightText(new Rect(77, 896, 1400, 65), voyagerToast, 22, coastGold);
    }

    static string RetirementText(RallyRetirement reason)
    {
        switch (reason)
        {
            case RallyRetirement.LeftCourse:
                return "The marshals closed your timing card after you left the circuit.";
            case RallyRetirement.LeftRover:
                return "The timing crew retired your entry when you left the rover.";
            case RallyRetirement.TimeLimit:
                return "The timing window closed before the finish.";
            default:
                return "Your vehicle could not continue. The grid is open for another run.";
        }
    }

    // Project both the drawn road and the transponders from Dawnport's metre grid.
    static Vector2 RouteMapUnit(Vector2 point) =>
        new Vector2((point.x + 153) / 320f, (-point.y - 47) / 256f);

    void LoadRouteMap()
    {
        if (rallyMap != null)
            return;
        const int w = 320,
            h = 256;
        var pixels = new Color32[w * h];
        for (int i = 0; i < w * h; i++)
            pixels[i] = new Color32(0, 0, 0, 0);
        for (float distance = 0; distance < DawnportRallyCourse.Length; distance += 0.6f)
        {
            var at = RouteMapUnit(DawnportRallyCourse.Point(distance));
            int x = Mathf.RoundToInt(at.x * w),
                y = Mathf.RoundToInt((1 - at.y) * h);
            for (int dy = -3; dy <= 3; dy++)
            for (int dx = -3; dx <= 3; dx++)
            {
                int index = (y + dy) * w + x + dx;
                if ((uint)index >= pixels.Length || dx * dx + dy * dy > 9)
                    continue;
                pixels[index] = new Color32(183, 200, 200, 235);
            }
        }
        rallyMap = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            name = "Coast Cup / survey map",
            filterMode = FilterMode.Bilinear,
            wrapMode = TextureWrapMode.Clamp,
        };
        rallyMap.SetPixels32(pixels);
        rallyMap.Apply(false, true);
    }

    void MapDot(Rect map, Vector2 coordinate, float size, Color color)
    {
        var p = RouteMapUnit(coordinate);
        var dot = new Rect(
            map.x + map.width * p.x - size / 2,
            map.y + map.height * p.y - size / 2,
            size,
            size
        );
        VBox(new Rect(dot.x - 1, dot.y - 1, dot.width + 2, dot.height + 2), coastInk);
        VBox(dot, color);
    }

    bool DrawCoastDrivingHUD()
    {
        if (paused || !TryRallyFrame(out var f) || f.phase == RallyPhase.Idle)
            return false;
        bool counting = f.phase == RallyPhase.Countdown;
        VBox(new Rect(42, 44, 303, 107), coastInk);
        VBox(new Rect(42, 44, 5, 107), coastGold);
        FlightText(new Rect(60, 52, 264, 28), "DAWNPORT    /    COAST CUP", 19, fieldIce, true);
        FlightText(
            new Rect(60, 78, 130, 68),
            FinishPlace(f.place).ToUpperInvariant(),
            48,
            coastGold,
            true
        );
        FlightText(
            new Rect(171, 91, 157, 40),
            "LAP   " + f.lap + " / " + f.laps,
            24,
            fieldIvory,
            true
        );
        VBox(new Rect(1269, 44, 288, 107), coastInk);
        FlightText(
            new Rect(1284, 53, 251, 30),
            "RACE TIME",
            19,
            fieldIce,
            true,
            TextAnchor.MiddleRight
        );
        FlightText(
            new Rect(1284, 77, 251, 66),
            RaceClock(f.elapsed),
            44,
            fieldIvory,
            true,
            TextAnchor.MiddleRight
        );
        if (!counting && f.rivals != null && f.phase == RallyPhase.Racing)
        {
            RallyRivalFrame neighbour = default;
            foreach (var rival in f.rivals)
                if (rival.place == (f.place == 1 ? 2 : f.place - 1))
                {
                    neighbour = rival;
                    break;
                }
            if (neighbour.name != null)
            {
                VBox(new Rect(42, 153, 303, 41), coastInk);
                float gap = Vector3.Distance(neighbour.position, Pos(player));
                FlightText(
                    new Rect(59, 157, 275, 30),
                    neighbour.name
                        + "   "
                        + Mathf.RoundToInt(gap)
                        + " m "
                        + (f.place == 1 ? "behind" : "ahead"),
                    19,
                    fieldIvory,
                    true
                );
            }
        }
        if (counting || RallyTerminal(f.phase))
        {
            string message =
                counting ? Mathf.CeilToInt(f.countdown).ToString()
                : f.phase == RallyPhase.Finished ? "CHEQUERED FLAG"
                : "RETIRED";
            VBox(new Rect(598, 174, 404, 88), coastInk);
            FlightText(
                new Rect(601, 171, 398, 91),
                message,
                counting ? 70 : 45,
                coastGold,
                true,
                TextAnchor.MiddleCenter
            );
        }
        else if (f.elapsed < 1.1f)
            FlightText(
                new Rect(632, 181, 336, 102),
                "GO",
                72,
                coastMint,
                true,
                TextAnchor.MiddleCenter
            );
        LoadRouteMap();
        var map = new Rect(57, 704, 219, 175);
        VBox(new Rect(42, 692, 249, 228), coastInk);
        GUI.DrawTexture(map, rallyMap);
        MapDot(
            map,
            DawnportRallyCourse.Point(DawnportRallyCourse.GateDistance(f.nextGate)),
            11,
            coastGold
        );
        if (coastPlanet != null)
        {
            if (f.rivals != null)
                for (int i = 0; i < f.rivals.Length; i++)
                    MapDot(
                        map,
                        DawnportLayout.Coordinates(
                            coastPlanet,
                            f.rivals[i].position - coastPlanet.body.P
                        ),
                        7,
                        teamInk[i % teamInk.Length]
                    );
            MapDot(
                map,
                DawnportLayout.Coordinates(coastPlanet, Pos(player) - coastPlanet.body.P),
                9,
                coastMint
            );
        }
        FlightText(
            new Rect(59, 874, 215, 37),
            DawnportRallyCourse.GateName(f.nextGate).ToUpperInvariant(),
            19,
            fieldIvory,
            true,
            TextAnchor.MiddleCenter
        );
        VBox(new Rect(1293, 773, 264, 147), coastInk);
        FlightText(
            new Rect(1310, 780, 222, 30),
            roverOnRoad ? "TARMAC" : "LOOSE SURFACE",
            19,
            fieldIce,
            true,
            TextAnchor.MiddleRight
        );
        FlightText(
            new Rect(1302, 806, 166, 85),
            Mathf.RoundToInt(f.speed * 3.6f).ToString(),
            65,
            fieldIvory,
            true,
            TextAnchor.MiddleRight
        );
        FlightText(new Rect(1477, 842, 60, 39), "km/h", 21, fieldIce, true);
        VBox(new Rect(1316, 892, 217, 4), new Color(0.25f, 0.34f, 0.35f));
        VBox(
            new Rect(1316, 892, 217 * Mathf.Clamp01(f.speed / 22.5f), 4),
            roverBrake ? fieldAmber : coastMint
        );
        return true;
    }
}
