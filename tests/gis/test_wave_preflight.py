import hashlib
import json
from pathlib import Path
import shutil
import subprocess

import numpy as np
import pytest
from rasterio.io import MemoryFile
from rasterio.transform import from_origin

from tools.worldgen import powiaty, wave_preflight as wave
from tools.worldgen.navgraph.build_route_graph import audit_unmapped, non_routable_restrictions
from tools.worldgen.regions import get
from tools.worldgen.wave_corridors import matches


def test_regional_inputs_preflight_reports_unknown_ids_before_source_checks(tmp_path, monkeypatch):
    (tmp_path / "queue.csv").write_text("tile\npilot\n", encoding="utf8")
    monkeypatch.setattr("sys.argv", ["wave_preflight", "inputs", str(tmp_path),
                                     "--tiles", "pilot", "pliot", "--write"])
    monkeypatch.setattr(wave.fetch_osm, "cached_pbf", lambda: None)
    with pytest.raises(ValueError, match="Nieznane ID kafli: pliot"):
        wave.main()


@pytest.fixture
def wave_files(tmp_path, monkeypatch):
    root = tmp_path
    for key, path in dict(ROOT="", REGIONS="regions", DERIVED="derived", NAV="nav", SCENES="scenes").items():
        monkeypatch.setattr(wave, key, root / path)
    monkeypatch.setattr(wave, "config_files", lambda _plan: set())
    for name in (
        "scripts/export-route.py", "scripts/import-region.ps1", "nav/a.bytes", "nav/a_route.bytes",
        "regions/a/roads.graph.json", "regions/a/route_start.json", "regions/a/generated/world_manifest.json",
        "regions/a/region.yaml", "regions/b/region.yaml", "regions/b/roads.graph.json",
        "derived/a/world/chunk_0_0.glb", "derived/a/world/chunk_0_0.low.glb",
    ):
        file = root / name
        file.parent.mkdir(parents=True, exist_ok=True)
        file.write_text("fixture", encoding="utf-8")
    monkeypatch.setattr(wave.seam_taper, "neighbours", lambda *_: [("b", {})])
    return root


@pytest.mark.parametrize("kind", ["world", "tile"])
@pytest.mark.parametrize("name", ["osm_context.json", "streetscape_sources.json"])
def test_neighbour_seam_input_invalidates_cached_glb_and_import(wave_files, kind, name):
    source = wave_files / "regions/b/generated" / name
    source.parent.mkdir()
    absent = wave.signature(wave_files, kind, ["a"])
    source.write_text('{"sidewalks":[]}', encoding="utf-8")
    old = wave.signature(wave_files, kind, ["a"])
    source.write_text('{"sidewalks":[1]}', encoding="utf-8")
    assert wave.signature(wave_files, kind, ["a"]) not in (absent, old)
    source.unlink()
    assert wave.signature(wave_files, kind, ["a"]) == absent


@pytest.mark.parametrize("name", ["roads.graph.json", "generated/world_manifest.json"])
def test_anchor_baseline_signature_follows_import_sources(wave_files, name):
    before = wave.signature(wave_files, "anchor", ["a"])
    (wave_files / "regions/a" / name).write_text("new verified anchor", encoding="utf-8")
    assert wave.signature(wave_files, "anchor", ["a"]) != before


_GRAPH_LF = b'{\n  "nodes": [1, 2]\n}\n'
_CHUNK_BYTES = b"glTF\r\n\n"


@pytest.fixture
def verified_anchor(wave_files):
    region = wave_files / "regions/a"
    (region / "route_start.json").write_text(
        json.dumps({"region": "a", "points_en": [[0, 0], [1, 0]]}), encoding="utf-8"
    )
    chunks = []
    for name in ("chunk_0_0.glb", "chunk_0_0.low.glb"):
        chunk = wave_files / "derived/a/world" / name
        chunk.write_bytes(_CHUNK_BYTES)
        chunks.append({
            "file": chunk.relative_to(wave_files).as_posix(),
            "bytes": len(_CHUNK_BYTES),
            "sha256": hashlib.sha256(_CHUNK_BYTES).hexdigest(),
        })
    high, low = chunks
    (region / "generated/world_manifest.json").write_text(json.dumps({
        "sources_sha256": {"roads.graph.json": hashlib.sha256(_GRAPH_LF).hexdigest()},
        "chunks": [dict(high, low=low)],
    }), encoding="utf-8")
    graph = region / "roads.graph.json"
    graph.write_bytes(_GRAPH_LF)
    return graph


@pytest.mark.parametrize("line_ending", [b"\n", b"\r\n"], ids=["LF", "CRLF"])
def test_anchor_accepts_equivalent_graph_line_endings(verified_anchor, line_ending):
    verified_anchor.write_bytes(_GRAPH_LF.replace(b"\n", line_ending))
    wave.anchor_files("a", verify=True)


def test_anchor_rejects_changed_graph_content(verified_anchor):
    verified_anchor.write_bytes(_GRAPH_LF.replace(b"2", b"3"))
    with pytest.raises(ValueError, match="GLB z innego grafu"):
        wave.anchor_files("a", verify=True)


@pytest.mark.parametrize("name", ["chunk_0_0.glb", "chunk_0_0.low.glb"], ids=["High", "Low"])
def test_anchor_rejects_changed_binary_sha_at_same_size(verified_anchor, wave_files, name):
    # Moving CR preserves size and would be invisible to a newline-normalised digest.
    (wave_files / "derived/a/world" / name).write_bytes(b"glTF\n\r\n")
    with pytest.raises(ValueError, match=f"GLB niezgodny z manifestem: {name}"):
        wave.anchor_files("a", verify=True)


