"""Draw the canvas and copper binding on Oran Vale's signal-office vest."""

from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFont

RESOURCES = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources"
SIZE = 1024


def build():
    chart = Image.new("RGB", (SIZE, SIZE), "#24484e")
    draw = ImageDraw.Draw(chart)
    condensed = RESOURCES / "WayfarerUI/BarlowCondensed-SemiBold.ttf"

    def font(size):
        return ImageFont.truetype(str(condensed), size)

    def double_seam(bounds):
        x, y, h, k = bounds
        for j in range(y + 3, k - 3, 13):
            for line in (x, h):
                draw.line((line, j, line, j + 6), fill="#b6a77c", width=2)
        for j in range(x + 3, h - 3, 13):
            for line in (y, k):
                draw.line((j, line, j + 6, line), fill="#b6a77c", width=2)

    def rivet(x, y):
        for r, fill in [(11, "#13282c"), (9, "#d8a45a"), (6, "#91622e"), (2, "#edc07b")]:
            draw.ellipse((x - r, y - r, x + r, y + r), fill=fill)

    for c in (262, 762):
        draw.rounded_rectangle((c - 87, -36, c + 87, 325), radius=25, fill="#724128")
        draw.rounded_rectangle((c - 71, -31, c + 71, 306), radius=11, fill="#97552b")
        double_seam((c - 64, -11, c + 64, 292))
        draw.rounded_rectangle(
            (c - 79, 190, c + 79, 253), radius=10, fill="#13282c", outline="#d9a870", width=11
        )
        draw.rectangle((c - 39, 192, c + 39, 242), fill="#8a4c2e")
        rivet(c, 278)
        draw.rounded_rectangle((c - 154, 456, c + 154, 777), radius=26, fill="#152f37")
        draw.rounded_rectangle((c - 152, 458, c + 150, 767), radius=26, fill="#355458")
        double_seam((c - 137, 476, c + 137, 747))
        draw.rectangle((c - 27, 485, c + 27, 758), fill="#273e45")
        draw.polygon(
            [(c - 154, 449), (c + 154, 449), (c + 154, 557), (c, 593), (c - 154, 557)],
            fill="#1c343a",
        )
        draw.polygon(
            [(c - 153, 440), (c + 153, 440), (c + 153, 543), (c, 579), (c - 153, 543)],
            fill="#426369",
        )
        rivet(c, 541)
    draw.rounded_rectangle(
        (583, 314, 927, 415), radius=10, fill="#291e19", outline="#b08655", width=5
    )
    draw.rounded_rectangle((592, 322, 918, 405), radius=9, fill="#c09260")
    double_seam((602, 329, 907, 396))
    draw.text((754, 363), "ORAN  VALE", font=font(55), fill="#211a16", anchor="mm")
    draw.rounded_rectangle(
        (128, 312, 435, 410), radius=9, fill="#152e38", outline="#dec390", width=4
    )
    draw.text((294, 345), "SIGNAL  EXCHANGE", font=font(32), fill="#f2e6bf", anchor="mm")
    for index in range(15):
        x = 167 + index * 16
        radius = round(9.0 + np.cos(index * 1.55) * 6)
        draw.line(
            (x, 382 - radius, x, 382 + radius), fill="#ce9264" if index % 2 else "#6ec5bc", width=6
        )
    for j in range(3):
        x = 70 + j * 313
        draw.rounded_rectangle((x, 809, x + 252, 897), radius=15, fill="#162b33")
        draw.rectangle((x + 4, 820, x + 248, 881), fill="#70422b")
        row = 16 if j == 1 else 7
        for k in range(row):
            draw.rectangle((x + 11 + k * 14, 831, x + 20 + k * 14, 867), fill="#bb7950")
    draw.rectangle((467, 0, 557, SIZE), fill="#112c30")
    draw.rectangle((484, 0, 538, SIZE), fill="#0b191b")
    for j in range(0, SIZE, 13):
        draw.rectangle((493, j, 515, j + 6), fill="#be8953")
        draw.rectangle((509, j + 6, 531, j + 11), fill="#d1ad7d")
    for x in (478, 546):
        draw.line((x, 0, x, SIZE), fill="#83644c", width=4)
    draw.rounded_rectangle(
        (491, 270, 533, 348), radius=8, fill="#b7834d", outline="#694333", width=5
    )
    draw.rounded_rectangle(
        (498, 295, 525, 369), radius=8, fill="#263739", outline="#d0a771", width=4
    )

    y, x = np.mgrid[:SIZE, :SIZE]
    rng = np.random.default_rng(21778)
    nap = (
        rng.normal(0, 3.35, (SIZE, SIZE))
        + 2.35 * np.sin(x * 2.17 + y * 0.39)
        + 2 * np.cos(y * 2.35)
    )
    shade = (
        0.065 * np.sin(y / 78 + x / 31)
        + 0.04 * np.sin(x / 11 + y / 55)
        + 0.02 * np.cos(x / 9 - y / 36)
    )
    values = np.asarray(chart, dtype=float) * (1 + shade[:, :, None]) + nap[:, :, None]
    material = Image.fromarray(np.clip(values, 0, 255).astype("uint8"))
    material.save(
        RESOURCES / "FirstLight/ExchangeUniform.jpg", quality=95, subsampling=0, optimize=True
    )


if __name__ == "__main__":
    build()
