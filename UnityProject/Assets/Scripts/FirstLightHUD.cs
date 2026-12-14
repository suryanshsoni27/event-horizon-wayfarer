using UnityEngine;
using Beat = FirstLightBeat;

public sealed partial class DefenseGame
{
    bool firstLightClean;
    Texture2D firstLightKeyArt;
    static readonly string[] firstPlaces =
    {
        "",
        "Saltglass House",
        "Saltglass House",
        "Saltglass House",
        "Daybreak Quay",
        "Daybreak Quay",
        "Port road",
        "Berth fourteen",
        "Survey cutter",
        "Dawnport departure",
        "Spindle approach",
        "Spindle Relay",
        "Spindle Relay",
        "Umbra",
        "Umbra",
        "",
    };
    static readonly string[] firstObjectives =
    {
        "",
        "Collect the tide ledger",
        "Take the lift",
        "Ride to the promenade",
        "Meet Senn at the café",
        "Collect the quay rover",
        "Drive to the spaceport",
        "Board the silver cutter",
        "Take the helm",
        "Ascend over Pelagos",
        "Fly the three survey gates",
        "Connect to the relay",
        "Crossing to Umbra",
        "Listen to the carrier",
        "Who gets the recording?",
        "",
    };
    static readonly string[] firstActions =
    {
        "",
        "Pick up ledger",
        "Descend to quay",
        "",
        "Take recorder",
        "Enter six-wheel rover",
        "Park and leave rover",
        "Enter aft airlock",
        "Launch cutter",
        "Toggle flight guidance",
        "Toggle flight guidance",
        "Commit to the crossing",
        "Cancel crossing",
        "",
        "Warn the waterfront",
        "",
    };
    static readonly Color tideCopper = new Color(1, .72f, .48f),
        tideMist = new Color(.77f, .90f, .88f),
        tideInk = new Color(.029f, .061f, .075f, .86f);

