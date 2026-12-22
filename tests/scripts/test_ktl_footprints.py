import json
from pathlib import Path
from unittest.mock import patch

import pytest
from shapely.geometry import Polygon, mapping

from tools.worldgen.ktl import export_batch, footprints

BBOX = (801547.0, 566527.0, 803595.0, 568575.0)
BASE_CM = 15000


def _feature(fid, coords, height=6.0):
    poly = Polygon(coords)
    return {
        "id": fid,
        "properties": {
            "footprint_source": "bdot10k",
            "function": "test",
            "height_source": "bdot10k_storeys",
            "height_m": height,
        },
        "geometry": mapping(poly),
    }


def _valid_square(fid, x=802000.0, y=567000.0, size=10.0):
    return _feature(fid, [(x, y), (x + size, y), (x + size, y + size), (x, y + size), (x, y)])


def test_pinched_spike_multipolygon_repaired_preserving_main_building():
    # Real BDOT10k geometry from podlaskie-112-086 (b448c83b-...), ~238.39 m2 with 1 cm spike.
    coords = [
        (802256.67, 567957.74),
        (802227.98, 567933.75),
        (802232.72, 567928.12),
        (802232.13, 567927.62),
        (802226.03, 567922.59),
        (802232.14, 567927.62),
        (802232.71, 567928.11),
        (802245.38, 567938.83),
        (802243.22, 567941.35),
        (802245.63, 567943.40),
        (802247.80, 567940.79),
        (802255.88, 567947.60),
        (802253.76, 567950.17),
        (802259.14, 567954.75),
        (802256.67, 567957.74),
    ]
    rejected = []
    raw, audit = footprints.export([_feature("b448", coords, 4.5)], BBOX, BASE_CM, rejected=rejected)
    assert raw[:4] == b"\x01\x00\x00\x00"
    assert rejected == []
    assert len(audit) == 1
    row = audit[0]
    assert row["repaired"] == "pinched_multipolygon"
    assert row["before_m2"] == pytest.approx(238.3919, abs=1e-3)
    assert abs(row["after_m2"] - row["before_m2"]) / row["before_m2"] < 0.01


def test_unrecoverable_sliver_raises_in_strict_mode_and_reports_in_batch_mode():
    # Valid tiny triangle that collapses to 2 distinct points on the 4 cm grid.
    collapsed = _feature("collapsed", [
        (802000.00, 567000.00),
        (802001.00, 567000.00),
        (802000.01, 567000.01),
        (802000.00, 567000.00),
    ])
    # Valid thin triangle whose snapped points are 3 collinear vertices (0 area).
    collinear = _feature("collinear", [
        (802000.00, 567000.00),
        (802001.00, 567000.00),
        (802000.50, 567000.01),
        (802000.00, 567000.00),
    ])
    good = _valid_square("good")

    with pytest.raises(ValueError, match="collapsed ring"):
        footprints.export([collapsed, good], BBOX, BASE_CM)
    with pytest.raises(ValueError, match="invalid quantized footprint"):
        footprints.export([collinear, good], BBOX, BASE_CM)

    rejected = []
    _, audit = footprints.export([collapsed, collinear, good], BBOX, BASE_CM, rejected=rejected)
    assert [r["id"] for r in audit] == ["good"]
    by_id = {r["id"]: r for r in rejected}
    assert set(by_id) == {"collapsed", "collinear"}
    assert by_id["collapsed"]["reason"] == "collapsed ring"
    assert by_id["collinear"]["reason"] == "invalid quantized footprint"
    assert by_id["collapsed"]["owner"] is True
    assert by_id["collapsed"]["footprint_source"] == "bdot10k"


def test_large_pinched_multipolygon_is_not_silently_truncated():
    # Hourglass whose 2 cm neck pinches to a single vertex (802010.00, 567005.00) on the 4 cm grid.
    bowtie_near = _feature("two-halves", [
        (802000.00, 567000.00),
        (802010.00, 567004.99),
        (802020.00, 567000.00),
        (802020.00, 567010.00),
        (802010.00, 567005.01),
        (802000.00, 567010.00),
        (802000.00, 567000.00),
    ])
    rejected = []
    _, audit = footprints.export([bowtie_near], BBOX, BASE_CM, rejected=rejected)
    assert audit == []
    assert len(rejected) == 1
    assert rejected[0]["id"] == "two-halves"
    assert rejected[0]["reason"] == "invalid quantized footprint"


def test_export_batch_continues_after_tile_error_and_publishes_good_tile(tmp_path: Path):
    existing = tmp_path / "podlaskie-115-072.ktl"
    existing.write_bytes(b"KEEP_ME")

    def fake_availability(tile, fill_gaps=False):
        return {"tile": tile, "ready": True, "reasons": [], "powiaty": ["2005"]}

    def fake_export_tile(tile, gap_fill=None):
        if tile == "podlaskie-112-086":
            raise ValueError("simulated tile failure")
        return b"FAKE_BLOB", {
            "tile": tile,
            "bytes": 9,
            "sha256": "0" * 64,
            "over_target": False,
            "counts": {},
            "base_cm": BASE_CM,
            "generator": export_batch.GENERATOR_VERSION,
        }

    with (
        patch.object(export_batch, "availability", side_effect=fake_availability),
        patch.object(export_batch, "preload_osm", return_value={}),
        patch.object(export_batch, "export_tile", side_effect=fake_export_tile),
        patch.object(export_batch, "validate_export", return_value=[]),
    ):
        rc = export_batch.main([
            "--tiles", "podlaskie-115-072,podlaskie-112-086,podlaskie-112-087",
            "--out", str(tmp_path),
            "--skip-existing",
        ])

    assert rc == 1  # non-zero because podlaskie-112-086 was blocked
    assert existing.read_bytes() == b"KEEP_ME"
    assert (tmp_path / "podlaskie-112-087.ktl").read_bytes() == b"FAKE_BLOB"
    assert not (tmp_path / "podlaskie-112-086.ktl").exists()
    manifest = json.loads((tmp_path / "manifest.json").read_text(encoding="utf-8"))
    assert "podlaskie-112-087" in manifest["tiles"]
    summary = json.loads((tmp_path / "last-run.json").read_text(encoding="utf-8"))
    assert summary["exported"] == 1
    assert summary["blocked"] == 1
    assert summary["blocked_tiles"][0]["tile"] == "podlaskie-112-086"
