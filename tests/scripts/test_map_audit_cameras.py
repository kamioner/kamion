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


def export_cameras(main, root, monkeypatch, deck, *, on_deck=False):
    region = root / "Data" / "Regions" / "probe"
    region.mkdir(parents=True)
    ox, oy = ORIGIN
    (region / "region.yaml").write_text(json.dumps({"origin": {"x": ox, "y": oy}}), encoding="utf-8")
    (region / "gate3_segment.json").write_text('{"ring_fits": {}}', encoding="utf-8")

    def edge(edge_id, start, end, points, *, bridge, length):
        attrs = {"oneway": {"v": "no"}, "highway": {"v": "primary"}, "lanes": {"v": 2}}
        if bridge:
            attrs["bridge"] = {"v": "yes"}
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
        edge("deck", "west", "east", deck, bridge=True, length=120),
        edge("route", "south", "north", lower, bridge=on_deck, length=240),
    ]}
    target = root / "cameras.json"
    with monkeypatch.context() as patch:
        patch.setitem(main.__globals__, "REPO", root)
        patch.setitem(main.__globals__, "graph_and_route", lambda *_: (graph, {"graph_nodes": ["south", "north"]}))
        patch.setitem(main.__globals__, "load_height", lambda _: SimpleNamespace(z=lambda *_: 100.0))
        patch.setattr(sys, "argv", [str(SCRIPT), "--region", "probe", "--out", str(target)])
        assert main() == 0
    return target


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
    cameras, rows = read_cameras(export_cameras(main, tmp_path, monkeypatch, deck, on_deck=on_deck))
    assert rows[CAMERA_ID]["bridge"] == bridge
    assert cameras[CAMERA_ID].get("seat") == seat
    assert cameras[CAMERA_ID]["pos"] == [1.5, 0.0, height]
    assert cameras[CAMERA_ID]["look_at"] == [1.5, 30.0, height - 1.3]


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
