using UnityEngine;

public sealed partial class DefenseGame
{
    StormbreakCourse rescueCourse;
    PlanetExpedition.Planet rescuePlanet;
    VoyagerState rescueCampaign;
    Vector3 previousRescuePosition;
    bool hasRescuePosition;

    public bool StormbreakActive => voyager != null && voyager.stormbreak.IsLive;

    void ClearStormbreakCache()
    {
        rescueCourse = null;
        rescuePlanet = null;
        rescueCampaign = null;
        hasRescuePosition = false;
    }

    bool FindRescueCourse()
    {
        if (voyager == null || expedition == null)
            return false;
        if (
            rescueCampaign == voyager
            && rescuePlanet != null
            && rescuePlanet.root != null
            && expedition.planets.Contains(rescuePlanet)
        )
            return true;
        ClearStormbreakCache();
        for (int i = 0; i < expedition.planets.Count; i++)
        {
            var planet = expedition.planets[i];
            if (planet.key != "HOME")
                continue;
            rescuePlanet = planet;
            rescueCourse = new StormbreakCourse(planet);
            rescueCampaign = voyager;
            return true;
        }
        return false;
    }

    public bool StartStormbreak(bool restart = false)
    {
        if (RallyActive)
        {
            Toast("Withdraw from the Coast Cup before taking a rescue dispatch.");
            return false;
        }
        if (
            !campaignStarted
            || voyager == null
            || voyager.stormbreak.IsLive && !restart
            || outcome != ""
            || inTidal
            || health <= 0
        )
            return false;
        if (!StageRescueFlight())
            return false;
        voyager.stormbreak.Begin();
        landingAssist = false;
        chapterBanner = 0;
        Toast("Dawnport dispatch / Lantern 07 has six aboard. Fly through the first beacon.");
        SaveCampaign();
        return true;
    }

    bool StageRescueFlight()
    {
        if (ports == null || ports.Count == 0 || ports[0].key != "HOME")
            return false;
        if (GroundActive && surface != null)
        {
            // Dispatch recalls the crew without claiming an unrelated expedition's extraction reward.
            var log = surface.Capture();
            expedition.ResetCrew();
            surface.Restore(log);
        }
        else
            expedition.ResetCrew();
        voyager.umbraSurvey = false;
        voyager.umbraExposure = 0;
        observatoryDebrief = 0;
        ResetRover();
        chartSystem = chartPort = 0;
        cruising =
            cruiseBraking =
            landingAssist =
            orbit =
            chartOpen =
            upgradeOpen =
            civilOpen =
            civilPlacing =
                false;
        routeWaypoints.Clear();
        routeLeg = 0;
        var destination = ports[0];
        // Keep the long cell counters and all other registered bodies in sync even when the pilot
        // accepts dispatch from a remote frontier sector. Recompute the precise launch position after rebasing.
        var coast = destination.global + DawnportLayout.Up * (destination.radius + 90);
        player = Make(coast - OriginGlobal, Vector3.zero);
        FloatingOrigin();
        Stream(true);
        if (!FindRescueCourse())
            return false;
        var forward = rescueCourse.GateForward(0);
        player = Make(rescuePlanet.body.P + rescueCourse.Launch, forward * 8);
        FloatingOrigin();
        shipRotation = desiredRotation = Quaternion.LookRotation(
            forward,
            rescueCourse.Launch.normalized
        );
        rocket.SetPositionAndRotation(Pos(player), shipRotation);
        playerAction = Vector3.zero;
        throttle = 0;
        wheelDeployment = 0;
        aimToggle = interactionToggle = false;
        invulnerable = Mathf.Max(invulnerable, 3);
        expedition.Status(player);
        cam.transform.SetPositionAndRotation(
            Pos(player) - ShipForward * 10.5f + ShipUp * 2.2f,
            shipRotation
        );
        voyagerPanel = VoyagerPanel.None;
        ResumeFlight();
        previousRescuePosition = Pos(player) - rescuePlanet.body.P;
        hasRescuePosition = true;
        return true;
    }

    public void StopStormbreak()
    {
        if (voyager == null || voyager.stormbreak.phase == StormbreakRun.Phase.Idle)
            return;
        voyager.stormbreak.StandDown();
        hasRescuePosition = false;
        SaveCampaign();
    }

    Vector3 StormbreakFlightAssist()
    {
        if (
            !StormbreakActive
            || SurfaceVehicle
            || cruising
            || landingAssist
            || cruiseBraking
            || !FindRescueCourse()
        )
            return Vector3.zero;
        Vector3 relative = Pos(player) - rescuePlanet.body.P;
        float distance = relative.magnitude;
        if (distance < 1 || (relative - rescueCourse.Launch).sqrMagnitude > 1800 * 1800)
            return Vector3.zero;
        Vector3 up = relative / distance;
        float gravity = (float)(rescuePlanet.body.mu / (distance * distance));
        // The native integrator applies 90% of commanded acceleration. The lift jets trim
        // gravity and vertical drift; the pilot supplies heading, forward thrust and braking.
        float lift = Mathf.Clamp(
            gravity / 0.9f - Vector3.Dot(Vel(player), up) * 0.55f,
            -3.5f,
            6.8f
        );
        var run = voyager.stormbreak;
        float gust =
            (Mathf.Sin(run.elapsed * 0.43f) + 0.34f * Mathf.Sin(run.elapsed * 1.17f))
            * run.StormStrength();
        return up * lift + DawnportLayout.Right * (gust * 0.52f);
    }

