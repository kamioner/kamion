import csv
import sys

import pytest

from tyre_slip_scan import main, scan


def write_trace(path, row, *rest):
    with path.open("w", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(row))
        writer.writeheader()
        writer.writerow(row)
        writer.writerows(rest)


@pytest.mark.parametrize(
    ("wheel_data", "coupled", "expected"),
    [
        pytest.param({"rear": (7, 0, 0), "T_a": (0, 1000, 1)}, None, 0, id="straight-trailer"),
        pytest.param({"rear": (3, 1000, 1)}, None, 0.5, id="solo-contact"),
        pytest.param({"rear": (10, 1000, 1), "T_a": (-3, 1000, 1)}, 1, 0.5, id="trailer-slip"),
        pytest.param({"rear": (7, 1000, 1), "T_a": (10, 1000, 0)}, 1, 0, id="trailer-airborne"),
        pytest.param({"rear": (7, 1000, 0)}, None, 0, id="solo-airborne"),
        pytest.param({"rear": (7, 0, 1)}, None, 0, id="solo-unloaded"),
        pytest.param({"front": (7, 1000, 1)}, None, 1, id="solo-front-wheel-counts"),
        pytest.param({"front": (10, 1000, 1), "rear": (3, 1000, 1)}, None, 1, id="solo-front-dominates-rear"),
        pytest.param({"front": (0, 1000, 1), "rear": (3, 1000, 1)}, None, 0.5, id="solo-rear-only"),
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
    ("coupling", "trailer_contact", "trailer_load", "tractor_slip", "expected_v1", "expected_v2"),
    [
        pytest.param([1] * 4, 1, 1000, 0, 1, 1, id="coupled"),
        pytest.param([0] * 4, 1, 1000, 0, 1, 0, id="uncoupled"),
        pytest.param([0] * 4, 0, 1000, 0, 0, 0, id="uncoupled-airborne"),
        pytest.param([1] * 4, 0, 1000, 0, 0, 0, id="coupled-airborne"),
        pytest.param([1] * 4, 1, 0, 0, 0, 0, id="coupled-unloaded"),
        pytest.param([1, 1, 0, 0], 1, 1000, 0, 1, 0.5, id="changes-within-window"),
        pytest.param([None] * 4, 1, 1000, 0, 1, 1, id="legacy-trailer-columns"),
        pytest.param([0] * 4, 1, 1000, 0.36, 1, 1, id="tractor-slip-while-uncoupled"),
    ],
)
def test_squeal_uses_sample_coupling_without_changing_legacy_gain(
    tmp_path, coupling, trailer_contact, trailer_load, tractor_slip, expected_v1, expected_v2,
):
    row = {
        "v_fwd": 9, "articulation_deg": 0,
        "front_alpha_deg": 0, "front_fz": 1000, "front_slip": tractor_slip, "front_contact": 1,
        "T_a_alpha_deg": 2, "T_a_fz": trailer_load, "T_a_slip": 0.36, "T_a_contact": trailer_contact,
    }
    tail = [row if state is None else dict(row, coupled=state) for state in coupling]
    trace = tmp_path / "trace.csv"
    write_trace(trace, *([tail[0]] * 6 + tail))

    result = scan(trace)

    assert result["squeal_v1"] == expected_v1
    assert result["squeal_v2"] == expected_v2
    if trailer_contact and trailer_load:
        assert result["wheels"]["T_a"] == 2
        assert result["worst_trailer"] > 3
    else:
        assert "T_a" not in result["wheels"]
        assert result["worst_trailer"] == 0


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


@pytest.mark.parametrize("column", ["v_fwd", "articulation_deg"])
def test_cli_validates_kinematics_and_keeps_healthy_trace(tmp_path, monkeypatch, capsys, column):
    row = {
        **WHEEL, "v_fwd": -2, "articulation_deg": 4,
        "rear_alpha_deg": 0, "rear_slip": 0,
        "T_a_alpha_deg": 7, "T_a_fz": 1000, "T_a_slip": 0,
    }
    # Historical trace with neither coupling nor contact columns. Row 6 is outside the window.
    write_trace(tmp_path / "z_healthy.csv", *([row] * 5 + [dict(row, **{column: "NaN"})] + [row] * 4))
    missing = {key: value for key, value in row.items() if key != column}
    write_trace(tmp_path / "a_missing.csv", *([missing] * 10))
    bad_values = {"empty": "", "inf": "inf", "minus_inf": "-inf", "nan": "NaN", "text": "invalid"}
    for name, value in bad_values.items():
        write_trace(tmp_path / f"b_{name}.csv", *([row] * 6 + [dict(row, **{column: value})] + [row] * 3))

    output = tmp_path / "table.md"
    monkeypatch.setattr(sys, "argv", ["tyre_slip_scan.py", str(tmp_path), "--out", str(output)])

    assert main() == 1
    captured = capsys.readouterr()
    assert captured.err.splitlines() == [
        f"{tmp_path / 'a_missing.csv'}: missing required telemetry columns: {column}",
        *[
            f"{tmp_path / f'b_{name}.csv'}: data row 7: missing or invalid telemetry value in {column}"
            for name in sorted(bad_values)
        ],
    ]
    assert captured.out.splitlines()[2::2] == [
        "| z_healthy | 7.2 | 4.0 | 0.00 / 7.00 | 0.00 / 1.22 | 0.16 | 1.00 | 0.00 |"
    ]
    assert output.read_text(encoding="utf-8") == captured.out


def test_cli_validates_coupling_in_steady_state_and_keeps_valid_runs(tmp_path, monkeypatch, capsys):
    coupled = {
        **BASE, **WHEEL, "v_fwd": 2, "coupled": 1, "rear_alpha_deg": 0, "rear_slip": 0,
        "T_a_alpha_deg": 7, "T_a_fz": 1000, "T_a_slip": 0,
    }
    bad_values = {"nan": "NaN", "inf": "inf", "minus_inf": "-inf", "empty": "", "text": "invalid"}
    for name, value in bad_values.items():
        bad = dict(coupled, coupled=value)
        write_trace(tmp_path / f"a_{name}.csv", *([coupled] * 6 + [bad] + [coupled] * 3))

    write_trace(tmp_path / "b_coupled.csv", *([coupled] * 10))
    write_trace(tmp_path / "c_solo.csv", *([dict(coupled, coupled=0)] * 10))
    legacy = {key: value for key, value in coupled.items() if key != "coupled"}
    write_trace(tmp_path / "d_legacy.csv", *([legacy] * 10))
    write_trace(tmp_path / "e_before_window.csv", *([dict(coupled, coupled="NaN")] * 6 + [coupled] * 4))

    output = tmp_path / "table.md"
    monkeypatch.setattr(sys, "argv", ["tyre_slip_scan.py", str(tmp_path), "--out", str(output)])

    assert main() == 1
    captured = capsys.readouterr()
    assert captured.err.splitlines() == [
        f"{tmp_path / f'a_{name}.csv'}: data row 7: missing or invalid coupling state in coupled"
        for name in sorted(bad_values)
    ]
    runs = [line.split("|") for line in captured.out.splitlines()[2::2]]
    assert [(cells[1].strip(), cells[7].strip()) for cells in runs] == [
        ("b_coupled", "1.00"),
        ("c_solo", "0.00"),
        ("d_legacy", "1.00"),
        ("e_before_window", "1.00"),
    ]
    assert output.read_text(encoding="utf-8") == captured.out


DUPLICATE_HEADER_CONTROL = {
    **BASE, **WHEEL, "v_fwd": 9, "coupled": 1, "rear_slip": 0, "rear_contact": 1,
    "T_a_alpha_deg": 0, "T_a_fz": 1000, "T_a_slip": 0.36, "T_a_contact": 1,
}


@pytest.mark.parametrize("column, conflict", [
    ("coupled", 0), ("v_fwd", 0), ("articulation_deg", 5), ("T_a_slip", 0),
    ("T_a_alpha_deg", 6), ("T_a_fz", 0), ("T_a_contact", 0),
])
@pytest.mark.parametrize("matching", [False, True], ids=["conflicting", "matching"])
@pytest.mark.parametrize("reverse", [False, True], ids=["original-order", "reversed-order"])
def test_cli_rejects_duplicate_used_columns(tmp_path, monkeypatch, capsys, column, conflict, matching, reverse):
    control = list(DUPLICATE_HEADER_CONTROL.items())
    duplicate = DUPLICATE_HEADER_CONTROL[column] if matching else conflict
    entries = [*control, (column, duplicate)]
    if reverse:
        entries.reverse()
    headers, values = zip(*entries)
    trace = tmp_path / "duplicate.csv"
    with trace.open("w", newline="") as stream:
        writer = csv.writer(stream)
        writer.writerow(headers)
        writer.writerows([values] * 10)
    monkeypatch.setattr(sys, "argv", ["tyre_slip_scan.py", str(tmp_path)])

    assert main() == 1
    captured = capsys.readouterr()
    assert captured.err.splitlines() == [f"{trace}: duplicate telemetry columns: {column}"]
    assert len(captured.out.splitlines()) == 2


def test_cli_reports_all_used_duplicates_before_samples_and_preserves_valid_runs(tmp_path, monkeypatch, capsys):
    bad = tmp_path / "bad.csv"
    bad.write_text(",".join(["coupled", *DUPLICATE_HEADER_CONTROL, "T_a_contact", "kingpin_fz"]) + "\n")
    write_trace(tmp_path / "control.csv", *([DUPLICATE_HEADER_CONTROL] * 10))
    legacy = {key: value for key, value in DUPLICATE_HEADER_CONTROL.items()
              if key != "coupled" and not key.endswith("_contact")}
    with (tmp_path / "legacy.csv").open("w", newline="") as stream:
        writer = csv.writer(stream)
        writer.writerow([*legacy, "kingpin_fz"])
        writer.writerows([[*legacy.values(), 1]] * 10)
    output = tmp_path / "table.md"
    monkeypatch.setattr(sys, "argv", ["tyre_slip_scan.py", str(tmp_path), "--out", str(output)])

    assert main() == 1
    captured = capsys.readouterr()
    assert captured.err.splitlines() == [f"{bad}: duplicate telemetry columns: coupled, T_a_contact"]
    control, legacy = captured.out.splitlines()[2::2]
    assert control == "| control | 32.4 | 0.0 | 7.00 / 0.00 | 1.22 / 3.00 | 1.00 | 0.00 | 1.00 |"
    assert legacy == control.replace("| control |", "| legacy |", 1)
    assert output.read_text(encoding="utf-8") == captured.out


@pytest.mark.parametrize(
    ("field_index", "field_count", "sample"),
    [
        pytest.param(5, 8, 7, id="extra-before-slip"),
        pytest.param(7, 8, 7, id="extra-at-end"),
        pytest.param(6, 6, 7, id="missing-contact"),
        pytest.param(7, 8, 6, id="extra-before-analysis-window"),
    ],
)
def test_cli_validates_record_field_count(tmp_path, monkeypatch, capsys, field_index, field_count, sample):
    row = {
        "v_fwd": 9, "articulation_deg": 0, "coupled": 1,
        "T_ax1_L_alpha_deg": 2, "T_ax1_L_fz": 1000, "T_ax1_L_slip": 0.36, "T_ax1_L_contact": 1,
    }
    # Six complete records with zero slip must have no effect on the calculated gains.
    lead = dict(row, T_ax1_L_slip=0)
    write_trace(tmp_path / "control.csv", *([lead] * 6 + [row] * 4))

    legacy = {key: value for key, value in row.items() if key not in {"coupled", "T_ax1_L_contact"}}
    write_trace(tmp_path / "legacy.csv", *([legacy] * 10))
    with (tmp_path / "with_note.csv").open("w", newline="", encoding="utf-8") as stream:
        writer = csv.writer(stream)
        writer.writerow([*row, "note"])
        writer.writerows([[*row.values(), "quoted, multiline\nnote"]] * 10)

    bad = tmp_path / "bad.csv"
    records = [list(lead.values()) for _ in range(6)] + [list(row.values()) for _ in range(4)]
    if field_count > len(row):
        records[sample - 1].insert(field_index, 0)
    else:
        del records[sample - 1][field_index]
    with bad.open("w", newline="", encoding="utf-8") as stream:
        writer = csv.writer(stream)
        writer.writerow(row)
        writer.writerows(records[:6])
        writer.writerow([])  # A blank physical line is not a data record.
        writer.writerows(records[6:])

    output = tmp_path / "table.md"
    monkeypatch.setattr(sys, "argv", ["tyre_slip_scan.py", str(tmp_path), "--out", str(output)])

    assert main() == 1
    captured = capsys.readouterr()
    assert captured.err.splitlines() == [f"{bad}: data row {sample}: expected 7 fields, found {field_count}"]
    assert captured.out.splitlines()[2::2] == [
        f"| {name} | 32.4 | 0.0 | 0.00 / 2.00 | 0.00 / 3.02 | 1.00 | 0.05 | 1.00 |"
        for name in ("control", "legacy", "with_note")
    ]
    assert output.read_text(encoding="utf-8") == captured.out
