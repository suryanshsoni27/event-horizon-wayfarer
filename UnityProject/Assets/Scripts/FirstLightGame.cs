using UnityEngine;
using Beat = FirstLightBeat;
using Spot = FirstLightQuay.Spot;

public sealed partial class DefenseGame
{
    FirstLightCampaign Passage => voyager?.firstLight;
    bool FirstLightActive => Passage != null && Passage.Active;
    bool FirstLightHere => FirstLightActive && (Passage.Returning || Passage.beat <= Beat.Launch);
    bool FirstLightQuayAvailable =>
        FirstLightHere
        || Passage?.beat == Beat.Complete
        || (GlassSession && Passage?.beat == Beat.Unstarted);
    bool InSaltglass => FirstLightActive && Passage.beat <= Beat.LiftLobby;
    bool FirstLightSheltered =>
        FirstLightActive
        && (
            (Passage.beat <= Beat.Descend && Passage.localFeet.z <= 5.65f)
            || Passage.OnDeck
            || Passage.OnTram
            || (
                Passage.AtGlassworks
                && Mathf.Abs(Passage.localFeet.x + 132) < 12.60f
                && Passage.localFeet.z < -30.1f
            )
            || (
                Passage.InQuay
                && Passage.localFeet.x > 15.9f
                && Passage.localFeet.x < 23.6f
                && Passage.localFeet.z > 6.8f
                && Passage.localFeet.z < 16.5f
            )
            || (
                Passage.InQuay
                && Passage.localFeet.z < -38.8f
                && Mathf.Abs(Passage.localFeet.x + 1.5f) < 4
            )
        );
    float firstWeatherOverride = -1;
    float FirstLightFront =>
        firstWeatherOverride >= 0 ? firstWeatherOverride
        : Passage.Returning ? (Passage.PublicBand ? .125f : .37f)
        : Passage.beat < Beat.Cafe ? Mathf.Lerp(.035f, .98f, Passage.squallWeight)
        : Mathf.Lerp(
            .035f,
            .91f,
            Mathf.SmoothStep(0, 1, Mathf.Clamp01((Passage.elapsed - Passage.weatherStart) / 42))
        );
    FirstLightQuay firstQuay;
    FirstLightSound firstSound;
    FirstLightVessel firstVessel;
    FirstLightSettings passageConfig;
    FirstLightLighting firstSun;
    Vector3 walkVelocity,
        previousWalkForward;
    float firstAutosave,
        curtainOpen,
        firstRadioSeconds;
    string firstRadioFrom,
        firstRadioLine;
    bool newInteriorCamera;
    Renderer[] displacedHull;
    bool[] previousHullVisibility;
    static readonly Vector2 berthRoad = new Vector2(7, 116);

    void ClearFirstLight()
    {
        sennCameraLive = false;
        StopLanternVisit();
        RevealLegacyHull();
        VoyagerVfx.Current?.ClearFirstLightDownwash();
        firstSound?.Dispose();
        firstSound = null;
        firstVessel?.Dispose();
        firstVessel = null;
        dawnport?.Civic.Attach(null);
        firstQuay?.Dispose();
        firstQuay = null;
        firstSun?.Dispose();
        firstSun = null;
        walkVelocity = previousWalkForward = Vector3.zero;
        firstWeatherOverride = -1;
        firstRadioSeconds = firstAutosave = 0;
        newInteriorCamera = true;
    }

    bool FirstLightOperationsBusy()
    {
        if (returnOffer)
        {
            returnOffer = false;
            dialogue?.Stop();
        }
        if (!FirstLightActive)
            return false;
        Toast("First Light is underway. Leave the story from Pause to take another departure.");
        return true;
    }