    void StormbreakTick(float dt)
    {
        if (
            !StormbreakActive
            || !campaignStarted
            || voyagerRestoring
            || paused
            || dt <= 0
            || VoyagerMenuOpen
            || civilOpen
            || chartOpen
            || upgradeOpen
            || HelmetPhotoUI.BlocksControls
        )
            return;
        if (StormbreakRecoverHull())
            return;
        if (!FindRescueCourse())
        {
            FinishRescueStep(voyager.stormbreak.Lose(StormbreakRun.Failure.SignalLost));
            return;
        }
        Vector3 now = Pos(player) - rescuePlanet.body.P;
        var result = voyager.stormbreak.Advance(
            rescueCourse,
            dt,
            hasRescuePosition ? previousRescuePosition : now,
            now,
            Vel(player),
            !SurfaceVehicle && !cruising && !landingAssist && !cruiseBraking
        );
        previousRescuePosition = now;
        hasRescuePosition = true;
        FinishRescueStep(result);
    }

    // May be called immediately after a native collision or from the campaign's defeat dispatch.
    // The recovery tug returns a damaged craft to local airspace; retrying a run never repairs a healthy ship.
    bool StormbreakRecoverHull()
    {
        if (!StormbreakActive || (health > 0 && outcome == "" && !inTidal))
            return false;
        var result = voyager.stormbreak.Lose(StormbreakRun.Failure.ShipLost);
        health = Mathf.Max(1, HullMaximum * 0.22f);
        voyager.shield = 0;
        outcome = "";
        inTidal = false;
        StageRescueFlight();
        FinishRescueStep(result);
        return true;
    }

    void FinishRescueStep(StormbreakRun.Event result)
    {
        if (result == StormbreakRun.Event.None)
            return;
        var run = voyager.stormbreak;
        string message;
        switch (result)
        {
            case StormbreakRun.Event.Gate:
                message = "Beacon " + run.gate + " clear. Follow the next signal.";
                break;
            case StormbreakRun.Event.Contact:
                message = "Lantern 07 in sight. Match velocity beside the port coupler.";
                break;
            case StormbreakRun.Event.Linked:
                message = "Auxiliary shield online. Hold formation through the squalls.";
                break;
            case StormbreakRun.Event.Rescued:
                if (run.victories == 1)
                {
                    civilization.alloy = Mathf.Min(
                        1000000,
                        civilization.alloy + StormbreakRun.RewardAlloy
                    );
                    civilization.science = Mathf.Min(
                        1000000,
                        civilization.science + StormbreakRun.RewardScience
                    );
                }
                message = "Six crew safe at Dawnport / " + StormbreakRun.RankName(run.lastRank);
                break;
            default:
                message = StormbreakRun.FailureText(run.failure);
                break;
        }
        if (result == StormbreakRun.Event.Rescued || result == StormbreakRun.Event.Lost)
        {
            // Give the pilot time to read dispatch as the craft returns to assisted flight.
            if (!SurfaceVehicle && !cruising && expedition.Alt(Pos(player)) < 350)
            {
                landingAssist = true;
                throttle = 0;
            }
        }
        Toast(message);
        SaveCampaign();
    }

    public bool TryStormbreakFrame(out StormbreakFrame frame)
    {
        frame = default;
        if (
            voyager == null
            || voyager.stormbreak.phase == StormbreakRun.Phase.Idle
            || !FindRescueCourse()
        )
            return false;
        var run = voyager.stormbreak;
        bool escorting = run.link >= 1;
        var ship = escorting
            ? rescueCourse.Convoy(run.pickupClock, run.escort, run.convoySpeed)
            : rescueCourse.Contact(run.elapsed);
        var origin = rescuePlanet.body.P;
        int gate = Mathf.Min(run.gate, StormbreakRun.GateCount - 1);
        bool inCorridor = run.phase == StormbreakRun.Phase.Corridor;
        var objective = inCorridor ? rescueCourse.Beacon(gate) : ship.dock;
        var pilot = Pos(player) - origin;
        float storm = run.StormStrength(),
            range = StormbreakRun.FormationRadius(storm);
        frame = new StormbreakFrame
        {
            phase = run.phase,
            transport = origin + ship.position,
            forward = ship.forward,
            up = ship.up,
            transportVelocity = ship.velocity,
            dock = origin + ship.dock,
            port = origin + rescueCourse.Port,
            objective = origin + objective,
            gateForward = rescueCourse.GateForward(gate),
            gateRadius = StormbreakCourse.GateRadius(gate),
            hasNextGate = inCorridor && gate + 1 < StormbreakRun.GateCount,
            nextGate =
                origin + rescueCourse.Beacon(Mathf.Min(gate + 1, StormbreakRun.GateCount - 1)),
            nextGateForward = rescueCourse.GateForward(
                Mathf.Min(gate + 1, StormbreakRun.GateCount - 1)
            ),
            gate = run.gate,
            link = run.link,
            escort = run.escort,
            integrity = run.integrity,
            storm = storm,
            exposure = run.exposure,
            elapsed = run.elapsed,
            timeLeft = Mathf.Max(0, StormbreakRun.TimeLimit - run.elapsed),
            distance = Vector3.Distance(pilot, objective),
            relativeSpeed = (Vel(player) - ship.velocity).magnitude,
            formationRadius = range,
            inFormation = (pilot - ship.dock).sqrMagnitude <= range * range && !SurfaceVehicle,
            linkReady = !SurfaceVehicle && StormbreakRun.CanLink(ship, pilot, Vel(player)),
        };
        return true;
    }
}
