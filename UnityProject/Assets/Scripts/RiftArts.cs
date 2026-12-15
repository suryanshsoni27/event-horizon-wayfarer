using UnityEngine;
using Fx = RiftEffects;
using Key = PilotInput.Button;
using Kind = RiftEffects.Shape;

public sealed partial class DefenseGame
{
    float ReachAllowance(Trial t)
    {
        if (t.mark.kind != 2)
            return 0;
        return Mathf.Max(
            0,
            surface.HuntSize(t.mark)
                * (t.mark.dragon == null ? 1.58f : t.mark.view.BillReach + .16f)
                - 6.85f
        );
    }

    bool TrialGuard(float amount)
    {
        var t = rift;
        if (t.guard <= 0)
            return false;
        t.guard = 0;
        t.perfect++;
        var p = PilotPoint;
        Plasma.Emit(Kind.Rift, p, p, t.up, Fx.Jade, t.Orbit ? 22 : 4, .52f);
        if (t.Locked)
        {
            Plasma.Emit(Kind.Spiral, p, LockPoint, t.up, Fx.Jade, t.Orbit ? 5.4f : .63f, .41f);
            StrikeMark(55 + amount, 1.3f);
        }
        AddMomentum(31);
        TrialCaption("REVERSAL", 0);
        return true;
    }

    void TrialCaption(string message, int mask)
    {
        rift.swing.linger = 0;
        if (mask != 1)
            rift.swing.queued = 0;
        rift.last = message;
        rift.talk = 1.2f;
        rift.attacks |= mask;
        rift.hitPose = .32f;
        voyagerAudio?.Cue(
            mask switch
            {
                32 => "crossing",
                2 => "petrel",
                16 => "unjoint",
                8 => "receiver",
                _ => "collar",
            },
            PilotPoint
        );
    }

    void AddMomentum(float n)
    {
        rift.flux = Mathf.Clamp(rift.flux + n, 0, 100);
    }

    void StrikeMark(
        float damage,
        float stagger = 0,
        Vector3? contact = null,
        Vector3 incoming = default
    )
    {
        if (!rift.Locked)
            return;
        if (rift.Orbit)
        {
            // Use the regular fleet damage and victory route, including player credit.
            var target = LockPoint;
            CivilHit(target, target, true, damage / 48);
        }
        else
        {
            var f = rift.mark;
            surface.Damage(f, rift.empowered ? damage * 1.23f : damage, false, contact, incoming);
            if (!f.dead && stagger > 0)
            {
                f.stun = Mathf.Max(f.stun, stagger);
                f.attacking = false;
                f.windup = f.omen = f.surge = 0;
            }
        }
        rift.total += Mathf.RoundToInt(damage);
    }

    void ScatterWave(Vector3 at, float damage, float radius)
    {
        if (rift.Orbit)
        {
            foreach (var ship in civilUnits)
            {
                if (
                    ship.enemy
                    && ship != rift.vessel
                    && ship.HP > 0
                    && Vector3.Distance(Pos(ship.state), at) < radius
                )
                {
                    CivilHit(Pos(ship.state), Pos(ship.state), true, damage / 48);
                    Plasma.Emit(Kind.Impact, Pos(ship.state), at, rift.up, Fx.Amber, 8, .52f);
                }
            }
        }
        else
        {
            foreach (var f in surface.Current.foes)
            {
                if (f == rift.mark || f.dead || Vector3.Distance(surface.World(f), at) > radius)
                    continue;
                surface.Damage(f, damage);
                f.stun = .51f;
                f.omen = f.surge = 0;
            }
        }
    }

