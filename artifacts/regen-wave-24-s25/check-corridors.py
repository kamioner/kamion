"""Sprawdź pełną sekwencję szwów DW670 w każdym kierunku."""
import csv
import json
from pathlib import Path

from tools.worldgen.streaming.tile_graph import OUT, PORTAL_TOL_M


def main():
    data = json.loads(OUT.with_name("route_links.json").read_text(encoding="utf-8"))
    root = Path(__file__).resolve().parents[2]
    with (root / "Data/Plans/d67-etap6/szwy.csv").open(encoding="utf-8") as stream:
        forward = [(row["z"], row["do"]) for row in csv.DictReader(stream)]
    paths = []
    for corridor in data["corridors"]:
        if not corridor["missing"]:
            paths.append([(j["from"], j["to"]) if len(j["side"]) == 1 and 0 <= j["gapM"] <= PORTAL_TOL_M
                          else None for j in corridor["joins"]])
    for expected in (forward, [(b, a) for a, b in reversed(forward)]):
        if not any(path[i:i + len(expected)] == expected for path in paths for i in range(len(path))):
            raise SystemExit(f"Brak ciągłego korytarza {expected[0][0]} → {expected[-1][1]}.")


if __name__ == "__main__":
    main()
