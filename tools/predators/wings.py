"""A flight rig with separate load-bearing spars, scalloped sails and a segmented rudder."""

import numpy as np
from sculpt import Part, SKIN, SHELL, HORN, FIN, GEM, arr, cos, sin, PI, grid, clamp


def sail(s):
    out = Part()
    tint = arr(
        [0.37, 0.028, 0.101]
        if s.grove
        else [0.64, 0.126, 0.027] if s.dune else [0.076, 0.422, 0.587]
    )
    # Wing in a spread pose. Finger rays share the carpus and diverge to form the trailing edge.
    wrist = arr([1.585, 0.32, 0.96])
    out.loft(
        [
            (0, 0, 0, 0.219, 0.193),
            (0.42, 0.25, -0.112, 0.127, 0.148),
            (0.87, 0.288, -0.196, 0.113, 0.11),
            (1.136, 0.363, 0.462, 0.095, 0.098),
            (*wrist, 0.089, 0.087),
        ],
        s.armor,
        s.deep,
        sides=16,
        steps=24,
        axis=(0, 1, 0),
        flute=0.087,
        edge=0.29,
    )
    out.spine(
        wrist,
        (1.67, 0.481, 1.251),
        (1.64, 0.577, 1.613),
        0.103,
        s.armor,
        s.bone,
        flute=0.127,
        band=0.06,
    )
    for k in range(6):
        out.spine(
            (0.911 + k * 0.097, 0.315, -0.06 + 0.17 * k),
            (1.09 + 0.103 * k, 0.464, 0.249 + 0.153 * k),
            (1.15 + 0.107 * k, 0.553, 0.417 + 0.191 * k),
            0.087,
            s.deep,
            s.lip,
            flute=0.114,
            edge=0.35,
        )
    tips = arr(
        [
            [4.647, 0.16, -0.372],
            [4.119, 0.041, -1.217],
            [3.425, 0.103, -1.763],
            [2.676, 0.096, -2.037],
            [1.91, 0.034, -2.076],
            [1.171, -0.103, -1.911],
            [0.497, -0.089, -1.654],
            [-0.082, -0.071, -1.353],
        ]
    )
    if s.ice:
        tips[::2, 2] -= 0.44
        tips[:, 0] *= 1.09
    elif s.dune:
        tips[:, 0] *= 0.86
        tips[:, 2] *= 1.21
        tips[0, 2] -= 0.427
    else:
        tips[1:6, 2] -= np.array([0.43, 0.71, 0.62, 0.45, 0.46])
        tips[1:6, 0] += np.array([0.17, 0.22, 0.16, 0.08, 0.07])
    bends = arr(
        [
            [0.19, 0.183, 0.531],
            [0.241, 0.159, 0.283],
            [0.266, 0.148, 0.097],
            [0.252, 0.124, -0.026],
            [0.219, 0.117, -0.095],
            [0.109, 0.121, -0.021],
            [0.023, 0.115, 0.074],
            [-0.533, 0.038, 0.269],
        ]
    )

    # The last ray returns along the elbow and shoulder, sheltering the base of the tail.
    def ray(i, t):
        a = np.asarray(t)[..., None]
        return wrist * (1 - a) + tips[i] * a + bends[i] * sin(a * PI)

    for i, tip in enumerate(tips):
        w = 0.103 if i == 0 else 0.054 if i < 5 else 0.036
        out.loft(
            [(*ray(i, f), w * (1.05 - f), w * (1.08 - f)) for f in np.linspace(0, 1, 8)],
            s.deep,
            s.lip,
            HORN,
            sides=11,
            steps=22,
            axis=(0, 1, 0),
            edge=0.31,
            flute=0.068,
        )
        if s.ice or i in (0, 1, 2):
            out.spine(
                ray(i, 0.69),
                ray(i, 0.867) + [0.027, 0.061, 0.022],
                tip + [0.071, 0.17, -0.037],
                w * 0.585,
                s.armor,
                s.bone,
                axis=(0, 1, 0),
                sides=9,
                steps=9,
                flute=0.137,
            )
        if not i:
            continue
        t, u = np.meshgrid(np.linspace(0.015, 1, 24), np.linspace(0, 1, 15), indexing="ij")
        r = t * (1 - (0.219 if s.grove else 0.144) * sin(PI * u) ** 0.69 * t * t)
        p = ray(i - 1, r) * (1 - u)[..., None] + ray(i, r) * u[..., None]
        p[:, :, 1] -= sin(PI * u) * r * (0.126 + 0.029 * sin(PI * u * 12 + r * 5))
        veins = (0.5 + 0.5 * cos(PI * u * 19 + sin(r * 14) + u * sin(r * 31))) ** 19
        trace = 0.33 * veins + 0.74 * clamp(1 - abs(u - 0.5) * 2) ** 2
        tone = 0.283 + 0.508 * sin(t * PI) ** 0.68 + 0.17 * trace
        col = tint * tone[..., None] + s.deep * (1 - tone)[..., None]
        # Translucent membranes grow in bands around each digit.
        margin = clamp((t - 0.72) * 5.6)
        band = (0.5 + 0.5 * cos(27 * t + 1.5 * sin(3.14 * u) + i * 0.47)) ** 7
        pigment = np.array(
            [0.49, 0.312, 0.122]
            if s.grove
            else [0.73, 0.214, 0.045] if s.dune else [0.13, 0.467, 0.51]
        )
        col = col * (1 - 0.55 * margin[..., None]) + pigment * (0.32 * band * margin)[..., None]
        # Bright capillaries are denser on the leading finger.
        emit = 0.046 + (0.123 if i > 2 else 0.229) * veins * r
        for f in (grid(*t.shape), grid(*t.shape)[:, ::-1]):
            out.add(
                p.reshape(-1, 3),
                f,
                col.reshape(-1, 3),
                FIN,
                uv=np.stack([u, r], axis=-1).reshape(-1, 2),
                weight=(r * sin(PI * u)).ravel(),
                light=emit.ravel(),
            )
    # Third triangle covers the inner wing between humerus and wrist.
    out.add(
        arr([[0, 0, 0], [0.87, 0.288, -0.196], wrist, [-0.082, -0.071, -1.353]]),
        arr([[0, 1, 3], [1, 2, 3]]),
        s.deep,
        FIN,
    )
    out.add(
        arr([[0, 0, 0], [0.87, 0.288, -0.196], wrist, [-0.082, -0.071, -1.353]]),
        arr([[3, 1, 0], [3, 2, 1]]),
        s.deep,
        FIN,
    )
    # Mark *all* elements of a wing with the same distal flex by X, including bones.
    for v in out.items:
        v[:, 12] += 10
    return out


