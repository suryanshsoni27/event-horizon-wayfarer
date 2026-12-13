"""Run Dawnport campaign checks or measure live performance in the packaged game."""

import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import time

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--output", type=Path, default=root / "evidence/dawnport")
parser.add_argument("--benchmark", choices=("balanced", "ultra"))
args = parser.parse_args()
folder = args.output.resolve()
folder.mkdir(parents=True, exist_ok=True)
exe = root / "Build/Event Horizon.app/Contents/MacOS/Event Horizon"
assert str(exe) not in subprocess.check_output(["ps", "-A", "-o", "comm="], text=True)
flags = ["--voyager-qa", "--dawnport-qa"]
resolution = (1600, 1000)
report = folder / "dawnport-runtime-checks.json"
if args.benchmark:
    flags = ["--voyager-benchmark", "--dawnport-benchmark"]
    resolution = (1280, 800)
    report = folder / "dawnport-performance.json"
    if args.benchmark == "ultra":
        flags.append("--ultra")
        resolution = (1920, 1080)
log = folder / "player.log"
started = time.time()
with (folder / "stdout.log").open("w") as stream:
    subprocess.run(
        [
            str(exe),
            *flags,
            "-screen-width",
            str(resolution[0]),
            "-screen-height",
            str(resolution[1]),
            "-screen-fullscreen",
            "0",
            "-logFile",
            str(log),
        ],
        env=dict(os.environ, BH_EVIDENCE=str(folder)),
        stdout=stream,
        stderr=subprocess.STDOUT,
        timeout=360,
        check=True,
    )
assert report.is_file() and report.stat().st_mtime >= started - 0.5, f"No fresh report. See {log}."
assert not re.search(
    r"NullReferenceException|MissingReferenceException|IndexOutOfRangeException|"
    r"InvalidOperationException|DllNotFoundException|Shader error|Render Graph Execution error",
    log.read_text(),
), f"Runtime error. See {log}."
result = json.loads(report.read_text())
if args.benchmark:
    assert result["samples"] == 360 and result["travelledMetres"] > 5, result
    assert result["crowdMetres"] > 20 and result["trafficMetres"] > 10, result
    print(json.dumps(result, indent=2))
else:
    source = (root / "UnityProject/Assets/Scripts/DawnportChecks.cs").read_text()
    expected = set(re.findall(r'checks\s*\[\s*"([^"]+)"\s*\]', source))
    for prefix, iterations in (
        ("foot_travel_cannot_clear_rover_checkpoint_", (1, 2)),
        ("dispatch_progress_survives_reload_", range(4)),
        ("job_paid_exact_reward_", range(4)),
        ("resident_budget_follows_quality_", range(3)),
    ):
        expected.update(f"{prefix}{i}" for i in iterations)
    failed = [name for name, value in result.items() if value is not True]
    assert not failed, failed
    assert set(result) == expected, sorted(expected.symmetric_difference(result))
    print(f"{len(result)}/{len(result)} packaged Dawnport checks PASS")
