using System;
using UnityEngine;

internal sealed partial class RiftBasin
{
    internal Vector3 Footing(Vector3 world, float sole)
    {
        // The visible floor is a triangular approximation of the native terrain.
        // Use the exact same triangles for planted paws as for falling rubble.
        return world + site.Up * (sole - HeightAboveFloor(world));
    }

    internal float HeightAboveFloor(Vector3 world)
    {
        var p = root.transform.InverseTransformPoint(world);
        return p.y - SupportHeight(p);
    }
}

public sealed partial class DefenseGame
{
    internal RiftBasin PawSurface => ArenaBattle ? basin : null;
}

public sealed partial class SurfaceArt
{
    internal sealed partial class PredatorRig
    {
        // Foremost and two outside support points on the actual claw/hoof mesh.
        // Read the existing WFS vertex stream before the CPU copy is released.
        internal Vector3[] toes;

        internal void FindToes(byte[] data, int start, int count)
        {
            toes = new Vector3[limbs.Length * 3];
            for (int index = start; index < start + count * 48; index += 48)
            {
                // TexCoord1 and TexCoord2 are the joint and weight byte quads.
                // Only rigid vertices follow this digit transform exactly.
                int joint = data[index + 32];
                if (joint < 4 || joint >= FirstMover || (joint & 3) != 0 || data[index + 36] != 255)
                    continue;
                var position = new Vector3(
                    BitConverter.ToSingle(data, index),
                    BitConverter.ToSingle(data, index + 4),
                    BitConverter.ToSingle(data, index + 8)
                );
                var offset = inverseRest[joint] * (position - pivot[joint]);
                for (int j = 0; j < 3; j++)
                {
                    var axis = new Vector3((j - 1) * .84f, -.6f, 1);
                    int slot = (joint / 4 - 1) * 3 + j;
                    if (Vector3.Dot(offset, axis) > Vector3.Dot(toes[slot], axis))
                        toes[slot] = offset;
                }
            }
        }
    }

    public sealed partial class CreatureView
    {
        internal RiftBasin floor;

        // A normal at the wrist misses narrow ridges below a long claw.
        // Only pitch a planted foot, never slide its IK anchor or rotate the hip.
        internal void FitDigits(int i, float dt, bool dead)
        {
            if (floor == null || dead || !planted[i] || flight > .05f || dt <= 0)
                return;
            Transform paw = feet[i];
            float lowest = float.PositiveInfinity;
            Vector3 support = default;
            for (int j = 0; j < 3; j++)
            {
                var tip = DigitPoint(i, j);
                float clearance = floor.HeightAboveFloor(tip);
                if (clearance < lowest)
                {
                    lowest = clearance;
                    support = tip;
                }
            }
            float gap = lowest - .018f * root.lossyScale.y;
            if (Mathf.Abs(gap) < .012f)
                return;
            float arm = Vector3.Dot(support - paw.position, paw.forward);
            if (arm < .11f)
                return;
            float pitch = Mathf.Clamp(Mathf.Atan2(gap, arm) * Mathf.Rad2Deg, -17, 13);
            // Leave the smoothed base orientation alone. Otherwise the correction
            // would accumulate in AimPaw and feed back into subsequent frames.
            paw.rotation *= Quaternion.AngleAxis(pitch, Vector3.right);
        }

        internal Vector3 DigitPoint(int i, int j)
        {
            var rig = skin.rig;
            int digit = 4 * i + 4;
            var axis = feet[i].rotation;
            Vector3 local =
                rig.pivot[digit]
                - rig.pivot[digit - 1]
                + Quaternion.AngleAxis(skin.curl[i], Vector3.right) * rig.toes[3 * i + j];
            return feet[i].position + axis * local * root.lossyScale.y;
        }
    }
}
