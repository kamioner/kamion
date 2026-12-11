"""Audit the Białystok tile lattice from the pinned PRG feature and Git inputs."""
import csv
import hashlib
import json
import math
from pathlib import Path
import subprocess

from pyproj import Transformer
from shapely import box, transform, union_all
from shapely.geometry import shape
import yaml

OUT = Path(__file__).resolve().parent
BASE = (776971, 595199)
SIDE = 2048


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def area(geometry):
    return round(geometry.area / 1e6, 9)


def bbox(i, j):
    x, y = BASE[0] + SIDE * i, BASE[1] + SIDE * j
    return x, y, x + SIDE, y + SIDE


def grid_index(bounds):
    i, j = ((bounds[k] - BASE[k]) / SIDE for k in range(2))
    if i.is_integer() and j.is_integer() and bbox(int(i), int(j)) == bounds:
        return int(i), int(j)
    return None


def audit():
    source = OUT / "prg-bialystok.geojson"
    feature = read_json(source)
    assert feature["properties"]["kod"] == "2061011"
    project = Transformer.from_crs(4326, 2180, always_xy=True).transform
    city = transform(shape(feature["geometry"]), project, interleaved=False)
    assert city.is_valid and not city.is_empty
    git_paths = subprocess.check_output(
        ["git", "ls-files", "Data/regions", "Data/Regions"], text=True
    ).splitlines()
    data = {}
    for filename in git_paths:
        path = Path(filename)
        if path.name in ("region.yaml", "ortho.json"):
            data.setdefault(path.parent.name, {})[path.name] = path

    rows = []
    active = {}
    all_tiles = []
    for name, paths in sorted(data.items()):
        bounds = None
        definition_only = False
        if region := paths.get("region.yaml"):
            record = yaml.safe_load(region.read_text(encoding="utf-8-sig"))
            assert record["id"] == name
            definition_only = bool(record.get("definition_only"))
            assert record["crs"]["horizontal"].startswith("EPSG:2180")
            bounds = tuple(float(record["bbox"][key]) for key in ("xmin", "ymin", "xmax", "ymax"))
        ortho = paths.get("ortho.json")
        ortho_bounds = tuple(read_json(ortho)["bounds"]) if ortho else None
        if bounds is None:
            bounds = ortho_bounds
        tile = box(*bounds)
        assert tile.area > 0
        all_tiles.append(tile)
        city_part = tile.intersection(city)
        if city_part.area:
            active[name] = tile
        rows.append({
            "region": name,
            "bbox_epsg2180": " ".join(map(str, bounds)),
            "grid": grid_index(bounds),
            "ortho_bounds": "zgodne" if ortho_bounds == bounds else "rozbieżne" if ortho else "brak ortho.json",
            "city_km2": area(city_part),
            "definition_only": definition_only,
        })

    covered = city.intersection(union_all(list(active.values())))
    gap = city.difference(covered)
    authored_only = {row["region"] for row in rows if row["definition_only"]} & active.keys()
    built = city.intersection(union_all([tile for name, tile in active.items() if name not in authored_only]))
    positions = [math.floor((coordinate - BASE[k % 2]) / SIDE) for k, coordinate in enumerate(city.bounds)]
    cells = []
    for j in range(positions[1], positions[3] + 1):
        for i in range(positions[0], positions[2] + 1):
            tile = box(*bbox(i, j))
            part = city.intersection(tile)
            if not part.area:
                continue
            existing = [name for name, geometry in active.items() if geometry.intersection(tile).area]
            cells.append({
                "ij": [i, j], "bbox": bbox(i, j), "city_km2": area(part),
                "gap_km2": area(gap.intersection(tile)), "existing": existing,
            })
    new = [cell for cell in cells if cell["gap_km2"] > 0]
    proposed_shapes = [box(*cell["bbox"]) for cell in new]
    proposed = union_all(proposed_shapes)
    measured = {
        "source_sha256": hashlib.sha256(source.read_bytes()).hexdigest(),
        "city_bounds": city.bounds, "registered_metadata": len(rows),
        "city_km2": area(city), "covered_km2": area(covered), "gap_km2": area(gap),
        "non_definition_km2": area(built), "non_definition_gap_km2": area(city.difference(built)),
        "definition_only_city": sorted(authored_only),
        "sum_of_individual_intersections_km2": round(sum(city.intersection(t).area for t in active.values()) / 1e6, 9),
        "new_tiles_overlap_km2": area(proposed.intersection(union_all(all_tiles))),
        "remaining_km2": area(gap.difference(proposed)), "cells": cells,
    }
    assert abs(sum(tile.area for tile in proposed_shapes) - proposed.area) < 1e-6
    with (OUT / "bounds.csv").open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=rows[0].keys())
        writer.writeheader()
        writer.writerows(rows)
    (OUT / "pokrycie.json").write_text(json.dumps(measured, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    return city, active, covered, new


if __name__ == "__main__":
    city, active, covered, new = audit()
    print(f"City {area(city):.6f} km2, covered {area(covered):.6f} km2; {len(active)} registered, {len(new)} missing")
    for cell in new:
        print(cell)
