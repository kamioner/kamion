"""Report local routing and tile boundary nodes from the ingested Dojlidy Górne graph."""
import argparse
from collections import Counter
import json
from pathlib import Path
import sys

import networkx as nx


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("staging", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    root = args.staging.resolve()
    sys.path.insert(0, str(root / "tools/worldgen"))
    from roadgraph import to_digraph

    tile = root / "Data/Regions/bialystok-dojlidy-gorne"
    graph = json.loads((tile / "roads.graph.json").read_text(encoding="utf-8"))
    nodes = {node["id"]: node for node in graph["nodes"]}
    edges = {edge["id"]: edge for edge in graph["edges"]}
    directed = to_digraph(graph)
    limits = ("access", "hgv", "goods", "maxweight", "maxheight", "maxwidth",
              "maxlength", "maxaxleload", "maxweight:hgv", "hgv:conditional",
              "maxgvweightrating:hgv", "motor_vehicle", "vehicle")
    sides = {"N": ("y", 589055), "E": ("x", 783115),
             "S": ("y", 587007), "W": ("x", 781067)}
    targets = {"349660706": "N", "256316807": "S", "208415200": "W", "977514049": "W"}
    seams = {side: [] for side in sides}
    ends = {}
    major = {}
    for edge in edges.values():
        way = str(edge["osm_way"])
        attrs = {key: attr["v"] for key, attr in edge["attrs"].items()}
        if way in targets or attrs.get("name") in {"Dojlidy Górne", "Brzoskwiniowa",
                "Olmoncka", "Adama Mickiewicza", "Białostocka"} or way == "47999634":
            row = major.setdefault(way, {"attrs": attrs, "length_m": 0.0})
            row["length_m"] += edge["length_m"]
        for node_id in (edge["from"], edge["to"]):
            node = nodes[node_id]
            for side, (axis, coordinate) in sides.items():
                if abs(node[axis] - coordinate) > 0.01:
                    continue
                row = {"node": node_id, "way": int(way), "EN": [node["x"], node["y"]],
                       "z_nmt": node["z_terrain"], "class": attrs["highway"],
                       "name": attrs.get("name"), "oneway": attrs["oneway"],
                       "lanes": attrs["lanes"], "edge": edge["id"]}
                seams[side].append(row)
                if targets.get(way) == side:
                    ends[way] = node_id
    paths = {}
    for start_way, start in ends.items():
        for end_way, end in ends.items():
            if start == end or sides[targets[start_way]] == sides[targets[end_way]]:
                continue
            key = f"{start_way}->{end_way}"
            try:
                path = nx.shortest_path(directed, start, end, weight="length")
            except nx.NetworkXNoPath:
                paths[key] = {"status": "NO_PATH"}
                continue
            route = [edges[directed[a][b]["id"]] for a, b in zip(path, path[1:])]
            groups = {}
            for edge in route:
                attrs = {key: attr["v"] for key, attr in edge["attrs"].items()}
                row = groups.setdefault(edge["osm_way"], {
                    "name": attrs.get("name"), "class": attrs["highway"], "surface": attrs["surface"],
                    "limits": {key: attrs[key] for key in limits if key in attrs},
                    "length_m": 0.0})
                row["length_m"] += edge["length_m"]
            paths[key] = {"length_m": round(sum(edge["length_m"] for edge in route), 2),
                          "ways": groups, "nodes": path}
    report = {"nodes": len(nodes), "edges": len(edges),
              "buildings": len(json.loads((tile / "buildings.geojson").read_text(encoding="utf-8"))["features"]),
              "osm_ways_by_class": dict(Counter(edge["attrs"]["highway"]["v"]
                    for edge in {e["osm_way"]: e for e in edges.values()}.values())),
              "seams": seams, "major_ways": major, "paths": paths}
    args.output.write_text(json.dumps(report, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(f'{len(nodes)} węzłów, {len(edges)} krawędzi, {report["buildings"]} budynków')
    for key, route in paths.items():
        print(key, route.get("length_m", route.get("status")), list(route.get("ways", ())))
    for side, crossings in seams.items():
        print(side, len(crossings), [(r["way"], r["name"], r["class"], r["EN"]) for r in crossings])


if __name__ == "__main__":
    main()
