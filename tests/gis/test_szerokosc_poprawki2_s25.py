"""Poprawki drugiego przeglądu helium-przeglad-szerokosci2-s25 (gałąź mistral-szerokosc-poprawki2-s25).

1. markings.py — droga o JEDNYM WSPÓLNYM PASIE (lanes=1, lanes:both_ways=1, bdot_narrow_ld): lane_layout()
   zwracało lat_c=-hw (krawędź jezdni), więc na ramieniu skrzyżowania z end="b" P-13 znikało (pętla while
   wykonywała się 0 razy), a P-12/P-14 dostawały odwrócone lo>hi (backface culling). Teraz linie poprzeczne
   obejmują całą jezdnię, lane_layout daje środek jezdni, a strip_cross odrzuca paski odwrócone.
2. seam_taper.py — przy --built-seams sąsiad z hw_src="built:*" dostaje hw_seam = x.hw (cała S-krzywa po stronie
   przebudowywanego kafla; średnia zostawiała połowę uskoku 0,875–1,125 m na szwie). Uszkodzony JSON w
   roads_qa.json nie crashuje (fallback {} + warning); plik z niepasującym summary.seam_ends_input_hash jest
   przy verify=True odrzucany; wieloznaczne łańcuchy jednej osm_way bez xy nie biorą już ślepo recs[0].
3. qa/seams.py — wiersz "pasy × szer. pasa [m]" dostaje PRZEJŚCIE tylko przy faktycznym taperze szerokości
   (width_seam != width_own) i zmianie pasów 2<->1 — nie przy samym axis_offset_m ani przy 4->1.

Uruchomienie: wgpy -m pytest -q tests/gis/test_szerokosc_poprawki2_s25.py
"""
from __future__ import annotations

import json
import sys
from pathlib import Path
from types import SimpleNamespace

import numpy as np
import pytest

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT))
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))

from roadgraph import edge_attrs                      # noqa: E402
from roads import network as N                       # noqa: E402
from roads import seam_taper as ST                   # noqa: E402
from roads.markings import lane_layout               # noqa: E402
from tools.worldgen.qa import seams as Q            # noqa: E402
from test_narrow_ld_poprawki_s25 import _taper_for  # noqa: E402


# ----------------------------------------------------------------------------------------------- 1. markings.py
def _shared_section():
    tags = {"highway": "residential", "lanes": "1", "lanes:both_ways": "1", "oneway": "no"}
    attrs = edge_attrs(tags, 100)
    attrs["lanes:both_ways"] = {"v": "1", "src": "osm", "conf": "high"}   # roadgraph jeszcze nie niesie tego klucza
    return N.edge_section({"id": "w42:1-2", "attrs": attrs})


def test_lane_layout_shared_lane_centre_is_carriageway_middle():
    """Jeden pas współdzielony: 'linia środkowa' to środek jezdni (0.0), nie krawędź (-hw)."""
    sec = _shared_section()
    assert sec.lanes == 1 and sec.lanes_both_ways == 1 and not sec.oneway
    lat_c, bounds, centres = lane_layout(sec, sec.width / 2, 1)
    assert lat_c == 0.0
    assert bounds == [] and centres == {"fwd": [], "bwd": []}
    sec2 = SimpleNamespace(lane_w=4.0, edge_strip=0.0, oneway=False, lanes_fwd=0, lanes_bwd=0,
                           lanes=1, lanes_both_ways=1, width=4.0)
    assert lane_layout(sec2, 2.0, 1)[0] == 0.0
    # zwykła droga dwukierunkowa bez zmian (regresja test_lane_layout_two_way)
    sec3 = SimpleNamespace(lane_w=3.5, edge_strip=0.0, oneway=False, lanes_fwd=1, lanes_bwd=1,
                           lanes=2, width=7.0)
    assert lane_layout(sec3, 3.5, 1)[0] == 0.0


