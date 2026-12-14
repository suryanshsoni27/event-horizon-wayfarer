using UnityEngine;
using B = PilotInput.Button;
using L = SunwardRun.Leg;

public sealed partial class DefenseGame
{
    bool ArcHold => GameKey(KeyCode.E) || PadHeld(B.R1);

    void WorkOutside(SunwardRun f, float dt)
    {
        // Navigation is relative to the Petrel, not the world origin. The tether
        // only removes outward velocity when taut; lateral translation still works.
        var stick = Controls.Move;
        float climb =
            (PadHeld(B.Cross) || GameKey(KeyCode.Space) ? 1 : 0)
            - (GameKey(KeyCode.LeftControl) ? 1 : Controls.L2);
        var steer = new Vector3(
            stick.x + (GameKey(KeyCode.D) ? 1 : 0) - (GameKey(KeyCode.A) ? 1 : 0),
            climb,
            stick.y + (GameKey(KeyCode.W) ? 1 : 0) - (GameKey(KeyCode.S) ? 1 : 0)
        );
        var target = f.core ? SunwardRun.Hatch : SunwardRun.Probe;
        var gap = target - f.eva;
        var demand = Vector3.ClampMagnitude(steer, 1) * 5.7f;
        if (ArcHold && gap.magnitude < 3)
            demand = Vector3.ClampMagnitude(gap, 1) * 1.5f;
        f.drift = Vector3.MoveTowards(f.drift, demand, dt * 10.8f);
        f.eva += f.drift * dt;
        var line = f.eva - SunwardRun.Hatch;
        if (line.magnitude > 16)
        {
            f.eva = SunwardRun.Hatch + line.normalized * 16;
            f.drift -= line.normalized * Mathf.Max(0, Vector3.Dot(line.normalized, f.drift));
        }
        if (f.eva.z < 1.1f)
        {
            f.eva.z = 1.1f;
            f.drift.z = Mathf.Max(0, f.drift.z);
        }
        if (f.eva.y < 2.4f && f.eva.z < 6.5f)
        {
            f.eva.y = 2.4f;
            f.drift.y = Mathf.Max(0, f.drift.y);
        }
        if (!f.core)
        {
            f.contact = Mathf.Clamp01(
                f.contact + (gap.magnitude < 2.7f && ArcHold ? dt * 1.24f : -dt * 1.5f)
            );
            if (f.contact >= 1)
            {
                f.core = true;
                voyagerAudio?.Cue("collar", Pos(player));
                SaveCampaign();
            }
        }
        else if (gap.magnitude < 1.75f)
        {
            f.drift = Vector3.zero;
            expedition.ResetCrew();
            ArcNext(L.Link);
        }
    }

    void TrackUmbra(SunwardRun f, float dt)
    {
        var center = ports[3].global - OriginGlobal;
        Vector3 focus = center;
        if (TrySurveyTarget(out _, out var mark, out _))
            focus = mark;
        var dir = (focus - Pos(player)).normalized;
        var line = Quaternion.LookRotation(dir, Vector3.up);
        var trim = ArcTrim;
        // R1 engages the telescope gimbal; releasing permits a free look across
        // the disk. The ordinary exposure rules still measure actual pointing.
        var demand =
            f.leg == L.Homecoming || ArcHold
                ? line
                : line * Quaternion.Euler(-trim.y * 14, 9 + trim.x * 18, 0);
        desiredRotation = demand;
        shipRotation = Quaternion.Slerp(shipRotation, demand, 1 - Mathf.Exp(-dt * 5.8f));
        Step(ref player, Vector3.zero, dt);
        throttle = 0.04f;
        if (f.leg != L.Exposure)
            return;
        SurveyTick(dt);
        if (voyager.umbraPlate == 3 && voyager.umbraPublished)
        {
            if (!voyager.victories.Contains("SUNWARD"))
                voyager.victories.Add("SUNWARD");
            ArcNext(L.Homecoming);
        }
        else if (!voyager.umbraSurvey)
        {
            EnterUmbraOrbit(true);
            arcCut = true;
        }
    }

