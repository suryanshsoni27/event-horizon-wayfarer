"""Stack two checked 24 Hz Mac gameplay captures. Frames are neither interpolated nor retimed."""

import argparse
import json
import os
from pathlib import Path
import subprocess
import tempfile

from PIL import Image, ImageDraw, ImageFont

from cut_hunts import FPS, NAMES, check_source

DURATION = 4 * FPS
MOVES = ("Crown Rake", "Wing Shear", "Ram Run", "Cinder Fan", "Twin Fall", "Sky Drop")
DEFAULT_FONT = "/System/Library/Fonts/Supplemental/Arial Bold.ttf"


def labels(path, j, font):
    # All type lives in the gutters, outside both unchanged gameplay views.
    background = Image.new("RGB", (1080, 1440), "#0b1320")
    draw = ImageDraw.Draw(background)
    primary = "#ebf3f4"
    active = "#70edd6"
    faint = "#a2b4c4"

    def title(x, y, tag, pixels, color, right=False):
        draw.text(
            (x, y),
            tag,
            fill=color,
            font=ImageFont.truetype(str(font), pixels),
            anchor="rm" if right else "lm",
        )

    title(34, 44, NAMES[j], 46, primary)
    title(1046, 44, MOVES[j].upper(), 27, active, True)
    for y, label, value, color in [(104, "BEFORE", "0.32", faint), (772, "AFTER", "0.33", active)]:
        draw.rectangle((34, y - 10, 41, y + 10), color)
        title(56, y, label, 23, color)
        title(1046, y, "WAYFARER   /   " + value, 23, color, True)
    for k in range(6):
        draw.rectangle(
            (34 + 170 * k, 1422, 193 + 170 * k, 1427), fill=active if j == k else "#2c4150"
        )
    background.save(path)


def produce(old, new, dest, font):
    ffmpeg = ["ffmpeg", "-nostdin", "-v", "error", "-xerror"]
    source = []
    for tree in [old, new]:
        ground, _ = check_source(tree / "earth", 432, "rift-checks.json")
        drakes, _ = check_source(tree / "air", 828, "realm-checks.json")
        source.append([ground, drakes])
    dest.parent.mkdir(parents=True, exist_ok=True)
    if dest.exists():
        raise FileExistsError(dest)
    with tempfile.TemporaryDirectory(dir=dest.parent) as tmp:
        tmp = Path(tmp)
        for j in range(len(NAMES)):
            labels(tmp / f"slate{j}.png", j, font)
            # Ground is keyed to the first committed windup, dragons to spawn.
            k = j // 2
            first = k * 276 + 66 if j % 2 else k * 144
            for version in range(2):
                frames = source[version][j % 2][first : first + DURATION]
                for i, file in enumerate(frames):
                    os.symlink(file.resolve(), tmp / f"v{version}-{j*DURATION+i:04d}.jpg")
        # The two game streams remain in sync even on the chapter boundaries.
        args = ffmpeg + ["-framerate", "1/4", "-i", str(tmp / "slate%d.png")]
        for version in range(2):
            args += [
                "-threads",
                "2",
                "-framerate",
                str(FPS),
                "-i",
                str(tmp / f"v{version}-%04d.jpg"),
            ]
        target = tmp / "compare.mp4"
        subprocess.run(
            args
            + [
                "-filter_complex_threads",
                "4",
                "-filter_complex",
                "[0:v]fps=24,format=yuv420p[base];"
                "[1:v]scale=1080:608:flags=lanczos,setsar=1[old];"
                "[2:v]scale=1080:608:flags=lanczos,setsar=1[new];"
                "[base][old]overlay=0:136:shortest=1[before];"
                "[before][new]overlay=0:800:shortest=1[out]",
                "-map",
                "[out]",
                "-an",
                "-pix_fmt",
                "yuv420p",
                "-c:v",
                "libx264",
                "-threads",
                "5",
                "-crf",
                "19",
                "-preset",
                "fast",
                "-movflags",
                "+faststart",
                str(target),
            ],
            check=True,
        )
        info = json.loads(
            subprocess.check_output(
                ["ffprobe", "-v", "error", "-of", "json", "-show_streams", str(target)]
            )
        )
        video = info["streams"][0]
        if len(info["streams"]) != 1 or (
            video["width"],
            video["height"],
            int(video["nb_frames"]),
        ) != (1080, 1440, DURATION * 6):
            raise ValueError("Incorrect stream or frame count")
        subprocess.run(ffmpeg + ["-i", str(target), "-f", "null", "-"], check=True)
        target.replace(dest)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    parser.add_argument("dest", type=Path)
    parser.add_argument("--font", type=Path, default=DEFAULT_FONT)
    args = parser.parse_args()
    produce(args.before, args.after, args.dest, args.font)
