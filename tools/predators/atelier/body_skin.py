"""Skin the organic surface. Keep the painted load distances separate from bone influence."""

import numpy as np
from portrait import normalize, smooth
from body_clay import vertex_normals


def norm(a):
    return np.linalg.norm(a, axis=1)


def influence(s, p):
    x, y, z = p.T
    flank = np.abs(x)
    width = np.interp(
        z,
        [-1.37, -1.16, -0.79, -0.418, 0.08, 0.425, 0.66, 0.956, 1.2],
        [
            0.03,
            0.65 * s.hip,
            s.hip,
            s.hip * (0.65 if s.sky else 0.91),
            0.961 * s.front,
            s.front,
            0.82 * s.front,
            0.55 * s.front,
            0.056,
        ],
    )
    mid = np.interp(z, [-0.79, -0.411, 0.14], [s.rise, s.cy + s.arch * 0.36, s.cy])
    cavity = np.hypot(x / width, (y - mid) / s.depth)
    n = len(p)
    groups = np.zeros((n, len(s.names)))
    weights = np.zeros((n, len(s.chains)))
    offsets = []
    for i, (a, b, c, d) in enumerate(s.chains):
        r = s.design.limbs[i // 2][-2]

        def segment(q, t):
            v = t - q
            u = np.clip((p - q) @ v / np.dot(v, v), 0, 1)
            return u, norm(p - q - u[:, None] * v)

        u, upper = segment(a, b)
        l, lower = segment(b, c)
        _, toe = segment(c, d + [0, 0, 0.275])
        envelope = np.minimum(np.minimum(upper - r, lower - r * 0.87), toe - r * 0.94)
        weights[:, i] = np.exp(-np.clip(envelope * 39, -18, 70))
        elbow = (p - b) @ normalize(normalize(b - a) + normalize(c - b))
        across = (p - b) @ normalize(normalize(b - a) - normalize(c - b))
        k = smooth(-r * 0.91 - 0.067, r * 0.91 + 0.067, elbow)
        wrist = k * smooth(
            -r * 0.41 - 0.132,
            r * 0.35 + 0.076,
            (p - c) @ normalize(normalize(c - b) + [0, 0, 0.39]),
        )
        pad = wrist * smooth(-0.044, 0.146, p[:, 2] - d[2])
        groups[:, 1 + 4 * i : 5 + 4 * i] = np.stack((1 - k, k - wrist, wrist - pad, pad), axis=1)
        # Three independent channels for the shortening flexor, outside elbow and foot cushion.
        surge = (
            np.sin(np.pi * u) ** 2 * (1 - k) * r * 0.187
            + np.sin(np.pi * l) ** 2 * (k - wrist) * r * 0.132
        )
        crease = r * 0.23 * np.exp(-((elbow / (1.01 * r)) ** 2)) * np.tanh(across / (0.54 * r))
        compression = (
            wrist
            * (0.031 - 0.046 * smooth(0.032, 0.136, abs(y + 1.06)))
            * smooth(-1.159, -1.074, y)
        )
        offsets.append(np.stack((surge, crease, compression), axis=1))
    dist = -np.log(weights.max(axis=1)) / 39.0
    reach = np.maximum(smooth(0.79, 1.34, cavity), smooth(0.65, 1.04, flank / width) * 0.65)
    # Do not borrow an elbow on the opposite side of a shoulder, even on a high dorsal plate.
    mask = reach * (1 - smooth(0.037, 0.24, dist)) * smooth(0.16, 0.437, flank)
    mask = np.maximum(mask, smooth(-0.695, -0.996, y) * smooth(0.31, 0.742, flank))
    weights *= mask[:, None] / np.maximum(1.0e-12, weights.sum(1)[:, None])
    groups[:, 1 : s.mover] *= np.repeat(weights, 4, axis=1)
    trunk = 1 - mask
    hips = smooth(-0.15, -0.86, z) * 0.91
    front = smooth(-0.12, 0.34, z) * smooth(1.15, 0.607, z)
    wing = front * smooth(0.13, 0.87, flank / s.front) * smooth(-0.44, 0.06, y - s.cy)
    keel = front * (1 - wing) * smooth(0.091, -0.351, y - s.cy)
    saddle = (
        (1 - hips) * (1 - wing) * (1 - keel) * smooth(0.02, 0.45, y - s.cy) * smooth(0.73, 0.06, z)
    )
    stride = np.column_stack((hips, saddle, keel, wing * (x < 0), wing * (x >= 0)))
    stride *= trunk[:, None] / np.maximum(1.12, stride.sum(1)[:, None])
    groups[:, s.mover :] = stride
    groups[:, 0] = np.maximum(0, trunk - stride.sum(1))
    ids = np.argsort(-groups, axis=1)[:, :4]
    influence = np.take_along_axis(groups, ids, axis=1)
    influence /= influence.sum(1)[:, None]
    correction = np.sum(weights[:, :, None] * np.stack(offsets, axis=1), axis=1)
    return ids, influence, np.column_stack((np.argmax(weights, axis=1) + 1, correction))


def paint(model, p, f):
    x, y, z = p.T
    n = vertex_normals(p, f)
    u = abs(x)
    under = smooth(0.16, -0.54, y) * (1 - smooth(0.4, 0.88, u))
    shoulders = smooth(0.32, 0.9, u) * smooth(-1.0, -0.4, y)
    stripe = 14 * z + 7.6 * u + 2 * np.cos(10 * y + 2 * x) + 0.6 * np.sin(z * 12 + y * 27)
    over = 0.57 + 0.34 * smooth(-0.46, 0.7, n[:, 1]) + 0.135 * np.sin(x * 15 + y * 20 + z * 2)
    mottling = smooth(0.06, 0.93, np.sin(stripe))
    base, ridge, tip, gem = model.colors
    fade = (
        0.28
        + 0.156 * smooth(-0.57, 0.06, y)
        + 0.247 * mottling
        + 0.088 * np.cos(u * 43 + 3 * y + z * 35)
    )
    color = base + (ridge - base) * fade[:, None]
    color += tip * (0.28 * under + 0.053 * mottling * shoulders)[:, None]
    # The inner bend and the roots of each digit are always in partial occlusion.
    for j, (root, knee, wrist, pad) in enumerate(model.chains):
        r = model.design.limbs[j // 2][-2]
        indent = np.exp(-np.square(norm(p - knee) / r))
        over *= 1 - 0.43 * indent - 0.35 * np.exp(-np.square(norm(p - pad) / (r * 0.72)))
    return np.clip(color * over[:, None], 0.002, 0.99)
