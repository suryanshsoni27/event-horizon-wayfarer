"""Snouts, sensory pits, lips, functional bite surfaces and the flexible cheek lining."""

import numpy as np
import lineages
from sculpt import (
    Clay,
    Part,
    PI,
    SKIN,
    SHELL,
    HORN,
    ENAMEL,
    MUCOSA,
    EYE,
    WEB,
    FIN,
    GEM,
    arr,
    unit,
    clamp,
    cos,
    sin,
    grid,
)

HINGE = arr([0.0, -0.143, 1.02])
GUM = (0.235, 0.032, 0.044)
THROAT = (0.023, 0.004, 0.012)
ROOT = (0.34, 0.18, 0.083)
IVORY = (0.92, 0.81, 0.54)
DARK = (0.012, 0.006, 0.012)


def lens(out, center, side, glow, size, tilt):
    # The lid line is a cantilevered almond. Radial UVs follow the actual curvature of the cornea.
    u = unit(arr((side, tilt, -0.54)))
    w = unit(arr((side * 0.54, 0, 1)))
    v = side * np.cross(w, u)
    a = np.linspace(0, 2 * PI, 33)[None, :]
    t = np.linspace(0.001, 1, 9)[:, None]
    x = t * cos(a)
    y = t * sin(a) * (0.92 - 0.34 * abs(cos(a)) + 0.085 * cos(a))
    p = center + size * (
        x[..., None] * u + 0.539 * y[..., None] * v + 0.43 * (1 - t**2)[..., None] * w
    )
    faces = grid(len(t), a.size)
    if side == 1:
        faces = faces[:, ::-1]
    n = unit(w + 0.86 * x[..., None] * u + 1.44 * y[..., None] * v)
    local = np.stack((x * side, y * 0.54), axis=2)
    out.add(p.reshape(-1, 3), faces, glow, EYE, n.reshape(-1, 3), uv=local.reshape(-1, 2))
    for top in (1, -1):
        keys = []
        for l in np.linspace(-1, 1, 9):
            r = np.sqrt(max(0, 1 - l * l))
            pt = center + size * (u * l + v * top * 0.54 * r * (0.92 - 0.34 * abs(l) + 0.085 * l))
            keys.append((*pt, size * (0.036 + r * 0.077), size * (0.052 + r * 0.056)))
        out.loft(keys, DARK, (0.072, 0.027, 0.02), MUCOSA, 8, 16, axis=w)


