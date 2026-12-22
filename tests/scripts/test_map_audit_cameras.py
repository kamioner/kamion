import csv
import json
import runpy
import sys
from pathlib import Path
from types import SimpleNamespace

import pytest


SCRIPT = Path(__file__).resolve().parents[2] / "scripts/map-audit-cameras.py"
ORIGIN = (600000, 580000)
CAMERA_ID = "au_f_s0120"
DENSE_DECK = [(-60, 0), (0, 0), (60, 0)]
SPARSE_DECK = [(-60, 0), (60, 0)]


def export_cameras(main, root, monkeypatch, deck, *, deck_tags=None, route_tags=None, section=None,
                   split_route=False, profile_grade=None, nmt_grade=0.0):
    region = root / "Data" / "Regions" / "probe"
    region.mkdir(parents=True)
    ox, oy = ORIGIN
    (region / "region.yaml").write_text(json.dumps({"origin": {"x": ox, "y": oy}}), encoding="utf-8")
    (region / "gate3_segment.json").write_text('{"ring_fits": {}}', encoding="utf-8")

    def edge(edge_id, start, end, points, *, tags, length):
        attrs = {"oneway": {"v": "no"}, "highway": {"v": "residential"}, "lanes": {"v": 2}}
        attrs.update({name: {"v": value} for name, value in tags.items()})
        return {
            "id": edge_id, "from": start, "to": end,
            "geometry": [(ox + x, oy + y) for x, y in points],
            "attrs": attrs, "length_m": length,
        }

    lower = [(0, -120), (0, 120)]
    nodes = [
        {"id": node_id, "x": ox + x, "y": oy + y}
        for node_id, (x, y) in zip(("south", "north", "west", "east"), [*lower, deck[0], deck[-1]])
    ]
    graph = {"nodes": nodes, "edges": [
        edge("deck", "west", "east", deck, tags={"bridge": "yes"} if deck_tags is None else deck_tags, length=120),
        edge("route", "south", "north", lower, tags=route_tags or {}, length=240),
    ]}
    path = ["south", "north"]
    if split_route:
        nodes.append({"id": "boundary", "x": ox, "y": oy})
        graph["edges"][1:] = [
            edge("approach", "south", "boundary", [lower[0], (0, 0)], tags={}, length=120),
            edge("route", "boundary", "north", [(0, 0), lower[1]], tags=route_tags or {}, length=120),
        ]
        path.insert(1, "boundary")
    if section:
        upper = [(30, -120), (30, 120)]
        nodes.extend({"id": node_id, "x": ox + x, "y": oy + y}
                     for node_id, (x, y) in zip(("south-east", "north-east"), upper))
        # Connect distinct carriageways and encode the return way against travel.
        graph["edges"].extend([
            edge("north-link", "north", "north-east", [lower[1], upper[1]], tags={"oneway": "yes"}, length=30),
            edge("return", "south-east", "north-east", upper, tags={"oneway": "-1"}, length=240),
            edge("south-link", "south-east", "south", [upper[0], lower[0]], tags={"oneway": "yes"}, length=30),
        ])
        # Side roads make the four nodes junctions, keeping the profiled axes straight through their full spans.
        for node_id, (x, y) in zip(("south", "north", "south-east", "north-east"), [*lower, *upper]):
            side = x - 30 if x == 0 else x + 30
            spur = f"{node_id}-spur"
            nodes.append({"id": spur, "x": ox + side, "y": oy + y})
            graph["edges"].append(edge(spur, node_id, spur, [(x, y), (side, y)], tags={}, length=30))
        (region / "overrides.yaml").write_text(json.dumps({"overrides": [
            {"id": eid, "target": {"edge": eid}, "set": section} for eid in ("route", "return")
        ]}), encoding="utf-8")
    target = root / "cameras.json"

    def build_test_profiles(_, net, __):
        import numpy as np

        for chain in net.chains:
            # A separate deck is deliberately higher and must never be sampled for the lower road.
            base = 125.0 if any(eid == "deck" for eid, _ in chain.edges) else 100.0
            chain.z = base + profile_grade * chain.line.p[:, 1]
            chain.e = np.zeros_like(chain.z)
        return {chain.id for chain in net.chains}

    with monkeypatch.context() as patch:
        from roads import pipeline
        patch.setattr(pipeline, "REGIONS", region.parent)
        patch.setitem(main.__globals__, "REPO", root)
        patch.setitem(main.__globals__, "graph_and_route", lambda *_: (graph, {"graph_nodes": path}))
        patch.setitem(main.__globals__, "load_height",
                      lambda _: SimpleNamespace(z=lambda x, y: 100.0 + nmt_grade * (y - oy)))
        if profile_grade is not None:
            patch.setitem(main.__globals__, "load_lane_profiles", build_test_profiles)
        patch.setattr(sys, "argv", [str(SCRIPT), "--region", "probe", "--out", str(target)])
        assert main() == 0
    return target


