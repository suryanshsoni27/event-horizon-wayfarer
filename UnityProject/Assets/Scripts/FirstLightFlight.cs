using UnityEngine;
using Beat = FirstLightBeat;
using Spot = FirstLightQuay.Spot;

public sealed partial class DefenseGame
{
    void HideLegacyHull()
    {
        if (displacedHull != null)
            return;
        displacedHull = rocket.GetComponentsInChildren<Renderer>(true);
        previousHullVisibility = new bool[displacedHull.Length];
        for (int i = 0; i < displacedHull.Length; i++)
        {
            previousHullVisibility[i] = displacedHull[i].forceRenderingOff;
            displacedHull[i].forceRenderingOff = true;
        }
    }

    void RevealLegacyHull()
    {
        if (displacedHull == null)
            return;
        for (int i = 0; i < displacedHull.Length; i++)
            if (displacedHull[i])
                displacedHull[i].forceRenderingOff = previousHullVisibility[i];
        displacedHull = null;
        previousHullVisibility = null;
    }

    // Relative to the catalogue planet, so the whole corridor follows a floating origin shift.
    Vector3 RelayOrigin =>
        (ports[0].global - OriginGlobal)
        + DawnportLayout.Up * ((float)ports[0].radius * 1.86f)
        + DawnportLayout.Forward * 730
        + DawnportLayout.Right * (33 * Mathf.Sin((Passage?.elapsed ?? 0) * .025f));
    Quaternion RelayRotation =>
        Quaternion.LookRotation(
            (DawnportLayout.Forward + DawnportLayout.Up * .18f).normalized,
            DawnportLayout.Up
        );

    void PlaceFirstVessel()
    {
        if (firstVessel == null || !FirstLightActive)
            return;
        var beat = Passage.beat;
        bool grounded = beat <= Beat.Bridge || Passage.Returning;
        bool orbital = beat >= Beat.Approach && beat <= Beat.Jump;
        if (grounded && dawnport != null)
        {
            Vector3 at = dawnport.World(passageConfig.berth, 2.1f);
            var up = (at - dawnport.Planet.body.P).normalized;
            var rot = Quaternion.LookRotation(
                PlanetExpedition.SurfaceTangent(up, DawnportLayout.Right),
                up
            );
            firstVessel.Place(at, rot, true, Passage.OnDeck, true);
        }
        else
            firstVessel.Place(
                Pos(player),
                shipRotation,
                beat >= Beat.Launch && beat <= Beat.Choice,
                Passage.OnDeck,
                false
            );
        firstVessel.SetApproach(RelayOrigin, RelayRotation, orbital, Passage.gates);
    }

    Vector3 FirstObjective()
    {
        if (Passage.Returning)
            return ReturnObjective();
        switch (Passage.beat)
        {
            case Beat.Wake:
                return firstQuay.World(Spot.Badge);
            case Beat.LiftLobby:
            case Beat.Descend:
                return firstQuay.World(Spot.Lift);
            case Beat.Cafe:
                return firstQuay.World(Spot.Counter);
            case Beat.MotorPool:
                return Pos(player);
            case Beat.Waterfront:
                return dawnport != null
                    ? dawnport.World(berthRoad, 1)
                    : firstVessel.World(FirstLightVessel.RampFoot);
            case Beat.Airlock:
                return firstVessel.World(FirstLightVessel.RampFoot);
            case Beat.Bridge:
                return firstVessel.World(FirstLightVessel.Helm);
            case Beat.Launch:
                return (ports[0].global - OriginGlobal)
                    + DawnportLayout.Up * ((float)ports[0].radius + passageConfig.climbMetres + 52);
            case Beat.Approach:
                return Passage.gates < 3 ? firstVessel.Gate(Passage.gates) : firstVessel.Dock;
            case Beat.Station:
                return Passage.cabinWatch
                    ? firstVessel.World(FirstLightVessel.Helm)
                    : firstVessel.Dock;
            case Beat.Receiver:
            case Beat.Choice:
                return ports[3].global - OriginGlobal;
            default:
                return Pos(player);
        }
    }

    void StartFirstDeck()
    {
        expedition.ResetCrew();
        surface.Sync();
        Passage.localFeet = FirstLightVessel.RampFoot + new Vector3(0, .03f, .35f);
        Passage.yaw = 0;
        Passage.pitch = 6;
        NextFirstBeat(Beat.Bridge);
        EnterFirstLightInterior();
        FocusFirstLightInterior(0);
        FirstLightSay(
            "IRI  /  BRIDGE",
            "Morning. Mara took your berth apart. She swears it was necessary."
        );
    }

