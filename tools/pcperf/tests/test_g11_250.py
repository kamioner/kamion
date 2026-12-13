"""B-250 — syntetyczne dane w katalogu tymczasowym."""

import json
import sys
from pathlib import Path

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import memory_windows as windows
import pc_metrics as pm


@pytest.fixture
def capture(tmp_path):
    (tmp_path / "run.json").write_text(json.dumps({
        "format": pm.RUN_FORMAT, "options": {"warmupSeconds": 3},
    }), encoding="utf-8")
    (tmp_path / "process.csv").write_text(
        ",".join(pm.PROCESS_HEADER) + "\n1,700,900,100,0,,\n3,600,650,200,0,,\n4,500,550,450,0,,\n",
        encoding="utf-8",
    )
    (tmp_path / "memory.csv").write_text(
        ",".join(pm.MEMORY_HEADER) + "\n1,500,700,20,30,40,0\n3,300,400,20,30,40,0\n",
        encoding="utf-8",
    )
    return tmp_path


def test_cli_peaks(capture, capsys):
    assert windows.main([str(capture)]) == 0
    data = json.loads(capsys.readouterr().out)
    baseline = pm.analyze(pm.load_run(capture))
    assert data["warmup_s"] == baseline["warmup_s"] == 3
    process = data["process.csv"]
    assert process["private_mb"] == {
        "full": {"value_mb": 900, "t_s": 1},
        "after_warmup": {"value_mb": 650, "t_s": 3},
    }
    for key in ("full", "after_warmup"):
        assert process["gpu_dedicated_mb"][key] == {"value_mb": 450, "t_s": 4}
    for key in ("private_mb", "gpu_dedicated_mb"):
        assert process[key]["full"]["value_mb"] == baseline["process"][key]["peak"]
    assert data["memory.csv"]["allocated_mb"]["after_warmup"] == {"value_mb": 300, "t_s": 3}
    assert data["memory.csv"]["mono_heap_mb"]["full"]["t_s"] == 1


def test_empty_and_default(capture):
    run = pm.load_run(capture)
    run.run["options"] = {}
    data = windows.report(run)
    assert data["warmup_s"] == 5
    for source in ("process.csv", "memory.csv"):
        assert all(m["after_warmup"] == "UNVERIFIED" for m in data[source].values())
    assert windows.report(run, 0)["process.csv"]["private_mb"]["after_warmup"]["value_mb"] == 900


def test_missing_samples(capture):
    (capture / "process.csv").write_text(",".join(pm.PROCESS_HEADER) + "\n,2,900,,,,\n3,2,0,,,,\n")
    data = windows.report(pm.load_run(capture))["process.csv"]
    assert data["private_mb"]["full"] == {"value_mb": 900, "t_s": "UNVERIFIED"}
    assert data["private_mb"]["after_warmup"] == {"value_mb": 0, "t_s": 3}
    assert data["gpu_dedicated_mb"] == dict(full="UNVERIFIED", after_warmup="UNVERIFIED")
