using UnityEngine;

public sealed partial class DefenseGame
{
    static readonly string[] RivalNames = { "Bluefin 17", "Cinder 42", "Mistral 08" };
    static readonly float[] RivalPace = { 19.7f, 18.3f, 19.1f };
    static readonly float[] RivalGrip = { 8.0f, 8.9f, 8.5f };
    const float RallyGridMetres = -5.5f,
        RallyGridLane = -2.15f;
    readonly RallyRivalFrame[] rallyRivals = new RallyRivalFrame[RallyRecord.Rivals];
    readonly RoverView[] rivalRigs = new RoverView[RallyRecord.Rivals];
    Transform rallyTrafficRoot;
    PlanetExpedition.Planet rallyPlanet;
    VoyagerState rallyOwner;
    float practiceClock,
        rallyPlayerMetres,
        rallyPlayerLane;
    public bool RallyActive => voyager != null && voyager.rally.IsLive;

    public bool StartRally(bool restart = false)
    {
        if (
            !campaignStarted
            || voyager == null
            || health <= 0
            || inTidal
            || outcome != ""
            || (RallyActive && !restart)
        )
            return false;
        if (StormbreakActive)
        {
            Toast("Leave the active rescue before entering the Coast Cup.");
            return false;
        }
        // Reuse dispatch's crew-safe transfer and floating-origin handling, including remote campaigns.
        if (!StageRescueFlight())
            return false;
        rallyPlanet = rescuePlanet;
        rallyOwner = voyager;
        var start = DawnportRallyCourse.World(rallyPlanet, RallyGridMetres, RallyGridLane, .95f);
        var ahead =
            DawnportRallyCourse.World(rallyPlanet, RallyGridMetres + 1, RallyGridLane, .95f)
            - start;
        Vector3 up = (start - rallyPlanet.body.P).normalized;
        player = Make(start, Vector3.zero);
        shipRotation = desiredRotation = Quaternion.LookRotation(
            PlanetExpedition.SurfaceTangent(up, ahead),
            up
        );
        rocket.SetPositionAndRotation(start, shipRotation);
        wheelsRequested = true;
        wheelDeployment = 1;
        roverDrive = roverSteer = roverCameraYaw = 0;
        roverCameraPitch = 14;
        roverBrake = true;
        landingAssist = cruising = cruiseBraking = false;
        voyager.stormbreak.StandDown();
        voyager.rally.Begin();
        expedition.Status(player);
        RoverPose(0);
        cam.transform.SetPositionAndRotation(
            start - ShipForward * 9 + up * 3.5f,
            Quaternion.LookRotation(ShipForward - up * .15f, up)
        );
        ResumeFlight();
        chapterBanner = toastTime = 0;
        SaveCampaign();
        return true;
    }

    public void AbandonRally()
    {
        if (voyager == null || voyager.rally.phase == RallyPhase.Idle)
            return;
        voyager.rally.StandDown();
        SaveCampaign();
    }

    void ClearRallyPresentation()
    {
        if (rallyTrafficRoot != null)
            Destroy(rallyTrafficRoot.gameObject);
        rallyTrafficRoot = null;
        for (int i = 0; i < rivalRigs.Length; i++)
            rivalRigs[i] = null;
        rallyPlanet = null;
        rallyOwner = null;
        practiceClock = 0;
    }

    bool FindRallyPlanet()
    {
        if (voyager == null || expedition == null)
            return false;
        if (
            rallyOwner == voyager
            && rallyPlanet != null
            && rallyPlanet.root != null
            && expedition.planets.Contains(rallyPlanet)
        )
            return true;
        rallyOwner = voyager;
        rallyPlanet = expedition.planets.Find(p => p.key == "HOME");
        return rallyPlanet != null;
    }

    static Vector2 CourseRight(Vector2 forward) => new Vector2(forward.y, -forward.x);

    static Vector2 RallyPlane(PlanetExpedition.Planet planet, Vector3 position) =>
        DawnportLayout.Coordinates(planet, position - planet.body.P);

    // Use an actual swept plane across the road. Standing on the stripe, crossing backwards, driving
    // through the neighboring gate, or discontinuously moving a ship cannot register a split.
    static bool CrossedRallyGate(int gate, Vector2 before, Vector2 now, float speed, float dt)
    {
        var d = DawnportRallyCourse.GateDistance(gate);
        var axis = DawnportRallyCourse.Tangent(d);
        var center = DawnportRallyCourse.Point(d);
        var motion = now - before;
        float start = Vector2.Dot(before - center, axis),
            advance = Vector2.Dot(motion, axis);
        if (
            start >= 0
            || advance < .001f
            || start + advance < 0
            || speed < .45f
            || motion.sqrMagnitude > Mathf.Pow(.55f + dt * (speed + 3) * 1.6f, 2)
        )
            return false;
        var intersect = before + motion * (-start / advance);
        return Mathf.Abs(Vector2.Dot(intersect - center, CourseRight(axis)))
            <= DawnportRallyCourse.HalfWidth(d) + .25f;
    }

