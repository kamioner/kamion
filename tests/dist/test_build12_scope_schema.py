"""Verify that the offline preflight enforces the build's stage-file schema."""
import importlib
import json
from pathlib import Path
from unittest.mock import Mock

import pytest


ROOT = Path(__file__).resolve().parents[2]
SCHEMA = "truck-sim-pl/build-regions/1"


@pytest.fixture
def preflight(monkeypatch):
    monkeypatch.syspath_prepend(str(ROOT / "scripts"))
    return importlib.import_module("build12-scope")


@pytest.mark.parametrize("stage, changed_stage", [(1, 1), (2, 2), (2, 1)])
@pytest.mark.parametrize("mode", ["scope", "reimport", "scenes"])
@pytest.mark.parametrize(
    "schema_fields",
    [{}, {"schema": "truck-sim-pl/build-regions/2"}, {"schema": SCHEMA.upper()}, {"Schema": SCHEMA}],
    ids=["missing", "other-version", "value-case", "field-case"],
)
def test_invalid_schema_stops_before_scope_resolution(
    preflight, tmp_path, monkeypatch, capsys, stage, changed_stage, mode, schema_fields
):
    file_name = f"Data/build_regions.d67-etap{changed_stage}.json"
    for number in range(1, stage + 1):
        path = tmp_path / f"Data/build_regions.d67-etap{number}.json"
        path.parent.mkdir(exist_ok=True)
        fields = schema_fields if number == changed_stage else {"schema": SCHEMA}
        path.write_text(json.dumps({**fields, "regions": ["knyszyn"]}), encoding="utf-8")
    monkeypatch.setattr(preflight, "ROOT", tmp_path)
    mocks = [
        (preflight, "tiles"),
        (preflight.cbs.pw, "resolve_regions"),
        (preflight, "reimport_errors"),
        (preflight.cbs, "check"),
    ]
    for module, name in mocks:
        monkeypatch.setattr(module, name, Mock(return_value=[]))
    monkeypatch.setattr("sys.argv", ["build12-scope.py", "--stage", str(stage), "--mode", mode])

    assert preflight.main() == 2
    result = capsys.readouterr()
    assert not result.out
    failure, = result.err.splitlines()
    assert file_name in failure and "schema" in failure and SCHEMA in failure
    for module, name in mocks:
        getattr(module, name).assert_not_called()


@pytest.mark.parametrize("stage, count", [(1, 68), (2, 81)])
def test_valid_schema_preserves_region_arguments(preflight, stage, count):
    plan = preflight.scope(stage)
    stage_1_tokens = json.loads((ROOT / "Data/build_regions.d67-etap1.json").read_text(
        encoding="utf-8-sig"))["regions"]
    stage_file = f"Data/build_regions.d67-etap{stage}.json"
    stage_tokens = json.loads((ROOT / stage_file).read_text(encoding="utf-8-sig"))["regions"]
    prefix = stage_1_tokens if stage == 2 else []

    assert plan["errors"] == []
    assert len(plan["regionIds"]) == plan["expectedCount"] == count
    assert plan["regionsFile"] == stage_file
    assert plan["regionsArgument"] == ",".join(prefix)
    assert plan["spec"] == ",".join(prefix + stage_tokens)
    if stage == 2:
        assert plan["regionIds"][:68] == preflight.scope(1)["regionIds"]


# Driving order from the 45-tile Tykocin audit, independent of the build queues.
LOOP = [
    "bialystok-industrial-c", "bialystok-maczka", "bialystok-kleeberga", "bialystok-knyszynska",
    *(f"dk65-{i:02}" for i in range(1, 12)),
    "knyszyn-s", "knyszyn", "knyszyn-w",
    *(f"dw671-tykocin-{i:02}" for i in range(1, 10)),
    "tykocin", "dw671-jezewo-03", "dw671-jezewo-02", "dw671-jezewo-01", "s8-11", "s8-12",
    *(f"s8-{i:02}" for i in range(10, 0, -1)),
    "dk8-s8-jeroniki", "bialystok-porosly",
]


@pytest.mark.parametrize("stage", [1, 2])
def test_expanded_scope_includes_tykocin_loop(preflight, stage):
    plan = preflight.scope(stage)
    catalog = json.loads(preflight.cbs.pw.REGION_CATALOG.read_text(encoding="utf-8-sig"))
    registered = [row["id"] for row in catalog["regions"]]
    assert not plan["errors"]
    assert len(set(LOOP)) == len(LOOP) == 45
    assert set(LOOP) <= set(plan["regionIds"])
    assert all(registered.count(tile) == 1 for tile in plan["regionIds"])


@pytest.mark.parametrize("stage", [1, 2])
def test_scope_rejects_missing_s8_12(preflight, monkeypatch, stage):
    original = preflight.tokens
    monkeypatch.setattr(preflight, "tokens", lambda n: [t for t in original(n) if t != "s8-12"])
    plan = preflight.scope(stage)
    assert "s8-12" not in plan["regionIds"]
    assert "Brak w zakresie: s8-12" in plan["errors"]
