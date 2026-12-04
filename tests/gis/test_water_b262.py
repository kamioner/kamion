"""Overlapping sources must preserve an unmapped reach and the surveyed banks."""

import numpy as np
import pytest
import shapely
from shapely.geometry import mapping

from streetscape import water, water_banks
from test_water_0210 import _HF


def sources(bdot, osm, axis=None):
    return {
        "bdot10k": {"OT_PTWP_A": [
            {"id": "survey:0", "props": {"rodzaj": "woda płynąca"}, "geometry": mapping(bdot)}
        ]},
        "osm": {
            "areas": [{"osm_type": "relation", "osm_id": 1, "part": 0, "tags": {"water": "river"},
                       "geometry": mapping(osm)}],
            "lines": [] if axis is None else [
                {"osm_way": 2, "part": 0, "tags": {"waterway": "river"}, "geometry": mapping(axis)}
            ],
        },
    }


def test_partial_coverage_from_backlog_probe():
    survey = shapely.box(1, 3, 5, 6)
    osm = shapely.box(4, 3, 12, 6)
    p = water.Plan(sources(survey, osm), (0, 0), _HF(np.full((17, 17), 100.0)),
                   shapely.box(0, 0, 16, 16), shapely.Polygon())
    assert p.flow.equals(shapely.box(1, 3, 12, 6))
    assert [(b["src"], b["fragment"], b["area_m2"]) for b in p.report["bodies"]] == [
        ("bdot10k:OT_PTWP_A:survey:0", 1, 12), ("osm:relation/1:0", 1, 21),
    ]
    assert p.report["skipped"][0]["area_m2"] == 3


def test_partial_outline_and_bdot_axis_keep_the_same_wet_seam(monkeypatch):
    survey = shapely.box(2, 8, 16, 14)
    osm = shapely.box(12, 8, 32, 14)
    src = sources(survey, osm)
    src["bdot10k"]["OT_SWRS_L"] = [
        {"id": "axis:0", "props": {"szerokosc": 4.0},
         "geometry": mapping(shapely.LineString([(28, 11), (42, 11)]))}
    ]
    west_height, east_height = np.full((21, 21), 100.0), np.full((21, 21), 103.0)
    west_height[:, -1] = east_height[:, 0] = 101.0
    west_hf, east_hf = _HF(west_height), _HF(east_height)
    east_hf.x0 = 20
    west = water.Plan(src, (0, 0), west_hf, shapely.box(0, 0, 20, 20), shapely.Polygon())
    east = water.Plan(src, (0, 0), east_hf, shapely.box(20, 0, 40, 20), shapely.Polygon())
    np.testing.assert_array_equal(west.mask[:, -1], east.mask[:, 0])
    np.testing.assert_array_equal(west.level[:, -1], east.level[:, 0])
    assert west.mask[:, -1].sum() == 7
    assert east.flow.covers(shapely.box(32, 9, 40, 13))
    assert east.report["bodies"][-1]["representation"] == "centerline_buffer"
    monkeypatch.setattr(water, "load", lambda _: src)
    banks = water_banks._water_local("fixture", (0, 0))
    seam = shapely.LineString([(20, 0), (20, 20)])
    assert banks.intersection(seam).equals(east.flow.intersection(seam))


@pytest.mark.parametrize("reverse", [False, True])
def test_side_branch_and_competing_bank_in_one_polygon(monkeypatch, reverse):
    survey = shapely.box(0, 0, 30, 8)
    osm = shapely.union_all([shapely.box(0, 0, 30, 10), shapely.box(10, 8, 15, 20)])
    axis = shapely.LineString([(12, 5), (12, 20)])
    src = sources(survey, osm, shapely.reverse(axis) if reverse else axis)
    flow, still, report, _ = water.water_outlines(src, (0, 0))
    expected = shapely.union_all([survey, shapely.box(10, 8, 15, 20)])
    assert not still
    assert shapely.union_all(flow).equals(expected)
    assert report["bodies"][1]["bounds_m"] == [10, 8, 15, 20]
    monkeypatch.setattr(water, "load", lambda _: src)
    assert water_banks._water_local("fixture", (0, 0)).equals(expected)


def test_parallel_axis_outside_survey_does_not_confirm_a_reach():
    survey = shapely.box(0, 0, 30, 8)
    osm = shapely.box(0, 0, 30, 10)
    axis = shapely.LineString([(0, 9), (30, 9)])
    flow, _, report, _ = water.water_outlines(sources(survey, osm, axis), (0, 0))
    assert shapely.union_all(flow).equals(survey)
    assert report["skipped"][0]["area_m2"] == osm.area


def test_touching_branch_and_two_uncovered_ends_have_stable_fragment_ids():
    survey = shapely.box(10, 0, 20, 6)
    osm = shapely.box(0, 0, 30, 6)
    src = sources(survey, osm)
    src["osm"]["areas"].append(
        {"osm_type": "way", "osm_id": 7, "part": 0, "tags": {"water": "stream"},
         "geometry": mapping(shapely.box(13, 6, 16, 12))}
    )
    flow, _, report, _ = water.water_outlines(src, (0, 0))
    assert shapely.union_all(flow).area == 198
    assert [(b["src"], b["fragment"], b["area_m2"]) for b in report["bodies"][1:]] == [
        ("osm:relation/1:0", 1, 60), ("osm:relation/1:0", 2, 60), ("osm:way/7:0", 1, 18),
    ]


def test_parallel_route_rejoining_survey_does_not_create_a_buffered_channel():
    survey = shapely.box(0, 0, 50, 8)
    axis = shapely.LineString([(3, 5), (10, 15), (40, 15), (47, 5)])
    osm = axis.buffer(2.0)
    p = water.Plan(sources(survey, osm, axis), (0, 0), _HF(np.full((31, 51), 100.0)),
                   shapely.box(0, 0, 50, 30), shapely.Polygon())
    assert p.flow.equals(survey)
    assert p.report["channel_rejections"][0]["src"] == "osm:way/2:0"
    src = sources(survey, osm, axis)
    src["osm"]["areas"].clear()
    p = water.Plan(src, (0, 0), _HF(np.full((31, 51), 100.0)),
                   shapely.box(0, 0, 50, 30), shapely.Polygon())
    assert p.flow.covers(shapely.Point(25, 15))
    assert not p.report["channel_rejections"]


@pytest.mark.parametrize("region", ["dk65-02", "dk65-03"])
def test_dk65_surveyed_suprasl_banks_have_priority(region):
    src = water.load(region)
    flow, _, report, _ = water.water_outlines(src, (0, 0))
    ids = {b["src"] for b in report["bodies"] if b["src"].startswith("osm:") and b["kind"] == "river"}
    assert ids == set()
    union = shapely.union_all(flow)
    # OSM describes a wider bend of the Supraśl immediately southeast of the DK65 bridge.
    # Keep BDOT at this bend and around the dry shortcut across the bend of the Biała.
    if region == "dk65-02":
        assert not union.covers(shapely.Point(769390, 597856))
        osm = next(a for a in src["osm"]["areas"] if a["osm_id"] == 309441964)
        survey = shapely.union_all([
            shapely.geometry.shape(f["geometry"]) for f in src["bdot10k"]["OT_PTWP_A"]
            if f["props"].get("rodzaj") == "woda płynąca"
        ])
        bridge_frame = shapely.box(768838, 597868, 769088, 598008)
        competing_bank = shapely.geometry.shape(osm["geometry"]).difference(survey).intersection(bridge_frame)
        assert competing_bank.area > 0
        assert union.intersection(competing_bank).area == pytest.approx(0, abs=1e-6)
