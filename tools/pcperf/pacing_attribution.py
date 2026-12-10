"""Frame-pacing attribution (ADR 0333): split slow frames into clean, contended and unsampled.

Joins the player's per-frame CSV (frametimes.csv v1 from -shot/-quit_t runs, or frames.csv from -metrics runs) with
sysload.csv written next to it by scripts/sysload-sampler.ps1 (CPU of the game / everything else, foreground window,
GPU P-state). A frame is "contended" when the sysload sample covering it shows other processes at or above --other-cpu
(% of the whole machine), a GPU P-state of P3 or higher, or a recorded game_fg of 0 when --require-foreground is enabled.
Unavailable or malformed P-state readings supply no contention signal.
Without any contention signal, clean requires a finite, non-negative other-CPU reading and,
with --require-foreground, game_fg of 1.
The sysload second counters count sample intervals that cover any time in the selected window.
Gate 3 (D69: <= 12 frames > 40 ms per trip) should be judged on the clean part;
the contended part says the measurement was disturbed, not that the game hitched.

Usage:
  uv run --no-project python tools/pcperf/pacing_attribution.py <run_dir> [--threshold-ms 40] [--other-cpu 10]
      [--offset-s 0.5] [--t-min 10] [--t-max N] [--json out.json]
Exit: 0 = attribution completed; 2 = input missing, frame-time or other-CPU threshold, offset or frame clock invalid,
time window invalid or empty, invalid frame or sysload timestamp, invalid or duplicate frame number,
invalid frame duration in the window,
duplicate input columns used by attribution, invalid CSV syntax, mismatched CSV record width,
or conflicting sysload samples.
All thresholds are WORKING_VALUE (s24, one machine: i5-10400F / GTX 1070).
"""
from __future__ import annotations

import argparse
import bisect
import csv
import json
import math
import re
import sys
from collections import Counter
from collections.abc import Iterator
from dataclasses import dataclass, field
from decimal import Decimal, InvalidOperation
from fractions import Fraction
from pathlib import Path
from typing import TextIO


FRAME_FILES = ("frames.csv", "frametimes.csv")
FRAME_FIELDS = ("t_s", "frame_ms", "frame")
SYSLOAD_FIELDS = ("t_game_s", "cpu_other_pct", "cpu_game_pct", "game_fg", "fg_name",
                  "gpu_pstate", "gpu_util_pct", "top_other")


@dataclass
class Sample:
    t: Fraction         # t_game_s (process clock) shifted by -offset -> player clock
    cpu_other: float | None
    cpu_game: float | None
    game_fg: bool | None
    fg_name: str
    pstate: str
    gpu_util: float | None
    top: str


@dataclass
class Result:
    frames: int = 0
    slow: int = 0
    slow_clean: int = 0
    slow_contended: int = 0
    slow_unsampled: int = 0
    seconds_sampled: int = 0
    seconds_contended: int = 0
    reasons: Counter = field(default_factory=Counter)
    unsampled_reasons: Counter = field(default_factory=Counter)
    contenders: Counter = field(default_factory=Counter)
    clean_slow_list: list = field(default_factory=list)


class FrameClockError(ValueError):
    pass


class JsonObject(dict):
    """Keep repeated decoded names for validation at the relevant object level."""

    def __init__(self, pairs):
        super().__init__(pairs)
        self.duplicate_names = {name for name, count in Counter(name for name, _ in pairs).items() if count > 1}


class FrameTimestampError(ValueError):
    def __init__(self, path: Path, line: int, value: str | None):
        self.path = path
        self.line = line
        self.value = value
        super().__init__(f"{path}: CSV line {line}: t_s={value!r} must yield a finite, non-negative "
                         "player time; only the first frames.csv record may precede the recording start")


class FrameTimestampOrderError(ValueError):
    def __init__(self, path: Path, line: int, previous_t_s: float, current_t_s: float):
        self.path = path
        self.line = line
        self.previous_t_s = previous_t_s
        self.current_t_s = current_t_s
        super().__init__(f"{path}: CSV line {line}: t_s moved backwards from {previous_t_s!r} s "
                         f"to {current_t_s!r} s on the player clock")


