import json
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


def test_tied_ends_are_matched_independent_of_edge_order():
    a = [end("a", direction=-1.0)]
    b = [end("b"), end("c")]
    reverse = dict(SEAM, normal_ab=(-1.0, 0.0))
    for candidates in (b, b[::-1]):
        assert list(QA.matched_ends(a, candidates, SEAM)) == [(a[0], b[0])]
        assert list(QA.matched_ends(candidates, a, reverse)) == [(b[0], a[0])]


def write_graph(root, tile, interior_x, candidates):
    folder = root / "Data" / "Regions" / tile
    folder.mkdir(parents=True)
    nodes, edges = [], []
    for node, y, way in candidates:
        inside = node + "-inside"
        nodes.extend([dict(id=node, x=0, y=y, boundary=True), dict(id=inside, x=interior_x, y=y)])
        edges.append({"from": node, "to": inside, "osm_way": way, "attrs": {"highway": {"v": "service"}},
                      "geometry": [[0, y], [interior_x, y]]})
    (folder / "roads.graph.json").write_text(json.dumps(dict(nodes=nodes, edges=edges)), encoding="utf-8")
    xmin, xmax = sorted((2 * interior_x, 0))
    (folder / "region.yaml").write_text(
        f"bbox: {{xmin: {xmin}, ymin: -2, xmax: {xmax}, ymax: 2}}\norigin: {{x: 0, y: 0}}\n",
        encoding="utf-8",
    )


@pytest.mark.parametrize("direction", ["west:east", "east:west"])
@pytest.mark.parametrize(("offset", "order"), [(0.04, "correct-first"), (0.04, "wrong-first"),
                                               (0, "correct-first"), (0, "wrong-first"),
                                               (0.04, "wrong-only")])
def test_cli_measures_same_way_or_reports_no_match(tmp_path, monkeypatch, capsys, direction, offset, order):
    correct = ("east-100", 0, 100)
    wrong = ("east-200", offset, 200)
    candidates = {"correct-first": [correct, wrong], "wrong-first": [wrong, correct], "wrong-only": [wrong]}
    write_graph(tmp_path, "west", -1, [("west-100", 0, 100)])
    write_graph(tmp_path, "east", 1, candidates[order])
    monkeypatch.setattr(QA, "ROOT", tmp_path)

    def tris(root, tile, layer, centre, world):
        z = {"west": 10.0, "east": 10.02}[tile]
        materials = {"road": "road_asphalt", "road_collision": "collision_asphalt"}
        return {materials[layer]: flat_triangle(z)} if layer in materials else {}

    monkeypatch.setattr(QA.SS, "tris", tris)
    report = tmp_path / "report.json"
    args = [direction, "--ways", "100", "--overrides", "--json", str(report)]
    code = QA.main(args)
    output = capsys.readouterr().out
    results = json.loads(report.read_text(encoding="utf-8"))
    assert "target:" not in output
    if order == "wrong-only":
        assert code == 2 and results == []
        assert "no matching boundary endpoints on the same OSM way (--ways 100)" in output
        assert "OK" not in output and "PASS" not in output
    else:
        assert code == 0 and len(results) == 1
        row = results[0]
        a, b = direction.split(":")
        delta = 0.02 if a == "west" else -0.02
        assert (row["osm_way"], row["node_a"], row["node_b"]) == (100, f"{a}-100", f"{b}-100")
        assert (row["dz"], row["collision_dz"], row["status"]) == (delta, delta, "PASS")
        assert QA.main(["west:west", *args]) == 2
        assert "west | west: no matching boundary endpoints" in capsys.readouterr().out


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

def test_authored_seam_lock_survives_adjacent_express_retargeting(monkeypatch):
    from types import SimpleNamespace
    from roads import profile as P

    def chain(name, a, b):
        return SimpleNamespace(
            id=name, node_a=a, node_b=b, closed=False, sec_idx=np.zeros(31, dtype=int),
            bridge=np.zeros(31, dtype=bool), hw=np.full(31, 2.0), dirn=np.ones(31, dtype=int),
            roundabout=False, meta={}, length=15.0,
            line=SimpleNamespace(s=np.linspace(0, 15, 31), p=np.zeros((31, 2)),
                                 frame=lambda s: (None, np.zeros((len(s), 2)))),
        )

    main = chain("main", "c", "d")
    link = chain("link", "seam", "e")
    link.sec_idx[:] = 1
    sections = [SimpleNamespace(cls="S", highway="motorway", maxspeed=120, bridge=False, layer=0),
                SimpleNamespace(cls="S", highway="motorway_link", maxspeed=80, bridge=False, layer=0)]
    nodes = {n: dict(xy=np.zeros(2)) for n in ("c", "d", "seam", "e")}
    nodes["seam"].update(boundary=True, override={"z": 101.0, "seam_z_lock": True})
    net = SimpleNamespace(nodes=nodes, chains=[main, link], sec_list=sections)
    hf = SimpleNamespace(sample=lambda x, y: np.full_like(x, 100.0))
    monkeypatch.setattr(P.S, "is_express_main", lambda section: section is sections[0])
    monkeypatch.setattr(P, "shifted_end_heights", lambda net, ground: {})
    monkeypatch.setattr(P, "clearance_requirements", lambda *args: {})
    monkeypatch.setattr(P, "crossfall", lambda c: np.zeros(len(c.line.s)))
    monkeypatch.setattr(P, "match_crossfall_at_nodes", lambda net: 0)
    monkeypatch.setattr(P, "adjacent_targets", lambda *args, **kwargs: dict.fromkeys(range(31), 100.0))

    profiles = P.build_profiles(net, hf)
    assert profiles["chains"]["link"]["express_parallel_tie"]["stations"] == 31
    assert profiles["node_z"]["seam"] == 101.0
    assert link.z[0] == 101.0
    assert link.z[-1] == pytest.approx(100.0)


def test_locked_deck_height_is_exact_and_conflicting_clearance_is_reported():
    from roads import profile as P

    y = np.full(15, 110.0)
    lo = np.full(15, np.nan)
    lo[0], lo[7] = 111.0, 111.0
    weights = np.ones(15)
    z, ok = P.bounded_curvature_fit(y, weights, 1.0, 0.5, 2.0, y, lo, fixed={0: 110.0})
    assert z[0] == 110.0
    assert z[7] == pytest.approx(111.0, abs=1e-4)
    assert not ok


def test_build12_anchors_are_paired_on_the_same_osm_way():
    import yaml

    tiles = QA.ROOT / "Data" / "Regions"
    anchors = {}
    for path in sorted(tiles.glob("*/overrides.yaml")):
        source = path.read_text(encoding="utf-8")
        if "build12-seam-z-w" not in source:
            continue
        tile = path.parent.name
        ends = QA.boundary(tile)
        for item in yaml.safe_load(source)["overrides"]:
            if not item["id"].startswith("build12-seam-z-w"):
                continue
            way = int(item["id"].split("-")[3][1:])
            node = item["target"]["node"]
            matching = [e for e in ends if e.node == node and e.way == way]
            assert matching, (tile, item["id"], node)
            assert item["set"]["seam_z_lock"] is True
            anchors.setdefault(item["id"], []).append((tile, matching[0].xy, item["set"]["z"]))

    assert len(anchors) == 20
    for label, rows in anchors.items():
        assert len(rows) == 2, label
        (a, xy_a, z_a), (b, xy_b, z_b) = rows
        assert a != b and z_a == z_b, label
        assert np.linalg.norm(np.subtract(xy_a, xy_b)) < QA.MATCH_M, label
