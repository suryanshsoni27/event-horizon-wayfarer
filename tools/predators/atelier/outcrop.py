"""Blender fracture kit. Four matching cross sections per plant or mineral deposit.
The artist file keeps each fragment at its bind transform with no shared vertices across cuts.
"""

from math import pi, sin, cos
import struct
import sys

import bpy
from workspace import save
import bmesh
import numpy as np
from mathutils import Vector
from portrait import SOURCE, RES, BLENDER

Y = Vector((0, 1, 0))
LABELS = ("Ember willow", "Columnar glass", "Blue fault")
SWATCHES = [
    [
        (0.123, 0.064, 0.026),
        (0.36, 0.26, 0.1),
        (0.043, 0.28, 0.095),
        (0.845, 0.115, 0.054),
        (0.67, 0.451, 0.099),
    ],
    [
        (0.46, 0.142, 0.052),
        (0.74, 0.4, 0.17),
        (0.054, 0.016, 0.031),
        (0.942, 0.152, 0.031),
        (0.208, 0.042, 0.031),
    ],
    [
        (0.079, 0.301, 0.461),
        (0.657, 0.855, 0.938),
        (0.037, 0.573, 0.763),
        (0.634, 0.949, 1),
        (0.055, 0.19, 0.381),
    ],
]


def ray(a):
    return Vector((cos(a), 0, sin(a)))


