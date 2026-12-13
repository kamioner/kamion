"""Gate 3 swept path: the 16.47 m combination drives G3-A / G3-B and a full lap of Rondo Bieżeństwa inside the
generated carriageway (details in swept_path_gate3.py, docs/PHYSICS_VALIDATION.md section 9).

Run:  scripts/cli-jobs/wgpy.cmd -m pytest tests/physics/test_swept_path_gate3.py -q   (needs the world build and
the .NET SDK; ~2-4 min). Tolerance: the raster cell is 0.10 m and the kerb top strip 0.15 m, so a tyre point
-0.15 m "over" the edge is within the resolution (WORKING_VALUE).
"""
from __future__ import annotations

import shutil

import pytest

import swept_path_gate3 as SP

TOL = 0.15


@pytest.fixture(scope="module")
def summary(tmp_path_factory):
    if not (SP.WORLD / "chunk_0_0.glb").exists():
        pytest.skip("world not built (tools/worldgen/roads/build_world.py)")
    if not shutil.which(SP.dotnet()[0]):
        pytest.skip(".NET SDK not found")
    return SP.run(tmp_path_factory.mktemp("swept"))["segments"]


def _tyres(res):
    return {k: v["min_clear_m"] for k, v in res["tyres"].items()}


@pytest.mark.parametrize("key", ["G3-A_wide-v15", "G3-A_wide-v25", "G3-B_wide-v15", "G3-B_wide-v25",
                                 "G3-B_lane-v15", "G3-B_lane-v25", "RING-B_lane-v15", "RING-B_lane-v25"])
def test_no_kerb_mounting(summary, key):
    bad = {k: v for k, v in _tyres(summary[key]).items() if v < -TOL}
    assert not bad, f"{key}: tyres over the kerb line (min clearance m): {bad}"


@pytest.mark.parametrize("key", ["G3-A_wide-v15", "G3-B_wide-v25", "RING-B_lane-v15", "RING-B_lane-v25"])
def test_body_clears_props(summary, key):
    b = {k: v["min_prop_clear_m"] for k, v in summary[key]["body"].items()}
    assert min(b.values()) > 0.3, f"{key}: body corner to prop collider: {b}"


def test_follower_stays_on_line(summary):
    for key, res in summary.items():
        assert res["path_err_m"] < 1.0, f"{key}: steer-axle path error {res['path_err_m']} m"
        assert res["kingpin_consistency_m"] < 0.05, key


def test_lane_centre_driver_cuts_bieżeństwa_exit(summary):
    """The .NET PathDriver follows two references here, independently of Unity's route autopilot."""
    lane = min(_tyres(summary["G3-A_lane-v15"]).values())
    wide = min(_tyres(summary["G3-A_wide-v15"]).values())
    # Keep the existing worst-case bound. B-150 measured -0.45 m on both verified snapshots.
    assert -1.6 < lane < -TOL <= wide, f"G3-A v15 minimum clearances: lane={lane} m, wide={wide} m"
    # A different kerb strike elsewhere on G3-A must not satisfy the negative control.
    # B-150: the three trailer axles reach their minima at s=364, 366 and 368 m.
    inner = summary["G3-A_lane-v15"]["tyres"]["trl_2"]
    assert inner["side"] == "R" and 364 <= inner["at_s_m"] <= 368, inner
    assert inner["min_clear_m"] < -TOL, inner


@pytest.mark.parametrize("key", ["G3-A_lane-v15", "G3-A_wide-v15"])
def test_bieżeństwa_trailer_corners(summary, key):
    """Check sampled corners separately from the tyres cutting inside the turn."""
    for corner in ("trailer_front", "trailer_rear"):
        body = summary[key]["body"][corner]
        assert body["max_overhang_beyond_edge_m"] <= TOL, (key, corner, body)
        assert body["min_prop_clear_m"] > 0.3, (key, corner, body)
