"""Proportions and anatomical landmarks in rib coordinates, +Y up and +Z forward."""

from dataclasses import dataclass
import numpy as np
from scipy.spatial.transform import Rotation
from portrait import normalize


@dataclass(frozen=True)
class Design:
    name: str
    # Each limb pair has its own socket, target width, reach and elbow plane.
    # Socket x,y,z, ankle x,z, upper length, lower length, pole z, radius, toes.
    limbs: tuple
    # Breast width, breast depth, belly height, hip width, rump height, back arch.
    build: tuple
    # Hide, ridge, horn, internal light. Values are linear.
    tones: tuple
    # Twist of spine, lift of breast, spread of shoulder, pelvic counter rotation.
    action: tuple


DESIGNS = {
    "0": Design(
        "Moss Stalker",
        (
            (0.47, 0.005, 0.57, 0.94, 0.89, 0.65, 0.81, -0.47, 0.154, 3),
            (0.455, 0.047, -0.64, 0.927, -0.89, 0.78, 0.744, 0.77, 0.182, 3),
        ),
        (0.525, 0.463, 0.016, 0.54, 0.122, 0.096),
        ("162914", "476321", "bdad53", "d3ff53"),
        (22, 0.091, 31, -14),
    ),
    "1": Design(
        "Sporeback",
        (
            (0.49, -0.04, 0.61, 0.94, 0.92, 0.635, 0.802, -0.12, 0.157, 3),
            (0.59, -0.007, -0.076, 1.24, -0.028, 0.706, 0.763, -0.16, 0.144, 2),
            (0.56, 0.024, -0.71, 1.11, -0.98, 0.81, 0.75, 0.28, 0.162, 2),
        ),
        (0.6, 0.504, 0.086, 0.726, 0.208, 0.293),
        ("18221b", "893621", "c5892e", "ff9731"),
        (9, 0.158, 38, 8),
    ),
    "2": Design(
        "Thorn Matriarch",
        (
            (0.6, 0.064, 0.581, 1.464, 1.036, 0.904, 0.97, -0.52, 0.229, 3),
            (0.56, -0.02, -0.06, 1.221, -0.005, 0.747, 0.804, -0.033, 0.175, 2),
            (0.524, 0.046, -0.812, 1.104, -1.091, 0.73, 0.87, 0.432, 0.196, 2),
        ),
        (0.731, 0.595, 0.09, 0.618, 0.199, 0.205),
        ("10291e", "315527", "a09c53", "fe294a"),
        (29, 0.102, 43, -18),
    ),
    "3": Design(
        "Dune Scorpion",
        (
            (0.522, -0.143, 0.607, 1.331, 1.081, 0.745, 0.746, -0.37, 0.122, 2),
            (0.596, -0.165, 0.256, 1.45, 0.406, 0.716, 0.773, -0.09, 0.117, 2),
            (0.623, -0.132, -0.226, 1.431, -0.389, 0.75, 0.739, 0.1, 0.123, 2),
            (0.509, -0.087, -0.641, 1.219, -1.159, 0.787, 0.726, 0.53, 0.145, 2),
        ),
        (0.66, 0.324, -0.117, 0.568, -0.011, 0.094),
        ("32160d", "622919", "be6e27", "ff7421"),
        (-11, -0.066, 20, 23),
    ),
    "4": Design(
        "Glassback",
        (
            (0.56, -0.081, 0.592, 1.203, 0.856, 0.718, 0.698, -0.37, 0.177, 3),
            (0.643, -0.039, -0.06, 1.225, -0.027, 0.701, 0.788, 0.07, 0.156, 2),
            (0.546, 0.008, -0.688, 1.21, -1.041, 0.765, 0.764, 0.26, 0.177, 2),
        ),
        (0.712, 0.418, 0.043, 0.731, 0.097, 0.163),
        ("261319", "454043", "ae8757", "44ffdc"),
        (-17, 0.12, 37, -13),
    ),
    "5": Design(
        "Sunbreaker",
        (
            (0.711, -0.066, 0.68, 1.434, 1.104, 0.665, 0.86, -0.26, 0.303, 2),
            (0.781, -0.124, -0.055, 1.492, -0.011, 0.686, 0.707, 0.097, 0.224, 2),
            (0.635, -0.038, -0.825, 1.293, -1.111, 0.772, 0.731, 0.34, 0.24, 2),
        ),
        (0.967, 0.553, -0.051, 0.789, 0.021, 0.083),
        ("462019", "933716", "f59c32", "ff4b08"),
        (-13, -0.173, 23, 12),
    ),
    "6": Design(
        "Rime Maw",
        (
            (0.503, 0.031, 0.632, 1.065, 0.94, 0.762, 0.832, -0.83, 0.219, 4),
            (0.499, 0.101, -0.671, 0.926, -0.945, 0.86, 0.755, 0.89, 0.197, 4),
        ),
        (0.589, 0.551, 0.058, 0.511, 0.198, 0.144),
        ("173349", "58818e", "c5dae3", "47e5ff"),
        (19, 0.148, 22, -17),
    ),
    "7": Design(
        "Rimecaller",
        (
            (0.442, 0.142, 0.535, 0.972, 0.916, 0.797, 0.884, -0.62, 0.169, 3),
            (0.477, 0.116, -0.624, 1.118, -0.931, 0.882, 0.765, 0.81, 0.175, 3),
        ),
        (0.513, 0.544, 0.098, 0.579, 0.153, 0.263),
        ("121a39", "393f8a", "759fc9", "71d5ff"),
        (12, 0.177, 47, -14),
    ),
    "8": Design(
        "Glacier Titan",
        (
            (0.677, 0.186, 0.623, 1.376, 1.135, 0.846, 0.946, -0.628, 0.365, 4),
            (0.543, 0.037, -0.764, 1.01, -0.98, 0.845, 0.768, 0.86, 0.271, 4),
        ),
        (0.913, 0.793, 0.095, 0.679, 0.071, 0.266),
        ("0e233e", "426487", "c4def0", "50ccff"),
        (8, 0.218, 28, -6),
    ),
    "2d": Design(
        "Briarwing",
        (
            (0.436, 0.039, 0.632, 0.911, 0.969, 0.719, 0.88, -0.963, 0.143, 3),
            (0.445, 0.061, -0.79, 0.94, -0.992, 0.841, 0.771, 1.159, 0.193, 3),
        ),
        (0.503, 0.481, 0.079, 0.455, 0.132, 0.177),
        ("062521", "0e6257", "96db76", "fe1856"),
        (26, 0.095, 38, -24),
    ),
    "5d": Design(
        "Caldera Rex",
        (
            (0.62, 0.071, 0.68, 1.183, 1.056, 0.821, 0.876, -0.762, 0.251, 3),
            (0.542, -0.03, -0.752, 1.077, -0.905, 0.789, 0.732, 0.96, 0.209, 3),
        ),
        (0.784, 0.592, 0.015, 0.584, 0.012, 0.138),
        ("1e0f11", "542213", "ba562b", "ff550d"),
        (-21, 0.154, 32, 18),
    ),
    "8d": Design(
        "Veilfrost",
        (
            (0.401, 0.122, 0.577, 0.935, 0.936, 0.763, 0.911, -1.141, 0.154, 3),
            (0.385, 0.124, -0.764, 0.854, -1.167, 0.916, 0.74, 1.236, 0.161, 3),
        ),
        (0.462, 0.503, 0.128, 0.398, 0.18, 0.112),
        ("0a2244", "234d86", "93cfdc", "3ee3ff"),
        (18, 0.195, 21, -25),
    ),
}

