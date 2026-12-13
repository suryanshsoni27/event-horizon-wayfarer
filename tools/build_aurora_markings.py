"""Draw the original AURORA survey-launcher markings used on the flown airframe."""

from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

ART = Path(__file__).resolve().parents[1] / "UnityProject/Assets/Resources/WayfarerUI"


def main():
    im = Image.new("RGB", (1024, 512), "#e7e1d0")
    panel = Image.new("RGB", (256, 128), "#e7e1d0")
    d = ImageDraw.Draw(panel)

    def text(at, word, size, ink, regular=False):
        face = "Barlow-Regular.ttf" if regular else "BarlowCondensed-SemiBold.ttf"
        d.text(at, word, font=ImageFont.truetype(str(ART / face), size), anchor="mm", fill=ink)

    d.polygon([(7, 94), (38, 35), (60, 82), (40, 73), (33, 88)], fill="#d25b37")
    d.polygon([(23, 94), (55, 57), (70, 82), (55, 77)], fill="#283a44")
    text((163, 58), "AURORA", 42, "#263c48")
    text((159, 91), "ORBITAL SURVEY", 16, "#3a5056", True)
    im.paste(panel, (0, 0))
    panel = Image.new("RGB", (256, 128), "#22353c")
    d = ImageDraw.Draw(panel)
    text((81, 61), "A  /  03", 46, "#eee4c7")
    text((186, 59), "LIFT", 28, "#f5a967")
    d.rectangle((22, 102, 234, 106), fill="#d7653d")
    im.paste(panel, (0, 128))
    panel = Image.new("RGB", (256, 128), "#db773c")
    d = ImageDraw.Draw(panel)
    text((127, 45), "FLIGHT ARTICLE", 27, "#2a3132")
    text((127, 83), "SURVEY PROGRAM", 22, "#302e28", True)
    im.paste(panel, (0, 256))
    panel = Image.new("RGB", (256, 128), "#293e43")
    d = ImageDraw.Draw(panel)
    d.rectangle((0, 0, 12, 128), fill="#ea9151")
    text((69, 60), "LC", 42, "#f1d5ac")
    text((165, 59), "03", 75, "#faf1d6")
    text((130, 108), "PELAGOS  /  FLIGHT COMPLEX", 13, "#a4bcbb", True)
    im.paste(panel, (256, 0))
    panel = Image.new("RGB", (256, 128), "#dfccb0")
    d = ImageDraw.Draw(panel)
    text((124, 43), "AURORA RANGE", 29, "#273b42")
    text((126, 83), "GROUND SYSTEMS", 23, "#324950", True)
    d.rectangle((22, 103, 233, 107), fill="#a45f3c")
    im.paste(panel, (256, 128))
    panel = Image.new("RGB", (256, 128), "#d3c5aa")
    d = ImageDraw.Draw(panel)
    text((123, 53), "LOX  /  02", 39, "#334750")
    text((125, 93), "CRYOGENIC SERVICE", 16, "#384f57", True)
    im.paste(panel, (256, 256))
    im.save(ART / "AuroraHullMarks.png", optimize=True)


if __name__ == "__main__":
    main()
