"""Fly the packaged Sunward campaign through the real gamepad handlers."""

import argparse
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import tempfile
import wave

from PIL import Image
import numpy as np

ROOT = Path(__file__).resolve().parents[1]
DEFAULT = ROOT / "Build/Wayfarer 0.21.0/Event Horizon.app"
FLIGHT = set("""new_flight_from_home sky_rendezvous pilot_jet jet_throttle rocket_dock
lift boosters core_framing orbit thread_gates worked_outside returned_with_clock umbra_transfer
lens_centered telescope_zoom archive save_isolation final_checkpoint lens_restored""".split())
SHOTS = """menu deck launch suit board jet arrival gantry ignition separation climb pelagos
relay eva clock pickup return spindle umbra bend focus transmit outro""".split()


def inspect_run(folder, film=False):
    raw = (folder / "player.log").read_text(errors="replace")
    errors = re.findall(r"(?im)^.*(?:Exception:|Shader error|Assertion failed|error CS\d+).*$", raw)
    if errors:
        raise ValueError(f"Runtime errors in {folder}: {errors[:3]}")
    results = json.loads((folder / "sunward.json").read_text())
    required = FLIGHT.copy()
    if not film:
        required.update(["space_checkpoint", "eva_checkpoint", "replay"])
    failed = sorted(x for x in required.union(results) if results.get(x) is not True)
    if failed:
        raise ValueError(f"Failed or missing checks: {failed}")
    for shot in SHOTS:
        with Image.open(folder / f"{shot}.jpg") as image:
            if image.size != (1600, 900):
                raise ValueError(f"{shot} captured at {image.size}")
            image.verify()
    # Just checking _RayEnabled misses a lens pointed at the wrong coordinate
    # after a mid-flight restore. Test the silhouette and disk independently.
    with Image.open(folder / "umbra.jpg") as image:
        rgb = np.asarray(image.convert("RGB"), dtype=np.int16)
    disk = rgb[390:580, 390:1210, :]
    warm = np.mean(
        (disk[:, :, 0] > 170) & (disk[:, :, 1] > 72) & (disk[:, :, 0] - disk[:, :, 2] > 38)
    )
    shade = np.mean(rgb[376:421, 736:864, :].max(axis=-1) < 35)
    if warm < 0.15 or shade < 0.60:
        raise ValueError(f"Umbra silhouette or plasma absent ({shade:.2%}, {warm:.2%})")
    if film:
        total = int(re.search(r"(?m)^SUNWARD (\d+) outro leg=", raw)[1])
        folder = folder / "takes"
        if any(not (folder / f"{i:05}.jpg").is_file() for i in range(total)):
            raise ValueError("Gaps in frame sequence")
        with wave.open(str(folder / "game.wav"), "rb") as stream:
            if abs(stream.getnframes() / stream.getframerate() - total / 30) > 0.08:
                raise ValueError("Audio is out of sync")
    print(
        f"Sunward passed {len(results)} checks. Verified {len(SHOTS)} captures and Umbra pixels in {folder}."
    )
    return results


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--game", type=Path, default=DEFAULT)
    parser.add_argument("--output", type=Path)
    parser.add_argument("--film", action="store_true")
    parser.add_argument("--inspect", type=Path, help="Only check an existing capture directory")
    args = parser.parse_args()
    if args.inspect:
        inspect_run(args.inspect, args.film)
        return
    binary = args.game.resolve() / "Contents/MacOS/Event Horizon"
    if not binary.is_file():
        parser.error(f"Missing Mac player at {binary}")
    evidence = ROOT / "evidence"
    evidence.mkdir(exist_ok=True)
    folder = (args.output or Path(tempfile.mkdtemp(prefix="sunward-", dir=evidence))).resolve()
    folder.mkdir(parents=True, exist_ok=True)
    if any(folder.iterdir()):
        parser.error(f"Use an empty destination for isolated test saves: {folder}")
    if args.film and shutil.disk_usage(folder).free < 2**31:
        parser.error("Allow 2 GiB for the uncut capture")
    print(f"Flying Sunward in {folder}", flush=True)
    cmd = [
        str(binary),
        "--voyager-qa",
        "--sunward-qa",
        "-screen-width",
        "1600",
        "-screen-height",
        "900",
        "-screen-fullscreen",
        "0",
        "-logFile",
        str(folder / "player.log"),
    ]
    if args.film:
        cmd.append("--sunward-film")
    with (folder / "stdout.log").open("wb") as out:
        result = subprocess.run(
            cmd,
            env={**os.environ, "BH_EVIDENCE": str(folder)},
            stdout=out,
            stderr=subprocess.STDOUT,
            timeout=1200,
        )
    if result.returncode:
        raise SystemExit(f"Player exited {result.returncode}. See {folder/'player.log'}")
    inspect_run(folder, args.film)


if __name__ == "__main__":
    main()
