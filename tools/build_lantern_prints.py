"""Illustrated enamel wayfinding, shop signs, timetables and instruments for Lantern Steps."""

from pathlib import Path
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources"
WIDTH, HEIGHT = 512, 256
INK = "#102c38"
CREAM = "#ffeac0"
GOLD = "#eca452"
LAGOON = "#58cbbe"
VERMILION = "#cb4936"


def font(size, regular=False):
    face = "Barlow-Regular.ttf" if regular else "BarlowCondensed-SemiBold.ttf"
    return ImageFont.truetype(str(ROOT / "WayfarerUI" / face), int(size))


def lettering(pen, point, content, height, ink, width, regular=False):
    while pen.textlength(content, font=font(height, regular)) > width:
        height -= 1
    pen.text(point, content, font=font(height, regular), fill=ink, anchor="mm")


def transmitter(pen, x, y, radius, ink):
    for i in range(1, 4):
        d = radius * i / 3
        for angle in (0, 180):
            pen.arc((x - d, y - d, x + d, y + d), angle - 58, angle + 58, fill=ink, width=4)
    pen.ellipse((x - 5, y - 5, x + 5, y + 5), fill=ink)
    pen.polygon([(x, y + 1), (x + 9, y + radius), (x - 9, y + radius)], fill=ink)


