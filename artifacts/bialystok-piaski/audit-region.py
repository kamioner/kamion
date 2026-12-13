import hashlib
import json
import math
import pickle
from pathlib import Path

import numpy as np
import rasterio
from PIL import Image, ImageDraw
from rasterio.enums import Resampling
from rasterio.windows import from_bounds
from shapely.geometry import LineString, box
from shapely.ops import transform
from pyproj import Transformer
import yaml

ev = Path(__file__).resolve().parent
repo = ev / "offline"
region = repo / "Data/Regions/bialystok-piaski"
load = lambda name: json.loads((region / name).read_text(encoding="utf-8"))
graph, terrain, ortho = map(load, ("roads.graph.json", "terrain.json", "ortho.json"))
reg = yaml.safe_load((region / "region.yaml").read_text(encoding="utf-8"))
bbox = [776971, 591103, 779019, 593151]
assert bbox == terrain["bbox"] == ortho["bounds"]
assert [reg["bbox"][key] for key in ("xmin", "ymin", "xmax", "ymax")] == bbox
raw = repo / terrain["encoding"]["file"]
raster = repo / ortho["file"]

def record(path, pin=None):
    with path.open("rb") as stream:
        sha = hashlib.file_digest(stream, "sha256").hexdigest()
    if pin is not None:
        assert pin == sha, path
    return {"bytes": path.stat().st_size, "sha256": sha}

nmt = np.fromfile(raw, dtype="<u2").reshape(2049, 2049)
z = float(nmt[1024, 1024]) * terrain["encoding"]["scale_m_per_unit"] + terrain["encoding"]["offset_m"]
assert round(z, 2) == reg["origin"]["z"]
assert terrain["missing_samples"] == 0
assert ortho["source_mask"]["missing_pixels"] == 0
lookup = {}
for path in (repo / "Data/SourceManifests").glob("*bialystok-piaski.json"):
    manifest = json.loads(path.read_text(encoding="utf-8"))
    for source in manifest.get("files", []):
        lookup[source["local_path"]] = record(repo / source["local_path"], source["sha256"])
bld = load("buildings.geojson")["features"]
result = {
    "bbox": bbox, "area_m2": (bbox[2]-bbox[0]) * (bbox[3]-bbox[1]), "origin": reg["origin"],
    "nodes": len(graph["nodes"]), "edges": len(graph["edges"]), "buildings": len(bld),
    "nmt": {**record(raw, terrain["sha256_r16"]), "sample_shape": nmt.shape, "decoded_anchor_z": z,
            "stats_m": terrain["stats_m"], "remaining_missing": terrain["missing_samples"],
            "gap_fill": terrain["nmt_gap_fill"]},
    "ortho": {**record(raster, ortho["sha256"]), "size": ortho["size_px"], "source_mask": ortho["source_mask"]},
    "source_files": lookup,
}
edges = [(LineString(edge["geometry"]), edge) for edge in graph["edges"]]
cache, = (repo / "Data/raw/derived").glob("bialystok_layers_*.pkl")
raw_osm = pickle.loads(cache.read_bytes())
candidate, = [feature for feature in raw_osm["landuse"] if feature["osm_id"] == 389182333]
project = Transformer.from_crs(4326, 2180, always_xy=True).transform
plot = transform(project, candidate["geometry"]).intersection(box(*bbox))
nearest = sorted(((geo.distance(plot), edge["id"], edge, geo) for geo, edge in edges), key=lambda row: row[:2])[:12]
keys = ("name", "highway", "service", "access", "hgv", "maxweight", "maxlength", "maxheight")
result["candidate_389182333"] = {
    "clipped_area_m2": plot.area,
    "status": "UNVERIFIED",
    "nearest_graph_edges": [
        {"distance_m": distance, "id": eid, "attrs": {k: edge["attrs"][k]["v"] for k in keys if k in edge["attrs"]}}
        for distance, eid, edge, _ in nearest
    ],
}
checks = load("junction_checks.authored.json")["junctions"]
outdir = ev / "orto-graf"
outdir.mkdir(exist_ok=True)
with rasterio.open(raster) as src:
    assert src.crs.to_epsg() == 2180 and list(src.bounds) == bbox
    assert (src.width, src.height, src.count) == (8192, 8192, 3)
    for check in checks:
        x, y = check["center_2180"]
        size = check["size_m"]
        west, south, east, north = x-size/2, y-size/2, x+size/2, y+size/2
        pic = src.read(window=from_bounds(west, south, east, north, src.transform),
                       out_shape=(3, 464, 464), boundless=True, resampling=Resampling.bilinear)
        base = Image.fromarray(np.moveaxis(pic, 0, -1)).convert("RGB")
        annotated = base.copy()
        draw = ImageDraw.Draw(annotated)
        def xy(points):
            return [((e-west)*464/size, (north-n)*464/size) for e,n in points]
        viewport = box(west, south, east, north)
        for geo, edge in edges:
            if not geo.intersects(viewport):
                continue
            tags = edge["attrs"]
            limited = tags.get("maxweight", {}).get("v") or tags.get("hgv", {}).get("v") == "no"
            draw.line(xy(geo.coords), fill="#ff6d36" if limited else "#52e3ff", width=2)
        if check["id"] == "way-389182333":
            draw.line(xy(plot.exterior.coords), fill="#f3ff70", width=3)
        pair = Image.new("RGB", (936, 492), "#161c22")
        pair.paste(base, (0, 28))
        pair.paste(annotated, (472, 28))
        label = ImageDraw.Draw(pair)
        label.text((8, 8), "GUGiK 2024 | " + check["id"], fill="white")
        label.text((480, 8), "Osie OSM | pomaranczowy: tonaż lub hgv=no", fill="white")
        pair.save(outdir / (check["id"] + ".png"))

(ev / "gis-region.json").write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
print(json.dumps({key: value for key, value in result.items() if key != "source_files"}, indent=2, ensure_ascii=False))
