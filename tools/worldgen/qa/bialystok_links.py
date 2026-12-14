"""Offline directed seam probes. Run from repo root with -m tools.worldgen.qa.bialystok_links."""
import csv
import json
from collections import defaultdict
from functools import cache
from pathlib import Path

from tools.worldgen.navgraph import build_route_graph as nav

DATA = Path(__file__).resolve().parents[3] / "Data"
OUT = DATA / "Streaming/route_links.bialystok-hgv.test.csv"
BLOCK = nav.F_NO_TRUCK | nav.F_RESTRICTED | nav.F_HGV_DESTINATION | nav.F_HGV_TIMED
PRIVATE = 222579337


def public(edge, raw):
    # No assumed vehicle dimensions, delivery permits or time windows.
    if not edge["class"] or not edge["length"] or edge["osm_way"] in (None, PRIVATE):
        return False
    if edge["flags"] & BLOCK:
        return False
    for key in raw["attrs"]:
        if "conditional" in key or key.startswith(("maxweight", "maxheight", "maxwidth",
                                                   "maxaxleload", "maxlength")):
            return False
        if key.split(":")[0] in ("access", "hgv", "motor_vehicle", "vehicle", "motorcar"):
            if nav.attr(raw, key) not in ("yes", "designated", "public"):
                return False
    return nav.attr(raw, "oneway", "no") in ("yes", "1", "true", "-1", "no", "0", "false")


def allowed(rules, before, via, after):
    only = set()
    for src, node, dst, kind in rules:
        if (src, node) != (before, via):
            continue
        if kind:
            only.add(dst)
        elif dst == after:
            return False
    return before != after and (not only or after in only)


@cache
def probes(tile):
    graph = nav.load_graph(tile)
    path = DATA / "Regions" / tile / "turn_restrictions.json"
    rules = json.loads(path.read_text(encoding="utf8"))["restrictions"]
    table = nav.build(graph, (0, 0), rules, closed_edges=nav.load_closed_edges(tile, graph))
    # A short probe cannot resolve via-way history or an unmapped relation.
    uncertain = set()
    for rule in rules:
        if not rule.get("hgv_exempt") and (
            rule["id"] in table["unmapped_restrictions"] or rule.get("via_is_way")
            or rule.get("via_ways") or rule.get("restriction_conditional")
        ):
            uncertain.update(nav._relation_ways(rule))
    raw = {e["id"]: e for e in graph["edges"]}
    nodes = table["nodes"]
    edges = table["edges"]
    incoming, outgoing = defaultdict(list), defaultdict(list)
    for i, e in enumerate(edges):
        if e["osm_way"] in uncertain or not public(e, raw[e["id"]]):
            continue
        a, b = e["from"], e["to"]
        outgoing[a].append((i, b))
        incoming[b].append((i, a))
        if not e["flags"] & nav.F_ONEWAY:
            outgoing[b].append((i, a))
            incoming[a].append((i, b))

    result = defaultdict(list)
    for end, (x, y, flags) in enumerate(nodes):
        if not flags & 1:
            continue
        for exit_tile, adjacent, further in ((True, incoming, incoming), (False, outgoing, outgoing)):
            for i, mid in adjacent[end]:
                if nodes[mid][2] & 1:
                    continue
                for j, far in further[mid]:
                    if nodes[far][2] & 1 or mid == far:
                        continue
                    first, last = (j, i) if exit_tile else (i, j)
                    if not allowed(table["restrictions"], first, mid, last):
                        continue
                    a, b = edges[first], edges[last]
                    key = (exit_tile, edges[i]["osm_way"], x, y)
                    score = (edges[i]["class"], min(a["class"], b["class"]),
                             a["osm_way"] == b["osm_way"], a["length"] + b["length"])
                    result[key].append((score, a["id"], b["id"], *nodes[far][:2]))
    return graph["bbox"], {k: max(v) for k, v in result.items()}


def link(src, dst, side, stage):
    box, exits = probes(src)
    other, entries = probes(dst)
    choices = []
    for (outward, way, x, y), left in exits.items():
        right = entries.get((False, way, x, y))
        idx = "WSEN".index(side)
        if outward and right and (x, y)[idx % 2] == box[idx] == other[(idx + 2) % 4]:
            choices.append((min(left[0], right[0]), left, right, way, x, y))
    base = (stage, src, side, dst)
    if not choices:
        return base + ("HOLD",) + ("",) * 11
    _, left, right, way, x, y = max(choices)
    return base + ("UNVERIFIED", way, x, y, *left[1:], *right[1:])


def rows():
    plan = json.loads((DATA / "build_regions.bialystok-full.json").read_text(encoding="utf8"))
    active = set(plan["regions"])
    with (DATA / "Streaming/route_links.bialystok-candidates.csv").open(encoding="utf8") as f:
        pairs = list(csv.DictReader(f))
    for stage in (1, 2):
        for pair in pairs:
            a, b, side = pair["tile"], pair["neighbor"], pair["side"]
            if stage != (1 if {a, b} & active else 2):
                continue
            reverse = dict(N="S", S="N", E="W", W="E")[side]
            if b in active:
                a, b, side, reverse = b, a, reverse, side
            yield link(a, b, side, stage)
            yield link(b, a, reverse, stage)


def export(path):
    with path.open("w", encoding="utf8", newline="") as f:
        writer = csv.writer(f, lineterminator="\n")
        writer.writerow("stage src side dst status osm_way seam_x seam_y approach exit start_x start_y entry departure end_x end_y".split())
        writer.writerows(rows())


if __name__ == "__main__":
    export(OUT)
