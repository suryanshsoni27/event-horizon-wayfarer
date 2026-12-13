"""Build the tileable packed abrasion, deposited dust and roughness map for Survey 06."""

import random
from pathlib import Path

from PIL import Image, ImageDraw

ART = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources/WayfarerUI"
SIZE = 512


def cloud(randomizer, samples):
    field = Image.frombytes("L", (samples, samples), randomizer.randbytes(samples * samples))
    surround = Image.new("L", (samples * 3, samples * 3))
    for x in range(3):
        for y in range(3):
            surround.paste(field, (x * samples, y * samples))
    return surround.resize(
        (SIZE, SIZE), Image.Resampling.BICUBIC, box=(samples, samples, samples * 2, samples * 2)
    )


def main():
    randomizer = random.Random(0xA516)
    scratches = Image.new("L", (SIZE, SIZE))
    draw = ImageDraw.Draw(scratches)
    for _ in range(120):
        x, y = randomizer.randrange(SIZE), randomizer.randrange(SIZE)
        length = randomizer.randint(4, 39)
        rise = randomizer.randint(-8, 9)
        strength = randomizer.randint(55, 163)
        marks = [
            (
                x + randomizer.randint(-5, 4),
                y + randomizer.randint(-3, 2),
                randomizer.uniform(0.3, 1),
            )
            for _ in range(randomizer.randrange(1, 4))
        ]
        for px, py, fraction in marks:
            for ox in (-SIZE, 0, SIZE):
                for oy in (-SIZE, 0, SIZE):
                    draw.line(
                        (
                            px + ox,
                            py + oy,
                            px + ox + round(length * fraction),
                            py + oy + round(rise * fraction),
                        ),
                        fill=strength,
                    )
    dust = Image.blend(cloud(randomizer, 9), cloud(randomizer, 41), 0.32)
    dust = dust.point(lambda x: max(0, min(255, (x - 64) * 1.52)))
    roughness = Image.blend(cloud(randomizer, 46), cloud(randomizer, 200), 0.43)
    Image.merge("RGB", (scratches, dust, roughness)).save(
        ART / "FieldRoverCoating.png", optimize=True
    )


if __name__ == "__main__":
    main()
