import json
from pathlib import Path
import sys

import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import startup_trace  # noqa: E402

TRACE = Path(__file__).with_name("fixtures") / "b223-startup.csv"


def test_synthetic_cold_restart_and_missing_readiness():
    cold, restart, interrupted = startup_trace.analyze(TRACE)
    assert [
        (run["status"], run["shortcut_to_process_ms"], run["shortcut_to_menu_ms"], run["selection_to_driving_ms"])
        for run in (cold, restart, interrupted)
    ] == [
        ("COMPLETE", 140, 2870, 1230),
        ("COMPLETE", 85, 1730, 830),
        ("INCOMPLETE", 90, 1850, None),
    ]
    assert interrupted["missing"] == ["driving_ready"]


@pytest.mark.parametrize(
    ("original", "corrupt", "error"),
    [
        ("cold-01,cold,shortcut_start,0", "cold-01,cold,shortcut_start,1", "t_ms=0"),
        ("cold-01,cold,menu_ready,2870", "cold-01,cold,menu_ready,139", "kolejność"),
        ("cold-01,cold,menu_ready,2870", "cold-01,cold,process_start,2870", "powtórzenie"),
        ("cold-01,cold,menu_ready,2870", "cold-01,restart,menu_ready,2870", "start_kind"),
    ],
)
def test_rejects_bad_trace(tmp_path, original, corrupt, error):
    trace = tmp_path / "startup.csv"
    trace.write_text(TRACE.read_text(encoding="utf-8").replace(original, corrupt), encoding="utf-8")
    with pytest.raises(ValueError, match=error):
        startup_trace.analyze(trace)


@pytest.mark.parametrize(
    ("run_ids", "missing_kinds", "analysis_code"),
    [
        (("cold-01", "restart-01"), "", 0),
        (("cold-01",), "restart", 0),
        (("restart-01",), "cold", 0),
        (("cold-01", "restart-02"), "restart", 2),
        (("cold-01", "cold-02"), "restart", 0),
        (("restart-01", "restart-03"), "cold", 0),
        (("cold-01", "restart-01", "restart-02"), "", 2),
        (("restart-02",), "cold, restart", 2),
    ],
)
def test_cli_acceptance_preserves_run_results(tmp_path, monkeypatch, capsys, run_ids, missing_kinds, analysis_code):
    header, *rows = TRACE.read_text(encoding="utf-8").splitlines()
    rows += [row.replace("cold-01", "cold-02", 1) for row in rows if row.startswith("cold-01,")]
    rows += [row.replace("restart-01", "restart-03", 1) for row in rows if row.startswith("restart-01,")]
    trace = tmp_path / "startup.csv"
    selected_rows = [row for row in rows if row.split(",", 1)[0] in run_ids]
    trace.write_text("\n".join([header, *selected_rows, ""]), encoding="utf-8")

    monkeypatch.setattr(sys, "argv", ["startup_trace.py", str(trace)])
    assert startup_trace.main() == analysis_code
    analysis = capsys.readouterr()
    assert not analysis.err
    results = json.loads(analysis.out)
    assert {run["run_id"] for run in results} == set(run_ids)

    monkeypatch.setattr(sys, "argv", ["startup_trace.py", str(trace), "--require-cold-and-restart"])
    assert startup_trace.main() == (2 if missing_kinds else 0)
    acceptance = capsys.readouterr()
    assert acceptance.out == analysis.out
    expected_error = f"INCOMPLETE: brak kompletnej próby dla: {missing_kinds}\n" if missing_kinds else ""
    assert acceptance.err == expected_error


def test_cli_acceptance_rejects_invalid_trace(monkeypatch, capsys, tmp_path):
    trace = tmp_path / "startup.csv"
    trace.write_text("invalid_header\n", encoding="utf-8")
    monkeypatch.setattr(sys, "argv", ["startup_trace.py", str(trace), "--require-cold-and-restart"])

    assert startup_trace.main() == 2
    output = capsys.readouterr()
    assert not output.out
    assert output.err.startswith("INVALID:")