MOVERS = ("Pelvis", "Mantle", "Sternum", "Scapula.L", "Scapula.R")
FRAMES = (1, 7, 14, 23, 29, 33, 38, 43, 48, 57, 65, 73, 81)
STRIKE_FRAME = 33


def color(hexcode):
    return np.array(tuple(bytes.fromhex(hexcode))) / 255.0


def chain(row, side):
    x, y, z, sx, sz, a, b, bend, r, toes = row
    h = np.array([side * x, y, z])
    foot = np.array([sx * side, -1.08, sz])
    axis = normalize(foot - h)
    pole = np.array([side, 0.15, bend])
    normal = normalize(pole - axis * np.dot(pole, axis))
    span = np.linalg.norm(foot - h)
    assert span < a + b - 0.02
    reach = (span**2 + a * a - b * b) / (2 * span)
    k = h + reach * axis + normal * np.sqrt(a * a - reach**2)
    d = foot + [0, 0.029, 0.12 if r > 0.19 else 0.086]
    return np.array([h, k, foot, d])


def axes(points):
    for j, p in enumerate(points):
        rotation = Rotation.identity()
        if j < 2:
            d = normalize(points[j + 1] - p)
            rotation = Rotation.from_quat(normalize(np.r_[np.cross([0, -1, 0], d), 1 - d[1]]))
        yield p, rotation


class Model:
    def __init__(self, key):
        self.key = key
        self.design = DESIGNS[key]
        self.idx = int(key[0])
        self.sky = key.endswith("d")
        self.region = self.idx // 3
        self.boss = self.idx % 3 == 2
        self.front, self.depth, self.cy, self.hip, self.rise, self.arch = self.design.build
        self.colors = np.array(list(map(color, self.design.tones)))
        self.chains = [chain(row, side) for row in self.design.limbs for side in [-1, 1]]
        self.pivots = [(np.zeros(3), Rotation.identity())]
        self.names = ["Ribs"]
        self.parents = [None]
        for i, c in enumerate(self.chains):
            self.pivots.extend(axes(c))
            side = "L" if i % 2 == 0 else "R"
            j = len(self.names)
            self.names.extend(
                f"{item} {1+i//2}.{side}" for item in ("Upper", "Lower", "Paw", "Digits")
            )
            self.parents.extend([0, j, j + 1, j + 2])
        self.mover = len(self.pivots)
        self.names.extend(MOVERS)
        self.parents.extend([0] * len(MOVERS))
        for center in (
            [0, self.rise, -0.656],
            [0, self.cy + 0.14, -0.212],
            [0, self.cy - 0.114, 0.403],
            self.chains[0][0],
            self.chains[1][0],
        ):
            self.pivots.append((np.array(center), Rotation.identity()))
        self.title = self.design.name
