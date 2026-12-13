"""Offline balance of M53 frames. Optional decisions CSV uses id;status."""

import argparse
import csv
import json
import re
from pathlib import Path

DEFAULT = Path(__file__).resolve().parents[2] / "research/mistral/p3-buildings-2/manifest.csv"
TARGET = 30  # BACKLOG-S21, B-126
ACCEPTED = {"OK", "OK-POŚREDNIE"}
# docs/reports/REVIEW-2026-11-13-s19-mistral-m51-m53-m50v2.md §4.4
ERRATA = {"M53-010": "ODRZUCONY", "M53-035": "ODRZUCONY/UNVERIFIED"}


def read_rows(path, required):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        reader = csv.DictReader(stream, delimiter=";")
        missing = required.difference(reader.fieldnames or [])
        if missing:
            raise ValueError(f"{path}: missing columns {sorted(missing)}")
        return reader.fieldnames, list(reader)


def balance(manifest=DEFAULT, decisions=None):
    columns, rows = read_rows(manifest, {"id", "zdjęcie_id"})
    external = {}
    if decisions is not None:
        if "status" in columns:
            raise ValueError("Manifest already contains status")
        _, entries = read_rows(decisions, {"id", "status"})
        for entry in entries:
            key = (entry["id"] or "").strip()
            status = (entry["status"] or "").strip()
            if external.setdefault(key, status) != status:
                raise ValueError(f"Conflicting decisions for {key}")

    accepted = {}
    excluded = {}
    for row in rows:
        key = (row["id"] or "").strip()
        frame = (row["zdjęcie_id"] or "").strip()
        if not re.fullmatch(r"M53-[0-9]+", key):
            continue
        if key in ERRATA:
            excluded[key] = ERRATA[key]
            continue
        status = (row.get("status", external.get(key)) or "").strip()
        if status in ACCEPTED and frame:
            if accepted.setdefault(key, frame) != frame:
                raise ValueError(f"Conflicting frames for {key}")

    frames = {}
    for key, frame in accepted.items():
        frames.setdefault(frame, []).append(key)
    return {
        "rows": len(rows),
        "errata_excluded": excluded,
        "accepted_ids": len(accepted),
        "shared_frames": [ids for ids in frames.values() if len(ids) > 1],
        "unique_frames": len(frames),
        "target": TARGET,
        "missing": max(0, TARGET - len(frames)),
        "reached": len(frames) >= TARGET,
    }


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("manifest", nargs="?", type=Path, default=DEFAULT)
    parser.add_argument("--decisions", type=Path)
    args = parser.parse_args()
    print(json.dumps(balance(args.manifest, args.decisions), indent=2))
