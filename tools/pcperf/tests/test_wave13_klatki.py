"""B-148 — publiczna walidacja pierwszej i ostatniej klatki okna."""
import json

import pytest

from test_pc_metrics import DEV_GPU, make_run, pm, steady


@pytest.fixture
def window(tmp_path):
    warmup = 1.5
    directory = make_run(tmp_path, steady(1001, 15.0), warmup=warmup, **DEV_GPU)
    path = directory / "frames.csv"
    lines = path.read_text(encoding="utf-8").splitlines()
    time_column = pm.FRAMES_HEADER.index("t_s")
    timestamps = [line.split(",")[time_column] for line in lines]
    first = timestamps.index(f"{warmup:.4f}")
    last = len(lines) - 1

    def validate(edge, column, value):
        index = first if edge == "first" else last
        if value == "repeat":
            # Zachowaj oba końce okna, wyrównując czas sąsiedniej próbki.
            value = timestamps[index]
            index += 1 if edge == "first" else -1
        fields = lines[index].split(",")
        fields[pm.FRAMES_HEADER.index(column)] = value
        lines[index] = ",".join(fields)
        path.write_text("\n".join(lines) + "\n", encoding="utf-8")
        code = pm.main([str(directory), "--class", "zalecany"])
        return code, index + 1

    return validate, directory / "pc-report.json"


@pytest.mark.parametrize("edge", ["first", "last"])
@pytest.mark.parametrize("column,value,reason", [
    *(("frame_ms", v, "musi być skończony i dodatni") for v in ("NaN", "+Inf", "-Inf", "0", "-1")),
    *(("t_s", v, "musi być skończony i nieujemny") for v in ("NaN", "+Inf", "-Inf", "-1")),
    ("t_s", "0", "cofnął się"),
])
def test_invalid_window_edge(window, capsys, edge, column, value, reason):
    validate, report = window
    code, row = validate(edge, column, value)
    assert code == pm.EXIT_INVALID
    assert f"frames.csv: wiersz {row}: {column} {reason}" in capsys.readouterr().err
    assert not report.exists()


@pytest.mark.parametrize("edge,value", [("first", "15.000"), ("first", "repeat"), ("last", "repeat")])
def test_valid_window_edges(window, edge, value):
    validate, report = window
    code, _ = validate(edge, "t_s" if value == "repeat" else "frame_ms", value)
    result = json.loads(report.read_bytes())
    assert (code, result["verdict"], result["gate_eligible"]) == (0, "PASS", True)
    assert result["metrics"]["frames_window"] == 901
    assert result["metrics"]["frame_ms"]["p95"] == 15.0