    void FirstLightMenu()
    {
        if (LeaveTramFromPause())
            return;
        if (Passage?.Returning == true)
        {
            LeaveLanternSteps();
            return;
        }
        if (!FirstLightActive)
        {
            if (Passage?.beat == Beat.Complete)
            {
                Passage.hangared = !Passage.hangared;
                if (Passage.hangared)
                {
                    RevealLegacyHull();
                    firstVessel?.Dispose();
                    firstVessel = null;
                }
                SaveCampaign();
                CloseVoyager();
                Toast(
                    Passage.hangared
                        ? "Original lander selected. Cutter stored at Spindle."
                        : "Survey cutter selected for flight."
                );

                return;
            }
            if (RallyActive || StormbreakActive)
            {
                Toast("Finish the active event before returning to Saltglass.");
                return;
            }
            BeginFirstLight();
            return;
        }
        bool indoors = Passage.InQuay || Passage.OnDeck;
        if (indoors)
            expedition.ResetCrew();
        voyager.firstLight = null;
        ClearFirstLight();
        if (indoors)
            SetDawnportArrival();
        CloseVoyager();
        SaveCampaign();
        Toast("Open flight. First Light can be started again from Pause.");
    }

#if UNITY_EDITOR
    bool firstLightPreview;

    public void PreviewFirstLight(int entry)
    {
        if (voyager == null)
            return;
        firstLightPreview = true;
        if (!campaignStarted)
            NewCampaign(slotSelection);
        BeginFirstLight();
        if (entry >= 1)
        {
            Passage.blinds = true;
            Passage.lift = 1;
            Passage.Advance(Beat.Cafe);
            Passage.localFeet = firstQuay.Local(firstQuay.World(Spot.Cafe));
            RestoreFirstLight();
        }
        if (entry >= 2)
        {
            StartFirstDeck();
            if (entry >= 3)
                LaunchFirstCutter();
        }
        SaveCampaign();
    }

    public void PreviewFirstLightWeather(float value)
    {
        firstWeatherOverride = value;
    }

    public string FirstLightDevelopmentStats() =>
        FirstLightActive
            ? $"{Passage.beat}   ·   {Passage.LocalMinutes:0} local minutes   ·   frame {Time.unscaledDeltaTime * 1000:0.0} ms"
            : "Story inactive";
#endif

    void BeginFirstLight()
    {
        if (ports == null || ports.Count < 4)
            return;
        // Move the reference frame before locating the terrain, including when joining from a remote slot.
        if (!StageRescueFlight())
            return;
        ClearFirstLight();
        ClearDawnport();
        voyager.firstLight = new FirstLightCampaign
        {
            beat = Beat.Wake,
            yaw = 22,
            pitch = 6,
            guided = true,
        };
        StartFirstLightAssets();
        var home = expedition.planets.Find(p => p.key == "HOME");
        if (home == null)
            return;
        dawnport = new Dawnport(home, Passage.civic);
        AttachFirstLightQuay();
        Vector3 street = firstQuay.World(Spot.Street);
        ParkFirstLightRover(home, street);
        Passage.localFeet = firstQuay.Local(firstQuay.World(Spot.Wake));
        curtainOpen = .4f;
        firstQuay.Tick(0, curtainOpen, 0, 1, FirstLightFront);
        chapterBanner = toastTime = 0;
        CloseVoyager();
        EnterFirstLightInterior();
        FocusFirstLightInterior(0);
        FirstLightSay(
            "IRI  /  FLIGHT DECK",
            "The tide gauge called your apartment again. This time it left a receipt."
        );
        SaveCampaign();
    }

    void StartFirstLightAssets()
    {
        if (!passageConfig)
            passageConfig = Resources.Load<FirstLightSettings>("FirstLightRoute");
        if (firstVessel == null)
            firstVessel = new FirstLightVessel(quality);
        if (firstSound == null)
            firstSound = new FirstLightSound();
    }

    void AttachFirstLightQuay()
    {
        if (!FirstLightQuayAvailable || dawnport == null)
            return;
        if (firstQuay == null || !firstQuay.Root)
            firstQuay = new FirstLightQuay(dawnport.Planet);
        dawnport.Civic.Attach(firstQuay);
        AttachLanternWard();
        if (GlassSession && Passage?.beat == Beat.Unstarted)
            return;
        if (firstSun == null)
            firstSun = new FirstLightLighting();
    }

    void ParkFirstLightRover(PlanetExpedition.Planet home, Vector3 street)
    {
        var up = (street - home.body.P).normalized;
        Vector3 position = FirstLightQuay.SampleQuayRoad(home, street, out var roadBed, out _)
            ? roadBed + up * .95f
            : street + up * (.94f - expedition.Alt(street));
        player = Make(position, Vector3.zero);
        var road = dawnport.World(berthRoad) - Pos(player);
        shipRotation = desiredRotation = Quaternion.LookRotation(
            PlanetExpedition.SurfaceTangent(up, road),
            up
        );
        rocket.SetPositionAndRotation(Pos(player), shipRotation);
        wheelsRequested = true;
        wheelDeployment = 1;
        roverBrake = true;
        expedition.Status(player);
        RoverPose(0);
        PlaceFirstVessel();
    }

