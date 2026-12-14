using UnityEngine;

public sealed partial class DefenseGame
{
    RoverView roverView;
    bool wheelsRequested,
        roverBrake;
    bool roverOnRoad;
    int roverSurface,
        roverCameraMode;
    RoverTireTracks roverTracks;
    float tireAngle,
        roverSlip,
        cameraLookHold;
    float wheelDeployment,
        roverDrive,
        roverSteer,
        roverCameraYaw,
        roverCameraPitch = 16;
    public bool RoverDeployed
    {
        get { return !legacyUniverse && (wheelsRequested || wheelDeployment > .001f); }
    }
    public bool RoverReady
    {
        get { return wheelsRequested && wheelDeployment >= .999f; }
    }
    public bool SurfaceVehicle
    {
        get { return GroundActive || RoverDeployed; }
    }

    void BuildRover()
    {
        var root = new GameObject("SIX WHEEL SURFACE CONVERSION");
        root.transform.SetParent(rocket, false);
        roverView = root.AddComponent<RoverView>();
        roverView.Build();
        roverView.RoadSampler = SampleDrivenRoad;
    }

    void ResetRover()
    {
        wheelsRequested = false;
        wheelDeployment = roverDrive = roverSteer = roverCameraYaw = 0;
        tireAngle = roverSlip = cameraLookHold = 0;
        roverCameraMode = 0;
        roverTracks?.Clear();
        roverOnRoad = false;
        roverSurface = 0;
        roverCameraPitch = 16;
        roverBrake = true;
        if (roverView != null)
        {
            roverView.SetCabinView(null, false);
            roverView.ResetView();
        }
        if (rocket != null)
        {
            var canopy = rocket.Find("Canopy");
            if (canopy != null)
                canopy.gameObject.SetActive(true);
        }
    }

    bool ToggleWheels()
    {
        if (legacyUniverse || expedition.OnFoot)
        {
            Notice("Board the craft before operating its wheel system.");
            return false;
        }
        if (!wheelsRequested && wheelDeployment > 0)
        {
            Notice("Wait for the tires to finish retracting.");
            return false;
        }
        if (Vel(player).magnitude > 1.5f)
        {
            Notice("Stop below 1.5 m/s before deploying or retracting tires.");
            return false;
        }
        if (!wheelsRequested && expedition.Alt(Pos(player)) > 1.05f)
        {
            Notice("Land and settle before deploying tires. K / D-pad up assists descent.");
            return false;
        }
        var body = expedition.Nearest(Pos(player));
        Vector3 up = (Pos(player) - body.body.P).normalized;
        if (Vector3.Angle(up, TerrainNormal(Pos(player))) > 40)
        {
            Notice("Find a gentler surface before deploying tires.");
            return false;
        }
        wheelsRequested = !wheelsRequested;
        landingAssist = cruising = cruiseBraking = false;
        throttle = 0;
        playerAction = Vector3.zero;
        roverDrive = roverSteer = 0;
        roverBrake = true;
        releaseFire = true;
        orbit = false;
        desiredRotation = shipRotation = Quaternion.LookRotation(
            PlanetExpedition.SurfaceTangent(up, ShipForward),
            up
        );
        if (!wheelsRequested)
        {
            expedition.ResetCrew();
            Notice("Retracting tires / wait for flight-ready confirmation.");
        }
        else
            Notice("Deploying six tires and crew seats / engines locked for ground travel.");
        return true;
    }

    Vector3 TerrainNormal(Vector3 p)
    {
        var body = expedition.Nearest(p);
        Vector3 up = (p - body.body.P).normalized,
            right = PlanetExpedition.SurfaceTangent(up, Vector3.right),
            forward = Vector3.Cross(right, up).normalized;
        System.Func<Vector3, Vector3> ground = q =>
        {
            Vector3 d = (q - body.body.P).normalized;
            return body.body.P
                + (
                    voyager != null && body.lod != null
                        ? body.lod.SampleSurface(d)
                        : d
                            * (
                                (float)body.body.radius
                                + PlanetExpedition.Height(d, body.body.seed, body.body.radius)
                            )
                );
        };
        Vector3 n = Vector3
            .Cross(
                ground(p + forward * 1.5f) - ground(p - forward * 1.5f),
                ground(p + right * 1.5f) - ground(p - right * 1.5f)
            )
            .normalized;
        return Vector3.Dot(n, up) < 0 ? -n : n;
    }