def _markings_for(region_id):
    from roads.junctions import build_junctions
    from roads.markings import build_markings
    from roads.meshing import MeshBuf
    from roads import pipeline as P
    t = Q.load_tile(region_id)
    net = Q.build_plain(t)
    net.seam_tapers = []
    ctx = t.ctx if isinstance(t.ctx, list) else (t.ctx or {})
    pts, _foot = P.ctx_local(ctx, t.origin) if ctx else ([], [])
    juncs = build_junctions(net, pts)
    for c in net.chains:
        c.z = np.zeros(len(c.line.s))
        c.e = np.zeros(len(c.line.s))
    buf = MeshBuf()
    rep: dict = {}
    build_markings(buf, net, juncs, pts, rep)
    return net, buf


def _chain_s_lat(c, V):
    """(station, lateral) of every vertex in the chain frame; project() returns both."""
    sl = [c.line.project(v[:2]) for v in V]
    return np.array([x[0] for x in sl]), np.array([x[1] for x in sl])


def _transverse_parts(net, buf):
    """P-12/P-13/P-14 parts on chains whose section is bdot_narrow_ld (one shared lane)."""
    by_id = {c.id: c for c in net.chains}
    narrow = set()
    for c in net.chains:
        for i in set(int(x) for x in c.sec_idx):
            if "bdot_narrow_ld" in (net.sec_list[i].provenance or {}):
                narrow.add(c.id)
    out = []
    for p in buf.parts:
        if p.layer != "markings" or "@" not in p.src:
            continue
        kind, cid = p.src.split("@", 1)
        if kind in ("P-12", "P-13", "P-14") and cid in narrow:
            out.append((kind, by_id[cid], p))
    return out


def test_junction_transverse_lines_on_shared_lane_arms_are_not_inverted():
    """bialystok-maczka (przypadki z przeglądu: c:w240542865 P-13, c:w227029032 / c:w25856162 / c:w309210957 P-12):
    każdy P-12/P-13/P-14 na ramieniu z jednym pasem współdzielonym ma dodatnią orientację w ramce (s, lat)
    i niezerową szerokość — przed poprawką P-13 znikało, a P-12 miało odwróconą normalną (lo>hi)."""
    net, buf = _markings_for("bialystok-maczka")
    parts = _transverse_parts(net, buf)
    assert parts, "brak linii poprzecznych na łańcuchach bdot_narrow_ld w bialystok-maczka"
    for kind, c, p in parts:
        s, lat = _chain_s_lat(c, p.V)
        for i, j, k in p.T:
            cross = (s[j] - s[i]) * (lat[k] - lat[i]) - (lat[j] - lat[i]) * (s[k] - s[i])
            assert cross > 0, f"odwrócona normalna: {p.src} (trójkąt {i},{j},{k})"
        assert lat.max() - lat.min() > 0.05, f"zdegenerowany pasek: {p.src}"
    p13 = [p for kind, _c, p in parts if kind == "P-13" and p.src.startswith("P-13@c:w240542865")]
    assert p13, "P-13 zniknęło na ramieniu c:w240542865 (helium-przeglad-szerokosci2-s25)"


# ----------------------------------------------------------------------------------------------- 2. seam_taper.py
def _end(chain, end, way, xy, hw, hw_src="nominal"):
    return ST.End(chain=chain, end=end, osm_way=way, xy=xy, left=(0.0, 1.0), hw=hw, length=200.0,
                  shoulder={}, blendable=True, hw_src=hw_src)


def test_plan_pair_built_neighbour_gets_full_taper_to_built_width():
    """--built-seams: sąsiad z hw_src="built:*" — S-krzywa musi dojechać do x.hw na samym szwie (stary GLB się
    nie rusza); średnia zostawiałaby połowę uskoku. Sąsiad nominalny (pełna fala): nadal symetryczna średnia."""
    e = _end("c:w310634012:1-2", 0, 310634012, (100.0, 50.0), 1.75)
    x_built = _end("c:w310634012:3-4", -1, 310634012, (100.0, 50.0), 2.75, hw_src="built:chains")
    tp = ST.plan_pair(e, x_built, "dk65-02")
    assert tp is not None and tp.other_src == "built:chains"
    assert tp.hw_seam == pytest.approx(2.75, abs=1e-9)          # było 2,25 (średnia) -> uskok 0,5 m na szerokości
    assert tp.hw_other == pytest.approx(2.75)
    x_nom = _end("c:w310634012:3-4", -1, 310634012, (100.0, 50.0), 2.75)
    tp2 = ST.plan_pair(e, x_nom, "dk65-02")
    assert tp2 is not None and tp2.hw_seam == pytest.approx(0.5 * (1.75 + 2.75), abs=1e-9)


