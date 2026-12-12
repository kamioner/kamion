"""Audyt metryk arkuszy przed wave_inputs.py. Czyta plan i manifesty bez zapisu."""
import argparse
import csv
import json
import sys
from collections import defaultdict
from pathlib import Path

FIELDS = ("license", "attribution", "provider", "product")


def rows(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def audit(root, plan, tiles=()):
    sheets = rows(plan / "arkusze.csv")
    regions = {s["region"] for s in sheets}
    if (plan / "queue.csv").exists():
        regions = {entry["tile"] for entry in rows(plan / "queue.csv")}
    if (plan / "odswiezane.csv").exists():
        regions.update(entry["tile"] for entry in rows(plan / "odswiezane.csv"))
    if tiles:
        regions.intersection_update(tiles)

    pins = defaultdict(list)
    for pin in rows(plan / "cache.csv"):
        pins[pin["godlo"]].append(pin["manifest"])

    groups = defaultdict(dict)
    sources = {}
    for sheet in sheets:
        tile, product = sheet["region"], sheet["produkt"]
        if tile not in regions or product not in ("NMT", "ORTO"):
            continue
        code = sheet["godło_1_5000"]
        prefix = f"gugik-{product.lower()}-"
        matches = [name for name in pins[code] if name.startswith(prefix)]
        if len(matches) != 1 or sheet["status"] != "LOKALNIE":
            raise ValueError(f"Brak jednoznacznego odbioru: {tile} {product} {code}")
        name = matches[0]
        if name not in sources:
            path = root / "Data/SourceManifests" / f"{name}.json"
            source = json.loads(path.read_text(encoding="utf-8-sig"))
            if not isinstance(source, dict):
                raise ValueError(f"Niepoprawny manifest: {name}")
            sources[name] = {field: source.get(field) for field in FIELDS}
        # Klucz pochodzi z planu, bo pole product samo może być błędne.
        index = f"wave-offline-{product.lower()}-{tile}"
        groups[index][(name, code)] = sources[name]

    if not groups:
        raise ValueError("Brak arkuszy do audytu")
    errors = []
    for index, group in sorted(groups.items()):
        for field in FIELDS:
            values = [metadata[field] for metadata in group.values()]
            missing = any(not isinstance(v, str) or not v.strip() for v in values)
            if missing or len(set(values)) > 1:
                reason = "brak wartości" if missing else "konflikt"
                details = ", ".join(
                    f"{name} ({code})={metadata[field]!r}"
                    for (name, code), metadata in sorted(group.items())
                )
                errors.append(f"{index} {field} ({reason}): {details}")
    return errors


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("plan", type=Path)
    parser.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[3])
    parser.add_argument("--tiles", nargs="+", default=[])
    args = parser.parse_args(argv)
    try:
        errors = audit(args.root, args.plan, args.tiles)
    except (OSError, ValueError, KeyError) as exc:
        parser.error(str(exc))
    for error in errors:
        print(error, file=sys.stderr)
    return int(bool(errors))


if __name__ == "__main__":
    sys.exit(main())
