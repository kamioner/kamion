import csv
import runpy
import sys
from pathlib import Path

import pytest


SCRIPT = Path(__file__).resolve().parents[2] / "tools/telemetry/route_jolt.py"
HEADER = "t,vel_x,vel_y,vel_z,route_s,speed_kmh,pitch_deg,x,y,z,front_fz,front_comp,front_surface"


def report(tmp_path, monkeypatch, capsys, samples, *args, exit_code=0, stations=()):
    trace = tmp_path / "drive.csv"
    with trace.open("w", newline="", encoding="ascii") as output:
        writer = csv.writer(output)
        writer.writerow(HEADER.split(","))
        for i, (t, velocity) in enumerate(samples):
            if not isinstance(velocity, tuple):
                velocity = (velocity, 0, 0)
            station = stations[i] if stations else i
            writer.writerow((t, *velocity, station, 0, 0, 0, 0, 0, 35000, 0.06, 1))
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), str(trace), *args])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(SCRIPT), run_name="__main__")
    assert exc.value.code == exit_code
    return capsys.readouterr().out


@pytest.mark.parametrize(("column", "args"), [
    ("vel_x", ()), ("vel_y", ()), ("vel_z", ()), ("t", ()), ("route_s", ()),
    ("speed_kmh", ()), ("pitch_deg", ()), ("x", ()), ("y", ()), ("z", ()),
    ("front_fz", ("--wheels",)), ("front_comp", ("--wheels",)), ("front_surface", ("--wheels",)),
])
@pytest.mark.parametrize("duplicate_first", [False, True])
def test_duplicate_csv_header_rejects_ranking(tmp_path, monkeypatch, capsys, column, args, duplicate_first):
    trace = tmp_path / "ambiguous drive.csv"
    headers = HEADER.split(",")
    rows = [(0.01 * i, velocity, 0, 0, 100 + i, 50, 0, 0, 0, 0, 35000, 0.06, 1)
            for i, velocity in enumerate((13.89, 13.90, 14.70, 14.71, 14.72))]
    alternatives = (0, 0.01, 0.02, 0.03, 0.04)
    with trace.open("w", newline="", encoding="ascii") as output:
        writer = csv.writer(output)
        if duplicate_first:
            writer.writerow((column, *headers))
            writer.writerows((value, *row) for value, row in zip(alternatives, rows))
        else:
            writer.writerow((*headers, column))
            writer.writerows((*row, value) for value, row in zip(alternatives, rows))

    monkeypatch.setattr(sys, "argv", [str(SCRIPT), str(trace), *args])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(SCRIPT), run_name="__main__")

    assert exc.value.code == 2
    result = capsys.readouterr()
    assert result.out == ""
    assert f"{trace}: duplicate CSV column(s): {column}" in result.err


@pytest.mark.parametrize(("header_extra", "first_extra", "third_extra", "error_line"), [
    ("retarder_cmd", '0', '0', None),
    ("retarder_cmd", '"0"', '"0"', None),
    ("retarder_cmd", '"meta,1\nsecond ""line"""', '0', None),
    ("retarder_cmd", '0', '"0', 4),
    ("retarder_cmd", '0', '"0.0"2', 4),
    ("retarder_cmd", '"meta,1\nsecond ""line"""', '"broken\nrecord"x', 5),
    ('"retarder_cmd"x', '0', '0', 1),
])
def test_csv_quoting(tmp_path, monkeypatch, capsys, header_extra, first_extra, third_extra, error_line):
    trace = tmp_path / "quoted drive.csv"
    extras = (first_extra, "0", third_extra, "0", "0")
    rows = (f"{i / 100:.2f},{velocity},0,0,{100 + i},36,0,0,0,0,35000,0.06,1,{extra}"
            for i, (velocity, extra) in enumerate(zip((10, 10.05, 10.10, 10.90, 10.95), extras)))
    trace.write_text("\n".join((f"{HEADER},{header_extra}", *rows)) + "\n", encoding="ascii")

    monkeypatch.setattr(sys, "argv", [str(SCRIPT), str(trace)])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(SCRIPT), run_name="__main__")

    result = capsys.readouterr()
    if error_line is not None:
        assert exc.value.code == 2
        assert result.out == ""
        assert f"{trace}: CSV line {error_line}: invalid CSV syntax:" in result.err
    else:
        assert exc.value.code == 0
        assert result.err == ""
        assert "5 samples, t 0.04 s, route_s 104 m; 4 valid steps" in result.out
        assert "max 0.800 m/s" in result.out


