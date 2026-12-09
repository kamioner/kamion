import csv
import os

import numpy as np
import pytest

from tools.telemetry import plot


@pytest.mark.parametrize("wheels, colors", [
    (["front_L", "front_R", "rear_L", "rear_R"], ["#2a78d6", "#eb6834", "#1baf7a", "#eda100"]),
    (["T_axle1_L", "T_axle1_R", "T_axle2_L", "T_axle2_R", "T_axle3_L", "T_axle3_R"],
     ["#2a78d6", "#eb6834", "#1baf7a", "#eda100", "#8b5cf6", "#d6336c"]),
    (["front_R", "rear_R"], ["#eb6834", "#eda100"]),
])
def test_wheel_panel_uses_wheel_identity_for_order_and_color(tmp_path, wheels, colors):
    source = tmp_path / "trace.csv"
    fields = [f"{wheel}_{key}" for wheel in wheels for key in ("fz", "slip")]
    expected_values = dict(zip(fields, range(1, len(fields) + 1)))
    for order in (fields, fields[::-1]):
        with source.open("w", encoding="utf-8", newline="") as stream:
            writer = csv.writer(stream)
            writer.writerow(["t", *order])
            writer.writerow([0, *(expected_values[name] for name in order)])
            writer.writerow([1, *(expected_values[name] * 2 for name in order)])

        columns, _ = plot.load(source)
        fig, axis = plot.plt.subplots()
        try:
            plot.wheel_panel(axis, columns["t"], columns, plot.wheel_names(columns), "fz", "Load", "kN", 1e-3)

            assert [label.get_text() for label in axis.get_legend().get_texts()] == wheels
            assert [line.get_color() for line in axis.lines] == colors
            for wheel, line in zip(wheels, axis.lines):
                assert line.get_label() == wheel
                np.testing.assert_array_equal(line.get_xdata(), [0, 1])
                value = expected_values[f"{wheel}_fz"]
                np.testing.assert_array_equal(line.get_ydata(), np.array([value, value * 2]) * 1e-3)
        finally:
            plot.plt.close(fig)


def test_wheel_names_orders_both_groups_and_keeps_custom_names():
    wheels = ["T_custom_Z", "T_axle3_R", "rear_R", "custom", "T_axle1_L", "front_R", "T_custom_A"]
    fields = [f"{wheel}_{key}" for wheel in wheels for key in ("slip", "fz")]

    assert plot.wheel_names(fields) == [
        "front_R", "rear_R", "custom", "T_axle1_L", "T_axle3_R", "T_custom_A", "T_custom_Z",
    ]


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
    ("config", "commit", "field"),
    [
        ("other", "0012345", "config_id"),
        ("tractor\ntrailer", "12345", "commit"),
        ("other", "12345", "config_id"),
        ("", "0012345", "config_id"),
        ("tractor\ntrailer", "", "commit"),
    ],
)
def test_changed_metadata_reports_physical_line_and_preserves_output(tmp_path, capsys, config, commit, field):
    source = tmp_path / "trace.csv"
    with source.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.writer(stream)
        writer.writerow(["t", "config_id", "commit"])
        writer.writerow([0, "tractor\ntrailer", "0012345"])
        writer.writerow([1, config, commit])
        writer.writerow([2, "tractor\ntrailer", "0012345"])

    out = source.with_suffix(".png")
    assert plot.main([str(source)]) == 2
    captured = capsys.readouterr()
    assert not captured.out
    assert captured.err.strip() == f"{source}: line 4: field {field!r} differs from its first sample"
    assert not out.exists()

    out.write_bytes(b"existing plot")
    assert plot.main([str(source)]) == 2
    assert out.read_bytes() == b"existing plot"


@pytest.mark.parametrize(
    ("csv_text", "metadata"),
    [
        ("t\n0\n1\n", {}),
        ("t,commit\n0,0012345\n1,0012345\n", {"commit": "0012345"}),
        ("t,config_id,commit\n0,,\n1,,\n", {"config_id": "", "commit": ""}),
    ],
)
def test_optional_metadata_preserves_constant_literal_values(tmp_path, csv_text, metadata):
    source = tmp_path / "trace.csv"
    source.write_text(csv_text, encoding="utf-8")

    _, meta = plot.load(source)
    assert meta == metadata


@pytest.mark.parametrize("timestamp", ["45.00", "79.990"])
def test_nonincreasing_time_reports_both_physical_lines_and_skips_png(tmp_path, capsys, timestamp):
    source = tmp_path / "trace.csv"
    source.write_text(
        f't,config_id\n79.99,"tractor\ntrailer"\n{timestamp},"tractor\ntrailer"\n80.01,"tractor\ntrailer"\n',
        encoding="utf-8",
    )
    out = source.with_suffix(".png")
    diagnostic = (
        f"{source}: line 4: field 't' must strictly increase "
        f"(got {timestamp!r}, previous value '79.99' at line 2)"
    )

    assert plot.main([str(source)]) == 2
    captured = capsys.readouterr()
    assert not captured.out
    assert captured.err.strip() == diagnostic
    assert not out.exists()

    out.write_bytes(b"existing plot")
    assert plot.main([str(source)]) == 2
    assert out.read_bytes() == b"existing plot"


@pytest.mark.parametrize(
    ("name", "value"),
    [
        ("t", "NaN"),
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

    fields = ["t", "speed_kmh", "retarder_lever", "air_park_bar", "T_L_fz", "T_L_slip", "T_L_fy"]
    row = ["0"] * len(fields)
    bad_row = row.copy()
    bad_row[fields.index("t")] = "1"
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
