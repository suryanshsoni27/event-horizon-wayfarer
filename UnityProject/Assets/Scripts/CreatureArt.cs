using System.Collections.Generic;
using UnityEngine;

public sealed partial class SurfaceArt
{
    readonly Dictionary<int, Mesh> faunaMeshes = new Dictionary<int, Mesh>();

    public CreatureView Creature(Transform parent, int kind)
    {
        return Creature(parent, SurfaceEcology.For("HOME", kind));
    }

    public CreatureView Creature(
        Transform parent,
        SurfaceEcology.Species species,
        bool dragon = false,
        bool glider = false
    )
    {
        if (species.humanoid)
            return Humanoid(parent, species);
        int kind = species.role;
        bool desert = species.biome == SurfaceEcology.Biome.Arid,
            ice = species.biome == SurfaceEcology.Biome.Frozen;
        var chitin = Hide();
        var face = FaceMaterial(kind);
        var view = new CreatureView { kind = kind, species = species };
        view.root = new GameObject(species.name).transform;
        view.root.SetParent(parent, false);
        view.torso = JointMotion.Joint("Breathing and attack thorax", view.root, Vector3.zero);
        if (glider)
            MeshObject("Ray mantle", view.torso, FaunaMesh(species, 13), chitin);
        else
            AttachRig(view, dragon);
        view.skull = JointMotion.Joint("Cervical pivot", view.torso, new Vector3(0, .05f, .61f));
        MeshObject(
            "Brow, horns, palate and live eyes",
            view.skull,
            FaunaMesh(species, dragon ? 14 : 8),
            face
        ).transform.localPosition = -view.skull.localPosition;
        view.jaw = JointMotion.Joint(
            "Biting mandible hinge",
            view.skull,
            new Vector3(0, -.143f, 1.02f) - view.skull.localPosition
        );
        MeshObject(
            "Hinged jaw / individual teeth",
            view.jaw,
            FaunaMesh(species, dragon ? 15 : 4),
            face
        );
        if (kind == 2)
        {
            // Advance the muzzle with the baked jaw. Keep the throat pivot in bind space.
            view.snout =
                dragon
                    ? (
                        desert ? 1.15f
                        : ice ? 1.52f
                        : 1.39f
                    )
                : desert ? .95f
                : ice ? 1.16f
                : 1.08f;
            view.skull.localScale =
                desert ? new Vector3(1.14f, .94f, 1.08f)
                : ice ? new Vector3(.96f, 1.07f, 1.06f)
                : new Vector3(1.03f, .97f, 1);
        }
        if (glider)
            GrowFins(view);
        if (dragon)
            GrowWings(view);
        // Scanned rest sockets and soles are the same pivots used by the Blender weights.
        int limbs = view.skin?.Count ?? 0;
        for (int i = 0; i < limbs; i++)
        {
            var rig = view.skin.rig;
            var bones = rig.limbs[i];
            int j = i * 4 + 1;
            var hip = JointMotion.Joint("Leg hip / IK", view.root, rig.pivot[j]);
            var knee = JointMotion.Joint("Leg knee / IK", hip, Vector3.down * bones.upper);
            var foot = JointMotion.Joint("Ground planted talons", knee, Vector3.down * bones.lower);
            view.hips.Add(hip);
            view.knees.Add(knee);
            view.feet.Add(foot);
            view.homes.Add(rig.pivot[j + 2]);
            view.plants.Add(Vector3.zero);
            view.planted.Add(false);
        }

        if (!glider && !dragon && (desert || (!ice && kind == 0)))
        {
            Transform parentJoint = view.torso;
            for (int j = 0; j < (desert ? 4 : 3); j++)
            {
                var t = JointMotion.Joint(
                    desert ? "Articulated stinger segment" : "Counterbalance tail",
                    parentJoint,
                    j == 0 ? new Vector3(0, .05f, -1) : new Vector3(0, 0, -.46f)
                );
                MeshObject("Tapered caudal armor", t, FaunaMesh(species, 5), chitin);
                t.localScale = Vector3.one * (1 - j * .12f);
                view.tail.Add(t);
                parentJoint = t;
            }
        }

        if (!dragon && desert && kind != 1)
            for (int side = -1; side <= 1; side += 2)
            {
                var p = JointMotion.Joint(
                    "Closing grasping pincer",
                    view.torso,
                    new Vector3(side * .63f, -.08f, .65f)
                );
                var piece = MeshObject("Chitin chela", p, FaunaMesh(species, 6), chitin);
                piece.transform.localScale = new Vector3(side, 1, 1);
                view.pincers.Add(p);
            }

        if (!glider && !dragon)
            AddHinges(view);
        view.DetailCache(distant);
        view.renderers.AddRange(view.root.GetComponentsInChildren<Renderer>());
        view.BindTissues();
        return view;
    }
}
