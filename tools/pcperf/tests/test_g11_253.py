"""B-253. Wszystkie wartości pomiarów są syntetyczne."""

import json
from pathlib import Path
import subprocess
import sys

import pytest


CLI = Path(__file__).resolve().parents[1] / "sweep" / "compare_runs.py"


def save(folder, p95, *, machine="lab", scene="test", route_s="300", api="D3D11",
         report_api=None, **changes):
    folder.mkdir()
    display = dict(width=1920, height=1080, qualityName="High", fullScreenMode="FullScreenWindow",
                   targetFrameRate=60, vSyncCount=0)
    display.update(changes)
    meta = dict(machine=machine, arguments=["-scene", scene, "-route_s", route_s])
    run = dict(system=dict(graphicsApi=api), display=display)
    report = dict(run, system=dict(graphicsApi=report_api or api), metrics=dict(frame_ms=dict(p95=p95)))
    for name, data in (("pc-metrics-meta", meta), ("run", run), ("pc-report", report)):
        (folder / f"{name}.json").write_text(json.dumps(data), encoding="utf-8-sig")


def compare(tmp_path, code, **changes):
    save(tmp_path / "A", 18.5)
    save(tmp_path / "B", changes.pop("p95", 16), **changes)
    proc = subprocess.run([sys.executable, str(CLI), "A", "B", "--change", "build"],
                          cwd=tmp_path, capture_output=True, text=True)
    print(proc.stdout.strip())
    assert proc.returncode == code, proc.stderr
    result = json.loads(proc.stdout)
    assert result["change"] == "build"
    if code:
        assert "delta_p95_ms" not in result
    return result


def test_b_minus_a(tmp_path):
    result = compare(tmp_path, 0, api="Direct3D 11.0")
    assert result["status"] == "OK"
    assert result["delta_p95_ms"] == -2.5


@pytest.mark.parametrize("field,changes", [
    ("route.scene", dict(scene="other")),
    ("route.route_s", dict(route_s="1500")),
    ("graphicsApi", dict(api="D3D12")),
    ("width", dict(width=1280)),
    ("height", dict(height=720)),
    ("qualityName", dict(qualityName="Low")),
    ("targetFrameRate", dict(targetFrameRate=30)),
    ("vSyncCount", dict(vSyncCount=1)),
    ("machine", dict(machine="lab2")),
    ("fullScreenMode", dict(fullScreenMode="Windowed")),
])
def test_mismatch(tmp_path, field, changes):
    result = compare(tmp_path, 1, **changes)
    assert result["status"] == "MISMATCH"
    assert list(result["differences"]) == [field]


@pytest.mark.parametrize("changes", [
    dict(p95=None), dict(p95=float("nan")), dict(p95=True), dict(route_s=""),
    dict(api=None), dict(report_api="D3D12"), dict(vSyncCount=None), dict(width=False),
])
def test_unverified(tmp_path, changes):
    result = compare(tmp_path, 2, **changes)
    assert result["status"] == "UNVERIFIED"
    assert list(result["errors"]) == ["B"]
