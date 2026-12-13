"""Lokalny audyt M52. SHA-256 porównuje bajty, nie ocenia oznakowania."""

import argparse
import csv
import hashlib
import json
import re
from pathlib import Path

MANIFEST = Path(__file__).resolve().parents[2] / "research/mistral/p2-surfaces-2/manifest.csv"
PHOTO = re.compile(r"\bplik\s+(?:files/)?([\w./-]+\.jpe?g)\b", re.I)
MARK = re.compile(r"\b(P-\d+)([a-z]?)((?:/[a-z]\b)*)\b")


def photo_path(row):
    match = PHOTO.search(row["uwagi"])
    if match:
        return match[1]
    # README M52 r2: jar-01…24 odpowiadają kolejnym M52-029…052.
    number = re.fullmatch(r"M52-(\d{3})", row["id"])
    if number and 29 <= int(number[1]) <= 52:
        return f"jaroszowka/jar-{int(number[1]) - 28:02}.jpg"


def markings(row):
    codes = set()
    for base, suffix, variants in MARK.findall(row["element"] + " " + row["uwagi"]):
        codes.add(base + suffix)
        codes.update(base + letter for letter in variants.split("/")[1:])
    return sorted(codes)


def audit(manifest, files):
    groups = {}
    missing = []
    skipped = []
    with manifest.open(encoding="utf-8-sig", newline="") as stream:
        for row in csv.DictReader(stream):
            name = photo_path(row)
            if not name:
                skipped.append(row["id"])
                continue
            entry = {"id": row["id"], "file": name, "markings": markings(row)}
            path = files / name
            if not path.resolve().is_relative_to(files.resolve()):
                raise ValueError(f"{row['id']}: plik poza katalogiem zdjęć")
            if not path.is_file():
                missing.append(entry)
                continue
            digest = hashlib.sha256(path.read_bytes()).hexdigest()
            groups.setdefault(digest, []).append(entry)
    return {"groups": groups, "missing": missing, "skipped": skipped}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("files", type=Path, help="rozpakowany katalog files z paczki M52")
    parser.add_argument("--manifest", type=Path, default=MANIFEST)
    args = parser.parse_args()
    print(json.dumps(audit(args.manifest, args.files), indent=2, ensure_ascii=False))
