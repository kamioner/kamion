"""Offline loop audit. Run from repo root with wgpy.cmd scripts/audit-petla-s25.py OUTPUT.

Walks graph geometry and topology of the generated loop, including knyszyn (four carriageway_split
overrides, ADR 0274). Loads pipeline.effective_graph so node ids, lengths and edge axes match the
built network; route_start.json / turn_restrictions.json keep ingested OSM ids and are translated.

Exit code 1 when a turn restriction (node-via or way-via, GR-J) is violated on the saved loop, else 0.
"""
import csv
import json
import sys
from pathlib import Path

import networkx as nx
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))
from roads import carriageway_split as CS  # noqa: E402
from roads import pipeline as PL  # noqa: E402

def add_directed(g, u, v, *, length, **attrs):
    """One DiGraph edge per direction: parallel edges keep the SHORTER length (ADR 0303, the same rule as
    roadgraph.to_digraph - in dw671-tykocin-03 the 124 m service way w553605081 must not replace the 46 m
    DW671 edge w1111506762; GR-H: here the last added edge used to win)."""
    cur = g.get_edge_data(u, v)
    if cur is None or length < cur["length"]:
        g.add_edge(u, v, length=length, **attrs)


def restriction_hits(result, restrictions_by_tile, aliases_by_tile):
    """Turn-restriction violations on a saved path. Result rows: (tile, from, to, kind, osm_way, metres).

    Node-via relations match from_way -> via_node -> to_way on two consecutive edges of one tile.
    Way-via relations (via_is_way=true, via_node=null, e.g. no_u_turn) match the from_way, via_ways...,
    to_way sequence along the path (GR-J: the old via = "n" + str(None) = "nNone" never matched those).
    For only_* restrictions the violation is leaving to_way; for prohibitions it is taking to_way.
    """
    hits = []
    for k in range(len(result) - 1):
        x, y = result[k], result[k + 1]
        if x[0] != y[0]:
            continue
        alias = aliases_by_tile.get(x[0], {})
        for r in restrictions_by_tile.get(x[0], ()):
            if x[4] != r["from_way"]:
                continue
            only = r["restriction"].startswith("only")
            if r.get("via_is_way"):
                via_ways = list(r.get("via_ways") or [])
                window = result[k:k + len(via_ways) + 2]
                if len(window) < len(via_ways) + 2 or any(e[0] != x[0] for e in window):
                    continue
                if [e[4] for e in window[1:-1]] != via_ways:
                    continue
                if (window[-1][4] == r["to_way"]) != only:
                    hits.append((x, window[-1], r["id"]))
            else:
                via = "n" + str(r["via_node"])
                via_ids = {via, alias.get(via, via)}
                if x[2] in via_ids and ((y[4] == r["to_way"]) != only):
                    hits.append((x, y, r["id"]))
    return hits


