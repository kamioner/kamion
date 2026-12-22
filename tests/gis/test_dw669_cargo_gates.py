"""Oferta dw669-palety: bramy placów otwarte w danych autorskich, ościeża na płocie OSM."""
from __future__ import annotations

import json
import math
from pathlib import Path

import yaml

ROOT = Path(__file__).resolve().parents[2]

CASES = (
    {
        "tile": "dw669-bacieczki",
        "id": "bacieczki-palety-open-gate",
        "node": 2356666266,
        "fence": 902221148,
        "width_m": 7.0,
        "ways": {226930232, 599366962},
    },
    {
        "tile": "dw669-wiadukt",
        "id": "wiadukt-palety-open-gate",
        "node": 2292951686,
        "fence": 220134982,
        "width_m": 5.0,
        "ways": {1486291636, 220167930},
    },
)


def _overrides(tile: str) -> list[dict]:
    doc = yaml.safe_load((ROOT / "Data/Regions" / tile / "overrides.yaml").read_text(encoding="utf-8"))
    return list(doc.get("overrides") or [])


def _fence(tile: str, way: int) -> list[tuple[float, float]]:
    src = json.loads((ROOT / "Data/Regions" / tile / "generated/streetscape_sources.json").read_text(encoding="utf-8"))
    for f in src["osm"]["ways"]:
        if int(f["osm_way"]) == way:
            return [(float(p[0]), float(p[1])) for p in f["geometry"]["coordinates"]]
    raise AssertionError(f"brak płotu osm:way/{way} w {tile}")


def _dist_to_polyline(pt, line) -> float:
    best = 1e9
    for a, b in zip(line, line[1:]):
        ex, ey = b[0] - a[0], b[1] - a[1]
        l2 = ex * ex + ey * ey
        if l2 <= 1e-12:
            d = math.hypot(pt[0] - a[0], pt[1] - a[1])
        else:
            f = max(0.0, min(1.0, ((pt[0] - a[0]) * ex + (pt[1] - a[1]) * ey) / l2))
            d = math.hypot(pt[0] - (a[0] + ex * f), pt[1] - (a[1] + ey * f))
        best = min(best, d)
    return best


def test_dw669_palety_yard_gates_are_authored_open():
    trip = next(
        t
        for t in json.loads(
            (ROOT / "game/Assets/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json").read_text(encoding="utf-8")
        )["trips"]
        if t["id"] == "dw669-palety"
    )
    assert trip["tiles"][0] == "dw669-bacieczki"
    assert trip["goalTile"] == "dw669-wiadukt"

    for case in CASES:
        gate = next(o for o in _overrides(case["tile"]) if o.get("id") == case["id"])
        assert gate["kind"] == "open_sliding_gate"
        assert int(gate["osm_node"]) == case["node"]
        assert int(gate["osm_way"]) == case["fence"]
        jambs = [(float(p[0]), float(p[1])) for p in gate["opening_epsg2180"]]
        assert len(jambs) == 2
        fence = _fence(case["tile"], case["fence"])
        for jamb in jambs:
            assert _dist_to_polyline(jamb, fence) <= 0.5
        opening = math.hypot(jambs[0][0] - jambs[1][0], jambs[0][1] - jambs[1][1])
        assert abs(opening - case["width_m"]) <= 0.15

        graph = json.loads((ROOT / "Data/Regions" / case["tile"] / "roads.graph.json").read_text(encoding="utf-8"))
        widths = {
            float(e["attrs"]["width"]["v"])
            for e in graph["edges"]
            if e.get("osm_way") in case["ways"] and (e.get("attrs") or {}).get("width", {}).get("src") == "bdot10k"
        }
        assert widths == {case["width_m"]}