    void RoverInput(float dt)
    {
        if (!RoverDeployed)
            return;
        throttle = 0;
        playerAction = Vector3.zero;
        landingAssist = cruising = cruiseBraking = false;
        if (!automatedPlayback || Controls.TestDevice != null)
        {
            roverDrive = (GameKey(KeyCode.W) ? 1 : 0) - (GameKey(KeyCode.S) ? 1 : 0);
            roverSteer = (GameKey(KeyCode.D) ? 1 : 0) - (GameKey(KeyCode.A) ? 1 : 0);
            roverBrake = GameKey(KeyCode.Space);
            if (Controls.Connected)
            {
                roverDrive = Mathf.Clamp(
                    roverDrive + Controls.R2 - Controls.L2 + Controls.Move.y,
                    -1,
                    1
                );
                roverSteer = Mathf.Clamp(roverSteer + Controls.Move.x, -1, 1);
                roverBrake |= PadHeld(PilotInput.Button.Cross);
            }
            if (!expedition.OnFoot && !paused)
            {
                float orbitInput =
                    Controls.Look.x * 80
                    + ((GameKey(KeyCode.RightArrow) ? 1 : 0) - (GameKey(KeyCode.LeftArrow) ? 1 : 0))
                        * 65;
                float mouseOrbit = !automatedPlayback
                    ? Input.GetAxisRaw("Mouse X") * 1.5f * MouseLookX
                    : 0;
                if (Mathf.Abs(orbitInput) > 1 || Mathf.Abs(mouseOrbit) > 0.05f)
                    cameraLookHold = 1.4f;
                roverCameraYaw += orbitInput * dt + mouseOrbit;
                cameraLookHold -= dt;
                if (cameraLookHold <= 0 && Vel(player).magnitude > 3)
                    roverCameraYaw = Mathf.LerpAngle(roverCameraYaw, 0, 1 - Mathf.Exp(-2.1f * dt));
                roverCameraPitch = Mathf.Clamp(
                    roverCameraPitch
                        - Controls.Look.y * 60 * dt
                        - (
                            !automatedPlayback ? Input.GetAxisRaw("Mouse Y") * 1.5f * MouseLookY : 0
                        ),
                    4,
                    45
                );
            }
        }
        if (expedition.OnFoot || paused || !RoverReady)
        {
            roverDrive = roverSteer = 0;
            roverBrake = true;
        }
    }

