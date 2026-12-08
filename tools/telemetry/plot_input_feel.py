# /// script
# requires-python = ">=3.10"
# dependencies = ["matplotlib>=3.8", "numpy>=1.26"]
# ///
"""Plot PC input-feel traces (physics-runner --input-feel, drive-feel-s24) to PNG, before vs after.

Usage:
    uv run tools/telemetry/plot_input_feel.py <before_dir> [<after_dir>] --cases keyhold50_high,keylc80 --out DIR

One PNG per case: command, cab wheel, road-wheel angle, lateral offset (and target), yaw rate, lateral acceleration
(tractor / trailer), articulation; before = grey, after = blue. One measure per panel, no dual axes.
With one directory, plot a single blue series without an A/B legend. Every requested case must have a CSV
in each supplied directory. All required columns must appear exactly once in the CSV header and contain
finite values, including the lateral target. CSV quoting is checked in strict mode.
Each nonblank record must have as many fields as the header.
Timestamps must be strictly increasing in CSV order.
A/B traces must have at least two samples per side and start and end at the same
recorded times. Invalid inputs are reported by case and side before any PNG is written (exit 2).
For A/B acceptance, --max-gap-seconds limits the interval between consecutive samples
on both sides using the decimal timestamps recorded in the CSV.
"""
from __future__ import annotations

import argparse
import csv
import math
from decimal import Decimal, InvalidOperation, ROUND_CEILING, localcontext
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402
import numpy as np  # noqa: E402

PANELS = [("cmd", "Komenda (klawisz -1/0/1 / gałka) [-]"), ("column_deg", "Kierownica w kabinie [deg]"),
          ("roadwheel_deg", "Kąt kół [deg]"), ("lat_m", "Przesunięcie boczne [m]"),
          ("yaw_rate_dps", "Prędkość odchylania [deg/s]"), ("lat_accel_ms2", "Przysp. boczne ciągnika [m/s²]"),
          ("trailer_lat_accel_ms2", "Przysp. boczne naczepy [m/s²]"), ("articulation_deg", "Kąt przegubu [deg]"),
          ("kmh", "Prędkość [km/h]")]
REQUIRED_COLUMNS = ("t", *(key for key, _ in PANELS), "target_m")


def positive_seconds(raw: str) -> Decimal:
    try:
        value = Decimal(raw)
    except InvalidOperation:
        raise argparse.ArgumentTypeError("expected a finite positive number of seconds") from None
    if not value.is_finite() or value <= 0:
        raise argparse.ArgumentTypeError("expected a finite positive number of seconds")
    return value


def csv_records(reader):
    while True:
        start_line = reader.line_num + 1
        try:
            record = next(reader, None)
        except csv.Error as exc:
            raise ValueError(f"CSV line {start_line}: invalid CSV syntax: {exc}") from None
        if record is None:
            return
        yield start_line, record


