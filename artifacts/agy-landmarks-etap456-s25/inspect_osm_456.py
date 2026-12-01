"""Detailed OSM inspection around candidate landmarks of stages 4, 5, 6."""
import json
import time
from pathlib import Path

import osmium
import yaml
from pyproj import Transformer
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import nearest_points

t0 = time.time()
OUT = Path(__file__).resolve().parent
PBF = Path("Data/raw/osm/podlaskie-261108.osm.pbf")
REPORTS = Path("C:/Users/matma/Documents/Claude/kamion/artifacts")

to_grid = Transformer.from_crs(4326, 2180, always_xy=True).transform
to_geo = Transformer.from_crs(2180, 4326, always_xy=True).transform

# Load axes
d4 = json.loads((REPORTS / "codex-road-dw-local-s25/korytarze-pomiar.json").read_text("utf8"))
axis4 = LineString(d4["676_suprasl"]["xy"])

d5 = json.loads((REPORTS / "codex-road-dk8-north-s25/pomiar.json").read_text("utf8"))
k18_box = box(*[yaml.safe_load(Path("Data/Regions/dk8-korycin-18/region.yaml").read_text("utf8"))["bbox"][k] for k in ("xmin", "ymin", "xmax", "ymax")])
pts5 = d5["route_2180"]
clip_idx = max(i for i, pt in enumerate(pts5) if k18_box.covers(Point(pt)))
axis5 = LineString(pts5[:clip_idx + 1])

d6 = json.loads((REPORTS / "codex-road-synthesis-s25/pomiary.json").read_text("utf8"))
dw670 = next(r for r in d6["routes"] if r["label"] == "DW670")
axis6 = LineString(dw670["point_chain"])

AXES = {4: axis4, 5: axis5, 6: axis6}

TARGETS = {
    "suprasl_monaster": {"stage": 4, "tile": "dw676-suprasl-08", "center": (789485.0, 602745.0), "radius": 220.0},
    "suprasl_most": {"stage": 4, "tile": "dw676-suprasl-08", "center": (789494.0, 603201.0), "radius": 200.0},
    "suprasl_wiadukt": {"stage": 4, "tile": "dw676-suprasl-05", "center": (786936.0, 600743.0), "radius": 380.0},
    "korycin_kosciol": {"stage": 5, "tile": "dk8-korycin-17", "center": (771948.0, 627350.0), "radius": 200.0},
    "korycin_rynek": {"stage": 5, "tile": "dk8-korycin-17", "center": (771565.0, 627745.0), "radius": 250.0},
    "goniadz_kosciol": {"stage": 6, "tile": "dw670-02", "center": (747739.0, 631109.0), "radius": 250.0},
    "suchowola_centrum": {"stage": 6, "tile": "dw670-20", "center": (771755.0, 642640.0), "radius": 250.0},
}

wgs_boxes = {}
target_boxes = {}
for k, cfg in TARGETS.items():
    cx, cy = cfg["center"]
    r = cfg["radius"]
    target_boxes[k] = Point(cx, cy).buffer(r)
    lon1, lat1 = to_geo(cx - r - 250, cy - r - 250)
    lon2, lat2 = to_geo(cx + r + 250, cy + r + 250)
    wgs_boxes[k] = (min(lon1, lon2), min(lat1, lat2), max(lon1, lon2), max(lat1, lat2))

G_LON1 = min(b[0] for b in wgs_boxes.values())
G_LAT1 = min(b[1] for b in wgs_boxes.values())
G_LON2 = max(b[2] for b in wgs_boxes.values())
G_LAT2 = max(b[3] for b in wgs_boxes.values())


def in_any_wgs(lon, lat):
    if not (G_LON1 <= lon <= G_LON2 and G_LAT1 <= lat <= G_LAT2):
        return False
    return any(b[0] <= lon <= b[2] and b[1] <= lat <= b[3] for b in wgs_boxes.values())


keys = (
    "bridge", "bridge:structure", "man_made", "waterway", "railway",
    "place", "historic", "heritage", "amenity", "tourism", "barrier",
    "leisure", "highway", "landuse"
)

