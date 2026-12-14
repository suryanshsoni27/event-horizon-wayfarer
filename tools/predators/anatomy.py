"""Layered carapace, caudal armour, weight-bearing limbs and display organs."""

import numpy as np
from sculpt import Clay, Part, SKIN, SHELL, HORN, ENAMEL, FIN, GEM, arr, sin, cos, PI, grid, clamp


def trunk(clay, w, h):
    clay.mass((0, 0.025, -0.341), (w, h, 1.121), 0.051, power=2.21)
    clay.mass((0.257, 0.02, 0.364), (w * 0.62, h * 0.91, 0.511), 0.17, pitch=-0.127)
    clay.mass((0, 0.026, 0.624), (0.448, 0.371, 0.415), 0.113)
    for j in range(6):
        a = j / 5
        clay.mass(
            (w * (0.641 + 0.16 * sin(a * PI)), -0.096, -0.901 + a * 1.13),
            (0.188, h * (0.639 + 0.116 * a), 0.149),
            0.054,
            pitch=0.412,
        )
    # Ventral folds flow back towards the pelvis.
    x, y, z = clay.x, clay.y, clay.z
    clay.d += 0.0067 * cos(48 * z + 12 * x + 6 * y) * clamp(-3 * y)


def body(s):
    out = Part()
    w = (0.836 if s.dune else 0.67 if s.ice else 0.631) * (1.14 if s.large else 1)
    h = (0.421 if s.dune else 0.627 if s.ice else 0.478) * (1.13 if s.large else 1)
    clay = Clay((-1.15, -1, -1.62), (1.15, 1.13, 1.17), 0.023 if s.large else 0.033)
    trunk(clay, w, h)

    def paint(x, y, z):
        pattern = 0.762 + 0.179 * sin(z * 16 + 3 * sin(y * 13) + x * 5)
        return s.skin * pattern[:, None] + s.lip * clamp(-y - 0.23)[:, None] * 0.53

    clay.cast(out, 9180 if s.large else 6670, paint)
    for j in range(9 if s.large else 7):
        u = j / (8 if s.large else 6)
        z = 0.648 - u * 1.88
        size = np.sqrt(1 - ((z + 0.317) / 1.201) ** 2)
        width = w * size
        y = h * size + 0.036
        # A ventral series is visible from underneath flyers and across the lower chest.
        if s.large:
            ventral = -h * size
            out.loft(
                [
                    (0, ventral + 0.051, z + 0.182, width * 0.31, 0.056),
                    (0, ventral + 0.039, z + 0.031, width * 0.483, 0.095),
                    (0, ventral - 0.006, z - 0.104, width * 0.373, 0.073),
                    (0, ventral - 0.021, z - 0.199, 0.027, 0.013),
                ],
                s.deep,
                s.lip,
                SHELL,
                17,
                8,
                flute=0.051,
                edge=0.51,
            )
            for d in (-1, 1):
                out.spine(
                    (d * width * 0.19, ventral, z + 0.07),
                    (d * width * 0.434, ventral + 0.024, z),
                    (d * width * 0.661, ventral + 0.13, z - 0.156),
                    0.021,
                    s.glow,
                    s.armor,
                    GEM,
                    light=0.57,
                    axis=(0, 1, 0),
                    sides=7,
                    steps=6,
                )
        out.loft(
            [
                (0, y - 0.122, z + 0.194, width * 0.39, 0.06),
                (0, y - 0.037, z, width * 0.736, 0.131),
                (0, y + 0.031, z - 0.197, width * 0.57, 0.081),
                (0, y + 0.06, z - 0.46, 0.012, 0.014),
            ],
            s.armor,
            s.lip,
            SHELL,
            19,
            11,
            edge=0.42,
            flute=0.06,
        )
        if s.role != 1:
            out.spine(
                (0, y, z),
                (0, y + 0.185, z - 0.165),
                (0, y + (0.42 if s.ice else 0.292) * (1 - u * 0.41), z - 0.42),
                0.122,
                s.deep,
                s.bone,
                flat=1.28,
                flute=0.17,
                band=0.076,
            )
        for d in (-1, 1):
            for a in (0, 1):
                root = width * (0.38 + a * 0.36)
                drop = y * (0.72 - a * 0.55)
                tip = 0.285 if s.dune else 0.197
                out.loft(
                    [
                        (d * root, drop - 0.127, z + 0.128, 0.071, 0.045),
                        (d * (root + 0.138), drop + 0.029, z, 0.211, 0.118),
                        (d * (root + tip), drop + 0.043, z - 0.22, 0.143, 0.086),
                        (d * (root + tip + 0.097), drop + 0.067, z - 0.514, 0.004, 0.006),
                    ],
                    s.armor,
                    s.lip,
                    SHELL,
                    12,
                    7,
                    axis=(0.71, d * (-0.654 - a), 0),
                    edge=0.52,
                )
            out.spine(
                (d * width * 0.95, 0.031, z),
                (d * (width + 0.046), -0.061, z - 0.038),
                (d * width * 0.934, -0.18, z - 0.168),
                0.032,
                s.glow,
                s.armor,
                GEM,
                light=0.39,
                steps=6,
                sides=8,
            )
            if s.role == 1:
                if s.grove:
                    x = d * width * 0.39
                    length = 0.29 + 0.21 * sin(15 * u + d)
                    out.loft(
                        [
                            (x, y - 0.094, z, 0.124, 0.132),
                            (x, y + length, z, 0.083, 0.111),
                            (x + d * 0.027, y + length + 0.081, z, 0.27, 0.207),
                            (x + d * 0.02, y + length + 0.19, z, 0.182, 0.177),
                            (x, y + length + 0.268, z, 0.012, 0.018),
                        ],
                        s.deep,
                        s.lip,
                        axis=(1, 0, 0),
                        flute=0.14,
                        sides=18,
                        steps=13,
                    )
                else:
                    out.spine(
                        (d * width * 0.419, y - 0.115, z),
                        (d * width * 0.632, y + 0.376, z - 0.112),
                        (d * width * 0.725, y + 0.557 + 0.31 * cos(13 * u - d), z - 0.337),
                        0.136,
                        s.deep,
                        s.bone,
                        flat=1.03,
                        mat=HORN,
                        flute=0.16,
                        sides=7,
                        steps=7,
                    )
    return out


