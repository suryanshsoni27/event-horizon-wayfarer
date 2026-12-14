"""Check the installed Wayfarer player, recording frames only on request."""

import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]
DEFAULT = ROOT / "Build/Wayfarer 0.20.0/Event Horizon.app"


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--game", type=Path, default=DEFAULT)
    parser.add_argument("--output", type=Path)
    parser.add_argument(
        "--free", action="store_true", help="Finish on the bridge instead of taking the Bell Line"
    )
    modes = parser.add_mutually_exclusive_group()
    modes.add_argument("--profile", action="store_true")
    modes.add_argument("--record", action="store_true")
    args = parser.parse_args()
    binary = args.game.resolve() / "Contents/MacOS/Event Horizon"
    if not binary.is_file():
        parser.error(f"No player at {binary}")
    evidence = ROOT / "evidence"
    evidence.mkdir(exist_ok=True)
    output = (args.output or Path(tempfile.mkdtemp(dir=evidence, prefix="skyray-"))).resolve()
    output.mkdir(parents=True, exist_ok=True)
    if any(output.iterdir()):
        parser.error(f"Use an empty folder for QA saves and captures. Found files in {output}")
    log = output / "player.log"
    cmd = [
        str(binary),
        "--voyager-qa",
        "--suit-qa",
        "-screen-width",
        "1600",
        "-screen-height",
        "900",
        "-screen-fullscreen",
        "0",
        "-logFile",
        str(log),
    ]
    if not args.free:
        cmd.append("--bell-line")
    if args.profile:
        cmd.append("--suit-profile")
    if args.record:
        cmd.append("--suit-reel")
    print(f"Testing Skyray in {output}", flush=True)
    with (output / "stdout.log").open("wb") as stream:
        run = subprocess.run(
            cmd,
            env={**os.environ, "BH_EVIDENCE": str(output)},
            stdout=stream,
            stderr=subprocess.STDOUT,
            timeout=900,
        )
    report = output / "frontier-art-checks.json"
    if not report.exists():
        raise SystemExit(f"Player exited without a report. Check {log}")
    checks = json.loads(report.read_text())
    required = {
        "flight_entry",
        "powered_kit_equipped",
        "neutral_hover",
        "boost_to_glide",
        "no_midair_swap",
        "water_interlock",
        "promenade_active",
        "touchdown",
        "cancel_restores_kit",
        "isolated_slot",
        "restored_hover",
    }
    pictures = {"street", "shell", "astronaut", "jacket", "hover", "bank", "skim", "feet", "reload"}
    if not args.free:
        required.update(
            {
                "opt_in_bell_line",
                "bridge_channel_and_ferry",
                "flew_through_exchange",
                "landed_on_quay",
            }
        )
        pictures.update({"chime", "loom", "through"})
    failed = sorted(k for k in set(checks) | required if checks.get(k) is not True)
    missing = sorted(k for k in pictures if not (output / f"{k}.jpg").is_file())
    errors = re.findall(
        r"(?m)^.*(?:Exception:|Shader error|Assertion failed).*$", log.read_text(errors="replace")
    )
    if run.returncode or errors or failed or missing:
        raise SystemExit(
            f"Exit {run.returncode}, failures {failed}, missing {missing}, errors {errors[:3]}. Check {log}"
        )
    if args.profile:
        for shot in ("tidegate", "quay"):
            data = json.loads((output / f"timing-skyray-{shot}.json").read_text())
            print(f"{shot}: {data['fps']:.2f} mean FPS, {data['p95Ms']:.2f} ms P95")
    if args.record:
        frames = list((output / "frames").glob("*.jpg"))
        if not frames:
            raise SystemExit("No captured frames")
        print(f"Captured {len(frames)} frames at a fixed 30 Hz simulation step")
    print(f"Skyray passed {len(checks)} checks")


if __name__ == "__main__":
    main()
