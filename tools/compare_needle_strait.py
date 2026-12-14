"""Validate player captures and make an offline, matched comparison with original frames."""

import argparse
from base64 import b64encode
import csv
import json
import math
from pathlib import Path
from PIL import Image, ImageStat

MARKS = {
    "horizon": "Needle Gate at dawn",
    "storm": "Squall over the strait",
    "panes": "Looking through Saltglass",
    "home": "Saltglass House",
    "street": "Daybreak threshold",
    "rain": "Rain at the crossing",
    "cafe": "Daybreak counter",
    "quay": "North Pier",
    "oran": "Oran Vale",
    "senn": "Senn",
    "daya": "Daya Pell",
    "stair": "Lantern Steps",
    "square": "Signal Exchange",
    "square-night": "Last train",
    "relief": "Nine Minutes of Light",
    "receivers": "The Last Ferry",
}
EXTRA = {
    "pilot": "Pilot at the railing",
    "rivulets": "Inside the storm window",
    "foundry": "Daybreak Glass",
}
STOPS = {
    "apartment": "Saltglass",
    "cafe": "Daybreak",
    "relief-plaza": "Plaza / relief",
    "wire-plaza": "Plaza / receivers",
}


def validate_marks(folder, tour=False):
    marks = {}
    for name in list(MARKS) + (list(EXTRA) if tour else []):
        shot = folder / f"glass-{name}.jpg"
        tag = json.loads(shot.with_suffix(".json").read_text())
        if tag["id"] != name or not 5 < tag["fov"] < 130 or not 0 <= tag["front"] <= 1:
            raise ValueError(f"Invalid camera mark {name}")
        with Image.open(shot) as image:
            if image.size != (1920, 1080):
                raise ValueError(f"Unexpected size for {shot}")
            small = image.resize((96, 54))
            if ImageStat.Stat(small.convert("L")).stddev[0] < 6:
                raise ValueError(f"Lost contrast at {shot}")
            if sum(r > 215 and b > 215 and g < 50 for r, g, b in small.getdata()) > 30:
                raise ValueError(f"Check missing materials in {shot}")
        marks[name] = tag
    if tour:
        # A previous build passed mission and shader compilation tests with a bright
        # flare obscuring the pilot. Use designated non-solar views for this test.
        for file in ("glass-pilot.jpg", "firstlight-contact.png", "firstlight-cafe.png"):
            with Image.open(folder / file) as image:
                pixels = image.convert("RGB").resize((96, 54))
                hot = sum(r >= 247 and g >= 247 and b >= 239 for r, g, b in pixels.getdata())
                if hot > 96 * 54 * 0.015:
                    raise ValueError(f"Check visor bloom and exposure in {file}")
    return marks


def timings(folder):
    results = {}
    for name in STOPS:
        info = json.loads((folder / f"timing-{name}.json").read_text())
        vals = sorted(map(float, (folder / f"frames-{name}.csv").read_text().splitlines()))
        if len(vals) != 180 or not all(math.isfinite(t) and t > 0 for t in vals):
            raise ValueError(f"Frame population {folder} {name}")
        if abs(1000 * len(vals) / sum(vals) - info["fps"]) > 0.02:
            raise ValueError(f"Timing mismatch in {folder} {name}")
        counters = {}
        with (folder / f"counters-{name}.csv").open() as f:
            for row in csv.DictReader(f):
                n = int(row["reportedFrames"])
                counters[row["counter"]] = float(row["total"]) / n if n else None
        info["means"] = counters
        results[name] = info
    return results


def data(path):
    kind = "png" if path.suffix == ".png" else "jpeg"
    return f"data:image/{kind};base64," + b64encode(path.read_bytes()).decode("ascii")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--tour", type=Path)
    args = parser.parse_args()
    before, after = args.before, args.after
    marks = validate_marks(before)
    if marks != validate_marks(after):
        raise SystemExit("Camera, time or weather requests changed. Refusing the comparison.")
    for d in [before, after] + ([args.tour] if args.tour else []):
        checks = json.loads((d / "firstlight-checks.json").read_text())
        if not checks or not all(checks.values()):
            raise SystemExit(f"Unsuccessful player route in {d}")
    control, candidate = timings(before), timings(after)
    html = Path(__file__).with_name("needle_strait.html").read_text()
    pairs = []
    for name, title in MARKS.items():
        mark = marks[name]
        a, b = [data(p / f"glass-{name}.jpg") for p in (before, after)]
        minute = round(mark["minutes"])
        detail = f'{minute//60:02}:{minute%60:02} local  ·  {mark["fov"]:g}° vertical FOV  ·  {mark["front"]:.0%} weather front'
        pairs.append([title, detail, a, b])
    if args.tour:
        validate_marks(args.tour, True)
        for name, title in EXTRA.items():
            pairs.append(
                [
                    title,
                    "New view on the extended route",
                    None,
                    data(args.tour / f"glass-{name}.jpg"),
                ]
            )
        for name, title in {
            "balcony-storm": "Outside Saltglass",
            "lift": "The lift",
            "senn": "Senn and the recorder",
            "tram-ride": "Daya on Line 03",
            "glass-cast": "At the press",
            "glass-lantern": "Back at Lantern Steps",
            "contact": "Oran and the pilot · shared grip",
            "received": "Oran and the pilot · after transfer",
            "survey": "Survey rover",
            "cab": "Driver’s seat",
            "takeoff": "At the spaceport",
            "bridge": "Cutter bridge",
            "pelagos": "Pelagos from orbit",
            "station": "Spindle Relay",
            "umbra": "Approach to Umbra",
        }.items():
            pairs.append(
                [
                    title,
                    "Extended route · gameplay camera",
                    None,
                    data(args.tour / f"firstlight-{name}.png"),
                ]
            )
    rows = ""
    for name, title in STOPS.items():
        x, y = control[name], candidate[name]
        for prop in ("device", "width", "height", "quality"):
            if x[prop] != y[prop]:
                raise ValueError(f"Inconsistent {prop} for {title}")
        for version, t in (("Control", x), ("Candidate", y)):
            gpu = f"{t['meanGpuMs']:.2f}" if t["gpuSamples"] else "—"
            rows += f'<tr><td>{title}</td><td>{version}</td><td>{t["fps"]:.1f}</td><td>{t["medianMs"]:.2f}</td><td>{t["p95Ms"]:.2f}</td><td>{t["p99Ms"]:.2f}</td><td>{t["slowestPercentFps"]:.1f}</td><td>{gpu}</td></tr>'
    args.output.parent.mkdir(exist_ok=True, parents=True)
    args.output.write_text(html.replace("{{ROWS}}", rows).replace("{{PAIRS}}", json.dumps(pairs)))
    args.output.with_suffix(".json").write_text(
        json.dumps({"marks": marks, "before": control, "after": candidate}, indent=2)
    )
    print(f"Checked {len(marks)} matched pairs. Saved {args.output}")


if __name__ == "__main__":
    main()