def test_real_seam_dk65_built_seam_end_reaches_the_built_width():
    """dk65-01 | dk65-02, w310634012 (przypadek z przeglądu: zostawało 0,875 m uskoku): hw_seam == hw_other."""
    t = Q.load_tile("dk65-01")
    net = Q.build_plain(t)
    own = ST.ends(net)
    tp = _taper_for(ST.plan_region(net, "dk65-01", use_built=True), 310634012, "dk65-02", own)
    assert tp is not None and tp.other_src.startswith("built:")
    assert tp.hw_seam == pytest.approx(tp.hw_other, abs=1e-9), (tp.hw_seam, tp.hw_other)
    assert 2 * abs(tp.hw_other - tp.hw_own) >= 0.5


def test_built_hw_from_qa_corrupt_json_falls_back_to_empty(tmp_path):
    d = tmp_path / "r"
    (d / "generated").mkdir(parents=True)
    (d / "generated" / "roads_qa.json").write_text("{corrupt", encoding="utf-8")
    with pytest.warns(UserWarning):
        assert ST.built_hw_from_qa(d) == {}
    with pytest.warns(UserWarning):
        assert ST.built_hw_from_qa(d, verify=True) == {}


def test_built_hw_from_qa_stale_input_hash_rejected_only_with_verify(tmp_path):
    d = tmp_path / "r"
    (d / "generated").mkdir(parents=True)
    (d / "roads.graph.json").write_text('{"edges": []}', encoding="utf-8")
    (d / "overrides.yaml").write_text("overrides: []", encoding="utf-8")
    qa = {"summary": {"seam_ends": [{"chain": "c:w7:1-2", "end": "a", "osm_way": 7, "xy": [1.0, 2.0],
                                     "hw_m": 2.75, "width_m": 5.5, "lanes": 2}],
                       "seam_ends_input_hash": ST.seam_inputs_hash(d)},
          "chains": []}
    (d / "generated" / "roads_qa.json").write_text(json.dumps(qa), encoding="utf-8")
    assert ST.built_hw_from_qa(d, verify=True) == {7: [((1.0, 2.0), 2.75, "built:seam_ends")]}
    # zmiana danych wejściowych po zapisaniu roads_qa.json -> hash nieaktualny -> odrzucenie z warningiem
    (d / "overrides.yaml").write_text("overrides:\n- id: x\n  target: {osm_way: [7]}\n  set: {lanes: 1}\n", encoding="utf-8")
    with pytest.warns(UserWarning, match="stale"):
        assert ST.built_hw_from_qa(d, verify=True) == {}
    # stary interfejs (verify=False, np. bezpośrednie wywołania testowe) czyta plik jak dotąd
    assert ST.built_hw_from_qa(d) == {7: [((1.0, 2.0), 2.75, "built:seam_ends")]}


def test_apply_built_hw_ambiguous_same_way_without_xy_keeps_nominal():
    """Jedna osm_way, kilka łańcuchów o różnych zbudowanych szerokościach i brak xy: nie wybieramy recs[0]."""
    e = _end("c:w999:1-2", 0, 999, (100.0, 50.0), 1.75)
    built = {999: [(None, 2.75, "built:chains"), (None, 1.75, "built:seam_tapers")]}
    out = ST._apply_built_hw([e], built)
    assert out[0].hw == pytest.approx(1.75) and out[0].hw_src == "nominal"
    built_same = {999: [(None, 2.75, "built:chains"), (None, 2.75, "built:seam_tapers")]}
    out = ST._apply_built_hw([e], built_same)
    assert out[0].hw == pytest.approx(2.75) and out[0].hw_src == "built:chains"
    built_xy = {999: [((200.0, 50.0), 3.0, "built:seam_ends"), ((100.0, 50.0), 2.75, "built:seam_ends")]}
    out = ST._apply_built_hw([e], built_xy)
    assert out[0].hw == pytest.approx(2.75)          # najbliższy xy w promieniu 5 m


