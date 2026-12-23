"""mistral-znaki-poprawki-s25: testy blokerów B1-B4 z artifacts/helium-przeglad-znaki-s25/WYNIKI.md.

Każdy bloker ma test na prawdziwych danych (PBF, cache extract, Regiony z git) lub na danych
syntetycznych wiernych węzłom z OSM (id węzłów prawdziwe). Bez Unity, bez build_world, bez zapisu
do Data/raw/derived (test B1 parsuje PBF tylko w pamięci przez osm_extract._parse).

  B1  osm_extract: `vals is None` = obecność klucza -> 0 śmieciowych punktów (było 12 202 w v2).
  B2  PARSE_VERSION = 3 + złączone klucze codex/hgv (cache v3 nie koliduje z żadnym v2).
  B3  signs_route.osm_signs: zwrot w stronę skrzyżowania bez direction, wybór łańcucha najniższej
      rangi, dedup A-7/B-20 koło już postawionych tabliczek, B-5 razem z A-7 na jednym węźle.
  B4  roadgraph: węzeł restrykcyjny = cięcie grafu (tag tylko za znakiem); w617517004 (trunk_link,
      bialystok-maczka) nie leży na trasie żadnej oferty i F_HGV_DESTINATION nie rozłącza kafla.
"""

from __future__ import annotations

import json
import math
from pathlib import Path

import numpy as np
import pytest

from conftest import REPO

ORIGIN = (777995.0, 596223.0)
PBF = REPO / "Data" / "raw" / "osm" / "podlaskie-261108.osm.pbf"
DERIVED = REPO / "Data" / "raw" / "derived"
BROKEN_V2 = DERIVED / "bialystok_layers_0ff26cd42f175a57_62a5b0bd_08db630d_v2.pkl"


def _raw_available() -> bool:
    return PBF.exists()


# --------------------------------------------------------------------------------------------- B1
def test_b1_punkty_hgv_tylko_gdy_klucz_obecny_prawdziwy_pbf():
    """Prawdziwy PBF podlaskie-261108.osm.pbf, poprawiony kod (parse tylko w pamięci): 0 punktów
    `maxgvweightrating:hgv=None`; liczba punktów i innych warstw jak zmierzone (roads/buildings/landuse
    bez zmian vs wadliwy v2)."""
    if not _raw_available():
        pytest.skip("Data/raw/osm PBF not present")
    import osm_extract
    raw = osm_extract._parse(PBF)
    pts = raw["points"]
    junk = [p for p in pts if p["kind"] == "maxgvweightrating:hgv=None"]
    assert junk == []
    hgv_no = [p for p in pts if p["kind"] == "hgv=no"]
    assert len(hgv_no) == 90                      # zmierzone 2026-12-22 (helium: 90 prawdziwych hgv=no)
    assert len(pts) == 14812                      # v1 miało 14 477; +335 = hgv + traffic_sign codexa
    assert len(raw["roads"]) == 98816
    assert len(raw["buildings"]) == 296762
    assert len(raw["landuse"]) == 2932


def test_b1_wadliwy_cache_v2_mial_12202_smieciowych_punktow():
    """Dowód usterki na prawdziwych danych: wadliwy cache v2 (zbudowany przez starą gałąź z PBF)
    zawiera 12 202 punkty `maxgvweightrating:hgv=None` i 26 769 punktów razem (v1: 14 477)."""
    if not BROKEN_V2.exists():
        pytest.skip("broken v2 cache not present")
    import pickle
    raw = pickle.loads(BROKEN_V2.read_bytes())
    pts = raw["points"]
    junk = [p for p in pts if p["kind"] == "maxgvweightrating:hgv=None"]
    assert len(pts) == 26769
    assert len(junk) == 12202


# --------------------------------------------------------------------------------------------- B2
def test_b2_parse_version_3_i_zlaczone_klucze():
    import inspect
    import osm_extract
    assert osm_extract.PARSE_VERSION == 3
    # klucze obu stron konfliktu: codex (traffic_sign w KeyFilter i polach punktu) + hgv (oferty)
    src = inspect.getsource(osm_extract._parse)
    assert '"traffic_sign"' in src and '"hgv"' in src and '"maxgvweightrating:hgv"' in src
    assert osm_extract.POINT_KEYS["hgv"] == {"no", "destination", "delivery"}
    assert osm_extract.POINT_KEYS["maxgvweightrating:hgv"] is None
    # nazwa cache v3 nie koliduje ani z v2 codexa, ani z wadliwym v2 mistrala
    import hashlib
    tags_key = hashlib.sha1(repr((osm_extract.ROAD_TAGS, osm_extract.BUILDING_TAGS)).encode()).hexdigest()[:8]
    bbox_key = hashlib.sha1(repr(tuple(osm_extract.BBOX_WGS84)).encode()).hexdigest()[:8]
    name = f"bialystok_layers_0ff26cd42f175a57_{tags_key}_{bbox_key}_v{osm_extract.PARSE_VERSION}.pkl"
    assert name.endswith("_v3.pkl")
    if DERIVED.exists():
        v2 = [p.name for p in DERIVED.glob("*_v2.pkl")]
        assert name not in v2
        assert v2, "expected the colliding v2 caches to be present for this guard"


