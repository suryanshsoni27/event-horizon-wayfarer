using UnityEngine;
using Foe = SurfaceOperations.Foe;

// A separate online timing estimate per enemy and strafe direction.
// Observe completed charges, never controller state, future input or the capture script.
public sealed class RiftAnticipation
{
    struct Timing
    {
        public float mean,
            deviation;
        public int count;

        public void Observe(float seconds)
        {
            float error = seconds - mean;
            if (count == 0 || Mathf.Abs(error) > 0.32f)
            {
                mean = seconds;
                deviation = 0;
                count = 1;
                return;
            }
            count = Mathf.Min(8, count + 1);
            mean += error / count;
            deviation += (Mathf.Abs(error) - deviation) / count;
        }
    }

    Timing left,
        right;
    float start,
        nextStep,
        remaining,
        distance;
    Vector3 origin,
        rightAxis,
        direction,
        lastLock,
        startPoint;
    bool tracking,
        committed;
    public float Prediction { get; private set; }
    public float Observed { get; private set; }
    public int Samples { get; private set; }
    public int Side { get; private set; }
    public int Dodges { get; private set; }
    public float Offset { get; private set; }
    public bool Missed { get; private set; }
    public bool Moving => remaining > 0;

    // Keep the pilot framed on the last sighting during the step. A held charge
    // can catch up, and a target change always transfers control immediately.
    public Vector3 Sight(float now, Vector3 live)
    {
        if (!committed)
            return live;
        float back = Mathf.InverseLerp(0.135f, 0.41f, now - start - Prediction);
        return Vector3.Lerp(lastLock, live, Mathf.SmoothStep(0, 1, back));
    }

    float lead;
    internal float Bound => Moving ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(remaining / lead)) : 0;

    public void Begin(float now, Vector3 p, Vector3 lateral)
    {
        origin = p;
        rightAxis = lateral.normalized;
        start = now;
        tracking = true;
        committed = Missed = false;
        Observed = Prediction = Offset = 0;
        Side = Samples = 0;
    }

    public void Watch(float now, Vector3 p, Vector3 target, Foe foe, float size)
    {
        if (!tracking)
            return;
        float elapsed = now - start;
        float preparation = Mathf.Lerp(.36f, .64f, Mathf.InverseLerp(2, 6, size));
        if (Side == 0 && elapsed >= 0.18f && elapsed <= 0.34f)
        {
            float travel = Vector3.Dot(p - origin, rightAxis);
            if (Mathf.Abs(travel) < 0.19f)
                return;
            Side = travel < 0 ? -1 : 1;
            Timing estimate = Side < 0 ? left : right;
            Samples = estimate.count;
            if (Samples >= 2 && estimate.deviation <= 0.096f)
                Prediction = estimate.mean;
        }
        if (
            committed
            || Prediction <= 0
            || elapsed < Prediction - preparation
            || elapsed > Prediction - 0.23f
            || now < nextStep
            || foe.dead
            || foe.attacking
            || foe.omen > 0
            || foe.surge > 0
            || foe.stun > 0
            || foe.dragon?.state == SurfaceOperations.Dragon.Motion.Dive
            || Vector3.Dot(p - origin, rightAxis) * Side < 0.16f
        )
            return;

        // A committed dodge leaves the old target point in place briefly. A late
        // release reacquires the target, so the player can bait a wrong prediction.
        committed = true;
        lastLock = target;
        startPoint = foe.local;
        direction = -Side * rightAxis;
        // The larger silhouette needs longer to move clear. Do not increase
        // lateral speed in direct proportion to body mass.
        lead = Mathf.Min(preparation, Prediction - elapsed + .03f);
        distance = Mathf.Max(2.63f, size * (foe.kind == 2 ? 1.68f : 2.18f));
        nextStep = now + 2.18f;
        remaining = lead;
        Dodges++;
    }

    public void Step(SurfaceOperations surface, Foe foe, Vector3 center, float dt)
    {
        if (!Moving || dt <= 0)
            return;
        if (foe.dead || foe.stun > 0 || foe.attacking || foe.omen > 0)
        {
            remaining = 0;
            return;
        }
        float before = 1 - remaining / lead;
        remaining = Mathf.Max(0, remaining - dt);
        float after = 1 - remaining / lead;
        var current = surface.World(foe);
        var up = surface.Up(current);
        var shift =
            Vector3.ProjectOnPlane(direction, up).normalized
            * (distance * (Mathf.SmoothStep(0, 1, after) - Mathf.SmoothStep(0, 1, before)));
        var next = current + shift;
        float level = Mathf.Max(1.15f, Vector3.Dot(current - surface.GroundPoint(current), up));
        if (foe.dragon == null && !foe.glider && SurfaceScatter.Current != null)
            next = SurfaceScatter.Current.Clearance(next, 1.15f);
        next = surface.GroundPoint(next, level);
        if (
            Vector3.ProjectOnPlane(next - center, up).sqrMagnitude
                > RiftBasin.Radius * RiftBasin.Radius
            || Mathf.Abs(Vector3.Dot(next - current, up)) > 0.65f
            || (next - current).sqrMagnitude > 1.95f
        )
        {
            remaining = 0;
            return;
        }
        foe.local += next - current;
        Offset = Vector3.Dot(foe.local - startPoint, direction);
    }

    public bool Release(float now, Vector3 source, Vector3 target, float size, out Vector3 end)
    {
        end = target;
        if (!tracking)
            return false;
        tracking = false;
        Observed = now - start;
        if (Side != 0 && Observed >= 0.58f && Observed <= 1.65f)
        {
            if (Side < 0)
                left.Observe(Observed);
            else
                right.Observe(Observed);
            Samples = Side < 0 ? left.count : right.count;
        }
        if (!committed || Mathf.Abs(Observed - Prediction) > 0.135f)
            return false;
        float clearance = Mathf.Max(1.20f, size * 1.22f);
        var axis = (lastLock - source).normalized;
        Missed =
            Offset > clearance
            && Vector3.ProjectOnPlane(target - lastLock, axis).sqrMagnitude > clearance * clearance;
        if (Missed)
            end = lastLock;
        return Missed;
    }
}
