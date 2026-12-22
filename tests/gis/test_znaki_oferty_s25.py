"""mistral-znaki-oferty-s25: znaki i limity na 33 kaflach 5 czynnych ofert (grupy GR-STOP, GR-ZNAK, GR-MS,
GR-HGV, GR-SHA z potwierdzone.tsv - kopia fixtures/potwierdzone_mapa2.tsv).

Na 33 kaflach ofert (cargo_trips.authored.json, surveyAccepted=true) sa tylko wiersze GR-STOP (6) i GR-HGV (2);
GR-ZNAK / GR-MS nie maja tam wierszy, GR-SHA dotyka ofert kaflami z rozjazdem SHA (guard poniżej).
codex-limity-predkosci-s25 obejmuje strone GPS limitow (B-33 -> graf, kierunkowe, living_street 20, D-40, KRTG v4);
tutaj reszta: maxspeed:hgv (S8 120 -> 80 dla ciezarowki), wezly restrykcyjne hgv=no (B-5 3,5 t), B-20 / A-7
bez direction i przy rownej randze (GR-STOP), guard SHA manifestow (GR-SHA).

Synthetic data only for the generator tests; the GR-SHA / scope guards read the tracked Data/Regions and the
fixture TSV (no Data/raw, no Unity, no build_world).
"""

from __future__ import annotations

import csv
import hashlib
import json
from pathlib import Path

import numpy as np
import pytest
from shapely import LineString, Point

REPO = Path(__file__).resolve().parents[2]
ORIGIN = (777995.0, 596223.0)

OFFER_TILES_EXPECTED = 33
# GR-SHA: jedyne kafle ofertowe z rozjazdem sha(graf) vs world_manifest (stan na 2026-12-22, patrz WYNIKI)
# + bialystok-kleeberga / dw671-jezewo-02: pre-existing na main (codex-limity-predkosci-s25 przepisało
# roads.graph.json po zbudowaniu świata — zweryfikowane: sha na e24eb3a500 == sha w worktree != manifest)
SHA_KNOWN_MISMATCH = {"bialystok-industrial-c", "bialystok-porosly", "dw669-wiadukt",
                      "bialystok-kleeberga", "dw671-jezewo-02"}


def _offer_tiles() -> list[str]:
    d = json.loads((REPO / "game/Assets/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json")
                   .read_text(encoding="utf-8"))
    tiles = set()
    for t in d["trips"]:
        if t.get("surveyAccepted"):
            tiles.update(t.get("tiles", []))
    return sorted(tiles)


# --------------------------------------------------------------------------------------------- GR-STOP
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


def test_gr_stop_a7_bez_direction_przy_rownej_randze():
    """Węzeł give_way BEZ direction na skrzyżowaniu dróg o równej randze: junction_signs nie stawia znaku
    (r == best), więc osm_signs musi postawić A-7 (GR-STOP, np. n4149888860 Szeroka w dw669-bacieczki)."""
    net = _t_net()                                    # residential / residential = równa ranga
    ctx = [{"kind": "highway=give_way", "e": 0.0, "n": -12.0, "osm_node": 4149888860}]
    node = _osm_node(4149888860, 0.0, -12.0, {"highway": "give_way"})     # bez direction - jak w OSM
    frep, rep, pl, codes = _run_signs(net, ctx, [node])
    assert frep["junction_signs"] == {}                 # reguła skrzyżowania nic nie postawiła (równa ranga)
    assert rep["osm_signs"]["give_way_stop"] == 1
    assert rep["osm_signs"]["placed"] == {"A-7": 1}
    assert "plate_A-7" in {it["p"] for it in pl.items}


def test_gr_stop_b20_bez_direction_przy_rownej_randze():
    """Węzeł stop bez direction, gdy reguła skrzyżowania nie postawiła B-20 (w prawdziwym kaflu np. przez
    fallback przy >1 wlocie albo równą rangę - GR-STOP): osm_signs musi postawić B-20."""
    net = _t_net()
    ctx = []                                                            # junctions nie widzi węzła stop
    node = _osm_node(3012497763, 0.0, -12.0, {"highway": "stop"})       # bez direction
    frep, rep, pl, codes = _run_signs(net, ctx, [node])
    assert frep["junction_signs"] == {}
    assert rep["osm_signs"]["give_way_stop"] == 1
    assert rep["osm_signs"]["placed"] == {"B-20": 1}
    assert "plate_B-20" in {it["p"] for it in pl.items}


