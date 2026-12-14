using UnityEngine;

// Parts share the existing shoulder, jaw and toe rig. Mirrored membranes sit on
// their own hinges so a player can read the attack before the beast commits.
public sealed partial class SurfaceArt
{
    static Vector3 R(float x, float y, float z) => new Vector3(x, y, z);

    void AddHinges(CreatureView view)
    {
        for (int i = 0; i < 2; i++)
        {
            var side = i == 0 ? -1 : 1;
            var t = JointMotion.Joint("Threat fan", view.torso, R(side * 0.286f, 0.068f, 0.73f));
            var plate = MeshObject("Sensory spines", t, FaunaMesh(view.species, 7), Hide());
            plate.transform.localScale = R(side, 1, 1);
            if (i == 0)
                view.leftCrest = t;
            else
                view.rightCrest = t;
        }
    }
}