    void RestoreFirstLight()
    {
        if (!FirstLightActive)
            return;
        Passage.civic ??= new FirstLightCivicState();
        StartFirstLightAssets();
        if (FirstLightHere)
            DawnportTick(0, false);
        AttachFirstLightQuay();
        if (Passage.InQuay && firstQuay != null)
        {
            curtainOpen = Passage.blinds ? 1 : .4f;
            float door =
                Passage.beat != Beat.Descend
                    ? 1
                    : Mathf.Clamp01(
                        Mathf.Max(
                            1 - Passage.beatTime,
                            Passage.beatTime - passageConfig.liftSeconds - 1.1f
                        )
                    );
            firstQuay.SenseBalcony(Passage.localFeet, 0);
            firstQuay.Tick(0, curtainOpen, Passage.lift, door, FirstLightFront);
        }
        PlaceFirstVessel();
        if (Passage.InQuay || Passage.OnDeck)
        {
            EnterFirstLightInterior();
            FocusFirstLightInterior(0);
        }
        if (Passage.Returning)
        {
            UpdateLanternWard(0, FirstFeet, FirstLightFront);
            if (Passage.atPanel)
                FocusReturnPanel();
        }
        else if (Passage.beat >= Beat.Launch)
            HideLegacyHull();
    }

    void FirstLightSay(string speaker, string sentence)
    {
        firstRadioFrom = speaker;
        firstRadioLine = sentence;
        firstRadioSeconds = 8;
        voyagerAudio?.Cue("timing", cam.transform.position);
    }

    void NextFirstBeat(Beat next)
    {
        Passage.Advance(next);
        if (next == Beat.Cafe)
            Passage.weatherStart = Passage.elapsed;
        SaveCampaign();
    }

    void EnterFirstLightInterior()
    {
        sennCameraLive = false;
        walkVelocity = previousWalkForward = Vector3.zero;
        newInteriorCamera = true;
        cam.cullingMask |= 1 << 29;
        expedition.Crew.gameObject.SetActive(true);
        foreach (var buddy in expedition.Companions)
            buddy.gameObject.SetActive(false);
        expedition.Motion?.ResetPose();
        if (expedition.Motion?.Performance?.Weapon != null)
            expedition.Motion.Performance.Weapon.gameObject.SetActive(false);
        Controls.SuppressUntilNeutral();
    }

    void LeaveFirstLightInterior()
    {
        expedition.ResetCrew();
        if (expedition.Motion?.Performance?.Weapon != null)
            expedition.Motion.Performance.Weapon.gameObject.SetActive(true);
        walkVelocity = Vector3.zero;
        Controls.SuppressUntilNeutral();
    }

    bool FirstLightUse => GameKeyDown(KeyCode.E) || PadDown(PilotInput.Button.R1);