# --------------------------------------------------------------------------------------------- B3 (syntetyczne, prawdziwe id węzłów)
def _t_net(main="residential", minor="residential"):
    from roads import network
    ox, oy = ORIGIN
    nodes = [{"id": "n0", "x": ox, "y": oy}, {"id": "n1", "x": ox - 120.0, "y": oy},
             {"id": "n2", "x": ox + 120.0, "y": oy}, {"id": "n3", "x": ox, "y": oy - 120.0}]

    def edge(eid, a, b, pts, hw):
        return {"id": eid, "from": a, "to": b, "geometry": [[ox + px, oy + py] for px, py in pts],
                "attrs": {"highway": {"v": hw}, "oneway": {"v": "no"}, "lanes": {"v": 2}}}

    edges = [edge("e1", "n0", "n1", [(0, 0), (-120, 0)], main),
             edge("e2", "n0", "n2", [(0, 0), (120, 0)], main),
             edge("e3", "n0", "n3", [(0, 0), (0, -120)], minor)]
    net = network.load({"nodes": nodes, "edges": edges}, ORIGIN)
    for c in net.chains:
        c.z, c.e = np.zeros(len(c.line.s)), np.zeros(len(c.line.s))
    return net


def _run_signs(net, ctx, osm_nodes):
    from roads import network
    from roads.junctions import build_junctions
    from streetscape import furniture as FU
    from streetscape import signs_route as SR
    network.assign_sides(net, [], built_up=True)
    juncs = build_junctions(net, ctx)
    network.assign_sides(net, [], built_up=True, trims=True)
    pl = FU.Placer(lambda e, n: np.zeros(np.shape(e)))
    frep, codes = {}, set()
    FU.junction_signs(pl, net, juncs, ctx, frep, codes)
    src = {"osm": {"nodes": osm_nodes, "areas": []}, "bdot10k": {}}
    rep = {}
    SR.osm_signs(pl, net, src, np.array(ORIGIN), juncs, rep, codes)
    return frep, rep, pl, codes


def _osm_node(i, e, n, tags):
    return {"osm_node": i, "tags": tags, "geometry": {"type": "Point", "coordinates": [ORIGIN[0] + e, ORIGIN[1] + n]}}


def _face(it):
    yaw = it["yaw"]
    return np.array([-math.sin(yaw), math.cos(yaw)])


def test_b3_give_way_bez_direction_patrzy_na_nadjezdzajacych_z_junction():
    """Węzeł give_way BEZ direction 12 m przed skrzyżowaniem (jak n4149888860): znak A-7 musi stać
    na poboczu od strony ruchu i patrzeć NA NADJEŻDŻAJĄCYCH, czyli OD skrzyżowania (stary kod z `lat`
    dawał losowy zwrot — 61,5% takich znaków stało tyłem, helium B3)."""
    net = _t_net()
    ctx = [{"kind": "highway=give_way", "e": 0.0, "n": -12.0, "osm_node": 4149888860}]
    node = _osm_node(4149888860, 0.0, -12.0, {"highway": "give_way"})
    frep, rep, pl, codes = _run_signs(net, ctx, [node])
    a7 = [it for it in pl.items if it["p"] == "plate_A-7"]
    assert len(a7) == 1
    # skrzyżowanie jest w (0,0), węzeł w (0,-12): lico znaku musi mieć składową -N (na południe, od skrzyżowania)
    f = _face(a7[0])
    assert f[1] < 0, f"A-7 faces the junction instead of approaching traffic: face={f}"


def test_b3_give_way_przy_mieszanej_randze_laduje_na_drodze_nizszej():
    """Skrzyżowanie primary/residential, węzeł give_way na osi drogi podrzędnej 10 m od skrzyżowania
    (bliżej krawędzi primary niż osi residential): znak musi trafić na łańcuch residential (najniższa
    ranga), nie na primary (helium B3: 16/73 takich znaków było na wyższej randze). Współrzędne itemów
    są LOKALNE (origin kafla odjęty)."""
    net = _t_net(main="primary", minor="residential")
    ctx = []                                        # junctions nie widzi węzła: samo osm_signs
    node = _osm_node(6539681233, 0.0, -10.0, {"highway": "give_way"})
    frep, rep, pl, codes = _run_signs(net, ctx, [node])
    a7 = [it for it in pl.items if it["p"] == "plate_A-7"]
    assert len(a7) == 1
    # na residential (pionowa, x≈0): |e| małe i n mocno ujemne; na primary (pozioma, y≈0) było by |n| ≈ pobocze
    assert abs(a7[0]["e"]) < 6.0, f"A-7 not on the minor road axis: e={a7[0]['e']}"
    assert a7[0]["n"] < -6.0, f"A-7 mapped onto the major road: n={a7[0]['n']}"


