"""Capture the 96 named Wayfarer planets and the Rift Trials or Dragon Realms in a Mac player.
All video and sound come from the Unity player. Creates chaptered H.264/AAC files.
"""

import argparse
import csv
import json
import os
import re
import subprocess
import tempfile
import wave
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
GAME = ROOT / "Build/Wayfarer 0.23.0/Event Horizon.app"
OUT = ROOT / "archive/Wayfarer-Rift"
TABLE = ROOT / "UnityProject/Assets/Resources/PlanetChronicles.json"
FPS = 24


def run_player(game, work, combat, start, realms=False):
    binary = game.resolve() / "Contents/MacOS/Event Horizon"
    work.mkdir(exist_ok=True, parents=True)
    if any(work.iterdir()):
        raise ValueError(f"Use an empty capture destination: {work}")
    active = (
        ["--realm-check", "--realm-film"]
        if realms
        else (
            ["--rift-check", "--rift-film"]
            if combat
            else [
                "--atlas-tour",
                "--planet-index",
                str(start),
                "--planet-count",
                "24",
                "--shot-frames",
                "72",
            ]
        )
    )
    args = [
        str(binary),
        "--voyager-qa",
        *active,
        "-screen-width",
        "1920" if realms else "1280",
        "-screen-height",
        "1080" if realms else "720",
        "-screen-fullscreen",
        "0",
        "-logFile",
        str(work / "player.log"),
    ]
    with (work / "console.log").open("wb") as out:
        subprocess.run(
            args,
            stdout=out,
            stderr=out,
            env={**os.environ, "BH_EVIDENCE": str(work)},
            timeout=1800,
            check=True,
        )


def inspect(work, combat, start, realms=False):
    log = (work / "player.log").read_text(errors="replace")
    if re.search("Exception:|Shader error|Assertion failed", log):
        raise ValueError(f"Inspect {work}/player.log for player errors")
    done = re.search(r"ATLAS_FINISHED frames=(\d+) valid=True", log)
    if not done:
        raise ValueError("No completed capture")
    total = int(done[1])
    frames = work / "frames"
    if total != len(list(frames.glob("*.jpg"))) or not all(
        (frames / f"{j:06}.jpg").exists() for j in range(total)
    ):
        raise ValueError("Missing or stale frames")
    with wave.open(str(frames / "game.wav"), "rb") as mix:
        if abs(total / FPS - mix.getnframes() / mix.getframerate()) > 0.09:
            raise ValueError("Picture and sound are out of sync")
    if realms:
        evidence = json.loads((work / "realm-checks.json").read_text())
        if not all(evidence.values()) or not all(evidence.get(f"clear_{n}") for n in range(1, 4)):
            raise ValueError("Dragon realm controller check failed")
        levels = re.findall(r"REALM_START (\d+) (.+) frame=(\d+)", log)
        if (
            [int(a) for a, _, _ in levels] != [1, 2, 3]
            or [int(c) for _, _, c in levels] != [0, 276, 552]
            or total != 828
        ):
            raise ValueError("Unexpected dragon reel intervals")
        dragons = ["Briarwing", "Caldera Rex", "Veilfrost"]
        marks = [
            (int(frame), f"{world.title()} / {dragons[int(which)-1]}")
            for which, world, frame in levels
        ]
    elif combat:
        if not all(json.loads((work / "rift-checks.json").read_text()).values()):
            raise ValueError("A gameplay check failed")
        marks = [(int(a), b) for a, b in re.findall(r"RIFT_MARK (\d+) (.+)", log)]
        if len(marks) != 4:
            raise ValueError("Incomplete trial list")
    else:
        worlds = json.loads(TABLE.read_text())["worlds"]
        with (work / "atlas.tsv").open() as source:
            rows = list(csv.DictReader(source, delimiter="\t"))
        if len(rows) != 24 or total != len(rows) * 144:
            raise ValueError("Incomplete volume")
        marks = []
        for offset, row in enumerate(rows):
            n = start + offset
            if (
                int(row["index"]) != n + 1
                or int(row["frame"]) != 144 * offset
                or row["planet"] != worlds[n]["name"].upper()
                or row["site"] != worlds[n]["place"]
            ):
                raise ValueError(f"Wrong world or station at {n}")
            marks.append((int(row["frame"]), f"{worlds[n]['name']} / {row['site']}"))
    return total, marks


