using System;
using UnityEngine;
using Fx = RiftEffects;
using Key = PilotInput.Button;
using Kind = RiftEffects.Shape;

public sealed partial class DefenseGame
{
    // Each round is a fresh branch of the ordinary world. Never serialize a
    // staged trial into one of the pilot's three campaign slots.
    sealed class Trial
    {
        internal readonly TidalChain swing = new();
        public int realm;
        public bool empowered,
            reinforced;
        public int round,
            wave,
            selected,
            combo,
            total,
            perfect;
        public float approachLens,
            duelLens;
        public float age,
            charge,
            guard,
            lockout,
            flux,
            streak,
            hitPose,
            evade,
            clear,
            guardDelay,
            talk,
            travel;
        public bool victory,
            finished,
            rayHeld,
            clean;
        public string last = "",
            name = "",
            title = "";
        public Vector3 up,
            forward,
            center,
            look,
            dash;
        public SurfaceOperations.Foe mark,
            chargeWitness;
        public CivilUnit vessel;
        public CivilizationModel.War war;
        public bool Orbit => round == 3;
        public bool Locked => Orbit ? vessel != null && vessel.HP > 0 : mark != null && !mark.dead;
        public int attacks,
            foeCount,
            patterns,
            nodes;
        public float omen,
            nextHazard = .86f;
        public readonly Vector3[] nodesAt = new Vector3[7];
    }

    Trial rift;
    RiftBasin basin;
    float outsideFarPlane;
    PlanetTerrainLOD terrainBelowBasin;
    RiftCourier courier;
    bool InTrial => rift != null;
    internal bool RealmBattle => rift != null && rift.realm > 0;
    internal bool ArenaBattle => InTrial && !rift.Orbit;
    Vector3 PilotPoint => GroundActive ? expedition.Focus : Pos(player);
    Vector3 LockPoint =>
        rift.Orbit ? Pos(rift.vessel.state) : surface.Thorax(rift.mark) + rift.up * .12f;

    Vector3 TrackingPoint
    {
        get
        {
            var live = LockPoint;
            if (!rift.Orbit && rift.mark?.anticipation != null)
                return rift.mark.anticipation.Sight(rift.age, live);
            return live;
        }
    }

    void StartTrial(int round = 0, int realm = 0, bool empowered = false)
    {
        int ownedSlot = slotSelection;
        NewCampaign(ownedSlot, 0, true);
        rift = new Trial
        {
            round = realm > 0 ? (realm - 1) % 3 : round,
            realm = realm,
            empowered = empowered,
            flux = realm > 1 && !empowered ? 69 : 18,
            up = Vector3.up,
        };
        var t = rift;
        paused = false;
        outcome = "";
        civilFilmCamera = storyPhoto = false;
        invulnerable = 1;
        PrepareTrial(t);
        if (!InTrial)
            return;
        foreach (var a in agents)
        {
            a.root.gameObject.SetActive(false);
            a.trail.enabled = false;
        }
        chapterBanner = toastTime = 0;
        voyagerAudio?.PrepareSunward();
        Controls.SuppressUntilNeutral();
        ResumeFlight();
        TrialCamera(t, 0, true);
    }

