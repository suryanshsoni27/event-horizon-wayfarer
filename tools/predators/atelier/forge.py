"""Author, reopen, evaluate and export the native Blender files with the bpy module.

Use --export-only to preserve manual edits. The game never needs Blender installed.
"""

import argparse
import struct
import bpy
from workspace import save
import numpy as np
from portrait import Portrait, PARTS, TITLES, SOURCE, RES, BLENDER, RUNTIME, source, normalize
from mantle import Cages


def flat(a):
    return np.ascontiguousarray(a, dtype=np.float32).ravel()


def vector(data, field="vector", size=3):
    out = np.empty(len(data) * size, np.float32)
    data.foreach_get(field, out)
    return out.reshape(-1, size)


def pigment():
    shader = bpy.data.materials.new("Wayfarer • natural pigment")
    shader.use_nodes = True
    tree = shader.node_tree
    paint = tree.nodes.new("ShaderNodeVertexColor")
    paint.layer_name = "Pigment"
    paint.location = (-460, 340)
    tree.links.new(paint.outputs["Color"], tree.nodes.get("Principled BSDF").inputs["Base Color"])
    return shader


def create(collection, mat, s, label, p, snarl, blink, color, uv, follow, faces, cage):
    m = bpy.data.meshes.new(label)
    m.from_pydata((p @ BLENDER).tolist(), [], faces.tolist())
    m.update()
    obj = bpy.data.objects.new(label, m)
    collection.objects.link(obj)
    obj["part"] = s.part
    obj["species"] = s.idx
    obj.location = (s.hinge @ BLENDER) + np.array([4.5 * int(s.sky), 5 * int(s.small), 0])
    m.polygons.foreach_set("use_smooth", np.ones(len(faces), np.bool_))
    m.color_attributes.new(name="Pigment", type="FLOAT_COLOR", domain="POINT").data.foreach_set(
        "color", flat(color)
    )
    for attr, values in [
        ("RidgeUV", uv[:, :3]),
        ("Motion", np.stack((uv[:, 3], follow, np.zeros(len(p))), axis=1)),
    ]:
        m.attributes.new(attr, "FLOAT_VECTOR", "POINT").data.foreach_set("vector", flat(values))
    m.materials.append(mat)
    obj.shape_key_add(name="Basis", from_mix=False)
    for key, data in [("Snarl", snarl), ("Blink", blink)]:
        if np.max(np.abs(data - p)) < 1e-7:
            continue
        block = obj.shape_key_add(name=key, from_mix=False)
        block.data.foreach_set("co", flat(data @ BLENDER))
    # The editable, grouped quads are the art source, the evaluated surfaces ship.
    # Keep the thin outer hairs at cage resolution. They project to a few pixels,
    # while the broader feather bases, lips and eyelids need smooth silhouettes.
    if cage and not s.small and label not in ("Guard hairs", "Vibrissae"):
        sub = obj.modifiers.new(name="Sculpt surface", type="SUBSURF")
        sub.subdivision_type = "CATMULL_CLARK"
        sub.levels = sub.render_levels = 1
        sub.show_only_control_edges = True
    return obj


def author(idx, target, design=Portrait, features=Cages, titles=TITLES):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.name = " / ".join(titles[idx])
    scene.tool_settings.use_keyframe_insert_auto = False
    mat = pigment()
    for k, v, f in source(idx):
        s = design(idx, k)
        if idx not in TITLES:
            # Some legacy noses include two opposite copies of an isolated face.
            # Their vertex normals cancel exactly. Discard the pair and orphan points.
            _, group, counts = np.unique(
                np.sort(f, axis=1), axis=0, return_inverse=True, return_counts=True
            )
            if np.any(counts > 1):
                live = f[counts[group.ravel()] == 1]
                used, remap = np.unique(live.ravel(), return_inverse=True)
                v, f = v[used], remap.reshape(-1, 3)
        name = s.title + (" • jaw" if s.lower else " • skull") + (" / far" if s.small else "")
        coll = bpy.data.collections.new(name)
        scene.collection.children.link(coll)
        create(coll, mat, s, name, *s.carve(v), np.zeros(len(v)), f, False)
        for label, g, q in features(s).build():
            create(
                coll,
                mat,
                s,
                label,
                g[:, :3],
                g[:, 3:6],
                g[:, 6:9],
                g[:, 9:13],
                g[:, 13:17],
                g[:, 17],
                q,
                True,
            )
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                space = area.spaces.active
                space.shading.color_type = "VERTEX"
                space.shading.show_cavity = True
                space.overlay.show_overlays = False
                space.region_3d.view_distance = 6.8
                space.region_3d.view_location = (2.21, -1.06, 0)
                space.region_3d.view_rotation = (0.79335, 0.60876, 0, 0)
                space.region_3d.view_perspective = "ORTHO"
    save(target)


