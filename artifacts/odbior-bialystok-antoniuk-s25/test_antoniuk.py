"""Run from repo root with wgpy.cmd -m pytest -q -s <this file>."""
import csv
import json
from itertools import pairwise
from math import dist, sqrt
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
TILE = ROOT / "Data/Regions/bialystok-antoniuk"
GRAPH = json.loads((TILE / "roads.graph.json").read_bytes())
ROUTE = json.loads((TILE / "route_start.json").read_bytes())


def test_reference_crossings():
    with (ROOT / "research/refs-bialystok-antoniuk/szwy.csv").open(encoding="utf-8-sig") as file:
        rows = list(csv.DictReader(file))
    assert len(rows) == 24
    errors = []
    for row in rows:
        point = float(row["E"]), float(row["N"])
        errors.append(min(dist(point, end[:2]) for edge in GRAPH["edges"]
                          if str(edge["osm_way"]) == row["way"]
                          for end in (edge["geometry"][0], edge["geometry"][-1])))
    print("crossings", len(errors), "max distance m", max(errors))
    # XY rounded to 0.01 m in the reference and 0.001 m in the graph.
    assert max(errors) <= sqrt(2) * (0.005 + 0.0005)


def test_control_route():
    ids = {e["id"] for e in GRAPH["edges"]}
    assert set(ROUTE["edge"]) <= ids
    pairs = {frozenset((e["from"], e["to"])) for e in GRAPH["edges"]}
    nodes = ROUTE["graph_nodes"]
    assert all(frozenset(pair) in pairs for pair in pairwise(nodes))
    points = ROUTE["points_en"]
    assert len(points) == len(ROUTE["edge"])
    assert all(abs(x) <= 1024 and abs(y) <= 1024 for x, y in points)
    print("nodes", len(nodes), "samples", len(points), "length_m", ROUTE["length_m"])

def test_city_budget_for_candidate():
    import runpy
    suite = runpy.run_path(str(ROOT / "tests/gis/test_city_budget_s25.py"))
    frames = json.loads((TILE / "generated/streetscape_qa.json").read_bytes())["mesh_budget"]["frame_estimate"]
    for tier in ("tris_high", "tris_low"):
        worst = max(frames, key=lambda row: row[tier])
        print(tier, worst[tier], worst["camera"])
    suite["test_tile_frame_budget"](TILE.name)
