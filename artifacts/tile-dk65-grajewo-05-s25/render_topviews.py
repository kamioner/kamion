import json
from pathlib import Path

import numpy as np
import osmium
import pyproj
import rasterio
import shapely
from PIL import Image, ImageDraw
from shapely import wkt
from shapely.geometry import LineString

ROOT = Path.cwd()
RID = "dk65-grajewo-05"
REGION_DIR = ROOT / "Data" / "Regions" / RID
DERIVED = ROOT / "Data" / "raw" / "derived" / RID
OUT_DIR = ROOT / "artifacts" / "tile-dk65-grajewo-05-s25" / "topview"
OUT_DIR.mkdir(parents=True, exist_ok=True)

PBF = ROOT / "Data" / "raw" / "osm" / "podlaskie-261108.osm.pbf"

g = json.loads((REGION_DIR / "roads.graph.json").read_text(encoding="utf-8"))
rs = json.loads((REGION_DIR / "route_start.json").read_text(encoding="utf-8"))
bld = json.loads((REGION_DIR / "buildings.geojson").read_text(encoding="utf-8"))
carriage = wkt.loads((DERIVED / "world" / "road_carriage.wkt").read_text(encoding="utf-8"))

xmin, ymin, xmax, ymax = g["bbox"]
ox, oy = (xmin + xmax) / 2.0, (ymin + ymax) / 2.0  # origin (745227, 626943)
tile_box = shapely.box(xmin, ymin, xmax, ymax)

dk65_edges = [e for e in g["edges"] if e["attrs"].get("ref", {}).get("v") == "65"]
dk65_line = shapely.union_all([LineString(e["geometry"]) for e in dk65_edges])

t_to_2180 = pyproj.Transformer.from_crs("EPSG:4326", "EPSG:2180", always_xy=True)
t_to_4326 = pyproj.Transformer.from_crs("EPSG:2180", "EPSG:4326", always_xy=True)
corners = [t_to_4326.transform(x, y) for x in (xmin - 50, xmax + 50) for y in (ymin - 50, ymax + 50)]
wgs_box = shapely.box(min(c[0] for c in corners), min(c[1] for c in corners), max(c[0] for c in corners), max(c[1] for c in corners))

water_geoms = []
for obj in osmium.FileProcessor(str(PBF)).with_locations().with_filter(osmium.filter.KeyFilter("waterway", "natural")):
    if not obj.is_way():
        continue
    t = obj.tags
    if "waterway" not in t and t.get("natural") != "water":
        continue
    try:
        coords = [(n.location.lon, n.location.lat) for n in obj.nodes]
    except osmium.InvalidLocationError:
        continue
    if len(coords) < 2:
        continue
    if not LineString(coords).intersects(wgs_box):
        continue
    ls = LineString([t_to_2180.transform(lo, la) for lo, la in coords])
    if not ls.intersects(tile_box):
        continue
    dist = ls.distance(dk65_line)
    kind = t.get("waterway") or t.get("water") or t.get("natural")
    water_geoms.append((obj.id, kind, t.get("name", ""), dist, ls))

print("=== WATER (non-ditch) closest to DK65 ===")
for oid, kind, name, dist, _ in sorted(water_geoms, key=lambda x: x[3]):
    if kind != "ditch":
        print(f"  way {oid} ({kind}, name={name!r}): dist_to_DK65 = {dist:.2f} m")
print(f"Water features crossing DK65 (dist==0): {sum(1 for w in water_geoms if w[3] == 0)}")

