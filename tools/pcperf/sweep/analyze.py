"""Aggregate a D83 sweep and fit median frame time vs triangles and draws.

usage: uv run --no-project --with numpy python tools/pcperf/sweep/analyze.py <artifacts/pc-budget-s23>
writes contention annotations from <dir>/contention.json or --contention-file PATH.
writes <dir>/summary.csv and <dir>/fit.json; prints a markdown table.
Run directories with reports must be named <point>__<cfg>. Skipping a directory
with a malformed name yields partial outputs and exit code 2.
Conflicting player identities or machine names suppress all fits and yield exit code 2.
Mixed graphics API families or a disagreement between the report and run.json
suppress all fits and yield exit code 2. Missing API data allows a descriptive fit.
Repeated player identity or machine fields preserve the run in the CSV,
suppress all fits and yield exit code 2.
Confirmed duplicate measurements remain in the CSV and yield exit code 2.
Uncapped runs with a resolution mismatch remain in the CSV, are excluded from
both fits and yield exit code 2. Missing dimensions allow a descriptive fit.
Runs with unreadable or invalid metadata or reports are excluded from fits
as invalid_metadata or invalid_report, respectively.
"""
import argparse
import csv
import json
import re
import sys
from collections import Counter
from datetime import datetime, timedelta, timezone
from math import isfinite
from pathlib import Path

import numpy as np

if not __package__:
    sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from pc_metrics import file_sha256, report_input_hashes


class JsonObject(dict):
    """Keep repeated decoded names at each object level for schema validation."""

    def __init__(self, pairs):
        super().__init__(pairs)
        self.duplicate_names = {name for name, count in Counter(name for name, _ in pairs).items() if count > 1}


def load_contention_windows(path):
    data = json.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=JsonObject)
    if not isinstance(data, JsonObject):
        raise ValueError("expected an object with a windows list")
    if "windows" in data.duplicate_names:
        raise ValueError("duplicate field 'windows'")
    if not isinstance(data.get("windows"), list):
        raise ValueError("expected an object with a windows list")

    windows = []
    for index, window in enumerate(data["windows"], start=1):
        if not isinstance(window, JsonObject):
            raise ValueError(f"window {index}: expected start, end and source")
        duplicates = window.duplicate_names.intersection(("start", "end", "source"))
        if duplicates:
            fields = ", ".join(repr(name) for name in sorted(duplicates))
            raise ValueError(f"window {index}: duplicate field(s) {fields}")
        try:
            start = datetime.fromisoformat(window["start"])
            end = datetime.fromisoformat(window["end"])
            source = window["source"].strip()
            if (start.tzinfo is None) != (end.tzinfo is None):
                raise ValueError("start and end must both specify an offset or both use local time")
        except (KeyError, TypeError, ValueError, AttributeError) as error:
            raise ValueError(f"window {index}: expected start, end and source") from error
        if start >= end or not source:
            raise ValueError(f"window {index}: start must precede end and source must be nonempty")
        windows.append((start, end, source))
    return windows

TIERS = ("Low", "Medium", "High", "Ultra")
UNCAPPED_CONFIGS = {f"unc-{tier}" for tier in TIERS}
# All configurations in sweep/run.ps1 request this display resolution.
SWEEP_RESOLUTION = (1920, 1080)
COEFFICIENTS = ("a", "b", "c")
BOOTSTRAP_DRAWS = 2000
IDENTITY_PATTERNS = {
    "exeSha256": re.compile(r"[0-9a-f]{64}", re.IGNORECASE | re.ASCII),
    "contentHash": re.compile(r"[0-9a-f]{12}", re.IGNORECASE | re.ASCII),
    "buildGitSha": re.compile(r"[0-9a-f]{7,40}(?:-dirty)?", re.IGNORECASE | re.ASCII),
}
UNVERIFIED = "UNVERIFIED"
AMBIGUOUS_MACHINE = "ambiguous_machine_identity"
AMBIGUOUS_PLAYER = "ambiguous_player_identity"
GRAPHICS_API_BLOCKS = {"MIXED": "mixed_graphics_api", "MISMATCH": "graphics_api_metadata_mismatch"}
CONTENTION_EXCLUSIONS = ("contended", "unknown_contention")
SUMMARY_FIELDS = (
    "point", "cfg", "tier", "start", "contended", "contention_sources", "contention_basis", "frame_p50", "frame_p95", "frame_p99",
    "cpu_p50", "gpu_p50", "gpu_samples", "frames", "draws_p50", "draws_p95", "setpass_p50",
    "tris_p50", "tris_p95", "vram_peak", "verdict", "target_fps", "vsync", "fit_exclusion",
    *IDENTITY_PATTERNS, "duplicate_of", "machine", "width", "height", "resolution_status",
    "graphics_api", "graphics_api_run",
)