@pytest.mark.parametrize("grade", [0.0, 0.06], ids=["flat", "graded"])
@pytest.mark.parametrize("bridge", [False, True], ids=["plain-road", "bridge-boundary"])
def test_pitch_follows_both_lane_stations(tmp_path, monkeypatch, grade, bridge):
    main = runpy.run_path(str(SCRIPT))["main"]
    cameras, rows = read_cameras(export_cameras(
        main, tmp_path, monkeypatch, [(-60, 80), (60, 80)], deck_tags={},
        route_tags={"bridge": "yes"} if bridge else {}, split_route=True, profile_grade=grade,
        nmt_grade=-0.2,
    ))
    for direction, source_edge in (("f", "approach"), ("r", "route")):
        cid = f"au_{direction}_s0100"
        camera = cameras[cid]
        assert rows[cid]["edge"] == source_edge
        assert rows[cid]["bridge"] == ("on" if bridge and direction == "r" else "")
        assert camera.get("seat") is None
        pos, target = camera["pos"], camera["look_at"]
        assert pos[1] * target[1] < 0
        assert target[2] - pos[2] == pytest.approx(grade * (target[1] - pos[1]) - 1.3, abs=0.001)
        assert "UNVERIFIED" not in camera["note"]


def test_pitch_follows_lower_road_beneath_another_deck(tmp_path, monkeypatch):
    main = runpy.run_path(str(SCRIPT))["main"]
    cameras, rows = read_cameras(export_cameras(
        main, tmp_path, monkeypatch, DENSE_DECK, profile_grade=0.06,
    ))
    # From outside the bridge envelope into it, and from below the deck toward open road.
    for station in (100, 120):
        cid = f"au_f_s{station:04d}"
        camera = cameras[cid]
        assert rows[cid]["bridge"] == ("under" if station == 120 else "")
        assert camera.get("seat") == ("file" if station == 120 else None)
        pos, target = camera["pos"], camera["look_at"]
        assert target[2] - pos[2] == pytest.approx(0.06 * (target[1] - pos[1]) - 1.3, abs=0.001)


def test_pitch_marks_missing_profile_at_bridge_boundary(tmp_path, monkeypatch):
    main = runpy.run_path(str(SCRIPT))["main"]
    cameras, _ = read_cameras(export_cameras(
        main, tmp_path, monkeypatch, DENSE_DECK, deck_tags={},
        route_tags={"bridge": "yes"}, split_route=True, nmt_grade=-0.2,
    ))
    for direction in ("f", "r"):
        cid = f"au_{direction}_s0100"
        camera = cameras[cid]
        assert camera["look_at"][2] - camera["pos"][2] == pytest.approx(-1.3, abs=0.001)
        assert "pitch:UNVERIFIED(level fallback)" in camera["note"]


def read_cameras(path):
    cameras = json.loads(path.read_text(encoding="utf-8"))["cameras"]
    with path.with_suffix(".index.csv").open(newline="", encoding="utf-8") as file:
        rows = list(csv.DictReader(file))
    return {camera["id"]: camera for camera in cameras}, {row["id"]: row for row in rows}


def test_removing_collinear_vertex_keeps_bridge_cameras(tmp_path, monkeypatch):
    main = runpy.run_path(str(SCRIPT))["main"]
    dense = read_cameras(export_cameras(main, tmp_path / "dense", monkeypatch, DENSE_DECK))
    sparse = read_cameras(export_cameras(main, tmp_path / "sparse", monkeypatch, SPARSE_DECK))
    assert len(dense[0]) == len(sparse[0]) == 24
    for cameras, rows in (dense, sparse):
        assert cameras[CAMERA_ID]["pos"] == [1.5, 0.0, 102.5]
        assert cameras[CAMERA_ID].get("seat") == "file"
        assert rows[CAMERA_ID]["bridge"] == "under"
    assert dense == sparse


