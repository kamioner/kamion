"""Rejestracja etapu po eksporcie tras. Etykiety pochodzą z definicji regionów."""
import csv
import json
from pathlib import Path

import yaml


def main():
    root = Path(__file__).resolve().parents[2]
    path = root / "game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json"
    catalog = json.loads(path.read_text(encoding="utf-8"))
    known = {entry["id"] for entry in catalog["regions"]}
    with (root / "Data/Plans/d67-etap2/queue.csv").open(encoding="utf-8") as queue:
        for row in csv.DictReader(queue):
            region = row["tile"]
            folder = root / "Data/Regions" / region
            if not (folder / "route_start.json").is_file():
                raise ValueError(f"Brak trasy {region}")
            if region not in known:
                definition = yaml.safe_load((folder / "region.yaml").read_text(encoding="utf-8"))
                catalog["regions"].append(dict(id=region, label=definition["title"], group=row["chain"]))
    data = json.dumps(catalog, ensure_ascii=False, indent=2) + "\n"
    tmp = path.with_suffix(".tmp")
    tmp.write_text(data, encoding="utf-8", newline="\n")
    tmp.replace(path)


if __name__ == "__main__":
    main()

