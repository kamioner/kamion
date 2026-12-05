"""pytest: OSM turn_restrictions.json generator and truck-aware restriction mapping (ADR 0150)."""
import json
import os
import sys

import pytest

sys.path.insert(0, os.path.join(os.path.dirname(__file__), ".."))
import build_route_graph as brg  # noqa: E402

PBF = os.path.join(brg.REPO, "Data", "raw", "osm", "podlaskie-261108.osm.pbf")


def _edge(eid, a, b, geom, way, **attrs):
    return {"id": eid, "from": a, "to": b, "geometry": geom, "osm_way": way,
            "attrs": {k: {"v": v, "src": "osm", "conf": "high"} for k, v in attrs.items()}}


def _sample_graph():
    nodes = [
        {"id": "n1", "x": 0.0, "y": 0.0, "osm_node": 1},
        {"id": "n2", "x": 100.0, "y": 0.0, "osm_node": 2},
        {"id": "n3", "x": 100.0, "y": 100.0, "osm_node": 3},
        {"id": "n4", "x": 200.0, "y": 0.0, "osm_node": 4},
    ]
    edges = [
        _edge("w10:1-2", "n1", "n2", [[0, 0], [100, 0]], 10, highway="secondary"),
        _edge("w11:2-3", "n2", "n3", [[100, 0], [100, 100]], 11, highway="residential"),
        _edge("w12:2-4", "n2", "n4", [[100, 0], [200, 0]], 12, highway="secondary"),
    ]
    return {"nodes": nodes, "edges": edges}


@pytest.mark.parametrize("kind,condition,source,target,extra_way,expected", [
    ("only_right_turn", "", 99, 11, "aisle", "excluded parking aisles"),
    ("no_left_turn", "", 10, 99, "aisle", "excluded parking aisles"),
    ("only_right_turn", "", 10, 99, "aisle", None),
    ("", "no_left_turn @ (Mo)", 10, 11, "", "conditional-only"),
    ("no_left_turn", "no_left_turn @ (Mo)", 10, 99, "ordinary", None),
    ("", "no_left_turn @ (Mo)", 10, 99, "ordinary", None),
    ("no_left_turn", "", 10, None, "", "missing PBF members"),
    ("no_left_turn", "", 10, 99, "", "missing PBF members"),
    ("no_left_turn", "", None, 11, "", "missing PBF members"),
    ("only_right_turn", "", 10, None, "", None),
    ("no_left_turn", "", 10, 99, "ordinary", None),
])
def test_strict_pbf_evidence(tmp_path, monkeypatch, capsys, kind, condition, source, target, extra_way, expected):
    pbf = tmp_path / "source.osm"
    tags = {"type": "restriction"}
    if kind:
        tags["restriction"] = kind
    if condition:
        tags["restriction:conditional"] = condition
    members = [("n", 2, "via")]
    members += [("w", w, role) for w, role in [(source, "from"), (target, "to")] if w is not None]
    member_types = {"w": "way", "n": "node"}
    member_xml = "".join(f'<member type="{member_types[t]}" ref="{w}" role="{role}"/>' for t, w, role in members)
    tag_xml = "".join(f'<tag k="{k}" v="{v}"/>' for k, v in tags.items())
    ways = '<way id="10"/><way id="11"/>'
    if extra_way == "aisle":
        ways += '<way id="99"><tag k="highway" v="service"/><tag k="service" v="parking_aisle"/></way>'
    elif extra_way == "ordinary":
        ways += '<way id="99"><tag k="highway" v="residential"/></way>'
    pbf.write_text(f'<osm version="0.6">{ways}<relation id="42">{member_xml}{tag_xml}</relation></osm>',
                   encoding="utf-8")
    region = tmp_path / "Data" / "Regions" / "test"
    region.mkdir(parents=True)
    graph = _sample_graph()
    (region / "roads.graph.json").write_text(json.dumps(graph), encoding="utf-8")
    row = brg.parse_osm_restriction_relation(42, tags, members)
    doc = brg.build_restrictions_doc(pbf.name, brg._file_sha256(str(pbf)), [row])
    restrictions = region / "turn_restrictions.json"
    restrictions.write_text(json.dumps(doc), encoding="utf-8")
    monkeypatch.setattr(brg, "REPO", str(tmp_path))
    monkeypatch.setattr(brg, "load_graph", lambda _: graph)
    monkeypatch.setattr(brg, "read_origin", lambda _: (0, 0))
    monkeypatch.setattr(brg, "load_closed_edges", lambda *_: set())
    out = tmp_path / "out"
    args = ["--region", "test", "--strict-restrictions", "--no-carriageway-axis", "--out-dir", str(out)]
    asset = out / "test_route.bytes"

    assert brg.main(args) == 1
    assert "local=[42]" in capsys.readouterr().out
    assert brg.main([*args, "--pbf", str(pbf)]) == (0 if expected else 1)
    log = capsys.readouterr().out
    if expected:
        assert any(expected in line and "42" in line for line in log.splitlines())
        assert "local=[]" in log
        assert asset.read_bytes() == brg.serialize(brg.build(graph, (0, 0), []))
        asset.unlink()
        # An edited tile row must not inherit evidence from an unchanged PBF relation with the same ID.
        row["restriction_conditional"] = "no_left_turn @ (Tu)"
        restrictions.write_text(json.dumps(doc), encoding="utf-8")
        assert brg.main([*args, "--pbf", str(pbf)]) == 1
        assert "local=[42]" in capsys.readouterr().out
    else:
        assert "local=[42]" in log
    assert not asset.exists()

    doc["source_sha256"] = "0" * 64
    restrictions.write_text(json.dumps(doc), encoding="utf-8")
    assert brg.main([*args, "--pbf", str(pbf)]) == 1
    assert "source_sha256 does not match" in capsys.readouterr().out
    assert not asset.exists()