    void RoverStep(float dt)
    {
        float before = wheelDeployment;
        wheelDeployment = Mathf.MoveTowards(wheelDeployment, wheelsRequested ? 1 : 0, dt / 1.35f);
        if (before > 0 && wheelDeployment == 0)
        {
            expedition.ResetCrew();
            throttle = 0;
            Notice("Tires stowed / flight ready. R2 thrust, Cross boost; Circle levels the ship.");
        }
        Vector3 p = Pos(player),
            v = Vel(player);
        var body = expedition.Nearest(p);
        Vector3 radial = (p - body.body.P).normalized;
        Vector3 roadPoint = default,
            roadNormal = default;
        roverOnRoad = voyager != null && SampleDrivenRoad(body, p, out roadPoint, out roadNormal);
        Vector3 up = roverOnRoad ? roadNormal : TerrainNormal(p);
        float altitude = roverOnRoad ? Vector3.Dot(p - roadPoint, radial) : expedition.Alt(p);
        bool contact = altitude < 1.45f;
        var climate = SurfaceEcology.Climate(body.key);
        bool wet =
            climate == SurfaceEcology.Biome.Temperate
            && flightWeather != null
            && flightWeather.Intensity > 0.38f;
        roverSurface =
            climate == SurfaceEcology.Biome.Frozen ? 2
            : wet ? 3
            : roverOnRoad ? 0
            : 1;
        Vector3 forward = PlanetExpedition.SurfaceTangent(up, ShipForward);
        float speed = Vector3.Dot(v, forward);
        float steerLimit = Mathf.Lerp(32, 12, Mathf.InverseLerp(3, 23, Mathf.Abs(speed)));
        tireAngle = Mathf.MoveTowards(tireAngle, roverSteer * steerLimit, dt * 110);
        if (contact && (expedition.OnFoot || roverBrake && v.sqrMagnitude < 0.0625f))
        {
            player = Make(p, Vector3.zero);
            PlanetExpedition.StepMode(ref player, -Gravity(p) / 0.9f, dt, 3);
            SupportRoverOnRoad(body);
            roverSlip = 0;
            return;
        }
        float grip = roverOnRoad ? (wet ? 13.0f : 16.5f) : (roverSurface == 2 ? 7.6f : 11.2f);
        if (contact && RoverReady && !expedition.OnFoot)
        {
            float yawRate = Mathf.Tan(tireAngle * Mathf.Deg2Rad) * speed / 2.85f;
            float yawLimit = (grip + 4) / Mathf.Max(4, Mathf.Abs(speed));
            float yaw = Mathf.Clamp(yawRate, -yawLimit, yawLimit) * dt * Mathf.Rad2Deg;
            forward = Quaternion.AngleAxis(yaw, up) * forward;
            // Integrate yaw once. Smooth pitch and roll independently as the axles cross a crest.
            Vector3 sprungUp = Vector3.Slerp(ShipUp, up, 1 - Mathf.Exp(-12 * dt));
            shipRotation = desiredRotation = Quaternion.LookRotation(
                PlanetExpedition.SurfaceTangent(sprungUp, forward),
                sprungUp
            );
        }
        Vector3 right = Vector3.Cross(up, forward).normalized;
        float sideways = Vector3.Dot(v, right);
        float drive = Vector3.Angle(up, radial) > 42 ? 0 : roverDrive;
        // On small, low-gravity bodies the available normal load limits safe cornering speed.
        float radialGravity = Mathf.Max(0, -Vector3.Dot(Gravity(p), radial));
        float curvatureLimit = Mathf.Sqrt((float)body.body.radius * (radialGravity + 3f) * 0.8f);
        bool highway = OnCoast && causeway.Sample(p, out _, out _);
        float topSpeed =
            highway ? GearLimit[Travel.car]
            : roverOnRoad ? 22.5f
            : Mathf.Min(13.5f, curvatureLimit);
        if (highway)
            grip = wet ? 14.8f : 19.5f;
        if (highway && speed > 0)
            topSpeed = Mathf.Min(topSpeed, causeway.FollowingLimit(p, forward));
        float longitudinal;
        if (roverBrake)
            longitudinal = Mathf.Clamp(-speed * 8, -19, 19);
        else if (Mathf.Abs(drive) < 0.035f)
            longitudinal =
                -Mathf.Sign(speed) * Mathf.Min(Mathf.Abs(speed) * 2, 0.6f + speed * speed * 0.005f);
        else
        {
            float target = drive * (drive > 0 ? topSpeed : 5.5f);
            float response =
                speed * drive < -.2f ? 17.5f
                : highway ? LaunchForce[Travel.car]
                : 10.5f;
            longitudinal = Mathf.Clamp(
                (target - speed) * 2.5f,
                highway && speed > target ? -18 : -response,
                response
            );
        }
        float sideGrip = roverBrake && Mathf.Abs(speed) > 3 ? grip * 0.59f : grip;
        float lateral = Mathf.Clamp(-sideways * 8, -sideGrip, sideGrip);
        Vector3 force = Vector3.zero;
        if (contact)
        {
            force = Vector3.ClampMagnitude(
                forward * longitudinal + right * lateral,
                roverBrake ? 20 : grip
            );
            force -= Vector3.ProjectOnPlane(Gravity(p), up);
        }
        // Native drag was tuned for descending spacecraft. A powered wheel
        // controller supplies the sustaining torque on the causeway, leaving
        // rolling loss, braking and the lateral traction circle independent.
        if (highway && contact && drive * speed > 0 && !roverBrake)
        {
            float drag = Mathf.Min(1.8f, .025f * expedition.Density * v.magnitude);
            force += forward * (speed * drag * Mathf.Clamp01(Mathf.Abs(drive) * 2));
        }
        // The surface-assist thrusters load the tires over a crest. Tire forces still require contact.
        float groundEffect = 1 - Mathf.InverseLerp(1.2f, 4.0f, altitude);
        float awayFromSurface = Mathf.Max(0, Vector3.Dot(v, up));
        force -= radial * groundEffect * (3.0f + Mathf.Min(7f, 2.8f * awayFromSurface));
        float slip = contact
            ? Mathf.Clamp01(Mathf.Abs(sideways) / 5.0f + (roverBrake ? Mathf.Abs(speed) / 20 : 0))
            : 0;
        roverSlip = Mathf.Lerp(roverSlip, slip, 1 - Mathf.Exp(-12 * dt));
        PlanetExpedition.StepMode(ref player, force / 0.9f, dt, 3);
        SupportRoverOnRoad(body);
        if (
            coastDistrict != null
            && coastDistrict.Constrain(p, Pos(player), 1.28f, out var clearChassis, out var inward)
        )
        {
            Vector3 velocity = Vel(player);
            player = Make(
                clearChassis,
                velocity - inward * Mathf.Min(0, Vector3.Dot(velocity, inward))
            );
            roverSlip = Mathf.Max(roverSlip, 0.45f);
        }
        if (
            firstQuay != null
            && firstQuay.Constrain(p, Pos(player), 1.28f, out var quayChassis, out var quayNormal)
        )
        {
            Vector3 velocity = Vel(player);
            player = Make(
                quayChassis,
                velocity - quayNormal * Mathf.Min(0, Vector3.Dot(velocity, quayNormal))
            );
            roverSlip = Mathf.Max(roverSlip, .45f);
        }
        if (
            causeway != null
            && causeway.Rail(p, Pos(player), InCompact ? 1.1f : 1.96f, out var edge, out var inside)
        )
        {
            Vector3 velocity = Vel(player);
            player = Make(edge, velocity - inside * Mathf.Min(0, Vector3.Dot(velocity, inside)));
            roverSlip = Mathf.Max(roverSlip, .38f);
        }
        // The wide chassis also respects the same deterministic boulders as the native center contact.
        if (SurfaceScatter.Current != null)
        {
            Vector3 q = Pos(player),
                adjust = Vector3.zero;
            foreach (var a in roverView.anchors)
            {
                Vector3 w = q + shipRotation * a,
                    clear = SurfaceScatter.Current.Clearance(w, .54f);
                adjust += Vector3.ProjectOnPlane(clear - w, radial);
            }
            if (adjust.sqrMagnitude > .00001f)
            {
                adjust = Vector3.ClampMagnitude(adjust, .25f);
                player.x += adjust.x;
                player.y += adjust.y;
                player.z += adjust.z;
                Vector3 velocity = Vel(player);
                if (Vector3.Dot(velocity, adjust) < 0)
                    velocity = Vector3.ProjectOnPlane(velocity, adjust.normalized);
                player.vx = velocity.x;
                player.vy = velocity.y;
                player.vz = velocity.z;
            }
        }
    }