def player_identity(meta):
    identity = {}
    for field, pattern in IDENTITY_PATTERNS.items():
        value = meta.get(field)
        identity[field] = value.lower() if isinstance(value, str) and pattern.fullmatch(value) else UNVERIFIED
    return identity


def report_player_identities(rows):
    groups = {}
    unknown = []
    for row in rows:
        identity = tuple(row[field] for field in IDENTITY_PATTERNS)
        run = f"{row['point']}__{row['cfg']}"
        groups.setdefault(identity, []).append(run)
        if UNVERIFIED in identity:
            unknown.append(run)

    conflicts = []
    for index, field in enumerate(IDENTITY_PATTERNS):
        known_values = {identity[index] for identity in groups} - {UNVERIFIED}
        if len(known_values) > 1:
            conflicts.append(field)
    if any(row["ambiguous_player"] for row in rows):
        status = "INVALID"
    elif conflicts:
        status = "MIXED"
    elif unknown or not rows:
        status = UNVERIFIED
    else:
        status = "CONSISTENT"

    print(f"Player identity: {status}")
    if conflicts:
        print(f"Conflicting fields: {', '.join(conflicts)}")
    for number, (identity, runs) in enumerate(groups.items(), start=1):
        fields = ", ".join(f"{field}={value}" for field, value in zip(IDENTITY_PATTERNS, identity))
        print(f"Player identity group {number} ({fields}): {', '.join(runs)}")
    if unknown:
        print(f"UNVERIFIED runs: {', '.join(unknown)}")
    return status


def machine_name(value):
    name = value.strip() if isinstance(value, str) else ""
    if not name or not name.isprintable() or name.casefold() == UNVERIFIED.casefold():
        return UNVERIFIED
    return name


def report_machines(rows):
    groups = {}
    unknown = []
    for row in rows:
        run = f"{row['point']}__{row['cfg']}"
        if row["machine"] == UNVERIFIED:
            unknown.append(run)
        else:
            groups.setdefault(row["machine"].casefold(), []).append(run)

    if any(row["fit_exclusion"] == AMBIGUOUS_MACHINE for row in rows):
        status = "INVALID"
    elif len(groups) > 1:
        status = "MIXED"
    elif unknown or not rows:
        status = UNVERIFIED
    else:
        status = "CONSISTENT"

    print(f"Machine identity: {status}")
    for name, runs in groups.items():
        print(f"Machine group ({name}): {', '.join(runs)}")
    if unknown:
        print(f"UNVERIFIED machine runs: {', '.join(unknown)}")
    return status


def graphics_api(data):
    system = data.get("system")
    value = system.get("graphicsApi") if isinstance(system, dict) else None
    value = value.strip() if isinstance(value, str) else ""
    return value if value and value.isprintable() and value.casefold() != UNVERIFIED.casefold() else UNVERIFIED


def graphics_api_family(value):
    # Unity's graphicsDeviceVersion may include both a version and a feature level.
    d3d = re.fullmatch(r"(?:direct3d|d3d)\s*(11|12)(?:\.\d+)*(?:\s*\[[^]]+\])?", value, re.IGNORECASE)
    if d3d:
        return f"D3D{d3d[1]}"
    for family in ("Vulkan", "OpenGL ES", "OpenGL", "Metal"):
        if re.match(rf"{family}(?:\b|$)", value, re.IGNORECASE):
            return family
    return UNVERIFIED


def report_graphics_apis(rows):
    groups = {}
    unknown = []
    mismatches = []
    for row in rows:
        run = f"{row['point']}__{row['cfg']}"
        report_api = graphics_api_family(row["graphics_api"])
        source_api = graphics_api_family(row["graphics_api_run"])
        known = {report_api, source_api} - {UNVERIFIED}
        for family in known:
            groups.setdefault(family, []).append(run)
        if not known:
            unknown.append(run)
        if len(known) > 1:
            mismatches.append(f"{run}: pc-report*.json={row['graphics_api']!r}, "
                              f"run.json={row['graphics_api_run']!r}")

    if mismatches:
        status = "MISMATCH"
    elif len(groups) > 1:
        status = "MIXED"
    elif unknown or not rows:
        status = UNVERIFIED
    else:
        status = "CONSISTENT"

    print(f"Graphics API: {status}")
    for family, runs in sorted(groups.items()):
        print(f"Graphics API group ({family}): {', '.join(runs)}")
    for mismatch in mismatches:
        print(f"Graphics API metadata mismatch: {mismatch}")
    if unknown:
        print(f"UNVERIFIED graphics API runs: {', '.join(unknown)}")
    return status


