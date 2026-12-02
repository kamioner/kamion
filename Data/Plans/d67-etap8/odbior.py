"""Audyt wejść i mapa planu bez generowania kafli lub uruchamiania Unity."""
import json
import hashlib
from contextlib import ExitStack

import numpy as np
import rasterio

from plan import OUT, PLAN, ROOT, route_line, write_csv, write_json

from tools.worldgen import powiaty, terrain
from tools.worldgen.build_region import _as_epsg2180, ortho_mask_coverage
from tools.worldgen.streaming import route_links
from tools.worldgen.wave_inputs import rows
from tools.worldgen.wave_preflight import anchor_files


def read(path):
    return json.loads(path.read_text(encoding="utf-8"))


def audit_anchor(data):
    rid = "s8-12"
    anchor_files(rid, verify=True)
    folder = ROOT / f"Data/Regions/{rid}"
    terrain_doc = read(folder / "terrain.json")
    heightmap = ROOT / terrain_doc["encoding"]["file"]
    with heightmap.open("rb") as stream:
        assert hashlib.file_digest(stream, "sha256").hexdigest() == terrain_doc["sha256_r16"]
    graph = read(folder / "roads.graph.json")
    nodes = {n["id"]: n for n in graph["nodes"] if n.get("boundary") or float(n["x"]) == 748299}
    result = []
    for direction, key in (("tam", "rows"), ("powrot", "back_rows")):
        seam = next(s for s in data["seams"] if s["direction"] == direction and (
            s["before"] == [-14, -2] or s["after"] == [-14, -2]))
        way = next(r["way"] for r in data[key] if r["start"] <= seam["m"] <= r["end"])
        candidates = {e[k] for e in graph["edges"] if e["osm_way"] == way for k in ("from", "to")}
        x, y = seam["xy"]
        node = min((nodes[n] for n in candidates & nodes.keys()),
                   key=lambda n: (n["x"]-x)**2+(n["y"]-y)**2)
        result.append(dict(kierunek=direction, way=way, punkt=seam["xy"], węzeł=node["id"],
                           odchyłka_m=float(np.hypot(node["x"]-x, node["y"]-y)),
                           rzędna_terenu_m=node["z_terrain"]))
    import yaml
    draft = yaml.safe_load((PLAN / "route_links.WORKING_VALUE.yaml").read_text(encoding="utf-8"))
    for link, seam in zip((x for x in draft["links"] if x["tile"] == rid), result, strict=True):
        lane = route_links.lane_path(rid, None, link["start_epsg2180"], link["end_epsg2180"],
                                     vias=link["via_epsg2180"])
        seam_node = lane["nodes"][-1] if seam["kierunek"] == "tam" else lane["nodes"][0]
        assert seam_node == seam["węzeł"], (link["id"], seam_node)
        seam["draft_lane_length_m"] = round(lane["length"], 3)
    write_json(OUT / "kotwica.json", dict(region=rid, missing_samples=terrain_doc["missing_samples"],
                                        terrain_sha256=terrain_doc["sha256_r16"], seams=result))
    assert terrain_doc["missing_samples"] == 0
    assert all(r["odchyłka_m"] < 0.001 for r in result)


def coverage(data):
    pins = {}
    for rec in rows(PLAN / "cache.csv"):
        if rec["godlo"]:
            product = rec["manifest"].split("-")[1].upper()
            pins[product, rec["godlo"]] = ROOT / rec["local_path"]
    sources = {}
    for rec in rows(PLAN / "arkusze.csv"):
        product = rec["produkt"]
        sources.setdefault((rec["region"], product), []).append(pins[product, rec["godło_1_5000"]])
    values = []
    boundary = {}
    for tile in data["tiles"][1:]:
        rid = tile["id"]
        a, b, c, d = tile["bbox"]
        nmt = terrain.mosaic_nodes(sources[rid, "NMT"], (a-32, b-32, c+32, d+32))
        core = nmt[32:-32, 32:-32]
        boundary[rid] = {"W": core[:, 0].copy(), "E": core[:, -1].copy(),
                         "S": core[-1, :].copy(), "N": core[0, :].copy()}
        nmt_missing = int(np.isnan(core).sum())
        nmt_margin = int(np.isnan(nmt).sum())
        with ExitStack() as stack:
            rasters = [stack.enter_context(rasterio.open(path)) for path in sources[rid, "ORTO"]]
            vrts = []
            aligned = _as_epsg2180(rasters, vrts)
            for vrt in vrts:
                stack.enter_context(vrt)
            orto_missing, orto_total = ortho_mask_coverage(aligned, (a, b, c, d))
        county = powiaty.powiaty_for_bbox(tile["bbox"])
        ring = powiaty.powiaty_for_bbox(powiaty.ring_bbox(((a+c)/2, (b+d)/2)))
        values.append((rid, " ".join(county), " ".join(ring),
                       round(100*(core.size-nmt_missing)/core.size, 7),
                       round(100*(orto_total-orto_missing)/orto_total, 7),
                       nmt_missing, nmt_margin, orto_missing))
        print(rid, "NMT", nmt_missing, nmt_margin, "ORTO", orto_missing, flush=True)
    write_csv("pokrycie.csv", ("region", "powiaty_kafel", "powiaty_far_field", "NMT_proc_bbox",
                               "ORTO_proc_bbox", "NMT_NoData_rdzeń", "NMT_NoData_z_32m",
                               "ORTO_NoData_rdzeń"), values)
    audit_heights(data, boundary)


