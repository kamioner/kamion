"""Audit the pinned data, graph crossings and Bacieczki industrial candidate."""
import hashlib
import json
import pickle
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw
from pyproj import Transformer
import rasterio
from rasterio.windows import from_bounds
import shapely
import yaml

EVIDENCE = Path(__file__).resolve().parent
ROOT = EVIDENCE / "offline"
RID = "bialystok-bacieczki-polnoc"
SOUTH = "bialystok-kleeberga"
RDIR = ROOT / "Data/Regions" / RID
DERIVED = ROOT / "Data/raw/derived"
BBOX = (772875, 597247, 774923, 599295)
WAYS = {145631564, 552414355, 218115064, *range(1363868385, 1363868391)}


def read(path):
    return json.loads(path.read_text(encoding="utf-8"))


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def heights(region):
    metadata = read(ROOT / "Data/Regions" / region / "terrain.json")
    shape = tuple(metadata["samples"])
    path = DERIVED / region / "heightmap_2049.r16"
    encoding = metadata["encoding"]
    assert digest(path) == metadata["sha256_r16"]
    raw = np.fromfile(path, dtype="<u2").reshape(shape)
    return metadata, encoding["offset_m"] + raw * encoding["scale_m_per_unit"]


def attrs(edge):
    return {key: attr["v"] for key, attr in edge["attrs"].items()
            if key in {"highway", "name", "surface", "width", "maxheight", "maxweight",
                       "hgv", "hgv:conditional", "oneway", "access", "lanes", "maxlength"}}


def sides(point):
    x, y = point
    return "".join(side for side, delta in zip("WSEN", (x-BBOX[0], y-BBOX[1], x-BBOX[2], y-BBOX[3]))
                   if abs(delta) < 0.002)


def render(out, ortho, bounds, edges, fence):
    west, south, east, north = bounds
    width = min(900, int(950 * (east - west) / (north - south)))
    height = round(width * (north - south) / (east - west))
    with rasterio.open(ortho) as raster:
        rgb = raster.read(window=from_bounds(*bounds, raster.transform), boundless=True,
                          out_shape=(3, height, width), resampling=rasterio.enums.Resampling.bilinear)
    image = Image.fromarray(np.moveaxis(rgb, 0, -1)).convert("RGB")
    draw = ImageDraw.Draw(image)

    def xy(points):
        return [((x-west)*width/(east-west), (north-y)*height/(north-south)) for x, y in points]

    for edge in edges:
        route = int(edge["osm_way"]) in WAYS
        draw.line(xy(edge["geometry"]), fill="#ffda50" if route else "#65bfff", width=3 if route else 2)
    for poly in shapely.get_parts(fence):
        draw.line(xy(poly.exterior.coords), fill="#ff7c68", width=3)
    draw.rectangle((0, 0, 700, 19), fill="#181818")
    draw.text((8, 3), "GUGiK 2024 | yellow: route ways | blue: graph | salmon: OSM 207645613", fill="#ffffff")
    image.save(EVIDENCE / out)


def main():
    g = read(RDIR / "roads.graph.json")
    edges = g["edges"]
    nodes = {n["id"]: n for n in g["nodes"]}
    ortho_meta = read(RDIR / "ortho.json")
    ortho = ROOT / ortho_meta["file"]
    nmt, z = heights(RID)
    old_nmt, old_z = heights(SOUTH)
    region = yaml.safe_load((RDIR / "region.yaml").read_text(encoding="utf-8"))
    box = region["bbox"]
    assert tuple(box[key] for key in ("xmin", "ymin", "xmax", "ymax")) == BBOX
    assert tuple(nmt["bbox"]) == tuple(ortho_meta["bounds"]) == BBOX
    assert tuple(nmt["samples"]) == (2049, 2049) and nmt["missing_samples"] == 0
    assert tuple(region["origin"][k] for k in ("x", "y")) == (773899, 598271)
    assert round(float(z[1024, 1024]), 2) == region["origin"]["z"]
    assert digest(ortho) == ortho_meta["sha256"]
    assert all(digest(ROOT / item["manifest"]) == item["manifest_sha256"] for item in region["sources"])
    with rasterio.open(ortho) as raster:
        assert raster.crs.to_epsg() == 2180
        assert tuple(raster.bounds) == BBOX and (raster.width, raster.height) == (8192, 8192)
        assert ortho_meta["source_mask"]["missing_pixels"] == 0
    crossings = []
    for edge in edges:
        for endpoint in (edge["from"], edge["to"]):
            node = nodes[endpoint]
            if node.get("boundary"):
                xy = (node["x"], node["y"])
                crossings.append({"side": sides(xy), "node": endpoint, "en": xy,
                                  "osm_way": edge["osm_way"], "z_terrain_m": node["z_terrain"],
                                  **attrs(edge)})
    cache, = DERIVED.glob("bialystok_layers_*.pkl")
    layers = pickle.loads(cache.read_bytes())
    match, = (f for f in layers["landuse"] if f["osm_type"] == "way" and f["osm_id"] == 207645613)
    projection = Transformer.from_crs(4326, 2180, always_xy=True)
    fence = shapely.transform(match["geometry"], projection.transform, interleaved=False)
    proximity = []
    for edge in edges:
        line = shapely.LineString(edge["geometry"])
        if line.distance(fence.boundary) <= 16:
            hits = shapely.get_parts(line.intersection(fence.boundary))
            proximity.append({"way": edge["osm_way"], "edge": edge["id"], "tags": attrs(edge),
                              "boundary_distance_m": round(line.distance(fence.boundary), 3),
                              "boundary_contacts": [[round(p.x, 3), round(p.y, 3)] for p in hits
                                                    if p.geom_type == "Point"]})
    dz = np.abs(z[-1, :] - old_z[0, :])
    near = sorted(proximity, key=lambda x: x["boundary_distance_m"])
    result = {
        "bbox": BBOX, "origin": region["origin"], "nodes": len(nodes), "edges": len(edges),
        "buildings": len(read(RDIR / "buildings.geojson")["features"]),
        "tile_sha256": {p.name: digest(p) for p in sorted(DERIVED.joinpath(RID).iterdir()) if p.is_file()},
        "source_sha256_verified": [item["id"] for item in region["sources"]],
        "crossings": sorted(crossings, key=lambda p: (p["side"], p["en"])),
        "south_raw_height_seam": {"samples": len(dz), "max_m": float(dz.max()),
                                  "p95_m": float(np.percentile(dz, 95)), "mean_m": float(dz.mean()),
                                  "south_manifest": old_nmt["source_manifest"],
                                  "north_manifest": nmt["source_manifest"]},
        "industrial_207645613": {"area_inside_bbox_m2": round(fence.intersection(shapely.box(*BBOX)).area, 3),
                                 "roads_within_16m_of_boundary": near},
    }
    (EVIDENCE / "audit-data.json").write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n",
                                             encoding="utf-8")
    render("orto-graf-przemysl.png", ortho, (772880, 597245, 773645, 597870), edges, fence)
    render("orto-graf-lodowa.png", ortho, (774155, 597245, 775020, 598265), edges, fence)
    print(f"{len(crossings)} wyjść; szew NMT S max {dz.max():.4f} m; {len(near)} krawędzi w obszarze kontroli ogrodzenia.")


if __name__ == "__main__":
    main()

