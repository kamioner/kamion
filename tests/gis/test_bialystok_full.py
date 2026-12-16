"""City footprint from the S25 PRG plan, including the three stage 4 tiles."""
import csv
import json
import runpy
from pathlib import Path
from unittest.mock import Mock

import pytest

ROOT = Path(__file__).resolve().parents[2]
CITY = ROOT / "Data/build_regions.bialystok-full.json"
CAT = ROOT / "game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json"


def test_city_membership_and_seams(tmp_path):
    export = runpy.run_path(str(ROOT / "scripts/export-bialystok-seams.py"))
    registry = export["REGIONS"]
    city = json.loads(CITY.read_text(encoding="utf-8"))
    catalog = json.loads(CAT.read_text(encoding="utf-8"))
    active, pending = city["regions"], city["candidates"]
    ids = {r["id"] for r in catalog["regions"]}
    assert len(active + pending) == len(set(active + pending))
    assert set(active) <= ids and ids.isdisjoint(pending)
    assert [r["id"] for r in catalog["candidates"]] == pending
    assert {"dw676-suprasl-01", "dw676-suprasl-02", "dw676-suprasl-03"} <= set(active + pending)
    assert {r for r in registry if r.startswith("bialystok-")} <= set(active + pending)
    for r in catalog["candidates"]:
        assert r["description"].strip()
        if not r["stage"]:
            assert registry[r["id"]].title == r["label"]
    for rid in active:
        assert (ROOT / "Data/Regions" / rid / "generated/world_manifest.json").stat().st_size
    # Exercise the same CSV writer as the CLI without modifying tracked data.
    refresh = "wgpy.cmd scripts/export-bialystok-seams.py"
    regenerated = tmp_path / export["OUT"].name
    export["export_csv"](city, regenerated)
    assert export["OUT"].read_text(encoding="utf-8") == regenerated.read_text(encoding="utf-8"), refresh
    with export["OUT"].open(encoding="utf-8") as stream:
        rows = list(csv.reader(stream))[1:]
    # Graph availability alone does not establish a drivable portal.
    for a, _, b, status, missing in rows:
        assert status == "UNVERIFIED"
        graphs = (ROOT / "Data/Regions" / rid / "roads.graph.json" for rid in (a, b))
        assert missing.split() == [g.parent.name for g in graphs if not g.is_file() or not g.stat().st_size]


def test_city_registration_requires_manifest_and_both_scenes(tmp_path):
    sync = runpy.run_path(str(ROOT / "scripts/export-region-catalog.py"))["sync_city"]
    sync.__globals__.update(REGIONS=tmp_path, SCENES=tmp_path)
    rid = "bialystok-bagnowka"
    variant = dict(regions=[], candidates=[rid])
    cat = dict(regions=[])
    for name in ("generated/world_manifest.json", f"World_{rid}.unity", f"World_{rid}_Tile.unity"):
        with pytest.raises(SystemExit, match="missing or empty"):
            sync(cat, variant, [rid])
        assert not cat["regions"] and not variant["regions"]
        path = tmp_path / rid / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text(json.dumps({"region": rid}) if name.endswith(".json") else "%YAML 1.1", encoding="utf-8")
    manifest = tmp_path / rid / "generated/world_manifest.json"
    for content, reason in [
        ("{", "invalid JSON"),
        ("[]", "JSON object"),
        ("{}", "region"),
        ('{"region":"other"}', "other"),
    ]:
        manifest.write_text(content, encoding="utf-8")
        with pytest.raises(SystemExit, match=rf"{rid}: world_manifest\.json.*{reason}"):
            sync(cat, variant, [rid])
        assert cat == dict(regions=[])
        assert variant == dict(regions=[], candidates=[rid])
    manifest.write_text(json.dumps({"region": rid}), encoding="utf-8")
    sync(cat, variant, [rid])
    assert variant == dict(regions=[rid], candidates=[])
    assert cat["regions"][0]["id"] == rid and not cat["candidates"]


@pytest.mark.parametrize("schema", [None, "truck-sim-pl/build-regions/999"])
def test_invalid_schema_stops_before_reading_tiles(schema):
    export = runpy.run_path(str(ROOT / "scripts/export-bialystok-seams.py"))
    plan = {} if schema is None else {"schema": schema}
    output = Mock()
    with pytest.raises(ValueError, match="schema"):
        export["export_csv"](plan, output)
    output.open.assert_not_called()


