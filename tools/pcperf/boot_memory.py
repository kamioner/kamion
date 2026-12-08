"""Compare process memory in equivalent Boot windows (B-226)."""

import argparse
import csv
import sys
from decimal import Decimal, InvalidOperation
from fractions import Fraction
from pathlib import Path
from statistics import median

WINDOW_START_S = 20  # WORKING_VALUE
WINDOW_END_S = 30  # WORKING_VALUE
MIN_SAMPLES = 7  # WORKING_VALUE
MAX_GAP_S = 3  # WORKING_VALUE
THRESHOLD_MIB = 64  # WORKING_VALUE
METRICS = ("private_mb", "gpu_dedicated_mb")
LAB_PHASES = ("enter_s", "lab_ready_s", "return_s")


def read_csv_records(path, measurement_fields):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        reader = csv.reader(stream, strict=True)
        try:
            header = next(reader, [])
            for field in measurement_fields:
                if header.count(field) > 1:
                    raise ValueError(f"{path}: powielony nagłówek CSV {field!r}")
            expected = len(header)
            for row in reader:
                if not row:
                    continue
                actual = len(row)
                if actual != expected:
                    raise ValueError(
                        f"{path}: wiersz {reader.line_num}: "
                        f"oczekiwano {expected} pól, odczytano {actual}"
                    )
                yield reader.line_num, dict(zip(header, row))
        except csv.Error as error:
            raise ValueError(f"{path}: wiersz {reader.line_num}: błąd składni CSV: {error}") from error


def read_csv(path, measurement_fields=()):
    return [row for _, row in read_csv_records(path, measurement_fields)]


def exact_nonnegative(raw, field):
    try:
        value = Decimal(raw)
    except InvalidOperation as error:
        raise ValueError(f"niepoprawna wartość {field}: {raw!r}") from error
    if not value.is_finite() or value < 0:
        raise ValueError(f"niepoprawna wartość {field}: {raw!r}")
    # Keep CSV values exact through time gaps, even-sample medians and memory deltas.
    return Fraction(value)


def boot_times(events):
    if [row["cycle"] for row in events] != ["0", "1", "2", "3"]:
        raise ValueError("oczekiwano bazy Boot i trzech kolejnych powrotów")
    first, *cycles = events
    if any(first[key] for key in LAB_PHASES):
        raise ValueError("wiersz bazy Boot może zawierać tylko boot_ready_s")
    boots = [exact_nonnegative(first["boot_ready_s"], "czasu")]
    for row in cycles:
        enter, lab_ready, leave, boot = (
            exact_nonnegative(row[key], "czasu") for key in (*LAB_PHASES, "boot_ready_s")
        )
        if not boots[-1] + WINDOW_END_S < enter < lab_ready < leave < boot:
            raise ValueError(f"niepełne okno Boot lub błędna kolejność faz cyklu {row['cycle']}")
        boots.append(boot)
    return boots


def boot_median(samples, boot, key, process_csv, diagnostics):
    start, end = boot + WINDOW_START_S, boot + WINDOW_END_S
    times = [start]
    values = []
    for time, line, row in samples:
        if not start <= time <= end:
            continue
        times.append(time)
        raw = row[key]
        value = None
        if raw:
            try:
                value = exact_nonnegative(raw, "licznika")
            except ValueError:
                diagnostics.append(
                    f"{process_csv}: wiersz {line}: kolumna {key!r}: "
                    f"niepoprawna wartość licznika {raw!r}"
                )
        values.append(value)
    if len(values) < MIN_SAMPLES or None in values:
        return None
    times.append(end)
    if any(right - left > MAX_GAP_S for left, right in zip(times, times[1:])):
        return None
    return median(values)


def classify(levels):
    if None in levels:
        return "INCOMPLETE"
    initial, first, second, third = levels
    if second - first >= THRESHOLD_MIB and third - second >= THRESHOLD_MIB:
        return "PERSISTENT_GROWTH"
    if max(first, second, third) - min(first, second, third) >= THRESHOLD_MIB:
        return "INCONCLUSIVE"
    if first - initial >= THRESHOLD_MIB:
        return "WARMUP_PLATEAU"
    return "STABLE"


def analyze(process_csv, events_csv, *, diagnostics=None):
    boots = boot_times(read_csv(events_csv, ("cycle", *LAB_PHASES, "boot_ready_s")))
    records = list(read_csv_records(process_csv, ("t_s", *METRICS)))
    samples = [
        (exact_nonnegative(row["t_s"], "czasu"), line, row) for line, row in records
    ]
    if any(right[0] <= left[0] for left, right in zip(samples, samples[1:])):
        raise ValueError("czas próbek procesu musi ściśle rosnąć")
    if diagnostics is None:
        diagnostics = []
    return {
        key: [boot_median(samples, boot, key, process_csv, diagnostics) for boot in boots]
        for key in METRICS
    }


def main() -> int:
    parser = argparse.ArgumentParser(
        description=__doc__,
        epilog="Kod 0: komplet danych obu liczników. Kod 2: niepełne lub błędne dane.",
    )
    parser.add_argument("process_csv", type=Path)
    parser.add_argument("events_csv", type=Path)
    args = parser.parse_args()
    diagnostics = []
    try:
        levels_by_metric = analyze(args.process_csv, args.events_csv, diagnostics=diagnostics)
    except (OSError, KeyError, TypeError, ValueError) as error:
        parser.exit(2, f"{error}\n")
    for diagnostic in diagnostics:
        print(diagnostic, file=sys.stderr)
    print(f"Limit WORKING_VALUE: {THRESHOLD_MIB} MiB")
    print("Licznik | Boot 0 | Boot 1 | Boot 2 | Boot 3 | Zmiana 0-1 | Zmiana 1-2 | Zmiana 2-3 | Wzorzec")
    exit_code = 0
    for key, levels in levels_by_metric.items():
        deltas = [
            right - left if left is not None and right is not None else None
            for left, right in zip(levels, levels[1:])
        ]
        values = ["-" if value is None else f"{value:g}" for value in levels + deltas]
        pattern = classify(levels)
        print(" | ".join([key, *values, pattern]))
        if pattern == "INCOMPLETE":
            exit_code = 2
    return exit_code


if __name__ == "__main__":
    raise SystemExit(main())
