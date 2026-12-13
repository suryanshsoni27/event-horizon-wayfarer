using UnityEngine;

// Foot contacts belong to the moving city frame. Never store a world anchor across an origin shift.
internal sealed class DawnportFooting
{
    readonly Transform root;
    readonly CharacterPerformance.Chain[] legs;
    readonly float ankleHeight;
    readonly float[] contact = new float[2];
    readonly Vector3[] previous = new Vector3[2];
    bool sampled;

    public DawnportFooting(Transform actor, Animator animator, float height)
    {
        root = actor;
        legs = new[] { Leg(animator, true), Leg(animator, false) };
        ankleHeight = height * 0.091f;
    }

    static CharacterPerformance.Chain Leg(Animator performer, bool left)
    {
        return new CharacterPerformance.Chain
        {
            upper = performer.GetBoneTransform(
                left ? HumanBodyBones.LeftUpperLeg : HumanBodyBones.RightUpperLeg
            ),
            lower = performer.GetBoneTransform(
                left ? HumanBodyBones.LeftLowerLeg : HumanBodyBones.RightLowerLeg
            ),
            end = performer.GetBoneTransform(
                left ? HumanBodyBones.LeftFoot : HumanBodyBones.RightFoot
            ),
        };
    }

    public void Release()
    {
        sampled = false;
    }

    public void Pose(float dt, float speed, Vector3 surfaceNormal)
    {
        // The same tangent plane supports all the stones in a stride. The inland grade
        // supplies its interpolated normal on the ramp. Stairs take a fresh root height.
        var up = root.up;
        var normal = surfaceNormal.sqrMagnitude > 0.5f ? surfaceNormal : up;
        var parent = root.parent;
        bool continuous = sampled && dt > 0.0001f && dt < 0.14f;
        for (int i = 0; i < legs.Length; i++)
        {
            var leg = legs[i];
            if (!leg.end || !leg.upper || !leg.lower)
                continue;
            var foot = leg.end.position;
            float gap = Vector3.Dot(foot - root.position, normal) - ankleHeight;
            var floor = foot - normal * gap;
            var local = parent.InverseTransformPoint(floor);
            bool moving = speed > 0.18f;
            // Height alone also classifies a fast forward swing as planted. Wait for the
            // foot's travel to slow over the paving, and blend the lock in at heel strike.
            bool arriving = continuous && (local - previous[i]).sqrMagnitude < dt * dt * 1.4f;
            previous[i] = local;
            if (!continuous || !moving || gap > 0.052f || (leg.plant - local).sqrMagnitude > 0.055f)
            {
                leg.planted = false;
                contact[i] = 0;
            }
            if (moving && !leg.planted && arriving && gap < 0.023f)
            {
                leg.plant = local;
                leg.planted = true;
            }
            float weight = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.01f, 0.055f, gap));
            if (weight <= 0)
                continue;
            contact[i] = Mathf.MoveTowards(contact[i], leg.planted ? weight : 0, dt * 22);
            var target = foot + normal * Mathf.Clamp(-gap, -0.018f * weight, 0.115f);
            if (leg.planted)
                target +=
                    Vector3.ClampMagnitude(parent.TransformVector(leg.plant - local), 0.094f)
                    * contact[i];
            var original = leg.end.rotation;
            CharacterPerformance.Solve(
                leg,
                target,
                root.forward + root.right * (i == 0 ? -0.075f : 0.075f)
            );
            leg.end.rotation =
                Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(up, normal), weight)
                * original;
        }
        sampled = true;
    }
}