def skull(s, airborne=False):
    out = Part()
    clay = Clay((-0.77, -0.49, 0.22), (0.77, 0.89, 1.96), 0.009 if s.large else 0.0145)
    x, y, z = clay.x, clay.y, clay.z
    wide = 0.49 if s.dune else 0.417
    snout = s.nose
    clay.mass((0, 0.05, 0.75), (0.41, 0.346, 0.42), 0.06)
    clay.mass((0, 0.151, 1.04), (wide, 0.364, 0.391), 0.09, pitch=-0.20, power=2.33)
    clay.mass((0.341, 0.011, 1.092), (0.167, 0.255, 0.292), 0.079, slant=0.35, yaw=-0.41)
    clay.mass((0.24, 0.255, 1.224), (0.259, 0.138, 0.184), 0.07, slant=0.39, yaw=-0.44)
    clay.mass((0.273, 0.021, 1.289), (0.117, 0.151, 0.195), 0.046, yaw=-0.25)
    clay.mass((0, 0.094, 1.354), (0.206, 0.199, 0.295), 0.055, pitch=0.42)
    clay.mass((0, 0.031, 1.38), (0.31, 0.146, 0.281), 0.039, power=2.57)
    clay.mass((0, 0.063, snout - 0.105), (0.217, 0.133, 0.132), 0.04, power=2.32)
    clay.mass((0.14, 0.106, snout - 0.053), (0.095, 0.082, 0.088), 0.03, slant=-0.39)
    # Plane of occlusion, cheek crease and nasal passages.
    clay.blend(np.maximum(y + 0.054 - 0.19 * (z - 1.37) ** 2, 1.14 - z), 0.023, True)
    clay.mass((0.272, 0.166, 1.367), (0.182, 0.096, 0.104), 0.016, slant=0.34, yaw=-0.51, cut=True)
    clay.mass(
        (0.127, 0.131, snout + 0.022),
        (0.039, 0.052, 0.096),
        0.013,
        slant=-0.62,
        yaw=-0.32,
        pitch=-0.5,
        cut=True,
    )
    clay.mass((0.398, 0.079, 1.309), (0.133, 0.019, 0.105), 0.012, slant=0.42, yaw=-0.7, cut=True)
    if s.ice:
        clay.mass((0.325, 0.203, 0.904), (0.195, 0.224, 0.324), 0.071)
    if s.dune:
        clay.mass((0.405, 0.115, 1.02), (0.165, 0.202, 0.277), 0.06, yaw=-0.25)
    clay.d += 0.004 * sin(y * 134 + x * 61 + z * 36 + sin(x * 31)) * clamp((z - 1.05) * 2.6)

    def paint(x, y, z):
        nasal = np.exp(
            -(((abs(x) - 0.12) / 0.043) ** 2) - ((y - 0.14) / 0.07) ** 2 - ((z - snout) / 0.13) ** 2
        )
        eyes = np.exp(
            -(((abs(x) - 0.257) / 0.15) ** 2) - ((y - 0.168) / 0.07) ** 2 - ((z - 1.33) / 0.17) ** 2
        )
        value = clamp(0.66 + y + sin(24 * x + 8 * z) * 0.096) * (1 - 0.89 * clamp(nasal + eyes))
        return value[:, None] * s.skin * 1.34

    clay.cast(out, 17320 if s.large else 6400, paint)
    # Median nasal keel and shingled nasals form a continuous ridge towards the crest.
    for j in range(6):
        z = snout - 0.014 - j * 0.105
        y = [0.137, 0.18, 0.223, 0.299, 0.394, 0.462][j]
        w = [0.106, 0.125, 0.15, 0.18, 0.221, 0.252][j]
        dy = 0.088 if j < 3 else 0.144
        out.loft(
            [
                (0, y - 0.046, z + 0.025, w * 0.44, 0.024),
                (0, y, z - 0.019, w, 0.067),
                (0, y + dy * 0.64, z - 0.121, w * 0.77, 0.061),
                (0, y + dy, z - 0.171, 0.009, 0.007),
            ],
            s.armor,
            s.lip,
            SHELL,
            18,
            10,
            flute=0.067,
            edge=0.54,
        )
    if s.ice:
        out.spine(
            (0, 0.135, 1.623),
            (0, 0.31, 1.60),
            (0, 0.49, 1.48),
            0.094,
            s.armor,
            s.bone,
            flat=1.37,
            flute=0.12,
            edge=0.47,
        )
    elif s.dune:
        out.spine(
            (0, 0.293, 1.356),
            (0, 0.537, 1.375),
            (0, 0.761, 1.555),
            0.145,
            s.deep,
            s.bone,
            flat=1.18,
            band=0.093,
            edge=0.28,
        )
    else:
        out.spine(
            (0, 0.36, 1.185),
            (0, 0.686, 0.998),
            (0, 0.946, 0.659),
            0.139,
            s.armor,
            s.lip,
            flat=1.12,
            flute=0.18,
            edge=0.38,
        )
    for side in (-1, 1):

        def p(x, y, z):
            return (side * x, y, z)

        lens(out, arr(p(0.264, 0.168, 1.39)), side, s.glow, 0.139 if s.dune else 0.124, 0.341)
        if s.grove:
            for k in range(2 if s.large else 1):
                lens(
                    out,
                    arr(p(0.394 + k * 0.048, 0.216 + k * 0.035, 1.291 - k * 0.06)),
                    side,
                    s.glow,
                    0.053 - k * 0.015,
                    0.432,
                )
        # Facial chitin is nested in three planes: brow, malar plates and jaw hinges.
        out.loft(
            [
                (*p(0.07, 0.206, 1.462), 0.012, 0.011),
                (*p(0.171, 0.236, 1.458), 0.067, 0.072),
                (*p(0.318, 0.326, 1.336), 0.103, 0.099),
                (*p(0.507, 0.466, 1.13), 0.089, 0.085),
                (*p(0.659, 0.568, 1.009), 0.004, 0.006),
            ],
            s.armor,
            s.lip,
            axis=(0, 1, 0),
            sides=18,
            steps=17,
            edge=0.38,
            flute=0.08,
        )
        for j in range(5):
            dx = 0.047 * j
            y = 0.065 + j * 0.017
            z = 1.422 - j * 0.089
            out.loft(
                [
                    (*p(0.23 + dx, y - 0.044, z), 0.018, 0.029),
                    (*p(0.32 + dx * 0.81, y, z - 0.044), 0.078, 0.045),
                    (*p(0.429 + dx * 0.82, y + 0.019, z - 0.146), 0.092, 0.06),
                    (*p(0.545 + dx, y + 0.035, z - 0.272), 0.017, 0.019),
                    (*p(0.594 + dx, y + 0.074, z - 0.371), 0.002, 0.002),
                ],
                s.armor,
                s.lip,
                axis=(0, 1, 0),
                sides=14,
                steps=10,
                edge=0.4,
                flute=0.065,
            )
            if j < 4:
                out.spine(
                    p(0.34 + dx * 0.82, y - 0.05, z - 0.077),
                    p(0.424 + dx * 0.82, y - 0.057, z - 0.117),
                    p(0.477 + dx * 0.86, y - 0.036, z - 0.177),
                    0.014,
                    s.glow,
                    s.armor,
                    GEM,
                    axis=(0, 1, 0),
                    light=0.46,
                )
        # A sloping rim with a dark cavity behind it, rather than a painted nostril.
        out.spine(
            p(0.081, 0.151, snout - 0.012),
            p(0.132, 0.128, snout - 0.028),
            p(0.167, 0.091, snout + 0.022),
            0.038,
            DARK,
            DARK,
            MUCOSA,
            axis=(0, 0, 1),
        )
        for k in range(4):
            out.spine(
                p(0.144 + 0.022 * k, 0.105, snout - 0.04 - 0.044 * k),
                p(0.196 + 0.022 * k, 0.131, snout - 0.069 - 0.044 * k),
                p(0.231 + 0.023 * k, 0.147, snout - 0.107 - 0.044 * k),
                0.03,
                s.armor,
                s.lip,
                axis=(0, 1, 0),
            )
        for j in range(4):
            a = 0.33 + j * 0.21
            out.spine(
                p(0.34, -0.02, 1.157 - 0.085 * j),
                p(0.427, -0.159, 1.118 - 0.113 * j),
                p(0.398 + 0.24 * a, -0.322 - 0.169 * a, 1.03 - 0.14 * j),
                0.097,
                s.deep,
                s.lip,
                flat=0.64,
                flute=0.16,
                edge=0.25,
            )
    if airborne:
        lineages.build_crown(out, s)
    else:
        crown(out, s)
    # Sensory antennae on trackers. Ranged animals carry a paired acoustic frill.
    if not s.large:
        for side in (-1, 1):
            if s.role == 0:
                out.loft(
                    [
                        (side * 0.219, 0.254, 1.29, 0.033, 0.051),
                        (side * 0.371, 0.414, 1.46, 0.023, 0.031),
                        (side * 0.583, 0.571, 1.657, 0.014, 0.018),
                        (side * 0.724, 0.484, 1.971, 0.002, 0.002),
                    ],
                    s.deep,
                    s.glow,
                    GEM,
                    9,
                    18,
                    light=0.53,
                )
            else:
                for i in range(4):
                    out.spine(
                        (side * 0.302, 0.138, 1.091 - i * 0.062),
                        (side * 0.536, 0.293 + i * 0.053, 1.161 - 0.127 * i),
                        (side * (0.769 + 0.057 * i), 0.336 + i * 0.114, 1.218 - i * 0.156),
                        0.092,
                        s.armor,
                        s.bone,
                        flat=1.46,
                        axis=(0, 0, 1),
                        flute=0.149,
                    )
    if s.large and not airborne:
        titan(out, s)
    bite(out, s, False)
    return out