def test_b3_duplikat_a7_kolo_juz_postawionej_tabliczki_jest_pominiety():
    """Drugi A-7 w promieniu 25 m od już postawionej tabliczki A-7 nie jest stawiany (helium B3:
    duplikaty przed rondami 9,4 m / 12,2 m, poza testem 25 m od centrum skrzyżowania)."""
    net = _t_net()
    ctx = []                                        # junctions nie widzi węzła: samo osm_signs
    node = _osm_node(6140957160, 0.0, -12.0, {"highway": "give_way"})
    from roads import network
    from roads.junctions import build_junctions
    from streetscape import furniture as FU
    from streetscape import signs_route as SR
    network.assign_sides(net, [], built_up=True)
    juncs = build_junctions(net, ctx)
    network.assign_sides(net, [], built_up=True, trims=True)
    pl = FU.Placer(lambda e, n: np.zeros(np.shape(e)))
    # już postawiona tabliczka A-7 9,4 m od miejsca, gdzie stanie nowy znak (jak rule:roundabout),
    # skierowana w stronę nadjeżdżających (-N, yaw=pi); współrzędne LOKALNE
    pl.add("plate_A-7", np.array([3.9 - 9.4, -14.2]), math.pi, src="rule:roundabout:j:n5341304765")
    frep, codes = {}, set()
    FU.junction_signs(pl, net, juncs, ctx, frep, codes)
    src = {"osm": {"nodes": [node], "areas": []}, "bdot10k": {}}
    rep = {}
    SR.osm_signs(pl, net, src, np.array(ORIGIN), juncs, rep, codes)
    assert rep["osm_signs"]["dup_skipped"] == 1
    assert rep["osm_signs"]["placed"] == {}
    assert sum(1 for it in pl.items if it["p"] == "plate_A-7") == 1   # tylko ta już stała


def test_b3_give_way_i_hgv_no_na_jednym_wezle_stawia_a7_i_b5():
    """Węzeł z highway=give_way + hgv=no (jak n3145426323): stary kod (`if not plates`) cicho gubił B-5;
    teraz oba znaki lądują na jednym słupku (helium B4.3)."""
    net = _t_net()
    ctx = [{"kind": "highway=give_way", "e": 0.0, "n": -12.0, "osm_node": 3145426323}]
    node = _osm_node(3145426323, 0.0, -12.0,
                     {"highway": "give_way", "hgv": "no", "direction": "forward;backward"})
    frep, rep, pl, codes = _run_signs(net, ctx, [node])
    assert rep["osm_signs"]["give_way_stop"] == 1
    assert rep["osm_signs"]["hgv_no"] == 1
    assert rep["osm_signs"]["placed"] == {"A-7": 1, "B-5": 1}
    assert {it["p"] for it in pl.items} >= {"plate_A-7", "plate_B-5"}


def test_b3_direction_forward_backward_traktowany_jako_forward():
    """direction='forward;backward' nie może wpadać w gałąź `lat` (losowy zwrot): traktowany jako
    forward — ten sam yaw co przy direction=forward."""
    ctx = []                                        # junctions nie widzi węzła: samo osm_signs
    _, rep_fb, pl_fb, _ = _run_signs(_t_net(), ctx, [_osm_node(3012497763, 0.0, -12.0,
                                                               {"highway": "stop", "direction": "forward;backward"})])
    _, rep_f, pl_f, _ = _run_signs(_t_net(), ctx, [_osm_node(3012497763, 0.0, -12.0,
                                                            {"highway": "stop", "direction": "forward"})])
    b20_fb = next(it for it in pl_fb.items if it["p"] == "plate_B-20")
    b20_f = next(it for it in pl_f.items if it["p"] == "plate_B-20")
    assert b20_fb["yaw"] == b20_f["yaw"]
    assert rep_fb["osm_signs"]["placed"] == {"B-20": 1} == rep_f["osm_signs"]["placed"]


