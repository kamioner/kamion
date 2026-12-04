#!/usr/bin/env python3
"""Sprawdza zakres i sceny Windows #12. Nie uruchamia Unity."""
from __future__ import annotations

import argparse
import csv
import importlib
import json
import sys
from pathlib import Path

cbs = importlib.import_module("check-build-scenes")
ROOT = Path(__file__).resolve().parents[1]
# Required by BUILD-12 even if the build's EditorBuildSettings omitted them.
STARTUP_SCENES = (
    "Assets/_Project/Core/Scenes/Boot.unity",
    "Assets/_Project/World/Scenes/DrivingLab.unity",
)


def tiles(path: str) -> list[str]:
    with (ROOT / path).open(encoding="utf-8-sig", newline="") as stream:
        return [row["tile"] for row in csv.DictReader(stream)]


def region_file(stage: int) -> str:
    return f"Data/build_regions.d67-etap{stage}.json"


def tokens(stage: int) -> list[str]:
    data = json.loads((ROOT / region_file(stage)).read_text(encoding="utf-8-sig"))
    return data["regions"]


def scope(stage: int) -> dict:
    expected = tiles("artifacts/regen-wave-18-s25/queue-full.csv")
    for number in range(1, stage + 1):
        expected += tiles(f"Data/Plans/d67-etap{number}/queue.csv")
    if len(set(expected)) != len(expected):
        raise ValueError("Powtarzający się kafel w inwentarzu #12.")
    # Unity łączy -Regions przed -RegionsFile. W etapie 2 taki układ
    # zachowuje kolejność bazową, etap 1, etap 2.
    prefix = tokens(1) if stage == 2 else []
    spec = ",".join(prefix + tokens(stage))
    cat = cbs.pw.REGION_CATALOG
    catalog = json.loads(cat.read_text(encoding="utf-8-sig"))
    errors = []
    actual = cbs.pw.resolve_regions(catalog, spec, errors)
    if set(expected) != set(actual):
        errors.append(f"Brak w zakresie: {', '.join(sorted(set(expected) - set(actual))) or '—'}")
        errors.append(f"Poza zakresem: {', '.join(sorted(set(actual) - set(expected))) or '—'}")
    return {"stage": stage, "regionsFile": region_file(stage), "regionsArgument": ",".join(prefix),
            "expectedCount": len(expected), "regionIds": actual, "spec": spec, "errors": errors}


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--stage", type=int, choices=(1, 2), default=1)
    parser.add_argument("--mode", choices=("scope", "reimport", "scenes"), default="scope")
    parser.add_argument("--log", type=Path, help="Log playera z build-windows.ps1 (tryb scenes)")
    args = parser.parse_args()
    if args.log and args.mode != "scenes":
        parser.error("--log wymaga --mode scenes")
    try:
        plan = scope(args.stage)
        if not plan["errors"] and args.mode == "reimport":
            for tile in plan["regionIds"]:
                for path in (f"Data/Regions/{tile}/route_start.json",
                             f"Data/raw/derived/{tile}/world/chunk_0_0.glb"):
                    if not (ROOT / path).is_file():
                        plan["errors"].append(f"Brak wejścia importu: {path}")
        if not plan["errors"] and args.mode == "scenes":
            log = args.log.read_text(encoding="utf-8-sig", errors="replace") if args.log else None
            result = cbs.check(plan["spec"], ROOT / "game", cbs.pw.REGION_CATALOG, ROOT / "Data/Regions",
                               require_tiles=True, require_high=True, log_text=log, required_log_scenes=STARTUP_SCENES)
            plan["counts"] = result["counts"]
            plan["errors"].extend(result["failures"])
            if log is not None:
                plan["log"] = result["log"]
                expected = set(plan["regionIds"])
                for key in ("regionsInLog", "tileRegionsInLog"):
                    if expected != set(result["log"][key]):
                        plan["errors"].append(f"{key}: lista regionów w buildzie różni się od planu #12.")
        if plan["errors"]:
            print("\n".join(plan["errors"]), file=sys.stderr)
            return 1
        print(json.dumps(plan, ensure_ascii=True, indent=2))
        return 0
    except (OSError, ValueError, KeyError) as exc:
        print(exc, file=sys.stderr)
        return 2


if __name__ == "__main__":
    sys.exit(main())