def neck(s):
    out = Part()
    out.loft(
        [
            (0, 0.06, 0.412, 0.393, 0.396),
            (0, 0.191, 0.841, 0.346, 0.331),
            (0, 0.264, 1.189, 0.242, 0.287),
            (0, 0.241, 1.538, 0.271, 0.233),
            (0, 0.19, 1.832, 0.184, 0.16),
        ],
        s.skin,
        s.armor,
        SKIN,
        sides=22,
        steps=29,
        band=0.074,
    )
    for j in range(7):
        z = 0.622 + j * 0.143
        h = 0.09 + 0.158 * sin(j * 0.437)
        w = 0.371 - j * 0.019
        for side in (-1, 1):
            out.spine(
                (side * w * 0.51, h + 0.112, z),
                (side * w * 0.94, h + 0.092, z - 0.13),
                (side * w * 1.27, h + 0.162, z - 0.363),
                0.119,
                s.armor,
                s.lip,
                flat=1.53,
                flute=0.115,
            )
        out.spine(
            (0, h + w * 0.64, z),
            (0, h + w + 0.099, z - 0.171),
            (0, h + w + 0.196, z - 0.329),
            0.094,
            s.armor,
            s.bone,
            flute=0.178,
        )
    return out


def rudder(s):
    out = Part()
    out.loft(
        [
            (0, 0, 0.154, 0.137, 0.143),
            (0, 0, -0.06, 0.241, 0.231),
            (0, 0, -0.336, 0.183, 0.197),
            (0, 0.01, -0.585, 0.163, 0.166),
        ],
        s.skin,
        s.armor,
        SKIN,
        sides=16,
        steps=11,
        flute=0.114,
    )
    for j in (-1, 0, 1):
        out.spine(
            (j * 0.092, 0.088, 0.016),
            (j * 0.197, 0.195, -0.193),
            (j * 0.289, 0.289, -0.522),
            0.115,
            s.deep,
            s.bone,
            flute=0.197,
        )
    return out


