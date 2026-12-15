"""Sculpt the load-bearing outer surfaces in the skeleton's rest coordinates."""

from math import sin, cos, pi
import numpy as np
from body_clay import sweep, foot_plan
from portrait import normalize, smooth

PLATE, TALON, PAD, LEAF, SHAG, GLASS, LUMEN = 1, 2, 4, 9, 10, 11, 12


class Shell:
    def __init__(self, model, far):
        self.model = model
        self.base, self.mid, self.edge, self.light = model.colors
        self.near = not far
        self.data = {}
        self.random = np.random.default_rng(723 + model.idx * 67 + int(model.sky) * 134)

    def carve(
        self,
        section,
        points,
        width,
        depth,
        joint,
        layer,
        axis=(1, 0, 0),
        twist=0,
        end=None,
        root=None,
        glow=0,
        fine=False,
        offset=0,
    ):
        # Keep the same outer contour at both levels. Fine combs disappear only at distance.
        if not self.near and fine:
            return
        hard = layer == GLASS
        fur = layer == SHAG
        sides = (5 if fine or fur else 7 if hard else 10) if self.near else (4 if fur else 6)
        rows = (5 if fine else 6 if fur else 8) if self.near else 4
        if not self.model.boss:
            rows = max(4, rows - 1)
        profile = {
            PLATE: ([0.39, 0.97, 1, 0.81, 0.09], [0.31, 1, 0.81, 0.62, 0.066]),
            PAD: ([0.28, 0.91, 1, 0.91, 0.23], [0.23, 0.92, 1, 0.93, 0.23]),
            TALON: ([0.71, 1, 0.778, 0.36, 0.021], [0.747, 1, 0.796, 0.414, 0.024]),
            SHAG: ([0.39, 0.94, 0.748, 0.48, 0.011], [0.39, 1, 0.817, 0.41, 0.019]),
            LEAF: ([0.269, 0.783, 1, 0.677, 0.009], [0.311, 1, 0.798, 0.48, 0.015]),
            GLASS: ([0.58, 0.973, 1, 0.826, 0.143], [0.48, 1, 0.897, 0.737, 0.071]),
            LUMEN: ([0.19, 0.89, 1, 0.727, 0.11], [0.16, 0.87, 1, 0.68, 0.13]),
        }[layer]
        keys = [(*p, width * profile[0][i], depth * profile[1][i]) for i, p in enumerate(points)]
        verts, sections = sweep(
            keys, axis, rows, sides, twist, 0.128 if layer in (GLASS, PLATE, TALON) else 0.048, 3
        )
        # Caps terminate at a finite bevel so the tips stay solid from below.
        faces = []
        for face in sections:
            for j in range(1, len(face) - 1):
                faces.append((face[0], face[j], face[j + 1]))
        t = np.repeat(np.linspace(0, 1, rows), sides)
        a = np.tile(np.arange(sides) * 2 * pi / sides, rows)
        c0 = self.base if root is None else root
        c1 = self.edge if end is None else end
        power = t ** (0.83 if layer == SHAG else 1.24)
        phase = points[0][0] * 23 + points[1][2] * 14
        fade = 0.907 + 0.114 * np.cos(3 * a + phase) + 0.103 * np.cos(a + offset)
        color = (c0 + (c1 - c0) * power[:, None]) * fade[:, None]
        if layer in (LEAF, PLATE):
            band = smooth(
                0.68, 0.92, np.cos(2 * pi * (t * 2.31 + 0.1 * np.cos(a) + 0.14 * sin(phase)))
            )
            color *= 1 - 0.304 * band[:, None]
        if layer == GLASS:
            color *= 0.64 + 0.46 * np.abs(np.cos(1.5 * a[:, None]))
        emission = glow * smooth(0.061, 0.839, t)
        mobility = t**1.8 if layer in (LEAF, SHAG) else np.zeros_like(t)
        uv = np.column_stack((0.492 * np.cos(a) + 0.5, t, np.full_like(t, layer), mobility))
        block = self.data.setdefault(section, [[], [], 0])
        block[0].append(
            np.column_stack((verts, np.clip(color, 0, 1), emission, uv, np.full(len(t), joint)))
        )
        block[1].append(np.array(faces) + block[2])
        block[2] += len(verts)

    def plume(self, label, first, chord, bow, radius, thick, joint, layer, **opts):
        first = np.asarray(first)
        delta = np.asarray(chord)
        arc = np.asarray(bow)
        curve = [first + delta * t + arc * sin(t * pi) for t in np.linspace(0, 1, 5)]
        self.carve(label, curve, radius, thick, joint, layer, **opts)

    def coat(self, anchor, side, joint, length, span, label, rows):
        # Overlapping, twist-separated locks going from the muscle down toward the foot.
        lo = self.random.uniform
        for i in range(rows):
            u = i / (rows - 1)
            angle = u * 3.73 - 0.71
            axis = np.array([side * cos(angle), 0, sin(angle)])
            tangent = np.array([-side * sin(angle), 0, cos(angle)])
            start = anchor + axis * span + 0.048 * cos(11 * u) * np.array([0, 1, 0])
            direction = axis * (0.348 + 0.145 * sin(i * 1.73)) * length + [
                side * 0.054,
                -length * lo(0.736, 1.167),
                -0.157,
            ]
            bow = axis * 0.136 + np.array([0, -0.054, 0])
            tip = self.edge * lo(0.62, 1.14)
            self.plume(
                label,
                start,
                direction,
                bow,
                span * 0.397,
                0.053,
                joint,
                SHAG,
                axis=tangent,
                root=self.base,
                end=tip,
                twist=side * lo(-0.51, 0.86),
            )
            for j in range(2 if self.model.boss else 1):
                vec = lo(-0.079, 0.079, 3)
                self.plume(
                    label,
                    start + axis * 0.045,
                    direction + vec,
                    bow + axis * 0.028,
                    span * lo(0.046, 0.16),
                    0.014,
                    joint,
                    SHAG,
                    axis=tangent,
                    twist=lo(-0.78, 1.19),
                    fine=True,
                    root=self.mid,
                    end=tip * 1.27,
                )

    def paws(self, i):
        s = self.model
        foot = s.chains[i][2]
        side = np.sign(foot[0])
        power = s.design.limbs[i // 2][-2]
        front = i < 2
        w = 1 + (0.16 if front and s.boss else 0)
        for k, origin, tip, r in foot_plan(s, i):
            axis = normalize(tip - origin)
            wrist = 4 * i + 3
            digit = wrist + 1
            center = tip * 0.57 + origin * 0.43
            self.plume(
                "Knuckles",
                origin + [0, 0.032, 0],
                tip - origin + [0, 0.024, 0.03],
                [0, 0.051, 0],
                r * 0.96,
                0.078,
                digit,
                PLATE,
                end=self.mid * 0.52 + self.edge * 0.36,
            )
            self.plume(
                "Digit pads",
                center + [0, -0.052, -0.06],
                axis * 0.16,
                [0, -0.013, 0],
                r * 0.836,
                0.04,
                digit,
                PAD,
                root=self.base * 0.48,
                end=self.mid * 0.49,
            )
            # Cloven, worn blocks on the charge specialists. Recurved hooks on the hunters.
            if s.key in ("5", "4"):
                self.plume(
                    "Cloven soles",
                    center + [0, 0.009, 0],
                    axis * 0.229 + [0, 0.014, 0.16],
                    [0, 0.026, 0],
                    r * 1.08,
                    0.103 * w,
                    digit,
                    GLASS,
                    root=self.base * 0.28,
                    end=self.edge * 0.52,
                )
                self.plume(
                    "Cloven soles",
                    center + [0, 0.112, 0.029],
                    axis * 0.258 + [0, -0.053, 0.12],
                    [0, 0.042, 0],
                    r * 0.13,
                    0.019,
                    digit,
                    LUMEN,
                    glow=0.58,
                    end=self.light,
                )
            else:
                extent = (0.126 + power * 0.358) * w
                if s.key == "2" and front:
                    extent *= 1.43 if k == 1 else 1.21
                if s.sky:
                    extent *= 1.19
                sharp = 0.111 if s.region == 2 and not s.sky else 0.151
                curve = [
                    center + [0, 0.064, 0],
                    tip + [0, 0.075, -0.034],
                    tip + axis * 0.38 * extent + [0, 0.072, 0.029],
                    tip + axis * 0.786 * extent + [0, 0.024, 0.028],
                    tip + axis * extent + [0, -0.049, 0.008],
                ]
                self.carve(
                    "Claw sheaths",
                    curve,
                    r * 0.826,
                    sharp * 0.73 * w,
                    digit,
                    TALON,
                    root=self.base,
                    end=self.edge * 1.16,
                )
            if s.sky:
                self.plume(
                    "Knuckles",
                    center + [0, 0.063, 0.016],
                    -axis * 0.172 + [0, 0.12, 0],
                    [0, 0.045, 0],
                    r * 0.697,
                    0.043,
                    wrist,
                    PLATE,
                    end=self.mid + 0.39 * self.edge,
                )
        # Flexing dewclaw and the heel, just above the contact plane.
        at = foot + [side * power * 0.45, 0.194, -0.057]
        self.plume(
            "Heel hooks",
            at,
            [side * 0.072, -0.094, -0.219],
            [side * 0.027, -0.08, -0.022],
            power * 0.32,
            0.07,
            4 * i + 2,
            TALON,
            end=self.edge * 0.67,
        )
        self.plume(
            "Digit pads",
            foot + [0, -0.031, -0.113],
            [0, -0.016, 0.24],
            [0, -0.021, 0.0],
            power * 0.68,
            0.041,
            4 * i + 3,
            PAD,
            end=self.base * 0.66,
        )

    def shin(self, i):
        s = self.model
        a, b, c, _ = s.chains[i]
        side = np.sign(a[0])
        x = np.array([side, 0, 0])
        z = np.array([0.0, 0, 1.0])
        up = np.array([0.0, 1.0, 0.0])
        lo = self.random.uniform
        r = s.design.limbs[i // 2][-2]
        arm = i < 2
        joint = 1 + i * 4
        if s.region == 2 and (arm or s.key == "7"):
            self.coat(
                b + (c - b) * 0.13,
                side,
                joint + 1,
                0.51 if arm else 0.32,
                r * 0.796,
                "Wrist winter coat",
                10,
            )
        for k in range(3 if s.boss else 2):
            t = k * 0.217 + 0.047
            inside = b * (1 - t) + c * t
            guard = (0.782 - k * 0.083) * r
            if s.region == 0:
                self.plume(
                    "Blade vanes",
                    inside + 0.49 * r * x,
                    x * (0.261 + 0.22 * arm) + up * (0.39 - t * 0.33) - z * lo(0.063, 0.294),
                    0.104 * x - 0.082 * up,
                    guard * 0.758,
                    0.056,
                    joint + 1,
                    LEAF,
                    axis=z,
                    end=self.edge * lo(0.59, 1.07),
                    twist=0.47 * side,
                )
                if arm:
                    self.plume(
                        "Pulse veins",
                        inside + r * x + 0.102 * z,
                        x * 0.156 + up * 0.148 - 0.123 * z,
                        0.073 * x,
                        0.024,
                        0.016,
                        joint + 1,
                        LUMEN,
                        glow=0.46,
                        end=self.light,
                    )
            elif s.region == 1:
                self.plume(
                    "Fault ridges",
                    inside + [0, 0.052, 0] + x * r * 0.298,
                    z * r * 0.92 + x * 0.182 - up * 0.14,
                    x * 0.117 + z * 0.027,
                    r * 0.786,
                    r * 0.798,
                    joint + 1,
                    GLASS,
                    axis=up,
                    end=self.edge * lo(0.33, 0.811),
                )
                self.plume(
                    "Pressure seams",
                    inside + x * r * 0.851 + z * r * 0.048,
                    z * r * 1.042 + x * 0.098 - up * 0.157,
                    0.071 * x,
                    0.037,
                    0.023,
                    joint + 1,
                    LUMEN,
                    axis=up,
                    glow=0.834,
                    end=self.light,
                    root=self.mid,
                )
            else:
                self.plume(
                    "Ice knurls",
                    inside + z * 0.058,
                    x * (0.28 + 0.14 * arm) + up * (0.289 - t * 0.28) + z * 0.158,
                    up * 0.028,
                    guard * 0.792,
                    guard * 0.61,
                    joint + 1,
                    GLASS,
                    axis=z,
                    end=self.edge * lo(0.79, 1.115),
                    glow=0.097,
                )
        # Muscular carpal relief follows the extensor rather than the tip bone.
        for flank in [-1, 1]:
            delt = c - b
            self.plume(
                "Extensor cords",
                b + z * 0.66 * r + x * flank * 0.279 * r,
                delt * 0.824 + [0, 0, -0.066],
                z * r * 0.238,
                r * 0.179,
                r * 0.249,
                joint + 1,
                PLATE,
                axis=x,
                twist=0.15 * side,
                end=self.mid * 1.13,
            )

    def shoulder(self, i):
        s = self.model
        a, b, c, d = s.chains[i]
        r = s.design.limbs[i // 2][-2]
        side = np.sign(a[0])
        arm = i < 2
        bone = 1 + i * 4
        pivot = s.mover + 3 + i if arm else bone
        lo = self.random.uniform
        X = np.array([side, 0.0, 0])
        Y = np.array([0.0, 1.0, 0])
        Z = np.array([0.0, 0.0, 1.0])
        ridge = a + (b - a) * 0.36
        if s.region == 0:
            # A lacquered, ribbed calyx. The outermost layer folds open during the rake.
            for k in range(7 if arm else 4):
                t = k / (6 if arm else 3)
                axis = normalize(X * (0.56 + 0.54 * t) + Z * (0.93 - 1.64 * t))
                base = a + axis * r * 0.61 + Y * (0.072 - 0.163 * t)
                large = 1.0 if s.key == "2" and arm else 0.62 if s.sky else 0.49
                reach = (0.75 + 0.23 * sin(4.217 * k + side)) * large
                tip = axis * (0.586 * large + 0.116) + Y * reach - Z * (0.193 + 0.19 * t)
                self.plume(
                    "Calyx",
                    base,
                    tip,
                    X * 0.138 + Y * 0.014,
                    0.187 * large + 0.044,
                    0.064 * large + 0.036,
                    pivot,
                    LEAF,
                    axis=Z,
                    twist=side * (0.873 - 0.782 * t),
                    end=self.edge * (0.75 + lo(-0.21, 0.263)),
                )
                self.plume(
                    "Calyx veins",
                    base + axis * 0.032,
                    tip * 0.889,
                    X * 0.139 + Z * 0.046,
                    0.023,
                    0.019,
                    pivot,
                    LUMEN,
                    axis=Z,
                    end=self.light,
                    glow=0.841,
                )
                if arm and s.boss:
                    for k2 in range(3):
                        f = k2 * 0.173 + 0.22
                        pin = base + tip * f + X * 0.109
                        self.plume(
                            "Barbed margin",
                            pin,
                            X * 0.147 + Y * 0.149 - Z * 0.021,
                            X * 0.018,
                            0.058,
                            0.037,
                            pivot,
                            TALON,
                            axis=Z,
                            end=self.edge,
                            fine=True,
                        )
            if s.key == "2" and arm:
                # Twin crescent blades grow out over the elbow, with a backwards hook.
                for k in range(2):
                    p = a + X * 0.084 + Z * (0.178 - 0.256 * k)
                    tip = p + X * (1.077 - 0.163 * k) + Y * (1.026 - 0.256 * k) - Z * 0.41
                    path = [
                        p,
                        p + X * 0.34 + Y * 0.09,
                        p + X * 0.917 + Y * 0.351 - Z * 0.067,
                        tip - Y * 0.348 + X * 0.064,
                        tip,
                    ]
                    self.carve(
                        "Antler sickles",
                        path,
                        0.152,
                        0.117,
                        pivot,
                        TALON,
                        axis=Z,
                        twist=-side * 0.291,
                        end=self.edge * 1.32,
                    )
            for k in range(3):
                p = ridge + (b - a) * 0.214 * k + X * r * 0.79
                self.plume(
                    "Outer bark",
                    p,
                    Y * 0.27 - Z * 0.21 + X * 0.149,
                    X * 0.053,
                    0.112,
                    0.093,
                    bone,
                    PLATE,
                    axis=Z,
                    end=self.mid + self.edge * 0.25,
                )
        elif s.region == 1:
            # Fan-shaped feldspar cleavages expose the heated core under compression.
            for k in range(5 if arm else 3):
                t = k / (4 if arm else 2)
                p = a + Z * (0.204 - 0.476 * t) - Y * 0.029
                size = 1.0 if s.key == "5" and arm else 0.62 if arm else 0.393
                chord = (
                    X * (size * (0.48 + lo(0.15, 0.51)))
                    + Y * size * (0.45 + lo(-0.19, 0.273))
                    - Z * 0.32 * t
                )
                layer = self.mid * (0.712 + 0.35 * t)
                self.plume(
                    "Obsidian faults",
                    p,
                    chord,
                    X * 0.059 + Y * 0.171,
                    0.236 * size + 0.041,
                    0.17 * size + 0.047,
                    pivot,
                    GLASS,
                    axis=Z,
                    twist=side * (-0.731 + 0.689 * t),
                    root=self.base * 0.351,
                    end=layer,
                )
                self.plume(
                    "Shoulder vents",
                    p + Z * 0.042 + Y * 0.037,
                    chord * 0.88 - Z * 0.041,
                    Y * 0.12 + X * 0.168,
                    0.067 * size,
                    0.039,
                    pivot,
                    LUMEN,
                    axis=Z,
                    end=self.light,
                    glow=1.0,
                )
                self.plume(
                    "Basalt scales",
                    p + X * r * 0.742 + Z * 0.087,
                    chord * 0.881 - Y * 0.337,
                    X * 0.146,
                    0.127,
                    0.121,
                    pivot,
                    PLATE,
                    axis=Z,
                    end=self.edge * 0.52,
                )
            for k in range(4):
                p = ridge + X * r * 0.51 + (b - a) * (0.139 * k)
                self.plume(
                    "Outer faults",
                    p,
                    X * (0.294 - 0.043 * k) - Z * 0.28 + Y * 0.16,
                    X * 0.063,
                    0.128,
                    0.132,
                    bone,
                    GLASS,
                    axis=Z,
                    end=self.edge * 0.64,
                )
        else:
            density = 16 if arm and s.boss else 10
            self.coat(
                ridge + Y * 0.056,
                side,
                bone,
                0.674 if arm else 0.497,
                r * 0.893,
                "Shoulder pelt",
                density,
            )
            for k in range(6 if arm else 3):
                t = k / (5 if arm else 2)
                p = a + Z * (0.202 - 0.386 * t) + Y * (0.059 - 0.109 * t) + X * 0.087
                tilt = (0.74 if s.sky else 1.097) if s.boss else 0.63
                if not arm:
                    tilt *= 0.68
                delta = tilt * (
                    X * (0.371 + 0.329 * t) + Y * (0.416 + lo(0.17, 0.518)) + Z * (0.21 - 0.788 * t)
                )
                self.plume(
                    "Rime crown",
                    p,
                    delta,
                    X * 0.109,
                    0.138 * tilt,
                    0.111 * tilt,
                    pivot,
                    GLASS,
                    axis=Z,
                    twist=lo(-0.45, 0.44),
                    root=self.mid * 0.672,
                    end=self.edge * 1.27,
                    glow=0.169,
                )
                self.plume(
                    "Split ice",
                    p + Z * 0.014,
                    delta * 0.867,
                    0.172 * X + Z * 0.047,
                    0.028,
                    0.044,
                    pivot,
                    LUMEN,
                    axis=Z,
                    end=self.light,
                    glow=0.7,
                )
            if s.key == "8" and arm:
                for k in range(3):
                    t = k / 2
                    p = ridge + X * 0.15 + Y * (0.187 - 0.149 * k) + Z * 0.033
                    self.plume(
                        "Glacier shield",
                        p,
                        X * 0.569 + Y * 0.239 - Z * (0.31 + t * 0.27),
                        X * 0.106,
                        0.226,
                        0.152,
                        bone,
                        PLATE,
                        axis=Z,
                        end=self.edge * 1.064,
                    )

    def spine(self):
        s = self.model
        lo = self.random.uniform
        Y = np.array([0.0, 1.0, 0])
        Z = np.array([0.0, 0.0, 1.0])
        # Axial silhouette. The sporeback and glassback carry organs for their ranged attack.
        for k in range(12):
            t = k / 11
            z = 0.614 - 1.742 * t
            y = np.interp(
                t,
                [0, 0.29, 0.634, 0.844, 1],
                [
                    s.cy + s.depth * 0.76,
                    s.cy + s.depth * 0.978 + s.arch * 0.29,
                    s.cy + s.depth * 0.701,
                    s.rise + s.depth * 0.771,
                    s.rise + s.depth * 0.561,
                ],
            )
            bone = s.mover + (1 if t < 0.608 else 0)
            extent = (1.17 - 0.524 * t) * lo(0.79, 1.28)
            for side in [-1, 1]:
                X = np.array([side, 0.0, 0.0])
                p = X * (0.098 + 0.049 * sin(11 * t)) + Y * (y - 0.091) + Z * z
                if s.key == "1":
                    a = p + X * (0.122 + 0.117 * sin(4.5 * k))
                    self.plume(
                        "Spore bladders",
                        a,
                        X * 0.209 + Y * extent * 0.459 - Z * 0.16,
                        Y * 0.036,
                        0.201,
                        0.168,
                        bone,
                        PAD,
                        axis=Z,
                        end=self.mid * 1.13,
                    )
                    self.plume(
                        "Spore apertures",
                        a + Y * 0.191,
                        Y * extent * 0.321 + X * 0.171 - Z * 0.175,
                        Y * 0.031,
                        0.071,
                        0.073,
                        bone,
                        LUMEN,
                        axis=Z,
                        end=self.light,
                        glow=0.78,
                    )
                else:
                    spread, crest, trail = {
                        "0": (0.33, 0.184, 0.552),
                        "2": (0.459, 0.733, 0.486),
                        "2d": (0.163, 0.277, 0.611),
                        "3": (0.319, 0.176, 0.242),
                        "4": (0.33, 0.682, 0.296),
                        "5": (0.363, 0.322, 0.512),
                        "5d": (0.206, 0.523, 0.416),
                        "6": (0.159, 0.351, 0.259),
                        "7": (0.218, 0.725, 0.329),
                        "8": (0.224, 0.693, 0.316),
                        "8d": (0.263, 0.323, 0.62),
                    }[s.key]
                    zone = LEAF if s.region == 0 else GLASS
                    if s.key == "3":
                        zone = PLATE
                    tip = X * (spread * extent) + Y * crest * extent - Z * trail
                    self.plume(
                        "Dorsal crest",
                        p,
                        tip,
                        Y * 0.098,
                        0.144 if not s.sky else 0.103,
                        0.094,
                        bone,
                        zone,
                        axis=X,
                        twist=side * 0.539,
                        end=self.edge * lo(0.436, 1.065),
                        glow=0.068 if s.region == 2 else 0.0,
                    )
                    if k % 2 == 0:
                        self.plume(
                            "Dorsal vein",
                            p + X * 0.079,
                            tip * 0.921,
                            X * 0.07 + Y * 0.089,
                            0.037,
                            0.021,
                            bone,
                            LUMEN,
                            axis=X,
                            end=self.light,
                            glow=0.783,
                        )
                # Ventrally tapering lateral plates cover the rib basket without
                # extending below the torso. Narrower overlapping bands protect the sternum.
                w = np.interp(
                    t,
                    [0, 0.29, 0.65, 0.83, 1],
                    [0.78 * s.front, s.front, 0.86 * s.hip, s.hip, 0.59 * s.hip],
                )
                p = X * (w * 0.676) + Y * (y - s.depth * 0.46) + Z * z
                self.plume(
                    "Rib plates",
                    p,
                    X * w * 0.36 - Y * 0.366 - Z * 0.261,
                    X * 0.136,
                    0.132,
                    0.086,
                    bone,
                    PLATE,
                    axis=Z,
                    end=self.mid + self.edge * 0.162,
                )

    def pieces(self):
        self.spine()
        for i in range(len(self.model.chains)):
            self.shoulder(i)
            self.shin(i)
            self.paws(i)
        for name, (v, f, _) in self.data.items():
            yield name, np.vstack(v), np.vstack(f)
