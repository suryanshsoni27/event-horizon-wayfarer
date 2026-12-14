using UnityEngine;

public sealed partial class SurfaceArt
{
    void GrowWings(CreatureView view)
    {
        var species = view.species;
        var skin = Hide();
        view.skull.localPosition = new Vector3(0, .186f, 1.432f);
        view.skull.localScale = new Vector3(.79f, .766f, .884f);
        MeshObject("Serrated cervical mantle", view.torso, FaunaMesh(species, 10), skin);
        view.wings = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            var sign = i == 0 ? -1 : 1;
            var hinge = JointMotion.Joint(
                "Scapular hinge",
                view.torso,
                new Vector3(.41f * sign, .16f, .021f)
            );
            var wing = MeshObject(
                "Carpus, digits and scalloped sails",
                hinge,
                FaunaMesh(species, 9),
                skin
            );
            wing.transform.localScale = new Vector3(sign, 1, 1);
            view.wings[i] = hinge;
        }
        var at = view.torso;
        for (int i = 0; i < 8; i++)
        {
            var link = JointMotion.Joint(
                "Caudal stabilizer",
                at,
                new Vector3(0, .029f, i == 0 ? -1.109f : -.521f)
            );
            link.localScale =
                Vector3.one
                * (
                    i == 0 ? 1.29f
                    : i < 5 ? .907f
                    : .767f
                );
            MeshObject("Bony rudder", link, FaunaMesh(species, 11), skin);
            view.tail.Add(link);
            at = link;
        }
    }

    public sealed partial class CreatureView
    {
        public Transform[] wings;
        public float flight,
            bank;
        public Vector3 Mouth => skull.TransformPoint(new Vector3(0, -.14f, .976f));

        void Soar(float time, float windup, float strike, float collapse)
        {
            float beat = time * 4.76f + instinct * 6.13f;
            float lift = Mathf.Sin(beat);
            float air = flight * (1 - collapse);
            float dihedral = Mathf.Lerp(61, 14 + lift * 27, air) + windup * 9;
            float fold = Mathf.Lerp(68, 9 + Mathf.Cos(beat) * 6, air);
            for (int j = 0; j < 2; j++)
            {
                float side = j == 0 ? -1 : 1;
                wings[j].localRotation = Quaternion.Euler(
                    -4 + Mathf.Cos(beat) * 8,
                    side * fold,
                    side * dihedral
                );
            }
            block.SetFloat("_Camber", -.339f * Mathf.Cos(beat) * air - .086f);
            torso.localPosition += Vector3.up * (air * .068f * Mathf.Sin(beat - 2.42f));
            torso.localRotation = Quaternion.Euler(
                air * (5 + lift * 3.1f) + strike * 8 - windup * 4,
                0,
                bank + collapse * 74
            );
            skull.localRotation = Quaternion.Euler(
                8 + air * 11 + windup * 10 - 2 * lift,
                Mathf.Sin(time * 1.41f) * 4,
                -bank * .68f
            );
            for (int i = 0; i < tail.Count; i++)
                tail[i].localRotation = Quaternion.Euler(
                    Mathf.Cos(beat - i * .51f) * 3.9f + (i == 0 ? -12 : 2.5f),
                    Mathf.Sin(beat * .436f - i * .54f) * 8 - bank * .159f,
                    0
                );
        }
    }
}
