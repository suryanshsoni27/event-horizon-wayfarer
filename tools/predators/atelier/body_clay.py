"""Build a connected skin around each skeleton using Blender's voxel remesher."""

from math import pi
import bpy
import bmesh
import numpy as np
from scipy.interpolate import PchipInterpolator
from scipy.sparse import coo_matrix
from scipy.sparse.csgraph import connected_components

from portrait import BLENDER, normalize, smooth


def sweep(keys, axis=(1.0, 0, 0), segments=10, sides=16, twist=0.0, flute=0.0, order=4):
    """Parallel transport an elliptical section. Tangential flutes follow its twist."""
    t = np.linspace(0, 1, segments)
    curve = PchipInterpolator(np.linspace(0, 1, len(keys)), keys)(t)
    p = curve[:, :3]
    d = normalize(np.gradient(p, axis=0))
    u = np.empty_like(p)
    x = np.asarray(axis, dtype=float)
    for i, n in enumerate(d):
        x = x - n * np.dot(x, n)
        if np.dot(x, x) < 1e-5:
            x = np.eye(3)[np.argmin(abs(n))]
            x = x - n * np.dot(x, n)
        x = normalize(x)
        u[i] = x
    v = np.cross(d, u)
    a = (twist * t)[:, None]
    U, V = u * np.cos(a) + v * np.sin(a), v * np.cos(a) - u * np.sin(a)
    theta = np.arange(sides)[None, :] * (2 * pi / sides)
    wave = 1.0 + flute * np.cos(theta * order + 0.51 * np.sin(t[:, None] * 5))
    ring = (
        p[:, None, :]
        + (np.cos(theta) * wave)[:, :, None] * (U * curve[:, 3:4])[:, None]
        + (np.sin(theta) * wave)[:, :, None] * (V * curve[:, 4:5])[:, None]
    )
    r = np.arange(sides * segments).reshape(segments, sides)
    q = r[:-1].ravel()
    j = np.roll(r, -1, axis=1)[:-1].ravel()
    strip = np.stack((q, j, j + sides, q + sides), axis=1).tolist()
    strip.extend([r[0, ::-1].tolist(), r[-1].tolist()])
    return ring.reshape(-1, 3), strip


