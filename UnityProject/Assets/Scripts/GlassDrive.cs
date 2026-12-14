using System;
using System.IO;
using UnityEngine;
using static GlassCoast;

[Serializable]
public sealed class CoastLog
{
    // Optional on existing records. Dispatch and trip counters travel with the save.
    public bool independent,
        skyPatrol;
    public float airTime,
        bestBell;
    public int bellLeg,
        bellRuns;
    public int car = 3,
        visited,
        deliveries,
        earned,
        target = 1,
        origin = -1,
        sky;
    public float elapsed,
        limit,
        metres;

    public bool Valid() =>
        bellLeg >= 0
        && bellLeg <= CoastViaduct.BellFinish
        && bellRuns >= 0
        && IsDistance(airTime)
        && IsDistance(bestBell)
        && sky >= 0
        && sky < 3
        && car >= 0
        && car <= 3
        && target >= 0
        && target < Stops.Length
        && origin >= -1
        && origin < Stops.Length
        && origin != target
        && visited >= 0
        && visited < (1 << Stops.Length)
        && deliveries >= 0
        && earned >= 0
        && IsDistance(metres)
        && IsDistance(elapsed)
        && IsDistance(limit)
        && (origin < 0 || limit > 0);

    static bool IsDistance(float v) => v >= 0 && VoyagerState.Finite(v);

    public int Seen
    {
        get
        {
            int count = 0;
            for (int i = visited; i != 0; i >>= 1)
                count += i & 1;
            return count;
        }
    }
}

public sealed partial class DefenseGame
{
    CoastViaduct causeway;
    static readonly string[] CoastModels = { "Oriel GT", "Gannet", "Aster", "Meridian 06" };
    static readonly int[] DispatchTo = { 1, 4, 12, 6, 7, 9, 3, 10, 11, 5, 13, 2, 0, 8, 0 };
    static readonly float[] GearLimit = { 40, 31, 35, 27 };
    static readonly float[] LaunchForce = { 11.8f, 8.8f, 10.6f, 9.5f };
    CoastLog Travel => voyager?.coast;
    bool GlassSession => Travel?.independent == true;
    bool GlassDriving =>
        Travel != null
        && RoverReady
        && !RallyActive
        && !StormbreakActive
        && !FirstLightActive
        && causeway != null;
    bool InCompact => GlassDriving && Travel.car < 3;
    bool OnCoast => GlassDriving && !GroundActive;
    float routeMessageTime;
    string routeMessage;
    Vector3? lastFootOnCoast;
    string DrivePath =>
        Path.Combine(Path.GetDirectoryName(CampaignPath(1)), "wayfarer-glass-coast-v1.json");

    void ClearViaduct()
    {
        LowerLens();
        causeway?.Dispose();
        causeway = null;
        lastFootOnCoast = lastSkyFix = null;
        finishHold = 0;
        routeMessageTime = 0;
        ClearRoadMap();
        if (roverView)
            roverView.Compact(false);
    }

    void EnsureCoast(PlanetExpedition.Planet home)
    {
        if (causeway != null && causeway.Valid && causeway.Planet == home)
            return;
        ClearViaduct();
        causeway = new CoastViaduct(home);
    }

    void StartDrive()
    {
        var existing = CampaignFiles.Read<CampaignCheckpoint>(
            DrivePath,
            x => x.Validate() && x.campaign.coast?.independent == true
        );
        if (existing != null)
        {
            if (!LoadCampaign(existing.campaign.slot, true))
                return;
            var planet = expedition.Nearest(Pos(player));
            if (
                planet != null
                && planet.key == "HOME"
                && RoverReady
                && !GroundActive
                && !RallyActive
                && !StormbreakActive
                && !FirstLightActive
                && Vector3.Dot(Pos(player) - planet.body.P, DawnportLayout.Up)
                    > planet.body.radius * .89f
            )
            {
                EnsureCoast(planet);
                if (causeway.Locate(Pos(player), out _))
                {
                    chapterBanner = toastTime = 0;
                    RoadNotice("Back on the coast   /   " + Travel.Seen + " stops discovered");
                    return;
                }
            }
            // If the crew left the district to fly or joined another operation,
            // resume that checkpoint. Recovery only applies in free driving.
            if (FirstLightActive || StormbreakActive || RallyActive || !RoverReady || GroundActive)
                return;
        }
        else
        {
            NewCampaign(slotSelection, 0, true);
            voyager.firstLight = new FirstLightCampaign();
            voyager.coast = new CoastLog
            {
                independent = true,
                car = 0,
                visited = 1,
            };
        }
        if (!StageRescueFlight())
            return;
        EnsureCoast(rescuePlanet);
        PlaceDriver(0, 25, 1);
        chapterBanner = toastTime = 0;
        ResumeFlight();
        RoadNotice("Sound Bridge    /    Discover Calder Quay across the strait");
        SaveCampaign();
    }