def audit_heights(data, boundary):
    """Compare the full shared edge using the raw terrain nodes, including the accepted anchor."""
    from tools.worldgen.streaming.tile_graph import side_of

    note = read(ROOT / "Data/Regions/s8-12/terrain.json")
    encoding = note["encoding"]
    samples = np.fromfile(ROOT / encoding["file"], dtype="<u2").reshape(note["samples"])
    west = encoding["offset_m"] + samples[:, 0].astype(float) * encoding["scale_m_per_unit"]
    boundary["s8-12"] = {"W": west}
    extents = {t["id"]: dict(zip(("xmin", "ymin", "xmax", "ymax"), t["bbox"])) for t in data["tiles"]}
    opposite = {"W": "E", "E": "W", "S": "N", "N": "S"}
    values = []
    for rec in rows(PLAN / "szwy.csv"):
        a, b = rec["z"], rec["do"]
        side, length = side_of(extents[a], extents[b])
        assert length == 2048
        difference = np.abs(boundary[a][side] - boundary[b][opposite[side]])
        points = [tuple(map(float, s.split())) for s in rec["przecięcia_EPSG2180"].split("/")]
        positions = [round(extents[a]["ymax"]-y) if side in ("W", "E") else round(x-extents[a]["xmin"])
                     for x, y in points]
        values.append((a, b, int(np.isnan(difference).sum()), round(float(np.nanmax(difference)), 6),
                       *(round(float(difference[i]), 6) for i in positions)))
    write_csv("rzędne-szwów.csv", ("z", "do", "NoData_wspólny_bok", "max_abs_dz_m",
                                 "abs_dz_oś_tam_m", "abs_dz_oś_powrót_m"), values)


def audit_osm_paths(data):
    """Dry OSM topology only, using the production clip in memory and saving only the audit."""
    import geopandas as gpd
    import networkx as nx
    from shapely.geometry import LineString, box
    import yaml

    from plan import osm
    from tools.worldgen import osm_extract, roadgraph
    from tools.worldgen.navgraph import build_route_graph
    from tools.worldgen.streetscape.rail import extract_osm

    with osm.PBF.open("rb") as stream:
        assert hashlib.file_digest(stream, "sha256").hexdigest() == osm.SHA
    extracted = osm_extract._parse(osm.PBF)
    roads = gpd.GeoDataFrame(extracted["roads"], crs="EPSG:4326").to_crs("EPSG:2180")
    points = gpd.GeoDataFrame(extracted["points"], crs="EPSG:4326").to_crs("EPSG:2180")
    relations = build_route_graph.read_pbf_restrictions(str(osm.PBF))
    draft = yaml.safe_load((PLAN / "route_links.WORKING_VALUE.yaml").read_text(encoding="utf-8"))
    extents = [tile["bbox"] for tile in data["tiles"][1:]]
    area = [min(bb[0] for bb in extents), min(bb[1] for bb in extents),
            max(bb[2] for bb in extents), max(bb[3] for bb in extents)]
    tracks = [(way["osm_way"], LineString(way["coords"])) for way in extract_osm(area, osm.PBF)["ways"]
              if way["tags"].get("railway") == "rail"]
    rail = {}
    report = []
    failures = []
    for tile in data["tiles"][1:]:
        rid, extent = tile["id"], tile["bbox"]
        polygon = box(*extent)
        rail[rid] = {way: round(length, 2) for way, line in tracks
                     if (length := line.intersection(polygon).length) >= 1}
        graph = roadgraph.build(roads, points, extent)
        expected = build_route_graph.filter_restrictions_for_graph(relations, graph)
        authored = read(ROOT / f"Data/Regions/{rid}/turn_restrictions.json")["restrictions"]
        assert sorted(authored, key=lambda row: row["id"]) == expected, rid
        route = roadgraph.to_digraph(graph)
        by_edge = {e["id"]: e for e in graph["edges"]}
        mainline = {e["id"] for e in graph["edges"] if e["attrs"].get("ref", {}).get("v") == "S8"
                    and e["attrs"]["highway"]["v"] == "motorway"}
        mainline_nodes = {by_edge[e][end] for e in mainline for end in ("from", "to")}
        for link in (link for link in draft["links"] if link["tile"] == rid):
            requested = [link["start_epsg2180"], *link["via_epsg2180"], link["end_epsg2180"]]
            nodes = [min(graph["nodes"], key=lambda n: np.hypot(n["x"]-x, n["y"]-y)) for x, y in requested]
            ids = [node["id"] for node in nodes]
            try:
                parts = [nx.shortest_path(route, a, b, weight="length") for a, b in zip(ids, ids[1:])]
                path = [ids[0], *(node for part in parts for node in part[1:])]
                edges = [by_edge[route[a][b]["id"]] for a, b in zip(path, path[1:])]
                if not edges or any(edge["id"] not in mainline for edge in edges):
                    raise ValueError("Ścieżka poza trasą główną S8")
            except (nx.NetworkXNoPath, ValueError) as error:
                candidates = [sorted((n for n in graph["nodes"] if n["id"] in mainline_nodes),
                                     key=lambda n: np.hypot(n["x"]-x, n["y"]-y))[:4] for x, y in requested]
                failures.append(dict(region=rid, link=link["id"], requested=requested, nodes=ids,
                                     error=str(error), nearest_s8=candidates))
                continue
            offsets = [float(np.hypot(n["x"]-x, n["y"]-y)) for n, (x, y) in zip(nodes, requested, strict=True)]
            report.append(dict(region=rid, link=link["id"], nodes=ids, offsets_m=offsets,
                               length_m=round(sum(e["length_m"] for e in edges), 3),
                               ways=[e["osm_way"] for e in edges]))
    write_json(OUT / "graf-osm.json", dict(paths=report, failures=failures))
    write_json(OUT / "kolej-osm.json", {tile: ways for tile, ways in rail.items() if ways})
    if failures:
        raise ValueError(f"{len(failures)} ścieżek wymaga korekty. Zobacz graf-osm.json.")


