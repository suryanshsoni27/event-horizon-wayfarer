"""Paint original four-team Coast Cup numbers, back plates and warning labels."""

from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ART = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources/WayfarerUI"
TEAMS = [
    ("SURVEY", "06", "#f5d38c", "#303336"),
    ("BLUEFIN", "17", "#85d2ff", "#203b66"),
    ("CINDER", "42", "#ffd780", "#763820"),
    ("MISTRAL", "08", "#b6e3cc", "#29524a"),
]


def main():
    atlas = Image.new("RGB", (1024, 512), "#29343a")
    for col, (name, number, accent, panel) in enumerate(TEAMS):
        for row in range(4):
            tile = Image.new("RGB", (256, 128), panel)
            draw = ImageDraw.Draw(tile)

            def type_at(x, y, s, size, color, bold=True):
                face = "BarlowCondensed-SemiBold.ttf" if bold else "Barlow-Regular.ttf"
                draw.text(
                    (x, y),
                    s,
                    font=ImageFont.truetype(str(ART / face), size),
                    fill=color,
                    anchor="lm",
                )

            if col == 0:
                # The field unit carries the same identity on its bulkhead, side doors and roof.
                # The broad pale and signal-orange shapes remain legible in the chase camera.
                tile.paste("#304942", (0, 0, 256, 128))
                if row == 0:
                    draw.polygon([(0, 0), (119, 0), (92, 128), (0, 128)], fill="#e8dfc6")
                    draw.polygon([(111, 0), (124, 0), (97, 128), (84, 128)], fill="#d37a45")
                    type_at(7, 54, "06", 79, "#273530")
                    type_at(11, 110, "FIELD UNIT", 14, "#475647")
                    type_at(123, 42, "WAYFARER", 30, "#f3e7c9")
                    type_at(125, 71, "PE L A G O S", 16, "#e8b26d")
                    draw.line((125, 92, 238, 92), fill="#c2d0b6", width=2)
                elif row == 1:
                    draw.rounded_rectangle((3, 5, 252, 122), 12, outline="#b2bb9d", width=4)
                    type_at(15, 58, "06", 76, "#eee7ce")
                    draw.line((100, 26, 100, 98), fill="#cb7947", width=4)
                    type_at(111, 48, "SURVEY", 35, "#f1e9ce")
                    type_at(114, 81, "PE L A G O S", 17, "#e4aa67")
                elif row == 2:
                    draw.polygon([(0, 0), (83, 0), (40, 128), (0, 128)], fill="#cc6f3c")
                    for i in range(3):
                        x = 13 + i * 11
                        draw.line((x, 96, x + 24, 28), fill="#f0ce88", width=3)
                    type_at(86, 57, "06", 93, "#ede2c8")
                    type_at(88, 110, "SURFACE DIVISION", 16, "#e7ae6b")
                else:
                    draw.polygon([(15, 98), (62, 19), (109, 98)], fill="#ebb867")
                    type_at(53, 69, "!", 48, "#304942")
                    type_at(122, 48, "LIFT POINT", 25, "#eee6ce")
                    type_at(122, 78, "CHECK LOCK", 21, "#dfb981")
            elif row == 0:
                draw.polygon([(0, 0), (115, 0), (88, 128), (0, 128)], fill="#e8e5d8")
                type_at(8, 59, number, 85, "#243039")
                type_at(116, 46, name, 30, "#f5f0df")
                type_at(117, 77, "COAST CUP", 20, accent)
                draw.rectangle((119, 100, 227, 104), fill=accent)
            elif row == 1:
                draw.rectangle((6, 7, 250, 121), fill="#d0cbb4")
                draw.rectangle((12, 13, 244, 115), fill=panel)
                type_at(27, 52, number, 69, "#f7efdc")
                type_at(98, 52, name, 30, accent)
                type_at(30, 95, "PE L A G O S", 16, "#ede8d9", False)
                for x in (17, 238):
                    for y in (19, 108):
                        draw.ellipse((x - 3, y - 3, x + 3, y + 3), fill="#647078")
            elif row == 2:
                draw.polygon([(0, 0), (24, 0), (9, 128), (0, 128)], fill=accent)
                type_at(44, 45, "ELECTRIC  /  6×6", 23, accent)
                type_at(44, 79, "FIELD SYSTEMS", 23, "#eee9d9")
                for p in range(9):
                    x = 48 + p * 15
                    draw.rectangle((x, 102, x + 4, 114), fill=accent)
            else:
                draw.polygon([(26, 101), (75, 17), (120, 101)], fill=accent)
                type_at(67, 74, "!", 50, panel)
                type_at(126, 48, "LIFT POINT", 24, "#f4efdc")
                type_at(126, 79, "CHECK LOCK", 21, accent)
            atlas.paste(tile, (col * 256, row * 128))
    atlas.save(ART / "CoastRoverMarks.png", optimize=True)


if __name__ == "__main__":
    main()
