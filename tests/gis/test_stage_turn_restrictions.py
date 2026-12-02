"""Offline completeness, provenance and row types for the D67 stage queues."""
import csv
import json
from pathlib import Path

import pytest
import yaml

DATA = Path(__file__).resolve().parents[2] / "Data"
SOURCE = json.loads((DATA / "SourceManifests/osm-geofabrik-podlaskie.json").read_text("utf-8"))


def stage_tiles(stages, expected_count):
    tiles = []
    for stage in stages:
        with (DATA / f"Plans/d67-etap{stage}/queue.csv").open(encoding="utf-8-sig", newline="") as stream:
            tiles.extend(row["tile"] for row in csv.DictReader(stream))
    assert len(tiles) == len(set(tiles)) == expected_count
    return tiles


PREFLIGHT_TILES = stage_tiles(range(7, 10), 46)


@pytest.mark.parametrize("tile", stage_tiles(range(1, 7), 96) + PREFLIGHT_TILES)
def test_restrictions(tile):
    doc = json.loads((DATA / "Regions" / tile / "turn_restrictions.json").read_text("utf-8"))
    assert doc["schema"] == "truck-sim-pl/turn-restrictions/1"
    assert doc["source"] == Path(SOURCE["local_path"]).name
    assert doc["source_sha256"] == SOURCE["sha256"]
    assert doc["license"] == f"{SOURCE['license']}, {SOURCE['attribution']}"
    assert "UNVERIFIED" in doc["note"]
    rows = doc["restrictions"]
    assert isinstance(rows, list)
    ids = [row["id"] for row in rows]
    assert ids == sorted(set(ids))
    for row in rows:
        assert type(row["id"]) is int and row["id"] > 0
        assert isinstance(row["restriction"], str)
        for key in ("via_is_way", "hgv_only"):
            assert type(row[key]) is bool
        for key in ("from_way", "to_way", "via_node"):
            assert row[key] is None or (type(row[key]) is int and row[key] > 0)
        for key in ("from_ways", "to_ways", "via_ways"):
            if key in row:
                assert isinstance(row[key], list) and row[key]
                assert all(type(value) is int and value > 0 for value in row[key])
        assert row["via_is_way"] == bool(row.get("via_ways"))


@pytest.mark.parametrize("tile", PREFLIGHT_TILES)
def test_fidelity_overrides_input(tile):
    path = DATA / "Regions" / tile / "overrides.yaml"
    assert isinstance(yaml.safe_load(path.read_text("utf-8"))["overrides"], list)


@pytest.mark.parametrize("pinned", [False, True])
def test_empty_extract_preserves_outputs(tmp_path, monkeypatch, pinned):
    import sys
    import osmium
    from tools.worldgen.navgraph import build_stage_restrictions as stage

    monkeypatch.setattr(stage.route, "REPO", tmp_path)
    data = tmp_path / "Data"
    manifest = data / "SourceManifests/osm-geofabrik-podlaskie.json"
    manifest.parent.mkdir(parents=True)
    for i in range(1, 7):
        plan = data / "Plans" / f"d67-etap{i}"
        plan.mkdir(parents=True)
        (plan / "queue.csv").write_text(f"tile\ntile{i}\n")
        tile = data / "Regions" / f"tile{i}"
        tile.mkdir(parents=True)
        (tile / "region.yaml").write_text("bbox: {xmin: 0, ymin: 0, xmax: 1, ymax: 1}")
        (tile / "turn_restrictions.json").write_text("previous")
    pbf = tmp_path / "wrong.osm.pbf"
    osmium.SimpleWriter(str(pbf)).close()
    monkeypatch.setattr(sys, "argv", ["extract", "--pbf", str(pbf)])
    digest = stage.route._file_sha256(str(pbf)) if pinned else SOURCE["sha256"]
    manifest.write_text(json.dumps({**SOURCE, "sha256": digest}))
    with pytest.raises(ValueError, match="restrictions" if pinned else "SHA-256"):
        stage.main()
    outputs = list(data.glob("Regions/*/turn_restrictions.json"))
    assert len(outputs) == 6 and all(p.read_bytes() == b"previous" for p in outputs)