def map_plan(data):
    import matplotlib.pyplot as plt
    from matplotlib.patches import Rectangle

    fig, (main, detail) = plt.subplots(2, 1, figsize=(12, 9), gridspec_kw={"height_ratios": [2, 1]})
    for ax in (main, detail):
        for tile in data["tiles"]:
            x, y, X, Y = tile["bbox"]
            color = "#bed7df" if tile["id"] == "s8-12" else "#e2e8ea"
            ax.add_patch(Rectangle((x, y), X-x, Y-y, fc=color, ec="#82929e", lw=.65))
            label = tile["id"].removeprefix("s8-zambrow-")
            ax.text(x+140, Y-240, label, fontsize=8, va="top", color="#273844", clip_on=True)
        for key, color, label in (("rows", "#a12834", "→ Zambrów"), ("back_rows", "#11587c", "→ Jeżewo")):
            line = route_line(data[key])
            ax.plot(*line.xy, color=color, lw=1.25, label=label)
        ax.set_aspect("equal")
        ax.ticklabel_format(style="plain", useOffset=False)
        ax.set_ylabel("Północ [m]")
        ax.legend(loc="upper left", framealpha=.95)
    main.set_xlim(717000, 751050)
    main.set_ylim(574200, 593700)
    main.set_title("S8 Jeżewo – Zambrów · etap 8 · siatka 2048 m")
    detail.set_xlim(725350, 726100)
    detail.set_ylim(580670, 581060)
    for way, key in ((372723840, "rows"), (372723841, "back_rows")):
        row = next(r for r in data[key] if r["way"] == way)
        detail.plot(*zip(*row["points"]), color="#7f4818", lw=4, alpha=.34)
    for seam in data["seams"]:
        if {372723840, 372723841}.intersection(seam["bridge"]):
            detail.scatter(*seam["xy"], color="#35291e", s=18, zorder=5)
    detail.set_title("Narożnik (−26,−7) · zaznaczone pomosty i cztery przecięcia")
    detail.set_xlabel("Wschód [m], EPSG:2180")
    fig.text(.01, .01, "© OpenStreetMap contributors · ODbL 1.0 · przypięty PBF 261108", fontsize=8, color="#51606c")
    fig.tight_layout(rect=(0, .03, 1, 1))
    fig.savefig(OUT / "mapa-etap8.png", dpi=125)
    plt.close(fig)


if __name__ == "__main__":
    import argparse
    parser = argparse.ArgumentParser(description=__doc__)
    modes = parser.add_mutually_exclusive_group()
    modes.add_argument("--raster", action="store_true")
    modes.add_argument("--graf-osm", action="store_true")
    args = parser.parse_args()
    data = read(OUT / "geometria.json")
    if args.raster:
        coverage(data)
    elif args.graf_osm:
        audit_osm_paths(data)
    else:
        audit_anchor(data)
        map_plan(data)
