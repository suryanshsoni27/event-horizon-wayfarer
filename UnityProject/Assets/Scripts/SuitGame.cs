using System.IO;
using UnityEngine;
using B = PilotInput.Button;

public sealed partial class DefenseGame
{
    string SkyrayPath =>
        Path.Combine(Path.GetDirectoryName(CampaignPath(1)), "wayfarer-skyray-v1.json");
    bool SkyPatrol => GlassSession && Travel.skyPatrol;

    internal Vector3 ClearFlightView(Vector3 target, Vector3 cameraPosition) =>
        causeway != null ? causeway.ClearChase(target, cameraPosition) : cameraPosition;

    internal float RisingGrade(Vector3 position, Vector3 tangent, Vector3 up)
    {
        if (causeway == null || !causeway.Sample(position, out _, out var normal))
            return 0;
        return Mathf.Max(
            0,
            -Vector3.Dot(tangent, normal) / Mathf.Max(0.6f, Vector3.Dot(up, normal))
        );
    }

    internal bool SuitMotion => preferences == null || preferences.motion;
    bool fitting,
        suitClean;
    Light fittingLight;
    FieldKit originalKit;
    Quaternion savedCrewRotation,
        savedView;
    Vector3 savedEye;
    float savedLens,
        turntable;

    // Preserve flight slots and the car trip. Entry resumes this trip, even if
    // the pilot has since returned to their rover or swapped back to streetwear.
    void StartSkyray()
    {
        suitClean = false;
        var old = CampaignFiles.Read<CampaignCheckpoint>(
            SkyrayPath,
            x => x.Validate() && x.campaign.coast?.independent == true && x.campaign.coast.skyPatrol
        );
        if (old != null && LoadCampaign(old.campaign.slot, true, true))
        {
            chapterBanner = toastTime = 0;
            TickViaduct(0);
            if (GroundActive)
                expedition.FootCamera(1);
            return;
        }
        StageBridge(false);
    }

    void StageBridge(bool sunward)
    {
        NewCampaign(slotSelection, 0, true);
        voyager.firstLight = new FirstLightCampaign();
        voyager.coast = new CoastLog
        {
            independent = true,
            skyPatrol = true,
            car = 0,
            visited = 1,
        };
        if (!StageRescueFlight())
            return;
        if (sunward)
            voyager.sunward = new SunwardRun { active = true };
        EnsureCoast(rescuePlanet);
        PlaceDriver(0, 36, 1);
        expedition.Equip(FieldKit.Skyray);
        GroundBoard();
        if (GroundActive)
        {
            var p = rescuePlanet.body.P + causeway.Deck(0, 39.2f, 4.84f, 1.15f);
            expedition.ResolveStructure(p);
            expedition.Crew.rotation = Quaternion.LookRotation(-ShipForward, ShipUp);
            expedition.Status(player);
            expedition.FootCamera(1);
        }
        if (sunward)
            RestoreSunward();
        chapterBanner = toastTime = 0;
        ResumeFlight();
        SaveCampaign();
    }

    bool WalkableWardrobe =>
        GroundActive
        || (
            FirstLightActive
            && (Passage.InQuay || Passage.OnDeck)
            && !Passage.OnTram
            && !Passage.atPanel
            && expedition.Crew.gameObject.activeInHierarchy
        );

