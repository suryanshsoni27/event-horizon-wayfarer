"""Wayfarer surface sculpting tools. Units are in the creature rig's local frame, +Z towards prey."""

import struct
import numpy as np
from scipy.interpolate import PchipInterpolator
from scipy.ndimage import gaussian_filter, map_coordinates
from skimage.measure import marching_cubes
from fast_simplification import simplify

SKIN, SHELL, HORN, ENAMEL, MUCOSA, EYE, WEB, FIN, GEM = range(9)
PI = np.pi
sin, cos = np.sin, np.cos
arr = np.asarray
clamp = lambda v: np.clip(v, 0, 1)


def unit(v):
    return v / np.maximum(1e-10, np.linalg.norm(v, axis=-1, keepdims=True))


def vertex_normals(p, f):
    a, b, c = p[f].transpose((1, 0, 2))
    face = np.cross(b - a, c - a)
    n = np.zeros_like(p)
    for i in range(3):
        np.add.at(n, f[:, i], face)
    return unit(n)


def grid(rows, cols):
    a = (np.arange(rows - 1)[:, None] * cols + np.arange(cols - 1)).reshape(-1)
    return np.stack([a, a + 1, a + cols, a + 1, a + 1 + cols, a + cols], axis=1).reshape(-1, 3)


class Clay:
    """Smooth unions, cut planes and socket carves in a small, bounded local volume."""

    def __init__(self, lo, hi, pitch, mirrored=True):
        self.lo = np.array(lo)
        self.pitch = pitch
        size = np.ceil((arr(hi) - self.lo) / pitch).astype(int) + 1
        self.xyz = [
            np.arange(n, dtype="f").reshape([n if j == i else 1 for j in range(3)])
            * np.float32(pitch)
            + np.float32(self.lo[i])
            for i, n in enumerate(size)
        ]
        self.x, self.y, self.z = self.xyz
        if mirrored:
            self.x = np.abs(self.x)
        self.d = np.full(size, 5, dtype="f")

    def blend(self, field, k, cut=False):
        a, b = (-self.d, field) if cut else (self.d, field)
        v = np.minimum(a, b) - np.maximum(k - abs(a - b), 0) ** 2 * (0.25 / k)
        self.d = -v if cut else v

    def mass(self, center, dims, k=0.045, slant=0, yaw=0, pitch=0, cut=False, power=2):
        x, y, z = self.x - center[0], self.y - center[1], self.z - center[2]
        if yaw:
            a = np.float32(yaw)
            x, z = x * cos(a) - z * sin(a), x * sin(a) + z * cos(a)
        if slant:
            a = np.float32(slant)
            x, y = x * cos(a) + y * sin(a), y * cos(a) - x * sin(a)
        if pitch:
            a = np.float32(pitch)
            y, z = y * cos(a) - z * sin(a), y * sin(a) + z * cos(a)
        v = (abs(x / dims[0]) ** power + abs(y / dims[1]) ** power + abs(z / dims[2]) ** power) ** (
            1 / power
        )
        self.blend((v - 1) * min(dims), k, cut)

    def cast(self, out, count, color):
        d = self.d
        # A slight asymmetric displacement avoids ruler-straight anatomical creases.
        x, y, z = self.xyz
        d += 0.0024 * sin(43 * x + 15 * z) * sin(31 * y - 11 * x) * cos(z * 70 + y * 35)
        if any(np.min(d.take([0, -1], axis=i)) <= 0 for i in range(3)):
            raise ValueError("Clipped sculpt at " + str(self.lo))
        p, f, _, _ = marching_cubes(d, 0, allow_degenerate=False)
        p, f = simplify(
            p.astype("d"), f.astype(np.int32), target_count=min(count, len(f) - 1), agg=5
        )
        n = vertex_normals(p, f)
        # Wind faces outward regardless of the marching-cubes axis convention.
        if np.mean(map_coordinates(d, (p + n).T, order=1)) < 0:
            f = f[:, ::-1]
            n = -n
        p = p * self.pitch + self.lo
        out.add(p, f, color(*p.T), SKIN, n=n)


