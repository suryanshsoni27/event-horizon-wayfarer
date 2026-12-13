"""Fly the packaged Stormbreak rescue with Unity gamepad input and verify its evidence."""

import argparse
import csv
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
import time
import wave
from array import array

from PIL import Image, ImageStat

from check_stormbreak_weather import compare_weather_captures

ROOT = Path(__file__).resolve().parents[1]
SCRIPTS = ROOT / "UnityProject/Assets/Scripts"
CLIMATES = ("temperate", "arid", "frozen")
FPS = 24


def expected_checks():
    keys = set()
    for file in (
        "StormbreakChecks.cs",
        "StormbreakRuleChecks.cs",
        "StormbreakWeatherChecks.cs",
        "StormbreakPortChecks.cs",
    ):
        source = (SCRIPTS / file).read_text()
        for stem, dynamic in re.findall(r'checks\s*\[\s*"([^"]+)"\s*(\+\s*climate)?\s*\]', source):
            keys.update((stem + climate for climate in CLIMATES) if dynamic else (stem,))
    return keys


def verify_capture(path, size):
    with Image.open(path) as capture:
        assert capture.size == size, (path.name, capture.size, size)
        value = capture.convert("L").resize((160, 100), Image.Resampling.BOX)
        assert ImageStat.Stat(value).stddev[0] >= 6, f"Blank screenshot: {path}"


