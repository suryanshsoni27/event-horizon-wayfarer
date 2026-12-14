"""Bake the Line 3 timetable, industrial glazing labels and annealing-house identity."""

from PIL import Image, ImageDraw
import numpy as np
from build_lantern_prints import ROOT, lettering

BLACK = "#102937"
MILK = "#f7ead5"
BLUE = "#1a5e6b"
GOLD = "#ffb351"
TEAL = "#97eed2"

SIGNS = [
    ("03", "GLASSWORKS", "WEST LINE   /   LIFT TO PLATFORM", GOLD, BLACK),
    ("03", "LANTERN STEPS", "MARKET    •    WATERFRONT    •    PIER", TEAL, BLACK),
    ("W", "DAYBREAK GLASS", "COASTAL LENS FOUNDRY   /   EST. 2406", MILK, BLUE),
    ("01", "ANNEALING", "TURNING TABLE    /    HOT GLASS", BLACK, GOLD),
    ("02", "FERRY OPTICS", "KEEP THE BACK STAIRS LIT", MILK, "#8e402d"),
    ("04", "WARD LIGHTS", "EMERGENCY LANTERN    /    VOLUNTEERS", TEAL, BLUE),
    ("03", "WEST LINE", "ARRIVING    /    STAND CLEAR OF DOORS", MILK, BLACK),
    ("L", "GLASSWORKS", "PASSENGER LIFT    /    DOORS THIS SIDE", TEAL, BLUE),
    ("A", "KILN  04", "1100 C    /    SERVICE ACCESS ONLY", MILK, "#ae482c"),
    ("B", "KILN  15", "HOT END     /     BATCH  170", GOLD, BLACK),
    ("03", "BOARD HERE", "GLASSWORKS    /    DAYBREAK LOOP", BLACK, GOLD),
    ("09", "LENS  NINE", "OPTICAL LAB    /    MARINE BEACONS", MILK, BLUE),
    ("03", "LINE THREE", "THIS TRAIN RUNS ALL NIGHT", MILK, BLACK),
    ("04", "EASTBOUND", "WAY OUT    /    LANTERN STEPS", TEAL, BLACK),
    ("12", "VITREOUS", "QUAY GLASS & CRYSTAL    /    PELAGOS", MILK, BLUE),
    ("L", "UPPER LIFT", "GLASSWORKS  •  BOARD HERE", GOLD, BLACK),
]


def plaque(index):
    glyph, name, sub, fg, bg = SIGNS[index]
    panel = Image.new("RGB", (512, 256), bg)
    art = ImageDraw.Draw(panel)
    art.rounded_rectangle((8, 10, 504, 246), radius=16, outline=fg, width=3)
    art.rounded_rectangle((27, 43, 120, 132), radius=12, fill=fg)
    lettering(art, (73, 84), glyph, 63, bg, 72)
    lettering(art, (309, 83), name, 73, fg, 345)
    art.line((29, 154, 478, 154), fill=fg, width=3)
    if index == 12:
        art.line((48, 194, 464, 194), fill=TEAL, width=6)
        for x, title in ((53, "PIER"), (167, "STEPS"), (290, "GLASS"), (462, "CENTRAL")):
            art.ellipse((x - 10, 184, x + 10, 204), fill=GOLD, outline=bg, width=3)
            lettering(art, (x, 219), title, 19, fg, 65)
    else:
        lettering(art, (256, 194), sub, 30, fg, 448, True)
    for x in (22, 490):
        for y in (25, 230):
            art.ellipse((x - 3, y - 3, x + 3, y + 3), fill=BLACK, outline=BLUE)
    return panel


def main():
    atlas = Image.new("RGB", (2048, 1024))
    for i in range(16):
        atlas.paste(plaque(i), ((i % 4) * 512, (i // 4) * 256))
    rng = np.random.default_rng(3708)
    chips = np.asarray(atlas).astype(np.float32)
    chips += rng.normal(0, 3, (*chips.shape[:2], 1))
    Image.fromarray(np.uint8(chips.clip(0, 255))).save(
        ROOT / "FirstLight/GlassworksPrints.jpg", quality=93, subsampling=0, optimize=True
    )


if __name__ == "__main__":
    main()