@pytest.mark.parametrize("field", ["regions", "candidates"])
@pytest.mark.parametrize("value", [..., None, "", "abc", [None], [" "], ["unknown-tile"]])
def test_seam_invalid_ids_preserve_csv(tmp_path, field, value):
    export = runpy.run_path(str(ROOT / "scripts/export-bialystok-seams.py"))
    plan = dict(schema="truck-sim-pl/build-regions/1", regions=[], candidates=[])
    if value is ...:
        del plan[field]
    else:
        plan[field] = value
    output = tmp_path / "seams.csv"
    output.write_bytes(b"previous export\n")
    with pytest.raises(ValueError, match=field):
        export["export_csv"](plan, output)
    assert output.read_bytes() == b"previous export\n"


@pytest.mark.parametrize("empty_first", [True, False])
def test_duplicate_candidates_preserves_csv(tmp_path, empty_first):
    export = runpy.run_path(str(ROOT / "scripts/export-bialystok-seams.py"))
    output = tmp_path / "seams.csv"
    export["export_plan"](CITY, output)
    previous = output.read_bytes()
    plan = json.loads(CITY.read_bytes())
    values = [[], plan.pop("candidates")]
    if not empty_first:
        values.reverse()
    fields = "".join(',"candidates":' + json.dumps(value) for value in values)
    path = tmp_path / CITY.name
    path.write_text(json.dumps(plan)[:-1] + fields + "}", encoding="utf-8")
    with pytest.raises(ValueError, match="duplicate JSON key 'candidates'") as error:
        export["export_plan"](path, output)
    assert str(path) in str(error.value)
    assert output.read_bytes() == previous


@pytest.mark.parametrize("broken", [
    b"{", b"\xff", b"null", b"{}", b"[]",
    b'{"nodes": []}', b'{"edges": []}',
    b'{"nodes": {}, "edges": []}', b'{"nodes": [], "edges": null}',
])
def test_seam_graph_json_preserves_csv(tmp_path, broken):
    export = runpy.run_path(str(ROOT / "scripts/export-bialystok-seams.py"))
    export["seams"].__globals__["ROOT"] = tmp_path
    plan = json.loads(CITY.read_bytes())
    rid = "bialystok-bagnowka"
    graph = tmp_path / "Data/Regions" / rid / "roads.graph.json"
    graph.parent.mkdir(parents=True)
    output = tmp_path / "seams.csv"

    graph.touch()
    empty = list(export["seams"](plan))
    assert len(empty) == 49
    assert sum(rid in row[4].split() for row in empty) == 4

    graph.write_bytes(b'{"nodes": [], "edges": []}')
    export["export_csv"](plan, output)
    previous = output.read_bytes()
    rows = list(csv.reader(previous.decode().splitlines()))[1:]
    assert len(rows) == 49
    assert all(status == "UNVERIFIED" and rid not in missing.split()
               for _, _, _, status, missing in rows)

    graph.write_bytes(broken)
    with pytest.raises(ValueError, match=rid) as error:
        export["export_csv"](plan, output)
    assert str(graph) in str(error.value)
    assert output.read_bytes() == previous


@pytest.mark.parametrize("key, other", [("nodes", "edges"), ("edges", "nodes")])
@pytest.mark.parametrize("first, last", [("null", "[]"), ("[]", "null")])
def test_duplicate_graph_key_preserves_csv(tmp_path, key, other, first, last):
    export = runpy.run_path(str(ROOT / "scripts/export-bialystok-seams.py"))
    export["seams"].__globals__["ROOT"] = tmp_path
    rid = "bialystok-bagnowka"
    graph = tmp_path / "Data/Regions" / rid / "roads.graph.json"
    graph.parent.mkdir(parents=True)
    graph.write_text(f'{{"{key}": {first}, "{other}": [], "{key}": {last}}}', encoding="utf-8")
    output = tmp_path / "seams.csv"
    output.write_bytes(b"previous")
    with pytest.raises(ValueError, match=f"duplicate JSON key '{key}'") as error:
        export["export_csv"](json.loads(CITY.read_bytes()), output)
    assert rid in str(error.value) and str(graph) in str(error.value)
    assert output.read_bytes() == b"previous"


def test_seam_export_csv(tmp_path):
    export = runpy.run_path(str(ROOT / "scripts/export-bialystok-seams.py"))
    plan = json.loads(CITY.read_bytes())
    output = tmp_path / "seams.csv"
    export["export_csv"](plan, output)
    assert output.read_bytes().splitlines()[1:] == [
        ",".join(row).encode() for row in export["seams"](plan)
    ]
    plan["candidates"] = []
    path = tmp_path / CITY.name
    path.write_text(json.dumps(plan), encoding="utf-8")
    export["export_plan"](path, output)
    assert output.read_bytes() == b"tile,side,neighbor,route_status,missing_graphs\n"


