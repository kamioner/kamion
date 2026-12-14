"""ADR 0267: the start-menu region catalog is generated (scripts/export-region-catalog.py) and carries d67-full (D71)."""
from __future__ import annotations

import copy
import csv
import hashlib
import importlib.util
import json
import subprocess
import sys
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[2]
SCRIPT = REPO / "scripts/export-region-catalog.py"
CATALOG = REPO / "game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json"
D71_EXTRA = ["bialystok-dojlidy", "knyszyn-w", "dk65-monki-01", "dw671-tykocin-01"]
# owner decision 2026-11-16: the 18 ring tiles of ADR 0231 are part of d67-full (driving order)
RING_0231 = (["dk65-monki-%02d" % i for i in range(2, 8)] + ["monki-e", "monki"]
             + ["dw671-tykocin-%02d" % i for i in range(2, 10)] + ["tykocin", "dw671-jasionowka-01"])
# 2026-11-19 (lead, build #2 report): + S8 / Jeroniki / Porosly / DK19 - d67-full = every catalog region
S8_DK19 = (["s8-%02d" % i for i in range(1, 6)] + ["dk8-s8-jeroniki", "bialystok-porosly",
           "bialystok-wygoda", "bialystok-bojary", "bialystok-mickiewicza",
           "bialystok-krywlany", "dk8-wasilkow-01", "dk8-wasilkow-02", "dk8-wasilkow-03", "dk8-korycin-01"])
FULL_EXTRA = D71_EXTRA + RING_0231 + S8_DK19


def _module():
    spec = importlib.util.spec_from_file_location("export_region_catalog", SCRIPT)
    mod = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(mod)
    return mod


def _sets(cat: dict) -> dict[str, list[str]]:
    return {s["name"]: s["regions"] for s in cat["sets"]}


def test_check_passes_on_the_committed_catalog():
    r = subprocess.run([sys.executable, str(SCRIPT), "--check"], capture_output=True, text=True)
    assert r.returncode == 0, r.stdout + r.stderr


@pytest.mark.parametrize(("requested", "effective"), [(490, 400), (250, 250), (400, 400)])
def test_authored_start_reports_clamping_even_when_catalog_is_current(
    tmp_path, monkeypatch, capsys, requested, effective,
):
    mod = _module()
    tile = tmp_path / "regions/probe"
    tile.mkdir(parents=True)
    (tile / "route_start.json").write_text('{"length_m":500,"graph_nodes":[1]}', encoding="utf-8")
    (tile / "roads.graph.json").write_text('{"nodes":[{"id":1,"boundary":true}]}', encoding="utf-8")
    (tile / "route_endpoints.json").write_text(json.dumps({"start_s_m": requested}), encoding="utf-8")
    catalog = tmp_path / "region_catalog.json"
    catalog.write_text('{"regions":[{"id":"probe"}],"sets":[]}', encoding="utf-8")
    monkeypatch.setattr(mod, "REPO", tmp_path)
    monkeypatch.setattr(mod, "REGIONS", tile.parent)
    monkeypatch.setattr(mod, "CATALOG", catalog)
    monkeypatch.setattr(mod, "DERIVED_SETS", {})

    assert mod.main([]) == 0
    written = catalog.read_bytes()
    assert json.loads(written)["regions"][0]["startS"] == effective
    export_warning = capsys.readouterr().err
    assert mod.main(["--check"]) == 0
    check_warning = capsys.readouterr().err
    assert catalog.read_bytes() == written
    assert export_warning == check_warning
    if requested != effective:
        assert "probe: route_endpoints.json start_s_m" in check_warning
        assert "requested 490.0 m -> effective 400.0 m" in check_warning
        assert "keep 100.0 m before the end of the 500.0 m route" in check_warning
    else:
        assert check_warning == ""


def test_d67_full_is_d67_plus_the_d71_regions():
    cat = json.loads(CATALOG.read_text(encoding="utf-8"))
    sets = _sets(cat)
    ids = [r["id"] for r in cat["regions"]]
    assert len(sets["d67"]) == 17
    assert sets["d67-full"] == sets["d67"] + FULL_EXTRA
    assert len(RING_0231) == 18
    assert len(sets["d67-full"]) == 54 == len(set(sets["d67-full"]))
    assert all(r in ids for r in sets["d67-full"])
    assert all((REPO / "Data/Regions" / r / "route_start.json").exists() for r in FULL_EXTRA)