class Rock:
    def __init__(self, r, v, cut):
        self.r, self.v, self.cut = r, v, cut
        self.bm = bmesh.new()
        self.color = self.bm.verts.layers.float_color.new("Pigment")
        self.mask = self.bm.verts.layers.float_vector.new("Stratum")
        self.seed = 2.71 * v + 0.8 * r
        self.lo = np.random.default_rng(531 + v + 27 * cut + r * 309).uniform

    def add(self, p, tag, shade):
        vertex = self.bm.verts.new((p.x, -p.z, p.y))
        vertex[self.mask] = (tag, shade, 0)
        vertex[self.color] = (*[c * shade for c in SWATCHES[self.r][tag - 10]], 1.0)
        return vertex

    def join(self, rings):
        for a, b in zip(rings, rings[1:]):
            for j in range(len(a)):
                self.bm.faces.new([a[j - 1], a[j], b[j], b[j - 1]])
        for interface in (rings[0], rings[-1]):
            self.bm.faces.new(interface)

    def core(self, t):
        d = (1.32, 0.91, 0.55)[self.r]
        lean = ray(self.seed) * d * t * t
        return lean + ray(1.57 + self.seed) * (0.19 * sin(7 * t + self.seed) * t) + 4 * t * Y

    def volume(self):
        kind = self.r
        rows = []
        n = (10, 14, 8)[kind]
        for k in range(7):
            t = (self.cut + k / 6) / 4
            profile = (
                1.18 - 0.91 * t + 0.415 * np.exp(-t * 26),
                1.21 - 0.63 * t + 0.18 * sin(7 * t + self.seed),
                1.24 - 0.56 * t,
            )[kind]
            if kind == 1:
                profile *= (0.916, 0.97, 1.03, 1.0, 1.01, 0.94, 0.916)[k]
                if t > 0.8:
                    profile *= max(0.042, 1.0 - (t - 0.8) * 4.79)
            if kind == 2 and t > 0.85:
                profile *= max(0.048, 1 - 6.35 * (t - 0.85))
            around = []
            for j in range(n):
                a = j * 2 * pi / n
                noise = sin(3 * a + 2.5 * t + self.seed)
                form = 1 + 0.13 * noise + 0.085 * cos(7 * a - 9 * t + self.seed)
                rise = (0.16 if kind == 1 else 0.084) * sin(2 * a + 3 * t + self.seed)
                width = profile * form * (0.47, 1.02, 0.64)[kind]
                p = self.core(t) + ray(a + self.seed + 0.43 * t) * width + Y * rise
                shade = (0.58 + 0.19 * noise + 0.21 * (k % 3)) * (0.76 + 0.37 * t)
                if kind == 2:
                    shade = 0.47 + 0.68 * t + 0.13 * noise
                around.append(self.add(p, 10, shade))
            rows.append(around)
        self.join(rows)

    def stem(self, points, widths, tag=10, sides=5, flat=1):
        layers = []
        u = (points[1] - points[0]).orthogonal().normalized()
        for k, (p, w) in enumerate(zip(points, widths)):
            direction = (points[min(len(points) - 1, k + 1)] - points[max(k - 1, 0)]).normalized()
            v = direction.cross(u).normalized()
            u = v.cross(direction)
            profile = []
            for j in range(sides):
                a = 2 * pi * j / sides
                q = p + w * (cos(a) * u + flat * sin(a) * v)
                profile.append(
                    self.add(q, tag, 0.44 + 0.57 * k / (len(points) - 1) + 0.142 * cos(a * 2))
                )
            layers.append(profile)
        self.join(layers)

    def willow(self):
        lo = self.lo
        if self.cut == 0:
            for k in range(6):
                d = ray(k * 2.4 + self.seed)
                self.stem(
                    [
                        self.core(0.18),
                        d * 0.48 + Y * 0.32,
                        d * 1.13 + Y * 0.085,
                        d * 1.54 - Y * 0.16,
                    ],
                    [0.21, 0.179, 0.095, 0.027],
                )
        for i in range(3):
            a = self.seed + 2.402 * (i + self.cut * 3)
            d, u = ray(a), ray(a + pi / 2)
            start = self.core((self.cut + 0.25 + 0.175 * i) / 4)
            span = lo(0.714, 1.29) * (1 + 0.15 * self.cut)
            fork = start + span * d * 0.55 + Y * 0.47
            bud = fork + d * (0.56 * span) + Y * lo(0.11, 0.61) - u * 0.26
            self.stem(
                [start, fork - u * 0.117 - Y * 0.21, fork, bud],
                [0.19, 0.138, 0.084, 0.031],
                sides=6,
            )
            spur = fork + Y * 0.54 + 0.43 * u
            self.stem([fork, spur - u * 0.133, spur], [0.082, 0.056, 0.017], sides=4)
            for tip in (bud, spur):
                for k in range(6):
                    # The blade twists about its own spine. Keep its attachment fixed to
                    # its fracture section, even at the strongest point of a gust.
                    axis = ray(k * 2.4 + a)
                    side = axis.cross(Y)
                    length = lo(0.463, 0.942) * (1 + 0.09 * self.cut)
                    angle = lo(-0.47, 0.31)
                    tilt = sin(self.seed + 3.07 * k + i)
                    bow = 0.24 + 0.078 * tilt
                    width = (0.125 + 0.027 * cos(k + i)) * length
                    last = None
                    for row in range(8):
                        t = row / 7
                        blade = 0.054 + 0.946 * max(0, sin(pi * t**0.925)) ** 0.83
                        mid = tip + length * (
                            axis * t
                            + Y * (bow * sin(pi * t) + angle * t)
                            + side * (0.112 * tilt * t * t)
                        )
                        shade = 0.049 + 0.97 * t
                        rib = [self.add(mid, 12, shade * 1.14)]
                        for sign in (1, -1):
                            span = width * blade * (1 + 0.069 * sin(24 * t + k + sign))
                            edge = mid + span * (
                                side * sign
                                + Y * (-0.31 + sign * tilt * (t - 0.12))
                                + axis * (0.109 * sign - 0.09)
                            )
                            rib.append(self.add(edge, 12, shade * (0.79 + 0.071 * sign)))
                        if row:
                            self.bm.faces.new([last[0], last[1], rib[1], rib[0]])
                            self.bm.faces.new([last[2], last[0], rib[0], rib[2]])
                        last = rib
                if self.cut > 0 and (self.cut + i + self.v) % 2:
                    down = Y * lo(0.29, 0.68)
                    self.stem(
                        [
                            tip,
                            tip - down * 0.52,
                            tip - down * 0.63,
                            tip - down * 0.80,
                            tip - down,
                            tip - down * 1.14,
                            tip - down * 1.22,
                        ],
                        [0.012, 0.012, 0.033, 0.068, 0.097, 0.067, 0.009],
                        13,
                    )

    def minerals(self):
        lo = self.lo
        frost = self.r == 2
        for k in range(6 if frost else 5):
            a = self.seed + (self.cut * 5 + k) * 2.399
            d = ray(a)
            start = self.core((self.cut + 0.26 + 0.117 * k) / 4)
            length = lo(0.64, 1.62)
            if frost:
                delta = length * (d * lo(0.316, 0.818) + Y * lo(0.56, 1.17))
                p = start + d * (0.417 - self.cut * 0.061)
                radius = lo(0.124, 0.266)
            else:
                delta = d * lo(0.432, 1.16) + Y * lo(0.685, 1.93)
                p = start + d * (0.687 - self.cut * 0.124)
                radius = lo(0.182, 0.498)
            self.stem(
                [p, p + 0.27 * delta, p + 0.79 * delta, p + delta],
                [radius * 0.82, radius, radius * 0.66, radius * 0.025],
                12 if k % 3 else 14,
                sides=6,
                flat=lo(0.47, 0.954),
            )
            if k % 2 == 0:
                self.stem(
                    [p + d * 0.139, p + d * 0.172 + delta * 0.58, p + d * 0.211 + delta * 0.67],
                    [radius * 0.44, radius * 0.343, 0.015],
                    13,
                    sides=5,
                )

    def object(self, coll, mat):
        self.volume()
        if self.r == 0:
            self.willow()
        else:
            self.minerals()
        bm = self.bm
        bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
        bmesh.ops.triangulate(bm, faces=list(bm.faces), quad_method="BEAUTY", ngon_method="BEAUTY")
        mesh = bpy.data.meshes.new(LABELS[self.r])
        bm.to_mesh(mesh)
        bm.free()
        obj = bpy.data.objects.new(f"{LABELS[self.r]} {self.v+1} • stratum {self.cut+1}", mesh)
        obj.location = (self.v * 7, self.r * 7, 0)
        obj["region"], obj["variant"], obj["index"] = self.r, self.v, self.cut
        coll.objects.link(obj)
        mesh.materials.append(mat)
        mesh.color_attributes.active_color = mesh.color_attributes["Pigment"]


