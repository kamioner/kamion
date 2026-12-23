"""Regression tests for GR-E (buildings overlapping carriageway): narrow BDOT10k widths on untagged two-way L/D roads."""

from __future__ import annotations

import json
import sys
from pathlib import Path

import pytest
from shapely.geometry import LineString, shape

ROOT = Path(__file__).resolve().parents[2]
REGIONS = ROOT / "Data" / "Regions"
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))

from roads import network as N  # noqa: E402
from roads import standards as S  # noqa: E402


def _edge(hw: str, bw: float | None, lanes: int = 2, lanes_src: str = "default", bw_src: str = "bdot10k",
          oneway: str = "no") -> dict:
    attrs = {
        "highway": {"v": hw, "src": "osm", "conf": "high"},
        "oneway": {"v": oneway, "src": "default", "conf": "medium"},
        "lanes": {"v": lanes, "src": lanes_src, "conf": "low" if lanes_src == "default" else "high"},
    }
    if bw is not None:
        attrs["width"] = {"v": bw, "src": bw_src, "conf": "medium"}
    return {"id": "test:1", "attrs": attrs}


@pytest.mark.parametrize("hw,bw,expected_w,prov_key,expected_lanes", [
    ("residential", 3.0, 3.50, "bdot_narrow_ld", 1),   # Majowa-like: single lane clamped to SINGLE_LANE_MIN, not 5.50
    ("residential", 2.0, 5.50, "width_rejected", 2),   # BDOT10k anomaly < 2.50 m rejected -> class standard (wada 2)
    ("residential", 2.5, 3.50, "bdot_narrow_ld", 1),   # lowest accepted BDOT width, clamped >= SINGLE_LANE_MIN
    ("residential", 4.0, 4.00, "bdot_narrow_ld", 1),   # kept exact as ONE lane (was rejected -> 5.50; wada 1: no 2 lanes at 4.00 m)
    ("residential", 4.5, 4.50, "bdot_narrow_ld", 1),   # kept exact as ONE lane (wada 1: 2 x 2.25 m is below the 2.40 m floor)
    ("residential", 4.79, 4.79, "bdot_narrow_ld", 1),  # top of the single-lane range (wada 1 boundary)
    ("residential", 4.8, 5.00, "bdot10k_applied", 2),  # 2 x 2.40 m is legal; growth recorded (wada 4: provenance)
    ("living_street", 4.0, 4.00, "bdot_narrow_ld", 1), # narrow class D kept as one lane (was ignored -> 5.00)
    ("service", 3.0, 3.50, "bdot_narrow_ld", 1),       # narrow service clamped >= 3.50 (was ignored -> 5.00)
    ("service", 4.8, 4.80, "bdot10k_applied", 2),     # the 2 silent changes of the review: provenance now (wada 4)
    ("service", 6.5, 5.00, "width_ignored", 2),        # wide class D still ignored (ADR 0306)
    ("living_street", 5.0, 5.00, "width_ignored", 2),  # >= 2*std still ignored (ADR 0306)
    ("residential", 4.0, 5.50, "width_rejected", 2),   # dummy overridden below when lanes_src='osm'
])
def test_narrow_bdot_ld_width_policy(hw, bw, expected_w, prov_key, expected_lanes):
    lanes_src = "osm" if prov_key == "width_rejected" and bw == 4.0 else "default"
    sec = N.edge_section(_edge(hw, bw, lanes=2, lanes_src=lanes_src))
    assert sec.width == pytest.approx(expected_w, abs=1e-3)
    assert sec.lanes == expected_lanes
    assert prov_key in sec.provenance
    if prov_key == "bdot_narrow_ld":
        # wada 1: a narrow two-way L/D carriageway is one shared lane, never two sub-floor lanes
        assert sec.lanes_both_ways == 1 and sec.lanes_fwd == 0 and sec.lanes_bwd == 0
        assert sec.lane_w == pytest.approx(sec.width, abs=1e-3)
        assert sec.provenance["bdot_narrow_ld"]["lanes"] == 1
    if prov_key == "width_rejected" and bw < S.BDOT_WIDTH_MIN_M:
        assert "anomaly" in sec.provenance["width_rejected"]["reason"]