def test_derived_set_is_regenerated_when_missing_or_stale():
    mod = _module()
    cat = json.loads(CATALOG.read_text(encoding="utf-8"))

    missing = copy.deepcopy(cat)
    missing["sets"] = [s for s in missing["sets"] if s["name"] != "d67-full"]
    problems: list[str] = []
    mod.apply_derived_sets(missing, problems)
    assert any("d67-full: missing" in p for p in problems)
    assert missing["sets"] == cat["sets"], "regenerated in the same place (after d67) with the same content"

    stale = copy.deepcopy(cat)
    next(s for s in stale["sets"] if s["name"] == "d67")["regions"].append("dk65-monki-01")
    problems = []
    mod.apply_derived_sets(stale, problems)
    assert any("d67-full: stale" in p for p in problems)
    full = _sets(stale)["d67-full"]
    assert full.count("dk65-monki-01") == 1 and len(full) == 54, "no duplicates when the base set already holds an extra"

    unchanged = copy.deepcopy(cat)
    problems = []
    mod.apply_derived_sets(unchanged, problems)
    assert problems == [] and unchanged == cat


@pytest.mark.parametrize("args", [[], ["--check"], ["--register-stage", "1"]],
                         ids=["write", "check", "register"])
@pytest.mark.parametrize("name", ["d67-full", "D67-FULL"])
@pytest.mark.parametrize("after", [False, True], ids=["before", "after"])
@pytest.mark.parametrize("same_regions", [False, True], ids=["different-regions", "same-regions"])
def test_duplicate_set_names_block_all_modes(tmp_path, monkeypatch, capsys, args, name, after, same_regions):
    mod = _module()
    cat = json.loads(CATALOG.read_bytes())
    index = next(i for i, entry in enumerate(cat["sets"]) if entry["name"] == "d67-full")
    regions = cat["sets"][index]["regions"]
    cat["sets"].insert(index + int(after), {"name": name, "regions": regions if same_regions else regions[:1]})
    first, second = cat["sets"][index:index + 2]
    original = json.dumps(cat).encode("utf-8")
    path = tmp_path / "region_catalog.json"
    path.write_bytes(original)
    monkeypatch.setattr(mod, "CATALOG", path)
    monkeypatch.setattr(mod, "REPO", tmp_path)

    def unexpected_refresh(*_):
        pytest.fail("duplicate sets must be rejected before refreshing the catalog")

    monkeypatch.setattr(mod, "apply_derived_sets", unexpected_refresh)
    monkeypatch.setattr(mod, "register_stage", unexpected_refresh)
    assert mod.main(args) == 1
    assert capsys.readouterr().err.strip() == (
        f"duplicate set name: sets[{index}].name {first['name']!r} conflicts with "
        f"sets[{index + 1}].name {second['name']!r}"
    )
    assert path.read_bytes() == original
    assert not path.with_suffix(".tmp").exists()


def test_derived_set_refresh_reuses_case_variant_instead_of_inserting_duplicate():
    mod = _module()
    expected = json.loads(CATALOG.read_bytes())
    catalog = copy.deepcopy(expected)
    next(entry for entry in catalog["sets"] if entry["name"] == "d67-full")["name"] = "D67-FULL"

    changes = []
    assert mod.apply_derived_sets(catalog, changes) == []
    assert changes and catalog == expected


@pytest.mark.parametrize("reference", ["alias", "set", "missing base"])
def test_invalid_catalog_references_block_refresh(tmp_path, monkeypatch, capsys, reference):
    mod = _module()
    path = tmp_path / "region_catalog.json"
    cat = json.loads(CATALOG.read_text(encoding="utf-8"))
    cat["regions"][0]["routeLengthM"] = -1
    if reference == "alias":
        cat["aliases"].append({"alias": "test-alias", "region": "unknown-region"})
        diagnostic = "alias test-alias: unknown region unknown-region"
    elif reference == "set":
        cat["sets"].append({"name": "test-set", "regions": ["unknown-region"]})
        diagnostic = "set test-set: unknown region unknown-region"
    else:
        cat["sets"] = [s for s in cat["sets"] if s["name"] != "d67"]
        diagnostic = "set d67-full: base set d67 missing"
    original = json.dumps(cat).encode("utf-8")
    path.write_bytes(original)
    monkeypatch.setattr(mod, "CATALOG", path)
    monkeypatch.setattr(mod, "REPO", tmp_path)

    for args in (["--check"], []):
        assert mod.main(args) == 1
        assert path.read_bytes() == original
        captured = capsys.readouterr()
        assert diagnostic in captured.out + captured.err