def test_parse_osm_restriction_standard_and_hgv():
    std = brg.parse_osm_restriction_relation(
        100, {"type": "restriction", "restriction": "no_left_turn"},
        [("w", 10, "from"), ("n", 2, "via"), ("w", 11, "to")],
    )
    assert std == {
        "id": 100, "restriction": "no_left_turn", "hgv_only": False,
        "from_way": 10, "to_way": 11, "via_node": 2, "via_is_way": False,
    }

    hgv_only = brg.parse_osm_restriction_relation(
        101, {"type": "restriction", "restriction:hgv": "no_left_turn"},
        [("w", 10, "from"), ("n", 2, "via"), ("w", 11, "to")],
    )
    assert hgv_only["restriction"] == "no_left_turn" and hgv_only["hgv_only"] is True

    hgv_override = brg.parse_osm_restriction_relation(
        102, {"type": "restriction", "restriction": "only_straight_on", "restriction:hgv": "no_left_turn"},
        [("w", 10, "from"), ("n", 2, "via"), ("w", 11, "to")],
    )
    assert hgv_override["restriction"] == "no_left_turn"
    assert hgv_override["restriction_general"] == "only_straight_on"
    assert hgv_override["hgv_only"] is False

    type_hgv = brg.parse_osm_restriction_relation(
        103, {"type": "restriction:hgv", "restriction": "no_u_turn"},
        [("w", 10, "from"), ("n", 2, "via"), ("w", 10, "to")],
    )
    assert type_hgv["restriction"] == "no_u_turn" and type_hgv["hgv_only"] is True

    exempt = brg.parse_osm_restriction_relation(
        104, {"type": "restriction", "restriction": "no_left_turn", "except": "motorcar; hgv"},
        [("w", 10, "from"), ("n", 2, "via"), ("w", 11, "to")],
    )
    assert exempt["restriction"] == "" and exempt["hgv_exempt"] is True
    assert exempt["restriction_general"] == "no_left_turn"

    delivery_exempt = brg.parse_osm_restriction_relation(
        105, {"type": "restriction", "restriction": "only_right_turn", "except": "delivery"},
        [("w", 10, "from"), ("n", 2, "via"), ("w", 12, "to")],
    )
    assert delivery_exempt["restriction"] == "only_right_turn" and "hgv_exempt" not in delivery_exempt

    cond = brg.parse_osm_restriction_relation(
        106, {"type": "restriction", "restriction:conditional": "no_left_turn @ (Mo-Sa 07:00-16:00)"},
        [("w", 10, "from"), ("n", 2, "via"), ("w", 11, "to")],
    )
    assert cond["restriction"] == ""
    assert cond["restriction_conditional"] == "no_left_turn @ (Mo-Sa 07:00-16:00)"

    via_way = brg.parse_osm_restriction_relation(
        107, {"type": "restriction", "restriction": "no_u_turn"},
        [("w", 10, "from"), ("w", 99, "via"), ("w", 12, "to")],
    )
    assert via_way["via_node"] is None and via_way["via_is_way"] is True and via_way["via_ways"] == [99]

    assert brg.parse_osm_restriction_relation(108, {"type": "multipolygon"}, []) is None