def leg(s, upper):
    out = Part()
    r = (0.214 if s.ice else 0.168 if s.dune else 0.181) * (1.14 if s.large else 0.792)
    # Flexors, extensor cords and a closing cap around the bearing at either end.
    length = 0.72 if upper else 0.83
    sign = 1 if upper else -1
    out.loft(
        [
            (0, r * 0.75, 0, 0.009, 0.006),
            (0, 0.059, 0, r * 0.84, r * 0.93),
            (0, -0.151, r * 0.175 * sign, r, r * 1.18),
            (0, -length * 0.57, r * 0.29 * sign, r * 0.736, r * 0.932),
            (0, -length + 0.11, 0, r * 0.542, r * 0.712),
            (0, -length, 0, r * 0.725, r * 0.793),
            (0, -length - 0.098, 0, 0.008, 0.007),
        ],
        s.skin,
        s.deep,
        SKIN,
        17 if s.large else 11,
        20 if s.large else 12,
        flute=0.049,
        band=0.049,
    )
    for d in (-1, 1):
        out.loft(
            [
                (d * r * 0.41, -0.058, r * 0.64, r * 0.292, r * 0.311),
                (d * r * 0.591, -0.301, r * 0.652, r * 0.241, r * 0.306),
                (d * r * 0.431, -length + 0.088, r * 0.453, r * 0.171, r * 0.15),
                (d * r * 0.308, -length, r * 0.211, 0.009, 0.007),
            ],
            s.armor,
            s.lip,
            SKIN,
            8,
            7,
        )
    for j in range(4 if s.large else 3):
        y = -0.027 - 0.151 * j
        w = r * (1.193 - 0.157 * j)
        out.loft(
            [
                (0, y + 0.127, -0.064, w * 0.78, 0.092),
                (0, y + 0.042, r * 0.563, w * 1.053, r * 0.895),
                (0, y - 0.093, r * 0.686, w * 0.923, r * 0.761),
                (0, y - 0.251, w * 1.028, 0.014, 0.016),
            ],
            s.armor,
            s.lip,
            SHELL,
            14,
            9,
            edge=0.57,
            flute=0.108,
        )
        for d in (-1, 1):
            # Flanking flutes break up the apparent mass of the knee.
            out.spine(
                (d * w * 0.21, y + 0.071, r * 1.377),
                (d * w * 0.57, y - 0.042, r * 1.424),
                (d * w * 0.76, y - 0.152, r * 1.248),
                w * 0.117,
                s.deep,
                s.lip,
                flat=0.93,
                axis=(0, 0, 1),
                steps=6,
                sides=7,
            )
            out.spine(
                (d * w * 0.675, y, 0.013),
                (d * w * 1.109, y + 0.036, -0.018),
                (d * (w + 0.107), y + 0.139, -0.113),
                w * 0.348,
                s.deep,
                s.bone,
                flat=1.461,
                axis=(0, 1, 0),
                flute=0.108,
                sides=8,
                steps=5,
            )
    if not upper:
        out.spine(
            (0, -0.041, -r * 0.5),
            (0, 0.107, -r * 1.25),
            (0, 0.31, -r * 1.94),
            r * 0.575,
            s.deep,
            s.bone,
            flat=1.18,
            flute=0.134,
            band=0.086,
        )
    return out


