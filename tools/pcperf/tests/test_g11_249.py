"""B-249: zgodność podsumowania playera z tym samym frames.csv."""
import json

import pytest

from test_pc_metrics import DEV_GPU, make_run, pm, steady


@pytest.fixture
def capture(tmp_path):
    directory = make_run(tmp_path, steady(6000, 15.0), **DEV_GPU)
    data = json.loads((directory / "run.json").read_bytes())
    data["inGame"].update(samples=5666, p50Ms=15, p95Ms=15, p99Ms=15)

    def evaluate(*args):
        (directory / "run.json").write_text(json.dumps(data), encoding="utf-8")
        code = pm.main([str(directory), "--class", "zalecany", *args])
        report = json.loads((directory / "pc-report.json").read_bytes())
        return code, report

    return data, evaluate


@pytest.mark.parametrize("field,value", [
    ("samples", 5665), ("p50Ms", 14.989), ("p95Ms", 15.011), ("p99Ms", 16),
])
def test_conflict_replaces_pass(capture, field, value):
    data, evaluate = capture
    code, before = evaluate()
    assert code == 0 and before["verdict"] == "PASS" and before["gate_eligible"]
    assert before["cross_check"]["ok"]
    data["inGame"][field] = value
    code, after = evaluate()
    assert after["metrics"] == before["metrics"]
    assert not after["cross_check"]["ok"]
    assert (code, after["verdict"], after["gate_eligible"]) == (2, "INVALID", False)
    assert any(f"inGame.{field}" in reason for reason in after["invalid_reasons"])


def test_legacy_without_summary(capture):
    data, evaluate = capture
    del data["inGame"]
    code, report = evaluate()
    assert report["cross_check"] is None
    assert code == 0 and report["verdict"] == "PASS" and report["gate_eligible"]


def test_override_checks_original_window(capture):
    data, evaluate = capture
    data["inGame"]["p95Ms"] = 15.009
    code, report = evaluate("--warmup", "10")
    assert report["metrics"]["frames_window"] != 5666
    assert code == 0 and report["gate_eligible"] and report["cross_check"]["ok"]
    data["inGame"]["samples"] -= 1
    code, report = evaluate("--warmup", "10")
    assert code == 2 and not report["gate_eligible"]
