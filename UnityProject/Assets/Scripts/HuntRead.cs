using UnityEngine;

// Per-encounter evidence, discarded when the creature is unloaded.
// Observe displacement at the end of a missed attack. No controller access.
internal sealed class HuntRead
{
    float estimate;
    int consistent;
    Vector3 start;
    internal float Lead { get; private set; }

    internal Vector3 Commit(Vector3 local, Vector3 forward, Vector3 up)
    {
        start = local;
        Lead = consistent >= 2 ? Mathf.Clamp(estimate * .73f, -3.65f, 3.65f) : 0;
        return Vector3.Cross(up, forward) * Lead;
    }

    internal void Observe(Vector3 local, Vector3 forward, Vector3 up, bool connected)
    {
        Vector3 travel = local - start;
        float side = Vector3.Dot(travel, Vector3.Cross(up, forward));
        if (
            connected
            || Mathf.Abs(side) < 2.1f
            || Mathf.Abs(side) < .62f * Mathf.Abs(Vector3.Dot(travel, forward))
        )
        {
            consistent = 0;
            return;
        }
        side = Mathf.Clamp(side, -6, 6);
        if (consistent == 0 || estimate * side < 0)
        {
            consistent = 1;
            estimate = side;
            return;
        }
        consistent = 2;
        estimate = Mathf.Lerp(estimate, side, .65f);
    }
}
