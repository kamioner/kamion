"""Read local BDOT and source imagery for the report. Outputs stay in artifacts."""
import csv
import json
from contextlib import ExitStack
from pathlib import Path

import pyogrio
import rasterio
from PIL import Image, ImageDraw, ImageOps
from rasterio.merge import merge
from rasterio.vrt import WarpedVRT
from shapely.geometry import Point

OUT = Path(__file__).resolve().parent
SITES = [
    ("01", "dw669-wiadukt", "w644922567", 125),
    ("02", "dw669-starosielce", "w318134414", 135),
    ("03", "dw669-paderewskiego", "w348506630", 165),
    ("04", "s8-09", "w224157807", 100),
    ("05", "s8-09", "w222577666", 230),
    ("06", "s8-12", "w183373472", 240),
    ("07", "s8-12", "w1050737625", 125),
    ("08", "tykocin", "w274446048", 95),
    ("09", "tykocin", "w96942026", 145),
    ("10", "tykocin", "n2294599887", 80),
]


def read_csv(path):
    with path.open(encoding="utf-8-sig", newline="") as file:
        return list(csv.DictReader(file))


def montage(tiles, size, columns, name, credit):
    width, height = size
    rows = (len(tiles) + columns - 1) // columns
    canvas = Image.new("RGB", (columns * width, rows * (height + 20) + 22), "#161c21")
    draw = ImageDraw.Draw(canvas)
    for i, (label, tile) in enumerate(tiles):
        x = i % columns * width
        y = i // columns * (height + 20)
        canvas.paste(ImageOps.contain(tile, size), (x, y))
        draw.text((x + 5, y + height + 2), label, fill="white")
    draw.text((5, canvas.height - 19), credit, fill="white")
    canvas.save(OUT / name)


def main():
    lookup = {(row["tile"], row["osm_id"]): (float(row["x"]), float(row["y"]))
              for row in read_csv(OUT / "osm-kandydaci.csv")}
    cache = read_csv(Path("Data/Plans/d67-etap1/cache.csv"))
    ortho = [row["local_path"] for row in cache if "orto-2024" in row["manifest"]]
    ortho.append(json.loads(Path("Data/Regions/tykocin/ortho.json").read_text(encoding="utf-8"))["file"])
    bdot_paths = [p for county in ("2002", "2061")
                  for p in Path(f"Data/raw/gugik/bdot10k-{county}/gpkg").glob("*.gpkg")
                  if p.stem.endswith(("OT_BUWT_P", "OT_BUBD_A"))]
    bdot_sites = {"03", "04", "05", "07", "08"}
    bdot = []
    used = {}
    sheets = []
    with ExitStack() as stack:
        rasters = []
        for path in ortho:
            if not Path(path).is_file():
                continue
            raster = stack.enter_context(rasterio.open(path))
            projected = raster if raster.crs.to_epsg() == 2180 else stack.enter_context(
                WarpedVRT(raster, crs="EPSG:2180")
            )
            rasters.append((path, projected))
        for label, region, osm_id, radius in SITES:
            x, y = lookup[region, osm_id]
            window = (x - radius, y - radius, x + radius, y + radius)
            covered = [(path, r) for path, r in rasters if r.bounds.left < window[2] and r.bounds.right > window[0]
                       and r.bounds.bottom < window[3] and r.bounds.top > window[1]]
            if covered:
                rgb, _ = merge([r for _, r in covered], bounds=window, res=radius / 118, indexes=[1, 2, 3])
                tile = Image.fromarray(rgb.transpose(1, 2, 0), mode="RGB")
                draw = ImageDraw.Draw(tile)
                mid = tile.width // 2, tile.height // 2
                draw.ellipse((mid[0]-5, mid[1]-5, mid[0]+5, mid[1]+5), outline="#ffdb18", width=2)
                sheets.append((f"{label} {osm_id} | {radius * 2} m", tile))
                used[label] = [path for path, _ in covered]
            if label in bdot_sites:
                span = 150 if label == "05" else 45
                for path in bdot_paths:
                    data = pyogrio.read_dataframe(path, bbox=(x-span, y-span, x+span, y+span))
                    for _, row in data.iterrows():
                        attrs = {key: str(row[key]) for key in ("LOKALNYID", "RODZAJ", "FUNKCJAOGOLNA",
                                 "FUNKCJASZCZEGOLOWA", "WYSOKOSC") if key in row}
                        attrs["distance_m"] = round(row.geometry.distance(Point(x, y)), 1)
                        if attrs["distance_m"] <= span:
                            bdot.append({"site": label, "osm_id": osm_id, "file": path.name, **attrs})
    montage(sheets, (236, 236), 4, "ortofoto.png", "Ortofotomapa 2024: GUGiK / PZGiK. Obrys punktu srodkowego: OSM (ODbL 1.0).")
    (OUT / "ortofoto-zrodla.json").write_text(json.dumps(used, indent=2) + "\n", encoding="utf-8")
    (OUT / "bdot-dopasowania.json").write_text(json.dumps(bdot, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    raw = Path("Data/raw")
    ref_paths = [
        ("Most, Commons 05", "refs/tykocin-bridge-commons/Tykocin_Most_drogowy_05.jpg"),
        ("Most, Mapillary 136558611844058", "mapillary/tykocin-bridge/136558611844058.jpg"),
        ("Kosciol i rynek, Commons cs202183436", "refs/tykocin-rynek-commons/cs202183436.jpg"),
        ("Pomnik, Commons cs152250554", "refs/tykocin-rynek-commons/cs152250554.jpg"),
    ]
    reference = []
    for label, relative in ref_paths:
        with Image.open(raw / relative) as photo:
            frame = ImageOps.exif_transpose(photo).convert("RGB")
            if "Mapillary" in label:
                frame = frame.crop((0, 0, frame.width, round(frame.height * 0.88)))
            reference.append((label, frame))
    montage(reference, (468, 285), 2, "tykocin-referencje.png", "Atrybucja: WYNIKI.md i lokalne manifesty; material wylacznie do QA.")
    print(f"{len(sheets)} orthophoto panels; {len(bdot)} BDOT records; {len(reference)} reference photos")


if __name__ == "__main__":
    main()
