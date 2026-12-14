"""Edit a short 30 fps Sunward reel using only frames and effects from the Mac player."""

from argparse import ArgumentParser
from pathlib import Path
import re
import subprocess
from tempfile import TemporaryDirectory

from check_sunward import ROOT, inspect_run

FPS = 30
# Source mark, signed offset, available frames, output frames, gain in dB.
# Use flight events instead of wall time. The actual input step that finishes a
# leg can differ slightly between two runs even at a fixed recording rate.
CUTS = [
    ("suit", -149, 149, 95, 18),
    ("board-in", 0, 77, 51, 13),
    ("jet", -38, 55, 34, 17),
    ("arrival", -58, 58, 37, 15),
    ("ignition-in", -10, 247, 164, 11),
    ("pelagos-in", -1, 100, 72, 13),
    ("relay-in", 69, 96, 52, 13),
    ("relay", -86, 85, 45, 16),
    ("eva", -14, 71, 54, 12),
    ("pickup-in", 0, 48, 48, 12),
    ("umbra-in", 0, 109, 93, 13),
    ("transmit", -37, 119, 104, 12),
]


def edit(folder, target):
    marks = {
        name: int(frame)
        for frame, name in re.findall(
            r"(?m)^SUNWARD (\d+) ([\w-]+) leg=", (folder / "player.log").read_text()
        )
    }
    shots = folder / "takes"
    frames = []
    commands = []
    for n, (label, offset, length, count, db) in enumerate(CUTS):
        begin = marks[label] + offset
        if begin < 0 or begin + length > marks["outro"] or (frames and begin <= frames[-1]):
            raise ValueError(f"Invalid or overlapping cut at {label}. Check the flight log.")
        frames.extend(begin + (i * length + count // 2) // count for i in range(count))
        # Change sound duration with each shot, retaining the engine pitch. Tiny
        # ramps on both sides of every edit prevent sample discontinuities.
        duration = count / FPS
        fade = 0.24 if n == len(CUTS) - 1 else 0.028
        commands.append(
            f"[0:a]atrim=start={begin/FPS:.8f}:end={(begin+length)/FPS:.8f},asetpts=PTS-STARTPTS,"
            f"atempo={length/count:.8f},apad,atrim=duration={duration:.8f},"
            f"volume={db+1}dB,afade=t=in:d=0.016,afade=t=out:st={duration-fade:.8f}:d={fade}[a{n}]"
        )
    joins = "".join(f"[a{i}]" for i in range(len(CUTS)))
    commands.append(
        joins + f"concat=n={len(CUTS)}:v=0:a=1,alimiter=limit=0.86:level=false:latency=true[sound]"
    )
    if len(frames) >= 30 * FPS:
        raise ValueError("The short cut should stay under thirty seconds")
    target.parent.mkdir(parents=True, exist_ok=True)
    with TemporaryDirectory(dir=target.parent) as stage:
        wav = Path(stage) / "cut.wav"
        mp4 = Path(stage) / "cut.mp4"
        ff = ["ffmpeg", "-v", "error", "-xerror", "-nostdin"]
        subprocess.run(
            ff
            + [
                "-i",
                str(shots / "game.wav"),
                "-filter_complex",
                ";".join(commands),
                "-map",
                "[sound]",
                "-c:a",
                "pcm_s16le",
                str(wav),
            ],
            check=True,
        )
        enc = ff + [
            "-f",
            "image2pipe",
            "-framerate",
            str(FPS),
            "-vcodec",
            "mjpeg",
            "-i",
            "pipe:0",
            "-i",
            str(wav),
            "-vf",
            f"scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p,setsar=1,fade=t=out:s={len(frames)-9}:n=9",
            "-colorspace",
            "bt709",
            "-color_trc",
            "bt709",
            "-color_primaries",
            "bt709",
            "-c:v",
            "libx264",
            "-preset",
            "fast",
            "-crf",
            "17",
            "-maxrate",
            "3780k",
            "-bufsize",
            "5250k",
            "-threads",
            "6",
            "-c:a",
            "aac",
            "-b:a",
            "160k",
            "-movflags",
            "+faststart",
            "-metadata",
            "title=Wayfarer / Sunward",
            "-metadata",
            "comment=Gameplay on Mac with scripted gamepad inputs. Edited for time.",
            str(mp4),
        ]
        with subprocess.Popen(enc, stdin=subprocess.PIPE) as job:
            try:
                for i in frames:
                    job.stdin.write((shots / f"{i:05}.jpg").read_bytes())
            finally:
                job.stdin.close()
            if job.wait() != 0:
                raise RuntimeError("Could not encode the film")
        subprocess.run(ff + ["-i", str(mp4), "-f", "null", "-"], check=True)
        mp4.replace(target)
    print(
        f"{target}: {len(frames)} frames, {len(frames)/FPS:.2f} s, {target.stat().st_size/1e6:.1f} MB"
    )


if __name__ == "__main__":
    parser = ArgumentParser(description=__doc__)
    parser.add_argument("recording", type=Path)
    parser.add_argument("--output", type=Path, default=ROOT / "archive/Wayfarer-Sunward.mp4")
    args = parser.parse_args()
    inspect_run(args.recording, True)
    edit(args.recording, args.output)