def ray_fin(s):
    """The shorter, fingerless pectoral fins of nest sentries."""
    out = Part()
    tint = arr(
        [0.091, 0.37, 0.251]
        if s.grove
        else [0.433, 0.104, 0.021] if s.dune else [0.114, 0.152, 0.528]
    )
    rows, cols = 22, 24
    t, u = np.meshgrid(np.linspace(0, 1, rows), np.linspace(0, 1, cols), indexing="ij")
    length = 1.62 if s.grove else 1.28 if s.dune else 1.83

    def section(t, u):
        t, u = np.broadcast_arrays(t, u)
        sweep = 0.65 if s.grove else 1.23 if s.dune else 0.97
        x = length * t
        y = 0.148 * sin(6 * t) + t**4 * (0.44 if s.grove else 0.31) - 0.086 * u
        z = 0.42 + 0.26 * sin(PI * t) - sweep * t**2
        z -= u * (1 - 0.92 * t) * 1.36 + 0.114 * u**4 * cos(PI * t * 14)
        return np.stack([x, y, z], axis=-1)

    p = section(t, u)
    score = (0.5 + 0.5 * sin(61 * t + 3 * u + sin(14 * u))) ** 9
    col = tint[None, None, :] * (0.36 + 0.34 * score + 0.48 * sin(PI * u))[..., None]
    for f in (grid(rows, cols), grid(rows, cols)[:, ::-1]):
        out.add(
            p.reshape(-1, 3),
            f,
            col.reshape(-1, 3),
            FIN,
            uv=np.stack([u, t], axis=-1).reshape(-1, 2),
            weight=t.ravel(),
            light=(0.65 * score * u).ravel(),
        )
    out.loft(
        [
            (*section(t, 0.079), 0.089 * (1.08 - t), 0.114 * (1.06 - t))
            for t in np.linspace(0, 1, 13)
        ],
        s.armor,
        s.bone,
        HORN,
        13,
        26,
        axis=(0, 1, 0),
        flute=0.136,
    )
    for j in range(7):
        k = j / 7
        out.spine(
            section(k, 0),
            section(k, 0.61),
            section(k, 1) + [0.17, 0.01, -0.34 if s.ice else -0.19],
            0.089 - 0.057 * k,
            s.deep,
            s.lip,
            SHELL,
            flute=0.121,
            edge=0.41,
        )
    return out


def ray_shell(s):
    out = Part()
    out.loft(
        [
            (0, -0.043, -1.51, 0.017, 0.014),
            (0, 0, -1.04, 0.308, 0.116),
            (0, 0, -0.42, 0.519, 0.225),
            (0, 0.021, 0.087, 0.707, 0.259),
            (0, 0.038, 0.556, 0.473, 0.186),
            (0, -0.015, 0.91, 0.044, 0.041),
        ],
        s.skin,
        s.armor,
        SKIN,
        28,
        18,
        flute=0.091,
    )
    for j in range(8):
        z = 0.513 - j * 0.219
        width = 0.481 + 0.191 * sin(PI * j / 7) - 0.037 * j
        out.loft(
            [
                (0, 0.079, z + 0.181, width * 0.31, 0.061),
                (0, 0.164, z, width, 0.135),
                (0, 0.211, z - 0.121, width * 0.719, 0.06),
                (0, 0.259, z - 0.426, 0.013, 0.012),
            ],
            s.armor,
            s.lip,
            SHELL,
            15,
            8,
            edge=0.689,
        )
    for side in (-1, 1):
        for j in range(5):
            x = side * (0.336 + 0.119 * sin(PI * j / 5))
            z = 0.409 - 0.21 * j
            out.spine(
                (x, 0.026, z),
                (x * 1.053, -0.138, z - 0.059),
                (x * 0.873, -0.391, z - 0.186),
                0.049,
                s.glow,
                s.deep,
                GEM,
                light=0.698,
                flute=0.093,
            )
        out.loft(
            [
                (side * 0.262, 0.013, 0.427, 0.116, 0.132),
                (side * 0.423, 0.016, 0.84, 0.071, 0.061),
                (side * 0.49, 0.102, 1.173, 0.031, 0.036),
                (side * 0.382, 0.039, 1.419, 0.002, 0.002),
            ],
            s.deep,
            s.bone,
            HORN,
            14,
            15,
            flute=0.131,
        )
    return out
