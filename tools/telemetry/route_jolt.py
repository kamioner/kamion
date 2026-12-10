# /// script
# requires-python = ">=3.10"
# ///
"""Find jolts in a Unity vehicle telemetry CSV (VehicleTelemetryRecorder, columns vel_x/vel_y/vel_z/route_s).

Usage:
    uv run tools/telemetry/route_jolt.py artifacts/device/<serial>/<ts>/telemetry/drive-*.csv
        [--top 8] [--wheels] [--step-seconds 0.01]

Record on the phone with `pwsh scripts/device-metrics.ps1 -Serial <s> -Launch -DurationSeconds 100 -Scene WorldC
-Autopilot route -Speed 50 -Trailer 40 -Extra telemetry=1`, then
`adb -s <s> pull /sdcard/Android/data/com.woogitsugames.kamion/files/telemetry <dir>`.

Prints the largest per-step body velocity changes |dv| (m/s per physics step) with the route position.
Time breaks are listed separately. With --wheels, shows compression / load / surface in the worst step's segment.
If there are no valid steps, reports the CSV path and expected time step and exits 1.
Duplicate headers for columns used by the report cause exit 2 before any samples are analyzed.
Malformed CSV quoting causes exit 2 with the physical line where the record starts, before ranking.
Rows with a different field count than the header split segments and cause exit 1 after reporting valid steps.
Invalid velocity samples split segments and cause exit 1 after reporting the valid steps.
Invalid timestamps split segments, mark the report as partial and cause exit 1.
Repeated or decreasing timestamps also split segments, mark the report as partial and cause exit 1.
Invalid route stations mark the report as partial and cause exit 1 without excluding steps.
Invalid numeric context in displayed ranking or wheel rows is shown as n/a and causes exit 1.
With --wheels, missing wheel context columns, no detected wheel columns, and invalid surface IDs in
displayed rows also cause exit 1. Available wheel fields still appear, with missing values shown as n/a.
Reference (A16, 40 t, 50 km/h): median
|dv| ~0.005 m/s, p99 ~0.07 m/s; a kerb strike shows as 0.5-0.7 m/s plus a wheel Fz spike (several x static load).
"""
from __future__ import annotations

import argparse
import csv
import math
import statistics
from bisect import bisect_right
from collections import Counter


# ADR 0004 and DrivingLabBootstrap set 100 Hz in driving scenes. VehicleTelemetryRecorder
# records m.Time once per FixedUpdate. CsvRecorder rounds each timestamp to four decimals,
# so a difference can accumulate up to one unit of the CSV time resolution in rounding error.
DEFAULT_STEP_S = 0.01
CSV_TIME_RESOLUTION_S = 0.0001
WHEEL_CONTEXT_SUFFIXES = ("_comp", "_fz", "_surface")
# Additional wheel fields from VehicleTelemetryRecorder can identify a wheel even when
# all three columns needed for the context display are missing.
WHEEL_SUFFIXES = (*WHEEL_CONTEXT_SUFFIXES, "_fx", "_fy", "_slip", "_alpha_deg", "_omega",
                  "_brake_t", "_abs", "_drive_t", "_tire_defl", "_contact")
COUPLING_COLUMNS = {"kingpin_fx", "kingpin_fy", "kingpin_fz"}


def finite_float(raw: str | None) -> float | None:
    try:
        value = float(raw)
    except (TypeError, ValueError):
        return None
    return value if math.isfinite(value) else None


