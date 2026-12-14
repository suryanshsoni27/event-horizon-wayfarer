"""Run the Dawnport motor pool against the real campaign and review native captures."""

import argparse
import base64
import json
import math
import os
from pathlib import Path
import re
import subprocess
import tempfile

from PIL import Image, ImageStat

ROOT = Path(__file__).resolve().parents[1]
CAMERAS = [
    ("motor-bow.jpg", "Meridian 06", "Forward three-quarter"),
    ("motor-profile.jpg", "Wheel stations", "Starboard profile"),
    ("motor-stern.jpg", "Recovery fittings", "Rear three-quarter"),
    ("motor-lights.jpg", "Driving lamps", "Head on"),
    ("motor-tire.jpg", "Tread and hub", "Right front"),
    ("firstlight-survey.png", "Walkaround", "Right stick"),
    ("firstlight-rover.png", "At the crossing", "Chase camera"),
    ("firstlight-cab.png", "At the controls", "Driver’s seat"),
    ("firstlight-road.png", "On the waterfront", "Driving to the berth"),
    ("motor-lane-0.jpg", "Gannet 28", "Airport wagon"),
    ("motor-lane-1.jpg", "Barge 11", "Postal float"),
    ("motor-lane-2.jpg", "Oriel 07", "Night fastback"),
    ("motor-lane-3.jpg", "Aster 36", "Port express"),
    ("motor-quay-0.jpg", "Quay 12", "Refrigerated courier"),
    ("motor-quay-1.jpg", "Quay 24", "Shore power crew"),
]
MOVING = ("firstlight-moving-cab.png", "Under way", "Driver’s seat · live instruments")
METRICS = ["fps", "medianMs", "p95Ms", "p99Ms", "slowestPercentFps", "meanGpuMs"]


def launch(app, target, profile, low):
    exe = app.resolve()
    if exe.suffix == ".app":
        exe = exe / "Contents/MacOS/Event Horizon"
    target.mkdir(parents=True, exist_ok=True)
    if any(target.iterdir()):
        target = Path(tempfile.mkdtemp(prefix="run-", dir=target))
    cmd = [
        exe,
        "--voyager-qa",
        "--firstlight-qa",
        "--motor-qa",
        "-screen-width",
        "1920",
        "-screen-height",
        "1080",
        "-screen-fullscreen",
        "0",
        "-logFile",
        target / "player.log",
    ]
    if profile:
        cmd.append("--firstlight-profile")
    if low:
        cmd.append("--firstlight-performance")
    print(f"Capturing to {target}", flush=True)
    with (target / "stdout.log").open("w") as log:
        subprocess.run(
            cmd,
            env=dict(os.environ, BH_EVIDENCE=str(target)),
            stdout=log,
            stderr=subprocess.STDOUT,
            check=True,
            timeout=360,
        )
    return target


def validate(folder, baseline=False):
    report = json.loads((folder / "firstlight-checks.json").read_text())
    expected = {
        "native_rover_drive_brake_and_disembark_at_berth",
        "driving_view",
        "r3_puts_the_player_at_the_harbour_driving_controls",
    }
    if not baseline:
        expected.update(
            {
                "six_meridian_tires_on_the_raised_quay",
                "six_different_traffic_bodies_with_correct_wheel_stations",
            }
        )
    failed = expected - set(report) | {key for key, value in report.items() if value is not True}
    if failed or len(report) < (25 if baseline else 27):
        raise ValueError(f"Incomplete motor route in {folder}. Failed {sorted(failed)}")
    log = (folder / "player.log").read_text()
    if re.search(
        r"(?:[a-zA-Z]+Exception|Shader error|First Light failed|is not supported on this GPU)", log
    ):
        raise ValueError(f"Check {folder/'player.log'} for runtime or shader errors")
    result = re.search(r"MOTOR shots triangles=(\d+) contact=(\d+)", log)
    if not result or (not baseline and int(result.group(2)) != 6):
        raise ValueError("No valid vehicle contact sample")
    shots = CAMERAS if baseline else [*CAMERAS, MOVING]
    for file, *_ in shots:
        with Image.open(folder / file) as frame:
            if frame.size != (1920, 1080) or ImageStat.Stat(frame.convert("L")).stddev[0] < 6:
                raise ValueError(f"Empty or incorrectly sized gameplay frame {file}")
    print(
        f"{folder.name} passed {len(report)} campaign checks and {len(shots)} camera checks. {result.group()}"
    )


def uri(source):
    mime = "jpeg" if source.suffix == ".jpg" else "png"
    return f"data:image/{mime};base64," + base64.b64encode(source.read_bytes()).decode("ascii")


def timing(folder, view):
    data = json.loads((folder / f"timing-{view}.json").read_text())
    frames = [float(x) for x in (folder / f"frames-{view}.csv").read_text().splitlines()]
    if (
        data["scene"] != view
        or len(frames) != 180
        or len(frames) != data["frames"]
        or not all(x > 0 and math.isfinite(x) for x in frames)
        or not math.isclose(data["p95Ms"], sorted(frames)[170], abs_tol=0.002)
        or not math.isclose(data["fps"], 180000 / sum(frames), rel_tol=0.0001)
    ):
        raise ValueError(f"Invalid frame sample in {folder}/{view}")
    return data


def review(before, after, output):
    validate(before, True)
    pairs = []
    for file, title, label in CAMERAS:
        if (before / file).read_bytes() == (after / file).read_bytes():
            raise ValueError(f"Reused frame {file}")
        pairs.append([title, label, uri(before / file), uri(after / file)])
    pairs.append([MOVING[1], MOVING[2], None, uri(after / MOVING[0])])
    rows = []
    for view in ("rover", "cab", "apartment", "cafe"):
        a, b = timing(before, view), timing(after, view)
        if any(a[k] != b[k] for k in ("device", "width", "height", "quality")):
            raise ValueError(f"Device or settings differ for {view}")
        for build, data in (("Before", a), ("After", b)):
            metrics = "".join(
                "<td>"
                + (f"{data[k]:.2f}" if k != "meanGpuMs" or data["gpuSamples"] else "—")
                + "</td>"
                for k in METRICS
            )
            rows.append(f"<tr><th>{view.title()}</th><td>{build}</td>{metrics}</tr>")
    template = Path(__file__).with_name("meridian_review.html").read_text()
    output.parent.mkdir(parents=True, exist_ok=True)
    output.write_text(
        template.replace("{{ROWS}}", "".join(rows)).replace("{{PAIRS}}", json.dumps(pairs))
    )
    print(f"Offline review saved to {output}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--game", type=Path, default=ROOT / "Build/Wayfarer 0.18.0/Event Horizon.app"
    )
    parser.add_argument("--output", type=Path, default=ROOT / "evidence/motors/capture")
    parser.add_argument(
        "--reuse", action="store_true", help="Check existing output without launching"
    )
    parser.add_argument("--profile", action="store_true")
    parser.add_argument("--low", action="store_true")
    parser.add_argument(
        "--before",
        type=Path,
        help="Instrumented comparison capture with matching quality and profiles",
    )
    parser.add_argument(
        "--review", type=Path, default=ROOT / "archive/Wayfarer-v0.18.0-Motors.html"
    )
    args = parser.parse_args()
    target = args.output.resolve()
    if not args.reuse:
        target = launch(args.game, target, args.profile or args.before is not None, args.low)
    validate(target)
    if args.before:
        review(args.before, target, args.review)
    elif args.profile:
        for name in ("rover", "cab", "apartment", "cafe"):
            timing(target, name)


if __name__ == "__main__":
    main()
