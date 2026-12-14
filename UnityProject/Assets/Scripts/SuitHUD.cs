using UnityEngine;

public sealed partial class DefenseGame
{
    static readonly string[] KitNames = { "Tide Service", "Quay jacket", "Skyray" };
    static readonly string[] KitRoles =
    {
        "Astronaut   /   EVA",
        "Everyday   /   Off duty",
        "Powered   /   Jet flight",
    };
    static readonly Color kitBack = new Color(0.025f, 0.071f, 0.091f, 0.955f),
        kitEdge = new Color(0.38f, 0.92f, 0.91f);

    void FitPanel()
    {
        VBox(new Rect(47, 106, 560, 780), kitBack);
        VBox(new Rect(47, 106, 560, 4), kitEdge);
        FlightText(new Rect(86, 146, 465, 32), "PELAGOS     /     FIELD LOCKER", 19, kitEdge, true);
        FlightText(new Rect(82, 182, 484, 83), "Outfits", 61, fieldIvory, true);
        for (int i = 0; i < 3; i++)
        {
            bool on = i == (int)expedition.Outfit;
            var r = new Rect(82, 289 + i * 116, 490, 106);
            VBox(r, on ? new Color(0.115f, 0.28f, 0.31f, 1) : new Color(0.07f, 0.135f, 0.166f, 1));
            if (on)
                VBox(new Rect(r.x, r.y, 5, r.height), fieldAmber);
            FlightText(
                new Rect(105, r.y + 18, 52, 36),
                "0" + (i + 1),
                20,
                on ? fieldAmber : fieldIce,
                true
            );
            FlightText(new Rect(165, r.y + 10, 380, 46), KitNames[i], 31, fieldIvory, true);
            FlightText(new Rect(166, r.y + 58, 380, 37), KitRoles[i], 20, on ? kitEdge : fieldIce);
            if (GameButton(r, "", GUIStyle.none))
                expedition.Equip((FieldKit)i);
        }
        string caption =
            expedition.Outfit == FieldKit.Skyray
                ? (
                    GroundActive
                        ? "Ready for takeoff. Release lift to hover."
                        : "Launch outside after leaving a vehicle."
                )
            : expedition.Outfit == FieldKit.Astronaut ? "Sealed visor and life support."
            : "Waxed canvas, denim and harbor boots.";
        FlightText(new Rect(86, 652, 487, 80), caption, 22, fieldIvory);
        FlightText(
            new Rect(86, 722, 477, 38),
            PadMode
                ? "D-pad    Select          Right stick    Rotate"
                : "W / S    Select             A / D    Rotate",
            20,
            fieldIce
        );
        var accept = new Rect(82, 782, 268, 66);
        var cancel = new Rect(360, 782, 212, 66);
        if (FlightButton(accept, PadMode ? ControlHints("Cross   Equip") : "Enter   Equip", true))
            CloseFitting(true);
        if (FlightButton(cancel, PadMode ? ControlHints("Circle   Back") : "Esc   Back", false))
            CloseFitting(false);
    }

    bool DrawSuitKit()
    {
        if (fitting)
        {
            FitPanel();
            return true;
        }
        if (Sunward && !paused && outcome == "" && !inTidal)
        {
            if (!suitClean)
                DrawSunward();
            return true;
        }
        if (paused || outcome != "" || !GroundActive || (!SkyPatrol && !expedition.Jets))
            return false;
        if (suitClean)
            return true;
        DrawBellLine();
        bool flying = expedition.Jets;
        bool powered = expedition.Outfit == FieldKit.Skyray;
        string mode =
            expedition.Skimming ? "SKIM"
            : expedition.Landing ? "LANDING"
            : flying
                ? (
                    expedition.FlightLean > 0.5f ? "BOOST"
                    : expedition.Speed < 1 ? "HOVER"
                    : "CRUISE"
                )
            : KitNames[(int)expedition.Outfit].ToUpperInvariant();
        var label = new Rect(48, 54, 328, 86);
        VBox(label, kitBack);
        VBox(new Rect(48, 54, 4, 86), kitEdge);
        FlightText(
            new Rect(70, 65, 290, 26),
            flying ? "SKYRAY   /   VECTOR JETS" : "GLASS COAST   /   PELAGOS",
            16,
            kitEdge,
            true
        );
        FlightText(new Rect(69, 88, 290, 49), mode, 28, fieldIvory, true);

        if (flying)
        {
            float altitude = Mathf.Max(0, expedition.JetClearance);
            var speed = Mathf.RoundToInt(expedition.Speed * 3.6f);
            VBox(new Rect(1180, 55, 370, 85), kitBack);
            FlightText(new Rect(1201, 64, 150, 25), "KM/H", 16, kitEdge, true);
            FlightText(new Rect(1366, 64, 163, 25), "HEIGHT   /   M", 16, kitEdge, true);
            FlightText(new Rect(1200, 85, 150, 52), speed.ToString("000"), 31, fieldIvory, true);
            FlightText(
                new Rect(1365, 85, 160, 52),
                altitude.ToString(altitude < 10 ? "0.0" : "0"),
                31,
                fieldIvory,
                true
            );
            VBox(new Rect(1180, 139, 370 * Mathf.Clamp01(speed / 223f), 3), fieldAmber);
        }
        float range = Vector3.Distance(Pos(player), expedition.Focus);
        string hint = flying
            ? (
                expedition.Landing
                    ? (PadMode ? "Cross    Cancel landing" : "Space    Cancel landing")
                : PadMode
                    ? "Cross    Rise          L2    Descend          R2    Boost          Circle    Land"
                : "Space    Rise          Ctrl    Descend          Shift    Boost          Q    Land"
            )
            : (
                powered
                    ? (PadMode ? "Cross    Launch          " : "Space    Launch          ")
                    : (PadMode ? "Cross    Jump          " : "Space    Jump          ")
            )
                + (PadMode ? "D-pad right    Outfits" : "K    Outfits")
                + (
                    range < 6
                        ? (PadMode ? "          Triangle    Board" : "          J    Board")
                        : ""
                );
        if (PadMode)
            hint = ControlHints(hint);
        if (SkyPatrol && range < 6)
        {
            VBox(new Rect(48, 148, 328, 42), kitBack);
            FlightText(
                new Rect(68, 148, 302, 42),
                PadMode ? "D-pad up   Sky       R3   HUD" : "F3   Change sky      V   HUD",
                17,
                fieldIvory,
                false,
                TextAnchor.MiddleLeft
            );
        }
        if (range >= 6 && SkyPatrol)
        {
            var delta = Pos(player) - expedition.Focus;
            float turn = Vector3.SignedAngle(
                Vector3.ProjectOnPlane(cam.transform.forward, ShipUp),
                Vector3.ProjectOnPlane(delta, ShipUp),
                ShipUp
            );
            string where =
                Mathf.Abs(turn) < 13 ? "Ahead"
                : turn < 0 ? "Left"
                : "Right";
            VBox(new Rect(48, 156, 288, 47), kitBack);
            FlightText(
                new Rect(64, 155, 259, 49),
                "Vehicle    " + Mathf.RoundToInt(range) + " m    " + where,
                18,
                fieldIce,
                false,
                TextAnchor.MiddleLeft
            );
        }
        float width = flying ? 840 : 748;
        VBox(new Rect(800 - width / 2, 890, width, 58), kitBack);
        FlightText(
            new Rect(800 - width / 2, 890, width, 58),
            hint,
            19,
            fieldIvory,
            false,
            TextAnchor.MiddleCenter
        );
        return true;
    }
}