def test_refresh_replaces_stale_derived_fields_and_set(tmp_path, monkeypatch):
    mod = _module()
    path = tmp_path / "region_catalog.json"
    expected = json.loads(CATALOG.read_text(encoding="utf-8"))
    # Include the city variant when simulating the production catalog layout.
    path = tmp_path / "game/region_catalog.json"
    path.parent.mkdir()
    city = tmp_path / "Data/build_regions.bialystok-full.json"
    city.parent.mkdir()
    city.write_bytes((REPO / "Data/build_regions.bialystok-full.json").read_bytes())
    stale = copy.deepcopy(expected)
    stale["regions"][0]["routeLengthM"] = -1
    next(s for s in stale["sets"] if s["name"] == "d67-full")["regions"].append("unknown-region")
    original = json.dumps(stale).encode("utf-8")
    path.write_bytes(original)
    monkeypatch.setattr(mod, "CATALOG", path)
    monkeypatch.setattr(mod, "REPO", tmp_path)

    assert mod.main(["--check"]) == 1
    assert path.read_bytes() == original
    assert mod.main([]) == 0
    assert json.loads(path.read_bytes()) == expected


@pytest.fixture
def catalog_export(tmp_path, monkeypatch):
    mod = _module()
    monkeypatch.setattr(mod, "REPO", tmp_path)
    monkeypatch.setattr(mod, "REGIONS", tmp_path / "regions")
    monkeypatch.setattr(mod, "PLANS", tmp_path / "plans")
    monkeypatch.setattr(mod, "CATALOG", tmp_path / "region_catalog.json")
    monkeypatch.setattr(mod, "DERIVED_SETS", {})
    region = mod.REGIONS / "test-tile"
    region.mkdir(parents=True)
    (region / "roads.graph.json").write_text('{"nodes":[{"id":1}]}', encoding="utf-8")
    mod.CATALOG.write_text(
        '{"regions":[{"id":"test-tile","routeLengthM":400.0,"startS":12.0}]}\n', encoding="utf-8"
    )
    return mod, region / "route_start.json"


@pytest.mark.parametrize("length", [
    '"NaN"', 'NaN', '"Infinity"', '-Infinity', '1e999', '0', '-1', '"tekst"',
    'null', 'true', '0.001', None,
])
@pytest.mark.parametrize("args", [[], ["--check"]], ids=["write", "check"])
def test_invalid_route_length_preserves_catalog(catalog_export, length, args):
    mod, route = catalog_export
    fields = "" if length is None else f',"length_m":{length}'
    route.write_text(f'{{"graph_nodes":[1]{fields}}}', encoding="utf-8")
    before = hashlib.sha256(mod.CATALOG.read_bytes()).hexdigest()

    with pytest.raises(SystemExit, match=r"test-tile: route_start\.json length_m"):
        mod.main(args)

    assert hashlib.sha256(mod.CATALOG.read_bytes()).hexdigest() == before


def test_valid_route_length_refreshes_strict_json(catalog_export):
    mod, route = catalog_export
    route.write_text('{"length_m":"500.125","graph_nodes":[1]}', encoding="utf-8")

    assert mod.main([]) == 0
    catalog = json.loads(
        mod.CATALOG.read_text(encoding="utf-8"),
        parse_constant=lambda token: pytest.fail(f"Invalid JSON number: {token}"),
    )
    assert catalog["regions"] == [{"id": "test-tile", "routeLengthM": 500.12, "startS": 12.0}]
    assert mod.main(["--check"]) == 0


@pytest.fixture
def catalog_stage(catalog_export, monkeypatch):
    mod, route = catalog_export
    plan = mod.PLANS / "d67-etap1"
    plan.mkdir(parents=True)
    (plan / "queue.csv").write_text("tile,chain\ntest-tile,DK65\n", encoding="utf-8")
    (plan / mod.MENU_TEXT.name).write_text(
        "stage,id,label,description\n1,test-tile,Odcinek,Opis\n", encoding="utf-8"
    )
    scenes = mod.REPO / "scenes"
    (scenes / "test-tile").mkdir(parents=True)
    for suffix in ("", "_Tile"):
        (scenes / "test-tile" / f"World_test-tile{suffix}.unity").write_text("%YAML 1.1", encoding="utf-8")
    monkeypatch.setattr(mod, "SCENES", scenes)
    return mod, route


@pytest.mark.parametrize(("first", "second"), [("true", "false"), ("false", "true"), ("true", "true")])
@pytest.mark.parametrize("args", [[], ["--check"], ["--register-stage", "1"]],
                         ids=["write", "check", "register"])