def titan(out, s):
    """Keep the jaw and eyes clear. Grow from the brow, cheek and horn bases."""
    for hand in (-1, 1):

        def p(x, y, z):
            return (hand * x, y, z)

        if s.grove:
            # Old branching oak palms. A broken outside tine on one side.
            out.loft(
                [
                    (*p(x, y, z), w, h)
                    for x, y, z, w, h in [
                        (0.45, 0.42, 1.0, 0.14, 0.16),
                        (0.86, 0.63, 0.78, 0.19, 0.116),
                        (1.28, 0.77, 0.63, 0.145, 0.092),
                        (1.68, 1.09, 0.46, 0.097, 0.054),
                        (1.73, 1.52 if hand > 0 else 1.26, 0.41, 0.006, 0.005),
                    ]
                ],
                s.deep,
                s.lip,
                HORN,
                14,
                20,
                (0, 1, 0),
                flute=0.16,
                band=0.098,
            )
            for i in range(4):
                x, y = 0.88 + i * 0.21, 0.63 + 0.067 * i + 0.012 * i**2
                z = 0.78 - 0.082 * i
                out.spine(
                    p(x, y, z),
                    p(x + 0.117, y + 0.33, z + 0.09),
                    p(x - 0.08, y + 0.55 + 0.22 * sin(i), z + 0.15),
                    0.091,
                    s.armor,
                    s.bone,
                    flute=0.21,
                    band=0.1,
                )
                for k in range(2):
                    # Pendant seed filaments with flexible tips.
                    a = x + k * 0.046
                    out.spine(
                        p(a, y, z),
                        p(a + 0.036, y - 0.22, z),
                        p(a - 0.031, y - 0.33 - 0.16 * sin(i + k), z + 0.043),
                        0.023,
                        s.deep,
                        s.lip,
                        FIN,
                        sides=6,
                        weight=0.56,
                    )
        elif s.dune:
            # Outward and down, then back above the cheek like an ammonite.
            loop = [
                (0.39, 0.26, 0.98, 0.18),
                (0.94, 0.35, 0.87, 0.238),
                (1.39, 0.09, 0.98, 0.208),
                (1.48, -0.27, 1.16, 0.157),
                (1.21, -0.49, 1.37, 0.118),
                (0.94, -0.35, 1.51, 0.072),
                (0.91, -0.12, 1.62, 0.003),
            ]
            out.loft(
                [(*p(x, y, z), w, 0.87 * w) for x, y, z, w in loop],
                s.deep,
                s.bone,
                HORN,
                22,
                48,
                (0, 0, 1),
                flute=0.12,
                band=0.174,
                edge=0.29,
                roll=1.27,
            )
            for i in range(5):
                z = 1.24 - 0.096 * i
                out.spine(
                    p(0.35, 0.09, z),
                    p(0.53, -0.13, z + 0.07),
                    p(0.6 + 0.04 * i, -0.67 + 0.062 * i, z + 0.27),
                    0.106,
                    s.armor,
                    s.lip,
                    flat=1.49,
                    flute=0.088,
                )
        else:
            # Long ventral ice beard, broad split spear of a nasal crest.
            for i in range(7):
                x, z = 0.31 + i * 0.017, 1.26 - 0.079 * i
                out.spine(
                    p(x, 0.06, z),
                    p(x + 0.23, -0.24, z),
                    p(x + 0.128 + i * 0.042, -0.94 + i * 0.075, z + 0.19),
                    0.107,
                    s.deep,
                    s.bone,
                    sides=7,
                    flat=1.18,
                    edge=0.59,
                )
            for i in range(3):
                x = 0.07 + 0.073 * i
                out.spine(
                    p(x, 0.23, 1.26),
                    p(x + 0.043, 0.76, 1.16 - i * 0.3),
                    p(x + 0.121, 1.76 - i * 0.25, 0.89 - i * 0.53),
                    0.126,
                    s.armor,
                    s.bone,
                    flat=1.83,
                    sides=8,
                    edge=0.52,
                )