    bool FirstLightInteriorTick(float delta, bool consumeAction = true)
    {
        if (returnOffer && Passage?.beat == Beat.Complete && !Passage.Returning)
            return ReturnInvitationTick(delta);
        if (!FirstLightActive || !Passage.InQuay && !Passage.OnDeck)
            return false;
        if (paused || VoyagerMenuOpen || civilOpen || chartOpen || upgradeOpen)
            return true;
        float dt = Mathf.Clamp(delta, 0, .1f);
        Beat beat = Passage.beat;
        Passage.elapsed += dt;
        float previousBeatTime = Passage.beatTime;
        Passage.beatTime += dt;
        firstRadioSeconds -= dt;
        simSeconds += dt;
        if (Passage.Returning)
            Passage.shoreSeconds += dt;
        UpdateVoice(dt);
        if (firstQuay != null && Passage.InQuay)
        {
            if (InSaltglass && (GameKeyDown(KeyCode.F3) || PadDown(PilotInput.Button.Down)))
                Passage.squall = !Passage.squall;
            Passage.squallWeight = Mathf.MoveTowards(
                Passage.squallWeight,
                InSaltglass && Passage.squall ? 1 : 0,
                dt * .26f
            );
            if (beat == Beat.MotorPool && previousBeatTime < FirstLightCivic.ExchangeLength)
            {
                var counter = firstQuay.World(Spot.Counter, 1.15f);
                firstSound.Recorder(
                    previousBeatTime,
                    Passage.beatTime,
                    counter,
                    preferences.effects
                );
            }
            if (beat == Beat.Descend)
            {
                Passage.lift = Mathf.Clamp01((Passage.beatTime - 1.1f) / passageConfig.liftSeconds);
                if (Passage.beatTime >= passageConfig.liftSeconds + 2.1f)
                {
                    NextFirstBeat(Beat.Cafe);
                    FirstLightSay(
                        "DAWNPORT CONTROL",
                        "Rain over the outer breakwater. Passenger berths close in twenty."
                    );
                }
            }
            curtainOpen = Mathf.MoveTowards(curtainOpen, Passage.blinds ? 1 : .4f, dt * .42f);
            float doors =
                beat != Beat.Descend
                    ? 1
                    : Mathf.Max(
                        1 - Passage.beatTime,
                        (Passage.beatTime - passageConfig.liftSeconds - 1.1f)
                    );
            firstQuay.SenseBalcony(Passage.localFeet, dt);
            firstQuay.Tick(dt, curtainOpen, Passage.lift, Mathf.Clamp01(doors), FirstLightFront);
        }
        if (Passage.cabinWatch)
        {
            Vector3 berth = RelayOrigin + RelayRotation * Passage.dockOffset;
            player = Make(
                berth,
                DawnportLayout.Right * (.825f * Mathf.Cos(Passage.elapsed * .025f))
            );
            rocket.SetPositionAndRotation(berth, shipRotation);
        }
        PlaceFirstVessel();
        bool usingPanel = Passage.atPanel;
        if (usingPanel)
            ReturnPanelTick(dt);
        else
            FocusFirstLightInterior(dt);
        if (
            Passage.beat == Beat.Bridge
            && !Passage.checkedCoil
            && Vector3.Distance(FirstFeet, firstVessel.World(FirstLightVessel.Engineering)) < 2.1f
        )
        {
            Passage.checkedCoil = true;
            FirstLightSay(
                "MARA  /  ENGINEERING",
                "Listen to that coil. Three beats, then a rest. The hydrophone heard the same rhythm."
            );
        }
        if (consumeAction && !usingPanel && FirstLightUse)
            InteriorFirstAction();
        if (!FirstLightActive || !Passage.InQuay && !Passage.OnDeck)
            return true;
        Vector3 eye = cam.transform.position;
        if (Passage.InQuay)
            UpdateLanternWard(dt, FirstFeet, FirstLightFront);
        dawnport?.Tick(
            dt,
            eye,
            walkVelocity,
            false,
            quality,
            FirstLightHere ? FirstLightFront : 0,
            Passage.LocalMinutes
        );
        firstVessel?.Tick(dt, Passage.elapsed, eye);
        if (firstSun != null)
            firstSun.Motion = preferences.motion;
        firstSun?.Tick(Passage.LocalMinutes, FirstLightFront);
        StepFlightPresentation(dt);
        voyagerAudio?.Tick(
            dt,
            true,
            true,
            Passage.sprint,
            walkVelocity.magnitude,
            false,
            0,
            0,
            0,
            false,
            eye,
            Passage.InQuay ? .35f : 0
        );
        voyager.TickEconomy(dt, civilization);
        firstAutosave += dt;
        if (firstAutosave >= 18)
        {
            firstAutosave = 0;
            SaveCampaign();
        }
        return true;
    }

