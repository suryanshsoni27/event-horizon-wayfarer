"""Interleave the six live arena captures. No titles, synthetic imagery or soundtrack."""

import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile
import wave

FPS = 24
SHOT = 144
NAMES = [
    "Thorn Matriarch",
    "Briarwing",
    "Sunbreaker",
    "Caldera Rex",
    "Glacier Titan",
    "Veilfrost",
]


def check_source(folder, expected, checks):
    log = (folder / "player.log").read_text(errors="replace")
    if re.search(r"Exception:|Shader error|Assertion failed", log):
        raise ValueError(f"Inspect {folder}/player.log")
    results = json.loads((folder / checks).read_text())
    if not results or not all(v is True for v in results.values()):
        raise ValueError("Incomplete player checks")
    if f"ATLAS_FINISHED frames={expected} valid=True" not in log:
        raise ValueError(f"Incomplete session in {folder}")
    frames = folder / "frames"
    images = sorted(frames.glob("*.jpg"))
    if [f.name for f in images] != [f"{i:06d}.jpg" for i in range(expected)]:
        raise ValueError("Missing or extra frame")
    with wave.open(str(frames / "game.wav"), "rb") as f:
        if f.getnframes() != expected * f.getframerate() // FPS:
            raise ValueError("Sound length differs from picture length")
        return images, f.getparams()[:3]


def assemble(source, dest, scratch):
    # Earth is a six-second capture starting at frame 207 of each round.
    # Skip the first twelve frames of each flight to include the whole dive.
    earth, fmt = check_source(source / "earth", 432, "rift-checks.json")
    air, air_fmt = check_source(source / "air", 828, "realm-checks.json")
    if air_fmt != fmt:
        raise ValueError("Different audio formats")
    timing = [";FFMETADATA1", "title=Wayfarer / Six hunts"]
    samples = fmt[2] * SHOT // FPS
    with wave.open(str(scratch / "fx.wav"), "wb") as mix:
        mix.setparams((*fmt, 0, "NONE", "not compressed"))
        for i, name in enumerate(NAMES):
            start = i // 2 * (276 if i % 2 else SHOT) + (12 if i % 2 else 0)
            take = air if i % 2 else earth
            for j, frame in enumerate(take[start : start + SHOT]):
                os.symlink(frame.resolve(), scratch / f"{i*SHOT+j:06d}.jpg")
            with wave.open(str(take[start].parent / "game.wav"), "rb") as audio:
                audio.setpos(start * fmt[2] // FPS)
                mix.writeframes(audio.readframes(samples))
            timing.extend(
                [
                    "[CHAPTER]",
                    f"TIMEBASE=1/{FPS}",
                    f"START={i*SHOT}",
                    f"END={(i+1)*SHOT}",
                    f"title={name}",
                ]
            )
    (scratch / "timeline.txt").write_text("\n".join(timing) + "\n")
    common = ["ffmpeg", "-nostdin", "-v", "error", "-xerror"]
    target = scratch / "reel.mp4"
    subprocess.run(
        common
        + [
            "-framerate",
            "24",
            "-i",
            str(scratch / "%06d.jpg"),
            "-i",
            str(scratch / "fx.wav"),
            "-i",
            str(scratch / "timeline.txt"),
            "-map",
            "0:v",
            "-map",
            "1:a",
            "-map_metadata",
            "2",
            "-map_chapters",
            "2",
            "-c:v",
            "libx264",
            "-threads",
            "5",
            "-crf",
            "17",
            "-pix_fmt",
            "yuv420p",
            "-preset",
            "fast",
            "-movflags",
            "+faststart",
            "-c:a",
            "aac",
            "-b:a",
            "192k",
            "-af",
            "highpass=f=28,volume=9dB,alimiter=level=false:limit=0.84:latency=true,afade=t=out:st=35.75:d=0.25",
            str(target),
        ],
        check=True,
    )
    data = json.loads(
        subprocess.check_output(
            [
                "ffprobe",
                "-v",
                "error",
                "-show_entries",
                "stream=width,height,nb_frames:chapter_tags=title",
                "-of",
                "json",
                str(target),
            ]
        )
    )
    v = data["streams"][0]
    if (v["width"], v["height"], int(v["nb_frames"])) != (1920, 1080, SHOT * 6):
        raise ValueError("Bad frame size or count")
    if [c["tags"]["title"] for c in data["chapters"]] != NAMES:
        raise ValueError("Unexpected chapter order")
    subprocess.run(common + ["-i", str(target), "-f", "null", "-"], check=True)
    target.replace(dest)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("dest", type=Path)
    args = parser.parse_args()
    args.dest.parent.mkdir(exist_ok=True, parents=True)
    if args.dest.exists():
        raise FileExistsError(args.dest)
    with tempfile.TemporaryDirectory(dir=args.dest.parent) as d:
        assemble(args.source, args.dest, Path(d))
