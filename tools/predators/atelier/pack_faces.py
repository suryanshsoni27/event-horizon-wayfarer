"""Edit the six smaller predators independently of the three boss lineages."""

import argparse
from math import sin, cos
import numpy as np
from forge import author, export
from portrait import Portrait, SOURCE, smooth
from mantle import Cages, SAIL, FUR, FILAMENT
from body_plan import DESIGNS

PARTS = (8, 4, 24, 20)
SPECIES = {i: (DESIGNS[str(i)].name,) for i in range(9) if i % 3 != 2}
# Width and depth of the snout, bridge lift, horn rake, cheek spreading.
LANDMARKS = {
    0: (-0.39, 0.26, -0.058, -0.23, 0.067),
    1: (0.41, -0.14, 0.069, 0.11, 0.13),
    3: (-0.13, 0.14, -0.076, -0.087, 0.21),
    4: (0.27, -0.18, -0.025, 0.187, -0.067),
    6: (-0.17, 0.23, 0.033, -0.31, -0.047),
    7: (0.12, -0.11, 0.076, 0.14, 0.149),
}


class PackFace(Portrait):
    def __init__(self, idx, k):
        super().__init__(idx // 3 * 3 + 2, k)
        self.idx = idx
        self.title = SPECIES[idx][0]
        self.eye_pairs = 2 if self.grove else 1

    def rest(self, p):
        # WFB2 small-animal vertices are already in neutral skull space.
        return p + self.hinge

    def warp(self, p):
        w, reach, lift, rake, spread = LANDMARKS[self.idx]
        x, y, z = np.moveaxis(p, -1, 0)
        u = abs(x)
        tip = smooth(1.28, 1.72, z)
        high = smooth(0.223, 0.82, y)
        cheek = smooth(0.23, 0.61, u) * smooth(0.69, 1.26, z)
        wide = x * (1 + tip * w + cheek * spread)
        height = y + lift * tip * tip + high * rake * 0.46 + 0.036 * cheek * sin(self.idx + 1)
        length = z + reach * np.maximum(z - 1.216, 0.0) + high * rake
        return np.stack([wide, height, length], axis=-1) - self.hinge

    def carve(self, v):
        p, snarl, blink, color, uv = super().carve(v)
        x, y, z = (p + self.hinge).T
        hard = uv[:, 2] < 3
        side = np.sign(x)
        flecks = np.sin(25 * x + 9 * y + np.sin(z * 29) * 2) * np.sin(12 * y + 3 * z)
        shade = smooth(0.024, 0.77, abs(x)) * hard
        pattern = smooth(0.37, 0.92, flecks) * shade
        if self.idx in (0, 4, 6):
            mask = smooth(0.12, 0.32, abs(x)) * np.exp(
                -(((y - 0.113 - 0.065 * side + 0.23 * (z - 1.24)) / 0.101) ** 2)
            )
            color[:, :3] *= (1 - 0.61 * hard * mask - 0.39 * pattern)[:, None]
        else:
            wash = np.array([[0.528, 0.171, 0.047], [0.029, 0.127, 0.174], [0.291, 0.218, 0.433]])[
                self.family
            ]
            color[:, :3] += (wash - color[:, :3]) * (0.57 * shade + 0.34 * pattern)[:, None]
        eye = uv[:, 2] == 5
        color[eye, :3] = {
            0: [0.67, 0.984, 0.17],
            1: [1, 0.29, 0.06],
            3: [1, 0.48, 0.027],
            4: [0.06, 0.98, 0.91],
            6: [0.19, 0.73, 1.0],
            7: [0.98, 0.62, 0.18],
        }[self.idx]
        return p, snarl, blink, np.clip(color, 0, 1), uv


class Crests(Cages):
    def build(self):
        s = self.s
        if not s.lower:
            self.lids()
        for side in (-1, 1):
            if s.lower:
                self.jaw_fan(side)
            else:
                self.crown(side)
        for name, (rows, quads, _) in self.parts.items():
            yield name, np.vstack(rows), np.vstack(quads)

    def jaw_fan(self, side):
        s = self.s
        for k in range(6 if s.small else 13):
            t = k / (5 if s.small else 12)
            z = 1.19 + 0.341 * t
            width = 0.221 - 0.072 * t
            if s.idx in (0, 6):
                # Short layered whiskers curl back along the throat.
                path = [
                    (width, -0.159, z),
                    (0.282, -0.22, z - 0.03),
                    (0.324, -0.337, z - 0.12),
                    (0.375 - 0.18 * t, -0.36 - 0.092 * t, z - 0.26),
                ]
            elif s.idx in (1, 7):
                path = [
                    (width, -0.161, z),
                    (0.281, -0.211, z - 0.024),
                    (0.323, -0.34, z + 0.033),
                    (0.364, -0.32 - 0.23 * t, z + 0.07),
                ]
            else:
                path = [
                    (width, -0.174, z),
                    (0.319, -0.211, z),
                    (0.402, -0.234, z + 0.067),
                    (0.476, -0.14 - 0.092 * t, z + 0.102),
                ]
            root = [(0.02, 0.045, 0.023), (0.093, 0.028, 0.014), (0.037, 0.064, 0.123)][s.family]
            tip = [(0.65, 0.76, 0.273), (0.9, 0.35, 0.053), (0.79, 0.93, 1.0)][s.family]
            self.tuft(
                "Throat",
                [(side * x, y, z) for x, y, z in path],
                0.029,
                0.017,
                root,
                tip,
                side,
                FUR,
                phase=k * 0.72,
                flare=0.067,
                inertia=0.71,
                fine=True,
            )

    def crown(self, side):
        s = self.s
        idx = s.idx
        count = 6 if s.small else 13
        for k in range(count):
            t = k / (count - 1)
            part = SAIL
            start = (0.279 + 0.061 * t, 0.12 + 0.12 * t, 1.21 - 0.063 * t)
            if idx == 0:
                # Long swept foliage ears, high behind the eyes.
                path = [
                    start,
                    (0.422, 0.24, 1.028),
                    (0.519 + 0.24 * t, 0.32 + 0.34 * t, 0.763),
                    (0.55 + 0.24 * t, 0.16 + 0.53 * t, 0.46),
                ]
                width, thick = 0.056, 0.021
                root, tip = (0.01, 0.047, 0.024), (0.55, 0.781, 0.207)
            elif idx == 1:
                # A fan of pollen scoops around a blunt muzzle.
                path = [
                    start,
                    (0.487, 0.13 + 0.217 * t, 1.16),
                    (0.591, 0.029 + 0.552 * t, 1.13),
                    (0.72 - 0.32 * t, -0.18 + 0.94 * t, 0.91),
                ]
                root, tip = (0.113, 0.026, 0.011), (0.961, 0.257, 0.048)
                width, thick = 0.103, 0.038
            elif idx == 3:
                path = [
                    (0.232, 0.024, 1.221 - 0.19 * t),
                    (0.45, 0.04, 1.11),
                    (0.57, 0.19 * t - 0.17, 1.48),
                    (0.396 + 0.212 * t, 0.35 * t - 0.24, 1.86 - 0.36 * t),
                ]
                width, thick = 0.061, 0.033
                root, tip = (0.149, 0.038, 0.016), (0.789, 0.503, 0.129)
            elif idx == 4:
                path = [
                    start,
                    (0.465, 0.251 + 0.102 * t, 1.093),
                    (0.52, 0.34 + 0.27 * t, 0.89),
                    (0.64 - 0.41 * t, 0.27 + 0.67 * t, 0.728),
                ]
                width, thick = 0.069, 0.056
                root, tip = (0.017, 0.046, 0.071), (0.13, 0.881, 0.916)
            elif idx == 6:
                path = [
                    start,
                    (0.443, 0.17 + 0.19 * t, 1.19),
                    (0.54, 0.16 + 0.19 * t, 1.052),
                    (0.435 + 0.21 * t, -0.017 + 0.61 * t, 0.701),
                ]
                width, thick = 0.078, 0.042
                root, tip = (0.046, 0.119, 0.218), (0.71, 0.867, 0.974)
                part = FUR
            else:
                # Facial discs rise into a fluted crown.
                path = [
                    (0.34, 0.106 + 0.15 * t, 1.256),
                    (0.58, 0.155 + 0.21 * t, 1.294),
                    (0.72, 0.052 + 0.44 * t, 1.09),
                    (0.69 - 0.17 * t, -0.18 + 1.04 * t, 1.08),
                ]
                width, thick = 0.117, 0.027
                root, tip = (0.085, 0.057, 0.149), (0.791, 0.607, 0.918)
            self.tuft(
                "Mantle",
                [(side * x, y, z) for x, y, z in path],
                width,
                thick,
                root,
                tip,
                side,
                part,
                flare=0.087,
                angle=side * (t * 0.58 - 0.18),
                bend=0.66 * side,
                inertia=0.75,
                phase=k * 0.7,
            )
        for k in range(3 if s.small else 7):
            f = k * 0.12
            root = (0.241, 0.013, 0.127)
            color = [(0.981, 0.47, 0.136), (1.0, 0.167, 0.039), (0.318, 0.832, 1.0)][s.family]
            path = [
                (0.227, 0.068, 1.435),
                (0.35, 0.024 + 0.121 * f, 1.532),
                (0.5 + 0.14 * f, 0.031 + 0.16 * f, 1.49),
                (0.72 + 0.13 * f, -0.19 + 0.5 * f, 1.267),
            ]
            self.tuft(
                "Sensory hairs",
                [(side * x, y, z) for x, y, z in path],
                0.007,
                0.005,
                root,
                color,
                side,
                FILAMENT,
                phase=k * 0.7,
                flare=0.12,
                inertia=0.891,
                fine=True,
            )


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument("--author", action="store_true")
    mode.add_argument("--export-only", action="store_true")
    opts = parser.parse_args()
    folder = SOURCE / "Pack"
    folder.mkdir(parents=True, exist_ok=True)
    for idx, labels in SPECIES.items():
        path = folder / (labels[0].replace(" ", "") + ".blend")
        if opts.author:
            author(idx, path, PackFace, Crests, SPECIES)
        export(idx, path, PARTS)
