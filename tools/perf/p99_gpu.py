"""GPU and CPU timings after warm-up for Gate 3 run IDs or frametimes.csv paths."""

import csv
import math
import sys
from pathlib import Path

import numpy as np


BASE = Path(r"C:\Users\matma\Documents\Claude\kamion\artifacts\gate3")
TIMING_FIELDS = ("t_s", "frame_ms", "cpu_main_ms", "gpu_ms")


def read_timings(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        reader = csv.reader(stream)
        header = next(reader, [])
        for name in TIMING_FIELDS:
            count = header.count(name)
            if count != 1:
                problem = "missing" if count == 0 else "duplicate"
                print(f"{path}: {problem} CSV field {name!r}", file=sys.stderr)
                return None
        elapsed_index = header.index("t_s")
        duration_columns = [(name, header.index(name)) for name in TIMING_FIELDS[1:]]
        timed_rows = []
        next_line = reader.line_num + 1
        for row in reader:
            line, next_line = next_line, reader.line_num + 1
            raw_elapsed = row[elapsed_index] if elapsed_index < len(row) else None
            try:
                elapsed = float(raw_elapsed)
            except (TypeError, ValueError):
                elapsed = math.nan
            if not math.isfinite(elapsed):
                print(
                    f"{path}: line {line}: invalid t_s {raw_elapsed!r} (expected a finite time)",
                    file=sys.stderr,
                )
                return None
            if timed_rows and elapsed < timed_rows[-1][0]:
                previous_raw = timed_rows[-1][2][elapsed_index]
                print(
                    f"{path}: line {line}: t_s moved backwards from {previous_raw!r} to {raw_elapsed!r}",
                    file=sys.stderr,
                )
                return None
            timed_rows.append((elapsed, line, row))

    if not timed_rows:
        return None, []

    window_start = timed_rows[0][0] + 25
    samples = []
    for elapsed, line, row in timed_rows:
        if elapsed < window_start:
            continue
        durations = []
        for field, index in duration_columns:
            if index >= len(row):
                print(f"{path}: line {line}: invalid {field} None (missing value)", file=sys.stderr)
                return None
            raw_value = row[index]
            try:
                duration = float(raw_value)
            except ValueError:
                duration = math.nan
            if not math.isfinite(duration) or duration < 0:
                print(
                    f"{path}: line {line}: invalid {field} {raw_value!r}"
                    " (expected a finite non-negative time)",
                    file=sys.stderr,
                )
                return None
            durations.append(duration)
        samples.append(tuple(durations))
    return window_start, samples


def main(args):
    status = None
    for run in args:
        path = Path(run)
        try:
            if not path.is_file():
                legacy_path = BASE / run / "RFGL34SJYDZ" / "drive" / "frametimes.csv"
                if path.suffix.lower() != ".csv" or legacy_path.is_file():
                    path = legacy_path
            timings = read_timings(path)
        except OSError as error:
            print(f"{run!r}: cannot read CSV {path}: {error.strerror or error}", file=sys.stderr)
            status = 1
            continue
        if timings is None:
            status = 1
            continue
        window_start, rows = timings
        if window_start is None:
            print(f"{run} no frame samples")
            continue
        if not rows:
            print(f"{run} no frame samples after warm-up")
            continue

        frame_ms, cpu_ms, gpu_ms = np.array(rows).T
        gpu_valid = gpu_ms[gpu_ms > 0]
        gpu = f"gpu {gpu_valid.size}/{gpu_ms.size} samples"
        if gpu_valid.size:
            p50, p90, p95 = np.percentile(gpu_valid, [50, 90, 95])
            gpu += (
                f" p50 {p50:.2f} ms p90 {p90:.2f} ms p95 {p95:.2f} ms"
                f" >33.3 ms: {(gpu_valid > 33.3).mean() * 100:.1f}%"
                f" >34 ms: {(gpu_valid > 34).mean() * 100:.1f}%"
            )
        else:
            gpu += " (no GPU timing)"

        cpu_p50, cpu_p95 = np.percentile(cpu_ms, [50, 95])
        spikes = frame_ms > 40
        print(
            f"{run} {gpu} | cpu p50 {cpu_p50:.1f} ms p95 {cpu_p95:.1f} ms"
            f" | spikes gpu>33.3 {(gpu_ms[spikes] > 33.3).sum()}/{spikes.sum()}"
            f" gpu0 {(gpu_ms[spikes] == 0).sum()} cpu>30 {(cpu_ms[spikes] > 30).sum()}"
            f" | gpu0 frames total {(gpu_ms == 0).sum()}"
        )
    return status


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
