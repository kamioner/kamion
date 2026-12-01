"""Odtwarza geometrię fali 26 z zatwierdzonego PBF, bez budowy świata."""
import csv
import hashlib
import json
import math
import sys
from pathlib import Path

from shapely.geometry import LineString, Point, box

PLAN = Path(__file__).resolve().parent
ROOT = PLAN.parents[2]
OUT = ROOT / "artifacts/codex-etap8-plan-s25"
sys.path.insert(0, str(PLAN.with_name("d67-etap7-propozycje")))
import pomiar as osm


def write_json(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def write_csv(name, fields, rows):
    with (PLAN / name).open("w", encoding="utf-8", newline="") as stream:
        writer = csv.writer(stream, lineterminator="\n")
        writer.writerow(fields)
        writer.writerows(rows)


def xy(point):
    return [round(n, 6) for n in point]


def route_line(rows):
    return LineString([rows[0]["points"][0]] + [p for row in rows for p in row["points"][1:]])


def geometry():
    with osm.PBF.open("rb") as stream:
        if hashlib.file_digest(stream, "sha256").hexdigest() != osm.SHA:
            raise ValueError("Niezgodny SHA PBF")
    ways, nodes, context = osm.load()
    result = osm.evaluate(ways, nodes, context, osm.existing_tiles(), *osm.ROUTES["S8"], "S8")
    visits, back = result["visits"], result["back_visits"]
    cells = list(dict.fromkeys(tuple(v["ij"]) for v in visits + back))
    tiles = {cells[0]: "s8-12"}
    tiles.update({cell: f"s8-zambrow-{n:02}" for n, cell in enumerate(cells[1:], 1)})
    result["tiles"] = [dict(id=tiles[cell], ij=cell, bbox=osm.bounds(*cell)) for cell in cells]
    corner = osm.bounds(-26, -7)
    neighborhood = box(corner[0], corner[1], corner[2]+osm.T, corner[3]+osm.T)
    for key in ("rows", "back_rows"):
        line = route_line(result[key])
        rows = [r for r in result[key] if r["tags"].get("bridge", "no") != "no"]
        for seam in [s for s in result["seams"] if (s["direction"] == "tam") == (key == "rows")]:
            p = Point(seam["xy"])
            seam["nearest_bridge_m"] = min(LineString(r["points"]).distance(p) for r in rows)
        result[key+"_corner"] = [
            {"shift_x_m": dx, "shift_y_m": dy, "short_cell_m": round(line.intersection(
                box(corner[0], corner[1], corner[2]+dx, corner[3]+dy)).length, 3),
             "bridge_cuts": [r["way"] for r in rows if any(
                 LineString(r["points"]).crosses(edge) for edge in (
                     LineString([(corner[2]+dx, corner[1]), (corner[2]+dx, corner[3]+osm.T)]),
                     LineString([(corner[0], corner[3]+dy), (corner[2]+osm.T, corner[3]+dy)])))
                 and LineString(r["points"]).intersects(neighborhood)]}
            for dx, dy in ((0, 0), (0, -128), (0, 128), (-128, 0), (128, 0))
        ]
    result["water"] = {}
    for tile in result["tiles"]:
        area = box(*tile["bbox"])
        result["water"][tile["id"]] = sorted({wid for wid, (tags, feature) in context.items()
            if tags.get("waterway") in {"river", "stream", "canal"} and any(
                LineString(row["points"]).intersects(feature.intersection(area))
                for row in result["rows"] + result["back_rows"] if row["tags"].get("bridge", "no") != "no")})
    OUT.mkdir(exist_ok=True, parents=True)
    write_json(OUT / "geometria.json", result)


if __name__ == "__main__":
    geometry()
