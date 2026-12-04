"""Draw B-268 support evidence from the local GUGiK orthophoto."""
import json
from contextlib import ExitStack
from pathlib import Path

import numpy as np
import rasterio
from PIL import Image, ImageDraw, ImageFont
from rasterio.merge import merge

ROOT = Path(__file__).resolve().parents[4]
SOURCE = ROOT / "art-source/world/rail/dw671-line38/supports.authored.json"
OUT = ROOT / "artifacts/codex-b268-s25"


def main():
    info = json.loads(SOURCE.read_text(encoding="utf-8"))
    folder = ROOT / "Data/raw/gugik" / info["ortho_manifest"]
    files = sorted({pole["ortho_sheet"] for pole in info["authored_overrides"]})
    with ExitStack() as stack:
        sheets = [stack.enter_context(rasterio.open(folder / file)) for file in files]
        raster, transform = merge(sheets, bounds=(758723, 609935, 758938, 610126), res=0.24, indexes=[1, 2, 3])
    image = Image.fromarray(np.moveaxis(raster, 0, -1))
    draw = ImageDraw.Draw(image)
    bold = ImageFont.truetype("arialbd.ttf", 16)
    small = ImageFont.truetype("arial.ttf", 14)

    def px(east, north):
        x, y = ~transform * (east, north)
        return round(x), round(y)

    def label(point, title, font=small):
        draw.text(point, title, font=font, fill="#f7f6ed", stroke_width=2, stroke_fill="#202822")

    width, height = image.size
    xmin, ymin = px(758795, 610047)
    draw.line((xmin, 0, xmin, height), fill="#b9ecf4", width=1)
    draw.line((0, ymin, width, ymin), fill="#b9ecf4", width=1)
    label((xmin + 5, 28), "E 758795")
    label((width - 100, ymin + 4), "N 610047")
    x, y = px(758830.85, 610025.61)
    draw.line((x - 6, y, x + 6, y), fill="white", width=2)
    draw.line((x, y - 6, x, y + 6), fill="white", width=2)
    label((x - 65, y + 12), "DW671 × linia 38")
    for pole in info["authored_overrides"]:
        x, y = px(*pole["en"])
        draw.ellipse((x - 7, y - 7, x + 7, y + 7), outline="#ffd064", width=2)
        draw.point((x, y), fill="#ffd064")
        coordinates = f"{pole['en'][0]:.1f}, {pole['en'][1]:.1f}"
        label_x = min(x + 11, width - round(draw.textlength(coordinates, font=small)) - 9)
        label((label_x, y - 36), pole["id"], bold)
        label((label_x, y - 18), coordinates)
    draw.line((30, height - 46, 30 + round(20 / transform.a), height - 46), fill="white", width=3)
    label((30, height - 67), "20 m")
    label((width - 35, 18), "N", bold)
    draw.polygon(((width - 29, 42), (width - 36, 58), (width - 22, 58)), fill="white")
    draw.rectangle((0, height - 23, width, height), fill="#263027")
    label((10, height - 20), "GUGiK, geoportal.gov.pl • ortofotomapa 27.05.2025 • EPSG:2180 • błękitne linie: granice chunków")
    OUT.mkdir(parents=True, exist_ok=True)
    image.save(OUT / "plan-podpory.png")


if __name__ == "__main__":
    main()