    void LaunchFirstCutter()
    {
        Vector3 deck = firstVessel.DeckFrame.position;
        Quaternion berthOrientation = firstVessel.DeckFrame.rotation;
        LeaveFirstLightInterior();
        ResetRover();
        expedition.ResetCrew();
        player = Make(deck, Vector3.zero);
        shipRotation = desiredRotation = berthOrientation;
        rocket.SetPositionAndRotation(deck, shipRotation);
        throttle = 0;
        landingAssist = cruising = cruiseBraking = false;
        Passage.guided = true;
        HideLegacyHull();
        NextFirstBeat(Beat.Launch);
        cam.transform.SetPositionAndRotation(
            deck - ShipForward * 22 + ShipUp * 6,
            Quaternion.LookRotation(ShipForward - ShipUp * .12f, ShipUp)
        );
        FirstLightSay(
            "MARA  /  ENGINEERING",
            "Vents clear. Watch the water against the pad when we lift."
        );
    }

    Vector3 FirstLightThrust(Vector3 manual)
    {
        var f = Passage;
        if (
            f == null
            || !f.Active
            || !f.guided
            || (
                f.beat != Beat.Launch
                && f.beat != Beat.Approach
                && f.beat != Beat.Station
                && f.beat != Beat.Jump
            )
        )
            return manual;
        Vector3 point = FirstObjective();
        if (f.beat == Beat.Jump || f.beat == Beat.Station)
            point = firstVessel.Dock;
        Vector3 delta = point - Pos(player);
        float d = delta.magnitude;
        float cap =
            f.beat == Beat.Launch ? 32
            : f.beat == Beat.Approach && f.gates == 0 && d > 90 ? 540
            : passageConfig.approachSpeed;
        float arrival = f.beat == Beat.Approach && f.gates < 3 ? .8f : .37f;
        Vector3 v = Vel(player);
        var command = delta.normalized * Mathf.Min(cap, d * arrival, Mathf.Sqrt(2 * 135 * d));
        // Compensate the atmosphere's velocity-dependent drag and gravity within the existing integrator.
        float drag = Mathf.Min(1.8f, .025f * expedition.Density * v.magnitude);
        return Vector3.ClampMagnitude((command - v) * 2.35f + v * drag - Gravity(Pos(player)), 460)
            / .9f;
    }

    void FirstLightPhysics(Vector3 before)
    {
        if (!FirstLightActive || Passage.beat != Beat.Approach)
            return;
        if (
            firstVessel.TryApproachContact(
                before,
                Pos(player),
                1.8f,
                out var surfaceHit,
                out var normal
            )
        )
        {
            Vector3 v = Vel(player);
            float impact = Mathf.Max(0, -Vector3.Dot(v, normal));
            player = Make(surfaceHit + normal * .12f, v + normal * impact);
            if (impact > 6 && impactCooldown <= 0)
            {
                health = Mathf.Max(1, health - Mathf.Min(16, impact * .28f));
                impactCooldown = 1.3f;
                FirstLightSay(
                    "IRI  /  BRIDGE",
                    "Contact on the outer hull. Steer inside the amber approach lights."
                );
            }
        }
        if (Passage.gates >= 3)
            return;
        if (
            !FirstLightSettings.SweptGate(
                before,
                Pos(player),
                firstVessel.Gate(Passage.gates),
                12.8f
            )
        )
            return;
        Passage.gates++;
        voyagerAudio?.Cue("success", Pos(player));
        if (Passage.gates == 2)
            FirstLightSay(
                "IRI  /  BRIDGE",
                "See the mine scars on that moon? My mother used to navigate by them."
            );
        SaveCampaign();
    }