@pytest.mark.parametrize("index", range(4))
def test_boolean_bbox_preserves_csv(monkeypatch, tmp_path, index):
    from types import SimpleNamespace

    export = runpy.run_path(str(ROOT / "scripts/export-bialystok-seams.py"))
    rid = "test-tile"
    bbox = [0, 0, 1, 1]
    monkeypatch.setitem(export["REGIONS"], rid, SimpleNamespace(bbox=bbox))
    plan = dict(schema="truck-sim-pl/build-regions/1", regions=[rid], candidates=[])
    output = tmp_path / "seams.csv"
    export["export_csv"](plan, output)
    output.write_bytes(b"previous export\n")
    bbox[index] = bool(bbox[index])
    with pytest.raises(ValueError, match=rid):
        export["export_csv"](plan, output)
    assert output.read_bytes() == b"previous export\n"


@pytest.mark.parametrize("bbox", [
    (float("-inf"), 0, 1, 1),
    (0, float("nan"), 1, 1),
    (0, 0, float("inf"), 1),
    (0, 0, 1, float("inf")),
    (1, 0, 1, 1),
    (2, 0, 1, 1),
    (0, 1, 1, 1),
    (0, 2, 1, 1),
])
def test_invalid_bbox_stops_even_without_pairs(monkeypatch, bbox):
    from types import SimpleNamespace

    export = runpy.run_path(str(ROOT / "scripts/export-bialystok-seams.py"))
    rid = "bialystok-bagnowka"
    monkeypatch.setitem(export["REGIONS"], rid, SimpleNamespace(bbox=bbox))
    plan = dict(schema="truck-sim-pl/build-regions/1", regions=[rid], candidates=[])
    output = Mock()
    with pytest.raises(ValueError, match=rid):
        export["export_csv"](plan, output)
    output.open.assert_not_called()


@pytest.fixture
def city_menu(tmp_path):
    sync = runpy.run_path(str(ROOT / "scripts/export-region-catalog.py"))["sync_city"]
    menu = tmp_path / "menu.csv"
    sync.__globals__.update(MENU_TEXT=menu, REGIONS=tmp_path, SCENES=tmp_path)

    def prepare(rows, header="stage,id,label,description"):
        menu.write_text(header + "\n" + rows, encoding="utf-8", newline="")
        return sync

    return prepare


def test_city_duplicate_plan_candidate(city_menu):
    rid = "bialystok-bagnowka"
    sync = city_menu(f"0,{rid},A,D\n")
    cat = dict(regions=[], candidates=[])
    variant = dict(regions=[], candidates=[rid, rid])
    with pytest.raises(SystemExit, match=rf"{rid}.*variant\.candidates\[0\].*variant\.candidates\[1\]"):
        sync(cat, variant, [])
    assert cat == dict(regions=[], candidates=[])
    assert variant == dict(regions=[], candidates=[rid, rid])


@pytest.mark.parametrize("header,rows,missing", [
    ("stage,id,label", "0,bialystok-bagnowka,A\n", "description"),
    ("description", "", "id, stage, label"),
])
def test_city_menu_missing_columns(city_menu, header, rows, missing):
    rid = "bialystok-bagnowka"
    sync = city_menu(rows, header=header)
    cat = dict(regions=[], candidates=[{"id": rid}])
    variant = dict(regions=[], candidates=[rid])
    with pytest.raises(SystemExit, match=rf"menu\.csv: missing columns: {missing}$"):
        sync(cat, variant, [])
    assert cat == dict(regions=[], candidates=[{"id": rid}])
    assert variant == dict(regions=[], candidates=[rid])


def test_city_menu_reordered_columns(city_menu):
    rid = "bialystok-bagnowka"
    sync = city_menu(f"Opis,A,{rid},0\n", header="description,label,id,stage")
    cat = dict(regions=[], candidates=[])
    sync(cat, dict(regions=[], candidates=[rid]), [])
    assert cat["candidates"][0]["description"] == "Opis"


def test_city_menu_missing_row(city_menu):
    rid = "bialystok-bagnowka"
    sync = city_menu("")
    cat = dict(regions=[], candidates=[{"id": rid}])
    variant = dict(regions=[], candidates=[rid])
    with pytest.raises(SystemExit, match=rf"{rid}: missing row in menu\.csv"):
        sync(cat, variant, [])
    assert cat == dict(regions=[], candidates=[{"id": rid}])
    assert variant == dict(regions=[], candidates=[rid])


