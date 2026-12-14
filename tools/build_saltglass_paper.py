"""Print Daybreak brass plaques, ferry labels and tide charts for the 4 by 4 game atlas."""

from pathlib import Path
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources"
INK = "#132b34"
FOAM = "#f9e9c6"
GOLD = "#f7bf62"
RUST = "#d65f3b"
TIDE = "#99d3c7"


def label(d, x, y, text, size=36, color=FOAM, anchor="mm"):
    font = ImageFont.truetype(str(ROOT / "WayfarerUI/BarlowCondensed-SemiBold.ttf"), size)
    d.text((x, y), text, fill=color, font=font, anchor=anchor)


def fly(d, x, y, color, scale=1):
    for s in [-1, 1]:
        d.polygon(
            [
                (x, y + scale * 10),
                (x + s * scale * 32, y - scale * 9),
                (x + s * scale * 63, y - scale * 9),
                (x + s * scale * 35, y),
                (x, y + scale * 22),
            ],
            fill=color,
        )


def enamel(index):
    field, text, edge = {
        1: ("#6e3326", FOAM, GOLD),
        2: (FOAM, INK, RUST),
        3: (INK, FOAM, TIDE),
        5: ("#0b514f", FOAM, GOLD),
        7: (RUST, FOAM, GOLD),
        8: (INK, TIDE, FOAM),
        9: (FOAM, INK, RUST),
        10: ("#b74a32", FOAM, INK),
        11: ("#095452", FOAM, GOLD),
        14: ("#225657", FOAM, GOLD),
        15: (INK, TIDE, FOAM),
    }.get(index, (INK, FOAM, GOLD))
    board = Image.new("RGB", (512, 256), field)
    d = ImageDraw.Draw(board)
    for v in (9, 16):
        d.rounded_rectangle((v, v, 512 - v, 256 - v), radius=17, outline=edge, width=2)
    if index <= 2:
        name, caption = [
            ("DAYBREAK", "ROASTERS    /    QUAY 05"),
            ("FERRY  NO. 9", "DEPARTURES    •    EAST PIER"),
            ("FIRST LIGHT", "OPEN FROM 05:15"),
        ][index]
        d.ellipse((224, 20, 288, 84), fill=edge)
        for j in range(3):
            d.line((218, 60 + j * 8, 294, 60 + j * 8), fill=field, width=4)
        fly(d, 254, 36, field, 0.6)
        label(d, 256, 130, name, 84, text)
        label(d, 256, 205, caption, 33, edge)
        for j in range(3):
            d.line((57, 38 + 13 * j, 194, 38 + 13 * j), fill=edge, width=2)
            d.line((318, 38 + 13 * j, 455, 38 + 13 * j), fill=edge, width=2)
    elif index in (3, 4):
        left = index == 3
        label(d, 39, 46, "ON THE BAR" if left else "FRESH TODAY", 39, text, "lm")
        label(d, 474, 46, "QUAY  /  05", 26, edge, "rm")
        d.line((39, 74, 470, 74), fill=edge, width=2)
        items = (
            [
                ("Dockside roast", "04"),
                ("Sea salt latte", "06"),
                ("Spiced kelp tea", "03"),
                ("Lemon tonic", "05"),
            ]
            if left
            else [
                ("Citrus braid", "04"),
                ("Lotus seed roll", "05"),
                ("Ferry lunch box", "08"),
                ("Apricot toast", "03"),
            ]
        )
        for k, (name, price) in enumerate(items):
            y = 97 + k * 36
            label(d, 42, y, name, 30, text, "lm")
            label(d, 469, y, price, 28, edge, "rm")
            for j in range(11):
                d.ellipse((254 + j * 15, y + 3, 257 + j * 15, y + 6), fill=edge)
    elif index in (5, 6, 7):
        label(
            d,
            256,
            51,
            ["FIRST LOT   /   QUAY 05", "NET  /  19", "NEEDLE GATE"][index - 5],
            32,
            edge,
        )
        label(d, 256, 131, ["DAWN ROAST", "TIDELING", "GOLD FIN"][index - 5], 79, text)
        label(
            d,
            256,
            202,
            ["FRESH ROASTED    /    250 g", "LINE CAUGHT    •    12/kg", "GILL BAY    •    09/kg"][
                index - 5
            ],
            30,
            text,
        )
    elif index in (8, 9, 10, 11):
        light = index in (8, 9)
        title = ["NO. 7    LOW TIDE", "THE CROSSING", "NORTH BEACH", "COURSE 03"][index - 8]
        cx = 304 if light else 156
        d.ellipse((cx - 90, 28, cx + 90, 208), fill=edge)
        for k in range(13):
            y = 118 + k * 4
            d.line((31, y, 481, y), fill=field, width=2)
        for k in range(6):
            pts = [(x, 128 + k * 9 + 11 * math.sin(x * 0.011 + k)) for x in range(27, 486, 3)]
            d.line(pts, fill=text, width=3)
        d.rectangle((24, 173, 488, 232), fill=field)
        label(d, 255, 205, title, 42, text)
        fly(d, cx - 17, 53, field, 0.8)
        fly(d, cx + 61, 70, text, 0.5)
        fly(d, 168, 85, text, 0.6)
    elif index in (12, 13, 14):
        label(d, 252, 45, ["SALTGLASS HOUSE", "FLOOR 05", "COFFEE HOUSE"][index - 12], 31, edge)
        label(d, 252, 129, ["N° 05", "TIDAL LAB", "ROASTERY"][index - 12], 99, text)
        label(
            d,
            252,
            207,
            ["NORTH TERRACE", "MARINE ACOUSTICS", "SEASONAL BLENDS"][index - 12],
            29,
            edge,
        )
    else:
        label(d, 37, 49, "05:46   /   TIDAL RANGE", 28, edge, "lm")
        label(d, 470, 49, "12.8 m", 25, text, "rm")
        for k in range(14):
            d.line((33 + k * 34, 79, 33 + k * 34, 224), fill="#3a4c4b")
        for k in range(6):
            d.line((33, 82 + k * 27, 475, 82 + k * 27), fill="#3a4c4b")
        for c, off in [(GOLD, 0), (TIDE, 44)]:
            d.line(
                [
                    (x, 146 + 38 * math.sin((x + off) * 0.036) + 17 * math.cos(0.021 * x))
                    for x in range(33, 473)
                ],
                fill=c,
                width=4,
            )
        d.line((271, 80, 271, 226), fill=FOAM, width=2)
    return board


def main():
    sheet = Image.new("RGB", (2048, 1024))
    for i in range(16):
        sheet.paste(enamel(i), (512 * (i % 4), 256 * (i // 4)))
    rng = np.random.default_rng(4506)
    grain = rng.normal(0, 2.9, (1024, 2048, 1))
    sheet = Image.fromarray(np.clip(np.asarray(sheet) + grain, 0, 255).astype(np.uint8))
    sheet.save(ROOT / "FirstLight/SaltglassPaper.jpg", quality=92, subsampling=0, optimize=True)


if __name__ == "__main__":
    main()
