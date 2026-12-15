using UnityEngine;
using Biome = SurfaceEcology.Biome;
using Shape = RiftEffects.Shape;

// A strike is committed in planet coordinates. Movement, animation, UI, VFX and
// damage all sample the same clock. The following echo has a separate footprint.
internal enum HuntMove
{
    Rake,
    Breach,
    Quake,
    Scissor,
    Furnace,
    Whiteout,
}

internal sealed class HuntStrike
{
    internal readonly HuntMove move;
    internal readonly float duration,
        recovery,
        reach;
    internal readonly string title;
    internal readonly Vector3[] points = new Vector3[6];
    internal Vector3 forward;
    internal int count,
        hand,
        casts,
        releases,
        hits;
    internal float age,
        releaseAge = 20;
    internal bool armed;
    internal readonly HuntRead read = new();
    internal int fired;
    internal bool struck;
    internal bool Travelling => !armed && fired < count && releaseAge < recovery;
    internal float Interval =>
        move switch
        {
            HuntMove.Rake => .064f,
            HuntMove.Breach => .055f,
            HuntMove.Quake => .23f,
            HuntMove.Scissor => .048f,
            HuntMove.Furnace => .082f,
            _ => 0,
        };
    internal float Windup => armed ? Mathf.Clamp01(age / duration) : 0;
    internal float Follow => Mathf.Clamp01(releaseAge / recovery);
    internal float Emphasis => armed ? Mathf.Sin(Mathf.PI * .86f * Windup) : 1 - Follow;

    internal HuntStrike(Biome climate, bool dragon)
    {
        move = (HuntMove)((dragon ? 3 : 0) + (int)climate);
        (title, duration, recovery, reach) = move switch
        {
            HuntMove.Rake => ("CROWN RAKE", 1.38f, 1.24f, 1.94f),
            HuntMove.Breach => ("RAM RUN", 1.64f, 1.48f, 1.88f),
            HuntMove.Quake => ("TWIN FALL", 1.86f, 1.94f, 2.47f),
            HuntMove.Scissor => ("WING SHEAR", 1.31f, 1.87f, 2.08f),
            HuntMove.Furnace => ("CINDER FAN", 1.44f, 2.28f, 1.86f),
            _ => ("SKY DROP", 1.63f, 2.64f, 3.2f),
        };
    }

    internal void Begin(SurfaceOperations surface, Vector3 at, Vector3 direction, Vector3 up)
    {
        armed = true;
        struck = false;
        fired = 0;
        releaseAge = 20;
        age = 0;
        hand = (casts++ & 1) == 0 ? 1 : -1;
        forward = PlanetExpedition.SurfaceTangent(up, direction);
        var side = Vector3.Cross(up, forward) * hand;
        count = move switch
        {
            HuntMove.Quake => 2,
            HuntMove.Whiteout => 1,
            HuntMove.Furnace => 4,
            _ => 5,
        };
        for (int i = 0; i < count; i++)
        {
            float k = i - 2;
            Vector3 offset = move switch
            {
                HuntMove.Rake => side * (k * 2.43f) - forward * (.5f * k * k),
                HuntMove.Breach => forward * (k * 2.58f),
                HuntMove.Quake => side * (i == 0 ? -1.87f : 1.87f),
                HuntMove.Scissor => side * (k * 2.48f) + forward * (k * 1.39f),
                HuntMove.Furnace => i == 0
                    ? Vector3.zero
                    : (side * ((i - 2) * 3.25f) + forward * (i == 2 ? 3.31f : 2.17f)),
                _ => Vector3.zero,
            };
            points[i] = surface.GroundPoint(at + offset, .17f) - surface.Planet.body.P;
        }
    }

    internal void Cancel()
    {
        armed = false;
        fired = count;
        releaseAge = 20;
    }

    // Verify the live footprints, including airborne clearance and lateral escape.
    internal bool ValidArea(Vector3 up)
    {
        if (count < 1 || count > points.Length || forward.sqrMagnitude < .9f)
            return false;
        for (int i = 0; i < count; i++)
        {
            if (
                !Contains(points[i], up)
                || Contains(points[i] + up * 6, up)
                || Contains(points[i] + Vector3.Cross(forward, up) * 24, up)
            )
                return false;
            for (int j = 0; j < i; j++)
                if ((points[i] - points[j]).sqrMagnitude < .01f)
                    return false;
        }
        return true;
    }

    internal bool Contains(Vector3 local, Vector3 up)
    {
        for (int i = 0; i < count; i++)
            if (Touches(i, local, up))
                return true;
        return false;
    }

    internal bool Touches(int i, Vector3 local, Vector3 up)
    {
        var d = local - points[i];
        return Mathf.Abs(Vector3.Dot(d, up)) < 3.55f
            && Vector3.ProjectOnPlane(d, up).sqrMagnitude < reach * reach;
    }
}

public sealed partial class SurfaceOperations
{
    void CommitHunt(Foe f, Vector3 at, Vector3 direction, Vector3 up)
    {
        var cast = f.cast;
        // Freeze the lead before showing the first warning ring.
        if (game.ArenaBattle)
            at += cast.read.Commit(
                at - Planet.body.P,
                PlanetExpedition.SurfaceTangent(up, direction),
                up
            );
        cast.Begin(this, at, direction, up);
        f.omen = cast.duration;
        f.mark = GroundPoint(at, .17f) - Planet.body.P;
        CallBeast(f, false);
    }

