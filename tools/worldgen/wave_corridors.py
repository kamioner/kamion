"""Check planned lane joins and the drive through each intermediate tile."""
import argparse
import json
import math
from collections import defaultdict
from pathlib import Path

from .streaming import route_links as links
from .streaming import tile_graph as tg
from .wave_inputs import rows

# The CSV locates the road axis. Lane endpoints may be offset, especially at an oblique seam.
AXIS_TOL_M = 8.0  # WORKING_VALUE, confirm with both planned lanes in High.
OPPOSITE = {"N": "S", "S": "N", "E": "W", "W": "E"}


def matches(joins, plan, tiles, endpoints):
    if not plan:
        return False
    last_entry = None
    visits = defaultdict(set)
    for join, (a, b, points) in zip(joins, plan, strict=True):
        side, _ = tg.side_of(tiles[a], tiles[b])
        if (join["from"], join["to"], join["side"]) != (a, b, side) or side not in OPPOSITE:
            return False
        if not 0 <= join["gapM"] <= tg.PORTAL_TOL_M:
            return False
        if last_entry is not None and last_entry != join["exit"]:
            return False
        if join["exit"] in visits[a]:
            return False
        visits[a].add(join["exit"])
        p = endpoints[a][1].get(join["exit"])
        q = endpoints[b][0].get(join["entry"])
        if p is None or q is None or math.dist(p, q) > tg.PORTAL_TOL_M:
            return False
        if not tg.on_seam(p, tiles[a], side) or not tg.on_seam(q, tiles[b], OPPOSITE[side]):
            return False
        if not any(max(math.dist(p, point), math.dist(q, point)) <= AXIS_TOL_M for point in points):
            return False
        last_entry = join["entry"]
    return last_entry not in visits[b]


def audit(stage, data, tiles=None, regions=links.REGIONS):
    plan = regions.parent / f"Plans/d67-etap{stage}/szwy.csv"
    groups = defaultdict(list)
    for row in rows(plan):
        direction = row.get("kierunek", "")
        points = [tuple(map(float, s.split())) for s in row["przecięcia_EPSG2180"].split("/")]
        if direction:
            point = tuple(map(float, row["punkt_kierunku_EPSG2180"].split()))
            if direction not in ("tam", "powrot") or point not in points:
                raise ValueError(f"Etap {stage}: błędny kierunek lub punkt kierunku szwu")
            points = [point]
        groups[row.get("korytarz", str(stage)), direction].append((row["z"], row["do"], points))
    if not groups:
        raise ValueError(f"Etap {stage}: szwy.csv bez przejść")
    for (name, direction), expected in groups.items():
        if direction:
            if (name, "") in groups or any((name, d) not in groups for d in ("tam", "powrot")):
                raise ValueError(f"Etap {stage}, {name}: wymagane dwa jawne kierunki")
    if stage == 1:  # Existing wave 19 acceptance contract.
        for (name, _), expected in groups.items():
            path = [(a, b) for a, b, _ in expected]
            for corridor in data["corridors"]:
                joins = [(j["from"], j["to"]) if len(j["side"]) == 1 and 0 <= j["gapM"] <= tg.PORTAL_TOL_M
                         else None for j in corridor["joins"]]
                if any(joins[i:i + len(path)] == path for i in range(len(joins))):
                    break
            else:
                raise ValueError(f"Etap 1, {name}: brak przejazdu zgodnego z szwy.csv")
        return
    tiles = tiles if tiles is not None else {t["id"]: t for t in tg.load_tiles(regions)}
    for (_, explicit_direction), expected in groups.items():
        reverse = [(b, a, point) for a, b, point in reversed(expected)]
        for direction in ((expected,) if explicit_direction else (expected, reverse)):
            wanted = [(a, b) for a, b, _ in direction]
            for corridor in data["corridors"]:
                if corridor["missing"]:
                    continue
                joins = corridor["joins"]
                pairs = [(j["from"], j["to"]) for j in joins]
                for i in range(len(joins) - len(wanted) + 1):
                    if pairs[i:i + len(wanted)] != wanted:
                        continue
                    dest = corridor.get("destination", "any")
                    endpoints = {rid: tuple(map(dict, links._ends(rid, regions, data["links"], dest)))
                                 for rid in {rid for a, b in wanted for rid in (a, b)}}
                    if matches(joins[i:i + len(wanted)], direction, tiles, endpoints):
                        break
                else:
                    continue
                break
            else:
                raise ValueError(f"Etap {stage}: brak ciągłego przejazdu po punktach szwów "
                                 f"{wanted[0][0]} → {wanted[-1][1]}")


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--stages", nargs="+", type=int, required=True)
    parser.add_argument("--links", type=Path, default=links.OUT)
    a = parser.parse_args(argv)
    data = json.loads(a.links.read_text(encoding="utf-8"))
    for stage in a.stages:
        audit(stage, data)
        print(f"Etap {stage}: korytarze zgodne z planem")


if __name__ == "__main__":
    main()
