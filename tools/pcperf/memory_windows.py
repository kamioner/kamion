"""B-250. Diagnostyka pamięci w dwóch oknach, bez oceny budżetu ADR 0266."""

import argparse
import json
import math
from pathlib import Path

if __package__:
    from . import pc_metrics as pm
else:
    import pc_metrics as pm


def peak(rows, column, start=None):
    """Przy remisie zachowaj pierwszą próbkę w CSV."""
    best = None
    for row in rows:
        t, value = row["t_s"], row[column]
        if start is not None and (t is None or t < start):
            continue
        if value is not None and value >= 0 and (best is None or value > best["value_mb"]):
            best = {"value_mb": value, "t_s": t if t is not None and t >= 0 else "UNVERIFIED"}
    return best if best is not None else "UNVERIFIED"


def report(run, warmup=None):
    warm = pm.analyze(run, warmup)["warmup_s"]
    if not math.isfinite(warm) or warm < 0:
        raise ValueError("Rozgrzewka musi być skończona i nieujemna")
    result = {
        "warmup_s": warm,
        "after_warmup": "t_s >= warmup_s",
        "clocks": {"process.csv": "czas wrappera", "memory.csv": "czas rejestratora Unity"},
    }
    for source, rows, header in (
        ("process.csv", run.process, pm.PROCESS_HEADER),
        ("memory.csv", run.memory, pm.MEMORY_HEADER),
    ):
        result[source] = {
            key: {"full": peak(rows, key), "after_warmup": peak(rows, key, warm)}
            for key in header if key.endswith("_mb")
        }
    return result


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("directory", type=Path, help="katalog pomiaru pc-metrics")
    parser.add_argument("--warmup", type=float, help="nadpisuje rozgrzewkę z run.json [s]")
    args = parser.parse_args(argv)
    try:
        data = report(pm.load_run(args.directory), args.warmup)
    except (OSError, ValueError, TypeError, AttributeError, OverflowError) as exc:
        parser.error(str(exc))
    print(json.dumps(data, indent=2, allow_nan=False))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