    bool DrawFirstLight()
    {
        if (DrawTram())
            return true;
        if (returnOffer || Passage?.Returning == true)
            return DrawLanternSteps();
        if (!FirstLightActive)
            return false;
        if (firstLightClean)
            return true;
        var f = Passage;
        int n = (int)f.beat;
        string use = PadMode ? ControlHints("R1") : preferences.Key(KeyCode.E).ToString();
        string secondary = PadMode ? ControlHints("L1") : preferences.Key(KeyCode.B).ToString();
        string place = firstPlaces[n];
        string task = firstObjectives[n];
        bool interior = f.InQuay || f.OnDeck;
        bool prox =
            f.beat <= Beat.LiftLobby
            || f.beat >= Beat.Cafe && f.beat <= Beat.Bridge
            || f.cabinWatch;
        Vector3 target = FirstObjective();
        Vector3 here =
            interior ? FirstFeet
            : GroundActive ? expedition.Focus
            : Pos(player);
        float distance = Vector3.Distance(here, target);
        if (f.cabinWatch)
            task = "Return to the helm";
        if (f.beat == Beat.Approach)
            task =
                f.gates == 3
                    ? "Berth at Spindle Relay"
                    : "Fly survey gate " + (f.gates + 1) + " of 3";
        VBox(new Rect(43, 46, 3, 81), tideCopper);
        VBox(new Rect(46, 46, 456, 81), tideInk);
        FlightText(new Rect(64, 48, 419, 27), place.ToUpperInvariant(), 17, tideCopper, true);
        FlightText(new Rect(63, 75, 430, 48), task, 29, fieldIvory, true);
        float bar =
            f.beat == Beat.Descend ? f.lift
            : f.beat == Beat.Receiver ? f.exposure / passageConfig.listeningSeconds
            : f.beat == Beat.Jump ? f.beatTime / passageConfig.jumpSeconds
            : 0;
        if (bar > 0)
        {
            VBox(new Rect(46, 127, 456, 3), fieldInk);
            VBox(new Rect(46, 127, 456 * Mathf.Clamp01(bar), 3), tideMist);
        }
        string action = firstActions[n];
        if (f.beat == Beat.Wake && !f.blinds && distance > 2.05f)
            action = "Open the shutters";
        else if (f.beat == Beat.Waterfront && distance >= 18)
            action = PadMode
                ? ControlHints("R2 drive   ·   L2 brake")
                : "W to drive   ·   Space to brake";
        else if (f.beat == Beat.Receiver)
        {
            float radius = distance / ports[3].radius;
            action =
                radius < 8 || radius >= 39
                    ? use + "   Recover survey orbit"
                    : "Point at the shadow    ·    Local clock "
                        + FirstLightSettings.ClockRatio(radius).ToString("0.000")
                        + "×";
        }
        else if (f.cabinWatch)
            action = use + "   Take the helm";
        else if (f.beat == Beat.Station || f.beat == Beat.Choice)
            action =
                use
                + "   "
                + action
                + "      "
                + secondary
                + "   "
                + (f.beat == Beat.Choice ? "Keep it with Mara" : "Walk the deck");
        else if (f.beat == Beat.Descend)
            action = "Promenade   ·   " + Mathf.Lerp(15, 0, f.lift).ToString("0") + " m";
        else if (prox && distance > 2.3f)
            action =
                Mathf.CeilToInt(distance)
                + " m   ·   "
                + (
                    interior
                        ? (PadMode ? "Left stick to walk" : "WASD to walk")
                        : "Follow the berth marker"
                );
        else
            action = use + "   " + action;
        if (f.beat == Beat.Launch || f.beat == Beat.Approach)
            action += (f.guided ? "   ·   Guided" : "   ·   Manual");
        if (f.beat == Beat.Approach)
            action +=
                (PadMode ? "   D-pad down" : "   F3")
                + (f.watchPlanet ? "   Forward view" : "   Planet view");
        if (InSaltglass)
            action +=
                (PadMode ? "    /    D-pad down" : "    /    F3")
                + (Passage.squall ? "   Clear weather" : "   Coastal storm");
        if (WalkableWardrobe && interior && action.Length < 46)
            action += PadMode ? "    /    D-pad right   Outfits" : "    /    K   Outfits";
        var hint = new Rect(661, 897, 882, 52);
        VBox(hint, tideInk);
        FlightText(
            new Rect(hint.x + 12, hint.y + 2, hint.width - 26, 46),
            action,
            22,
            tideMist,
            false,
            TextAnchor.MiddleRight
        );
        if (dialogue?.Speaking == true)
            DrawSpeech();
        else if (firstRadioSeconds > 0)
        {
            VBox(new Rect(45, 756, 620, 111), tideInk);
            FlightText(new Rect(61, 760, 593, 28), firstRadioFrom, 15, tideCopper, true);
            FlightText(new Rect(61, 788, 589, 75), firstRadioLine, 21, fieldIvory);
        }
        if (prox || f.beat == Beat.Approach || f.beat == Beat.Launch || f.beat == Beat.Receiver)
        {
            var screen = cam.WorldToScreenPoint(target + (interior ? Vector3.zero : ShipUp * .6f));
            Vector2 p = FlightCanvasPoint(screen);
            if (screen.z < 0)
                p.x = p.x < 800 ? 1484 : 108;
            p.x = Mathf.Clamp(p.x, 78, 1520);
            p.y = Mathf.Clamp(p.y, 162, 839);
            if (distance > 1.1f)
            {
                VBox(new Rect(p.x - 8, p.y - 8, 16, 2), tideCopper);
                VBox(new Rect(p.x - 8, p.y - 8, 2, 7), tideCopper);
                VBox(new Rect(p.x + 6, p.y + 2, 2, 7), tideCopper);
                VBox(new Rect(p.x - 8, p.y + 7, 16, 2), tideCopper);
            }
        }
        return true;
    }
}