    public float VehicleGroundClearance(PlanetExpedition.Planet body, Vector3 point)
    {
        if (
            FirstLightQuayAvailable
            && (GroundActive || RoverDeployed)
            && FirstLightQuay.SampleQuayRoad(body, point, out var surface, out _)
        )
            return Vector3.Dot(point - surface, (point - body.body.P).normalized);
        return expedition.Alt(point);
    }

    bool SampleDrivenRoad(
        PlanetExpedition.Planet planet,
        Vector3 at,
        out Vector3 road,
        out Vector3 normal
    )
    {
        if (
            FirstLightQuayAvailable
            && FirstLightQuay.SampleQuayRoad(planet, at, out road, out normal)
        )
            return true;
        if (
            causeway != null
            && causeway.Planet == planet
            && causeway.Sample(at, out road, out normal)
            && Vector3.Dot(at - road, normal) > -.38f
        )
            return true;
        return DawnportRallyCourse.SampleRoad(planet, at, out road, out normal);
    }

    void SupportRoverOnRoad(PlanetExpedition.Planet planet)
    {
        if (!roverOnRoad)
            return;
        Vector3 point = Pos(player);
        if (!SampleDrivenRoad(planet, point, out var surfacePoint, out var normal))
            return;
        Vector3 radial = (point - planet.body.P).normalized;
        float height = Vector3.Dot(point - surfacePoint, radial);
        if (height >= 0.95f)
            return;
        Vector3 v = Vel(player);
        player = Make(
            point + radial * (0.95f - height),
            v - normal * Mathf.Min(0, Vector3.Dot(v, normal))
        );
    }

    void RoverPose(float dt)
    {
        if (roverView == null)
            return;
        float speed = Vector3.Dot(Vel(player), ShipForward);
        roverView.SetDrivingState(
            roverBrake || roverDrive * speed < -0.3f,
            roverSlip,
            roverSurface,
            quality
        );
        roverView.Pose(
            wheelDeployment,
            tireAngle / 32f,
            speed,
            dt,
            expedition,
            !paused && outcome == ""
        );
        roverView.Compact(InCompact);
        if (causeway != null)
            causeway.Motor(
                InCompact ? Travel.car : -1,
                Pos(player),
                shipRotation,
                paused ? 0 : dt,
                speed,
                tireAngle,
                roverBrake || roverDrive * speed < -.2f,
                flightWeather?.Intensity ?? 0
            );
        if (RoverReady && !GroundActive && !paused && Vel(player).sqrMagnitude > 1)
        {
            if (roverTracks == null)
                roverTracks = new RoverTireTracks();
            roverTracks.Step(
                expedition.Nearest(Pos(player)),
                Pos(player),
                shipRotation,
                roverSlip,
                roverSurface,
                roverOnRoad,
                simSeconds,
                causeway,
                InCompact
            );
        }
        else
            roverTracks?.Lift(simSeconds);
        var canopy = rocket.Find("Canopy");
        if (canopy != null)
            canopy.gameObject.SetActive(wheelDeployment < .05f);
        if (RoverDeployed && !expedition.OnFoot && wheelDeployment > .1f)
            expedition.SeatCrew(rocket, Mathf.SmoothStep(0, 1, wheelDeployment), InCompact);
        roverView.SetCabinView(
            expedition.Crew,
            !InCompact && RoverReady && !expedition.OnFoot && !orbit && roverCameraMode == 1
        );
    }

