"""ADR 0262: the start of every region of the start-menu catalog is behind the region-edge closure and on an open road.

Owner report 2026-11-15 (A16, APK d67-full): every start stood OUTSIDE a barrier row ("road end behind, blocks ahead"),
dk65-05 inside the row. Cause: the start route of a corridor tile begins ON the tile edge (first graph node = boundary),
the importer closes the road up to 60 m inside the tile (WorldEdgeBuilder.ClosureSetbackM, ADR 0169) and the start was a
fixed 12 m (ADR 0229).

This file checks the committed data only (stdlib, no Data/raw):
  - the catalog is what scripts/export-region-catalog.py derives (not stale),
  - a route that starts on the region edge starts far enough inside for the whole combination to stand behind the
    closure with the required margin (the bound below is the worst case, closure at the full setback),
  - the first 300 m of the route after the start use no road that is closed or under construction (D65: the new DK65
    carriageway in dk65-05 / dk65-06 is a building site; the old road is the open one).
The exact closure geometry (resolved rows, short edges) and the scene colliders are checked in Unity:
game/Assets/_Project/Tests/EditMode/StartClearanceTests.cs (ADR 0169 p.2: no Python copy of ReadExits).
"""
import importlib.util
import json
import math
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[2]
CATALOG = REPO / "game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json"
REGIONS = REPO / "Data/Regions"

CLOSURE_SETBACK_M = 60.0     # WorldEdgeBuilder.ClosureSetbackM
REAR_M = 11.30               # StartClearance.RearM: tractor origin -> rear end of the 13.6 m trailer
BOARDS_M = 0.75              # U-20 boards in front of the barrier row (inner side)
MARGIN_M = 0.5               # task: free space around the combination
AHEAD_FREE_M = 300.0         # task: open route ahead of the start
MIN_AHEAD_M = 100.0          # RegionStart.MinAheadM


def _catalog():
    return json.loads(CATALOG.read_text(encoding="utf-8"))["regions"]


REGION_IDS = [r["id"] for r in _catalog()]


def _exporter():
    spec = importlib.util.spec_from_file_location("export_region_catalog", REPO / "scripts/export-region-catalog.py")
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


def _load(region):
    rdir = REGIONS / region
    route = json.loads((rdir / "route_start.json").read_text(encoding="utf-8"))
    graph = json.loads((rdir / "roads.graph.json").read_text(encoding="utf-8"))
    return rdir, route, graph


def _stations(points):
    s = [0.0]
    for (x0, y0), (x1, y1) in zip(points, points[1:]):
        s.append(s[-1] + math.hypot(x1 - x0, y1 - y0))
    return s


def test_catalog_has_all_regions():
    # ADR 0229: a region with an exported start route must appear once in the catalog.
    catalog_ids = set(REGION_IDS)
    route_ids = {path.parent.name for path in REGIONS.glob("*/route_start.json")}
    assert len(catalog_ids) == len(REGION_IDS), "Duplicate region IDs in the catalog"
    # pending = the exporter's own pending set (candidates + unregistered stage queues + podlasie coverage cards),
    # not only catalog candidates: GIS cards carry control routes before menu registration (commit 28ce111f70)
    pending = _exporter().pending_ids(json.loads(CATALOG.read_text(encoding="utf8")))
    assert catalog_ids == route_ids - pending, (
        f"Missing from catalog: {sorted(route_ids - catalog_ids)}; "
        f"Catalog entries without a start route: {sorted(catalog_ids - route_ids)}"
    )


def test_catalog_is_what_the_exporter_derives():
    exp = _exporter()
    stale = []
    for r in _catalog():
        d = exp.derived(r["id"])
        stale += [f"{r['id']}.{k}: {r.get(k)} -> {v}" for k, v in d.items() if r.get(k) != v]
    assert not stale, "python scripts/export-region-catalog.py:\n" + "\n".join(stale)


