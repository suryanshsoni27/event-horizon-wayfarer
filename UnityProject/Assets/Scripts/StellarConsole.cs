using UnityEngine;
using Button = PilotInput.Button;

public sealed partial class DefenseGame
{
    DysonAlignment alignment;
    int scalePage;
    string stellarStatus;
    static readonly Vector2 TrackCenter = new Vector2(475, 537);
    const float TrackRadius = 334;
    static readonly Color thermalRed = new Color(1, .33f, .19f);

    void ResetStellarConsole()
    {
        alignment = null;
        stellarStatus = null;
        scalePage = 0;
    }

    void InspectScale(int page)
    {
        scalePage = page;
        civilizationScene.Preview(5, page, civilPaint, civilization);
        Controls.SuppressUntilNeutral();
    }

    void BeginStellarLink()
    {
        var m = civilization;
        if (m.dysonWorking && !m.Tuning)
        {
            CloseCivilization();
            return;
        }
        if (m.dysonBuilt >= 12)
        {
            InspectScale(1);
            return;
        }
        if (
            !m.Tuning
            && !m.BeginDyson(m.dysonBuilt > 0 ? m.dysonSystem : chartSystem, out stellarStatus)
        )
            return;
        alignment = new DysonAlignment(m, preferences?.difficulty ?? 1);
        stellarStatus = null;
        civilizationScene.Preview(5, 0, civilPaint, m);
        Controls.SuppressUntilNeutral();
        SaveCivilization();
    }

    bool DysonInput(float dt)
    {
        bool close =
            GameKeyDown(KeyCode.Escape)
            || GameKeyDown(KeyCode.B)
            || PadDown(Button.Circle)
            || PadDown(Button.Options);
        bool next = GameKeyDown(KeyCode.C) || PadDown(Button.Square);
        if (scalePage > 0)
        {
            if (close)
                InspectScale(0);
            else if (next || PadDown(Button.R1) || GameKeyDown(KeyCode.RightArrow))
                InspectScale(1 + scalePage % 3);
            else if (PadDown(Button.L1) || GameKeyDown(KeyCode.LeftArrow))
                InspectScale(1 + (scalePage + 1) % 3);
            return true;
        }
        if (alignment == null)
        {
            if (next)
            {
                InspectScale(1);
                return true;
            }
            return false;
        }
        if (close || alignment.Model != civilization)
        {
            alignment = null;
            Controls.SuppressUntilNeutral();
            return true;
        }
        if (!civilization.Tuning)
        {
            if (PadDown(Button.Cross) || GameKeyDown(KeyCode.Return))
            {
                alignment = null;
                CloseCivilization();
            }
            return true;
        }
        var move =
            Controls.Move
            + new Vector2(
                (GameKey(KeyCode.D) ? 1 : 0) - (GameKey(KeyCode.A) ? 1 : 0),
                (GameKey(KeyCode.W) ? 1 : 0) - (GameKey(KeyCode.S) ? 1 : 0)
            );
        bool vent = Controls.L2 > .3f || GameKey(KeyCode.LeftShift) || GameMouse(1);
        bool charge = Controls.R2 > .3f || GameKey(KeyCode.Space);
        if (GameMouse(0))
        {
            var cursor = new Vector2(
                Input.mousePosition.x / Screen.width * 1600,
                1000 - Input.mousePosition.y / Screen.height * 1000
            );
            var p = (cursor - TrackCenter) / TrackRadius;
            if (p.sqrMagnitude <= 1.2f)
            {
                p.y = -p.y;
                move = Vector2.ClampMagnitude((p - alignment.Pilot) * 15, 1);
                charge = true;
            }
        }
        var result = alignment.Step(dt, move, charge, vent);
        if (result != DysonAlignment.Result.Tracking)
        {
            if (!SaveCivilization() && !qa)
                stellarStatus = "Local save unavailable. Keep this session open.";
            if (result == DysonAlignment.Result.Complete)
                civilizationScene.Preview(5, 0, civilPaint, civilization);
        }
        return true;
    }

