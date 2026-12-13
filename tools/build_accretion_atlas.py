"""Bake a seam-safe field of orbiting gas filaments for the two black-hole renderers."""

from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]


def field(u, v, nx, ny, seed):
    grid = np.random.default_rng(seed).uniform(-1, 1, (ny, nx))
    x, y = u * nx, v * ny
    ix, iy = np.floor(x).astype(int), np.floor(y).astype(int)
    fx, fy = x - ix, y - iy
    fx, fy = fx * fx * (3 - 2 * fx), fy * fy * (3 - 2 * fy)
    a, b = grid[iy % ny, ix % nx], grid[iy % ny, (ix + 1) % nx]
    c, d = grid[(iy + 1) % ny, ix % nx], grid[(iy + 1) % ny, (ix + 1) % nx]
    return (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy


def main():
    w, h = 1536, 512
    v, u = np.mgrid[0:h, 0:w]
    u, v = (u + 0.5) / w, (v + 0.5) / h
    eddies = field(u, v, 10, 9, 77)
    shear = u + 0.24 * v + 0.033 * eddies
    folds = v + 0.048 * field(shear, v, 15, 12, 13) + 0.015 * field(u, v, 29, 16, 729)
    broad = field(shear, folds, 23, 34, 273)
    knots = field(shear, folds, 54, 82, 829)
    fiber = field(shear + 0.012 * knots, folds, 47, 195, 1903)
    wisps = 1 - np.minimum(1, np.abs(fiber + 0.24 * knots) * 2.7)
    fine = field(shear, folds, 135, 220, 92)
    density = 0.49 + 0.26 * broad + 0.18 * knots + 0.11 * fiber + 0.08 * eddies
    heat = 0.20 + 0.51 * wisps**2 + 0.21 * np.maximum(knots, 0) + 0.12 * fine
    flux = 0.5 + 0.36 * eddies + 0.15 * broad
    rgb = np.stack((density, heat, flux), axis=-1)
    result = Image.fromarray(np.uint8(np.clip(rgb, 0, 1) * 255 + 0.5))
    result.save(ROOT / "UnityProject/Assets/Resources/AccretionFlow.png", optimize=True)


if __name__ == "__main__":
    main()