def test_explicit_osm_lanes_keeps_rejection():
    sec = N.edge_section(_edge("residential", 4.0, lanes=2, lanes_src="osm"))
    assert sec.width == pytest.approx(5.50, abs=1e-3)
    assert "width_rejected" in sec.provenance


def test_gr_e_buildings_not_deleted():
    """Real buildings cited in GR-E remain intact in buildings.geojson (no fake clipping/deletion)."""
    cases = [
        ("bialystok-bacieczki-lence", "bdot:7580db11-a825-11ef-b846-b8ca3aa2e5c2"),
        ("bialystok-dojlidy-kolonia", "bdot:2BE4B431-87D1-1BF0-E053-CC2BA8C0D140"),
        ("bialystok-dojlidy-kolonia", "bdot:1a244a0e-514d-4b5f-8c85-1bc23da8bd10"),
        ("bialystok-dojlidy-solniczki", "osm:way/1107530057"),
    ]
    for tid, bid in cases:
        bf = REGIONS / tid / "buildings.geojson"
        if not bf.exists():
            pytest.skip(f"missing {bf}")
        feats = json.loads(bf.read_text(encoding="utf-8"))["features"]
        match = [f for f in feats if f["properties"]["id"] == bid]
        assert len(match) == 1, f"{tid}: {bid} missing"
        assert shape(match[0]["geometry"]).area > 20.0


def test_majowa_and_tykocin_narrow_bdot_clears_buildings():
    """ul. Majowa (bialystok-dojlidy-kolonia, bw=3.0) and Tykocin w99623311 (bw=3.0) clear adjacent BDOT buildings."""
    cases = [
        ("bialystok-dojlidy-kolonia", 210367050, "bdot:1a244a0e-514d-4b5f-8c85-1bc23da8bd10"),
        ("tykocin", 99623311, "bdot:2C9A9AB4-8504-0F0D-E053-CA2BA8C04DCD"),
        ("tykocin", 99623311, "bdot:2C9A9AB3-8645-0F0D-E053-CA2BA8C04DCD"),
        ("tykocin", 99623311, "bdot:2C9A9AB4-5458-0F0D-E053-CA2BA8C04DCD"),
        ("tykocin", 1050747585, "bdot:2C9A9AB3-F566-0F0D-E053-CA2BA8C04DCD"),
    ]
    for tid, wid, bid in cases:
        rdir = REGIONS / tid
        blds = json.loads((rdir / "buildings.geojson").read_text(encoding="utf-8"))["features"]
        edges = json.loads((rdir / "roads.graph.json").read_text(encoding="utf-8"))["edges"]
        bg = shape(next(f["geometry"] for f in blds if f["properties"]["id"] == bid))
        es = [e for e in edges if e["osm_way"] == wid]
        e = min(es, key=lambda x: bg.distance(LineString(x["geometry"])))
        sec = N.edge_section(e)
        d94_w = sec.width + sec.lanes * S.GAMEPLAY_LANE_WIDEN_DEFAULT_M
        assert sec.width == pytest.approx(3.50, abs=1e-3), f"{tid} w{wid}"
        assert sec.lanes == 1, f"{tid} w{wid}: narrow carriageway is one lane (wada 1)"
        assert d94_w == pytest.approx(3.75, abs=1e-3), f"{tid} w{wid}"
        ov_pre = bg.intersection(LineString(e["geometry"]).buffer(sec.width * 0.5, cap_style="flat")).area
        ov_d94 = bg.intersection(LineString(e["geometry"]).buffer(d94_w * 0.5, cap_style="flat")).area
        assert ov_pre == pytest.approx(0.0, abs=1e-6), f"{tid} {bid} pre-D94 overlap {ov_pre}"
        assert ov_d94 == pytest.approx(0.0, abs=1e-6), f"{tid} {bid} D94 overlap {ov_d94}"
