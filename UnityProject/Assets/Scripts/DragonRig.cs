using UnityEngine;

public sealed partial class SurfaceArt
{
    void GrowWings(CreatureView view)
    {
        var species = view.species;
        var skin = Hide();
        view.skull.localPosition = new Vector3(0, .186f, 1.432f);
        view.skull.localScale = species.biome switch
        {
            SurfaceEcology.Biome.Arid => new Vector3(.96f, .91f, .915f),
            SurfaceEcology.Biome.Frozen => new Vector3(.744f, .86f, .966f),
            _ => new Vector3(.87f, .846f, .946f),
        };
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
        internal float landTime = -10;
        public Transform[] wings;
        public float flight,
            bank;
        internal float snout = .976f;
        internal float BillReach => skull.localPosition.z + snout * skull.localScale.z;
        public Vector3 Mouth => skull.TransformPoint(new Vector3(0, -.14f, snout));

        static readonly int Keel = Shader.PropertyToID("_Keel");

        // The wings have mirrored attachment transforms. Express each animal's
        // midline in the corresponding mesh coordinates after banking and flare.
        Vector4 KeelPlane(int wing)
        {
            Transform hinge = wings[wing];
            float sign = wing == 0 ? -1 : 1;
            Vector3 row = Quaternion.Inverse(hinge.localRotation) * Vector3.right;
            row = Vector3.Scale(row, hinge.localScale);
            return new Vector4(row.x, row.y * sign, row.z * sign, hinge.localPosition.x * sign);
        }

        void Soar(float time, float windup, float strike, float collapse)
        {
            bool frost = species.biome == SurfaceEcology.Biome.Frozen;
            bool sand = species.biome == SurfaceEcology.Biome.Arid;
            float beat =
                time
                    * (
                        frost ? 2.85f
                        : sand ? 4.21f
                        : 3.52f
                    )
                + instinct * 6.13f;
            // Unequal downstroke and recovery. A high bank loads the outside wing.
            float stroke = beat - .31f * Mathf.Cos(beat);
            float glide = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Abs(bank) / 13));
            float tuck = Mathf.SmoothStep(0, 1, windup);
            float lift = Mathf.Sin(stroke) * (1 - glide * (frost ? .89f : .55f)) * (1 - tuck);
            float air = flight * (1 - collapse);
            float since = Mathf.Clamp01((time - landTime) / .81f);
            float compress = Mathf.Sin(since * Mathf.PI) * (1 - since) * 1.73f;
            float dihedral =
                Mathf.Lerp(sand ? 39 : 47, 13 + lift * 31, air)
                + tuck * Mathf.Lerp(7, 19, air)
                + compress * 6;
            float fold = Mathf.Lerp(sand ? 46 : 50, 8 + Mathf.Cos(stroke) * 7 + tuck * 25, air);
            block.SetFloat("_Tuck", .48f * (1 - air) + .16f * tuck);
            for (int j = 0; j < 2; j++)
            {
                float side = j == 0 ? -1 : 1;
                wings[j].localRotation = Quaternion.Euler(
                    -4 + Mathf.Cos(beat) * 8,
                    side * fold,
                    side * dihedral - bank * .24f
                );
            }
            block.SetFloat("_Camber", -.34f * Mathf.Cos(stroke) * air * (1 - .72f * glide) - .089f);
            torso.localPosition +=
                Vector3.up
                * (
                    air * .092f * Mathf.Sin(stroke - 2.42f) * (1 - glide)
                    - strike * .074f
                    - compress * .171f
                );
            torso.localRotation = Quaternion.Euler(
                air * (4 + lift * 4.7f + tuck * 13) + strike * 8 - windup * 4 + compress * 6,
                0,
                bank + collapse * 74
            );
            float counter = Mathf.Sin(time * (frost ? .86f : 1.41f) + instinct * 2);
            float lineUp = Mathf.Sin(tuck * Mathf.PI);
            skull.localRotation = Quaternion.Euler(
                8 + air * 12 - tuck * (sand ? 4 : 12) - 2 * lift + compress * 8,
                counter * (sand ? 8 : 4) * (1 - tuck) - bank * .49f,
                -bank * .68f
                    + (
                        frost ? -9
                        : sand ? 12
                        : 6
                    ) * lineUp
            );
            for (int i = 0; i < tail.Count; i++)
                tail[i].localRotation = Quaternion.Euler(
                    Mathf.Cos(stroke - i * .51f) * 3.9f * air + (i == 0 ? -12 : 2.5f),
                    Mathf.Sin(beat * .436f - i * .54f) * 6 - bank * .19f + tuck * 5,
                    0
                );
        }
    }
}
