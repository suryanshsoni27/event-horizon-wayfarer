"""Check a --mind-check recording against its trajectory and damage logs."""

import argparse
import csv
import json
import math
from pathlib import Path


def check(condition, message):
    if not condition:
        raise ValueError(message)


def inspect(directory):
    def rows(name):
        with (directory / f"{name}.csv").open(newline="") as f:
            return list(csv.DictReader(f))

    checks = json.loads((directory / "mind-checks.json").read_text())
    check(len(checks) >= 12 and all(v is True for v in checks.values()), "Player checks failed")
    paths = rows("paths")
    flight = rows("orion")
    fight = rows("fight")
    frames = flight + fight
    check([int(x["frame"]) for x in frames] == list(range(397)), "Frame gap or duplicate")
    check(
        all((directory / "frames" / f"{n:06d}.jpg").is_file() for n in range(len(frames))),
        "Missing frame",
    )
    check(len(paths) == 15 * 33, "Expected an initial point and 32 predictions per path")
    for i in range(15):
        route = [int(p["point"]) for p in paths if int(p["path"]) == i]
        check(route == list(range(33)), f"Incomplete path {i}")
    choice, control = [
        {p["path"] for p in paths if p[k] == "True"} for k in ("chosen", "unopposed")
    ]
    check(len(choice) == len(control) == 1 and choice != control, "No distinct initial choice")
    outcome = flight[-1]
    gap = float(outcome["nearest"])
    baseline = float(outcome["unopposed"])
    updates = [int(r["step"]) for r in flight if int(r["updates"]) > 0]
    check(gap > baseline > 0 and math.isfinite(gap), "Gap comparison failed")
    check(
        updates and updates[0] >= 120 and float(outcome["delta"]) > 0, "Missing delayed risk update"
    )

    trials = []
    for i in range(1, 6):
        rows_i = [x for x in fight if int(x["pass"]) == i]
        check(
            rows_i and all(x["missed"] in ("True", "False") for x in rows_i), f"Invalid attempt {i}"
        )
        release = next(x for x in rows_i if int(x["tick"]) >= 0 and float(x["observed"]) > 0)
        before = [x for x in rows_i if 0 <= int(x["tick"]) < int(release["tick"])]
        check(len(before) == int(release["tick"]), "Missing charge interval")
        seconds = float(release["observed"])
        check(abs(seconds - len(before) / 24) < 0.001, "Charge differs from recorded time")
        damage = round(float(before[0]["hp"]) - float(release["hp"]), 2)
        dodged = release["missed"] == "True"
        check(
            (damage == 0 if dodged else damage > 0) and dodged == (i == 3), f"Damage on attempt {i}"
        )
        estimate = float(before[-1]["predicted"])
        check(int(release["side"]) == (-1 if i == 4 else 1), "Wrong strafe direction")
        if i in (3, 5):
            check(
                int(before[-1]["samples"]) >= 2 and abs(estimate - trials[0]["seconds"]) < 0.001,
                "Timing history missing",
            )
            check(any(float(x["offset"]) > 0.1 for x in before), "No movement before release")
            check((abs(estimate - seconds) < 0.01) == dodged, "Delay did not beat the prediction")
        else:
            check(estimate == 0, "Prediction without matching movement history")
        trials.append(
            dict(
                strafe="left" if i == 4 else "right",
                seconds=seconds,
                predicted_seconds=estimate or None,
                damage=damage,
                dodged=dodged,
            )
        )
    return dict(
        capture="Local v0.24.0 Mac player, staged pulse and five scripted gamepad attempts. The monster's offensive cooldown is held for the test.",
        frames=len(frames),
        checks=checks,
        orion=dict(
            paths=15,
            horizon_seconds=2.4,
            replan_seconds=0.35,
            closest_distance_risk_off=baseline,
            closest_distance_risk_on=gap,
            first_update_step=updates[0],
            risk_weight_change=float(outcome["delta"]),
        ),
        sunbreaker=trials,
    )


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument(
        "directory", type=Path, help="BH_EVIDENCE folder from --voyager-qa --mind-check"
    )
    print(json.dumps(inspect(parser.parse_args().directory), indent=2))