def test_build_respects_hgv_exempt_and_multi_ways():
    g = _sample_graph()
    rows = [
        {"id": 1, "restriction": "", "hgv_exempt": True, "from_way": 10, "to_way": 11, "via_node": 2},
        {"id": 2, "restriction": "no_left_turn", "from_way": 10, "to_way": 11, "to_ways": [11, 12], "via_node": 2},
        {"id": 3, "restriction": "", "restriction_conditional": "no_left_turn @ (07:00-16:00)",
         "from_way": 10, "to_way": 11, "via_node": 2},
    ]
    t = brg.build(g, (0.0, 0.0), rows)
    assert t["restrictions"] == [(0, 1, 1, 0), (0, 1, 2, 0)]
    assert t["unmapped_restrictions"] == [3]


def test_no_u_turn_same_way_split_at_via_keeps_straight_on():
    # review s25b #2: one two-way OSM way split at via into two edges -> 2 bans (each edge back onto itself), not 4
    nodes = [{"id": "n1", "x": 0.0, "y": 0.0, "osm_node": 1},
             {"id": "n2", "x": 100.0, "y": 0.0, "osm_node": 2},
             {"id": "n3", "x": 200.0, "y": 0.0, "osm_node": 3}]
    edges = [_edge("w20:1-2", "n1", "n2", [[0, 0], [100, 0]], 20, highway="secondary"),
             _edge("w20:2-3", "n2", "n3", [[100, 0], [200, 0]], 20, highway="secondary")]
    rows = [{"id": 1, "restriction": "no_u_turn", "from_way": 20, "to_way": 20, "via_node": 2}]
    t = brg.build({"nodes": nodes, "edges": edges}, (0.0, 0.0), rows)
    assert t["restrictions"] == [(0, 1, 0, 0), (1, 1, 1, 0)]
    assert not any(f != to for f, _, to, _ in t["restrictions"])   # straight through allowed both ways
    assert [tuple(r) for r in brg.parse(brg.serialize(t))["restrictions"]] == t["restrictions"]   # KRTG keeps 2


def test_no_u_turn_dual_carriageway_bans_cross_over():
    # dual carriageway: one-way way 30 in, one-way way 31 out at via node 2; side road 32 keeps working
    nodes = [{"id": "n1", "x": 0.0, "y": 0.0, "osm_node": 1},
             {"id": "n2", "x": 100.0, "y": 0.0, "osm_node": 2},
             {"id": "n3", "x": 0.0, "y": 10.0, "osm_node": 3},
             {"id": "n4", "x": 100.0, "y": 100.0, "osm_node": 4}]
    edges = [_edge("w30:1-2", "n1", "n2", [[0, 0], [100, 0]], 30, highway="primary", oneway="yes"),
             _edge("w31:2-3", "n2", "n3", [[100, 0], [0, 10]], 31, highway="primary", oneway="yes"),
             _edge("w32:2-4", "n2", "n4", [[100, 0], [100, 100]], 32, highway="residential")]
    rows = [{"id": 1, "restriction": "no_u_turn", "from_way": 30, "to_way": 31, "via_node": 2}]
    t = brg.build({"nodes": nodes, "edges": edges}, (0.0, 0.0), rows)
    assert t["restrictions"] == [(0, 1, 1, 0)]


def _via_graph():
    nodes = [{"id": f"n{i}", "x": i * 10, "y": 0} for i in range(7)]
    # Stored edge 2 is two-way, traversed in reverse; edge 3 has oneway=-1.
    links = [(0, 1, 10, "yes"), (1, 2, 20, "yes"), (3, 2, 20, "no"),
             (4, 3, 30, "-1"), (4, 5, 40, "yes"), (2, 6, 50, "yes")]
    edges = [_edge(f"e{i}", f"n{a}", f"n{b}", [[10 * a, 0], [10 * b, 0]], way,
                   highway="secondary", oneway=oneway)
             for i, (a, b, way, oneway) in enumerate(links)]
    return {"nodes": nodes, "edges": edges}


