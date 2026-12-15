"""Author, save and re-open Wayfarer full bodies. Use --export-only for artist revisions."""

import argparse, gzip, struct
import bpy
import numpy as np
from scipy.spatial.transform import Rotation
from portrait import RES, SOURCE, BLENDER, BASE, RUNTIME, HINGE, normalize
from body_plan import DESIGNS, Model, MOVERS, STRIKE_FRAME
from body_clay import skin, reduce_surface
from body_skin import influence, paint
from body_shell import Shell
from body_scutes import panels
from body_rig import armature, capture_clip, bind
from forge import vector, flat, pigment
from workspace import save

DT = np.dtype(BASE + [("joint", "u1", 4), ("weight", "u1", 4), ("delta", "<f2", 4)])


def surface(coll, mat, title, p, f, colors):
    mesh = bpy.data.meshes.new(title)
    mesh.from_pydata((p @ BLENDER).tolist(), [], f.tolist())
    mesh.update()
    mesh.polygons.foreach_set("use_smooth", np.ones(len(mesh.polygons), np.bool_))
    mesh.color_attributes.new(name="Pigment", type="FLOAT_COLOR", domain="POINT").data.foreach_set(
        "color", flat(colors)
    )
    mesh.materials.append(mat)
    obj = bpy.data.objects.new(title, mesh)
    coll.objects.link(obj)
    return obj


def deform(coll, mat, rig, s, lod, title, p, f, color, uv, ids, w, delta, dermis=False):
    obj = surface(coll, mat, title, p, f, color)
    obj["lod"] = lod
    obj["dermis"] = dermis
    for name, array in [("Tissue", uv[:, :3]), ("Compliance", delta[:, 1:])]:
        obj.data.attributes.new(name, "FLOAT_VECTOR", "POINT").data.foreach_set(
            "vector", flat(array)
        )
    for name, value in [("Follow", uv[:, 3]), ("Limb", delta[:, 0])]:
        obj.data.attributes.new(name, "FLOAT", "POINT").data.foreach_set("value", flat(value))
    bind(obj, s, rig, ids, w)


def existing(s, face):
    # Low tier live resources give a lightweight fit reference. These pieces are
    # still rendered by their original jaw, membrane and tail drivers in Unity.
    file = ("visage" if face else "brood") + str(s.idx) + ".bytes"
    raw = (RES / file).read_bytes()
    n = struct.unpack_from("<I", raw, 8)[0]
    at = 12
    dt = RUNTIME if face else np.dtype(BASE)
    result = {}
    for _ in range(n):
        part, count, idx = struct.unpack_from("<3I", raw, at)
        at += 12
        v = np.frombuffer(raw, dt, count, at)
        at += count * dt.itemsize
        tri = np.frombuffer(raw, "<u2", idx, at).reshape(-1, 3)
        at += (idx * 2 + 3) & ~3
        if part >= 16:
            result[part - 16] = (v, tri)
    return result


def context(s, coll, mat):
    parts = existing(s, False)
    if s.boss:
        parts.update(existing(s, True))

    def show(k, title, at=(0, 0, 0), scale=(1, 1, 1), origin=(0, 0, 0), rotate=0):
        v, f = parts[k]
        p = (v["p"] + origin) * scale
        if rotate:
            p = Rotation.from_euler("y", rotate, degrees=True).apply(p)
        if np.prod(scale) < 0:
            f = f[:, ::-1]
        obj = surface(
            coll, mat, title, p + at, f, np.column_stack((v["c"][:, :3] / 255.0, np.ones(len(p))))
        )
        obj.hide_select = True

    hinge = np.array([0, 0.05, 0.61])
    root = np.array([0, 0.186, 1.432]) if s.sky else hinge
    ratio = (
        np.array(
            (
                [(0.87, 0.846, 0.946), (0.96, 0.91, 0.915), (0.744, 0.86, 0.966)]
                if s.sky
                else [(1.03, 0.97, 1.0), (1.14, 0.94, 1.08), (0.96, 1.07, 1.06)]
            )[s.region]
        )
        if s.boss
        else np.ones(3)
    )
    show(14 if s.sky else 8, "Face", root, ratio, -hinge)
    show(15 if s.sky else 4, "Mandible", root + (HINGE - hinge) * ratio, ratio)
    if s.sky:
        show(10, "Neck")
        for side in (-1, 1):
            show(9, "Flight surface", (0.41 * side, 0.16, 0.021), (side, 1, 1))
        at = np.zeros(3)
        scale = 1
        for i in range(8):
            at += np.array([0, 0.029, -1.109 if i == 0 else -0.521]) * scale
            scale *= 1.29 if i == 0 else 0.907 if i < 5 else 0.767
            show(11, "Rudder", at, np.full(3, scale))
    else:
        for side in (-1, 1):
            show(7, "Fan", (0.286 * side, 0.068, 0.73), (side, 1, 1), rotate=side * 27)
            if 6 in parts:
                show(6, "Chela", (0.63 * side, -0.08, 0.65), (side, 1, 1))
        if 5 in parts:
            scale = 1
            z = -1
            for i in range(4 if s.region == 1 else 3):
                scale *= 1 - i * 0.12
                show(5, "Tail", (0, 0.05, z), np.full(3, scale))
                z -= scale * 0.46