    void PlaceDriver(int id, float s, int sign)
    {
        var home = causeway.Planet;
        float x = sign * 2.76f;
        var start = home.body.P + causeway.Deck(id, s, x, .95f);
        player = Make(start, Vector3.zero);
        shipRotation = desiredRotation =
            causeway.Facing(id, s, x) * Quaternion.Euler(0, sign > 0 ? 0 : 180, 0);
        rocket.SetPositionAndRotation(start, shipRotation);
        wheelsRequested = true;
        wheelDeployment = 1;
        tireAngle = roverSteer = roverDrive = roverCameraYaw = 0;
        roverCameraPitch = 14;
        roverBrake = roverOnRoad = true;
        landingAssist = cruising = cruiseBraking = orbit = false;
        throttle = 0;
        playerAction = Vector3.zero;
        expedition.Status(player);
        RoverPose(0);
        cam.transform.SetPositionAndRotation(start - ShipForward * 8 + ShipUp * 2, shipRotation);
        RoverCamera(1);
    }

    void RoadNotice(string message)
    {
        routeMessage = message;
        routeMessageTime = 4;
    }

    void TickViaduct(float dt)
    {
        if (!campaignStarted || voyager == null || expedition == null)
            return;
        var focus = GroundActive ? expedition.Focus : Pos(player);
        var planet = expedition.Nearest(focus);
        if (
            planet == null
            || planet.key != "HOME"
            || planet.body.radius < 100
            || (focus - planet.body.P - DawnportLayout.Up * (float)planet.body.radius).sqrMagnitude
                > 2700 * 2700
        )
        {
            if (causeway != null)
                ClearViaduct();
            return;
        }
        EnsureCoast(planet);
        float wet = flightWeather?.Intensity ?? 0;
        bool local = GlassSession && (GlassDriving || SunwardLow);
        causeway.Tick(
            dt,
            focus,
            quality,
            wet,
            local,
            preferences == null || preferences.motion,
            local ? Travel.sky : 0,
            SkyPatrol || expedition.Jets
        );
        if (finishHold > 0)
            finishHold -= dt;
        FlyBellLine(dt);
        if (!GlassDriving)
            causeway.Motor(-1, default, default, 0, 0, 0, false, 0);
        if (
            !RoverReady
            || RallyActive
            || StormbreakActive
            || FirstLightActive
            || dt <= 0
            || GroundActive
        )
            return;
        var chart = causeway.Chart(focus);
        if (!causeway.Locate(focus, out var hit))
        {
            if (!GlassSession)
                return;
        }
        else if (Travel == null && hit.Id != Spur && hit.Gap < 7)
            voyager.coast = new CoastLog();
        if (!OnCoast)
            return;
        var log = Travel;
        if (log.origin >= 0)
            log.elapsed += dt;
        log.metres += Vel(player).magnitude * dt;
        routeMessageTime -= dt;
        int stop = NearbyStop(chart);
        if (stop >= 0 && (log.visited & (1 << stop)) == 0)
        {
            log.visited |= 1 << stop;
            civilization.science += 5;
            RoadNotice(
                Stops[stop].Name + "    /    +5 science   ·   " + log.Seen + " / " + Stops.Length
            );
            voyagerAudio?.Cue("success", focus);
            SaveCampaign();
        }
    }

    static int NearbyStop(Vector2 p)
    {
        for (int i = 0; i < Stops.Length; i++)
            if ((p - Stops[i].Point).sqrMagnitude < 32 * 32)
                return i;
        return -1;
    }

    void Dispatch(int stop)
    {
        var log = Travel;
        if (log.origin < 0)
        {
            log.origin = stop;
            log.target = DispatchTo[stop];
            log.elapsed = 0;
            log.limit = Distance(stop, log.target) / 20 + 15;
            RoadNotice("Loaded    /    " + Stops[stop].Cargo + "   ·   " + Stops[log.target].Name);
        }
        else if (stop == log.target)
        {
            int reward =
                20
                + Mathf.RoundToInt(Distance(log.origin, stop) * .024f)
                + (log.elapsed <= log.limit ? 30 : 0);
            log.deliveries++;
            log.earned += reward;
            civilization.alloy += reward;
            log.origin = -1;
            log.target = DispatchTo[stop];
            RoadNotice(
                (log.elapsed <= log.limit ? "Express bonus    /    " : "Delivered    /    ")
                    + "+"
                    + reward
                    + " alloy   ·   "
                    + log.deliveries
                    + " deliveries"
            );
        }
        else
        {
            RoadNotice("Deliver to " + Stops[log.target].Name + " first");
            return;
        }
        voyagerAudio?.Cue("success", Pos(player));
        if (!SaveCampaign())
            RoadNotice(saveStatus);
    }