def finite_number(value):
    return type(value) in (float, int) and isfinite(value)


def parse_instant(value):
    try:
        instant = datetime.fromisoformat(value)
        return instant.astimezone(timezone.utc) if instant.tzinfo is not None else None
    except (TypeError, ValueError, OverflowError):
        return None


def read_run_metadata(folder):
    try:
        run = json.loads((folder / "run.json").read_text(encoding="utf-8-sig"))
        return run, report_object(run, "recording", "recording")
    except (OSError, ValueError, AttributeError, RecursionError):
        return {}, {}


def measurement_identity(folder, frames_hash, meta, recording):
    origin = parse_instant(recording.get("windowStartUtc"))
    source = "windowStartUtc"
    if origin is None:
        origin = parse_instant(meta.get("playerLaunchUtc"))
        source = "playerLaunchUtc"
    if origin is None:
        return None
    if frames_hash is None:
        try:
            frames_hash = file_sha256(folder / "frames.csv")
        except OSError:
            return None
    if frames_hash is None:
        return None
    machine = meta.get("machine")
    machine = machine.strip().casefold() if isinstance(machine, str) else ""
    return frames_hash, source, origin, machine


def mark_duplicate_measurements(groups):
    for matches in groups.values():
        if len(matches) < 2:
            continue
        # Prefer a usable observation in both fits, then one usable without the filter.
        # The input order is by directory name and breaks ties deterministically.
        priority = {None: 0, "contended": 1, "unknown_contention": 1}
        representative = min(matches, key=lambda row: priority.get(row["fit_exclusion"], 2))
        name = f"{representative['point']}__{representative['cfg']}"
        for row in matches:
            if row is representative:
                continue
            row["duplicate_of"] = name
            if row["fit_exclusion"] is None or row["fit_exclusion"] in CONTENTION_EXCLUSIONS:
                row["fit_exclusion"] = "duplicate_measurement"
            print(f"Duplicate measurement: {row['point']}__{row['cfg']}; representative: {name}", file=sys.stderr)


def classify_contention(run, recording, meta, metrics, ts, windows):
    if windows is None:
        return None, [], "no_description"
    if not windows:
        return 0, [], "empty_description"

    start = end = None
    try:
        origin = parse_instant(recording.get("windowStartUtc"))
        options = report_object(run, "options", "options")
        warmup = metrics.get("warmup_s", options.get("warmupSeconds"))
        elapsed = recording.get("windowElapsed_s")
        if origin is not None and finite_number(warmup) and finite_number(elapsed) and 0 <= warmup < elapsed:
            start = origin + timedelta(seconds=warmup)
            end = origin + timedelta(seconds=elapsed)
    except (ValueError, OverflowError):
        start = end = None
    basis = "measurement_window"
    if start is None:
        start = parse_instant(meta.get("playerLaunchUtc"))
        end = parse_instant(meta.get("playerExitObservedUtc"))
        basis = "process_bounds"
    if start is not None and end is not None and start < end:
        # Naive entries are local times on the measuring machine (historical D83 format).
        sources = [source for left, right, source in windows
                   if left.astimezone(timezone.utc) < end and start < right.astimezone(timezone.utc)]
        return int(bool(sources)), sources, basis

    # Historical wrapper timestamps are only a marker, and cannot establish a clean run.
    legacy_utc = ts.astimezone(timezone.utc)
    sources = [source for left, right, source in windows
               if left <= (ts if left.tzinfo is None else legacy_utc) < right]
    return (1 if sources else None), sources, "legacy_timestamp"