class DuplicateCsvColumnsError(ValueError):
    def __init__(self, path: Path, fields: list[str]):
        self.path = path
        self.fields = fields
        super().__init__(f"{path}: duplicate CSV column(s): {', '.join(fields)}")


class CsvSyntaxError(ValueError):
    def __init__(self, path: Path, line: int, error: csv.Error):
        self.path = path
        self.line = line
        super().__init__(f"{path}: CSV line {line}: {error}")


class CsvRecordWidthError(ValueError):
    def __init__(self, path: Path, line: int, expected_fields: int, actual_fields: int):
        self.path = path
        self.line = line
        self.expected_fields = expected_fields
        self.actual_fields = actual_fields
        super().__init__(f"{path}: CSV line {line}: expected {expected_fields} fields from the header, "
                         f"got {actual_fields}")


class FrameDurationError(ValueError):
    def __init__(self, path: Path, line: int, value: str | None):
        self.path = path
        self.line = line
        self.value = value
        super().__init__(f"{path}: CSV line {line}: frame_ms={value!r} must be a finite, positive duration")


class FrameNumberError(ValueError):
    def __init__(self, path: Path, line: int, value: str):
        self.path = path
        self.line = line
        self.value = value
        super().__init__(f"{path}: CSV line {line}: frame={value!r} must be an integer")


class DuplicateFrameError(ValueError):
    def __init__(self, path: Path, frame: int, first_line: int, repeated_line: int):
        self.path = path
        self.frame = frame
        self.lines = [first_line, repeated_line]
        super().__init__(f"{path}: duplicate frame={frame} (CSV lines {first_line} and {repeated_line})")


class SysloadTimestampError(ValueError):
    def __init__(self, path: Path, line: int, value: str | None):
        self.path = path
        self.line = line
        self.value = value
        super().__init__(f"{path}: CSV line {line}: t_game_s={value!r} must be a finite source timestamp "
                         "with a finite player time")


class SysloadConflictError(ValueError):
    def __init__(self, path: Path, t_game_s: float, first_line: int, conflicting_line: int):
        self.path = path
        self.t_game_s = t_game_s
        self.lines = [first_line, conflicting_line]
        super().__init__(f"{path}: conflicting samples at t_game_s={t_game_s!r} "
                         f"(CSV lines {first_line} and {conflicting_line})")


def validate_csv_columns(header: list[str], path: Path, fields: tuple[str, ...]) -> None:
    counts = Counter(header)
    duplicates = [field for field in fields if counts[field] > 1]
    if duplicates:
        raise DuplicateCsvColumnsError(path, duplicates)


def read_csv_rows(stream: TextIO, path: Path) -> Iterator[tuple[int, list[str]]]:
    reader = csv.reader(stream, strict=True)
    line = 1
    try:
        for fields in reader:
            yield line, fields
            line = reader.line_num + 1
    except csv.Error as exc:
        raise CsvSyntaxError(path, line, exc) from exc


def read_csv_records(
    rows: Iterator[tuple[int, list[str]]], path: Path, header: list[str],
) -> Iterator[tuple[int, dict[str, str]]]:
    expected_fields = len(header)
    for line, fields in rows:
        # Preserve empty-line separators, while keeping explicit empty fields in each record.
        if fields:
            if len(fields) != expected_fields:
                raise CsvRecordWidthError(path, line, expected_fields, len(fields))
            yield line, dict(zip(header, fields))


def clock_time(value) -> Fraction | float:
    """Keep written decimal seconds exact, within the report's numeric range."""
    if isinstance(value, Fraction):
        return value
    # Validate the numeric syntax and range accepted by the float-based reports.
    numeric = float(value)
    if not math.isfinite(numeric):
        return numeric
    try:
        decimal = Decimal(str(value))
    except InvalidOperation:
        return math.nan
    if numeric == 0:
        # Avoid constructing a huge denominator for an unrepresentable nonzero time.
        return Fraction(0) if decimal.is_zero() else math.nan
    return Fraction(decimal)


