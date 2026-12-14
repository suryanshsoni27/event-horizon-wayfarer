"""Bake a periodic relief field for object-space scale mapping. RG slopes, B cavities, A pigment."""

from pathlib import Path
import numpy as np
from scipy.ndimage import map_coordinates
from scipy.spatial import cKDTree


def relief():
    n = 1024
    rng = np.random.default_rng(99472)
    y, x = np.indices((n, n)) / n

    def noise(k):
        return map_coordinates(rng.standard_normal((k, k)), [x * k, y * k], mode="grid-wrap")

    grain = noise(177) * 0.4 + noise(359) * 0.25 + noise(777) * 0.19
    px = x + noise(9) * 0.0026 + noise(51) * 0.00071 + grain * 0.00061
    py = y + noise(11) * 0.004 + noise(48) * 0.00091 + grain * 0.00055
    spots = np.indices((22, 19)).T.reshape(-1, 2).astype(float)
    spots[:, 0] += (spots[:, 1] % 2) * 0.5
    spots += rng.normal(size=spots.shape) * 0.117
    d, i = cKDTree((spots / (22, 19)) % 1, boxsize=1).query(np.stack([px, py], axis=2) % 1, k=2)
    bevel = np.clip((d[:, :, 1] - d[:, :, 0]) * 112, 0, 1)
    raised = rng.uniform(0.65, 1, len(spots))[i[:, :, 0]]
    cell = (0.64 + 0.36 * raised) * (1 - (1 - bevel) ** 2) * np.clip(1.3 - 17 * d[:, :, 0], 0.41, 1)
    height = cell + grain * 0.093 + 0.038 * noise(80)
    grain = 0.48 + 0.143 * noise(7) + 0.101 * noise(39) + 0.137 * grain
    grad = (
        lambda axis: 0.5 + (np.roll(height, 1, axis=axis) - np.roll(height, -1, axis=axis)) * 0.81
    )
    b = np.stack([grad(1), grad(0), cell * raised, grain], axis=2)
    return np.rint(np.clip(b, 0, 1) * 255).astype("u1").tobytes()


if __name__ == "__main__":
    out = Path(__file__).resolve().parents[2] / "UnityProject/Assets/Resources/Predators"
    out.mkdir(parents=True, exist_ok=True)
    (out / "relief.bytes").write_bytes(relief())
