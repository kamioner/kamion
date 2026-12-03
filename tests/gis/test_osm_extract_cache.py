"""Exercise the OSM layer cache with local synthetic inputs."""

import hashlib
import pickle

import pytest
from geopandas.testing import assert_geodataframe_equal
from shapely import Point

import osm_extract as osm


@pytest.mark.unit
def test_cache_versions_schema_and_preserves_tag_invalidation(tmp_path, monkeypatch):
    pbf = tmp_path / "synthetic.osm.pbf"
    pbf.write_bytes(b"synthetic extract; parser is stubbed")
    sha = hashlib.sha256(pbf.read_bytes()).hexdigest()
    monkeypatch.setattr(osm, "download", lambda: pbf)
    monkeypatch.setattr(osm, "load_manifest", lambda: {"sha256": sha})
    monkeypatch.setattr(osm, "CACHE_DIR", tmp_path)
    schema = getattr(osm, "EXTRACT_SCHEMA_VERSION", 1)
    monkeypatch.setattr(osm, "EXTRACT_SCHEMA_VERSION", schema, raising=False)

    def raw_layers(version):
        return {"points": [{"osm_id": 1, "geometry": Point(23, 53.2), "schema": version}]}

    # Seed an entry written by the old unversioned implementation for this exact input.
    road_tags, building_tags = osm.ROAD_TAGS, osm.BUILDING_TAGS
    legacy_tags = (road_tags, building_tags) if building_tags else road_tags
    tags_key = hashlib.sha1(repr(legacy_tags).encode()).hexdigest()[:8]
    bbox_key = hashlib.sha1(repr(osm.BBOX_WGS84).encode()).hexdigest()[:8]
    legacy = tmp_path / f"bialystok_layers_{sha[:16]}_{tags_key}_{bbox_key}.pkl"
    legacy_bytes = pickle.dumps(raw_layers(schema - 1))
    legacy.write_bytes(legacy_bytes)

    parses = []

    def parse(path):
        assert path == pbf
        parses.append(path)
        return raw_layers(osm.EXTRACT_SCHEMA_VERSION)

    monkeypatch.setattr(osm, "_parse", parse)

    outcomes = []
    cold_versions = []

    def sample(label):
        before = len(parses)
        cold = osm.load_layers()["points"]
        warm = osm.load_layers()["points"]
        misses = len(parses) - before
        print(f"{label}: hits={2 - misses}, parses={misses}")
        outcomes.append(misses)
        cold_versions.append(cold["schema"].item())
        assert_geodataframe_equal(cold, warm)
        assert cold.crs.to_string() == osm.WORK_CRS

    sample("legacy")
    monkeypatch.setattr(osm, "EXTRACT_SCHEMA_VERSION", schema + 1)
    sample("schema_only")
    monkeypatch.setattr(osm, "ROAD_TAGS", (*road_tags, "synthetic:road"))
    sample("road_tags_only")
    monkeypatch.setattr(osm, "BUILDING_TAGS", (*building_tags, "synthetic:building"))
    sample("building_tags_only")

    assert outcomes == [1, 1, 1, 1]
    assert cold_versions == [schema, schema + 1, schema + 1, schema + 1]
    assert legacy.read_bytes() == legacy_bytes
