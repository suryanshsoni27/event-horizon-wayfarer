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

            if row == 0:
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
