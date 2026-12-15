"""Conform overlapping osteoderms to the evaluated dermis with the Blender BVH."""

from math import sin, cos, pi
import numpy as np
from mathutils.bvhtree import BVHTree
from portrait import normalize, smooth
from body_skin import influence


def panels(model, p, f, lod):
    surface = BVHTree.FromPolygons(p.tolist(), f.tolist(), all_triangles=True)
    point_sets = []
    triangles = []
    count = 0
    s = model
    dark, ridge, edge, heat = s.colors

    def strip(at, along, right, radial, width, length, depth, scute, phase):
        nonlocal count
        nx, ny = (7, 4) if lod else (13, 6)
        across = np.linspace(-1, 1, nx)
        roll = np.linspace(0, 1, ny)
        x, y = np.meshgrid(across, roll)
        # The front edge makes a V. Rows continue underneath one another, with
        # shallow bevels pushed into the underlying tissue at their outer roots.
        angle = x * width * (0.948 + 0.08 * np.sin(3.6 * y) - 0.21 * y**4)
        travel = length * (y - 0.5 - 0.372 * (1 - abs(x)) ** 1.37 + 0.027 * np.sin(13 * x + phase))
        shape = radial * np.cos(angle[..., None]) + right * np.sin(angle[..., None])
        centers = at + travel[..., None] * along
        loc = []
        for o, n in zip(centers.reshape(-1, 3), shape.reshape(-1, 3)):
            hit = surface.ray_cast(o, n)
            dist = hit[3]
            loc.append(dist if dist is not None and dist < 1.6 else depth)
        dist = np.array(loc).reshape(y.shape)
        # A ray can enter a neighbouring shoulder at the armpit. Cap such outliers
        # so a plate cannot bridge the gap between two legs.
        dist = np.clip(dist, 0.61 * depth, depth * 1.299)
        dist = (
            dist * 2
            + np.pad(dist, ((0, 0), (1, 1)), mode="edge")[:, :-2]
            + np.pad(dist, ((0, 0), (1, 1)), mode="edge")[:, 2:]
        ) * 0.25
        ridgeLine = np.exp(-((x / 0.21) ** 2))
        recess = (
            (0.129 + 0.264 * depth) * (0.57 + 0.43 * np.sin(pi * y)) * (0.832 + 0.219 * ridgeLine)
        )
        recess *= 1 - 0.82 * abs(x) ** 4
        relief = recess * (0.495 - 0.654 * y**6 - 0.691 * (1 - y) ** 6)
        relief += 0.009 * np.sin(22 * angle + phase + 3 * y)
        pos = centers + shape * (dist + relief)[..., None]
        shade = (0.44 + 0.54 * np.sin(pi * y) + 0.18 * ridgeLine) * (
            0.94 + 0.11 * np.sin(17 * x + phase)
        )
        tint = (0.226 + 0.54 * y + 0.18 * ridgeLine)[..., None]
        hue = dark * 0.62 * (1 - tint) + (ridge * 0.51 + edge * 0.336) * tint
        if s.region == 1:
            hue *= np.array([0.54, 0.41, 0.526])
        if s.region == 2:
            hue *= np.array([0.67, 0.91, 1.22])
        hue *= shade[..., None]
        uv = np.stack(((x + 1) * 0.5, y, np.full_like(x, scute), np.zeros_like(x)), axis=2)
        points = np.concatenate((pos, hue, np.zeros_like(y)[..., None], uv), axis=2)
        point_sets.append(points.reshape(-1, 11))
        rows = np.arange(nx * ny).reshape(ny, nx)
        k = rows[:-1, :-1].ravel()
        faces = np.vstack(
            (np.stack((k, k + 1, k + nx), axis=1), np.stack((k + nx, k + 1, k + nx + 1), axis=1))
        )
        if np.dot(np.cross(right, along), radial) < 0:
            faces = faces[:, ::-1]
        triangles.append(faces + count)
        count += nx * ny

    for i, z in enumerate(np.linspace(0.867, -0.972, 11)):
        mid = np.interp(z, [-0.784, -0.41, 0.1], [s.rise, s.cy + 0.34 * s.arch, s.cy])
        depth = s.depth * np.interp(
            z, [-0.972, -0.674, -0.369, 0.23, 0.503, 0.876], [0.83, 0.92, 0.87, 1.08, 1.119, 0.749]
        )
        strip(
            np.array([0, mid, z]),
            np.array([0, 0, -1]),
            np.array([1, 0, 0]),
            np.array([0, -1, 0]),
            0.977 if s.sky else 1.081,
            0.269,
            depth,
            13,
            i * 0.742,
        )
    for i, (a, b, c, pad) in enumerate(s.chains):
        radius = s.design.limbs[i // 2][-2]
        side = np.sign(a[0])
        for upper, (start, end) in enumerate(((b, c), (a, b))):
            axis = normalize(end - start)
            front = np.array([0.489 * side, 0.097, 1.0])
            radial = normalize(front - axis * np.dot(front, axis))
            across = normalize(np.cross(radial, axis))
            for j in range(3 if upper or i > 1 else 5):
                u = 0.22 + j * (0.233 if upper or i > 1 else 0.137)
                length = 0.214 if upper or i > 1 else 0.164
                at = start + (end - start) * u
                strip(
                    at,
                    axis,
                    across,
                    radial,
                    1.192,
                    length,
                    radius * (1.124 - 0.319 * u) * (1 if upper else 0.866),
                    14,
                    j * 1.103,
                )
    v = np.vstack(point_sets)
    ids, weights, delta = influence(s, v[:, :3])
    return v[:, :3], np.vstack(triangles), v[:, 3:7], v[:, 7:11], ids, weights, delta
