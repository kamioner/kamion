import csv
import runpy
import sys
from pathlib import Path

import pytest


SCRIPT = Path(__file__).resolve().parents[2] / "tools/telemetry/route_jolt.py"
HEADER = "t,vel_x,vel_y,vel_z,route_s,speed_kmh,pitch_deg,x,y,z,front_fz,front_comp,front_surface"


def report(tmp_path, monkeypatch, capsys, samples, *args, exit_code=0):
    trace = tmp_path / "drive.csv"
    with trace.open("w", newline="", encoding="ascii") as output:
        writer = csv.writer(output)
        writer.writerow(HEADER.split(","))
        for i, (t, velocity) in enumerate(samples):
            if not isinstance(velocity, tuple):
                velocity = (velocity, 0, 0)
            writer.writerow((t, *velocity, i, 0, 0, 0, 0, 0, 35000, 0.06, 1))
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


def test_csv_rounding_and_missing_step(tmp_path, monkeypatch, capsys):
    text = report(tmp_path, monkeypatch, capsys,
                  [(100.0, 0), (100.0099, 0), (100.02, 0), (100.04, 1), (100.05, 1)])
    assert "3 valid steps, 1 time breaks" in text
    assert "time break dt=0.0200 s" in text
    assert "|dv| median 0.0000, p99 0.000, max 0.000 m/s" in text
    ranked = [line.split()[3] for line in text.splitlines() if line.startswith("  |dv|")]
    assert ranked == ["s=1.0", "s=2.0", "s=4.0"]


@pytest.mark.parametrize("times", [(0,), (0.01, 0.01, 0, 10)])
def test_no_valid_steps_even_with_wheels(tmp_path, monkeypatch, capsys, times):
    text = report(tmp_path, monkeypatch, capsys, zip(times, range(len(times))), "--wheels")
    assert f"0 valid steps, {len(times) - 1} time breaks" in text
    assert "no valid per-step |dv| samples" in text
    assert "front:" not in text


def test_finite_control_keeps_all_four_steps(tmp_path, monkeypatch, capsys):
    text = report(tmp_path, monkeypatch, capsys,
                  zip((0, 0.01, 0.02, 0.03, 0.04), (0, 0.01, 0.03, 0.05, 0.09)))
    assert "4 valid steps, 0 time breaks" in text
    assert "|dv| median 0.0200, p99 0.040, max 0.040 m/s" in text


@pytest.mark.parametrize(("velocity", "diagnostic"), [
    (("NaN", 0, 0), "vel_x=NaN"),
    ((0, "Inf", 0), "vel_y=Inf"),
    ((0, 0, "-Inf"), "vel_z=-Inf"),
])
def test_non_finite_velocity_excludes_both_pairs(tmp_path, monkeypatch, capsys, velocity, diagnostic):
    text = report(tmp_path, monkeypatch, capsys,
                  zip((0, 0.01, 0.02, 0.03, 0.04), (0, 0.01, velocity, 0.05, 0.09)),
                  "--wheels", exit_code=1)
    assert f"CSV line 4: non-finite velocity ({diagnostic})" in text
    assert "2 valid steps, 0 time breaks" in text
    assert "1 invalid velocity samples, 2 otherwise continuous steps excluded" in text
    assert "|dv| median 0.0250, p99 0.040, max 0.040 m/s" in text
    ranked = [line.split()[1:4] for line in text.splitlines() if line.startswith("  |dv|")]
    assert ranked == [["0.040", "m/s", "s=4.0"], ["0.010", "m/s", "s=1.0"]]


def test_no_valid_pairs_with_invalid_velocity(tmp_path, monkeypatch, capsys):
    text = report(tmp_path, monkeypatch, capsys,
                  [(0, 0), (0.01, ("NaN", "Inf", 0)), (0.02, 0)], "--wheels", exit_code=1)
    assert "vel_x=NaN, vel_y=Inf" in text
    assert "0 valid steps, 0 time breaks" in text
    assert "no valid per-step |dv| samples" in text
    assert "|dv| median" not in text
    assert "front:" not in text


@pytest.mark.parametrize(("jolt_at", "stations"), [(3, ["s=3.0"]), (11, ["s=6.0", "s=11.0", "s=16.0"])])
def test_wheel_context_stops_at_invalid_sample_and_time_break(
    tmp_path, monkeypatch, capsys, jolt_at, stations,
):
    samples = [(i / 100 + (1 if i >= 17 else 0), "NaN" if i == 5 else int(i >= jolt_at))
               for i in range(22)]
    text = report(tmp_path, monkeypatch, capsys, samples, "--wheels", exit_code=1)
    assert "18 valid steps, 1 time breaks" in text
    assert "time break dt=1.0100 s" in text
    wheel_rows = [line for line in text.splitlines() if "front:" in line]
    assert [line.split()[1] for line in wheel_rows] == stations