    bool SuitInput(float dt)
    {
        if (!fitting)
        {
            if (
                FlyingCoast
                && !Sunward
                && !paused
                && voyagerPanel == VoyagerPanel.None
                && !civilOpen
                && !chartOpen
                && !upgradeOpen
                && !inTidal
                && !HelmetPhotoUI.BlocksControls
                && (GameKeyDown(KeyCode.E) || PadDown(B.R1))
            )
                ToggleBellLine();
            if (
                SkyPatrol
                && GroundActive
                && !paused
                && voyagerPanel == VoyagerPanel.None
                && !civilOpen
                && !chartOpen
                && !upgradeOpen
                && !inTidal
                && !HelmetPhotoUI.BlocksControls
                && (GameKeyDown(KeyCode.F3) || PadDown(B.Up))
            )
            {
                Travel.sky = (Travel.sky + 1) % 3;
            }
            if (
                voyager == null
                || !campaignStarted
                || paused
                || outcome != ""
                || voyagerPanel != VoyagerPanel.None
                || upgradeOpen
                || civilOpen
                || chartOpen
                || inTidal
                || civilPlacing
                || !WalkableWardrobe
                || expedition.Motion?.Wardrobe == null
                || HelmetPhotoUI.BlocksControls
                || !(GameKeyDown(KeyCode.K) || PadDown(B.Right))
            )
                return false;
            if (expedition.Jets)
            {
                Notice("Touch down before changing outfits.");
                return false;
            }
            fitting = true;
            savedView = cam.transform.rotation;
            savedLens = cam.fieldOfView;
            savedEye = cam.transform.position;
            savedCrewRotation = expedition.Crew.rotation;
            originalKit = expedition.Outfit;
            turntable = 24;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Controls.SuppressUntilNeutral();
        }
        else
        {
            if (
                PadDown(B.Circle)
                || PadDown(B.Options)
                || GameKeyDown(KeyCode.Escape)
                || GameKeyDown(KeyCode.K)
            )
            {
                CloseFitting(false);
                return true;
            }
            if (PadDown(B.Cross) || GameKeyDown(KeyCode.Return))
            {
                CloseFitting(true);
                return true;
            }
            int step =
                PadDown(B.Down) || GameKeyDown(KeyCode.DownArrow) || GameKeyDown(KeyCode.S) ? 1
                : PadDown(B.Up) || GameKeyDown(KeyCode.UpArrow) || GameKeyDown(KeyCode.W) ? -1
                : 0;
            if (step != 0)
                expedition.Equip((FieldKit)(((int)expedition.Outfit + step + 3) % 3));
            turntable +=
                dt
                * 115
                * (Controls.Look.x + (GameKey(KeyCode.D) ? 1 : 0) - (GameKey(KeyCode.A) ? 1 : 0));
        }
        FitCamera();
        return true;
    }

    void FitCamera()
    {
        // Reuse the live actor, lighting and location. Stay on the gameplay camera
        // side of the body so the preview also works in the lift and small cabins.
        var actor = expedition.Crew;
        if (!fittingLight)
        {
            fittingLight = new GameObject("Field locker / key light").AddComponent<Light>();
            fittingLight.transform.SetParent(cam.transform, false);
            fittingLight.type = LightType.Point;
            fittingLight.color = new Color(1, 0.866f, 0.759f);
            fittingLight.shadows = LightShadows.None;
            fittingLight.range = 5.2f;
            fittingLight.intensity = 8;
        }
        fittingLight.enabled = true;
        var up = savedCrewRotation * Vector3.up;
        var ray = PlanetExpedition.SurfaceTangent(up, savedView * Vector3.forward);
        var side = Vector3.Cross(up, ray);
        actor.rotation = Quaternion.AngleAxis(turntable, up) * Quaternion.LookRotation(ray, up);
        expedition.Motion.Performance.Pose(
            Mathf.Min(Time.unscaledDeltaTime, 0.06f),
            Vector3.zero,
            false,
            true,
            false,
            false,
            Vector3.zero
        );
        var centre = actor.position - up * 0.012f;
        float scale = actor.lossyScale.x / 1.3f;
        float dist = Mathf.Clamp(Vector3.Distance(savedEye, centre), 1.5f * scale, 3.4f * scale);
        var eye = centre - ray * dist + up * (0.18f * scale);
        cam.transform.position = GroundActive ? ClearFlightView(centre, eye) : eye;
        dist = Mathf.Max(0.9f, Vector3.Distance(centre, cam.transform.position));
        cam.transform.rotation = Quaternion.LookRotation(
            centre - cam.transform.position - side * 0.706f * scale,
            up
        );
        fittingLight.transform.position = centre - ray * 1.64f + up * 1.13f - side * 0.69f;
        cam.fieldOfView = 2 * Mathf.Atan(1.38f * scale / dist) * Mathf.Rad2Deg;
        ResizeRayPlane();
    }

    void CloseFitting(bool apply)
    {
        if (!fitting)
            return;
        fitting = false;
        if (fittingLight)
            fittingLight.enabled = false;
        expedition.Crew.rotation = savedCrewRotation;
        cam.transform.SetPositionAndRotation(savedEye, savedView);
        cam.fieldOfView = savedLens;
        ResizeRayPlane();
        if (!apply)
            expedition.Equip(originalKit);
        ResumeFlight();
        if (apply)
            SaveCampaign();
    }
}