def verify_film(folder, pilot, size):
    film = folder / "stormbreak-film"
    with (film / "index.csv").open(newline="") as source:
        frames = list(csv.DictReader(source))
    assert (
        len(frames) == pilot["filmFrames"] == len(list(film.glob("frame-*.jpg")))
    ), "Film is incomplete"
    assert len(frames) > 550, f"Too few frames for a flown rescue: {len(frames)}"
    segments = {}
    elapsed = 0.0
    for i, row in enumerate(frames):
        assert int(row["frame"]) == i and (film / f"frame-{i:06}.jpg").is_file(), i
        leg = row["leg"]
        segments.setdefault(leg, []).append(i)
        now = float(row["mission_time"])
        if leg not in ("title", "briefing", "result"):
            assert (
                0 <= now - elapsed < 0.13
            ), f"Non-continuous simulation at frame {i}, {elapsed} to {now}"
            elapsed = now
    assert set(segments) == {
        "title",
        "briefing",
        "corridor",
        "rendezvous",
        "hero",
        "escort",
        "approach",
        "result",
    }, set(segments)
    assert [len(segments[k]) for k in ("title", "briefing", "hero", "result")] == [48, 48, 48, 72]
    for leg, indices in segments.items():
        middle = indices[len(indices) // 2]
        verify_capture(film / f"frame-{middle:06}.jpg", size)
        if leg not in ("title", "briefing", "result"):
            first = (film / f"frame-{indices[0]:06}.jpg").read_bytes()
            last = (film / f"frame-{indices[-1]:06}.jpg").read_bytes()
            assert first != last, f"Static footage in {leg}"
    print(f"{len(frames)} live frames, {len(frames) / FPS:.1f}s at {FPS} fps")


def verify_world_film(folder, size):
    film = folder / "stormbreak-world-film"
    with (film / "index.csv").open(newline="") as source:
        rows = list(csv.DictReader(source))
    order = ("harbor", *CLIMATES)
    span = FPS * 2
    assert len(rows) == len(order) * span == len(list(film.glob("frame-*.jpg")))
    for i, row in enumerate(rows):
        assert int(row["frame"]) == i and row["leg"] == order[i // span], row
        assert abs(float(row["mission_time"]) - i / FPS) < 0.001
        assert (film / f"frame-{i:06}.jpg").is_file()
    with wave.open(str(film / "game.wav"), "rb") as mix:
        frequency = mix.getframerate()
        assert mix.getnchannels() >= 1 and mix.getsampwidth() == 2
        assert mix.getnframes() == frequency * 2 * len(order)
        for shot, name in enumerate(order):
            start = shot * span
            if name != "harbor":
                assert min(float(row["storm"]) for row in rows[start : start + span]) > 0.32, name
            first = film / f"frame-{start:06}.jpg"
            last = film / f"frame-{start+span-1:06}.jpg"
            verify_capture(first, size)
            verify_capture(last, size)
            assert first.read_bytes() != last.read_bytes(), f"Static world vignette: {name}"
            samples = array("h", mix.readframes(frequency * 2))
            assert any(abs(sample) > 4 for sample in samples), f"Silent world vignette: {name}"
    print(
        f"{len(rows)} live world frames, four locations and {len(rows) / FPS:g}s of synchronized game audio"
    )


def verify_capture_set(folder, film, size):
    values = json.loads((folder / "stormbreak-runtime-checks.json").read_text())
    expected = expected_checks()
    assert (
        set(values) == expected
    ), f"Unexpected or missing checks: {sorted(set(values) ^ expected)}"
    assert all(value is True for value in values.values()), [
        key for key, value in values.items() if value is not True
    ]
    pilot = json.loads((folder / "stormbreak-pilot.json").read_text())
    assert pilot["phase"] == "Success" and pilot["rank"] > 0 and pilot["gates"] == 3, pilot
    for name in ("title", "briefing", "hud", "rendezvous", "hero", "escort", "result"):
        verify_capture(folder / f"stormbreak-{name}.png", size)
    differences = compare_weather_captures(folder)
    if film:
        verify_film(folder, pilot, size)
        verify_world_film(folder, size)
    print(f"{len(values)}/{len(values)} packaged Stormbreak checks PASS")
    print(
        f'Gamepad flight {pilot["elapsed"]:.1f}s, {pilot["flightMetres"]:.0f}m, rating {pilot["rank"]}/3, '
        f'wall time through debrief {pilot["realCaptureSeconds"]:.1f}s'
    )
    for climate, (_, _, changed) in differences.items():
        print(f"{climate} weather changed {changed:.1%} of the sampled view")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=ROOT / "evidence/stormbreak")
    parser.add_argument("--game", type=Path, default=ROOT / "Build/Event Horizon.app")
    parser.add_argument(
        "--film",
        "--stormbreak-film",
        action="store_true",
        help="Record the complete flight at 24 fps.",
    )
    parser.add_argument(
        "--verify-only", action="store_true", help="Verify an existing completed capture."
    )
    parser.add_argument("--timeout", type=int, help="Maximum seconds to wait for the player.")
    args = parser.parse_args()
    folder = args.output.resolve()
    folder.mkdir(parents=True, exist_ok=True)
    size = (1600, 1000)
    if args.verify_only:
        verify_capture_set(folder, args.film, size)
        return
    game = args.game.resolve()
    if game.suffix == ".app":
        game = game / "Contents/MacOS/Event Horizon"
    if not game.is_file():
        raise SystemExit(f"No packaged player at {game}")
    processes = subprocess.check_output(["ps", "-A", "-o", "comm="], text=True).splitlines()
    if str(game) in (entry.strip() for entry in processes):
        raise SystemExit(
            "This player is already running. Finish the current test before starting another."
        )

    # Use a new QA directory so the title starts on an empty flight record even after an earlier run.
    # Only artifacts from this invocation can satisfy verification. Player saves live under this directory.
    stage = Path(tempfile.mkdtemp(prefix=".flight-", dir=folder))
    print(f"Live game log: {stage / 'player.log'}", flush=True)
    started = time.monotonic()
    flags = ["--voyager-qa", "--stormbreak-qa"]
    if args.film:
        flags.append("--stormbreak-film")
    with (stage / "stdout.log").open("w") as stream:
        subprocess.run(
            [
                str(game),
                *flags,
                "-screen-width",
                str(size[0]),
                "-screen-height",
                str(size[1]),
                "-screen-fullscreen",
                "0",
                "-logFile",
                str(stage / "player.log"),
            ],
            env=dict(os.environ, BH_EVIDENCE=str(stage)),
            stdout=stream,
            stderr=subprocess.STDOUT,
            check=True,
            timeout=args.timeout or (1500 if args.film else 430),
        )
    log = (stage / "player.log").read_text(errors="replace")
    errors = re.findall(
        r"NullReferenceException|MissingReferenceException|IndexOutOfRangeException|ArgumentException|"
        r"InvalidOperationException|DllNotFoundException|FileNotFoundException|Shader error|Render Graph Execution error",
        log,
    )
    if errors:
        raise SystemExit(f"Player errors {sorted(set(errors))}. See {stage / 'player.log'}.")
    if not (stage / "stormbreak-runtime-checks.json").is_file():
        raise SystemExit(f"Player produced no completed report. See {stage / 'player.log'}.")
    verify_capture_set(stage, args.film, size)
    # Never mix frames from two flights or remove an older capture on a failed rerun.
    for item in stage.iterdir():
        destination = folder / item.name
        if item.is_dir() and destination.exists():
            if item.name not in ("stormbreak-film", "stormbreak-world-film"):
                raise ValueError(f"Unexpected output directory collision: {destination}")
            backup = Path(tempfile.mkdtemp(prefix=".previous-film-", dir=folder))
            backup.rmdir()
            destination.rename(backup)
            try:
                item.rename(destination)
            except OSError:
                backup.rename(destination)
                raise
            shutil.rmtree(backup)
        else:
            item.replace(destination)
    stage.rmdir()
    print(f"Verified artifacts in {folder} ({time.monotonic() - started:.1f}s total).")


if __name__ == "__main__":
    main()
