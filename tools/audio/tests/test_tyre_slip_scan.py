import csv
import sys

import pytest

from tyre_slip_scan import main, scan


def write_trace(path, row):
    with path.open("w", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(row))
        writer.writeheader()
        writer.writerow(row)


@pytest.mark.parametrize(
    ("wheel_data", "coupled", "expected"),
    [
        pytest.param({"rear": (7, 0, 0), "T_a": (0, 1000, 1)}, None, 0, id="straight-trailer"),
        pytest.param({"rear": (3, 1000, 1)}, None, 0.5, id="solo-contact"),
        pytest.param({"rear": (10, 1000, 1), "T_a": (-3, 1000, 1)}, 1, 0.5, id="trailer-slip"),
        pytest.param({"rear": (7, 1000, 1), "T_a": (10, 1000, 0)}, 1, 0, id="trailer-airborne"),
        pytest.param({"rear": (7, 1000, 0)}, None, 0, id="solo-airborne"),
        pytest.param({"rear": (7, 0, 1)}, None, 0, id="solo-unloaded"),
        pytest.param({"front": (7, 1000, 1)}, None, 0, id="no-rear-wheels"),
        pytest.param({"rear": (3, 1000, None)}, None, 0.5, id="legacy-no-contact-column"),
        pytest.param({"rear": (3, 1000, 1), "T_a": (7, 1000, 1)}, 0, 0.5, id="uncoupled"),
    ],
)
def test_scrub_uses_loaded_wheels_from_selected_vehicle(tmp_path, wheel_data, coupled, expected):
    row = {"v_fwd": 2, "articulation_deg": 0}
    if coupled is not None:
        row["coupled"] = coupled
    for name, (angle, load, contact) in wheel_data.items():
        row.update({f"{name}_alpha_deg": angle, f"{name}_fz": load, f"{name}_slip": 0})
        if contact is not None:
            row[f"{name}_contact"] = contact
    trace = tmp_path / "trace.csv"
    write_trace(trace, row)

    assert scan(trace)["scrub_v2"] == expected


BASE = {"v_fwd": 6, "articulation_deg": 0, "coupled": 0, "kingpin_fz": 0}
WHEEL = {"rear_alpha_deg": 7, "rear_fz": 1000, "rear_slip": 0.3}


@pytest.mark.parametrize(
    ("wheel_data", "expected_error"),
    [
        ({}, "missing wheel telemetry columns"),
        ({"rear_fz": 1000, "rear_slip": 0.3}, "rear_alpha_deg"),
        ({"rear_alpha_deg": 7, "rear_slip": 0.3}, "rear_fz"),
        ({"rear_alpha_deg": 7, "rear_fz": 1000}, "rear_slip"),
        (dict(WHEEL, front_fz=1000), "front_alpha_deg, front_slip"),
        (dict(WHEEL, rear_slip=""), "data row 1: missing or invalid wheel value in rear_slip"),
        (dict(WHEEL, rear_alpha_deg="nan"), "data row 1: missing or invalid wheel value in rear_alpha_deg"),
    ],
)
def test_cli_excludes_trace_with_invalid_wheel_telemetry(tmp_path, monkeypatch, capsys, wheel_data, expected_error):
    trace = tmp_path / "bad.csv"
    write_trace(trace, {**BASE, **wheel_data})
    monkeypatch.setattr(sys, "argv", ["tyre_slip_scan.py", str(tmp_path)])

    assert main() == 1
    captured = capsys.readouterr()
    assert f"{trace}: " in captured.err
    assert expected_error in captured.err
    assert len(captured.out.splitlines()) == 2  # header and separator only


def test_cli_keeps_legacy_and_zero_slip_traces_in_mixed_folder(tmp_path, monkeypatch, capsys):
    write_trace(tmp_path / "a_missing.csv", BASE)
    write_trace(tmp_path / "b_legacy.csv", {**BASE, **WHEEL})
    write_trace(tmp_path / "c_zero.csv", {**BASE, **WHEEL, "rear_slip": 0, "rear_alpha_deg": 0, "rear_contact": 1})
    output = tmp_path / "table.md"
    monkeypatch.setattr(sys, "argv", ["tyre_slip_scan.py", str(tmp_path), "--out", str(output)])

    assert main() == 1
    captured = capsys.readouterr()
    assert "a_missing.csv" in captured.err
    assert "| a_missing |" not in captured.out
    assert "| b_legacy | 21.6 | 0.0 | 7.00 / 0.00 | 2.78 / 0.00 | 1.00 | 1.00 | 0.16 |" in captured.out
    assert "| c_zero | 21.6 | 0.0 | 0.00 / 0.00 | 0.00 / 0.00 | 0.00 | 0.00 | 0.00 |" in captured.out
    assert output.read_text(encoding="utf-8") == captured.out
