using UnityEngine;

// The tram belongs to the original port. Its passengers never leave the rotating quay frame.
public sealed partial class DefenseGame
{
    float pressCloseup;

    bool TramNearby(Vector3 anchor, float reach = 2.07f) =>
        (Passage.localFeet - anchor).sqrMagnitude < reach * reach;

    bool UseTram()
    {
        var f = Passage;
        if (!f.InQuay || !f.CanUseLine)
            return false;
        if (f.OnTram)
            return true;
        bool works = f.AtGlassworks;
        if (TramNearby(works ? FirstLightQuay.WorksStop : FirstLightQuay.LanternStop))
        {
            dialogue?.Stop();
            firstRadioSeconds = storyFeedbackSeconds = 0;
            localView = conversationCamera = false;
            f.boardingFrom = works ? 0 : firstQuay.BoardingCarX;
            pressCloseup = 0;
            f.StartLineTrip();
            walkVelocity = Vector3.zero;
            newInteriorCamera = true;
            firstSound.Counter(FirstFeet, preferences.effects * .66f);
            FocusTram(0);
            SaveCampaign();
            return true;
        }
        if (!works)
            return false;
        if (TramNearby(FirstLightQuay.Annealer, 2.45f))
        {
            if (!f.HasLens && f.annealSeconds <= 0)
            {
                f.annealSeconds = .001f;
                pressCloseup = 6.72f;
                walkVelocity = Vector3.zero;
                firstSound.Counter(FirstFeet, preferences.effects * .6f);
                SaveCampaign();
            }
            else if (f.HasLens)
                DayaReply();
        }
        else if (TramNearby(firstQuay.DayaFeet, 2.45f))
            DayaReply();
        return true;
    }

    void DayaReply()
    {
        residents.SelectDaya();
        dialogue ??= new LanternDialogue();
        var f = Passage;
        string bank =
            f.disposition == 0 ? "street"
            : f.PublicBand ? (f.returnPhase < 3 ? "evacuate" : "reopen")
            : (f.returnPhase < 3 ? "static" : "reply");
        dialogue.Start(
            bank,
            preferences.effects,
            firstQuay.World(firstQuay.DayaFeet + Vector3.up * 1.55f),
            "Daya Pell"
        );
    }

    bool LeaveTramFromPause()
    {
        if (Passage == null || Passage.tramLeg == 0)
            return false;
        FinishLine(false);
        CloseVoyager();
        Toast("Returned to Lantern Steps. Your main journey continues.");
        return true;
    }

    void FinishLine(bool works)
    {
        var f = Passage;
        pressCloseup = 0;
        f.EndLineTrip(works);
        dialogue?.Stop();
        firstRadioSeconds = 0;
        walkVelocity = Vector3.zero;
        previousWalkForward = works ? -firstQuay.Root.forward : firstQuay.Root.right;
        newInteriorCamera = true;
        firstQuay.SetTram(f);
        expedition.Crew.gameObject.SetActive(true);
        Controls.SuppressUntilNeutral();
        FocusFirstLightInterior(0);
        SaveCampaign();
    }