def snapshot(obj, pose):
    keys = obj.data.shape_keys.key_blocks
    for key in keys:
        if key.name != "Basis":
            key.value = 1.0 if key.name == pose else 0.0
    graph = bpy.context.evaluated_depsgraph_get()
    # Read the evaluated mesh for every pose. Subdivision interpolates motion weights,
    # relief coordinates and pigment by exactly the same rule as the control cage.
    evaluated = obj.evaluated_get(graph)
    m = evaluated.data
    p = vector(m.vertices, "co") @ BLENDER.T
    if pose != "Basis":
        return p
    m.calc_loop_triangles()
    f = np.empty(3 * len(m.loop_triangles), dtype=np.int32)
    m.loop_triangles.foreach_get("vertices", f)
    c = vector(m.color_attributes["Pigment"].data, "color", 4)
    uv = vector(m.attributes["RidgeUV"].data)
    weight = vector(m.attributes["Motion"].data)
    normal = vector(m.vertices, "normal") @ BLENDER.T
    return p, normal, c, np.column_stack((uv, weight[:, 0])), weight[:, 1], f.reshape(-1, 3)


def evaluate(obj):
    p, n, c, uv, follow, f = snapshot(obj, "Basis")
    m = np.zeros(len(p), RUNTIME)
    m["p"] = p
    m["n"][:, :3] = np.round(normalize(n) * 32767)
    m["c"] = np.clip(np.round(c * 255), 0, 255)
    m["uv"] = uv
    for name in ("Snarl", "Blink"):
        if name in obj.data.shape_keys.key_blocks:
            m[name.lower()][:, :3] = snapshot(obj, name) - p
    m["snarl"][:, 3] = follow
    # The eyelid creases travel along the normal at mid blink.
    m["blink"][:, 3] = (np.abs(uv[:, 2] - 22) < 0.01) * np.linalg.norm(
        m["blink"][:, :3].astype(float), axis=1
    )
    if not np.isfinite(p).all() or np.any(np.linalg.norm(n, axis=1) < 0.5):
        raise ValueError("Degenerate surface in " + obj.name)
    return m, f


def export(idx, target, parts=PARTS):
    bpy.ops.wm.open_mainfile(filepath=str(target), load_ui=False, use_scripts=False)
    payload = bytearray(struct.pack("<4sII", b"WFF1", idx, len(parts)))
    for part in parts:
        meshes, triangles = [], []
        count = 0
        for obj in sorted(bpy.context.scene.objects, key=lambda o: o.name):
            if obj.get("part") != part:
                continue
            assert obj.type == "MESH" and obj.get("species") == idx
            m, f = evaluate(obj)
            triangles.append(f + count)
            count += len(m)
            meshes.append(m)
        vertices = np.concatenate(meshes)
        assert count < 65536
        faces = np.concatenate(triangles).astype("<u2")
        payload += struct.pack("<III", part, len(vertices), faces.size)
        payload += vertices.tobytes()
        payload += faces.tobytes() + bytes(-faces.nbytes % 4)
        print(idx, part, len(vertices), len(faces), flush=True)
    path = RES / f"visage{idx}.bytes"
    temp = path.with_suffix(".tmp")
    temp.write_bytes(payload)
    temp.replace(path)


if __name__ == "__main__":
    args = argparse.ArgumentParser(description=__doc__)
    args.add_argument("--export-only", action="store_true")
    args.add_argument("indices", type=int, nargs="*", default=sorted(TITLES))
    opts = args.parse_args()
    SOURCE.mkdir(parents=True, exist_ok=True)
    for idx in opts.indices:
        target = SOURCE / (TITLES[idx][0].replace(" ", "") + ".blend")
        if not opts.export_only:
            author(idx, target)
        export(idx, target)