    void InteriorFirstAction()
    {
        if (UseTram())
            return;
        if (Passage.Returning)
        {
            ReturnInteraction();
            return;
        }
        var beat = Passage.beat;
        float range = Vector3.Distance(FirstFeet, FirstObjective());
        if (beat == Beat.Wake && range > 2.05f && !Passage.blinds)
        {
            Passage.blinds = true;
            FirstLightSay(
                "SALTGLASS HOUSE",
                "Shutters open. Tide service has left a dispatch on your table."
            );
            return;
        }
        if (range > (beat == Beat.MotorPool ? 4.2f : 2.3f))
        {
            if (Passage.InQuay)
                TryLanternChat();
            return;
        }
        switch (beat)
        {
            case Beat.Wake:
                Passage.blinds = true;
                NextFirstBeat(Beat.LiftLobby);
                FirstLightSay(
                    "DEPARTURES  /  PAPER TICKET",
                    "One recording. Origin unknown. Signed by someone using tomorrow's date."
                );
                break;
            case Beat.LiftLobby:
                Passage.localFeet = firstQuay.Local(firstQuay.World(Spot.Lift));
                walkVelocity = Vector3.zero;
                NextFirstBeat(Beat.Descend);
                firstSound.Lift(FirstFeet, preferences.effects);
                voyagerAudio?.Cue("success", FirstFeet);
                break;
            case Beat.Cafe:
                sennCameraLive = true;
                NextFirstBeat(Beat.MotorPool);
                Speak("opening");
                FirstLightSay(
                    "SENN  /  COUNTER SERVICE",
                    "We put a microphone under the old pier. Listen to what came back before the first ferry."
                );
                break;
            case Beat.MotorPool:
                LeaveFirstLightInterior();
                NextFirstBeat(Beat.Waterfront);
                roverBrake = false;
                RoverPose(0);
                cam.transform.SetPositionAndRotation(
                    Pos(player) - ShipForward * 10 + ShipUp * 3,
                    shipRotation
                );
                FirstLightSay(
                    "MARA  /  TIDE SERVICE",
                    "Bring my recorder to the silver cutter by the landing circle. I'll keep the aft ramp open."
                );
                break;
            case Beat.Bridge:
                LaunchFirstCutter();
                break;
            case Beat.Station:
                Passage.cabinWatch = false;
                LeaveFirstLightInterior();
                SaveCampaign();
                break;
        }
    }

    Vector3 FirstFeet =>
        Passage.InQuay ? firstQuay.World(Passage.localFeet) : firstVessel.World(Passage.localFeet);