    static float RaceDistance(int gates, float line)
    {
        float length = DawnportRallyCourse.Length;
        if (gates <= 0)
            return Mathf.Clamp(line > length * .5f ? line - length : line, -22, 0);
        if (gates >= RallyRecord.FinalGateCount)
            return RallyRecord.Laps * length;
        int current = (gates - 1) % DawnportRallyCourse.GateCount;
        float prev = DawnportRallyCourse.GateDistance(current);
        float next =
            current + 1 < DawnportRallyCourse.GateCount
                ? DawnportRallyCourse.GateDistance(current + 1)
                : length;
        float relative = Mathf.Repeat(line - prev + length * .5f, length) - length * .5f;
        return ((gates - 1) / DawnportRallyCourse.GateCount) * length
            + prev
            + Mathf.Clamp(relative, 0, next - prev);
    }

    void RallyPhysicsTick(float dt, Vector3 shipBefore)
    {
        if (!RallyActive || dt <= 0 || paused || VoyagerMenuOpen || voyagerRestoring)
            return;
        ref RallyRecord run = ref voyager.rally;
        if (health <= 0 || outcome != "" || inTidal)
        {
            FinishRallyEarly(RallyRetirement.LostVehicle);
            return;
        }
        if (!FindRallyPlanet())
        {
            FinishRallyEarly(RallyRetirement.LeftCourse);
            return;
        }
        if (!wheelsRequested || GroundActive)
        {
            FinishRallyEarly(RallyRetirement.LeftRover);
            return;
        }
        Vector3 at = Pos(player),
            velocity = Vel(player);
        var xy = RallyPlane(rallyPlanet, at);
        if (run.phase == RallyPhase.Countdown)
        {
            // Grid marshals hold all four cars on their starting positions until green.
            var start = DawnportRallyCourse.World(
                rallyPlanet,
                RallyGridMetres,
                RallyGridLane,
                .95f
            );
            player = Make(start, Vector3.zero);
            rallyPlayerMetres = RallyGridMetres;
            rallyPlayerLane = RallyGridLane;
            run.countdown = Mathf.Max(0, run.countdown - dt);
            if (run.countdown <= 0)
            {
                run.phase = RallyPhase.Racing;
                SaveCampaign();
            }
            return;
        }
        var previous = RallyPlane(rallyPlanet, shipBefore);
        run.elapsed = Mathf.Min(RallyRecord.TimeLimit, run.elapsed + dt);
        if (run.elapsed >= RallyRecord.TimeLimit)
        {
            FinishRallyEarly(RallyRetirement.TimeLimit);
            return;
        }
        float along = DawnportRallyCourse.Nearest(xy, out float lateral);
        rallyPlayerMetres = RaceDistance(run.gates, along);
        rallyPlayerLane = lateral;
        float distanceToRoad = Vector2.Distance(xy, DawnportRallyCourse.Point(along));
        run.offCourse = Mathf.MoveTowards(
            run.offCourse,
            distanceToRoad > 30 ? 12 : 0,
            dt * (distanceToRoad > 30 ? 1 : 2)
        );
        if (run.offCourse >= 12)
        {
            FinishRallyEarly(RallyRetirement.LeftCourse);
            return;
        }
        float speed = velocity.magnitude;
        for (int i = 0; i < RallyRecord.Rivals; i++)
            DriveRival(ref run, i, speed, dt);
        ResolveRallyTraffic(ref run, along, dt);
        int gate = run.gates % DawnportRallyCourse.GateCount;
        if (
            !RoverReady
            || !CrossedRallyGate(gate, previous, xy, speed, dt)
            || !DawnportRallyCourse.SampleRoad(rallyPlanet, at, out var road, out var normal)
            || Mathf.Abs(Vector3.Dot(at - road, normal) - .95f) > 1.0f
        )
            return;
        int place = 1;
        foreach (var rival in run.drivers)
            if (rival.finishTime > 0)
                place++;
        run.Cross(place);
        rallyPlayerMetres = RaceDistance(run.gates, along);
        if (run.phase == RallyPhase.Finished)
        {
            civilization.alloy = Mathf.Min(1000000, civilization.alloy + run.rewardAlloy);
            civilization.science = Mathf.Min(1000000, civilization.science + run.rewardScience);
        }
        SaveCampaign();
    }

