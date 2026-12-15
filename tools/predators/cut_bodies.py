"""Make a chaptered, silent contact reel from the live Unity inspection camera."""

import argparse
import json
from pathlib import Path
import subprocess
import tempfile

CAST = [
    "Moss Stalker",
    "Sporeback",
    "Thorn Matriarch",
    "Briarwing",
    "Dune Scorpion",
    "Glassback",
    "Sunbreaker",
    "Caldera Rex",
    "Rime Maw",
    "Rimecaller",
    "Glacier Titan",
    "Veilfrost",
]


def cut(source, output):
    checks = json.loads((source / "body-checks.json").read_text())
    if not checks.get("all_frames") or not all(v is True for v in checks.values()):
        raise ValueError("The capture failed body verification")
    metadata = [";FFMETADATA1", "title=Wayfarer / Creature Atlas / Twelve Forms"]
    count = 0
    for i, name in enumerate(CAST):
        family, slot = divmod(i, 4)
        key = str(3 * family + min(slot, 2)) + ("d" if slot == 3 else "")
        for field in ("actor", "assembly", "bone_lengths", "contact"):
            if not checks.get(field + "_" + key):
                raise ValueError(f"Missing {field} check for {name}")
        start = count
        count += 36 if slot < 2 else 60
        metadata.extend(
            ["[CHAPTER]", "TIMEBASE=1/24", f"START={start}", f"END={count}", f"title={name}"]
        )
    frames = source / "bodies"
    if sorted(p.name for p in frames.glob("*.jpg")) != [f"{n:06d}.jpg" for n in range(count)]:
        raise ValueError(f"Expected exactly {count} contiguous frames")
    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=output.parent) as d:
        meta = Path(d) / "chapters.txt"
        meta.write_text("\n".join(metadata) + "\n")
        result = Path(d) / "cut.mp4"
        ffmpeg = ["ffmpeg", "-nostdin", "-v", "error", "-xerror"]
        subprocess.run(
            ffmpeg
            + [
                "-framerate",
                "24",
                "-start_number",
                "0",
                "-i",
                frames / "%06d.jpg",
                "-f",
                "ffmetadata",
                "-i",
                meta,
                "-map",
                "0:v:0",
                "-map_metadata",
                "1",
                "-map_chapters",
                "1",
                "-an",
                "-c:v",
                "libx264",
                "-preset",
                "fast",
                "-crf",
                "18",
                "-threads",
                "6",
                "-pix_fmt",
                "yuv420p",
                "-movflags",
                "+faststart",
                result,
            ],
            check=True,
        )
        info = json.loads(
            subprocess.check_output(
                ["ffprobe", "-v", "error", "-of", "json", "-show_chapters", "-show_streams", result]
            )
        )
        video = info["streams"][0]
        if (
            int(video["nb_frames"]) != count
            or [c["tags"]["title"] for c in info["chapters"]] != CAST
        ):
            raise ValueError("Encoded chapter or frame mismatch")
        subprocess.run(ffmpeg + ["-i", result, "-f", "null", "-"], check=True)
        result.replace(output)
        print(f"{output.name}  {count} frames  {len(CAST)} chapters")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("source", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    cut(args.source, args.output)
