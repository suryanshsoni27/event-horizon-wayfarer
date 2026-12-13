using UnityEngine;

public sealed partial class FirstLightQuay
{
    LanternWardrobe mutualWardrobe;

    // Keep appointment times, hands and individual roles independent of the inland
    // schedule. The crews share the district's cuts, face materials and fitted hair.
    void StaffMutual()
    {
        mutualWardrobe = new LanternWardrobe();
        void Add(int id, string job, LanternDuty duty, int outfit) =>
            reliefStaff.Add(mutualWardrobe.Dress(aftermath, job, id, duty, outfit));

        if (marketOutcome == 2)
        {
            Add(58, "Night watch / signal operator", LanternDuty.Inspector, 7);
            Add(65, "Night watch / ferry lookout", LanternDuty.Photographer, 2);
            TendReceivers(0.8f);
            return;
        }
        Add(31, "Quay Mutual / intake nurse", LanternDuty.Inspector, 6);
        Add(38, "Quay Mutual / cold-store volunteer", LanternDuty.Porter, 7);
        Add(42, "Quay Mutual / ferry passenger", LanternDuty.Shopper, 1);
        Add(49, "Quay Mutual / night school teacher", LanternDuty.Commuter, 4);
        TendClinic(0.8f);
    }

    void TendReceivers(float dt)
    {
        var eye = tradeCamera ? Local(tradeCamera.transform.position) : ReliefTable;
        var board = V(4.51f, 0.025f, 21.27f);
        var pier = V(1.29f, 0.025f, 22.83f);
        float cycle = Mathf.Repeat(afterSeconds, 13);
        var hearing = SupplyGridLive && cycle < 4;
        reliefStaff[0]
            .Render(
                board,
                hearing ? new Vector2(-1, 0.35f) : Vector2.down,
                0,
                0.05f,
                hearing,
                dt,
                Vector3.Distance(eye, board)
            );
        reliefStaff[1]
            .Render(
                pier,
                hearing ? new Vector2(1, -0.37f) : new Vector2(-0.52f, 1),
                0,
                0.13f,
                hearing && cycle > 2,
                dt,
                Vector3.Distance(eye, pier)
            );
    }

    void TendClinic(float dt)
    {
        var viewer = tradeCamera ? Local(tradeCamera.transform.position) : ReliefTable;
        float t = afterSeconds;
        void Actor(int index, Vector3 p, Vector2 facing, float speed, float phase, bool talking)
        {
            var distance = Vector3.Distance(p, viewer);
            reliefStaff[index].Render(p, facing, speed, phase, talking, dt, distance);
        }
        float cycle = Mathf.Repeat(t, 16);
        bool takingOrder = cycle > 1 && cycle < 5.2f || cycle > 9 && cycle < 13.5f;
        var nurse = V(4.88f, 0.028f, 21.34f);
        var heading = new Vector2(-0.73f, -1);
        if ((viewer - nurse).sqrMagnitude < 16)
            heading = new Vector2(viewer.x - nurse.x, viewer.z - nurse.z).normalized;
        Actor(0, nurse, heading, 0, 0, takingOrder);
        // Different lengths of stop at the intake and supply chest.
        float progress =
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.4f, 5.65f, cycle))
            - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(8.1f, 11.35f, cycle));
        float stride = cycle < 8.1f ? (cycle - 2.4f) / 3.25f : (cycle - 8.1f) / 3.25f;
        float pace = Mathf.Max(0, 6 * stride * (1 - stride)) * 1.62f / 3.25f;
        var porter = V(5.92f + 1.62f * progress, 0.028f, 21.42f);
        var direction =
            pace < 0.08f ? new Vector2(0.22f, -1)
            : cycle < 8 ? Vector2.right
            : Vector2.left;
        Actor(1, porter, direction, pace, progress * 1.38f, false);
        float advance =
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5.5f, 7.1f, cycle))
            - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(13.5f, 15.3f, cycle));
        Actor(2, V(3.61f, 0.028f, 19.18f), Vector2.up, 0, 0.63f, !takingOrder && cycle < 8);
        Actor(
            3,
            V(3.08f, 0.028f, 17.19f + 0.64f * advance),
            new Vector2(0.35f, 1),
            cycle > 5.5f && cycle < 7.1f ? 0.39f : 0,
            advance * 0.51f,
            cycle > 10 && cycle < 13.1f
        );
    }
}
