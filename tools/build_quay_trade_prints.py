"""Draw durable ceramic signs, auction boards and painted lettering for the Pelagos waterfront."""

from pathlib import Path
import math

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
FIRST_LIGHT = ROOT / "UnityProject/Assets/Resources/FirstLight"
FONTS = ROOT / "UnityProject/Assets/Resources/WayfarerUI"
W, H = 512, 256


def font(size, condensed=True):
    face = "BarlowCondensed-SemiBold.ttf" if condensed else "Barlow-Regular.ttf"
    return ImageFont.truetype(str(FONTS / face), size)


# Signs carry occupation and navigation legible to the street, with a common port seal.
def stamp(pen, x, y, size, ink):
    pen.arc((x, y, x + size, y + size), 0, 360, fill=ink, width=2)
    for i in range(3):
        row = y + size * (0.44 + 0.085 * i)
        path = [(x + 5 + j, row + 2.5 * math.sin(j / 5)) for j in range(int(size - 9))]
        pen.line(path, fill=ink, width=2)
    pen.line((x + size * 0.5, y + size * 0.16, x + size * 0.5, y + size * 0.39), fill=ink, width=2)


def tile(index):
    copy = (
        ("EAST TIDEWORKS", "TIDE CLOCK", "DAWNPORT  /  HARBOUR AUTHORITY"),
        ("SALTGLASS CO-OPERATIVE", "NET LOFT", "SAILMAKERS  ·  TWINE  ·  RIGGING"),
        ("DAWNPORT  /  WHOLESALE", "FISH EXCHANGE", "MORNING LANDINGS   04:30–08:45"),
        ("MARKET ROW  /  EST. 2194", "KEEL & KILN", "STONEWARE    ·    FIRECLAY"),
        ("WEST SLIP STORES", "CHANDLERY", "FITTINGS   /   ROPES   /   BUOYS"),
        ("DAYBREAK QUAY", "BREAD OFFICE", "STONEGROUND  /  BAKED AT FIRST LIGHT"),
        ("SALT COAST WORKS", "PUMP ROOM", "TIDAL SECTOR 5    ·    DAWNPORT"),
        ("PORT ENGINEERING", "SLIP No. 4", "REFIT  /  PRESSURE TESTS"),
        ("MORNING LANDINGS", "AUCTION 05", "GILLNET  ·  LINE  ·  PELAGIC"),
        ("HARBOUR COFFEE WORKS", "FIRST LIGHT", "ESPRESSO    /    PAN DOLCE"),
        ("HOUSE BLEND", "COFFEE No. 2", "EASTERN RIDGE  ·  WASHED"),
        ("TIDE OFFICE", "SHIFT BOARD", "PORT 06 / 05:42   ·   07:18"),
        ("DIRECTION DES QUAIS", "BERTH 14  →", "FLIGHT BERTH   /   TRANSIT"),
        ("PELAGOS", "FISH MARKET", "COLD STORE    /    CRATE EXCHANGE"),
        ("SHIPPING OFFICE", "NORTH PIER", "SOUNDINGS   ·   TALLY   ·   RATES"),
        ("SHAFT LEVEL", "TIDAL RANGE", "LOW WATER   /   SPRING HIGH"),
    )
    schemes = (
        ("#294942", "#e2cda1", "#a6412c"),
        ("#af5c3d", "#ffe2a3", "#683a30"),
        ("#d9cdaa", "#204b47", "#a44c35"),
        ("#345758", "#f4d6ab", "#83af9d"),
    )
    bg, fg, accent = schemes[(index * 3) % 4]
    im = Image.new("RGB", (W, H), bg)
    d = ImageDraw.Draw(im)
    head, body, foot = copy[index]
    d.rounded_rectangle((7, 7, W - 8, H - 8), 8, outline=fg, width=3)
    d.rounded_rectangle((13, 13, W - 14, H - 14), 5, outline=fg, width=1)
    for x in (18, W - 20):
        for y in (18, H - 20):
            d.ellipse((x - 2, y - 2, x + 2, y + 2), fill=accent)
    stamp(d, 25, 31, 35, fg)
    d.text((72, 35), head, font=font(23, False), fill=fg)
    d.line((27, 75, W - 28, 75), fill=fg, width=2)
    size = 90
    while d.textlength(body, font=font(size)) > W - 63:
        size -= 1
    d.text((W * 0.5, 135), body, font=font(size), anchor="mm", fill=fg)
    d.line((27, 188, W - 28, 188), fill=fg, width=3)
    d.text((27, 201), foot, font=font(21, False), fill=fg)
    if index == 15:
        # Ghost sign on the limewashed end wall. A hand-drawn surveying launch is registered
        # in two inks over an engraved chart, then worn with the same mineral scan as the plaster.
        im = Image.new("RGB", (W, H), "#c8b48d")
        d = ImageDraw.Draw(im)
        teal, red = "#425951", "#996446"
        for row in range(-2, 11):
            for col in range(-1, 16):
                x = col * 38 + ((row % 2) * 19)
                y = row * 27
                d.line((x, y, x + 38, y), fill="#c4aa84", width=1)
                d.line((x, y, x, y + 27), fill="#c4aa84", width=1)
        d.rectangle((10, 10, 501, 245), outline=teal, width=3)
        d.text((25, 16), "DAWNPORT CHANDLERY", font=font(46), fill=teal, stroke_width=0)
        d.line((28, 76, 483, 76), fill=red, width=3)
        for j in range(6):
            coords = [(x, 187 + j * 5 + 2.2 * math.sin(x / 14 + j)) for x in range(42, 467, 2)]
            d.line(coords, fill=teal, width=1)
        d.polygon(
            [(45, 163), (347, 159), (438, 137), (458, 135), (436, 160), (390, 183), (85, 181)],
            fill=teal,
        )
        d.line([(65, 161), (343, 157), (452, 132)], fill=red, width=4)
        d.polygon([(142, 159), (169, 137), (270, 135), (282, 156)], fill=red)
        d.polygon([(165, 136), (176, 111), (251, 110), (269, 135)], fill=teal)
        d.polygon([(176, 131), (181, 116), (201, 115), (200, 131)], fill="#c8b48d")
        d.polygon([(207, 131), (207, 115), (223, 115), (230, 130)], fill="#c8b48d")
        d.polygon([(235, 130), (229, 115), (249, 115), (256, 129)], fill="#c8b48d")
        d.line((162, 109, 256, 106), fill=teal, width=4)
        d.line((293, 158, 291, 87), fill=teal, width=4)
        d.line((291, 88, 346, 150), fill=teal, width=2)
        d.line((290, 93, 258, 151), fill=teal, width=1)
        d.polygon([(293, 88), (321, 91), (312, 99), (293, 96)], fill=red)
        d.text(
            (29, 210), "MARINE FITTINGS   •   SAILS   •   SUPPLY", font=font(21, False), fill=teal
        )
    # Weathering follows the original project's photographed plaster instead of synthetic dots.
    src = (
        Image.open(FIRST_LIGHT / "SaltglassMaterials.jpg").crop((768, 768, 1536, 1536)).convert("L")
    )
    grain = np.asarray(src.resize((W, H)), dtype=float)
    grain = np.roll(grain, (index * 37, index * 17), axis=(0, 1))
    rgb = np.asarray(im, dtype=float)
    stain = np.clip((grain - 125) / 100, 0, 1) * 0.045
    rgb = rgb * (0.94 + 0.07 * grain[:, :, None] / 174)
    rgb = rgb * (1 - stain[:, :, None]) + np.array([147, 129, 101]) * stain[:, :, None]
    return Image.fromarray(rgb.clip(0, 255).astype("uint8"))


def main():
    atlas = Image.new("RGB", (W * 4, H * 4))
    for i in range(16):
        atlas.paste(tile(i), (i % 4 * W, i // 4 * H))
    atlas.save(FIRST_LIGHT / "QuayTradePrints.jpg", quality=92, optimize=True, subsampling=0)


if __name__ == "__main__":
    main()