def encode(work, out, combat, start, realms=False):
    total, marks = inspect(work, combat, start, realms)
    name = (
        "Dragon-Realms.mp4"
        if realms
        else (
            "05-Rift-Trials.mp4"
            if combat
            else f"{1+start//24:02}-Planet-Atlas-{start+1:02}-{start+24:02}.mp4"
        )
    )
    target = out / name
    out.mkdir(exist_ok=True, parents=True)
    txt = (
        ";FFMETADATA1\ntitle=Wayfarer / "
        + (
            "Dragon Realms"
            if realms
            else "Rift Trials" if combat else f"Planet atlas • {start+1} to {start+24}"
        )
        + "\n"
    )
    for i, (k, title) in enumerate(marks):
        end = marks[i + 1][0] if i + 1 < len(marks) else total
        txt += f"[CHAPTER]\nTIMEBASE=1/{FPS}\nSTART={k}\nEND={end}\ntitle={title}\n"
    timing = work / "chapters.txt"
    timing.write_text(txt)
    ff = ["ffmpeg", "-v", "error", "-nostdin", "-xerror"]
    with tempfile.TemporaryDirectory(dir=out) as scratch:
        movie = Path(scratch) / name
        subprocess.run(
            ff
            + [
                "-framerate",
                str(FPS),
                "-i",
                str(work / "frames/%06d.jpg"),
                "-i",
                str(work / "frames/game.wav"),
                "-f",
                "ffmetadata",
                "-i",
                str(timing),
                "-map",
                "0:v",
                "-map",
                "1:a",
                "-map_metadata",
                "2",
                "-map_chapters",
                "2",
                "-vf",
                f"scale=in_range=pc:out_range=tv:out_color_matrix=bt709,format=yuv420p,setsar=1,fade=t=out:s={total-10}:n=10",
                "-color_primaries",
                "bt709",
                "-color_trc",
                "bt709",
                "-colorspace",
                "bt709",
                "-c:v",
                "libx264",
                "-preset",
                "veryfast",
                "-threads",
                "6",
                "-crf",
                "17",
                "-maxrate",
                "14000k" if realms else "4300k" if combat else "3020k",
                "-bufsize",
                "19500k" if realms else "5600k",
                "-af",
                f"highpass=f=28,volume=10dB,alimiter=level=false:limit=0.84:latency=true,afade=t=out:st={total/FPS-.4}:d=0.4",
                "-c:a",
                "aac",
                "-b:a",
                "160k",
                "-movflags",
                "+faststart",
                str(movie),
            ],
            check=True,
        )
        info = json.loads(
            subprocess.check_output(
                [
                    "ffprobe",
                    "-v",
                    "error",
                    "-show_entries",
                    "format=size,duration:stream=codec_name,nb_frames,duration:chapter=start_time,end_time:chapter_tags=title",
                    "-of",
                    "json",
                    str(movie),
                ]
            )
        )
        if int(info["streams"][0]["nb_frames"]) != total or len(info["chapters"]) != len(marks):
            raise ValueError("Encoded picture count or chapter list changed")
        subprocess.run(ff + ["-i", str(movie), "-f", "null", "-"], check=True)
        movie.replace(target)
    (work / "media.json").write_text(json.dumps(info, indent=2) + "\n")
    print(f"{name} · {total} frames · {total/FPS:.1f} seconds · {len(marks)} chapters", flush=True)


if __name__ == "__main__":
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--game", type=Path, default=GAME)
    ap.add_argument("--out", type=Path, default=OUT)
    ap.add_argument("--work", type=Path, required=True)
    ap.add_argument("--volume", type=int, choices=range(1, 7), nargs="+", default=[1, 2, 3, 4, 5])
    ap.add_argument("--encode-only", action="store_true")
    args = ap.parse_args()
    for volume in args.volume:
        start = (volume - 1) * 24
        realms = volume == 6
        fight = volume == 5
        work = args.work.resolve() / ("reel" if realms else "battles" if fight else f"tour{start}")
        if not args.encode_only:
            run_player(args.game, work, fight, start, realms)
        encode(work, args.out, fight, start, realms)