def resolution_status(point, cfg, width, height):
    if cfg not in UNCAPPED_CONFIGS:
        return None
    dimensions = (width, height)
    mismatch = any(actual is not None and (type(actual) is not int or actual != expected)
                   for actual, expected in zip(dimensions, SWEEP_RESOLUTION))
    if mismatch or None in dimensions:
        details = (f"{point}__{cfg}: observed width={width!r}, height={height!r}; "
                   f"expected width={SWEEP_RESOLUTION[0]}, height={SWEEP_RESOLUTION[1]}")
        if mismatch:
            print(f"Excluded run: {details}; resolution_mismatch", file=sys.stderr)
            return "MISMATCH"
        print(f"Resolution {UNVERIFIED}: {details}; missing display dimensions, descriptive analysis")
        return UNVERIFIED
    return "VERIFIED"


def fit_exclusion(row, invalid_reasons):
    if row["cfg"] not in UNCAPPED_CONFIGS:
        return "outside_uncapped_config"
    if row["resolution_status"] == "MISMATCH":
        return "resolution_mismatch"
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


def report_object(parent, key, path):
    value = parent.get(key)
    if value is None:
        return {}
    if not isinstance(value, dict):
        raise ValueError(f"{path}: expected a JSON object or null")
    return value


def reject_duplicate_report_field(parent, key, path):
    if isinstance(parent, JsonObject) and key in parent.duplicate_names:
        raise ValueError(f"duplicate field {path!r}")


def read_report(path):
    report = json.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=JsonObject)
    if not isinstance(report, JsonObject):
        raise ValueError("expected a JSON object")
    reject_duplicate_report_field(report, "metrics", "metrics")
    metrics = report_object(report, "metrics", "metrics")
    reject_duplicate_report_field(metrics, "frame_ms", "metrics.frame_ms")
    frame_ms = report_object(metrics, "frame_ms", "metrics.frame_ms")
    reject_duplicate_report_field(frame_ms, "p50", "metrics.frame_ms.p50")
    display = report_object(report, "display", "display")
    for name in ("cpu_main_ms", "gpu_ms", "draw_calls", "setpass", "tris"):
        report_object(metrics, name, f"metrics.{name}")
    process = report_object(metrics, "process", "metrics.process")
    vram = report_object(process, "gpu_dedicated_mb", "metrics.process.gpu_dedicated_mb")
    return report, metrics, display, vram


def select_report(folder, original, current):
    input_hashes = None
    has_current = current.is_file()
    for path in (current, original) if has_current else (original,):
        try:
            data = read_report(path)
            report = data[0]
            if not has_current and "inputs_sha256" not in report:
                # Historical series contain only the original assessment.
                return data, None
            recorded = report.get("inputs_sha256")
            if not isinstance(recorded, dict):
                raise ValueError("inputs_sha256: expected an object with input hashes")
            if input_hashes is None:
                input_hashes = report_input_hashes(folder)
            mismatches = sorted(
                name for name in input_hashes.keys() | recorded.keys()
                if name not in input_hashes or name not in recorded or recorded[name] != input_hashes[name]
                or (name == "frames.csv" and input_hashes[name] is None)
            )
            if mismatches:
                raise ValueError(f"inputs_sha256 mismatch: {', '.join(mismatches)}")
            return data, input_hashes["frames.csv"]
        except (OSError, ValueError, RecursionError) as error:
            if path == original:
                raise
            print(f"Rejected current report: {current}: {type(error).__name__}: {error}", file=sys.stderr)