def crown(out, s):
    for side in (-1, 1):

        def p(x, y, z):
            return (side * x, y, z)

        # Antler tines, countercurved ram scutes and crested glacial fins.
        if s.grove:
            path = [
                (0.249, 0.29, 1.14, 0.197, 0.211),
                (0.496, 0.476, 1.014, 0.139, 0.174),
                (0.727, 0.786, 0.89, 0.109, 0.113),
                (0.851, 1.171, 0.81, 0.062, 0.063),
                (0.82, 1.466, 0.938, 0.003, 0.004),
            ]
            axis = (0.1 * side, 0, 1)
        elif s.dune:
            path = [
                (0.32, 0.184, 1.03, 0.237, 0.244),
                (0.678, 0.308, 0.984, 0.216, 0.192),
                (0.993, 0.391, 1.101, 0.17, 0.151),
                (1.114, 0.353, 1.377, 0.121, 0.117),
                (1.033, 0.246, 1.605, 0.068, 0.066),
                (0.867, 0.113, 1.718, 0.003, 0.002),
            ]
            axis = (0, 1, 0)
        else:
            path = [
                (0.276, 0.283, 1.144, 0.183, 0.161),
                (0.458, 0.527, 0.949, 0.147, 0.154),
                (0.611, 0.709, 0.521, 0.128, 0.092),
                (0.719, 0.97, 0.061, 0.077, 0.068),
                (0.794, 1.37, -0.24, 0.003, 0.002),
            ]
            axis = (side, 0, 0)
        scale = 1 if s.large else 0.66 if s.role == 0 else 0.43

        def crownpt(key):
            x, y, z, w, h = key
            return (
                *p(0.32 + (x - 0.32) * scale, 0.22 + (y - 0.22) * scale, 1 + (z - 1) * scale),
                w * scale**0.68,
                h * scale**0.63,
            )

        keys = list(map(crownpt, path))
        out.loft(
            keys, s.deep, s.bone, HORN, 24, 39, axis, flute=0.145, band=0.105, edge=0.28, roll=0.62
        )
        for j in range(1, len(keys) - 1):
            x, y, z, w, h = keys[j]
            if s.grove:
                out.spine(
                    (x, y, z),
                    (x - side * 0.071 * scale, y + 0.171 * scale, z + 0.104 * scale),
                    (x - side * 0.228 * scale, y + 0.339 * scale, z + 0.171 * scale),
                    w * 0.71,
                    s.armor,
                    s.bone,
                    flat=1.2,
                    flute=0.154,
                    band=0.084,
                )
            elif s.ice:
                out.spine(
                    (x, y, z),
                    (x + side * 0.11 * scale, y + 0.185 * scale, z - 0.021 * scale),
                    (x + side * 0.21 * scale, y + 0.421 * scale, z - 0.168 * scale),
                    w * 0.91,
                    s.armor,
                    s.bone,
                    flat=1.4,
                    flute=0.1,
                    edge=0.5,
                    sides=8,
                )
            else:
                out.spine(
                    (x, y, z),
                    (x + side * 0.057, y + w, z - 0.022),
                    (x + side * 0.089, y + w * 1.9, z - 0.134),
                    w * 0.52,
                    s.armor,
                    s.bone,
                    flute=0.14,
                )
        # Secondary swept comb from the occiput.
        for j in range(5 if s.large else 3):
            t = j / 4
            x = 0.112 + 0.095 * j
            y = 0.431 - 0.082 * j
            z = 1.052 - 0.057 * j
            d = scale * (1 - 0.35 * t)
            tip = (
                x + (0.63 if s.grove else 0.40) * d,
                y + (0.55 if s.dune else 0.85) * d,
                z - (1.1 if s.ice else 0.72) * d,
            )
            out.spine(
                p(x, y, z),
                p(x + 0.245 * d, y + 0.412 * d, z - 0.367 * d),
                p(*tip),
                0.129 - t * 0.034,
                s.armor,
                s.bone,
                flat=1.17,
                flute=0.12,
                band=0.085,
                sides=15,
                steps=15,
            )


