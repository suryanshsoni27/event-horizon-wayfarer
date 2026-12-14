using System.IO;
using UnityEngine;
using B = PilotInput.Button;
using L = SunwardRun.Leg;

public sealed partial class DefenseGame
{
    SunwardWorld express;
    SunwardRun RunArc => voyager?.sunward;
    bool Sunward => RunArc?.active == true;
    bool SunwardPiloting => Sunward && RunArc.leg != L.FlightDeck;
    bool SunwardLow => Sunward && RunArc.leg <= L.Burn;
    string SunwardPath =>
        Path.Combine(Path.GetDirectoryName(CampaignPath(1)), "wayfarer-sunward-v1.json");
    internal bool SuitRendezvous => Sunward && RunArc.leg == L.FlightDeck && RunArc.guide;
    bool arcCut;
    float arcLook,
        arcPitch,
        arcBank,
        arcZoom;
    Vector3 ArcPlanet => ports[0].global - OriginGlobal;

    Vector3 ArcSite(float east, float north, float altitude) =>
        ArcPlanet
        + DawnportLayout.Direction(ports[0].radius, new Vector2(east, north))
            * (ports[0].radius + altitude);

    Vector3 FlightDeck => ArcSite(-244, 464, 37);
    Vector3 Pad => ArcSite(-1255, 323, 11);

    Quaternion SiteRotation(Vector3 site)
    {
        Vector3 up = (site - ArcPlanet).normalized;
        return Quaternion.LookRotation(
            PlanetExpedition.SurfaceTangent(up, -DawnportLayout.Right),
            up
        );
    }

    internal Vector3 FlightDeckApproach =>
        FlightDeck + SiteRotation(FlightDeck) * new Vector3(0, 4.5f, -7);

    internal Vector3 SuitBearing(Vector3 position)
    {
        // Follow the clear span until past the towers at the bridge entrance.
        if (causeway == null)
            return FlightDeckApproach;
        var chart = DawnportLayout.Coordinates(causeway.Planet, position - ArcPlanet);
        if (chart.x > -152 && chart.x < 130 && Mathf.Abs(chart.y - 445) < 70)
            return ArcSite(-178, 447, 43);
        return FlightDeckApproach;
    }

    Vector3 JetTarget =>
        RunArc.passage switch
        {
            0 => ArcSite(-422, 466, 64),
            1 => ArcSite(-575, 468, 191),
            2 => ArcSite(-908, 454, 214),
            _ => Pad + SiteRotation(Pad) * new Vector3(0, 19, -28),
        };
    Vector3 FlightMark =>
        RunArc.gates < 3
            ? RelayOrigin + RelayRotation * FirstLightVesselRelay.GateOffsets[RunArc.gates]
            : RelayOrigin;
    Vector3 RelayEntry => RelayOrigin + RelayRotation * new Vector3(0, 0, -571);
    bool ArcAdvance => FirstLightUse;
    float ArcGas => GameKey(KeyCode.W) ? 1 : Controls.R2;
    float ArcStop => GameKey(KeyCode.S) || GameKey(KeyCode.Space) ? 1 : Controls.L2;
    Vector2 ArcTrim =>
        Vector2.ClampMagnitude(
            Controls.Move
                + new Vector2(
                    (GameKey(KeyCode.D) ? 1 : 0) - (GameKey(KeyCode.A) ? 1 : 0),
                    (GameKey(KeyCode.UpArrow) ? 1 : 0) - (GameKey(KeyCode.DownArrow) ? 1 : 0)
                ),
            1
        );

    void StartSunward()
    {
        var save = CampaignFiles.Read<CampaignCheckpoint>(
            SunwardPath,
            x => x.Validate() && x.campaign.sunward?.active == true
        );
        if (save != null && LoadCampaign(save.campaign.slot, true, true, true))
            return;
        suitClean = false;
        StageBridge(true);
    }

    void ClearSunward()
    {
        express?.Dispose();
        express = null;
        arcLook = arcPitch = arcBank = arcZoom = 0;
        arcCut = false;
        suitClean = false;
    }