class Part:
    def __init__(self):
        self.items = []
        self.faces = []
        self.distant = []
        self.count = 0

    def add(self, p, f, color, mat, n=None, uv=(0, 0), weight=0, light=0):
        if n is None:
            n = vertex_normals(p, f)
        v = np.zeros((len(p), 14))
        v[:, :3] = p
        v[:, 3:6] = n
        v[:, 6:9] = color
        v[:, 9] = light
        v[:, 10:12] = uv
        v[:, 12] = mat
        v[:, 13] = weight
        self.items.append(v)
        self.faces.append(f + self.count)
        # Preserve SDF topology. Thin each family of lofts along the growth
        # direction and around the section without touching the silhouettes at the ends.
        lod = f
        cols = int(max(f[0]))
        if cols >= 5 and len(p) % cols == 0 and len(f) == 2 * (cols - 1) * (len(p) // cols - 1):
            rows = len(p) // cols

            def keep(n):
                return np.rint(np.linspace(0, n - 1, 1 + max(3, (n - 1) // 2))).astype(int)

            i, j = keep(rows), keep(cols)
            ids = (i[:, None] * cols + j).reshape(-1)
            lod = ids[grid(len(i), len(j))]
            if f[0, 0] != 0:
                lod = lod[:, ::-1]
        self.distant.append(lod + self.count)
        self.count += len(p)

    def loft(
        self,
        keys,
        c,
        tip=None,
        mat=SHELL,
        sides=12,
        steps=8,
        axis=(1, 0, 0),
        flute=0,
        band=0,
        edge=0,
        light=0,
        weight=0,
        roll=0,
    ):
        """Hand drawn cross-sections. keys are x,y,z,half width,half depth."""
        t = np.linspace(0, 1, steps + 1)
        keys = arr(keys)
        curve = PchipInterpolator(np.linspace(0, 1, len(keys)), keys)
        p = curve(t)
        tang = unit(np.gradient(p[:, :3], axis=0))
        U = unit(np.cross(np.cross(tang, axis), tang))
        if np.min(np.linalg.norm(U, axis=1)) < 0.9:
            raise ValueError("Loft with parallel axes " + str(keys))
        V = np.cross(tang, U)
        a = np.linspace(0, PI * 2, sides + 1)[None, :]
        r = t[:, None]
        phase = a + roll * r
        # A narrow keel with two flutes, mineral growth rings and nicks along the edge.
        rad = (
            1
            + flute * (0.55 * cos(5 * a + 0.8 * r) + 0.45 * cos(9 * a - 1.2 * r))
            + band
            * (0.65 * sin(43 * r + 2 * cos(3 * a)) + 0.35 * cos(82 * r - 3 * sin(a)))
            * (1 - 0.8 * r)
        )
        h = sin(phase)
        h = h + edge * np.sign(h) * (abs(h) ** 9 - abs(h) * 0.28)
        off = (
            U[:, None, :] * (p[:, 3, None] * cos(phase) * rad)[..., None]
            + V[:, None, :] * (p[:, 4, None] * h * rad)[..., None]
        )
        pos = p[:, None, :3] + off
        cols = sides + 1
        faces = grid(steps + 1, cols)
        pp = pos.reshape(-1, 3)
        n = vertex_normals(pp, faces).reshape(steps + 1, cols, 3)
        n[:, 0] = n[:, -1] = unit(n[:, 0] + n[:, -1])
        # Cap by closing the base inside the adjacent shape, or end with a rounded tip.
        pal = arr(c) + (arr(tip if tip is not None else c) - arr(c)) * r[:, :, None] ** 1.45
        tone = 0.72 + 0.28 * clamp(4 * r) + edge * 0.32 * abs(h) ** 6 + 0.5 * (rad - 1)
        col = pal * tone[:, :, None]
        uv = np.stack(np.broadcast_arrays(a / (2 * PI), r), axis=-1).reshape(-1, 2)
        self.add(
            pp,
            faces,
            col.reshape(-1, 3),
            mat,
            n=n.reshape(-1, 3),
            uv=uv,
            weight=weight,
            light=light,
        )

    def spine(
        self,
        base,
        mid,
        end,
        w,
        c,
        tip=None,
        mat=HORN,
        flat=0.74,
        axis=(1, 0, 0),
        sides=12,
        steps=9,
        light=0,
        **kw,
    ):
        self.loft(
            [(*base, w, flat * w), (*mid, w * 0.64, w * 0.61 * flat), (*end, 0.0011, 0.0009)],
            c,
            tip,
            mat,
            sides,
            steps,
            axis,
            light=light,
            **kw,
        )

    def build(self):
        return np.concatenate(self.items), np.concatenate(self.faces).astype(np.int32)


def shadow_bake(parts):
    """Bake multi-radius cavity occlusion from neighbouring shells in bind pose."""
    points = [a[:, :3] + off for a, _, off in parts]
    p = np.concatenate(points)
    n = np.concatenate([a[:, 3:6] for a, _, _ in parts])
    step = 0.014
    lo = p.min(0) - 0.15
    sz = np.ceil((p.max(0) - lo + 0.16) / step).astype(int)
    vol = np.zeros(sz, dtype="f")
    # Additional samples on the faces fill the gaps between long edges.
    for pts, (_, faces, _) in zip(points, parts):
        a, b, c = pts[faces].transpose(1, 0, 2)
        for v in (pts, (a + b + c) / 3, (a + b) / 2, (a + c) / 2, (b + c) / 2):
            vol[tuple(((v - lo) / step).astype(int).T)] = 1
    occlusion = 0
    for r, m in ((1.05, 0.57), (3.4, 0.56)):
        s = gaussian_filter(vol, r)
        density = map_coordinates(s, ((p - lo) / step + n * r * 1.7).T, order=1)
        occlusion += clamp((density - 0.07 / r) * r * 1.7) * m
    base = 0
    for a, _, _ in parts:
        a[:, 6:9] *= (1 - 0.84 * clamp(occlusion[base : base + len(a)]))[:, None]
        base += len(a)


def packed(data):
    """Little-endian layout shared with PredatorSkin.cs, one packed 32 byte vertex."""
    v, f = data
    if len(v) > 65535 or not np.isfinite(v).all() or f.max() >= len(v) or f.min() < 0:
        raise ValueError("Invalid geometry " + str(v.shape))
    # Simplification may leave an unreferenced vertex or a single zero-area fan.
    # Strip unused points and borrow the closest healthy normal in the latter case.
    used, remap = np.unique(f, return_inverse=True)
    v = v[used].copy()
    f = remap.reshape(f.shape)
    bad = np.linalg.norm(v[:, 3:6], axis=1) < 0.9
    for idx in np.where(bad)[0]:
        dist = np.linalg.norm(v[:, :3] - v[idx, :3], axis=1)
        dist[bad] = np.inf
        v[idx, 3:6] = v[np.argmin(dist), 3:6]
    dt = np.dtype([("p", "<f4", 3), ("n", "<i2", 4), ("c", "u1", 4), ("u", "<f2", 4)])
    b = np.zeros(len(v), dtype=dt)
    b["p"] = v[:, :3]
    b["n"][:, :3] = np.round(v[:, 3:6] * 32767)
    b["c"] = np.round(clamp(v[:, 6:10]) * 255)
    b["u"] = v[:, 10:14]
    return (
        struct.pack("<II", len(v), f.size)
        + b.tobytes()
        + f.astype("<u2").tobytes()
        + b"\0" * (f.size % 2 * 2)
    )
