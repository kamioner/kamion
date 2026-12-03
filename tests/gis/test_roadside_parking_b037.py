import numpy as np
from pyproj import Transformer
import shapely

from streetscape import life, sources


def test_extract_directed_parking_way_without_area(tmp_path):
    osm = tmp_path / "test.osm"
    osm.write_text(
        '<osm version="0.6"><node id="1" lat="53" lon="23"/>'
        '<node id="2" lat="53" lon="23.002"/><way id="21"><nd ref="2"/><nd ref="1"/>'
        '<tag k="highway" v="residential"/><tag k="parking:right" v="street_side"/>'
        '<tag k="parking:right:orientation" v="parallel"/></way></osm>',
        encoding="utf-8",
    )
    x, y = Transformer.from_crs(4326, 2180, always_xy=True).transform(23.001, 53)
    bbox = (x - 30, y - 30, x + 30, y + 30)
    full = sources.extract_osm(bbox, osm)
    refresh = sources.extract_osm(bbox, osm, parking_only=True)
    assert full["parking_ways"] == refresh["parking_ways"]
    assert not full["ways"] and not full["areas"]
    way, = full["parking_ways"]
    assert way["osm_way"] == 21
    assert way["geometry"]["coordinates"][0][0] > way["geometry"]["coordinates"][-1][0]
    assert life._street_parking(way["tags"], "right") == ("street_side", "parallel")


def test_side_tags_and_in_carriageway_parking():
    tags = {"parking:both": "street_side", "parking:both:orientation": "parallel", "parking:left": "no"}
    assert life._street_parking(tags, "left") is None
    assert life._street_parking(tags, "right") == ("street_side", "parallel")
    assert life._street_parking({**tags, "parking:right:restriction": "loading_only"}, "right") == (
        "street_side", "restricted"
    )
    assert life._street_parking({"parking:right": "lane", "parking:right:orientation": "parallel"}, "right") == (
        "lane", "in_carriageway"
    )
    assert life._street_parking({"parking:lane:both": "parallel", "parking:lane:both:parallel": "street_side"},
                                "right") == ("street_side", "parallel")


def test_only_full_footprints_on_correct_side(monkeypatch):
    class Placer:
        items = []

        def add(self, proto, center, yaw, *, src):
            self.items.append((proto, center, yaw, src))

    monkeypatch.setattr(life, "hf", lambda *_: 0.0)
    monkeypatch.setattr(life, "_parking_proto",
                        lambda key, draw: (f"car_hatch_{life.LP.CAR_COLOURS[(key[-1] + draw) % 6]}", 2.18))
    road = shapely.box(0, -3, 70, 3)
    sidewalk = shapely.box(28, -6.5, 37, -3)
    strip = shapely.box(0, -6, 70, -3)
    building = shapely.box(15, -6, 22, -3)
    exclusion = shapely.box(48, -6, 55, -3)
    paved = [{"poly": strip, "mat": "yard_asphalt", "source": "bdot10k_PTPL"}]
    sp = life.Space(strip, road.union(sidewalk), building, None)
    way = {"osm_way": 21, "part": 0, "tags": {"parking:right": "street_side", "parking:right:orientation": "parallel"},
           "geometry": {"type": "LineString", "coordinates": [[0, 0], [70, 0]]}}
    pl, report = Placer(), {}
    life.roadside_parking(pl, paved, sp, report, [way, {**way, "part": 1}], np.zeros(2), road, exclusion)
    first, duplicate = report["roadside_parking"]
    assert first["placed"] > 0
    assert duplicate["placed"] == 0
    for (_, center, _, src), footprint in zip(pl.items, sp.taken, strict=True):
        assert center[1] < -3 and src.endswith(":right")
        assert strip.covers(footprint)
        assert footprint.disjoint(road.union(sidewalk).union(building).union(exclusion))
