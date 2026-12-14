using UnityEngine;
using M = MotorPanels;

internal sealed partial class CoastViaduct
{
    internal const int BellFinish = 5;
    internal readonly Vector3[] BellRoute = new Vector3[BellFinish + 1];
    static readonly float[] CaptureRadii = { 0, 9.5f, 8, 13, 12.8f, 9 };

    internal static float BellRadius(int leg) => CaptureRadii[leg];

    Transform guide;
    int shownLeg;

    void BuildBellLine()
    {
        BellRoute[1] = Deck(0, 170, 0, 8.5f);
        BellRoute[2] = Local(new Vector2(-346, 476), 5.5f);
        BellRoute[3] = Local(new Vector2(-462, 481), 28);
        // The last two fixes come from the built ring and the walking surface.
        foreach (var arcade in arcades)
            if (arcade.id == 1)
                BellRoute[5] =
                    arcade.pier.localPosition + arcade.pier.localRotation * V(0, 1.15f, 5.61f);
        var m = new RoverMesh();
        for (int j = 0; j < 6; j++)
        {
            var tint = j % 2 == 0 ? M.Signal : satinLight;
            for (int i = 0; i < 9; i++)
            {
                float a = (j * 60 + 5 * i) * Mathf.Deg2Rad;
                float b = a + 5 * Mathf.Deg2Rad;
                var da = V(Mathf.Cos(a), Mathf.Sin(a), 0);
                var db = V(Mathf.Cos(b), Mathf.Sin(b), 0);
                m.Bar(da, db, 0.011f, tint, 5);
                if (i == 0)
                    m.Bar(da, da * 1.12f, 0.018f, tint, 5);
            }
        }
        guide = Child(root, "Bell Line / pilot waypoint");
        Apply(guide, m.FinishMesh("Sight / open reticle"), metal, false);
        guide.gameObject.SetActive(false);
    }

    internal void SetCourseMarker(int leg)
    {
        if (!guide || shownLeg == leg)
            return;
        shownLeg = leg;
        guide.gameObject.SetActive(leg > 0);
        if (leg <= 0)
            return;
        Vector3 p = BellRoute[leg],
            up = p.normalized;
        guide.localPosition = p;
        if (leg == BellFinish)
        {
            guide.localPosition -= up * 1.04f;
            guide.localRotation = Quaternion.LookRotation(up, DawnportLayout.Right);
            guide.localScale = Vector3.one * 2.4f;
        }
        else
        {
            guide.localRotation = Quaternion.LookRotation(
                PlanetExpedition.SurfaceTangent(
                    up,
                    leg == 4 ? DawnportLayout.Right : -DawnportLayout.Right
                ),
                up
            );
            guide.localScale = Vector3.one * BellRadius(leg);
        }
    }
}

public sealed partial class DefenseGame
{
    static readonly string[] Fixes =
    {
        "Bell Line",
        "Clear Sound Bridge",
        "Skim the north channel",
        "Rise over the ferries",
        "Fly through the bell",
        "Land at Loom Quay",
    };
    Vector3? lastSkyFix;
    float finishHold;
    bool FlyingCoast => SkyPatrol && GroundActive && causeway != null && causeway.HasSound;

    void ToggleBellLine()
    {
        if (!FlyingCoast || expedition.Outfit != FieldKit.Skyray)
            return;
        var s = Travel;
        s.bellLeg = s.bellLeg == 0 ? 1 : 0;
        s.airTime = finishHold = 0;
        lastSkyFix = null;
        causeway.SetCourseMarker(s.bellLeg);
        voyagerAudio?.Cue("ui", cam.transform.position);
        SaveCampaign();
    }