    void WarnHunt(Foe f, Vector3 up, float dt)
    {
        var cast = f.cast;
        var color = Strain(Species(f));
        if ((int)(cast.age * 10) == (int)((cast.age - dt) * 10) && cast.age > dt)
            return;
        for (int i = 0; i < cast.count; i++)
        {
            var point = cast.points[i] + Planet.body.P;
            float bright = i == 0 ? 1.26f : .74f;
            game.Plasma.Emit(
                Shape.Boundary,
                point,
                point,
                Up(point),
                color * bright,
                cast.reach,
                .24f
            );
        }
        if (cast.Windup > .57f)
            game.Plasma.Emit(
                Shape.Intake,
                f.view.Mouth,
                Planet.body.P + f.mark,
                up,
                color,
                .28f + .49f * cast.Windup,
                .16f
            );
    }

    void ReleaseHunt(Foe f, Vector3 up)
    {
        var cast = f.cast;
        f.omen = 0;
        cast.armed = false;
        cast.releases++;
        cast.releaseAge = 0;
        f.view.Strike();
        f.cooldown = cast.recovery;
        f.nextOmen = cast.recovery + 2.61f;
        CallBeast(f, true);
        AdvanceSweep(f, up);
    }

    // Each impact tests its own warning circle on its own fixed step. A single
    // guard or evade cannot be consumed more than once by overlapping circles.
    void AdvanceSweep(Foe f, Vector3 up)
    {
        var cast = f.cast;
        var s = Species(f);
        var tint = Strain(s);
        var origin = Planet.body.P;
        while (cast.Travelling && cast.releaseAge >= cast.fired * cast.Interval)
        {
            int i = cast.fired++;
            Vector3 at = origin + cast.points[i];
            game.StrikeTerrain(at, Up(at), cast.reach);
            if (cast.move == HuntMove.Furnace || cast.move == HuntMove.Whiteout)
                game.Plasma.Emit(
                    Shape.Conduit,
                    f.view.Mouth,
                    at,
                    up,
                    tint,
                    cast.count == 1 ? 1.3f : .52f,
                    .38f
                );
            else if (i > 0)
                game.Plasma.Emit(Shape.Bolt, at, origin + cast.points[i - 1], up, tint, .37f, .24f);
            if (i == 0)
            {
                game.Plasma.Emit(Shape.Break, at + up * .21f, at, up, tint, cast.reach, .49f);
                // Keep later circles visible up to their own strike.
                for (int j = 1; j < cast.count; j++)
                {
                    var remaining = origin + cast.points[j];
                    game.Plasma.Emit(
                        Shape.Boundary,
                        remaining,
                        remaining,
                        Up(remaining),
                        tint,
                        cast.reach,
                        j * cast.Interval + .05f
                    );
                }
            }
            if (!cast.struck && cast.Touches(i, ground.Focus - origin, up))
            {
                cast.struck = true;
                cast.hits++;
                game.GroundDamage(s.damage * (f.dragon == null ? .86f : .83f));
                if (f.stun > 0 || f.dead)
                {
                    cast.Cancel();
                    return;
                }
            }
            if (cast.fired == cast.count)
            {
                if (game.ArenaBattle)
                    cast.read.Observe(ground.Focus - origin, cast.forward, up, cast.struck);
                BeginEcho(f, f.mark + origin, cast.forward, up);
            }
        }
    }

    bool HeavyHunt(Foe f, Vector3 p, Vector3 up, float range, float dt, ref Vector3 motion)
    {
        var cast = f.cast;
        if (!cast.armed)
        {
            if (f.cooldown > 0 || f.nextOmen > 0 || range > 23 || range < 5.4f)
                return false;
            CommitHunt(f, ground.Focus, ground.Focus - p, up);
        }
        cast.age += dt;
        f.omen = Mathf.Max(0, cast.duration - cast.age);
        float t = cast.Windup;
        var side = Vector3.Cross(up, cast.forward) * cast.hand;
        switch (cast.move)
        {
            case HuntMove.Rake:
                motion = side * (Mathf.Sin(t * Mathf.PI * 2) * 4.85f);
                break;
            case HuntMove.Breach:
                // Back up on the haunches, then drive down the committed lane.
                float remaining =
                    Vector3.Dot(f.mark + Planet.body.P - p, cast.forward) - HuntSize(f) * 1.46f;
                motion =
                    cast.forward
                    * (
                        t < .30f ? -4
                        : t < .49f ? 0
                        : Mathf.Clamp(remaining * 3, 0, 17) * Mathf.SmoothStep(0, 1, (t - .49f) * 4)
                    );
                break;
            case HuntMove.Quake:
                motion = -cast.forward * 1.21f * Mathf.Sin(t * Mathf.PI);
                break;
        }
        if (f.omen > 0)
            WarnHunt(f, up, dt);
        else
            ReleaseHunt(f, up);
        return true;
    }
}
