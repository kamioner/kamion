"""Regression for the S25 acceptance snapshot and incomplete KTL2 batches."""
import json

from tools.worldgen.ktl import export_batch as batch


def test_mixed_generators_with_valid_hashes(tmp_path):
    schema = batch.schema
    rows = []
    for i, version in enumerate((2, 1), start=1):
        tile = batch.grid.tile_id(i, 100)
        header = schema.Header(version, 1, i * 1000 + 100, 0, 0, 0, 0,
                               bytes(32), bytes(32), batch.library_digest())
        blob = schema.encode(header, [schema.Section(k, 1, 1, b"x") for k in (1, 2, 3, 4, 5, 7)])
        (tmp_path / f"{tile}.ktl").write_bytes(blob)
        rows.append(dict(tile=tile, generator=2, bytes=len(blob), sha256=batch.sha256_bytes(blob)))
    manifest = batch.write_manifest(tmp_path, rows)
    assert batch.validate_export(tmp_path, manifest) == ["podlaskie-002-100: generator v1"]
    del rows[1]["generator"]
    batch.write_manifest(tmp_path, rows)
    (tmp_path / "extra.ktl").write_bytes(blob)
    (tmp_path / "podlaskie-001-100.ktl").unlink()
    before = manifest.read_bytes()
    assert batch.main(["--validate", "--out", str(tmp_path)]) == 1
    assert manifest.read_bytes() == before
    assert batch.validate_export(tmp_path, manifest, ["absent"]) == [
        "extra: outside snapshot", "absent: missing manifest entry",
        "podlaskie-001-100: missing file", "podlaskie-002-100: generator v1",
        "podlaskie-002-100: inconsistent manifest entry",
    ]


def test_partial_batch_fails(tmp_path, monkeypatch):
    first, second = "podlaskie-001-100", "podlaskie-002-100"
    monkeypatch.setattr(batch, "availability", lambda t: dict(ready=t == first, reasons=["blocked"]))
    monkeypatch.setattr(batch, "preload_osm", lambda boxes: None)
    monkeypatch.setattr(batch, "export_tile", lambda t: (
        b"x", dict(tile=t, bytes=1, sha256=batch.sha256_bytes(b"x"), over_target=False)))
    assert batch.main(["--tiles", f"{first},{second}", "--out", str(tmp_path)]) == 1
    summary = json.loads((tmp_path / "last-run.json").read_text())
    assert (summary["exported"], summary["blocked"]) == (1, 1)