    void DrawCivilDyson()
    {
        var m = civilization;
        bool full = m.dysonBuilt >= 12;
        int system = m.dysonWorking || m.dysonBuilt > 0 ? m.dysonSystem : chartSystem;
        bool ready = m.ReadyForDyson(system, out string message);
        CText(
            new Rect(57, 296, 841, 32),
            full
                ? "DYSON PROJECT    /    TYPE II"
                : $"SECTOR  {m.dysonBuilt + 1:00} / 12    +    {m.LockCount} OPTICAL LINKS",
            civCaption,
            civCyan
        );
        CText(new Rect(54, 334, 845, 61), m.SectorName, civHero);
        CText(
            new Rect(58, 410, 817, 81),
            full
                ? "All 672 collector fields are online. Their combined output feeds the grid on every settled world."
                : "Track each relay with the reticle. Hold the link inside the ring. Vent before the flare. A fault costs one secured link.",
            civBody
        );
        for (int i = 0; i < 12; i++)
        {
            float x = 58 + i * 68;
            CBox(
                new Rect(x, 495, 58, 60),
                i < m.dysonBuilt ? new Color(.05f, .44f, .4f) : civPanel
            );
            if (i == m.dysonBuilt)
                CBox(new Rect(x, 495, 58, 3), civAmber);
            CText(new Rect(x + 16, 514, 40, 32), (i + 1).ToString("D2"), civCaption, civInk);
        }
        CText(
            new Rect(59, 580, 835, 50),
            $"{m.dysonBuilt * DysonScale.Fields:N0} FIELDS     /     +{m.dysonBuilt * 22} ENERGY PER SECOND",
            civHeading
        );
        if (full || m.dysonWorking)
        {
            float f =
                full ? 1
                : m.Tuning ? 1 - (float)m.dysonPending / m.LockCount
                : m.dysonWork;
            CBar(new Rect(60, 655, 785, 15), f, civCyan);
            CText(
                new Rect(60, 691, 820, 88),
                full
                        ? $"{DysonScale.Fields * 12 * DysonScale.Rafts:N0} rafts at a mean radius of 14,960,000 km."
                    : m.Tuning
                        ? $"{m.LockCount - m.dysonPending} links secured. Resume the shift without paying again."
                    : $"Assembly {f:P0}     /     {Mathf.CeilToInt((1 - f) * 24)} s left in flight.",
                civBody
            );
        }
        else
        {
            void Line(int row, string title, int value, int required)
            {
                float y = 638 + row * 39;
                CText(new Rect(60, y, 330, 35), title, civBody);
                CText(
                    new Rect(401, y, 120, 36),
                    $"{value} / {required}",
                    civBody,
                    value >= required ? civCyan : civAmber
                );
            }
            Line(0, "Settled worlds", m.colonies.Count, m.WorldsNeeded);
            Line(1, "Rocket launches", m.launches, m.LaunchesNeeded);
            Line(2, "Observatories", m.Count(4), m.LabsNeeded);
            Line(3, "Orbital shipyards", m.Count(6), m.YardsNeeded);
            CText(
                new Rect(565, 638, 303, 44),
                $"{m.SectorAlloy} alloy",
                civBody,
                m.alloy >= m.SectorAlloy ? civInk : civAmber
            );
            CText(
                new Rect(565, 677, 303, 44),
                $"{m.SectorEnergy} energy",
                civBody,
                m.energy >= m.SectorEnergy ? civInk : civAmber
            );
            CText(
                new Rect(565, 716, 303, 44),
                $"{m.SectorScience} science",
                civBody,
                m.science >= m.SectorScience ? civInk : civAmber
            );
        }
        CText(
            new Rect(60, 819, 820, 54),
            stellarStatus
                ?? (
                    ready
                        ? "Materials reserved on start. Alignment progress saves after each lock."
                        : message
                ),
            civCaption,
            civAmber
        );
        if (CButton(new Rect(56, 884, 810, 49), "TRIANGLE  /  SET COURSE TO STELLAR PROJECT"))
            CivilNavigateStar();
        CText(new Rect(940, 721, 610, 44), "14.96 MILLION KM   /   0.10 AU", civHeading);
        CText(
            new Rect(943, 776, 588, 49),
            "Mean array radius    •    21.5 stellar radii    •    Travel compressed",
            civCaption
        );
        if (CButton(new Rect(941, 828, 580, 47), "SQUARE  /  C      COMPARE REAL SIZES"))
            InspectScale(1);
        if (
            CButton(
                new Rect(941, 888, 580, 47),
                full ? "CROSS  /  COMPARE REAL SIZES"
                    : m.Tuning ? "CROSS  /  RESUME ALIGNMENT"
                    : m.dysonWorking ? "CROSS  /  RESUME FLIGHT"
                    : "CROSS  /  FUND AND ALIGN",
                true
            )
        )
        {
            if (m.dysonWorking && !m.Tuning)
                CloseCivilization();
            else
                CivilPrimary();
        }
    }