def test_duplicate_start_node_preserves_catalog(catalog_stage, first, second, args):
    mod, route = catalog_stage
    route.write_text('{"length_m":400,"graph_nodes":[2,1]}', encoding="utf-8")
    graph = route.with_name("roads.graph.json")
    graph.write_text('{"nodes":[{"id":1},{"id":2,"boundary":true}]}', encoding="utf-8")
    assert mod.main(["--register-stage", "1"]) == 0
    assert mod.main(["--check"]) == 0
    before = mod.CATALOG.read_bytes()

    graph.write_text(
        f'{{"nodes":[{{"id":1}},{{"id":2,"boundary":{first}}},'
        f'{{"id":3}},{{"id":2,"boundary":{second}}}]}}',
        encoding="utf-8",
    )
    for _ in range(2):
        with pytest.raises(SystemExit) as exc:
            mod.main(args)
        assert str(exc.value) == f"{graph}: test-tile: route node 2: duplicate records at nodes[1], nodes[3]"
        assert mod.CATALOG.read_bytes() == before
        assert not mod.CATALOG.with_suffix(".tmp").exists()


@pytest.mark.parametrize(("first", "second"), [("true", "false"), ("false", "true"), ("true", "true")])
@pytest.mark.parametrize("args", [[], ["--check"], ["--register-stage", "1"]],
                         ids=["write", "check", "register"])
def test_duplicate_start_boundary_preserves_catalog(catalog_stage, first, second, args):
    mod, route = catalog_stage
    route.write_text('{"length_m":400,"graph_nodes":[2,1]}', encoding="utf-8")
    graph = route.with_name("roads.graph.json")
    graph.write_text('{"nodes":[{"id":1},{"id":2,"boundary":true}]}', encoding="utf-8")
    assert mod.main([]) == 0
    assert mod.main(["--check"]) == 0
    assert json.loads(mod.CATALOG.read_bytes())["regions"][0]["startS"] == 90
    before = hashlib.sha256(mod.CATALOG.read_bytes()).digest()

    graph.write_text(
        f'{{"nodes":[{{"id":1}},{{"boundary":{first},"id":2,"boundary":{second}}}]}}', encoding="utf-8"
    )
    with pytest.raises(SystemExit) as exc:
        mod.main(args)
    message = str(exc.value)
    for token in (str(graph), "test-tile", "node 2", "boundary"):
        assert token in message
    assert hashlib.sha256(mod.CATALOG.read_bytes()).digest() == before
    assert not mod.CATALOG.with_suffix(".tmp").exists()


@pytest.mark.parametrize(("first", "second"), [(340, 90), (90, 340), (340, 340)])
@pytest.mark.parametrize("args", [[], ["--check"], ["--register-stage", "1"]],
                         ids=["write", "check", "register"])
def test_duplicate_authored_start_preserves_catalog(catalog_stage, first, second, args):
    mod, route = catalog_stage
    route.write_text('{"length_m":500,"graph_nodes":[1]}', encoding="utf-8")
    route.with_name("roads.graph.json").write_text(
        '{"nodes":[{"id":1,"boundary":true}]}', encoding="utf-8"
    )
    endpoints = route.with_name("route_endpoints.json")
    endpoints.write_text('{"start_s_m":340}', encoding="utf-8")
    assert mod.main(["--register-stage", "1"]) == 0
    assert mod.main(["--check"]) == 0
    assert json.loads(mod.CATALOG.read_bytes())["regions"][0]["startS"] == 340
    before = hashlib.sha256(mod.CATALOG.read_bytes()).digest()

    endpoints.write_text(f'{{"start_s_m":{first},"start_s_m":{second}}}', encoding="utf-8")

    with pytest.raises(SystemExit) as exc:
        mod.main(args)
    message = str(exc.value)
    for token in (str(endpoints), "test-tile", "duplicate key 'start_s_m'"):
        assert token in message
    assert hashlib.sha256(mod.CATALOG.read_bytes()).digest() == before
    assert not mod.CATALOG.with_suffix(".tmp").exists()


def test_authored_start_uses_only_top_level_field(catalog_export):
    mod, route = catalog_export
    route.write_text('{"length_m":500,"graph_nodes":[1]}', encoding="utf-8")
    route.with_name("route_endpoints.json").write_text(
        '{"start_s_m":340,"metadata":{"start_s_m":90,"start_s_m":180}}', encoding="utf-8"
    )
    assert mod.derived("test-tile")["startS"] == 340


