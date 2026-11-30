import json
from pathlib import Path
from math import dist
import networkx as nx
import yaml

OUT = Path(__file__).parent
RAW = json.loads((OUT / "osm-pomiar.json").read_text(encoding="utf8"))
ASSET = Path("game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming")
TILES = {b["id"]: b for b in json.loads((ASSET / "tile_graph.json").read_text(encoding="utf8"))["tiles"]}
ROUTES = [
    ("S8 W", ("S8", "671"), ["s8-05", "Tykocin"]),
    ("DK65 N", ("65",), ["monki", "Grajewo"]),
    ("DK8 N", ("8",), ["dk8-korycin-01", "Korycin"]),
    ("DK19 S", ("19", "678", "S19"), ["bialystok-mickiewicza", "Zabłudów", "Bielsk Podlaski"]),
    ("DW678", ("678",), ["bialystok-krywlany", "Markowszczyzna", "Łupianka Stara"]),
    ("DW669", ("669", "678"), ["bialystok-porosly", "bialystok-krywlany"]),
    ("DW676", ("676",), ["bialystok-wygoda", "Supraśl"]),
    ("DW670", ("65", "670", "8"), ["Mońki", "Goniądz", "Suchowola"]),
]
CLASSES = {"motorway", "trunk", "primary", "secondary", "tertiary", "unclassified", "residential",
           "motorway_link", "trunk_link", "primary_link", "secondary_link", "tertiary_link"}


def graph(refs):
    g = nx.Graph()
    coords = {}
    tags = {}
    eligible = {way: (t, coords_osm) for way, t, coords_osm in RAW["roads"]
                if set(refs).intersection(t["ref"].replace(" ", "").split(";"))}
    for way, t, coords_osm, connector, local in json.loads((OUT / "osm-lacznice.json").read_text(encoding="utf8")):
        if (set(refs).intersection(t["ref"].replace(" ", "").split(";"))
                or (connector and not t["ref"])
                or (local and not t["ref"] and set(refs).intersection({"S8", "19"}))):
            eligible[way] = t, coords_osm
    for way, (t, coords_osm) in eligible.items():
        if t["highway"] not in CLASSES:
            continue
        tags[way] = t
        for nid, x, y in coords_osm:
            coords[nid] = (x, y)
        for (a, *xy_a), (b, *xy_b) in zip(coords_osm, coords_osm[1:]):
            g.add_edge(a, b, m=dist(xy_a, xy_b), way=way)
    return g, coords, tags


def point(name):
    if isinstance(name, tuple):
        return name
    if name in TILES:
        tile = TILES[name]
        return tile["anchorX"], tile["anchorY"]
    matches = [(x, y) for p, _, x, y in RAW["places"] if p == name]
    if len(matches) != 1:
        raise ValueError((name, matches))
    return matches[0]


def find_path(refs, names):
    g, coords, tags = graph(refs)
    anchors = [point(name) for name in names]
    choices = []
    for component in nx.connected_components(g):
        if len(component) < 10:
            continue
        nodes = [min(component, key=lambda n: (dist(near, coords[n]), n)) for near in anchors]
        offsets = [dist(coords[n], near) for n, near in zip(nodes, anchors)]
        choices.append((sum(offsets), offsets, nodes))
    _, offsets, nodes = min(choices)
    path = []
    for a, b in zip(nodes, nodes[1:]):
        path += nx.shortest_path(g, a, b, weight="m")[:-1]
    path.append(nodes[-1])
    return [(coords[a], coords[b], g[a][b]["way"], tags[g[a][b]["way"]]) for a, b in zip(path, path[1:])], offsets


if __name__ == "__main__":
    for label, refs, names in ROUTES:
        path, offsets = find_path(refs, names)
        print(label, [round(n) for n in offsets], round(sum(dist(a,b) for a,b,_,_ in path)/1000,2),
              [(tuple(round(i) for i in a)) for a in [path[0][0], path[-1][1]]],
              sorted({t["ref"] for _,_,_,t in path}))





