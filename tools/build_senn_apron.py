"""Paint the UV layout of Senn’s sea-green service apron, webbing and folded towel."""

from PIL import Image, ImageDraw, ImageFont, ImageFilter
from pathlib import Path
import numpy as np

base = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources/FirstLight"
w, h = 768, 768
rng = np.random.default_rng(91571)
y, x = np.mgrid[0:h, 0:w]
field = (
    np.asarray(
        Image.fromarray(rng.integers(0, 255, (14, 12), dtype="uint8"))
        .resize((w, h), Image.Resampling.BICUBIC)
        .filter(ImageFilter.GaussianBlur(8))
    ).astype(float)
    / 255
    - 0.5
)
color = np.zeros((h, w, 3))
color[:] = [58, 108, 105]
grain = rng.normal(0, 1.8, (h, w))
weave = np.sin(np.pi * (x + y / 6)) * 3.5 + np.cos(y * np.pi / 1.75) * 2.4
nap = (grain + weave + field * 12)[:, :, None]
color += nap
color[:, 600:705] = np.array([159, 115, 72]) + nap[:, 600:705] * 0.9
color[:, 705:] = np.array([213, 201, 169]) + nap[:, 705:] * 1.1
im = Image.fromarray(np.uint8(np.clip(color, 0, 255)))
dr = ImageDraw.Draw(im)
for n in range(8):
    px = 717 + n * 6
    dr.line(
        [(px, 0), (px, h)], fill=(95, 126, 119) if n in [1, 2, 3, 6] else (185, 172, 144), width=2
    )


def line(path, fill, width=1):
    dr.line(path, fill=fill, width=width, joint="curve")


def dashed(path, fill, step=8):
    for p, q in zip(path, path[1:]):
        d = np.linalg.norm(np.array(q) - p)
        n = max(1, int(d / step))
        for k in range(n):
            a = np.array(p) + (np.array(q) - p) * (k / n)
            b = np.array(p) + (np.array(q) - p) * ((k + 0.49) / n)
            line([tuple(a), tuple(b)], fill, 1)


for a, b in [(10, 586), (601, 702)]:
    for offset in [5, 9]:
        for cx in [a + offset, b - offset]:
            line([(cx, 7), (cx, 760)], (46, 76, 71), 2)
            dashed([(cx + 2, 7), (cx + 2, 760)], (165, 161, 124), 6)
for cy in [15, 22, 744, 750]:
    line([(8, cy), (590, cy)], (51, 82, 79), 2)
    dashed([(11, cy + 2), (585, cy + 2)], (174, 170, 129), 7)


# Tobacco leather name tab, clean legible cotton wordmark and a machine-stitched patch pocket.
def font(name, size):
    mac = Path("/System/Library/Fonts/Supplemental") / name
    if mac.is_file():
        return ImageFont.truetype(str(mac), size)
    return ImageFont.truetype("DejaVuSansCondensed-Bold.ttf", size)


dr.rounded_rectangle(
    (323, 86, 548, 163), radius=8, fill=(157, 113, 72), outline=(105, 77, 54), width=3
)
for row in [94, 154]:
    dashed([(337, row), (531, row)], (219, 186, 135), 7)
dr.text(
    (435, 125),
    "SENN",
    font=font("DIN Alternate Bold.ttf", 53),
    fill=(48, 47, 38),
    anchor="mm",
    stroke_width=0,
)
dr.ellipse((328, 118, 337, 127), fill=(177, 146, 94))
dr.ellipse((536, 118, 545, 127), fill=(177, 146, 94))
dr.text(
    (293, 220),
    "SALTGLASS",
    font=font("DIN Condensed Bold.ttf", 65),
    fill=(204, 199, 161),
    anchor="mm",
)
dr.text(
    (297, 259),
    "H A R B O U R   C O F F E E",
    font=font("Arial Narrow Bold.ttf", 15),
    fill=(196, 190, 151),
    anchor="mm",
)
# The port's three tide lines are stitched in beside the chest seam.
for row in range(3):
    path = [(60 + i, 121 + row * 8 + 4 * np.sin(i * 0.106)) for i in range(80)]
    line(path, (201, 177, 128), 2)
pocket = [(107, 419), (492, 419), (477, 608), (417, 646), (180, 646), (120, 610), (107, 419)]
overlay = Image.new("RGBA", im.size)
dd = ImageDraw.Draw(overlay)
dd.polygon(pocket, fill=(15, 30, 26, 40))
im = Image.alpha_composite(im.convert("RGBA"), overlay).convert("RGB")
dr = ImageDraw.Draw(im)
line(pocket, (41, 75, 72), 5)
line([(111, 428), (488, 428)], (136, 148, 122), 3)
dashed([(118, 435), (132, 603), (183, 634), (412, 634), (463, 602), (481, 434)], (171, 166, 128))
for px in [117, 481]:
    dr.ellipse((px - 5, 423, px + 5, 433), fill=(167, 128, 77))
    dr.ellipse((px - 2, 425, px + 1, 428), fill=(198, 160, 98))