def test_boundary_validation_uses_only_direct_fields_of_first_route_node(catalog_export):
    mod, route = catalog_export
    route.write_text('{"length_m":400,"graph_nodes":[2,1]}', encoding="utf-8")
    route.with_name("roads.graph.json").write_text(
        '{"nodes":[{"id":1,"boundary":true,"boundary":false},{"id":3,"boundary":null},'
        '{"id":2,"metadata":{"boundary":true,"boundary":false},"tags":{"boundary":"true"}}]}',
        encoding="utf-8",
    )
    assert mod.main([]) == 0
    assert mod.main(["--check"]) == 0
    assert json.loads(mod.CATALOG.read_bytes())["regions"][0]["startS"] == 12


@pytest.mark.parametrize("value", ['"false"', '"true"', '0', '1', '1.0', 'null', '[]', '[true]', '{}', '{"flag":true}'])
@pytest.mark.parametrize("args", [[], ["--check"], ["--register-stage", "1"]],
                         ids=["write", "check", "register"])
def test_invalid_start_boundary_preserves_catalog(catalog_stage, value, args):
    mod, route = catalog_stage
    route.write_text('{"length_m":400,"graph_nodes":[2,1]}', encoding="utf-8")
    graph = route.with_name("roads.graph.json")
    graph.write_text(f'{{"nodes":[{{"id":1}},{{"id":2,"boundary":{value}}}]}}', encoding="utf-8")
    before = hashlib.sha256(mod.CATALOG.read_bytes()).digest()

    with pytest.raises(SystemExit) as exc:
        mod.main(args)

    assert str(exc.value) == f"{graph}: test-tile: route node 2: 'boundary' must be a JSON boolean (true or false)"
    assert hashlib.sha256(mod.CATALOG.read_bytes()).digest() == before
    assert not mod.CATALOG.with_suffix(".tmp").exists()


@pytest.mark.parametrize(("field", "expected"), [("", 12), (',"boundary":false', 12), (',"boundary":true', 90)])
def test_optional_boolean_start_boundary(catalog_stage, field, expected):
    mod, route = catalog_stage
    route.write_text('{"length_m":400,"graph_nodes":[2,1]}', encoding="utf-8")
    graph = route.with_name("roads.graph.json")
    graph.write_text(f'{{"nodes":[{{"id":1}},{{"id":2{field}}}]}}', encoding="utf-8")

    assert mod.main(["--register-stage", "1"]) == 0
    assert json.loads(mod.CATALOG.read_bytes())["regions"][0]["startS"] == expected
    assert mod.main(["--check"]) == 0


@pytest.mark.parametrize("value", ['"false"', '"true"', '1', '0', 'null', '[]', '[true]', '{}', '{"flag":true}'])
@pytest.mark.parametrize("args", [[], ["--check"], ["--register-stage", "1"]],
                         ids=["write", "check", "register"])
def test_invalid_no_standalone_start_preserves_catalog(catalog_stage, value, args):
    mod, route = catalog_stage
    route.write_text('{"length_m":352.36,"graph_nodes":[1]}', encoding="utf-8")
    route.with_name("roads.graph.json").write_text(
        '{"nodes":[{"id":1,"boundary":true}]}', encoding="utf-8"
    )
    endpoints = route.with_name("route_endpoints.json")
    endpoints.write_text(f'{{"no_standalone_start":{value}}}', encoding="utf-8")
    before = hashlib.sha256(mod.CATALOG.read_bytes()).digest()

    with pytest.raises(SystemExit) as exc:
        mod.main(args)
    assert str(exc.value) == f"{endpoints}: test-tile: no_standalone_start must be a JSON boolean (true or false)"
    assert hashlib.sha256(mod.CATALOG.read_bytes()).digest() == before
    assert not mod.CATALOG.with_suffix(".tmp").exists()


@pytest.mark.parametrize(("endpoints", "expected"), [({}, {}), ({"no_standalone_start": False}, {}),
                                                    ({"no_standalone_start": True}, {"noStart": True})],
                         ids=["missing", "false", "true"])
