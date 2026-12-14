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

LANTERN_SHOTS = (
    "relief-arrival",
    "relief-senn",
    "relief-stairs",
    "relief-plaza",
    "relief-resident",
    "relief-oran",
    "relief-cell",
    "relief-clinic",
    "relief-panel",
    "relief-live",
    "relief-market",
    "relief-answer",
    "relief-news",
    "wire-call",
    "wire-arrival",
    "wire-senn",
    "wire-winch",
    "wire-reel",
    "wire-stairs",
    "wire-plaza",
    "wire-resident",
    "wire-panel",
    "wire-live",
    "wire-market",
    "wire-answer",
    "wire-news",
)


def verify_return(checks):
    expected = {
        "relief_pause_selects_return_from_saved_ending",
        "relief_hands_reach_carried_cell",
        "relief_oran_presents_cell",
        "wire_invitation_has_voiced_call",
        "wire_wire_removed_from_davit",
    }
    for route in ("relief", "wire"):
        for label in (
            "arrival_retains_choice_and_places_pilot_on_quay",
            "different_shift_and_market",
            "senn_voices_branch_brief",
            "ordinary_look_releases_conversation",
            "stair_entrance_reachable",
            "climbed_to_inhabited_plaza",
            "answer_from_named_local",
            "exchange_keeper_and_desk",
            "control_console_opens",
            "wrong_setting_does_not_advance",
            "can_back_out_with_cargo",
            "locked_1",
            "locked_2",
            "locked_3",
            "panel_checkpoint_restores_choice_phase_and_tuning",
            "actual_market_powered",
            "branch_reward_is_earned",
            "repeat_conversation_protected",
            "completed_visit_persists",
            "residents_remember_result_after_reload",
            "return_to_rover_preserves_story",
        ):
            expected.add(f"{route}_{label}")
    assert expected <= checks.keys(), sorted(expected - checks.keys())


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "--game", type=Path, default=ROOT / "Build/Wayfarer 0.18.0/Event Horizon.app"
    )
    parser.add_argument("--output", type=Path, default=ROOT / "evidence/firstlight-run")
    capture = parser.add_mutually_exclusive_group()
    capture.add_argument("--film", action="store_true")
    capture.add_argument(
        "--lantern-film",
        action="store_true",
        help="Record both return stories with dialogue and scene audio",
    )
    parser.add_argument(
        "--lantern", action="store_true", help="Exercise both returns after the original story"
    )
    parser.add_argument("--profile", action="store_true")
    graphics = parser.add_mutually_exclusive_group()
    graphics.add_argument("--performance", action="store_true")
    graphics.add_argument("--balanced", action="store_true")
    parser.add_argument(
        "--glass", action="store_true", help="Record the 16 comparison marks on both return routes"
    )
    parser.add_argument(
        "--glass-tour",
        action="store_true",
        help="Include the walkout, weather, Daya, glassworks, lens installation and hand transfer",
    )
    args = parser.parse_args()
    glass = args.glass or args.glass_tour
    if glass and (args.lantern_film or args.film):
        parser.error("Capture reference frames separately from movies")
    lantern = args.lantern or args.lantern_film or glass
    if args.film and lantern:
        parser.error("Use --lantern-film for the return-story movie.")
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
    if lantern:
        command.append("--lantern-film" if args.lantern_film else "--lantern-qa")
    if args.profile:
        command.append("--firstlight-profile")
    if glass:
        command.append("--glass-qa")
    if args.glass_tour:
        command.append("--glass-tour")
    if args.balanced:
        command.append("--glass-balanced")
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
    if lantern:
        verify_return(checks)
    captures = SHOTS + (LANTERN_SHOTS if lantern else ())
    if args.glass_tour:
        extras = {
            "terrace_automatic_door",
            "terrace_outside",
            "terrace_squall",
            "terrace_resume_in_rain",
            "terrace_indoor_shelter",
            "terrace_home_dry",
            "tram_mid_journey_checkpoint",
            "tram_cast_visible_on_station",
            "tram_glass_lens_and_daya_reply",
            "tram_resume_main_journey",
            "relief_both_grips",
            "relief_received_under_load",
        }
        assert extras <= checks.keys(), extras - checks.keys()
        captures += (
            "balcony",
            "balcony-storm",
            "from-shelter",
            "contact",
            "received",
            "tram-stop",
            "tram-ride",
            "glassworks",
            "glass-cast",
            "tram-return",
            "glass-lantern",
        )
    if glass:
        from compare_needle_strait import validate_marks

        validate_marks(out, args.glass_tour)
    for name in captures:
        with Image.open(out / f"firstlight-{name}.png") as frame:
            assert (
                frame.size == (1920, 1080)
                and ImageStat.Stat(frame.convert("L").resize((80, 45))).stddev[0] > 6
            ), name
    # A missing depth copy used to replace the ceiling and canopy with the sky on Low.
    # The upper-left beams must retain real contrast even when contact shadows are off.
    for label in ("apartment", "cafe"):
        with Image.open(out / f"firstlight-{label}.png") as interior:
            detail = ImageStat.Stat(interior.convert("L").crop((96, 28, 712, 282)))
            assert detail.stddev[0] > 14, f"Lost opaque ceiling or canopy in {label}"
    if args.profile:
        cameras = ("apartment", "cafe") + (("relief-plaza", "wire-plaza") if lantern else ())
        for label in cameras:
            measurement = json.loads((out / f"timing-{label}.json").read_text())
            assert measurement["frames"] == 180 and measurement["fps"] > 0
            print(f'{label}: {measurement["fps"]:.1f} FPS, p95 {measurement["p95Ms"]:.2f} ms')
    if args.film or args.lantern_film:
        with (out / "frames/shots.csv").open() as stream:
            rows = list(csv.DictReader(stream))
        movie_shots = {row["shot"] for row in rows}
        required_movie = set(LANTERN_SHOTS if args.lantern_film else SHOTS)
        assert required_movie <= movie_shots, required_movie - movie_shots
        assert all(
            re.fullmatch(r"(wire|relief)-adjust[0-2]-[0-5]", name)
            for name in movie_shots - required_movie
        )
        assert len(rows) == len(list((out / "frames").glob("frame-*.jpg")))
        movie = "lantern-steps.mp4" if args.lantern_film else "first-light-tour.mp4"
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
                str(out / movie),
            ],
            check=True,
        )
    print(
        f"{len(checks)} packaged checks and {len(captures)} gameplay captures passed.", flush=True
    )


if __name__ == "__main__":
    main()