@pytest.mark.parametrize(("times", "args"), [
    (("0.01", "0.02", "10.02", "10.03"), ()),
    (("0.02", "0.04", "10.04", "10.06"), ("--step-seconds", "0.02")),
])
def test_gap_is_reported_without_entering_statistics_or_ranking(
    tmp_path, monkeypatch, capsys, times, args,
):
    text = report(tmp_path, monkeypatch, capsys,
                  zip(("0", *times), (0, 0.01, 0.05, 1.05, 1.08)), "--wheels", *args)
    assert "3 valid steps, 1 time breaks" in text
    assert "time break dt=10.0000 s" in text
    assert "s=2.0 -> 3.0 m" in text
    assert "|dv| median 0.0300, p99 0.040, max 0.040 m/s" in text
    ranked = [line.split()[1:4] for line in text.splitlines() if line.startswith("  |dv|")]
    assert ranked == [["0.040", "m/s", "s=2.0"], ["0.030", "m/s", "s=4.0"], ["0.010", "m/s", "s=1.0"]]
    wheel_rows = [line for line in text.splitlines() if "front:" in line]
    assert len(wheel_rows) == 1
    assert "s=2.0 " in wheel_rows[0]


def test_wheel_context_stays_inside_segment(tmp_path, monkeypatch, capsys):
    times = (0, 1, 1.01, 1.02, 1.03, 1.04, 1.05, 1.06, 1.07, 2, 2.01, 2.02)
    velocities = (0, 1, 1, 1, 1, 1, 1.5, 1.5, 1.5, 2, 2, 2)
    text = report(tmp_path, monkeypatch, capsys, zip(times, velocities), "--wheels")
    wheel_rows = [line for line in text.splitlines() if "front:" in line]
    assert [line.split()[1] for line in wheel_rows] == ["s=1.0", "s=6.0"]


@pytest.mark.parametrize("restart", ["0.0600", "0.0550"])
def test_non_increasing_timestamps_preserve_ranking_and_split_wheel_context(tmp_path, monkeypatch, capsys, restart):
    trace = tmp_path / "drive.csv"
    with trace.open("w", newline="", encoding="ascii") as output:
        writer = csv.writer(output)
        writer.writerow((*HEADER.split(","), "config_id"))
        writer.writerow(("# run metadata",))
        writer.writerow(())
        for i in range(15):
            t = i / 100 if i < 7 else float(restart) + (i - 7) / 100
            velocity = 0.1 * (i >= 4) + 2 * (i >= 7) + 0.5 * (i >= 9)
            writer.writerow((f"{t:.4f}", velocity, 0, 0, i, 0, 0, 0, 0, 0, 35000, 0.06, 1, "laden\nmanual"))

    monkeypatch.setattr(sys, "argv", [str(SCRIPT), str(trace), "--wheels", "--top", "2"])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(SCRIPT), run_name="__main__")

    assert exc.value.code == 1
    result = capsys.readouterr()
    assert result.err == ""
    text = result.out
    assert (f"{trace}: CSV line 18: non-increasing timestamp "
            f"(previous t='0.0600', current t={restart!r})") in text
    assert "partial analysis: 1 non-increasing timestamp pairs excluded" in text
    assert "13 valid steps, 1 time breaks" in text
    assert [line.split()[3] for line in text.splitlines() if line.startswith("  |dv|")] == ["s=9.0", "s=4.0"]
    assert [line.split()[1] for line in text.splitlines() if "front:" in line] == ["s=9.0", "s=14.0"]


