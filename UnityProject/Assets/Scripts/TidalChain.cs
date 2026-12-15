using UnityEngine;
using Fx = RiftEffects;
using Kind = RiftEffects.Shape;

public sealed partial class DefenseGame
{
    // One buffered press. The target and direction are committed at the start
    // of a swing. Retargeting cannot move a strike onto a different creature.
    sealed class TidalChain
    {
        internal SurfaceOperations.Foe target;
        internal Vector3 forward,
            breakPoint;
        internal float linger;
        internal int beat,
            landed,
            misses,
            buffered,
            crashes;
        internal float age,
            queued,
            lastContact;
        internal bool resolved;
        internal bool Active => target != null;
        internal bool Finisher => beat == 3;
        internal float Contact =>
            beat == 1 ? .115f
            : beat == 2 ? .145f
            : .235f;
        internal float Length =>
            beat == 1 ? .285f
            : beat == 2 ? .315f
            : .52f;
        internal float Hand => beat == 2 ? -1 : 1;
        internal float Stroke => Mathf.Clamp01(age / Contact);
        internal float Return => Mathf.InverseLerp(Contact, Length, age);

        internal void Cancel()
        {
            target = null;
            queued = 0;
        }
    }

    void WindUp(Trial t, bool tap, float distance)
    {
        var swing = t.swing;
        if (!tap && swing.queued <= 0)
            return;
        if (!tap)
            swing.buffered++;
        swing.queued = 0;
        if (distance > TidalRange(t))
        {
            t.lockout = .245f;
            expedition.TrialImpulse(t.look * 13 + t.up * .8f);
            var a = PilotPoint;
            Plasma.Emit(Kind.Bolt, a - t.look, a + t.look * 4.76f, t.up, Fx.Jade, .68f, .21f);
            TrialCaption("CLOSE THE GAP", 1);
            return;
        }
        swing.target = t.mark;
        swing.beat = t.streak > 0 ? t.combo % 3 + 1 : 1;
        swing.age = 0;
        swing.resolved = false;
        swing.forward = PlanetExpedition.SurfaceTangent(t.up, LockPoint - PilotPoint);
        t.lockout = swing.Length;
        t.hitPose = 0;
        t.attacks |= 1;
    }

    float TidalRange(Trial t) => t.mark.kind == 2 ? 10 + ReachAllowance(t) : 7;

    // Sample the constrained arm after retargeting, locomotion and foot IK.
    // The plasma bridge spans the remaining distance to the moving shell.
    void PlaySwing(Trial t, bool posed)
    {
        var s = t.swing;
        var performance = expedition.Motion?.Performance;
        bool contact = !s.resolved && s.age >= s.Contact;
        if (posed && performance != null)
            performance.TidalPose(
                t.up,
                s.forward,
                s.Hand,
                s.Finisher,
                contact ? 1 : s.Stroke,
                contact ? 0 : s.Return
            );
        if (!contact)
            return;
        s.resolved = true;
        var hand =
            performance != null
                ? performance.Arms[s.Hand > 0 ? 1 : 0].end.position
                : PilotPoint + s.forward * .79f + t.up * .35f;
        if (s.Finisher && performance != null)
            hand = (hand + performance.Arms[0].end.position) * .5f;
        var diff = LockPoint - (PilotPoint + t.up * .34f);
        var lane = Vector3.ProjectOnPlane(diff, t.up);
        if (
            diff.magnitude > TidalRange(t)
            || (lane.sqrMagnitude > .25f && Vector3.Dot(lane.normalized, s.forward) < .55f)
        )
        {
            s.misses++;
            t.streak = 0;
            Plasma.Emit(Kind.Bolt, hand, hand + s.forward * 1.74f, t.up, Fx.Jade, .24f, .19f);
            t.last = "OUT OF REACH";
            t.talk = .42f;
            return;
        }

        t.combo = s.beat;
        t.streak = .94f;
        s.landed++;
        s.lastContact = s.age;
        var f = s.target;
        var side = Vector3.Cross(t.up, s.forward);
        var center = LockPoint;
        float size = surface.HuntSize(f);
        // Prefer the animated jaw only when it is between the pilot and the
        // thorax. A banking creature may have turned its back on the strike.
        if (f.view != null)
        {
            var jaw = f.view.Mouth;
            if (
                Vector3.Dot(jaw - hand, s.forward) > .35f
                && (jaw - hand).sqrMagnitude < (center - hand).sqrMagnitude
            )
                center = Vector3.Lerp(center, jaw, .76f);
        }
        var to = center - hand;
        var end = center - to.normalized * Mathf.Min(size * .31f, to.magnitude * .35f);
        end += side * (s.Finisher ? 0 : s.Hand * Mathf.Min(.34f, .14f * size));
        var tint = s.Finisher ? Fx.Violet : Fx.Jade;
        Plasma.Emit(
            s.Finisher ? Kind.Spiral : Kind.Conduit,
            hand,
            end,
            t.up,
            tint,
            s.Finisher ? .66f : .32f,
            .17f
        );
        if (s.Finisher)
            Plasma.Emit(Kind.Impact, end, end, t.up, tint, 1.85f, .26f);

        Vector3 push = (s.forward - side * (s.Finisher ? .09f : .54f) * s.Hand).normalized;
        StrikeMark(s.Finisher ? 52 : 22, s.Finisher ? .38f : 0, end, push);
        if (!f.dead && f.dragon == null && !f.glider && !surface.Species(f).humanoid)
        {
            float inertia = Mathf.Lerp(1, .46f, Mathf.InverseLerp(1.5f, 6.8f, size));
            var impulse = Vector3.ProjectOnPlane(push, t.up) * inertia;
            if (s.Finisher)
            {
                // Launch along the terrain. Shoving horizontally into a rising
                // slope used to consume the first part of the impulse.
                var at = surface.World(f);
                var ahead = surface.GroundPoint(at + push * .86f, 1.15f);
                var behind = surface.GroundPoint(at - push * .86f, 1.15f);
                var grade = (ahead - behind).normalized;
                f.velocity = grade * (14.4f * inertia);
                f.skid = .5f;
            }
            else
                f.velocity += impulse * 2.65f;
        }
        AddMomentum(s.Finisher ? 14 : 8);
        TrialCaption(s.Finisher ? "TIDAL BREAK" : "TIDAL ARC    " + s.beat, 1);
        t.hitPose = s.Finisher ? .26f : .13f;
    }