    void FinishRallyEarly(RallyRetirement reason)
    {
        voyager.rally.Retire(reason);
        SaveCampaign();
    }

    void ResolveRallyTraffic(ref RallyRecord run, float along, float dt)
    {
        var tangent = DawnportRallyCourse.Tangent(along);
        var forward = DawnportLayout.Right * tangent.x + DawnportLayout.Forward * tangent.y;
        Vector3 up = (Pos(player) - rallyPlanet.body.P).normalized;
        var right = Vector3.Cross(up, forward).normalized;
        for (int i = 0; i < run.drivers.Length; i++)
        {
            ref RallyDriver other = ref run.drivers[i];
            float ahead = other.metres - rallyPlayerMetres,
                side = rallyPlayerLane - other.lane;
            if (other.finishTime > 0 || Mathf.Abs(ahead) > 3.2f || Mathf.Abs(side) > 2.15f)
                continue;
            float direction =
                Mathf.Abs(side) > .05f ? Mathf.Sign(side)
                : i % 2 == 0 ? -1
                : 1;
            float pressure =
                (2.15f - Mathf.Abs(side)) * Mathf.Clamp01((3.5f - Mathf.Abs(ahead)) / 1.5f);
            // Soft side contact deflects both vehicles and scrubs closing speed. The native player
            // continues integrating the impulse; neither car snaps to a different position.
            Vector3 delta = right * (direction * pressure * 5.4f * dt);
            if (ahead >= 0)
                delta -=
                    forward
                    * Mathf.Clamp(Vector3.Dot(Vel(player), forward) - other.speed, 0, 4)
                    * dt
                    * 1.5f;
            player.vx += delta.x;
            player.vy += delta.y;
            player.vz += delta.z;
            float shoulder = DawnportRallyCourse.HalfWidth(other.metres) - 1.45f;
            other.lane = Mathf.Clamp(other.lane - direction * pressure * dt, -shoulder, shoulder);
        }
    }

    void DriveRival(ref RallyRecord run, int index, float playerSpeed, float dt)
    {
        ref RallyDriver racer = ref run.drivers[index];
        if (racer.finishTime > 0)
            return;
        float s = racer.metres;
        var heading = DawnportRallyCourse.Tangent(s);
        float nearBend =
            -Vector2.SignedAngle(heading, DawnportRallyCourse.Tangent(s + 12f))
            * Mathf.Deg2Rad
            / 12f;
        float farBend =
            -Vector2.SignedAngle(
                DawnportRallyCourse.Tangent(s + 10),
                DawnportRallyCourse.Tangent(s + 31)
            )
            * Mathf.Deg2Rad
            / 21f;
        float curve = Mathf.Max(Mathf.Abs(nearBend), Mathf.Abs(farBend) * .88f);
        float cornerLimit = Mathf.Sqrt(RivalGrip[index] / Mathf.Max(.002f, curve));
        float target = Mathf.Min(RivalPace[index], cornerLimit);
        float usable = Mathf.Max(1, DawnportRallyCourse.HalfWidth(s) - 1.65f);
        float laneTarget = Mathf.Clamp(
            nearBend * 63 - farBend * 29 + (index - 1) * .66f,
            -usable * .8f,
            usable * .8f
        );
        // The inside line is quickest on a clear apex. Behind another driver, choose open tarmac
        // and lift until the wide vehicles actually have room to pass side by side.
        for (int car = -1; car < RallyRecord.Rivals; car++)
        {
            if (car == index)
                continue;
            float otherMetres = car < 0 ? rallyPlayerMetres : run.drivers[car].metres;
            float gap = otherMetres - s;
            if (gap < -.8f || gap > 17)
                continue;
            float otherLane = car < 0 ? rallyPlayerLane : run.drivers[car].lane;
            float otherSpeed = car < 0 ? playerSpeed : run.drivers[car].speed;
            float separation = racer.lane - otherLane;
            if (Mathf.Abs(separation) > 3.4f && Mathf.Abs(laneTarget - otherLane) > 2.9f)
                continue;
            float side =
                Mathf.Abs(separation) > .55f ? Mathf.Sign(separation)
                : otherLane > .3f ? -1
                : otherLane < -.3f ? 1
                : index % 2 == 0 ? 1
                : -1;
            laneTarget = Mathf.Clamp(otherLane + side * 3.55f, -usable, usable);
            if (gap < 8 && Mathf.Abs(separation) < 2.75f)
                target = Mathf.Min(target, Mathf.Max(1.4f, otherSpeed + (gap - 5) * 1.6f));
        }
        float oldSpeed = racer.speed,
            oldLane = racer.lane;
        racer.lane = Mathf.MoveTowards(racer.lane, laneTarget, dt * (1.8f + racer.speed * .09f));
        // Bluefin qualifies on pole and has a shorter first gear. Cinder and Mistral
        // carry different corner speeds. The field keeps its own pace even if the player falls back.
        float drive =
            index == 0
                ? Mathf.Lerp(12.7f, 5.2f, Mathf.InverseLerp(8, 17, racer.speed))
                : 6.8f + index * .35f;
        racer.speed = Mathf.MoveTowards(
            racer.speed,
            target,
            dt * (target < racer.speed ? 8.9f : drive)
        );
        // Follow the spline using actual lane arc length through a corner.
        float laneScale = Mathf.Clamp(1 - nearBend * racer.lane, .74f, 1.30f);
        float moved = (racer.speed + oldSpeed) * .5f * dt / laneScale;
        racer.metres += moved;
        racer.steer = Mathf.Clamp(
            nearBend * 10.4f + (racer.lane - oldLane) / Mathf.Max(dt, .001f) * .14f,
            -1,
            1
        );
        racer.braking = target < oldSpeed - .35f;
        float finish = RallyRecord.Laps * DawnportRallyCourse.Length;
        if (racer.metres >= finish)
        {
            racer.finishTime = run.elapsed - dt * (racer.metres - finish) / Mathf.Max(.001f, moved);
            racer.metres = finish;
            racer.speed = 0;
            racer.braking = true;
        }
    }

