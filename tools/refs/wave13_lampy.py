"""Kontrola regresji M59 według REVIEW-2026-11-15-s20-mistral-m59-fix §3."""

import argparse
import csv
import re
from collections.abc import Mapping, Sequence
from pathlib import Path

MANIFEST = Path(__file__).resolve().parents[2] / "research/mistral/p16-truck-lamps/manifest.csv"
COLUMNS = ("wartość", "opis_co_widać")

# Fragmenty wycofanych wartości z 7a902d8a3. 218 i 219 pozostały bez zmian.
ORDER = "od zewnątrz: kierunkowskaz"
SMOOTH = "gładki klosz"
PRISMS = "klosz z pryzmatami"
THREE = ("3-komorowe", ORDER, SMOOTH)
PLATE = ("mały prostokąt", "nad tablicą centralnie")
WITHDRAWN = {
    "P16-201": ("7-komorowy", ORDER, SMOOTH),
    "P16-202": ("7-komorowy", "prawa: pojedynczy klosz", PRISMS),
    "P16-203": ("3-komorowy", "kierunkowskaz (góra)", SMOOTH),
    "P16-204": ("3-komorowe", ORDER, PRISMS),
    "P16-205": ("3-komorowe", SMOOTH),
    "P16-206": ("4-komorowy", ORDER, SMOOTH, "klosz jest gładki"),
    "P16-207": ("po jednym zespole na stronę", SMOOTH),
    **{f"P16-{n}": THREE for n in range(208, 218)},
    **{f"P16-{n}": PLATE for n in range(220, 224)},
}


def normalize(text: str) -> str:
    return " ".join(re.findall(r"\w+", text.casefold()))


def validate(path: Path, withdrawn: Mapping[str, Sequence[str]] = WITHDRAWN) -> list[str]:
    """Zwróć jeden komunikat na pole zawierające wycofaną frazę."""
    issues = []
    with path.open(encoding="utf-8-sig", newline="") as stream:
        rows = csv.DictReader(stream, delimiter=";")
        missing = {"id", "kategoria", *COLUMNS}.difference(rows.fieldnames or ())
        if missing:
            raise ValueError(f"Brak kolumn CSV: {', '.join(sorted(missing))}")
        for row in rows:
            if row["kategoria"].strip().casefold() != "zdjęcie":
                continue
            photo = row["id"].strip()
            for column in COLUMNS:
                if row[column] is None:
                    raise ValueError(f"{photo}: brak pola {column}")
                value = normalize(row[column])
                for claim in withdrawn.get(photo, ()):
                    phrase = normalize(claim)
                    if phrase and re.search(rf"(?<!\bnie )\b{re.escape(phrase)}\b", value):
                        issues.append(f"{photo} / {column}: {claim}")
                        break
    return issues


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("manifest", type=Path, nargs="?", default=MANIFEST)
    args = parser.parse_args()
    try:
        issues = validate(args.manifest)
    except (OSError, ValueError, csv.Error) as exc:
        parser.error(str(exc))
    for issue in issues:
        print(issue)
    print(f"M59 — liczba pól z wycofanymi tezami: {len(issues)}")
    return int(bool(issues))


if __name__ == "__main__":
    raise SystemExit(main())