def talons(s):
    out = Part()
    size = (1.09 if s.ice else 0.926) * (1 if s.large else 0.763)
    out.loft(
        [
            (0, 0.059, -0.171, 0.004, 0.006),
            (0, 0.052, -0.045, 0.146, 0.107),
            (0, 0.043, 0.086, 0.196, 0.107),
            (0, 0.016, 0.229, 0.167, 0.069),
            (0, 0.012, 0.31, 0.004, 0.006),
        ],
        s.skin,
        s.armor,
        SKIN,
        14,
        10,
        flute=0.079,
    )
    for j in (-1, 0, 1):
        dx = 0.191 * j
        z = 0.396 - abs(j) * 0.056
        out.loft(
            [
                (0.092 * j, 0.025, 0.083, 0.071, 0.063),
                (dx * 0.737, 0.053, 0.204, 0.092, 0.103),
                (dx, 0.039, z - 0.073, 0.081, 0.091),
                (dx * 1.031, 0.043, z, 0.05, 0.073),
            ],
            s.skin,
            s.armor,
            SKIN,
            11,
            9,
            band=0.057,
        )
        out.loft(
            [
                (dx * 0.979, 0.062, z - 0.07, 0.061, 0.079),
                (dx * 1.114, 0.062, z + 0.019, 0.065, 0.078),
                (dx * 1.186, 0.028, z + 0.121, 0.038, 0.049),
                (dx * 1.22, -0.068, z + 0.197, 0.002, 0.001),
            ],
            s.deep,
            s.bone,
            ENAMEL,
            12,
            10,
            flute=0.058,
            edge=0.28,
        )
        for k in range(3):
            x = dx * (0.59 + 0.18 * k)
            out.spine(
                (x, 0.088, 0.188 + 0.064 * k),
                (x, 0.151, 0.142 + 0.071 * k),
                (x * 0.875, 0.172, 0.083 + 0.073 * k),
                0.081,
                s.armor,
                s.lip,
                flat=0.542,
                flute=0.091,
                sides=9,
                steps=5,
            )
    for v in out.items:
        v[:, :3] *= size
    return out


