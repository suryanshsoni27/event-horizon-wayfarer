"""Place matched standalone-player captures side by side at the same scale."""

import argparse
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

FONTS = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources/WayfarerUI"
VIEWS = (
    ("apartment", "Saltglass House"),
    ("crossing", "The market crossing"),
    ("road", "Harbour drive"),
)


def compare(before, after, target, labels):
    width, height = 720, 405
    margin, gap = 22, 12
    stride = height + 45
    sheet = Image.new("RGB", (width * 2 + margin * 2 + gap, 80 + stride * len(VIEWS)), "#131b20")
    draw = ImageDraw.Draw(sheet)
    title = ImageFont.truetype(str(FONTS / "BarlowCondensed-SemiBold.ttf"), 29)
    caption = ImageFont.truetype(str(FONTS / "Barlow-Regular.ttf"), 21)
    for column, label in enumerate(labels):
        x = margin + (width + gap) * column
        draw.text((x, 13), label, font=title, fill="#f5eee0")
    for row, (shot, name) in enumerate(VIEWS):
        top = 57 + row * stride
        draw.text((margin, top), name, font=caption, fill="#c8d5d2")
        for column, folder in enumerate((before, after)):
            path = folder / f"firstlight-{shot}.png"
            with Image.open(path) as image:
                if image.size != (1920, 1080):
                    raise ValueError(f"Expected an uncropped 1080p gameplay frame at {path}")
                frame = image.convert("RGB").resize((width, height), Image.Resampling.LANCZOS)
                sheet.paste(frame, (margin + column * (width + gap), top + 31))
    sheet.save(target, quality=93, subsampling=0, optimize=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("before", type=Path)
    parser.add_argument("after", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument(
        "--labels", nargs=2, default=("v0.14   First Light", "v0.15   Tide Service")
    )
    args = parser.parse_args()
    compare(args.before, args.after, args.output, args.labels)


if __name__ == "__main__":
    main()
