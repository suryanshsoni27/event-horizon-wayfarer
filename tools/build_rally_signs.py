"""Paint the coastal timing plates and sector signs onto the track's shared enamel atlas."""

from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources/WayfarerUI"
W, H = 768, 192
NAMES = [
    "Dry Dock",
    "Tideworks",
    "Spillway",
    "Salt Bend",
    "South Slip",
    "Relay Rise",
    "Signal Point",
    "Foundry Return",
]
TEAL = (21, 53, 59)
CREAM = (236, 226, 194)
ORANGE = (238, 129, 50)
INK = (27, 37, 34)


def font(size, condensed=True):
    return ImageFont.truetype(
        str(ROOT / ("BarlowCondensed-SemiBold.ttf" if condensed else "Barlow-Regular.ttf")), size
    )


def paint(index):
    im = Image.new("RGB", (W, H), TEAL)
    d = ImageDraw.Draw(im)
    d.rectangle((2, 2, W - 3, H - 3), outline=(117, 136, 126), width=3)
    for x in (12, W - 12):
        for y in (12, H - 12):
            d.ellipse((x - 4, y - 4, x + 4, y + 4), fill=(147, 148, 126))
            d.line((x - 2, y + 1, x + 2, y - 1), fill=(67, 72, 68), width=2)
    if index < 8:
        d.rectangle((23, 23, 152, 170), fill=ORANGE)
        d.text((87, 89), f"{index+1:02}", font=font(93), anchor="mm", fill=INK)
        d.text((181, 28), "PELAGOS  /  ROUTE CONTROL", font=font(27), fill=(163, 197, 182))
        d.text((179, 64), NAMES[index].upper(), font=font(70), fill=CREAM)
        d.line((182, 151, 735, 151), fill=ORANGE, width=4)
    else:
        if index == 8:
            d.rectangle((18, 19, 750, 172), fill=ORANGE)
            d.polygon([(32, 153), (86, 37), (139, 37), (83, 153)], fill=INK)
            d.polygon([(99, 153), (155, 37), (169, 37), (116, 153)], fill=INK)
            d.text((187, 20), "DAWNPORT  /  PELAGOS", font=font(35), fill=INK)
            d.text((183, 45), "COAST CUP", font=font(103), fill=INK)
            d.text((736, 156), "START   /   FINISH", font=font(22), anchor="rs", fill=INK)
        elif index == 9:
            d.text((28, 23), "SECTOR 05    /    SOUTH SLIP", font=font(32), fill=ORANGE)
            d.text((24, 58), "COASTAL SPLIT", font=font(85), fill=CREAM)
            for k in range(4):
                x = 630 + k * 24
                d.polygon([(x, 147), (x + 19, 69), (x + 31, 69), (x + 12, 147)], fill=ORANGE)
        elif index == 10:
            d.text(
                (32, 17), "PORT AUTHORITY    /    INDUSTRIAL WATERWORKS", font=font(26), fill=ORANGE
            )
            d.text((29, 52), "TIDAL ENGINE 07", font=font(80), fill=CREAM)
            d.line((31, 157, 732, 157), fill=ORANGE, width=4)
        else:
            d.text((30, 22), "DAWNPORT COASTAL ENGINEERING", font=font(28), fill=ORANGE)
            d.text((27, 55), "SIGNAL POINT", font=font(85), fill=CREAM)
    arr = np.asarray(im).astype(float)
    rng = np.random.default_rng(371 + index)
    stipple = rng.normal(0, 2.2, arr.shape[:2])[..., None]
    faded = 1 - 0.046 * np.exp(-np.arange(H)[:, None, None] / 24)
    for _ in range(22):
        x, y = int(rng.integers(W - 8)), int(rng.integers(H - 2))
        arr[y : y + 1, x : x + int(rng.integers(2, 11))] *= 0.66
    return Image.fromarray(np.uint8(np.clip(arr * faded + stipple, 0, 255)))


if __name__ == "__main__":
    out = Image.new("RGB", (W * 2, H * 6))
    for i in range(12):
        out.paste(paint(i), ((i % 2) * W, (i // 2) * H))
    out.save(ROOT / "CoastalRallySigns.png", optimize=True)
