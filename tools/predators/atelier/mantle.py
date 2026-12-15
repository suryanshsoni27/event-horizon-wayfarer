"""Tapered anchor cages for the subdivision surfaces, stored in artist space before warping."""

import numpy as np
from math import cos, sin, pi
from portrait import normalize, smooth

FUR, SAIL, LID, RIM, FILAMENT = 20, 21, 22, 23, 24


def bezier(points, t):
    a, b, c, d = np.array(points)
    return a * (1 - t) ** 3 + 3 * b * t * (1 - t) ** 2 + 3 * c * t**2 * (1 - t) + d * t**3


class Cages:
    def __init__(self, s):
        self.s = s
        self.rng = np.random.default_rng(481 + s.idx + int(s.sky) * 101 + int(s.lower) * 53)
        self.parts = {}

    def sheet(self, label, base, pose, blink, tint, uv, follow=0, closed=False, flip=False):
        rows, cols = base.shape[:2]
        obj = self.parts.setdefault(label, [[], [], 0])
        i = np.arange(rows * cols).reshape(rows, cols)
        r = i[:-1, :] if closed else i[:-1, :-1]
        q = np.roll(i, -1, axis=1)[:-1, : r.shape[1]]
        f = np.stack((r, q, q + cols, r + cols), axis=2).reshape(-1, 4)
        if flip:
            f = f[:, ::-1]
        obj[1].append(f + obj[2])
        obj[2] += rows * cols
        layers = [self.s.warp(x) for x in [base, pose, blink]]
        layers += [tint, uv, np.broadcast_to(follow, base.shape[:2])[..., None]]
        obj[0].append(np.concatenate(layers, axis=2).reshape(-1, 18))

    def lids(self):
        """Sweep the two lid margins over the ellipsoidal cornea. The lower lid rises less."""
        s = self.s
        for side in [-1, 1]:
            eyes = [(0.264, 0.168, 1.39, 0.139 if s.dune else 0.124, 0.341)]
            if s.grove:
                eyes.extend(
                    [(0.394, 0.216, 1.291, 0.053, 0.432), (0.442, 0.251, 1.231, 0.038, 0.432)]
                )
            for x0, y0, z0, size, tilt in eyes[: getattr(s, "eye_pairs", 3)]:
                center = np.array([side * x0, y0, z0])
                u = normalize(np.array([side, tilt, -0.54]))
                w = normalize(np.array([side * 0.54, 0, 1]))
                v = side * np.cross(w, u)
                for top in (1, -1):
                    # Additional loops at the edge form a raised, wet cap.
                    x = np.linspace(-1.12, 1.12, 11 if s.small or size < 0.09 else 19)[None, :]
                    t = np.array([0, 0.038, 0.13, 0.52, 0.82, 1])[:, None]
                    extent = np.sqrt(np.clip(1 - x * x, 0, 1))
                    gap = 0.54 * (0.92 - 0.34 * abs(x) + 0.085 * x)
                    height = gap * extent

                    def sweep(close):
                        y = (
                            top * (0.89 + 0.82 * t) * (1 - 0.84 * t**4)
                            - (top + 0.15) * close * (1 - t) ** 1.55
                        ) * height
                        # Keep the moving crease above the arc, then bury the back edge.
                        depth = 0.448 * (1 - x * x - (y / gap) ** 2) + 0.05 + 0.14 * t - 0.59 * t**5
                        depth += 0.066 * np.exp(-(((t - 0.034) / 0.081) ** 2))
                        return center + size * (
                            x[..., None] * u + y[..., None] * v + depth[..., None] * w
                        )

                    a = sweep(0)
                    # Take the underside of the brow down asymmetrically before the lunge.
                    b = sweep((0.26 if top > 0 else 0.10) * (0.82 if side == 1 else 1.18))
                    c = sweep(1.16)
                    tint = np.array(
                        [[0.055, 0.112, 0.078], [0.168, 0.048, 0.023], [0.084, 0.162, 0.232]]
                    )[s.family]
                    shade = np.array([0.19, 0.61, 0.29, 0.78, 1.13, 0.51])[:, None]
                    rgb = (shade * (0.83 + 0.2 * np.cos(x * 19)))[:, :, None] * tint
                    uv = np.stack(np.broadcast_arrays((x + 1) / 2, t, LID, 0.0), axis=2)
                    self.sheet(
                        "Orbital folds",
                        a,
                        b,
                        c,
                        np.dstack([rgb, uv[:, :, 3]]),
                        uv,
                        flip=side * top < 0,
                    )

    def tuft(
        self,
        label,
        points,
        width,
        depth,
        root,
        tip,
        side,
        layer,
        angle=0.0,
        bend=0.1,
        flare=0.03,
        inertia=0.78,
        phase=0.0,
        fine=False,
    ):
        """Rolled, lenticular volume with a keel. Collapsed-looking tips keep a finite rim."""
        steps = 5 if self.s.small else (6 if fine else 8)
        cols = 4 if self.s.small or fine else 7
        t = np.linspace(0, 1, steps)[:, None, None]
        a = np.arange(cols)[None, :, None] * (2 * pi / cols)
        p = bezier(points, t)
        tangent = normalize(np.gradient(p, axis=0))
        # Twist the section very gradually, using parallel transport along the curved spine.
        N = np.zeros_like(tangent)
        seed = np.array((0.12, 0.15, 1.0))
        if abs(np.dot(tangent[0, 0], seed)) > 0.9:
            seed = np.array((0.0, 1.0, 0.2))
        for j in range(len(t)):
            N[j, 0] = normalize(seed - tangent[j, 0] * np.dot(seed, tangent[j, 0]))
            seed = N[j, 0]
        B = np.cross(N, tangent)
        twist = angle + t * bend
        b = B * np.cos(twist) + N * np.sin(twist)
        n = N * np.cos(twist) - B * np.sin(twist)
        thick = (0.47 + 0.66 * smooth(0, 0.3, t)) * (1 - t**1.46) ** 0.79 + 0.015
        if layer == SAIL:
            thick = (0.35 + 0.85 * np.sin(pi * t) ** 0.87) * (1 - 0.32 * t) * (1 - t**8) + 0.01
        if layer == FILAMENT:
            thick = (0.91 + 0.13 * np.sin(4 * t)) * (1 - t**2) + 0.033
        shape = thick * (b * np.cos(a) * width + n * np.sin(a) * depth)
        base = p + shape
        force = t**1.48 * flare
        spread = np.array((side, (0.16 if self.s.lower else 0.71) + 0.28 * sin(phase), -0.43))
        splayed = base + force * spread
        amount = np.minimum(1, t**1.7 + 0.009)
        if layer == SAIL:
            amount = smooth(0.05, 0.92, t)
        tint = np.array(root) + (np.array(tip) - root) * amount
        tint = tint * (0.69 + 0.24 * np.sin(a) + 0.13 * np.sin(a * 2 + phase) + 0.17 * t)
        if layer == SAIL:
            tint *= 1 - 0.69 * smooth(0.035, 0.125, abs(t - 0.716)) * smooth(0.51, 0.68, t)
        coord = np.broadcast_arrays(0.5 + 0.488 * np.cos(a), t, layer, phase)
        uv = np.concatenate(coord, axis=2)
        emission = 0.0 if layer != FILAMENT else 0.17 * amount**4
        tint = np.dstack((tint, np.broadcast_to(emission, base.shape[:2] + (1,))))
        self.sheet(label, base, splayed, base, tint, uv, (t[..., 0] ** 1.7) * inertia, closed=True)

    def beard(self):
        # Three distinct undercoats. Unlike the hanging mass of the ice beard the desert
        # frill grows sideways. The forest animal has pendant, twisted lichen tendrils.
        s = self.s
        rng = self.rng
        lo = rng.uniform
        frost = s.ice
        base = np.array([[0.013, 0.038, 0.031], [0.044, 0.009, 0.004], [0.016, 0.048, 0.096]])[
            s.family
        ]
        end = np.array([[0.41, 0.57, 0.114], [1.0, 0.25, 0.047], [0.68, 0.879, 0.994]])[s.family]
        if s.sky:
            end = np.array([[0.075, 0.76, 0.489], [0.95, 0.327, 0.051], [0.21, 0.76, 0.99]])[
                s.family
            ]
        for side in [-1, 1]:
            # Shared anchors are generated in the same order at both detail levels.
            for j in range(10 if s.lower else 15):
                v = j / (9 if s.lower else 14)
                layer = FUR if frost and not s.sky else SAIL
                if s.lower:
                    start = np.array([side * (0.009 + 0.288 * v), -0.201, 1.6 - 0.368 * v])
                    length = (0.633 if frost else 0.36 if s.grove else 0.235) * (
                        0.6 + 0.64 * lo(0.1, 1) + 0.18 * cos(j * 4)
                    )
                    if s.sky:
                        length *= 0.73
                    reach = 0.08 + (0.15 if s.grove else 0.21 if s.dune else 0.088) * v
                    # Preserve the centre of the chase camera during Twin Fall.
                    # A bifurcated ruff clears the pilot below the lowered jaw.
                    if frost and not s.sky:
                        length = min(0.46, length * (0.344 + 0.473 * smooth(0.11, 0.84, v)))
                        reach += 0.183 + 0.061 * v
                    shift = 0.126 - 0.12 * v
                    width = 0.055 if frost else 0.049
                    mid = [side * reach * 0.31, -0.145, 0.087 - 0.093 * v]
                    finish = [side * reach, -length, -0.217 + shift]
                    label = "Throat ruff"
                else:
                    # Malar arch, several rows slowly extending behind and around the jaw.
                    start = np.array(
                        [side * (0.314 + 0.12 * sin(v * pi)), 0.11 + 0.245 * v, 1.314 - 0.488 * v]
                    )
                    reach = lo(0.24, 0.4) + v * 0.165
                    length = (0.899 - 0.624 * v) * lo(0.86, 1.28)
                    if s.grove:
                        start[1] -= 0.067
                        reach += 0.104
                        length *= 0.92
                    if s.dune:
                        reach += 0.46
                        length = (0.639 - 1.16 * v) * lo(0.9, 1.14)
                    if s.sky:
                        reach += 0.145
                        length *= 0.79
                    mid = [side * reach * 0.72, -length * 0.08, 0.018]
                    finish = [side * reach, -length, -0.22 - 0.13 * v - (0.43 if s.sky else 0)]
                    width = 0.095 if frost else 0.103
                    label = "Fan of scales" if s.dune else "Cheek mantle"
                p1 = start + mid
                p3 = start + finish
                p2 = p1 * 0.25 + p3 * 0.75 + [side * lo(0.01, 0.097), 0.059, 0.1]
                if s.grove and not s.sky:
                    p3[0] -= side * 0.12
                tint = end * lo(0.48, 1.08)
                if s.dune and j % 3 == 1:
                    tint = np.array([0.89, 0.59, 0.222])
                if s.grove and j % 5 == 2:
                    tint = np.array([0.931, 0.211, 0.123])
                self.tuft(
                    label,
                    [start, p1, p2, p3],
                    width,
                    0.042,
                    base,
                    tint,
                    side,
                    layer,
                    angle=0.01 + lo(-0.44, 0.51),
                    bend=side * lo(-0.73, 0.82),
                    flare=0.043 if s.lower else 0.21 if s.dune else 0.116,
                    phase=lo(0, 6),
                )
                # Separate fine feather edges and silver-tipped guard hairs.
                for k in range(
                    (5 if frost and not s.sky else 2) if not s.lower else (4 if frost else 1)
                ):
                    offset = np.array(
                        [side * lo(-width, width), lo(-0.03, 0.033), lo(0.017, 0.097)]
                    )
                    tip = offset + np.array(
                        [side * lo(-0.112, 0.109), lo(-0.143, 0.079), lo(-0.096, 0.142)]
                    )
                    width_tip = lo(0.005, 0.019)
                    depth_tip = lo(0.004, 0.012)
                    dye = tint * lo(0.7, 1.22)
                    angle = lo(-1.0, 1.0)
                    bend = side * lo(-1.35, 1.38)
                    phase = lo(0, 6)
                    if frost and s.lower and not s.sky:
                        tip[1] = max(-0.04, tip[1])
                        tip[0] += side * 0.078
                    if s.small:
                        continue
                    self.tuft(
                        "Guard hairs",
                        [start + offset * 0.32, p1 + offset, p2 + offset, p3 + tip],
                        width_tip,
                        depth_tip,
                        base * 1.26,
                        dye,
                        side,
                        FUR if frost else SAIL,
                        angle=angle,
                        bend=bend,
                        flare=0.044 if s.lower else 0.126,
                        phase=phase,
                        fine=True,
                    )

    def bristles(self):
        s = self.s
        lo = self.rng.uniform
        for side in [-1, 1]:
            # Long sensory filaments break the silhouette and sweep well clear of the teeth.
            for k in range((6 if s.ice else 2 if s.dune else 4) if s.sky else 3):
                v = k * 0.11
                if s.grove:
                    hue = [0.98, 0.118, 0.095] if k == 0 else [0.64, 0.693, 0.186]
                else:
                    hue = [1.0, 0.429, 0.023] if s.dune else [0.512, 0.968, 1.0]
                base = [0.042, 0.019, 0.011] if s.dune else [0.013, 0.034, 0.05]
                distance = (1.37 if s.sky else 0.771 if s.grove else 0.638) - v
                dy = 0.48 if s.sky else -0.25 if s.grove else 0.24
                points = [
                    (side * (0.204 + v * 0.27), 0.025, s.snout - 0.168 - v * 0.316),
                    (side * 0.572, 0.107 - v * 0.24, s.snout - 0.121 - v * 0.29),
                    (side * (distance + 0.53), -0.42 + v * 0.67, 1.343 - v),
                    (
                        side * (distance + 0.28 + lo(-0.08, 0.08)),
                        dy + lo(-0.27, 0.14),
                        (0.32 if s.sky else 0.89) - v,
                    ),
                ]
                if not s.sky:
                    # Sweep ground bristles down from the sides of the maxilla.
                    points = [
                        (side * (0.237 + v * 0.34), 0.013, 1.447 - v * 0.35),
                        (side * (0.397 + v * 0.16), 0.021 - v * 0.21, 1.53 - v * 0.25),
                        (side * (0.569 + v * 0.34), -0.161 - v * 0.27, 1.47 - v * 0.36),
                        (side * (0.47 + v * 0.39), -0.497 - v * 0.55, 1.298 - v * 0.39),
                    ]
                self.tuft(
                    "Vibrissae",
                    points,
                    (0.012 if k == 0 else 0.006) if s.sky else 0.005,
                    0.008 if s.sky else 0.004,
                    base,
                    hue,
                    side,
                    FILAMENT,
                    flare=0.14,
                    inertia=1.0,
                    phase=k * 1.25,
                )
            # Shingled guard row flowing outward from the orbit. The silhouette grows up
            # towards the crown, preserving the loaded, forward tilt of the face.
            for k in range(8):
                f = k / 7
                x = 0.152 + 0.277 * f
                y = 0.235 + 0.177 * f
                z = 1.439 - 0.226 * f
                length = lo(0.185, 0.321) * (0.73 + f)
                seed = [0.023, 0.01, 0.01] if s.dune else [0.018, 0.041, 0.045]
                tip = [[0.626, 0.652, 0.223], [0.923, 0.512, 0.142], [0.698, 0.913, 1]][s.family]
                self.tuft(
                    "Brow ridge",
                    [
                        (side * x, y, z),
                        (side * (x + 0.074), y + 0.108, z + 0.037),
                        (side * (x + length * 0.8), y + 0.127 + f * 0.113, z - 0.042),
                        (side * (x + length), y + 0.17 + f * 0.168, z - 0.176),
                    ],
                    0.05,
                    0.027,
                    seed,
                    tip,
                    side,
                    SAIL,
                    angle=side * 0.53,
                    bend=side * 1.0,
                    flare=0.025,
                    inertia=0.18,
                    phase=lo(0, 6),
                )

    def build(self):
        if not self.s.lower:
            self.lids()
            self.bristles()
        self.beard()
        for name, (rows, quads, _) in self.parts.items():
            yield name, np.vstack(rows), np.vstack(quads)
