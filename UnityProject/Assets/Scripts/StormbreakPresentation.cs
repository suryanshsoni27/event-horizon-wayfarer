using UnityEngine;

public sealed partial class DefenseGame
{
    PlanetWeatherDirector flightWeather;
    StormbreakArt flightRescueArt;
    StormbreakFrame flightFrame;
    bool flightFrameVisible,
        stormbreakCleanCapture,
        formationWarning,
        resultPresented;
    StormbreakRun.Phase heardPhase;
    int heardGate;
    float radioSeconds,
        resultSeconds,
        nextFormationWarning;
    string radioSpeaker,
        radioLine,
        localWeatherReadout;
    float weatherReadoutDelay;

    void ResetRescueReadout()
    {
        heardPhase = StormbreakRun.Phase.Idle;
        heardGate = -1;
        radioSeconds = resultSeconds = nextFormationWarning = 0;
        radioSpeaker = radioLine = string.Empty;
        resultPresented = formationWarning = false;
    }

    void ClearFlightPresentation()
    {
        flightFrameVisible = false;
        flightRescueArt?.Dispose();
        flightRescueArt = null;
        flightWeather?.Clear();
        localWeatherReadout = string.Empty;
        weatherReadoutDelay = 0;
        ResetRescueReadout();
    }

    void DisposeFlightPresentation()
    {
        ClearFlightPresentation();
        flightWeather?.Dispose();
        flightWeather = null;
        if (flightShade != null)
            Destroy(flightShade);
    }

    void StepFlightPresentation(float delta)
    {
        if (voyager == null || !campaignStarted || expedition == null || cam == null)
            return;
        bool running = !paused && !VoyagerMenuOpen && !civilOpen && !chartOpen && !upgradeOpen;
        float dt = running ? Mathf.Clamp(delta, 0, 0.1f) : 0;
        flightFrameVisible = TryStormbreakFrame(out flightFrame);
        if (flightFrameVisible)
        {
            if (flightRescueArt == null)
                flightRescueArt = new StormbreakArt();
            flightRescueArt.Step(flightFrame, Pos(player), dt, quality, !preferences.motion);
            if (running)
                RescueRadio(flightFrame, dt);
        }
        else if (flightRescueArt != null)
        {
            flightRescueArt.Dispose();
            flightRescueArt = null;
            ResetRescueReadout();
        }
        if (flightWeather == null)
            flightWeather = new PlanetWeatherDirector();
        float storm = flightFrameVisible ? flightFrame.storm : 0;
        flightWeather.Tick(
            cam,
            expedition.Nearest(cam.transform.position),
            preferences,
            simSeconds,
            dt,
            storm,
            FirstLightHere ? FirstLightFront
                : GlassSession && (GlassDriving || SunwardLow) ? CoastForecast
                : -1,
            FirstLightSheltered,
            firstQuay != null
                && FirstLightActive
                && Passage.InQuay
                && !Passage.OnTram
                && Passage.beat != FirstLightBeat.Descend
        );
        weatherReadoutDelay -= dt;
        if (!flightWeather.Active)
            localWeatherReadout = string.Empty;
        else if (weatherReadoutDelay <= 0 || string.IsNullOrEmpty(localWeatherReadout))
        {
            weatherReadoutDelay = 0.5f;
            string condition =
                flightWeather.Intensity < 0.15f ? "CLEAR"
                : flightWeather.Climate == SurfaceEcology.Biome.Arid ? "BLOWING DUST"
                : flightWeather.Climate == SurfaceEcology.Biome.Frozen ? "SNOW"
                : "RAIN";
            localWeatherReadout =
                condition
                + "   /   WIND "
                + Mathf.RoundToInt(flightWeather.Wind.magnitude)
                + " m/s";
        }
        voyagerAudio?.FieldMix(
            running && !VoyagerMenuOpen,
            FirstLightSheltered ? flightWeather.Intensity * .14f : flightWeather.Intensity,
            flightWeather.Climate,
            flightFrameVisible ? flightFrame.phase : StormbreakRun.Phase.Idle,
            storm,
            dt
        );
    }

    void Transmission(string speaker, string sentence, string cue)
    {
        radioSpeaker = speaker;
        radioLine = sentence;
        radioSeconds = 6.5f;
        voyagerAudio?.Cue(cue, Pos(player));
    }

