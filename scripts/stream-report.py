"""Streaming / region-pack run report (ADR 0273 §7) from a player log, the frame CSV and an optional memory CSV.

    uv run python scripts/stream-report.py --log artifacts/logs/win-run-<ts>.log \
        [--frames <persistentDataPath>/diag/frametimes.csv] [--memory artifacts/win/mem.csv] \
        [--session N] [--threshold-ms 33.3] [--max-spikes 12] [--memory-limit-mb 6144] \
        [--required-scene <tile scene>] \
        [--gate | --full-gate [--expect-ready-scene <tile scene> ...] [--expect-first-frame N] [--expect-last-frame N]
         [--max-frame-clock-diff-ms MS] [--max-memory-gap-s SECONDS]
         [--expect-memory-start-s SECONDS] [--expect-memory-end-s SECONDS]]

Reads only what the game already prints: "[STREAM] ..." (WorldStreamer), "[PACKS] ..." (a future region-pack source, ADR 0273 §10 - none in the base game),
"[SAFETY] reset ..." (WorldSafetyNet), frametimes.csv (DiagnosticsSampler: frame,t_s,frame_ms,...) and a memory CSV
with columns t_s,working_set_mb[,private_mb] (PowerShell sampler in ADR 0273). Works for a Windows player log and for a
logcat dump (Android). --full-gate checks ADR 0273 §7 and requires --frames, --memory and --memory-limit-mb.
Frame timestamps (t_s) must be finite, non-negative and non-decreasing in --full-gate.
With --max-frame-clock-diff-ms, compare consecutive t_s steps with the current frame_ms.
Skip equal timestamps only when frame_ms fits the F4/F3 rounding allowance.
The report includes the largest absolute difference.
It fails if any frame_ms or working_set_mb samples were rejected or if the frame counter is missing
or discontinuous.
Each --expect-ready-scene requires a [STREAM] ready with vehicle_m > 0 in the selected session.
Each logged load of an expected scene also needs its own ready or explicit rejection in that session.
Use --expect-first-frame N and/or --expect-last-frame N with --full-gate to compare the CSV endpoints
with independent metadata for the same run. An endpoint without an expected frame number is UNVERIFIED.
Use --max-memory-gap-s with --full-gate to check successive memory timestamps against the sampler's limit.
Without a declared limit, memory coverage is UNVERIFIED.
Use --expect-memory-start-s and/or --expect-memory-end-s with that limit to check the edges
against independent times in the memory sampler's clock. An undeclared edge is UNVERIFIED.
--gate checks the log and any supplied telemetry. Either gate exits 1 if a check fails.
Scenes unloaded for missing WorldRegionRoot fail either gate, subject to --required-scene.
Without either gate, the report is diagnostic and exits 0 after checking the inputs.
A memory limit requires --memory with working-set samples.
A frame CSV must contain at least one finite, positive frame time. Invalid rows are counted separately.
CSV parser errors invalidate the supplied trace and report the physical line reached by the parser.
Records with a different field count from the header invalidate the trace and report the starting line.
Repeated metric headers are invalid, including headers that differ only in surrounding whitespace.
A session starts at each "[STREAM] on:" or "[STREAM] off:" attempt and ends before the next marker or at EOF.
Select by 1-based position in the log. Multiple attempts require --session (exit 2 without it).
Events before the first marker are outside the session. A log without markers can still be diagnosed.
When selecting a session, supply frame and memory CSVs from that session; the CSVs are read in full.
No third-party packages.
"""
from __future__ import annotations

import argparse
import csv
import json
import math
import re
from decimal import Decimal, InvalidOperation, localcontext
import sys
from collections.abc import Iterator
from contextlib import contextmanager
from pathlib import Path

# Two F4 timestamps (in seconds) and one F3 frame duration (in milliseconds).
FRAME_CLOCK_ROUNDING_MS = Decimal("0.1005")

RE_READY = re.compile(r"\[STREAM\] ready (\S+): load (\d+) ms, activation (\d+) ms \((\d+) chunks\), vehicle (-?\d+) m from the tile, "
                      r"resident (\d+) tiles / (\d+) MB")
RE_LOAD = re.compile(r"\[STREAM\] load (\S+)")
RE_UNLOAD = re.compile(r"\[STREAM\] unload (\S+)\s*$")
RE_ON = re.compile(r"\[STREAM\] on: (.*)")
RE_OFF = re.compile(r"\[STREAM\] off: (.*)")
RE_PIN = re.compile(r"\[STREAM\] pinned (\S+) \((.*)\)")
RE_RESET = re.compile(r"\[SAFETY\] reset #(\d+) reason=(\S+)")
RE_CLOSED_SEAM = re.compile(r"\[STREAM\] (?P<scene>\S+?)(?:: (?P<pack>pack not usable.*?)| "
                            r"(?P<build>not in the build)): seam stays closed\s*$")
