using UnityEngine;

public sealed partial class DefenseGame
{
    void DrawTrial()
    {
        var t = rift;
        bool cover = paused || t.finished;
        if (t.clean && !cover)
            return;
        if (Event.current.type != EventType.Repaint)
            return;
        PrepareInstruments();
        GUI.depth = -3;
        GUI.matrix = Matrix4x4.TRS(
            Vector3.zero,
            Quaternion.identity,
            new Vector3(Screen.width / 1600f, Screen.height / 900f, 1)
        );
        Color bg = new Color(.006f, .016f, .032f, .86f);
        var hot = new Color(1, .24f, .15f);
        var mint = new Color(.25f, .94f, .8f);
        bool introductory = t.age < 3.25f || cover;
        if (introductory)
        {
            ShadeFlight(new Rect(-48, 4, 546, 146));
            VBox(new Rect(43, 47, 3, 63), fieldAmber);
            FlightText(
                new Rect(61, 41, 358, 32),
                t.realm > 0
                    ? $"REALM    /    {t.realm:00}    {t.name}"
                    : "RIFT    /    0" + (t.round + 1) + "    " + t.name,
                20,
                fieldAmber,
                true
            );
            FlightText(new Rect(60, 69, 362, 54), t.title, 32, fieldIvory, true);
        }
        if (t.Locked && t.swing.linger <= 0)
        {
            var foe = t.mark;
            float fraction = t.Orbit
                ? t.vessel.HP / (t.vessel.index == 0 ? 1200 : 110 * ThreatHealth)
                : foe.hp / foe.maxHp;
            string enemy = t.Orbit
                ? t.vessel.index == 0
                    ? "THE ARK"
                    : "ESCORT  0" + t.vessel.index
                : surface.CreatureName(foe);
            var dragon = t.Orbit ? null : foe.dragon;
            var echo = t.Orbit ? null : foe.echo;
            bool tell = !t.Orbit && (foe.omen > 0 || foe.attacking);
            // Keep the crown clear in the middle third of the shot.
            ShadeFlight(new Rect(897, 4, 758, 136));
            HuntMark(new Vector2(1522, 70), 71, false, tell ? fieldAmber : fieldIvory);
            FlightText(
                new Rect(1016, 33, 282, 40),
                enemy,
                27,
                fieldIvory,
                true,
                TextAnchor.MiddleLeft
            );
            FlightText(
                new Rect(1295, 35, 178, 38),
                tell
                        ? (
                            foe.omen > 0 && foe.cast != null
                                ? (foe.cast.read.Lead != 0 ? "INTERCEPT" : foe.cast.title)
                                : "DODGE"
                        )
                    : echo != null && echo.Active ? echo.Name
                    : dragon != null ? (dragon.height > .9f ? "AIRBORNE" : "GROUNDED")
                    : t.foeCount + "    IN RANGE",
                20,
                tell ? fieldAmber : fieldIce,
                true,
                TextAnchor.MiddleRight
            );
            if (voyagerQA && t.Orbit && Event.current.type == EventType.Repaint)
                orbitalHudPainted = true;
            EnergyTrack(1016, 81, 456, 7, fraction, tell ? fieldAmber : hot, 5);
            if (tell)
            {
                var timing = foe.omen > 0 ? foe.omen : foe.windup;
                VBox(
                    new Rect(
                        1016,
                        95,
                        456 * Mathf.Clamp01(timing / (foe.cast?.duration ?? 1.48f)),
                        3
                    ),
                    fieldAmber
                );
            }
        }
        ShadeFlight(new Rect(-58, 731, 583, 179));
        Color charge = t.flux >= 99.99f ? fieldAmber : mint;
        HuntMark(new Vector2(89, 819), 101, true, health < 30 ? hot : charge);
        FlightText(
            new Rect(150, 771, 127, 34),
            "VITALS   " + Mathf.CeilToInt(health),
            21,
            fieldIvory,
            true,
            TextAnchor.MiddleLeft
        );
        FlightText(
            new Rect(271, 771, 147, 34),
            "FLUX   " + Mathf.FloorToInt(t.flux) + "%",
            21,
            charge,
            true,
            TextAnchor.MiddleRight
        );
        EnergyTrack(150, 814, 268, 8, health / HullMaximum, health < 30 ? hot : fieldIvory, 4);
        EnergyTrack(150, 833, 268, 5, t.flux * .01f, charge, 10);
        // Full mappings remain available on pause.
        if (introductory)
        {
            ShadeFlight(new Rect(461, 733, 1280, 164));
            FlightText(
                new Rect(653, 771, 895, 39),
                PadMode
                    ? "SQUARE   Combo        R2   Hold & release        TRIANGLE   Fan        R1   Fall        L1   Eclipse"
                    : "J   Combo          Mouse 1   Hold & release          E   Fan          R   Fall          F   Eclipse",
                21,
                fieldIvory,
                true,
                TextAnchor.MiddleCenter
            );
            FlightText(
                new Rect(653, 811, 895, 36),
                PadMode
                    ? "Left stick   Move       Cross   Step       Circle   Guard       R3   Target       Options   Pause"
                    : "WASD   Move       Space   Step       Q   Guard       Tab   Target       Esc   Pause",
                20,
                fieldIce,
                false,
                TextAnchor.MiddleCenter
            );
        }
        if (!t.Orbit && t.Locked && t.streak > 0 && t.charge <= 0 && t.guard <= 0 && !cover)
        {
            // Three strokes show landed hits. The next stroke turns amber
            // when the next press is queued. The smaller rail shows expiry.
            for (int i = 0; i < 3; i++)
            {
                var rect = new Rect(70 + 47 * i, 720, 39, 5);
                VBox(rect, bg);
                if (i < t.combo)
                    VBox(rect, mint);
                else if (i == t.combo && t.swing.queued > 0)
                    VBox(rect, fieldAmber);
            }
            if (t.combo == 2 && !t.mark.glider && t.mark.dragon == null)
                FlightText(
                    new Rect(213, 707, 278, 32),
                    PadMode ? "SQUARE    Drive into stone" : "J    Drive into stone",
                    17,
                    fieldIvory,
                    true,
                    TextAnchor.MiddleLeft
                );
        }
        if (t.talk > 0 || t.charge > .015f)
        {
            ShadeFlight(new Rect(-24, 639, 495, 102));
            FlightText(
                new Rect(70, 658, 317, 43),
                t.charge > 0 ? "AURORA    " + Mathf.RoundToInt(t.charge * 100) + "%" : t.last,
                22,
                fieldIvory,
                true,
                TextAnchor.MiddleLeft
            );
            float remaining =
                t.charge > 0 ? t.charge
                : !t.Orbit && t.streak > 0 && t.combo < 3 && t.guard <= 0 ? t.streak / .94f
                : t.talk / 1.2f;
            VBox(new Rect(68, 705, 320 * remaining, 3), fieldAmber);
        }
        if (t.omen > 0)
        {
            ShadeFlight(new Rect(-32, 120, 550, 100));
            FlightText(
                new Rect(46, 146, 374, 51),
                OmenNames[t.round] + "    /    " + t.omen.ToString("0.0") + " s",
                23,
                fieldAmber,
                true,
                TextAnchor.MiddleCenter
            );
            VBox(new Rect(40, 198, 388 * Mathf.Clamp01(t.omen / 1.58f), 4), hot);
        }
        if (!cover)
            return;
        VBox(new Rect(381, 317, 838, 265), bg);
        VBox(new Rect(381, 317, 838, 3), fieldAmber);
        string title =
            paused ? "Flight suspended"
            : t.realm > 0 && t.victory ? "Realm " + t.realm + " cleared"
            : t.victory ? (t.Orbit ? "The Ark has fallen" : "Hunt complete")
            : "Signal lost";
        FlightText(
            new Rect(398, 346, 800, 79),
            title,
            53,
            fieldIvory,
            true,
            TextAnchor.MiddleCenter
        );
        FlightText(
            new Rect(398, 426, 800, 49),
            Mathf.RoundToInt(t.age)
                + " s     /     "
                + t.perfect
                + " reversals     /     "
                + t.total
                + " power committed",
            22,
            mint,
            false,
            TextAnchor.MiddleCenter
        );
        if (t.realm > 0 && t.victory && !paused)
        {
            FlightText(
                new Rect(398, 479, 800, 41),
                PadMode
                    ? "Cross   Start with 69% flux       Triangle   +23% direct damage"
                    : "Enter   Start with 69% flux       T   +23% direct damage",
                22,
                fieldIvory,
                true,
                TextAnchor.MiddleCenter
            );
            FlightText(
                new Rect(398, 525, 800, 36),
                (PadMode ? "Circle" : "Backspace")
                    + "   Main menu     /     Next   "
                    + ports[RealmIndex(t.realm + 1)].name
                    + "    /    Best   "
                    + BestRealm,
                19,
                fieldAmber,
                true,
                TextAnchor.MiddleCenter
            );
            return;
        }
        string action =
            paused ? "Resume"
            : t.victory ? (t.Orbit ? "New run" : "Continue")
            : "Retry";
        FlightText(
            new Rect(398, 499, 800, 54),
            (PadMode ? "Cross    " : "Enter    ")
                + action
                + (PadMode ? "        Circle    Main menu" : "        Backspace    Main menu"),
            24,
            fieldIvory,
            true,
            TextAnchor.MiddleCenter
        );
    }
}