    bool FocusTram(float dt)
    {
        var f = Passage;
        firstQuay.StationOptics(f.glassLenses);
        if (f.tramLeg == 0)
        {
            pressCloseup = 0;
            return false;
        }
        if (f.AtGlassworks)
        {
            f.glassShift = Mathf.Min(10, f.glassShift + dt);
            if (f.annealSeconds > 0)
            {
                f.annealSeconds += dt;
                if (f.annealSeconds >= 5)
                {
                    f.glassLenses |= 1 << f.disposition;
                    f.annealSeconds = 0;
                    firstSound.Counter(
                        firstQuay.World(FirstLightQuay.Annealer),
                        preferences.effects * .36f
                    );
                    DayaReply();
                    SaveCampaign();
                }
            }
            firstQuay.SetTram(f);
            return FocusLens(dt);
        }
        float last = f.tramSeconds;
        f.tramSeconds += dt;
        if (f.tramSeconds >= FirstLightVoyage.LineDuration)
        {
            FinishLine(f.tramLeg == 1);
            return true;
        }
        bool ahead = f.tramLeg == 1;
        float t = ahead ? f.tramSeconds : FirstLightVoyage.LineDuration - f.tramSeconds;
        bool Crossed(float beat) => last < beat && f.tramSeconds >= beat;
        if (Crossed(1.7f) || Crossed(6.4f) || Crossed(18.9f))
            firstSound.Counter(FirstFeet, preferences.effects * .38f);
        firstQuay.SetTram(f);
        var frame = firstQuay.Root;
        var at = firstQuay.RiderFeet;
        f.localFeet = at;
        walkVelocity = Vector3.zero;
        expedition.Crew.gameObject.SetActive(false);
        if (ahead && Crossed(1.9f))
            DayaReply();
        float yawInput =
            Controls.Look.x
            + (KeyHeld(KeyCode.RightArrow) ? 1 : 0)
            - (KeyHeld(KeyCode.LeftArrow) ? 1 : 0);
        float pitchInput =
            Controls.Look.y
            + (KeyHeld(KeyCode.UpArrow) ? 1 : 0)
            - (KeyHeld(KeyCode.DownArrow) ? 1 : 0);
        float dx = !automatedPlayback ? Input.GetAxisRaw("Mouse X") * MouseLookX * 1.9f : 0;
        float dy = !automatedPlayback ? Input.GetAxisRaw("Mouse Y") * MouseLookY * 1.9f : 0;
        f.yaw = Mathf.DeltaAngle(0, f.yaw + dx + yawInput * dt * 98);
        f.pitch = Mathf.Clamp(f.pitch - dy - pitchInput * dt * 64, -42, 53);
        float Smooth(float a, float b) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, t));
        float baseYaw = ahead
            ? Mathf.Lerp(-86, -4, Smooth(.3f, 3.9f))
            : Mathf.Lerp(90, 180, Smooth(.2f, 3.9f));
        float city = ahead ? -26 : 45;
        float entryAngle = Mathf.LerpAngle(baseYaw, city, Smooth(4.8f, 7.6f));
        float view = preferences.motion
            ? Mathf.LerpAngle(entryAngle, ahead ? -168 : 2, Smooth(15.3f, 19.9f))
            : city;
        float tilt = preferences.motion ? 3 - 4 * Smooth(7.6f, 9.8f) * (1 - Smooth(15, 17)) : 2;
        cam.transform.SetPositionAndRotation(
            firstQuay.World(at + Vector3.up * 1.52f),
            frame.rotation * Quaternion.Euler(tilt + f.pitch, view + f.yaw, 0)
        );
        cam.fieldOfView = 74;
        return true;
    }

    // A short insert shot of the actual press. Movement or a deliberate look immediately
    // hands control back to the normal camera and leaves the mould running independently.
    bool FocusLens(float dt)
    {
        if (pressCloseup <= 0)
            return false;
        bool input =
            Controls.Move.sqrMagnitude > .03f
            || Controls.Look.sqrMagnitude > .045f
            || KeyHeld(KeyCode.LeftArrow)
            || KeyHeld(KeyCode.RightArrow)
            || KeyHeld(KeyCode.A)
            || KeyHeld(KeyCode.D)
            || KeyHeld(KeyCode.W)
            || KeyHeld(KeyCode.S)
            || (
                !automatedPlayback
                && Mathf.Abs(Input.GetAxisRaw("Mouse X")) + Mathf.Abs(Input.GetAxisRaw("Mouse Y"))
                    > .14f
            );
        pressCloseup = input ? 0 : Mathf.Max(0, pressCloseup - dt);
        if (pressCloseup <= 0)
        {
            newInteriorCamera = true;
            return false;
        }
        var centre = FirstLightQuay.Annealer + new Vector3(0, 1.21f, -1.46f);
        float ease = preferences.motion ? Mathf.SmoothStep(0, 1, 1 - pressCloseup / 6.72f) : 0;
        Vector3 eye = firstQuay.World(centre + new Vector3(-.61f + .26f * ease, .84f, 1.04f));
        Vector3 subject = firstQuay.World(centre + Vector3.up * (.22f - .17f * ease));
        cam.transform.SetPositionAndRotation(
            eye,
            Quaternion.LookRotation(subject - eye, firstQuay.Root.up)
        );
        cam.fieldOfView = 55;
        return true;
    }

    bool DrawTram()
    {
        var f = Passage;
        if (f == null || !f.CanUseLine || firstQuay == null || firstLightClean)
            return false;
        bool works = f.AtGlassworks;
        bool gate = TramNearby(works ? FirstLightQuay.WorksStop : FirstLightQuay.LanternStop);
        string use = PadMode ? ControlHints("R1") : preferences.Key(KeyCode.E).ToString();
        if (f.tramLeg == 0 && !gate)
        {
            // Restrict wayfinding to a short walk from the station.
            if (
                !conversationCamera
                && !localView
                && dialogue?.Speaking != true
                && !sennCameraLive
                && (
                    f.localFeet.z < -8 && f.localFeet.x < 16
                    || f.beat == FirstLightBeat.MotorPool
                        && !f.HasLens
                        && f.localFeet.x > 8
                        && f.localFeet.x < 22
                        && f.localFeet.z < 14
                )
            )
            {
                var metres = Mathf.RoundToInt(
                    Vector3.Distance(f.localFeet, FirstLightQuay.LanternStop)
                );
                VBox(new Rect(44, 649, 414, 42), tideInk);
                FlightText(
                    new Rect(57, 651, 394, 39),
                    f.localFeet.z > -8
                        ? "03    Glassworks via Lantern Steps"
                        : "03   Glassworks lift   /   West     " + metres + " m",
                    20,
                    tideCopper,
                    true
                );
            }
            return false;
        }
        string destination = f.tramLeg == 3 ? "Lantern Steps" : "Glassworks";
        string title = works ? "Daybreak Glass" : "Line 03     /     " + destination;
        string hint;
        if (f.OnTram)
            hint = PadMode ? "Right stick     Look around" : "Mouse    Look around";
        else if (gate)
            hint = use + (works ? "    Ride to Lantern Steps" : "    Ride with Daya");
        else if (f.annealSeconds > 0)
            hint = "Cooling the lens";
        else if (TramNearby(FirstLightQuay.Annealer, 2.45f))
            hint = use + (f.HasLens ? "    Talk to Daya" : "    Cast the lens");
        else if (TramNearby(firstQuay.DayaFeet, 2.45f))
            hint = use + "    Talk to Daya";
        else
            hint = f.HasLens
                ? "Eastbound tram    /    Return to the platform"
                : "Annealing press    /    Follow the brass rail";
        var accent = f.disposition == 2 ? relayColour : tideCopper;
        VBox(new Rect(45, 48, 446, 79), tideInk);
        VBox(new Rect(45, 48, 4, 79), accent);
        string context = works
            ? f.disposition == 1
                ? "CLINIC   /   WARD LANTERN"
                : f.disposition == 2
                    ? "FERRY NINE   /   BEACON"
                    : "FOUNDRY   /   SURVEY LENS"
            : "DAWNPORT     /     UPPER LOOP";
        FlightText(new Rect(65, 52, 406, 27), context, 17, accent, true);
        FlightText(new Rect(63, 78, 415, 41), title, 29, fieldIvory, true);
        if (f.OnTram || f.annealSeconds > 0)
            VBox(
                new Rect(
                    49,
                    124,
                    442
                        * (
                            f.OnTram
                                ? f.tramSeconds / FirstLightVoyage.LineDuration
                                : f.annealSeconds / 5
                        ),
                    3
                ),
                accent
            );
        VBox(new Rect(962, 893, 580, 55), tideInk);
        FlightText(
            new Rect(982, 894, 536, 51),
            hint,
            22,
            fieldIvory,
            false,
            TextAnchor.MiddleRight
        );
        if (dialogue?.Speaking == true)
            DrawSpeech();
        else if (works)
        {
            var target = f.HasLens ? FirstLightQuay.WorksStop : FirstLightQuay.Annealer;
            var screen = cam.WorldToScreenPoint(firstQuay.World(target + Vector3.up * 1.57f));
            var at = FlightCanvasPoint(screen);
            at.x = screen.z <= 0 ? (at.x < 800 ? 1512 : 87) : Mathf.Clamp(at.x, 87, 1512);
            at.y = Mathf.Clamp(at.y, 177, 734);
            if (pressCloseup <= 0 && !TramNearby(target, 2.45f))
            {
                VBox(new Rect(at.x - 32, at.y - 18, 64, 37), tideInk);
                FlightText(
                    new Rect(at.x - 32, at.y - 18, 64, 37),
                    Mathf.CeilToInt(Vector3.Distance(target, f.localFeet)) + " m",
                    20,
                    accent,
                    true,
                    TextAnchor.MiddleCenter
                );
            }
            else if (f.HasLens && !gate)
            {
                string end =
                    f.disposition == 1 ? "A pair of orange lenses for the children’s ward."
                    : f.disposition == 2
                        ? "A blue beacon for Nell. Daya has etched a nine in the rim."
                    : "Daya stamps your lens with the mark of Pelagos.";
                VBox(new Rect(301, 780, 998, 72), tideInk);
                FlightText(
                    new Rect(322, 781, 950, 68),
                    end,
                    23,
                    fieldIvory,
                    false,
                    TextAnchor.MiddleCenter
                );
            }
        }
        return true;
    }
}
