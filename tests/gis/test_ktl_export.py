"""Regression for the S25 acceptance snapshot and incomplete KTL2 batches."""
import json
import math
import re

import numpy as np
import pytest

from tools.worldgen.ktl import export_batch as batch
from tools.worldgen.ktl import gaps, heights, points

HEX64 = re.compile(r"^[0-9a-fA-F]{64}$")


def _matches_cs_catalog_entry(tile_id: str, row: dict) -> bool:
    """Mirror game/Assets/_Project/World/Runtime/Streaming/KtlCatalog.cs entry checks."""
    if not isinstance(row, dict) or row.get("tile") != tile_id:
        return False
    sha = row.get("sha256")
    if not isinstance(sha, str) or not HEX64.match(sha):
        return False
    gen = row.get("generator")
    if type(gen) not in (int, float) or isinstance(gen, bool) or gen != 2:
        return False
    size = row.get("bytes")
    if (
        type(size) not in (int, float)
        or isinstance(size, bool)
        or not math.isfinite(size)
        or size <= 0
        or size > 2_147_483_647
        or size != math.trunc(size)
    ):
        return False
    return True


def _assert_reader_fields(tile_id: str, blob: bytes, row: dict) -> None:
    assert _matches_cs_catalog_entry(tile_id, row)
    assert type(row["generator"]) is int
    assert type(row["bytes"]) is int
    assert row["bytes"] == len(blob)
    assert row["sha256"] == batch.sha256_bytes(blob)
    header, sections = batch.schema.decode(blob)
    assert header.generator_version == row["generator"] == 2
    idx = json.loads(sections[7][2][4:].decode("utf-8"))
    assert idx["generator"] == 2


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


def test_gen1_matching_header_and_manifest_still_rejected(tmp_path):
    tile = batch.grid.tile_id(77, 93)
    header = batch.schema.Header(1, 1, 77 * 1000 + 93, 0, 0, 0, 0,
                                 bytes(32), bytes(32), batch.library_digest())
    blob = batch.schema.encode(header, [batch.schema.Section(k, 1, 1, b"x") for k in (1, 2, 3, 4, 5, 7)])
    (tmp_path / f"{tile}.ktl").write_bytes(blob)
    row = dict(tile=tile, generator=1, bytes=len(blob), sha256=batch.sha256_bytes(blob))
    manifest = batch.write_manifest(tmp_path, [row])
    assert not _matches_cs_catalog_entry(tile, row)
    assert batch.validate_export(tmp_path, manifest) == [
        f"{tile}: generator v1",
        f"{tile}: inconsistent manifest entry",
    ]


def test_export_tile_and_publish_keep_reader_fields(tmp_path, monkeypatch):
    tile = "podlaskie-001-100"
    monkeypatch.setattr(batch, "availability", lambda t: {"tile": t, "ready": True, "powiaty": ["2001"], "reasons": []})
    monkeypatch.setattr(batch, "needed_sheets", lambda bbox: {"sheet"})
    monkeypatch.setattr(batch, "nmt_index", lambda: {"sheet": tmp_path / "dummy.asc"})
    monkeypatch.setattr(batch, "mosaic_nodes", lambda sheets, bbox: np.full((heights.SIZE + 1, heights.SIZE + 1), 100.0))
    monkeypatch.setattr(batch.seam, "lock_tile", lambda t, z, bbox: (z, {}))
    monkeypatch.setattr(batch, "osm_layers", lambda bbox: {"roads": [], "points": []})
    monkeypatch.setattr(batch, "read_bdot", lambda bbox, counties, layer: [])

    blob, report = batch.export_tile(tile)
    _assert_reader_fields(tile, blob, report)
    (tmp_path / f"{tile}.ktl").write_bytes(blob)
    batch.publish(tmp_path, [report])

    manifest = tmp_path / "manifest.json"
    saved = json.loads(manifest.read_text(encoding="utf-8"))["tiles"][tile]
    _assert_reader_fields(tile, blob, saved)
    assert batch.validate_export(tmp_path, manifest, [tile]) == []


