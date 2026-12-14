using UnityEngine;

public sealed partial class PlanetExpedition
{
    internal FieldKit Outfit => Motion?.Wardrobe?.Wearing ?? FieldKit.Astronaut;
    internal bool Jets { get; private set; }
    internal bool Landing { get; private set; }
    internal bool Skimming { get; private set; }
    internal float JetClearance => Jets ? jetClearance : Altitude;
    float jetClearance;
    internal float FlightLean => glide;
    const float LaunchTime = 0.32f;
    float launch,
        boostInput,
        liftInput,
        suitBlend,
        flightTime,
        glide,
        roll,
        speedFov;

    internal void Equip(FieldKit kit)
    {
        if (!Jets && Motion && Motion.Wardrobe && Outfit != kit)
            Motion.Wardrobe.Wear(kit);
    }

    void CutPower()
    {
        Jets = Landing = jump = Skimming = false;
        glide =
            roll =
            launch =
            liftInput =
            boostInput =
            speedFov =
            flightTime =
            suitBlend =
            bootRelease =
                0;
        if (Motion && Motion.Wardrobe)
            Motion.Wardrobe.StopJets();
    }

    internal void Land()
    {
        if (!Jets)
            return;
        Landing = true;
        launch = 0;
    }

    bool FlightInput(bool keys)
    {
        if (Outfit != FieldKit.Skyray)
            return false;
        var pad = game.Controls;
        bool tap = keys && game.KeyPressed(KeyCode.Space) || pad.Down(PilotInput.Button.Cross);
        if (!Jets)
        {
            if (!tap)
                return true;
            Jets = true;
            launch = LaunchTime;
            jump = Landing = false;
        }
        if (tap)
            Landing = false;
        if (pad.Down(PilotInput.Button.Circle) || (keys && game.KeyPressed(KeyCode.Q)))
            Land();
        float rise =
            (keys && game.KeyHeld(KeyCode.Space) || pad.Held(PilotInput.Button.Cross)) ? 1 : 0;
        liftInput = rise - (keys && game.KeyHeld(KeyCode.LeftControl) ? 1 : pad.L2);
        boostInput =
            keys && (game.KeyHeld(KeyCode.LeftShift) || game.KeyHeld(KeyCode.RightShift))
                ? 1
                : pad.R2;
        if (game.SuitRendezvous && !Landing)
        {
            // A flight director drives the normal suit inputs. Cancel or take over
            // at any time without replacing the foot state or moving the camera.
            var up = (Focus - Nearest(Focus).body.P).normalized;
            Vector3 offset = game.SuitBearing(Focus) - Focus;
            float gap = Vector3.Dot(offset, up);
            var planar = Vector3.ProjectOnPlane(offset, up);
            var speed = Vector3.Dot(FootVelocity, planar.normalized);
            float braking = Mathf.Max(0, speed) * Mathf.Max(0, speed) / 116;
            float power = Mathf.Clamp01((planar.magnitude - braking - 1) * 0.057f);
            if (planar.sqrMagnitude > 4)
            {
                footHeading = Vector3.Slerp(
                    SurfaceTangent(up, footHeading),
                    planar.normalized,
                    0.14f
                );
                footPitch = Mathf.Lerp(footPitch, 7, 0.12f);
                footYaw = 0;
            }
            footMove = planar.normalized * Mathf.Clamp01(planar.magnitude / 7);
            boostInput = power;
            liftInput = Mathf.Clamp(gap * 0.18f, -1, 1);
        }
        return true;
    }