def station_label(station: float | None, decimals: int = 1) -> str:
    return "n/a" if station is None else f"{station:.{decimals}f}"


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("csv")
    ap.add_argument("--top", type=int, default=8)
    ap.add_argument("--wheels", action="store_true")
    ap.add_argument("--step-seconds", type=float, default=DEFAULT_STEP_S,
                    help="recorded physics step in seconds (default: %(default)s from ADR 0004)")
    a = ap.parse_args()
    if not math.isfinite(a.step_seconds) or a.step_seconds < CSV_TIME_RESOLUTION_S:
        ap.error(f"--step-seconds must be finite and at least {CSV_TIME_RESOLUTION_S} s")
    if a.top < 0:
        ap.error("--top must be non-negative")

    def csv_records(reader):
        while True:
            line = reader.line_num + 1
            try:
                fields = next(reader, None)
            except csv.Error as exc:
                ap.error(f"{a.csv}: CSV line {line}: invalid CSV syntax: {exc}")
            if fields is None:
                return
            yield line, fields

    velocity_columns = ("vel_x", "vel_y", "vel_z")
    with open(a.csv, newline="") as f:
        records = csv_records(csv.reader(f, strict=True))
        _, headers = next(records, (1, []))
        used_columns = {"t", *velocity_columns, "route_s", "speed_kmh", "pitch_deg", "x", "y", "z"}
        wheels = []
        if a.wheels:
            wheels = list(dict.fromkeys(
                name[:-len(suffix)]
                for name in headers if name not in COUPLING_COLUMNS
                for suffix in WHEEL_SUFFIXES if name.endswith(suffix) and len(name) > len(suffix)
            ))
        wheel_context_columns = [wheel + suffix for wheel in wheels for suffix in WHEEL_CONTEXT_SUFFIXES]
        used_columns.update(wheel_context_columns)
        duplicates = [name for name, count in Counter(headers).items() if count > 1 and name in used_columns]
        if duplicates:
            ap.error(f"{a.csv}: duplicate CSV column(s): {', '.join(duplicates)}")
        missing_wheel_columns = [column for column in wheel_context_columns if column not in headers]
        for column in missing_wheel_columns:
            print(f"  {a.csv}: missing CSV column: {column}")
        no_wheel_data = a.wheels and not wheels
        if no_wheel_data:
            print(f"  {a.csv}: no wheel data for --wheels")
        samples = []
        invalid_widths = 0
        for line, fields in records:
            # Skip blank and comment-only records. A timestamp with sample data must be checked.
            if fields and not (fields[0].lstrip().startswith("#") and not any(fields[1:])):
                if len(fields) == len(headers):
                    samples.append((line, dict(zip(headers, fields))))
                else:
                    print(f"  {a.csv}: CSV line {line}: found {len(fields)} fields, expected {len(headers)}")
                    # Preserve the sample position so analysis cannot bridge this row.
                    samples.append((line, None))
                    invalid_widths += 1
    if not all(column in headers for column in velocity_columns):
        raise SystemExit("no vel_x/vel_y/vel_z columns - record with a build that has them (telemetry=1)")
    if "t" not in headers:
        ap.error(f"{a.csv}: missing CSV column: t")
    rows = []
    times = []
    vel = []
    stations = []
    has_station = "route_s" in headers
    invalid_stations = 0
    invalid_times = 0
    invalid_velocities = 0
    last_timed_index = None
    for i, (line, row) in enumerate(samples):
        rows.append(row)
        if row is None:
            stations.append(None)
            times.append(None)
            vel.append(None)
            continue
        raw_station = row.get("route_s")
        station = finite_float(raw_station) if has_station else None
        stations.append(station)
        if has_station and station is None:
            print(f"  {a.csv}: CSV line {line}: invalid route station (route_s={raw_station!r})")
            invalid_stations += 1

        raw_time = row.get("t")
        timestamp = finite_float(raw_time)
        if timestamp is None:
            print(f"  {a.csv}: CSV line {line}: invalid timestamp (t={raw_time!r})")
            invalid_times += 1
            times.append(None)
            vel.append(None)
            continue
        times.append(timestamp)
        last_timed_index = i
        velocity = tuple(finite_float(row[column]) for column in velocity_columns)
        invalid = [column for column, value in zip(velocity_columns, velocity) if value is None]
        if invalid:
            details = ", ".join(f"{column}={row[column]!r}" for column in invalid)
            print(f"  {a.csv}: CSV line {line}: invalid velocity ({details})")
            invalid_velocities += 1
            vel.append(None)
        else:
            vel.append(velocity)
    changes = []
    breaks = []
    bounds = [0]
    invalid_steps = 0
    wrong_width_steps = 0
    untimed_steps = 0
    for i in range(1, len(rows)):
        previous_time, current_time = times[i - 1], times[i]
        if rows[i - 1] is None or rows[i] is None:
            wrong_width_steps += 1
        elif previous_time is None or current_time is None:
            untimed_steps += 1
        else:
            dt = current_time - previous_time
            # Round below the CSV precision to avoid binary float noise at the tolerance boundary.
            if not (dt > 0 and round(abs(dt - a.step_seconds), 9) <= CSV_TIME_RESOLUTION_S):
                breaks.append(i)
            elif vel[i - 1] is None or vel[i] is None:
                invalid_steps += 1
            else:
                changes.append((i, math.dist(vel[i], vel[i - 1])))
                continue
        bounds.append(i)
    bounds.append(len(rows))
    coverage = f"{len(rows) - invalid_widths - invalid_times} samples"
    if last_timed_index is not None:
        coverage += (f", t {rows[last_timed_index]['t']} s, "
                     f"route_s {station_label(stations[last_timed_index], 0)} m")
    print(f"{coverage}; {len(changes)} valid steps, {len(breaks)} time breaks (expected dt {a.step_seconds:g} s)")
    if invalid_widths:
        print(f"  partial analysis: {invalid_widths} wrong-width samples, {wrong_width_steps} adjacent steps excluded")
    if invalid_times:
        print(f"  partial analysis: {invalid_times} invalid timestamp samples, {untimed_steps} adjacent steps excluded")
    if invalid_velocities:
        print(f"  partial analysis: {invalid_velocities} invalid velocity samples, "
              f"{invalid_steps} otherwise continuous steps excluded")
    if invalid_stations:
        print(f"  partial analysis: {invalid_stations} invalid route station samples")
    non_increasing_steps = 0
    for i in breaks:
        dt = times[i] - times[i - 1]
        if dt <= 0:
            line, row = samples[i]
            previous_raw_time = rows[i - 1]["t"]
            print(f"  {a.csv}: CSV line {line}: non-increasing timestamp "
                  f"(previous t={previous_raw_time!r}, current t={row['t']!r})")
            non_increasing_steps += 1
        print(f"  time break dt={dt:.4f} s  "
              f"t={times[i - 1]:.4f} -> {times[i]:.4f} s  "
              f"s={station_label(stations[i - 1])} -> {station_label(stations[i])} m")
    if non_increasing_steps:
        print(f"  partial analysis: {non_increasing_steps} non-increasing timestamp pairs excluded")

    if not changes:
        print(f"  {a.csv}: no valid per-step |dv| samples (expected dt {a.step_seconds:g} s)")
        return 1

    exit_code = int(bool(invalid_widths or invalid_times or invalid_velocities or invalid_stations or non_increasing_steps
                         or missing_wheel_columns or no_wheel_data))
    s = sorted(dv for _, dv in changes)

    def context_value(i: int, column: str, fmt: str, *, divisor: float = 1) -> str:
        nonlocal exit_code
        if column in missing_wheel_columns:
            return "n/a"
        line, row = samples[i]
        raw = row.get(column)
        value = finite_float(raw)
        if value is None:
            print(f"  {a.csv}: CSV line {line}: invalid numeric context ({column}={raw!r})")
            exit_code = 1
            return "n/a"
        return fmt.format(value / divisor)

    print(f"|dv| median {statistics.median(s):.4f}, p99 {s[int(len(s) * 0.99)]:.3f}, max {s[-1]:.3f} m/s")
    order = sorted(changes, key=lambda change: change[1], reverse=True)[:a.top]
    for i, dv in order:
        speed = context_value(i, "speed_kmh", "{:.1f}")
        pitch = context_value(i, "pitch_deg", "{:.2f}")
        x = context_value(i, "x", "{:.1f}")
        y = context_value(i, "y", "{:.2f}")
        z = context_value(i, "z", "{:.1f}")
        print(f"  |dv| {dv:.3f} m/s  s={station_label(stations[i])} m  t={times[i]:.2f} s  "
              f"v={speed} km/h  pitch={pitch}  pos=({x}, {y}, {z})")
    if wheels and order:
        w0 = order[0][0]
        segment = bisect_right(bounds, w0)
        start = max(bounds[segment - 1], w0 - 60)
        stop = min(bounds[segment], w0 + 10)
        # Keep the five-sample stride anchored at the ranked step.
        for i in range(start + (w0 - start) % 5, stop, 5):
            line, row = samples[i]
            cells = []
            for wheel in wheels:
                compression = context_value(i, wheel + "_comp", "{:+.3f}")
                load = context_value(i, wheel + "_fz", "{:.0f}kN", divisor=1000)
                column = wheel + "_surface"
                raw_surface = row.get(column)
                surface = "n/a"
                if raw_surface is not None:
                    # The recorder writes non-negative SurfaceId integers as ASCII decimal digits.
                    if raw_surface.isascii() and raw_surface.isdecimal():
                        surface = f"s{raw_surface}"
                    else:
                        print(f"  {a.csv}: CSV line {line}: invalid surface ID ({column}={raw_surface!r})")
                        exit_code = 1
                cells.append(f"{wheel}:{compression}/{load}/{surface}")
            print(f"  t={times[i]:.2f} s={station_label(stations[i])} {' '.join(cells)}")
    return exit_code


if __name__ == "__main__":
    raise SystemExit(main())