@pytest.mark.parametrize("kind,code", [("no_u_turn", 0), ("only_straight_on", 1)])
def test_via_way_maps_ordered_members_and_split_edges(kind, code):
    row = brg.parse_osm_restriction_relation(
        1, {"type": "restriction:hgv", "restriction": kind},
        [("w", 10, "from"), ("w", 20, "via"), ("w", 30, "via"), ("w", 40, "to")],
    )
    graph = _via_graph()
    t = brg.build(graph, (0, 0), [row])
    assert t["restrictions"] == []
    assert t["unmapped_restrictions"] == []
    assert t["via_way_restrictions"] == [(code, (0, 2, 5, 6, 8))]
    encoded = brg.serialize(t)
    parsed = brg.parse(encoded)
    assert parsed["version"] == 3 and parsed["via_way_restrictions"] == t["via_way_restrictions"]
    assert brg.serialize(parsed) == encoded
    with pytest.raises(ValueError, match="require KRTG v3"):
        brg.serialize(t, version=2)
    graph["edges"].reverse()
    assert brg.serialize(brg.build(graph, (0, 0), [row])) == encoded


def test_long_via_way_maps_until_search_budget_is_exhausted(monkeypatch):
    links = [(i, i + 1, 20) for i in range(1, 257)]
    links.extend([(0, 1, 10), (257, 258, 40)])
    graph = {
        "nodes": [{"id": f"n{i}", "x": i * 10, "y": 0} for i in range(259)],
        "edges": [_edge(f"e{i:03}", f"n{a}", f"n{b}", [[10 * a, 0], [10 * b, 0]], way,
                        highway="secondary", oneway="yes") for i, (a, b, way) in enumerate(links)],
    }
    row = {"id": 1, "restriction": "only_straight_on", "from_way": 10, "via_ways": [20], "to_way": 40}
    mapped = brg.build(graph, (0, 0), [row])
    assert mapped["unmapped_restrictions"] == []
    assert mapped["via_way_restrictions"] == [(1, (512, *range(0, 512, 2), 514))]
    encoded = brg.serialize(mapped)
    graph["edges"].reverse()
    assert brg.serialize(brg.build(graph, (0, 0), [row])) == encoded

    monkeypatch.setattr(brg, "VIA_WAY_SEARCH_LIMIT", 600)
    limited = brg.build(graph, (0, 0), [row])
    assert limited["unmapped_restrictions"] == [1]
    assert limited["via_way_restrictions"] == []


def test_branching_via_way_discards_even_a_chain_found_before_the_limit():
    edges = [(1, 3), (1, 2)]  # LIFO explores the valid route to node 2 first.
    start = 3
    for _ in range(16):
        left, right, join = start + 1, start + 2, start + 3
        edges.extend([(start, left), (start, right), (left, join), (right, join)])
        start = join
    outgoing = {(40, 2): [(2, 0)]}
    for i, (a, b) in enumerate(edges, 2):
        outgoing.setdefault((20, a), []).append((2 * i, b))
    by_way = {10: [(0, 1)], 20: [], 40: [(2, 0)]}
    row = {"via_ways": [20]}
    assert brg.map_via_way(row, [10], [40], by_way, {(20, 1): [(6, 2)], (40, 2): [(2, 0)]}) == [(0, 6, 2)]
    assert brg.map_via_way(row, [10], [40], by_way, outgoing) == []


def test_via_way_unmapped_when_disconnected_wrong_direction_incomplete_or_ambiguous():
    row = {"id": 1, "restriction": "only_straight_on", "from_way": 10, "via_ways": [20, 30], "to_way": 40}
    graph = _via_graph()
    for bad in [dict(row, via_ways=[30, 20]), dict(row, to_ways=[40, 999]),
                dict(row, restriction="", restriction_conditional="only_straight_on @ (Mo)")]:
        t = brg.build(graph, (0, 0), [bad])
        assert t["unmapped_restrictions"] == [1] and t["via_way_restrictions"] == []
        assert brg.parse(brg.serialize(t))["version"] == 2
    assert brg.build(graph, (0, 0), [dict(row, hgv_exempt=True)])["unmapped_restrictions"] == []
    graph["edges"][2]["attrs"]["oneway"]["v"] = "yes"
    assert brg.build(graph, (0, 0), [row])["unmapped_restrictions"] == [1]
    graph["edges"].append(_edge("e6", "n1", "n3", [[10, 0], [30, 0]], 20, highway="secondary"))
    assert brg.build(graph, (0, 0), [row])["via_way_restrictions"] == [(1, (0, 12, 6, 8))]
    graph["edges"][2]["attrs"]["oneway"]["v"] = "no"
    assert brg.build(graph, (0, 0), [row])["unmapped_restrictions"] == [1]


