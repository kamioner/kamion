from zipfile import ZipFile

from tools.worldgen.qa.bus_stop_audit import crosswalk, gtfs_stops, osm_stops


def test_map_response_keeps_way_member_outside_bbox_and_ignores_road_stop_position(tmp_path):
    source = tmp_path / "p9.osm"
    source.write_text(
        """<osm version="0.6">
        <bounds minlon="23.150" minlat="53.140" maxlon="23.185" maxlat="53.165"/>
        <node id="10" lon="23.150" lat="53.150"><tag k="highway" v="bus_stop"/></node>
        <node id="11" lon="23.149" lat="53.150"><tag k="highway" v="bus_stop"/></node>
        <node id="12" lon="23.160" lat="53.150"><tag k="public_transport" v="stop_position"/></node>
        <way id="20"><nd ref="11"/><nd ref="12"/></way>
        </osm>""",
        encoding="utf-8",
    )
    bbox, stops = osm_stops(source)
    assert bbox == (23.150, 53.140, 23.185, 53.165)
    assert {node_id: value[3] for node_id, value in stops.items()} == {10: True, 11: False}


def test_gtfs_uses_stop_code_as_text_and_removes_only_matching_suffix(tmp_path):
    source = tmp_path / "feed.zip"
    with ZipFile(source, "w") as archive:
        archive.writestr(
            "stops.txt",
            ("stop_id,stop_code,stop_name,stop_lon,stop_lat,location_type\n"
             'id,007,"Łąkowa (B) (007)",23.16,53.15,0\n'
             'station,007,"Łąkowa (007)",23.16,53.15,1\n'
             'other,8,"Łąkowa (007)",23.16,53.15,\n').encode("utf-8-sig"),
        )
    stops = gtfs_stops(source)
    assert list(stops) == ["007", "8"]
    assert [stop[:2] for stop in stops["007"]] == [("id", "Łąkowa (B)")]
    assert stops["8"][0][1] == "Łąkowa (007)"


def test_crosswalk_distinguishes_same_name_by_code_and_checks_distance():
    stops = {
        1: ("001", "Łąkowa", (0, 0), True),
        2: ("002", "Łąkowa", (5, 0), True),
        3: ("003", "Elektociepłownia", (0, 0), False),
        4: ("004", "Skrajna", (0, 0), False),
    }
    feed = {
        "001": [("a", "ŁĄKOWA", (30, 0))],
        "002": [("b", "Łąkowa", (1, 0))],
        "003": [("c", "Elektrociepłownia", (20, 0))],
        "004": [("d", "Skrajna", (30.01, 0))],
    }
    rows = list(crosswalk(stops, feed))
    assert [(row["status"], row["name_status"], row["gtfs_stop_id"]) for row in rows] == [
        ("matched", "same", "a"), ("matched", "same", "b"),
        ("matched", "review", "c"), ("too_far", "same", "d"),
    ]


def test_crosswalk_reports_missing_and_duplicate_codes_without_position_fallback():
    stops = {i: (ref, "Łąkowa", (0, 0), True) for i, ref in enumerate(["", "5", "6", "6", "7"])}
    feed = {"6": [("a", "Łąkowa", (0, 0))], "7": [("b", "Łąkowa", (0, 0)), ("c", "Łąkowa", (1, 0))]}
    rows = list(crosswalk(stops, feed))
    assert [row["status"] for row in rows] == [
        "missing_osm_ref", "missing_gtfs_code", "duplicate_osm_ref",
        "duplicate_osm_ref", "duplicate_gtfs_code",
    ]
    assert all(not row["gtfs_stop_id"] for row in rows)
