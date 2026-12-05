"""Zestawienie A/B z */pc-report.json, pc-metrics-meta.json i d3d-ab.log."""

import argparse
import json
import re
from pathlib import Path


DEFAULT_ROOT = Path(r"C:\Users\matma\Documents\Claude\kamion\artifacts\full-build-s23\d3d-ab")
REQUIRED_APIS = ("Direct3D11", "Direct3D12")
KNOWN_VERDICTS = ("PASS", "FAIL", "INCOMPLETE", "NO_BUDGET", "INVALID")


def format_cell(value):
    if value is None:
        return "-"
    if isinstance(value, float):
        return f"{value:.2f}"
    return str(value)


def report_object(parent, field, *, optional=False):
    value = parent.get(field)
    if value is None and optional:
        return {}
    if not isinstance(value, dict):
        raise ValueError(f"pole {field!r} musi być obiektem JSON")
    return value


def read_measurement(path):
    report = json.loads(path.read_text(encoding="utf-8"))
    if not isinstance(report, dict):
        raise ValueError("raport musi zawierać obiekt JSON")
    verdict = report.get("verdict")
    if not isinstance(verdict, str) or not verdict.strip():
        raise ValueError("pole 'verdict' jest wymagane jako niepusty tekst")
    if verdict not in KNOWN_VERDICTS:
        raise ValueError(f"pole 'verdict' ma nieznaną wartość {verdict!r}")
    api = report_object(report, "system", optional=True).get("graphicsApi")
    run = report.get("run")
    build_label = run.get("buildLabel") if isinstance(run, dict) else None
    build_label = (build_label.strip() or None) if isinstance(build_label, str) else None
    display = report.get("display")
    target_fps = display.get("targetFrameRate") if isinstance(display, dict) else None
    if type(target_fps) is not int or (target_fps != -1 and target_fps <= 0):
        target_fps = None
    metrics = report_object(report, "metrics")
    frame = report_object(metrics, "frame_ms", optional=True)
    over = report_object(metrics, "frames_over", optional=True)
    process = report_object(metrics, "process", optional=True)
    return (
        api, verdict, build_label, target_fps, metrics.get("frames_window"),
        frame.get("p50"), frame.get("p95"), frame.get("p99"), frame.get("max"),
        report_object(over, "100", optional=True).get("count"),
        report_object(process, "private_mb", optional=True).get("peak"),
        report_object(process, "gpu_dedicated_mb", optional=True).get("peak"),
        report_object(metrics, "cpu_main_ms", optional=True).get("p50"),
        report_object(metrics, "gpu_ms", optional=True).get("p50"),
    )


def read_content_hash(path):
    try:
        meta = json.loads(path.read_text(encoding="utf-8-sig"))
    except FileNotFoundError:
        return None
    if not isinstance(meta, dict):
        raise ValueError("metadane muszą zawierać obiekt JSON")
    if "contentHash" not in meta:
        return None
    content_hash = meta["contentHash"]
    # ADR 0276: pierwsze 12 znaków SHA-256 manifestu Kamion_Data.
    if not isinstance(content_hash, str) or not re.fullmatch(r"[0-9a-f]{12}", content_hash):
        raise ValueError("pole 'contentHash' musi zawierać 12 małych znaków szesnastkowych")
    return content_hash


def format_coverage(counts):
    return ", ".join(f"{api}={counts.get(api, 0)}" for api in REQUIRED_APIS)


def report_mode_coverage(mode_counts):
    unknown = mode_counts.get(None)
    incomplete = False
    for fps in sorted(fps for fps in mode_counts if fps is not None):
        counts = mode_counts[fps]
        missing = [api for api in REQUIRED_APIS if api not in counts]
        status = "brak " + ", ".join(missing) if missing else "komplet"
        print(f"Pokrycie trybu {fps} FPS: {format_coverage(counts)}. {status}.")
        incomplete = incomplete or bool(missing)
    if unknown:
        print(f"Zgodność trybu A/B: UNVERIFIED. Bez potwierdzonego celu FPS: {format_coverage(unknown)}.")
    return incomplete