    static bool Ahead(
        float other,
        float otherTime,
        int otherGrid,
        float meters,
        float time,
        int grid
    )
    {
        if (time > 0)
            return otherTime > 0
                && (Mathf.Abs(otherTime - time) < .0001f ? otherGrid < grid : otherTime < time);
        return otherTime > 0
            || (Mathf.Abs(other - meters) < .01f ? otherGrid < grid : other > meters);
    }

    public bool TryRallyFrame(out RallyFrame f)
    {
        f = default;
        if (voyager == null || voyager.rally.phase == RallyPhase.Idle || !FindRallyPlanet())
            return false;
        var run = voyager.rally;
        int next = run.gates % DawnportRallyCourse.GateCount;
        float dist = DawnportRallyCourse.GateDistance(next);
        var playerAt = Pos(player);
        float along = DawnportRallyCourse.Nearest(RallyPlane(rallyPlanet, playerAt), out _);
        float progress = RaceDistance(run.gates, along);
        float playerTime = run.phase == RallyPhase.Finished ? run.elapsed : 0;
        float foremost = float.MinValue;
        int place = 1;
        for (int i = 0; i < RallyRecord.Rivals; i++)
        {
            var racer = run.drivers[i];
            if (Ahead(racer.metres, racer.finishTime, i + 1, progress, playerTime, 0))
                place++;
            foremost = Mathf.Max(foremost, racer.metres);
            int position = Ahead(progress, playerTime, 0, racer.metres, racer.finishTime, i + 1)
                ? 2
                : 1;
            for (int j = 0; j < RallyRecord.Rivals; j++)
                if (
                    j != i
                    && Ahead(
                        run.drivers[j].metres,
                        run.drivers[j].finishTime,
                        j + 1,
                        racer.metres,
                        racer.finishTime,
                        i + 1
                    )
                )
                    position++;
            rallyRivals[i] = RivalPose(i, racer, position);
        }
        var gateAt = DawnportRallyCourse.World(rallyPlanet, dist, 0, 2);
        f = new RallyFrame
        {
            phase = run.phase,
            reason = run.reason,
            place = playerTime > 0 ? run.lastPlace : place,
            lap = Mathf.Clamp(
                1 + Mathf.Max(0, run.gates - 1) / DawnportRallyCourse.GateCount,
                1,
                RallyRecord.Laps
            ),
            laps = RallyRecord.Laps,
            nextGate = next,
            gateCount = DawnportRallyCourse.GateCount,
            gates = run.gates,
            finishes = run.finishes,
            wins = run.wins,
            bestPlace = run.bestPlace,
            rewardAlloy = run.rewardAlloy,
            rewardScience = run.rewardScience,
            countdown = run.countdown,
            elapsed = run.elapsed,
            lapTime = run.elapsed - run.lapStart,
            lastLap = run.lastLap,
            bestRace = run.bestRace,
            bestLap = run.bestLap,
            progress =
                run.phase == RallyPhase.Finished
                    ? 1
                    : Mathf.Repeat(Mathf.Max(0, progress), DawnportRallyCourse.Length)
                        / DawnportRallyCourse.Length,
            speed = Vel(player).magnitude,
            distanceToGate = Vector3.Distance(playerAt, gateAt),
            gapToLeader = Mathf.Max(0, foremost - progress),
            lead = Mathf.Max(0, progress - foremost),
            length = DawnportRallyCourse.Length,
            offCourse = run.offCourse,
            gatePosition = gateAt,
            gateForward = (
                DawnportRallyCourse.World(rallyPlanet, dist + 1, 0, 2) - gateAt
            ).normalized,
            up = (gateAt - rallyPlanet.body.P).normalized,
            rivals = rallyRivals,
        };
        return true;
    }

