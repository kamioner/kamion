"""Pomiary korytarzy, pokrycie źródeł i geometria do mapy."""
from collections import Counter, defaultdict
from math import floor
import warnings

import numpy as np
import rasterio
from pyproj import Transformer
from shapely import STRtree, from_geojson, make_valid, transform, union_all
from shapely.geometry import LineString, Point, box, shape, mapping

from analiza import ASSET, OUT, RAW, ROUTES, TILES, dist, find_path, json, yaml, Path

X0, Y0, TILE = 776971, 595199, 2048
BUFFER = 500  # WORKING_VALUE, po obu stronach drogi
BBOX_KEYS = ("xmin", "ymin", "xmax", "ymax")
CRS = Transformer.from_crs(4326, 2180, always_xy=True)
SNAPSHOT = Path("Data/raw/gugik")


def bounds(tile):
    return tuple(tile[key] for key in BBOX_KEYS)


def cell(x, y):
    return floor((x - X0) / TILE), floor((y - Y0) / TILE)


def cellbox(ij):
    i, j = ij
    return box(X0 + i * TILE, Y0 + j * TILE, X0 + (i + 1) * TILE, Y0 + (j + 1) * TILE)


def project(g):
    return transform(g, lambda coords: np.column_stack(CRS.transform(coords[:, 0], coords[:, 1])))


def coverage(value, geom):
    return round(100 * value.intersection(geom).area / geom.area, 1) if geom.area else 0.0


def raster_cover():
    extents = defaultdict(list)
    errors = Counter()
    for directory in sorted(SNAPSHOT.iterdir()):
        kind = next((name for name in ("nmt", "orto", "nmpt") if f"gugik-{name}-" in directory.name), None)
        if not kind:
            continue
        for file in directory.rglob("*"):
            if file.suffix.lower() not in {".asc", ".tif"}:
                continue
            try:
                with rasterio.open(file) as ds:
                    # Uzgodnione metadane źródeł w repo stosują EPSG:2180.
                    if (ds.crs and ds.crs.to_epsg() not in (2180, 9651)) or not (100000 < ds.bounds.left < 950000):
                        errors[kind] += 1
                        continue
                    extents[kind].append(box(*ds.bounds))
            except (OSError, rasterio.errors.RasterioError):
                errors[kind] += 1
    return {kind: union_all(boxes) for kind, boxes in extents.items()}, {k: len(b) for k, b in extents.items()}, dict(errors)