def main():
    parser = argparse.ArgumentParser(
        description=__doc__,
        epilog="Kod 0: pokrycie obu API, komplet znanych trybów FPS oraz zgodne znane etykiety i skróty danych. "
               "Brak celu FPS, etykiety lub skrótu: UNVERIFIED. Kod 2: brak wymaganego pomiaru, "
               "różne etykiety lub skróty albo błędne metadane skrótu.",
    )
    parser.add_argument("root", nargs="?", type=Path, default=DEFAULT_ROOT,
                        help="katalog zestawu A/B zawierający podkatalogi przebiegów")
    root = parser.parse_args().root

    counts = dict.fromkeys(REQUIRED_APIS, 0)
    mode_counts = {}
    rows = []
    report_errors = 0
    build_labels = set()
    unlabeled_count = 0
    content_runs = {}
    unknown_content_count = 0
    content_errors = []
    for report_path in sorted(root.glob("*/pc-report.json")):
        run = report_path.parent.name
        try:
            api, verdict, build_label, target_fps, *metrics = read_measurement(report_path)
        except (OSError, ValueError, RecursionError) as error:
            detail = f"BŁĄD: {report_path} ({type(error).__name__}: {error})"
            detail = " ".join(detail.splitlines()).replace("|", "&#124;")
            rows.append((run, None, detail) + (None,) * 12)
            report_errors += 1
            continue

        label_cell = (
            " ".join(build_label.splitlines()).replace("|", "&#124;") if build_label else "UNVERIFIED"
        )
        fps_cell = "UNVERIFIED" if target_fps is None else target_fps
        rows.append((run, api, verdict, *metrics, fps_cell, label_cell))
        if verdict != "INVALID" and isinstance(api, str):
            # Unity zapisuje np. "Direct3D 11.0 [level 11.1]" i "Direct3D 12 [level 12.1]".
            match = re.match(r"Direct3D\s*(11|12)(?=$|[\s.])", api.strip(), re.IGNORECASE)
            if match:
                api_key = f"Direct3D{match[1]}"
                counts[api_key] += 1
                mode = mode_counts.setdefault(target_fps, {})
                mode[api_key] = mode.get(api_key, 0) + 1
                if build_label is None:
                    unlabeled_count += 1
                else:
                    build_labels.add(build_label)
                meta_path = report_path.with_name("pc-metrics-meta.json")
                try:
                    content_hash = read_content_hash(meta_path)
                except (OSError, ValueError, RecursionError) as error:
                    content_errors.append(f"BŁĄD: {meta_path} ({type(error).__name__}: {error})")
                    content_hash = None
                if content_hash is None:
                    unknown_content_count += 1
                else:
                    content_runs.setdefault(content_hash, []).append(run)

    print("| run | API (run.json) | werdykt | klatki | p50 | p95 | p99 | max | >100ms | private MB | VRAM MB | CPU p50 | GPU p50 | cel FPS | buildLabel |")
    print("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|")
    for row in rows:
        print("| " + " | ".join(map(format_cell, row)) + " |")
    log = root / "d3d-ab.log"
    if log.exists():
        print()
        for line in log.read_text(encoding="utf-8-sig").splitlines():
            if "-quit" in line:
                print("- " + line)

    print()
    if report_errors:
        print(f"Ostrzeżenie: liczba błędnych raportów pc-report.json pominiętych w pokryciu A/B: {report_errors}.")
    print("Pokrycie A/B: " + format_coverage(counts))
    incomplete_modes = report_mode_coverage(mode_counts)
    missing = [api for api, count in counts.items() if count == 0]
    mixed = len(build_labels) > 1
    if mixed:
        print("Zgodność etykiet A/B: NIEZGODNE. Ważne pomiary mają różne etykiety buildu.")
    elif unlabeled_count:
        print(f"Zgodność etykiet A/B: UNVERIFIED. Ważne pomiary bez etykiety buildu: {unlabeled_count}.")
    elif not missing:
        print("Zgodność etykiet A/B: ZGODNE.")
    for error in content_errors:
        print(error)
    mixed_content = len(content_runs) > 1
    if mixed_content:
        print("Zgodność danych A/B: NIEZGODNE. Ważne pomiary mają różne skróty contentHash.")
        for content_hash, runs in sorted(content_runs.items()):
            print(f"- {content_hash}: {', '.join(runs)}")
    elif unknown_content_count:
        print(f"Zgodność danych A/B: UNVERIFIED. Ważne pomiary bez poprawnego skrótu: {unknown_content_count}.")
    elif not missing:
        print(f"Zgodność danych A/B: ZGODNE. contentHash: {next(iter(content_runs))}.")
    if missing:
        print("Zestaw A/B niekompletny. Brak ważnych pomiarów dla: " + ", ".join(missing))
    elif incomplete_modes:
        print("Zestaw A/B niekompletny. Brak ważnych pomiarów w części trybów FPS.")
    if mixed or mixed_content or content_errors or missing or incomplete_modes:
        return 2
    if unlabeled_count or unknown_content_count or None in mode_counts:
        print("Pokrycie obu API kompletne.")
    else:
        print("Zestaw A/B kompletny.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
