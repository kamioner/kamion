"""Sprawdza ślad odbioru B-223 i oblicza czasy z zapisanych zdarzeń."""

import argparse
import csv
import json
import sys
from pathlib import Path

HEADER = ("run_id", "start_kind", "event", "t_ms")
START_KINDS = ("cold", "restart")
EVENTS = ("shortcut_start", "process_start", "menu_ready", "driving_lab_selected", "driving_ready")


def analyze(path: Path) -> list[dict]:
    runs = {}
    with path.open(encoding="utf-8-sig", newline="") as stream:
        rows = csv.reader(stream, strict=True)
        if next(rows, []) != list(HEADER):
            raise ValueError(f"Oczekiwano nagłówka {','.join(HEADER)}")

        for line, row in enumerate(rows, start=2):
            if len(row) != len(HEADER):
                raise ValueError(f"Wiersz {line}: oczekiwano czterech pól")
            run_id, start_kind, event, raw_ms = row
            if not run_id.strip() or start_kind not in START_KINDS or event not in EVENTS:
                raise ValueError(f"Wiersz {line}: niepoprawne run_id, start_kind lub event")
            if not raw_ms.isascii() or not raw_ms.isdecimal():
                raise ValueError(f"Wiersz {line}: t_ms musi być nieujemną liczbą całkowitą")
            t_ms = int(raw_ms)
            if event == "shortcut_start" and t_ms != 0:
                raise ValueError(f"Wiersz {line}: shortcut_start musi mieć t_ms=0")

            expected_kind, timestamps = runs.setdefault(run_id, (start_kind, {}))
            if expected_kind != start_kind:
                raise ValueError(f"Wiersz {line}: zmiana start_kind w {run_id}")
            if timestamps:
                previous = next(reversed(timestamps))
                if EVENTS.index(event) <= EVENTS.index(previous) or t_ms < timestamps[previous]:
                    raise ValueError(f"Wiersz {line}: powtórzenie zdarzenia lub zła kolejność w {run_id}")
            timestamps[event] = t_ms

    if not runs:
        raise ValueError("Brak prób")

    return [summarize(run_id, kind, timestamps) for run_id, (kind, timestamps) in runs.items()]


def summarize(run_id: str, kind: str, timestamps: dict[str, int]) -> dict:
    def elapsed(start: str, end: str) -> int | None:
        if start in timestamps and end in timestamps:
            return timestamps[end] - timestamps[start]
        return None

    missing = [event for event in EVENTS if event not in timestamps]
    return {
        "run_id": run_id,
        "start_kind": kind,
        "status": "INCOMPLETE" if missing else "COMPLETE",
        "missing": missing,
        "shortcut_to_process_ms": elapsed("shortcut_start", "process_start"),
        "shortcut_to_menu_ms": elapsed("shortcut_start", "menu_ready"),
        "selection_to_driving_ms": elapsed("driving_lab_selected", "driving_ready"),
    }


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("trace", type=Path)
    parser.add_argument(
        "--require-cold-and-restart",
        action="store_true",
        help="Sprawdź, czy zestaw zawiera co najmniej jedną kompletną próbę cold i restart.",
    )
    args = parser.parse_args()
    try:
        results = analyze(args.trace)
    except (OSError, ValueError, csv.Error) as error:
        print(f"INVALID: {error}", file=sys.stderr)
        return 2
    print(json.dumps(results, indent=2))
    if args.require_cold_and_restart:
        complete_kinds = {result["start_kind"] for result in results if result["status"] == "COMPLETE"}
        missing_kinds = [kind for kind in START_KINDS if kind not in complete_kinds]
        if missing_kinds:
            print(f"INCOMPLETE: brak kompletnej próby dla: {', '.join(missing_kinds)}", file=sys.stderr)
            return 2
        return 0
    return 2 if any(result["missing"] for result in results) else 0


if __name__ == "__main__":
    sys.exit(main())
