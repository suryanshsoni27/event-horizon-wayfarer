"""Regional head and chest sculpts. +Z toward the player, one space for both jaw surfaces."""

import numpy as np
from sculpt import HORN, SHELL, GEM, FIN, sin, cos, clamp, unit


def build_crown(out, s):
    """Sky forms use light display organs instead of the ground species' solid horns."""
    for side in [-1, 1]:

        def p(x, y, z):
            return (side * x, y, z)

        if s.grove:
            # Two swept rows of lacquered leaf vanes. Barbs project below the chin.
            for i in range(12):
                f = i / 11
                y = 0.396 - 0.52 * f
                x = 0.09 + 0.31 * sin(1.8 * f)
                length = 0.88 + 0.22 * cos(f * 8.2) + 0.04 * side
                tip = [0.61, 0.29, 0.113] if i % 4 == 0 else [0.09, 0.46, 0.314]
                out.loft(
                    [
                        (*p(x, y, 1.03), 0.09, 0.085),
                        (*p(x + 0.24, y + 0.31 - f * 0.47, 0.81), 0.134, 0.065),
                        (*p(x + 0.43 + 0.14 * f, y + 0.53 - f * 0.87, 0.49), 0.128, 0.044),
                        (
                            *p(x + length * 0.83, y + length * (0.72 - f * 1.42), 0.71 - length),
                            0.003,
                            0.002,
                        ),
                    ],
                    s.deep,
                    tip,
                    FIN,
                    10,
                    15,
                    axis=(0.23, 1, 0.37),
                    weight=0.6,
                    edge=0.35,
                    roll=0.62,
                )
            for j in range(5):
                x = 0.18 + j * 0.061
                out.spine(
                    p(x, 0.02, 1.23 - j * 0.084),
                    p(x + 0.13, -0.42, 0.98 - j * 0.11),
                    p(x + 0.24, -0.83 - 0.18 * cos(j * 1.31), 0.61 - j * 0.16),
                    0.054,
                    s.deep,
                    s.lip,
                    FIN,
                    weight=0.95,
                    flat=1.3,
                    band=0.1,
                )
        elif s.dune:
            # An asymmetric anvil-shaped heat shield with fluted exhaust seams.
            for j in range(4):
                k = j / 3
                reach = 1.23 - 0.23 * k - (0.19 if side < 0 and j == 0 else 0)
                out.loft(
                    [
                        (*p(0.23, 0.21 - 0.18 * k, 1.17 - 0.28 * k), 0.18, 0.144),
                        (*p(0.55, 0.28 - 0.3 * k, 1.08 - 0.36 * k), 0.22, 0.145),
                        (*p(0.95, 0.36 - 0.49 * k, 0.96 - 0.45 * k), 0.24, 0.12),
                        (*p(reach, 0.43 - 0.56 * k, 0.96 - 0.61 * k), 0.114, 0.061),
                        (*p(reach + 0.14, 0.56 - 0.69 * k, 1.13 - 0.78 * k), 0.005, 0.008),
                    ],
                    s.deep,
                    [0.48, 0.159, 0.067],
                    SHELL,
                    15,
                    16,
                    axis=(0, 0, 1),
                    flute=0.15,
                    band=0.105,
                    edge=0.56,
                )
                out.spine(
                    p(0.4, 0.24 - 0.3 * k, 1.278 - 0.36 * k),
                    p(0.79, 0.31 - 0.45 * k, 1.206 - 0.39 * k),
                    p(reach, 0.48 - 0.6 * k, 1.064 - 0.61 * k),
                    0.035,
                    s.glow,
                    s.lip,
                    GEM,
                    axis=(0, 1, 0),
                    light=0.64,
                )
            for j in range(6):
                out.spine(
                    p(0.304, 0.26, 1.12 - j * 0.072),
                    p(0.45, 0.48 + j * 0.042, 1.11 - j * 0.151),
                    p(0.61, 0.71 + j * 0.05, 1.27 - j * 0.224),
                    0.102,
                    s.armor,
                    s.lip,
                    flat=1.84,
                    flute=0.14,
                )
        else:
            # A backward-swept fork. Flexible lateral barbels frame a narrow bill.
            for j in range(4):
                out.loft(
                    [
                        (*p(0.126 + j * 0.076, 0.34 - j * 0.075, 1.14), 0.079, 0.129),
                        (*p(0.23 + j * 0.096, 0.51 - j * 0.108, 0.78), 0.096, 0.189),
                        (*p(0.27 + j * 0.165, 0.63 - j * 0.11, 0.18), 0.071, 0.137),
                        (*p(0.34 + j * 0.197, 0.87 - j * 0.13, -0.45 + j * 0.102), 0.036, 0.086),
                        (*p(0.23 + j * 0.242, 1.16 - j * 0.221, -0.71 + j * 0.13), 0.002, 0.004),
                    ],
                    s.armor,
                    s.bone,
                    HORN,
                    11,
                    21,
                    flute=0.089,
                    edge=0.39,
                    band=0.055,
                )
            for j in range(5):
                h = j * 0.108
                out.loft(
                    [
                        (*p(0.29, 0.126 - h * 0.4, 1.29 - h), 0.059, 0.071),
                        (*p(0.68, 0.124 - h, 1.24 - h), 0.043, 0.038),
                        (*p(1.13, -0.146 - h, 0.85 - h), 0.028, 0.019),
                        (*p(1.34, -0.08 - h, 0.36 - h), 0.018, 0.013),
                        (*p(1.38, 0.195 - h * 1.24, 0.09 - h * 1.12), 0.002, 0.002),
                    ],
                    s.skin,
                    s.bone,
                    FIN,
                    7,
                    16,
                    axis=(0, 1, 0),
                    weight=1,
                    flute=0.079,
                )


