"""B-150: mixed inputs must stop the run before surface classification."""
import hashlib
import json

import pytest

import swept_path_gate3 as SP


@pytest.mark.parametrize("changed", [None, "route.json", "chunk_6_6.glb"])
def test_swept_preflight(tmp_path, monkeypatch, changed):
    sources = {}
    for name in ("route.json", "segments.json", "chunk_6_6.glb", "instances.json", "props.glb"):
        path = tmp_path / name
        data = name.encode() + b"\n"
        path.write_bytes(data)
        sources[name] = SP.SnapshotFile(path, hashlib.sha256(data).hexdigest(), git_text=name == "route.json")
    sources["route.json"].path.write_bytes(b"route.json\r\n")
    route, segments, mesh, instances, props = sources.values()
    monkeypatch.setattr(SP, "snapshot_inputs",
                        lambda *args: ({"revision": "test"}, route, segments, [mesh], [instances], props))
    sentinel = object()

    def classify(*args):
        assert changed is None
        return sentinel

    monkeypatch.setattr(SP, "_run_verified", classify)
    out = tmp_path / "report"
    if changed:
        data = b"other revision"
        sources[changed].path.write_bytes(data)
        with pytest.raises(SP.SnapshotMismatch):
            SP.run(out)
        report = json.loads((out / "provenance.json").read_text())
        assert report["status"] == "rejected"
        assert report["mismatch"] == {
            "path": str(sources[changed].path),
            "sha256": hashlib.sha256(data).hexdigest(),
            "expected_sha256": sources[changed].expected,
        }
        assert not (out / "summary.json").exists()
    else:
        assert SP.run(out) is sentinel
        report = json.loads((out / "provenance.json").read_text())
        assert report["status"] == "verified"
        assert len(report["inputs"]) == len(sources)
