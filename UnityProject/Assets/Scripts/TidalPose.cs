using UnityEngine;

public sealed partial class CharacterPerformance
{
    // Apply above the pelvis so the terrain-constrained feet stay planted.
    // The head keeps looking down the line as the shoulders counter-rotate.
    internal void TidalPose(
        Vector3 up,
        Vector3 forward,
        float hand,
        bool heavy,
        float phase,
        float recovery
    )
    {
        var right = Vector3.Cross(up, forward).normalized;
        float pull = Mathf.SmoothStep(0, 1, phase * 2.4f);
        float extend = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.41f, 1, phase));
        float pass = Mathf.Sin(Mathf.PI * Mathf.Clamp01(recovery * 2.2f));
        float weight = pull * (1 - Mathf.SmoothStep(0, 1, recovery));
        float twist = hand * weight * (heavy ? 8 - 17 * extend : 21 - 46 * extend - pass * 6);
        float lean = weight * (heavy ? -12 + 32 * extend : -4 + 13 * extend);
        var aim = head.rotation;
        spine.rotation =
            Quaternion.AngleAxis(lean * .62f, right)
            * Quaternion.AngleAxis(twist * .44f, up)
            * spine.rotation;
        chest.rotation =
            Quaternion.AngleAxis(lean * .38f, right)
            * Quaternion.AngleAxis(twist * .56f, up)
            * chest.rotation;
        head.rotation = Quaternion.Slerp(head.rotation, aim, .77f);
        for (int j = 0; j < 2; j++)
        {
            var arm = Arms[j];
            float sign = j == 0 ? -1 : 1;
            var outside = right * sign;
            bool leading = heavy || sign == hand;
            float length =
                Vector3.Distance(arm.upper.position, arm.lower.position)
                + Vector3.Distance(arm.lower.position, arm.end.position);
            var coil =
                forward * (leading ? .14f : .49f)
                + up
                    * (
                        heavy ? .34f
                        : leading ? -.23f
                        : .08f
                    )
                + outside * (leading ? .23f : -.13f);
            var punch =
                forward * (leading ? .94f : .29f)
                + up
                    * (
                        heavy ? .04f
                        : leading ? .15f
                        : -.29f
                    )
                + outside
                    * (
                        heavy ? -.21f
                        : leading ? -.17f - pass * .31f
                        : .27f
                    );
            if (leading && !heavy && sign < 0)
                punch += up * (.19f * pass);
            var reach = Vector3.Lerp(coil, punch, extend);
            var goal = arm.upper.position + length * reach;
            Solve(
                arm,
                Vector3.Lerp(arm.end.position, goal, weight),
                outside * (heavy ? .89f : .69f) - up * .48f - forward * .18f
            );
        }
    }
}
