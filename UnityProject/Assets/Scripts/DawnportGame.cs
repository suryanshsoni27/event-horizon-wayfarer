using UnityEngine;

public sealed partial class DefenseGame
{
    Dawnport dawnport;
    float dawnportHold;
    Vector3? previousQuayFoot;
    int dawnportHoldTarget = -1;
    bool dawnportLatched;
    string dawnportPrompt = "";

    int DawnportServicePrice =>
        (voyager?.stormbreak.victories ?? 0) > 0 || Passage?.disposition == 1 ? 6 : 12;

    public bool DawnportEnabled => voyager != null;
    public bool InDawnportSafety =>
        GroundActive
        && (expedition.Jets || SkyPatrol || dawnport != null && dawnport.Safe(expedition.Focus));
    bool PortAirspace =>
        dawnport != null
        && (Pos(player) - dawnport.Architecture.Root.position).sqrMagnitude < 225 * 225;

    void OnDestroy()
    {
        EndRiftArt();
        ClearInstruments();
        ClearSunward();
        ClearViaduct();
        ClearFirstLight();
        ClearCoast();
        if (rallyMap != null)
            Destroy(rallyMap);
        roverTracks?.Dispose();
        DisposeFlightPresentation();
        ClearStorySite();
        ClearDawnport();
    }

    void SetDawnportArrival()
    {
        var home = expedition.planets.Find(p => p.key == "HOME");
        if (home == null)
            return;
        Vector3 landing = DawnportLayout.Ground(home, DawnportLayout.LandingPad);
        Vector3 up = landing.normalized;
        player = Make(home.body.P + landing + up * 82, Vector3.zero);
        Vector3 forward = PlanetExpedition.SurfaceTangent(up, -DawnportLayout.Forward);
        shipRotation = desiredRotation = Quaternion.LookRotation(forward - up * .21f, up);
        rocket.SetPositionAndRotation(Pos(player), shipRotation);
        cam.transform.SetPositionAndRotation(
            Pos(player) - ShipForward * 10.5f + ShipUp * 2.2f,
            shipRotation
        );
        expedition.Status(player);
    }

    void ClearDawnport()
    {
        if (dialogue?.LocalReply == true)
            dialogue.Stop();
        DisposeLanternWard();
        firstSun?.Dispose();
        firstSun = null;
        if (firstQuay != null)
        {
            dawnport?.Civic.Attach(null);
            firstQuay.Dispose();
            firstQuay = null;
        }
        dawnport?.Dispose();
        dawnport = null;
        previousQuayFoot = null;
        dawnportHold = 0;
        dawnportHoldTarget = -1;
        dawnportLatched = false;
        dawnportPrompt = "";
    }

