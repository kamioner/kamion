"""Unity QA crop of Bokiny on the surveyed road and GUGiK terrain."""

import json
from contextlib import ExitStack

import numpy as np
import rasterio
from rasterio.merge import merge
from shapely import LineString

from preview_biebrza import RAW, RESEARCH, ROOT, context, export, world
from roads import meshing, pipeline, profile
from roads.build_world import glb_materials
from terrain_mesh.gltf import GLB

REGION = "dw678-09"
OUTPUT = ROOT / "artifacts/codex-hero-fix-bridges-s25/narew"
BOUNDS = (763655, 583225, 764260, 583765)
SHIFT = np.array([280.0, -445.0, 120.0])


def ground(origin):
    with ExitStack() as stack:
        datasets = [stack.enter_context(rasterio.open(path)) for path in
                    sorted((RAW / "gugik-nmt-2025-d67-etap2").glob("*N-34-106-D-d-*.asc"))]
        (z,), tr = merge(datasets, bounds=BOUNDS, res=1.0, nodata=-9999)
    if np.any(z == -9999):
        raise ValueError("Missing GUGiK NMT samples in the Bokiny crop")
    x, y = tr * (.5, .5)
    return profile.Heightfield(z, (x, y - z.shape[0] + 1, x + z.shape[1] - 1, y), origin)


def roads(origin):
    source = json.loads((RESEARCH / "osm_narew_dw678.json").read_text(encoding="utf-8"))
    ways = {w["id"]: w for w in source["ways"]}
    nodes, edges = {}, []
    for way in ("w578730398", "w87573970", "w578730403"):
        coords = ways[way]["coords_en"]
        ends = []
        for xy in (coords[0], coords[-1]):
            node = nodes.setdefault(tuple(xy), {"id": f"n{len(nodes) + 1}", "x": xy[0], "y": xy[1]})
            ends.append(node["id"])
        attrs = {k: {"v": v, "src": "osm"} for k, v in ways[way]["tags"].items()}
        attrs.update(oneway={"v": "no"}, width={"v": 6.6, "src": "bdot10k"})
        edges.append({"id": f"{way}:{ends[0][1:]}-{ends[1][1:]}", "from": ends[0], "to": ends[1],
                      "geometry": coords, "attrs": attrs, "osm_way": int(way[1:])})
    foot = [LineString(np.asarray(w["coords_en"]) - origin) for w in ways.values()
            if w["tags"].get("highway") == "cycleway"]
    return {"nodes": list(nodes.values()), "edges": edges}, foot


def cameras():
    views = (
        ("cab", (169, -423.2, 125), (371, -450.5, 121.6), 36),
        ("south_bank", (278, -526, 122), (286, -450, 122.5), 43),
        ("girder_detail", (227, -472, 117.2), (276, -439, 121.6), 36),
        ("river_bank", (197, -503, 118), (229, -435, 119.7), 42),
        ("abutment_west", (168, -455, 120), (184, -428, 120.5), 42),
    )
    return [{"id": name, "pos": (pos - SHIFT).tolist(), "look_at": (aim - SHIFT).tolist(), "fov_deg": fov}
            for name, pos, aim, fov in views]


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    region = pipeline.load_region(REGION)
    origin = np.array([region["origin"]["x"], region["origin"]["y"]])
    hf = ground(origin)
    graph, foot = roads(origin)
    w, beam, _, terrain, _ = world(graph, origin, hf, pipeline.load_overrides(REGION),
                                    foot=foot, built_up=True, clamp_decks=True)
    if len(beam) != 1 or beam[0]["status"] != "applied":
        raise ValueError(f"Bokiny override unresolved: {beam}")
    materials = glb_materials(region)
    glb = GLB(materials)
    buf = meshing.MeshBuf()
    # WORKING_VALUE: representative NMT water sample under the river span.
    water_z = float(hf.sample(280, -445))
    context(buf, terrain, origin, teryt="2002", river="Narew", bounds=BOUNDS, water_z=water_z, water_mat="water")
    export(glb, buf, "site", SHIFT)
    export(glb, w.buf, "after", SHIFT)
    (OUTPUT / "preview.glb").write_bytes(glb.bytes())
    for name, data in (("cameras", {"cameras": cameras()}), ("geometry-audit", {"beam": beam, "water_z": water_z}),
                       ("materials", {p["name"]: materials[p["name"]] for p in glb.gmats})):
        (OUTPUT / f"{name}.json").write_text(json.dumps(data, indent=2), encoding="utf-8")
    print(beam, "water_z", water_z)


if __name__ == "__main__":
    main()