    void TrialActions(Trial t, float dt, Vector3 walk)
    {
        var swing = t.swing;
        bool tap = PadDown(Key.Square) || GameKeyDown(KeyCode.J);
        if (tap || Controls.R2 > .32f || GameMouse(0))
            swing.linger = 0;
        swing.queued = Mathf.Max(0, swing.queued - dt);
        if (swing.Active)
        {
            swing.age += dt;
            if (!t.Locked || swing.target != t.mark)
            {
                swing.Cancel();
                t.lockout = 0;
            }
            else if (swing.age >= swing.Length && swing.resolved)
                swing.target = null;
        }
        t.evade = Mathf.Max(0, t.evade - dt);
        t.hitPose = Mathf.Max(0, t.hitPose - dt);
        t.guard = Mathf.Max(0, t.guard - dt);
        t.guardDelay = Mathf.Max(0, t.guardDelay - dt);
        t.lockout = Mathf.Max(0, t.lockout - dt);
        t.streak = Mathf.Max(0, t.streak - dt);
        t.talk = Mathf.Max(0, t.talk - dt);
        t.travel = Mathf.Max(0, t.travel - dt);
        float size = t.Orbit ? 6 : 1;
        var p = PilotPoint + t.up * (t.Orbit ? 0 : .34f);
        var side = Vector3.Cross(t.up, t.look).normalized;
        var palm = p + t.look * (.76f * size);
        if ((PadDown(Key.Circle) || GameKeyDown(KeyCode.Q)) && t.guardDelay <= 0)
        {
            swing.Cancel();
            t.guard = .61f;
            t.guardDelay = 1.7f;
            TrialCaption("MIRROR GUARD", 8);
        }
        if (t.guard > 0)
            Plasma.Emit(Kind.Shield, p, p, t.up, Fx.Jade, 1.5f * size, dt);
        if ((PadDown(Key.Cross) || GameKeyDown(KeyCode.Space)) && t.travel <= 0)
        {
            swing.Cancel();
            t.dash =
                walk.sqrMagnitude > .14f ? walk.normalized : side * (t.combo % 2 == 0 ? 1 : -1);
            t.evade = .3f;
            t.travel = .95f;
            invulnerable = Mathf.Max(invulnerable, .42f);
            if (!t.Orbit)
                expedition.TrialImpulse(t.dash * 14.5f + t.up * 1.27f);
            Plasma.Emit(Kind.Ring, p, p, t.up, Fx.Cyan, 2 * size, .31f);
            if (
                t.Locked
                && Vector3.Distance(p, LockPoint) < (t.Orbit ? 117 : 7.7f + ReachAllowance(t))
            )
            {
                Plasma.Emit(Kind.Spiral, p, LockPoint, t.up, Fx.Cyan, size * .46f, .32f);
                StrikeMark(28);
                AddMomentum(8);
            }
            TrialCaption("COMET STEP", 2);
        }
        if (t.evade > 0)
            Plasma.Emit(Kind.Bolt, p - t.dash * 3.7f * size, p, t.up, Fx.Cyan, .58f * size, dt);
        if (!t.Locked)
        {
            t.rayHeld = false;
            t.charge = 0;
            t.chargeWitness = null;
            return;
        }
        var b = LockPoint;
        var gap = Vector3.Distance(p, b);
        if (t.lockout > 0 || swing.Active)
        {
            if (tap && swing.Active && t.lockout <= .17f)
                swing.queued = .2f;
            return;
        }
        if (Controls.R2 > .32f || GameMouse(0))
        {
            swing.queued = 0;
            if (!t.Orbit && !surface.Species(t.mark).humanoid)
            {
                if (!t.rayHeld || t.mark != t.chargeWitness)
                {
                    t.chargeWitness = t.mark;
                    t.mark.anticipation ??= new RiftAnticipation();
                    t.mark.anticipation.Begin(t.age, PilotPoint, side);
                }
                var read = t.mark.anticipation;
                int prior = read.Dodges;
                read.Watch(t.age, PilotPoint, b, t.mark, surface.HuntSize(t.mark));
                if (prior != read.Dodges)
                    Plasma.Emit(
                        Kind.Ring,
                        b,
                        b,
                        t.up,
                        Fx.Amber,
                        surface.HuntSize(t.mark) * 0.83f,
                        0.34f
                    );
            }
            t.rayHeld = true;
            t.charge = Mathf.Min(1, t.charge + dt * .88f);
            Plasma.Emit(
                Kind.Corona,
                palm,
                palm,
                t.up,
                Fx.Cyan,
                size * (.24f + t.charge * .42f),
                dt
            );
            Plasma.Emit(Kind.Bolt, palm + side * .51f * size, palm, t.up, Fx.Cyan, size * .44f, dt);
            return;
        }
        if (t.rayHeld)
        {
            float energy = t.charge;
            t.charge = 0;
            t.rayHeld = false;
            t.lockout = .41f;
            bool avoided = false;
            if (!t.Orbit && t.mark == t.chargeWitness)
                avoided = t.mark.anticipation.Release(
                    t.age,
                    palm,
                    b,
                    surface.HuntSize(t.mark),
                    out b
                );
            t.chargeWitness = null;
            bool interrupt = !t.Orbit && t.mark.omen > 0 && energy > .56f;
            Plasma.Emit(
                Kind.Conduit,
                palm,
                b,
                t.up,
                Fx.Cyan,
                (.43f + energy * .76f) * size,
                .31f + energy * .47f
            );
            Plasma.Emit(Kind.Rift, b, b, t.up, Fx.Cyan, size * (1.25f + energy * 1.94f), .51f);
            if (avoided)
            {
                TrialCaption("EVADED  /  VARY TIMING", 4);
                return;
            }
            StrikeMark(20 + energy * 66 + (interrupt ? 40 : 0), energy > .75f ? .62f : 0);
            AddMomentum(8 + energy * 12);
            TrialCaption(interrupt ? "BREAK  /  AURORA RAY" : "AURORA RAY", 4);
            return;
        }
        if ((PadDown(Key.L1) || GameKeyDown(KeyCode.F)) && t.flux >= 99.99f)
        {
            t.flux = 0;
            t.lockout = 1.4f;
            Plasma.Emit(Kind.Spiral, palm, b, t.up, Fx.Violet, 1.53f * size, .98f);
            Plasma.Emit(Kind.Break, b, b, t.up, Fx.Amber, 8 * size, 1.29f);
            Plasma.Emit(Kind.Rift, b, b, t.up, Fx.Violet, 13 * size, 1.48f);
            if (!t.Orbit)
                basin?.Fracture(b, 5.4f);
            ScatterWave(b, 133, 17 * size);
            StrikeMark(t.Orbit ? 420 : 247, 1.15f);
            TrialCaption("ECLIPSE  /  LIMIT RELEASE", 32);
            return;
        }
        if (PadDown(Key.Triangle) || GameKeyDown(KeyCode.E))
        {
            t.lockout = 1.21f;
            Plasma.Emit(Kind.Volley, palm, b, t.up, Fx.Amber, 1.26f * size, .65f);
            Plasma.Emit(Kind.Break, b, b, t.up, Fx.Amber, 2.4f * size, .62f);
            ScatterWave(b, 27, t.Orbit ? 80 : 6.2f);
            StrikeMark(t.Orbit ? 70 : 49);
            AddMomentum(14);
            TrialCaption("SOLAR FAN", 16);
            return;
        }
        if (PadDown(Key.R1) || GameKeyDown(KeyCode.R))
        {
            t.lockout = 1.47f;
            Plasma.Emit(Kind.Conduit, b + t.up * 12 * size, b, t.up, Fx.Violet, 1.28f * size, .69f);
            Plasma.Emit(Kind.Ring, b - t.up * .85f * size, b, t.up, Fx.Violet, 5.8f * size, .65f);
            if (!t.Orbit)
                basin?.Fracture(b, 3.77f);
            ScatterWave(b, 36, t.Orbit ? 84 : 7.8f);
            StrikeMark(61, .75f);
            AddMomentum(16);
            TrialCaption("ZENITH FALL", 64);
            return;
        }
        if (!t.Orbit)
        {
            WindUp(t, tap, gap);
            return;
        }
        if (!tap)
            return;
        t.combo = t.streak > 0 ? (t.combo % 3) + 1 : 1;
        t.streak = .94f;
        t.lockout = .245f;
        bool last = t.combo == 3;
        Plasma.Emit(
            last ? Kind.Spiral : Kind.Conduit,
            palm + side * (t.combo % 2 == 1 ? 1 : -1) * size,
            b,
            t.up,
            last ? Fx.Violet : Fx.Jade,
            size * (last ? .83f : .48f),
            .36f
        );
        Plasma.Emit(
            Kind.Impact,
            b,
            b,
            t.up,
            last ? Fx.Violet : Fx.Jade,
            (last ? 2.8f : 1.7f) * size,
            .33f
        );
        StrikeMark(last ? 52 : 22, last ? .38f : 0);
        AddMomentum(last ? 14 : 8);
        TrialCaption(last ? "TIDAL BREAK" : "TIDAL ARC    " + t.combo, 1);
    }

    void PoseRiftHands(Trial t)
    {
        var performance = expedition.Motion?.Performance;
        if (performance == null)
            return;
        var f = t.look;
        var side = Vector3.Cross(t.up, f);
        float push = t.hitPose / .32f;
        float blend = Mathf.Clamp01(push * 1.8f + t.charge * 2 + t.guard * 3);
        if (blend < .01f)
            return;
        for (int j = 0; j < 2; j++)
        {
            var limb = performance.Arms[j];
            Vector3 outwards = side * (j == 0 ? -1 : 1);
            Vector3 strike =
                f * (.48f + push * .45f) + t.up * (.23f + push * .18f) + outwards * .124f;
            if (t.guard > 0)
                strike = f * .5f + t.up * .57f - outwards * .14f;
            if (t.streak > 0 && !t.rayHeld && t.combo < 3 && t.combo % 2 == j)
                strike = f * .25f + t.up * .21f + outwards * .18f;
            CharacterPerformance.Solve(
                limb,
                Vector3.Lerp(limb.end.position, expedition.Focus + strike, blend),
                outwards * .69f - t.up * .35f - f * .13f
            );
        }
    }
}
