"""Sprawdza ślad odbioru B-223 i oblicza czasy z zapisanych zdarzeń."""

import argparse
import csv
import json
import sys
from pathlib import Path

HEADER = ("run_id", "start_kind", "event", "t_ms")
PROCESS_HEADER = ("run_id", "session_id", "pid", "process_start_filetime")
START_KINDS = ("cold", "restart")
EVENTS = ("shortcut_start", "process_start", "menu_ready", "driving_lab_selected", "driving_ready")
FILETIME_TICKS_PER_MS = 10_000


def read_runs(path: Path) -> dict[str, tuple[str, dict[str, int]]]:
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

    return runs


def analyze(path: Path) -> list[dict]:
    return summarize_runs(read_runs(path))


def summarize_runs(runs: dict[str, tuple[str, dict[str, int]]]) -> list[dict]:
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


def read_process_evidence(path: Path, run_ids: set[str]) -> dict[str, tuple[str, int, int]]:
    identities = {}
    with path.open(encoding="utf-8-sig", newline="") as stream:
        rows = csv.reader(stream, strict=True)
        if next(rows, []) != list(PROCESS_HEADER):
            raise ValueError(f"Oczekiwano nagłówka {','.join(PROCESS_HEADER)}")
        for line, row in enumerate(rows, start=2):
            if len(row) != len(PROCESS_HEADER):
                raise ValueError(f"Wiersz {line}: oczekiwano czterech pól")
            run_id, session_id, pid, created = row
            if run_id not in run_ids or run_id in identities:
                raise ValueError(f"Wiersz {line}: nieznany lub powtórzony run_id {run_id!r}")
            if not session_id.strip() or not all(
                field.isascii() and field.isdecimal() and int(field) > 0 for field in (pid, created)
            ):
                raise ValueError(f"Wiersz {line}: niepoprawne session_id, pid lub process_start_filetime")
            identities[run_id] = (session_id.strip(), int(pid), int(created))
    return identities


def acceptance_error(
    runs: dict[str, tuple[str, dict[str, int]]],
    identities: dict[str, tuple[str, int, int]] | None,
) -> str | None:
    complete = {kind: {} for kind in START_KINDS}
    for run_id, (kind, times) in runs.items():
        if len(times) == len(EVENTS):
            complete[kind][run_id] = times

    missing_kinds = [kind for kind in START_KINDS if not complete[kind]]
    if missing_kinds:
        return f"INCOMPLETE: brak kompletnej próby dla: {', '.join(missing_kinds)}"

    cold, restart = (complete[kind] for kind in START_KINDS)
    first_rejection = None
    for cold_id, cold_times in cold.items():
        cold_ready_ms = cold_times["driving_ready"] - cold_times["process_start"]
        # Różnica dwóch czasów z CSV może zawyżać rzeczywisty odstęp o mniej niż 1 ms.
        earliest_ready_ticks = (cold_ready_ms - 1) * FILETIME_TICKS_PER_MS
        for restart_id, restart_times in restart.items():
            if identities is None:
                if cold_times != restart_times:
                    return None
                reason = "identyczne czasy bez odrębnych dowodów"
            elif cold_id not in identities or restart_id not in identities:
                missing_ids = ", ".join(repr(run_id) for run_id in (cold_id, restart_id) if run_id not in identities)
                reason = f"brak dowodu procesu dla run_id: {missing_ids}"
            else:
                cold_process = identities[cold_id]
                restart_process = identities[restart_id]
                cold_session, _, cold_created = cold_process
                restart_session, _, restart_created = restart_process
                if cold_session != restart_session:
                    reason = f"różne sesje Windows ({cold_session!r} i {restart_session!r})"
                elif cold_process == restart_process:
                    reason = "wspólna tożsamość procesu"
                elif restart_created < cold_created:
                    reason = f"restart ma wcześniejszy FILETIME ({restart_created} < {cold_created})"
                elif restart_created == cold_created:
                    reason = f"identyczny FILETIME ({cold_created})"
                else:
                    restart_offset_ticks = restart_created - cold_created
                    restart_process_ms = restart_times["process_start"]
                    restart_shortcut_ticks = restart_offset_ticks - restart_process_ms * FILETIME_TICKS_PER_MS
                    # Drugi odcinek CSV (skrót → proces restartu) może zaniżać czas o mniej niż 1 ms.
                    earliest_shortcut_ticks = earliest_ready_ticks - FILETIME_TICKS_PER_MS
                    if restart_offset_ticks <= earliest_ready_ticks:
                        reason = (
                            f"restart przed cold driving_ready: odstęp FILETIME {restart_offset_ticks} taktów, "
                            f"cold process_start → driving_ready {cold_ready_ms} ms w CSV "
                            f"(wymagany odstęp > {earliest_ready_ticks} taktów przy rozdzielczości 1 ms)"
                        )
                    elif restart_shortcut_ticks <= earliest_shortcut_ticks:
                        reason = (
                            f"restart shortcut_start przed cold driving_ready: odstęp FILETIME "
                            f"{restart_offset_ticks} taktów, cold process_start → driving_ready {cold_ready_ms} ms, "
                            f"restart shortcut_start → process_start {restart_process_ms} ms w CSV "
                            f"(wyliczony skrót {restart_shortcut_ticks} taktów od cold process_start, "
                            f"wymagane > {earliest_shortcut_ticks} taktów przy rozdzielczości 1 ms)"
                        )
                    else:
                        return None
            if first_rejection is None:
                first_rejection = f"cold {cold_id!r}, restart {restart_id!r}: {reason}"

    return (
        "INCOMPLETE: brak niezależnej pary cold/restart. "
        f"Pierwsza odrzucona para ({first_rejection}). "
        f"Kompletne cold: {', '.join(map(repr, cold))}. "
        f"Kompletne restart: {', '.join(map(repr, restart))}."
    )


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("trace", type=Path)
    parser.add_argument(
        "--require-cold-and-restart",
        action="store_true",
        help="Wymagaj niezależnej pary kompletnych prób cold i restart.",
    )
    parser.add_argument(
        "--process-evidence",
        type=Path,
        help=(
            f"CSV z dowodami utworzenia obu procesów wybranej pary ({','.join(PROCESS_HEADER)}). "
            "Wymaga --require-cold-and-restart."
        ),
    )
    args = parser.parse_args()
    if args.process_evidence is not None and not args.require_cold_and_restart:
        parser.error("--process-evidence wymaga --require-cold-and-restart")

    try:
        runs = read_runs(args.trace)
    except (OSError, ValueError, csv.Error) as error:
        print(f"INVALID: {error}", file=sys.stderr)
        return 2
    results = summarize_runs(runs)
    print(json.dumps(results, indent=2))
    if args.require_cold_and_restart:
        try:
            identities = read_process_evidence(args.process_evidence, set(runs)) if args.process_evidence else None
        except (OSError, ValueError, csv.Error) as error:
            print(f"INVALID: {args.process_evidence}: {error}", file=sys.stderr)
            return 2
        error = acceptance_error(runs, identities)
        if error:
            print(error, file=sys.stderr)
            return 2
        return 0
    return 2 if any(result["missing"] for result in results) else 0


if __name__ == "__main__":
    sys.exit(main())