def draw_overlay(ortho_path, bbox_2180, out_file, max_px=960, label=""):
    bx0, by0, bx1, by1 = bbox_2180
    with rasterio.open(ortho_path) as src:
        window = rasterio.windows.from_bounds(bx0, by0, bx1, by1, transform=src.transform)
        data = src.read([1, 2, 3], window=window, boundless=True, fill_value=0)
        img = Image.fromarray(np.transpose(data, (1, 2, 0)), mode="RGB")

    scale = min(1.0, max_px / max(img.size))
    if scale < 1.0:
        img = img.resize((int(round(img.width * scale)), int(round(img.height * scale))), Image.Resampling.LANCZOS)
    w, h = img.size

    def to_px(x, y):
        return ((x - bx0) / (bx1 - bx0) * w, (by1 - y) / (by1 - by0) * h)

    ov = Image.new("RGBA", img.size, (0, 0, 0, 0))
    dr = ImageDraw.Draw(ov)

    def draw_poly(poly, fill, outline):
        ext = [to_px(x + ox, y + oy) for x, y in poly.exterior.coords]
        dr.polygon(ext, fill=fill, outline=outline)

    if carriage.geom_type == "Polygon":
        draw_poly(carriage, (0, 220, 255, 85), (0, 255, 255, 220))
    elif carriage.geom_type == "MultiPolygon":
        for p in carriage.geoms:
            draw_poly(p, (0, 220, 255, 85), (0, 255, 255, 220))

    for oid, kind, name, dist, ls in water_geoms:
        pts = [to_px(x, y) for x, y in ls.coords]
        if len(pts) >= 2:
            col = (40, 130, 255, 230) if kind in ("stream", "canal", "reservoir", "oxbow", "pond") else (80, 170, 255, 130)
            wid = 3 if kind in ("stream", "canal") else 1
            dr.line(pts, fill=col, width=wid)

    for f in bld["features"]:
        geom = f["geometry"]
        rings = geom["coordinates"] if geom["type"] == "Polygon" else [r for poly in geom["coordinates"] for r in poly[:1]]
        if rings:
            pts = [to_px(x, y) for x, y in rings[0]]
            dr.polygon(pts, fill=(255, 140, 0, 110), outline=(255, 180, 0, 230))

    rpts = [to_px(p[0] + ox, p[1] + oy) for p in rs["points_en"]]
    if len(rpts) >= 2:
        dr.line(rpts, fill=(255, 50, 50, 230), width=2)

    tb = [to_px(xmin, ymin), to_px(xmax, ymin), to_px(xmax, ymax), to_px(xmin, ymax), to_px(xmin, ymin)]
    dr.line(tb, fill=(255, 255, 0, 220), width=2)

    for n in g["nodes"]:
        if n.get("boundary"):
            px, py = to_px(n["x"], n["y"])
            dr.ellipse((px - 5, py - 5, px + 5, py + 5), fill=(0, 255, 0, 220), outline=(0, 0, 0, 255))

    # plan seam markers (magenta crosses): E 04->05, N 05->06
    for sx, sy in [(746251.0, 626657.324), (744260.044, 627967.0)]:
        px, py = to_px(sx, sy)
        dr.line((px - 8, py, px + 8, py), fill=(255, 0, 255, 255), width=2)
        dr.line((px, py - 8, px, py + 8), fill=(255, 0, 255, 255), width=2)

    out = Image.alpha_composite(img.convert("RGBA"), ov).convert("RGB")
    if label:
        d2 = ImageDraw.Draw(out)
        d2.rectangle((0, 0, min(w, 900), 22), fill=(0, 0, 0))
        d2.text((6, 4), label, fill=(255, 255, 255))
    out.save(out_file, quality=88)
    print(f"Saved {out_file.name} ({out.size[0]}x{out.size[1]})")

ortho_tif = DERIVED / "ortho_0p25m.tif"
draw_overlay(ortho_tif, (xmin, ymin, xmax, ymax), OUT_DIR / "01_overview.jpg", 960, "dk65-grajewo-05 overview | cyan=carriageway red=route blue=water orange=bld")
draw_overlay(ortho_tif, (745951, 626357, 746551, 626957), OUT_DIR / "02_seam_east_04.jpg", 960, "E seam dk65-grajewo-04->05 (746251, 626657.324) way 1471753530")
draw_overlay(ortho_tif, (743960, 627667, 744560, 628267), OUT_DIR / "03_seam_north_06.jpg", 960, "N seam dk65-grajewo-05->06 (744260.044, 627967) way 272699574")
draw_overlay(ortho_tif, (744862, 627226, 745462, 627826), OUT_DIR / "04_dk65_mid.jpg", 960, "DK65 mid (w272699574 2407384363-1134815953)")
draw_overlay(ortho_tif, (745362, 626760, 745962, 627360), OUT_DIR / "05_dk65_east_junction.jpg", 960, "DK65 east part near seam E, junctions + buildings")
draw_overlay(ortho_tif, (744203, 625919, 744803, 626519), OUT_DIR / "06_sw_corner.jpg", 960, "SW corner of tile (xmin,ymin)")