def appendage(s, pincer):
    out = Part()
    if pincer:
        out.loft(
            [
                (0, 0, -0.099, 0.064, 0.078),
                (-0.05, -0.095, 0.207, 0.13, 0.122),
                (0.044, -0.091, 0.483, 0.19, 0.176),
                (0.075, -0.081, 0.656, 0.148, 0.163),
                (0.099, -0.093, 0.75, 0.006, 0.006),
            ],
            s.skin,
            s.armor,
            SKIN,
            16,
            16,
            flute=0.085,
        )
        for j in (-1, 1):
            out.loft(
                [
                    (0.031, -0.071, 0.393, 0.112, 0.121),
                    (0.049 + 0.117 * j, -0.068, 0.625, 0.111, 0.131),
                    (0.064 + 0.154 * j, -0.083, 0.869, 0.061, 0.089),
                    (0.073 + 0.022 * j, -0.031, 1.136 if j == 1 else 1.029, 0.002, 0.002),
                ],
                s.deep,
                s.bone,
                HORN,
                15,
                17,
                flute=0.141,
                band=0.062,
                edge=0.39,
            )
            for k in range(5):
                z = 0.677 + k * 0.054
                out.spine(
                    (0.057 + j * 0.127, -0.055, z),
                    (0.056 + j * 0.071, -0.059, z - 0.014),
                    (0.049 + j * 0.027, -0.066, z - 0.054),
                    0.027,
                    s.armor,
                    s.lip,
                    axis=(0, 1, 0),
                    sides=8,
                    steps=5,
                )
    else:
        out.loft(
            [
                (0, 0, 0.096, 0.008, 0.008),
                (0, 0.043, -0.081, 0.16, 0.146),
                (0, 0.051, -0.331, 0.152, 0.166),
                (0, 0, -0.477, 0.089, 0.112),
                (0, -0.038, -0.542, 0.008, 0.012),
            ],
            s.skin,
            s.armor,
            SKIN,
            15,
            11,
            flute=0.092,
        )
        for j in (-1, 0, 1):
            out.spine(
                (j * 0.064, 0.059, -0.091),
                (j * 0.133, 0.112, -0.249),
                (j * 0.211, 0.191, -0.491),
                0.101,
                s.armor,
                s.lip,
                flute=0.133,
            )
        if s.dune:
            out.spine(
                (0, 0, -0.343),
                (0, -0.187, -0.573),
                (0, -0.433, -0.641),
                0.096,
                s.deep,
                s.bone,
                band=0.079,
            )
    return out


def display(s):
    """Fan on an existing animated hinge. Flexible vanes connect each pair of shafts."""
    out = Part()
    count = 9 if s.grove else 6 if s.ice else 5
    scale = 1 if s.large else 0.61 if s.role == 1 else 0.532

    def spar(j, t):
        u = j / (count - 1)
        a = 0.959 - 1.798 * u
        length = (1.71 - 0.297 * u + 0.15 * cos(7 * u) + 0.096 * cos(j * PI)) * scale
        x = 0.046 + 0.095 * sin(u * PI) + length * t * cos(a)
        y = 0.234 - 0.426 * u + length * t * sin(a) + 0.124 * t * t
        z = -0.211 * t - 0.452 * t * t + 0.091 * sin(t * PI) + (0.29 if s.dune else 0) * t
        return np.stack(np.broadcast_arrays(x, y, z), axis=-1)

    for j in range(count):
        a, b, c, d = spar(j, 0), spar(j, 0.25), spar(j, 0.67), spar(j, 1)
        w = 0.077 if s.grove else 0.157 if s.ice else 0.179
        out.loft(
            [(*a, w * 1.051, 0.117), (*b, w, 0.088), (*c, w * 0.721, 0.064), (*d, 0.002, 0.001)],
            s.deep,
            s.bone,
            HORN if s.grove else SHELL,
            12 if s.grove else 9,
            14,
            axis=(0, 1, 0),
            flute=0.119,
            band=0.053,
            edge=0.48,
        )
        out.spine(
            b + (0, 0, 0.092),
            c + (0, 0, 0.079),
            spar(j, 0.925) + (0, 0, 0.027),
            0.022,
            s.glow,
            s.armor,
            GEM,
            axis=(0, 1, 0),
            light=0.69,
            sides=7,
            steps=8,
        )
        if j == 0 or s.dune:
            continue
        t, u = np.meshgrid(np.linspace(0, 1, 12), np.linspace(0, 1, 10), indexing="ij")
        progress = t * (0.91 - 0.164 * sin(PI * u))
        p = spar(u + j - 1, progress)
        p[:, :, 2] -= (0.066 + 0.018 * sin(u * PI * 9)) * sin(u * PI) * progress
        veins = 0.38 * clamp(cos(PI * u * 12 + sin(t * 11) * 0.6)) ** 8
        col = s.deep + ((s.glow * 0.26 if s.grove else s.armor) * ((0.47 + veins) * t)[..., None])
        for f in (grid(*t.shape), grid(*t.shape)[:, ::-1]):
            out.add(
                p.reshape(-1, 3),
                f,
                col.reshape(-1, 3),
                FIN,
                uv=np.stack((u, t), axis=2).reshape(-1, 2),
                weight=(t * sin(u * PI)).ravel(),
                light=(t * veins * 0.51).ravel(),
            )
    return out
