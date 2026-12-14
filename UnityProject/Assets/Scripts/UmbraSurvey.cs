using UnityEngine;

public sealed partial class DefenseGame
{
    Texture2D umbraKeyArt;
    float observatoryDebrief;
    static readonly string[] plateNames = { "Shadow centre", "Approaching limb", "Receding limb" };

    void EnterUmbraOrbit(bool voyageTransfer = false)
    {
        if (!voyageTransfer && FirstLightOperationsBusy())
            return;
        if (voyagerPanel == VoyagerPanel.Home)
        {
            if (!slotsCached)
                RefreshSlotCache();
            if (slotCache[slotSelection - 1] == null)
                NewCampaign(slotSelection, newCampaignScenario);
            else if (!LoadCampaign(slotSelection))
                return;
        }
        if (RallyActive || StormbreakActive)
        {
            Toast("Finish or withdraw from the active event before departing for Umbra.");
            OpenVoyager(VoyagerPanel.Pause);
            return;
        }
        if (
            voyager.umbraSurvey
            && TrySurveyTarget(out _, out _, out float previousRange)
            && previousRange < 50
        )
        {
            CloseVoyager();
            return;
        }
        if (!StageRescueFlight())
            return;
        var port = ports[3];
        Vector3 outward = new Vector3(-0.90f, .23f, -.53f).normalized;
        float radius = port.radius * 15.5f;
        player = Make((port.global - OriginGlobal) + outward * radius, Vector3.zero);
        FloatingOrigin();
        Stream(true);
        Vector3 center = port.global - OriginGlobal;
        Vector3 along = Vector3.Cross(Vector3.up, outward).normalized;
        float speed = Mathf.Sqrt(20 * port.radius * port.radius / radius);
        player = Make(center + outward * radius, along * speed);
        shipRotation = desiredRotation = Quaternion.LookRotation(
            Quaternion.AngleAxis(8, Vector3.up) * -outward,
            Vector3.up
        );
        rocket.SetPositionAndRotation(Pos(player), shipRotation);
        cam.transform.SetPositionAndRotation(
            Pos(player) - ShipForward * 10.5f + ShipUp * 2.2f,
            shipRotation
        );
        chartSystem = 0;
        chartPort = 3;
        voyager.umbraSurvey = true;
        voyager.umbraPlate = 0;
        voyager.umbraExposure = 0;
        observatoryDebrief = 0;
        chapterBanner = toastTime = 0;
        expedition.Status(player);
        CloseVoyager();
        CameraTick(shipRotation, 0.1f);
        SaveCampaign();
    }

    bool TrySurveyTarget(out Vector3 center, out Vector3 target, out float range)
    {
        center = target = Vector3.zero;
        range = 0;
        if (voyager == null || !voyager.umbraSurvey || ports == null || ports.Count < 4)
            return false;
        var site = ports[3];
        center = site.global - OriginGlobal;
        Vector3 observer = Pos(player) - center;
        range = observer.magnitude / Mathf.Max(1, site.radius);
        Vector3 axis = Vector3.Cross(Vector3.up, observer.normalized).normalized;
        target =
            center
            + axis
                * (
                    voyager.umbraPlate == 1 ? 4.2f
                    : voyager.umbraPlate == 2 ? -4.2f
                    : 0
                )
                * site.radius;
        return true;
    }

    void SurveyTick(float dt)
    {
        if (dt <= 0 || paused || VoyagerMenuOpen || GroundActive || inTidal)
            return;
        observatoryDebrief = Mathf.Max(0, observatoryDebrief - dt);
        if (!TrySurveyTarget(out _, out var target, out float range))
            return;
        if (range > 80 || SurfaceVehicle)
        {
            voyager.umbraSurvey = false;
            voyager.umbraExposure = 0;
            SaveCampaign();
            return;
        }
        bool tracking =
            range > 6 && range < 36 && Vector3.Angle(ShipForward, target - Pos(player)) < 2.6f;
        voyager.umbraExposure = Mathf.Clamp(
            voyager.umbraExposure + (tracking ? dt : -dt * .65f),
            0,
            1.8f
        );
        if (voyager.umbraExposure < 1.8f)
            return;
        voyager.umbraPlate++;
        voyager.umbraExposure = 0;
        voyagerAudio?.Cue("timing", Pos(player));
        if (voyager.umbraPlate == 3)
        {
            if (!voyager.umbraPublished)
                civilization.science += 35;
            voyager.umbraPublished = true;
            voyager.umbraSurvey = false;
            observatoryDebrief = 5;
            voyagerAudio?.Cue(Sunward ? "receiver" : "success", Pos(player));
        }
        SaveCampaign();
    }

    bool DrawSurveyInstruments()
    {
        if (observatoryDebrief > 0)
        {
            VBox(new Rect(46, 54, 516, 102), coastInk);
            FlightText(new Rect(66, 65, 484, 34), "UMBRA OBSERVATORY", 21, coastGold, true);
            FlightText(
                new Rect(66, 100, 478, 48),
                "Three exposures archived",
                32,
                fieldIvory,
                true
            );
            return true;
        }
        if (!TrySurveyTarget(out _, out var target, out float range))
            return false;
        VBox(new Rect(46, 48, 426, 134), coastInk);
        FlightText(new Rect(65, 60, 391, 32), "UMBRA    /    ORBITAL SURVEY", 21, coastGold, true);
        FlightText(
            new Rect(65, 99, 382, 55),
            plateNames[Mathf.Clamp(voyager.umbraPlate, 0, 2)],
            36,
            fieldIvory,
            true
        );
        VBox(new Rect(66, 157, 373, 5), new Color(.26f, .32f, .36f));
        VBox(new Rect(66, 157, 373 * voyager.umbraExposure / 1.8f, 5), coastMint);
        Vector2 bore = FlightCanvasPoint(cam.WorldToScreenPoint(Pos(player) + ShipForward * 10000));
        VBox(new Rect(bore.x - 12, bore.y - 1, 8, 2), fieldIvory);
        VBox(new Rect(bore.x + 4, bore.y - 1, 8, 2), fieldIvory);
        VBox(new Rect(bore.x - 1, bore.y - 12, 2, 8), fieldIvory);
        VBox(new Rect(bore.x - 1, bore.y + 4, 2, 8), fieldIvory);
        Vector3 projected = cam.WorldToScreenPoint(target);
        Vector2 screen = FlightCanvasPoint(projected);
        if (projected.z < 0)
            screen = new Vector2(screen.x < 800 ? 1510 : 90, 500);
        screen = new Vector2(Mathf.Clamp(screen.x, 90, 1510), Mathf.Clamp(screen.y, 155, 820));
        for (int j = 0; j < 4; j++)
        {
            int x = j % 2 == 0 ? -1 : 1,
                y = j < 2 ? -1 : 1;
            VBox(new Rect(screen.x + x * 17 - (x > 0 ? 7 : 0), screen.y + y * 17, 8, 2), coastGold);
            VBox(new Rect(screen.x + x * 17, screen.y + y * 17 - (y > 0 ? 7 : 0), 2, 8), coastGold);
        }
        VBox(new Rect(46, 867, 829, 61), coastInk);
        string instruction =
            range < 6 ? "Climb above six Schwarzschild radii."
            : range > 36 ? "Approach within 36 Schwarzschild radii."
            : "Point the ship at the gold brackets and hold it steady.";
        FlightText(
            new Rect(65, 882, 795, 37),
            (voyager.umbraPlate + 1) + " / 3     " + instruction,
            22,
            fieldIvory
        );
        return true;
    }
}