    void DawnportTick(float dt, bool active)
    {
        if (!DawnportEnabled || !campaignStarted)
            return;
        Vector3 focus = GroundActive ? expedition.Focus : Pos(player);
        var planet = expedition.Nearest(focus);
        if (
            !DawnportLayout.Near(
                planet,
                planet == null ? Vector3.zero : focus - planet.body.P,
                dawnport == null ? 320 : 390
            )
        )
        {
            if (dawnport != null)
                ClearDawnport();
            return;
        }
        if (dawnport == null || dawnport.Planet != planet)
        {
            ClearDawnport();
            dawnport = new Dawnport(
                planet,
                FirstLightQuayAvailable ? voyager.firstLight.civic : null
            );
            AttachFirstLightQuay();
            SurfaceScatter.Current?.Refresh();
        }
        if (voyager.stormbreak.victories > 0 || Passage?.disposition == 1)
            dawnport.Architecture.WelcomeLantern();
        if (!active)
            return;
        dawnport.Tick(
            dt,
            focus,
            GroundActive ? expedition.FootVelocity : Vel(player),
            RoverReady && !GroundActive,
            quality,
            flightWeather == null ? 0 : flightWeather.Intensity,
            FirstLightQuayAvailable ? voyager.firstLight.LocalMinutes : -1
        );
        if (GlassSession && Passage?.beat == FirstLightBeat.Unstarted && firstQuay != null)
            firstQuay.Tick(dt, 1, 1, 1, flightWeather?.Intensity ?? 0);
        if (Passage?.beat == FirstLightBeat.Complete && firstQuay != null)
        {
            float weather = flightWeather?.Intensity ?? 0;
            firstQuay.Tick(dt, 1, 1, 1, weather);
            UpdateLanternWard(dt, focus, weather);
            firstSun?.Tick(Passage.LocalMinutes, weather);
            if (
                GroundActive
                && Vector3.Distance(focus, firstQuay.World(FirstLightQuay.Spot.Counter, 1.15f)) < 3
            )
            {
                dawnportPrompt = PadMode
                    ? ControlHints("R1   Speak with Senn")
                    : preferences.Key(KeyCode.E) + "   Speak with Senn";
                if (FirstLightUse)
                {
                    BeginLanternSteps(true);
                }
                return;
            }
        }
        if (!FirstLightHere)
        {
            if (GroundActive && residents != null && residents.NearbySpeaker(focus) >= 0)
            {
                dawnportPrompt = PadMode
                    ? ControlHints("R1   Talk to resident")
                    : preferences.Key(KeyCode.E) + "   Talk to resident";
                if (FirstLightUse)
                    TryLanternChat(focus);
                return;
            }
            DawnportInteraction(focus, CrewInteract, dt);
        }
    }

    void DawnportInteraction(Vector3 focus, bool held, float dt)
    {
        dawnportPrompt = "";
        DawnportJobs.Progress progress = voyager.dawnport;
        DawnportJobs.Stop stop = DawnportJobs.Target(progress);
        Vector3 target = dawnport.World(stop.Position, GroundActive ? 1.15f : .95f);
        float distance = Vector3.Distance(focus, target);
        if (stop.Drive)
        {
            if (!GroundActive && RoverReady && distance < 4.5f && Vel(player).magnitude > .55f)
            {
                progress.stop++;
                voyager.dawnport = progress;
                Toast("Freight checkpoint cleared");
                SaveCampaign();
            }
        }

        if (!GroundActive || !dawnport.Safe(focus))
        {
            dawnportHold = 0;
            dawnportLatched = false;
            dawnportHoldTarget = -1;
            return;
        }

        string action = "";
        int selection = -1;
        if (!stop.Drive && distance < 3.05f && progress.completed < DawnportJobs.Jobs.Length)
        {
            action = progress.accepted
                ? stop.Name
                : "Accept " + DawnportJobs.Jobs[progress.completed].Name;
            selection = -2;
        }
        else if (Vector3.Distance(focus, dawnport.World(DawnportLayout.Garage, 1.15f)) < 2.75f)
        {
            action = "Service suit and ship · " + DawnportServicePrice + " alloy";
            selection = -3;
        }
        else
        {
            selection = dawnport.Crowd.Nearest(dawnport.Coordinates(focus), 1.8f);
            if (selection >= 0)
                action = "Talk to " + dawnport.Crowd.Name(selection);
        }

        if (selection != dawnportHoldTarget || !held)
            dawnportHold = 0;
        dawnportHoldTarget = selection;
        if (!held)
            dawnportLatched = false;
        if (selection == -1)
        {
            // Require a fresh press upon entering range. Holding interact while walking never takes a job.
            dawnportLatched = held;
            return;
        }
        dawnportPrompt =
            "Hold " + (PadMode ? "R1" : preferences.Key(KeyCode.E).ToString()) + " · " + action;
        if (!held || dawnportLatched)
            return;

        if (selection >= 0)
            dawnport.Crowd.Acknowledge(selection);
        dawnportHold += dt;
        if (dawnportHold < .55f)
            return;
        dawnportLatched = true;
        dawnportHold = 0;
        if (preferences.toggleInteract)
            interactionToggle = false;

        if (selection == -2)
            AdvanceDawnportJob(progress);
        else if (selection == -3)
            ServiceDawnport();
        else
            Toast(dawnport.Crowd.Talk(selection, voyager.stormbreak.victories > 0));
    }