    void JetStep(Vector3 up, Vector3 velocity, Vector3 tangent, float dt)
    {
        // The launch impulse works on a tap. With no thrust request the controller
        // brakes towards a hover relative to the local tangent, even during a turn.
        var planet = Nearest(Focus);
        footHeading = SurfaceTangent(up, footHeading);
        var face = Quaternion.AngleAxis(footYaw, up) * footHeading;
        var right = Vector3.Cross(up, face).normalized;
        float sea =
            (Focus - planet.body.P).magnitude
            - (float)planet.body.radius
            - PlanetWater.SeaLevel
            - 1.15f;
        bool ocean =
            sea < Altitude - 0.1f
            && SurfaceEcology.Climate(planet.key) == SurfaceEcology.Biome.Temperate;
        float clearance = jetClearance = ocean ? sea : Altitude;
        Skimming = ocean && clearance < 3;
        float radial = Vector3.Dot(up, velocity);
        float ceiling = Mathf.Clamp((float)planet.body.radius * 0.17f, 12, 340);
        float boost = Landing ? 0 : boostInput;
        Vector3 intent = Landing ? Vector3.zero : footMove;
        if (boost > 0.12f && intent.sqrMagnitude < 0.01f)
            intent = face;
        // Smaller moons need a lower safe tangent speed to stay inside their frame.
        float top = Mathf.Min(62, Mathf.Sqrt(14 * (float)planet.body.radius));
        float speed = Mathf.Lerp(Mathf.Min(16, top), top, boost);
        var desired = intent * speed;
        float heave = liftInput * Mathf.Lerp(13, 23, boost);
        if (launch > 0)
            heave = Mathf.Max(heave, 10);
        else if (Landing)
            heave = -Mathf.Clamp(clearance * 2.1f, 1.65f, 22);
        else if (Mathf.Abs(liftInput) < 0.08f)
        {
            // A dead band leaves the horizon in frame at the default camera pitch.
            float pitch = footPitch - Mathf.Clamp(footPitch, -6, 11);
            heave =
                -Mathf.Sin(pitch * Mathf.Deg2Rad)
                * boost
                * speed
                * Mathf.Max(0, Vector3.Dot(intent, face));
            desired *= Mathf.Cos(pitch * boost * Mathf.Deg2Rad);
            float slope = clearance < 7 && !ocean ? game.RisingGrade(Focus, tangent, up) : 0;
            heave = Mathf.Max(heave, slope + Mathf.Clamp((1.88f - clearance) * 4, -28, 11));
        }
        // Open sea has no foot contact. Brake above the wave crests instead of
        // losing the character below the water mesh or stranding them on the bed.
        if (ocean)
        {
            heave = Mathf.Max(heave, Mathf.Clamp((1.22f - clearance) * 3.2f, -25, 15));
            if (Skimming && Landing && Mathf.Abs(radial) < 1)
                Landing = false;
        }
        heave = Mathf.Min(heave, Mathf.Max(-20, (ceiling - clearance) * 1.6f));
        if (heave < 0 && clearance < 5)
            heave = Mathf.Max(heave, -Mathf.Max(1.8f, clearance * 2.3f));

        var planar = Vector3.ClampMagnitude((desired - tangent) * 4.9f, Landing ? 78 : 61);
        float vertical = Mathf.Clamp((heave - radial) * 10, -62, 78);
        // Compensate the native integrator's atmospheric drag and radial acceleration.
        // StepMode still owns world state, ground contact and all frame changes.
        var drag = velocity * Mathf.Min(1.8f, 0.025f * Density * velocity.magnitude);
        float curve = tangent.sqrMagnitude / Mathf.Max(1, (Focus - planet.body.P).magnitude);
        var force = planar + up * (vertical - curve) - DefenseGame.Gravity(Focus) + drag;
        StepMode(ref foot, force / 0.9f, dt, 2);
        launch = Mathf.Max(0, launch - dt);
        flightTime += dt;
        crew.position = Focus;
        if (
            !ocean
            && launch <= 0
            && (Landing || liftInput < -0.15f)
            && clearance <= 0.115f
            && radial <= 0.25f
        )
        {
            CutPower();
            suitBlend = 1;
            crew.rotation = Quaternion.LookRotation(-face, up);
            Motion.Performance.Pose(dt, Vector3.zero, false, false, false, false, Vector3.zero);
            return;
        }
        float bankTarget = Mathf.Clamp(
            Vector3.Dot(planar, right) / 58 + Vector3.Dot(intent, right) * 0.34f,
            -1,
            1
        );
        float forward = Vector3.Dot(tangent, face);
        float streamlined = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(6, 38, forward));
        glide = Mathf.Lerp(glide, Landing ? 0 : streamlined, 1 - Mathf.Exp(-6 * dt));
        roll = Mathf.Lerp(roll, bankTarget, 1 - Mathf.Exp(-5 * dt));
        suitBlend = Mathf.MoveTowards(suitBlend, 1, dt * 5.5f);
        speedFov = Mathf.Lerp(
            speedFov,
            Mathf.Clamp01(tangent.magnitude / 58),
            1 - Mathf.Exp(-5 * dt)
        );
        float pitchAngle =
            glide * (81 - Mathf.Atan2(radial, Mathf.Max(1, forward)) * Mathf.Rad2Deg);
        pitchAngle += Mathf.Clamp(forward * 0.84f, -12, 12) * (1 - glide);
        var aim = Quaternion.AngleAxis(pitchAngle, right);
        var pose =
            Quaternion.AngleAxis(-roll * (17 + glide * 28), face)
            * aim
            * Quaternion.LookRotation(-face, up);
        crew.rotation = Quaternion.Slerp(crew.rotation, pose, 1 - Mathf.Exp(-11 * dt));
        Motion.Performance.Pose(dt, Vector3.zero, false, true, false, false, Vector3.zero);
        JetPose(right);
        var thrust = Vector3.Slerp(up, crew.up, 0.16f + 0.84f * glide);
        float pressure =
            0.48f + glide * 0.56f + 0.21f * Mathf.Abs(liftInput) + (launch > 0 ? 0.4f : 0);
        Motion.Wardrobe.Fire(
            thrust,
            crew.right,
            glide,
            pressure,
            flightTime,
            main.transform.position,
            game.SuitMotion
        );
    }

    // A constrained pose after graph evaluation keeps the gloves, boots and
    // turbine anchors attached throughout the transition from the run cycle.
    void JetPose(Vector3 right)
    {
        var skeleton = Motion.Performance;
        var axis = crew.up;
        var chest = -crew.forward;
        var head = skeleton.Art.HeadSocket.parent;
        head.rotation =
            Quaternion.AngleAxis(
                (-54 * glide + 2 * Mathf.Sin(flightTime * 2.2f)) * suitBlend,
                right
            ) * head.rotation;
        for (int i = 0; i < 2; i++)
        {
            float s = i == 0 ? 1 : -1;
            var outboard = crew.right * s;
            float fold = (1 - glide) * (i == 0 ? 0.43f : 0.13f);
            float fan =
                0.36f
                - 0.21f * glide
                + 0.065f * Mathf.Sin(flightTime * 2.8f + s)
                + s * roll * 0.17f;
            var arm = skeleton.Arms[i];
            Angle(arm.upper, arm.lower, -axis + outboard * fan - chest * (0.26f + 0.1f * glide));
            Angle(
                arm.lower,
                arm.end,
                -axis + outboard * (fan + 0.05f) + chest * (0.21f - 0.34f * glide)
            );
            var leg = skeleton.Legs[i];
            Angle(leg.upper, leg.lower, -axis + chest * fold + outboard * (0.14f - 0.065f * glide));
            Angle(leg.lower, leg.end, -axis - chest * (0.063f + fold * 1.09f) + outboard * 0.045f);
            leg.end.rotation =
                Quaternion.AngleAxis(glide * 31 * suitBlend, right) * leg.end.rotation;
        }
    }

    void Angle(Transform parent, Transform child, Vector3 axis)
    {
        var delta = Quaternion.FromToRotation(child.position - parent.position, axis);
        parent.rotation = Quaternion.Slerp(Quaternion.identity, delta, suitBlend) * parent.rotation;
    }

    void FoldToStand(float dt, Vector3 up)
    {
        suitBlend = Mathf.Max(0, suitBlend - dt * 4.8f);
        JetPose(Vector3.Cross(up, -crew.forward).normalized);
    }

    void JetCamera(float dt, Vector3 up, Vector3 side, Vector3 aim)
    {
        float rate = game.SuitMotion ? speedFov : 0;
        float distance = 4.52f + 1.36f * rate;
        var position =
            Focus
            - aim * distance
            + up * (0.23f + rate * 0.45f)
            + side * Mathf.Lerp(0.71f, 0.19f, rate);
        var c = main.transform;
        c.position = Vector3.Lerp(c.position, position, 1 - Mathf.Exp(-16 * dt));
        c.position = game.ClearFlightView(Focus, c.position);
        var vertical = Quaternion.AngleAxis(-roll * rate * 9, aim) * up;
        c.rotation = Quaternion.Slerp(
            c.rotation,
            Quaternion.LookRotation(aim, vertical),
            1 - Mathf.Exp(-18 * dt)
        );
        main.fieldOfView = Mathf.Lerp(
            main.fieldOfView,
            game.CameraFov(61 + rate * 15),
            1 - Mathf.Exp(-7 * dt)
        );
    }
}
