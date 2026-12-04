"""Zestawienie A/B z */pc-report.json oraz cykle wyjścia z d3d-ab.log."""

import argparse
import json
import re
from pathlib import Path


DEFAULT_ROOT = Path(r"C:\Users\matma\Documents\Claude\kamion\artifacts\full-build-s23\d3d-ab")
REQUIRED_APIS = ("Direct3D11", "Direct3D12")


def format_cell(value):
    if value is None:
        return "-"
    if isinstance(value, float):
        return f"{value:.2f}"
    return str(value)


def main():
    parser = argparse.ArgumentParser(
        description=__doc__,
        epilog="Kod 0: ważne pomiary obu API. Kod 2: brak ważnego pomiaru dla przynajmniej jednego API.",
    )
    parser.add_argument("root", nargs="?", type=Path, default=DEFAULT_ROOT,
                        help="katalog zestawu A/B zawierający podkatalogi przebiegów")
    root = parser.parse_args().root

    counts = dict.fromkeys(REQUIRED_APIS, 0)
    rows = []
    for report_path in sorted(root.glob("*/pc-report.json")):
        report = json.loads(report_path.read_text(encoding="utf-8"))
        api = (report.get("system") or {}).get("graphicsApi")
        verdict = report["verdict"]
        if verdict != "INVALID" and isinstance(api, str):
            # Unity zapisuje np. "Direct3D 11.0 [level 11.1]" i "Direct3D 12 [level 12.1]".
            match = re.match(r"Direct3D\s*(11|12)(?=$|[\s.])", api.strip(), re.IGNORECASE)
            if match:
                counts[f"Direct3D{match[1]}"] += 1

        metrics = report["metrics"]
        frame = metrics.get("frame_ms") or {}
        over = metrics.get("frames_over") or {}
        process = metrics.get("process") or {}
        rows.append((
            report_path.parent.name, api, verdict, metrics.get("frames_window"),
            frame.get("p50"), frame.get("p95"), frame.get("p99"), frame.get("max"),
            (over.get("100") or {}).get("count"), (process.get("private_mb") or {}).get("peak"),
            (process.get("gpu_dedicated_mb") or {}).get("peak"),
            (metrics.get("cpu_main_ms") or {}).get("p50"),
            (metrics.get("gpu_ms") or {}).get("p50"),
        ))

    print("| run | API (run.json) | werdykt | klatki | p50 | p95 | p99 | max | >100ms | private MB | VRAM MB | CPU p50 | GPU p50 |")
    print("|---|---|---|---|---|---|---|---|---|---|---|---|---|")
    for row in rows:
        print("| " + " | ".join(map(format_cell, row)) + " |")
    log = root / "d3d-ab.log"
    if log.exists():
        print()
        for line in log.read_text(encoding="utf-8-sig").splitlines():
            if "-quit" in line:
                print("- " + line)

    print()
    print("Pokrycie A/B: " + ", ".join(f"{api}={count}" for api, count in counts.items()))
    missing = [api for api, count in counts.items() if count == 0]
    if missing:
        print("Zestaw A/B niekompletny. Brak ważnych pomiarów dla: " + ", ".join(missing))
        return 2
    print("Zestaw A/B kompletny.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
