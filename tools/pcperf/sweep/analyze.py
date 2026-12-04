"""Aggregate a D83 sweep and fit median frame time vs triangles and draws.

usage: uv run --no-project --with numpy python tools/pcperf/sweep/analyze.py <artifacts/pc-budget-s23>
writes contention annotations from <dir>/contention.json or --contention-file PATH.
writes <dir>/summary.csv and <dir>/fit.json; prints a markdown table.
"""
import argparse
import csv
import json
from collections import Counter
from datetime import datetime
from math import isfinite
from pathlib import Path

import numpy as np


def load_contention_windows(path):
    data = json.loads(path.read_text(encoding="utf-8-sig"))
    if not isinstance(data, dict) or not isinstance(data.get("windows"), list):
        raise ValueError("expected an object with a windows list")

    windows = []
    for index, window in enumerate(data["windows"], start=1):
        try:
            start = datetime.strptime(window["start"], "%Y-%m-%dT%H:%M:%S")
            end = datetime.strptime(window["end"], "%Y-%m-%dT%H:%M:%S")
            source = window["source"].strip()
        except (KeyError, TypeError, ValueError, AttributeError) as error:
            raise ValueError(f"window {index}: expected start, end and source") from error
        if start >= end or not source:
            raise ValueError(f"window {index}: start must precede end and source must be nonempty")
        windows.append((start, end, source))
    return windows



TIERS = ("Low", "Medium", "High", "Ultra")
UNCAPPED_CONFIGS = {f"unc-{tier}" for tier in TIERS}
COEFFICIENTS = ("a", "b", "c")
BOOTSTRAP_DRAWS = 2000
SUMMARY_FIELDS = (
    "point", "cfg", "tier", "start", "contended", "contention_sources", "frame_p50", "frame_p95", "frame_p99",
    "cpu_p50", "gpu_p50", "gpu_samples", "frames", "draws_p50", "draws_p95", "setpass_p50",
    "tris_p50", "tris_p95", "vram_peak", "verdict", "target_fps", "vsync", "fit_exclusion",
)


def finite_number(value):
    return type(value) in (float, int) and isfinite(value)


def fit_exclusion(row, invalid_reasons):
    if row["cfg"] not in UNCAPPED_CONFIGS:
        return "outside_uncapped_config"
    if invalid_reasons or row["verdict"] not in ("NO_BUDGET", "PASS", "FAIL"):
        return "invalid_verdict"
    if row["cfg"] != f"unc-{row['tier']}":
        return "tier_mismatch"
    if row["target_fps"] != 1000 or not finite_number(row["vsync"]) or row["vsync"] != 0:
        return "uncapped_context"
    predictors = (row["tris_p50"], row["draws_p50"])
    frame_ms = row["frame_p50"]
    if not all(finite_number(value) and value >= 0 for value in predictors):
        return "invalid_metrics"
    if not finite_number(frame_ms) or frame_ms <= 0:
        return "invalid_metrics"
    return None


def read_rows(root, contention_windows=None):
    rows = []
    for folder in sorted((root / "runs").iterdir()):
        report_file = folder / "pc-report.json"
        if not report_file.is_file():
            continue
        report = json.loads(report_file.read_text(encoding="utf-8"))
        meta = json.loads((folder / "pc-metrics-meta.json").read_text(encoding="utf-8-sig"))
        metrics = report.get("metrics") or {}
        display = report.get("display") or {}
        process = metrics.get("process") or {}
        vram = process.get("gpu_dedicated_mb") if isinstance(process, dict) else None
        point, cfg = folder.name.split("__")
        ts = datetime.strptime(meta["timestamp"], "%Y%m%d-%H%M%S")
        sources = []
        contended = None
        if contention_windows is not None:
            sources = [source for start, end, source in contention_windows if start <= ts < end]
            contended = int(bool(sources))

        def metric(name, key="p50"):
            return (metrics.get(name) or {}).get(key)

        row = dict(
            point=point, cfg=cfg, tier=display.get("qualityName"), start=ts.isoformat(sep=" "),
            contended=contended, contention_sources=" | ".join(dict.fromkeys(sources)),
            frame_p50=metric("frame_ms"), frame_p95=metric("frame_ms", "p95"),
            frame_p99=metric("frame_ms", "p99"), cpu_p50=metric("cpu_main_ms"),
            gpu_p50=metric("gpu_ms"), gpu_samples=metric("gpu_ms", "samples"),
            frames=metrics.get("frames_window"), draws_p50=metric("draw_calls"),
            draws_p95=metric("draw_calls", "p95"), setpass_p50=metric("setpass"),
            tris_p50=metric("tris"), tris_p95=metric("tris", "p95"),
            vram_peak=(vram or {}).get("peak"),
            verdict=report.get("verdict"), target_fps=display.get("targetFrameRate"),
            vsync=display.get("vSyncCount"),
        )
        row["fit_exclusion"] = fit_exclusion(row, report.get("invalid_reasons"))
        rows.append(row)
    return rows