    void RestoreSunward()
    {
        express ??= new SunwardWorld(quality);
        voyagerAudio?.PrepareSunward();
        chapterBanner = toastTime = 0;
        cruising = cruiseBraking = landingAssist = orbit = false;
        arcCut = true;
        TickViaduct(0);
        if (SunwardPiloting)
        {
            HideLegacyHull();
            foreach (var a in agents)
            {
                a.root.gameObject.SetActive(false);
                a.trail.enabled = false;
            }
            CameraTick(shipRotation, 0);
        }
        else
            expedition.FootCamera(1);
        PresentSunward(0);
    }

    void ArcNext(L leg)
    {
        RunArc.Advance(leg);
        arcCut = true;
        arcLook = arcPitch = arcBank = arcZoom = 0;
        string sound = leg switch
        {
            L.Jet => "petrel",
            L.Pad or L.Link => "collar",
            L.Burn => "aurora",
            L.Orbit or L.Suit => "unjoint",
            _ => "receiver",
        };
        voyagerAudio?.Cue(sound, Pos(player));
        SaveCampaign();
    }

    void SunwardOnFoot(float delta)
    {
        if (!GroundActive || RunArc.leg != L.FlightDeck || paused || outcome != "")
            return;
        RunArc.seconds += Mathf.Min(delta, 0.1f);
        RunArc.age += Mathf.Min(delta, 0.1f);
        if (ArcAdvance)
            TryBoardSunward();
        if (expedition.Landing || !expedition.Jets)
            RunArc.guide = false;
        PresentSunward(delta);
    }

    void TryBoardSunward()
    {
        if (!Sunward || !GroundActive || RunArc.leg != L.FlightDeck)
            return;
        if (Vector3.Distance(FlightDeckApproach, expedition.Focus) > 14)
        {
            if (expedition.Jets)
                RunArc.guide = !RunArc.guide;
            return;
        }
        var rot = SiteRotation(FlightDeck);
        expedition.ResetCrew();
        expedition.Equip(FieldKit.Astronaut);
        surface?.Sync();
        ResetRover();
        player = Make(FlightDeck + rot * Vector3.up * 1.68f, Vector3.zero);
        shipRotation = desiredRotation = rot;
        rocket.SetPositionAndRotation(Pos(player), rot);
        HideLegacyHull();
        foreach (var a in agents)
        {
            a.root.gameObject.SetActive(false);
            a.trail.enabled = false;
        }
        throttle = 0;
        Controls.SuppressUntilNeutral();
        ArcNext(L.Jet);
        CameraTick(rot, 0);
    }

    // Dedicated controls only while the pilot is in the Petrel or on the tether.
    // Uses the same player state, native step, floating origin, stream and camera
    // as free flight. Surface movement and all menus stay on their normal paths.
    bool SunwardVehicleTick(float delta)
    {
        if (!SunwardPiloting || !campaignStarted || inTidal || outcome != "")
            return false;
        if (paused || VoyagerMenuOpen || chartOpen || civilOpen || upgradeOpen)
            return true;
        var f = RunArc;
        float dt = Mathf.Clamp(delta, 0, 0.1f);
        if (PadDown(B.R3) || GameKeyDown(KeyCode.V))
            suitClean = !suitClean;
        if ((GameKeyDown(KeyCode.F3) || PadDown(B.Down)) && f.leg == L.Relay)
            f.guide = !f.guide;
        Vector2 look = Controls.Look;
        if (!automatedPlayback)
        {
            look.x += Input.GetAxisRaw("Mouse X") * 0.43f * MouseLookX;
            look.y += Input.GetAxisRaw("Mouse Y") * 0.43f * MouseLookY;
        }
        arcLook = Mathf.Clamp(arcLook + look.x * dt * 99, -160, 160);
        arcPitch = Mathf.Clamp(arcPitch + look.y * dt * 75, -39, 64);
        if (ArcAdvance)
        {
            if (f.leg == L.Pad)
            {
                var q = SiteRotation(Pad);
                player = Make(Pad + q * Vector3.up * 2, Vector3.zero);
                shipRotation = desiredRotation = q * Quaternion.Euler(-90, 0, 0);
                ArcNext(L.Burn);
            }
            else if (f.leg == L.Orbit)
                ArcNext(L.Relay);
            else if (f.leg == L.Link)
            {
                f.Advance(L.Exposure);
                EnterUmbraOrbit(true);
                voyagerAudio?.Cue("crossing", Pos(player));
                arcCut = true;
                arcLook = arcPitch = 0;
                HideLegacyHull();
            }
            else if (f.leg == L.Homecoming)
            {
                ClearSunward();
                StageBridge(true);
                return true;
            }
        }
        accumulator += dt;
        while (accumulator >= 0.01f)
        {
            accumulator -= 0.01f;
            simSeconds += 0.01f;
            f.seconds += 0.01f;
            f.age += 0.01f;
            ArcPhysics(f, 0.01f);
        }
        FloatingOrigin();
        rocket.SetPositionAndRotation(Pos(player), shipRotation);
        streamTimer -= dt;
        if (streamTimer <= 0)
        {
            Stream();
            streamTimer = 0.2f;
        }
        TickViaduct(dt);
        expedition.Status(player);
        space?.Tick(dt, true, Pos(player));
        PresentSunward(dt);
        CameraTick(shipRotation, dt);
        StepFlightPresentation(dt);
        VoyagerTick(dt);
        return true;
    }

