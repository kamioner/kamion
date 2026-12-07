import csv
import os

import numpy as np
import pytest

from tools.telemetry import plot


@pytest.mark.parametrize(
    ("middle", "field"),
    [("1", "missing field 'speed_kmh'"), ("1,4,9", "unexpected field #3")],
)
def test_invalid_row_width_reports_line_and_field(tmp_path, capsys, middle, field):
    path = tmp_path / "trace.csv"
    path.write_text(f"t,speed_kmh\n0,1\n{middle}\n2,7\n", encoding="utf-8")
    out = tmp_path / "plots"

    with pytest.raises(plot.TelemetryFormatError) as error:
        plot.load(path)
    assert f"{path}: line 3: {field}" in str(error.value)
    assert plot.main([str(path), "--out", str(out)]) == 2
    assert capsys.readouterr().err.strip() == str(error.value)
    assert not out.exists()


def test_full_trace_retains_samples_and_literal_metadata(tmp_path):
    path = tmp_path / "trace.csv"
    path.write_text(
        't,speed_kmh,config_id,commit,trailer_a_lat\n'
        '0,1,"tractor, trailer",0012345,0.2\n'
        '1,4,"tractor, trailer",0012345,0.3\n'
        '2,7,"tractor, trailer",0012345,0.1\n',
        encoding="utf-8",
    )

    cols, meta = plot.load(path)

    np.testing.assert_array_equal(cols["t"], [0, 1, 2])
    np.testing.assert_array_equal(cols["speed_kmh"], [1, 4, 7])
    np.testing.assert_array_equal(cols["trailer_a_lat"], [0.2, 0.3, 0.1])
    assert meta == {"config_id": "tractor, trailer", "commit": "0012345"}
    for name in plot.RUNNER_ONLY_COLUMNS:
        assert len(cols[name]) == 3
        if name != "trailer_a_lat":
            assert np.isnan(cols[name]).all()


@pytest.mark.parametrize(
    ("name", "value"),
    [
        ("retarder_lever", ""),
        ("speed_kmh", ""),
        ("speed_kmh", "bad"),
        ("retarder_lever", "NaN"),
        ("air_park_bar", "inf"),
        ("T_L_fy", "-Infinity"),
        ("T_L_slip", "1e999"),
    ],
)
def test_invalid_plot_sample_reports_physical_line_and_skips_png(tmp_path, capsys, name, value):
    source = tmp_path / "trace.csv"
    out = tmp_path / "plots"
    out.mkdir()
    existing = out / "trace.png"
    if name == "speed_kmh":
        existing.write_bytes(b"existing plot")

    fields = ["speed_kmh", "retarder_lever", "air_park_bar", "T_L_fz", "T_L_slip", "T_L_fy"]
    row = ["0"] * len(fields)
    bad_row = row.copy()
    bad_row[fields.index(name)] = value
    with source.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.writer(stream)
        writer.writerow([*fields, "config_id"])
        writer.writerow([*row, "tractor\ntrailer"])
        writer.writerow([*bad_row, "tractor"])

    assert plot.main([str(source), "--out", str(out)]) == 2
    captured = capsys.readouterr()
    assert not captured.out
    assert captured.err.strip() == f"{source}: line 4: field {name!r} must be a finite number (got {value!r})"
    if name == "speed_kmh":
        assert existing.read_bytes() == b"existing plot"
    else:
        assert not list(out.glob("*.png"))


@pytest.mark.parametrize("name", ["speed_kmh", "t", "config_id", "commit"])
def test_duplicate_header_reports_column_positions_and_preserves_output(tmp_path, capsys, name):
    source = tmp_path / "trace.csv"
    with source.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.writer(stream)
        writer.writerow([name, "other", name, name])
        writer.writerow([1, 2, 3, 4])
    out = tmp_path / "trace.png"
    out.write_bytes(b"existing plot")

    assert plot.main([str(source)]) == 2

    captured = capsys.readouterr()
    assert not captured.out
    assert captured.err.strip() == f"{source}: line 1: duplicate CSV header field {name!r} (columns 1, 3, 4)"
    assert out.read_bytes() == b"existing plot"


@pytest.mark.parametrize("mode", [
    "files",
    "directories",
    pytest.param("windows-case", marks=pytest.mark.skipif(os.name != "nt", reason="Windows paths")),
])
def test_batch_collision_is_rejected_before_writing(tmp_path, capsys, mode):
    unique = tmp_path / "first.csv"
    first = tmp_path / "a" / "trace.csv"
    second = tmp_path / "b" / ("TRACE.csv" if mode == "windows-case" else "trace.csv")
    for source in (unique, first, second):
        source.parent.mkdir(parents=True, exist_ok=True)
        source.write_text("t,speed_kmh\n0,1\n", encoding="utf-8")
    out = tmp_path / "plots"
    out.mkdir()
    existing = out / "trace.png"
    existing.write_bytes(b"existing plot")

    inputs = [first.parent, second.parent] if mode == "directories" else [first, second]
    assert plot.main([str(unique), *map(str, inputs), "--out", str(out)]) == 2

    captured = capsys.readouterr()
    assert not captured.out
    expected_output = out / f"{second.stem}.png"
    assert captured.err.strip() == f"PNG output collision: {first} and {second} map to {expected_output}"
    assert list(out.iterdir()) == [existing]
    assert existing.read_bytes() == b"existing plot"