def is_reportable_time(value: Fraction | float) -> bool:
    try:
        return math.isfinite(value)
    except OverflowError:
        return False


def window_start_s(run: Path) -> Fraction:
    """Return the -metrics recording start on the Unity realtimeSinceStartup clock."""
    p = run / "run.json"
    clock_field = "windowStartRealtime_s"
    clock_path = f"recording.{clock_field}"
    error = f"{p}: frames.csv requires a finite, non-negative {clock_path}"
    try:
        metadata = json.loads(p.read_text(encoding="utf-8"), parse_float=Decimal, object_pairs_hook=JsonObject)
    except (OSError, ValueError, InvalidOperation) as exc:
        raise FrameClockError(error) from exc
    if not isinstance(metadata, JsonObject):
        raise FrameClockError(error)
    if "recording" in metadata.duplicate_names:
        raise FrameClockError(f"{p}: duplicate field recording")
    recording = metadata.get("recording")
    if not isinstance(recording, JsonObject):
        raise FrameClockError(error)
    if clock_field in recording.duplicate_names:
        raise FrameClockError(f"{p}: duplicate field {clock_path}")
    value = recording.get(clock_field)
    try:
        if isinstance(value, bool):
            raise TypeError("boolean recording start")
        start = clock_time(value)
    except (ValueError, TypeError, OverflowError) as exc:
        raise FrameClockError(error) from exc
    if not math.isfinite(start) or start < 0:
        raise FrameClockError(error)
    return start


def read_frames(
    run: Path, t_min: Fraction | float = 0.0, t_max: Fraction | float = math.inf,
) -> list[tuple[Fraction, float]]:
    """Read frames in the inclusive window on the player clock."""
    t_min, t_max = clock_time(t_min), clock_time(t_max)
    for name in FRAME_FILES:
        p = run / name
        if p.exists():
            out = []
            with p.open(newline="", encoding="utf-8-sig") as f:
                rows = read_csv_rows(f, p)
                _, header = next(rows, (0, []))
                validate_csv_columns(header, p, FRAME_FIELDS)
                # Boot diagnostics already use the player clock.
                shift = window_start_s(run) if name == "frames.csv" else Fraction(0)
                first_lines: dict[int, int] = {}
                previous_t = None
                for index, (line, row) in enumerate(read_csv_records(rows, p, header)):
                    if "frame" in row:
                        frame_value = row["frame"]
                        try:
                            frame = int(frame_value)
                        except ValueError as exc:
                            raise FrameNumberError(p, line, frame_value) from exc
                        first_line = first_lines.setdefault(frame, line)
                        if first_line != line:
                            raise DuplicateFrameError(p, frame, first_line, line)
                    timestamp = row.get("t_s")
                    t = read_timestamp(timestamp)
                    # Older recorders could sample the first frame just before BeginWindow.
                    first_relative_frame = name == "frames.csv" and index == 0
                    if t is None or (t < 0 and not first_relative_frame):
                        raise FrameTimestampError(p, line, timestamp)
                    t += shift
                    if not is_reportable_time(t) or t < 0:
                        raise FrameTimestampError(p, line, timestamp)
                    if previous_t is not None and t < previous_t:
                        raise FrameTimestampOrderError(p, line, float(previous_t), float(t))
                    previous_t = t
                    if not t_min <= t <= t_max:
                        continue
                    value = row.get("frame_ms")
                    ms = _f(value)
                    if ms is None or ms <= 0:
                        raise FrameDurationError(p, line, value)
                    out.append((t, ms))
            return out
    return []


def _f(x: str | None) -> float | None:
    try:
        value = float(x)
    except (TypeError, ValueError):
        return None
    return value if math.isfinite(value) else None