def test_csv_rounding_and_missing_step(tmp_path, monkeypatch, capsys):
    text = report(tmp_path, monkeypatch, capsys,
                  [(100.0, 0), (100.0099, 0), (100.02, 0), (100.04, 1), (100.05, 1)])
    assert "3 valid steps, 1 time breaks" in text
    assert "time break dt=0.0200 s" in text
    assert "|dv| median 0.0000, p99 0.000, max 0.000 m/s" in text
    ranked = [line.split()[3] for line in text.splitlines() if line.startswith("  |dv|")]
    assert ranked == ["s=1.0", "s=2.0", "s=4.0"]


@pytest.mark.parametrize(("times", "args", "step"), [
    ((), (), "0.01"),
    ((0,), (), "0.01"),
    ((0,), ("--top", "0"), "0.01"),
    ((0, 0.02, 0.04), (), "0.01"),
    ((0.01, 0.01, 0, 10), (), "0.01"),
    ((0, 0.01), ("--step-seconds", "0.02"), "0.02"),
])
def test_no_valid_steps_even_with_wheels(tmp_path, monkeypatch, capsys, times, args, step):
    text = report(tmp_path, monkeypatch, capsys, zip(times, range(len(times))),
                  "--wheels", *args, exit_code=1)
    assert f"0 valid steps, {max(0, len(times) - 1)} time breaks" in text
    assert f"{tmp_path / 'drive.csv'}: no valid per-step |dv| samples (expected dt {step} s)" in text
    for i in range(len(times) - 1):
        assert f"s={i:.1f} -> {i + 1:.1f} m" in text
    assert "|dv| median" not in text
    assert "front:" not in text


@pytest.mark.parametrize(("times", "velocities", "args", "steps", "breaks", "maximum"), [
    ((0, 0.01, 0.02, 0.03, 0.04), (0, 0.01, 0.81, 0.80, 0.79), ("--top", "0"), 4, 0, "0.800"),
    ((0, 0.02, 0.04), (0, 0.81, 0.79), ("--step-seconds", "0.02"), 2, 0, "0.810"),
    ((0, 1, 1.01, 2), (0, 0.01, 0.81, 0.80), (), 1, 2, "0.800"),
])
def test_valid_steps_keep_statistics(tmp_path, monkeypatch, capsys,
                                     times, velocities, args, steps, breaks, maximum):
    text = report(tmp_path, monkeypatch, capsys, zip(times, velocities), "--wheels", *args)
    assert f"{steps} valid steps, {breaks} time breaks" in text
    assert f"max {maximum} m/s" in text
    if args == ("--top", "0"):
        assert "  |dv|" not in text
        assert "front:" not in text
    if breaks:
        assert "s=0.0 -> 1.0 m" in text
        assert "s=2.0 -> 3.0 m" in text
        assert "t=1.01 s=2.0 front:" in text


def test_finite_control_keeps_all_four_steps(tmp_path, monkeypatch, capsys):
    text = report(tmp_path, monkeypatch, capsys,
                  zip((0, 0.01, 0.02, 0.03, 0.04), (0, 0.01, 0.03, 0.05, 0.09)))
    assert "4 valid steps, 0 time breaks" in text
    assert "|dv| median 0.0200, p99 0.040, max 0.040 m/s" in text


@pytest.mark.parametrize(("axis", "column"), [(0, "vel_x"), (1, "vel_y"), (2, "vel_z")])
@pytest.mark.parametrize("bad_value", ["", "n/a", "NaN", "Inf", "-Inf"])
def test_invalid_velocity_excludes_both_pairs(tmp_path, monkeypatch, capsys, axis, column, bad_value):
    velocity = tuple(bad_value if i == axis else 0 for i in range(3))
    text = report(tmp_path, monkeypatch, capsys,
                  zip((0, 0.01, 0.02, 0.03, 0.04), (0, 0.01, velocity, 1, 1.01)),
                  "--wheels", exit_code=1)
    assert f"{tmp_path / 'drive.csv'}: CSV line 4: invalid velocity ({column}={bad_value!r})" in text
    assert "2 valid steps, 0 time breaks" in text
    assert "partial analysis: 1 invalid velocity samples, 2 otherwise continuous steps excluded" in text
    assert "|dv| median 0.0100, p99 0.010, max 0.010 m/s" in text
    ranked = [line.split()[3] for line in text.splitlines() if line.startswith("  |dv|")]
    assert set(ranked) == {"s=1.0", "s=4.0"}
    wheel_rows = [line.split()[1] for line in text.splitlines() if "front:" in line]
    assert wheel_rows == ranked[:1]