def author(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    mat = bpy.data.materials.new("Crest pigment")
    mat.use_nodes = True
    nodes = mat.node_tree.nodes
    vertex = nodes.new("ShaderNodeVertexColor")
    vertex.layer_name = "Pigment"
    vertex.location = (-480, 230)
    mat.node_tree.links.new(
        vertex.outputs["Color"], nodes.get("Principled BSDF").inputs["Base Color"]
    )
    for r, label in enumerate(LABELS):
        coll = bpy.data.collections.new(label)
        scene.collection.children.link(coll)
        for v in range(3):
            for k in range(4):
                Rock(r, v, k).object(coll, mat)
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                space = area.spaces.active
                space.shading.color_type = "VERTEX"
                space.shading.show_cavity = True
                space.overlay.show_overlays = False
                space.region_3d.view_distance = 24
                space.region_3d.view_location = (7, 7, 2)
    save(path)


def export(path):
    bpy.ops.wm.open_mainfile(filepath=str(path), load_ui=False, use_scripts=False)
    parts = {(o["region"], o["variant"], o["index"]): o for o in bpy.context.scene.objects}
    assert len(parts) == 36
    for r in range(3):
        binary = bytearray(struct.pack("<4sIII", b"WFO1", r, 3, 4))
        total = 0
        for v in range(3):
            for k in range(4):
                obj = parts[r, v, k]
                mesh = obj.data
                mesh.calc_loop_triangles()
                n = len(mesh.vertices)
                data = np.empty((n, 5), np.float32)
                data[:, :3] = np.array([tuple(p.co) for p in mesh.vertices]) @ BLENDER.T
                data[:, 3:] = np.array(
                    [tuple(a.vector)[:2] for a in mesh.attributes["Stratum"].data]
                )
                faces = np.array([list(q.vertices) for q in mesh.loop_triangles], np.int32)
                assert (
                    np.isfinite(data).all()
                    and np.all(data[:, 3] >= 10)
                    and np.all(data[:, 3] <= 14)
                )
                assert faces.max() < n and n < 4096
                assert np.ptp(data[faces, 3], axis=1).max() == 0
                binary += struct.pack("<II", n, faces.size) + data.tobytes() + faces.tobytes()
                total += len(faces)
        (RES / f"outcrop{r}.bytes").write_bytes(binary)
        print(LABELS[r], total, "triangles across three variants")


if __name__ == "__main__":
    target = SOURCE / "RiftBotany.blend"
    if "--export-only" not in sys.argv:
        author(target)
    export(target)
