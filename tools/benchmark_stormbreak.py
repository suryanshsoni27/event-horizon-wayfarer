"""Measure 210 rendered frames beside Lantern 07 in the live Ultra storm at 1920×1080."""

import argparse
import json
import math
import os
from pathlib import Path
import re
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
NAME = "stormbreak-performance.json"


def verify(report):
    if report["failure"]:
        raise RuntimeError(report["failure"])
    if (report["width"], report["height"], report["quality"]) != (1920, 1080, 2):
        raise ValueError("The requested 1080p Ultra render did not run")
    if "renderScale" in report and abs(report["renderScale"] - 1) > 0.0001:
        raise ValueError("Expected full-resolution 1080p rendering")
    if report["warmupFrames"] < 70 or report["frames"] != 210:
        raise ValueError("The frame sample is incomplete")
    if report["visibleShipFrames"] != 210 or report["visibleRainFrames"] != 210:
        raise ValueError("The transport or active temperate rain was absent during sampling")
    if report["transportMetres"] < 5 or report["playerMetres"] < 5:
        raise ValueError("Both ships must be moving during measurement")
    if report["meanWeather"] < 0.63 or report["peakStorm"] < 0.78:
        raise ValueError("The active squall did not reach the measured range")
    if report["minVisibleParticles"] <= 0 or report["hullTriangles"] < 1000:
        raise ValueError("The live weather or the shuttle geometry was missing")
    for metric in ("fps", "meanMs", "p95Ms", "worstMs"):
        if not math.isfinite(report[metric]) or report[metric] <= 0:
            raise ValueError(f"Invalid timing for {metric}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--game", type=Path, default=ROOT / "Build/Event Horizon.app")
    parser.add_argument("--output", type=Path, default=ROOT / "evidence/stormbreak-benchmark")
    parser.add_argument("--timeout", type=int, default=240)
    args = parser.parse_args()
    game = args.game.resolve()
    if game.suffix == ".app":
        game /= "Contents/MacOS/Event Horizon"
    if not game.is_file():
        parser.error(f"Packaged player not found at {game}")
    running = subprocess.check_output(["ps", "-A", "-o", "comm="], text=True).splitlines()
    if str(game) in (name.strip() for name in running):
        parser.error(f"The selected player is already running at {game}")
    output = args.output.resolve()
    output.mkdir(parents=True, exist_ok=True)
    # Each run owns its own slot and evidence. A failed run leaves the last good report available.
    stage = Path(tempfile.mkdtemp(prefix=".measure-", dir=output))
    print(f"Measuring live flight. Player log at {stage / 'player.log'}", flush=True)
    flags = [
        "--voyager-benchmark",
        "--stormbreak-benchmark",
        "--production-ultra",
        "-screen-width",
        "1920",
        "-screen-height",
        "1080",
        "-screen-fullscreen",
        "0",
    ]
    with (stage / "stdout.log").open("w") as stream:
        subprocess.run(
            [str(game), *flags, "-logFile", str(stage / "player.log")],
            env=dict(os.environ, BH_EVIDENCE=str(stage)),
            stdout=stream,
            stderr=subprocess.STDOUT,
            check=True,
            timeout=args.timeout,
        )
    if re.search(
        r"NullReferenceException|MissingReferenceException|Shader error|Render Graph Execution error",
        (stage / "player.log").read_text(errors="replace"),
    ):
        raise RuntimeError(
            f"Player logged a rendering or runtime error. See {stage / 'player.log'}"
        )
    data = json.loads((stage / NAME).read_text())
    verify(data)
    (stage / NAME).replace(output / NAME)
    (stage / "player.log").replace(output / "player.log")
    (stage / "stdout.log").replace(output / "stdout.log")
    # The remaining files are private slot saves from this invocation.
    for item in stage.iterdir():
        if item.name.startswith("wayfarer-campaign-slot-") and item.is_file():
            item.unlink()
    if not any(stage.iterdir()):
        stage.rmdir()
    print(
        f"{data['device']}, {data['fps']:.2f} fps, {data['meanMs']:.2f} ms mean, "
        f"{data['p95Ms']:.2f} ms p95; transport {data['transportMetres']:.1f} m, "
        f"{data['minVisibleParticles']}–{data['maxVisibleParticles']} rain particles. {output / NAME}"
    )


if __name__ == "__main__":
    main()
