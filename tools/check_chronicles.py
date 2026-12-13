"""Verify planetary stories, native probe contacts, campaign persistence, and in-game renders."""

import argparse
import json
import os
from pathlib import Path
import re
import subprocess
import time

root = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("--player", type=Path, default=root / "Build/Event Horizon.app")
parser.add_argument("--output", type=Path, default=root / "evidence/chronicles")
capture = parser.add_mutually_exclusive_group()
capture.add_argument(
    "--benchmark", action="store_true", help="Measure three on-foot routes at 1080p Ultra"
)
capture.add_argument(
    "--film", action="store_true", help="Capture the in-game field tour at 24 frames per second"
)
args = parser.parse_args()
folder = args.output.resolve()
folder.mkdir(parents=True, exist_ok=True)
exe = args.player.resolve() / "Contents/MacOS/Event Horizon"
log = folder / "player.log"
started = time.time()
flags = (
    ["--voyager-benchmark", "--chronicles-benchmark"]
    if args.benchmark
    else ["--voyager-qa", "--chronicles-qa"]
)
if args.film:
    flags.append("--chronicles-film")
width, height = (1920, 1080) if args.benchmark else (1600, 1000)
with (folder / "stdout.log").open("w") as out:
    subprocess.run(
        [
            str(exe),
            *flags,
            "-screen-width",
            str(width),
            "-screen-height",
            str(height),
            "-screen-fullscreen",
            "0",
            "-logFile",
            str(log),
        ],
        env=dict(os.environ, BH_EVIDENCE=str(folder)),
        stdout=out,
        stderr=subprocess.STDOUT,
        timeout=280,
        check=True,
    )
errors = re.findall(
    r"[^\n]*(?:\w+Exception|Shader error|Render Graph Execution error|CollisionMeshData couldn't be created)[^\n]*",
    log.read_text(),
)
assert not errors, errors[:5]
report = folder / (
    "chronicles-performance.json" if args.benchmark else "chronicles-runtime-checks.json"
)
assert report.is_file() and report.stat().st_mtime >= started - 0.5, report
result = json.loads(report.read_text())
if args.benchmark:
    routes = result["locations"]
    assert (result["width"], result["height"], result["quality"]) == (width, height, 2)
    assert [route["planet"] for route in routes] == ["Pelagos", "Cinder", "Nivalis"]
    assert all(
        route["frames"] == 210
        and route["fps"] > 0
        and route["p95Ms"] > 0
        and route["travelMetres"] > 4
        for route in routes
    ), routes
    print(json.dumps(result, indent=2))
    raise SystemExit(0)
source = (root / "UnityProject/Assets/Scripts/PlanetChronicleChecks.cs").read_text()
expected = set(re.findall(r'checks\s*\[\s*"([^"]+)"\s*\]', source))
for prefix in re.findall(r'checks\s*\[\s*"([^"]+)"\s*\+\s*i\s*\]', source):
    count = (
        6
        if prefix.startswith(
            (
                "ship_crew",
                "native_gravity",
                "regional_material",
                "field_archivist",
                "scanned_climate",
                "walkable_scanned",
            )
        )
        else 3
    )
    expected.update(prefix + str(i) for i in range(count))
assert set(result) == expected, sorted(expected.symmetric_difference(result))
assert all(value is True for value in result.values()), [
    k for k, v in result.items() if v is not True
]
for name in [*(f"landmark-{i}" for i in range(6)), "journal", "gameplay", "atlas", "relic"]:
    capture = folder / f"chronicle-{name}.png"
    assert (
        capture.is_file()
        and capture.stat().st_mtime >= started - 0.5
        and capture.stat().st_size > 30000
    ), capture
print(
    f"{len(result)}/{len(result)} packaged Planet Chronicles checks passed. Verified ten in-game captures."
)

if args.film:
    frames = list((folder / "frames").glob("*.jpg"))
    assert len(frames) == 589 and all(
        f.stat().st_mtime >= started - 0.5 for f in frames
    ), "Incomplete or stale tour capture."