@pytest.mark.parametrize(("index", "bad_value"), [(0, ""), (4, "n/a")])
def test_invalid_velocity_at_endpoint_excludes_one_pair(tmp_path, monkeypatch, capsys, index, bad_value):
    speeds = [13.89, 13.90, 14.70, 14.71, 14.72]
    speeds[index] = bad_value
    text = report(tmp_path, monkeypatch, capsys, zip((0, 0.01, 0.02, 0.03, 0.04), speeds),
                  "--wheels", exit_code=1)
    assert f"CSV line {index + 2}: invalid velocity (vel_x={bad_value!r})" in text
    assert "3 valid steps, 0 time breaks" in text
    assert "1 invalid velocity samples, 1 otherwise continuous steps excluded" in text
    assert "max 0.800 m/s" in text
    assert "t=0.02 s=2.0 front:" in text


def test_no_valid_pairs_with_invalid_velocity(tmp_path, monkeypatch, capsys):
    text = report(tmp_path, monkeypatch, capsys,
                  [(0, 0), (0.01, ("NaN", "Inf", 0)), (0.02, 0)], "--wheels", exit_code=1)
    assert "vel_x='NaN', vel_y='Inf'" in text
    assert "0 valid steps, 0 time breaks" in text
    assert "no valid per-step |dv| samples" in text
    assert "|dv| median" not in text
    assert "front:" not in text


@pytest.mark.parametrize(("jolt_at", "stations"), [(3, ["s=3.0"]), (11, ["s=6.0", "s=11.0", "s=16.0"])])
@pytest.mark.parametrize("bad_value", ["", "n/a", "NaN"])
def test_wheel_context_stops_at_invalid_sample_and_time_break(
    tmp_path, monkeypatch, capsys, jolt_at, stations, bad_value,
):
    samples = [(i / 100 + (1 if i >= 17 else 0), bad_value if i == 5 else int(i >= jolt_at))
               for i in range(22)]
    text = report(tmp_path, monkeypatch, capsys, samples, "--wheels", exit_code=1)
    assert "18 valid steps, 1 time breaks" in text
    assert "time break dt=1.0100 s" in text
    wheel_rows = [line for line in text.splitlines() if "front:" in line]
    assert [line.split()[1] for line in wheel_rows] == stations


@pytest.mark.parametrize("bad_time", ["", "NaN", "broken", "Inf", "-Inf"])
def test_invalid_timestamp_reports_partial_ranking(tmp_path, monkeypatch, capsys, bad_time):
    text = report(tmp_path, monkeypatch, capsys,
                  zip((0, 0.01, bad_time, 0.03, 0.04), (13.89, 13.90, 14.70, 14.71, 14.72)),
                  "--wheels", exit_code=1)
    assert f"{tmp_path / 'drive.csv'}: CSV line 4: invalid timestamp (t={bad_time!r})" in text
    assert "4 samples, t 0.04 s, route_s 4 m; 2 valid steps, 0 time breaks" in text
    assert "partial analysis: 1 invalid timestamp samples, 2 adjacent steps excluded" in text
    assert "max 0.010 m/s" in text
    ranked = [line.split()[3] for line in text.splitlines() if line.startswith("  |dv|")]
    assert ranked == ["s=1.0", "s=4.0"]


@pytest.mark.parametrize(("times", "line", "last_time"), [
    (("", 0.01, 0.02), 2, 0.02),
    ((0, 0.01, ""), 4, 0.01),
])
def test_invalid_endpoint_marks_surviving_pair(tmp_path, monkeypatch, capsys, times, line, last_time):
    text = report(tmp_path, monkeypatch, capsys, zip(times, (0, 0.80, 0.81)), exit_code=1)
    assert f"CSV line {line}: invalid timestamp (t='')" in text
    assert f"2 samples, t {last_time} s" in text
    assert "1 valid steps, 0 time breaks" in text
    assert "partial analysis: 1 invalid timestamp samples, 1 adjacent steps excluded" in text