def test_valid_no_standalone_start_keeps_edge_station(catalog_stage, endpoints, expected):
    mod, route = catalog_stage
    route.write_text('{"length_m":352.36,"graph_nodes":[1]}', encoding="utf-8")
    route.with_name("roads.graph.json").write_text(
        '{"nodes":[{"id":1,"boundary":true}]}', encoding="utf-8"
    )
    route.with_name("route_endpoints.json").write_text(json.dumps(endpoints), encoding="utf-8")

    for args in ([], ["--register-stage", "1"]):
        assert mod.main(args) == 0
        entry, = json.loads(mod.CATALOG.read_bytes())["regions"]
        assert (entry["routeLengthM"], entry["startS"]) == (352.36, 90)
        assert {key: entry[key] for key in ("noStart",) if key in entry} == expected
        assert mod.main(["--check"]) == 0


@pytest.mark.parametrize("endpoints", [{}, {"no_standalone_start": False}], ids=["missing", "false"])
@pytest.mark.parametrize("args", [[], ["--check"], ["--register-stage", "1"]],
                         ids=["write", "check", "register"])
def test_edge_start_limit_rejects_lost_transit_marker(catalog_stage, endpoints, args):
    mod, route = catalog_stage
    route.write_text('{"length_m":107.78,"graph_nodes":[1,2]}', encoding="utf-8")
    route.with_name("roads.graph.json").write_text(
        '{"nodes":[{"id":1,"boundary":true},{"id":2,"boundary":true}]}', encoding="utf-8"
    )
    marker = route.with_name("route_endpoints.json")
    marker.write_text('{"no_standalone_start":true}', encoding="utf-8")
    assert mod.main([]) == 0
    entry, = json.loads(mod.CATALOG.read_bytes())["regions"]
    assert (entry["routeLengthM"], entry["startS"], entry["noStart"]) == (107.78, 7.78, True)
    assert mod.main(["--check"]) == 0

    before = hashlib.sha256(mod.CATALOG.read_bytes()).digest()
    marker.write_text(json.dumps(endpoints), encoding="utf-8")
    with pytest.raises(SystemExit, match=r"test-tile:.*no_standalone_start.*107\.78 m.*90\.0 m.*100\.0 m"):
        mod.main(args)
    assert hashlib.sha256(mod.CATALOG.read_bytes()).digest() == before
    assert not mod.CATALOG.with_suffix(".tmp").exists()


@pytest.mark.parametrize(
    ("length", "boundary", "authored", "expected_start"),
    [(189.999, True, None, None), (190, True, None, 90), (250, True, None, 90),
     (250, True, 180, 150), (107.78, False, None, 7.78)],
    ids=["below-before-rounding", "exact", "longer", "authored-clamp", "interior"],
)
def test_edge_start_limit_boundary(catalog_export, capsys, length, boundary, authored, expected_start):
    mod, route = catalog_export
    route.write_text(json.dumps({"length_m": length, "graph_nodes": [1]}), encoding="utf-8")
    route.with_name("roads.graph.json").write_text(
        json.dumps({"nodes": [{"id": 1, "boundary": boundary}]}), encoding="utf-8"
    )
    if authored is not None:
        route.with_name("route_endpoints.json").write_text(json.dumps({"start_s_m": authored}), encoding="utf-8")

    if expected_start is None:
        with pytest.raises(SystemExit, match=r"no_standalone_start.*189\.999 m"):
            mod.derived("test-tile")
    else:
        assert mod.derived("test-tile") == {"routeLengthM": round(length, 2), "startS": expected_start}
        warning = capsys.readouterr().err
        if authored is not None:
            assert "start_s_m requested 180.0 m -> effective 150.0 m" in warning
        else:
            assert not warning


@pytest.mark.parametrize("start", ['1e309', '"inf"', '"nan"', 'Infinity'])
@pytest.mark.parametrize("args", [[], ["--check"]], ids=["write", "check"])
def test_nonfinite_authored_start_preserves_catalog(catalog_export, start, args):
    mod, route = catalog_export
    route.write_text('{"length_m":500,"graph_nodes":[1]}', encoding="utf-8")
    endpoints = route.with_name("route_endpoints.json")
    endpoints.write_text('{"start_s_m":400}', encoding="utf-8")
    assert mod.main([]) == 0
    before = hashlib.sha256(mod.CATALOG.read_bytes()).hexdigest()

    endpoints.write_text(f'{{"start_s_m":{start}}}', encoding="utf-8")
    with pytest.raises(SystemExit, match=r"test-tile: route_endpoints\.json start_s_m must be finite"):
        mod.main(args)

    assert hashlib.sha256(mod.CATALOG.read_bytes()).hexdigest() == before


