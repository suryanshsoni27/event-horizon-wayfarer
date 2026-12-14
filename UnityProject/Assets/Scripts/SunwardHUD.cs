using UnityEngine;
using L = SunwardRun.Leg;

public sealed partial class DefenseGame
{
    void DrawSunward()
    {
        var f = RunArc;
        var stage = f.leg;
        string use = PadMode ? ControlHints("R1") : preferences.Key(KeyCode.E).ToString();
        string go = PadMode ? "R2" : "W";
        string move = PadMode ? "Left stick" : "WASD";
        string hint,
            detail;
        Vector3? marker = null;
        switch (stage)
        {
            case L.FlightDeck:
                float range = Vector3.Distance(expedition.Focus, FlightDeckApproach);
                marker = FlightDeckApproach;
                hint =
                    range < 14 ? use + "    Board Petrel"
                    : expedition.Outfit != FieldKit.Skyray
                        ? (PadMode ? "D-pad right" : "K") + "    Equip Skyray"
                    : !expedition.Jets ? (PadMode ? "Cross" : "Space") + "    Launch the suit"
                    : f.guide ? use + "    Cancel rendezvous"
                    : use + "    Guide me to Petrel";
                detail = "North Channel    /    " + Mathf.RoundToInt(range) + " m";
                break;
            case L.Jet:
                marker = JetTarget;
                hint =
                    go
                    + "    Thrust       "
                    + (PadMode ? "Left stick" : "A/D and arrows")
                    + "    Steer       "
                    + (PadMode ? "L2" : "S")
                    + "    Brake";
                detail = "Breakwater approach    " + (f.passage + 1) + " / 4";
                break;
            case L.Pad:
                hint = use + "    Ignite Aurora";
                detail = "Petrel secured    /    Launch clearance granted";
                break;
            case L.Burn:
                hint =
                    go
                    + "    Full burn       "
                    + (PadMode ? "Left stick" : "A/D and arrows")
                    + "    Trim";
                detail =
                    f.age < AuroraLaunchArt.SeparationTime
                        ? "Aurora    /    Side boosters firing"
                        : "Aurora    /    Core stage";
                break;
            case L.Orbit:
                hint = use + "    Begin the Spindle approach";
                detail = "Main stage released    /    Pelagos orbit";
                break;
            case L.Relay:
                marker = FlightMark;
                hint =
                    go
                    + "    Fly to the beacon      "
                    + (PadMode ? "D-pad down" : "F3")
                    + "    Switch view";
                detail =
                    f.gates == 3
                        ? "Spindle    /    Match velocity"
                        : "Spindle    /    Beacon " + (f.gates + 1) + " of 3";
                break;
            case L.Suit:
                var target = f.core ? SunwardRun.Hatch : SunwardRun.Probe;
                float gap = Vector3.Distance(target, f.eva);
                marker = Pos(player) + RelayRotation * target;
                hint =
                    f.core ? (PadMode ? "Left stick back" : "S") + "    Return to the hatch"
                    : gap < 3 ? "Hold " + use + "    Recover the clock"
                    : move
                        + "    Approach the clock       "
                        + (PadMode ? "Cross / L2" : "Space / Ctrl")
                        + "    Rise / fall";
                detail =
                    (f.core ? "Clock secured" : "Spindle    /    Stray chronometer")
                    + "    "
                    + gap.ToString("0.0")
                    + " m";
                break;
            case L.Link:
                hint = use + "    Jump to Umbra";
                detail = "The lost clock is running nine minutes ahead";
                break;
            case L.Exposure:
                hint = "Hold " + use + "    Expose three plates       " + go + "    Zoom";
                detail = "Umbra    /    " + plateNames[Mathf.Clamp(voyager.umbraPlate, 0, 2)];
                if (TrySurveyTarget(out _, out var point, out _))
                    marker = point;
                break;
            default:
                hint = use + "    Fly Sunward again      " + go + "    Observe Umbra";
                detail = "Clock synchronized    /    Three plates archived";
                break;
        }
        VBox(new Rect(44, 49, 544, 106), kitBack);
        VBox(new Rect(44, 49, 4, 106), fieldAmber);
        FlightText(
            new Rect(69, 61, 497, 34),
            "SUNWARD     /     0" + f.Chapter + "    " + f.ChapterTitle.ToUpperInvariant(),
            20,
            kitEdge,
            true
        );
        FlightText(new Rect(69, 98, 500, 54), detail, 23, fieldIvory, true);
        if (stage == L.Burn || stage == L.Jet || stage == L.Relay)
        {
            float h = (Pos(player) - ArcPlanet).magnitude - ports[0].radius;
            VBox(new Rect(1190, 49, 355, 95), kitBack);
            FlightText(new Rect(1212, 62, 310, 30), "HEIGHT     /     SPEED", 17, kitEdge, true);
            FlightText(
                new Rect(1210, 95, 315, 44),
                Mathf.RoundToInt(h) + " m      " + Mathf.RoundToInt(Vel(player).magnitude) + " m/s",
                25,
                fieldIvory,
                true
            );
        }
        if (stage == L.Homecoming && f.age < 10)
        {
            VBox(new Rect(415, 750, 770, 90), kitBack);
            FlightText(
                new Rect(430, 754, 740, 34),
                "SENN    /    DAWNPORT RECEIVER",
                18,
                kitEdge,
                true,
                TextAnchor.MiddleCenter
            );
            FlightText(
                new Rect(430, 790, 740, 40),
                "I heard you, pilot. Nine minutes before you spoke.",
                25,
                fieldIvory,
                true,
                TextAnchor.MiddleCenter
            );
        }
        if (marker.HasValue)
        {
            var plane = cam.WorldToScreenPoint(marker.Value);
            var p = FlightCanvasPoint(plane);
            if (plane.z < 0)
                p = new Vector2(p.x < 800 ? 1511 : 89, 500);
            p.x = Mathf.Clamp(p.x, 86, 1514);
            p.y = Mathf.Clamp(p.y, 175, 813);
            for (int i = 0; i < 4; i++)
            {
                int x = i % 2 == 0 ? -1 : 1,
                    y = i < 2 ? -1 : 1;
                VBox(new Rect(p.x + x * 19 - (x > 0 ? 9 : 0), p.y + y * 19, 9, 2), fieldAmber);
                VBox(new Rect(p.x + x * 19, p.y + y * 19 - (y > 0 ? 9 : 0), 2, 9), fieldAmber);
            }
        }
        VBox(new Rect(374, 885, 852, 63), kitBack);
        FlightText(
            new Rect(380, 885, 840, 63),
            hint,
            21,
            fieldIvory,
            false,
            TextAnchor.MiddleCenter
        );
        float progress =
            stage == L.Suit ? f.contact
            : stage == L.Exposure ? (voyager.umbraPlate + voyager.umbraExposure / 1.8f) / 3
            : 0;
        if (progress > 0)
            VBox(new Rect(374, 944, 852 * progress, 4), kitEdge);
    }
}
