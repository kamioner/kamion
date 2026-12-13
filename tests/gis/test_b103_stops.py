"""B-103. Run this file through wgpy.cmd to rebuild the OSM-only inventory."""
import json
import math
import re
from pathlib import Path

import pytest

ROOT = Path(__file__).resolve().parents[2]
REGION = ROOT / "Data/Regions/bialystok-industrial-c"
OUTPUT = REGION / "bus_stops.authored.json"
PBF = ROOT / "Data/raw/osm/podlaskie-261108.osm.pbf"
P9 = ROOT / "research/gptpro/p9-street-furniture-2/manifest.csv"


def match(stop, candidates, *, licensed=False):
    """Fail closed even for two unequal distances within the search radius."""
    if not licensed or not stop["name"] or not stop["street"]:
        return None
    hits = [c for c in candidates if c["name"] == stop["name"]
            and c["street"] == stop["street"]
            and math.dist(stop["xy"], c["xy"]) <= 30
            and stop["direction"] is not None
            and c["direction"] == stop["direction"]]
    return hits[0] if len(hits) == 1 else None


def road_context(point, roads):
    # Signed cross product relative to the stored graph order, not bus heading.
    nearby = sorted(((line.distance(point), edge["id"], line, edge)
                     for line, edge in roads), key=lambda item: item[:2])
    distance, edge_id, line, edge = nearby[0]
    result = dict(road_distance_m=round(distance, 3), edge_id=None, street=None,
                  side=None, direction=None, direction_status="UNVERIFIED")
    if distance > 30 or math.isclose(distance, nearby[1][0], abs_tol=1e-6):
        return result
    attrs = edge["attrs"]
    result.update(edge_id=edge_id, street=attrs.get("name", {}).get("v"))
    s = line.project(point)
    a, b = line.interpolate(max(0, s - 0.01)), line.interpolate(s + 0.01)
    dx, dy = b.x - a.x, b.y - a.y
    cross = dx * (point.y - a.y) - dy * (point.x - a.x)
    if not cross or s <= 0 or s >= line.length:
        return result
    result["side"] = "right" if cross < 0 else "left"
    one_way = attrs.get("oneway", {}).get("v")
    if one_way == "no" and cross > 0:
        dx, dy = -dx, -dy
    elif one_way != "no" and (one_way != "yes" or cross > 0):
        return result
    result.update(direction=round(math.degrees(math.atan2(dx, dy)), 1) % 360,
                  direction_status="WORKING_VALUE")
    return result


def build():
    import osmium
    from pyproj import Transformer
    from shapely.geometry import LineString, Point

    graph = json.loads((REGION / "roads.graph.json").read_text(encoding="utf8"))
    west, south, east, north = graph["bbox"]
    project = Transformer.from_crs(4326, graph["crs"], always_xy=True)
    roads = [(LineString(e["geometry"]), e) for e in graph["edges"]]
    p9 = set(map(int, re.findall(r'openstreetmap.org/node/(\d+)', P9.read_text(encoding="utf8"))))
    seen, window, stops = set(), set(), []
    nodes = osmium.FileProcessor(str(PBF), osmium.osm.NODE)
    for n in nodes.with_filter(osmium.filter.TagFilter(("highway", "bus_stop"))):
        lon, lat = n.location.lon, n.location.lat
        seen.add(n.id)
        if 23.150 <= lon <= 23.185 and 53.140 <= lat <= 53.165:
            window.add(n.id)
        x, y = project.transform(lon, lat)
        if west <= x <= east and south <= y <= north:
            stops.append(dict(osm_node=n.id, osm_version=n.version,
                              osm_updated=n.timestamp.isoformat(), name=n.tags.get("name"),
                              pole_ref=n.tags.get("ref"), xy=[round(x, 3), round(y, 3)],
                              **road_context(Point(x, y), roads)))
    ids = {s["osm_node"] for s in stops}
    return dict(region=REGION.name, crs=graph["crs"], bbox=graph["bbox"],
                source=PBF.name, attribution="© OpenStreetMap contributors, ODbL 1.0",
                fields="name and pole_ref from OSM name/ref. xy east/north in metres. "
                       "road_distance_m to nearest roads.graph.json edge. side relative to "
                       "edge geometry. direction clockwise degrees from grid north inferred "
                       "from tangent and right-hand traffic. Null means UNVERIFIED.",
                gtfs=dict(status="UNVERIFIED", reason="docs/LICENSES.md #19"),
                p9=dict(manifest_nodes=len(p9), missing_in_pbf=sorted(p9-seen),
                        readme_bbox_count=len(window), outside_readme_bbox=sorted(p9-window),
                        common=len(ids & p9), outside_region=sorted(p9-ids),
                        region_only=sorted(ids-p9)),
                stops=sorted(stops, key=lambda s: s["osm_node"]))


if __name__ == "__main__":
    OUTPUT.write_text(json.dumps(build(), ensure_ascii=False, indent=2) + "\n", encoding="utf8")


def test_inventory():
    data = json.loads(OUTPUT.read_text(encoding="utf8"))
    stops = data["stops"]
    audit = data["p9"]
    assert audit["manifest_nodes"] == 52 and not audit["missing_in_pbf"]
    assert audit["readme_bbox_count"] == 48
    assert len(audit["outside_readme_bbox"]) == 4
    assert audit["common"] == 18 and len(audit["outside_region"]) == 34
    assert audit["region_only"] == [3132202649, 11942903636]
    assert len(stops) == len({s["osm_node"] for s in stops}) == 20
    assert len({s["pole_ref"] for s in stops}) == 20
    assert data["gtfs"] == {"status": "UNVERIFIED", "reason": "docs/LICENSES.md #19"}
    assert all(s["name"] and s["pole_ref"].isdigit() and s["osm_updated"]
               and 0 <= s["road_distance_m"] <= 30 for s in stops)
    pair = [s for s in stops if s["name"] == "1000-lecia PP/Wileńska"]
    a, b = pair
    assert a["street"] == b["street"] and a["edge_id"] != b["edge_id"]
    assert math.cos(math.radians(a["direction"] - b["direction"])) < 0


@pytest.mark.skipif(not PBF.exists(), reason="Local Geofabrik extract unavailable")
def test_rebuild_from_osm():
    assert build() == json.loads(OUTPUT.read_text(encoding="utf8"))


def test_opposite_poles_and_boundary():
    stop = dict(name="A/B", street="A", xy=(0, 0), direction=90)
    opposite = dict(stop, direction=270, xy=(0, 1))
    good = dict(stop, xy=(30, 0))
    assert match(stop, [opposite, good], licensed=True) is good
    assert match(stop, [good]) is None
    for change in (dict(name="A/C"), dict(street="B"), dict(xy=(30.001, 0)),
                   dict(direction=None)):
        assert match(stop, [good | change], licensed=True) is None
    assert match(stop | dict(street=None), [good | dict(street=None)], licensed=True) is None


@pytest.mark.parametrize("distance", [10, 11])
def test_tie_or_multiple_candidates(distance):
    stop = dict(name="A/B", street="A", xy=(0, 0), direction=90)
    candidates = [dict(stop, xy=(10, 0)), dict(stop, xy=(-distance, 0))]
    assert match(stop, candidates, licensed=True) is None