    internal void SkidContact(SurfaceOperations.Foe f, Vector3 old, Vector3 current)
    {
        if (!ArenaBattle || basin == null || f.dead)
            return;
        float radius = Mathf.Clamp(surface.HuntSize(f) * .56f, .74f, 2.72f);
        if (!basin.ShatterAlong(old, current, radius, rift.age, out var rock))
            return;
        f.skid = 0;
        f.velocity *= .23f;
        f.stun = Mathf.Max(f.stun, .78f);
        surface.Damage(f, 18, false, rock, old - current);
        Vector3 burst = rock + rift.up * .91f;
        Plasma.Emit(
            Kind.Break,
            burst,
            burst,
            rift.up,
            SurfaceOperations.Strain(surface.Species(f)),
            2.16f,
            .42f
        );
        rift.swing.crashes++;
        rift.total += 18;
        TrialCaption("FAULT BREAK    +12", 1);
        if (f.dead && rift.mark == f && (preferences == null || preferences.motion))
        {
            rift.swing.linger = .62f;
            rift.swing.breakPoint = rock + rift.up * 1.17f;
        }
        AddMomentum(12);
    }
}

internal sealed partial class RiftBasin
{
    // Check the segment travelled by a sliding creature. Props remain
    // passable during ordinary locomotion and each stand splits only once.
    internal bool ShatterAlong(Vector3 from, Vector3 to, float radius, float age, out Vector3 rock)
    {
        var a = root.transform.InverseTransformPoint(from);
        var d = root.transform.InverseTransformPoint(to) - a;
        d.y = 0;
        rock = default;
        float length = d.sqrMagnitude;
        if (length < .000001f)
            return false;
        float best = float.PositiveInfinity;
        int found = -1;
        for (int i = 0; i < Stands; i++)
        {
            if (split[i])
                continue;
            var v = anchors[i] - a;
            v.y = 0;
            float along = Vector3.Dot(v, d);
            if (along < 0)
                continue;
            float limit = radius + .32f * shelfHeight[i];
            float gap = (v - d * Mathf.Clamp01(along / length)).sqrMagnitude;
            if (gap < limit * limit && gap < best)
            {
                best = gap;
                found = i;
            }
        }
        if (found < 0)
            return false;
        rock = root.transform.TransformPoint(anchors[found]);
        Fracture(rock, Mathf.Clamp(radius, 1.12f, 1.86f));
        Eject(rock, 2.4f, age);
        return true;
    }
}