def test_stitch_preserves_reader_fields(tmp_path):
    tiles = ("podlaskie-001-100", "podlaskie-002-100")
    reports = []
    for idx, tile in enumerate(tiles):
        bbox = batch.grid.bbox_of(tile)
        sw_cm = (int(round(bbox[0] * 100)), int(round(bbox[1] * 100)))
        z = np.full((heights.SIZE + 1, heights.SIZE + 1), 100.0 + idx * 0.02)
        base_cm = int(np.floor(z.min() * 100))
        fine = np.zeros((heights.COUNT, heights.COUNT), bool)
        edge_samples = {}
        for k in range(0, heights.SIZE + 1, heights.FINE):
            for x, y in ((k, 0), (k, heights.SIZE), (0, k), (heights.SIZE, k)):
                edge_samples[sw_cm[0] + x * 100, sw_cm[1] + y * 100] = float(z[heights.SIZE - y, x])
        nmt_raw = heights.pack(z, fine, sw_cm, base_cm, edge_samples)
        point_raw = points.encode_points([], tile=tile, base_cm=base_cm)
        index_raw, index_n = batch.pack_index(tile, bbox, {"powiaty": ["2001"]}, {"nmt_bytes": len(nmt_raw)})
        i, j = batch.grid.parse_id(tile)
        header = batch.schema.Header(
            batch.GENERATOR_VERSION, batch.LIBRARY_VERSION, i * 1000 + j,
            sw_cm[0], sw_cm[1], base_cm, 1,
            bytes(32), bytes(32), batch.library_digest(),
        )
        blob = batch.schema.encode(header, [
            batch.schema.Section(1, 1, 0, b"g"),
            batch.schema.Section(2, 1, 0, b"b"),
            batch.schema.Section(3, 1, 0, b"c"),
            batch.schema.Section(4, 1, 1, nmt_raw),
            batch.schema.Section(5, 1, 0, point_raw),
            batch.schema.Section(7, 1, index_n, index_raw),
        ])
        (tmp_path / f"{tile}.ktl").write_bytes(blob)
        fill_mask = np.zeros((heights.SIZE + 1, heights.SIZE + 1), dtype=np.uint8)
        if idx == 0:
            fill_mask[:, -1] = 3
        fill_meta = {
            "counts": [0, 0, 0, int((fill_mask == 3).sum())],
            "shape": list(fill_mask.shape),
            "repairs": gaps.mask_record(fill_mask),
        }
        rep = {
            "tile": tile,
            "bytes": len(blob),
            "sha256": batch.sha256_bytes(blob),
            "over_target": False,
            "counts": {"nmt_bytes": len(nmt_raw)},
            "base_cm": base_cm,
            "generator": batch.GENERATOR_VERSION,
            "nmt_fill": fill_meta,
        }
        reports.append(rep)
    batch.publish(tmp_path, reports)

    changed = gaps.stitch(tmp_path, reports)
    assert changed
    batch.publish(tmp_path, changed)
    manifest = tmp_path / "manifest.json"
    saved_tiles = json.loads(manifest.read_text(encoding="utf-8"))["tiles"]
    for tile in tiles:
        _assert_reader_fields(tile, (tmp_path / f"{tile}.ktl").read_bytes(), saved_tiles[tile])
    assert batch.validate_export(tmp_path, manifest, list(tiles)) == []


@pytest.mark.parametrize("override", [
    {"generator": None},
    {"generator": 1},
    {"generator": True},
    {"generator": 2.5},
    {"sha256": "abc"},
    {"sha256": "0" * 63},
    {"sha256": "0" * 65},
    {"sha256": "z" * 64},
    {"bytes": 0},
    {"bytes": -5},
    {"bytes": 1.5},
    {"bytes": True},
    {"bytes": 2_147_483_648},
])
def test_reader_entry_contract_rejects_bad_fields(override):
    row = {
        "tile": "podlaskie-001-100",
        "generator": 2,
        "bytes": 123,
        "sha256": "a" * 64,
    }
    row.update(override)
    if override.get("generator") is None:
        del row["generator"]
    assert not _matches_cs_catalog_entry("podlaskie-001-100", row)


def test_partial_batch_fails(tmp_path, monkeypatch):
    first, second = "podlaskie-001-100", "podlaskie-002-100"
    monkeypatch.setattr(batch, "availability", lambda t: dict(ready=t == first, reasons=["blocked"]))
    monkeypatch.setattr(batch, "preload_osm", lambda boxes: None)
    monkeypatch.setattr(batch, "export_tile", lambda t: (
        b"x", dict(tile=t, bytes=1, sha256=batch.sha256_bytes(b"x"), over_target=False)))
    assert batch.main(["--tiles", f"{first},{second}", "--out", str(tmp_path)]) == 1
    summary = json.loads((tmp_path / "last-run.json").read_text())
    assert (summary["exported"], summary["blocked"]) == (1, 1)
