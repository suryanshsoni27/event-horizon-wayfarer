using UnityEngine;

// One unarmed fieldworker alternates between the exhibit and the sampler and acknowledges visitors.
public sealed class FieldArchivist
{
    readonly StoryStation station;
    readonly Transform body;
    readonly CharacterPerformance motion;
    Vector2 at,
        facing = Vector2.down;
    bool goingToSampler;
    float rest = 2,
        poseTime;
    public int Poses { get; private set; }

    public FieldArchivist(StoryStation station)
    {
        this.station = station;
        var s = station.Planet.story;
        at = StoryLanding.Log + new Vector2(2.2f, 1.7f);
        body = new GameObject("Field archivist").transform;
        body.SetParent(station.Root, false);
        var suit = SkinnedCharacterArt.Create(
            body,
            false,
            (s.Seed & 1) == 0,
            s.Form >= 2,
            Color.Lerp(s.Pigment, Color.black, 0.53f),
            Color.Lerp(s.Pigment, new Color(0.84f, 0.78f, 0.60f), 0.52f),
            Color.Lerp(Color.white, s.Pigment, 0.17f),
            s.Form % 3
        );
        motion = CharacterPerformance.Create(suit, false);
        body.localPosition = station.Planet.storySite.InFrame(at, 1.08f);
    }

    public void Tick(float dt, int stage, Vector3 focus)
    {
        Vector3 relative = station.Root.InverseTransformPoint(focus);
        float distance = (relative - body.localPosition).magnitude;
        if (distance > 80)
        {
            if (body.gameObject.activeSelf)
                body.gameObject.SetActive(false);
            return;
        }
        if (!body.gameObject.activeSelf)
            body.gameObject.SetActive(true);
        bool greeting = distance < 4.5f;
        Vector2 target =
            stage >= 3
                ? (stage == 3 ? StoryLanding.Left : StoryLanding.RightDesk)
                    + new Vector2(1.85f, 1.6f)
            : goingToSampler ? StoryLanding.Launcher + new Vector2(-1.8f, 1.8f)
            : StoryLanding.Log + new Vector2(2.2f, 1.7f);
        Vector2 delta = target - at,
            velocity = Vector2.zero;
        if (greeting)
            facing = new Vector2(
                relative.x - body.localPosition.x,
                relative.z - body.localPosition.z
            ).normalized;
        else if (rest > 0)
            rest -= dt;
        else if (delta.sqrMagnitude > 0.04f)
        {
            facing = delta.normalized;
            var next = Vector2.MoveTowards(
                at,
                target,
                dt * (1.0f + (station.Planet.story.Seed % 4) * 0.085f)
            );
            if (dt > 0)
                velocity = (next - at) / dt;
            at = next;
        }
        else
        {
            goingToSampler = !goingToSampler;
            rest = 3.5f + station.Planet.story.Seed % 4;
        }
        var site = station.Planet.storySite;
        body.localPosition = site.InFrame(at, 1.08f);
        if (facing.sqrMagnitude > 0.02f)
            body.localRotation = Quaternion.Slerp(
                body.localRotation,
                Quaternion.LookRotation(new Vector3(facing.x, 0, facing.y)),
                1 - Mathf.Exp(-dt * 7)
            );
        poseTime += dt;
        if (poseTime < (distance > 36 ? 0.10f : 0.028f))
            return;
        Vector3 worldVelocity = site.Right * velocity.x + site.Forward * velocity.y;
        motion.Pose(
            poseTime,
            worldVelocity,
            false,
            true,
            false,
            false,
            greeting ? (focus - body.position).normalized : body.forward,
            interact: greeting || rest > 2
        );
        Poses++;
        poseTime = 0;
    }
}