def read_rows(root, contention_windows=None, *, skipped_names=None):
    rows = []
    measurement_groups = {}
    for folder in sorted((root / "runs").iterdir()):
        original = folder / "pc-report.json"
        current = folder / "pc-report-current.json"
        if not current.is_file() and not original.is_file():
            continue
        parts = folder.name.split("__")
        if len(parts) != 2 or not all(part.strip() for part in parts):
            print(f"Skipped run: {folder.absolute()}: expected <point>__<cfg> with two nonempty parts",
                  file=sys.stderr)
            if skipped_names is not None:
                skipped_names.append(folder)
            continue
        point, cfg = parts
        run, recording = read_run_metadata(folder)
        source_api = graphics_api(run)
        api_fields = dict(graphics_api=source_api, graphics_api_run=source_api)
        meta_file = folder / "pc-metrics-meta.json"
        machine = UNVERIFIED
        repeated_player_fields = set()
        identity_exclusion = None
        try:
            meta = json.loads(meta_file.read_text(encoding="utf-8-sig"), object_pairs_hook=JsonObject)
            if not isinstance(meta, JsonObject):
                raise ValueError("expected a JSON object")
            repeated_player_fields = meta.duplicate_names.intersection(IDENTITY_PATTERNS)
            for field in sorted(repeated_player_fields):
                print(f"Excluded run: {meta_file}: duplicate field {field!r}", file=sys.stderr)
            if repeated_player_fields:
                identity_exclusion = AMBIGUOUS_PLAYER
            if "machine" in meta.duplicate_names:
                identity_exclusion = AMBIGUOUS_MACHINE
                print(f"Excluded run: {meta_file}: duplicate field 'machine'", file=sys.stderr)
            else:
                machine = machine_name(meta.get("machine"))
            timestamp = meta.get("timestamp")
            if not isinstance(timestamp, str):
                raise ValueError("expected a timestamp string (YYYYMMDD-HHMMSS)")
            ts = datetime.strptime(timestamp, "%Y%m%d-%H%M%S")
        except (OSError, ValueError) as error:
            print(f"Excluded run: {meta_file}: {type(error).__name__}: {error}", file=sys.stderr)
            rows.append(dict(point=point, cfg=cfg, machine=machine,
                             fit_exclusion=identity_exclusion or "invalid_metadata",
                             ambiguous_player=bool(repeated_player_fields),
                             **api_fields,
                             **player_identity({})))
            continue

        identity = player_identity(meta)
        for field in repeated_player_fields:
            identity[field] = UNVERIFIED
        try:
            (report, metrics, display, vram), frames_hash = select_report(folder, original, current)
        except (OSError, ValueError, RecursionError) as error:
            print(f"Excluded run: {original}: {type(error).__name__}: {error}", file=sys.stderr)
            rows.append(dict(point=point, cfg=cfg, start=ts.isoformat(sep=" "),
                             machine=machine, fit_exclusion=identity_exclusion or "invalid_report",
                             ambiguous_player=bool(repeated_player_fields), **api_fields, **identity))
            continue
        report_api = graphics_api(report)
        if report_api != UNVERIFIED:
            api_fields["graphics_api"] = report_api
        contended, sources, basis = classify_contention(run, recording, meta, metrics, ts, contention_windows)

        def metric(name, key="p50"):
            return (metrics.get(name) or {}).get(key)

        width, height = display.get("width"), display.get("height")
        row = dict(
            point=point, cfg=cfg, tier=display.get("qualityName"), start=ts.isoformat(sep=" "),
            contended=contended, contention_sources=" | ".join(dict.fromkeys(sources)),
            contention_basis=basis,
            frame_p50=metric("frame_ms"), frame_p95=metric("frame_ms", "p95"),
            frame_p99=metric("frame_ms", "p99"), cpu_p50=metric("cpu_main_ms"),
            gpu_p50=metric("gpu_ms"), gpu_samples=metric("gpu_ms", "samples"),
            frames=metrics.get("frames_window"), draws_p50=metric("draw_calls"),
            draws_p95=metric("draw_calls", "p95"), setpass_p50=metric("setpass"),
            tris_p50=metric("tris"), tris_p95=metric("tris", "p95"),
            vram_peak=vram.get("peak"),
            verdict=report.get("verdict"), target_fps=display.get("targetFrameRate"),
            vsync=display.get("vSyncCount"), machine=machine,
            ambiguous_player=bool(repeated_player_fields),
            width=width, height=height, resolution_status=resolution_status(point, cfg, width, height),
            **api_fields,
            **identity,
        )
        row["fit_exclusion"] = identity_exclusion or fit_exclusion(row, report.get("invalid_reasons"))
        if contention_windows is not None and row["fit_exclusion"] is None:
            row["fit_exclusion"] = {1: "contended", 0: None, None: "unknown_contention"}[contended]
        rows.append(row)
        if identity_exclusion:
            continue
        measurement = measurement_identity(folder, frames_hash, meta, recording)
        if measurement is not None:
            measurement_groups.setdefault(measurement, []).append(row)
    mark_duplicate_measurements(measurement_groups)
    return rows


