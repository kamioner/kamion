"""D22: the build_world stage profiler wraps existing generator functions and restores them (no Data/raw needed)."""

from __future__ import annotations

import importlib
import json
import sys
from contextlib import ExitStack
from pathlib import Path
from types import SimpleNamespace

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))

from qa import profile_build_world as PB  # noqa: E402


def _get(mod, attr):
    owner = importlib.import_module(mod)
    for part in attr.split("."):
        owner = getattr(owner, part)
    return owner


def test_every_stage_resolves_and_is_restored():
    before = {(m, a): _get(m, a) for m, a in PB.STAGES}
    with ExitStack() as patches:
        missing = PB.install(PB.STAGES, PB.StageTimings(), patches)
        assert missing == {}, missing                         # a renamed generator function shows up here
        assert all(getattr(_get(m, a), "__wrapped_stage__", None) is before[(m, a)] for m, a in PB.STAGES)
    assert all(_get(m, a) is before[(m, a)] for m, a in PB.STAGES)


@pytest.mark.parametrize(("failure", "exit_code"), [(None, 0), (RuntimeError, 1), (KeyboardInterrupt, 130)])
def test_json_reports_nested_stages_and_partial_run(monkeypatch, tmp_path, failure, exit_code):
    from roads import build_world, network, pipeline, profile
    from streetscape import far_field
    from terrain_mesh import conform

    elapsed = 0

    def advance(seconds):
        nonlocal elapsed
        elapsed += seconds

    def leaf():
        advance(2)
        if failure:
            raise failure("fixture")

    def child(seconds):
        advance(seconds)
        if seconds == 3:
            conform.tidy()
        return seconds + 1

    def parent():
        advance(7)
        assert network.assign_sides(3) == 4

    def build(region, *, out_root, verbose, route_graph):
        assert (region, out_root, verbose, route_graph) == ("fixture", tmp_path / "out", True, False)
        advance(2)
        pipeline.build()
        network.assign_sides(4)
        assert far_field.build_far_field(region) == {"tiers": {}}
        advance(2)

    stages = [("roads.pipeline", "build"), ("roads.network", "assign_sides"), ("terrain_mesh.conform", "tidy"),
              ("terrain_mesh.conform", "conform"), ("terrain_mesh.conform", "absent"), PB.FAR_FIELD]
    original_nmt = profile.load_heightfield
    original_far_field = far_field.build_far_field
    monkeypatch.setattr(pipeline, "build", parent)
    monkeypatch.setattr(network, "assign_sides", child)
    monkeypatch.setattr(conform, "tidy", leaf)
    monkeypatch.setattr(build_world, "build", build)
    monkeypatch.setattr(PB, "STAGES", stages)
    monkeypatch.setattr(PB, "time", SimpleNamespace(perf_counter=lambda: elapsed))
    output = tmp_path / "stages.json"
    monkeypatch.setattr(sys, "argv", ["profile", "--region", "fixture", "--nmt", "flat", "--skip-far-field",
                                      "--out-root", str(tmp_path / "out"), "--json", str(output),
                                      "--i-know-generated-is-dirtied"])
    assert PB.main() == exit_code
    report = json.loads(output.read_text(encoding="utf-8"))
    assert report["nmt"] == "flat" and report["skip_far_field"] is True and report["cprofile"] is False
    assert report["total_s"] == (14 if failure else 20)
    assert report["unprofiled_s"] == (2 if failure else 4)
    assert report["error"] == (f"{failure.__name__}: fixture" if failure else None)

    tree = report["stage_tree"]
    assert [(row["depth"], row["inclusive_s"], row["self_s"]) for row in tree] == (
        [(0, 12, 7), (1, 5, 3), (2, 2, 2)] + ([] if failure else [(0, 4, 4)]))
    assert tree[2]["path"] == ["roads.pipeline.build", "roads.network.assign_sides", "terrain_mesh.conform.tidy"]
    assert sum(row["self_s"] for row in tree) + report["unprofiled_s"] == report["total_s"]
    flat = {row["stage"]: row for row in report["stages"]}
    assert flat["roads.network.assign_sides"]["calls"] == (1 if failure else 2)
    assert flat["roads.network.assign_sides"]["total_s"] == (5 if failure else 9)

    status = report["stage_status"]
    assert status["terrain_mesh.conform.tidy"] == {"status": "reached"}
    assert status["terrain_mesh.conform.conform"] == {"status": "not_reached"}
    assert status["terrain_mesh.conform.absent"] == {"status": "unavailable", "reason": "attribute missing or not callable"}
    assert status["streetscape.far_field.build_far_field"] == {"status": "skipped"}
    assert pipeline.build is parent and network.assign_sides is child and conform.tidy is leaf
    assert far_field.build_far_field is original_far_field and profile.load_heightfield is original_nmt
