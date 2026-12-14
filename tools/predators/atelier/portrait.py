"""Shared sculpt space. Build from the shipped head, including the actual reduced mesh."""

import numpy as np
from pathlib import Path
from struct import unpack_from

PROJECT = Path(__file__).resolve().parents[3]
RES = PROJECT / "UnityProject/Assets/Resources/Predators"
SOURCE = PROJECT / "ArtSource/Predators"
BASE = [("p", "<f4", 3), ("n", "<i2", 4), ("c", "u1", 4), ("uv", "<f2", 4)]
RUNTIME = np.dtype(BASE + [("snarl", "<f2", 4), ("blink", "<f2", 4)])
TITLES = {
    2: ("Thorn Matriarch", "Briarwing"),
    5: ("Sunbreaker", "Caldera Rex"),
    8: ("Glacier Titan", "Veilfrost"),
}
HINGE = np.array((0, -0.143, 1.02))
BLENDER = np.array(((1, 0, 0), (0, 0, 1), (0, -1, 0)))
PARTS = (8, 4, 14, 15, 24, 20, 30, 31)


def source(idx):
    data = (RES / f"brood{idx}.bytes").read_bytes()
    magic, species, count = unpack_from("<4sII", data)
    assert magic == b"WFB2" and species == idx
    at = 12
    for _ in range(count):
        key, n, t = unpack_from("<III", data, at)
        at += 12
        v = np.frombuffer(data, np.dtype(BASE), n, at)
        at += n * 32
        f = np.frombuffer(data, "<u2", t, at).reshape(-1, 3)
        at += (t * 2 + 3) & ~3
        if key in PARTS:
            yield key, v, f
    assert at == len(data)


def normalize(d):
    return d / np.maximum(1e-8, np.linalg.norm(d, axis=-1, keepdims=True))


def smooth(a, b, x):
    u = np.clip((x - a) / (b - a), 0, 1)
    return u * u * (3 - 2 * u)