    void StellarLine(Vector2 a, Vector2 b, Color color, float width)
    {
        var d = b - a;
        var old = GUI.matrix;
        GUIUtility.RotateAroundPivot(Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg, a);
        CBox(new Rect(a.x, a.y - width * .5f, d.magnitude, width), color);
        GUI.matrix = old;
    }

    void StellarRing(Vector2 center, float r, Color color, float width = 2, float amount = 1)
    {
        int count = Mathf.Max(10, Mathf.CeilToInt(64 * amount));
        Vector2 previous = center + Vector2.down * r;
        for (int i = 1; i <= count; i++)
        {
            float a = i * amount * Mathf.PI * 2 / count;
            Vector2 at = center + new Vector2(Mathf.Sin(a), -Mathf.Cos(a)) * r;
            StellarLine(previous, at, color, width);
            previous = at;
        }
    }

    bool DrawStellarInstrument()
    {
        if (alignment == null && scalePage == 0)
            return false;
        CBox(new Rect(0, 0, 1600, 1000), new Color(.006f, .016f, .032f));
        if (scalePage != 0)
        {
            DrawScalePlate();
            return true;
        }
        var scope = alignment;
        var m = civilization;
        var o = TrackCenter;
        Vector2 Point(Vector2 pos) => o + new Vector2(pos.x, -pos.y) * TrackRadius;
        var amber =
            scope.Flare ? thermalRed
            : scope.ToFlare < 1.6f ? civAmber
            : civMuted;
        CText(new Rect(61, 37, 1280, 64), m.SectorName, civHero);
        CText(
            new Rect(64, 107, 1270, 34),
            $"STELLAR ENGINEERING    /    SECTOR {m.dysonBuilt + 1:00}    /    CLOSED LOOP    +    0.10 AU",
            civCaption,
            civCyan
        );
        if (CButton(new Rect(1308, 53, 224, 46), "BACK  /  CIRCLE"))
        {
            alignment = null;
            return true;
        }
        CBox(new Rect(60, 154, 1475, 1), civMuted);
        GUI.DrawTexture(
            new Rect(30, 203, 890, 668),
            civilizationScene.PreviewTexture,
            ScaleMode.ScaleToFit,
            false
        );
        CBox(new Rect(30, 203, 890, 668), new Color(0, .01f, .02f, .46f));
        var grid = new Color(.12f, .34f, .42f, .55f);
        StellarRing(o, TrackRadius, grid);
        StellarRing(o, TrackRadius * .57f, grid);
        for (int i = 0; i < 48; i++)
        {
            float a = i * Mathf.PI / 24;
            var d = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            StellarLine(
                o + d * TrackRadius,
                o + d * (TrackRadius + (i % 6 == 0 ? 18 : 7)),
                i % 6 == 0 ? civInk : grid,
                2
            );
        }
        if (m.Tuning)
        {
            var goal = Point(scope.Target);
            for (int i = 1; i < 14; i++)
            {
                var point = Point(scope.Track(i * .059f));
                CBox(new Rect(point.x - 2, point.y - 2, 4, 4), civMuted);
            }
            if (scope.Flare)
                StellarRing(o, TrackRadius * .93f, thermalRed, 6);
            StellarRing(
                goal,
                scope.Tolerance * TrackRadius,
                scope.Flare ? thermalRed : civAmber,
                4
            );
            var pilot = Point(scope.Pilot);
            if (scope.Holding)
                StellarLine(pilot, goal, scope.Inside ? civCyan : thermalRed, 3);
            StellarRing(pilot, 14, civCyan, 3);
            CBox(new Rect(pilot.x - 3, pilot.y - 3, 6, 6), Color.white);
            if (scope.Progress > 0)
                StellarRing(goal, scope.Tolerance * TrackRadius + 9, civCyan, 6, scope.Progress);
        }
        CText(
            new Rect(956, 205, 570, 57),
            m.Tuning ? $"RELAY {scope.Link + 1:00}   /   {m.LockCount:00}" : "LINKS SECURED",
            civHero
        );
        for (int i = 0; i < m.LockCount; i++)
            CBox(new Rect(962 + i * 79, 285, 68, 12), i < scope.Link ? civCyan : civPanel);
        if (!m.Tuning)
        {
            CText(
                new Rect(960, 365, 520, 210),
                "All mirrors aligned. Resume flight for 24 seconds of assembly. Then the new sector feeds every settlement.",
                civHeading
            );
            if (CButton(new Rect(960, 681, 510, 63), "CROSS  /  START ASSEMBLY", true))
            {
                alignment = null;
                CloseCivilization();
            }
            return true;
        }
        string status =
            scope.Settling
                ? scope.Last switch
                {
                    DysonAlignment.Result.Synced => "RELAY LOCKED",
                    DysonAlignment.Result.Timeout => "TIME EXPIRED",
                    DysonAlignment.Result.Overheat => "THERMAL TRIP",
                    _ => "FLARE STRIKE",
                }
            : scope.Flare ? "FLARE  /  VENT NOW"
            : scope.Cooling ? "VENTING"
            : scope.Inside ? "ON TARGET  /  LINK"
            : "TRACK THE AMBER RING";
        CText(
            new Rect(959, 344, 585, 51),
            status,
            civHeading,
            scope.Settling || scope.Flare ? civAmber : civCyan
        );
        CText(new Rect(960, 423, 550, 43), $"Deadline   {scope.TimeLeft:F1} s", civBody);
        CBar(new Rect(960, 471, 540, 13), scope.TimeLeft / scope.Window, civCyan);
        CText(
            new Rect(960, 508, 550, 43),
            scope.Flare ? "Solar flare active" : $"Flare in   {scope.ToFlare - .67f:F1} s",
            civBody,
            amber
        );
        CBar(new Rect(960, 553, 540, 13), 1 - scope.ToFlare / scope.Period, amber);
        CText(
            new Rect(960, 590, 550, 43),
            $"Heat   {scope.Heat:P0}     /     Trips   {m.dysonTrips}",
            civBody
        );
        CBar(new Rect(960, 633, 540, 13), scope.Heat, scope.Heat > .73f ? thermalRed : civAmber);
        CText(
            new Rect(961, 706, 560, 143),
            "Move with the left stick or WASD. Hold R2 or Space inside the ring. Release during flares. Cool with L2 or Shift.",
            civBody
        );
        CText(
            new Rect(63, 924, 1460, 44),
            stellarStatus
                ?? "Drag to link   /   Right click to cool   •   A fault drops one lock. Secured sectors stay online.",
            civCaption,
            civMuted
        );
        return true;
    }