def test_gr_stop_bez_duplikatu_gdy_junction_signs_juz_postawil():
    """Skrzyżowanie primary/residential ze stop z direction=forward: junction_signs stawia B-20 (stop_arms),
    osm_signs nie może dokładać drugiego (było: oba mogły stać, albo oba pomijały)."""
    net = _t_net(main="primary", minor="residential")
    ctx = [{"kind": "highway=stop", "e": 0.0, "n": -12.0, "osm_node": 3012503984}]
    node = _osm_node(3012503984, 0.0, -12.0, {"highway": "stop", "direction": "forward"})
    frep, rep, pl, codes = _run_signs(net, ctx, [node])
    assert frep["junction_signs"].get("B-20") == 1
    assert rep["osm_signs"]["give_way_stop"] == 0                      # junction_signs już to osłużył
    assert sum(1 for it in pl.items if it["p"] == "plate_B-20") == 1


# --------------------------------------------------------------------------------------------- GR-HGV (graf + trasa)
def _roads_and_points():
    import geopandas as gpd
    roads = gpd.GeoDataFrame([
        dict(highway="motorway", ref="S8", maxspeed="120", oneway="yes", lanes="3",
             **{"maxspeed:hgv": "80"}, osm_id=183639794, node_ids=[101, 102], service=None,
             geometry=LineString([(0, 0), (500, 0)])),
        dict(highway="residential", name="Ogrodniczki", maxspeed="40", oneway="no",
             osm_id=39935483, node_ids=[201, 202, 203], service=None,
             geometry=LineString([(0, 100), (250, 100), (500, 100)])),
    ])
    points = gpd.GeoDataFrame([
        dict(osm_id=202, kind="hgv=no", hgv="no", direction="forward",
             **{"maxgvweightrating:hgv": "3.5", "maxgvweightrating:hgv:conditional": "none @ delivery"},
             geometry=Point(250, 100)),
    ])
    return roads, points


def test_gr_hgv_maxspeed_hgv_w_grafie_a_trasa_ciezarowki_80():
    """S8 (w183639794): maxspeed=120 + maxspeed:hgv=80. Graf dostaje oba atrybuty, KRTG zostaje 120 (znak
    ogólny B-33_120), a limit trasy ciezarowki (route_start) = 80 przez roadgraph.truck_maxspeed (GR-HGV r2)."""
    import roadgraph
    from navgraph import build_route_graph
    roads, points = _roads_and_points()
    graph = roadgraph.build(roads, points, (-10, -10, 510, 110))
    s8 = next(e for e in graph["edges"] if e["osm_way"] == 183639794)
    assert s8["attrs"]["maxspeed"] == {"v": 120, "src": "osm", "conf": "high"}
    assert s8["attrs"]["maxspeed:hgv"] == {"v": 80, "src": "osm", "conf": "high"}
    assert roadgraph.truck_maxspeed(s8["attrs"]) == 80.0
    binary = build_route_graph.build(graph, (0.0, 0.0), [])
    parsed = build_route_graph.parse(build_route_graph.serialize(binary))
    krtg = dict(zip((e["osm_way"] for e in graph["edges"]), parsed["edges"]))
    assert krtg[183639794]["maxspeed"] == 120   # wspólny GPS bez zmian; 80 idzie przez route_start


def test_gr_hgv_wezel_hgv_no_propaguje_na_krawedz_w_przod():
    """Węzeł 3149162349 (hgv=no, maxgvweightrating:hgv=3.5, conditional "none @ delivery", direction=forward)
    leży na w39935483 (Ogrodniczki, dw669-bacieczki): zakaz 3,5 t ma trafić na krawędzie grafu W PRZÓD od
    węzła, z wyjątkiem dostawy (goods=delivery) - KRTG: F_HGV_DESTINATION, nie F_NO_TRUCK (GR-HGV r5).
    Poprawka B4 (helium-przeglad-znaki-s25): węzeł restrykcyjny jest CIĘCIEM grafu, więc odcinek PRZED
    znakiem nie dostaje tagu (wcześniej cały segment go dostawał)."""
    import roadgraph
    from navgraph import build_route_graph as BRG
    roads, points = _roads_and_points()
    graph = roadgraph.build(roads, points, (-10, -10, 510, 110))
    og = {e["id"]: e for e in graph["edges"] if e["osm_way"] == 39935483}
    assert set(og) == {"w39935483:201-202", "w39935483:202-203"}     # cięcie na węźle 202 (restrykcyjnym)
    pre, post = og["w39935483:201-202"], og["w39935483:202-203"]
    assert "hgv" not in pre["attrs"]                                   # przed znakiem: bez zakazu
    assert post["attrs"]["hgv"] == {"v": "no", "src": "osm", "conf": "high"}
    assert post["attrs"]["maxgvweightrating:hgv"]["v"] == "3.5"
    assert post["attrs"]["goods"] == {"v": "delivery", "src": "osm", "conf": "high"}   # wyjątek z conditionala
    binary = BRG.build(graph, (0.0, 0.0), [])
    parsed = BRG.parse(BRG.serialize(binary))
    krtg = {ge["id"]: pe for ge, pe in zip(graph["edges"], parsed["edges"])}
    assert krtg["w39935483:202-203"]["flags"] & BRG.F_HGV_DESTINATION
    assert not krtg["w39935483:202-203"]["flags"] & BRG.F_NO_TRUCK
    assert not krtg["w39935483:201-202"]["flags"] & (BRG.F_HGV_DESTINATION | BRG.F_NO_TRUCK)