@pytest.mark.parametrize("region", REGION_IDS)
def test_start_is_inside_the_edge_closure(region):
    entry = next(r for r in _catalog() if r["id"] == region)
    _, route, graph = _load(region)
    boundary = {n["id"] for n in graph["nodes"] if n.get("boundary")}
    start, length = float(entry["startS"]), float(route["length_m"])
    if entry.get("noStart"):
        # ADR 0231 §5a: corner tile without any standalone start; allowed only when no start can exist on the route: behind
        # the entry closure there is no AHEAD_FREE_M of open route before the exit closure (60 m before the far edge)
        need = CLOSURE_SETBACK_M + BOARDS_M + REAR_M + MARGIN_M
        assert route["graph_nodes"][0] in boundary and length < need + AHEAD_FREE_M + CLOSURE_SETBACK_M, (
            f"{region}: noStart on a route of {length} m - a start behind the closure exists, remove the marker")
        return
    assert 0.0 <= start <= length - MIN_AHEAD_M, f"{region}: startS {start} on a route of {length} m"
    if route["graph_nodes"][0] in boundary:
        need = CLOSURE_SETBACK_M + BOARDS_M + REAR_M + MARGIN_M
        assert start >= need, (
            f"{region}: the start route begins on the region edge; the closure stands up to {CLOSURE_SETBACK_M:.0f} m inside, "
            f"startS {start} m leaves the combination outside / in the barrier row (need >= {need:.2f} m)")


@pytest.mark.parametrize("region", REGION_IDS)
def test_route_after_the_start_uses_open_roads_only(region):
    entry = next(r for r in _catalog() if r["id"] == region)
    rdir, route, graph = _load(region)
    edges = {e["id"]: e for e in graph["edges"]}
    dropped = set()
    filt = rdir / "graph_filter.authored.json"
    if filt.exists():
        dropped = set(json.loads(filt.read_text(encoding="utf-8")).get("drop_osm_ways", []))
    s = _stations(route["points_en"])
    start = float(entry["startS"])
    bad = []
    for station, eid in zip(s, route["edge"]):
        if station < start - REAR_M or station > start + AHEAD_FREE_M:
            continue
        e = edges.get(eid)
        assert e is not None, f"{region}: route edge {eid} is not in roads.graph.json (route_start.json stale)"
        attrs = e.get("attrs", {})
        hw = (attrs.get("highway") or {}).get("v")
        closed = hw in ("construction", "proposed") or bool((attrs.get("construction") or {}).get("v")) or e.get("osm_way") in dropped
        if closed:
            bad.append((round(station, 1), eid, hw))
    assert not bad, f"{region}: closed / building-site road within {AHEAD_FREE_M:.0f} m of the start: {bad[:5]}"


# ADR 0231 §5a: noStart is reserved for designated short corner tiles.
CORNER_TILES_0231 = {
    "dk65-monki-03", "dk65-monki-05", "monki-e", "dw671-tykocin-02",
    "bialystok-wygoda",  # D81: 91 m of Andersa across the SW corner (ADR 0278 tile 5).
    "dw676-suprasl-01", "dw676-suprasl-06",
    "s8-zambrow-17", "s8-zambrow-19", "s8-zambrow-21",
    "dk19-sokolka-02", "dk19-sokolka-18", "dk19-sokolka-20",
}
DK65_NORTH_CORNER_TILES = {"dk65-grajewo-06", "dk65-grajewo-11", "dk65-grajewo-13", "dk65-grajewo-22"}


def test_no_start_marker_only_on_corner_tiles_and_matches_route_endpoints():
    marked = {r["id"] for r in _catalog() if r.get("noStart")}
    unexpected = marked - CORNER_TILES_0231 - DK65_NORTH_CORNER_TILES
    assert not unexpected, f"noStart outside the approved corner tiles: {sorted(unexpected)}"
    for rid in REGION_IDS:
        ep = REGIONS / rid / "route_endpoints.json"
        authored = ep.exists() and bool(json.loads(ep.read_text(encoding="utf-8")).get("no_standalone_start"))
        assert authored == (rid in marked), f"{rid}: route_endpoints.json no_standalone_start {authored} vs catalog noStart"
