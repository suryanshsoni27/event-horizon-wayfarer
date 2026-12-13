"""Print the Daybreak Mutual relief notices and the night-shift instrument fascia."""

import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources"
WIDTH, HEIGHT = 512, 256
CREAM, SEA, INK = "#f5e4bc", "#146158", "#10222c"
ORANGE, AQUA, GOLD = "#e06337", "#9be6ce", "#efae50"


def label(pen, text, x, y, size, color, width=462, small=False):
    file = "Barlow-Regular.ttf" if small else "BarlowCondensed-SemiBold.ttf"
    while True:
        face = ImageFont.truetype(str(ROOT / "WayfarerUI" / file), size)
        if pen.textlength(text, face) <= width or size <= 11:
            break
        size -= 1
    pen.text((x, y), text, anchor="mm", fill=color, font=face)


def wave(pen, center, radius, pigment):
    x, y = center
    pen.ellipse((x - radius, y - radius, x + radius, y + radius), outline=pigment, width=4)
    for offset in (0, 11, 22):
        stroke = [
            (x + t, y + offset + int(math.sin(t / 10) * 4)) for t in range(-radius + 9, radius - 8)
        ]
        pen.line(stroke, fill=pigment, width=3)
    pen.polygon([(x - 25, y - 10), (x - 5, y - 10), (x - 5, y - 34)], fill=pigment)
    pen.polygon([(x + 4, y - 10), (x + 26, y - 10), (x + 4, y - 40)], fill=pigment)


def notice(k):
    panels = [
        ("DAYBREAK MUTUAL", "QUAY CLINIC", "WARM MEALS   /   FIRST AID", SEA, CREAM),
        ("PUBLIC SERVICE", "SHELTER", "OPEN TO ALL   ·   NORTH PIER", ORANGE, CREAM),
        ("SALTGLASS CO-OP", "KEEP COOL", "PERISHABLES   /   12 TRAYS", CREAM, SEA),
        ("INTAKE   •   UNIT 7", "CELL NEEDED", "COOLING OFFLINE", INK, GOLD),
        ("DAYBREAK   •   OPEN", "POWER ON", "COLD STORE   /   03°", SEA, CREAM),
        ("A NOTE FROM THE CREW", "ALL HOME", "THANK YOU FOR THE WARNING", CREAM, SEA),
        ("HARBOR AUTHORITY", "LAST FERRY", "NORTH PIER    21:05", INK, CREAM),
        ("DAYBREAK AUCTION", "CLOSED", "NEXT LANDINGS   05:00", INK, CREAM),
        ("QUAY LAB   /   FIELD LOG", "PIER  07", "TIDE WIRE   ·   DO NOT ERASE", SEA, CREAM),
        ("HEAD   02   /   CONTROL", "REWIND", "MANUAL   •   REEL A", INK, GOLD),
        ("CARRIER / 19.4 kHz", "NO SIGNAL", "RECEIVER IN STANDBY", INK, ORANGE),
        ("SIGNAL OFFICE", "LINK LIVE", "LANTERN STEPS   /   RELAY 7", INK, AQUA),
        ("", "", "", INK, AQUA),
        ("OVERNIGHT SERVICE", "NIGHT SHIFT", "SOUNDINGS   /   ARCHIVE", INK, AQUA),
        ("DAYBREAK MUTUAL", "FOOD HALL", "MEALS UNTIL SUNSET", SEA, CREAM),
        ("NORTH PIER", "THANK YOU", "SAFE HARBOUR   /   PELAGOS", ORANGE, CREAM),
    ]
    top, middle, foot, background, foreground = panels[k]
    img = Image.new("RGB", (WIDTH, HEIGHT), background)
    pen = ImageDraw.Draw(img)
    if k == 12:
        for i in range(0, WIDTH, 24):
            pen.line((i, 0, i, 255), fill="#1a434a", width=1)
        for j in range(0, HEIGHT, 24):
            pen.line((0, j, 511, j), fill="#1a434a", width=1)
        for i in range(19, WIDTH, 8):
            t = i / WIDTH
            radius = 5 + (math.sin(12.7 * t) ** 8 * 0.6 + math.sin(28 * t) ** 10 * 0.4) * 101
            pen.line((i, 123 - radius, i, 123 + radius), fill=AQUA if i < 305 else SEA, width=3)
        pen.line((304, 29, 304, 221), fill=ORANGE, width=3)
        label(pen, "PLAY    /    09:00", 91, 27, 20, GOLD)
        label(pen, "07-A     19.4 kHz", 420, 227, 19, CREAM)
        return img
    pen.rounded_rectangle((12, 12, 499, 243), radius=11, outline=foreground, width=3)
    for x0 in (23, 488):
        for y0 in (23, 232):
            pen.ellipse((x0 - 3, y0 - 3, x0 + 3, y0 + 3), fill=foreground)
    label(pen, top, 256, 47, 24, foreground, 410, True)
    pen.line((50, 72, 461, 72), fill=foreground, width=2)
    if k in (0, 1, 2, 5, 8, 14, 15):
        wave(pen, (77, 136), 46, foreground)
        label(pen, middle, 302, 129, 87, foreground, 328)
    else:
        label(pen, middle, 256, 128, 91, foreground, 439)
    pen.line((50, 187, 461, 187), fill=foreground, width=2)
    label(pen, foot, 256, 210, 24, foreground, 413)
    return img


def main():
    canvas = Image.new("RGB", (4 * WIDTH, 4 * HEIGHT))
    for k in range(16):
        canvas.paste(notice(k), ((k % 4) * WIDTH, (k // 4) * HEIGHT))
    rgb = np.asarray(canvas).astype(np.float32)
    rng = np.random.default_rng(1034)
    y, x = np.indices(rgb.shape[:2])
    grain = rng.normal(0, 2.25, x.shape) + 1.8 * np.sin(y * 1.4) + 1.4 * np.sin(x * 0.67)
    scars = np.asarray(
        Image.fromarray(rng.integers(0, 255, (160, 310), dtype=np.uint8)).resize(
            canvas.size, Image.Resampling.BICUBIC
        )
    )
    rgb += grain[:, :, None] + np.maximum(scars.astype(float) - 194, 0)[:, :, None] * 0.15
    output = ROOT / "FirstLight/AftermathNotices.jpg"
    Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8)).save(
        output, quality=93, subsampling=0, optimize=True
    )


if __name__ == "__main__":
    main()
