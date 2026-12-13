"""Bake the repeatable, tileable flow field used by planetary cloud banks, shadows and dust."""

from pathlib import Path

import numpy as np
from PIL import Image


def bake(size=256):
    rng = np.random.default_rng(70933)
    y, x = np.mgrid[:size, :size]
    ky = np.fft.fftfreq(size)[:, None] * size
    kx = np.fft.rfftfreq(size)[None, :] * size

    def band(frequency, sideways=1.0):
        spectrum = np.fft.rfft2(rng.normal(size=(size, size)))
        power = kx**2 * sideways**2 + ky**2
        window = np.exp(-power / frequency**2) - np.exp(-power / (frequency * 0.36) ** 2)
        field = np.fft.irfft2(spectrum * window, s=(size, size), axes=(0, 1))
        return field / field.std()

    def advect(field, dx, dy):
        ax, ay = x + dx, y + dy
        ix, iy = np.floor(ax).astype(int), np.floor(ay).astype(int)
        fx, fy = ax - ix, ay - iy

        def sample(sx, sy):
            return field[(iy + sy) % size, (ix + sx) % size]

        return (sample(0, 0) * (1 - fx) + sample(1, 0) * fx) * (1 - fy) + (
            sample(0, 1) * (1 - fx) + sample(1, 1) * fx
        ) * fy

    sweep = band(3)
    turn = band(4)
    cells = advect(band(5), 7 * sweep, 8 * turn)
    detail = advect(band(12) + 0.45 * band(27) + 0.18 * band(51), 5 * turn, 5 * sweep)
    streaks = advect(band(9, 2.4) + 0.43 * band(26, 2.2), 6 * sweep, 9 * cells)
    channels = (cells + 0.37 * detail, detail, streaks)
    pixels = np.stack([np.clip(0.5 + 0.185 * v / v.std(), 0, 1) for v in channels], axis=-1)
    return Image.fromarray(np.round(255 * pixels).astype(np.uint8))


def sea_slopes(size=256):
    """Bake directional wave energy and its two surface gradients into a tileable texture."""
    rng = np.random.default_rng(10027)
    ky = np.fft.fftfreq(size)[:, None] * size
    kx = np.fft.rfftfreq(size)[None, :] * size
    k = np.maximum(1, np.hypot(ky, kx))
    wind = (0.82 * kx + 0.57 * ky) / k
    swell = np.exp(-(((np.log(k / 3.8)) / 0.64) ** 2)) * (0.27 + wind**4)
    chop = np.exp(-(((np.log(k / 13.0)) / 0.66) ** 2)) * (0.17 + wind**6) * 0.11
    spectrum = np.fft.rfft2(rng.normal(size=(size, size))) * (swell + chop)
    spectrum[0, 0] = 0

    def field(derivative):
        component = np.fft.irfft2(spectrum * derivative, s=(size, size), axes=(0, 1))
        return np.clip(0.5 + component / component.std() * 0.16, 0, 1)

    pixels = np.stack((field(1j * kx), field(1j * ky), field(1)), axis=-1)
    return Image.fromarray(np.rint(pixels * 255).astype(np.uint8))


if __name__ == "__main__":
    root = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources"
    bake().save(root / "WeatherFlow.png", optimize=True)
    sea_slopes().save(root / "WeatherSea.png", optimize=True)
