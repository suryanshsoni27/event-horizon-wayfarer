using UnityEngine;

// Contact coordinates are kept in the same floating frame as the actor.
// Never move a planted paw sideways. Begin a short lift if the body outruns it.
public sealed partial class SurfaceArt
{
    public sealed partial class CreatureView
    {
        struct Step
        {
            internal Vector3 from;
            internal Quaternion rest;
            internal float duration,
                elapsed;
            internal bool moving;
        }

        Step[] steps;
        Quaternion chestPose,
            headPose,
            mandiblePose;
        Vector3 chestCenter;
        bool settled;
        float loadPulse,
            pushPulse,
            lastRecovery;
        float impactWeight;
        internal float PeakCurl { get; private set; }
        internal float PeakSettle { get; private set; }
        internal int StepsTaken { get; private set; }

        // Different timing for preparation, acceleration into contact and follow-through.
        // Use the same normalized attack clock as the HUD and resolved footprint.
        void Choreography(float dt, bool dead)
        {
            float wind = cast?.Windup ?? 0,
                recovery = cast?.Follow ?? 1;
            float peak = cast?.move switch
            {
                HuntMove.Rake => .64f,
                HuntMove.Breach => .46f,
                HuntMove.Quake => .69f,
                HuntMove.Scissor => .59f,
                HuntMove.Furnace => .56f,
                HuntMove.Whiteout => .76f,
                _ => .68f,
            };
            float sustain = cast?.move == HuntMove.Quake ? .12f : .038f;
            float load = Ramp(.04f, peak, wind) * (1 - Ramp(peak + sustain, 1, wind));
            float drive =
                cast?.armed == true ? Ramp(peak, 1, wind) : 1 - Ramp(.04f, .52f, recovery);
            // Preserve the angular velocity visually when a stagger aborts a windup.
            float release = 1 - Mathf.Exp(-15 * dt);
            bool interrupted = cast?.armed != true && recovery >= 1;
            loadPulse =
                dead ? 0
                : interrupted ? Mathf.Lerp(loadPulse, 0, release)
                : load;
            pushPulse =
                dead ? 0
                : interrupted ? Mathf.Lerp(pushPulse, 0, release)
                : drive;
            if (!dead && recovery < lastRecovery && recovery < .1f)
                impactWeight = cast?.move switch
                {
                    HuntMove.Quake => 1,
                    HuntMove.Whiteout => .83f,
                    HuntMove.Breach => .61f,
                    _ => .32f,
                };
            lastRecovery = recovery;
            impactWeight *= Mathf.Exp(-dt * 7);
            PeakSettle = Mathf.Max(PeakSettle, impactWeight);
        }

        void FollowThrough(float dt, bool dead)
        {
            // The heavier sternum settles after the head. Retain the previous
            // pose across stagger, takeoff, touchdown and attack interruption.
            if (settled && dt > 0)
            {
                float rate =
                    dead ? 21
                    : kind == 2 ? 17
                    : 26;
                float alpha = 1 - Mathf.Exp(-dt * rate);
                torso.localPosition = Vector3.Lerp(chestCenter, torso.localPosition, alpha);
                torso.localRotation = Quaternion.Slerp(chestPose, torso.localRotation, alpha);
                skull.localRotation = Quaternion.Slerp(
                    headPose,
                    skull.localRotation,
                    1 - Mathf.Exp(-dt * (rate + 8))
                );
                jaw.localRotation = Quaternion.Slerp(
                    mandiblePose,
                    jaw.localRotation,
                    1 - Mathf.Exp(-dt * (rate + 14))
                );
            }
            settled = true;
            chestCenter = torso.localPosition;
            chestPose = torso.localRotation;
            headPose = skull.localRotation;
            mandiblePose = jaw.localRotation;
            block.SetFloat(
                "_Gape",
                Mathf.DeltaAngle(0, mandiblePose.eulerAngles.x) * Mathf.Deg2Rad
            );
        }

        Quaternion GroundPivot(Vector3 foot)
        {
            var rotation = root.rotation;
            if (Contact == null || coarse && floor == null)
                return rotation;
            float radius = root.lossyScale.y * .22f;
            Vector3 forward = Contact(foot + root.forward * radius) - foot;
            Vector3 right = Contact(foot + root.right * radius) - foot;
            var normal = Vector3.Cross(forward, right);
            if (normal.sqrMagnitude < .000001f || Vector3.Dot(normal, root.up) <= 0)
                return rotation;
            return Quaternion.RotateTowards(
                rotation,
                Quaternion.FromToRotation(root.up, normal.normalized) * rotation,
                21
            );
        }