@pytest.mark.parametrize("times", [(0, "NaN", 0.01), ("NaN", "")])
def test_no_valid_pairs_with_invalid_timestamp(tmp_path, monkeypatch, capsys, times):
    text = report(tmp_path, monkeypatch, capsys, zip(times, range(len(times))), "--wheels", exit_code=1)
    assert "0 valid steps, 0 time breaks" in text
    assert "partial analysis:" in text
    assert "no valid per-step |dv| samples" in text
    assert "|dv| median" not in text
    assert "front:" not in text


def test_invalid_timestamp_splits_wheel_context_even_if_neighbors_are_one_step_apart(
    tmp_path, monkeypatch, capsys,
):
    samples = [(i / 100 if i < 5 else "" if i == 5 else (i - 1) / 100, int(i >= 8))
               for i in range(14)]
    text = report(tmp_path, monkeypatch, capsys, samples, "--wheels", exit_code=1)
    assert "11 valid steps, 0 time breaks" in text
    wheel_rows = [line for line in text.splitlines() if "front:" in line]
    assert [line.split()[1] for line in wheel_rows] == ["s=8.0", "s=13.0"]


@pytest.mark.parametrize(("column", "label"), [("t", "timestamp"), ("vel_z", "velocity")])
def test_diagnostic_counts_physical_lines_with_metadata(tmp_path, monkeypatch, capsys, column, label):
    trace = tmp_path / "drive.csv"
    bad_value = "NaN\ninvalid"
    headers = HEADER.split(",")
    with trace.open("w", newline="", encoding="ascii") as output:
        writer = csv.writer(output)
        writer.writerow((*headers, "config_id", "commit"))
        writer.writerow(("# run metadata",))
        writer.writerow(())
        for i, t in enumerate(("+0.00", " .01 ", "0.02", "0.03", "0.04")):
            row = [t, i / 100, 0, 0, i, 0, 0, 0, 0, 0, 35000, 0.06, 1, "laden40", "deadbeef"]
            if i == 2:
                row[headers.index(column)] = bad_value
            writer.writerow(row)

    monkeypatch.setattr(sys, "argv", [str(SCRIPT), str(trace)])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(SCRIPT), run_name="__main__")

    assert exc.value.code == 1
    result = capsys.readouterr()
    assert result.err == ""
    assert f"{trace}: CSV line 6: invalid {label} ({column}={bad_value!r})" in result.out
    assert f"partial analysis: 1 invalid {label} samples" in result.out
    assert "2 valid steps, 0 time breaks" in result.out


@pytest.mark.parametrize(("station", "code", "label"), [
    (102, 0, "102.0"),
    (0, 0, "0.0"),
    ("NaN", 1, "n/a"),
    ("Inf", 1, "n/a"),
    ("-Inf", 1, "n/a"),
    ("", 1, "n/a"),
    ("broken", 1, "n/a"),
])
def test_route_station_does_not_change_jolt_ranking(tmp_path, monkeypatch, capsys, station, code, label):
    text = report(tmp_path, monkeypatch, capsys,
                  zip((0, 0.01, 0.02, 0.03, 0.04), (13.89, 13.90, 14.70, 14.71, 14.72)),
                  "--wheels", exit_code=code, stations=(100, 101, station, 103, 104))

    if code:
        assert f"{tmp_path / 'drive.csv'}: CSV line 4: invalid route station (route_s={station!r})" in text
        assert "partial analysis: 1 invalid route station samples" in text
    else:
        assert "partial analysis" not in text
    assert "4 valid steps, 0 time breaks" in text
    ranked = [line for line in text.splitlines() if line.startswith("  |dv|")]
    assert len(ranked) == 4
    assert ranked[0].startswith(f"  |dv| 0.800 m/s  s={label} m  t=0.02 s")
    assert f"t=0.02 s={label} front:" in text