def bite(out, s, lower):
    # Wrap both tooth rows around the palate. The lower row closes *inside* the upper row.
    sign = 1 if lower else -1
    y = -0.14 if lower else -0.049
    w = 0.254 if lower else 0.303
    depth = s.nose - 1.106 - (0.093 if lower else 0.015)

    def path(t):
        return w * sin(t), y - 0.021 * sign * cos(t * 2), 1.106 + depth * cos(t)

    def arch(width, height):
        return [(*path(t), width, height) for t in np.linspace(-1.69, 1.69, 23)]

    out.loft(arch(0.041, 0.046), GUM, GUM, MUCOSA, 13, 52, axis=(0, 1, 0), flute=0.08, band=0.037)
    # Ribbed, pigmented palate beneath the skull, fully inside the dental arcade.
    out.loft(
        [
            (0, y - 0.044 * sign, 1.009, 0.186, 0.064),
            (0, y - 0.009 * sign, 1.197, w * 0.98, 0.043),
            (0, y - 0.011 * sign, 1.397, w * 0.83, 0.04),
            (0, y - 0.028 * sign, s.nose - (0.079 if lower else 0.021), 0.074, 0.021),
        ],
        THROAT,
        GUM,
        MUCOSA,
        20,
        15,
    )
    for j in range(8):
        z = 1.157 + 0.051 * j
        x = w * np.sqrt(max(0.05, 1 - ((z - 1.106) / depth) ** 2))
        out.loft(
            [
                (-x, y, z, 0.009, 0.01),
                (0, y + 0.035 * sign, z - 0.067, 0.015, 0.017),
                (x, y, z, 0.008, 0.01),
            ],
            THROAT if j < 3 else GUM,
            GUM,
            MUCOSA,
            8,
            10,
            axis=(0, 0, 1),
        )
    # The paired sabres are different lengths, with a shorter row of recurved cutting teeth behind.
    for side in (-1, 1):
        for j in range(10 if s.large else 8):
            t = (j + 0.5) * (1.61 / (10 if s.large else 8))
            x, h, z = path(t)
            x *= side
            size = 0.112 + 0.023 * cos(13 * t + side * 0.78) + (0.05 if j in (0, 5) else 0.02)
            canine = j == (4 if s.dune else 3)
            if canine:
                size = (0.226 if s.dune else 0.428 if s.ice else 0.301) * (1 if not lower else 0.55)
            if lower:
                size *= 0.78
            width = 0.053 if canine else 0.028 + 0.007 * cos(3 * t)
            if not s.large:
                width *= 1.085
            dx = x * (0.14 if canine else 0.073)
            out.loft(
                [
                    (x, h - 0.023 * sign, z, width, width * 1.24),
                    (x + dx * 0.45, h + 0.027 * sign, z + 0.009, width * 1.09, width),
                    (x + dx, h + sign * size * 0.61, z + 0.023, width * 0.58, width * 0.63),
                    (x - dx * 0.47, h + size * sign, z - 0.038 * size / 0.19, 0.001, 0.001),
                ],
                ROOT,
                s.tooth,
                ENAMEL,
                14 if canine else 10,
                15 if canine else 9,
                flute=0.046,
                edge=0.14,
            )
            if not lower:
                out.spine(
                    (x * 0.81, h, z - 0.032),
                    (x * 0.794, h - 0.057, z - 0.045),
                    (x * 0.69, h - 0.091, z - 0.086),
                    0.017,
                    ROOT,
                    IVORY,
                    ENAMEL,
                    sides=7,
                    steps=5,
                )
        if not lower:
            # Deep flesh running back to the throat. The shader rotates its bottom edge with the mandible.
            lining(out, side)
        if lower and (s.dune or s.grove):
            x = 0.243 * side
            dx = (0.31 if s.dune else 0.128) * side
            out.loft(
                [
                    (x, -0.249, 1.284, 0.064, 0.102),
                    (x + dx * 0.46, -0.207, 1.432, 0.092, 0.119),
                    (x + dx, -0.113, 1.599, 0.068, 0.077),
                    (x + dx * 0.794, 0.076 if s.dune else -0.017, 1.752, 0.031, 0.043),
                    (x + dx * 0.27, 0.194 if s.dune else 0.094, 1.815, 0.002, 0.001),
                ],
                s.deep,
                s.bone,
                HORN,
                16,
                21,
                axis=(1, 0, -side * 0.42),
                flute=0.13,
                edge=0.34,
                band=0.065,
            )


