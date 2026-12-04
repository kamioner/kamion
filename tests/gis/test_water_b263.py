"""Offline regression for a water sheet sourced only from a BDOT10k axis."""

import numpy as np
import pytest
import shapely

from test_water_0210 import _HF


def _plan(*, props=None, areas=(), osm_lines=(), osm_areas=()):
    from streetscape.water import Plan

    line = shapely.LineString([(4, 10), (16, 10)])
    src = {
        "bdot10k": {
            "OT_SWRS_L": [{"id": "test:0", "props": props if props is not None else {"szerokosc": 4.0},
                           "geometry": shapely.geometry.mapping(line)}],
            "OT_PTWP_A": list(areas),
        },
        "osm": {"lines": list(osm_lines), "areas": list(osm_areas)},
    }
    return Plan(src, (0, 0), _HF(np.full((21, 21), 100.0)), shapely.box(0, 0, 20, 20), shapely.Polygon())


def test_bdot_axis_supplies_continuous_mask_and_mesh_with_provenance():
    from roads.meshing import MeshBuf

    plan = _plan()
    assert plan.flow.equals(shapely.box(4, 8, 16, 12))
    assert plan.mask[10, 4:17].all()
    assert plan.report["bodies"] == [{
        "src": "bdot10k:OT_SWRS_L:test:0", "kind": "stream", "name": None,
        "representation": "centerline_buffer", "width_m": 4.0, "axis_m": 12.0, "area_m2": 48.0,
    }]
    buf = MeshBuf()
    plan.carve(plan.hf.z.copy(), np.zeros_like(plan.mask), log=lambda *_: None)
    assert plan.sheet(buf, 8.0, log=lambda *_: None) > 0
    mesh = shapely.union_all([shapely.Polygon(p.V[t, :2]) for p in buf.parts for t in p.T])
    assert mesh.geom_type == "Polygon"
    assert mesh.covers(plan.flow)


def test_bdot_extends_mapped_water_without_widening_it():
    mapped = shapely.box(1, 9, 10, 11)
    feat = {"id": "area:0", "props": {"rodzaj": "woda płynąca"}, "geometry": shapely.geometry.mapping(mapped)}
    plan = _plan(areas=[feat])
    assert plan.flow.equals(mapped.union(shapely.box(10, 8, 16, 12)))
    assert plan.report["bodies"][-1]["axis_m"] == 6.0
    assert plan.report["bodies"][-1]["area_m2"] == 24.0


@pytest.mark.parametrize("props", [{}, {"szerokosc": 0}, {"szerokosc": "n/a"}, {"szerokosc": float("inf")},
                                   {"szerokosc": 4, "polozenie": "pod powierzchnią"}])
def test_bdot_ineligible_axis_keeps_profile_without_water(props):
    plan = _plan(props=props)
    assert plan.flow.is_empty and not plan.mask.any()
    assert plan.report["profiles"][0]["src"] == "bdot10k:OT_SWRS_L:test:0"
    assert plan.report["skipped"][0]["src"] == "bdot10k:OT_SWRS_L:test:0"


@pytest.mark.parametrize("intermittent", [False, True])
def test_osm_parallel_channel_has_priority_and_seasonal_channel_stays_dry(intermittent):
    tags = {"waterway": "stream", "width": "4"}
    if intermittent:
        tags["intermittent"] = "yes"
    line = {"osm_way": 1, "part": 0, "tags": tags, "geometry": shapely.geometry.mapping(
        shapely.LineString([(4, 11), (16, 11)]))}
    plan = _plan(osm_lines=[line])
    assert all(body["src"] != "bdot10k:OT_SWRS_L:test:0" for body in plan.report["bodies"])
    if intermittent:
        assert plan.flow.is_empty and not plan.mask.any()
        assert {"src": "osm:way/1:0", "why": "intermittent=yes"} in plan.report["skipped"]
    else:
        assert plan.flow.equals(shapely.box(4, 9, 16, 13))


def test_seasonal_osm_area_blocks_the_bdot_buffer():
    seasonal = {"osm_type": "way", "osm_id": 1, "part": 0, "tags": {"water": "river", "intermittent": "yes"},
                "geometry": shapely.geometry.mapping(shapely.box(3, 9, 17, 11))}
    plan = _plan(osm_areas=[seasonal])
    assert plan.flow.is_empty and not plan.mask.any()