    void PrepareTrial(Trial t)
    {
        if (t.Orbit)
        {
            expedition.ResetCrew();
            ResetRover();
            civilization.colonies.Add(
                new CivilizationModel.Colony
                {
                    key = ports[0].key,
                    port = 0,
                    anchor = Vector3.up,
                    population = 120,
                }
            );
            civilization.fleet = 6;
            voyager.chapter = 11;
            civilization.dysonBuilt = 8;
            BeginFlagshipAssault();
            t.war = civilization.wars.Find(w => w.flagship && !w.resolved);
            if (t.war == null)
            {
                LeaveTrial();
                return;
            }
            t.war.travel = 0;
            t.war.routed = true;
            for (int i = 0; i < t.war.friendly.Length; i++)
                t.war.friendly[i] = 235;
            var port = ports[t.war.target];
            var battle = CivilBattleGlobal(t.war);
            t.up = (battle - port.global).normalized;
            var side = PlanetExpedition.SurfaceTangent(t.up, Vector3.right);
            t.forward = Vector3.Cross(t.up, side).normalized;
            var destination = battle - OriginGlobal;
            player = Make(destination - t.forward * 117 + t.up * 147, Vector3.zero);
            shipRotation = desiredRotation = Quaternion.LookRotation(t.forward, t.up);
            FloatingOrigin();
            Stream(true);
            t.center = battle - OriginGlobal;
            civilization.blueprint = 2;
            ApplyCivilHull();
            HideLegacyHull();
            courier = new RiftCourier();
            rocket.SetPositionAndRotation(Pos(player), shipRotation);
            courier.Fly(rocket, 0, .31f, 0, 0);
            CivilWarTick(.01f);
            t.name = "ORBITAL FRONT";
            t.title = "Break the Ark";
        }
        else
        {
            var port =
                t.realm > 0
                    ? ports[RealmIndex(t.realm)]
                    : ports[
                        t.round == 0 ? 12
                        : t.round == 1 ? 1
                        : 2
                    ];
            LandAtArchive(port);
            var site = storyStation.Planet.storySite;
            t.up = site.Up;
            t.forward = site.Forward;
            t.center = storyStation.World(new Vector2(0, -5), 1.15f);
            MoveSurveyCrew(storyStation.World(new Vector2(0, -13), 1.15f));
            surface.PrepareHunt();
            storyStation.Root.gameObject.SetActive(false);
            foreach (var buddy in expedition.Companions)
                buddy.gameObject.SetActive(false);
            basin = new RiftBasin(
                site,
                surface.Planet.body.P,
                t.round,
                t.realm,
                preferences.DisplayPreset
            );
            // The closed sky is 154 metres from the basin origin. Allow room
            // for bounds, the longest camera boom and a moving pilot.
            terrainBelowBasin = surface.Planet.lod;
            if (terrainBelowBasin)
                terrainBelowBasin.CoverWithBasin(true);
            outsideFarPlane = cam.farClipPlane;
            cam.farClipPlane = Mathf.Min(outsideFarPlane, 238);
            SpawnWave(t);
            t.name = port.name;
            t.title =
                t.realm > 0
                    ? (
                        t.empowered ? "Fury pact"
                        : t.realm > 1 ? "Surge pact"
                        : "Roost of thorns"
                    )
                    : t.round switch
                    {
                        0 => "The thorn court",
                        1 => "Under the glass",
                        _ => "Frost in the lungs",
                    };
        }
        health = HullMaximum;
        invulnerable = 1.1f;
        landingAssist = cruising = cruiseBraking = false;
        expedition.Status(player);
        Acquire(t, false);
        t.look = t.forward;
    }

    void SpawnWave(Trial t)
    {
        if (t.realm > 0)
        {
            BeginRoost(t);
            return;
        }
        t.wave++;
        var side = Vector3.Cross(t.up, t.forward);
        void Spawn(int kind, float x, float z)
        {
            var foe = surface.Spawn(kind, t.center + side * x + t.forward * z);
            if (foe == null)
                return;
            foe.view.root.rotation = Quaternion.LookRotation(-t.forward, t.up);
            foe.cooldown = 0.8f + Mathf.Abs(x) * .11f;
            foe.nextOmen = .4f + Mathf.Abs(x) * .12f;
            foe.hp = foe.maxHp = foe.maxHp * (kind == 2 ? 1.47f : 1.8f);
        }
        if (t.wave == 1)
        {
            Spawn(0, -3.3f, 2.5f);
            Spawn(1, 5.4f, 9);
            if (t.round >= 1)
                Spawn(0, 6.6f, -3.5f);
        }
        else
        {
            t.nextHazard = 4.25f;
            Spawn(2, 0, 10);
            if (t.round == 2)
                Spawn(1, -7, 5);
            GroundHeal(27);
            Plasma.Emit(Kind.Rift, t.center + t.forward * 8, t.center, t.up, Fx.Violet, 7, .95f);
        }
        t.clear = 0;
        t.mark = null;
    }

    void LeaveTrial()
    {
        campaignStarted = false;
        rift = null;
        surface.Scripted = false;
        expedition.ResetCrew();
        surface.Sync();
        civilFilmCamera = storyPhoto = false;
        RevealLegacyHull();
        EndRiftArt();
        outcome = "";
        OpenVoyager(VoyagerPanel.Home);
        Controls.SuppressUntilNeutral();
    }

