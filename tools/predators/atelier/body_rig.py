"""Native Blender armatures and additive performance clips. Feet are solved in game."""

from math import pi, sin
import bpy
import numpy as np
from mathutils import Vector, Matrix
from scipy.spatial.transform import Rotation
from portrait import BLENDER
from body_plan import MOVERS, FRAMES


def frame_pose(s, t):
    # The first 32 frames are anticipation. The marker at 33 is contact. The
    # remaining 48 are follow-through. Unity maps both halves to the actual cast.
    prep, drive, settle = {
        "2": (0.61, 0.92, 1.3),
        "5": (0.46, 0.94, 1.26),
        "8": (0.723, 1.013, 1.233),
        "2d": (0.58, 0.956, 1.371),
        "5d": (0.53, 1.013, 1.33),
        "8d": (0.776, 1.03, 1.31),
    }.get(s.key, (0.55, 0.97, 1.29))

    def pulse(a, b, c):
        k = min(1.0, max(0.0, (t - a) / (b - a) if t < b else (c - t) / (c - b)))
        return k * k * (3 - 2 * k)

    load = pulse(0, prep, drive)
    strike = pulse(prep * 0.96, drive, settle)
    rebound = pulse(drive, settle, 1.96)
    ease = pulse(settle, 1.73, 2.5)
    twist, lift, spread, counter = s.design.action
    flank = load - 0.83 * strike + 0.34 * rebound - 0.11 * ease
    arch = load - 0.56 * strike - 0.17 * rebound + 0.064 * ease
    # Independent counter-rotation, dorsal fan, sternum and left/right scapulae.
    yield (0, -0.26 * lift * arch, -0.042 * flank), (
        4 * arch,
        counter * flank,
        -0.28 * counter * flank,
    )
    yield (0, 0.52 * lift * arch, -0.058 * load), (
        -10 * arch,
        twist * flank * 0.54,
        twist * 0.23 * flank,
    )
    yield (0, -0.27 * lift * arch, 0.056 * strike), (-6 * arch, -0.326 * twist * flank, 1.8 * flank)
    for side in (-1, 1):
        reach = 0.5 * (side + 1)
        if s.key == "2":
            extend = (1 if side == 1 else 0.19) * flank
        elif s.key == "5":
            extend = -0.68 * load + 0.42 * strike - 0.21 * rebound
        elif s.key == "8":
            extend = load - 0.59 * strike + 0.243 * rebound
        elif s.key == "2d":
            extend = (0.17 + 0.83 * reach) * flank
        elif s.key == "5d":
            extend = 0.73 * pulse(0.07, 0.74, 1.13) + 0.43 * strike - 0.34 * rebound
        elif s.key == "8d":
            extend = -0.72 * load + 0.81 * strike - 0.27 * rebound
        else:
            extend = arch * (0.63 + 0.19 * side)
        move = spread * extend
        yield (side * 0.046 * extend, lift * 0.51 * extend, 0.099 * extend), (
            -move * 0.38,
            side * move * 0.54,
            side * move,
        )


def armature(s, coll):
    skeleton = bpy.data.armatures.new(s.title + " • deformation")
    rig = bpy.data.objects.new(s.title + " • controls", skeleton)
    coll.objects.link(rig)
    rig["form"] = s.key
    rig.show_in_front = False
    skeleton.display_type = "STICK"
    bpy.context.view_layer.objects.active = rig
    rig.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    for i, (pos, q) in enumerate(s.pivots):
        bone = skeleton.edit_bones.new(s.names[i])
        bone.head = pos @ BLENDER
        if 0 < i < s.mover:
            limb = (i - 1) % 4
            end = s.pivots[i + 1][0] if limb < 3 else pos + [0, 0, 0.205]
            bone.tail = end @ BLENDER
        else:
            bone.tail = (pos + np.array([0, 0, 0.273 if i != 0 else 0.492])) @ BLENDER
        if s.parents[i] is not None:
            bone.parent = skeleton.edit_bones[s.names[s.parents[i]]]
    bpy.ops.object.mode_set(mode="OBJECT")
    for i, b in enumerate(s.names):
        skeleton.bones[b]["channel"] = i
    scene = bpy.context.scene
    scene.frame_start = 1
    scene.frame_end = 81
    scene.render.fps = 24
    scene.timeline_markers.new("Contact", frame=33)
    scene.timeline_markers.new("Recover", frame=45)
    for frame in FRAMES:
        for label, (move, angles) in zip(MOVERS, frame_pose(s, (frame - 1) / 32)):
            pb = rig.pose.bones[label]
            basis = pb.bone.matrix_local.to_3x3()
            local = Rotation.from_euler("xyz", angles, degrees=True).as_matrix()
            q = (basis.transposed() @ Matrix(BLENDER.T @ local @ BLENDER) @ basis).to_quaternion()
            pb.rotation_mode = "QUATERNION"
            pb.rotation_quaternion = q
            pb.location = basis.transposed() @ Vector(np.array(move) @ BLENDER)
            pb.keyframe_insert(data_path="location", frame=frame, group=label)
            pb.keyframe_insert(data_path="rotation_quaternion", frame=frame, group=label)
    rig.animation_data.action.name = s.title + " / Load • Strike • Recover"
    scene.frame_set(1)
    return rig


def capture_clip(rig):
    frames = []
    scene = bpy.context.scene
    for frame in range(1, 82, 4):
        scene.frame_set(frame)
        rows = []
        for name in MOVERS:
            pb = rig.pose.bones[name]
            delta = pb.matrix @ pb.bone.matrix_local.inverted()
            matrix = BLENDER @ np.array(delta.to_3x3()) @ BLENDER.T
            move = np.array(pb.head - pb.bone.head_local) @ BLENDER.T
            rows.append(np.r_[move, Rotation.from_matrix(matrix).as_quat()])
        frames.append(rows)
    scene.frame_set(1)
    clip = np.array(frames, dtype="<f4")
    assert np.isfinite(clip).all() and np.max(abs(clip[:, :, :3])) < 0.39
    return clip


def bind(obj, s, rig, ids, weights):
    # Store normal Blender deformation groups. Bulk the weights by channel and byte.
    wt = np.rint(weights * 255).astype(int)
    wt[:, 0] += 255 - wt.sum(1)
    for i, name in enumerate(s.names):
        group = obj.vertex_groups.new(name=name)
        at, which = np.where((ids == i) & (wt > 0))
        amount = wt[at, which]
        for value in np.unique(amount):
            group.add(at[amount == value].tolist(), float(value) / 255.0, "REPLACE")
    modifier = obj.modifiers.new(name="Preserve volume", type="ARMATURE")
    modifier.object = rig
    modifier.use_deform_preserve_volume = True
