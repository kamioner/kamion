"""Odbiór po eksporcie: sprawdź każde kierunkowe przejście planu."""
import csv
import json
from pathlib import Path

from tools.worldgen.streaming.tile_graph import OUT, PORTAL_TOL_M


def main():
    data = json.loads(OUT.with_name("route_links.json").read_text(encoding="utf-8"))
    root = Path(__file__).resolve().parents[2]
    with (root / "Data/Plans/d67-etap1/szwy.csv").open(encoding="utf-8") as stream:
        rows = list(csv.DictReader(stream))
    for name in dict.fromkeys(row["korytarz"] for row in rows):
        expected = [(r["z"], r["do"]) for r in rows if r["korytarz"] == name]
        for corridor in data["corridors"]:
            joins = [(j["from"], j["to"]) if len(j["side"]) == 1 and j["gapM"] <= PORTAL_TOL_M
                     else None for j in corridor["joins"]]
            if any(joins[i:i + len(expected)] == expected for i in range(len(joins))):
                break
        else:
            raise SystemExit(f"{name}: brak ciągłego przejazdu według szwy.csv. Sprawdź route_links.yaml.")


if __name__ == "__main__":
    main()