@pytest.mark.parametrize("labels", ["AB", "BA"])
def test_city_menu_duplicate_header(city_menu, labels):
    rid = "bialystok-bagnowka"
    sync = city_menu(f"0,{rid},{labels[0]},{labels[1]},D\n", header="stage,id,label,label,description")
    cat = dict(regions=[], candidates=[{"id": rid}])
    variant = dict(regions=[], candidates=[rid])
    with pytest.raises(SystemExit, match=r"menu\.csv.*\blabel\b"):
        sync(cat, variant, [])
    assert cat == dict(regions=[], candidates=[{"id": rid}])
    assert variant == dict(regions=[], candidates=[rid])


@pytest.mark.parametrize("labels", ["AB", "BA"])
def test_city_menu_duplicate(city_menu, labels):
    rid = "bialystok-bagnowka"
    sync = city_menu("0,other,X,D\n" + "".join(f"0,{rid},{label},D\n" for label in labels))
    cat = dict(regions=[], candidates=[{"id": rid}])
    variant = dict(regions=[], candidates=[rid])
    with pytest.raises(SystemExit, match=rf"{rid}.*\b3\b.*\b4\b"):
        sync(cat, variant, [])
    assert cat == dict(regions=[], candidates=[{"id": rid}])
    assert variant == dict(regions=[], candidates=[rid])


@pytest.mark.parametrize("rid,stage", [
    ("bialystok-bagnowka", "-1"), ("bialystok-bagnowka", "4"),
    ("bialystok-bagnowka", "abc"), ("dw676-suprasl-01", "0"),
])
def test_city_menu_invalid_stage_before_registration(city_menu, rid, stage, tmp_path):
    first = "dw676-suprasl-02"
    sync = city_menu(f"4,{first},A,D\n{stage},{rid},B,D\n")
    folder = tmp_path / first
    (folder / "generated").mkdir(parents=True)
    (folder / "generated/world_manifest.json").write_text(json.dumps({"region": first}))
    for suffix in ("", "_Tile"):
        (folder / f"World_{first}{suffix}.unity").write_text("%YAML")
    cat = dict(regions=[])
    variant = dict(regions=[], candidates=[first, rid])
    with pytest.raises(SystemExit, match=rf"{rid}.*{stage}"):
        sync(cat, variant, [first])
    assert cat == dict(regions=[])
    assert variant == dict(regions=[], candidates=[first, rid])


@pytest.mark.parametrize("rid,stage,group", [
    ("bialystok-bagnowka", 0, "Białystok"),
    ("dw676-suprasl-01", 4, "DW676"),
])
def test_city_menu_single(city_menu, rid, stage, group):
    sync = city_menu(f"{stage},{rid},A,D\n")
    cat = dict(regions=[])
    sync(cat, dict(regions=[], candidates=[rid]), [])
    assert cat["candidates"] == [dict(id=rid, label="A", description="D", stage=stage, group=group)]


def test_city_menu_extra_field(city_menu):
    rid = "bialystok-bagnowka"
    sync = city_menu(f"0,other,X,D\n0,{rid},A,opis,druga czesc\n")
    cat = dict(regions=[], candidates=[{"id": rid}])
    variant = dict(regions=[], candidates=[rid])
    with pytest.raises(SystemExit, match=rf"menu\.csv.*line 3\b.*{rid}.*extra"):
        sync(cat, variant, [])
    assert cat == dict(regions=[], candidates=[{"id": rid}])
    assert variant == dict(regions=[], candidates=[rid])


def test_city_menu_quoted_comma(city_menu):
    rid = "bialystok-bagnowka"
    sync = city_menu(f'0,other,X,D,extra\n0,{rid},A,"opis,druga czesc"\n')
    cat = dict(regions=[], candidates=[])
    sync(cat, dict(regions=[], candidates=[rid]), [])
    assert cat["candidates"][0]["description"] == "opis,druga czesc"


def test_city_menu_unclosed_description(city_menu):
    rid = "bialystok-bagnowka"
    sync = city_menu(f'{rid},0,A,"opis\ninny,0,B,tekst\n', header="id,stage,label,description")
    cat = dict(regions=[], candidates=[{"id": rid}])
    variant = dict(regions=[], candidates=[rid])
    with pytest.raises(SystemExit, match=r"menu\.csv: line 2\b.*CSV"):
        sync(cat, variant, [])
    assert cat == dict(regions=[], candidates=[{"id": rid}])
    assert variant == dict(regions=[], candidates=[rid])


def test_city_menu_multiline_description(city_menu):
    rid = "bialystok-bagnowka"
    sync = city_menu(f'0,{rid},A,"opis,\ndruga czesc"\n0,inny,B,tekst\n')
    cat = dict(regions=[], candidates=[])
    sync(cat, dict(regions=[], candidates=[rid]), [])
    assert cat["candidates"][0]["description"] == "opis,\ndruga czesc"