def author(s, path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    scene.name = s.title
    mat = pigment()

    def collection(label):
        c = bpy.data.collections.new(label)
        scene.collection.children.link(c)
        return c

    rig = armature(s, collection("01 • Animated skeleton"))
    p, f = skin(s)
    for lod in (0, 1):
        coll = collection("03 • Distance" if lod else "02 • Hero")
        if lod:
            p, f = reduce_surface(p, f, int(len(f) * 0.286))
        ids, w, offset = influence(s, p)
        c = np.column_stack((paint(s, p, f), np.zeros(len(p))))
        deform(
            coll,
            mat,
            rig,
            s,
            lod,
            "Musculature",
            p,
            f,
            c,
            np.zeros((len(p), 4)),
            ids,
            w,
            offset,
            True,
        )
        deform(coll, mat, rig, s, lod, "Fitted breast and arm scales", *panels(s, p, f, lod))
        for name, v, faces in Shell(s, lod).pieces():
            deform(
                coll,
                mat,
                rig,
                s,
                lod,
                name,
                v[:, :3],
                faces,
                v[:, 3:7],
                v[:, 7:11],
                v[:, 11:12].astype(int),
                np.ones((len(v), 1)),
                np.zeros((len(v), 4)),
            )
        coll.hide_viewport = coll.hide_render = bool(lod)
    context(s, collection("04 • Assembly reference • excluded from export"), mat)
    rig.select_set(False)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                space = area.spaces.active
                space.shading.color_type = "VERTEX"
                space.shading.show_cavity = True
                space.overlay.show_overlays = False
                space.region_3d.view_distance = 8.41 if s.sky else 5.62
                space.region_3d.view_location = (0, 0.37 if s.sky else 0, 0)
                space.region_3d.view_rotation = (0.759, 0.531, 0.224, 0.306)
                space.region_3d.view_perspective = "ORTHO"
    save(path)


def read_mesh(obj, lookup, limbs):
    mesh = obj.data
    mesh.calc_loop_triangles()
    f = np.empty(3 * len(mesh.loop_triangles), np.int32)
    mesh.loop_triangles.foreach_get("vertices", f)
    m = np.zeros(len(mesh.vertices), DT)
    m["p"] = vector(mesh.vertices, "co") @ BLENDER.T
    n = vector(mesh.vertices, "normal") @ BLENDER.T
    if not len(f) or not np.isfinite(m["p"]).all():
        raise ValueError("Empty or invalid mesh on " + obj.name)
    if not np.isfinite(n).all() or np.any(np.linalg.norm(n, axis=1) < 0.5):
        raise ValueError("Bad normals on " + obj.name)
    m["n"][:, :3] = np.round(normalize(n) * 32767)
    m["c"] = np.clip(
        np.rint(vector(mesh.color_attributes["Pigment"].data, "color", 4) * 255), 0, 255
    )
    m["uv"][:, :3] = vector(mesh.attributes["Tissue"].data)
    m["uv"][:, 3] = vector(mesh.attributes["Follow"].data, "value", 1).ravel()
    m["delta"][:, 0] = vector(mesh.attributes["Limb"].data, "value", 1).ravel()
    m["delta"][:, 1:] = vector(mesh.attributes["Compliance"].data)
    channel = m["delta"][:, 0]
    if not (np.isfinite(m["uv"]).all() and np.isfinite(m["delta"]).all()):
        raise ValueError("Invalid tissue attributes on " + obj.name)
    if np.any((channel < 0) | (channel > limbs) | (channel != np.rint(channel))):
        raise ValueError("Limb attribute exceeds the effort palette on " + obj.name)
    indices = {g.index: lookup[g.name] for g in obj.vertex_groups if g.name in lookup}
    weights = np.zeros((len(m), 4))
    for i, v in enumerate(mesh.vertices):
        slots = sorted(
            ((g.weight, indices[g.group]) for g in v.groups if g.group in indices and g.weight > 0),
            reverse=True,
        )[:4]
        if not slots:
            raise ValueError("Unweighted vertex on " + obj.name)
        for k, (weight, j) in enumerate(slots):
            weights[i, k] = weight
            m["joint"][i, k] = j
    w = np.rint(255 * weights / weights.sum(1)[:, None]).astype(int)
    w[:, 0] += 255 - w.sum(1)
    m["weight"] = w
    return m, f.reshape(-1, 3)


def export(s, path, check=False):
    bpy.ops.wm.open_mainfile(filepath=str(path), load_ui=False, use_scripts=False)
    scene = bpy.context.scene
    rig = next(o for o in scene.objects if o.type == "ARMATURE")
    assert rig["form"] == s.key
    # Read the actual edited skeleton. Rebuild the shortest-arc bind orientation
    # from each joint segment in the same convention as Unity's two-link IK.
    bones = sorted(rig.data.bones, key=lambda b: b["channel"])
    assert [b.name for b in bones] == s.names
    lookup = {b.name: i for i, b in enumerate(bones)}
    pivots = np.array([np.array(b.head_local) @ BLENDER.T for b in bones])
    if not np.isfinite(pivots).all():
        raise ValueError(f"{path.name} contains a non-finite joint")
    # Match the runtime two-link solver before touching a working Unity resource.
    for j in range(1, s.mover, 4):
        upper, lower = np.diff(pivots[j : j + 3], axis=0)
        axis = upper + lower
        lengths = np.linalg.norm([upper, lower], axis=1)
        bend = upper - axis * (upper @ axis) / max(axis @ axis, 1e-12)
        if lengths.min() < 0.12 or lengths.max() > 1.4 or bend @ bend < 1e-5:
            raise ValueError(
                f"{path.name} needs a valid bend plane and limb lengths at {bones[j].name}"
            )
    payload = bytearray(struct.pack("<4sIII", b"WFS2", s.idx, int(s.sky), len(bones)))
    for i, p in enumerate(pivots):
        q = [0, 0, 0, 1]
        if 0 < i < s.mover and (i - 1) % 4 < 2:
            d = normalize(pivots[i + 1] - p)
            q = normalize(np.r_[np.cross([0, -1, 0], d), 1.0 - d[1]])
        payload += struct.pack("<7f", *p, *q)
    clip = capture_clip(rig)
    payload += struct.pack("<II", len(clip), (STRIKE_FRAME - 1) // 4) + clip.tobytes()
    for lod in range(2):
        parts = sorted(
            [o for o in scene.objects if o.get("lod") == lod],
            key=lambda o: (not o["dermis"], o.name),
        )
        assert sum(int(o["dermis"]) for o in parts) == 1
        total = 0
        meshes, triangles = [], []
        for part in parts:
            v, f = read_mesh(part, lookup, (s.mover - 1) // 4)
            meshes.append(v)
            triangles.append(f + total)
            total += len(v)
        vertices = np.concatenate(meshes)
        indices = np.concatenate(triangles).astype("<u4")
        assert total < 180000 and indices.size < 1200000
        payload += struct.pack("<4I", total, indices.size, len(meshes[0]), triangles[0].size)
        payload += vertices.tobytes() + indices.tobytes()
        print(s.title, lod, len(bones), total, len(indices), flush=True)
    assert len(payload) < 16 * 1024 * 1024
    target = RES / f"fascia{s.key}.bytes"
    packed = struct.pack("<I", len(payload)) + gzip.compress(payload, compresslevel=4, mtime=0)
    if check:
        if target.read_bytes() != packed:
            raise ValueError(f"{path.name} and {target.name} differ")
        print(f"Verified {path.name} -> {target.name}", flush=True)
        return
    temp = target.with_suffix(".tmp")
    temp.write_bytes(packed)
    temp.replace(target)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument(
        "--author",
        action="store_true",
        help="Rebuild and replace Blender sources and Unity resources",
    )
    mode.add_argument("--export-only", action="store_true", help="Compile artist edits to Unity")
    mode.add_argument(
        "--check", action="store_true", help="Compare an in-memory export to the packaged bytes"
    )
    parser.add_argument("forms", nargs="*", default=list(DESIGNS))
    opts = parser.parse_args()
    for key in opts.forms:
        s = Model(key)
        dest = SOURCE / "Bodies" / (s.title.replace(" ", "") + ".blend")
        dest.parent.mkdir(parents=True, exist_ok=True)
        if opts.author:
            author(s, dest)
        export(s, dest, opts.check)