def foot_plan(model, i):
    h, k, wrist, pad = model.chains[i]
    *_, r, digits = model.design.limbs[i // 2]
    s = 1 if i % 2 else -1
    front = i < 2
    length = (0.185 + 1.06 * r) * (1.09 if front else 0.87)
    width = (0.057 + 0.69 * r) * (1.18 if digits == 2 else 1.02)
    for n in range(digits):
        u = 2 * n / (digits - 1) - 1
        reach = length * (1 - 0.214 * abs(u) ** 2 if digits > 2 else 0.964 - 0.054 * u * s)
        root = pad + [width * u * 0.433, 0.005, -0.049]
        tip = wrist + [width * u, 0.011, reach]
        yield n, root, tip, (0.051 + r * 0.219) * (1.46 if digits == 2 else 0.919)


def blocks(model):
    """Scapular sling, rib basket, haunches and paired extensors land inside the same volume."""
    w, d, y, h, rise, arch = model.design.build
    sk = model.sky
    yield sweep(
        [
            (0, rise, -1.37, 0.034, 0.061),
            (0, rise, -1.16, h * 0.65, d * 0.62),
            (0, rise, -0.793, h, d * 0.91),
            (0, y + arch * 0.36, -0.413, h * (0.65 if sk else 0.912), d * (0.64 if sk else 0.91)),
            (0, y, 0.083, w * 0.964, d * 0.946),
            (0, y, 0.427, w, d),
            (0, y + 0.039, 0.653, w * 0.83, d * 0.871),
            (0, y + 0.041, 0.943, w * 0.56, d * 0.66),
            (0, y + 0.01, 1.19, 0.076, 0.096),
        ],
        segments=26,
        sides=28,
        flute=0.025,
        order=9,
    )
    # Nuchal cord arches into a paired spinal ridge. The sternum lies between pectorals.
    for side in (-1, 1):
        s = lambda x: x * side
        yield sweep(
            [
                (s(0.081), rise + d * 0.46, -1.03, 0.062, 0.083),
                (s(0.124), y + d * 0.69, -0.32, 0.144, d * 0.26),
                (s(0.105), y + d * 0.773 + arch * 0.39, 0.25, w * 0.237, d * 0.27),
                (s(0.077), y + d * 0.586, 0.781, 0.135, d * 0.266),
                (s(0.043), y + 0.21, 1.014, 0.071, 0.074),
            ],
            segments=16,
        )
        yield sweep(
            [
                (s(0.115), y - 0.13, -0.47, 0.064, 0.057),
                (s(0.138), y - d * 0.653, 0.013, w * 0.233, d * 0.327),
                (s(w * 0.41), y - d * 0.733, 0.362, w * 0.37, d * 0.429),
                (s(w * 0.55), y - d * 0.496, 0.679, w * 0.301, d * 0.326),
                (s(0.155), y - 0.16, 0.955, 0.057, 0.053),
            ],
            segments=14,
        )
        for j in range(5):
            f = j / 4
            z = -0.63 + 0.863 * f
            width = (1 - f) * h + f * w
            yield sweep(
                [
                    (s(0.134), y + d * 0.64, z, 0.083, 0.05),
                    (s(width * 0.697), y + d * 0.56, z - 0.096, 0.133, 0.107),
                    (s(width * 0.95), y + 0.04, z - 0.122, 0.104, 0.105),
                    (s(width * 0.681), y - d * 0.62, z + 0.01, 0.101, 0.094),
                    (s(width * 0.29), y - d * 0.711, z + 0.121, 0.062, 0.067),
                ],
                axis=(0, 0, 1),
                segments=12,
            )
    for i, (a, b, c, pad) in enumerate(model.chains):
        radius = model.design.limbs[i // 2][-2]
        side = np.sign(a[0])
        front = i < 2
        r = radius
        # Shoulder blade bridges back to the spine. Large posterior limbs carry the hock higher.
        yield sweep(
            [
                (*(a * [0.44, 0.72, 1] + [0, d * 0.08, -0.268]), r * 0.56, r * 0.77),
                (*(a * [0.72, 0.9, 1] + [0, d * 0.571, -0.16]), r * 1.053, r * 1.03),
                (*(a + [side * 0.024, 0.026, -0.013]), r * 1.068, r * 1.106),
                (*(a * 0.71 + b * 0.29), r * 0.771, r * 0.812),
            ],
            axis=(0, 0, 1),
            segments=12,
        )
        for j, (start, end) in enumerate(((a, b), (b, c))):
            axis = normalize(end - start)
            across = normalize(np.cross(axis, [side, 0, 0.05]))
            if abs(axis[0]) > 0.978:
                across = normalize(np.cross(axis, [0, 1, 0]))
            normal = normalize(np.cross(across, axis))
            if normal[2] < 0:
                normal = -normal
            # Distinct girths on either side of the elbow. Biceps and extensors overlap
            # the belly under tension. Their longitudinal grooves survive remeshing.
            k = r * (1 if j == 0 else 0.867 if front else 0.751)

            def local(t, lat, high, width, height):
                at = start + (end - start) * t + k * (lat * across + high * normal)
                return (*at, width * k, height * k)

            yield sweep(
                [
                    local(-0.075, 0, 0, 0.49, 0.52),
                    local(0.06, 0, 0.036, 1.02, 1.04),
                    local(0.359, 0.024, 0.126, 0.952, 1.015),
                    local(0.758, 0, -0.005, 0.68, 0.723),
                    local(0.956, 0, -0.03, 0.702, 0.688),
                    local(1.073, 0, 0, 0.42, 0.39),
                ],
                axis=across,
                segments=13,
                flute=0.044,
                order=5,
            )
            for lat, high in ((-0.49, 0.48), (0.48, 0.54), (0.046, -0.593)):
                yield sweep(
                    [
                        local(0.043, 0, 0, 0.15, 0.18),
                        local(0.282, lat, high, 0.553, 0.538),
                        local(0.508, lat * 0.948, high * 1.13, 0.424, 0.421),
                        local(0.834, lat * 0.72, high * 0.846, 0.237, 0.236),
                        local(1.005, lat * 0.57, high * 0.595, 0.137, 0.139),
                    ],
                    axis=across,
                    sides=10,
                    segments=11,
                )
        yield sweep(
            [
                (*(c + [0, 0.064, -0.155]), r * 0.294, 0.049),
                (*(c + [0, 0.061, -0.06]), r * 0.82, 0.139),
                (*(pad + [0, 0.012, 0]), r * 1.029, 0.117),
                (*(pad + [0, 0.003, 0.113]), r * 0.789, 0.083),
                (*(pad + [0, 0.003, 0.198]), r * 0.375, 0.04),
            ]
        )
        for n, anchor, toe, size in foot_plan(model, i):
            yield sweep(
                [
                    (*anchor, size * 0.8, 0.063),
                    (*(anchor * 0.5 + toe * 0.5 + [0, 0.022, 0]), size * 1.04, 0.102),
                    (*(anchor * 0.22 + toe * 0.78), size, 0.089),
                    (*toe, size * 0.732, 0.057),
                    (*(toe + [0, 0, 0.059]), size * 0.273, 0.026),
                ],
                segments=11,
                sides=10,
            )


def main_component(p, f):
    links = coo_matrix(
        (np.ones(f.size), (f.ravel(), f[:, [1, 2, 0]].ravel())), shape=(len(p), len(p))
    )
    groups, label = connected_components(links, directed=False)
    if groups == 1:
        return p, f
    keep = label == np.argmax(np.bincount(label))
    if np.mean(keep) < 0.992:
        raise ValueError("Separated anatomy")
    return p[keep], (np.cumsum(keep) - 1)[f[keep[f[:, 0]]]]


def reduce_surface(p, f, target):
    """Blender collapse preserves adjacency around the small openings under the toes."""
    m = bpy.data.meshes.new("Retopology")
    m.from_pydata(p.tolist(), [], f.tolist())
    m.update()
    obj = bpy.data.objects.new("Reduce", m)
    bpy.context.scene.collection.objects.link(obj)
    mod = obj.modifiers.new(name="Surface reduction", type="DECIMATE")
    mod.ratio = min(1, target / len(f))
    mod.use_collapse_triangulate = True
    mesh = obj.evaluated_get(bpy.context.evaluated_depsgraph_get()).data
    mesh.calc_loop_triangles()
    x = np.empty(len(mesh.vertices) * 3, np.float32)
    mesh.vertices.foreach_get("co", x)
    faces = np.empty(len(mesh.loop_triangles) * 3, np.int32)
    mesh.loop_triangles.foreach_get("vertices", faces)
    bpy.data.objects.remove(obj, do_unlink=True)
    bpy.data.meshes.remove(m)
    return x.reshape(-1, 3).astype(float), faces.reshape(-1, 3)


def skin(model):
    points = []
    faces = []
    for vertices, sections in blocks(model):
        start = len(points)
        points.extend((vertices @ BLENDER).tolist())
        faces.extend([[start + k for k in face] for face in sections])
    clay = bpy.data.meshes.new("Muscle masses")
    clay.from_pydata(points, [], faces)
    clay.update()
    obj = bpy.data.objects.new("Clay", clay)
    bpy.context.scene.collection.objects.link(obj)
    bpy.context.view_layer.objects.active = obj
    obj.select_set(True)
    clay.remesh_voxel_size = 0.016 if model.boss else 0.019
    clay.remesh_voxel_adaptivity = 0
    clay.use_remesh_preserve_volume = True
    bpy.ops.object.voxel_remesh()
    mesh = obj.data
    bm = bmesh.new()
    bm.from_mesh(mesh)
    for _ in range(3):
        bmesh.ops.smooth_vert(
            bm,
            verts=list(bm.verts),
            factor=0.694,
            use_axis_x=True,
            use_axis_y=True,
            use_axis_z=True,
        )
    bm.to_mesh(mesh)
    bm.free()
    mesh.calc_loop_triangles()
    p = np.empty(len(mesh.vertices) * 3, np.float32)
    mesh.vertices.foreach_get("co", p)
    f = np.empty(len(mesh.loop_triangles) * 3, np.int32)
    mesh.loop_triangles.foreach_get("vertices", f)
    bpy.data.objects.remove(obj, do_unlink=True)
    bpy.data.meshes.remove(mesh)
    p, f = main_component(p.reshape(-1, 3) @ BLENDER.T, f.reshape(-1, 3))
    target = (29600 if model.boss else 15300) + len(model.chains) * 970
    x, tris = reduce_surface(p, f, target)
    # Anatomical striations in bind space, concentrated above each flexing joint.
    normals = vertex_normals(x, tris)
    for i, (hip, knee, wrist, pad) in enumerate(model.chains):
        radius = model.design.limbs[i // 2][-2]
        for joint, axis, r in [(knee, knee - hip, radius), (wrist, wrist - knee, radius * 0.827)]:
            v = x - joint
            fall = np.exp(-np.sum(v * v, axis=1) / (r * r * 1.84))
            line = 73 * (v @ normalize(axis)) + 2.4 * np.sin(x[:, 2] * 14)
            x += normals * (0.0082 * fall * np.sin(line))[:, None]
    return x, tris


def vertex_normals(p, f):
    a, b, c = p[f].transpose(1, 0, 2)
    normal = np.cross(b - a, c - a)
    values = np.zeros_like(p)
    for i in range(3):
        np.add.at(values, f[:, i], normal)
    return normalize(values)