@pytest.mark.parametrize(
    "deck, on_deck, bridge, seat, height",
    [
        ([(-60, 16), (60, 16)], False, "", None, 102.5),
        ([(-60, 14), (60, 14)], False, "", None, 102.5),
        ([(21.5, 0), (60, 0)], False, "", None, 102.5),
        ([(11.5, 0), (60, 0)], False, "under", "file", 102.5),
        ([(-60, 0), (-60, 0), (60, 0)], False, "under", "file", 102.5),
        ([(1.5, 6), (1.5, 6)], False, "under", "file", 102.5),
        (DENSE_DECK, True, "on", None, 114.5),
    ],
    ids=["outside", "threshold", "beyond-end", "near-end", "duplicate-vertex", "zero-length", "on-deck"],
)
def test_bridge_classification(deck, on_deck, bridge, seat, height, tmp_path, monkeypatch):
    main = runpy.run_path(str(SCRIPT))["main"]
    route_tags = {"bridge": "yes"} if on_deck else {}
    cameras, rows = read_cameras(export_cameras(main, tmp_path, monkeypatch, deck, route_tags=route_tags))
    assert rows[CAMERA_ID]["bridge"] == bridge
    assert cameras[CAMERA_ID].get("seat") == seat
    assert cameras[CAMERA_ID]["pos"] == [1.5, 0.0, height]
    assert cameras[CAMERA_ID]["look_at"] == [1.5, 30.0, height - 1.3]


@pytest.mark.parametrize(
    "route_tags, nearby_tags, bridge, seat, height, target_height",
    [
        ({"tunnel": "yes"}, {}, "", "file", 102.5, 101.2),
        ({"tunnel": "yes", "layer": -1}, {}, "", "file", 102.5, 101.2),
        ({"tunnel": "yes", "layer": 1}, {"bridge": "yes"}, "", "file", 102.5, 101.2),
        ({}, {"tunnel": "yes"}, "", None, 102.5, 101.2),
        ({}, {"tunnel": "yes", "layer": -1}, "", None, 102.5, 101.2),
        ({"layer": -1}, {}, "", None, 102.5, 101.2),
        ({}, {"layer": -1}, "", None, 102.5, 101.2),
        ({"layer": 1}, {}, "on", None, 114.5, 113.2),
        ({}, {"bridge": "yes", "layer": 1}, "under", "file", 102.5, 101.2),
        ({"tunnel": "building_passage"}, {}, "", None, 102.5, 101.2),
    ],
    ids=["tunnel", "negative-tunnel", "tunnel-under-deck", "above-tunnel", "above-negative-tunnel",
         "negative-layer", "near-negative-layer", "positive-layer", "under-bridge", "building-passage"],
)
def test_tunnel_and_layer_classification(route_tags, nearby_tags, bridge, seat, height, target_height,
                                         tmp_path, monkeypatch):
    main = runpy.run_path(str(SCRIPT))["main"]
    cameras, rows = read_cameras(export_cameras(main, tmp_path, monkeypatch, DENSE_DECK,
                                               deck_tags=nearby_tags, route_tags=route_tags))
    assert len(cameras) == len(rows) == 24
    for direction, side in (("f", 1), ("r", -1)):
        camera_id = f"au_{direction}_s0120"
        assert rows[camera_id]["bridge"] == bridge
        assert cameras[camera_id].get("seat") == seat
        assert cameras[camera_id]["pos"] == [side * 1.5, 0.0, height]
        assert cameras[camera_id]["look_at"] == [side * 1.5, side * 30.0, target_height]