    void Acquire(Trial t, bool next)
    {
        int count = t.Orbit ? civilUnits.Count : surface.Current.foes.Count;
        int alive = 0,
            current = -1,
            first = -1,
            after = -1;
        float nearest = float.MaxValue;
        for (int i = 0; i < count; i++)
        {
            if (t.Orbit)
            {
                if (!civilUnits[i].enemy || civilUnits[i].HP <= 0)
                    continue;
                if (civilUnits[i] == t.vessel)
                    current = i;
            }
            else
            {
                if (surface.Current.foes[i].dead)
                    continue;
                if (surface.Current.foes[i] == t.mark)
                    current = i;
            }
            if (first < 0)
                first = i;
            if (current >= 0 && i > current && after < 0)
                after = i;
            alive++;
            float dist = (
                (t.Orbit ? Pos(civilUnits[i].state) : surface.World(surface.Current.foes[i]))
                - PilotPoint
            ).sqrMagnitude;
            if (dist < nearest)
            {
                nearest = dist;
                t.selected = i;
            }
        }
        t.foeCount = alive;
        if (alive == 0)
        {
            t.mark = null;
            t.vessel = null;
            return;
        }
        if (current >= 0)
            t.selected = next ? (after >= 0 ? after : first) : current;
        if (t.Orbit)
            t.vessel = civilUnits[t.selected];
        else
            t.mark = surface.Current.foes[t.selected];
    }

    bool TrialInput()
    {
        var t = rift;
        Controls.Poll();
        if (Controls.Disconnected && (!automatedPlayback || Controls.TestDevice != null))
        {
            paused = true;
            Controls.SuppressUntilNeutral();
        }
        if (PadDown(Key.Options) || GameKeyDown(KeyCode.Escape))
        {
            paused = !paused;
            t.rayHeld = false;
            t.charge = 0;
            if (!paused)
                ResumeFlight();
            Controls.SuppressUntilNeutral();
            return true;
        }
        if ((paused || t.finished) && (PadDown(Key.Circle) || GameKeyDown(KeyCode.Backspace)))
        {
            LeaveTrial();
            return true;
        }
        if (
            !paused
            && t.finished
            && t.victory
            && t.realm > 0
            && (PadDown(Key.Triangle) || GameKeyDown(KeyCode.T))
        )
        {
            StartTrial(realm: t.realm + 1, empowered: true);
            return true;
        }
        if (paused || t.finished)
        {
            if (PadDown(Key.Cross) || GameKeyDown(KeyCode.Return))
            {
                if (t.finished && t.realm > 0)
                    StartTrial(
                        realm: t.victory ? t.realm + 1 : t.realm,
                        empowered: !t.victory && t.empowered
                    );
                else if (t.finished)
                    StartTrial(t.victory ? (t.round + 1) % 4 : t.round);
                else
                {
                    paused = false;
                    ResumeFlight();
                    Controls.SuppressUntilNeutral();
                }
            }
            return true;
        }
        return false;
    }