def fit_tier(candidates, rng):
    excluded = Counter(row["fit_exclusion"] for row in candidates if row["fit_exclusion"])
    sample = [row for row in candidates if row["fit_exclusion"] is None]
    n = len(sample)
    tris = np.array([row["tris_p50"] for row in sample]) / 1e6
    draws = np.array([row["draws_p50"] for row in sample]) / 1e3
    frame = np.array([row["frame_p50"] for row in sample])
    matrix = np.column_stack([np.ones(n), tris, draws])

    # The solver reports the numerical rank with the same cutoff used for its coefficients.
    coef, _, rank, _ = np.linalg.lstsq(matrix, frame, rcond=None)
    k = matrix.shape[1]
    result = dict(
        status="not_fitted", reason=None, candidates=len(candidates), n=n, rank=int(rank),
        parameters=k, excluded=sum(excluded.values()), excluded_by_reason=dict(sorted(excluded.items())),
        corr_tris_draws=None, frame_ms=None, frame_vs_tris_only=None, frame_vs_draws_only=None,
        cpu_share=None, range=None,
    )
    if not candidates:
        result["reason"] = "no_candidates"
    elif n < k:
        result["reason"] = "insufficient_samples"
    elif rank < k:
        result["reason"] = "rank_deficient"
    if result["reason"]:
        return result

    # A saturated fit has no residual degrees of freedom. Rank-deficient bootstrap
    # draws also cannot estimate all coefficients, so record only identifiable draws.
    boots = []
    if n > k:
        for _ in range(BOOTSTRAP_DRAWS):
            i = rng.integers(0, n, n)
            boot, _, boot_rank, _ = np.linalg.lstsq(matrix[i], frame[i], rcond=None)
            if boot_rank == k:
                boots.append(boot)
    ci90 = None
    if len(boots) > 1:
        ci90 = dict(zip(COEFFICIENTS, np.percentile(boots, [5, 95], axis=0).T.tolist()))

    a, b, c = coef.tolist()
    a_tris, b_tris = np.linalg.lstsq(matrix[:, [0, 1]], frame, rcond=None)[0].tolist()
    a_draws, c_draws = np.linalg.lstsq(matrix[:, [0, 2]], frame, rcond=None)[0].tolist()
    cpu_ratios = [row["cpu_p50"] / row["frame_p50"] for row in sample
                  if finite_number(row["cpu_p50"]) and row["cpu_p50"] >= 0]
    result.update(
        status="fitted",
        corr_tris_draws=float(np.corrcoef(tris, draws)[0, 1]),
        frame_ms=dict(a=a, b_per_Mtris=b, c_per_kdraws=c, ci90=ci90,
                      bootstrap_full_rank=len(boots), bootstrap_attempted=BOOTSTRAP_DRAWS if n > k else 0,
                      rmse=float(np.sqrt(np.mean((frame - matrix @ coef) ** 2)))),
        frame_vs_tris_only=dict(a=a_tris, b_per_Mtris=b_tris),
        frame_vs_draws_only=dict(a=a_draws, c_per_kdraws=c_draws),
        cpu_share=float(np.median(cpu_ratios)) if cpu_ratios else None,
        range=dict(tris_M=[float(tris.min()), float(tris.max())],
                   kdraws=[float(draws.min()), float(draws.max())],
                   frame_ms=[float(frame.min()), float(frame.max())]),
    )
    return result


def display_number(value, fmt, divisor=1):
    return format(value / divisor, fmt) if finite_number(value) else "—"


def print_summary(rows):
    print("| punkt | cfg | start | obc. | p50 | p95 | p99 | CPU p50 | GPU p50 | draws p50/p95 | tris p50/p95 [M] | werdykt |")
    print("|---|---|---|---|---|---|---|---|---|---|---|---|")
    for row in rows:
        times = [display_number(row[key], ".2f") for key in
                 ("frame_p50", "frame_p95", "frame_p99", "cpu_p50", "gpu_p50")]
        draws = "/".join(display_number(row[key], ".0f") for key in ("draws_p50", "draws_p95"))
        tris = "/".join(display_number(row[key], ".2f", 1e6) for key in ("tris_p50", "tris_p95"))
        contention_mark = {1: "T", 0: "", None: "?"}[row["contended"]]
        cells = [row["point"], row["cfg"], row["start"], contention_mark,
                 *times, draws, tris, str(row["verdict"])]
        print("| " + " | ".join(cells) + " |")


def main(root, contention_windows=None):
    rows = read_rows(root, contention_windows)
    with (root / "summary.csv").open("w", newline="", encoding="utf-8") as file:
        writer = csv.DictWriter(file, SUMMARY_FIELDS)
        writer.writeheader()
        writer.writerows(rows)

    rng = np.random.default_rng(83)
    fit = {tier: fit_tier([row for row in rows if row["cfg"] == f"unc-{tier}"], rng) for tier in TIERS}
    fit_json = json.dumps(fit, indent=2, allow_nan=False)
    (root / "fit.json").write_text(fit_json, encoding="utf-8")
    print_summary(rows)
    print(fit_json)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("root", type=Path, help="directory containing runs/")
    parser.add_argument("--contention-file", type=Path, help="defaults to ROOT/contention.json if present")
    args = parser.parse_args()
    contention_path = args.contention_file if args.contention_file is not None else args.root / "contention.json"
    contention_windows = None
    try:
        if args.contention_file is not None or contention_path.exists():
            contention_windows = load_contention_windows(contention_path)
    except (OSError, ValueError) as error:
        parser.error(f"{contention_path}: {error}")
    main(args.root, contention_windows)