def test_missing_stations_at_time_break_and_in_coverage(tmp_path, monkeypatch, capsys):
    text = report(tmp_path, monkeypatch, capsys, [(0, 0), (0.01, 0.8), (1, 0.9)],
                  exit_code=1, stations=(100, "", "Inf"))

    assert "t 1 s, route_s n/a m; 1 valid steps, 1 time breaks" in text
    assert "s=n/a -> n/a m" in text
    assert "|dv| 0.800 m/s  s=n/a m  t=0.01 s" in text


@pytest.mark.parametrize(("column", "label", "fallback"), [
    ("speed_kmh", "v=50.0", "v=n/a"),
    ("pitch_deg", "pitch=-1.25", "pitch=n/a"),
    ("x", "pos=(2.0,", "pos=(n/a,"),
    ("y", ", 3.25,", ", n/a,"),
    ("z", ", 4.5)", ", n/a)"),
    ("front_comp", "+0.060/", "n/a/"),
    ("front_fz", "35kN", "n/a"),
])
@pytest.mark.parametrize("bad_value", ["", "broken", "NaN", "Inf", "-Inf"])
@pytest.mark.parametrize("wheels", [False, True])
def test_invalid_display_context_keeps_jolt_ranking(
    tmp_path, monkeypatch, capsys, column, label, fallback, bad_value, wheels,
):
    trace = tmp_path / "drive.csv"
    headers = HEADER.split(",")
    with trace.open("w", newline="", encoding="ascii") as output:
        writer = csv.writer(output)
        writer.writerow(headers)
        for i, velocity in enumerate((13.89, 13.90, 14.70, 14.71, 14.72)):
            row = [i / 100, velocity, 0, 0, 100 + i, 50, -1.25, i, 3.25, 4.5, 35000, 0.06, 1]
            if i == 2:
                row[headers.index(column)] = bad_value
            writer.writerow(row)

    args = ["--wheels"] if wheels else []
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), str(trace), *args])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(SCRIPT), run_name="__main__")

    wheel_column = column.startswith("front_")
    displayed = wheels or not wheel_column
    assert exc.value.code == int(displayed)
    result = capsys.readouterr()
    assert result.err == ""
    diagnostic = f"{trace}: CSV line 4: invalid numeric context ({column}={bad_value!r})"
    assert result.out.count(diagnostic) == int(displayed)
    assert "4 valid steps, 0 time breaks" in result.out
    assert "max 0.800 m/s" in result.out
    ranked = [line for line in result.out.splitlines() if line.startswith("  |dv|")]
    assert [line.split()[3] for line in ranked] == ["s=102.0", "s=103.0", "s=101.0", "s=104.0"]
    top = ("  |dv| 0.800 m/s  s=102.0 m  t=0.02 s  "
           "v=50.0 km/h  pitch=-1.25  pos=(2.0, 3.25, 4.5)")
    assert ranked[0] == (top.replace(label, fallback) if not wheel_column else top)
    wheel_row = "  t=0.02 s=102.0 front:+0.060/35kN/s1"
    if wheel_column:
        wheel_row = wheel_row.replace(label, fallback)
    assert [line for line in result.out.splitlines() if line.startswith("  t=")] == ([wheel_row] if wheels else [])