    void RescueRadio(StormbreakFrame f, float dt)
    {
        radioSeconds = Mathf.Max(0, radioSeconds - dt);
        nextFormationWarning = Mathf.Max(0, nextFormationWarning - dt);
        if (heardPhase != f.phase)
        {
            switch (f.phase)
            {
                case StormbreakRun.Phase.Corridor:
                    Transmission(
                        "DAWNPORT TOWER",
                        "Lantern Seven is below the cloud deck. Follow the three coastal beacons.",
                        "field-radio"
                    );
                    break;
                case StormbreakRun.Phase.Rendezvous:
                    Transmission(
                        "LANTERN 07  /  PILOT",
                        "Six of us aboard. Come alongside the amber coupler on our left. Match our speed.",
                        "field-radio"
                    );
                    break;
                case StormbreakRun.Phase.Escort:
                    Transmission(
                        "LANTERN 07  /  ENGINEER",
                        "The shield is holding. Stay on our wing through the squall.",
                        "field-link"
                    );
                    break;
                case StormbreakRun.Phase.Success:
                    Transmission(
                        "DAWNPORT TOWER",
                        "Lantern Seven, we count six on the manifest. Welcome home.",
                        "field-win"
                    );
                    break;
                case StormbreakRun.Phase.Failed:
                    Transmission(
                        "DAWNPORT TOWER",
                        FailureCopy(voyager.stormbreak.failure),
                        "field-fail"
                    );
                    break;
            }
            heardPhase = f.phase;
        }
        else if (f.phase == StormbreakRun.Phase.Corridor && heardGate != f.gate)
            Transmission(
                "DAWNPORT TOWER",
                f.gate == 1
                    ? "First beacon clear. Bank left along the ridge."
                    : "Second beacon clear. Take the last gate out to sea.",
                "field-gate"
            );
        heardGate = f.gate;
        if (f.phase == StormbreakRun.Phase.Escort)
        {
            if (
                !f.inFormation
                && f.exposure > 0.45f
                && !formationWarning
                && nextFormationWarning <= 0
            )
            {
                Transmission(
                    "LANTERN 07  /  ENGINEER",
                    "Shield contact is fading. Close up on our port wing.",
                    "field-radio"
                );
                formationWarning = true;
                nextFormationWarning = 13;
            }
            if (f.inFormation && f.exposure < 0.1f)
                formationWarning = false;
        }
        if (FlightResult(f.phase) && !resultPresented)
        {
            resultSeconds += dt;
            if (resultSeconds >= 4.5f)
            {
                resultPresented = true;
                operationFromHome = false;
                OpenVoyager(VoyagerPanel.Stormbreak);
            }
        }
    }

    void DrawRescueInstruments(StormbreakFrame f)
    {
        bool corridor = f.phase == StormbreakRun.Phase.Corridor;
        bool rendezvous = f.phase == StormbreakRun.Phase.Rendezvous;
        bool live = voyager.stormbreak.IsLive;
        bool won = f.phase == StormbreakRun.Phase.Success;
        Color plate = new Color(0.018f, 0.049f, 0.059f, preferences.highContrast ? 1 : 0.88f);
        int leg =
            corridor ? 1
            : rendezvous ? 2
            : 3;
        string title =
            corridor ? "Follow the coast"
            : rendezvous ? "Couple to Lantern 07"
            : live ? "Shield the transport"
            : won ? "Six crew safe"
            : "Rescue interrupted";
        bool missedGate = corridor && Vector3.Dot(Pos(player) - f.objective, f.gateForward) > 3;
        string objective =
            missedGate ? "Missed gate. Circle behind the approach marker."
            : corridor ? "Fly through beacon " + (f.gate + 1) + " of 3"
            : rendezvous ? "Within 22 m  /  speed difference under 10 m/s"
            : live ? "Keep within " + Mathf.FloorToInt(f.formationRadius) + " m of the port wing"
            : "Returning to dispatch";
        VBox(new Rect(32, 28, 490, 113), plate);
        VBox(new Rect(32, 28, 5, 113), fieldAmber);
        FlightText(
            new Rect(54, 38, 448, 24),
            "DAWNPORT SAR     /     STORMBREAK    " + leg + " ⁄ 3",
            18,
            fieldAmber,
            true
        );
        FlightText(new Rect(53, 64, 452, 45), title, 35, fieldIvory, true);
        FlightText(new Rect(55, 109, 456, 26), objective, 19, fieldIce);
        VBox(new Rect(1320, 28, 246, 103), plate);
        FlightText(
            new Rect(1336, 40, 214, 25),
            "APPROACH WINDOW",
            18,
            fieldIce,
            true,
            TextAnchor.UpperRight
        );
        FlightText(
            new Rect(1336, 62, 214, 52),
            FlightTime(f.timeLeft),
            42,
            f.timeLeft < 35 ? fieldAmber : fieldIvory,
            true,
            TextAnchor.UpperRight
        );
        VBar(new Rect(1338, 117, 210, 4), 1 - f.storm, fieldIce);
        if (live)
        {
            var target =
                corridor ? "BEACON " + (f.gate + 1).ToString("00")
                : rendezvous ? "PORT COUPLER"
                : "LANTERN 07";
            Vector3 bearing = missedGate ? f.objective - f.gateForward * 55 : f.objective;
            DrawRescueBearing(
                bearing,
                missedGate ? "REJOIN APPROACH" : target,
                Vector3.Distance(Pos(player), bearing)
            );
            FlightLine(new Vector2(788, 500), new Vector2(796, 500), 1.5f, fieldIvory);
            FlightLine(new Vector2(804, 500), new Vector2(812, 500), 1.5f, fieldIvory);
            FlightLine(new Vector2(800, 490), new Vector2(800, 496), 1.5f, fieldIvory);
        }
        VBox(new Rect(32, 883, 325, 87), plate);
        FlightText(new Rect(52, 893, 132, 28), "AIRSPEED", 18, fieldIce, true);
        FlightText(new Rect(205, 893, 135, 28), "CLEARANCE", 18, fieldIce, true);
        FlightText(
            new Rect(51, 921, 149, 39),
            Vel(player).magnitude.ToString("F0") + " m/s",
            31,
            fieldIvory,
            true
        );
        FlightText(
            new Rect(204, 921, 135, 39),
            Mathf.Max(0, expedition.Alt(Pos(player))).ToString("F0") + " m",
            31,
            fieldIvory,
            true
        );
        VBox(new Rect(1150, 862, 416, 108), plate);
        string label =
            corridor ? "BEACONS CLEARED"
            : rendezvous ? "COUPLER SIGNAL"
            : "TRANSPORT SHIELD";
        float value =
            corridor ? f.gate / 3f
            : rendezvous ? f.link
            : f.integrity;
        FlightText(new Rect(1170, 873, 287, 31), label, 21, fieldIce, true);
        FlightText(
            new Rect(1440, 871, 106, 34),
            corridor ? f.gate + " / 3" : Mathf.RoundToInt(value * 100) + "%",
            25,
            fieldIvory,
            true,
            TextAnchor.UpperRight
        );
        VBar(new Rect(1170, 911, 376, 6), value, fieldAmber);
        string status =
            corridor ? "Hull   " + Mathf.RoundToInt(100 * health / Mathf.Max(1, HullMaximum)) + "%"
            : rendezvous ? "Speed difference   " + f.relativeSpeed.ToString("F1") + " m/s"
            : "Homeward   "
                + Mathf.RoundToInt(f.escort * 100)
                + "%      "
                + (
                    f.inFormation ? "In formation"
                    : live ? "Close formation"
                    : "Flight ended"
                );
        FlightText(new Rect(1170, 927, 379, 36), status, 20, fieldIvory);
        if (radioSeconds <= 0)
            return;
        VBox(new Rect(403, 860, 700, 110), plate);
        VBox(new Rect(403, 860, 4, 110), fieldIce);
        FlightText(new Rect(424, 871, 657, 26), radioSpeaker, 18, fieldIce, true);
        FlightText(new Rect(424, 899, 655, 62), radioLine, 22, fieldIvory);
    }