def enamel(index):
    names = (
        ("PUBLIC RELAY   /   07", "SIGNAL EXCHANGE", "MESSAGES   ·   DISPATCH   ·   SOUNDINGS"),
        ("UPPER DAWNPORT", "LANTERN STEPS", "EXCHANGE     /     SKY TRAM     /     HOMES"),
        ("HINTERLAND SPICES", "SUN FRUIT", "SWEET LEAF   ·   FLAME PEARS"),
        ("LANTERN PRESS", "THE DAILY TIDE", "PAPERS   /   MAPS   /   SECONDHAND BOOKS"),
        ("ASH QUARTER", "MOON GLASS", "LENSES   ·   OPTICS   ·   REPAIRS"),
        ("NIGHT KITCHEN", "SALT & EMBER", "SOUP   /   TEA   /   ROASTED KELP"),
        ("LINE   3", "WESTBOUND", "CENTRAL   /   AIRFIELD   /   OBSERVATORY"),
        ("DEPARTURES", "UPPER LOOP", "STEP FREE ACCESS AT BOTH ENDS"),
        ("DAYBREAK  /  07", "TRANSMISSIONS", "LOG A CARRIER AT THE DESK"),
        ("PUBLIC CHANNEL   /   01", "RELIEF INTAKE", "HOT MEALS   ·   SHELTER   ·   MEDICAL"),
        ("PRIVATE CHANNEL   /   09", "NIGHT ARCHIVE", "ACCESS BY REQUEST AFTER CURFEW"),
        ("CROSSING", "TIDE COURIER", "UPPER LOOP"),
        ("FIELD MONITOR", "ACOUSTIC LOG", "SECTOR 07"),
        ("HOME WATERS", "TWO MOONS", "OPEN AIR  /  20:00"),
        ("GOLDEN COAST", "PELAGOS", "SEASON OF GOLD"),
        ("SALTGLASS WARD", "ORBIT LAUNDRY", "WASH  ·  MEND  ·  PRESS"),
    )
    schemes = (
        (INK, CREAM, GOLD),
        ("#943833", CREAM, "#f6b857"),
        ("#fcc365", INK, VERMILION),
        ("#315454", CREAM, LAGOON),
        ("#234471", CREAM, "#99d9fd"),
        (VERMILION, CREAM, GOLD),
        (INK, CREAM, "#93d6ea"),
        (INK, GOLD, LAGOON),
        (INK, CREAM, GOLD),
        ("#913022", CREAM, GOLD),
        ("#172957", CREAM, "#76e2d2"),
        ("#f4c954", INK, VERMILION),
        ("#0b252b", LAGOON, CREAM),
        ("#173450", CREAM, VERMILION),
        ("#63b4b4", INK, CREAM),
        ("#35656e", CREAM, "#b7ece9"),
    )
    head, name, line = names[index]
    bg, fg, accent = schemes[index]
    image = Image.new("RGB", (WIDTH, HEIGHT), bg)
    pen = ImageDraw.Draw(image)
    pen.rounded_rectangle((11, 12, 501, 244), 17, outline=accent, width=3)
    pen.rounded_rectangle((17, 18, 495, 238), 14, outline=fg, width=1)
    if index == 7:
        lettering(pen, (113, 42), head, 26, fg, 169)
        pen.line((31, 67, 481, 67), fill=accent, width=2)
        for row, (time, stop, platform) in enumerate(
            [
                ("05:40", "CENTRAL", "1"),
                ("06:12", "AIRFIELD", "3"),
                ("06:24", "OBSERVATORY", "2"),
                ("06:30", "EASTERN RIDGE", "1"),
            ]
        ):
            y = 71 + row * 40
            pen.text((35, y), time, font=font(30), fill=fg)
            pen.text((142, y), stop, font=font(30), fill=CREAM)
            pen.text((421, y), "P " + platform, font=font(30), fill=accent)
    elif index == 12:
        for x in range(43, 484, 24):
            pen.line((x, 57, x, 203), fill="#214249")
        for y in range(58, 205, 16):
            pen.line((34, y, 482, y), fill="#214249")
        lettering(pen, (115, 38), "QUAY   /   RAW RETURN", 23, CREAM, 175)
        lettering(pen, (422, 38), "91.247", 26, fg, 114)
        for j in range(3):
            points = []
            for x in range(34, 482):
                pulse = 22 * math.exp(-(((x - 315 - j * 14) / 49) ** 2)) + 9 * math.exp(
                    -(((x - 146) / 13) ** 2)
                )
                y = 82 + j * 48 + (pulse + 1.5) * math.sin(0.65 * x + math.cos(x * 0.17) * 5 + j)
                points.append((x, y))
            pen.line(points, fill=GOLD if j == 1 else fg, width=2)
        lettering(pen, (126, 221), "HYDROPHONE  /  07", 19, fg, 208)
        pen.line((315, 56, 315, 203), fill=CREAM, width=1)
    elif index in (11, 13, 14):
        # Three illustrated prints. The skyline, wave and transit car are cut from solid inks.
        if index == 11:
            pen.line((12, 210, 493, 109), fill=INK, width=7)
            pen.line((12, 224, 493, 123), fill=INK, width=3)
            for x in range(196, 476, 13):
                h = math.sin(x * 0.17) * 17 + 44
                pen.rectangle((x, 213 - h, x + 10, 235), fill="#d98535")
            pen.rounded_rectangle((190, 67, 467, 155), 30, fill=CREAM, outline=INK, width=5)
            pen.line((197, 134, 461, 134), fill=VERMILION, width=13)
            for x in range(210, 437, 37):
                pen.rounded_rectangle((x, 85, x + 29, 119), 5, fill=INK)
            pen.text((30, 37), "WEST", font=font(66), fill=INK)
            pen.text((31, 99), "LINE   03", font=font(35), fill=VERMILION)
        elif index == 13:
            for i in range(48):
                x, y = 30 + (i * 59) % 447, 26 + (i * 79) % 195
                pen.ellipse((x, y, x + 2, y + 2), fill=CREAM)
            pen.ellipse((275, 24, 460, 209), fill=GOLD)
            pen.ellipse((233, 94, 352, 213), fill=VERMILION)
            for y in range(154, 232, 6):
                pen.line((226, y, 478, y), fill=bg, width=2)
            pen.text((30, 31), "TWO", font=font(61), fill=CREAM)
            pen.text((30, 88), "MOONS", font=font(61), fill=CREAM)
            pen.text((33, 170), "CINEMA   /   20:00", font=font(26), fill=GOLD)
        else:
            pen.ellipse((295, 35, 424, 165), fill="#ffd37c")
            for i, color in enumerate(("#51828b", "#375865", INK)):
                path = [
                    (x, 115 + 18 * i + 14 * math.sin(x / (38 - i * 4)) + 7 * math.sin(x / 12))
                    for x in range(21, 492)
                ]
                pen.polygon([(21, 222)] + path + [(491, 222)], fill=color)
            for j in range(5):
                pen.line(
                    [(x, 172 + 8 * j + 3 * math.cos(x / 14 + j)) for x in range(25, 484)],
                    fill="#77beb6",
                    width=1,
                )
            pen.text((32, 32), name, font=font(66), fill=CREAM)
    else:
        if index in (0, 8, 9, 10):
            transmitter(pen, 57, 55, 27, accent)
            transmitter(pen, 455, 55, 27, accent)
        else:
            for x in (50, 462):
                pen.polygon([(x, 30), (x + 13, 51), (x, 72), (x - 13, 51)], fill=accent)
        lettering(pen, (256, 55), head, 28, accent, 328, True)
        pen.line((32, 88, 480, 88), fill=fg, width=2)
        lettering(pen, (256, 135), name, 84, fg, 449)
        pen.line((32, 185, 480, 185), fill=fg, width=2)
        lettering(pen, (256, 209), line, 22, fg, 433, True)
    for x in (22, 490):
        for y in (23, 233):
            pen.ellipse((x - 3, y - 3, x + 3, y + 3), fill=INK, outline=CREAM)
    return image


def main():
    atlas = Image.new("RGB", (WIDTH * 4, HEIGHT * 4))
    for k in range(16):
        atlas.paste(enamel(k), ((k % 4) * WIDTH, (k // 4) * HEIGHT))
    pigment = np.asarray(atlas, dtype=float)
    rng = np.random.default_rng(34771)
    noise = rng.normal(0, 3.0, (*pigment.shape[:2], 1))
    atlas = Image.fromarray((pigment + noise).clip(0, 255).astype("uint8"))
    atlas.save(ROOT / "FirstLight/LanternGold.jpg", quality=94, subsampling=0, optimize=True)


if __name__ == "__main__":
    main()