osm_results = {k: {"nodes": [], "ways": []} for k in TARGETS}

for obj in (
    osmium.FileProcessor(PBF)
    .with_locations()
    .with_filter(osmium.filter.KeyFilter(*keys))
):
    if obj.is_node():
        loc = obj.location
        if not loc.valid() or not in_any_wgs(loc.lon, loc.lat):
            continue
        x, y = to_grid(loc.lon, loc.lat)
        p = Point(x, y)
        for k, b in target_boxes.items():
            if b.contains(p):
                ax = AXES[TARGETS[k]["stage"]]
                tp, _ = nearest_points(ax, p)
                osm_results[k]["nodes"].append({
                    "id": f"n{obj.id}", "E": round(x, 2), "N": round(y, 2),
                    "lat": round(loc.lat, 6), "lon": round(loc.lon, 6),
                    "dist_axis_m": round(p.distance(ax), 2),
                    "km_axis": round(ax.project(tp) / 1000.0, 3),
                    "axis_pt_en": [round(tp.x, 2), round(tp.y, 2)],
                    "tags": dict(obj.tags),
                })
    elif obj.is_way():
        hit = False
        for nd in obj.nodes:
            loc = nd.location
            if loc.valid() and in_any_wgs(loc.lon, loc.lat):
                hit = True
                break
        if not hit:
            continue
        pts = [to_grid(nd.lon, nd.lat) for nd in obj.nodes if nd.location.valid()]
        if len(pts) < 2:
            continue
        tags = dict(obj.tags)
        is_closed = (len(pts) >= 4 and pts[0] == pts[-1]
                     and "highway" not in tags and "waterway" not in tags and "railway" not in tags)
        geom = Polygon(pts) if is_closed else LineString(pts)
        for k, b in target_boxes.items():
            if geom.intersects(b):
                ax = AXES[TARGETS[k]["stage"]]
                tp, _ = nearest_points(ax, geom)
                rec = {
                    "id": f"w{obj.id}",
                    "type": "polygon" if is_closed else "line",
                    "length_m": round(geom.length, 2),
                    "area_m2": round(geom.area, 2) if is_closed else None,
                    "dist_axis_m": round(geom.distance(ax), 2),
                    "km_axis": round(ax.project(tp) / 1000.0, 3),
                    "axis_pt_en": [round(tp.x, 2), round(tp.y, 2)],
                    "tags": tags,
                }
                if is_closed:
                    mrr = geom.minimum_rotated_rectangle
                    mc = list(mrr.exterior.coords)
                    s1 = ((mc[1][0] - mc[0][0]) ** 2 + (mc[1][1] - mc[0][1]) ** 2) ** 0.5
                    s2 = ((mc[2][0] - mc[1][0]) ** 2 + (mc[2][1] - mc[1][1]) ** 2) ** 0.5
                    rec["mrr_dims_m"] = [round(max(s1, s2), 2), round(min(s1, s2), 2)]
                    rec["centroid_en"] = [round(geom.centroid.x, 2), round(geom.centroid.y, 2)]
                    rp = geom.representative_point()
                    rec["rep_en"] = [round(rp.x, 2), round(rp.y, 2)]
                else:
                    rec["start_en"] = [round(pts[0][0], 2), round(pts[0][1], 2)]
                    rec["end_en"] = [round(pts[-1][0], 2), round(pts[-1][1], 2)]
                    mp = geom.interpolate(0.5, normalized=True)
                    rec["mid_en"] = [round(mp.x, 2), round(mp.y, 2)]
                osm_results[k]["ways"].append(rec)

for k, res in osm_results.items():
    print(f"OSM {k}: {len(res['nodes'])} nodes, {len(res['ways'])} ways", flush=True)
    (OUT / f"osm_{k}.json").write_text(json.dumps(res, ensure_ascii=False, indent=2), encoding="utf-8")
print(f"Done in {time.time() - t0:.2f}s", flush=True)
