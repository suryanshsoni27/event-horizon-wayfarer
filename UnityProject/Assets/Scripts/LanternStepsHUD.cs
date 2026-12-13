using UnityEngine;

public sealed partial class DefenseGame
{
    static readonly Color receiptInk = new Color(.022f, .042f, .055f, .92f);
    static readonly Color relayColour = new Color(.48f, .91f, .83f);
    static readonly Color warmRelay = new Color(1, .694f, .386f);
    static readonly string[] powerLoads = { "Clinic lights", "Ward heating", "Cold store" };
    static readonly string[] wireTracks = { "Harbour beacon", "Ferry channel", "Return carrier" };
    static readonly string[] publicSteps =
    {
        "Meet Senn at the café",
        "Collect Oran’s power cell",
        "Restore the clinic grid",
        "Return to Senn",
        "Clinic online   ·   +30 alloy",
    };
    static readonly string[] privateSteps =
    {
        "Meet Senn after closing",
        "Retrieve the pier reel",
        "Decode the wire with Oran",
        "Give Senn the message",
        "Signal found   ·   +45 science",
    };

    void DrawSpeech()
    {
        var card = dialogue?.Caption;
        if (card == null)
            return;
        float y = Passage.atPanel ? 813 : 790;
        var box = new Rect(301, y, 998, 113);
        VBox(box, receiptInk);
        VBox(new Rect(box.x, y, 4, 113), relayColour);
        FlightText(new Rect(329, y + 7, 925, 25), card.speaker, 20, relayColour, true);
        FlightText(new Rect(329, y + 31, 940, 76), card.text, 24, fieldIvory);
    }

    bool DrawLanternSteps()
    {
        if (firstLightClean)
            return true;
        var f = Passage;
        string use = PadMode ? ControlHints("R1") : preferences.Key(KeyCode.E).ToString();
        string back = PadMode ? ControlHints("L1") : preferences.Key(KeyCode.B).ToString();
        if (returnOffer)
        {
            VBox(new Rect(65, 172, 544, 244), receiptInk);
            VBox(new Rect(65, 172, 5, 244), warmRelay);
            FlightText(
                new Rect(96, 197, 476, 31),
                "PELAGOS   /   RETURN TRANSMISSION",
                19,
                warmRelay,
                true
            );
            FlightText(new Rect(94, 238, 481, 60), ReturnTitle, 44, fieldIvory, true);
            FlightText(
                new Rect(96, 307, 473, 44),
                use + "    Return to Senn",
                25,
                relayColour,
                true
            );
            FlightText(
                new Rect(96, 358, 492, 43),
                back + "    Stay in orbit     ·     Rejoin from Pause",
                20,
                tideMist
            );
            DrawSpeech();
            return true;
        }
        if (f.atPanel)
        {
            DrawRelayTuner(use, back);
            DrawSpeech();
            return true;
        }
        if (localView && dialogue?.LocalReply == true)
        {
            DrawSpeech();
            return true;
        }
        if (conversationCamera && dialogue?.Speaking == true)
        {
            DrawSpeech();
            FlightText(
                new Rect(1133, 927, 387, 28),
                use + "    Skip dialogue",
                18,
                fieldIvory,
                true,
                TextAnchor.MiddleRight
            );
            return true;
        }
        string task = (f.PublicBand ? publicSteps : privateSteps)[f.returnPhase];
        Color accent = f.PublicBand ? warmRelay : relayColour;
        VBox(new Rect(43, 43, 459, 97), receiptInk);
        VBox(new Rect(43, 43, 4, 97), accent);
        FlightText(
            new Rect(65, 51, 426, 27),
            ReturnTitle + "    /    " + ReturnPlace,
            18,
            accent,
            true
        );
        FlightText(new Rect(64, 80, 430, 49), task, 29, fieldIvory, true);
        int completed = Mathf.Min(f.returnPhase, 4);
        for (int i = 0; i < 4; i++)
            VBox(
                new Rect(48 + i * 114, 137, 111, 3),
                i < completed ? accent : new Color(.36f, .45f, .49f, .64f)
            );
        Vector3 goal = ReturnObjective();
        float distance = Vector3.Distance(FirstFeet, goal);
        bool nearby = distance < (f.returnPhase == 4 ? 4.2f : 2.3f);
        bool desk = f.PublicBand ? f.returnPhase == 1 : f.returnPhase == 2;
        bool atSenn =
            Vector3.Distance(FirstFeet, firstQuay.World(FirstLightQuay.Spot.Counter)) < 2.3f;
        string context;
        if (nearby)
            context =
                use
                + "    "
                + (
                    f.returnPhase switch
                    {
                        1 => f.PublicBand ? "Take the cell" : "Unhook the wire reel",
                        2 => f.PublicBand ? "Connect power" : "Tune the receiver",
                        4 => "Enter Survey 06",
                        _ => "Talk to Senn",
                    }
                );
        else if (atSenn)
            context = use + "    Check in with Senn";
        else if (
            f.returnPhase == 2
            && f.PublicBand
            && Vector3.Distance(FirstFeet, firstQuay.World(firstQuay.LanternDesk)) < 2.3f
        )
            context = use + "    Check in with Oran";
        else if (residents.NearbySpeaker(FirstFeet) >= 0)
            context =
                use + "    Talk to resident     ·     " + Mathf.CeilToInt(distance) + " m to goal";
        else
        {
            Vector3 local = f.localFeet;
            string route =
                desk && local.z > -9 ? "Climb Lantern Steps"
                : !desk && local.z < -10 ? "Descend to the quay"
                : f.returnPhase == 4 ? "Explore or return to the rover"
                : f.returnPhase == 2 && f.PublicBand ? "Carry the cell to the awning"
                : f.returnPhase == 1 && !f.PublicBand ? "Follow the wooden pier"
                : ReturnPlace;
            context = route + "    ·    " + Mathf.CeilToInt(distance) + " m";
            if (desk && local.z > -6 || !desk && local.z < -25)
                goal = firstQuay.World(new Vector3(14.5f, desk ? 0 : 5.1f, desk ? -7.25f : -24.5f));
            var screen = cam.WorldToScreenPoint(goal + firstQuay.Root.up * 1.2f);
            var p = FlightCanvasPoint(screen);
            p.x = screen.z <= 0 ? (p.x < 800 ? 1520 : 80) : Mathf.Clamp(p.x, 80, 1520);
            p.y = Mathf.Clamp(p.y, 180, 755);
            for (int k = 0; k < 9; k++)
            {
                float w = 10 - Mathf.Abs(4 - k) * 2;
                VBox(new Rect(p.x - w, p.y + 2 * k, 2 * w, 2), accent);
            }
        }
        if (dialogue?.Speaking == true)
            DrawSpeech();
        else if (storyFeedbackSeconds > 0)
        {
            VBox(new Rect(305, 766, 990, 103), receiptInk);
            FlightText(new Rect(335, 780, 930, 78), storyFeedback, 23, fieldIvory);
        }
        if (f.returnPhase == 2)
        {
            VBox(new Rect(47, 148, 267, 39), receiptInk);
            FlightText(
                new Rect(65, 154, 240, 29),
                f.PublicBand ? "CARRYING   /   POWER CELL" : "CARRYING   /   WIRE REEL",
                17,
                tideMist,
                true
            );
        }
        VBox(new Rect(934, 917, 603, 51), receiptInk);
        FlightText(
            new Rect(948, 917, 558, 49),
            context,
            22,
            fieldIvory,
            false,
            TextAnchor.MiddleRight
        );
        return true;
    }