def chest(out, s, sky):
    # Overlapping lenticular scales wrapping the neck and shoulders.
    for sign in (-1, 1):
        for row in range(5):
            for col in range(9):
                z = 0.535 - 0.139 * col + row % 2 * 0.062
                a = 0.52 + row * 0.322
                curve = np.sqrt(1 - ((z + 0.317) / 1.201) ** 2)
                w = (0.836 if s.dune else 0.67 if s.ice else 0.631) * 1.14
                h = (0.421 if s.dune else 0.627 if s.ice else 0.478) * 1.13
                x = sign * w * curve * sin(a)
                y = h * curve * cos(a)
                out.loft(
                    [
                        (x * 0.91, y * 0.91, z + 0.126, 0.041, 0.044),
                        (x * 1.09, y * 1.09, z, 0.143, 0.086),
                        (x * 1.14, y * 1.14, z - 0.117, 0.113, 0.049),
                        (x * 1.17, y * 1.17, z - 0.189, 0.007, 0.009),
                    ],
                    s.deep,
                    s.armor * (1.17 + 0.36 * sin(row + col * 2)),
                    SHELL,
                    8,
                    6,
                    axis=(sign * cos(a), -sin(a), 0.05),
                    edge=0.35,
                    flute=0.078,
                )
        if sky:
            continue
        for j in range(8):
            u = j / 7
            z = 0.605 - 1.5 * u
            if s.grove:
                # Frond skirts cantilevered off the shoulder blade.
                out.spine(
                    (sign * 0.39, 0.21, z),
                    (sign * 0.85, 0.52, z - 0.24),
                    (sign * (1.11 + 0.23 * sin(j)), 0.76 + 0.38 * sin(u * 3), z - 0.86),
                    0.173,
                    s.armor,
                    [0.449, 0.486, 0.164],
                    FIN,
                    flat=1.59,
                    weight=0.55,
                    band=0.08,
                )
            elif s.dune:
                out.loft(
                    [
                        (sign * 0.32, 0.19, z, 0.215, 0.11),
                        (sign * 0.65, 0.55, z - 0.087, 0.336, 0.163),
                        (sign * 0.91, 0.723 + 0.181 * cos(j * 0.78), z - 0.254, 0.251, 0.137),
                        (sign * 1.12, 0.73 + 0.152 * cos(j * 0.78), z - 0.47, 0.029, 0.035),
                    ],
                    s.deep,
                    s.lip,
                    SHELL,
                    12,
                    11,
                    flute=0.133,
                    edge=0.368,
                    band=0.067,
                )
            else:
                # Ice shelves worn blunt at the leading edge.
                out.spine(
                    (sign * 0.395, 0.075, z),
                    (sign * 0.79, 0.475, z - 0.12),
                    (sign * (1.12 + 0.23 * sin(j)), 1.028 + 0.33 * cos(j * 1.65), z - 0.49),
                    0.235,
                    s.armor,
                    s.bone,
                    HORN,
                    flat=1.26,
                    sides=7,
                    edge=0.58,
                )


def shape(s, parts):
    """Deform positions in bind space, and normals with the inverse transpose.
    The muzzle warp is zero at the hinge so the web stays attached at full gape.
    """
    for key in (0, 4, 8, 13, 14, 15):
        v = parts[key][0]
        x, y, z = v[:, :3].T.copy()
        if key in (0, 13):
            scale = (
                (
                    [0.91, 0.91, 1.09]
                    if s.grove
                    else [1.06, 0.84, 1.03] if s.dune else [0.87, 0.886, 1.15]
                )
                if key == 13
                else (
                    [1.12, 1.10, 1.05]
                    if s.grove
                    else [1.17, 0.91, 1.16] if s.dune else [1.12, 1.17, 1.04]
                )
            )
            v[:, :3] *= scale
            v[:, 3:6] = unit(v[:, 3:6] / scale)
            continue
        air = key >= 14
        length, breadth, rise = (
            (
                (1.68, -0.19, -0.104)
                if s.grove
                else (1.31, 0.29, -0.033) if s.dune else (1.79, -0.24, 0.062)
            )
            if air
            else (
                (1.14, -0.08, 0.044)
                if s.grove
                else (0.96, 0.29, 0.126) if s.dune else (1.24, 0.07, -0.047)
            )
        )
        d = z if key in (4, 15) else z - 1.02
        mask = (d > 0).astype(float)
        t = clamp(d / 0.75)
        wide = 1 + breadth * t * t * (3 - 2 * t)
        dx = 6 * t * (1 - t) * breadth * x / 0.75
        dy = rise * 2 * t / 0.75 * (t < 1)
        dz = 1 + (length - 1) * mask
        v[:, 0] *= wide
        v[:, 1] += rise * t * t
        v[:, 2] += np.maximum(0, d) * (length - 1)
        norm = v[:, 3:6].copy()
        norm[:, 0] /= wide
        norm[:, 2] = (norm[:, 2] - norm[:, 0] * dx - norm[:, 1] * dy) / dz
        v[:, 3:6] = unit(norm)