@pytest.mark.parametrize("kind,path,error", [
    (2, (0, 2, 4), "kind or length"),
    (0, (0, 2), "kind or length"),
    (0, (0, 2, 12), "out of range"),
    (0, (0, 3, 4), "one-way"),
    (0, (0, 2, 4), "disconnected"),
])
def test_v3_rejects_malformed_sequences(kind, path, error):
    t = brg.build(_via_graph(), (0, 0), [])
    t["via_way_restrictions"] = [(kind, path)]
    with pytest.raises(ValueError, match=error):
        brg.serialize(t)
    t["via_way_restrictions"] = []
    # Forge the tail to check the reader independently from serialization.
    data = brg.serialize(t, version=3)[:-4] + brg.struct.pack(f"<IBH{len(path)}I", 1, kind, len(path), *path)
    with pytest.raises(ValueError, match=error):
        brg.parse(data)
    with pytest.raises(ValueError, match="truncated"):
        brg.parse(data[:-1])


def test_dw669_wiadukt_median_u_turn_maps_to_three_directed_edges():
    region = "dw669-wiadukt"
    rdir = os.path.join(brg.REPO, "Data", "Regions", region)
    graph = brg.load_graph(region)
    with open(os.path.join(rdir, "turn_restrictions.json"), encoding="utf-8") as file:
        rows = json.load(file)["restrictions"]
    t = brg.build(graph, brg.read_origin(rdir), rows, closed_edges=brg.load_closed_edges(region, graph))
    data = brg.parse(brg.serialize(t))
    assert 20192390 not in t["unmapped_restrictions"]
    [(kind, path)] = data["via_way_restrictions"]
    assert kind == 0
    assert [t["edges"][d // 2]["osm_way"] for d in path] == [712664054, 712664052, 744634768]
    assert data["restrictions"] == t["restrictions"]


def test_filter_and_write_turn_restrictions_roundtrip(tmp_path):
    g = _sample_graph()
    r_in = brg.parse_osm_restriction_relation(
        200, {"type": "restriction", "restriction:hgv": "no_left_turn"},
        [("w", 10, "from"), ("n", 2, "via"), ("w", 11, "to")],
    )
    r_out = brg.parse_osm_restriction_relation(
        199, {"type": "restriction", "restriction": "no_u_turn"},
        [("w", 999, "from"), ("n", 9, "via"), ("w", 998, "to")],
    )
    out_file = tmp_path / "r1" / "turn_restrictions.json"
    rows = brg.refresh_restrictions(
        str(tmp_path / "r1"), g, out_path=str(out_file),
        preloaded=("test.osm.pbf", "deadbeef", [r_in, r_out]),
    )
    assert [r["id"] for r in rows] == [200]
    doc = json.loads(out_file.read_text(encoding="utf-8"))
    assert doc["schema"] == "truck-sim-pl/turn-restrictions/1"
    assert doc["source"] == "test.osm.pbf" and doc["source_sha256"] == "deadbeef"
    assert doc["restrictions"][0]["id"] == 200 and doc["restrictions"][0]["hgv_only"] is True
    t = brg.build(g, (0.0, 0.0), doc["restrictions"])
    assert t["restrictions"] == [(0, 1, 1, 0)] and t["unmapped_restrictions"] == []


@pytest.mark.skipif(not os.path.exists(PBF), reason="raw OSM extract not present")
def test_pbf_hgv_relation_and_region_c_byte_identical(tmp_path):
    all_rels = brg.read_pbf_restrictions(PBF)
    hgv = [r for r in all_rels if r["id"] == 20262734]
    assert len(hgv) == 1
    assert hgv[0]["restriction"] == "no_left_turn" and hgv[0]["hgv_only"] is True

    rc = brg.main(["--region", "bialystok-industrial-c", "--restrictions-only", "--restrictions-out-dir", str(tmp_path)])
    assert rc == 0
    gen = (tmp_path / "bialystok-industrial-c" / "turn_restrictions.json").read_bytes()
    ref = open(os.path.join(brg.REPO, "Data", "Regions", "bialystok-industrial-c", "turn_restrictions.json"), "rb").read()
    assert gen == ref