def read_timestamp(value: str | None) -> Fraction | None:
    try:
        t = clock_time(value)
    except (TypeError, ValueError):
        return None
    return t if math.isfinite(t) else None


def read_sysload(path: Path, offset_s: Fraction | float) -> list[Sample]:
    offset_s = clock_time(offset_s)
    seen: dict[Fraction, tuple[int, Sample]] = {}
    foreground_values = {"0": False, "1": True}
    with path.open(newline="", encoding="utf-8-sig") as f:
        rows = read_csv_rows(f, path)
        _, header = next(rows, (0, []))
        validate_csv_columns(header, path, SYSLOAD_FIELDS)
        for line, row in read_csv_records(rows, path, header):
            timestamp = row.get("t_game_s")
            t = read_timestamp(timestamp)
            if t is None or not is_reportable_time(player_time := t - offset_s):
                raise SysloadTimestampError(path, line, timestamp)
            cpu_other = _f(row.get("cpu_other_pct"))
            if cpu_other is not None and cpu_other < 0:
                cpu_other = None
            sample = Sample(
                t=player_time,
                cpu_other=cpu_other,
                cpu_game=_f(row.get("cpu_game_pct")),
                game_fg=foreground_values.get(row.get("game_fg") or ""),
                fg_name=row.get("fg_name") or "",
                pstate=row.get("gpu_pstate") or "",
                gpu_util=_f(row.get("gpu_util_pct")),
                top=row.get("top_other") or "",
            )
            previous = seen.get(t)
            if previous is not None:
                first_line, first_sample = previous
                if sample != first_sample:
                    raise SysloadConflictError(path, float(t), first_line, line)
                continue
            seen[t] = (line, sample)
    return sorted((sample for _, sample in seen.values()), key=lambda s: s.t)


def contention_reasons(s: Sample, other_cpu: float, require_fg: bool) -> list[str]:
    r = []
    if s.cpu_other is not None and s.cpu_other >= other_cpu:
        r.append(f"other_cpu>={other_cpu:g}%")
    if require_fg and s.game_fg is False:
        r.append("not_foreground")
    if re.fullmatch(r"P(?:[3-9]|[1-9][0-9]+)", s.pstate):
        r.append(f"gpu_{s.pstate}")
    return r


def attribute(frames, samples, threshold_ms=40.0, other_cpu=10.0, t_min=10.0, t_max=float("inf"),
              require_fg=False, max_gap_s=2.5) -> Result:
    res = Result()
    t_min, t_max, max_gap_s = clock_time(t_min), clock_time(t_max), clock_time(max_gap_s)
    ts = [clock_time(s.t) for s in samples]
    # Like frame matching below, coverage belongs to the first sample ending at or after a time,
    # up to max_gap_s before its end. The sample covering t_max can end outside the window.
    first_sample = bisect.bisect_left(ts, t_min)
    stop_sample = min(len(ts), bisect.bisect_left(ts, t_max) + 1)
    latest_covering_end = t_max + max_gap_s
    for i in range(first_sample, stop_sample):
        s = samples[i]
        if (i > first_sample and ts[i] == ts[i - 1]) or ts[i] > latest_covering_end:
            continue
        res.seconds_sampled += 1
        if contention_reasons(s, other_cpu, require_fg):
            res.seconds_contended += 1
    for t, ms in frames:
        t = clock_time(t)
        if t < t_min or t > t_max:
            continue
        res.frames += 1
        if ms <= threshold_ms:
            continue
        res.slow += 1
        # The sample at time T covers the interval (T - interval, T]: first sample with t >= frame time.
        i = bisect.bisect_left(ts, t)
        if i >= len(samples) or ts[i] > t + max_gap_s:
            res.slow_unsampled += 1
            res.unsampled_reasons["no_covering_sample"] += 1
            continue
        s = samples[i]
        reasons = contention_reasons(s, other_cpu, require_fg)
        if reasons:
            res.slow_contended += 1
            for r in reasons:
                res.reasons[r] += 1
            for item in s.top.split(";")[:3]:
                if ":" in item:
                    res.contenders[item.split(":", 1)[0]] += 1
        elif s.cpu_other is None or (require_fg and s.game_fg is None):
            res.slow_unsampled += 1
            if s.cpu_other is None:
                res.unsampled_reasons["cpu_other_unavailable"] += 1
            if require_fg and s.game_fg is None:
                res.unsampled_reasons["game_fg_unavailable"] += 1
        else:
            res.slow_clean += 1
            res.clean_slow_list.append((round(float(t), 2), round(ms, 1), round(s.cpu_other, 1)))
    return res