    void PresentSunward(float dt)
    {
        if (express == null)
            return;
        var f = RunArc;
        express.Place(
            f,
            FlightDeck,
            SiteRotation(FlightDeck),
            Pad,
            SiteRotation(Pad),
            Pos(player),
            shipRotation,
            RelayOrigin,
            RelayRotation,
            throttle
        );
        if (f.leg == L.Suit)
        {
            cam.cullingMask |= 1 << 29;
            expedition.SpaceSuitPose(
                Pos(player) + RelayRotation * f.eva,
                RelayRotation,
                f.drift,
                f.contact,
                dt
            );
        }
    }

    void ArcPhysics(SunwardRun f, float dt)
    {
        Vector3 at = Pos(player),
            velocity = Vel(player);
        if (f.leg >= L.Exposure)
        {
            TrackUmbra(f, dt);
            return;
        }
        var up = (at - ArcPlanet).normalized;
        Vector3 goal;
        float cap;
        float gas = ArcGas,
            brake = ArcStop;
        Vector2 stick = ArcTrim;
        bool holding = f.leg == L.Pad || f.leg == L.Orbit || f.leg == L.Suit || f.leg == L.Link;
        var q = RelayRotation;
        if (f.leg == L.Jet)
        {
            goal = JetTarget;
            cap = (f.passage == 3 ? 78 : 106) * gas;
            if (f.passage == 0)
                cap *= Mathf.Clamp01(f.age * 0.89f);
            var dir = PlanetExpedition.SurfaceTangent(up, goal - at);
            float width = Mathf.Min(22, Vector3.Distance(at, goal) * 0.23f);
            goal += width * (Vector3.Cross(up, dir) * stick.x + up * stick.y);
        }
        else if (f.leg == L.Pad)
        {
            goal = Pad + SiteRotation(Pad) * Vector3.up * 2;
            cap = 0;
        }
        else if (f.leg == L.Burn)
        {
            if (
                f.age >= AuroraLaunchArt.SeparationTime
                && f.age - dt < AuroraLaunchArt.SeparationTime
            )
                voyagerAudio?.Cue("unjoint", at);
            var shaft = (Pad - ArcPlanet).normalized;
            float h = (at - ArcPlanet).magnitude - ports[0].radius;
            float bend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(450, 3100, h));
            goal = Vector3.Lerp(Pad + shaft * 6300, RelayEntry, bend);
            float trimScale = Mathf.Min(
                68,
                Mathf.Min(Vector3.Distance(at, goal) * 0.21f, Mathf.Max(0, h - 31) * 0.27f)
            );
            goal += trimScale * (DawnportLayout.Right * stick.x + DawnportLayout.Forward * stick.y);
            cap = (175 + gas * 350) * Mathf.SmoothStep(0.014f, 1, Mathf.Clamp01(f.age / 5));
            // Hold the terminal attitude while the last metres of position error
            // settle. Chasing a sub-metre residual can flip the entire launch stack.
            q =
                (goal - at).sqrMagnitude < 165 * 165
                    ? shipRotation
                    : Quaternion.LookRotation(
                        (goal - at).normalized,
                        -(SiteRotation(Pad) * Vector3.forward)
                    );
        }
        else
        {
            goal = f.leg == L.Orbit ? RelayEntry : FlightMark;
            cap = holding ? 5 : (f.gates == 3 ? 23 : 52) * gas;
            if (!holding)
                goal += q * new Vector3(stick.x * 19, stick.y * 19, 0);
        }
        if (f.leg != L.Burn)
            cap *= 1 - brake;
        else
            cap *= 1 - brake * 0.8f;
        float gap = Vector3.Distance(at, goal);
        float falloff =
            f.leg == L.Burn ? 270
            : f.leg == L.Jet ? 90
            : 52;
        // Reserve the distance travelled while the velocity controller responds.
        // The high-speed burn otherwise brakes past its stage release point.
        float lag = f.leg == L.Burn ? falloff / 5.1f : 0;
        float pace = Mathf.Min(
            cap,
            Mathf.Min(
                gap * (f.leg == L.Burn ? 1.9f : 2.5f),
                Mathf.Sqrt(2 * falloff * gap + lag * lag) - lag
            )
        );
        Vector3 aim = (goal - at).normalized;
        var desired = aim * pace;
        var error = Vector3.ClampMagnitude((desired - velocity) * 5.1f, falloff * 1.22f);
        var drag = velocity * Mathf.Min(1.8f, 0.025f * expedition.Density * velocity.magnitude);
        Step(ref player, (error + drag - Gravity(at)) / 0.9f, dt);
        float targetThrottle = holding
            ? 0.028f
            : Mathf.Clamp01(0.14f + pace / (f.leg == L.Burn ? 435 : 74));
        throttle = Mathf.MoveTowards(throttle, targetThrottle, dt * 2.2f);
        if (f.leg == L.Jet)
        {
            Vector3 facing = velocity.sqrMagnitude > 49 ? velocity.normalized : ShipForward;
            float curve = Vector3.Dot(Vector3.Cross(ShipForward, aim), up);
            arcBank = Mathf.Lerp(arcBank, Mathf.Clamp(-curve * 53 - stick.x * 19, -48, 48), dt * 4);
            q =
                Quaternion.LookRotation(facing, up)
                * Quaternion.AngleAxis(arcBank, Vector3.forward);
        }
        else if (f.leg == L.Pad)
            q = SiteRotation(Pad) * Quaternion.Euler(-90, 0, 0);
        else if (f.leg == L.Relay && gap > 9)
            q = Quaternion.LookRotation(aim, DawnportLayout.Up);
        desiredRotation = q;
        shipRotation = Quaternion.Slerp(shipRotation, q, 1 - Mathf.Exp(-5 * dt));