@pytest.mark.skipif(shutil.which("pwsh") is None, reason="PowerShell 7 required")
def test_wave_chain_records_baseline_before_any_write_and_rechecks_prepared_anchor(tmp_path):
    script = Path(__file__).with_name("wave-baseline-test.ps1")
    result = subprocess.run(
        ["pwsh", "-NoProfile", "-File", str(script), str(tmp_path)],
        capture_output=True, text=True, encoding="utf-8", timeout=60,
    )
    assert result.returncode == 0, result.stdout + result.stderr


def test_corridor_rejects_different_links_inside_tile_and_the_wrong_crossing():
    tiles = {
        rid: {"id": rid, "xmin": x, "ymin": 0, "xmax": x + 20, "ymax": 20}
        for rid, x in zip("abc", (0, 20, 40))
    }
    plan = [("a", "b", [(20, 5)]), ("b", "c", [(40, 5)])]
    endpoints = {
        "a": ({}, {"route": (20, 5)}),
        "b": ({"link:main": (20, 5)}, {"link:main": (40, 5), "link:other": (40, 5)}),
        "c": ({"route": (40, 5)}, {}),
    }
    joins = [
        {"from": "a", "to": "b", "side": "E", "exit": "route", "entry": "link:main", "gapM": 0},
        {"from": "b", "to": "c", "side": "E", "exit": "link:main", "entry": "route", "gapM": 0},
    ]
    assert matches(joins, plan, tiles, endpoints)
    assert not matches([joins[0], dict(joins[1], exit="link:other")], plan, tiles, endpoints)
    wrong_crossing = [plan[0], ("b", "c", [(40, 18)])]
    assert not matches(joins, wrong_crossing, tiles, endpoints)


def test_local_prg_extension_covers_pilot_and_dw670_but_rejects_an_uncovered_box():
    for tile in ("dk65-grajewo-09", "dw670-01", "dw670-21"):
        assert powiaty.powiaty_for_bbox(powiaty.ring_bbox(get(tile).origin))
    with pytest.raises(ValueError, match="uncovered"):
        powiaty.powiaty_for_bbox((700000, 640000, 702000, 642000))


def test_restrictions_audit_flags_the_local_loss_and_reports_clipped_reference():
    graph = {"nodes": [{"osm_node": 42}], "edges": [{"osm_way": 3}]}
    rows = [{"id": 1, "from_way": 3, "to_way": 4, "via_node": 42},
            {"id": 2, "from_way": 3, "to_way": 5, "via_node": 43},
            {"id": 3, "from_way": 6, "to_way": 7, "via_ways": [3]}]
    assert audit_unmapped({1, 2, 3}, rows, graph) == ([1, 3], [2])


def test_parking_aisle_proof_resolves_only_manoeuvres_absent_from_the_road_graph():
    graph = {"nodes": [{"id": "a", "osm_node": 42}, {"id": "b", "osm_node": 44}],
             "edges": [{"osm_way": 3, "from": "a", "to": "b"}]}
    turn = {"from_way": 3, "to_way": 4, "via_node": 42, "restriction": "no_left_turn"}
    rows = [dict(turn, id=1),
            dict(turn, id=2, restriction="only_left_turn"),
            dict(turn, id=3, from_way=4, to_way=3, restriction="only_right_turn"),
            dict(turn, id=4, to_way=5),
            dict(turn, id=5, from_ways=[3, 5]),
            dict(turn, id=6, from_way=5)]
    unmapped = {row["id"] for row in rows}

    resolved = non_routable_restrictions(unmapped, rows, graph, graph, [4])
    assert resolved == [1, 3]
    assert audit_unmapped(unmapped.difference(resolved), rows, graph) == ([2, 4, 5, 6], [])
    assert non_routable_restrictions(unmapped, rows, graph, graph, []) == []

    graph_with_aisle = dict(graph, edges=graph["edges"] + [{"osm_way": 4, "from": "a", "to": "b"}])
    assert non_routable_restrictions(unmapped, rows, graph, graph_with_aisle, [4]) == []
    assert non_routable_restrictions(unmapped, rows, graph_with_aisle, graph, [4]) == []


def test_ortho_coverage_counts_source_mask_even_for_black_pixels():
    from tools.worldgen.build_region import ortho_mask_coverage
    from shapely.geometry import box
    from shapely.ops import unary_union

    profile = dict(driver="GTiff", width=2, height=2, count=3, dtype="uint8",
                   transform=from_origin(20, 30, 1, 1), crs="EPSG:2180")
    bounds = (20, 28, 24, 30)
    with MemoryFile() as left, MemoryFile() as right, MemoryFile() as infill:
        for file, x, mask in (
            (left, 20, [[255, 0], [255, 255]]),
            (right, 22, [[255, 255], [255, 255]]),
            (infill, 20, [[0, 255], [0, 0]]),
        ):
            with file.open(**{**profile, "transform": from_origin(x, 30, 1, 1)}) as dst:
                dst.write(np.zeros((3, 2, 2), dtype="uint8"))
                dst.write_mask(np.array(mask, dtype="uint8"))
        with left.open() as west, right.open() as east, infill.open() as fill:
            assert west.bounds.right == east.bounds.left
            assert unary_union([box(*west.bounds), box(*east.bounds)]).equals(box(*bounds))
            assert ortho_mask_coverage([west, east], bounds, resolution=1) == (1, 8)
            assert ortho_mask_coverage([west, east, fill], bounds, resolution=1) == (0, 8)
