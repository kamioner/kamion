"""Audit the staged raster, direction, restrictions and perimeter of DW676 tile 02."""

import hashlib
import json
import math
import sys
from pathlib import Path

import networkx as nx
import numpy as np
import rasterio
import yaml

ROOT = Path.cwd()
TILE = "dw676-suprasl-02"
REGION = ROOT / "Data" / "Regions" / TILE
BBOX = (781067, 597247, 783115, 599295)
ANCHOR = (782091, 598271)
PRIMARY_CROSSINGS = {"W": (1328547583, 249686131), "E": (518601635, 674080046)}
TRUCK_TAGS = {
    "access", "hgv", "goods", "maxheight", "maxweight", "maxlength", "maxaxleload",
    "maxweight:hgv", "maxgvweightrating:hgv", "hgv:conditional",
}

sys.path.insert(0, str(ROOT / "tools" / "worldgen"))
from roads.build_world import control_route_path


def read(name):
    return json.loads((REGION / name).read_text(encoding="utf-8"))


def sha256(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def edge_summary(edge):
    attrs = {key: value["v"] for key, value in edge["attrs"].items()}
    return {
        "edge": edge["id"], "way": edge["osm_way"], "length_m": edge["length_m"],
        "highway": attrs["highway"], "oneway": attrs.get("oneway"), "lanes": attrs.get("lanes"),
        "name": attrs.get("name"), "ref": attrs.get("ref"), "width": attrs.get("width"),
        "truck_tags": {key: attrs[key] for key in sorted(TRUCK_TAGS & attrs.keys())},
    }


def perimeter(graph):
    nodes = {node["id"]: node for node in graph["nodes"]}
    bounds = {"W": ("x", BBOX[0]), "S": ("y", BBOX[1]), "E": ("x", BBOX[2]), "N": ("y", BBOX[3])}
    sides = {side: [] for side in bounds}
    for edge in graph["edges"]:
        for endpoint in ("from", "to"):
            node = nodes[edge[endpoint]]
            for side, (axis, limit) in bounds.items():
                if math.isclose(node[axis], limit, rel_tol=0, abs_tol=0.001):
                    sides[side].append({
                        **edge_summary(edge), "node": node["id"], "endpoint": endpoint,
                        "en": [node["x"], node["y"]], "z_nmt": node.get("z_terrain"),
                    })
    return sides


def route_details(directed, graph, nodes, restrictions):
    edges = {edge["id"]: edge for edge in graph["edges"]}
    taken = [edges[directed[a][b]["id"]] for a, b in zip(nodes, nodes[1:])]
    ways = [edge["osm_way"] for edge in taken]
    transitions = set(zip(ways, ways[1:]))
    relevant = [entry for entry in restrictions if entry["from_way"] in ways]
    needs_check = [
        entry for entry in relevant
        if (entry["from_way"], entry["to_way"]) in transitions or entry["restriction"].startswith("only_")
    ]
    return {
        "nodes": nodes, "length_m": round(sum(edge["length_m"] for edge in taken), 3),
        "edges": [edge_summary(edge) for edge in taken],
        "restrictions_from_route_ways": relevant, "restrictions_to_check": needs_check,
    }


def main():
    region = yaml.safe_load((REGION / "region.yaml").read_text(encoding="utf-8"))
    terrain = read("terrain.json")
    ortho = read("ortho.json")
    assert tuple(region["bbox"][key] for key in ("xmin", "ymin", "xmax", "ymax")) == BBOX
    assert (region["origin"]["x"], region["origin"]["y"]) == ANCHOR
    for source in region["sources"]:
        assert sha256(ROOT / source["manifest"]) == source["manifest_sha256"], source["id"]
    with rasterio.open(ROOT / ortho["file"]) as image:
        assert (image.width, image.height, image.crs.to_epsg()) == (8192, 8192, 2180)
        assert tuple(image.bounds) == BBOX
    assert sha256(ROOT / ortho["file"]) == ortho["sha256"]
    assert ortho["source_mask"]["missing_pixels"] == 0
    heightmap = ROOT / terrain["encoding"]["file"]
    assert sha256(heightmap) == terrain["sha256_r16"]
    samples = np.fromfile(heightmap, dtype="<u2").reshape((2049, 2049))
    assert terrain["missing_samples"] == 0

    graph, directed, path = control_route_path(TILE)
    sides = perimeter(graph)
    for side, ids in PRIMARY_CROSSINGS.items():
        assert set(ids) <= {point["way"] for point in sides[side]}, side
    restrictions = read("turn_restrictions.json")["restrictions"]
    reverse_start = next(point["node"] for point in sides["E"] if point["way"] == 674080046)
    reverse_end = next(point["node"] for point in sides["W"] if point["way"] == 249686131)
    corridor = directed.copy()
    edges = {edge["id"]: edge for edge in graph["edges"]}
    corridor.remove_edges_from(
        (a, b) for a, b, attrs in directed.edges(data=True)
        if edge_summary(edges[attrs["id"]])["highway"] not in {"primary", "primary_link", "secondary", "secondary_link", "trunk", "trunk_link"}
    )
    try:
        reverse = route_details(directed, graph, nx.shortest_path(corridor, reverse_start, reverse_end, weight="length"), restrictions)
    except nx.NetworkXNoPath:
        reverse = {"status": "UNVERIFIED", "reason": "Brak skierowanej ścieżki w klasach głównego ciągu."}
    result = {
        "bbox": BBOX, "anchor": region["origin"], "powiaty": [region["teryt_powiat"], *region["teryt_powiat_extra"]],
        "nodes": len(graph["nodes"]), "edges": len(graph["edges"]), "buildings": len(read("buildings.geojson")["features"]),
        "raster": {"pixels": ortho["size_px"], "sha256": ortho["sha256"], "mask": ortho["source_mask"]},
        "heightmap": {
            "shape": samples.shape, "bytes": heightmap.stat().st_size, "sha256": terrain["sha256_r16"],
            "missing_samples": terrain["missing_samples"],
        },
        "perimeter": sides,
        "west_to_east": route_details(directed, graph, path, restrictions),
        "east_to_west": reverse,
    }
    Path(sys.argv[1]).write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