    void SunwardCamera(float dt)
    {
        var f = RunArc;
        Vector3 at = Pos(player),
            up = ShipUp,
            forward = ShipForward,
            right = shipRotation * Vector3.right;
        Vector3 eye,
            subject;
        float lens = 60;
        bool motion = preferences == null || preferences.motion;
        if (f.leg == L.Jet)
        {
            up = (at - ArcPlanet).normalized;
            var behind = PlanetExpedition.SurfaceTangent(up, forward);
            eye = at - behind * 17.5f + up * 5.4f + right * 2.55f;
            subject = at + behind * 6 + up * 0.53f;
            if (motion)
                up = Vector3.Slerp(up, ShipUp, 0.27f);
            lens = 55 + (motion ? 8 * throttle : 0);
        }
        else if (f.leg == L.Burn || f.leg == L.Pad)
        {
            float time = f.leg == L.Burn ? f.age : 0;
            float a = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1, 9, time));
            var tower = SiteRotation(Pad);
            var tangent = tower * Vector3.right;
            var rake = tower * Vector3.forward;
            up = (at - ArcPlanet).normalized;
            subject = at + forward * 10;
            if (f.leg == L.Pad)
                subject = at + tower * Vector3.up * 12;
            eye =
                subject
                - tangent * (motion ? 24 - 19 * a : 20)
                - rake * (motion ? 27 + 12 * a : 32)
                + up * (motion ? 9 - 15 * a : 6);
            if (motion && time > 9)
            {
                float high = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(9, 14, time));
                var track = Vector3.Cross(forward, rake);
                if (track.sqrMagnitude > 0.02f)
                {
                    eye = Vector3.Lerp(eye, subject + track.normalized * 36 + forward * 11, high);
                    up = Vector3.Slerp(up, forward, high);
                }
            }
            lens = Mathf.Lerp(59, 64, a);
        }
        else if (f.leg == L.Orbit || f.leg == L.Relay && f.guide)
        {
            var radial = (at - ArcPlanet).normalized;
            up = PlanetExpedition.SurfaceTangent(radial, DawnportLayout.Forward);
            eye = at + radial * 15 + right * 5.5f;
            subject = at - radial * 5 + up * 2.6f;
            lens = 80;
            if (f.leg == L.Orbit && f.age < 1.5f)
            {
                // Keep clear of the core as the wings unfold, then track over
                // the cabin to reveal the planet below the vehicle.
                float slide = motion
                    ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.32f, 1.5f, f.age))
                    : 1;
                eye = at + Vector3.Slerp(f.release * new Vector3(19, 14, -15), eye - at, slide);
                subject = Vector3.Lerp(at, subject, slide);
                up = Vector3.Slerp(f.release * Vector3.forward, up, slide);
            }
        }
        else if (f.leg == L.Suit)
        {
            var loc = at + RelayRotation * f.eva;
            up = RelayRotation * Vector3.up;
            var gaze = RelayRotation * Vector3.forward;
            eye = loc - gaze * 4.34f + up * 0.94f + RelayRotation * Vector3.right * 1.28f;
            subject = loc + gaze * 3 + up * 0.24f;
            lens = 61;
        }
        else if (f.leg == L.Relay || f.leg == L.Link)
        {
            up = DawnportLayout.Up;
            eye = at - forward * 18 + right * 3.8f + up * 4.65f;
            subject = at + forward * 10 + up * 1.8f;
            lens = 58;
        }
        else
        {
            up = Vector3.up;
            var gaze = (ports[3].global - OriginGlobal - at).normalized;
            // A real optical view, still looking into the live ray solver. Move
            // above the wing before narrowing the lens so the jet clears the frame.
            arcZoom = Mathf.MoveTowards(arcZoom, ArcGas, dt * 0.81f);
            float amount = Mathf.SmoothStep(0, 1, arcZoom);
            eye = at - gaze * (22 - 5 * amount) + right * 8.4f + up * (5.1f + amount * 10);
            subject = eye + gaze * 100;
            lens = Mathf.Lerp(46, 29, amount);
        }

        var side = Vector3.Cross(up, subject - eye).normalized;
        eye =
            at
            + Quaternion.AngleAxis(arcLook, up) * Quaternion.AngleAxis(arcPitch, side) * (eye - at);
        if (f.leg == L.Suit)
        {
            var loc = at + RelayRotation * f.eva;
            eye =
                loc
                + Quaternion.AngleAxis(arcLook, up)
                    * Quaternion.AngleAxis(arcPitch, side)
                    * (RelayRotation * new Vector3(1.28f, 0.94f, -4.34f));
            subject = Vector3.Lerp(subject, loc, Mathf.Clamp01(Mathf.Abs(arcLook) / 60f));
        }
        float ease = arcCut || !motion ? 1 : 1 - Mathf.Exp(-10 * dt);
        // At orbital velocities damp the offset rather than lagging behind
        // the rebasing absolute position of the spacecraft.
        cam.transform.position = eye;
        var view = Quaternion.LookRotation(subject - eye, up);
        cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, view, ease);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, CameraFov(lens), ease);
        ResizeRayPlane();
        arcCut = false;
    }
}

public sealed partial class PlanetExpedition
{
    internal void SpaceSuitPose(Vector3 at, Quaternion frame, Vector3 drift, float reach, float dt)
    {
        crew.gameObject.SetActive(true);
        crew.localScale = Vector3.one * 1.25f;
        crew.SetPositionAndRotation(at, frame * Quaternion.Euler(0, 180, 0));
        var p = Motion.Performance;
        p.Pose(dt, Vector3.zero, false, true, false, false, Vector3.zero);
        var up = frame * Vector3.up;
        var face = frame * Vector3.forward;
        float floatPhase = Mathf.Sin(Time.time * 1.24f);
        suitBlend = 1;
        for (int i = 0; i < 2; i++)
        {
            var outward = frame * Vector3.right * (i == 0 ? -1 : 1);
            float grasp = i == 1 ? reach : 0;
            var arm = p.Arms[i];
            Angle(
                arm.upper,
                arm.lower,
                Vector3.Lerp(outward * 0.47f - up * 0.71f + face * 0.28f, face, grasp)
            );
            Angle(arm.lower, arm.end, face + up * (0.18f + floatPhase * 0.11f) * (1 - grasp));
            var leg = p.Legs[i];
            Angle(leg.upper, leg.lower, -up + outward * 0.2f + face * (0.34f + 0.37f * i));
            Angle(leg.lower, leg.end, -up + outward * 0.1f - face * (0.39f + 0.24f * i));
        }
        crew.rotation =
            Quaternion.AngleAxis(7 + drift.z * 2.35f, frame * Vector3.right) * crew.rotation;
        suitBlend = 0;
    }
}
