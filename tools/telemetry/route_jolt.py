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
Duplicate headers for columns used by the report cause exit 2 before any samples are analyzed.
Non-finite velocity samples split segments and cause exit 1 after reporting the valid steps.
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
    velocity_columns = ("vel_x", "vel_y", "vel_z")
    with open(a.csv, newline="") as f:
        reader = csv.DictReader(f)
        headers = reader.fieldnames or []
        used_columns = {"t", *velocity_columns, "route_s", "speed_kmh", "pitch_deg", "x", "y", "z"}
        wheels = []
        if a.wheels:
            wheels = [name[:-3] for name in headers if name.endswith("_fz") and name != "kingpin_fz"]
            used_columns.update(wheel + suffix for wheel in wheels for suffix in ("_comp", "_fz", "_surface"))
        duplicates = [name for name, count in Counter(headers).items() if count > 1 and name in used_columns]
        if duplicates:
            ap.error(f"{a.csv}: duplicate CSV column(s): {', '.join(duplicates)}")
        samples = [(reader.line_num, r) for r in reader if r.get("t") and r["t"][:1].isdigit()]
    if not samples or not all(column in samples[0][1] for column in velocity_columns):
        raise SystemExit("no vel_x/vel_y/vel_z columns - record with a build that has them (telemetry=1)")
    rows = []
    vel = []
    invalid_samples = 0
    for line, row in samples:
        rows.append(row)
        velocity = tuple(float(row[column]) for column in velocity_columns)
        invalid = [column for column, value in zip(velocity_columns, velocity) if not math.isfinite(value)]
        if invalid:
            details = ", ".join(f"{column}={row[column]}" for column in invalid)
            print(f"  CSV line {line}: non-finite velocity ({details})")
            invalid_samples += 1
            vel.append(None)
        else:
            vel.append(velocity)
    times = [float(r["t"]) for r in rows]
    changes = []
    breaks = []
    bounds = [0]
    invalid_steps = 0
    for i in range(1, len(rows)):
        dt = times[i] - times[i - 1]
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
    print(f"{len(rows)} samples, t {rows[-1]['t']} s, route_s {float(rows[-1]['route_s']):.0f} m; "
          f"{len(changes)} valid steps, {len(breaks)} time breaks (expected dt {a.step_seconds:g} s)")
    if invalid_samples:
        print(f"  {invalid_samples} invalid velocity samples, {invalid_steps} otherwise continuous steps excluded")
    for i in breaks:
        print(f"  time break dt={times[i] - times[i - 1]:.4f} s  "
              f"t={times[i - 1]:.4f} -> {times[i]:.4f} s  "
              f"s={float(rows[i - 1]['route_s']):.1f} -> {float(rows[i]['route_s']):.1f} m")

    s = sorted(dv for _, dv in changes)
    if not s:
        print("  no valid per-step |dv| samples")
        return int(invalid_samples > 0)
    print(f"|dv| median {statistics.median(s):.4f}, p99 {s[int(len(s) * 0.99)]:.3f}, max {s[-1]:.3f} m/s")
    order = sorted(changes, key=lambda change: change[1], reverse=True)[:a.top]
    for i, dv in order:
        r = rows[i]
        print(f"  |dv| {dv:.3f} m/s  s={float(r['route_s']):.1f} m  t={float(r['t']):.2f} s  "
              f"v={float(r['speed_kmh']):.1f} km/h  pitch={float(r['pitch_deg']):.2f}  pos=({float(r['x']):.1f}, {float(r['y']):.2f}, {float(r['z']):.1f})")
    if a.wheels and order:
        w0 = order[0][0]
        segment = bisect_right(bounds, w0)
        start = max(bounds[segment - 1], w0 - 60)
        stop = min(bounds[segment], w0 + 10)
        # Keep the five-sample stride anchored at the ranked step.
        for r in rows[start + (w0 - start) % 5:stop:5]:
            cells = " ".join(f"{w}:{float(r[w + '_comp']):+.3f}/{float(r[w + '_fz']) / 1000:.0f}kN/s{r[w + '_surface']}" for w in wheels)
            print(f"  t={float(r['t']):.2f} s={float(r['route_s']):.1f} {cells}")
    return int(invalid_samples > 0)


if __name__ == "__main__":
    raise SystemExit(main())
