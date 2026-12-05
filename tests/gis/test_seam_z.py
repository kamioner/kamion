import sys
from pathlib import Path

import numpy as np
import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools/worldgen/qa"))
import seam_z as QA


SEAM = {"axis": "x", "at": 0.0, "lo": -10.0, "hi": 10.0, "normal_ab": (1.0, 0.0)}


def end(node, way=42, direction=1.0, bridge=False, surface="asphalt"):
    return QA.End(node, way, "service", (0.0, 0.0), (direction, 0.0), bridge, surface)


def test_same_position_can_have_different_ways_and_levels():
    a = [end("a", direction=-1.0), end("upper", way=43, direction=-1.0, bridge=True)]
    b = [end("unrelated", way=44), end("upper2", way=43, bridge=True), end("b")]
    assert [(x.node, y.node) for x, y in QA.matched_ends(a, b, SEAM)] == [
        ("a", "b"), ("upper", "upper2"),
    ]


def flat_triangle(z):
    return np.array([[[-5, -5, z], [5, -5, z], [0, 5, z]]], dtype=float)


def test_section_tracks_road_under_deck_and_change_to_concrete(monkeypatch):
    geometry = {
        ("a", "road"): {"road_asphalt": flat_triangle(100.0)},
        ("b", "road"): {"road_asphalt_new": flat_triangle(99.88), "road_concrete": flat_triangle(100.01)},
        ("a", "bridge"): {"road_asphalt": flat_triangle(108.5)},
        ("a", "road_collision"): {"collision_asphalt": np.concatenate([flat_triangle(100), flat_triangle(108.5)])},
        ("b", "road_collision"): {"collision_asphalt": np.concatenate([flat_triangle(99.88), flat_triangle(100.01)])},
    }
    monkeypatch.setattr(QA.SS, "tris", lambda root, tile, node, centre, world: geometry.get((tile, node), {}))
    r = {"origin": {"x": 0.0, "y": 0.0}}
    t = np.array([0.0, 1.0])
    a = QA.section("a", r, end("a", direction=-1.0), np.array([-1.0, 0.0]), t)
    b = QA.section("b", r, end("b", surface="concrete"), np.array([1.0, 0.0]), t)
    assert a[0]["hits"]["bridge/road_asphalt"] == [108.5]
    for layer in ("lod0", "collision"):
        assert QA.compare(a, b, layer)[2:] == (0.01, [0.01, 0.01], "PASS")


def rows(*values):
    return [{"inside_m": d, "lateral_m": 0.0,
             "lod0": heights[0] if len(heights) == 1 else None, "lod0_candidates": heights}
            for d, heights in zip(QA.DISTANCES, values)]


def test_grade_removed_at_edge_without_relaxing_the_tolerance():
    a = rows([100.005], [100.015], [100.03])
    b = rows([], [99.905], [99.89])
    assert QA.compare(a, b, "lod0")[2:] == (-0.08, [-0.08, -0.08], "PASS")
    b = rows([], [99.884], [99.869])
    assert QA.compare(a, b, "lod0")[2:] == (-0.101, [-0.101, -0.101], "FAIL")


@pytest.mark.parametrize(("a", "status"), [
    (rows([100.02, 100.04], [100.03, 100.05]), "PASS"),
    (rows([100.02, 100.20], [100.03, 100.21]), "UNVERIFIED"),
    (rows([100.22, 100.24], [100.23, 100.25]), "FAIL"),
    (rows([], [100.03]), "UNVERIFIED"),
])
def test_overlapping_same_material_preserves_possible_step_range(a, status):
    assert QA.compare(a, rows([100.0], [100.0]), "lod0")[-1] == status