def test_gr_hgv_b5_z_wezla_hgv_no():
    """Znak B-5 (OSM source:maxgvweightrating:hgv=PL:sign_B-5) na węźle restrykcyjnym stawia osm_signs."""
    net = _t_net(main="primary", minor="residential")
    node = _osm_node(3149162349, 60.0, -4.0, {"hgv": "no", "maxgvweightrating:hgv": "3.5",
                                            "maxgvweightrating:hgv:conditional": "none @ delivery",
                                            "direction": "forward", "side": "both",
                                            "source:maxgvweightrating:hgv": "PL:sign_B-5"})
    frep, rep, pl, codes = _run_signs(net, [], [node])
    assert rep["osm_signs"]["hgv_no"] == 1
    assert rep["osm_signs"]["placed"] == {"B-5": 1}
    assert "plate_B-5" in {it["p"] for it in pl.items}


# --------------------------------------------------------------------------------------------- GR-SHA guard
def test_gr_sha_oferty_manifest_sha():
    """33 kafle ofert: sha256(roads.graph.json) == world_manifest.sources_sha256 poza znanym rozjazdem
    (industrial-c / porosly / wiadukt - werdykt w WYNIKI: porosly ma prawdziwą zmianę topologii)."""
    tiles = _offer_tiles()
    assert len(tiles) == OFFER_TILES_EXPECTED
    mismatch = []
    for t in tiles:
        rdir = REPO / "Data" / "Regions" / t
        cur = hashlib.sha256((rdir / "roads.graph.json").read_bytes()).hexdigest()
        wm = json.loads((rdir / "generated" / "world_manifest.json").read_text(encoding="utf-8"))
        if wm["sources_sha256"]["roads.graph.json"] != cur:
            mismatch.append(t)
    assert set(mismatch) <= SHA_KNOWN_MISMATCH
    # 33 - 5 znanych rozjazdów (3 z oferty + kleeberga/jezewo-02 pre-existing z codex na main) = 28
    assert len(tiles) - len(mismatch) >= 28
    # porosly: węzeł 8695201665 jest w bieżącym grafie (przywrócony wjazd, commit b2727dd3fa) - świat zbudowano
    # ze starego grafu, kafel wymaga przebudowy generated/
    porosly = json.loads((REPO / "Data" / "Regions" / "bialystok-porosly" / "roads.graph.json")
                         .read_text(encoding="utf-8"))
    assert "n8695201665" in {n["id"] for n in porosly["nodes"]}


# --------------------------------------------------------------------------------------------- zakres grup (GR-ZNAK / GR-MS)
def test_gr_znak_ms_brak_wierszy_na_ofertach():
    """Zakres zadania z fixtures/potwierdzone_mapa2.tsv: na 33 kaflach ofert tylko GR-STOP (6) i GR-HGV (2);
    GR-ZNAK i GR-MS mają tam 0 wierszy (ich kafle: korycin/dw670/monki - poza katalogiem ofert)."""
    path = Path(__file__).parent / "fixtures" / "potwierdzone_mapa2.tsv"
    rows = list(csv.reader(path.read_text(encoding="utf-8").splitlines(), delimiter="\t"))
    hdr = [h.strip() for h in rows[0]]
    gi, oi = hdr.index("grupa_przyczyny"), hdr.index("na_5_czynnych_ofertach")
    data = [r for r in rows[1:] if len(r) == len(hdr)]
    on_offer = [r for r in data if r[oi].strip().upper().startswith("TAK")]
    by_group = {}
    for r in on_offer:
        by_group.setdefault(r[gi].split(" ")[0], []).append(r[1])
    # GR-E (budynki na jezdni) jest na ofertach, ale naprawia je mistral-szerokosc-poprawki-s25 - poza zakresem
    assert len(by_group["GR-STOP"]) == 6
    assert len(by_group["GR-HGV"]) == 2
    for g in ("GR-ZNAK", "GR-MS", "GR-SHA"):
        assert not [r for r in data if r[gi].startswith(g) and r[oi].strip().upper().startswith("TAK")]
