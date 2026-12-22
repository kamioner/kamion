"""route_start drives clear: swept corridor and wheel-track profile against the collision Unity builds (r4 blocker).

Corridor: vehicle 2.55 m + 0.5 m margin each side, 0.30-4.0 m above the driven surface, the whole route; no
collision triangle of road_collision / terrain_lod2 (`chunk_*.low.glb`) or prop collider box (street_props.glb)
inside it. Profile: on the wheel tracks (+-1.0 m) and the centre no height jump > 3 cm per 0.5 m beyond the local
grade. Checks the regenerated world in Data/raw/derived/<id>/world (build_world.py CLI output); details and the
collider model in tests/gis/route_corridor.py. Before the fix (v3.1): 85 obstructed stations (Andersa walled ramp
cap, wall and guard rail at s = 567-609 m) and 18 steps (kerb ridges of 13-20 cm at s = 602-634 m).
"""

from __future__ import annotations

import pytest

import route_asphalt as RA
import route_corridor as RC
from conftest import REGION_DIR, REGION_ID, REPO, require_lfs

WORLD = REPO / "Data" / "raw" / "derived" / REGION_ID / "world"
PROPS = REPO / "art-source" / "world" / "props" / "street_props.glb"
ROUTE = REGION_DIR / "route_start.json"


@pytest.fixture(scope="module")
def corridor():
    if not (WORLD / "chunk_0_0.low.glb").exists():
        pytest.skip("world not built (run tools/worldgen/roads/build_world.py)")
    require_lfs(PROPS)
    return RC.check(WORLD, PROPS, ROUTE)


@pytest.fixture(scope="module")
def asphalt_check():
    import json
    import numpy as np
    if not (WORLD / "chunk_0_0.low.glb").exists():
        pytest.skip("world not built (run tools/worldgen/roads/build_world.py)")
    pts = np.asarray(json.loads(ROUTE.read_text(encoding="utf-8"))["points_en"], dtype=np.float64)
    return RA.check_polyline(RA.TileCollision(REGION_ID, repo=REPO), pts, step=RA.STEP_M, lats=RA.WHEEL_LAT)


def test_route_has_surface_everywhere(corridor):
    assert corridor["length_m"] > 2300
    assert not corridor["no_surface"], corridor["no_surface"][:20]


def test_route_corridor_is_clear(corridor):
    hits = corridor["hits"]
    first = {}
    for h in hits:
        first.setdefault(h["obj"], h)
    assert not hits, f"{len({h['s'] for h in hits})} obstructed stations; first per object: {list(first.values())}"


def test_route_profile_has_no_steps(corridor):
    st = corridor["steps"]
    assert not st, f"{len(st)} steps > {RC.STEP_MAX} m per {RC.STEP} m (s, lat, jump): {st[:20]}"


def test_route_has_no_blocking_asphalt_gaps(asphalt_check):
    blocking = [e for e in asphalt_check["events"] if e["stops"] == "TAK"]
    assert not blocking, f"{len(blocking)} blocking asphalt gaps on route_start: {blocking[:5]}"


def test_asphalt_checker_detects_synthetic_gap_and_ignores_overpass():
    import numpy as np

    def quad(x0, x1, y0, y1, z):
        return np.array([[[x0, y0, z], [x1, y0, z], [x1, y1, z]],
                         [[x0, y0, z], [x1, y1, z], [x0, y1, z]]], dtype=np.float64)

    class FakeTile:
        tile_bbox = (0.0, -10.0, 40.0, 10.0)

        def query_points_by_mat(self, xy):
            asp = RA.SurfaceIndex(np.concatenate([quad(0, 10, -4, 4, 10.4), quad(25, 40, -4, 4, 10.4)]))
            ter = RA.SurfaceIndex(quad(0, 40, -10, 10, 9.95))
            # Overhead viaduct deck far above the ground road must NOT mask the gap below or steal s=0
            deck = RA.SurfaceIndex(quad(0, 5, -4, 4, 16.5))
            out = [{} for _ in range(len(xy))]
            for m, idx in (("asphalt", asp), ("terrain", ter), ("paving", deck)):
                pi, zs = idx.query_batch(xy)
                for p, z in zip(pi.tolist(), zs.tolist()):
                    out[p].setdefault(m, []).append(z)
            return out

    pts = np.array([[0.0, 0.0], [40.0, 0.0]], dtype=np.float64)
    res = RA.check_polyline(FakeTile(), pts, step=1.0, lats=RA.WHEEL_LAT)
    assert len(res["events"]) == 1
    ev = res["events"][0]
    assert ev["stops"] == "TAK"
    assert ev["center_length_m"] >= 14.0
    assert ev["entry_drop_m"] == pytest.approx(-0.45, abs=0.02)
    assert ev["exit_rise_m"] == pytest.approx(0.45, abs=0.02)
    assert set(ev["tracks"]) == {"L", "C", "R"}
