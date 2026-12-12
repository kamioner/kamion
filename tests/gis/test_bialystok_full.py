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


def test_city_membership_and_seams():
    export = runpy.run_path(str(ROOT / "scripts/export-bialystok-seams.py"))
    registry = export["REGIONS"]
    city = json.loads(CITY.read_text(encoding="utf-8"))
    catalog = json.loads(CAT.read_text(encoding="utf-8"))
    active, pending = city["regions"], city["candidates"]
    ids = {r["id"] for r in catalog["regions"]}
    assert len(active + pending) == len(set(active + pending)) == 41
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
    with export["OUT"].open(encoding="utf-8") as stream:
        assert list(csv.reader(stream))[1:] == [list(row) for row in export["seams"](city)]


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
