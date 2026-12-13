"""Indeks metadanych źródeł R46. Nie ocenia zgodności pojazdu."""
import argparse
import csv
import json
import re
from pathlib import Path

MANIFEST = Path(__file__).resolve().parents[2] / "research/mistral/p4-truck-regulations/manifest.csv"
R46 = re.compile(r"\b(?:R\s*46|Regulamin\s+(?:EKG\s+)?ONZ\s+nr\.?\s*46)\b", re.I)
CMS = re.compile(r"\b(?:CMS|(?:kamera|camera)[\s–—-]+monitor)\b", re.I)
CLASS = re.compile(r"\b(?:klas[ay]|kl\.|class)\s*(II|IV)\b", re.I)
UNKNOWN = {"", "-", "—", "?", "n/a", "brak", "nieustalona", "unknown", "unverified"}


def device(element):
    if CMS.search(element):
        return "CMS"
    match = CLASS.search(element)
    return f"MIRROR_{match[1].upper()}" if match else "OTHER"


def build_index(path):
    versions = {}
    unverified = []
    with Path(path).open(encoding="utf-8-sig", newline="") as stream:
        rows = csv.DictReader(stream, delimiter=";")
        for row in rows:
            if not R46.search(row["przepis"]):
                continue
            kind = device(row["element"])
            version = (row.get("wersja_przepisu") or "").strip()
            if version.casefold() in UNKNOWN:
                unverified.append({"id": row["id"], "device": kind, "status": "UNVERIFIED"})
                continue
            versions.setdefault(version, {}).setdefault(kind, []).append(row["id"])
    return {"versions": versions, "unverified": unverified}


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("manifest", type=Path, nargs="?", default=MANIFEST)
    print(json.dumps(build_index(parser.parse_args().manifest), indent=2))
