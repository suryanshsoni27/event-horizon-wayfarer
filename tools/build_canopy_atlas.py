"""Compose the in-game canopy atlas from the CC0 Fern 02 and Shrub 02 foliage scans."""

import argparse
import io
import json
import math
import tempfile
import urllib.request
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageEnhance

ROOT = Path(__file__).resolve().parents[1]
TILE = 512


def fetch(url):
    request = urllib.request.Request(url, headers={"User-Agent": "Wayfarer foliage art"})
    with urllib.request.urlopen(request, timeout=30) as source:
        return source.read()


def foliage(directory, name):
    color = directory / (name + "-color.jpg")
    alpha = directory / (name + "-alpha.png")
    if not (color.exists() and alpha.exists()):
        files = json.loads(fetch("https://api.polyhaven.com/files/" + name))
        color.write_bytes(fetch(files["Diffuse"]["1k"]["jpg"]["url"]))
        alpha.write_bytes(fetch(files["Alpha"]["1k"]["png"]["url"]))
    rgb = Image.open(color).convert("RGBA")
    # The original opacity maps are linear 16-bit data.
    rgb.putalpha(
        Image.fromarray((np.asarray(Image.open(alpha), dtype=float) / 257).astype("uint8"))
    )
    return rgb


def place_sprig(tile, source, anchor, size, angle, tint):
    sprite = source.resize(size, Image.Resampling.LANCZOS)
    rgb = ImageEnhance.Color(sprite.convert("RGB")).enhance(0.84)
    rgb = ImageEnhance.Brightness(rgb).enhance(tint)
    sprite = rgb.convert("RGBA")
    sprite.putalpha(source.getchannel("A").resize(size, Image.Resampling.LANCZOS))
    # Rotating about the base keeps every photographic cutout attached to the branch.
    square = Image.new("RGBA", (size[1] * 2 + 16, size[1] * 2 + 16))
    c = square.width // 2
    square.alpha_composite(sprite, (c - size[0] // 2, c - size[1]))
    square = square.rotate(angle, Image.Resampling.BICUBIC)
    tile.alpha_composite(square, (int(anchor[0] - c), int(anchor[1] - c)))


def compose(directory):
    fern = foliage(directory, "fern_02")
    shrub = foliage(directory, "shrub_02")
    fern_sprigs = [
        fern.crop(box) for box in [(88, 112, 244, 973), (318, 23, 469, 784), (728, 110, 860, 919)]
    ]
    shrub_leaves = [
        shrub.crop(box)
        for box in [(530, 324, 697, 922), (841, 369, 967, 839), (684, 418, 815, 843)]
    ]
    atlas = Image.new("RGBA", (TILE * 2, TILE))
    for variant, sources in enumerate([fern_sprigs, shrub_leaves]):
        tile = Image.new("RGBA", (TILE, TILE))
        draw = ImageDraw.Draw(tile)
        for j in range(100):
            t = j / 100
            x = 252 + 21 * math.sin(t * 2.7)
            draw.line(
                [
                    (x, 499 - 475 * t),
                    (252 + 21 * math.sin((t + 0.011) * 2.7), 499 - 475 * (t + 0.011)),
                ],
                fill=(95, 97, 51, 255),
                width=max(1, round(5 * (1 - t))),
            )
        pairs = 6 if variant == 0 else 8
        for j in range(pairs):
            t = j / pairs
            base_y = 472 - t * 375
            spread = (53 if variant == 0 else 60) - t * 24
            span = round((234 if variant == 0 else 207) * (1 - 0.57 * t))
            for side in [-1, 1]:
                length = span + (7 * side if j % 2 else -5 * side)
                width = round(length * (0.30 if variant == 0 else 0.43))
                y = base_y - 12 * (side + 1)
                anchor = (252 + 21 * math.sin((499 - y) / 475 * 2.7), y)
                place_sprig(
                    tile,
                    sources[(j + side) % len(sources)],
                    anchor,
                    (width, length),
                    side * (spread + (j % 3) * 3),
                    0.96 + (j % 3) * 0.11,
                )
        place_sprig(tile, sources[0], (262, 125), (32, 111), -5, 1.10)
        atlas.alpha_composite(tile, (variant * TILE, 0))
    return atlas


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--source", type=Path, help="Optional directory for caching the original scans"
    )
    parser.add_argument(
        "--output", type=Path, default=ROOT / "UnityProject/Assets/Resources/CanopySprigs.png"
    )
    args = parser.parse_args()
    with tempfile.TemporaryDirectory() as scratch:
        directory = args.source or Path(scratch)
        directory.mkdir(parents=True, exist_ok=True)
        compose(directory).save(args.output, optimize=True)


if __name__ == "__main__":
    main()