    void FirstLightExteriorTick(float delta)
    {
        if (Passage?.beat == Beat.Complete && !Passage.Returning)
        {
            if (!paused && !VoyagerMenuOpen)
                Passage.elapsed = Mathf.Min(9999999, Passage.elapsed + Mathf.Min(delta, .1f));
            PresentOwnedCutter(delta);
            return;
        }
        if (
            !FirstLightActive
            || Passage.OnDeck
            || Passage.InQuay
            || paused
            || inTidal
            || VoyagerMenuOpen
            || outcome != ""
        )
            return;
        float dt = Mathf.Clamp(delta, 0, .1f);
        var f = Passage;
        var beat = f.beat;
        f.beatTime += dt;
        f.elapsed += dt;
        firstRadioSeconds -= dt;
        PlaceFirstVessel();
        firstVessel.SetThrust(
            beat == Beat.Launch ? .9f
            : beat == Beat.Approach ? Mathf.Lerp(.18f, 1, Vel(player).magnitude / 100)
            : 0
        );
        firstVessel.Tick(dt, f.elapsed, cam.transform.position);
        if (FirstLightHere && firstQuay != null)
        {
            firstQuay.Tick(dt, 1, 1, 1, FirstLightFront);
            firstSun?.Tick(f.LocalMinutes, FirstLightFront);
        }
        Vector3 at = GroundActive ? expedition.Focus : Pos(player);
        if (beat == Beat.Waterfront && Vector3.Distance(at, FirstObjective()) < 18)
        {
            if (GroundActive)
                NextFirstBeat(Beat.Airlock);
            else if (FirstLightUse && Vel(player).magnitude < 1.55f)
            {
                GroundBoard();
                if (GroundActive)
                    NextFirstBeat(Beat.Airlock);
            }
        }
        else if (
            beat == Beat.Airlock
            && GroundActive
            && FirstLightUse
            && Vector3.Distance(at, FirstObjective()) < 4
        )
            StartFirstDeck();
        else if (beat == Beat.Launch || beat == Beat.Approach)
        {
            if (GameKeyDown(KeyCode.F3) || PadDown(PilotInput.Button.Down))
                f.watchPlanet = !f.watchPlanet;
            if (FirstLightUse)
            {
                f.guided = !f.guided;
                SaveCampaign();
            }
            if (f.guided)
            {
                var dir = FirstObjective() - Pos(player);
                var up =
                    beat == Beat.Launch
                        ? (at - (ports[0].global - OriginGlobal)).normalized
                        : RelayRotation * Vector3.up;
                var heading = Vector3.ProjectOnPlane(dir, up);
                if (heading.sqrMagnitude > .5f)
                    desiredRotation = Quaternion.LookRotation(
                        (heading.normalized + up * (beat == Beat.Launch ? .26f : .10f)).normalized,
                        up
                    );
            }
            if (beat == Beat.Launch)
            {
                Vector3 vertical = (at - (ports[0].global - OriginGlobal)).normalized;
                VoyagerVfx.Current?.FirstLightDownwash(
                    at,
                    at - vertical * expedition.Alt(at),
                    vertical,
                    .92f,
                    dt,
                    quality,
                    preferences.motion
                );
            }
            FirstCutterCamera(dt);
            if (beat == Beat.Launch && expedition.Alt(Pos(player)) >= passageConfig.climbMetres)
            {
                VoyagerVfx.Current?.ClearFirstLightDownwash();
                NextFirstBeat(Beat.Approach);
                firstSun?.Dispose();
                firstSun = null;
                dawnport?.Civic.Attach(null);
                DisposeLanternWard();
                firstQuay?.Dispose();
                firstQuay = null;
                FirstLightSay(
                    "HARBOR CONTROL",
                    "Passing the cloud line. The lanterns mark your approach to Spindle Relay."
                );
            }
            else if (
                beat == Beat.Approach
                && f.gates == 3
                && Vector3.Distance(Pos(player), firstVessel.Dock) < 11
                && Vel(player).magnitude < 8
            )
            {
                f.guided = true;
                f.dockOffset = Quaternion.Inverse(RelayRotation) * (Pos(player) - firstVessel.Dock);
                NextFirstBeat(Beat.Station);
                FirstLightSay(
                    "SPINDLE RELAY",
                    "Clearance sealed. You may walk the deck before committing to Umbra."
                );
            }
        }
        else if (beat == Beat.Station)
        {
            FirstCutterCamera(dt);
            if (GameKeyDown(KeyCode.B) || PadDown(PilotInput.Button.L1))
            {
                f.cabinWatch = true;
                f.localFeet = FirstLightVessel.Helm + Vector3.back;
                f.yaw = 2;
                f.pitch = 4;
                EnterFirstLightInterior();
                SaveCampaign();
            }
            else if (FirstLightUse)
            {
                NextFirstBeat(Beat.Jump);
                FirstLightSay("IRI  /  BRIDGE", "Carrier acquired. You can still break the link.");
            }
        }
        else if (beat == Beat.Jump)
        {
            FirstCutterCamera(dt);
            if (FirstLightUse && f.beatTime > .3f)
                NextFirstBeat(Beat.Station);
            else if (f.beatTime >= passageConfig.jumpSeconds)
            {
                EnterUmbraOrbit(true);
                voyager.umbraSurvey = false;
                HideLegacyHull();
                NextFirstBeat(Beat.Receiver);
                PlaceFirstVessel();
                firstSound.Hydrophone(
                    cam.transform.position,
                    preferences.effects,
                    FirstLightSettings.ClockRatio(15.5f)
                );
                FirstLightSay(
                    "MARA  /  ENGINEERING",
                    "That's the pier's carrier. Let the receiver compare the two clocks."
                );
            }
        }
        else if (beat == Beat.Receiver)
        {
            FirstCutterCamera(dt);
            firstSound.MoveReceiver(cam.transform.position);
            float r = (Pos(player) - FirstObjective()).magnitude / ports[3].radius;
            bool lockable =
                r >= 6 && r < 39 && Vector3.Angle(ShipForward, FirstObjective() - at) < 24;
            f.exposure = Mathf.Clamp(
                f.exposure + (lockable ? dt * FirstLightSettings.ClockRatio(r) : -dt * .45f),
                0,
                passageConfig.listeningSeconds
            );
            if (FirstLightUse && (r < 8 || r >= 39))
            {
                EnterUmbraOrbit(true);
                voyager.umbraSurvey = false;
                SaveCampaign();
            }
            else if (f.exposure >= passageConfig.listeningSeconds)
            {
                NextFirstBeat(Beat.Choice);
                FirstLightSay(
                    "UNKNOWN  /  NINE MINUTES AHEAD",
                    "Senn, lift the red awning. The second wave reaches the café at six twenty-one."
                );
            }
        }
        else if (beat == Beat.Choice)
        {
            FirstCutterCamera(dt);
            if (FirstLightUse)
                FinishFirstLight(1);
            else if (GameKeyDown(KeyCode.B) || PadDown(PilotInput.Button.L1))
                FinishFirstLight(2);
        }
    }