def report_error(output: Path | None, status: str, error: str, **details) -> int:
    print(f"{status}: {error}", file=sys.stderr)
    if output:
        output.write_text(json.dumps({"status": status, "error": error, **details}, indent=2), encoding="utf-8")
    return 2


def main(argv=None) -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("run_dir", type=Path)
    ap.add_argument("--sysload", type=Path, default=None, help="default: <run_dir>/sysload.csv")
    ap.add_argument("--threshold-ms", type=float, default=40.0)
    ap.add_argument("--other-cpu", type=float, default=10.0,
                    help="finite threshold from 0 to 100%% of the whole machine (WORKING_VALUE)")
    ap.add_argument("--offset-s", type=clock_time, default=Fraction("0.5"),
                    help="finite shift from process start to Unity realtimeSinceStartup (UNVERIFIED, ~0.3-1 s)")
    ap.add_argument("--t-min", type=clock_time, default=Fraction(10))
    ap.add_argument("--t-max", type=clock_time, default=math.inf)
    ap.add_argument("--require-foreground", action="store_true",
                    help="require game_fg=1 for clean frames and count game_fg=0 as contention (off by default)")
    ap.add_argument("--json", type=Path, default=None)
    argv = list(sys.argv[1:] if argv is None else argv)
    options_end = argv.index("--") if "--" in argv else len(argv)
    # argparse treats a separate "-inf" token as an option, so bind it to its flag.
    for i in range(options_end - 2, -1, -1):
        if argv[i] in ("--threshold-ms", "--other-cpu", "--offset-s", "--t-min", "--t-max") and argv[i + 1].lower() in (
                "-inf", "-infinity", "-nan"):
            argv[i:i + 2] = [f"{argv[i]}={argv[i + 1]}"]
    a = ap.parse_args(argv)
    if not math.isfinite(a.threshold_ms):
        return report_error(a.json, "invalid_threshold",
                            f"--threshold-ms {a.threshold_ms!r}: expected a finite value in ms")
    if not 0 <= a.other_cpu <= 100:
        return report_error(a.json, "invalid_other_cpu",
                            f"--other-cpu {a.other_cpu!r}: expected a finite value from 0 to 100%")
    if not math.isfinite(a.offset_s):
        return report_error(a.json, "invalid_offset",
                            f"--offset-s {float(a.offset_s)!r}: expected a finite value in s")
    window = f"--t-min {float(a.t_min)!r} s, --t-max {float(a.t_max)!r} s"
    bounds = {
        "t_min_s": float(a.t_min) if math.isfinite(a.t_min) else None,
        "t_max_s": float(a.t_max) if math.isfinite(a.t_max) else None,
    }
    if not math.isfinite(a.t_min) or math.isnan(a.t_max) or a.t_min > a.t_max:
        return report_error(a.json, "invalid_time_window",
                            f"{window}: expected finite --t-min and --t-max >= --t-min", **bounds)
    sl = a.sysload or (a.run_dir / "sysload.csv")
    try:
        frames = read_frames(a.run_dir, a.t_min, a.t_max)
        if not sl.exists() or (not frames and not any((a.run_dir / name).exists() for name in FRAME_FILES)):
            print(f"missing frames.csv/frametimes.csv or {sl}", file=sys.stderr)
            return 2
        samples = read_sysload(sl, a.offset_s)
    except DuplicateCsvColumnsError as exc:
        return report_error(a.json, "duplicate_csv_columns", str(exc), path=str(exc.path), fields=exc.fields)
    except CsvSyntaxError as exc:
        return report_error(a.json, "invalid_csv_syntax", str(exc), path=str(exc.path), line=exc.line)
    except CsvRecordWidthError as exc:
        return report_error(a.json, "invalid_csv_width", str(exc), path=str(exc.path), line=exc.line,
                            expected_fields=exc.expected_fields, actual_fields=exc.actual_fields)
    except FrameClockError as exc:
        return report_error(a.json, "invalid_frame_clock", str(exc))
    except FrameNumberError as exc:
        return report_error(a.json, "invalid_frame_number", str(exc),
                            path=str(exc.path), line=exc.line, field="frame", value=exc.value)
    except DuplicateFrameError as exc:
        return report_error(a.json, "duplicate_frame", str(exc),
                            path=str(exc.path), frame=exc.frame, lines=exc.lines)
    except FrameTimestampError as exc:
        return report_error(a.json, "invalid_frame_timestamp", str(exc),
                            path=str(exc.path), line=exc.line, field="t_s", value=exc.value)
    except FrameTimestampOrderError as exc:
        return report_error(a.json, "nonmonotonic_frame_timestamp", str(exc),
                            path=str(exc.path), line=exc.line, field="t_s",
                            previous_t_s=exc.previous_t_s, current_t_s=exc.current_t_s)
    except FrameDurationError as exc:
        return report_error(a.json, "invalid_frame_ms", str(exc),
                            path=str(exc.path), line=exc.line, field="frame_ms", value=exc.value)
    except SysloadTimestampError as exc:
        return report_error(a.json, "invalid_sysload_timestamp", str(exc),
                            path=str(exc.path), line=exc.line, field="t_game_s", value=exc.value)
    except SysloadConflictError as exc:
        return report_error(a.json, "conflicting_sysload_samples", str(exc),
                            path=str(exc.path), t_game_s=exc.t_game_s, lines=exc.lines)
    r = attribute(frames, samples, a.threshold_ms, a.other_cpu, a.t_min, a.t_max, a.require_foreground)
    if r.frames == 0:
        return report_error(a.json, "no_frames_in_window", f"{window}: no valid frames in the time window",
                            **bounds)
    print(f"frames {r.frames}  > {a.threshold_ms:g} ms: {r.slow}  clean {r.slow_clean}  contended {r.slow_contended}"
          f"  unsampled {r.slow_unsampled}")
    print(f"sysload seconds {r.seconds_sampled}, contended {r.seconds_contended}")
    if r.reasons:
        print("reasons:", ", ".join(f"{k}={v}" for k, v in r.reasons.most_common()))
    if r.unsampled_reasons:
        print("unsampled reasons:", ", ".join(f"{k}={v}" for k, v in r.unsampled_reasons.most_common()))
    if r.contenders:
        print("top other processes during contended slow frames:",
              ", ".join(f"{k}={v}" for k, v in r.contenders.most_common(8)))
    for x in r.clean_slow_list[:40]:
        print(f"  clean slow t={x[0]} ms={x[1]} other_cpu={x[2]}")
    if a.json:
        a.json.write_text(json.dumps({
            "frames": r.frames, "threshold_ms": a.threshold_ms, "slow": r.slow, "slow_clean": r.slow_clean,
            "slow_contended": r.slow_contended, "slow_unsampled": r.slow_unsampled,
            "seconds_sampled": r.seconds_sampled, "seconds_contended": r.seconds_contended,
            "reasons": dict(r.reasons), "contenders": dict(r.contenders.most_common(20)),
            "unsampled_reasons": dict(r.unsampled_reasons),
            "clean_slow": r.clean_slow_list, "other_cpu_pct": a.other_cpu, "offset_s": float(a.offset_s),
        }, indent=2), encoding="utf-8")
    return 0


if __name__ == "__main__":
    sys.exit(main())