def main():
    out = Path(sys.argv[1])
    out.mkdir(parents=True, exist_ok=True)
    project = Path("game/Assets/_Project")
    data = Path("Data/Regions")


    def read(path):
        return json.loads(path.read_text(encoding="utf-8-sig"))


    def table(name, header, rows):
        with (out / name).open("w", newline="", encoding="utf-8-sig") as file:
            writer = csv.writer(file, delimiter=";")
            writer.writerow(header.split())
            writer.writerows(rows)


    tiles = {t["id"]: t for t in read(project / "World/Runtime/Streaming/Resources/WorldStreaming/tile_graph.json")["tiles"]}
    catalog = read(project / "Gameplay/Resources/Regions/region_catalog.json")
    full = next(s["regions"] for s in catalog["sets"] if s["name"] == "d67-full")
    city = ["bialystok-" + s for s in ("industrial-c", "maczka", "kleeberga", "knyszynska")]
    loop = (city + [f"dk65-{i:02}" for i in range(1, 12)] + ["knyszyn-s", "knyszyn", "knyszyn-w"]
            + [f"dw671-tykocin-{i:02}" for i in range(1, 10)] + ["tykocin"]
            + [f"dw671-jezewo-{i:02}" for i in (3, 2, 1)] + ["s8-11", "s8-12"]
            + [f"s8-{i:02}" for i in range(11, 0, -1)]
            + ["dk65-01", "dk8-s8-jeroniki", "bialystok-porosly"] + city[::-1])
    ids = list(dict.fromkeys(loop))
    print(len(ids), "outside full", set(ids)-set(full))
    scenes = {p.stem for p in Path("game/Assets").rglob("*_Tile.unity") if p.stat().st_size}
    rows = []
    graphs = {}
    nodes = {}
    roads = []
    raw = {}
    aliases = {}
    for i in ids:
        t = tiles[i]
        path = data / i / "roads.graph.json"
        rows.append([i, i in full, any(r["id"] == i for r in catalog["regions"]), path.exists(),
                     (path.parent / "route_start.json").exists(), "World_"+i+"_Tile" in scenes,
                     "World_"+i+"_High_Tile" in scenes, t["worldMemoryMB"], t["worldMemoryHighMB"]])
        if not path.exists():
            print("missing", i)
            continue
        stale = []
        d = PL.effective_graph(i, stale=stale)
        if stale:
            print("WARNING: stale carriageway_split", i, stale)
        aliases[i] = CS.node_aliases(d)
        xy = {n["id"]: (n["x"], n["y"]) for n in d["nodes"]}
        def key(n):
            return str(xy[n]) if n.startswith("Bw") else n
        raw[i] = {key(n): n for n in xy}
        assert len(raw[i]) == len(xy), i
        nodes[i] = {key(n["id"]): (n["x"], n["y"]) for n in d["nodes"]}
        g = graphs[i] = nx.DiGraph()
        for e in d["edges"]:
            a, b = key(e["from"]), key(e["to"])
            way = e["attrs"].get("oneway", {}).get("v", "no")
            kind = e["attrs"]["highway"]["v"]
            roads.append((kind, e["geometry"]))
            for u, v, ok in [(a, b, way != "-1"), (b, a, way not in ("yes", "1", "true"))]:
                if ok:
                    add_directed(g, u, v, length=e["length_m"], kind=kind, geom=e["geometry"], osm=e["osm_way"])
    table("kafle.csv", "id full katalog graf route_start LowTile HighTile LowMB HighMB", rows)

    def crossings(i, j):
        return [n for n in nodes[i].keys() & nodes[j].keys()
                if raw[i][n].split(":")[0] == raw[j][n].split(":")[0] and nodes[i][n] == nodes[j][n] and graphs[i].in_degree(n) and graphs[j].out_degree(n)]


    def adjacent(i, j):
        return any(n["id"] == j for n in tiles[i]["neighbors"])


    seams, detail = [], []
    for i, j in dict.fromkeys(zip(loop, loop[1:])):
        f, r = crossings(i, j), crossings(j, i)
        seams.append([i, j, adjacent(i, j), adjacent(j, i), len(f), len(r)])
        for a, b, ns in [(i, j, f), (j, i, r)]:
            for n in sorted(ns):
                detail.append([a, b, raw[a][n], raw[b][n], *nodes[a][n], next(iter(graphs[a].pred[n].values()))["kind"]])
        if not (f and r and adjacent(i,j) and adjacent(j,i)):
            print(seams[-1])
    table("szwy.csv", "A B AB BA liczba_AB liczba_BA", seams)
    table("wezly.csv", "z do id_A id_B E N klasa", detail)


    def route(chain):
        g = nx.DiGraph()
        for k, i in enumerate(chain):
            for a, b, e in graphs[i].edges(data=True):
                g.add_edge((k, a), (k, b), length=e["length"])
            if k:
                for n in crossings(chain[k-1], i):
                    g.add_edge((k-1, n), (k, n), length=0)
        start_ids = read(data / chain[0] / "route_start.json")["graph_nodes"][:1]
        start_ids = [aliases[chain[0]].get(n, n) for n in start_ids]
        for n in start_ids:
            g.add_edge("start", (0,n), length=0)
            g.add_edge((len(chain)-1,n), "end", length=0)
        paths = nx.single_source_dijkstra_path_length(g, "start", weight="length")
        if "end" not in paths:
            k = max(n[0] for n in paths if isinstance(n, tuple))
            print("stuck", chain[k:k+2])
            return []
        print(paths["end"])
        path = nx.shortest_path(g, "start", "end", weight="length")[1:-1]
        result = []
        for (k,a),(l,b) in zip(path,path[1:]):
            if k == l:
                e = graphs[chain[k]][a][b]
                result.append((chain[k], a, b, e["kind"], e["osm"], e["length"]))
        return result


    hits = []
    for name, chain in [("tam",loop), ("powrot",loop[::-1])]:
        result = route(chain)
        table(name+".csv", "kafel od do klasa osm_way metry", result)
        if name == "tam":
            forward = result
        for x,y in zip(result,result[1:]):
            if x[1] == y[2]:
                print("U",x)
        restrictions = {}
        for i in {x[0] for x in result}:
            f = data / i / "turn_restrictions.json"
            restrictions[i] = read(f)["restrictions"] if f.exists() else []
        for x, y, rid in restriction_hits(result, restrictions, aliases):
            print("restriction", name, x, y, rid)
            hits.append((name, x, y, rid))



    ramps = []
    for i in ("s8-12","s8-11","s8-03","s8-01","dk65-01","dk8-s8-jeroniki","bialystok-porosly"):
        g = graphs[i]
        for n in g:
            for a,b in (("motorway","motorway_link"),("motorway_link","motorway"),("trunk","trunk_link"),("trunk_link","trunk")):
                if any(e["kind"] == a for e in g.pred[n].values()) and any(e["kind"] == b for e in g.succ[n].values()):
                    ramps.append([i,n,*nodes[i][n],a,b])
    table("lacznice.csv","id wezel E N z na",ramps)
    spec = read(Path("Data/build_regions.d67-etap1.json"))
    assert set(ids) <= set(full + spec["regions"])
    spec.update(note="Pętla #12, wymagany osobny preflight scen Low i High.", regions=ids)
    (out/"petla.json").write_text(json.dumps(spec, indent=2, ensure_ascii=False),encoding="utf-8")

    im = Image.new("RGB",(1560,1200),"#f6f6ef")
    draw = ImageDraw.Draw(im)


    def label(x,y,s,size=22,color="#153b47"):
        draw.text((x,y),s,font=ImageFont.truetype("arialbd.ttf",size),fill=color,
                  stroke_width=3,stroke_fill="#f6f6ef")


    def pt(x,y):
        return round(64+(x-748299)*.046), round(112+(613631-y)*.046)


    for i in ids:
        t = tiles[i]
        draw.rectangle([pt(t["xmin"],t["ymax"]),pt(t["xmax"],t["ymin"])],
                       fill="#dbe9e5" if i in full else "#ffdbab",outline="#94aba9")
    for kind, geom in roads:
        draw.line([pt(*p[:2]) for p in geom],fill="#abb8b7",width=2)
    for i,a,b,*_ in forward:
        draw.line([pt(*p[:2]) for p in graphs[i][a][b]["geom"]],fill="#006987",width=6)
    for i in ids:
        if i.startswith("s8-"):
            t = tiles[i]
            x,y = pt(t["xmin"],t["ymax"])
            label(x+5,y+4,i[-2:],16)
    for x,y,s in [(650,69,"Knyszyn"),(48,686,"Tykocin"),(295,400,"DW671"),(920,410,"DK65"),
                  (270,1095,"Jeżewo"),(560,1040,"S8  →"),(661,790,"Tykocin / Złotoria"),
                  (840,975,"Choroszcz"),(1080,1057,"Jeroniki • Porosły"),(1324,814,"Białystok")]:
        label(x,y,s)
    label(55,21,"Białystok   /   Knyszyn   /   Tykocin   /   S8",36)
    for y,c,s in [(134,"#006987","Trasa w grafie OSM"),(180,"#dbe9e5","W zestawie d67-full"),(226,"#ffdbab","Wymagają rozszerzenia zestawu")]:
        draw.rectangle((1060,y,1090,y+26),fill=c)
        label(1106,y,s,20)
    draw.line((1100,320,1330,320),fill="#153b47",width=5)
    label(1100,285,"5 km",18)
    label(58,1150,"© OpenStreetMap contributors  •  ODbL 1.0  •  EPSG:2180  •  numery kafli S8  •  9d9f2532",18)
    im.save(out/"mapa.png")
    im.resize((650,500)).save(out/"podglad.png")
    return 1 if hits else 0


if __name__ == "__main__":
    sys.exit(main())
