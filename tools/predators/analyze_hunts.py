"""Summarize end-of-frame intervals recorded with --voyager-qa --hunt-profile."""

import argparse
import csv
import json
import math
from pathlib import Path
from statistics import fmean, median


def distribution(values):
    v = sorted(values)
    n = len(v)
    if n < 2 or v[0] <= 0 or not all(map(math.isfinite, v)):
        raise ValueError("Insufficient or invalid timings")
    return {
        "samples": n,
        "median_ms": round(median(v), 2),
        "p95_ms": round(v[math.ceil(0.95 * n) - 1], 2),
        "p99_ms": round(v[math.ceil(0.99 * n) - 1], 2),
        "worst_ms": round(v[-1], 2),
        "one_percent_low_fps": round(1000 / fmean(v[-math.ceil(n * 0.01) :]), 2),
        "slower_than_30fps": sum(x > 1000 / 30 for x in v),
    }


def analyze(path):
    with path.open(newline="") as f:
        rows = list(csv.DictReader(f))
    report = {}
    for key, name in enumerate(("Briarwing", "Caldera Rex", "Veilfrost"), 1):
        series = [r for r in rows if int(r["realm"]) == key]
        if not series or float(series[-1]["seconds"]) < 8.5:
            raise ValueError(f"Missing end of {name} encounter")
        # Warm up on the approach. Include cast, recovery, and the delayed waves.
        series = [r for r in series if float(r["seconds"]) >= 1.5]
        impacts = [r for r in series if int(r["impacts"]) > 0]
        if not impacts:
            raise ValueError(f"No strike from {name}")
        start = float(impacts[0]["seconds"])
        report[name] = {
            "encounter": distribution([float(r["wall_ms"]) for r in series]),
            "first_second_of_impact": distribution(
                [float(r["wall_ms"]) for r in impacts if float(r["seconds"]) < start + 1]
            ),
            "first_impact_s": start,
        }
    return report


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("path", type=Path)
    print(json.dumps(analyze(parser.parse_args().path), indent=2))