class Portrait:
    def __init__(self, idx, k):
        self.idx, self.part = idx, k
        self.family = idx // 3
        self.grove, self.dune, self.ice = (idx == 2, idx == 5, idx == 8)
        self.sky = k % 16 in (14, 15)
        self.small = k >= 16
        self.lower = k % 16 in (4, 15)
        self.title = TITLES[idx][int(self.sky)]
        self.hinge = HINGE if self.lower else np.zeros(3)
        self.snout = (1.662, 1.646, 1.687)[self.family]
        self.length, self.breadth, self.rise = (
            [(1.68, -0.19, -0.104), (1.31, 0.29, -0.033), (1.79, -0.24, 0.062)]
            if self.sky
            else [(1.14, -0.08, 0.044), (0.96, 0.29, 0.126), (1.24, 0.07, -0.047)]
        )[self.family]

    def warp(self, p):
        out = np.array(p, dtype=float)
        z = out[..., 2] - 1.02
        t = np.clip(z / 0.75, 0, 1)
        out[..., 0] *= 1 + self.breadth * t * t * (3 - 2 * t)
        out[..., 1] += self.rise * t * t
        out[..., 2] += np.maximum(0, z) * (self.length - 1)
        # Fit the fleshy profile and all its attachments together. The gullet ends
        # behind 1.36, so changing the bridge cannot shear the mobile lining.
        nose = smooth(0.34, 0.68, z)
        muzzle = smooth(0.24, 0.57, z)
        if self.sky:
            # A narrow hooked bill, a blunt shovel with flared nares, and a very
            # slender upturned ice lance. Keep each one's reach along Z unchanged.
            out[..., 0] *= 1 + (-0.29, 0.24, -0.37)[self.family] * muzzle
            out[..., 1] += (-0.135, 0.057, 0.128)[self.family] * nose
            if self.dune:
                out[..., 1] *= 1 - 0.18 * nose
        else:
            out[..., 0] *= 1 + (0.11, 0.03, 0.08)[self.family] * muzzle
            out[..., 1] += (0.029, -0.071, -0.014)[self.family] * nose
        return out - self.hinge

    def rest(self, p):
        out = p + self.hinge
        z = out[:, 2] - 1.02
        out[:, 2] -= np.maximum(0, z) * (1 - 1 / self.length)
        t = np.clip((out[:, 2] - 1.02) / 0.75, 0, 1)
        out[:, 1] -= self.rise * t * t
        out[:, 0] /= 1 + self.breadth * t * t * (3 - 2 * t)
        return out

    def carve(self, v):
        """Sculpt in common jaw space. Temple scars, nasal tension, lip roll and unilateral damage.
        Keep lining, gum contact and hinge fixed. The fangs remain anchored at their roots.
        """
        p, n, c, uv = (
            v["p"].astype(float),
            v["n"][:, :3] / 32767.0,
            v["c"] / 255.0,
            v["uv"].astype(float),
        )
        rest = self.rest(p)
        x, y, z = rest.T.copy()
        u = abs(x)
        layer = uv[:, 2]
        horn = layer == 2
        plate = layer == 1
        skin = layer == 0
        tooth = layer == 3
        dark = np.where(x < 0, 1, -1) * (-1 if self.ice else 1)
        f = self.family
        # Chip a canine, slant the shorter teeth and let tall keratin ridges split into fans.
        longitudinal = uv[:, 1]
        pivot = -0.14 if self.lower else -0.043
        tip = smooth(0.04, 0.29, abs(y - pivot)) * tooth
        old = (x > 0) if self.grove else (x < 0)
        scarred = old * smooth(0.088, 0.157, u)
        chip = (0.047 if self.ice else 0.029) if not self.sky else 0.022
        rest[:, 1] += (-1 if self.lower else 1) * chip * scarred * tip
        rest[:, 0] += tip * (0.007 * np.sin(41 * x + 3 * z) + 0.009 * np.sign(x))
        rest[:, 2] += tip**2 * 0.026 * np.cos(x * 19 + f)
        if not self.lower:
            # Recess the cervical enamel into the gum. The root previously emerged
            # above the lip when the levator contracted fully.
            anchor = tooth * smooth(-0.15, -0.021, y)
            rest[:, 1] -= 0.031 * anchor
            rest[:, 2] -= 0.024 * anchor * smooth(1.38, 1.59, z)
            root = (layer == 4) * smooth(-0.083, -0.056, y) * smooth(0.064, 0.006, y)
            rest[:, 2] += 0.012 * root * smooth(1.37, 1.565, z)
            # Split the profiles further. Pull the ice dragon's crown backwards,
            # flatten the desert brow into a wedge, roll the forest crest outwards.
            rear = smooth(0.26, 0.78, y) * smooth(1.61, 1.29, z) * (horn | plate)
            if self.sky:
                rest[:, 2] -= (0.092, 0.154, 0.33)[f] * rear
                rest[:, 0] += np.sign(x) * (0.18, 0.111, 0.088)[f] * rear
                rest[:, 1] += (-0.059, -0.213, 0.063)[f] * rear
        # Cool black band at root, layered amber below it and a chalked cutting edge.
        enamel = np.stack(
            [
                0.77 + 0.06 * np.sin(73 * x),
                0.606 + 0.057 * np.sin(4 + z * 43),
                0.413 + 0.044 * np.sin(35 * y),
            ],
            1,
        )
        c[tooth, :3] = (
            0.258 * c[:, :3]
            + 0.67 * enamel * (0.118 + 0.64 * smooth(0.01, 0.203, abs(y - pivot)))[:, None]
        )[tooth]
        if not self.lower:
            crown = (horn | plate) * smooth(0.29, 0.77, y) * smooth(0.75, 1.17, z + 0.47)
            rest[:, 0] += (
                crown
                * np.sign(x)
                * (0.065 * np.sin(z * 13 + 1.4) + 0.026 * np.sin(y * 9))
                * (0.65 + 0.27 * dark)
            )
            rest[:, 1] -= crown * (0.08 + 0.06 * dark) * smooth(0.66, 1.17, y)
            # A broken, bevelled edge on a single side. Preserve the root of the brow.
            high = smooth(0.32, 0.72, y) * smooth(0.23, 0.49, u) * (x < 0) * plate
            rest[:, 1] -= 0.092 * high
            rest[:, 2] += 0.044 * high
        # Different pigment fields break the old symmetrical, uniform ceramic finish.
        band = np.sin(37 * u + 11 * y + 5 * np.sin(9 * z + 4 * x) + 3 * np.sin(y * 16 + 9 * u))
        soot = (horn | plate) * (0.78 + 0.22 * np.sin(6 * longitudinal + 4 * z))
        dry = skin | horn | plate
        ink = np.array([[0.024, 0.069, 0.046], [0.111, 0.032, 0.014], [0.024, 0.078, 0.133]])[f]
        stain = dry * (0.43 * smooth(0.21, 0.95, band) * smooth(0.1, 0.65, u) + 0.19 * soot)
        c[:, :3] += stain[:, None] * (ink - c[:, :3])
        if not self.lower:
            # Paired claw furrows across the orbital ridge, with raised, weathered margins.
            slash = (
                x
                + (0.242 if not self.dune else -0.283)
                + 0.32 * (y - 0.122)
                + 0.022 * np.sin(11 * y + z * 6)
            )
            ridge = np.minimum(abs(slash), abs(slash - 0.056 + 0.02 * np.sin(y * 8)))
            mask = dry * smooth(1.19, 1.38, z) * smooth(0.03, 0.11, y) * smooth(0.62, 0.34, y)
            margin = mask * np.exp(-(((ridge - 0.011) / 0.005) ** 2))
            cut = mask * np.exp(-((ridge / 0.0085) ** 2))
            rest += (0.006 * margin - 0.011 * cut)[:, None] * n
            c[:, :3] *= (1 - 0.79 * cut)[:, None]
            c[:, :3] += (0.215 * margin + 0.075 * cut)[:, None] * [1, 0.54, 0.34]
        # The mineral strata in the flight forms darken to oxidised indigo, obsidian
        # and wet malachite. Highlight the abrasion on the crown in gold or ice.
        if self.sky:
            tint = np.array([[0.54, 1.04, 0.914], [0.43, 0.32, 0.37], [0.369, 0.61, 0.915]])[f]
            c[dry, :3] *= tint
            crest = (horn | plate) * smooth(0.32, 0.67, y) * smooth(0.09, 0.5, u)
            edgecolor = np.array([[0.13, 0.37, 0.232], [0.994, 0.214, 0.043], [0.38, 0.75, 0.96]])[
                f
            ]
            c[:, :3] += (edgecolor - c[:, :3]) * (0.76 * crest * smooth(0.51, 0.96, longitudinal))[
                :, None
            ]
        # Orbicularis, levator and the bridge fold have different ranges of movement.
        snarl = rest.copy()

        def region(X, Y, Z, w, h, d):
            return np.exp(-(((u - X) / w) ** 2 + ((y - Y) / h) ** 2 + ((z - Z) / d) ** 2))

        if self.lower:
            roll = skin * region(0.12, -0.213, 1.5, 0.24, 0.13, 0.21)
            snarl[:, 0] += np.sign(x) * roll * 0.032
            snarl[:, 1] -= 0.041 * roll
            tongue = (layer == 4) * region(0.05, -0.117, 1.385, 0.083, 0.07, 0.179)
            snarl[:, 1] += 0.068 * tongue
            snarl[:, 2] += 0.043 * tongue
            snarl[:, 0] -= 0.024 * tongue
        else:
            curl = (skin | plate) * region(0.195, 0.005, 1.546, 0.19, 0.091, 0.235)
            crease = (skin | plate) * region(0.174, 0.087, 1.541, 0.109, 0.08, 0.157)
            brow = (skin | plate | horn) * region(0.188, 0.283, 1.39, 0.247, 0.103, 0.215)
            nostril = (skin | plate | (layer == 4)) * region(
                0.128, 0.115, self.snout, 0.078, 0.077, 0.082
            )
            snarl[:, 1] += (0.054 * curl - 0.024 * brow + 0.019 * nostril) * (0.9 + dark * 0.18)
            snarl[:, 0] += np.sign(x) * (0.023 * curl - 0.022 * brow + 0.021 * nostril)
            snarl[:, 2] += (
                0.018 * brow
                + 0.022 * curl
                - 0.013 * nostril
                + 0.007 * crease * np.sin(148 * y + 16 * u)
            )
        blink = rest.copy()
        if not self.lower:
            cheek = (skin | plate) * region(0.28, 0.067, 1.4, 0.171, 0.064, 0.172)
            blink[:, 1] += 0.012 * cheek
        return self.warp(rest), self.warp(snarl), self.warp(blink), np.clip(c, 0, 1), uv
