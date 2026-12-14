using UnityEngine;

public sealed partial class DefenseGame
{
    enum HomeAction
    {
        Continue,
        Operation,
        Rally,
        Umbra,
        Drive,
        Skyray,
        Sunward,
        Trials,
        Realms,
        NewCampaign,
        Import,
        Settings,
        Chapters,
        Quit,
    }

    static readonly HomeAction[] FreshFlightRows =
    {
        HomeAction.NewCampaign,
        HomeAction.Operation,
        HomeAction.Rally,
        HomeAction.Umbra,
        HomeAction.Drive,
        HomeAction.Skyray,
        HomeAction.Sunward,
        HomeAction.Trials,
        HomeAction.Realms,
        HomeAction.Settings,
        HomeAction.Chapters,
        HomeAction.Quit,
    };
    static readonly HomeAction[] ImportFlightRows =
    {
        HomeAction.NewCampaign,
        HomeAction.Operation,
        HomeAction.Rally,
        HomeAction.Umbra,
        HomeAction.Drive,
        HomeAction.Skyray,
        HomeAction.Sunward,
        HomeAction.Trials,
        HomeAction.Realms,
        HomeAction.Import,
        HomeAction.Settings,
        HomeAction.Chapters,
        HomeAction.Quit,
    };
    static readonly HomeAction[] SavedFlightRows =
    {
        HomeAction.Continue,
        HomeAction.NewCampaign,
        HomeAction.Operation,
        HomeAction.Rally,
        HomeAction.Umbra,
        HomeAction.Drive,
        HomeAction.Skyray,
        HomeAction.Sunward,
        HomeAction.Trials,
        HomeAction.Realms,
        HomeAction.Settings,
        HomeAction.Chapters,
        HomeAction.Quit,
    };
    static readonly Color fieldAmber = new Color(1, 0.68f, 0.33f),
        fieldIvory = new Color(0.96f, 0.96f, 0.91f),
        fieldIce = new Color(0.69f, 0.87f, 0.87f),
        fieldInk = new Color(0.028f, 0.069f, 0.081f);
    GUIStyle flightDisplay,
        flightReading;
    Texture2D flightKeyArt,
        flightShade;
    bool operationFromHome;

    HomeAction[] HomeRows()
    {
        if (!slotsCached)
            RefreshSlotCache();
        if (slotCache[slotSelection - 1] != null)
            return SavedFlightRows;
        return legacyCivilization == null ? FreshFlightRows : ImportFlightRows;
    }

    void HomePrimary()
    {
        var rows = HomeRows();
        switch (rows[Mathf.Clamp(voyagerSelection, 0, rows.Length - 1)])
        {
            case HomeAction.Realms:
                StartTrial(realm: 1);
                break;
            case HomeAction.Trials:
                StartTrial();
                break;
            case HomeAction.Sunward:
                StartSunward();
                break;
            case HomeAction.Skyray:
                StartSkyray();
                break;
            case HomeAction.Drive:
                StartDrive();
                break;
            case HomeAction.Umbra:
                EnterUmbraOrbit();
                break;
            case HomeAction.Operation:
                OpenOperation();
                break;
            case HomeAction.Rally:
                OpenRallyEntry();
                break;
            case HomeAction.Continue:
                LoadCampaign(slotSelection);
                break;
            case HomeAction.Import:
                if (legacyCivilization == null)
                    return;
                var imported = JsonUtility.FromJson<CivilizationModel>(
                    JsonUtility.ToJson(legacyCivilization)
                );
                NewCampaign(slotSelection);
                civilization = imported;
                RebuildCivilPresentation();
                health = HullMaximum;
                SaveCampaign();
                Toast("Civilization imported into flight record " + slotSelection + ".");
                break;
            case HomeAction.NewCampaign:
                if (ReadCampaign(slotSelection) != null && overwriteSlot != slotSelection)
                {
                    overwriteSlot = slotSelection;
                    Toast(
                        "Select Begin First Light again to replace flight record "
                            + slotSelection
                            + "."
                    );
                }
                else
                {
                    NewCampaign(slotSelection, newCampaignScenario);
                    BeginFirstLight();
                }
                break;
            case HomeAction.Settings:
                OpenVoyager(VoyagerPanel.Settings);
                break;
            case HomeAction.Chapters:
                OpenVoyager(VoyagerPanel.Chapters);
                break;
            case HomeAction.Quit:
                Application.Quit();
                break;
        }
    }