@pytest.fixture
def alias_catalog(tmp_path, monkeypatch):
    mod = _module()
    monkeypatch.setattr(mod, "REPO", tmp_path)
    monkeypatch.setattr(mod, "CATALOG", tmp_path / "region_catalog.json")
    monkeypatch.setattr(mod, "REGIONS", tmp_path / "regions")
    monkeypatch.setattr(mod, "DERIVED_SETS", {})
    for rid in ("a", "b"):
        folder = mod.REGIONS / rid
        folder.mkdir(parents=True)
        (folder / "route_start.json").write_text('{"graph_nodes":[1],"length_m":500}', encoding="utf-8")
        (folder / "roads.graph.json").write_text('{"nodes":[{"id":1}]}', encoding="utf-8")
    return mod, {"regions": [{"id": rid, "routeLengthM": 500, "startS": 12} for rid in ("a", "b")]}


@pytest.mark.parametrize("args", [[], ["--check"], ["--register-stage", "1"]])
@pytest.mark.parametrize(("first", "second"), [("x", "x"), ("x", "X"), ("Ł", "ł"), ("ᾀ", "ᾈ")])
def test_conflicting_aliases_leave_the_catalog_untouched(alias_catalog, capsys, args, first, second):
    mod, catalog = alias_catalog
    catalog["aliases"] = [{"alias": first, "region": "a"}, {"alias": second, "region": "b"}]
    original = json.dumps(catalog).encode()
    mod.CATALOG.write_bytes(original)

    assert mod.main(args) == 1
    assert f"conflicting alias {first!r} -> 'a', {second!r} -> 'b'" in capsys.readouterr().err
    assert mod.CATALOG.read_bytes() == original
    assert not mod.CATALOG.with_suffix(".tmp").exists()


def test_disjoint_aliases_and_case_variants_with_the_same_target_still_work(alias_catalog):
    mod, catalog = alias_catalog
    catalog["aliases"] = [
        {"alias": "x", "region": "a"}, {"alias": "X", "region": "a"},
        {"alias": "y", "region": "b"},
        {"alias": "ß", "region": "a"}, {"alias": "ss", "region": "b"},
        {"alias": "ſ", "region": "a"}, {"alias": "s", "region": "b"},
        {"alias": "A", "region": "a"},
    ]
    mod.CATALOG.write_text(json.dumps(catalog), encoding="utf-8")

    assert mod.main(["--check"]) == 0
    assert mod.main([]) == 0
    assert json.loads(mod.CATALOG.read_text(encoding="utf-8"))["aliases"] == catalog["aliases"]


@pytest.mark.parametrize("args", [[], ["--check"], ["--register-stage", "1"]],
                         ids=["write", "check", "register"])
def test_alias_shadowed_by_existing_region_id_preserves_catalog(alias_catalog, monkeypatch, capsys, args):
    mod, catalog = alias_catalog
    stage = mod.REPO / "plans/d67-etap1"
    stage.mkdir(parents=True)
    (stage / "queue.csv").write_text("tile,chain\na,DK65\n", encoding="utf-8")
    (stage / mod.MENU_TEXT.name).write_text(
        "stage,id,label,description\n1,a,Odcinek,Opis\n", encoding="utf-8"
    )
    scenes = mod.REPO / "scenes"
    (scenes / "a").mkdir(parents=True)
    for suffix in ("", "_Tile"):
        (scenes / "a" / f"World_a{suffix}.unity").write_text("%YAML 1.1", encoding="utf-8")
    monkeypatch.setattr(mod, "PLANS", stage.parent)
    monkeypatch.setattr(mod, "SCENES", scenes)
    catalog["aliases"] = [{"alias": "A", "region": "b"}]
    original = json.dumps(catalog).encode()
    mod.CATALOG.write_bytes(original)

    assert mod.main(args) == 1
    assert "alias 'A' -> 'b' is shadowed by canonical region id 'a'" in capsys.readouterr().out
    assert hashlib.sha256(mod.CATALOG.read_bytes()).digest() == hashlib.sha256(original).digest()
    assert not mod.CATALOG.with_suffix(".tmp").exists()