def lining(out, side):
    t, u = np.meshgrid(np.linspace(0, 1, 22), np.linspace(0, 1, 13), indexing="ij")
    x = side * (0.202 - 0.024 * t - 0.107 * u**5 + 0.012 * sin(41 * u + 1.2 * t))
    y = -0.007 - 0.198 * t
    z = 1.353 - 0.324 * u - 0.111 * sin(t * PI) * (1 - u)
    p = np.stack((x, y, z), axis=2).reshape(-1, 3)
    color = arr(GUM)[None, :] * (0.78 + 0.21 * sin(u * 41 + 1.2 * t) - 0.48 * u).reshape(-1, 1)
    for f in (grid(*u.shape), grid(*u.shape)[:, ::-1]):
        out.add(p, f, color, WEB, weight=t.ravel())
    # Pleated gullet closes the back wall as the two halves move apart.
    p = np.stack(
        (side * u * 0.211, y + 0.014 * sin(23 * t), 1.039 + 0.054 * u + 0.016 * cos(t * 21)), axis=2
    )
    f = grid(*u.shape)
    out.add(p.reshape(-1, 3), f if side == 1 else f[:, ::-1], THROAT, WEB, weight=t.ravel())


def jaw(s):
    out = Part()
    clay = Clay((-0.55, -0.52, 0.765), (0.55, 0.105, 1.906), 0.009 if s.large else 0.014)
    clay.mass((0.246, -0.175, 1.14), (0.128, 0.145, 0.252), 0.049, slant=0.33, yaw=-0.184)
    clay.mass((0.144, -0.218, 1.385), (0.146, 0.113, 0.287), 0.063, yaw=-0.28)
    clay.mass((0, -0.199, s.nose - 0.147), (0.188, 0.121, 0.131), 0.047, power=2.47)
    clay.mass((0, -0.24, 1.315), (0.209, 0.092, 0.323), 0.043)
    clay.blend(np.maximum(-clay.y - 0.146, 1.167 - clay.z), 0.025, True)
    clay.cast(out, 6350 if s.large else 2420, lambda x, y, z: (1.15 + 1.67 * y[:, None]) * s.skin)
    bite(out, s, True)
    for side in (-1, 1):
        for j in range(5):
            x = side * (0.123 + 0.053 * j)
            z = 1.538 - 0.096 * j
            out.spine(
                (x, -0.194, z),
                (x * 1.12, -0.271, z - 0.034),
                (
                    x * 1.12 + side * 0.066,
                    -0.412 - (0.134 if s.ice and j in (1, 3) else 0.013),
                    z - 0.159,
                ),
                0.072,
                s.armor,
                s.lip,
                flat=1.12,
                flute=0.127,
                edge=0.41,
            )
    # Medial tongue with a dark median sulcus, lateral papillae and a narrow mobile tip.
    for side in (-1, 1):
        out.loft(
            [
                (side * 0.054, -0.175, 1.012, 0.054, 0.064),
                (side * 0.061, -0.095, 1.181, 0.092, 0.054),
                (side * 0.056, -0.104, 1.369, 0.063, 0.038),
                (side * 0.036, -0.141, 1.508, 0.036, 0.018),
                (side * 0.019, -0.156, 1.54, 0.001, 0.002),
            ],
            (0.115, 0.009, 0.025),
            (0.421, 0.067, 0.097),
            MUCOSA,
            14,
            14,
            band=0.047,
        )
    for v in out.items:
        v[:, :3] -= HINGE
    return out
