"""Run the apartment-to-Umbra acceptance journey in a clean campaign slot."""

import argparse
import csv
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile

from PIL import Image, ImageStat

ROOT = Path(__file__).resolve().parents[1]
SHOTS = (
    "apartment",
    "ledger",
    "lift",
    "crossing",
    "cafe",
    "senn",
    "rover",
    "survey",
    "cab",
    "road",
    "crew",
    "bridge",
    "takeoff",
    "pelagos",
    "approach",
    "station",
    "umbra",
    "signal",
)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--game", type=Path, default=ROOT / "Build/Wayfarer 0.15.0/Event Horizon.app"
    )
    parser.add_argument("--output", type=Path, default=ROOT / "evidence/firstlight-run")
    parser.add_argument("--film", action="store_true")
    parser.add_argument("--profile", action="store_true")
    parser.add_argument("--performance", action="store_true")
    args = parser.parse_args()
    out = args.output.resolve()
    out.mkdir(parents=True, exist_ok=True)
    if any(out.iterdir()):
        out = Path(tempfile.mkdtemp(dir=out, prefix="run-"))
    game = args.game.resolve()
    if game.suffix == ".app":
        game = game / "Contents/MacOS/Event Horizon"
    command = [
        str(game),
        "--voyager-qa",
        "--firstlight-qa",
        "-screen-width",
        "1920",
        "-screen-height",
        "1080",
        "-screen-fullscreen",
        "0",
        "-logFile",
        str(out / "player.log"),
    ]
    if args.film:
        command.append("--firstlight-film")
    if args.profile:
        command.append("--firstlight-profile")
    if args.performance:
        command.append("--firstlight-performance")
    print(f"First Light player evidence in {out}", flush=True)
    with (out / "stdout.log").open("w") as log:
        result = subprocess.run(
            command,
            env=dict(os.environ, BH_EVIDENCE=str(out)),
            stdout=log,
            stderr=subprocess.STDOUT,
            timeout=720,
        )
    logfile = (out / "player.log").read_text()
    report = out / "firstlight-checks.json"
    if result.returncode or not report.exists():
        errors = [
            line for line in logfile.splitlines() if "First Light" in line or "Exception" in line
        ]
        raise SystemExit("\n".join(errors[-12:]) or f"Player exited with {result.returncode}")
    checks = json.loads(report.read_text())
    required = {
        "pilot_wears_articulated_tide_suit_and_embroidered_pack",
        "saltglass_imported_settee",
        "saltglass_imported_loungechair",
        "saltglass_imported_parlourplant",
        "r1_frames_the_living_steward_across_the_counter",
        "right_stick_returns_the_camera_to_free_exploration",
        "parked_survey_coach_can_be_viewed_in_profile",
        "r3_puts_the_player_at_the_harbour_driving_controls",
    }
    assert len(checks) >= 36 and required <= checks.keys() and all(checks.values()), checks
    assert not re.search(
        r"(NullReference|IndexOutOfRange|Argument|MissingReference)Exception|Shader error", logfile
    ), out
    for name in SHOTS:
        with Image.open(out / f"firstlight-{name}.png") as frame:
            assert (
                frame.size == (1920, 1080)
                and ImageStat.Stat(frame.convert("L").resize((80, 45))).stddev[0] > 6
            ), name
    if args.profile:
        for label in ("apartment", "cafe"):
            measurement = json.loads((out / f"timing-{label}.json").read_text())
            assert measurement["frames"] == 180 and measurement["fps"] > 0
            print(f'{label}: {measurement["fps"]:.1f} FPS, p95 {measurement["p95Ms"]:.2f} ms')
    if args.film:
        with (out / "frames/shots.csv").open() as stream:
            rows = list(csv.DictReader(stream))
        assert len(rows) == len(list((out / "frames").glob("frame-*.jpg"))) and {
            row["shot"] for row in rows
        } == set(SHOTS)
        subprocess.run(
            [
                "ffmpeg",
                "-hide_banner",
                "-loglevel",
                "error",
                "-y",
                "-framerate",
                "24",
                "-i",
                str(out / "frames/frame-%05d.jpg"),
                "-i",
                str(out / "frames/game.wav"),
                "-vcodec",
                "libx264",
                "-crf",
                "20",
                "-pix_fmt",
                "yuv420p",
                "-af",
                "loudnorm=I=-18:TP=-2:LRA=13",
                "-ar",
                "48000",
                "-c:a",
                "aac",
                "-b:a",
                "160k",
                "-movflags",
                "+faststart",
                "-shortest",
                str(out / "first-light-tour.mp4"),
            ],
            check=True,
        )
    print(f"{len(checks)} packaged checks and {len(SHOTS)} gameplay captures passed.", flush=True)


if __name__ == "__main__":
    main()
