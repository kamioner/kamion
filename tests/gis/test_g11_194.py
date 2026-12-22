import hashlib
import json

import pytest

from tools.worldgen import wave_preflight as wave


GRAPH = b'{\n  "nodes": [1, 2]\n}\n'


@pytest.fixture
def anchor(tmp_path, monkeypatch):
    monkeypatch.setattr(wave, "ROOT", tmp_path)
    monkeypatch.setattr(wave, "REGIONS", tmp_path / "regions")
    monkeypatch.setattr(wave, "DERIVED", tmp_path / "derived")
    region = wave.REGIONS / "test"
    world = wave.DERIVED / "test/world"
    (region / "generated").mkdir(parents=True)
    world.mkdir(parents=True)
    graph = region / "roads.graph.json"
    graph.write_bytes(GRAPH)
    (region / "route_start.json").write_text(
        json.dumps({"region": "test", "points_en": [[0, 0], [1, 1]]}), encoding="utf-8"
    )

    def chunk(name):
        path = world / name
        payload = b"\x00\r\n\xff"
        path.write_bytes(payload)
        return {
            "file": path.relative_to(tmp_path).as_posix(),
            "bytes": len(payload),
            "sha256": hashlib.sha256(payload).hexdigest(),
        }

    manifest = {
        "sources_sha256": {graph.name: hashlib.sha256(GRAPH).hexdigest()},
        "chunks": [{**chunk("chunk_0_0.glb"), "low": chunk("chunk_0_0.low.glb")}],
    }
    (region / "generated/world_manifest.json").write_text(json.dumps(manifest), encoding="utf-8")
    return graph, world


def test_graph_line_endings(anchor):
    graph, _ = anchor
    wave.anchor_files("test", verify=True)
    graph.write_bytes(GRAPH.replace(b"\n", b"\r\n"))
    # CRLF is normalized before hashing (ADR 0173, wave_preflight.anchor_files), so verify must still pass...
    wave.anchor_files("test", verify=True)
    # ...and a positive control: verification is really active here, a content change must be rejected.
    # Without this, a no-op verify would let this test pass vacuously.
    graph.write_bytes(GRAPH.replace(b"2", b"3"))
    with pytest.raises(ValueError, match="GLB z innego grafu"):
        wave.anchor_files("test", verify=True)


def test_graph_value_changed(anchor):
    graph, _ = anchor
    graph.write_bytes(GRAPH.replace(b"2", b"3"))
    with pytest.raises(ValueError, match="GLB z innego grafu"):
        wave.anchor_files("test", verify=True)


def test_binary_changed_same_size(anchor):
    _, world = anchor
    (world / "chunk_0_0.low.glb").write_bytes(b"\x00\r\n\xfe")
    with pytest.raises(ValueError, match="GLB niezgodny z manifestem"):
        wave.anchor_files("test", verify=True)
