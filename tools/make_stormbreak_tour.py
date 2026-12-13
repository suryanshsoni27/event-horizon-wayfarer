"""Edit a packaged player's 24 fps Stormbreak capture into a narrated-by-caption gameplay tour.

Capture with --voyager-qa --stormbreak-qa --stormbreak-film and BH_EVIDENCE set.
The edit follows the telemetry for the recorded pilot. Every picture and optional
audio interval comes from that run, at its original playback speed.
"""

import argparse
from array import array
import csv
from dataclasses import dataclass
import math
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import wave

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
FONTS = ROOT / "UnityProject/Assets/Resources/WayfarerUI"
FPS = 24


@dataclass(frozen=True)
class Frame:
    number: int
    leg: str
    gate: int
    link: float
    escort: float
    storm: float
    integrity: float


@dataclass
class Shot:
    frames: list
    label: str
    cue: str


def read_frames(folder):
    frames = []
    with (folder / "index.csv").open(encoding="utf-8-sig", newline="") as stream:
        for row in csv.DictReader(stream):
            number = int(row["frame"])
            if number != len(frames):
                raise ValueError(f"Non-contiguous frame index at {number}")
            values = [float(row[field]) for field in ("link", "escort", "storm", "integrity")]
            if not all(math.isfinite(value) and 0 <= value <= 1 for value in values):
                raise ValueError(f"Invalid flight telemetry at frame {number}")
            frames.append(Frame(number, row["leg"].strip().lower(), int(row["gate"]), *values))
    if not frames:
        raise ValueError(f"No recorded frames in {folder}")
    return frames


def window(frames, focus, lead, length):
    start = max(0, min(focus - lead, len(frames) - length))
    return frames[start : start + length]