def inspect():
    yaml_tiles = {}
    for file in Path("Data/Regions").glob("*/region.yaml"):
        conf = yaml.safe_load(file.read_text(encoding="utf8"))
        yaml_tiles[conf["id"]] = conf["bbox"]
    offsets = {tid: bounds(b) != bounds(yaml_tiles[tid]) for tid, b in TILES.items() if tid in yaml_tiles}
    occupied = {cell(b["xmin"] + 1, b["ymin"] + 1): tid for tid, b in TILES.items()}
    assert len(occupied) == len(TILES)
    existing = union_all([box(*bounds(b)) for b in TILES.values()])

    raw_links = json.loads((ASSET / "route_links.json").read_text(encoding="utf8"))
    network = {
        "yaml": len(yaml_tiles), "graph": len(TILES),
        "only_yaml": sorted(yaml_tiles.keys() - TILES.keys()),
        "only_graph": sorted(TILES.keys() - yaml_tiles.keys()),
        "bbox_diff": [tid for tid, diff in offsets.items() if diff],
        "links": [{"id": link["id"], "tile": link["tile"], "destination": link["destination"]} for link in raw_links["links"]],
        "corridors": {c["id"]: {"tiles": len(c["tiles"]), "missing": c["missing"], "joins": len(c["joins"])}
                      for c in raw_links["corridors"]},
    }
    land = [(kind, project(shape(raw_geom))) for _, kind, raw_geom in RAW["land"]]
    land_tree = STRtree([g for _, g in land])
    buildings = STRtree([Point(coord) for coord in RAW["buildings"]])
    objects = STRtree([Point(x, y) for _, x, y, _ in RAW["objects"]])
    raster, raster_files, raster_errors = raster_cover()
    prg = json.loads(Path("Data/Admin/powiaty_prg.geojson").read_text(encoding="utf8"))
    counties = [(f["properties"]["teryt"], make_valid(shape(f["geometry"]))) for f in prg["features"]]
    county_cover = union_all([g for _, g in counties])

    results = []
    for label, refs, anchors in ROUTES:
        path, snap = find_path(refs, anchors)
        points = [edge[0] for edge in path] + [path[-1][1]]
        line = LineString(points)
        ordered = dict()
        way_m, road_m = Counter(), Counter()
        risks = {}
        blocked = []
        for a, b, osm_id, tags in path:
            seg = LineString([a, b])
            ca, cb = cell(*a), cell(*b)
            crossed = []
            for i in range(min(ca[0], cb[0]), max(ca[0], cb[0]) + 1):
                for j in range(min(ca[1], cb[1]), max(ca[1], cb[1]) + 1):
                    ij = i, j
                    piece = seg.intersection(cellbox(ij))
                    if piece.length > 0.01:
                        crossed.append((Point(a).distance(piece), ij, piece.length))
            if tags.get("hgv") == "no" or tags.get("maxweight") == "3.5":
                blocked.append([a, b])
            for _, ij, m in sorted(crossed):
                ordered[ij] = ordered.get(ij, 0) + m
                if ij not in occupied:
                    way_m[(osm_id, tags["ref"])] += m
                    road_m[tags["highway"]] += m
                    limits = {k: tags[k] for k in tags if k.startswith("max") or k.startswith("hgv")
                              or k in ("access", "access:conditional", "motor_vehicle")}
                    if limits:
                        risks[osm_id] = limits
        new_cells = [ij for ij in ordered if ij not in occupied]
        footprints = union_all([cellbox(ij) for ij in new_cells])
        new_buffer = line.buffer(BUFFER).intersection(footprints)
        covers = defaultdict(list)
        for index in land_tree.query(new_buffer):
            kind, geom = land[int(index)]
            if not geom.is_valid:
                geom = make_valid(geom)
            if geom.intersects(new_buffer):
                covers[kind].append(geom.intersection(new_buffer))
        areas = {kind: round(union_all(parts).area / 10000, 2) for kind, parts in sorted(covers.items())}
        bcounts = {ij: len(buildings.query(cellbox(ij), predicate="intersects")) for ij in new_cells}
        poi = defaultdict(dict)
        for index in objects.query(new_buffer, predicate="intersects"):
            osm_id, x, y, cats = RAW["objects"][int(index)]
            for cat in cats:
                poi[cat][osm_id] = [round(x), round(y)]
        # Rejestr granic pokazuje pokrycie AOI, jego procent to dolne ograniczenie dla znanych powiatów.
        stat = {
            "label": label, "anchors": anchors, "snap_m": [round(d) for d in snap],
            "total_km": round(line.length / 1000, 2),
            "new_km": round(sum(ordered[t] for t in new_cells) / 1000, 2),
            "cells": [{"ij": ij, "km": round(m / 1000, 3), "existing": occupied.get(ij),
                       "buildings": bcounts.get(ij)} for ij, m in ordered.items()],
            "old_ids": [occupied[ij] for ij in ordered if ij in occupied],
            "new_cell_count": len(new_cells), "buildings": sum(bcounts.values()),
            "max_buildings": max(bcounts.values(), default=0),
            "building_km2": round(sum(bcounts.values()) / footprints.area * 1e6, 1) if footprints.area else 0,
            "road_new_km": {k: round(v / 1000, 2) for k, v in sorted(road_m.items())},
            "ref_new_km": {ref: round(sum(m for (_, t), m in way_m.items() if t == ref) / 1000, 2)
                           for ref in sorted({ref for _, ref in way_m})},
            "blocked_segments": blocked, "route_tags": risks, "reused_way_edges": len(path) - len({tuple(sorted([a, b])) for a, b, _, _ in path}),
            "land_ha": areas, "buffer_ha": round(new_buffer.area / 10000, 1), "poi": poi,
            "raster_pct": {kind: coverage(geom, footprints) for kind, geom in sorted(raster.items())},
            "known_counties": [code for code, g in counties if g.intersection(footprints).area > 0],
            "prg_pct": coverage(county_cover, footprints),
            "point_chain": [[round(x, 2), round(y, 2)] for x, y in points],
        }
        results.append(stat)
        print(label, {k: stat[k] for k in ("total_km", "new_km", "new_cell_count", "building_km2",
              "max_buildings", "raster_pct", "known_counties", "ref_new_km", "reused_way_edges", "old_ids")})
        print("  ", areas, {k: len(v) for k,v in poi.items()}, risks)
    boundary = project(shape(RAW["boundary"]))
    return {"network": network, "lattice": [X0, Y0, TILE], "buffer_m": BUFFER, "raster_files": raster_files,
            "raster_errors": raster_errors, "routes": results, "tiles": TILES, "boundary": mapping(boundary)}


if __name__ == "__main__":
    (OUT / "pomiary.json").write_text(json.dumps(inspect(), indent=2, ensure_ascii=False), encoding="utf8")