        void Pin(int i, Vector3 grounded, float time, bool audible)
        {
            plants[i] = grounded;
            planted[i] = true;
            steps[i].rest = GroundPivot(grounded);
            steps[i].moving = false;
            if (audible)
            {
                StepsTaken++;
                if (kind == 2 && time - contactAge > .23f)
                {
                    footDown = i;
                    contactAge = time;
                }
            }
        }

        Vector3 Support(
            int i,
            Vector3 goal,
            bool stance,
            float time,
            float dt,
            float speed,
            ref float lift
        )
        {
            ref var step = ref steps[i];
            float size = root.lossyScale.y;
            if (!planted[i] && !step.moving)
                Pin(i, Contact(goal), time, false);
            if (planted[i])
            {
                float tolerance = size * (.38f + .04f * (i % 3));
                var shift = Vector3.ProjectOnPlane(goal - plants[i], root.up);
                bool displaced = shift.sqrMagnitude > tolerance * tolerance;
                // Start the step while there is still some travel in the scapula.
                // On a steep ledge, lifting in place won't improve reach.
                var limb = skin.rig.limbs[i];
                float reach = (limb.upper + limb.lower + .155f) * size;
                bool extended =
                    (hips[i].position - plants[i]).sqrMagnitude > reach * reach
                    && shift.sqrMagnitude > .0144f * size * size;
                if (stance && !displaced && !extended)
                    return plants[i];
                // Lead with the stepping limb, let the opposite side take weight.
                step.from = plants[i];
                step.moving = true;
                step.elapsed = 0;
                step.duration = Mathf.Clamp(
                    .29f * size / Mathf.Max(speed, .01f),
                    .096f,
                    kind == 2 ? .222f : .17f
                );
                planted[i] = false;
            }
            step.elapsed += dt;
            float t = Mathf.Clamp01(step.elapsed / step.duration);
            var end = Contact(goal);
            if (t >= 1)
            {
                if (stance || speed < .25f)
                {
                    // The gait oscillator can still be in swing when a windup interrupts it.
                    // Commit the same ankle target to both the plant record and IK.
                    Pin(i, end, time, true);
                    lift = 0;
                    return end;
                }
                return end + root.up * (size * lift);
            }
            float path = Mathf.SmoothStep(0, 1, t);
            float peak = kind == 2 ? .126f : .101f;
            lift = Mathf.Max(lift, peak * Mathf.Sin(t * Mathf.PI));
            return Vector3.Lerp(step.from, end, path) + root.up * (size * lift);
        }

        void AimPaw(int i, float airborne, float lift, float fore, float dt, bool dead)
        {
            var ankle = feet[i];
            var facing = planted[i] && !dead ? steps[i].rest : root.rotation;
            float side = homes[i].x > 0 ? 1 : -1;
            float draw = Ramp(.04f, .58f, fore);
            float tip = airborne * 105 + Mathf.Min(lift * 34, 9) + draw * 9;
            float lateral = draw * (cast?.move == HuntMove.Rake ? 23 : 9);
            var goal =
                facing * Quaternion.Euler(tip, -side * lateral, side * (draw * 12 + airborne * 8));
            ankle.rotation = Quaternion.Slerp(
                anklePose[i],
                goal,
                dt > 0 && ankleReady[i] ? 1 - Mathf.Exp(-dt * 24) : 1
            );
            ankleReady[i] = true;
            anklePose[i] = ankle.rotation;
        }

        Quaternion[] anklePose;
        bool[] ankleReady;

        void PrepareGait()
        {
            steps = new Step[hips.Count];
            anklePose = new Quaternion[hips.Count];
            ankleReady = new bool[hips.Count];
        }

        void Reach(int i, Vector3 world)
        {
            // Allow the scapula to translate under the carapace on deep slopes
            // rather than yanking the ankle out of its planted position.
            var goal = root.InverseTransformPoint(world);
            var shoulder = hips[i].localPosition;
            var delta = goal - shoulder;
            var limb = skin.rig.limbs[i];
            float length = delta.magnitude;
            float excess =
                length
                - Mathf.Clamp(
                    length,
                    Mathf.Abs(limb.upper - limb.lower) + .007f,
                    limb.upper + limb.lower - .007f
                );
            if (excess == 0)
                return;
            float glide = planted[i] ? excess : Mathf.Clamp(excess, -.227f, .227f);
            hips[i].localPosition =
                shoulder + (length > .0001f ? delta / length : Vector3.down) * glide;
        }
    }
}