    void FirstCutterCamera(float dt)
    {
        // A wider ship needs a longer boom than the original six-wheel lander.
        var direction =
            Passage.beat == Beat.Station || Passage.beat == Beat.Jump
                ? RelayRotation * Vector3.forward
                : ShipForward;
        var up = Passage.beat == Beat.Launch ? DawnportLayout.Up : ShipUp;
        Vector3 look = Pos(player) + direction * 12;
        Vector3 eye = Pos(player) - direction * 24 + up * 7;
        if (Passage.beat == Beat.Receiver || Passage.beat == Beat.Choice)
        {
            eye += (shipRotation * Vector3.right) * 5 + ShipUp * 1.8f;
            look = Pos(player) + ShipForward * 190;
        }
        if (Passage.beat == Beat.Station || Passage.beat == Beat.Jump)
        {
            eye += RelayRotation * new Vector3(15, 2, 1);
            look = firstVessel.Dock + RelayRotation * Vector3.forward * 12;
        }
        if (Passage.watchPlanet && Passage.beat == Beat.Approach)
        {
            Vector3 center = ports[0].global - OriginGlobal;
            Vector3 radial = (Pos(player) - center).normalized;
            eye = Pos(player) + radial * 27 + (RelayRotation * Vector3.right) * 6;
            look = center;
            up = RelayRotation * Vector3.forward;
            cam.fieldOfView = 76;
        }
        else
            cam.fieldOfView = preferences.fieldOfView;
        cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(look - eye, up));
    }

    void PresentOwnedCutter(float delta)
    {
        bool flying =
            !Passage.hangared
            && !GroundActive
            && !RoverDeployed
            && !RallyActive
            && !StormbreakActive
            && !inTidal;
        if (!flying)
        {
            RevealLegacyHull();
            if (firstVessel != null)
                firstVessel.Place(Pos(player), shipRotation, false, false, false);
            return;
        }
        if (firstVessel == null)
            firstVessel = new FirstLightVessel(quality);
        HideLegacyHull();
        firstVessel.Place(Pos(player), shipRotation, true, false, false);
        firstVessel.SetThrust(throttle);
        firstVessel.Tick(Mathf.Clamp(delta, 0, .1f), simSeconds, cam.transform.position);
        if (!orbit && !civilFilmCamera)
            cam.transform.SetPositionAndRotation(
                Pos(player) - ShipForward * 23 + ShipUp * 6,
                Quaternion.LookRotation(ShipForward - ShipUp * .105f, ShipUp)
            );
    }

    void FinishFirstLight(int disposition)
    {
        if (Passage.beat != Beat.Choice || disposition < 1 || disposition > 2)
            return;
        Passage.disposition = disposition;
        civilization.science = Mathf.Min(
            1000000,
            civilization.science + (disposition == 1 ? 24 : 36)
        );
        if (disposition == 1 && civilization.factions.Count > 0)
            civilization.factions[0].relation = Mathf.Min(
                100,
                civilization.factions[0].relation + 8
            );
        NextFirstBeat(Beat.Complete);
        ClearFirstLight();
        returnOffer = true;
        Speak(Passage.PublicBand ? "publicCall" : "privateCall");
        Controls.SuppressUntilNeutral();
        voyagerAudio?.Cue("success", Pos(player));
        Toast(
            disposition == 1
                ? "The quay heard the warning. Harbor services discounted. +24 science."
                : "Mara sealed the recording for independent analysis. +36 science."
        );
    }
}
