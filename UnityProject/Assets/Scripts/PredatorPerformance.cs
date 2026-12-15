using System.IO;
using UnityEngine;

public sealed partial class SurfaceArt
{
    internal sealed partial class PredatorRig
    {
        // Up to eight four-bone legs, a root and five authored torso channels.
        internal const int ExtraBones = 5,
            Capacity = 1 + 8 * 4 + ExtraBones;

        internal struct Limb
        {
            internal float upper,
                lower;
            internal Vector3 pole;
        }

        internal struct PoseKey
        {
            internal Vector3 shift;
            internal Quaternion rotation;
        }

        internal readonly Limb[] limbs;
        internal PoseKey[] clip;
        internal int contact;
        internal int FirstMover => 1 + 4 * limbs.Length;

        internal void BindBody(BinaryReader reader, bool animated)
        {
            for (int i = 0; i < limbs.Length; i++)
            {
                int j = 1 + 4 * i;
                var upper = pivot[j + 1] - pivot[j];
                var lower = pivot[j + 2] - pivot[j + 1];
                var bend = Vector3.ProjectOnPlane(upper, upper + lower);
                if (
                    upper.magnitude < .12f
                    || lower.magnitude < .12f
                    || upper.magnitude > 1.4f
                    || lower.magnitude > 1.4f
                    || bend.sqrMagnitude < .00001f
                )
                    throw new InvalidDataException("Invalid limb geometry");
                limbs[i] = new Limb
                {
                    upper = upper.magnitude,
                    lower = lower.magnitude,
                    pole = bend.normalized,
                };
            }
            if (!animated)
                return;
            int frames = reader.ReadInt32();
            contact = reader.ReadInt32();
            if (frames < 3 || frames > 121 || contact < 1 || contact >= frames - 1)
                throw new InvalidDataException("Invalid strike clip");
            clip = new PoseKey[frames * ExtraBones];
            for (int i = 0; i < clip.Length; i++)
            {
                var offset = new Vector3(
                    reader.ReadSingle(),
                    reader.ReadSingle(),
                    reader.ReadSingle()
                );
                var rotation = new Quaternion(
                    reader.ReadSingle(),
                    reader.ReadSingle(),
                    reader.ReadSingle(),
                    reader.ReadSingle()
                );
                if (
                    !(offset.sqrMagnitude < .4f)
                    || !(Mathf.Abs(Quaternion.Dot(rotation, rotation) - 1) < .001f)
                )
                    throw new InvalidDataException("Invalid strike sample");
                clip[i] = new PoseKey { shift = offset, rotation = rotation };
            }
        }
    }

    internal sealed partial class MusclePalette
    {
        readonly PredatorRig.PoseKey[] performance = new PredatorRig.PoseKey[
            PredatorRig.ExtraBones
        ];
        float clock;
        bool ready;
        internal float Excursion { get; private set; }

        // Each movement has two normalized intervals separated by the same contact marker
        // that resolves ground damage. Interrupted casts blend from the current pressure.
        internal void Perform(
            float time,
            float dt,
            HuntStrike cast,
            float brace,
            float recoil,
            bool dead
        )
        {
            clock = time;
            if (rig.clip == null)
                return;
            int last = rig.clip.Length / PredatorRig.ExtraBones - 1;
            float t =
                dead ? 0
                : cast == null ? Mathf.Lerp(0, rig.contact, Mathf.Clamp01(brace * .819f + recoil))
                : cast.armed ? rig.contact * cast.Windup
                : Mathf.Lerp(rig.contact, last, cast.Follow);
            int at = Mathf.Clamp((int)t, 0, last - 1);
            float fraction = t - at;
            bool reflect = cast != null && cast.hand < 0;
            float inertia = ready
                ? 1
                    - Mathf.Exp(
                        -dt * (dead || cast != null && !cast.armed && cast.Follow >= 1 ? 13 : 35)
                    )
                : 1;
            Excursion = 0;
            for (int i = 0; i < PredatorRig.ExtraBones; i++)
            {
                int channel = reflect && i >= 3 ? 7 - i : i;
                int slot = at * PredatorRig.ExtraBones + channel;
                ref var a = ref rig.clip[slot];
                ref var b = ref rig.clip[slot + PredatorRig.ExtraBones];
                Vector3 p = Vector3.Lerp(a.shift, b.shift, fraction);
                Quaternion q = Quaternion.Slerp(a.rotation, b.rotation, fraction);
                if (reflect)
                {
                    p.x = -p.x;
                    q.y = -q.y;
                    q.z = -q.z;
                }
                ref var pose = ref performance[i];
                pose.shift = Vector3.Lerp(pose.shift, p, inertia);
                pose.rotation = ready ? Quaternion.Slerp(pose.rotation, q, inertia) : q;
                Excursion = Mathf.Max(Excursion, pose.shift.magnitude);
                int j = rig.FirstMover + i;
                // The scapula slides with the loaded foreleg under the armoured shoulder.
                float shoulder = i >= 3 ? force[i - 2].x : 0;
                Vector3 drift = Vector3.up * (.057f * shoulder);
                Write(j, rig.pivot[j] + pose.shift + drift, pose.rotation);
            }
            ready = true;
        }
    }
}
