"""Bake the coastal watershed's rock exposure and normal detail against the actual native Pelagos height field."""

from pathlib import Path
import os
import subprocess
import tempfile

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[1]
TARGET = ROOT / "UnityProject/Assets/Resources/Surfaces/dawnport_headland.png"
SIZE = 768
EAST = (-550.0, 1500.0)
NORTH = (-900.0, 900.0)


def terrain(east, north):
    # Reuse the shipping C++ height function. This also keeps a future authoring run consistent
    # with changed native terrain seeds, interpolation and orbital scale.
    unit = lambda v: v / np.linalg.norm(v)
    up = unit(np.array([-0.030, 1, -0.014]))
    heading = np.array([1, 0, 0.8])
    forward = unit(heading - up * np.dot(up, heading))
    right = np.cross(up, forward)
    points = 6000 * up + east[..., None] * right + north[..., None] * forward
    driver = r"""
#include <cmath>
#include <cstdint>
#include <cstdio>
#include "planet_physics.inc"
int main() {
    Planet pelagos{0, 0, 0, 0, 6000, 780, 1004};
    double p[3]; float h;
    while (std::fread(p, sizeof(double), 3, stdin) == 3) {
        h = static_cast<float>(terrain(pelagos, p[0], p[1], p[2]));
        if (std::fwrite(&h, sizeof(float), 1, stdout) != 1) return 2;
    }
    return std::ferror(stdin) ? 3 : 0;
}
"""
    with tempfile.TemporaryDirectory() as folder:
        cpp = Path(folder) / "surface.cpp"
        sampler = Path(folder) / "surface"
        cpp.write_text(driver)
        subprocess.run(
            [
                os.environ.get("CXX", "c++"),
                "-std=c++17",
                "-O2",
                "-I",
                str(ROOT / "native"),
                str(cpp),
                "-o",
                str(sampler),
            ],
            check=True,
        )
        values = subprocess.run(
            [str(sampler)], input=points.astype("=f8").tobytes(), capture_output=True, check=True
        ).stdout
    return np.frombuffer(values, np.float32).reshape(east.shape)


def band(randomizer, n):
    grid = randomizer.random((n, n), dtype=np.float32)
    frame = Image.fromarray(grid).resize((SIZE, SIZE), Image.Resampling.BICUBIC)
    return 2 * np.asarray(frame) - 1


def smooth(lo, hi, value):
    t = np.clip((value - lo) / (hi - lo), 0, 1)
    return t * t * (3 - 2 * t)


def drainage(altitude, dx, dy):
    # Count the contributing surface cells above every point in the real watershed. Fracture
    # noise introduces small tributaries in open bowls without altering the in-game surface.
    h, w = altitude.shape
    nearest = np.arange(h * w).reshape(h, w)
    ids = nearest.copy()
    drop = np.zeros_like(altitude)
    for row, col in ((-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (1, 1), (-1, 1), (1, -1)):
        below = np.roll(altitude, (row, col), axis=(0, 1))
        slope = (altitude - below) / np.hypot(row * dy, col * dx)
        wins = slope > drop
        if row > 0:
            wins[:row, :] = False
        if row < 0:
            wins[row:, :] = False
        if col > 0:
            wins[:, :col] = False
        if col < 0:
            wins[:, col:] = False
        nearest[wins] = np.roll(ids, (row, col), axis=(0, 1))[wins]
        drop[wins] = slope[wins]
    flow = np.ones(h * w, dtype=np.float32)
    outlet = nearest.ravel()
    for i in np.argsort(altitude, axis=None)[::-1]:
        if outlet[i] != i:
            flow[outlet[i]] += flow[i]
    return np.log1p(flow.reshape(h, w))


def main():
    rng = np.random.default_rng(41173)
    x, y = np.meshgrid(np.linspace(*EAST, SIZE), np.linspace(*NORTH, SIZE))
    dx = (EAST[1] - EAST[0]) / (SIZE - 1)
    dy = (NORTH[1] - NORTH[0]) / (SIZE - 1)
    elevation = ndimage.gaussian_filter(terrain(x, y), 1.65)
    macro, medium, fine = (band(rng, k) for k in (14, 47, 143))
    ny, nx = np.gradient(elevation, dy, dx)
    grade = np.hypot(nx, ny)
    water = drainage(elevation + medium * 3.3 + fine * 0.76, dx, dy)
    flood = smooth(2.6, 7.5, water)
    channel = np.clip(
        ndimage.gaussian_filter(flood, 1.4) * 1.55 + ndimage.gaussian_filter(flood, 4.8) * 0.69,
        0,
        1,
    )
    phase = elevation * 0.078 + x * 0.013 - y * 0.022 + macro * 2.4 + medium * 0.93 + fine * 0.19
    seam = smooth(0.03, 0.72, np.sin(phase) + 0.29 * np.sin(phase * 2.17))
    shoulder = (elevation - ndimage.gaussian_filter(elevation, 7.5)) * 0.27
    rock = np.clip(
        0.29
        + 0.34 * seam
        + smooth(0.09, 0.64, grade) * 0.40
        + medium * 0.26
        + fine * 0.12
        + shoulder * 0.10
        - channel * 0.68,
        0,
        1,
    )
    pocket = np.clip(channel * 0.78 + 0.13 + 0.13 * macro + 0.10 * medium - seam * 0.13, 0, 1)
    relief = 2.75 * seam * (0.32 + 0.68 * rock) - 4.8 * channel + medium * 2.9 + fine * 0.74
    gz, gx = np.gradient(ndimage.gaussian_filter(relief, 0.62), dy, dx)
    rgba = np.stack(
        [rock, pocket, 0.5 + 0.5 * np.tanh(1.8 * gx), 0.5 + 0.5 * np.tanh(1.8 * gz)], axis=-1
    )
    packed = np.uint8(np.round(np.clip(rgba, 0, 1) * 255))
    Image.fromarray(packed[::-1]).save(TARGET, optimize=True)


if __name__ == "__main__":
    main()