def test_stage_registration_needs_imported_scenes_and_routes(tmp_path, monkeypatch):
    mod = _module()
    path = tmp_path / "region_catalog.json"
    original = {"regions": [], "sets": []}
    path.write_text(json.dumps(original), encoding="utf-8")
    monkeypatch.setattr(mod, "CATALOG", path)
    monkeypatch.setattr(mod, "REGIONS", tmp_path / "regions")
    monkeypatch.setattr(mod, "SCENES", tmp_path / "scenes")
    monkeypatch.setattr(mod, "REPO", tmp_path)
    monkeypatch.setattr(mod, "DERIVED_SETS", {})
    mod.REGIONS.mkdir()

    with mod.MENU_TEXT.open(encoding="utf-8", newline="") as stream:
        rows = list(csv.DictReader(stream))
    expected_stages = {
        1: (14, {"DW669", "S8 i DW671"}),
        2: (13, {"DW678"}),
        3: (23, {"DK65"}),
        4: (8, {"DW676"}),
        5: (17, {"DK8"}),
        6: (21, {"DW670"}),
        7: (2, {"S19"}),
        8: (23, {"S8"}),
    }
    assert len(rows) == len({row["id"] for row in rows}) == len({row["label"] for row in rows})
    for stage, (count, groups) in expected_stages.items():
        stage_rows = [row for row in rows if int(row["stage"]) == stage]
        assert len(stage_rows) == count
        mocked_transit = stage_rows[0]["id"]
        last = stage_rows[-1]["id"]
        before = path.read_bytes()
        for row in stage_rows:
            rid = row["id"]
            scenes = mod.SCENES / rid
            scenes.mkdir(parents=True)
            (scenes / f"World_{rid}.unity").write_text("%YAML 1.1", encoding="utf-8")
            if rid != last:
                (scenes / f"World_{rid}_Tile.unity").write_text("%YAML 1.1", encoding="utf-8")
            folder = mod.REGIONS / rid
            folder.mkdir()
            (folder / "roads.graph.json").write_text('{"nodes":[{"id":1,"boundary":true}]}', encoding="utf-8")
            if rid != last:
                length = 200 if rid == mocked_transit else 500
                (folder / "route_start.json").write_text(
                    json.dumps({"graph_nodes": [1], "length_m": length}), encoding="utf-8")
        (mod.REGIONS / mocked_transit / "route_endpoints.json").write_text(
            '{"no_standalone_start":true}', encoding="utf-8")

        args = ["--register-stage", str(stage)]
        with pytest.raises(SystemExit, match=f"World_{last}_Tile"):
            mod.main(args)
        assert path.read_bytes() == before
        for suffix in ("_Tile", ""):
            scene = mod.SCENES / last / f"World_{last}{suffix}.unity"
            scene.write_bytes(b"")
            with pytest.raises(SystemExit, match=f"pusta.*{scene.name}"):
                mod.main(args)
            assert path.read_bytes() == before
            scene.write_text("%YAML 1.1", encoding="utf-8")
        with pytest.raises(SystemExit, match="route_start.json"):
            mod.main(args)
        assert path.read_bytes() == before

        (mod.REGIONS / last / "route_start.json").write_text('{"graph_nodes":[1],"length_m":500}', encoding="utf-8")
        if stage == 1:
            invalid = json.loads(before)
            invalid["aliases"] = [{"alias": "test-alias", "region": "unknown-region"}]
            invalid_bytes = json.dumps(invalid).encode("utf-8")
            path.write_bytes(invalid_bytes)
            assert mod.main(args) == 1
            assert path.read_bytes() == invalid_bytes

            # The alias is shadowed only once this registration adds the new IDs.
            invalid["aliases"] = [{"alias": last.upper(), "region": mocked_transit}]
            invalid_bytes = json.dumps(invalid).encode("utf-8")
            path.write_bytes(invalid_bytes)
            assert mod.main(args) == 1
            assert hashlib.sha256(path.read_bytes()).digest() == hashlib.sha256(invalid_bytes).digest()
            assert not path.with_suffix(".tmp").exists()

            # Stage registration satisfies a reference to a region it adds in this write.
            invalid["aliases"] = [{"alias": "test-alias", "region": last}]
            path.write_text(json.dumps(invalid), encoding="utf-8")
        assert mod.main(args) == 0
        after = path.read_bytes()
        entries = json.loads(after)["regions"][-count:]
        assert [r["id"] for r in entries] == [r["id"] for r in stage_rows]
        assert [r["label"] for r in entries] == [r["label"] for r in stage_rows]
        assert [r["description"] for r in entries] == [r["description"] for r in stage_rows]
        assert {r["stage"] for r in entries} == {stage}
        assert {r["group"] for r in entries} == groups
        assert [r["id"] for r in entries if r.get("noStart")] == [mocked_transit]
        if stage == 1:
            assert json.loads(after)["aliases"] == [{"alias": "test-alias", "region": last}]
        assert mod.main(args) == 0
        assert path.read_bytes() == after
    assert mod.main(["--check"]) == 0
