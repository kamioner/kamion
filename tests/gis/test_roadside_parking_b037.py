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


def test_half_kerb_clearance(monkeypatch):
    monkeypatch.setattr(life, "hf", lambda *_: 0.0)
    monkeypatch.setattr(life, "_parking_proto", lambda *_: ("car_hatch_white", 2.18))
    road = shapely.box(0, -3, 20, 3)
    strip = shapely.box(0, -7.7, 20, -3)
    passage = shapely.box(0, -7.7, 20, -6.2)
    paved = [{"poly": strip, "mat": "yard_asphalt", "source": "bdot10k_PTPL"}]
    kerb = {"type": "LineString", "coordinates": [[0, -4.7], [20, -4.7]]}

    def run(kind="half_on_kerb", width="3", clear="1.5", kerbs=(kerb,), obstacle=None):
        tags = {"parking:right": kind, "parking:right:orientation": "parallel"}
        if width:
            tags["sidewalk:right:width"] = width
        if clear:
            tags["sidewalk:right:width:effective"] = clear
        way = {"osm_way": 21, "part": 0, "tags": tags, "kerbs": kerbs,
               "geometry": {"type": "LineString", "coordinates": [[0, 0], [20, 0]]}}
        sp = life.Space(strip, road, shapely.Polygon(), None)
        if obstacle is not None:
            sp.take(obstacle)
        items = []

        class Placer:
            def add(self, proto, center, yaw, *, src):
                items.append(center)

        life.roadside_parking(Placer(), paved, sp, {}, [way], np.zeros(2), road, shapely.Polygon())
        cars = shapely.union_all(sp.taken[int(obstacle is not None):])
        print(kind, width, clear, len(items), cars.intersection(road).area, cars.intersection(passage).area)
        return items, cars

    street, _ = run("street_side")
    assert len(street) == 1 and np.isclose(street[0][1], -4.37)
    items, car = run()
    assert len(items) == 1 and np.isclose(items[0][1], -4.7)
    assert strip.covers(car) and car.disjoint(road.union(passage))
    assert not run(width="2.4")[0]
    assert not run(width=None)[0]
    assert not run(clear=None)[0]
    assert not run(clear="1.49")[0]
    assert not run(kerbs=[])[0]
    assert not run(kerbs=[{**kerb, "coordinates": [[7, -4.7], [9, -4.7]]}])[0]
    assert not run(kerbs=[{**kerb, "coordinates": [[0, -4], [20, -4]]}])[0]
    assert not run(obstacle=shapely.box(10, -7, 11, -6.8))[0]
    assert not run(obstacle=shapely.box(10, -5.4, 11, -5.3))[0]
    assert not run("on_kerb")[0]


def test_refresh_preserves_kerb_and_widths(tmp_path):
    osm = tmp_path / "kerb.osm"
    osm.write_text(
        '<osm version="0.6"><node id="1" lat="53" lon="23"/>'
        '<node id="2" lat="53" lon="23.002"/><node id="3" lat="52.99996" lon="23"/>'
        '<node id="4" lat="52.99996" lon="23.002"/><way id="21"><nd ref="1"/><nd ref="2"/>'
        '<tag k="highway" v="residential"/><tag k="parking:right" v="half_on_kerb"/>'
        '<tag k="parking:right:orientation" v="parallel"/><tag k="sidewalk:both:width" v="3"/>'
        '<tag k="sidewalk:right:width:effective" v="1.5"/></way>'
        '<way id="22"><nd ref="3"/><nd ref="4"/><tag k="barrier" v="kerb"/></way></osm>',
        encoding="utf-8",
    )
    x, y = Transformer.from_crs(4326, 2180, always_xy=True).transform(23.001, 53)
    bbox = (x - 30, y - 30, x + 30, y + 30)
    full = sources.extract_osm(bbox, osm)["parking_ways"]
    assert full == sources.extract_osm(bbox, osm, parking_only=True)["parking_ways"]
    way, = full
    width, clear, line = life._kerb_evidence(way, "right", np.array([x, y]))
    assert (width, clear) == (3, 1.5)
    axis = shapely.LineString(np.asarray(way['geometry']['coordinates']) - [x, y])
    assert 4 < line.distance(axis) < 5
