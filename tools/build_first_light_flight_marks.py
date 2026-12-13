"""Draw the cutter's fitted identity plates, printed manuals, instruments and relay signs."""

import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ART = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources/WayfarerUI"
W, H = 384, 192
IVORY, INK, TEAL, ORANGE = "#e8dfc5", "#193337", "#85d5c6", "#da8852"


def main():
    sheet = Image.new("RGB", (W * 4, H * 4), INK)

    def panel(back):
        nonlocal im, d
        im = Image.new("RGB", (W, H), back)
        d = ImageDraw.Draw(im)

    def text(x, y, value, size, color, regular=False):
        family = "Barlow-Regular.ttf" if regular else "BarlowCondensed-SemiBold.ttf"
        d.text(
            (x, y), value, font=ImageFont.truetype(str(ART / family), size), fill=color, anchor="lm"
        )

    def store(col, row):
        sheet.paste(im, (col * W, row * H))

    def logo(x, y, size):
        def q(xx, yy):
            return x + size * xx, y + size * yy

        d.polygon([q(0, 0.81), q(0.45, 0.17), q(0.59, 0.31), q(0.30, 0.81)], fill=ORANGE)
        d.polygon([q(0.31, 0.81), q(0.66, 0.29), q(0.81, 0.45), q(0.55, 0.81)], fill=TEAL)
        d.ellipse([q(0.73, 0.13), q(0.95, 0.35)], fill=IVORY)

    im = d = None
    panel("#283e42")
    logo(12, 36, 103)
    text(121, 76, "FIRST LIGHT", 58, IVORY)
    text(123, 129, "PELAGOS  •  SURVEY SERVICE", 18, TEAL, True)
    d.line((122, 152, 353, 152), ORANGE, 4)
    store(0, 0)
    panel("#b76340")
    text(25, 63, "FL / 03", 71, IVORY)
    text(29, 142, "INSHORE SURVEY CUTTER", 24, "#23393a", True)
    store(1, 0)
    for col, row, num, name, small in [
        (2, 0, "01", "ARRIVAL", "AFT LOCK  /  WATCH YOUR STEP"),
        (3, 0, "02", "ENGINEERING", "AUXILIARY POWER  /  BUNKS"),
        (0, 1, "03", "FLIGHT DECK", "PILOTHOUSE  /  COMMAND"),
    ]:
        panel("#d5cfb7")
        d.rectangle((0, 0, 94, H), fill="#ab603e")
        text(9, 91, num, 73, IVORY)
        text(108, 72, name, 42, INK)
        d.line((109, 107, 358, 107), "#538179", 3)
        text(110, 143, small, 16, INK, True)
        store(col, row)
    panel("#112c30")
    text(15, 17, "PROPULSION  /  FEED CIRCUITS", 17, TEAL)
    for j in range(4):
        x = 23 + j * 55
        d.rounded_rectangle((x, 60, x + 25, 113), 6, outline=TEAL, width=2)
        d.line((x + 13, 114, x + 13, 142, 234, 142, 234, 91, 262, 91), fill=TEAL, width=2)
        d.rectangle((x + 4, 70 + j * 4, x + 20, 102), fill="#50746a")
    for k in range(5):
        d.rectangle((275, 53 + 18 * k, 349, 59 + 18 * k), fill="#385c57")
        d.rectangle((275, 53 + 18 * k, 315 + k * 7, 59 + 18 * k), fill=ORANGE if k == 3 else TEAL)
    text(17, 171, "LOOP A     B     C     D", 13, "#bbcab4")
    store(1, 1)
    panel("#0f272d")
    text(13, 14, "ATTITUDE  /  LOCAL FRAME", 16, TEAL)
    d.ellipse((82, 24, 229, 171), outline="#446864", width=2)
    for angle in range(0, 360, 15):
        a = math.radians(angle)
        r = 60 if angle % 45 == 0 else 67
        d.line(
            (
                155 + r * math.cos(a),
                98 + r * math.sin(a),
                155 + 72 * math.cos(a),
                98 + 72 * math.sin(a),
            ),
            fill=TEAL,
            width=2,
        )
    d.line((101, 98, 140, 98, 151, 108, 163, 108, 174, 98, 211, 98), fill=ORANGE, width=3)
    for j in range(5):
        y = 67 + j * 15
        d.line((140, y, 170, y), fill="#658882", width=2)
    text(253, 66, "NAV   /   03", 19, IVORY)
    text(253, 103, "STD FRAME", 16, TEAL)
    text(253, 138, "RELAY  A", 15, TEAL)
    store(2, 1)
    panel("#12262c")
    text(14, 15, "FLIGHT PLAN   /   SPINDLE", 18, TEAL)
    for x in range(13, 370, 18):
        d.line((x, 36, x, 176), fill="#233f43")
    for y in range(36, 178, 18):
        d.line((10, y, 370, y), fill="#233f43")
    for a in range(3):
        d.arc(
            (35 - a * 18, 47 - a * 14, 210 + a * 20, 222 + a * 14),
            200,
            351,
            fill="#698781",
            width=2,
        )
    points = [(38, 139), (132, 118), (209, 70), (285, 85), (334, 53)]
    d.line(points, fill=ORANGE, width=2)
    for i, (x, y) in enumerate(points):
        d.ellipse((x - 5, y - 5, x + 5, y + 5), outline=TEAL, width=2)
        if i:
            text(x + 8, y + 9, str(i), 12, IVORY)
    store(3, 1)
    for col in range(4):
        panel("#243e43")
        if col == 0:
            text(21, 57, "SPINDLE", 60, IVORY)
            text(23, 127, "PELAGOS ORBITAL RELAY", 26, TEAL)
        else:
            text(17, 72, "0" + str(col), 92, IVORY)
            text(146, 60, "APPROACH", 34, TEAL)
            text(148, 111, ["", "OUTER", "TRANSFER", "FINAL"][col], 27, IVORY)
        d.rectangle((20, 162, 358, 168), fill=ORANGE)
        store(col, 2)
    for col, name, job in [
        (0, "MARA VENN", "ENGINEERING  /  POWER"),
        (1, "IRI SAYE", "FLIGHT  /  WATCH OFFICER"),
    ]:
        panel("#273d40")
        logo(16, 29, 104)
        text(124, 64, name, 41, IVORY)
        text(127, 119, job, 19, TEAL)
        store(col, 3)
    panel("#c8c2a9")
    text(22, 40, "MANIFOLD  /  C", 32, INK)
    text(22, 95, "ISOLATE BEFORE ACCESS", 24, INK)
    for k in range(17):
        d.rectangle((20 + k * 20, 139, 31 + k * 20, 166), fill=INK if k % 2 else ORANGE)
    store(2, 3)
    panel("#333c38")
    for k in range(-3, 10):
        d.polygon(
            [(k * 63, 0), (k * 63 + 31, 0), (k * 63 - 86, H), (k * 63 - 117, H)], fill="#c69a58"
        )
    store(3, 3)
    sheet.save(ART / "FirstLightFlightMarks.png", optimize=True)


if __name__ == "__main__":
    main()