def fit_tier(candidates, rng, identity_status, machine_status, graphics_api_status):
    excluded = Counter(row["fit_exclusion"] for row in candidates if row["fit_exclusion"])
    sample = [row for row in candidates if row["fit_exclusion"] is None]
    blocked_reason = GRAPHICS_API_BLOCKS.get(graphics_api_status)
    if machine_status == "INVALID":
        blocked_reason = AMBIGUOUS_MACHINE
    elif identity_status == "INVALID":
        blocked_reason = AMBIGUOUS_PLAYER
    elif machine_status == "MIXED":
        blocked_reason = "mixed_machine_identity"
    elif identity_status == "MIXED":
        blocked_reason = "mixed_player_identity"
    if blocked_reason and sample:
        excluded[blocked_reason] += len(sample)
        sample = []
    n, k = len(sample), len(COEFFICIENTS)
    result = dict(
        status="not_fitted", reason=None, identity_status=identity_status, machine_status=machine_status,
        graphics_api_status=graphics_api_status,
        candidates=len(candidates), n=n, rank=0, parameters=k,
        unverified_resolution=sum(row["resolution_status"] == UNVERIFIED for row in sample),
        excluded=sum(excluded.values()), excluded_by_reason=dict(sorted(excluded.items())),
        corr_tris_draws=None, frame_ms=None, frame_vs_tris_only=None, frame_vs_draws_only=None,
        cpu_share=None, range=None,
    )
    if not candidates or blocked_reason:
        result["reason"] = blocked_reason if candidates else "no_candidates"
        return result

    tris = np.array([row["tris_p50"] for row in sample]) / 1e6
    draws = np.array([row["draws_p50"] for row in sample]) / 1e3
    frame = np.array([row["frame_p50"] for row in sample])
    matrix = np.column_stack([np.ones(n), tris, draws])

    # The solver reports the numerical rank with the same cutoff used for its coefficients.
    coef, _, rank, _ = np.linalg.lstsq(matrix, frame, rcond=None)
    result["rank"] = int(rank)
    if n < k:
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
        times = [display_number(row.get(key), ".2f") for key in
                 ("frame_p50", "frame_p95", "frame_p99", "cpu_p50", "gpu_p50")]
        draws = "/".join(display_number(row.get(key), ".0f") for key in ("draws_p50", "draws_p95"))
        tris = "/".join(display_number(row.get(key), ".2f", 1e6) for key in ("tris_p50", "tris_p95"))
        contention_mark = {1: "T", 0: "", None: "?"}[row.get("contended")]
        cells = [row["point"], row["cfg"], row.get("start", "—"), contention_mark,
                 *times, draws, tris, str(row.get("verdict", row["fit_exclusion"]))]
        print("| " + " | ".join(cells) + " |")


def main(root, contention_windows=None):
    skipped_names = []
    rows = read_rows(root, contention_windows, skipped_names=skipped_names)
    with (root / "summary.csv").open("w", newline="", encoding="utf-8") as file:
        writer = csv.DictWriter(file, SUMMARY_FIELDS, extrasaction="ignore")
        writer.writeheader()
        writer.writerows(rows)

    print_summary(rows)
    identity_status = report_player_identities(rows)
    machine_status = report_machines(rows)
    graphics_api_status = report_graphics_apis(rows)
    fit = {}
    rng = np.random.default_rng(83)
    for tier in TIERS:
        candidates = [row for row in rows if row["cfg"] == f"unc-{tier}"]
        comparison = [
            dict(row, fit_exclusion=None) if row["fit_exclusion"] in CONTENTION_EXCLUSIONS else row
            for row in candidates
        ]
        baseline = fit_tier(comparison, rng, identity_status, machine_status, graphics_api_status)
        result = (fit_tier(candidates, np.random.default_rng(83), identity_status, machine_status, graphics_api_status)
                  if candidates != comparison else baseline.copy())
        if contention_windows is not None:
            after, before = result["frame_ms"], baseline["frame_ms"]
            result["without_contention_filter"] = baseline
            result["coefficient_delta"] = (
                {key: after[key] - before[key] for key in ("a", "b_per_Mtris", "c_per_kdraws")}
                if after is not None and before is not None else None
            )
        fit[tier] = result
    fit_json = json.dumps(fit, indent=2, allow_nan=False)
    (root / "fit.json").write_text(fit_json, encoding="utf-8")
    print(fit_json)
    duplicates = any(row.get("duplicate_of") for row in rows)
    resolution_mismatch = any(row.get("resolution_status") == "MISMATCH" for row in rows)
    invalid_identity = any(status in ("MIXED", "INVALID") for status in (identity_status, machine_status))
    invalid_api = graphics_api_status in GRAPHICS_API_BLOCKS
    return 2 if skipped_names or duplicates or resolution_mismatch or invalid_identity or invalid_api else 0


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
    sys.exit(main(args.root, contention_windows))
