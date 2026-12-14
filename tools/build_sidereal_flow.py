"""Bake three periodic scalar fields for angular nebula, cyclone and terrain sampling."""

import numpy as np
from PIL import Image

from build_accretion_atlas import ROOT, field


def main():
    size = 1024
    v, u = (np.mgrid[:size, :size] + 0.5) / size
    # Advect a periodic sheet through divergence-free eddies at five spatial scales.
    x, y = u.copy(), v.copy()
    for i, frequency in enumerate([5, 11, 23, 49, 107]):
        offset = 0.06 / frequency
        for _ in range(3):

            def sample(dx, dy):
                return field(x + dx, y + dy, frequency, frequency, 721 + i)

            vx = sample(0, offset) - sample(0, -offset)
            vy = sample(-offset, 0) - sample(offset, 0)
            x += vx / frequency * 0.51
            y += vy / frequency * 0.51
    density = sum(
        w * field(x, y, f, f, 110 + k)
        for k, (w, f) in enumerate(
            [(0.46, 8), (0.27, 17), (0.18, 41), (0.13, 87), (0.08, 180), (0.04, 362)]
        )
    )
    knots = field(x, y, 37, 23, 976)
    fibrils = np.exp(-np.abs(density + 0.22 * knots) * 18.0)
    derivative = (np.roll(density, 1, 1) - np.roll(density, -1, 1)) + (
        np.roll(density, 1, 0) - np.roll(density, -1, 0)
    ) * 0.65
    rgb = np.stack(
        (0.5 + 0.70 * density, 0.5 + 0.68 * derivative, 0.18 + 0.68 * fibrils + 0.18 * knots),
        axis=-1,
    )
    output = ROOT / "UnityProject/Assets/Resources/SiderealFlow.png"
    Image.fromarray(np.uint8(np.clip(rgb, 0, 1) * 255 + 0.5)).save(output)


if __name__ == "__main__":
    main()
