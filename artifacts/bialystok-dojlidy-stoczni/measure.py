"""Measure this tile against the card and extract one-sided seam evidence."""
from collections import Counter
import json
from pathlib import Path
import sys

import rasterio
from shapely.geometry import LineString, box

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/worldgen"))
import osm_extract
import roadgraph
from sources import sha256_of

RID = "bialystok-dojlidy-stoczni"
REGION = ROOT / "Data/Regions" / RID
DERIVED = ROOT / "Data/raw/derived" / RID
BOUNDS = (783115, 589055, 785163, 591103)
TILE = box(*BOUNDS)
LIMIT_TAGS = ("access", "hgv", "maxheight", "maxweight", "maxweight:hgv",
              "maxaxleload", "maxlength", "hgv:conditional", "oneway", "lanes", "width")


def read(path):
    return json.loads(path.read_text(encoding="utf-8"))


def boundary_edges(nodes, edges):
    sides = {"W": ("x", 783115), "E": ("x", 785163), "S": ("y", 589055), "N": ("y", 591103)}
    result = {side: [] for side in sides}
    for edge in edges:
        for end in ("from", "to"):
            node = nodes[edge[end]]
            tags = {k: v["v"] for k, v in edge["attrs"].items()}
            for side, (axis, coordinate) in sides.items():
                if abs(node[axis] - coordinate) <= 0.01:
                    result[side].append({
                        "en": [node["x"], node["y"]], "z_nmt_m": node["z_terrain"],
                        "node": node["id"], "edge": edge["id"], "end": end,
                        "way": edge["osm_way"], "name": tags.get("name"),
                        "class": tags["highway"], "attributes": {k: tags[k] for k in LIMIT_TAGS if k in tags},
                    })
    return result


def main():
    import yaml

    region = yaml.safe_load((REGION / "region.yaml").read_text(encoding="utf-8"))
    terrain = read(REGION / "terrain.json")
    ortho = read(REGION / "ortho.json")
    graph = read(REGION / "roads.graph.json")
    buildings = read(REGION / "buildings.geojson")["features"]
    nodes = {n["id"]: n for n in graph["nodes"]}
    edges = graph["edges"]

    assert tuple(region["bbox"][key] for key in ("xmin", "ymin", "xmax", "ymax")) == BOUNDS
    assert (region["origin"]["x"], region["origin"]["y"]) == (784139, 590079)
    assert (region["teryt_powiat"], region["teryt_powiat_extra"]) == ("2061", ["2002"])
    hashes = {}
    for item in region["sources"]:
        digest = sha256_of(ROOT / item["manifest"])
        assert digest == item["manifest_sha256"], item["manifest"]
        hashes[item["id"]] = digest
    r16 = ROOT / terrain["encoding"]["file"]
    assert terrain["samples"] == [2049, 2049] and terrain["missing_samples"] == 0
    assert sha256_of(r16) == terrain["sha256_r16"] and r16.stat().st_size == 2049**2 * 2
    ortho_path = ROOT / ortho["file"]
    ortho_sha = sha256_of(ortho_path)
    assert ortho_sha == ortho["sha256"]
    with rasterio.open(ortho_path) as dataset:
        assert (dataset.width, dataset.height, dataset.count) == (8192, 8192, 3)
        assert tuple(dataset.bounds) == BOUNDS and dataset.crs.to_epsg() == 2180
        missing_ortho = int((dataset.dataset_mask() == 0).sum())
        assert missing_ortho == 0

    osm = osm_extract.load_layers()
    layer = osm["roads"]
    local_roads = layer[layer.geometry.intersects(TILE)]
    west, south, east, north = BOUNDS
    sides = {"W": [(west, south), (west, north)], "E": [(east, south), (east, north)],
             "S": [(west, south), (east, south)], "N": [(west, north), (east, north)]}
    osm_crossings = {}
    for side, ends in sides.items():
        border = LineString(ends)
        osm_crossings[side] = [
            {"way": row.osm_id, "class": row.highway, "name": row.name,
             "geometry": row.geometry.intersection(border).wkt,
             "drivable_class": row.highway in roadgraph.DRIVABLE}
            for row in local_roads[local_roads.geometry.intersects(border)].itertuples()
        ]
    landuse = osm["landuse"]
    site = landuse[(landuse.osm_type == "way") & (landuse.osm_id == 197347294)].geometry.iloc[0].intersection(TILE)
    nearby = []
    for edge in edges:
        distance = LineString(edge["geometry"]).distance(site)
        if distance <= 35:
            attrs = edge["attrs"]
            nearby.append({
                "way": edge["osm_way"], "edge": edge["id"], "distance_m": round(distance, 2),
                "name": attrs.get("name", {}).get("v"), "class": attrs["highway"]["v"],
                "attributes": {k: attrs[k]["v"] for k in LIMIT_TAGS if k in attrs},
            })
    world = DERIVED / "world"
    tiers = {"high": [], "low": []}
    for path in world.glob("chunk_*.glb"):
        tiers["low" if path.name.endswith(".low.glb") else "high"].append(path)
    report = {
        "bbox": BOUNDS, "origin": region["origin"], "manifest_sha256": hashes,
        "ortho": {"size": [8192, 8192], "bytes": ortho_path.stat().st_size,
                  "missing_pixels": missing_ortho, "sha256": ortho_sha},
        "terrain": terrain,
        "graph": {"nodes": len(nodes), "edges": len(edges), "length_m": round(sum(e["length_m"] for e in edges), 2)},
        "buildings": {"count": len(buildings), "height_sources": Counter(b["properties"]["height_source"] for b in buildings)},
        "boundary": boundary_edges(nodes, edges),
        "osm_boundary": osm_crossings,
        "industrial_candidate": {"status": "UNVERIFIED", "way": 197347294,
                                 "area_tile_m2": round(site.area, 2),
                                 "edges_up_to_35_m": sorted(nearby, key=lambda e: e["distance_m"])},
        "glb": {k: {"chunks": len(v), "bytes": sum(p.stat().st_size for p in v)} for k, v in tiers.items()},
    }
    world_manifest_path = REGION / "generated/world_manifest.json"
    if world_manifest_path.exists():
        manifest = read(world_manifest_path)
        assert len(manifest["chunks"]) == len(tiers["high"]) == len(tiers["low"]) == 64
        for chunk in manifest["chunks"]:
            for entry in (chunk, chunk["low"], chunk["instances"]):
                path = ROOT / entry["file"]
                assert sha256_of(path) == entry["sha256"], path
                if "bytes" in entry:
                    assert path.stat().st_size == entry["bytes"], path
    route_path = REGION / "route_start.json"
    if route_path.exists():
        route = read(route_path)
        report["route"] = {"length_m": route["length_m"], "points": len(route["points_en"]),
                           "graph_nodes": route["graph_nodes"]}
    print(json.dumps(report, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()