    void DrawScalePlate()
    {
        CText(
            new Rect(60, 42, 1260, 60),
            scalePage == 1 ? "Stellar transit"
                : scalePage == 2 ? "Inside one collector raft"
                : "On the launch apron",
            civHero
        );
        CText(
            new Rect(62, 107, 1430, 42),
            $"SCALE REFERENCE     /     {scalePage:00} OF 03     /     ORTHOGRAPHIC VIEW",
            civCaption,
            civCyan
        );
        GUI.DrawTexture(
            new Rect(37, 176, 1000, 750),
            civilizationScene.PreviewTexture,
            ScaleMode.ScaleToFit,
            false
        );
        CText(
            new Rect(1070, 252, 475, 84),
            scalePage == 1 ? "109.2 EARTHS"
                : scalePage == 2 ? "6,078 KM"
                : "58 M TALL",
            civHero
        );
        string desc =
            scalePage == 1
                ? "The full disk represents one Sun. The tiny cyan reference on the right has Earth’s diameter. Both use the same scale.\n\nSun    1,391,400 km\nEarth       12,742 km"
            : scalePage == 2
                ? "One reference tile next to an Earth-sized globe. Each of the 672 fields contains 32 rafts. The equatorial raft pitch spans 32 such tiles.\n\nEarth    12,742 km\nTile         6,078 km"
            : "Design dimensions at one scale, from left to right.\n\nAurora rocket    58 m\nSurvey ship       24 m\nSuited pilot      1.8 m\n\nThe navigation map compresses travel distances.";
        CText(new Rect(1072, 350, 466, 382), desc, civBody);
        if (CButton(new Rect(1070, 766, 443, 55), "SQUARE  /  C     NEXT SCALE", true))
            InspectScale(1 + scalePage % 3);
        if (CButton(new Rect(1070, 847, 443, 55), "CIRCLE  /  ESC     BACK"))
            InspectScale(0);
    }
}
