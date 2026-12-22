"""Poprawki 4 wad reguły szerokości wąskich dróg L/D — werdykt helium-przeglad-szerokosci-s25: POPRAWIĆ.

Wada 1: dwa pasy przy 3,50–4,79 m -> poniżej 2 x BDOT_PER_LANE_MIN_M (4,80 m) dwukierunkowa L/D z domyślnymi
        pasami dostaje lanes=1 (PTB2022 §17 ust.3), nie dwa pasy 1,75–2,39 m.
Wada 2: anomalie BDOT10k bw < 2,50 m są odrzucane (width_rejected + reason „anomaly”), wraca standard klasy.
Wada 3: seam_taper zna szerokość już ZBUDOWANEGO sąsiada (generated/roads_qa.json: seam_ends, potem
        seam_tapers width_seam, potem chains) — przebudowa części kafli planuje przejście na szwie zamiast
        twardego uskoku 0,5–2,0 m.
Wada 4: każda zastosowana szerokość BDOT10k różna od standardu klasy ma wpis w provenance (2 ciche zmiany
        service 5,0 -> 4,8 m: bialystok-maczka w25856113, dw669-bacieczki w209326491).

Bez Unity i pełnego build_world; test deterministyczny na przebudowanych kaflach (test_world_roads) = UNVERIFIED.
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

import pytest

ROOT = Path(__file__).resolve().parents[2]
REGIONS = ROOT / "Data" / "Regions"
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))

from roads import network as N            # noqa: E402
from roads import pipeline as P           # noqa: E402
from roads import seam_taper as ST        # noqa: E402
from roads import standards as S          # noqa: E402

APPLIED_KEYS = ("bdot10k_applied", "bdot_floor_growth_m", "bdot_narrow_ld")


def _edge(hw: str, bw: float | None, lanes: int = 2, lanes_src: str = "default", oneway: str = "no") -> dict:
    attrs = {
        "highway": {"v": hw, "src": "osm", "conf": "high"},
        "oneway": {"v": oneway, "src": "default", "conf": "medium"},
        "lanes": {"v": lanes, "src": lanes_src, "conf": "low" if lanes_src == "default" else "high"},
    }
    if bw is not None:
        attrs["width"] = {"v": bw, "src": "bdot10k", "conf": "medium"}
    return {"id": "test:1", "attrs": attrs}


def _all_graph_edges():
    for d in sorted(p for p in REGIONS.iterdir() if p.is_dir()):
        p = d / "roads.graph.json"
        if p.is_file():
            yield d.name, json.loads(p.read_text(encoding="utf-8"))["edges"]


# ----------------------------------------------------------------------------------------------- wada 1
def test_wada1_no_two_lanes_below_480_m_anywhere():
    """Inwariant na wszystkich grafach: sekcja wielopasowa (lanes >= 2) nigdy nie ma szerokości < 2 x 2,40 m."""
    narrow_ld = 0
    for _tid, edges in _all_graph_edges():
        for e in edges:
            sec = N.edge_section(e)
            if sec.lanes >= 2:
                assert sec.width >= 2 * S.BDOT_PER_LANE_MIN_M - 1e-9, (e["id"], sec.width, sec.lanes)
            if "bdot_narrow_ld" in sec.provenance:
                narrow_ld += 1
                # wada 1: wąska jezdnia L/D to JEDEN pas współdzielony, szerokość >= 3,50 m (PTB2022 §17 ust.3)
                assert sec.lanes == 1 and sec.lanes_both_ways == 1
                assert sec.width >= S.SINGLE_LANE_MIN - 1e-9
                assert sec.lane_w == pytest.approx(sec.width, abs=1e-3)
    assert narrow_ld > 0


def test_wada1_boundary_480_m_stays_two_lanes():
    sec = N.edge_section(_edge("residential", 4.80))
    assert sec.lanes == 2 and sec.width == pytest.approx(5.00, abs=1e-3)   # 2 x 2,40 m = floor, +wzrost do 2,50
    sec = N.edge_section(_edge("residential", 4.79))
    assert sec.lanes == 1 and sec.width == pytest.approx(4.79, abs=1e-3)


# ----------------------------------------------------------------------------------------------- wada 2
def test_wada2_bdot_anomalies_below_250_m_rejected():
    """Żadna anomalia BDOT10k bw < 2,50 m nie może być przyjęta (zaciskana do 3,50 m) — wraca standard klasy."""
    anomalies = 0
    for _tid, edges in _all_graph_edges():
        for e in edges:
            w = e["attrs"].get("width") or {}
            if w.get("src") != "bdot10k" or w.get("v") is None or not 0 < float(w["v"]) < S.BDOT_WIDTH_MIN_M:
                continue
            anomalies += 1
            sec = N.edge_section(e)
            assert "width_rejected" in sec.provenance, (e["id"], sec.provenance)
            assert "anomaly" in sec.provenance["width_rejected"].get("reason", "")
            hw = (e["attrs"].get("highway") or {}).get("v")
            if sec.lanes >= 2:
                cls = S.road_class(hw)
                std, _diff = S.LANE_WIDTH[cls]
                edge = 0.0 if (e["attrs"].get("junction") or {}).get("v") in ("roundabout", "circular") \
                    else S.EDGE_STRIP[cls]
                assert sec.width == pytest.approx(sec.lanes * std + 2 * edge, abs=1e-3)
            else:
                assert sec.width == pytest.approx(4.5 if hw.endswith("_link") else S.SINGLE_LANE_DEFAULT, abs=1e-3)
    assert anomalies >= 24      # werdykt: 24 odcinki bw=2,0 m (same 33 kafle ofert; globalnie może być więcej)


# ----------------------------------------------------------------------------------------------- wada 4
def test_wada4_the_two_silent_service_changes_now_carry_provenance():
    """Dwie ciche zmiany z werdyktu (service, bw=4,8 m, 5,0 -> 4,8 m, puste provenance) mają teraz ślad."""
    cases = [("bialystok-maczka", 25856113), ("dw669-bacieczki", 209326491)]
    for tid, wid in cases:
        g = json.loads((REGIONS / tid / "roads.graph.json").read_text(encoding="utf-8"))
        e = next(e for e in g["edges"] if e.get("osm_way") == wid)
        assert (e["attrs"].get("width") or {}).get("v") == pytest.approx(4.8)
        sec = N.edge_section(e)
        assert sec.width == pytest.approx(4.80, abs=1e-3)
        assert "bdot10k_applied" in sec.provenance, (tid, wid, sec.provenance)
        assert sec.provenance["bdot10k_applied"]["bdot_width"] == pytest.approx(4.8)


def test_wada4_no_applied_bdot_width_different_from_class_standard_without_provenance():
    for tid, edges in _all_graph_edges():
        for e in edges:
            w = e["attrs"].get("width") or {}
            if w.get("src") != "bdot10k" or w.get("v") is None:
                continue
            sec = N.edge_section(e)
            if "width_ignored" in sec.provenance or "width_rejected" in sec.provenance:
                continue
            hw = (e["attrs"].get("highway") or {}).get("v")
            cls = S.road_class(hw)
            if sec.lanes >= 2 and abs(sec.lane_w - S.LANE_WIDTH[cls][0]) <= 1e-9:
                continue    # zastosowana szerokość == standard klasy: nic się nie zmieniło
            if sec.lanes == 1 and abs(sec.lane_w - (4.5 if hw.endswith("_link") else S.SINGLE_LANE_DEFAULT)) <= 1e-9:
                continue    # zastosowana szerokość == domyślna jednopasowa: nic się nie zmieniło
            assert any(k in sec.provenance for k in APPLIED_KEYS), (tid, e["id"], sec.provenance)


# ----------------------------------------------------------------------------------------------- wada 3
def _taper_for(tapers, way: int, neighbour: str, own_ends=None):
    """Taper of the seam end of OSM way `way` against `neighbour` (chain ids need not carry the way)."""
    chains = None
    if own_ends is not None:
        chains = {e.chain for e in own_ends if e.osm_way == way}
    for t in tapers:
        if t.neighbour != neighbour:
            continue
        if chains is None and f"w{way}" not in t.chain:
            continue
        if chains is not None and t.chain not in chains:
            continue
        return t
    return None


def test_wada3_real_seam_taper_towards_built_neighbour_dk65():
    """dk65-01 (przebudowywany, nowy kod: w310634012 service bw=3,5 -> 1 pas 3,75 m z D94) vs już zbudowany
    dk65-02 (roads_qa: łańcuch 5,5 m): plan_region ma zaplanować przejście do szerokości Z BUILDU (2,75 m hw),
    nie nominalnej liczonej nowym kodem (oba końce 1,875 m -> taper NONE = wada)."""
    from tools.worldgen.qa import seams as Q
    t = Q.load_tile("dk65-01")
    net = Q.build_plain(t)
    own = ST.ends(net)
    tp = _taper_for(ST.plan_region(net, "dk65-01", use_built=True), 310634012, "dk65-02", own)
    assert tp is not None, "brak przejścia na szwie dk65-01|dk65-02 dla w310634012"
    # testy lecą z GAMEPLAY_LANE_WIDEN_M = 0 (conftest): nowy kod daje 1 pas 3,50 m -> hw 1,75 m
    assert tp.hw_own == pytest.approx(1.75, abs=1e-3)
    assert tp.hw_other == pytest.approx(2.75, abs=1e-3)          # zbudowane 5,50 m (roads_qa dk65-02)
    assert tp.other_src.startswith("built:")
    rep = tp.report()
    assert rep["width_other"] == pytest.approx(5.50, abs=1e-3)
    assert rep["width_other_src"] == tp.other_src
    assert rep["step_m"] >= 1.0 - 1e-9                           # uskok 2,0 m na pełnej szerokości
    # stara ścieżka (bez znajomości zbudowanego sąsiada): oba końce liczone nowym kodem -> brak uskoku do spięcia
    tp_old = _taper_for(ST.plan_region(net, "dk65-01", use_built=False), 310634012, "dk65-02", own)
    assert tp_old is None or tp_old.hw_other == pytest.approx(tp_old.hw_own, abs=1e-9)


def test_wada3_verdict_example_seams_get_taper_against_built_neighbours():
    """4 pary szwów z werdyktu (uskoki 1,0-2,0 m): po poprawce każda dostaje taper do szerokości zbudowanego
    sąsiada, o kroku równym rzeczywistej różnicy szerokości."""
    from tools.worldgen.qa import seams as Q
    cases = [
        ("bialystok-industrial-c", "bialystok-sienkiewicza", 245360816),
        ("dw669-starosielce", "bialystok-starosielce-zachod", 37732650),
        ("dw669-paderewskiego", "bialystok-starosielce-klepacze", 37745825),
    ]
    for tid, nb, way in cases:
        t = Q.load_tile(tid)
        net = Q.build_plain(t)
        own = ST.ends(net)
        tp = _taper_for(ST.plan_region(net, tid, use_built=True), way, nb, own)
        assert tp is not None, f"{tid}|{nb} w{way}: brak tapera"
        assert tp.other_src.startswith("built:"), (tid, nb, way, tp.other_src)
        # uskok z werdyktu (0,5-2,0 m) jest teraz spięty przejściem, nie twardym skokiem
        assert 2 * abs(tp.hw_other - tp.hw_own) >= 0.5, (tid, nb, way, 2 * (tp.hw_other - tp.hw_own))
    # para bez rekordu zbudowanego sąsiada (s8-zambrow-01 nie ma łańcucha w179631893 w roads_qa):
    # dokumentowany fallback do nominalu bieżącego kodu — oba końce równe, brak uskoku do spięcia
    t = Q.load_tile("s8-12")
    net = Q.build_plain(t)
    own = ST.ends(net)
    tp = _taper_for(ST.plan_region(net, "s8-12", use_built=True), 179631893, "s8-zambrow-01", own)
    assert tp is None or tp.other_src == "nominal"


def test_wada3_built_ends_recorded_by_pipeline_and_preferred_over_chains(tmp_path):
    """pipeline.build_network zapisuje stats["seam_ends"] (zbudowane hw na każdym końcu szwu); przy planowaniu
    sąsiada summary.seam_ends ma pierwszeństwo przed fallbackiem chains."""
    import shutil
    import yaml
    from tools.worldgen.qa import seams as Q
    net, _graph, _ov, stats = P.build_network("dk65-01")
    ends = stats["seam_ends"]
    assert ends and any("w310634012" in r["chain"] for r in ends)
    for r in ends:
        assert {"chain", "end", "osm_way", "xy", "hw_m", "width_m", "lanes"} <= set(r)
        assert r["width_m"] == pytest.approx(2 * r["hw_m"], abs=1e-3)
    # hw zapisane po apply_widths = hw_seam tam, gdzie był taper
    tp = _taper_for(getattr(net, "seam_tapers", []), 310634012, "dk65-02")
    if tp is not None:
        rec = next(r for r in ends if "w310634012" in r["chain"])
        assert rec["hw_m"] == pytest.approx(tp.hw_seam, abs=1e-3)
    # sąsiad z seam_ends w roads_qa.json: pierwszeństwo nad chains (tu: 5,8 m zamiast 5,5 m)
    t1, t2 = Q.load_tile("dk65-01"), Q.load_tile("dk65-02")
    for t in (t1, t2):
        d = tmp_path / t.id
        d.mkdir()
        (d / "region.yaml").write_text(yaml.safe_dump(t.region), encoding="utf-8")
        (d / "roads.graph.json").write_text(json.dumps(t.graph), encoding="utf-8")
        (d / "overrides.yaml").write_text(yaml.safe_dump({"overrides": t.overrides}), encoding="utf-8")
    gen = tmp_path / "dk65-02" / "generated"
    gen.mkdir()
    (gen / "roads_qa.json").write_text(json.dumps({
        "summary": {"seam_ends": [{"chain": "c:w310634012:3160890844-2268776064", "end": "b",
                                   "osm_way": 310634012, "hw_m": 2.90, "width_m": 5.80, "lanes": 2}],
                    "seam_tapers": []},
        "chains": [{"id": "c:w310634012:3160890844-2268776064", "width_m": [5.5]}],
    }), encoding="utf-8")
    net1 = Q.build_plain(t1)
    tp = _taper_for(ST.plan_region(net1, "dk65-01", tmp_path, use_built=True), 310634012, "dk65-02")
    assert tp is not None
    assert tp.hw_other == pytest.approx(2.90, abs=1e-3)
    assert tp.other_src == "built:seam_ends"
    # use_built=False wyłącza znajomość zbudowanego sąsiada (cała fala przebudowywana bieżącym kodem)
    tp_nb = _taper_for(ST.plan_region(net1, "dk65-01", tmp_path, use_built=False), 310634012, "dk65-02")
    assert tp_nb is None or tp_nb.other_src == "nominal"


def test_wada3_built_hw_from_qa_fallbacks(tmp_path):
    d = tmp_path / "r"
    (d / "generated").mkdir(parents=True)
    assert ST.built_hw_from_qa(d) == {}                      # brak pliku = nigdy nie zbudowany
    (d / "generated" / "roads_qa.json").write_text(json.dumps({"summary": {}, "chains": []}), encoding="utf-8")
    assert ST.built_hw_from_qa(d) == {}
    (d / "generated" / "roads_qa.json").write_text(json.dumps({
        "summary": {"seam_tapers": [{"chain": "c:w111:1-2", "end": "a", "width_seam": 6.0}]},
        "chains": []}), encoding="utf-8")
    assert ST.built_hw_from_qa(d) == {111: [(None, 3.0, "built:seam_tapers")]}
    (d / "generated" / "roads_qa.json").write_text(json.dumps({
        "summary": {}, "chains": [{"id": "c:w222:3-4", "width_m": [5.5, 5.5]},
                                   {"id": "c:w333:5-6", "width_m": [5.0, 6.0]}]}), encoding="utf-8")
    assert ST.built_hw_from_qa(d) == {222: [(None, 2.75, "built:chains")]}   # tylko pojedyncza szerokość łańcucha