def load(p: Path, max_gap_seconds: Decimal | None = None) -> dict[str, np.ndarray]:
    samples = {key: [] for key in REQUIRED_COLUMNS}
    lines = []
    recorded_times = []
    with p.open(newline="") as f:
        reader = csv.reader(f, strict=True)
        records = csv_records(reader)
        _, fields = next(records, (1, []))
        duplicates = [key for key in REQUIRED_COLUMNS if fields.count(key) > 1]
        if duplicates:
            raise ValueError(f"CSV header at line 1 has duplicate required columns: {', '.join(duplicates)}")
        missing = [key for key in REQUIRED_COLUMNS if key not in fields]
        if missing:
            raise ValueError(f"CSV header at line 1 missing required columns: {', '.join(missing)}")
        for record_line, record in records:
            if not record:
                continue
            if len(record) != len(fields):
                raise ValueError(f"CSV line {record_line}: expected {len(fields)} fields, got {len(record)}")
            row = dict(zip(fields, record))
            lines.append(reader.line_num)
            for key, values in samples.items():
                raw = row[key]
                try:
                    value = float(raw)
                except (TypeError, ValueError):
                    raise ValueError(
                        f"CSV line {reader.line_num}: column {key} has invalid value {raw!r}"
                    ) from None
                if not math.isfinite(value):
                    raise ValueError(f"CSV line {reader.line_num}: column {key} has non-finite value {raw!r}")
                values.append(value)
            if max_gap_seconds is not None:
                try:
                    recorded_times.append(Decimal(row["t"]))
                except InvalidOperation:
                    raise ValueError(f"CSV line {reader.line_num}: invalid decimal timestamp {row['t']!r}") from None
    trace = {key: np.array(values) for key, values in samples.items()}
    t = trace["t"]
    violations = np.flatnonzero(t[1:] <= t[:-1])
    if violations.size:
        previous = violations[0]
        current = previous + 1
        raise ValueError(
            f"timestamps must strictly increase: CSV line {lines[current]} has {t[current]} s, "
            f"previous sample at line {lines[previous]} has {t[previous]} s"
        )
    if max_gap_seconds is not None:
        with localcontext() as context:
            # Keep the limit representable and round upward so an excess cannot round down to it.
            context.prec = max(context.prec, len(max_gap_seconds.as_tuple().digits))
            context.rounding = ROUND_CEILING
            for current, (start, end) in enumerate(zip(recorded_times, recorded_times[1:]), start=1):
                gap = end - start
                if gap > max_gap_seconds:
                    raise ValueError(
                        f"timestamp gap {gap} s exceeds limit {max_gap_seconds} s: "
                        f"CSV line {lines[current - 1]} has {start} s, "
                        f"CSV line {lines[current]} has {end} s"
                    )
    return trace


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("dirs", nargs="+", type=Path)
    ap.add_argument("--cases", required=True)
    ap.add_argument("--out", type=Path, required=True)
    ap.add_argument("--max-gap-seconds", type=positive_seconds,
                    help="maximum allowed interval between consecutive samples on each side of an A/B comparison")
    a = ap.parse_args()
    if len(a.dirs) > 2:
        ap.error("expected one directory for a single series or two directories for an A/B comparison")
    comparison = len(a.dirs) == 2
    if a.max_gap_seconds is not None and not comparison:
        ap.error("--max-gap-seconds requires two directories for an A/B comparison")
    styles = [("#8a8980", "przed"), ("#2a78d6", "po")] if comparison else [("#2a78d6", "")]
    sources = list(zip(styles, a.dirs))
    cases = a.cases.split(",")
    missing = []
    for case in cases:
        for (_, label), directory in sources:
            path = directory / f"{case}.csv"
            if not path.is_file():
                missing.append(f"{case} ({label or 'pojedynczy'}): {path}")
    if missing:
        ap.error("missing trace CSV:\n  " + "\n  ".join(missing))

    traces = {}
    coverage_errors = []
    for case in cases:
        case_traces = []
        ranges = []
        for (_, label), directory in sources:
            path = directory / f"{case}.csv"
            source = f"{case} ({label or 'pojedynczy'}): {path}"
            try:
                trace = load(path, a.max_gap_seconds)
            except ValueError as exc:
                ap.error(f"{source}: {exc}")
            t = trace["t"]
            if comparison:
                if t.size < 2:
                    coverage_errors.append(f"{source}: expected at least 2 samples, got {t.size}")
                    continue
                ranges.append((float(t[0]), float(t[-1])))
            elif not t.size:
                ap.error(f"{source}: no samples")
            case_traces.append(trace)
        traces[case] = case_traces
        if len(ranges) == 2 and ranges[0] != ranges[1]:
            (before_start, before_end), (after_start, after_end) = ranges
            uncovered_sides = []
            if before_start > after_start or before_end < after_end:
                uncovered_sides.append("przed")
            if after_start > before_start or after_end < before_end:
                uncovered_sides.append("po")
            coverage_errors.append(
                f"{case} ({', '.join(uncovered_sides)}): "
                f"przed [{before_start}, {before_end}] s, po [{after_start}, {after_end}] s"
            )
    if coverage_errors:
        ap.error("incomplete A/B time coverage:\n  " + "\n  ".join(coverage_errors))

    a.out.mkdir(parents=True, exist_ok=True)
    for case in cases:
        fig, axs = plt.subplots(3, 3, figsize=(13, 8.5))
        for (color, label), t in zip(styles, traces[case]):
            for ax, (k, title) in zip(axs.flat, PANELS):
                ax.plot(t["t"], t[k], color=color, lw=1.3, label=label or None)
                if k == "lat_m" and np.any(t["target_m"] != 0):
                    ax.plot(t["t"], t["target_m"], color=color, lw=0.8, ls="--")
                ax.set_title(title, fontsize=9, loc="left")
                ax.grid(color="#e4e3dd", lw=0.6)
                ax.tick_params(labelsize=8)
        for ax in axs[-1]:
            ax.set_xlabel("t [s]", fontsize=8)
        if comparison:
            axs.flat[0].legend(fontsize=8, frameon=False)
        fig.suptitle(case, x=0.01, ha="left", fontsize=11)
        fig.tight_layout()
        fig.savefig(a.out / f"{case}.png", dpi=90)
        plt.close(fig)
        print(a.out / f"{case}.png")


if __name__ == "__main__":
    main()
