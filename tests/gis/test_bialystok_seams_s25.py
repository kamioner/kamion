"""Regression for the industrial access and the shared Starosielce terrain sample."""
import hashlib
import json
from pathlib import Path

from tools.worldgen.qa.edge_closures_check import closures

ROOT = Path(__file__).resolve().parents[2] / "Data/Regions"
NORTH = "bialystok-porosly"
WEST = "bialystok-starosielce-zachod"


def graph(tile):
    path = ROOT / tile / "roads.graph.json"
    hashes = json.loads((path.parent / "build_manifest.json").read_bytes())["sha256"]
    assert hashlib.sha256(path.read_bytes()).hexdigest() == hashes[path.name]
    return json.loads(path.read_bytes())


def crossing(g, way):
    ends = {e[k] for e in g["edges"] if e["osm_way"] == way for k in ("from", "to")}
    node, = [n for n in g["nodes"] if n.get("boundary") and n["id"] in ends]
    return node["x"], node["y"], node["z_terrain"]


def test_service_access_survives_without_conflicting_barriers():
    north, west = graph(NORTH), graph(WEST)
    way = 248109972
    assert crossing(north, way) == crossing(west, way) == (772230.233, 593151.0, 140.6)
    # Retain the junction, both northern arms of w208193918 and the access to the yard.
    assert sorted(e["osm_way"] for e in north["edges"] if "n8695201665" in (e["from"], e["to"])) == [
        208193918, 208193918, way]
    assert any(e["osm_way"] == way and e["from"] == "n2549582646" for e in west["edges"])
    for tile, g in ((NORTH, north), (WEST, west)):
        rows = closures(tile, g)
        barrier, = [r for r in rows if r["way"] == way]
        assert all(barrier["row"].distance(r["row"]) >= 0.5 for r in rows if r is not barrier)


def test_starosielce_survey_matches_dw669():
    assert crossing(graph(WEST), 37732639) == crossing(graph("dw669-starosielce"), 37732639) == (
        772875.0, 591589.041, 144.59)
    meta = json.loads((ROOT / WEST / "terrain.json").read_bytes())
    hashes = json.loads((ROOT / WEST / "build_manifest.json").read_bytes())["sha256"]
    assert hashes["heightmap.r16 (not in git)"] == meta["sha256_r16"]
