"""Bake the original fleet typography, control panels and identification labels."""

from pathlib import Path
from PIL import Image, ImageFont, ImageDraw

UI = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources/WayfarerUI"
atlas = Image.new("RGB", (2048, 1024), "#121c21")
ink = "#122129"
chalk = "#f2ead1"
orange = "#ff7939"
ice = "#9be5e4"
silver = "#b0c4bd"


def font(n):
    return ImageFont.truetype(str(UI / "BarlowCondensed-SemiBold.ttf"), n)


def tile(i, bg=ink):
    global d, sheet
    sheet = Image.new("RGB", (512, 256), bg)
    d = ImageDraw.Draw(sheet)
    return sheet


def place(i):
    atlas.paste(sheet, ((i % 4) * 512, (i // 4) * 256))


def type_at(x, y, s, n, col=chalk):
    d.text((x, y), s, font=font(n), fill=col, anchor="lm")


def stripe(y):
    for i in range(8):
        a = 34 + i * 21
        d.polygon([(a, y), (a + 12, y), (a + 19, y - 15), (a + 7, y - 15)], fill=orange)


def panel(i, bg=ink):
    tile(i, bg)
    d.rounded_rectangle((14, 15, 497, 240), 13, outline="#698181", width=3)


def main():
    panel(0)
    type_at(26, 111, "06", 171)
    d.line((219, 42, 219, 214), orange, width=7)
    type_at(244, 76, "MERIDIAN", 58)
    type_at(248, 139, "SURVEY  /  PELAGOS", 30, silver)
    type_at(248, 192, "WAYFARER   •   6 × 6", 29, orange)
    place(0)
    tile(1, "#e7e2ce")
    type_at(20, 113, "06", 187, ink)
    d.rectangle((228, 32, 248, 213), fill=orange)
    type_at(268, 86, "FIELD UNIT", 51, ink)
    type_at(268, 149, "DAWNPORT", 39, ink)
    type_at(268, 194, "M  /  R      20   06", 26, ink)
    place(1)
    tile(2)
    type_at(27, 77, "W A Y F A R E R", 72)
    type_at(32, 164, "MERIDIAN     /     SURFACE OPERATIONS", 29, ice)
    d.line((32, 204, 465, 204), orange, width=9)
    place(2)
    panel(3)
    stripe(66)
    type_at(241, 54, "SERVICE    02", 36, silver)
    type_at(29, 127, "THERMAL LOOP", 64)
    type_at(34, 198, "PRESSURE SEAL      •      KEEP CLEAR", 31, orange)
    place(3)
    panel(4, "#071419")
    type_at(33, 44, "TRAVEL", 33, ice)
    type_at(402, 44, "06", 31, orange)
    for j in range(3):
        y = 85 + j * 54
        for x in (32, 390):
            d.rounded_rectangle((x, y, x + 89, y + 31), 7, fill="#234852")
            for k in range(6):
                d.rectangle((x + 6 + k * 13, y + 6, x + 12 + k * 13, y + 24), fill="#427580")
        d.line((130, y + 15, 381, y + 15), "#3d7278", 3)
        d.line((228, y + 15, 285, y + 15), ice, 4)
    d.line((256, 81, 256, 228), ice, 4)
    place(4)
    panel(5, "#071419")
    for j in range(10):
        x = 24 + 48 * j
        d.line((x, 40, x, 213), "#24404a", 2)
    for j in range(5):
        d.line((29, 38 + 46 * j, 484, 38 + 46 * j), "#24404a", 2)
    d.rounded_rectangle((27, 26, 238, 62), 4, fill="#071419")
    type_at(35, 43, "STEERING", 32, ice)
    type_at(368, 46, "6 × 6", 32, orange)
    d.polygon(((256, 178), (276, 210), (256, 201), (236, 210)), fill=orange)
    for x, label in ((41, "D"), (91, "R"), (368, "BRAKE")):
        d.rectangle((x - 7, 170, x + 24 if x < 100 else x + 91, 211), fill="#071419")
        type_at(x, 190, label, 31)
    place(5)
    panel(6, "#06151b")
    type_at(31, 40, "MERIDIAN     /     SURFACE", 25, ice)
    type_at(391, 40, "M 06", 25, orange)
    for k in range(36):
        x = 37 + k * 12
        d.line((x, 199 if k % 5 else 193, x, 211), silver, 3)
    place(6)
    panel(7)
    type_at(29, 87, "D A W N P O R T", 56)
    type_at(33, 169, "FLEET     /     COASTAL TRANSIT", 34, ice)
    place(7)
    for i, (number, label, col) in enumerate(
        [
            ("28", "AIRPORT", ice),
            ("11", "COURIER", orange),
            ("07", "NIGHT LINE", ice),
            ("36", "WAYFARER", orange),
            ("12", "COLD CHAIN", ice),
            ("24", "CARGO", orange),
            ("03", "COAST CUP", ice),
            ("52", "EXPRESS", orange),
        ]
    ):
        panel(8 + i)
        type_at(41, 119, number, 155)
        d.line((218, 48, 218, 202), col, 7)
        type_at(242, 92, label, 43 if len(label) > 8 else 50)
        type_at(245, 157, "PELAGOS", 34, col)
        place(8 + i)
    atlas.save(UI / "MotorPrint.png", optimize=True)


if __name__ == "__main__":
    main()