    void TrialTick(float elapsed)
    {
        if (TrialInput())
            return;
        var t = rift;
        float dt = Mathf.Clamp(elapsed, 0, .08f);
        if (PadDown(Key.Left) || GameKeyDown(KeyCode.V))
            t.clean = !t.clean;
        t.age += dt;
        simSeconds += dt;
        invulnerable = Mathf.Max(0, invulnerable - dt);
        flash = Mathf.Max(0, flash - dt * 4);
        bool next = PadDown(Key.R3) || GameKeyDown(KeyCode.Tab);
        Acquire(t, next);
        t.swing.linger = next ? 0 : Mathf.Max(0, t.swing.linger - dt);
        var planar =
            t.swing.linger > 0
                ? PlanetExpedition.SurfaceTangent(t.up, t.swing.breakPoint - PilotPoint)
            : t.Locked ? PlanetExpedition.SurfaceTangent(t.up, TrackingPoint - PilotPoint)
            : t.look;
        t.look = Vector3.Slerp(t.look, planar, 1 - Mathf.Exp(-11 * dt));
        var side = Vector3.Cross(t.up, t.look).normalized;
        var move = Vector2.ClampMagnitude(
            Controls.Move
                + new Vector2(
                    (GameKey(KeyCode.D) ? 1 : 0) - (GameKey(KeyCode.A) ? 1 : 0),
                    (GameKey(KeyCode.W) ? 1 : 0) - (GameKey(KeyCode.S) ? 1 : 0)
                ),
            1
        );
        if (move.sqrMagnitude > .04f)
            t.swing.linger = 0;
        var walk = side * move.x + t.look * move.y;
        TrialActions(t, dt, walk);
        if (t.realm > 0)
            Reinforce(t);
        TrialHazards(t, dt);
        Vector3 boundary = Vector3.ProjectOnPlane(t.center - PilotPoint, t.up);
        if (!t.Orbit)
            walk = RiftBasin.FollowRim(boundary, walk);
        else if (boundary.magnitude > 260)
            walk = Vector3.ClampMagnitude(
                walk + boundary.normalized * (boundary.magnitude - 260) * 1.24f,
                1
            );
        if (t.Orbit)
        {
            Vector3 to = t.Locked ? LockPoint - Pos(player) : t.look;
            desiredRotation = Quaternion.LookRotation(to.normalized, t.up);
            shipRotation = Quaternion.Slerp(shipRotation, desiredRotation, 1 - Mathf.Exp(-6 * dt));
            float level =
                Vector3.Dot(t.center - Pos(player), t.up) + 106 + 39 * Mathf.Cos(t.age * .34f);
            var aim = walk * 58 + t.up * Mathf.Clamp(level * 1.6f, -24, 24);
            if (t.evade > 0)
                aim = t.dash * 118;
            float left = dt;
            while (left > .00001f)
            {
                float h = Mathf.Min(.01f, left);
                Step(
                    ref player,
                    (Vector3.ClampMagnitude((aim - Vel(player)) * 6, 440) - Gravity(Pos(player)))
                        / .9f,
                    h
                );
                left -= h;
            }
            rocket.SetPositionAndRotation(Pos(player), shipRotation);
            civilization.seconds += dt;
            courier.Fly(
                rocket,
                preferences.motion ? move.x * 25 + Vector3.Dot(t.dash, side) * t.evade * 101 : 0,
                Mathf.Clamp01(.16f + Vel(player).magnitude / 91 + t.evade),
                t.age,
                dt
            );
            CivilWarTick(dt);
        }
        else
        {
            if (t.Locked)
                expedition.SetAim(TrackingPoint);
            expedition.ScriptWalk(walk);
            expedition.Sprinting = move.magnitude > .62f;
            expedition.CombatPose(false, 0, false, Vector3.zero);
            accumulator += dt;
            bool posed = accumulator >= .01f;
            while (accumulator >= .01f)
            {
                accumulator -= .01f;
                expedition.BrakeAtRim(t.center, t.up);
                expedition.FootStep(.01f);
                if (
                    t.mark != null
                    && t.mark.kind == 2
                    && !t.mark.dead
                    && (t.mark.dragon == null || t.mark.dragon.height < 1)
                )
                {
                    var center = surface.World(t.mark);
                    var away = Vector3.ProjectOnPlane(expedition.Focus - center, t.up);
                    float clearance =
                        surface.HuntSize(t.mark)
                        * (t.mark.dragon == null ? 1.33f : t.mark.view.BillReach - .18f);
                    if (away.sqrMagnitude < clearance * clearance && away.sqrMagnitude > .001f)
                    {
                        var projected = center + away.normalized * clearance;
                        // The player can be between a landing creature and the
                        // edge. Share the correction instead of pinning them
                        // against the outer cliffs or snapping them sideways.
                        var outward = Vector3.ProjectOnPlane(projected - t.center, t.up);
                        float excess = outward.magnitude - RiftBasin.Radius;
                        if (excess > 0)
                        {
                            var correction = outward.normalized * excess;
                            projected -= correction;
                            var moved = surface.GroundPoint(
                                center - correction,
                                1.15f + (t.mark.dragon?.height ?? 0)
                            );
                            t.mark.local = moved - surface.Planet.body.P;
                        }
                        expedition.ResolveStructure(surface.GroundPoint(projected, 1.15f));
                    }
                }
                foreach (var enemy in surface.Current.foes)
                    enemy.anticipation?.Step(surface, enemy, t.center, 0.01f);
                surface.Step(.01f);
            }
            surface.Tick(dt, true);
            expedition.CombatPose(false, 0, false, Vector3.zero);
            if (t.swing.Active && (t.swing.target != t.mark || !t.Locked))
                t.swing.Cancel();
            if (t.swing.Active)
                PlaySwing(t, posed);
            else if (posed)
                PoseRiftHands(t);
            basin?.Tick(
                expedition.Focus,
                cam.transform.position,
                t.age,
                t.hitPose,
                surface.Current.foes
            );
        }
        expedition.Status(player);
        if (health <= 0 || t.Orbit && t.war.resolved && !t.war.won)
        {
            t.finished = true;
            t.victory = false;
        }
        else if (t.Orbit ? t.war.resolved && t.war.won : surface.LiveCount == 0)
        {
            t.clear += dt;
            if (t.clear > 1.15f)
            {
                if (!t.Orbit && t.wave == 1)
                    SpawnWave(t);
                else
                {
                    t.finished = true;
                    t.victory = true;
                    if (t.realm > 0)
                        RecordRealm(t.realm);
                }
            }
        }
        Acquire(t, false);
        if (t.Orbit)
            CameraTick(shipRotation, 0);
        TrialCamera(t, dt, false);
        StepFlightPresentation(dt);
        PresentRift(dt);
        voyagerAudio?.Tick(
            dt,
            true,
            !t.Orbit,
            expedition.Sprinting,
            expedition.Speed,
            false,
            t.Orbit ? Vel(player).magnitude : 0,
            t.Orbit ? .62f : 0,
            expedition.Density,
            false,
            cam.transform.position,
            0
        );
    }

