"""Offline regression tests for the shared OSM layer pickle."""

from unittest.mock import Mock

import pytest
from shapely import Point

import osm_extract as osm


@pytest.fixture
def parser(tmp_path, monkeypatch):
    pbf = tmp_path / "sample.osm.pbf"
    monkeypatch.setattr(osm, "CACHE_DIR", tmp_path)
    monkeypatch.setattr(osm, "download", lambda: pbf)
    monkeypatch.setattr(osm, "load_manifest", lambda: {"sha256": "a" * 64})
    parse = Mock(return_value=points("crossing"))
    monkeypatch.setattr(osm, "_parse", parse)
    return parse


def points(kind):
    return {"points": [{"osm_id": 1, "highway": kind, "geometry": Point(23.1, 53.1)}]}


def read_kind():
    return osm.load_layers()["points"].at[0, "highway"]


def test_new_point_rule_invalidates_cache(parser, monkeypatch):
    monkeypatch.setattr(osm, "PARSE_VERSION", 1, raising=False)
    assert read_kind() == "crossing"
    assert read_kind() == "crossing"
    assert parser.call_count == 1

    # Same PBF, but the revised point filter now selects a street lamp.
    parser.return_value = points("street_lamp")
    monkeypatch.setattr(osm, "PARSE_VERSION", 2)
    assert read_kind() == "street_lamp"
    assert read_kind() == "street_lamp"
    assert parser.call_count == 2


@pytest.mark.parametrize("key", ["BBOX_WGS84", "ROAD_TAGS", "BUILDING_TAGS", "sha256"])
def test_cache_input_changes(parser, monkeypatch, key):
    assert read_kind() == "crossing"
    if key == "sha256":
        monkeypatch.setattr(osm, "load_manifest", lambda: {"sha256": "b" * 64})
    elif key == "BBOX_WGS84":
        west, south, east, north = osm.BBOX_WGS84
        monkeypatch.setattr(osm, key, (west + 0.01, south, east, north))
    else:
        monkeypatch.setattr(osm, key, (*getattr(osm, key), "test:tag"))
    assert read_kind() == "crossing"
    assert read_kind() == "crossing"
    assert parser.call_count == 2