def test_measured_lane_centres_follow_effective_profile_in_both_directions(tmp_path, monkeypatch):
    main = runpy.run_path(str(SCRIPT))["main"]
    from roads import standards
    # Check the surveyed cross-section before the separate D94 gameplay widening.
    monkeypatch.setattr(standards, "GAMEPLAY_LANE_WIDEN_M", 0.0)
    cams, rows = read_cameras(export_cameras(
        main, tmp_path / "constant", monkeypatch, DENSE_DECK, deck_tags={},
        route_tags={"oneway": "yes", "lanes": 1},
        section={"lane_edges": [0.6, 3.95, 7.45, 10.8], "center_offset": -1},
    ))
    for direction, edge, axis, sign in (("f", "route", 0, 1), ("r", "return", 30, -1)):
        for lane, suffix, offset in (("right", "", 4.725), ("left", "l", -2.125)):
            camera_id = f"au_{direction}{suffix}_s0120"
            assert cams[camera_id]["pos"][::2] == [axis + sign * offset, 102.5]
            row = rows[camera_id]
            assert (row["edge"], row["lane"], row["lanes"], row["width"]) == (edge, lane, "3", "10.8")
            assert float(row["E"]) == round(cams[camera_id]["pos"][0], 2)

    cams, rows = read_cameras(export_cameras(
        main, tmp_path / "variable", monkeypatch, DENSE_DECK, deck_tags={},
        route_tags={"oneway": "yes", "lanes": 1},
        section={"lane_edges": [0.6, 3.95, 7.45, 10.8, 11.6],
                 "width": [[0, 11.6], [1, 13.6]], "center_offset": [[0, -0.5], [1, -1.5]]},
    ))
    for direction, axis, sign in (("f", 0, 1), ("r", 30, -1)):
        for s in (80, 120, 160):
            camera_id = f"au_{direction}_s{s:04d}"
            row = rows[camera_id]
            x, y, _ = cams[camera_id]["pos"]
            t = (120 + sign * y) / 240
            width = 11.6 + 2 * t
            offset = 0.5 + t + (7.45 + 10.8) / 2 - width / 2
            assert row["lanes"] == "3"
            assert float(row["width"]) == pytest.approx(width, abs=0.002)
            assert sign * (x - axis) == pytest.approx(offset, abs=0.002)


@pytest.mark.parametrize("option", ["--step", "--left-step"])
@pytest.mark.parametrize(
    "value", ["21", "41", "1.5", "0", "-2", "nan", "snan", "inf", "-inf", "20.000000000000001", "20_"]
)
def test_invalid_spacing_leaves_existing_export_intact(option, value, tmp_path, monkeypatch, capsys):
    main = runpy.run_path(str(SCRIPT))["main"]
    target = tmp_path / "cameras.json"
    index = target.with_suffix(".index.csv")
    target.write_bytes(b'{"cameras": []}\n')
    index.write_bytes(b"id,bridge\n")
    monkeypatch.setitem(main.__globals__, "REPO", tmp_path)
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), "--out", str(target), f"{option}={value}"])

    def unexpected_read(*args, **kwargs):
        pytest.fail("The CLI tried to read region data before rejecting the camera spacing")

    with monkeypatch.context() as patch:
        patch.setattr(Path, "read_text", unexpected_read)
        with pytest.raises(SystemExit) as exc:
            main()

    assert exc.value.code == 2
    assert f"argument {option}:" in capsys.readouterr().err
    assert target.read_bytes() == b'{"cameras": []}\n'
    assert index.read_bytes() == b"id,bridge\n"


def test_load_height_decodes_with_the_regions_terrain_json(tmp_path, monkeypatch):
    """GR-K: load_height used gate3-segment's hardcoded region-C constants (120.0 +
    0.000686655985351339); it must read offset_m / scale_m_per_unit from Data/Regions/<id>/terrain.json."""
    import shutil

    import numpy as np

    module = runpy.run_path(str(SCRIPT))
    (tmp_path / "scripts").mkdir()
    shutil.copy(SCRIPT.parent / "gate3-segment.py", tmp_path / "scripts" / "gate3-segment.py")
    region_dir = tmp_path / "Data" / "Regions" / "probe"
    derived = tmp_path / "Data" / "raw" / "derived" / "probe"
    region_dir.mkdir(parents=True)
    derived.mkdir(parents=True)
    (region_dir / "terrain.json").write_text(json.dumps({"encoding": {
        "file": "Data/raw/derived/probe/heightmap_2049.r16",
        "decode": "z_m = offset_m + value * scale_m_per_unit",
        "offset_m": 200.0, "scale_m_per_unit": 0.001,
    }}), encoding="utf-8")
    np.full((2049, 2049), 1000, dtype="<u2").tofile(derived / "heightmap_2049.r16")
    monkeypatch.setitem(module["main"].__globals__, "REPO", tmp_path)

    region = {"id": "probe", "bbox": {"xmin": 0, "ymin": 0, "xmax": 2048, "ymax": 2048}}
    height = module["load_height"](region)
    # all samples are 1000 -> 200.0 + 1000 * 0.001; the old hardcoded decode would give 120.6866...
    assert height.z(100.0, 200.0) == pytest.approx(201.0)
    assert height.z(100.0, 200.0) != pytest.approx(120.0 + 1000 * 0.000686655985351339)
