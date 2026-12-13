"""Cut the world's actual 24 fps picture and audio captures into the release tour."""

import argparse
from array import array
import csv
from pathlib import Path
import subprocess
import tempfile
import wave

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
FONT = ROOT / "UnityProject/Assets/Resources/WayfarerUI/BarlowCondensed-SemiBold.ttf"
# The start and end of the two-lap race retain their native HUD. Other cuts use
# the same real renderer and game sound with a selected camera and location caption.
CUT = [
    ("world", "umbra", 106, "UMBRA", "Black hole survey"),
    ("world", "spectrum", 77, "", ""),
    ("race", "grid", 58, "PELAGOS", "Dawnport starting grid"),
    ("race", "race", 92, "", ""),
    ("race", "side", 52, "COAST CUP", "South coast circuit"),
    ("race", "cockpit", 77, "", ""),
    ("race", "works", 52, "TIDEWORKS", "Pelagos"),
    ("race", "turn", 50, "", ""),
    ("race", "run-in", 60, "", ""),
    ("race", "finish", 30, "", ""),
    ("world", "harbor", 66, "DAWNPORT", "Harbour district"),
    ("world", "citizen", 84, "", ""),
    ("world", "cinder", 79, "CINDER", "Arid field station"),
    ("world", "nivalis", 79, "NIVALIS", "Frozen field station"),
    ("world", "launch", 112, "AURORA", "Survey launch"),
    ("world", "ascent", 66, "", ""),
]


def load(folder):
    with (folder / "shots.csv").open() as stream:
        rows = list(csv.DictReader(stream))
    with wave.open(str(folder / "game.wav"), "rb") as wav:
        channels = wav.getnchannels()
        rate = wav.getframerate()
        assert wav.getsampwidth() == 2 and channels > 0
        sound = array("h", wav.readframes(wav.getnframes()))
    return folder, rows, sound, channels, rate


def selection(rows, shot, limit):
    frames = [int(row["frame"]) for row in rows if row["shot"] == shot]
    if not frames:
        raise ValueError(f"Missing shot {shot}")
    count = min(limit, len(frames))
    start = (len(frames) - count) // 2
    if shot == "race":
        start = 0
    if shot == "run-in":
        start = len(frames) - count
    return frames[start : start + count]


def caption(im, label, description, offset, count):
    if not label:
        return im
    width, height = im.size
    scale = height / 1080
    fade = min(1, (offset + 1) / 6, (count - offset) / 6)
    box = Image.new("RGBA", im.size)
    draw = ImageDraw.Draw(box)
    x, y = int(width * 0.043), int(height * 0.815)
    big = ImageFont.truetype(str(FONT), int(43 * scale))
    small = ImageFont.truetype(str(FONT), int(25 * scale))
    line = max(draw.textlength(label, font=big), draw.textlength(description, font=small))
    pad = round(18 * scale)
    draw.rectangle(
        (x, y, x + int(line) + pad * 2, y + int(92 * scale)), fill=(8, 16, 22, int(190 * fade))
    )
    draw.rectangle(
        (x, y, x + max(2, int(4 * scale)), y + int(92 * scale)),
        fill=(245, 188, 82, int(250 * fade)),
    )
    draw.text((x + pad, y + int(3 * scale)), label, font=big, fill=(250, 247, 236, int(255 * fade)))
    draw.text(
        (x + pad, y + int(53 * scale)),
        description,
        font=small,
        fill=(216, 228, 227, int(255 * fade)),
    )
    return Image.alpha_composite(im.convert("RGBA"), box).convert("RGB")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--race", type=Path, required=True)
    parser.add_argument("--world", type=Path, required=True)
    parser.add_argument("--output", type=Path, default=ROOT / "docs/media/frontier-tour.mp4")
    args = parser.parse_args()
    assets = {"race": load(args.race), "world": load(args.world)}
    plans = []
    track = array("h")
    channels, rate = assets["race"][-2:]
    assert assets["world"][-2:] == (channels, rate)
    for which, shot, count, label, description in CUT:
        folder, rows, audio, _, _ = assets[which]
        frames = selection(rows, shot, count)
        assert frames == list(range(frames[0], frames[-1] + 1))
        lo = frames[0] * rate // 24
        sampleCount = (sum(len(x[1]) for x in plans) + len(frames)) * rate // 24 - (
            sum(len(x[1]) for x in plans) * rate // 24
        )
        clip = audio[lo * channels : (lo + sampleCount) * channels]
        fade = min(int(0.008 * rate), len(clip) // channels // 2)
        for i in range(fade):
            for c in range(channels):
                clip[i * channels + c] = round(clip[i * channels + c] * i / fade)
                j = len(clip) - (i + 1) * channels + c
                clip[j] = round(clip[j] * i / fade)
        track.extend(clip)
        plans.append((folder, frames, label, description))
    # Match the two quiet in-game mixes to a common playback level and leave headroom for AAC.
    peak = max(abs(min(track)), abs(max(track)))
    gain = min(4.0, 0.74 * 32767 / max(1, peak))
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory() as temp:
        sound = Path(temp) / "mix.wav"
        with wave.open(str(sound), "wb") as wav:
            wav.setnchannels(channels)
            wav.setsampwidth(2)
            wav.setframerate(rate)
            wav.writeframes(track.tobytes())
        first = plans[0][0] / f"frame-{plans[0][1][0]:05d}.jpg"
        with Image.open(first) as source:
            width, height = source.size
        cmd = [
            "ffmpeg",
            "-nostdin",
            "-hide_banner",
            "-loglevel",
            "error",
            "-y",
            "-f",
            "rawvideo",
            "-pix_fmt",
            "rgb24",
            "-s",
            f"{width}x{height}",
            "-r",
            "24",
            "-i",
            "-",
            "-i",
            str(sound),
            "-c:v",
            "libx264",
            "-preset",
            "medium",
            "-crf",
            "21.5",
            "-pix_fmt",
            "yuv420p",
            "-af",
            f"volume={gain:.6f}",
            "-c:a",
            "aac",
            "-b:a",
            "192k",
            "-movflags",
            "+faststart",
            "-shortest",
            str(args.output),
        ]
        with subprocess.Popen(cmd, stdin=subprocess.PIPE) as encoder:
            for folder, frames, label, description in plans:
                for offset, n in enumerate(frames):
                    with Image.open(folder / f"frame-{n:05d}.jpg") as frame:
                        rendered = caption(
                            frame.convert("RGB"), label, description, offset, len(frames)
                        )
                        encoder.stdin.write(rendered.tobytes())
            encoder.stdin.close()
            if encoder.wait():
                raise SystemExit("Video encoder failed")
    print(f"Encoded {sum(len(x[1]) for x in plans)/24:.1f}s of packaged gameplay.")


if __name__ == "__main__":
    main()
