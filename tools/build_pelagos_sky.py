"""Pack Poly Haven's CC0 Wasteland Clouds HDR sky into a sun-aligned daylight strip."""

import argparse
from pathlib import Path
import subprocess

import numpy as np
from PIL import Image


def bake(source, output):
    width, height = map(
        int,
        subprocess.check_output(
            [
                "ffprobe",
                "-v",
                "error",
                "-select_streams",
                "v:0",
                "-show_entries",
                "stream=width,height",
                "-of",
                "csv=p=0:s=x",
                str(source),
            ],
            text=True,
        )
        .strip()
        .split("x"),
    )
    pixels = subprocess.check_output(
        ["ffmpeg", "-v", "error", "-i", str(source), "-pix_fmt", "gbrpf32le", "-f", "rawvideo", "-"]
    )
    # Keep the upper hemisphere only. The game's spherical ocean, rocks and terrain
    # render the whole horizon. The strip contains no terrestrial scenery.
    channels = np.frombuffer(pixels, "<f4").reshape(3, height, width)
    rgb = channels[[2, 0, 1], : height // 2].transpose(1, 2, 0)
    luma = rgb[:, :, 0] * 0.2126 + rgb[:, :, 1] * 0.7152 + rgb[:, :, 2] * 0.0722
    _, sun_x = np.unravel_index(luma.argmax(), luma.shape)
    rgb = np.roll(rgb, width // 2 - sun_x, axis=1)
    exposed = np.maximum(rgb, 0) * (0.42 / np.median(luma))
    # The runtime adds the analytical sun disc. Preserve chromaticity in the
    # graded clouds without allowing the HDR sun pixels to bleach an entire mip.
    compressed = exposed / (0.72 + np.max(exposed, axis=2, keepdims=True))
    srgb = np.where(
        compressed < 0.0031308,
        compressed * 12.92,
        1.055 * np.maximum(compressed, 0) ** (1 / 2.4) - 0.055,
    )
    Image.fromarray(np.uint8(255 * np.clip(srgb, 0, 1))).save(
        output, quality=95, subsampling=0, optimize=True
    )


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("hdr", type=Path)
    parser.add_argument(
        "--output",
        type=Path,
        default=Path(__file__).resolve().parents[1]
        / "UnityProject/Assets/Resources/FirstLight/TideDawnSky.jpg",
    )
    args = parser.parse_args()
    bake(args.hdr, args.output)