        switch (f.leg)
        {
            case L.Jet:
                if (f.passage < 3 && Vector3.Distance(Pos(player), JetTarget) < 25)
                    f.passage++;
                else if (
                    f.passage == 3
                    && Vector3.Distance(Pos(player), JetTarget) < 6
                    && Vel(player).magnitude < 18
                )
                {
                    var padFrame = SiteRotation(Pad);
                    player = Make(Pad + padFrame * Vector3.up * 2, Vector3.zero);
                    shipRotation = desiredRotation = padFrame * Quaternion.Euler(-90, 0, 0);
                    ArcNext(L.Pad);
                }
                break;
            case L.Burn:
                if (gap < 8 && velocity.magnitude < 20)
                {
                    f.release = shipRotation;
                    player = Make(at + shipRotation * new Vector3(0, 3.25f, 15), Vector3.zero);
                    ArcNext(L.Orbit);
                }
                break;
            case L.Relay:
                if (express.Contact(at, Pos(player), out var hit, out var normal))
                {
                    var v = Vel(player);
                    player = Make(
                        hit + normal * 0.2f,
                        v - normal * Mathf.Min(0, Vector3.Dot(v, normal))
                    );
                }
                if (f.gates < 3 && FirstLightSettings.SweptGate(at, Pos(player), FlightMark, 12.8f))
                {
                    f.gates++;
                    voyagerAudio?.Cue("timing", Pos(player));
                    SaveCampaign();
                }
                else if (
                    f.gates == 3
                    && Vector3.Distance(Pos(player), RelayOrigin) < 6
                    && Vel(player).magnitude < 11
                )
                {
                    f.eva = SunwardRun.Hatch + Vector3.forward * 0.8f;
                    ArcNext(L.Suit);
                }
                break;
            case L.Suit:
                WorkOutside(f, dt);
                break;
        }
    }
}