    void DrawRescueBearing(Vector3 world, string label, float distance)
    {
        var screen = cam.WorldToScreenPoint(world);
        Vector2 p = FlightCanvasPoint(screen);
        Vector2 center = new Vector2(800, 500);
        bool onScreen = screen.z > 0 && p.x > 155 && p.x < 1445 && p.y > 177 && p.y < 811;
        if (!onScreen)
        {
            Vector2 d = p - center;
            if (screen.z < 0)
                d = -d;
            if (d.sqrMagnitude < 0.0001f)
                d = Vector2.down;
            d.Normalize();
            float reach = Mathf.Min(
                642 / Mathf.Max(0.001f, Mathf.Abs(d.x)),
                307 / Mathf.Max(0.001f, Mathf.Abs(d.y))
            );
            p = center + d * reach;
            var tangent = new Vector2(-d.y, d.x);
            FlightLine(p - d * 16 + tangent * 8, p, 3, fieldAmber);
            FlightLine(p, p - d * 16 - tangent * 8, 3, fieldAmber);
        }
        else
        {
            Vector2 up = Vector2.up * 9,
                right = Vector2.right * 9;
            FlightLine(p - up, p + right, 2, fieldAmber);
            FlightLine(p + right, p + up, 2, fieldAmber);
            FlightLine(p + up, p - right, 2, fieldAmber);
            FlightLine(p - right, p - up, 2, fieldAmber);
        }
        var caption = new Rect(Mathf.Clamp(p.x - 106, 25, 1363), p.y + 14, 212, 31);
        VBox(caption, new Color(0.015f, 0.042f, 0.050f, 0.86f));
        FlightText(
            caption,
            label + "   " + Mathf.RoundToInt(distance) + " m",
            18,
            fieldIvory,
            true,
            TextAnchor.MiddleCenter
        );
    }

    void FlightLine(Vector2 a, Vector2 b, float width, Color ink)
    {
        var matrix = GUI.matrix;
        Vector2 delta = b - a;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, a);
        VBox(new Rect(a.x, a.y - width * 0.5f, delta.magnitude, width), ink);
        GUI.matrix = matrix;
    }
}