    void AdvanceDawnportJob(DawnportJobs.Progress progress)
    {
        var job = DawnportJobs.Jobs[progress.completed];
        if (!progress.accepted)
        {
            progress.accepted = true;
            Toast(job.Name + " · " + job.Description);
        }
        else if (progress.stop < job.Stops.Length)
        {
            progress.stop++;
            Toast(
                progress.stop == job.Stops.Length
                    ? "Work complete. Return to dispatch for payment."
                    : "Objective complete"
            );
        }
        else
        {
            progress.completed++;
            progress.stop = 0;
            progress.accepted = false;
            civilization.alloy = Mathf.Min(1000000, civilization.alloy + job.Alloy);
            civilization.energy = Mathf.Min(1000000, civilization.energy + job.Energy);
            civilization.science = Mathf.Min(1000000, civilization.science + job.Science);
            Toast(
                job.Name
                    + " completed · +"
                    + job.Alloy
                    + " alloy, +"
                    + job.Energy
                    + " energy, +"
                    + job.Science
                    + " science"
            );
        }
        voyager.dawnport = progress;
        voyagerAudio?.Cue("success", expedition.Focus);
        SaveCampaign();
    }

    void ServiceDawnport()
    {
        if (health >= HullMaximum && voyager.shield >= voyager.ShieldMax && surface.Ammo == 24)
        {
            Toast("Suit, ship and capacitor are already serviced");
            return;
        }
        if (civilization.alloy < DawnportServicePrice)
        {
            Toast("Garage service costs " + DawnportServicePrice + " alloy");
            return;
        }
        civilization.alloy -= DawnportServicePrice;
        health = HullMaximum;
        voyager.shield = voyager.ShieldMax;
        surface.Resupply();
        voyagerAudio?.Cue("success", expedition.Focus);
        SaveCampaign();
        Toast("Garage service complete");
    }

    void DawnportContacts()
    {
        if (dawnport == null)
            return;
        if (GroundActive)
        {
            var clear = dawnport.Architecture.Resolve(expedition.Focus, .46f);
            if (
                FirstLightQuayAvailable
                && FirstLightQuay.SampleQuayRoad(
                    dawnport.Planet,
                    clear,
                    out var surfacePoint,
                    out var roadNormal
                )
            )
                clear +=
                    roadNormal
                    * Mathf.Max(0, 1.15f - Vector3.Dot(clear - surfacePoint, roadNormal));
            if (firstQuay != null && Passage?.beat == FirstLightBeat.Complete)
            {
                if (previousQuayFoot.HasValue)
                {
                    var previous = firstQuay.World(previousQuayFoot.Value);
                    // Returning from a jump, save, or vehicle can change reference frame.
                    if (
                        (previous - clear).sqrMagnitude < 64
                        && firstQuay.Constrain(previous, clear, .38f, out var outside)
                    )
                        clear = outside;
                }
                if (firstQuay.TryFloor(clear, out var deck, out var deckUp))
                {
                    float above = Vector3.Dot(clear - deck, deckUp);
                    if (above > -.42f && above < 1.15f)
                        clear += deckUp * (1.15f - above);
                }
                previousQuayFoot = firstQuay.Local(clear);
            }
            else
                previousQuayFoot = null;
            expedition.ResolveStructure(clear);
        }
        else
            previousQuayFoot = null;
        Vector3 start = Pos(player);
        if (!PortAirspace)
            return;
        Vector3 resolved = dawnport.Architecture.Resolve(start, RoverDeployed ? 1.30f : 1.06f);
        if (FirstLightHere && dawnport.Civic != null)
            resolved = dawnport.Civic.ClearCart(resolved, RoverDeployed ? 1.3f : 1.06f);
        if ((resolved - start).sqrMagnitude < .000001f)
            return;
        Vector3 n = (resolved - start).normalized;
        Vector3 velocity = Vel(player);
        velocity -= n * Mathf.Min(0, Vector3.Dot(velocity, n));
        player = Make(resolved, velocity);
    }