    void DrawRelayTuner(string use, string back)
    {
        var f = Passage;
        int target = f.PanelTarget;
        bool exact = target == f.dial;
        Color band = f.PublicBand ? warmRelay : relayColour;
        Color fault = new Color(1, .43f, .29f);
        Color ink =
            panelMiss > 0 ? fault
            : exact ? relayColour
            : fieldIvory;
        float x = 405,
            y = 422;
        VBox(new Rect(x, y, 790, 352), receiptInk);
        VBox(new Rect(x, y, 790, 4), band);
        FlightText(
            new Rect(x + 32, y + 23, 480, 30),
            f.PublicBand ? "DAYBREAK   /   DISTRIBUTION" : "LANTERN   /   WIRE READER",
            21,
            band,
            true
        );
        FlightText(
            new Rect(x + 31, y + 55, 525, 59),
            (f.PublicBand ? powerLoads : wireTracks)[f.circuit],
            39,
            fieldIvory,
            true
        );
        for (int i = 0; i < 3; i++)
            VBox(
                new Rect(x + 578 + i * 61, y + 39, 52, 5),
                i < f.circuit ? relayColour
                    : i == f.circuit ? band
                    : new Color(.30f, .37f, .39f)
            );
        string unit = f.PublicBand ? " V" : " kHz";
        string value(int i) => (f.PublicBand ? 12 + 6 * i : 72 + 3 * i) + unit;
        FlightText(
            new Rect(x + 465, y + 67, 290, 42),
            "Target   " + value(target),
            24,
            band,
            true,
            TextAnchor.MiddleRight
        );
        for (int j = 0; j < 6; j++)
        {
            var pad = new Rect(x + 32 + j * 122, y + 124, 115, 72);
            VBox(pad, j == f.dial ? ink : new Color(.14f, .21f, .24f));
            if (j == target)
                VBox(new Rect(pad.x + 20, pad.y - 7, 75, 4), band);
            FlightText(
                pad,
                value(j),
                24,
                j == f.dial ? receiptInk : fieldIvory,
                true,
                TextAnchor.MiddleCenter
            );
        }
        string state =
            panelMiss > 0 ? "Off target. Adjust the dial and try again."
            : exact ? "Aligned. Lock this setting."
            : "Match the highlighted target.";
        FlightText(new Rect(x + 33, y + 209, 729, 39), state, 22, ink);
        string adjust = PadMode
            ? "D-pad left / right"
            : preferences.Key(KeyCode.A) + " / " + preferences.Key(KeyCode.D);
        FlightText(
            new Rect(x + 33, y + 276, 728, 42),
            adjust + "    Adjust          " + use + "    Lock          " + back + "    Step away",
            22,
            tideMist,
            true
        );
    }
}