def edit(frames):
    def leg(name):
        rows = [row for row in frames if row.leg == name]
        if not rows:
            raise ValueError(f"The recording did not reach {name}")
        return rows

    corridor = leg("corridor")
    rendezvous = leg("rendezvous")
    escort = leg("escort")
    approach = leg("approach")
    # Keep the actual flight across a gate and the final approach intact.
    gate = next(
        (i for i, row in enumerate(corridor) if row.gate > corridor[0].gate), len(corridor) // 3
    )
    passage = window(corridor, gate, 47, 79)
    last_gate = [frame for frame in corridor if frame.number > passage[-1].number][-62:]
    # The flight director inserts the side-on hero camera during the transfer.
    # Keep the timeline chronological even if the same flight leg resumes later.
    hero = leg("hero")
    before_detail = [frame for frame in rendezvous if frame.number < hero[0].number]
    after_detail = [frame for frame in rendezvous if frame.number > hero[-1].number]
    acquisition = before_detail[-103:] if before_detail else []
    charge = after_detail[-48:]
    # Peak squalls vary with the pilot; split by actual convoy progress to keep shots separate.
    first = [frame for frame in escort if frame.escort < 0.53]
    second = [frame for frame in escort if frame.escort >= 0.53]
    if not first or not second:
        split = max(1, len(escort) // 2)
        first, second = escort[:split], escort[split:]

    def squall(rows, length):
        if not rows:
            return []
        peak = max(range(len(rows)), key=lambda i: rows[i].storm)
        return window(rows, peak, round(length * 0.57), length)

    shots = [
        Shot(leg("title")[-35:], "Stormbreak", "Pelagos"),
        Shot(leg("briefing")[-48:], "Six surveyors need a way home.", "Dawnport dispatch"),
        Shot(passage, "Fly the coastal approach.", "Dawnport corridor"),
        Shot(last_gate, "Clear the last approach beacon.", "Dawnport corridor"),
        Shot(acquisition, "Match the relief shuttle’s speed.", "Rendezvous"),
        Shot(hero[:48], "Lend Lantern 07 power to restart its shield.", "Power transfer"),
        # A short finishing link returns to the pilot camera. Keep its caption across the cut.
        Shot(charge, "Lend Lantern 07 power to restart its shield.", "Power transfer"),
        Shot(squall(first, 90), "Relay the approach signal through the squall.", "Convoy escort"),
        Shot(squall(second, 88), "Stay beside the shuttle as the front moves in.", "Convoy escort"),
        Shot(approach[-66:], "Guide the crew into Dawnport.", "Final approach"),
        Shot(leg("result")[:62], "Six surveyors home.", "Operation debrief"),
    ]
    return [shot for shot in shots if shot.frames]


def world_edit(frames):
    places = [
        ("harbor", "Meet the residents and visit Dawnport’s garage.", "Dawnport harbor"),
        ("temperate", "Coastal rain rolls in over Pelagos.", "Pelagos"),
        ("arid", "Dust follows the wind across Cinder.", "Cinder"),
        ("frozen", "Snow drifts across Nivalis.", "Nivalis"),
    ]
    result = []
    for index, (leg, title, location) in enumerate(places):
        rows = [frame for frame in frames if frame.leg == leg]
        if len(rows) != 48 or [row.number for row in rows] != list(
            range(index * 48, (index + 1) * 48)
        ):
            raise ValueError(f"Expected 48 contiguous real pictures of {location}")
        result.append(Shot(rows, title, location))
    if len(frames) != 192:
        raise ValueError("World recording contains unrecognized footage")
    return result


def audio_edit(source, destination, selected):
    """Cut sound on the same frame boundaries; short edge ramps avoid splice clicks."""
    if not source.exists():
        return False
    with wave.open(str(source), "rb") as incoming:
        rate = incoming.getframerate()
        channels = incoming.getnchannels()
        if incoming.getsampwidth() != 2 or incoming.getcomptype() != "NONE":
            raise ValueError("Expected PCM16 audio from the Unity film recorder")
        with wave.open(str(destination), "wb") as outgoing:
            outgoing.setparams(incoming.getparams())
            spans = []
            for row in selected:
                if spans and spans[-1][1] == row.number:
                    spans[-1][1] += 1
                else:
                    spans.append([row.number, row.number + 1])
            for start, end in spans:
                lo, hi = start * rate // FPS, end * rate // FPS
                if hi > incoming.getnframes():
                    raise ValueError("Recorded audio ends before the last selected picture")
                incoming.setpos(lo)
                samples = array("h")
                samples.frombytes(incoming.readframes(hi - lo))
                if sys.byteorder == "big":
                    samples.byteswap()
                fade = min(max(1, rate // 125), (hi - lo) // 2)
                for step in range(fade):
                    gain = (step + 0.5) / fade
                    for channel in range(channels):
                        i = step * channels + channel
                        j = (hi - lo - step - 1) * channels + channel
                        samples[i] = round(samples[i] * gain)
                        samples[j] = round(samples[j] * gain)
                if sys.byteorder == "big":
                    samples.byteswap()
                outgoing.writeframesraw(samples.tobytes())
    return True


def footer(shot, width, height):
    """Reserve a caption strip outside the original frame so no game HUD gets covered."""
    strip = Image.new("RGB", (width, height), "#0d1720")
    draw = ImageDraw.Draw(strip)
    size = width / 1600
    title = ImageFont.truetype(
        str(FONTS / "BarlowCondensed-SemiBold.ttf"), max(14, round(34 * size))
    )
    location = ImageFont.truetype(str(FONTS / "Barlow-Regular.ttf"), max(11, round(20 * size)))
    pad = round(width * 0.0275)
    line = max(2, round(3 * size))
    draw.rectangle((0, 0, width, line - 1), fill="#253a45")
    draw.rectangle((pad, height * 0.29, pad + line, height * 0.74), fill="#e2a463")
    draw.text((pad + 17 * size, height * 0.51), shot.label, anchor="lm", font=title, fill="#f6f1e9")
    draw.text(
        (width - pad, height * 0.51), shot.cue.upper(), anchor="rm", font=location, fill="#97cec7"
    )
    return strip


def compose_soundtrack(groups, stage, require_audio):
    cuts = []
    for index, (source, shots, sound) in enumerate(groups):
        cut = stage / f"sound-{index}.wav"
        pictures = [frame for shot in shots for frame in shot.frames]
        if not audio_edit(sound, cut, pictures):
            if require_audio:
                raise ValueError(f"Missing Unity game audio for {source}")
            return False
        cuts.append(cut)
    with wave.open(str(stage / "cut.wav"), "wb") as mix:
        format_key = None
        for cut in cuts:
            with wave.open(str(cut), "rb") as clip:
                key = (clip.getnchannels(), clip.getsampwidth(), clip.getframerate())
                if format_key is None:
                    mix.setparams(clip.getparams())
                    format_key = key
                if key != format_key:
                    raise ValueError("The two recordings use incompatible game audio formats")
                mix.writeframesraw(clip.readframes(clip.getnframes()))
    return True


def encode(folder, target, ffmpeg, audio=None, worlds=None, require_worlds=False):
    groups = [(folder, edit(read_frames(folder)), audio or folder / "game.wav")]
    world_folder = worlds or folder.parent / "stormbreak-world-film"
    if world_folder.is_dir():
        groups.append(
            (world_folder, world_edit(read_frames(world_folder)), world_folder / "game.wav")
        )
    elif worlds is not None or require_worlds:
        raise ValueError(f"World capture not found in {world_folder}")
    timeline = [(directory, shot) for directory, shots, _ in groups for shot in shots]
    pictures = [(directory, frame.number) for directory, shot in timeline for frame in shot.frames]
    if len(set(pictures)) != len(pictures):
        raise ValueError("Duplicate picture in the edit")

    def image_path(source, number):
        return source / f"frame-{number:06}.jpg"

    with Image.open(image_path(*pictures[0])) as first:
        width, height = first.size
    strip_height = max(24, round(width * 0.05))
    strip_height += (height + strip_height) % 2
    if width % 2:
        raise ValueError(f"Source width must be even for H.264, got {width}")
    target.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=target.parent, prefix=".stormbreak-") as staging:
        stage = Path(staging)
        has_audio = compose_soundtrack(groups, stage, require_worlds)
        args = [
            ffmpeg,
            "-hide_banner",
            "-loglevel",
            "error",
            "-nostdin",
            "-y",
            "-f",
            "rawvideo",
            "-pixel_format",
            "rgb24",
            "-video_size",
            f"{width}x{height + strip_height}",
            "-framerate",
            str(FPS),
            "-i",
            "pipe:0",
        ]
        if has_audio:
            args.extend(["-i", str(stage / "cut.wav"), "-c:a", "aac", "-b:a", "160k", "-ac", "2"])
        args.extend(
            [
                "-c:v",
                "libx264",
                "-preset",
                "fast",
                "-crf",
                "19",
                "-pix_fmt",
                "yuv420p",
                "-movflags",
                "+faststart",
                str(stage / "tour.mp4"),
            ]
        )
        canvas = Image.new("RGB", (width, height + strip_height))
        proc = subprocess.Popen(args, stdin=subprocess.PIPE)
        try:
            for directory, shot in timeline:
                canvas.paste(footer(shot, width, strip_height), (0, height))
                for frame in shot.frames:
                    with Image.open(image_path(directory, frame.number)) as picture:
                        if picture.size != (width, height):
                            raise ValueError(f"Capture size changed at frame {frame.number}")
                        canvas.paste(picture, (0, 0))
                    proc.stdin.write(canvas.tobytes())
            proc.stdin.close()
            if proc.wait() != 0:
                raise RuntimeError("The video encoder failed")
        finally:
            if proc.poll() is None:
                proc.kill()
                proc.wait()
        (stage / "tour.mp4").replace(target)
    print(
        f"{target}: {len(pictures)} real frames · {len(pictures) / FPS:.2f}s · "
        f"{width}×{height + strip_height} · {'Unity game audio' if has_audio else 'no audio track'}"
    )
    for directory, shot in timeline:
        print(
            f"  {directory.name}/{shot.frames[0].number:06}–{shot.frames[-1].number:06}  {shot.label}"
        )


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--input", type=Path, default=ROOT / "evidence/stormbreak-film")
    parser.add_argument("--output", type=Path, default=ROOT / "docs/media/stormbreak-tour.mp4")
    parser.add_argument("--audio", type=Path, help="Override the matching Unity PCM16 game.wav")
    parser.add_argument(
        "--worlds", type=Path, help="Override the sibling stormbreak-world-film capture"
    )
    parser.add_argument(
        "--require-worlds",
        action="store_true",
        help="Require all four 48-frame world vignettes and both genuine game audio tracks",
    )
    parser.add_argument("--ffmpeg", default=shutil.which("ffmpeg"))
    args = parser.parse_args()
    if not args.ffmpeg:
        parser.error("ffmpeg with libx264 is required")
    if args.audio and not args.audio.is_file():
        parser.error("The requested audio track was not found")
    encode(args.input, args.output, args.ffmpeg, args.audio, args.worlds, args.require_worlds)


if __name__ == "__main__":
    main()