RE_REJECTED_SCENE = re.compile(r"\[STREAM\] (?P<scene>\S+) (?P<reason>has no WorldRegionRoot): unloading\s*$")


def percentile(sorted_vals: list[float], q: float) -> float:
    if not sorted_vals:
        return 0.0
    i = min(len(sorted_vals) - 1, max(0, int(-(-q * len(sorted_vals) // 1)) - 1))
    return sorted_vals[i]


def parse_log(text: str, session: int | None = None) -> dict:
    lines = text.splitlines()
    starts = [i for i, line in enumerate(lines) if RE_ON.search(line) or RE_OFF.search(line)]
    count = len(starts)
    if session is None and count > 1:
        raise ValueError(f"log contains {count} streaming sessions; select one with --session 1..{count}")
    if session is not None and not 1 <= session <= count:
        raise ValueError(f"--session {session} is out of range (log contains {count} streaming sessions)")

    selected = None
    start = 0
    if count:
        number = session if session is not None else 1
        start = starts[number - 1]
        end = starts[number] if number < count else len(lines)
        selected = {"number": number, "count": count, "start_line": start + 1, "end_line": end}
        lines = lines[start:end]

    r: dict = {"on": None, "off": None, "ready": [], "loads": 0, "unloads": 0, "over_budget": 0, "closed_seams": 0,
               "closed_seam_details": [], "rejected_scenes": [], "pins": [], "resets": [],
               "packs_acquire": 0, "packs_release": 0, "packs_errors": 0, "session": selected}
    pending_loads: dict[str, int] = {}
    unfinished_loads: dict[int, str] = {}
    for line_number, line in enumerate(lines, start + 1):
        if "[STREAM]" in line:
            completed_scene = None
            if m := RE_ON.search(line):
                r["on"] = m.group(1).strip()
            elif m := RE_OFF.search(line):
                r["off"] = m.group(1).strip()
            elif m := RE_READY.search(line):
                completed_scene = m.group(1)
                r["ready"].append({"scene": completed_scene, "load_ms": int(m.group(2)), "activation_ms": int(m.group(3)),
                                   "chunks": int(m.group(4)), "vehicle_m": int(m.group(5)), "resident": int(m.group(6)),
                                   "resident_mb": int(m.group(7))})
            elif m := RE_PIN.search(line):
                r["pins"].append({"tile": m.group(1), "why": m.group(2)})
            elif m := RE_REJECTED_SCENE.search(line):
                completed_scene = m.group("scene")
                r["rejected_scenes"].append({**m.groupdict(), "line": line_number})
            elif m := RE_LOAD.search(line):
                r["loads"] += 1
                scene = m.group(1)
                # The streamer has one active attempt per scene. Keep any earlier unmatched load for reporting.
                pending_loads[scene] = line_number
                unfinished_loads[line_number] = scene
            elif "[STREAM] unload" in line:
                r["unloads"] += 1
                if m := RE_UNLOAD.search(line):
                    pending_loads.pop(m.group(1), None)
            elif "over budget" in line:
                r["over_budget"] += 1
            elif "seam stays closed" in line:
                r["closed_seams"] += 1
                if m := RE_CLOSED_SEAM.search(line):
                    pack_reason = m.group("pack")
                    r["closed_seam_details"].append({
                        "scene": m.group("scene"),
                        "kind": "pack_not_usable" if pack_reason else "not_in_build",
                        "reason": pack_reason or m.group("build"),
                    })
            if completed_scene is not None:
                load_line = pending_loads.pop(completed_scene, None)
                if load_line is not None:
                    del unfinished_loads[load_line]
        elif "[PACKS]" in line:
            if "[PACKS] acquire " in line:
                r["packs_acquire"] += 1
            elif "[PACKS] release " in line:
                r["packs_release"] += 1
            elif "failed" in line.lower() or "invalid" in line.lower() or "rejected" in line.lower():
                r["packs_errors"] += 1
        elif m := RE_RESET.search(line):
            r["resets"].append({"n": int(m.group(1)), "reason": m.group(2)})
    r["unfinished_loads"] = [{"scene": scene, "line": line} for line, scene in unfinished_loads.items()]
    return r


def csv_records(reader) -> Iterator[tuple[int, list[str]]]:
    start_line = 1
    try:
        for fields in reader:
            yield start_line, fields
            start_line = reader.line_num + 1
    except csv.Error as exc:
        raise csv.Error(f"CSV syntax error at line {reader.line_num}: {exc}") from exc


def metric_records(records: Iterator[tuple[int, list[str]]],
                   headers: list[str]) -> Iterator[tuple[int, dict[str, str]]]:
    for start_line, fields in records:
        if fields:
            if len(fields) != len(headers):
                raise csv.Error(f"CSV width mismatch at line {start_line}: "
                                f"expected {len(headers)} fields, got {len(fields)}")
            yield start_line, dict(zip(headers, fields))


@contextmanager
def read_metric_rows(path: Path, *columns: str) -> Iterator[tuple[list[str], Iterator[tuple[int, dict[str, str]]]]]:
    with path.open(newline="", encoding="utf-8-sig") as f:
        records = csv_records(csv.reader(f, strict=True))
        _, headers = next(records, (0, []))
        stripped_headers = [header.strip() for header in headers]
        duplicates = [column for column in columns if stripped_headers.count(column) > 1]
        if duplicates:
            raise csv.Error(f"duplicate CSV column(s): {', '.join(duplicates)}")
        yield headers, metric_records(records, headers)


def frame_number(raw: str) -> int | None:
    if not re.fullmatch(r"[+-]?[0-9]+", raw.strip()):
        return None
    try:
        return int(raw)
    except ValueError:
        return None


def parse_frames(path: Path, threshold_ms: float, *, check_continuity: bool = False,
                 max_clock_diff_ms: Decimal | None = None) -> dict:
    check_continuity = check_continuity or max_clock_diff_ms is not None
    ms: list[float] = []
    rejected = 0
    continuity_error = None
    time_error = None
    first_frame = previous_frame = None
    previous_time = None
    largest_diff = None
    worst_pair = None
    with read_metric_rows(path, "frame_ms") as (headers, records):
        if check_continuity:
            stripped_headers = [header.strip() for header in headers]
            if stripped_headers.count("frame") > 1:
                continuity_error = "missing frame continuity evidence: duplicate 'frame' columns"
            elif "frame" not in headers:
                continuity_error = "missing frame continuity evidence: missing 'frame' column"
            if stripped_headers.count("t_s") > 1:
                time_error = "duplicate 't_s' columns"
            elif "t_s" not in headers:
                time_error = "missing 't_s' column"
        for line, row in records:
            prior_frame, prior_time = previous_frame, previous_time
            if check_continuity and continuity_error is None:
                current_frame = frame_number(row["frame"])
                if current_frame is None:
                    continuity_error = f"line {line}: expected an integer frame number, got {row['frame']!r}"
                elif previous_frame is None:
                    first_frame = current_frame
                elif current_frame != previous_frame + 1:
                    if current_frame == previous_frame:
                        reason = "repeated frame"
                    elif current_frame < previous_frame:
                        reason = "frame counter went backwards"
                    else:
                        reason = "frame gap"
                    continuity_error = (f"line {line}: {reason} (previous {previous_frame}, "
                                        f"expected {previous_frame + 1}, got {current_frame})")
                previous_frame = current_frame
            if check_continuity and time_error is None:
                raw_time = row["t_s"]
                try:
                    current_time = decimal_seconds(raw_time) if max_clock_diff_ms is not None else Decimal(raw_time)
                except InvalidOperation:
                    current_time = None
                if current_time is None or not current_time.is_finite() or current_time < 0:
                    time_error = f"line {line}: expected a finite, non-negative t_s, got {raw_time!r}"
                # F4 export can round adjacent timestamps to the same value.
                elif previous_time is not None and current_time < previous_time:
                    time_error = (f"line {line}: t_s went backwards "
                                  f"(previous {previous_time} s, got {current_time} s)")
                previous_time = current_time
            try:
                value = float(row["frame_ms"])
            except (KeyError, TypeError, ValueError):
                rejected += 1
                continue
            if not math.isfinite(value) or value <= 0:
                rejected += 1
                continue
            ms.append(value)
            if (max_clock_diff_ms is not None and continuity_error is None and time_error is None
                    and prior_time is not None):
                frame_ms = Decimal(row["frame_ms"])
                if previous_time == prior_time and frame_ms <= FRAME_CLOCK_ROUNDING_MS:
                    continue
                gap_ms = elapsed_seconds(prior_time, previous_time, scale=1000)
                diff_ms = elapsed_seconds(*sorted((gap_ms, frame_ms)))
                if largest_diff is None or diff_ms > largest_diff:
                    largest_diff = diff_ms
                    worst_pair = {"path": str(path), "line": line, "previous_frame": prior_frame,
                                  "frame": previous_frame, "gap_ms": display_seconds(gap_ms),
                                  "frame_ms": display_seconds(frame_ms), "diff_ms": display_seconds(diff_ms)}
    s = sorted(ms)
    stats = {"frames": len(ms), "rejected_frames": rejected,
             "over_threshold": sum(1 for v in ms if v > threshold_ms), "threshold_ms": threshold_ms,
             "p50": percentile(s, 0.50) if s else None, "p95": percentile(s, 0.95) if s else None,
             "p99": percentile(s, 0.99) if s else None, "max": s[-1] if s else None}
    if continuity_error is not None:
        stats["continuity_error"] = continuity_error
    elif check_continuity:
        stats["first_frame"] = first_frame
        stats["last_frame"] = previous_frame
    if time_error is not None:
        stats["time_error"] = time_error
    if max_clock_diff_ms is not None:
        status = "UNVERIFIED"
        if largest_diff is not None and largest_diff > max_clock_diff_ms:
            status = "FAIL"
        elif largest_diff is not None and not (continuity_error or time_error or rejected):
            status = "VERIFIED"
        stats["clock"] = {"status": status, "limit_ms": display_seconds(max_clock_diff_ms),
                          "worst_pair": worst_pair}
    return stats


def memory_sample(raw: str | None) -> float | None:
    if raw is None:
        return None
    try:
        value = float(raw)
    except ValueError:
        return None
    return value if math.isfinite(value) and value >= 0 else None


def decimal_seconds(raw: str) -> Decimal | None:
    numeric = memory_sample(raw)
    if numeric is None:
        return None
    try:
        value = Decimal(raw)
    except InvalidOperation:
        return None
    # Keep input seconds in the range of the numeric report fields.
    if numeric == 0:
        return Decimal(0) if value.is_zero() else None
    return value


def display_seconds(value: Decimal) -> str:
    numeric = str(float(value))
    return numeric if Decimal(numeric) == value else str(value)


def elapsed_seconds(start: Decimal, end: Decimal, *, scale: int = 1) -> Decimal:
    # Keep every decimal place, including digits beyond the default context precision.
    exponent = min(start.as_tuple().exponent, end.as_tuple().exponent)
    with localcontext() as context:
        context.prec = end.adjusted() - exponent + 1
        return (end - start) * scale


def describe_frame_clock_pair(pair: dict) -> str:
    return (f"{pair['path']}: line {pair['line']}: frames {pair['previous_frame']} -> {pair['frame']}, "
            f"t_s gap {pair['gap_ms']} ms, frame_ms {pair['frame_ms']} ms, difference {pair['diff_ms']} ms")


def memory_edge(edge: str, expected: Decimal | None, actual: Decimal | None,
                limit: Decimal | None) -> dict:
    result = {
        "status": "UNVERIFIED",
        "expected_s": None if expected is None else display_seconds(expected),
        "actual_s": None if actual is None else display_seconds(actual),
        "gap_s": None,
    }
    if expected is None or limit is None:
        return result
    if actual is None:
        result.update(status="FAIL", error="no valid timestamp for this edge")
        return result

    start, end = (expected, actual) if edge == "start" else (actual, expected)
    gap = elapsed_seconds(start, end) if end > start else Decimal(0)
    result.update(status="VERIFIED", gap_s=display_seconds(gap))
    if gap > limit:
        result.update(status="FAIL", error=f"gap {display_seconds(gap)} s > {display_seconds(limit)} s")
    return result


def parse_memory(path: Path, *, max_gap_s: Decimal | None = None) -> dict:
    ws: list[float] = []
    priv: list[float] = []
    rejected_ws = 0
    rejected_priv = 0
    time_error = None
    first_time = None
    previous_time = None
    largest_gap = None
    with read_metric_rows(path, "working_set_mb", "private_mb") as (headers, records):
        if max_gap_s is not None:
            if [header.strip() for header in headers].count("t_s") > 1:
                time_error = "duplicate 't_s' columns"
            elif "t_s" not in headers:
                time_error = "missing 't_s' column"
        for line, row in records:
            if max_gap_s is not None and time_error is None:
                current_time = decimal_seconds(row["t_s"])
                if current_time is None:
                    time_error = (f"line {line}: expected a finite, non-negative t_s in numeric report range, "
                                  f"got {row['t_s']!r}")
                elif previous_time is not None:
                    if current_time <= previous_time:
                        time_error = (f"line {line}: t_s must strictly increase "
                                      f"(previous {display_seconds(previous_time)} s, "
                                      f"got {display_seconds(current_time)} s)")
                    else:
                        gap = elapsed_seconds(previous_time, current_time)
                        if largest_gap is None or gap > largest_gap[0]:
                            largest_gap = (gap, previous_time, current_time)
                else:
                    first_time = current_time
                previous_time = current_time
            working_set = memory_sample(row.get("working_set_mb"))
            if working_set is None:
                rejected_ws += 1
            else:
                ws.append(working_set)

            private_raw = row.get("private_mb")
            if private_raw is not None and private_raw.strip():
                private = memory_sample(private_raw)
                if private is None:
                    rejected_priv += 1
                else:
                    priv.append(private)
    stats = {
        "samples": len(ws),
        "rejected_working_set_samples": rejected_ws,
        "rejected_private_samples": rejected_priv,
        "peak_working_set_mb": max(ws, default=None),
        "peak_private_mb": max(priv, default=None),
    }
    if max_gap_s is not None:
        coverage = {"status": "FAIL", "limit_s": float(max_gap_s), "max_gap_s": None}
        if time_error is not None:
            coverage["error"] = time_error
        elif largest_gap is None:
            coverage["error"] = "need at least two memory timestamps to measure a gap"
        else:
            gap, start, end = largest_gap
            coverage.update(max_gap_s=float(gap), from_s=float(start), to_s=float(end))
            if gap > max_gap_s:
                coverage["error"] = (f"gap {display_seconds(gap)} s > {display_seconds(max_gap_s)} s "
                                     f"(t_s from {display_seconds(start)} s to {display_seconds(end)} s)")
            else:
                coverage["status"] = "VERIFIED"
        stats["coverage"] = coverage
        if time_error is None:
            stats["time_bounds"] = (first_time, previous_time)
    return stats


def gate(log: dict, frames: dict | None, mem: dict | None, max_spikes: int, memory_limit_mb: float | None,
         required_scenes: frozenset[str] = frozenset(), *, memory_path: Path | None = None) -> list[str]:
    fails = []
    if log["on"] is None:
        fails.append("streaming was not on (launch argument stream=1? neighbour tile scenes in the build?)")
    elif not log["ready"]:
        fails.append("no streamed tile ready in this run (need at least one [STREAM] ready before vehicle entry)")
    if log["resets"]:
        fails.append(f"{len(log['resets'])} safety-net reset(s)")
    late = [r["scene"] for r in log["ready"] if r["vehicle_m"] <= 0]
    if late:
        fails.append(f"tile(s) ready only with the vehicle already inside: {', '.join(late)}")
    for seam in log["closed_seam_details"]:
        blocking = (seam["scene"] in required_scenes if required_scenes else seam["kind"] == "pack_not_usable")
        if blocking:
            fails.append(f"closed seam to {seam['scene']}: {seam['reason']}")
    for rejection in log["rejected_scenes"]:
        if not required_scenes or rejection["scene"] in required_scenes:
            fails.append(f"rejected scene {rejection['scene']}: {rejection['reason']} (log line {rejection['line']})")
    if frames is not None:
        if frames["frames"] == 0:
            fails.append("frametimes CSV has no valid frame samples")
        elif frames["over_threshold"] > max_spikes:
            fails.append(f"{frames['over_threshold']} frames > {frames['threshold_ms']} ms (limit {max_spikes})")
    if mem is not None:
        peak = mem["peak_working_set_mb"]
        if peak is None:
            failure = "memory CSV has no valid working_set_mb samples"
            if memory_path is not None:
                failure += f" (--memory {memory_path})"
            if memory_limit_mb is not None:
                failure += " for --memory-limit-mb"
            fails.append(failure)
        elif memory_limit_mb is not None and peak > memory_limit_mb:
            fails.append(f"peak working set {peak:.0f} MB > {memory_limit_mb:.0f} MB")
    return fails


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__.split("\n")[0],
                                 epilog="Supply frame and memory CSVs for the selected session; they are read in full.")
    ap.add_argument("--log", type=Path, required=True)
    ap.add_argument("--session", type=int, metavar="N",
                    help="1-based [STREAM] on/off attempt in log order; required for multiple attempts")
    ap.add_argument("--frames", type=Path)
    ap.add_argument("--memory", type=Path)
    ap.add_argument("--threshold-ms", type=float, default=33.3)
    ap.add_argument("--max-spikes", type=int, default=12)
    ap.add_argument("--memory-limit-mb", type=float, help="working-set limit in MB, requires --memory with samples")
    ap.add_argument("--required-scene", action="append", metavar="SCENE",
                    help="Gate on closures and scene rejections for these route tile scenes "
                         "(repeatable, exact scene name). When omitted, any pack failure or scene rejection blocks the gate.")
    modes = ap.add_mutually_exclusive_group()
    modes.add_argument("--gate", action="store_true", help="check the log and any supplied telemetry")
    modes.add_argument("--full-gate", action="store_true",
                       help="check ADR 0273 §7; requires --frames, --memory and --memory-limit-mb "
                            "with a consecutive frame counter and no rejected frame_ms or working_set_mb samples")
    ap.add_argument("--expect-ready-scene", action="append", metavar="SCENE",
                    help="Require a timely ready (vehicle distance > 0 m) and an outcome for every "
                         "logged load of this exact scene in the selected session (repeatable, requires --full-gate).")
    ap.add_argument("--expect-first-frame", type=int, metavar="N",
                    help="First frame number from independent metadata for the selected run (requires --full-gate).")
    ap.add_argument("--expect-last-frame", type=int, metavar="N",
                    help="Last frame number from independent metadata for the selected run (requires --full-gate).")
    ap.add_argument("--max-frame-clock-diff-ms", metavar="MS",
                    help="Maximum absolute difference between consecutive t_s steps and frame_ms, "
                         "excluding equal timestamps explained by F4/F3 rounding "
                         "(requires --full-gate).")
    ap.add_argument("--max-memory-gap-s", metavar="SECONDS",
                    help="Maximum allowed gap within the memory trace and at declared edges (requires --full-gate).")
    ap.add_argument("--expect-memory-start-s", metavar="SECONDS",
                    help="Independent start time in the memory sampler's clock (requires --max-memory-gap-s).")
    ap.add_argument("--expect-memory-end-s", metavar="SECONDS",
                    help="Independent end time in the memory sampler's clock (requires --max-memory-gap-s).")
    ap.add_argument("--json", action="store_true")
    a = ap.parse_args(argv)
    if a.expect_ready_scene and not a.full_gate:
        ap.error("--expect-ready-scene requires --full-gate")
    if a.expect_first_frame is not None and not a.full_gate:
        ap.error("--expect-first-frame requires --full-gate")
    if a.expect_last_frame is not None and not a.full_gate:
        ap.error("--expect-last-frame requires --full-gate")
    max_clock_diff_ms = None
    if a.max_frame_clock_diff_ms is not None:
        if not a.full_gate:
            ap.error("--max-frame-clock-diff-ms requires --full-gate")
        max_clock_diff_ms = decimal_seconds(a.max_frame_clock_diff_ms)
        if max_clock_diff_ms is None:
            ap.error("--max-frame-clock-diff-ms must be finite and non-negative in numeric report range")
    max_memory_gap_s = None
    if a.max_memory_gap_s is not None:
        if not a.full_gate:
            ap.error("--max-memory-gap-s requires --full-gate")
        max_memory_gap_s = decimal_seconds(a.max_memory_gap_s)
        if max_memory_gap_s is None or max_memory_gap_s <= 0:
            ap.error("--max-memory-gap-s must be finite and positive")
    expected_memory = {}
    for edge, raw in (("start", a.expect_memory_start_s), ("end", a.expect_memory_end_s)):
        if raw is not None:
            option = f"--expect-memory-{edge}-s"
            if max_memory_gap_s is None:
                ap.error(f"{option} requires --full-gate and --max-memory-gap-s")
            value = decimal_seconds(raw)
            if value is None:
                ap.error(f"{option} must be finite and non-negative in numeric report range")
            expected_memory[edge] = value
    if len(expected_memory) == 2 and expected_memory["start"] >= expected_memory["end"]:
        ap.error("--expect-memory-start-s must be less than --expect-memory-end-s")
    if not math.isfinite(a.threshold_ms):
        ap.error('--threshold-ms must be finite')
    if a.memory_limit_mb is not None and not math.isfinite(a.memory_limit_mb):
        ap.error('--memory-limit-mb must be finite')
    log_text = a.log.read_text(encoding="utf-8", errors="replace")
    try:
        log = parse_log(log_text, a.session)
    except ValueError as exc:
        ap.error(str(exc))
    frames = mem = None
    frame_clock = None
    input_failures = []
    if a.frames is not None:
        try:
            frames = parse_frames(a.frames, a.threshold_ms, check_continuity=a.full_gate,
                                  max_clock_diff_ms=max_clock_diff_ms)
            if continuity_error := frames.pop("continuity_error", None):
                input_failures.append(f"--frames {a.frames}: {continuity_error}")
            if time_error := frames.pop("time_error", None):
                input_failures.append(f"--frames {a.frames}: {time_error}")
        except (OSError, UnicodeError, csv.Error) as exc:
            input_failures.append(f"cannot read --frames {a.frames}: {exc}")
    elif a.full_gate:
        input_failures.append("missing frame timing evidence (--full-gate requires --frames)")
    if a.full_gate and a.memory_limit_mb is None:
        input_failures.append("--full-gate requires --memory-limit-mb")
    if a.memory is not None:
        try:
            mem = parse_memory(a.memory, max_gap_s=max_memory_gap_s)
        except (OSError, UnicodeError, csv.Error) as exc:
            input_failures.append(f"cannot read --memory {a.memory}: {exc}")
    elif a.full_gate or a.memory_limit_mb is not None:
        option = "--full-gate" if a.full_gate else "--memory-limit-mb"
        input_failures.append(f"{option} requires --memory with working_set_mb samples")
    frame_edges = {}
    memory_coverage = memory_edges = None
    if a.full_gate:
        if max_clock_diff_ms is not None:
            if frames is None:
                frame_clock = {"status": "UNVERIFIED", "limit_ms": display_seconds(max_clock_diff_ms),
                               "worst_pair": None}
            else:
                frame_clock = frames.pop("clock")
            if frame_clock["status"] == "FAIL":
                details = describe_frame_clock_pair(frame_clock["worst_pair"])
                input_failures.append(f"--frames {details} > limit {frame_clock['limit_ms']} ms")
        for edge, key, expected in (("start", "first_frame", a.expect_first_frame),
                                    ("end", "last_frame", a.expect_last_frame)):
            actual = frames.pop(key, None) if frames is not None else None
            status = "UNVERIFIED"
            if expected is not None and actual is not None:
                status = "VERIFIED" if actual == expected else "MISMATCH"
                if status == "MISMATCH":
                    input_failures.append(
                        f"--frames {a.frames}: frame trace {edge} mismatch (expected {expected}, got {actual})")
            frame_edges[edge] = {"status": status, "expected": expected, "actual": actual}
        if frames is not None and (rejected := frames["rejected_frames"]):
            input_failures.append(f"--frames {a.frames}: rejected {rejected} frame_ms sample(s)")
        if mem is not None and (rejected := mem["rejected_working_set_samples"]):
            input_failures.append(f"--memory {a.memory}: rejected {rejected} working_set_mb sample(s)")
        memory_coverage = {"status": "UNVERIFIED", "limit_s": None, "max_gap_s": None}
        if max_memory_gap_s is not None:
            if mem is None:
                memory_coverage.update(status="FAIL", limit_s=float(max_memory_gap_s))
            else:
                memory_coverage = mem.pop("coverage")
                if error := memory_coverage.get("error"):
                    input_failures.append(f"--memory {a.memory}: memory coverage: {error}")
        first, last = mem.pop("time_bounds", (None, None)) if mem is not None else (None, None)
        memory_edges = {}
        for edge, observed in (("start", first), ("end", last)):
            result = memory_edge(edge, expected_memory.get(edge), observed, max_memory_gap_s)
            memory_edges[edge] = result
            if error := result.get("error"):
                input_failures.append(f"--memory {a.memory}: memory {edge} edge: {error}")
    fails = input_failures + gate(log, frames, mem, a.max_spikes, a.memory_limit_mb,
                                   frozenset(a.required_scene or ()), memory_path=a.memory)
    if a.expect_ready_scene:
        expected_scenes = set(a.expect_ready_scene)
        timely_scenes = {ready["scene"] for ready in log["ready"] if ready["vehicle_m"] > 0}
        missing_scenes = sorted(expected_scenes - timely_scenes)
        if missing_scenes:
            fails.append(f"missing timely ready for expected scene(s): {', '.join(missing_scenes)}")
        for load in log["unfinished_loads"]:
            if load["scene"] in expected_scenes:
                fails.append(f"unfinished load for expected scene {load['scene']} (log line {load['line']})")
    mode = "full_gate" if a.full_gate else "gate" if a.gate else "diagnostic"
    frame_status = "assessed" if frames is not None and frames["frames"] else "not_assessed"
    if a.json:
        report = {"mode": mode, "log": log, "frames": frames, "frame_status": frame_status,
                  "memory": mem, "gate_failures": fails}
        for edge, result in frame_edges.items():
            report[f"frame_{edge}"] = result
        if frame_clock is not None:
            report["frame_clock"] = frame_clock
        if memory_coverage is not None:
            report["memory_coverage"] = memory_coverage
            report["memory_edges"] = memory_edges
        print(json.dumps(report, indent=1))
    else:
        if selected := log["session"]:
            print(f"SESSION {selected['number']}/{selected['count']}, log lines {selected['start_line']}-{selected['end_line']}")
        print(f"STREAM  {'on: ' + log['on'] if log['on'] else 'OFF: ' + (log['off'] or 'no [STREAM] line')}")
        print(f"tiles   loads {log['loads']}, ready {len(log['ready'])}, unloads {log['unloads']}, over-budget {log['over_budget']}, "
              f"closed seams {log['closed_seams']}, pins {[p['tile'] for p in log['pins']]}")
        for seam in log["closed_seam_details"]:
            print(f"seam    {seam['scene']}: {seam['reason']}")
        for rejection in log["rejected_scenes"]:
            print(f"reject  {rejection['scene']}: {rejection['reason']} (log line {rejection['line']})")
        if log["ready"]:
            lo = sorted(r["load_ms"] for r in log["ready"])
            ac = sorted(r["activation_ms"] for r in log["ready"])
            print(f"timing  load ms p50 {percentile(lo, .5):.0f} / max {lo[-1]}, activation ms p50 {percentile(ac, .5):.0f} / max {ac[-1]}, "
                  f"min vehicle distance at ready {min(r['vehicle_m'] for r in log['ready'])} m, "
                  f"max resident {max(r['resident_mb'] for r in log['ready'])} MB (ESTIMATED)")
        print(f"packs   acquire {log['packs_acquire']}, release {log['packs_release']}, errors {log['packs_errors']}")
        print(f"safety  resets {len(log['resets'])} {[r['reason'] for r in log['resets']]}")
        if frames:
            print(f"frames  {frames['frames']} valid, {frames['rejected_frames']} rejected")
            if frames["frames"]:
                print(f"        p50 {frames['p50']:.1f} / p95 {frames['p95']:.1f} / p99 {frames['p99']:.1f} / max {frames['max']:.1f} ms, "
                      f"> {frames['threshold_ms']} ms: {frames['over_threshold']}")
        if frame_status == "not_assessed":
            print("frames  smoothness not assessed (no valid frame timing evidence)")
        for edge, result in frame_edges.items():
            expected, actual = result["expected"], result["actual"]
            expected_display = "not supplied" if expected is None else str(expected)
            actual_display = "unavailable" if actual is None else str(actual)
            print(f"{edge:<8}{result['status']} (expected {expected_display}, actual {actual_display})")
        if frame_clock is not None:
            print(f"frame clock {frame_clock['status']} (limit {frame_clock['limit_ms']} ms)")
            if frame_clock["status"] != "FAIL" and frame_clock["worst_pair"] is not None:
                print(f"        {describe_frame_clock_pair(frame_clock['worst_pair'])}")
        if mem:
            ws_peak = mem["peak_working_set_mb"]
            priv_peak = mem["peak_private_mb"]
            ws_display = "n/a" if ws_peak is None else f"{ws_peak:.0f} MB"
            priv_display = "n/a" if priv_peak is None else f"{priv_peak:.0f} MB"
            print(f"memory  peak working set {ws_display}, private {priv_display} ({mem['samples']} valid WS; "
                  f"rejected WS {mem['rejected_working_set_samples']}, private {mem['rejected_private_samples']})")
        if memory_coverage is not None:
            coverage_text = f"memory coverage {memory_coverage['status']}"
            if (limit := memory_coverage["limit_s"]) is not None:
                gap = memory_coverage["max_gap_s"]
                largest = "unavailable" if gap is None else f"{gap} s"
                coverage_text += f" (max gap {largest}, limit {limit} s)"
            print(coverage_text)
            for edge, result in memory_edges.items():
                expected_time = "not supplied" if result["expected_s"] is None else f"{result['expected_s']} s"
                actual_time = "unavailable" if result["actual_s"] is None else f"{result['actual_s']} s"
                gap = "" if result["gap_s"] is None else f", gap {result['gap_s']} s"
                print(f"memory {edge} edge {result['status']} (expected {expected_time}, actual {actual_time}{gap})")
        label = {"full_gate": "FULL GATE", "gate": "PARTIAL GATE", "diagnostic": "DIAGNOSTIC"}[mode]
        print(f"{label}  " + ("PASS" if not fails else "FAIL: " + "; ".join(fails)))
    return 1 if ((a.gate or a.full_gate) and fails) else 0


if __name__ == "__main__":
    sys.exit(main())
