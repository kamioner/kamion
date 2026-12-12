"""Check planned lane joins and the drive through each intermediate tile."""
import argparse
import json
import math
from collections import defaultdict
from pathlib import Path

import yaml

from .streaming import route_links as links
from .streaming import tile_graph as tg
from .wave_inputs import rows

# The CSV locates the road axis. Lane endpoints may be offset, especially at an oblique seam.
AXIS_TOL_M = 8.0  # WORKING_VALUE, confirm with both planned lanes in High.
OPPOSITE = {"N": "S", "S": "N", "E": "W", "W": "E"}


def matches(joins, plan, tiles, endpoints, *, visits=None):
    def mismatch(index):
        if visits is None:
            return False
        raise ValueError(f"Błędny szew {visits[index]['link']} → {visits[index + 1]['link']}")

    if not plan:
        return False
    if len(joins) != len(plan) and visits is None:
        return False
    last_entry = None
    used = defaultdict(set)
    for i, (a, b, points) in enumerate(plan):
        if i >= len(joins):
            return mismatch(i)
        join = joins[i]
        side, _ = tg.side_of(tiles[a], tiles[b])
        if (join["from"], join["to"], join["side"]) != (a, b, side) or side not in OPPOSITE:
            return mismatch(i)
        if not 0 <= join["gapM"] <= tg.PORTAL_TOL_M:
            return mismatch(i)
        if last_entry is not None and last_entry != join["exit"]:
            return mismatch(i)
        if join["exit"] in used[a]:
            return mismatch(i)
        used[a].add(join["exit"])
        p = endpoints[a][1].get(join["exit"])
        q = endpoints[b][0].get(join["entry"])
        if p is None or q is None or math.dist(p, q) > tg.PORTAL_TOL_M:
            return mismatch(i)
        if visits is not None:
            # The export stores the exit rounded to millimetres.
            if "x" in join or "y" in join:
                if (join.get("x"), join.get("y")) != (round(p[0], 3), round(p[1], 3)):
                    return mismatch(i)
            # One tile can have different directed portals on successive visits.
            for visit, tile, field, prefix, point in (
                (visits[i], a, "exit", "end", p),
                (visits[i + 1], b, "entry", "start", q),
            ):
                axis = (float(visit[prefix + "_x"]), float(visit[prefix + "_y"]))
                if (visit["region"] != tile or join[field] != "link:" + visit["link"]
                        or not math.dist(point, axis) <= AXIS_TOL_M):
                    raise ValueError(f"{visit['link']}: błędny portal {field}")
        if not tg.on_seam(p, tiles[a], side) or not tg.on_seam(q, tiles[b], OPPOSITE[side]):
            return mismatch(i)
        if not any(max(math.dist(p, point), math.dist(q, point)) <= AXIS_TOL_M for point in points):
            return mismatch(i)
        last_entry = join["entry"]
    if len(joins) != len(plan) or last_entry in used[b]:
        return mismatch(i)
    return True


def _audit_etap7(folder, groups, data, tiles, regions):
    visits = rows(folder / "przejazd.csv")
    scheme = yaml.safe_load((folder / "route_links.WORKING_VALUE.yaml").read_text(encoding="utf-8"))
    for (_, direction), seams in groups.items():
        leg = [v for v in visits if v["kierunek"] == direction]
        if not direction or len(leg) != len(seams) + 1:
            raise ValueError(f"Etap 7: niezgodna liczba wizyt {direction}")
        spec = next((c for c in scheme["corridors"] if c["id"] == f"w25-s19-{direction}"), None)
        if not spec or len(spec["paths"]) != len(leg) or len(spec["tiles"]) != len(leg):
            raise ValueError(f"Etap 7: niezgodny plan linków {direction}")
        dest = spec["destination"]
        corridor = next((c for c in data["corridors"] if c["id"] == spec["id"]
                         and c["destination"] == dest and not c["missing"]), None)
        if corridor is None:
            raise ValueError(f"Etap 7: brak {leg[0]['region']} → {leg[-1]['region']} ({leg[0]['link']})")
        for i, visit in enumerate(leg):
            if (int(visit["wizyta"]) != i + 1 or spec["paths"][i] != "link:" + visit["link"]
                    or spec["tiles"][i] != visit["region"]
                    or corridor["tiles"][i:i + 1] != [visit["region"]]
                    or ("paths" in corridor and corridor["paths"][i:i + 1] != [spec["paths"][i]])):
                raise ValueError(f"{visit['link']}: błędna kolejność wizyt")
        if len(corridor["tiles"]) != len(leg):
            raise ValueError(f"{leg[-1]['link']}: nadmiarowe wizyty")
        endpoints = {rid: tuple(map(dict, links._ends(rid, regions, data["links"], dest)))
                     for rid in set(spec["tiles"])}
        matches(corridor["joins"], seams, tiles, endpoints, visits=leg)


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
    for name, direction in groups:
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
    if stage == 7:
        return _audit_etap7(plan.parent, groups, data, tiles, regions)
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
