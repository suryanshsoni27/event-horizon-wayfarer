using UnityEngine;

public sealed partial class SurfaceArt
{
    public sealed partial class CreatureView
    {
        static readonly int ExpressionId = Shader.PropertyToID("_Expression");
        static readonly int PupilId = Shader.PropertyToID("_Pupil");
        Vector3 previousAxis,
            tipLag,
            lagRate;
        float previousGape;

        // A damped follower in head space keeps a planetary origin shift or a camera cut
        // from flinging the mane. Jaw closure and a turn of the neck excite different axes.
        void PosePortrait(float dt, bool dead, float beat)
        {
            Vector3 axis = root.InverseTransformDirection(skull.forward);
            float opening = block.GetFloat("_Gape");
            if (previousAxis != Vector3.zero && dt > 0)
            {
                Vector3 turn = Vector3.ClampMagnitude(axis - previousAxis, .46f);
                lagRate -=
                    new Vector3(turn.x, turn.y, Mathf.Clamp(opening - previousGape, -.38f, .38f))
                    * 4.7f;
            }
            previousAxis = axis;
            previousGape = opening;
            float frequency =
                species.biome == SurfaceEcology.Biome.Arid ? 14f
                : wings != null ? 10.5f
                : 8.5f;
            int count = Mathf.Max(1, Mathf.CeilToInt(dt * 90));
            float h = dt / count;
            for (int i = 0; i < count; i++)
            {
                lagRate -= (frequency * frequency * tipLag + 1.17f * frequency * lagRate) * h;
                tipLag = Vector3.ClampMagnitude(tipLag + h * lagRate, .239f);
            }
            float snarl = dead
                ? 0
                : Mathf.Clamp01(
                    .073f
                        + .05f * Mathf.Sin(beat * 2.24f)
                        + brace * 1.27f
                        + recoil * .74f
                        + reaction * .48f
                );
            block.SetVector(ExpressionId, new Vector4(tipLag.x, tipLag.y, tipLag.z, snarl));
            var pupil = block.GetVector(PupilId);
            // Close quickly, hold through peak pressure, then open over a longer arc.
            float pulse = Mathf.Repeat(beat, 4.1f) - 2.05f;
            float blink = Ramp(-.118f, -.029f, pulse) * (1 - Ramp(.026f, .186f, pulse));
            float protect = Ramp(.27f, .72f, reaction);
            pupil.z = dead ? 1 : Mathf.Max(protect, blink * (1 - .93f * snarl));
            pupil.w = snarl;
            block.SetVector(PupilId, pupil);
        }
    }
}