@pytest.mark.parametrize(("bad_index", "ranked_stations", "valid_steps", "last_time"), [
    (None, ["102.0", "103.0", "101.0", "104.0"], 4, "0.04"),
    (0, ["102.0", "103.0", "104.0"], 3, "0.04"),
    (2, ["101.0", "104.0"], 2, "0.04"),
    (4, ["102.0", "103.0", "101.0"], 3, "0.03"),
])
@pytest.mark.parametrize("width", [12, 8])
def test_wrong_width_preserves_ranking_of_adjacent_valid_rows(
    tmp_path, monkeypatch, capsys, bad_index, ranked_stations, valid_steps, last_time, width,
):
    trace = tmp_path / "drive.csv"
    with trace.open("w", newline="", encoding="ascii") as output:
        writer = csv.writer(output)
        writer.writerow("t,speed_kmh,pitch_deg,x,y,z,vel_x,vel_y,vel_z,route_s,hud_speed_kmh".split(","))
        for i, velocity in enumerate((0.01, 0.02, 0.03, 0.035, 0.04)):
            row = (i / 100, 20, 0, i, 0, 0, velocity, 0, 0.8 if i == 2 else 0, 100 + i, 20)
            if i == bad_index:
                row = (*row[:8], 0, *row[8:]) if width == 12 else row[:8]
            writer.writerow(row)

    monkeypatch.setattr(sys, "argv", [str(SCRIPT), str(trace)])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(SCRIPT), run_name="__main__")

    assert exc.value.code == int(bad_index is not None)
    result = capsys.readouterr()
    assert result.err == ""
    assert f"t {last_time} s, route_s {103 if bad_index == 4 else 104} m;" in result.out
    assert f"{valid_steps} valid steps, 0 time breaks" in result.out
    if bad_index is None:
        assert "partial analysis" not in result.out
    else:
        assert f"{trace}: CSV line {bad_index + 2}: found {width} fields, expected 11" in result.out
        assert f"partial analysis: 1 wrong-width samples, {4 - valid_steps} adjacent steps excluded" in result.out
    assert f"max {'0.010' if bad_index == 2 else '0.800'} m/s" in result.out
    ranked = [line.split()[3] for line in result.out.splitlines() if line.startswith("  |dv|")]
    assert ranked == [f"s={station}" for station in ranked_stations]


@pytest.mark.parametrize("surface", [None, "", "n/a", "NaN", "1.5", "1.0", "1e0", "-1", "0", "1"])
@pytest.mark.parametrize("wheels", [False, True])
def test_surface_id_preserves_ranking_and_other_wheel_context(
    tmp_path, monkeypatch, capsys, surface, wheels,
):
    trace = tmp_path / "drive.csv"
    headers = HEADER.split(",")
    if surface is None:
        headers.remove("front_surface")
    with trace.open("w", newline="", encoding="ascii") as output:
        writer = csv.writer(output)
        writer.writerow((*headers, "rear_fz", "rear_comp", "rear_surface"))
        for i, velocity in enumerate((13.89, 13.90, 14.70, 14.71, 14.72)):
            row = (i / 100, velocity, 0, 0, 100 + i, 50, 0, i, 0, 0, 20000, 0.1)
            if surface is not None:
                row = (*row, surface if i == 2 else "1")
            writer.writerow((*row, 30000, 0.2, 1))

    args = ["--wheels"] if wheels else []
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), str(trace), *args])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(SCRIPT), run_name="__main__")

    valid_id = surface in ("0", "1")
    assert exc.value.code == int(wheels and not valid_id)
    result = capsys.readouterr()
    assert result.err == ""
    assert "4 valid steps, 0 time breaks" in result.out
    assert "max 0.800 m/s" in result.out
    ranked = [line for line in result.out.splitlines() if line.startswith("  |dv|")]
    assert [line.split()[3] for line in ranked] == ["s=102.0", "s=103.0", "s=101.0", "s=104.0"]
    assert ranked[0].startswith("  |dv| 0.800 m/s  s=102.0 m")
    wheel_rows = [line for line in result.out.splitlines() if line.startswith("  t=")]
    if wheels:
        label = f"s{surface}" if valid_id else "n/a"
        assert wheel_rows == [f"  t=0.02 s=102.0 front:+0.100/20kN/{label} rear:+0.200/30kN/s1"]
    else:
        assert wheel_rows == []
    if wheels and not valid_id:
        diagnostic = (f"{trace}: missing CSV column: front_surface" if surface is None else
                      f"{trace}: CSV line 4: invalid surface ID (front_surface={surface!r})")
        assert result.out.count(diagnostic) == 1
    else:
        assert "front_surface" not in result.out