    RallyRivalFrame RivalPose(int index, RallyDriver rival, int place)
    {
        float s = rival.metres,
            lane = rival.lane;
        if (rival.finishTime > 0)
        {
            float coast = Mathf.Clamp(voyager.rally.elapsed - rival.finishTime, 0, 3.4f);
            s += coast * (15.5f - coast * 2.25f);
            lane = Mathf.Lerp(lane, (index - 1) * 3, coast / 3.4f);
            rival.speed = Mathf.Max(0, 15.5f - coast * 4.5f);
        }
        var at = DawnportRallyCourse.World(rallyPlanet, s, lane, .95f);
        var ahead = DawnportRallyCourse.World(rallyPlanet, s + 1, lane, .95f);
        var across = DawnportRallyCourse.World(rallyPlanet, s, lane + 1, .95f);
        var f = (ahead - at).normalized;
        var up = Vector3.Cross(f, across - at).normalized;
        if (Vector3.Dot(up, at - rallyPlanet.body.P) < 0)
            up = -up;
        return new RallyRivalFrame
        {
            name = RivalNames[index],
            livery = index,
            place = place,
            position = at,
            forward = f,
            up = up,
            speed = rival.speed,
            steer = rival.steer,
            braking = rival.braking,
            finished = rival.finishTime > 0,
            metres = rival.metres,
        };
    }

    void RallyPresentationTick(float dt)
    {
        bool racing = voyager != null && voyager.rally.phase != RallyPhase.Idle;
        bool practice = false;
        if (
            !racing
            && voyager != null
            && campaignStarted
            && (RoverReady || GroundActive)
            && FindRallyPlanet()
        )
        {
            var local = (GroundActive ? expedition.Focus : Pos(player)) - rallyPlanet.body.P;
            if (DawnportLayout.Near(rallyPlanet, local, 400))
            {
                var xy = DawnportLayout.Coordinates(rallyPlanet, local);
                float near = DawnportRallyCourse.Nearest(xy, out _);
                practice = (xy - DawnportRallyCourse.Point(near)).sqrMagnitude < 85 * 85;
            }
        }
        if (!racing && !practice)
        {
            if (rallyTrafficRoot != null && rallyTrafficRoot.gameObject.activeSelf)
                rallyTrafficRoot.gameObject.SetActive(false);
            return;
        }
        if (!FindRallyPlanet())
            return;
        if (rallyTrafficRoot == null)
        {
            rallyTrafficRoot = new GameObject("Coast Cup / coastal rally traffic").transform;
            for (int i = 0; i < rivalRigs.Length; i++)
                rivalRigs[i] = RoverView.CreateRival(rallyTrafficRoot, i);
        }
        if (!rallyTrafficRoot.gameObject.activeSelf)
            rallyTrafficRoot.gameObject.SetActive(true);
        float animationDelta = paused || VoyagerMenuOpen ? 0 : Mathf.Clamp(dt, 0, .1f);
        practiceClock = Mathf.Repeat(practiceClock + animationDelta, 100000);
        for (int i = 0; i < rivalRigs.Length; i++)
        {
            bool visible = racing || i < 2;
            RallyDriver driver = racing
                ? voyager.rally.drivers[i]
                : new RallyDriver
                {
                    metres =
                        practiceClock * (8.5f + i * .8f) + i * DawnportRallyCourse.Length * .43f,
                    lane = i == 0 ? -1.9f : 1.9f,
                    speed = 8.5f + i * .8f,
                };
            var view = RivalPose(i, driver, 0);
            rivalRigs[i]
                .PoseRival(
                    view.position,
                    view.forward,
                    view.up,
                    view.speed,
                    view.steer,
                    view.braking,
                    animationDelta,
                    visible
                );
        }
    }
}