    Vector3 ClearDawnportCamera(Vector3 focus, Vector3 camera)
    {
        if (dawnport == null)
            return camera;
        Vector3 up = (focus - dawnport.Planet.body.P).normalized;
        var pivot = focus + up * .8f;
        var clear = dawnport.Architecture.ClearCamera(pivot, camera);
        return firstQuay != null && firstQuay.Constrain(pivot, clear, .15f, out var outsideWall)
            ? outsideWall
            : clear;
    }

    bool DrawDawnportHUD()
    {
        if (
            dawnport == null
            || paused
            || !campaignStarted
            || outcome != ""
            || HelmetPhotoUI.BlocksControls
        )
            return false;
        Vector3 focus = GroundActive ? expedition.Focus : Pos(player);
        bool district = dawnport.Safe(focus) && (GroundActive || RoverDeployed);
        var progress = voyager.dawnport;
        var next = DawnportJobs.Target(progress);
        Vector3 world = dawnport.World(next.Position, 2.5f);
        float range = Vector3.Distance(focus, world);
        if (!district)
        {
            VMarker(
                dawnport.World(DawnportLayout.NoticeBoard, 4),
                "DAWNPORT  /  JOBS & SERVICE",
                vCyan
            );
            return false;
        }

        VBox(new Rect(1050, 132, 510, 141), new Color(.013f, .034f, .049f, .94f));
        VText(
            new Rect(1070, 143, 475, 29),
            "DAWNPORT  /  " + dawnport.Crowd.Population + " RESIDENTS",
            VoyagerFont.Small,
            vCyan
        );
        string objective =
            progress.completed == DawnportJobs.Jobs.Length
                ? "All dispatch jobs complete. Visit the garage for supplies."
            : progress.accepted
                ? DawnportJobs.Jobs[progress.completed].Name
                    + "\n"
                    + next.Name
                    + " · "
                    + Mathf.CeilToInt(range)
                    + " m"
            : "Dispatch offers work. "
                + progress.completed
                + " of "
                + DawnportJobs.Jobs.Length
                + " jobs complete.";
        VText(new Rect(1070, 177, 475, 88), objective, VoyagerFont.Body);
        if (progress.completed < DawnportJobs.Jobs.Length)
        {
            Vector3 point = cam.WorldToViewportPoint(world);
            if (point.z > 0 && point.x > .08f && point.x < .92f && point.y > .16f && point.y < .83f)
                VMarker(
                    world,
                    next.Drive ? "ROVER CHECKPOINT" : next.Name.ToUpperInvariant(),
                    vGold
                );
            else
            {
                Vector3 across = Vector3.ProjectOnPlane(world - focus, DawnportLayout.Up);
                bool left = Vector3.Dot(across, cam.transform.right) < 0;
                VText(
                    new Rect(left ? 50 : 1270, 440, 260, 42),
                    (left ? "← " : "→ ") + Mathf.CeilToInt(range) + " m to objective",
                    VoyagerFont.Small,
                    vGold
                );
            }
        }
        if (dawnportPrompt.Length > 0)
        {
            VBox(new Rect(440, 634, 720, 56), new Color(.015f, .04f, .058f, .96f));
            VText(new Rect(458, 644, 688, 32), dawnportPrompt, VoyagerFont.Body);
            VBar(new Rect(440, 686, 720, 4), dawnportHold / .55f, vCyan);
        }
        return true;
    }
}