@pytest.mark.parametrize(("wheel_fields", "args", "missing", "context"), [
    (("w0_fz", "w0_comp", "w0_surface", "w1_fz", "w1_comp", "w1_surface"), ("--wheels",), (),
     "w0:+0.280/78kN/s2 w1:+0.060/24kN/s0"),
    (("w0_comp", "w0_surface", "w1_fz", "w1_comp", "w1_surface"), ("--wheels",), ("w0_fz",),
     "w0:+0.280/n/a/s2 w1:+0.060/24kN/s0"),
    (("w0_comp", "w0_surface", "w1_comp", "w1_surface"), ("--wheels",), ("w0_fz", "w1_fz"),
     "w0:+0.280/n/a/s2 w1:+0.060/n/a/s0"),
    (("w0_surface", "w1_comp"), ("--wheels",), ("w0_comp", "w0_fz", "w1_fz", "w1_surface"),
     "w0:n/a/n/a/s2 w1:+0.060/n/a/n/a"),
    (("w0_fx",), ("--wheels",), ("w0_comp", "w0_fz", "w0_surface"), "w0:n/a/n/a/n/a"),
    ((), ("--wheels",), (), None),
    ((), (), (), None),
])
def test_wheel_header_keeps_ranking_when_context_is_incomplete(
    tmp_path, monkeypatch, capsys, wheel_fields, args, missing, context,
):
    trace = tmp_path / "drive.csv"
    headers = HEADER.split(",")[:10]
    with trace.open("w", newline="", encoding="ascii") as output:
        writer = csv.writer(output)
        writer.writerow((*headers, "kingpin_fz", "kingpin_fx", "kingpin_fy", *wheel_fields))
        values = {"w0_fz": 78000, "w0_comp": 0.28, "w0_surface": 2, "w0_fx": 300,
                  "w1_fz": 24000, "w1_comp": 0.06, "w1_surface": 0}
        for i, velocity in enumerate((13.89, 13.90, 14.70, 14.71, 14.72)):
            writer.writerow((i / 100, velocity, 0, 0, 100 + i, 50, 0, i, 0, 0,
                             20000, 0, 0, *(values[field] for field in wheel_fields)))

    monkeypatch.setattr(sys, "argv", [str(SCRIPT), str(trace), *args])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(SCRIPT), run_name="__main__")

    no_wheel_data = args == ("--wheels",) and not wheel_fields
    assert exc.value.code == int(bool(missing) or no_wheel_data)
    result = capsys.readouterr()
    assert result.err == ""
    assert "kingpin" not in result.out
    assert "4 valid steps, 0 time breaks" in result.out
    assert "max 0.800 m/s" in result.out
    ranked = [line for line in result.out.splitlines() if line.startswith("  |dv|")]
    assert len(ranked) == 4
    assert ranked[0].startswith("  |dv| 0.800 m/s  s=102.0 m")
    assert result.out.count("no wheel data for --wheels") == int(no_wheel_data)
    assert result.out.count("missing CSV column:") == len(missing)
    for column in missing:
        assert f"{trace}: missing CSV column: {column}" in result.out
    wheel_rows = [line for line in result.out.splitlines() if line.startswith("  t=")]
    assert wheel_rows == ([f"  t=0.02 s=102.0 {context}"] if context else [])


def test_wrong_width_splits_wheel_context_and_counts_physical_lines(tmp_path, monkeypatch, capsys):
    trace = tmp_path / "drive.csv"
    with trace.open("w", newline="", encoding="ascii") as output:
        writer = csv.writer(output)
        writer.writerow((*HEADER.split(","), "config_id", "commit"))
        writer.writerow(("# run metadata",))
        writer.writerow(())
        for i in range(14):
            if i == 5:
                writer.writerow(("0.05", i))  # This row cannot be interpreted as a sample.
            else:
                t = i / 100 if i < 5 else (i - 1) / 100
                writer.writerow((t, int(i >= 8), 0, 0, i, 0, 0, 0, 0, 0, 35000, 0.06, 1,
                                 "laden,40\nmanual", "deadbeef"))

    monkeypatch.setattr(sys, "argv", [str(SCRIPT), str(trace), "--wheels"])
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(SCRIPT), run_name="__main__")

    assert exc.value.code == 1
    result = capsys.readouterr()
    assert result.err == ""
    assert f"{trace}: CSV line 14: found 2 fields, expected 15" in result.out
    assert "11 valid steps, 0 time breaks" in result.out
    assert "partial analysis: 1 wrong-width samples, 2 adjacent steps excluded" in result.out
    wheel_rows = [line for line in result.out.splitlines() if "front:" in line]
    assert [line.split()[1] for line in wheel_rows] == ["s=8.0", "s=13.0"]
