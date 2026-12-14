using UnityEngine;

public sealed partial class DefenseGame
{
    void DrawTrial()
    {
        var t = rift;
        bool cover = paused || t.finished;
        if (t.clean && !cover)
            return;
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
            VBox(new Rect(40, 31, 395, 99), bg);
            VBox(new Rect(40, 31, 4, 99), fieldAmber);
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
        if (t.Locked)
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
            VBox(new Rect(1013, 31, 545, 80), new Color(.016f, .023f, .041f, .72f));
            FlightText(new Rect(1033, 44, 320, 37), enemy, 25, fieldIvory, true);
            FlightText(
                new Rect(1361, 44, 174, 37),
                tell ? (foe.omen > 0 && foe.cast != null ? foe.cast.title : "DODGE")
                    : echo != null && echo.Active ? echo.Name
                    : dragon != null ? (dragon.height > .9f ? "AIRBORNE" : "GROUNDED")
                    : t.foeCount + "    IN RANGE",
                20,
                tell ? hot : fieldIce,
                true,
                TextAnchor.MiddleRight
            );
            if (voyagerQA && t.Orbit && Event.current.type == EventType.Repaint)
                orbitalHudPainted = true;
            VBox(new Rect(1033, 86, 501, 8), new Color(.27f, .18f, .19f));
            VBox(new Rect(1033, 86, 501 * Mathf.Clamp01(fraction), 8), tell ? fieldAmber : hot);
            for (int pip = 1; pip < 5; pip++)
                VBox(new Rect(1033 + 100.2f * pip, 85, 2, 10), bg);
            if (tell)
            {
                var timing = foe.omen > 0 ? foe.omen : foe.windup;
                VBox(
                    new Rect(
                        1033,
                        101,
                        501 * Mathf.Clamp01(timing / (foe.cast?.duration ?? 1.48f)),
                        3
                    ),
                    fieldAmber
                );
            }
        }
        VBox(new Rect(40, 761, 389, 100), bg);
        FlightText(
            new Rect(61, 775, 163, 27),
            "VITALS    " + Mathf.CeilToInt(health),
            19,
            fieldIvory,
            true
        );
        FlightText(
            new Rect(216, 775, 190, 27),
            "FLUX    " + Mathf.FloorToInt(t.flux) + "%",
            19,
            mint,
            true,
            TextAnchor.MiddleRight
        );
        VBox(
            new Rect(61, 812, 345 * Mathf.Clamp01(health / HullMaximum), 7),
            health < 30 ? hot : fieldIvory
        );
        VBox(new Rect(61, 830, 345 * t.flux * .01f, 10), t.flux >= 99.99f ? fieldAmber : mint);
        // Full mappings remain available on pause.
        if (introductory)
        {
            VBox(new Rect(643, 762, 915, 99), bg);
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
        if (t.talk > 0 || t.charge > 0)
        {
            VBox(new Rect(52, 649, 347, 59), bg);
            FlightText(
                new Rect(70, 658, 317, 43),
                t.charge > 0 ? "AURORA    " + Mathf.RoundToInt(t.charge * 100) + "%" : t.last,
                22,
                fieldIvory,
                true,
                TextAnchor.MiddleLeft
            );
            VBox(new Rect(52, 705, 347 * (t.charge > 0 ? t.charge : t.talk / 1.2f), 3), fieldAmber);
        }
        if (t.omen > 0)
        {
            VBox(new Rect(40, 142, 388, 60), bg);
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