# --------------------------------------------------------------------------------------------- B3 (prawdziwy kafel)
def test_b3_prawdziwy_kafel_dw669_starosielce_duplikaty_przy_rondach_pominiete():
    """Prawdziwe dane kafla dw669-starosielce (roads.graph.json + generated/streetscape_sources.json +
    osm_context.json, read-only): węzły n6140957160 / n6140957161 (A-7 9,4 m / 12,2 m od rule:roundabout)
    NIE dostają drugiego znaku — dup_skipped je łapie."""
    import sys
    sys.path.insert(0, str(REPO / "tools" / "worldgen"))
    from roads import pipeline, network as Nw, junctions as J
    from streetscape import furniture as FU
    from streetscape import signs_route as SR
    rid = "dw669-starosielce"
    region = pipeline.load_region(rid)
    origin = np.array([region["origin"]["x"], region["origin"]["y"]], float)
    rdir = pipeline.REGIONS / rid
    ctx = json.loads((rdir / "generated" / "osm_context.json").read_text(encoding="utf-8"))
    src = json.loads((rdir / "generated" / "streetscape_sources.json").read_text(encoding="utf-8"))
    net, graph, overrides, stats = pipeline.build_network(rid, seam_taper=False)
    pts, foot = pipeline.ctx_local(ctx, tuple(origin))
    Nw.assign_sides(net, foot, built_up=True)
    juncs = J.build_junctions(net, pts)
    Nw.assign_sides(net, foot, built_up=True, trims=True)
    pl = FU.Placer(lambda e, n: np.zeros(np.shape(e)))
    frep, codes = {}, set()
    FU.junction_signs(pl, net, juncs, pts, frep, codes)
    rep = {}
    SR.osm_signs(pl, net, src, origin, juncs, rep, codes)
    osm = rep["osm_signs"]
    assert osm["dup_skipped"] >= 2
    placed_srcs = {it.get("src", "") for it in pl.items}
    assert "osm:node/6140957160" not in placed_srcs
    assert "osm:node/6140957161" not in placed_srcs
    assert osm["placed"].get("A-7", 0) >= 1          # pozostałe A-7 z OSM nadal stawiane


# --------------------------------------------------------------------------------------------- B4 (prawdziwy kafel + oferty)
def test_b4_trunk_link_w617517004_nie_blokuje_ofert_maczka():
    """Prawdziwy graf bialystok-maczka + prawdziwe oferty (cargo_trips.authored.json): przejazd
    tranzytowy przez kafel (join industrial-c->maczka -> join maczka->kleeberga ofert jezewo-materialy /
    jezewo-powrot) NIE używa w617517004, a po usunięciu tej krawędzi (post-fix F_HGV_DESTINATION blokuje
    tranzyt) ścieżka nadal istnieje i ma tę samą długość; żadna para węzłów brzegowych nie traci
    połączenia (helium B4.1)."""
    import networkx as nx
    import roadgraph
    g = json.loads((REPO / "Data" / "Regions" / "bialystok-maczka" / "roads.graph.json").read_text(encoding="utf-8"))
    trips = json.loads((REPO / "game/Assets/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json")
                       .read_text(encoding="utf-8"))
    joins = {}
    for t in trips["trips"]:
        if t.get("surveyAccepted"):
            for j in t.get("joins", []):
                if j["from"] == "bialystok-maczka" or j["to"] == "bialystok-maczka":
                    joins[(j["from"], j["to"])] = (j["x"], j["y"])
    assert ("bialystok-industrial-c", "bialystok-maczka") in joins
    assert ("bialystok-maczka", "bialystok-kleeberga") in joins
    A = joins[("bialystok-industrial-c", "bialystok-maczka")]
    B = joins[("bialystok-maczka", "bialystok-kleeberga")]

    dg = roadgraph.to_digraph(g)

    def nearest(xy):
        return min(g["nodes"], key=lambda n: math.hypot(n["x"] - xy[0], n["y"] - xy[1]))["id"]

    def shortest(digraph, s, t):
        p = nx.shortest_path(digraph, s, t, weight="length")
        return p, sum(digraph[u][v]["length"] for u, v in zip(p, p[1:]))

    a, b = nearest(A), nearest(B)
    p1, L1 = shortest(dg, a, b)
    assert not any(dg[u][v]["id"].startswith("w617517004:") for u, v in zip(p1, p1[1:]))
    dg2 = dg.copy()
    for u, v in list(dg2.edges()):
        if dg2[u][v]["id"].startswith("w617517004:"):
            dg2.remove_edge(u, v)
    p2, L2 = shortest(dg2, a, b)                     # po fixie: krawędź niedostępna dla tranzytu
    assert abs(L2 - L1) < 1.0
    # żadna para węzłów brzegowych nie traci połączenia bez w617517004 (max objazd < 10 m)
    bnodes = [n["id"] for n in g["nodes"] if n.get("boundary")]
    worst = 0.0
    for s in bnodes:
        for t in bnodes:
            if s == t:
                continue
            try:
                _, la = shortest(dg, s, t)
            except nx.NetworkXNoPath:
                continue
            _, lb = shortest(dg2, s, t)               # NetworkXNoPath -> test fails (rozłączenie)
            worst = max(worst, lb - la)
    assert worst < 10.0
