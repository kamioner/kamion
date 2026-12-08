import csv
import json
import os
import subprocess
import sys
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[3]
ANALYZER = REPO / "tools/pcperf/sweep/analyze.py"
HISTORICAL_WINDOWS = REPO / "docs/reports/data/pc-budget-s23/contention.json"
TIMESTAMPS = (
    "20261117-024059",
    "20261117-024100",
    "20261117-034059",
    "20261117-034100",
    "20261217-024100",
)


@pytest.fixture
def series(tmp_path):
    for tier in ("Low", "Medium", "High", "Ultra"):
        for index, timestamp in enumerate(TIMESTAMPS):
            run = tmp_path / "runs" / f"point-{index}__unc-{tier}"
            run.mkdir(parents=True)
            (run / "pc-metrics-meta.json").write_text(json.dumps({"timestamp": timestamp}), encoding="utf-8")
            report = {
                "display": {"qualityName": tier},
                "metrics": {
                    "frame_ms": {"p50": 2 + index, "p95": 3 + index, "p99": 4 + index},
                    "cpu_main_ms": {"p50": 1 + index},
                    "draw_calls": {"p50": 100 + index ** 2, "p95": 101 + index ** 2},
                    "tris": {"p50": 100000 + 1000 * index, "p95": 100001 + 1000 * index},
                },
                "verdict": "NO_BUDGET",
            }
            (run / "pc-report.json").write_text(json.dumps(report), encoding="utf-8")
    return tmp_path


def analyze(series, *args):
    return subprocess.run(
        [sys.executable, "-B", str(ANALYZER), str(series), *args],
        capture_output=True, text=True, encoding="utf-8",
        env={**os.environ, "PYTHONIOENCODING": "utf-8"},
    )


def high_rows(series):
    with (series / "summary.csv").open(newline="", encoding="utf-8") as file:
        return [row for row in csv.DictReader(file) if row["tier"] == "High"]


def test_source_dates_and_boundaries(series):
    result = analyze(series, "--contention-file", str(HISTORICAL_WINDOWS))
    assert result.returncode == 0, result.stderr
    rows = high_rows(series)
    assert [row["start"] for row in rows] == [
        "2026-11-17 02:40:59",
        "2026-11-17 02:41:00",
        "2026-11-17 03:40:59",
        "2026-11-17 03:41:00",
        "2026-12-17 02:41:00",
    ]
    assert [row["contended"] for row in rows] == ["", "1", "1", "", ""]
    source = "docs/reports/PC-BUDGET-2026-11-16.md §2 (Obciążenie maszyny)"
    assert [row["contention_sources"] for row in rows] == ["", source, source, "", ""]


@pytest.mark.parametrize(("description", "flag"), [(None, ""), ({"windows": []}, "0")])
def test_absent_and_empty_descriptions(series, description, flag):
    if description is not None:
        (series / "contention.json").write_text(json.dumps(description), encoding="utf-8")
    result = analyze(series)
    assert result.returncode == 0, result.stderr
    assert {row["contended"] for row in high_rows(series)} == {flag}
    assert (" | ? | " in result.stdout) == (description is None)
    assert "—" in result.stdout


def test_real_window_boundaries_and_process_fallback(series):
    description = {"windows": [
        {"start": "2026-11-17T02:00:00+01:00", "end": "2026-11-17T02:01:00+01:00", "source": "build"},
        {"start": "2026-11-17T01:00:30Z", "end": "2026-11-17T01:01:30Z", "source": "import"},
    ]}
    (series / "contention.json").write_text(json.dumps(description), encoding="utf-8")
    for index, (start, elapsed) in enumerate((
        ("00:59:10", 50),  # ends when the load starts
        ("00:59:50", 60),  # both loads start during the measured window
        ("01:01:20", 30),  # warmup ends when the last load ends
    )):
        run = series / "runs" / f"point-{index}__unc-High"
        data = {"recording": {"windowStartUtc": f"2026-11-17T{start}Z", "windowElapsed_s": elapsed},
                "options": {"warmupSeconds": 10}}
        if index == 1:
            data["options"]["warmupSeconds"] = 5
        (run / "run.json").write_text(json.dumps(data), encoding="utf-8")
    run = series / "runs" / "point-3__unc-High"
    meta = {"timestamp": TIMESTAMPS[3], "playerLaunchUtc": "2026-11-17T00:59:40Z",
            "playerExitObservedUtc": "2026-11-17T01:00:03Z"}
    (run / "pc-metrics-meta.json").write_text(json.dumps(meta), encoding="utf-8")
    (run / "run.json").write_text("{", encoding="utf-8")
    result = analyze(series)
    assert result.returncode == 0, result.stderr
    rows = high_rows(series)
    assert [row["contended"] for row in rows] == ["0", "1", "0", "1", ""]
    assert [row["contention_sources"] for row in rows] == ["", "build | import", "", "build", ""]
    assert [row["contention_basis"] for row in rows] == [
        "measurement_window", "measurement_window", "measurement_window", "process_bounds", "legacy_timestamp",
    ]


@pytest.mark.parametrize("arguments", [(), ("--contention-file", "missing.json")])
def test_invalid_or_explicitly_missing_description_fails_before_output(series, arguments):
    (series / "contention.json").write_text(
        '{"windows":[{"start":"2026-11-17T02:41:00","end":"2026-11-17T03:41:00"}]}',
        encoding="utf-8",
    )
    result = analyze(series, *arguments)
    assert result.returncode == 2, result.stderr
    assert ("missing.json" if arguments else "window 1") in result.stderr
    assert not (series / "summary.csv").exists()
    assert not (series / "fit.json").exists()


@pytest.mark.parametrize("explicit", [False, True], ids=["default", "explicit"])
@pytest.mark.parametrize("field", ["windows", "start", "end", "source"])
@pytest.mark.parametrize("variant", ["forward", "reverse", "same", "escaped"])
def test_duplicate_contention_field_fails_before_output(tmp_path, explicit, field, variant):
    window = {"start": "2026-11-17T02:41:00Z", "end": "2026-11-17T03:41:00Z", "source": "import"}
    alternatives = {"windows": [], "start": "2026-11-17T02:42:00Z",
                    "end": "2026-11-17T03:42:00Z", "source": "build"}
    value = [window] if field == "windows" else window[field]
    name = json.dumps(field)
    duplicate_name = f'"\\u{ord(field[0]):04x}{field[1:]}"' if variant == "escaped" else name
    duplicate_value = value if variant == "same" else alternatives[field]
    members = [f"{name}: {json.dumps(value)}", f"{duplicate_name}: {json.dumps(duplicate_value)}"]
    if variant == "reverse":
        members.reverse()
    if field == "windows":
        description = "{" + ", ".join(members) + "}"
    else:
        members.extend(f"{json.dumps(key)}: {json.dumps(val)}" for key, val in window.items() if key != field)
        description = '{"windows": [' + json.dumps(window) + ", {" + ", ".join(members) + "}]}"

    path = tmp_path / ("explicit.json" if explicit else "contention.json")
    path.write_text(description, encoding="utf-8")
    arguments = ("--contention-file", str(path)) if explicit else ()
    result = analyze(tmp_path, *arguments)

    assert result.returncode == 2, result.stderr
    assert str(path) in result.stderr
    assert "duplicate field" in result.stderr
    assert repr(field) in result.stderr
    assert ("window 2" in result.stderr) == (field != "windows")
    assert not result.stdout
    assert not (tmp_path / "summary.csv").exists()
    assert not (tmp_path / "fit.json").exists()
