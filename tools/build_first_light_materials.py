"""Pack the CC0 architectural surfaces used by the Saltglass House environment."""

from concurrent.futures import ThreadPoolExecutor
from hashlib import md5
from io import BytesIO
import json
from pathlib import Path
from urllib.request import Request, urlopen

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "UnityProject/Assets/Resources/FirstLight"
SOURCES = ("oak_wood_planks", "white_plaster_02", "rough_linen", "terrazzo_tiles")
SIZE = 768


def fetch(url):
    request = Request(url, headers={"User-Agent": "Wayfarer Saltglass environment art"})
    with urlopen(request, timeout=30) as source:
        return source.read()


def tile(name):
    data = json.loads(fetch("https://api.polyhaven.com/files/" + name))

    def image(key):
        entry = data[key]["1k"]["jpg"]
        value = fetch(entry["url"])
        if "md5" in entry and md5(value).hexdigest() != entry["md5"]:
            raise ValueError("Incomplete Poly Haven download for " + name + " " + key)
        return (
            Image.open(BytesIO(value)).convert("RGB").resize((SIZE, SIZE), Image.Resampling.LANCZOS)
        )

    with ThreadPoolExecutor(max_workers=3) as fetcher:
        base, normal, roughness = fetcher.map(image, ("Diffuse", "nor_gl", "Rough"))
    values = np.asarray(base, dtype=float)
    light = np.dot(values, [0.24, 0.62, 0.14])
    # Fabric dye and stone pigment are applied per mesh. Keep grain contrast without
    # imprinting the photographed material's original dye on every furnishing.
    gray = np.clip(
        172 + (light - np.median(light)) * (1.4 if name == "rough_linen" else 1.06), 38, 252
    )
    normalized = np.stack([gray] * 3, axis=-1)
    if name == "oak_wood_planks":
        normalized += (values - light[:, :, None]) * 0.54
    color = Image.fromarray(normalized.clip(0, 255).astype("uint8"))
    surface = Image.merge(
        "RGB", (normal.getchannel("R"), normal.getchannel("G"), roughness.getchannel("R"))
    )
    return color, surface


def main():
    ART.mkdir(parents=True, exist_ok=True)
    atlas, detail = (Image.new("RGB", (SIZE * 2, SIZE * 2)) for _ in range(2))
    with ThreadPoolExecutor(max_workers=4) as workers:
        for index, (color, channels) in enumerate(workers.map(tile, SOURCES)):
            at = ((index % 2) * SIZE, (1 - index // 2) * SIZE)
            atlas.paste(color, at)
            detail.paste(channels, at)
    atlas.save(ART / "SaltglassMaterials.jpg", quality=94, subsampling=0, optimize=True)
    detail.save(ART / "SaltglassSurface.jpg", quality=95, subsampling=0, optimize=True)


# The gallery, bathymetry and wayfinding are printed as physical objects inside the set.
def prints():
    from PIL import ImageDraw, ImageFont, ImageOps

    width, height = 384, 256
    sheet = Image.new("RGB", (width * 4, height * 4), (32, 46, 47))
    ui = ROOT / "UnityProject/Assets/Resources/WayfarerUI"
    bold = lambda n: ImageFont.truetype(str(ui / "BarlowCondensed-SemiBold.ttf"), n)
    plain = lambda n: ImageFont.truetype(str(ui / "Barlow-Regular.ttf"), n)
    media = ROOT / "docs/media"
    for i in range(16):
        tile = Image.new("RGB", (width, height), (230, 217, 186))
        draw = ImageDraw.Draw(tile)
        if i in (0, 1, 2):
            name = ("frontier-umbra.jpg", "frontier-launch.jpg", "frontier-worlds.jpg")[i]
            source = Image.open(media / name).convert("RGB")
            if i == 2:
                source = source.crop(
                    (source.width // 2, 0, source.width, int(source.height * 0.83))
                )
            tile.paste(ImageOps.fit(source, (352, 184)), (16, 15))
            draw.text(
                (15, 199), ("UMBRA", "DEPARTURES", "NIVALIS")[i], font=bold(31), fill="#263a3b"
            )
            draw.text((265, 219), "FIELD / 0" + str(i + 1), font=plain(13), fill="#645a46")
        elif i in (3, 11):
            draw.rectangle((0, 0, width, height), fill="#27666a")
            yy, xx = np.mgrid[0:height, 0:width]
            z = (
                yy
                + xx * 0.28
                + 15 * np.sin(xx * 0.036 + 0.9 * np.sin(yy * 0.016))
                + 6 * np.sin(xx * 0.018 + yy * 0.071)
            )
            mask = (z % 14) < 0.92
            arr = np.asarray(tile).copy()
            arr[mask] = [137, 185, 165]
            tile = Image.fromarray(arr)
            draw = ImageDraw.Draw(tile)
            draw.rectangle((0, 167, width, height), fill="#e8d9ad")
            draw.text(
                (16, 174), "PELAGOS" if i == 3 else "SALTGLASS", font=bold(50), fill="#214f54"
            )
            draw.text((231, 229), "PORT SURVEY  /  06", font=plain(14), fill="#4b5849")
        else:
            inks = [
                ("#244a4f", "#e7d9ae"),
                ("#f0dfbe", "#293d3b"),
                ("#905342", "#f2e5b8"),
                ("#263735", "#efe5ce"),
            ]
            bg, fg = inks[i % 4]
            draw.rectangle((0, 0, width, height), fill=bg)
            head, main, tail = {
                4: ("SALTGLASS HOUSE", "05", "RESIDENTIAL • WATERFRONT WING"),
                5: ("SALTGLASS HOUSE", "LIFT", "05  /  QUAY"),
                6: ("HARBOUR COFFEE WORKS", "FIRST LIGHT", "ESPRESSO  /  BAKERY"),
                7: ("FIRST LIGHT", "MENU", "FILTER    4     •     CORTADO    5"),
                8: ("DAWNPORT TRANSIT", "PORT QUAY", "FERRY  /  ARRIVALS"),
                9: ("PELAGOS / TIDE OFFICE", "06:42", "HIGH TIDE     +1.8 M"),
                10: ("SALTGLASS HOUSE", "WELCOME", "DAWNPORT   /   PELAGOS"),
                12: ("PORT AUTHORITY", "PILOT", "FIELD PASS   /   08"),
                13: ("FIRST LIGHT COFFEE", "DRIFT", "BOURBON  /  ROAST 02"),
                14: ("SEA WATCH", "SOUNDER", "PELAGOS HYDROGRAPHIC SERVICE"),
                15: ("QUAY TERMINAL", "A    →", "BERTH A   /   RELIEF FERRY"),
            }[i]
            draw.line((20, 28, 363, 28), fill=fg, width=3)
            draw.text((22, 39), head, font=plain(16), fill=fg)
            draw.text((17, 69), main, font=bold(72 if len(main) < 8 else 57), fill=fg)
            draw.line((20, 185, 363, 185), fill=fg, width=1)
            draw.text((21, 201), tail, font=plain(16), fill=fg)
        sheet.paste(tile, ((i % 4) * width, (i // 4) * height))
    sheet.save(ART / "SaltglassPrints.jpg", quality=94, subsampling=0, optimize=True)


if __name__ == "__main__":
    main()
    prints()