    void TrialCamera(Trial t, float dt, bool cut)
    {
        Vector3 up = t.up,
            side = Vector3.Cross(up, t.look).normalized;
        Vector3 a = PilotPoint,
            b = t.swing.linger > 0 ? t.swing.breakPoint
            : t.Locked ? TrackingPoint
            : a + t.look * (t.Orbit ? 175 : 8);
        var sight = (b - a).normalized;
        bool lively = preferences == null || preferences.motion;
        var attack = !t.Orbit && t.Locked ? t.mark.cast : null;
        float focus = attack != null && lively ? attack.Emphasis : 0;
        t.approachLens = Mathf.Lerp(t.approachLens, focus, cut ? 1 : 1 - Mathf.Exp(-7 * dt));
        float beat = t.approachLens;
        float impact =
            !lively || attack == null
                ? 0
                : Mathf.Sin(attack.releaseAge * 24) * Mathf.Exp(-attack.releaseAge * 9);
        float kick = lively ? Mathf.Clamp01(t.hitPose / .32f) : 0;
        var target = t.Orbit ? Vector3.Lerp(a, b, .79f) : Vector3.Lerp(a, b, .48f) + up * .48f;
        float gap = Vector3.Distance(a, b);
        bool giant = !t.Orbit && t.mark?.kind == 2;
        if (giant)
            target = Vector3.Lerp(a, b, .56f) + up * .49f;
        var eye = t.Orbit
            ? a - sight * (23 + kick * 4) + side * 4.35f + up * 4.45f
            : a
                - t.look * (5.45f + kick * .69f)
                + side * Mathf.Lerp(3.3f, 1.75f, Mathf.InverseLerp(3, 19, gap))
                + up * 1.83f;
        // Open a side angle on a close exchange without moving the aim axis.
        float duel =
            lively && !giant && !t.Orbit && t.Locked && t.swing.Active
                ? 1 - Mathf.InverseLerp(4, 7, gap)
                : 0;
        t.duelLens = Mathf.Lerp(t.duelLens, duel, cut ? 1 : 1 - Mathf.Exp(-6 * dt));
        if (!giant && !t.Orbit)
        {
            eye += (t.look * 2.45f + side * 1.23f - up * .86f) * t.duelLens;
            target -= up * .23f * t.duelLens;
        }
        if (giant)
        {
            float size = surface.HuntSize(t.mark);
            float lift = Mathf.Clamp01((t.mark.dragon?.height ?? 0) / 10);
            // Leave the pilot in frame as the dragon climbs through the top third.
            // Close shoulder perspective on the approach. Give the pilot more room
            // to read the ground when the boss rises above the horizon.
            float boom = 5.96f + size * .43f + 3.1f * lift;
            if (t.mark.dragon == null)
            {
                // The forest crown extends well in front of the lock point.
                float near = 1 - Mathf.InverseLerp(11, 21, gap);
                // Include the sculpted shoulder span and the extended forepaws.
                boom += near * ((t.round == 0 ? 6.45f : 4.37f) + .34f * size);
                target += up * near * (t.round == 1 ? .46f : 1.48f);
            }
            else
            {
                // Keep the pilot and snout on screen together on a steep overflight.
                // The rig may turn before the target's navigation point does.
                Vector3 snout = t.mark.view.Mouth;
                float overhead =
                    lift
                    * (
                        1
                        - Mathf.InverseLerp(6, 20, Vector3.ProjectOnPlane(snout - a, up).magnitude)
                    );
                boom += overhead * (2.6f + .44f * size);
                target = Vector3.Lerp(target, snout + up * .35f, .28f * overhead);
            }
            eye =
                a
                - t.look * (boom + kick * .55f)
                + side * (size * .53f + 1.17f)
                + up * (t.mark.dragon == null ? 3.16f : 1.66f + lift * .58f);
            target += up * (size * .135f - 2.03f * lift);
            // An unbroken over-shoulder shot. The attack drives the framing
            // without touching the player's heading, world clock or controls.
            float sign = attack?.hand ?? 0;
            eye +=
                side * (sign * beat * 1.11f)
                + up * (impact * .28f - beat * .36f)
                - t.look * (impact * .53f);
            target = Vector3.Lerp(target, t.mark.view.Mouth, beat * .13f);
        }
        if (!t.Orbit && t.wave == 2 && t.clear > 0)
        {
            float crane = lively ? Mathf.SmoothStep(0, 1, Mathf.Clamp01(t.clear * 1.4f)) : 1;
            eye = Vector3.Lerp(eye, a - t.look * 10.9f + side * 6 + up * 6.7f, crane);
            target = a + t.look * 3 + up * .45f;
        }
        if (!t.Orbit)
        {
            float h = expedition.Alt(eye);
            if (h < .82f)
                eye += up * (.82f - h);
            // Raise the boom over a third creature in the camera corridor.
            // Keep its feet, model, targeting and collision in the same place.
            var corridor = Vector3.ProjectOnPlane(eye - a, up);
            float clearance = 0;
            foreach (var other in surface.Current.foes)
            {
                if (other == t.mark || other.view == null || other.deadAge > 4.4f)
                    continue;
                var toBody = surface.Thorax(other) - a;
                float u = Vector3.Dot(toBody, corridor) / Mathf.Max(.01f, corridor.sqrMagnitude);
                if (u <= 0 || u > 1.46f)
                    continue;
                float width = surface.HuntSize(other);
                float corridorGap =
                    Vector3.ProjectOnPlane(toBody - corridor * u, up).magnitude / width;
                float weight =
                    1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.66f, 1.8f, corridorGap));
                weight *= Mathf.SmoothStep(0, 1, Mathf.Clamp01(u * 4));
                weight *= 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.95f, 1.46f, u));
                float above =
                    Vector3.Dot(toBody - (eye - a) * u, up) + width * (other.dead ? .73f : 1.32f);
                clearance = Mathf.Max(
                    clearance,
                    weight * Mathf.Clamp(above / Mathf.Max(u, .42f), 0, 5.9f)
                );
            }
            eye += up * clearance;
            if (basin != null)
                eye = basin.ClearBoom(a, eye);
            var ground = surface.GroundPoint(eye, .92f);
            if (Vector3.Dot(ground - eye, up) > 0)
                eye = ground;
        }
        // A moving camera can cross a wall during retargeting. Test the
        // interpolated point as well as the intended end of its boom.
        if (!t.Orbit)
        {
            // Trace the boom against the native height field. A ridge between
            // the player and camera can still obstruct a raised endpoint.
            float lift = 0;
            for (int k = 1; k <= 8; k++)
            {
                float u = k / 8f;
                Vector3 test = Vector3.Lerp(a, eye, u);
                lift = Mathf.Max(
                    lift,
                    Vector3.Dot(surface.GroundPoint(test, Mathf.Lerp(.63f, 1.58f, u)) - test, up)
                        / u
                );
            }
            eye += up * Mathf.Min(lift, 8);
        }
        float follow = cut ? 1 : 1 - Mathf.Exp(-14 * dt);
        cam.transform.position = Vector3.Lerp(cam.transform.position, eye, follow);
        if (!t.Orbit)
        {
            var floor = surface.GroundPoint(cam.transform.position, .68f);
            if (Vector3.Dot(floor - cam.transform.position, up) > 0)
                cam.transform.position = floor;
        }
        if (!t.Orbit && Vector3.Dot(cam.transform.position - a, up) > 4)
            target = Vector3.Lerp(a, target, .56f);
        cam.transform.rotation = Quaternion.Slerp(
            cam.transform.rotation,
            Quaternion.LookRotation(target - cam.transform.position, up),
            follow
        );
        cam.fieldOfView = CameraFov(
            (
                t.Orbit ? 48
                : giant ? 66
                : 58
            )
                + kick * 2
                - beat * 3.2f
                + impact * 2.4f
                - (lively ? Mathf.Min(t.charge, 1) * 4 : 0)
        );
        if (giant && t.clear <= 0)
        {
            // Constrain pitch after damping as well as at the nominal end of
            // the boom. Account for both terrain correction and custom FOV.
            Vector3 boots = a - up * 1.08f - cam.transform.position;
            var forward = cam.transform.forward;
            float inclination =
                Mathf.Asin(Mathf.Clamp(Vector3.Dot(forward, up), -1, 1)) * Mathf.Rad2Deg;
            float feet =
                Mathf.Asin(Mathf.Clamp(Vector3.Dot(boots.normalized, up), -1, 1)) * Mathf.Rad2Deg;
            float limit = feet + cam.fieldOfView * .445f;
            float framed = Mathf.Min(inclination, limit);
            if (t.mark.dragon != null)
            {
                var crown =
                    t.mark.view.Mouth
                    + up * (surface.HuntSize(t.mark) * .71f)
                    - cam.transform.position;
                if (Vector3.Dot(crown, forward) > 0)
                {
                    float top =
                        Mathf.Asin(Mathf.Clamp(Vector3.Dot(crown.normalized, up), -1, 1))
                        * Mathf.Rad2Deg;
                    framed = Mathf.Clamp(
                        inclination,
                        Mathf.Min(top - cam.fieldOfView * .427f, limit),
                        limit
                    );
                }
            }
            cam.transform.rotation *= Quaternion.Euler(inclination - framed, 0, 0);
        }
        ResizeRayPlane();
        if (atlasCard && civilFilmCamera)
            CivilCamera(dt);
    }
}

public sealed partial class SurfaceOperations
{
    public void PrepareHunt()
    {
        foreach (var f in Current.foes)
            if (f.view != null)
                Destroy(f.view.root.gameObject);
        Current.foes.Clear();
        foreach (var site in Current.sites)
            if (site.view)
                site.view.gameObject.SetActive(false);
        Current.age = 7;
        Scripted = true;
    }
}

public sealed partial class PlanetExpedition
{
    internal void BrakeAtRim(Vector3 center, Vector3 up)
    {
        // Account for inertia when traction drops crossing the crest of a hill.
        // Never remove tangential motion or vertical launch velocity.
        var radial = Vector3.ProjectOnPlane(Focus - center, up);
        float distance = radial.magnitude;
        if (distance < RiftBasin.Radius - 2)
            return;
        var outward = radial / distance;
        var velocity = FootVelocity;
        float speed = Vector3.Dot(velocity, outward);
        float limit = Mathf.Max(0, (RiftBasin.Radius - distance) * 5.5f);
        if (speed > limit)
            TrialImpulse(velocity - outward * (speed - limit));
    }

    public void TrialImpulse(Vector3 impulse)
    {
        foot.vx = impulse.x;
        foot.vy = impulse.y;
        foot.vz = impulse.z;
    }
}