    void OpenOperation()
    {
        if (FirstLightOperationsBusy())
            return;
        operationFromHome = voyagerPanel == VoyagerPanel.Home;
        OpenVoyager(VoyagerPanel.Stormbreak);
    }

    StormbreakRun BriefingRun()
    {
        if (!operationFromHome)
            return voyager.stormbreak;
        if (!slotsCached)
            RefreshSlotCache();
        var prior = slotCache[slotSelection - 1];
        return prior == null ? default : prior.campaign.stormbreak;
    }

    static bool FlightResult(StormbreakRun.Phase phase) =>
        phase == StormbreakRun.Phase.Success || phase == StormbreakRun.Phase.Failed;

    int OperationRows() =>
        BriefingRun().IsLive || BriefingRun().phase == StormbreakRun.Phase.Failed ? 3 : 2;

    void BackOperation()
    {
        if (operationFromHome)
        {
            OpenVoyager(VoyagerPanel.Home);
            return;
        }
        if (FlightResult(voyager.stormbreak.phase))
        {
            StopStormbreak();
            CloseVoyager();
            return;
        }
        OpenVoyager(VoyagerPanel.Pause);
    }

    void OperationPrimary()
    {
        var run = BriefingRun();
        int choice = voyagerSelection;
        var phase = run.phase;
        bool terminal = FlightResult(phase);
        bool finished = phase == StormbreakRun.Phase.Success;
        bool failed = phase == StormbreakRun.Phase.Failed;
        if ((!terminal && !run.IsLive && choice == 1) || (failed && choice == 2))
        {
            if (failed && !operationFromHome)
            {
                OpenVoyager(VoyagerPanel.Pause);
                return;
            }
            BackOperation();
            return;
        }
        if (operationFromHome)
        {
            // A deployment starts from the selected campaign. An occupied slot is always restored first.
            if (slotCache[slotSelection - 1] != null)
            {
                if (!LoadCampaign(slotSelection))
                {
                    Toast("This flight record could not be loaded.");
                    return;
                }
            }
            else
                NewCampaign(slotSelection, newCampaignScenario);
            operationFromHome = false;
        }
        if ((finished && choice == 0) || (failed && choice == 1) || (run.IsLive && choice == 2))
        {
            StopStormbreak();
            CloseVoyager();
            return;
        }
        if (run.IsLive && choice == 0)
        {
            CloseVoyager();
            return;
        }
        if (StartStormbreak(run.IsLive && choice == 1))
        {
            chapterBanner = toastTime = 0;
            CloseVoyager();
            ResetRescueReadout();
        }
    }

    void FlightStyles()
    {
        if (flightDisplay != null)
            return;
        flightDisplay = new GUIStyle(GUI.skin.label)
        {
            font = Resources.Load<Font>("WayfarerUI/BarlowCondensed-SemiBold"),
            wordWrap = false,
            clipping = TextClipping.Clip,
        };
        flightReading = new GUIStyle(GUI.skin.label)
        {
            font = Resources.Load<Font>("WayfarerUI/Barlow-Regular"),
            wordWrap = true,
            clipping = TextClipping.Clip,
        };
        flightDisplay.normal.textColor = flightReading.normal.textColor = Color.white;
        flightDisplay.padding = flightReading.padding = new RectOffset(0, 0, 0, 0);
    }

    void FlightText(
        Rect rect,
        string value,
        int size,
        Color ink,
        bool display = false,
        TextAnchor anchor = TextAnchor.UpperLeft
    )
    {
        FlightStyles();
        var style = display ? flightDisplay : flightReading;
        style.alignment = anchor;
        style.fontSize = Mathf.RoundToInt(
            size
                * (
                    preferences == null
                        ? 1
                        : Mathf.Lerp(1, preferences.uiScale, display ? 0.42f : 0.8f)
                )
        );
        GUI.color = ink;
        GUI.Label(rect, value, style);
        GUI.color = Color.white;
    }

