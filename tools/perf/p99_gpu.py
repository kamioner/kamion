"""GPU and CPU timings after warm-up for Gate 3 run IDs or frametimes.csv paths."""

import csv
import sys
from pathlib import Path

import numpy as np


BASE = Path(r"C:\Users\matma\Documents\Claude\kamion\artifacts\gate3")


def main(args):
    for run in args:
        path = Path(run)
        if not path.is_file():
            path = BASE / run / "RFGL34SJYDZ" / "drive" / "frametimes.csv"
        with path.open(newline="") as stream:
            reader = csv.reader(stream)
            next(reader, None)
            rows = [[float(x) for x in row[1:5]] for row in reader]
        if not rows:
            print(f"{run} no frame samples")
            continue

        elapsed, frame_ms, cpu_ms, gpu_ms = np.array(rows).T
        window = elapsed >= elapsed[0] + 25
        frame_ms, cpu_ms, gpu_ms = frame_ms[window], cpu_ms[window], gpu_ms[window]
        if not frame_ms.size:
            print(f"{run} no frame samples after warm-up")
            continue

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
    main(sys.argv[1:])
