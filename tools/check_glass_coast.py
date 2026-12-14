"""Exercise the live Glass Coast player with a disposable save and synthetic gamepad."""

import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
DEFAULT = ROOT / "Build/Wayfarer 0.19.0/Event Horizon.app"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--game", type=Path, default=DEFAULT)
    parser.add_argument("--output", type=Path)
    parser.add_argument("--full-hd", action="store_true")
    run = parser.add_mutually_exclusive_group()
    run.add_argument("--profile", action="store_true")
    run.add_argument("--record", action="store_true")
    run.add_argument(
        "--roads",
        action="store_true",
        help="Steer between every pair of connected aprons using the native 100 Hz solver",
    )
    args = parser.parse_args()
    binary = args.game.resolve() / "Contents/MacOS/Event Horizon"
    if not binary.is_file():
        parser.error(f"No built player in {args.game}")
    evidence = ROOT / "evidence"
    evidence.mkdir(exist_ok=True)
    output = (
        args.output.resolve()
        if args.output
        else Path(tempfile.mkdtemp(dir=evidence, prefix="coast-"))
    )
    output.mkdir(exist_ok=True, parents=True)
    if any(output.iterdir()):
        parser.error(f"Use an empty evidence directory for a new run. Found files in {output}")
    width, height = (1920, 1080) if args.full_hd else (1600, 900)
    log = output / "player.log"
    command = [
        str(binary),
        "--voyager-qa",
        "--glass-drive-qa",
        "-screen-width",
        str(width),
        "-screen-height",
        str(height),
        "-screen-fullscreen",
        "0",
        "-logFile",
        str(log),
    ]
    if args.profile:
        command.append("--coast-profile")
    if args.roads:
        command.append("--coast-roads")
    if args.record:
        command.append("--coast-reel")
    print(f"Running Glass Coast in {output}", flush=True)
    with (output / "stdout.log").open("wb") as stream:
        result = subprocess.run(
            command,
            env={**os.environ, "BH_EVIDENCE": str(output)},
            stdout=stream,
            stderr=subprocess.STDOUT,
            timeout=900,
        )
    text = log.read_text(errors="replace")
    report = output / "frontier-art-checks.json"
    if not report.exists():
        raise SystemExit(f"Player exited without a report. Inspect {log}")
    checks = json.loads(report.read_text())
    expected = {
        "all_lanes_continuous_and_above_ground",
        "apron_catches_car_at_open_water",
        "all_pairs_route",
        "drove_across_bridge_on_controller",
        "campaign_untouched",
        "independent_checkpoint",
        "paid_out_freight",
        "four_vehicle_choices",
        "back_in_same_vehicle",
        "channel_4",
        "umbra_uses_live_lensing",
    }
    if args.roads:
        expected = {"main_menu_free_drive"} | {f"driven_segment_{i}" for i in range(20)}
    failed = [key for key in sorted(set(checks) | expected) if checks.get(key) is not True]
    errors = re.findall(r"(?m)^.*(?:Exception:|Shader error|Assertion failed).*$", text)
    photos = (
        ["entry", "departure", "bridge", "crossing", "quay", "return"]
        + [f"sky-{i}" for i in range(5)]
        + [f"vehicle-{i}" for i in range(4)]
    )
    if args.roads:
        photos = ["entry"]
    missing = [name for name in photos if not (output / f"{name}.jpg").is_file()]
    if result.returncode or failed or errors or missing:
        raise SystemExit(
            f"Exit {result.returncode}. Checks {failed}. Errors {errors[:3]}. Missing captures {missing}. Inspect {log}"
        )
    if args.profile:
        for name in ["departure", "pelagos", "umbra"]:
            data = json.loads((output / f"timing-glass-{name}.json").read_text())
            print(name, data)
    marks = {name: int(frame) for name, frame in re.findall(r"COAST_MARK (\S+) (\d+)", text)}
    if args.record:
        frames = sorted((output / "frames").glob("*.jpg"))
        if len(frames) < 750 or not all(p.stem == f"{i:05d}" for i, p in enumerate(frames)):
            raise SystemExit("Incomplete recording")
        (output / "frames.json").write_text(
            json.dumps({"fps": 30, "frames": len(frames), "marks": marks}, indent=2) + "\n"
        )
    print(f"{len(checks)} packaged assertions passed. {len(marks)} views in {output}")


if __name__ == "__main__":
    main()
