import hashlib
import json

import pytest

from qa import dw678_speed_profile as audit


@pytest.fixture
def snapshot(tmp_path, monkeypatch):
    monkeypatch.setattr(audit, "DATA", tmp_path)
    tile = "dw678-08"
    region = tmp_path / "Regions" / tile
    generated = region / "generated"
    generated.mkdir(parents=True)
    graph = b'{"edges": []}\n'
    (region / "roads.graph.json").write_bytes(graph.replace(b"\n", b"\r\n"))
    world = tmp_path / "raw/derived" / tile / "world"
    world.mkdir(parents=True)
    name = "instances_6_6.json"
    payload = json.dumps({"instances": [
        {"p": "plate_D-42", "src": "osm:node/12184867233", "e": 1, "n": 2, "yaw": 0}
    ]}).encode()
    (world / name).write_bytes(payload)
    origin = {"x": 765707, "y": 583935}
    manifest = {
        "region": tile, "origin_epsg2180": origin,
        "sources_sha256": {"roads.graph.json": hashlib.sha256(graph).hexdigest()},
        "chunks": [{"id": "6_6", "instances": {
            "file": f"Data/raw/derived/{tile}/world/{name}",
            "count": 1, "sha256": hashlib.sha256(payload).hexdigest(),
        }}],
    }
    (generated / "world_manifest.json").write_text(json.dumps(manifest), encoding="utf-8")
    return tile, region, world, name, origin


def test_cached_export_matches_manifest_and_lf_graph(snapshot):
    tile, _, _, name, origin = snapshot
    inputs = audit.graph_inputs(tile)
    plates, report = audit.cached_instances(tile, inputs, origin)
    assert report["status"] == "manifest_match"
    assert report["expected_chunks"] == 1
    assert report["issues"] == []
    assert report["manifest_sha256"]
    assert report["files"][name]["sha256"] == report["files"][name]["expected_sha256"]
    assert [(file, item["p"]) for file, item in plates] == [(name, "plate_D-42")]


def test_cached_export_flags_mixed_snapshots_even_for_same_filename(snapshot):
    tile, region, world, name, origin = snapshot
    chunk = world / name
    chunk.write_bytes(chunk.read_bytes().replace(b"plate_D-42", b"plate_D-43"))
    (region / "roads.graph.json").write_text('{"edges": [1]}', encoding="utf-8")
    plates, report = audit.cached_instances(tile, audit.graph_inputs(tile), origin)
    assert report["status"] == "UNVERIFIED"
    assert set(report["issues"]) == {
        "graph_input_mismatch:roads.graph.json", f"chunk_sha256_mismatch:{name}",
    }
    assert report["files"][name]["sha256"] != report["files"][name]["expected_sha256"]
    assert plates[0][1]["p"] == "plate_D-43"


def test_cached_export_lists_missing_chunks_and_excludes_extra_files(snapshot):
    tile, _, world, name, origin = snapshot
    extra = "instances_0_0.json"
    (world / name).rename(world / extra)
    plates, report = audit.cached_instances(tile, audit.graph_inputs(tile), origin)
    assert report["status"] == "UNVERIFIED"
    assert report["missing_files"] == [name]
    assert report["unexpected_files"] == [extra]
    assert report["files"] == {}
    assert plates == []


def test_cached_export_reports_absent_tile_data(snapshot):
    tile, region, world, name, origin = snapshot
    (region / "generated/world_manifest.json").unlink()
    (world / name).unlink()
    plates, report = audit.cached_instances(tile, audit.graph_inputs(tile), origin)
    assert report["status"] == "UNVERIFIED"
    assert set(report["issues"]) == {"missing_manifest", "no_instance_files"}
    assert report["expected_chunks"] is None
    assert plates == []