    void FlyBellLine(float dt)
    {
        bool active = FlyingCoast && Travel.bellLeg != 0;
        causeway.SetCourseMarker(active && !suitClean ? Travel.bellLeg : 0);
        if (!active)
        {
            lastSkyFix = null;
            return;
        }
        if (dt <= 0)
            return;
        var s = Travel;
        int leg = s.bellLeg;
        Vector3 aim = causeway.BellRoute[leg];
        var here = expedition.Focus - causeway.Planet.body.P;
        Vector3 before = lastSkyFix ?? here;
        lastSkyFix = here;
        s.airTime += dt;
        float radius = CoastViaduct.BellRadius(leg);
        bool finish = leg == CoastViaduct.BellFinish;
        // Samples are relative to the planet so that a recenter cannot earn a gate.
        Vector3 path = here - before;
        var closest =
            before
            + path
                * Mathf.Clamp01(
                    Vector3.Dot(aim - before, path) / Mathf.Max(0.00001f, path.sqrMagnitude)
                );
        if (!finish)
        {
            if (!expedition.Jets)
                return;
            // The suspended bell only scores a crossing of the open aperture.
            if (leg == 4)
            {
                var axis = PlanetExpedition.SurfaceTangent(aim.normalized, DawnportLayout.Right);
                float side = Vector3.Dot(axis, before - aim),
                    along = Vector3.Dot(axis, path);
                if (Mathf.Abs(along) < 0.0001f)
                    return;
                float at = -side / along;
                if (at < 0 || at > 1)
                    return;
                closest = before + path * at;
            }
            if ((closest - aim).sqrMagnitude > radius * radius)
                return;
        }
        else if (
            expedition.Jets
            || (here - aim).sqrMagnitude > radius * radius
            || expedition.Altitude > 0.28f
        )
            return;
        if (finish)
        {
            s.bellRuns++;
            s.bellLeg = 0;
            if (s.bestBell <= 0 || s.airTime < s.bestBell)
                s.bestBell = s.airTime;
            finishHold = 10;
            causeway.SetCourseMarker(0);
        }
        else
            s.bellLeg++;
        voyagerAudio?.Cue(finish ? "success" : "timing", cam.transform.position);
        SaveCampaign();
    }

    void DrawBellLine()
    {
        if (!FlyingCoast || expedition.Outfit != FieldKit.Skyray)
            return;
        var s = Travel;
        string button = PadMode ? ControlHints("R1") : preferences.Key(KeyCode.E).ToString();
        int leg = s.bellLeg;
        if (leg == 0 && finishHold <= 0)
        {
            if (!expedition.Jets && !suitClean)
            {
                VBox(new Rect(48, 218, 328, 52), kitBack);
                FlightText(
                    new Rect(67, 218, 297, 52),
                    button + "    Fly the Bell Line",
                    21,
                    fieldAmber,
                    true,
                    TextAnchor.MiddleLeft
                );
            }
            return;
        }
        var r = new Rect(539, 51, 522, 86);
        VBox(r, kitBack);
        VBox(new Rect(r.x, r.y, 4, r.height), fieldAmber);
        string title,
            caption;
        if (leg == 0)
        {
            title = "LOOM QUAY   /   RUN " + s.bellRuns;
            caption =
                "Finished in "
                + s.airTime.ToString("0.0")
                + " s     Best "
                + s.bestBell.ToString("0.0")
                + " s";
        }
        else
        {
            Vector3 delta = causeway.Planet.body.P + causeway.BellRoute[leg] - expedition.Focus;
            Vector3 up = (expedition.Focus - causeway.Planet.body.P).normalized;
            float angle = Vector3.SignedAngle(
                Vector3.ProjectOnPlane(cam.transform.forward, up),
                Vector3.ProjectOnPlane(delta, up),
                up
            );
            float height = Vector3.Dot(delta, up);
            title =
                "BELL LINE    "
                + leg
                + " / 5     "
                + s.airTime.ToString("0.0")
                + " s     "
                + button
                + "   End";
            string heading =
                Mathf.Abs(angle) > 9
                    ? Mathf.RoundToInt(Mathf.Abs(angle)) + "° " + (angle < 0 ? "L" : "R")
                    : "Ahead";
            caption = Fixes[leg] + "    " + Mathf.RoundToInt(delta.magnitude) + " m";
            if (delta.magnitude > 3)
                caption += "    " + heading;
            if (Mathf.Abs(height) > 2)
                caption += "    " + (height > 0 ? "+" : "") + Mathf.RoundToInt(height) + " m";
        }
        FlightText(new Rect(r.x + 22, r.y + 11, 475, 30), title, 17, fieldAmber, true);
        FlightText(new Rect(r.x + 22, r.y + 39, 480, 42), caption, 20, fieldIvory, true);
    }
}
