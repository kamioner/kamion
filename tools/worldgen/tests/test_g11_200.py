"""B-200: exercise the CLI with in-memory modules and a deterministic clock."""

import json
import sys
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import Mock

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from qa import profile_build_world as pb  # noqa: E402


@pytest.mark.parametrize("skip", [False, True])
@pytest.mark.parametrize("fail", [False, True])
def test_stage_report(tmp_path, monkeypatch, skip, fail):
    stages = SimpleNamespace(leaf=lambda: None, unused=lambda: None)

    def child():
        stages.leaf()
        if fail:
            raise ValueError("stop")

    def parent():
        stages.child()
        stages.child()

    stages.parent = parent
    stages.child = child
    originals = vars(stages).copy()
    terrain = SimpleNamespace(load_heightfield=object())
    far = SimpleNamespace(build_far_field=lambda: None)
    loader, builder = terrain.load_heightfield, far.build_far_field

    def simulate(*args, **kwargs):
        assert (far.build_far_field is not builder) == skip
        assert terrain.load_heightfield is not loader
        stages.parent()

    modules = {"sample": stages, "roads": SimpleNamespace(
        profile=terrain, build_world=SimpleNamespace(build=simulate)),
        "streetscape": SimpleNamespace(far_field=far)}
    for name, module in modules.items():
        monkeypatch.setitem(sys.modules, name, module)
    monkeypatch.setattr(pb, "STAGES", [("sample", name) for name in originals])
    monkeypatch.setattr(pb, "TIMES", {"previous": [1, 1.0]})
    ticks = [0, 1, 2, 3, 4, 5] + ([] if fail else [6, 7, 8, 10]) + [12, 14]
    monkeypatch.setattr(pb, "time", SimpleNamespace(perf_counter=iter(ticks).__next__))
    output = tmp_path / "report.json"
    monkeypatch.setattr(sys, "argv", ["profile", "--region", "test", "--out-root", str(tmp_path),
                                     "--json", str(output), "--nmt", "flat", "--i-know-generated-is-dirtied"]
                        + (["--skip-far-field"] if skip else []))
    with monkeypatch.context() as scope:
        scope.setattr(sys, "stdout", Mock())
        assert pb.main() == int(fail)
    report = json.loads(output.read_text(encoding="utf-8"))
    print(report)
    assert vars(stages) == originals
    assert terrain.load_heightfield is loader
    assert far.build_far_field is builder
    assert report["skip_far_field"] is skip
    assert report["region"] == "test" and report["nmt"] == "flat"
    assert report["error"] == ("ValueError: stop" if fail else None)
    assert report["total_s"] == 14
    assert report["unreached"] == ["sample.unused"]
    rows = {r["stage"]: r for r in report["stages"]}
    assert set(rows) == {"sample.parent", "sample.child", "sample.leaf"}
    root, nested, leaf = (rows["sample." + key] for key in ("parent", "child", "leaf"))
    assert root["total_s"] == 11 and root["share"] == round(11 / 14, 4)
    assert nested["calls"] == leaf["calls"] == (1 if fail else 2)
    assert nested["total_s"] == (3 if fail else 7)
    assert leaf["self_s"] == leaf["total_s"] == leaf["calls"]
    for row, direct in [(root, nested), (nested, leaf)]:
        assert row["children"] == {direct["stage"]: {"calls": direct["calls"], "total_s": direct["total_s"]}}
        assert row["self_s"] + direct["total_s"] == row["total_s"]
    assert leaf["children"] == {}


def test_shared_child_is_charged_to_its_caller(monkeypatch):
    monkeypatch.setattr(pb, "TIMES", {})
    ticks = iter([0, 1, 3, 5, 6, 7, 11, 12])
    monkeypatch.setattr(pb, "time", SimpleNamespace(perf_counter=ticks.__next__))
    shared = pb._wrap("shared", lambda: None)
    for name in ("left", "right"):
        pb._wrap(name, shared)()
    rows = {r["stage"]: r for r in pb._rows(12)}
    assert rows["shared"]["total_s"] == 6
    for name, own, elapsed in [("left", 3, 2), ("right", 2, 4)]:
        assert rows[name]["self_s"] == own
        assert rows[name]["children"] == {"shared": {"calls": 1, "total_s": elapsed}}
