"""Check a fresh Apple Silicon player run of the Coast Cup or Frontier art pass."""

import argparse
import csv
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile
import wave

from PIL import Image, ImageStat

ROOT = Path(__file__).resolve().parents[1]
MODES = {
    "race": ("--voyager-qa", "--rally-qa"),
    "worlds": ("--voyager-qa", "--world-art-qa"),
    "world-film": ("--voyager-qa", "--world-art-qa", "--world-art-film"),
    "race-film": ("--voyager-qa", "--rally-film"),
    "benchmark": ("--voyager-benchmark", "--rally-benchmark"),
}
WORLD_SHOTS = {"spectrum", "umbra", "harbor", "citizen", "cinder", "nivalis", "launch", "ascent"}
RACE_SHOTS = {
    "grid",
    "race",
    "works",
    "side",
    "cockpit",
    "beacon",
    "turn",
    "run-in",
    "finish",
    "results",
}


def check_image(path, size):
    with Image.open(path) as shot:
        assert shot.size == size, path
        assert ImageStat.Stat(shot.convert("L").resize((96, 54))).stddev[0] > 6, path


def check_film(output, folder, names, size):
    film = output / folder
    with (film / "shots.csv").open() as source:
        rows = list(csv.DictReader(source))
    assert len(rows) == len(list(film.glob("frame-*.jpg")))
    assert [int(row["frame"]) for row in rows] == list(range(len(rows)))
    assert {row["shot"] for row in rows} == names
    for name in names:
        shots = [int(row["frame"]) for row in rows if row["shot"] == name]
        assert len(shots) >= 18, name
        first = film / f"frame-{shots[0]:05d}.jpg"
        last = film / f"frame-{shots[-1]:05d}.jpg"
        check_image(first, size)
        if name != "results":
            assert first.read_bytes() != last.read_bytes(), name
    with wave.open(str(film / "game.wav")) as sound:
        assert sound.getnchannels() >= 1
        assert abs(sound.getnframes() - len(rows) * sound.getframerate() / 24) <= 1
        assert any(sound.readframes(sound.getnframes())), "Silent capture"
    return len(rows)


def validate(output, mode, size):
    log = (output / "player.log").read_text(errors="replace")
    assert not re.search(
        r"\w+Exception:|Shader error|Render Graph Execution error|Is not readable|MissingReferenceException",
        log,
    ), output
    if mode in ("race", "worlds", "world-film"):
        leaf = "rally-runtime-checks.json" if mode == "race" else "frontier-art-checks.json"
        report = json.loads((output / leaf).read_text())
        assert len(report) >= (20 if mode == "race" else 12), leaf
        assert all(value is True for value in report.values()), [
            key for key in report if report[key] is not True
        ]
        if mode == "race":
            run = json.loads((output / "rally-driving.json").read_text())
            assert run["gates"] == 17 and run["travel"] > 1500 and run["place"] == 1
            assert run["lowestPlace"] > run["highestPlace"] and run["maxStep"] < 8
            images = [
                "rally-" + name for name in ("briefing", "grid", "coast", "last-lap", "results")
            ]
        else:
            images = ["frontier-" + name for name in WORLD_SHOTS]
        for name in images:
            check_image(output / (name + ".png"), size)
        print(f"{len(report)} packaged checks passed.")
    if mode == "race-film":
        run = json.loads((output / "coast-film.json").read_text())
        assert not run["failure"] and run["gates"] == 17 and run["drivenMetres"] > 1500
        assert run["frames"] == check_film(output, "coast-film", RACE_SHOTS, size)
    if mode == "world-film":
        check_film(output, "world-film", WORLD_SHOTS, size)
    if mode == "benchmark":
        run = json.loads((output / "coast-performance.json").read_text())
        assert not run["failure"] and run["frames"] == 420 and run["quality"] == 2
        assert run["roverTriangles"] > 1000 and run["roadTriangles"] > 300 and run["rails"] > 5
        assert run["drivenMetres"] > 25 and 0 < run["p95Ms"] <= run["worstMs"]
        assert (run["width"], run["height"]) == size
        print(f'{run["fps"]:.1f} FPS, p95 {run["p95Ms"]:.2f} ms, worst {run["worstMs"]:.2f} ms.')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=MODES)
    parser.add_argument("--game", type=Path, default=ROOT / "Build/Event Horizon.app")
    parser.add_argument("--output", type=Path, default=ROOT / "evidence/frontier")
    parser.add_argument("--verify-existing", action="store_true")
    parser.add_argument("--size", default="1920x1080")
    args = parser.parse_args()
    size = tuple(int(n) for n in args.size.split("x"))
    output = args.output.resolve()
    if not args.verify_existing:
        game = args.game.resolve()
        if game.suffix == ".app":
            game /= "Contents/MacOS/Event Horizon"
        if not game.is_file():
            parser.error(f"Packaged player not found at {game}")
        output.mkdir(parents=True, exist_ok=True)
        if any(output.iterdir()):
            output = Path(tempfile.mkdtemp(prefix=args.mode + "-", dir=output))
        print(f"Recording {args.mode} in {output}", flush=True)
        with (output / "stdout.log").open("w") as console:
            proc = subprocess.run(
                [
                    str(game),
                    *MODES[args.mode],
                    "-screen-width",
                    str(size[0]),
                    "-screen-height",
                    str(size[1]),
                    "-screen-fullscreen",
                    "0",
                    "-logFile",
                    str(output / "player.log"),
                ],
                env=dict(os.environ, BH_EVIDENCE=str(output)),
                stdout=console,
                stderr=subprocess.STDOUT,
                timeout=600,
            )
        if proc.returncode:
            raise SystemExit(f"Player exited {proc.returncode}. See {output / 'player.log'}")
    validate(output, args.mode, size)


if __name__ == "__main__":
    main()