# ----------------------------------------------------------------------------------------------- 3. qa/seams.py
def _crossing(taper=None):
    return SimpleNamespace(geo={"taper": taper} if taper else {})


def test_lane_row_przejscie_only_for_real_width_taper_and_2_1():
    from tools.worldgen.qa.seams import _width_taper_lane_2_1
    tp_width = {"width_own": 5.5, "width_seam": 4.875, "width_other": 4.25, "step_m": 0.75}
    tp_axis = {"width_own": 5.5, "width_seam": 5.5, "width_other": 5.5, "axis_offset_m": 0.25, "step_m": 0.25}
    assert _width_taper_lane_2_1(_crossing(tp_width), "2 × 2,75", _crossing(), "1 × 4,00")
    assert not _width_taper_lane_2_1(_crossing(tp_axis), "2 × 2,75", _crossing(), "1 × 4,00")   # sam offset osi
    assert not _width_taper_lane_2_1(_crossing(tp_width), "4 × 1,38", _crossing(), "1 × 4,00")   # 4->1 to nie przejście
    assert not _width_taper_lane_2_1(_crossing(tp_width), "2 × 2,75", _crossing(), "2 × 2,75")   # bez zmiany pasów
    assert not _width_taper_lane_2_1(_crossing(), "2 × 2,75", _crossing(), "1 × 4,00")             # brak tapera


def test_real_seam_kleeberga_maczka_lane_2_to_1_stays_przejscie():
    """bialystok-kleeberga | bialystok-maczka, w272531949: realny taper szerokości 5,5 -> 4,25 m ze zmianą
    pasów 2 -> 1 — wiersz pasów zostaje PRZEJŚCIE (ADR 0275, PTB2022 §17 ust.3) także po zawężeniu warunku."""
    tiles = [Q.load_tile("bialystok-kleeberga"), Q.load_tile("bialystok-maczka")]
    for t in tiles:
        t.roads_qa = None
    rep = Q.run(loaded=tiles, base=None, trims=False)
    hit = None
    for s in rep["seams"]:
        for rd in s["roads"]:
            if rd["osm_way"] != 272531949:
                continue
            row = next(r for r in rd["rows"] if r["param"] == "pasy × szer. pasa [m]")
            hit = (rd, row)
    assert hit is not None, "brak wiersza pasów dla w272531949 na szwie kleeberga|maczka"
    _rd, row = hit
    assert row["status"] == "PRZEJŚCIE", row
    assert row["left"] != row["right"]


def test_legacy_widths_match_chain_and_cut(tmp_path):
    (tmp_path / "generated").mkdir()
    path = tmp_path / "generated" / "roads_qa.json"
    a = _end("c:w999:1-2", 0, 999, (100., 50.), 1.75)
    b = _end("c:w999:3-4", -1, 999, (200., 50.), 1.75)
    qa = {"chains": [{"id": a.chain, "width_m": [5.]}, {"id": b.chain, "width_m": [6.]}]}
    path.write_text(json.dumps(qa))
    assert ST._apply_built_hw([a], ST.built_hw_from_qa(tmp_path)) == [a]
    qa["summary"] = {"seam_tapers": [{"chain": a.chain, "end": "b", "width_seam": 7.},
                                     {"chain": b.chain, "end": "b", "width_seam": 8.}]}
    path.write_text(json.dumps(qa))
    widths = ST.built_hw_from_qa(tmp_path, verify=True, ends=[a, b])
    assert [e.hw for e in ST._apply_built_hw([a, b], widths)] == [2.5, 4.]
    path.write_text('{"summary":{"seam_ends":[{}]}}')
    with pytest.warns(UserWarning, match="invalid"):
        assert ST.built_hw_from_qa(tmp_path, verify=True, ends=[a]) == {}