    bool FlightButton(Rect rect, string label, bool focus)
    {
        bool over = !automatedPlayback && rect.Contains(Event.current.mousePosition);
        Color bg =
            focus ? fieldAmber
            : over ? new Color(0.16f, 0.29f, 0.31f, 0.96f)
            : new Color(0.042f, 0.095f, 0.112f, 0.91f);
        VBox(rect, bg);
        if (!focus)
            VBox(
                new Rect(rect.x, rect.yMax - 1, rect.width, 1),
                new Color(0.34f, 0.49f, 0.49f, 0.65f)
            );
        FlightText(
            new Rect(rect.x + 18, rect.y + 1, rect.width - 48, rect.height - 2),
            label,
            25,
            focus ? fieldInk : fieldIvory,
            true,
            TextAnchor.MiddleLeft
        );
        if (focus)
            FlightText(
                new Rect(rect.xMax - 39, rect.y, 23, rect.height),
                ">",
                27,
                fieldInk,
                true,
                TextAnchor.MiddleRight
            );
        bool pressed = GameButton(rect, "", GUIStyle.none);
        if (pressed)
            voyagerAudio?.Cue("ui", cam.transform.position);
        return pressed;
    }

    void FlightBackdrop(bool coast = false, bool umbra = false, bool morning = false)
    {
        if (flightKeyArt == null)
            flightKeyArt = Resources.Load<Texture2D>("WayfarerUI/Stormbreak");
        if (coast && rallyKeyArt == null)
            rallyKeyArt = Resources.Load<Texture2D>("WayfarerUI/CoastCup");
        if (umbra && umbraKeyArt == null)
            umbraKeyArt = Resources.Load<Texture2D>("WayfarerUI/Umbra");
        if (morning && firstLightKeyArt == null)
            firstLightKeyArt = Resources.Load<Texture2D>("WayfarerUI/FirstLight");
        var art =
            morning && firstLightKeyArt != null ? firstLightKeyArt
            : umbra && umbraKeyArt != null ? umbraKeyArt
            : coast && rallyKeyArt != null ? rallyKeyArt
            : flightKeyArt;
        if (flightShade == null)
        {
            flightShade = new Texture2D(128, 1, TextureFormat.RGBA32, false, true)
            {
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear,
            };
            for (int i = 0; i < 128; i++)
            {
                float a = Mathf.Lerp(
                    0.98f,
                    0.045f,
                    Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.13f, 0.69f, i / 127f))
                );
                flightShade.SetPixel(i, 0, new Color(0.004f, 0.013f, 0.019f, a));
            }
            flightShade.Apply(false, true);
        }
        GUI.matrix = Matrix4x4.identity;
        var screen = new Rect(0, 0, Screen.width, Screen.height);
        VBox(screen, fieldInk);
        if (art != null)
        {
            float pan = preferences.motion
                ? (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 0.075f))
                : 0.5f;
            GUI.DrawTexture(
                new Rect(
                    ((umbra || coast) ? Screen.width * 0.13f : 0) - Screen.width * 0.018f * pan,
                    -Screen.height * 0.009f,
                    Screen.width * 1.018f,
                    Screen.height * 1.018f
                ),
                art,
                ScaleMode.ScaleAndCrop,
                false
            );
        }
        GUI.DrawTexture(screen, flightShade, ScaleMode.StretchToFill, true);
        VMatrix();
    }

    string HomeLabel(HomeAction action)
    {
        switch (action)
        {
            case HomeAction.Continue:
                return "Continue campaign";
            case HomeAction.Operation:
                return "Fly Stormbreak";
            case HomeAction.Umbra:
                return "Fly the Umbra survey";
            case HomeAction.Rally:
                return "Race the Coast Cup";
            case HomeAction.Sunward:
                return "Sunward    /    City to orbit";
            case HomeAction.Realms:
                return "Dragon Realms    /    Endless hunt";
            case HomeAction.Trials:
                return "Rift Trials    /    Behemoths and fleets";
            case HomeAction.Skyray:
                return "Fly the Skyray suit";
            case HomeAction.Drive:
                return "Drive the Glass Coast";
            case HomeAction.NewCampaign:
                return overwriteSlot == slotSelection
                    ? "Confirm replacement of record " + slotSelection
                    : "Begin First Light";
            case HomeAction.Import:
                return "Import earlier civilization";
            case HomeAction.Settings:
                return "Settings & accessibility";
            case HomeAction.Chapters:
                return "The twelve chapters";
            default:
                return "Quit game";
        }
    }

    void DrawFlightCommand(bool home)
    {
        bool coast =
            home
            && HomeRows()[Mathf.Clamp(voyagerSelection, 0, HomeRows().Length - 1)]
                == HomeAction.Rally;
        FlightBackdrop(
            coast,
            home
                && HomeRows()[Mathf.Clamp(voyagerSelection, 0, HomeRows().Length - 1)]
                    == HomeAction.Umbra,
            home && HomeRows()[voyagerSelection] == HomeAction.NewCampaign
        );
        if (home)
            DrawFlightHome();
        else
            DrawOperationBriefing();
        VBox(new Rect(0, 923, 1600, 77), new Color(0.016f, 0.044f, 0.056f, 0.96f));
        string hint = home
            ? (
                PadMode
                    ? ControlHints(
                        "D-pad  Select     Cross  Open     L1 / R1  Change record     Triangle  Scenario"
                    )
                    : "Arrows  Select or change record      Enter  Open      G  Scenario"
            )
            : (
                PadMode
                    ? ControlHints("D-pad  Select     Cross  Confirm     Circle  Back")
                    : "Up / down  Select      Enter  Confirm      Esc  Back"
            );
        FlightText(
            new Rect(64, 939, 1470, 48),
            toastTime > 0 ? voyagerToast : hint,
            18,
            toastTime > 0 ? fieldAmber : fieldIce,
            false,
            TextAnchor.MiddleLeft
        );
    }

    void FlightKicker(string label)
    {
        VBox(new Rect(72, 76, 52, 4), fieldAmber);
        FlightText(new Rect(138, 60, 690, 40), label, 22, fieldIce, true);
    }

    void DrawFlightHome()
    {
        var rows = HomeRows();
        var saved = slotCache[slotSelection - 1];
        bool coast = rows[Mathf.Clamp(voyagerSelection, 0, rows.Length - 1)] == HomeAction.Rally;
        bool umbra = rows[Mathf.Clamp(voyagerSelection, 0, rows.Length - 1)] == HomeAction.Umbra;
        bool realms = rows[Mathf.Clamp(voyagerSelection, 0, rows.Length - 1)] == HomeAction.Realms;
        bool trials = rows[Mathf.Clamp(voyagerSelection, 0, rows.Length - 1)] == HomeAction.Trials;
        bool high = rows[Mathf.Clamp(voyagerSelection, 0, rows.Length - 1)] == HomeAction.Sunward;
        bool pack = rows[Mathf.Clamp(voyagerSelection, 0, rows.Length - 1)] == HomeAction.Skyray;
        bool road = rows[Mathf.Clamp(voyagerSelection, 0, rows.Length - 1)] == HomeAction.Drive;
        bool morning =
            rows[Mathf.Clamp(voyagerSelection, 0, rows.Length - 1)] == HomeAction.NewCampaign;
        FlightKicker("EVENT HORIZON");
        FlightText(new Rect(66, 88, 945, 165), "WAYFARER", 129, fieldIvory, true);
        FlightText(
            new Rect(73, 253, 605, 53),
            realms ? "Dragon Realms    /    Endless hunt"
                : trials ? "Rift Trials    /    Arena run"
                : high ? "Sunward    /    Four chapters"
                : pack ? "Pelagos    /    Powered flight"
                : road ? "Glass Coast   /   Free drive"
                : morning ? "First Light    /    The tide ledger"
                : umbra ? "Umbra    /    Orbital survey"
                : coast ? "Coast Cup    /    Pelagos"
                : saved == null ? "Pelagos coastal rescue"
                : "Flight record "
                    + slotSelection
                    + "    /    "
                    + CampaignChapters.Titles[saved.campaign.chapter],
            29,
            fieldIvory
        );
        for (int i = 0; i < rows.Length; i++)
        {
            if (
                !FlightButton(
                    new Rect(74, 310 + i * 33, 507, 32),
                    HomeLabel(rows[i]),
                    voyagerSelection == i
                )
            )
                continue;
            voyagerSelection = i;
            HomePrimary();
            return;
        }
        FlightText(new Rect(75, 754, 530, 36), "CAMPAIGN RECORD", 20, fieldIce, true);
        for (int i = 1; i <= 3; i++)
        {
            var rect = new Rect(74 + (i - 1) * 170, 797, 157, 56);
            bool selected = slotSelection == i;
            VBox(
                rect,
                selected
                    ? new Color(0.09f, 0.20f, 0.23f, 0.97f)
                    : new Color(0.035f, 0.075f, 0.083f, 0.95f)
            );
            if (selected)
                VBox(new Rect(rect.x, rect.yMax - 3, rect.width, 3), fieldAmber);
            FlightText(
                new Rect(rect.x + 10, rect.y, rect.width - 15, rect.height),
                i.ToString("00")
                    + "   "
                    + (
                        slotCache[i - 1] == null
                            ? "Empty"
                            : "Ch. " + (slotCache[i - 1].campaign.chapter + 1)
                    ),
                20,
                selected ? fieldIvory : fieldIce,
                true,
                TextAnchor.MiddleLeft
            );
            if (GameButton(rect, "", GUIStyle.none))
            {
                slotSelection = i;
                overwriteSlot = 0;
                voyagerSelection = 0;
            }
        }
        string scenario = new[] { "Frontier", "Conflict", "Scarcity" }[newCampaignScenario];
        var scenarioRect = new Rect(74, 858, 507, 44);
        FlightText(
            scenarioRect,
            "Scenario   /   " + scenario + (newGamePlus ? "    •    Legacy" : ""),
            19,
            fieldIce,
            false,
            TextAnchor.MiddleLeft
        );
        if (GameButton(scenarioRect, "", GUIStyle.none))
            newCampaignScenario = (newCampaignScenario + 1) % 3;
        var field = new Rect(1002, 737, 526, 151);
        VBox(field, new Color(0.021f, 0.062f, 0.075f, 0.9f));
        VBox(new Rect(field.x, field.y, 4, field.height), fieldAmber);
        FlightText(
            new Rect(1028, 753, 477, 33),
            realms ? "DRAGON REALMS    /    BEST   " + BestRealm
                : trials ? "RIFT TRIALS    /    ARCADE"
                : high ? "SUNWARD    /    SEPARATE RECORD"
                : pack ? "SKYRAY    /    SEPARATE RECORD"
                : road ? "FREE DRIVE   /   SEPARATE RECORD"
                : morning ? "SALTGLASS HOUSE    /    06:12"
                : umbra ? "UMBRA OBSERVATORY"
                : coast ? "SOUTH COAST CIRCUIT"
                : saved == null ? "DAWNPORT DISPATCH"
                : "LAST CHECKPOINT",
            19,
            fieldAmber,
            true
        );
        FlightText(
            new Rect(1028, 792, 472, 85),
            realms
                    ? "Track airborne dragons across 30 worlds. Break their dive, choose your next advantage and see how far you can go."
                : trials
                    ? "Hunt three planetary giants and face the Ark in orbit. Independent run with retries."
                : high
                    ? "Take a jet across the Sound. Launch on Aurora, recover a lost relay core and read the shadow of Umbra."
                : pack
                    ? "Suit up on the Glass Coast. Take off from the bridge, skim the water and bank between the towers."
                : road
                    ? "Cross Sound Bridge, change cars and run express freight between 15 stops. Your flight records stay separate."
                : morning
                    ? "Wake above the harbor. Someone aboard the next tide has sent a message home."
                : umbra
                    ? "Take three telescope exposures from close orbit. The observatory awards 35 science for the first complete set."
                : coast
                    ? "Race three local crews through the salt bends and turbine works. The grid is open."
                : saved == null
                    ? "Lantern 07 has six surveyors aboard. The storm is closing the coastal approach."
                : CampaignChapters.Titles[saved.campaign.chapter]
                    + "\n"
                    + FriendlySaveTime(saved.savedUtc),
            23,
            fieldIvory
        );
    }

    void DrawOperationBriefing()
    {
        var run = BriefingRun();
        bool won = run.phase == StormbreakRun.Phase.Success,
            failed = run.phase == StormbreakRun.Phase.Failed;
        FlightKicker(
            won || failed ? "DAWNPORT   /   FLIGHT REPORT" : "DAWNPORT   /   FLIGHT OPERATIONS"
        );
        FlightText(
            new Rect(68, 103, 900, 140),
            won ? "SIX ABOARD"
                : failed ? "SIGNAL LOST"
                : "STORMBREAK",
            103,
            fieldIvory,
            true
        );
        string lede =
            won ? "Lantern 07 is on the safe approach. All six surveyors are accounted for."
            : failed ? FailureCopy(run.failure)
            : "Lantern 07 is losing power off Pelagos. Six surveyors need a pilot to bring them home.";
        FlightText(new Rect(76, 256, 607, 122), lede, 29, fieldIvory);
        VBox(new Rect(75, 392, 607, 2), new Color(0.35f, 0.50f, 0.50f, 0.78f));
        if (won || failed)
        {
            FlightText(
                new Rect(77, 412, 274, 39),
                won ? "FLIGHT RATING" : "LAST FLIGHT",
                21,
                fieldAmber,
                true
            );
            FlightText(
                new Rect(77, 451, 417, 79),
                won ? StormbreakRun.RankName(run.lastRank) : FlightTime(run.elapsed),
                52,
                fieldIvory,
                true
            );
            FlightText(
                new Rect(77, 540, 600, 87),
                won
                    ? (
                        run.victories == 1
                            ? "First rescue    +90 alloy    +35 science    ·    Garage half price"
                            : "Recorded in your flight log"
                    )
                        + "\nFlight time    "
                        + FlightTime(run.elapsed)
                    : "Retry launches a fresh approach from Dawnport. Your campaign and previous flight records are safe.",
                22,
                fieldIce
            );
        }
        else
        {
            FlightText(
                new Rect(76, 407, 606, 34),
                run.IsLive ? "OPERATION IN PROGRESS" : "FLIGHT PLAN",
                21,
                fieldAmber,
                true
            );
            string[] legs =
            {
                "Cross three approach beacons.",
                "Match the transport at its port-side coupler.",
                "Keep formation until the crew reaches Dawnport.",
            };
            for (int i = 0; i < legs.Length; i++)
            {
                FlightText(
                    new Rect(78, 455 + i * 48, 51, 40),
                    (i + 1).ToString("00"),
                    24,
                    fieldAmber,
                    true
                );
                FlightText(new Rect(129, 453 + i * 48, 550, 44), legs[i], 24, fieldIvory);
            }
            FlightText(
                new Rect(77, 610, 613, 72),
                run.IsLive
                    ? "Your last completed stage is saved."
                    : "Deploy from Dawnport in flight record "
                        + (operationFromHome ? slotSelection : voyager.slot)
                        + ". First rescue earns 90 alloy and 35 science.",
                19,
                fieldIce
            );
        }
        for (int i = 0; i < OperationRows(); i++)
        {
            string label =
                i == 0
                    ? (
                        won ? "Return to free flight"
                        : failed ? "Retry rescue"
                        : run.IsLive ? "Resume operation"
                        : "Launch rescue"
                    )
                : i == 1
                    ? (
                        won ? "Fly again"
                        : failed ? "Return to free flight"
                        : run.IsLive ? "Restart from Dawnport"
                        : "Back"
                    )
                : failed ? "Back"
                : "Leave operation";
            if (FlightButton(new Rect(75, 687 + i * 64, 607, 54), label, voyagerSelection == i))
            {
                voyagerSelection = i;
                OperationPrimary();
                return;
            }
        }
        VBox(new Rect(1041, 739, 489, 147), new Color(0.02f, 0.059f, 0.077f, 0.94f));
        FlightText(
            new Rect(1066, 752, 444, 34),
            run.victories > 0 ? "PERSONAL BEST" : "PILOT CONTROLS",
            20,
            fieldAmber,
            true
        );
        string controls = PadMode
            ? "Right stick  Steer     R2  Throttle\nL2  Brake     Left stick  Translate"
            : preferences.Key(KeyCode.W)
                + " / "
                + preferences.Key(KeyCode.S)
                + "  Throttle     Mouse / arrows  Steer\n"
                + preferences.Key(KeyCode.Space)
                + "  Brake";
        FlightText(
            new Rect(1066, 795, 443, 79),
            run.victories > 0
                ? StormbreakRun.RankName(run.bestRank)
                    + "    "
                    + FlightTime(run.bestTime)
                    + "\n"
                    + run.victories
                    + " completed flights"
                : controls,
            22,
            fieldIvory
        );
    }

    static string FailureCopy(StormbreakRun.Failure failure)
    {
        switch (failure)
        {
            case StormbreakRun.Failure.TimeExpired:
                return "The approach window closed before the crew made it home.";
            case StormbreakRun.Failure.ShipLost:
                return "Your ship went down before the relief transport reached shelter.";
            default:
                return "The relief transport lost the shield link in the squall.";
        }
    }

    static string FlightTime(float seconds)
    {
        int whole = Mathf.Max(0, Mathf.FloorToInt(seconds));
        return (whole / 60).ToString("00") + ":" + (whole % 60).ToString("00");
    }

    static Vector2 FlightCanvasPoint(Vector3 screen)
    {
        float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 1000f);
        Vector2 offset = new Vector2(
            (Screen.width - 1600 * scale) * 0.5f,
            (Screen.height - 1000 * scale) * 0.5f
        );
        return (new Vector2(screen.x, Screen.height - screen.y) - offset) / scale;
    }
}
