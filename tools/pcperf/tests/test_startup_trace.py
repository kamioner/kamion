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
