"""Open a completed pre-Lantern First Light save in a disposable player directory."""

import argparse
import json
import os
from pathlib import Path
import subprocess
import tempfile

ROOT = Path(__file__).resolve().parents[1]


def read_record(path):
    wrapper = json.loads(path.read_text())
    return json.loads(wrapper["payload"])["campaign"]["firstLight"]


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("record", type=Path)
    parser.add_argument(
        "--game", type=Path, default=ROOT / "Build/Wayfarer 0.16.0/Event Horizon.app"
    )
    parser.add_argument("--output", type=Path, default=ROOT / "evidence/lantern-legacy")
    args = parser.parse_args()
    original = args.record.read_bytes()
    saved = read_record(args.record)
    assert saved["beat"] == 15 and saved["disposition"] in (1, 2) and "returnPhase" not in saved
    args.output.mkdir(parents=True, exist_ok=True)
    out = Path(tempfile.mkdtemp(dir=args.output.resolve(), prefix="prior-"))
    copy = out / "wayfarer-campaign-slot-1.json"
    copy.write_bytes(original)
    game = args.game.resolve()
    if game.suffix == ".app":
        game = game / "Contents/MacOS/Event Horizon"
    with (out / "stdout.log").open("w") as log:
        subprocess.run(
            [
                str(game),
                "--voyager-qa",
                "--firstlight-qa",
                "--lantern-legacy",
                "-screen-width",
                "1920",
                "-screen-height",
                "1080",
                "-screen-fullscreen",
                "0",
                "-logFile",
                str(out / "player.log"),
            ],
            env=dict(os.environ, BH_EVIDENCE=str(out)),
            stdout=log,
            stderr=subprocess.STDOUT,
            timeout=120,
            check=True,
        )
    checks = json.loads((out / "firstlight-checks.json").read_text())
    required = {
        "prior_record_opens",
        "completed_record_reopens_market",
        "prior_record_has_voiced_return",
        "prior_record_round_trip",
    }
    assert required <= checks.keys() and all(checks.values()), checks
    updated = read_record(copy)
    assert updated["returnPhase"] == 1 and updated["disposition"] == saved["disposition"]
    assert args.record.read_bytes() == original
    assert (out / "firstlight-legacy-senn.png").is_file()
    print(
        "Preserved disposition",
        saved["disposition"],
        "through checkpoint, conversation and reload.",
        out,
    )


if __name__ == "__main__":
    main()