    void RoverCamera(float dt)
    {
        Vector3 p = Pos(player),
            up = ShipUp,
            f = Quaternion.AngleAxis(roverCameraYaw, up) * ShipForward,
            right = Vector3.Cross(up, f).normalized;
        if (RoverReady && roverCameraMode != 0)
        {
            Vector3 eye =
                InCompact
                    ? (
                        roverCameraMode == 1
                            ? new Vector3(0, .82f, .61f)
                            : new Vector3(0, 0.23f, 2.12f)
                    )
                : roverCameraMode == 1 ? new Vector3(-.53f, 1.506f, .291f)
                : new Vector3(0, 1.03f, 1.85f);
            Quaternion view =
                shipRotation
                * Quaternion.Euler(
                    Mathf.Clamp(roverCameraPitch - 16, -9, 18) + (roverCameraMode == 1 ? 5.5f : 0),
                    Mathf.Clamp(Mathf.DeltaAngle(0, roverCameraYaw), -54, 54),
                    0
                );
            cam.transform.SetPositionAndRotation(p + shipRotation * eye, view);
            cam.fieldOfView = CameraFov(roverCameraMode == 1 ? 77 : 69);
            return;
        }
        float pace = Mathf.InverseLerp(2, 23, Vel(player).magnitude);
        bool dynamic = preferences == null || preferences.motion;
        Vector3 look = Quaternion.AngleAxis(roverCameraPitch, right) * f;
        Vector3 goal = p - look * Mathf.Lerp(8.4f, dynamic ? 10.4f : 8.4f, pace) + up * 1.85f;
        Vector3 aim = p + up * 0.88f + f * Mathf.Lerp(1.45f, 4.2f, pace);
        if (InCompact)
        {
            goal = p - look * Mathf.Lerp(6.58f, dynamic ? 8.7f : 6.58f, pace) + up * 1.02f;
            aim = p + up * .24f + f * Mathf.Lerp(2, 5.3f, pace);
        }
        cam.transform.position = Vector3.Lerp(
            cam.transform.position,
            goal,
            1 - Mathf.Exp(-7.4f * dt)
        );
        if ((aim - cam.transform.position).sqrMagnitude > 0.01f)
            cam.transform.rotation = Quaternion.Slerp(
                cam.transform.rotation,
                Quaternion.LookRotation(aim - cam.transform.position, up),
                1 - Mathf.Exp(-9.5f * dt)
            );
        cam.fieldOfView = Mathf.Lerp(
            cam.fieldOfView,
            CameraFov(62 + (dynamic ? 7 * pace : 0)),
            1 - Mathf.Exp(-3.5f * dt)
        );
    }

    void CycleRoverCamera()
    {
        roverCameraMode = (roverCameraMode + 1) % 3;
        roverCameraYaw = 0;
        roverCameraPitch = 16;
        orbit = false;
        if (RoverReady)
            RoverCamera(1);
    }

    void DrawRoverOptions(bool overlay)
    {
        if (legacyUniverse || GroundActive || overlay)
            return;
        if (RoverDeployed || expedition.Alt(Pos(player)) < 1.05f && Vel(player).magnitude < 1.5f)
        {
            Panel(new Rect(44, 645, 335, 144));
            Label(
                60,
                659,
                RoverDeployed
                    ? (RoverReady ? "ROVER / CREW ABOARD" : "WHEEL SYSTEM MOVING")
                    : "LANDED / SURFACE OPTIONS",
                text
            );
            bool old = GUI.enabled;
            GUI.enabled = wheelDeployment == 0 || RoverReady;
            if (
                GameButton(
                    new Rect(60, 696, 300, 35),
                    "6 / PAD DOWN : " + (RoverDeployed ? "RETRACT" : "DEPLOY") + " TIRES",
                    button
                )
            )
                ToggleWheels();
            GUI.enabled = old;
            if (GameButton(new Rect(60, 739, 300, 35), "J / TRIANGLE : EXIT CREW", button))
                GroundBoard();
        }
    }
}
