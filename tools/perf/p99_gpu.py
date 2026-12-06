"""GPU and CPU timings after warm-up for Gate 3 run IDs or frametimes.csv paths."""

import csv
import math
import sys
from pathlib import Path

import numpy as np


BASE = Path(r"C:\Users\matma\Documents\Claude\kamion\artifacts\gate3")
TIMING_FIELDS = ("t_s", "frame_ms", "cpu_main_ms", "gpu_ms")


def main(args):
    for run in args:
        path = Path(run)
        if not path.is_file():
            path = BASE / run / "RFGL34SJYDZ" / "drive" / "frametimes.csv"
        with path.open(encoding="utf-8-sig", newline="") as stream:
            reader = csv.reader(stream)
            header = next(reader, [])
            for name in TIMING_FIELDS:
                count = header.count(name)
                if count != 1:
                    problem = "missing" if count == 0 else "duplicate"
                    print(f"{path}: {problem} CSV field {name!r}", file=sys.stderr)
                    return 1
            elapsed_index, frame_index, cpu_index, gpu_index = [
                header.index(name) for name in TIMING_FIELDS
            ]
            window_start = None
            rows = []
            next_line = reader.line_num + 1
            for row in reader:
                line, next_line = next_line, reader.line_num + 1
                elapsed = float(row[elapsed_index])
                if window_start is None:
                    window_start = elapsed + 25
                if elapsed >= window_start:
                    raw_gpu = row[gpu_index]
                    try:
                        gpu_ms = float(raw_gpu)
                    except ValueError:
                        gpu_ms = math.nan
                    if not math.isfinite(gpu_ms) or gpu_ms < 0:
                        print(
                            f"{path}: line {line}: invalid gpu_ms {raw_gpu!r}"
                            " (expected a finite non-negative time)",
                            file=sys.stderr,
                        )
                        return 1
                    rows.append((float(row[frame_index]), float(row[cpu_index]), gpu_ms))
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


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