dr.line([(385, 436), (385, 621)], fill=(48, 79, 77), width=3)
dashed([(388, 438), (388, 618)], (143, 151, 121), 7)
im.save(base / "SennApron.jpg", quality=91, optimize=True, subsampling=0)

# A maritime block print on the kerchief. The recorder's separate faceplate occupies
# the bottom strip of the same texture, with the reels and selectors modeled above it.
w, h = 1024, 512
y, x = np.mgrid[:h, :w]
grain = (
    rng.normal(0, 2, (h, w))
    + 2.6 * np.sin(x * np.pi * 0.79 + y * 0.4)
    + 2 * np.cos(y * np.pi * 0.87)
)
rgb = np.array([146, 64, 49])[None, None, :] + grain[:, :, None]
im = Image.fromarray(np.uint8(np.clip(rgb, 0, 255)))
dr = ImageDraw.Draw(im)
for pos in [9, 18, 74, 90, 242, 260, 322, 336]:
    dr.line((0, pos, w, pos), fill=(192, 135, 104) if pos % 2 == 0 else (98, 65, 60), width=2)
for row, cy in enumerate([48, 131, 200, 292]):
    for col in range(-1, 15):
        px = col * 76 + (38 if row % 2 else 0)
        dr.polygon(
            [(px, cy - 18), (px + 13, cy), (px, cy + 18), (px - 13, cy)],
            outline=(211, 175, 134),
            width=2,
        )
        dr.line([(px, cy + 11), (px, cy - 9), (px + 8, cy - 2)], fill=(208, 171, 129), width=2)
        dr.arc((px - 6, cy - 3, px + 2, cy + 6), 55, 270, fill=(222, 187, 144), width=2)
        for off in [-25, 25]:
            dr.ellipse((px + off - 2, cy - 2, px + off + 2, cy + 2), fill=(184, 129, 96))
dr.rectangle((0, 356, 1024, 512), fill=(42, 71, 73))
dr.rounded_rectangle((17, 366, 1008, 502), radius=8, outline=(166, 139, 95), width=3)
dr.text(
    (51, 371),
    "PELAGOS   /   HYDROPHONE DIVISION",
    font=font("DIN Condensed Bold.ttf", 24),
    fill=(211, 209, 176),
)
dr.text((53, 407), "TIDE  •  07", font=font("DIN Alternate Bold.ttf", 50), fill=(227, 212, 167))
dr.text((650, 380), "FIELD RECORDER", font=font("DIN Condensed Bold.ttf", 29), fill=(211, 209, 176))
for i in range(20):
    cx = 640 + 14 * i
    dr.line((cx, 437, cx, 437 + (11 if i % 5 == 0 else 5)), fill=(225, 194, 133), width=2)
dr.arc((670, 420, 885, 482), 207, 333, fill=(220, 178, 111), width=3)
dr.line((770, 471, 824, 443), fill=(223, 90, 60), width=4)
im.save(base / "SennCounterDetails.jpg", quality=91, optimize=True, subsampling=0)

# Scattered corkscrews catch light along their arc. The same fibre height field drives
# a tangent-space normal map, so curls pick up a new highlight as the head turns.
w, h = 768, 256
curl = Image.new("L", (w, h), 17)
cd = ImageDraw.Draw(curl)
for row in range(-1, 26):
    for column in range(-1, 79):
        cx = column * 10 + (row % 2) * 5 + rng.uniform(-2.2, 2.2)
        cy = row * 10 + rng.uniform(-2.3, 2.3)
        radius = rng.uniform(3, 6.5)
        phase = rng.uniform(-1.5, 2.1)
        squash = rng.uniform(0.53, 0.89)
        path = []
        for angle in np.linspace(0, 2.75 * np.pi, 22):
            rr = radius * (1 - angle / (3.65 * np.pi))
            path.append((cx + rr * np.cos(angle + phase), cy + rr * np.sin(angle + phase) * squash))
        cd.line(path, fill=int(rng.uniform(75, 190)), width=2, joint="curve")
        cd.line(path[2:6], fill=int(rng.uniform(166, 221)), width=1)
height = np.asarray(curl.filter(ImageFilter.GaussianBlur(0.52))).astype(float) / 255
yy, xx = np.mgrid[0:h, 0:w]
grain = rng.normal(0, 1.3, (h, w))
color = (
    np.array([43, 33, 30])[None, None, :]
    + height[:, :, None] * np.array([60, 46, 37])[None, None, :]
    + grain[:, :, None]
)
Image.fromarray(np.uint8(np.clip(color, 0, 255))).save(
    base / "SennCoils.jpg", quality=91, optimize=True, subsampling=0
)
dy, dx = np.gradient(height)
norm = np.dstack((-dx * 2.65, dy * 2.65, np.ones_like(dx)))
norm /= np.linalg.norm(norm, axis=2, keepdims=True)
Image.fromarray(np.uint8(np.clip((norm * 0.5 + 0.5) * 255, 0, 255))).save(
    base / "SennCoilsNormal.png", optimize=True
)
