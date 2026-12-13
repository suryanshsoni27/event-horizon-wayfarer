"""Paint Lantern 07's original two-sided albedo and panel-relief normal atlas."""

from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageOps

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "UnityProject/Assets/Resources/WayfarerUI"
WIDTH, SIDE = 2048, 512
rng = np.random.default_rng(7041)
cream, shell, steel, orange = "#ded6bf", "#c6beaa", "#555f63", "#d65b32"
ink, light = "#28373a", "#f3edd9"


def lettering(draw, center, text, size, color, reverse=False, condensed=True):
    font = ImageFont.truetype(
        str(ART / ("BarlowCondensed-SemiBold.ttf" if condensed else "Barlow-Regular.ttf")), size
    )
    l, t, r, b = font.getbbox(text, stroke_width=0)
    glyph = Image.new("L", (r - l + 4, b - t + 4))
    ImageDraw.Draw(glyph).text((2 - l, 2 - t), text, font=font, fill=255)
    if reverse:
        glyph = ImageOps.mirror(glyph)
    x, y = center
    draw.bitmap((int(x - glyph.width / 2), int(y - glyph.height / 2)), glyph, fill=color)


def flank(reverse):
    picture = Image.new("RGB", (WIDTH, SIDE), cream)
    relief = Image.new("L", picture.size, 135)
    d, h = ImageDraw.Draw(picture), ImageDraw.Draw(relief)
    # The angle of the red band follows the cockpit sill, then turns up around the tail.
    d.polygon(
        [
            (0, 108),
            (281, 119),
            (553, 139),
            (814, 212),
            (1049, 262),
            (1405, 266),
            (1610, 241),
            (1877, 229),
            (2048, 232),
            (2048, 289),
            (1852, 283),
            (1615, 311),
            (1415, 340),
            (1030, 343),
            (799, 276),
            (534, 200),
            (277, 169),
            (0, 161),
        ],
        fill=orange,
    )
    d.polygon(
        [
            (0, 388),
            (350, 369),
            (518, 384),
            (941, 408),
            (1194, 404),
            (1441, 373),
            (1760, 356),
            (2048, 367),
            (2048, 512),
            (0, 512),
        ],
        fill="#707977",
    )
    d.line(
        [
            (0, 389),
            (350, 369),
            (518, 384),
            (941, 408),
            (1194, 404),
            (1441, 373),
            (1760, 356),
            (2048, 367),
        ],
        fill="#39474b",
        width=5,
    )
    # Matte cockpit tub and dorsal anti-glare paint sit underneath the transparent windshield.
    d.polygon(
        [(951, 0), (1789, 0), (1736, 59), (1563, 151), (1250, 149), (1082, 115)], fill="#344347"
    )
    d.polygon([(1241, 0), (1938, 0), (1831, 53), (1720, 67), (1630, 95)], fill="#2c3b40")
    outlines = [
        [(69, 3), (80, 105), (111, 165), (177, 189), (208, 321), (160, 384)],
        [
            (315, 0),
            (323, 75),
            (366, 132),
            (413, 164),
            (431, 232),
            (412, 302),
            (466, 383),
            (475, 512),
        ],
        [
            (498, 12),
            (513, 88),
            (575, 131),
            (661, 137),
            (717, 170),
            (735, 284),
            (712, 343),
            (747, 403),
            (763, 512),
        ],
        [
            (809, 0),
            (808, 94),
            (845, 132),
            (985, 143),
            (1018, 176),
            (1009, 323),
            (964, 384),
            (969, 512),
        ],
        [(972, 0), (991, 97), (1051, 137), (1122, 151)],
        [(1131, 154), (1190, 179), (1204, 248), (1175, 343), (1213, 401), (1230, 512)],
        [(1320, 64), (1355, 113), (1452, 142), (1524, 153), (1563, 201)],
        [(1567, 150), (1614, 169), (1653, 203), (1652, 280), (1625, 326), (1669, 363), (1718, 512)],
        [(1782, 59), (1799, 105), (1845, 163), (1901, 202), (1924, 309), (1973, 371)],
        [(0, 334), (203, 320), (407, 305), (580, 306), (711, 344)],
        [(1201, 340), (1371, 357), (1470, 341), (1532, 339), (1618, 325)],
    ]
    for seam in outlines:
        d.line([(x, y + 2) for x, y in seam], fill="#e6dec5", width=3)
        d.line(seam, fill="#787e77", width=2)
        h.line(seam, fill=55, width=3)

    def hatch(poly):
        closed = poly + [poly[0]]
        d.line(closed, fill=ink, width=5)
        d.line([(x + 2, y - 2) for x, y in closed], fill="#b2ad96", width=2)
        h.line(closed, fill=47, width=5)
        for x, y in poly:
            d.ellipse((x - 3, y - 3, x + 3, y + 3), fill="#626862")
            d.line((x - 2, y, x + 2, y), fill=light)
            h.ellipse((x - 3, y - 3, x + 3, y + 3), fill=175)

    hatch(
        [(1060, 180), (1108, 166), (1151, 178), (1160, 210), (1148, 239), (1091, 240), (1068, 225)]
    )
    hatch([(750, 144), (779, 125), (894, 137), (929, 157), (925, 249), (896, 267), (768, 242)])
    hatch([(1687, 295), (1737, 279), (1798, 280), (1825, 307), (1803, 342), (1704, 346)])
    # Broad ventilator on the cheek, transition strips and contrasting quick-release buckles.
    for x in range(1707, 1798, 10):
        y = 298 - int((x - 1707) * 0.06)
        d.line((x, y, x + 7, y + 23), fill=ink, width=5)
        d.line((x + 3, y, x + 10, y + 23), fill="#acb3ab", width=2)
        h.line((x, y, x + 7, y + 23), fill=62, width=5)
    for x, y in [(765, 162), (898, 178), (1091, 197), (1696, 310), (1422, 361)]:
        d.rounded_rectangle(
            (x - 6, y - 8, x + 6, y + 9), radius=2, fill=ink, outline=light, width=1
        )
        d.rectangle((x - 3, y - 4, x + 3, y + 4), fill="#d18c4a")
        h.rectangle((x - 5, y - 6, x + 5, y + 7), fill=193)
    # Rubber fastener rings, metallic heads and flaked paint, all sized in engineering scale.
    for seam in outlines:
        for a, b in zip(seam, seam[1:]):
            dx, dy = b[0] - a[0], b[1] - a[1]
            length = np.hypot(dx, dy)
            for advance in np.arange(14, length - 8, 36):
                x = int(a[0] + dx * advance / length + 5)
                y = int(a[1] + dy * advance / length)
                d.ellipse((x - 2, y - 2, x + 2, y + 2), fill="#747a73")
                d.point((x - 1, y - 1), fill=light)
    # Port faces left in an elevation view. UV orientation is corrected separately on both sides.
    # Keep the medical identifier forward of the lift duct, visibly above the keel.
    d.polygon(
        [(1252, 220), (1485, 214), (1521, 235), (1511, 297), (1263, 305), (1237, 286)],
        fill="#e7e1ce",
    )
    lettering(d, (1372, 255), "07", 93, ink, reverse)
    lettering(d, (1376, 293), "LANTERN", 15, ink, reverse, False)
    emblem = (1558, 241)
    for angle in (0, 60, 120):
        theta = np.deg2rad(angle)
        a = np.array([np.cos(theta), np.sin(theta)]) * 33
        b = np.array([-np.sin(theta), np.cos(theta)]) * 9
        d.polygon([tuple(emblem + v) for v in [-a - b, a - b, a + b, -a + b]], fill="#fff5d2")
    d.ellipse((1553, 236, 1563, 246), fill="#ba512a")
    lettering(d, (676, 164), "DAWNPORT  /  SAR", 27, ink, reverse)
    lettering(d, (918, 313), "RESCUE", 27, light, reverse)
    lettering(d, (1739, 262), "NO STEP", 12, ink, reverse)
    lettering(d, (666, 330), "FIELD SERVICE", 13, ink, reverse)
    for j in range(5):
        x = 1194 + j * 12
        d.polygon([(x, 288), (x + 7, 288), (x + 14, 299), (x + 7, 299)], fill="#603426")
    for _ in range(2900):
        x, y = int(rng.integers(0, WIDTH)), int(rng.integers(0, SIDE))
        if y < 100 and 970 < x < 1800:
            continue
        w = int(rng.integers(1, 9))
        c = picture.getpixel((x, y))
        shade = np.array([159, 149, 129]) if c[0] > 170 else np.array([184, 174, 148])
        m = round(float(rng.uniform(0.16, 0.58)), 2)
        mark = tuple(np.clip(np.array(c) * (1 - m) + shade * m, 0, 255).astype(int))
        d.line((x, y, x + w, y - 1), fill=mark, width=1)
    data = np.array(picture, dtype=np.float32)
    coarse = np.asarray(
        Image.fromarray(rng.integers(0, 255, (20, 64), dtype=np.uint8)).resize(
            picture.size, Image.Resampling.BICUBIC
        ),
        dtype=float,
    )
    noise = rng.normal(0, 1.4, (SIDE, WIDTH)) + (coarse - 128) * 0.035
    image = Image.fromarray(np.uint8(np.clip(data + noise[:, :, None], 0, 255)))
    return image, relief


def main():
    albedo = Image.new("RGB", (WIDTH, SIDE * 2))
    height = Image.new("L", albedo.size)
    for port in (True, False):
        paint, panels = flank(port)
        if not port:
            paint = ImageOps.flip(paint)
            panels = ImageOps.flip(panels)
        at = (0, 0 if port else SIDE)
        albedo.paste(paint, at)
        height.paste(panels, at)
    albedo.save(ART / "LanternMark.png", optimize=True)
    height = height.resize((1024, 512), Image.Resampling.LANCZOS)
    dy, dx = np.gradient(np.array(height, dtype=np.float32) / 255)
    normal = np.stack((-dx * 3, dy * 3, np.ones_like(dx)), axis=-1)
    normal /= np.linalg.norm(normal, axis=-1)[:, :, None]
    Image.fromarray(np.uint8((normal * 0.5 + 0.5) * 255)).save(
        ART / "LanternHullNormal.png", optimize=True
    )


if __name__ == "__main__":
    main()