    void FocusFirstLightInterior(float dt)
    {
        if (Passage.InQuay && FocusTram(dt))
            return;
        bool house = Passage.InQuay;
        Transform frame = house ? firstQuay.Root : firstVessel.DeckFrame;
        if (!frame)
            return;
        float dx = !automatedPlayback ? Input.GetAxisRaw("Mouse X") * MouseLookX * 1.9f : 0;
        float dy = !automatedPlayback ? Input.GetAxisRaw("Mouse Y") * MouseLookY * 1.9f : 0;
        Passage.yaw = Mathf.DeltaAngle(
            0,
            Passage.yaw
                + dx
                + (
                    Controls.Look.x * 103
                    + (KeyHeld(KeyCode.RightArrow) ? 68 : 0)
                    - (KeyHeld(KeyCode.LeftArrow) ? 68 : 0)
                ) * dt
        );
        Passage.pitch = Mathf.Clamp(Passage.pitch - dy - Controls.Look.y * 70 * dt, -46, 63);
        var aim = Quaternion.Euler(0, Passage.yaw, 0);
        Vector2 axes =
            Controls.Move
            + new Vector2(
                (KeyHeld(KeyCode.D) ? 1 : 0) - (KeyHeld(KeyCode.A) ? 1 : 0),
                (KeyHeld(KeyCode.W) ? 1 : 0) - (KeyHeld(KeyCode.S) ? 1 : 0)
            );
        axes = Vector2.ClampMagnitude(axes, 1);
        if (PadDown(PilotInput.Button.L3) || GameKeyDown(KeyCode.CapsLock))
            Passage.sprint = !Passage.sprint;
        bool run = Passage.sprint || KeyHeld(KeyCode.LeftShift) || KeyHeld(KeyCode.RightShift);
        Vector3 wish =
            aim
            * new Vector3(axes.x, 0, axes.y)
            * (run ? passageConfig.sprintSpeed : passageConfig.walkSpeed);
        // Use the regular locomotion and collision path for the short step to the counter.
        // Either stick cancels the exchange and returns direct control on this frame.
        bool meetCell =
            ReceivingCell
            && axes.sqrMagnitude < .01f
            && Controls.Look.sqrMagnitude < .01f
            && Mathf.Abs(dx) + Mathf.Abs(dy) < .11f;
        if (meetCell)
        {
            var toMark = firstQuay.LanternDesk - Vector3.forward * .201f - Passage.localFeet;
            toMark.y = 0;
            wish = Vector3.ClampMagnitude(toMark * 6.5f, 1.82f);
        }
        walkVelocity = Vector3.MoveTowards(
            walkVelocity,
            wish,
            dt * (wish.sqrMagnitude > .01f ? 16 : 23)
        );
        Vector3 old = Passage.localFeet;
        if (Passage.beat == Beat.Descend)
            Passage.localFeet = firstQuay.Local(firstQuay.World(Spot.Lift));
        else if (house)
        {
            Vector3 a = firstQuay.World(old),
                b = firstQuay.World(old + walkVelocity * dt);
            Vector3 chest = frame.up * .8f;
            firstQuay.Constrain(a + chest, b + chest, .29f, out var corrected);
            if (Passage.beat >= Beat.Cafe && dawnport?.Civic != null)
                corrected = dawnport.Civic.ClearCart(corrected, .29f);
            corrected -= chest;
            if (firstQuay.TryFloor(corrected, out var floor, out _))
                Passage.localFeet = firstQuay.Local(floor);
        }
        else
            Passage.localFeet = firstVessel.MoveDeck(old, walkVelocity * dt);
        Vector3 moved = Passage.localFeet - old;
        moved.y = 0;
        Vector3 velocity = dt > .0001f ? frame.TransformDirection(moved / dt) : Vector3.zero;
        Vector3 forward = frame.TransformDirection(aim * Vector3.forward);
        if (velocity.sqrMagnitude > .03f)
            previousWalkForward = velocity.normalized;
        if (previousWalkForward.sqrMagnitude < .1f)
            previousWalkForward = forward;
        Vector3 feet = FirstFeet;
        if (meetCell && dialogue.Clock > .55f)
            previousWalkForward = Vector3
                .Slerp(previousWalkForward, -firstQuay.Root.forward, 1 - Mathf.Exp(-dt * 15))
                .normalized;
        var actor = expedition.Crew;
        actor.gameObject.SetActive(true);
        actor.localScale = Vector3.one * 1.05f;
        actor.SetPositionAndRotation(
            feet + frame.up * .97f,
            Quaternion.Slerp(
                actor.rotation,
                Quaternion.LookRotation(-previousWalkForward, frame.up),
                newInteriorCamera ? 1 : 1 - Mathf.Exp(-dt * 16)
            )
        );
        expedition.Motion.Performance.Pose(
            dt,
            velocity,
            run,
            true,
            false,
            false,
            feet + forward * 4
        );
        if (Passage.Returning)
            PresentReturnCargo(dt, feet, frame.up, previousWalkForward);
        var cameraRotation = frame.rotation * Quaternion.Euler(Passage.pitch, Passage.yaw, 0);
        var pivot = feet + frame.up * 1.58f;
        var shoulder = pivot + frame.TransformDirection(aim * Vector3.right) * .33f;
        var back =
            shoulder - cameraRotation * Vector3.forward * (house ? 2.85f : 1.85f) + frame.up * .22f;
        if (house)
            firstQuay.Constrain(pivot, back, .15f, out back);
        else
        {
            var localEye = firstVessel.Local(pivot);
            var localTarget = firstVessel.Local(back);
            var safe = firstVessel.MoveDeck(localEye, localTarget - localEye);
            safe.y = Mathf.Clamp(localTarget.y, .35f, 2.55f);
            back = firstVessel.World(safe);
        }
        if (Passage.Returning && FrameLanternExchange(feet, axes, Mathf.Abs(dx) + Mathf.Abs(dy)))
            return;
        if (
            !Passage.Returning
            && FrameSennCounter(house, feet, axes, Mathf.Abs(dx) + Mathf.Abs(dy), dt)
        )
            return;
        float blend = newInteriorCamera ? 1 : 1 - Mathf.Exp(-dt * 17);
        cam.transform.SetPositionAndRotation(
            Vector3.Lerp(cam.transform.position, back, blend),
            cameraRotation
        );
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, house ? 61 : 67, blend);
        newInteriorCamera = false;
    }
}