    float CoastForecast =>
        Travel.sky == 1 ? .065f
        : Travel.sky == 2 ? .91f
        : Mathf.SmoothStep(
            0,
            .86f,
            Mathf.InverseLerp(.32f, .91f, Mathf.Sin(voyager.time * .024f - .94f))
        );

    bool RoadInput()
    {
        if (!OnCoast || paused || chartOpen || civilOpen || upgradeOpen || outcome != "" || inTidal)
            return false;
        bool OutsideRoute() => !causeway.Locate(Pos(player), out var h) || h.Gap > 22;
        if (!GlassSession && OutsideRoute())
            return false;
        if (GlassSession && (GameKeyDown(KeyCode.F3) || PadDown(PilotInput.Button.Circle)))
        {
            Travel.sky = (Travel.sky + 1) % 3;
            RoadNotice(
                Travel.sky == 1 ? "Blue hour    /    Harbour lights"
                : Travel.sky == 2 ? "Squall    /    Reduced grip"
                : SkyPatrol ? "Sunset    /    Kestrel Sound"
                : "Sunrise    /    Coastal forecast"
            );
            return true;
        }
        if (GameKeyDown(KeyCode.F7) || PadDown(PilotInput.Button.L1))
        {
            if (NearbyStop(causeway.Chart(Pos(player))) < 0 || Vel(player).magnitude > 1.5f)
                RoadNotice("Park at a stop to use the Echo Point observatory");
            else
                ChangeLens(0);
            return true;
        }
        if (GameKeyDown(KeyCode.R) || PadDown(PilotInput.Button.Up))
        {
            if (!causeway.Locate(Pos(player), out var hit))
                PlaceDriver(0, 25, 1);
            else
            {
                int sign = hit.Towards(Travel.target) == hit.Road.A ? -1 : 1;
                PlaceDriver(hit.Id, Mathf.Clamp(hit.S, 21, hit.Road.Length - 21), sign);
            }
            if (Travel.origin >= 0)
                Travel.elapsed += 6;
            RoadNotice("Returned to the lane");
            return true;
        }
        if (GameKeyDown(KeyCode.X) || PadDown(PilotInput.Button.Square))
        {
            if (Vel(player).magnitude > 1.5f)
            {
                RoadNotice("Stop to change vehicles");
                return true;
            }
            Travel.car = (Travel.car + 1) % 4;
            roverCameraMode = 0;
            roverCameraYaw = 0;
            RoverPose(0);
            SaveCampaign();
            RoadNotice(
                CoastModels[Travel.car]
                    + "   /   "
                    + Mathf.RoundToInt(GearLimit[Travel.car] * 3.6f)
                    + " km/h"
            );
            return true;
        }
        if (Travel.origin < 0)
        {
            int change =
                (GameKeyDown(KeyCode.Period) || PadDown(PilotInput.Button.Right) ? 1 : 0)
                - (GameKeyDown(KeyCode.Comma) || PadDown(PilotInput.Button.Left) ? 1 : 0);
            if (change != 0)
            {
                Travel.target = (Travel.target + Stops.Length + change) % Stops.Length;
                routeMessageTime = 0;
                return true;
            }
        }
        if (GameKeyDown(KeyCode.E) || PadDown(PilotInput.Button.R1))
        {
            int dock = NearbyStop(causeway.Chart(Pos(player)));
            if (dock < 0)
                return false;
            if (Vel(player).magnitude > 1.5f)
                RoadNotice("Stop at the exchange to transfer cargo");
            else
                Dispatch(dock);
            return true;
        }
        return false;
    }

    void CoastContact()
    {
        if (causeway == null || !GroundActive)
        {
            lastFootOnCoast = null;
            return;
        }
        var point = causeway.ClearBuildings(expedition.Focus);
        if (causeway.HasSound)
            point = causeway.ClearFerries(causeway.QuayObstacles(point));
        expedition.ResolveStructure(point);
        if (lastFootOnCoast.HasValue)
        {
            var last = lastFootOnCoast.Value + causeway.Planet.body.P;
            if (
                (last - point).sqrMagnitude < 9
                && causeway.Rail(last, point, .43f, out var clear, out _)
            )
                point = clear;
        }
        if (causeway.Sample(point, out var deck, out var n))
        {
            float high = Vector3.Dot(point - deck, n);
            if (high < 1.15f && high > -.5f)
                point += (1.15f - high) * n;
            expedition.ResolveStructure(point);
            lastFootOnCoast = point - causeway.Planet.body.P;
        }
        else
            lastFootOnCoast = null;
    }
}
