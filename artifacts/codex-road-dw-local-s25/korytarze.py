"""Pomiar przejazdów, kafli i pokrycia oraz mapa bez podkładu."""

import json
import math
import sys
from collections import Counter, defaultdict
from pathlib import Path


import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import networkx as nx
import numpy as np
import osmium
import rasterio
from rasterio.warp import transform_bounds
import shapely as sh
from matplotlib.lines import Line2D
from matplotlib.patches import Patch, Rectangle

from pomiar import DRIVE, OPEN, OUT, PBF, TRANSFORM, point

DATA = json.loads((OUT / "osm-pomiar.json").read_text(encoding="utf-8"))
TILES = {name: sh.box(*b) for name, b in DATA["tiles"].items()}
EXISTING = sh.union_all(list(TILES.values()))
X0, Y0, _, _ = TILES["bialystok-industrial-c"].bounds
T = 2048
GUGIK = Path("Data/raw/gugik")
# Dobór współrzędnych z osm-pomiar.json oraz krawędzi region.yaml.
RUNS = {
    "676": ("676", (780890, 597144), (819019, 611193), "DW676 · Wygoda → Krynki"),
    "676_suprasl": ("676", (780890, 597144), (789535, 603300), "Pilot do mostu w Supraślu"),
    "678": ("678", (776971, 589737), (735157, 567987), "DW678 · Krywlany → Wysokie Maz."),
    "669": ("669", (772535, 595325), (776179, 589581), "DW669 · Szosa Ełcka → Kleosin"),
    "670": ("670", (743340, 628636), (805280, 648778), "DW670 · Osowiec → Chworościany"),
    "670_dk65": ("65", (751050, 623050), (743340, 628636), "Dojazd DK65 od Moniek"),
    "670_dk8": ("8", (777995, 604415), (772196, 644649), "Dojazd DK8 od kafla korycińskiego"),
}
LABELS = {
    "676": ["Jaroszówka", "Ogrodniczki", "Supraśl", "Sokołda", "Stare Trzciano", "Krynki"],
    "678": ["Kleosin", "Niewodnica Korycka", "Baciuty", "Łupianka Stara", "Roszki-Bieńki", "Stara Ruś"],
    "669": ["Bacieczki", "Leśna Dolina", "Nowe Miasto", "Kleosin"],
    "670": ["Osowiec-Twierdza", "Goniądz", "Karpowicze", "Suchowola", "Dąbrowa Białostocka", "Chworościany"],
}


def line_of(way):
    return sh.LineString(way["xy"])


def load_network():
    study = sh.union_all([line_of(w) for key in "676 678 669 670".split() for w in DATA[key]["ways"]])
    scan = study.buffer(1800).union(sh.box(730000, 601000, 785000, 654000))
    sh.prepare(scan)
    place_filter = set().union(*map(set, LABELS.values())) | {"Wysokie Mazowieckie", "Korycin", "Mońki"}
    drive, water_rail, places = [], [], {}
    for o in osmium.FileProcessor(PBF).with_locations():
        if o.is_node():
            if o.tags.get("name") in place_filter and o.tags.get("place") in {"city","town","village","hamlet","suburb"}:
                places[o.tags["name"]] = TRANSFORM(o.lon, o.lat)
            continue
        if not o.is_way():
            continue
        tags = o.tags
        is_road = tags.get("highway") in OPEN
        obstacle = tags.get("waterway") in {"river", "stream", "canal", "ditch"} or tags.get("railway") in {"rail", "narrow_gauge"}
        if not (is_road or obstacle):
            continue
        if not all(n.location.valid() for n in o.nodes) or len(o.nodes) < 2:
            continue
        xy = [TRANSFORM(n.lon, n.lat) for n in o.nodes]
        line = sh.LineString(xy)
        if not scan.intersects(line):
            continue
        payload = (o.id, dict(tags), [n.ref for n in o.nodes], xy)
        if is_road:
            drive.append(payload)
        if obstacle and study.distance(line) < 100:
            water_rail.append((o.id, dict(tags), line))
    return drive, water_rail, places


def route(ways, ref, a, b):
    graph = nx.DiGraph()
    anchors = {}
    for wid, tags, ids, xy in ways:
        if tags.get("access") in {"private", "no"} and tags.get("hgv") != "yes":
            continue
        if tags.get("hgv") == "no":
            continue
        tokens = tags.get("ref", "").split(";")
        is_ref = ref in tokens and tags.get("highway") != "service"
        cost = 1 if is_ref else 18 if tags["highway"] in DRIVE else 60
        if is_ref:
            anchors.update(zip(ids, xy))
        one = tags.get("oneway")
        forward_only = one in {"yes","1","true"} or (one is None and (tags.get("junction") in {"circular","roundabout"} or tags["highway"] == "motorway"))
        for ni, nj, pi, pj in zip(ids, ids[1:], xy, xy[1:]):
            length = math.dist(pi, pj)
            item = dict(weight=length*cost, m=length, id=wid, tags=tags, is_ref=is_ref)
            graph.add_node(ni, xy=pi)
            graph.add_node(nj, xy=pj)
            if one != "-1":
                graph.add_edge(ni, nj, **item)
            if not forward_only:
                graph.add_edge(nj, ni, **item)

    def snap(coord):
        ranked = sorted((math.dist(coord, xy), node) for node, xy in anchors.items())
        # Węzły obu jezdni w pobliżu punktu kontrolnego, z karą za dystans snapu.
        return [(d, n) for d, n in ranked[:16] if d <= ranked[0][0] + 35]

    for d, n in snap(a):
        graph.add_edge("start", n, weight=d*4)
    for d, n in snap(b):
        graph.add_edge(n, "stop", weight=d*4)
    path = nx.shortest_path(graph, "start", "stop", weight="weight")[1:-1]
    segments = [(graph.nodes[i]["xy"], graph.nodes[j]["xy"], graph[i][j]) for i, j in zip(path, path[1:])]
    return sh.LineString([graph.nodes[n]["xy"] for n in path]), segments, [path[0], path[-1]]


def grid(geom, padding):
    xmin, ymin, xmax, ymax = geom.bounds
    area = geom.buffer(padding) if padding else geom
    cells = {}
    for i in range(math.floor((xmin-padding-X0)/T), math.floor((xmax+padding-X0)/T)+1):
        for j in range(math.floor((ymin-padding-Y0)/T), math.floor((ymax+padding-Y0)/T)+1):
            box = sh.box(X0+T*i, Y0+T*j, X0+T*(i+1), Y0+T*(j+1))
            if area.intersects(box) and not EXISTING.covers(box):
                cells[i, j] = box
    return cells


def rasters():
    layers = defaultdict(list)
    counts = Counter()
    for folder in sorted(GUGIK.glob("gugik-*")):
        layer = folder.name.split("-")[1]
        for p in sorted(folder.rglob("*")):
            if p.suffix.lower() in {".asc", ".tif", ".tiff"}:
                with rasterio.open(p) as ds:
                    bounds = ds.bounds
                    if ds.crs is not None and ds.crs.to_epsg() != 2180:
                        bounds = transform_bounds(ds.crs, "EPSG:2180", *bounds)
                    layers[layer].append(sh.box(*bounds))
            elif layer == "nmpt" and p.name == "dsm_1m.npz":
                with np.load(p) as f:
                    layers[layer].append(sh.box(*f["bbox"]))
            else:
                continue
            counts[layer] += 1
    return {k: sh.union_all(v) for k, v in layers.items()}, counts


def metrics(line, segments, endnodes, layers):
    fresh = line.difference(EXISTING)
    minimal, landscape = grid(line, 0), grid(line, 300)
    cells = sh.union_all(list(minimal.values()))
    tags = defaultdict(Counter)
    unnumbered = defaultdict(float)
    for a, b, s in segments:
        t = s["tags"]
        geom = sh.LineString((a, b))
        length = geom.difference(EXISTING).length
        for k in ("highway", "surface", "lanes", "maxspeed"):
            tags[k][t.get(k, "(brak)")] += length
        if not s["is_ref"]:
            unnumbered[s["id"]] += s["m"]
    return dict(
        m=round(line.length), new_m=round(fresh.length), from_xy=point(line.coords[0]), to_xy=point(line.coords[-1]),
        endnodes=endnodes, n=len(minimal), n300=len(landscape), cells=list(minimal), cells300=list(landscape),
        seam=[point(p.coords[0]) for p in sh.get_parts(line.intersection(EXISTING.boundary)) if p.geom_type == "Point"],
        tags_new={k: {v: round(m) for v, m in c.items() if m >= 0.5} for k, c in tags.items()},
        other_ways={k: round(v) for k, v in unnumbered.items()},
        coverage={k: dict(axis_m=round(fresh.intersection(layer).length),
                          tile_pct=round(100*cells.intersection(layer).area/cells.area, 1))
                  for k, layer in layers.items()},
    )


def draw(lines, places):
    places = dict(places)
    for ref, names in LABELS.items():
        for name, _, x, y, _ in sorted(DATA[ref]["places"], key=lambda p: p[4], reverse=True):
            if name in names:
                places[name] = (x, y)
    fig, axs = plt.subplots(2, 2, figsize=(9.6, 8.4), dpi=100)
    fig.patch.set_facecolor("#f5f4ef")
    colors = {"676":"#087369", "678":"#265d9f", "669":"#a13d28", "670":"#75468a"}
    nudges = {"Jaroszówka": (2,10), "Ogrodniczki": (10,-11), "Supraśl": (0,8),
              "Wysokie Mazowieckie": (32,-9), "Niewodnica Korycka": (-25,14),
              "Baciuty": (-1,-11), "Kleosin": (-2,-11), "Łupianka Stara": (1,6),
              "Bacieczki": (0,6), "Nowe Miasto": (1,7), "Osowiec-Twierdza": (2,7),
              "Goniądz": (1,-11), "Suchowola": (13,-11), "Karpowicze": (-4,7), "Mońki": (1,-9), "Chworościany": (0,-11)}
    for ax, ref in zip(axs.flat, ("676","678","669","670")):
        ax.set_title(RUNS[ref][3], loc="left", fontsize=12, weight="bold", pad=7)
        display = [lines[ref]]
        if ref == "670":
            display.append(lines["670_dk65"])
        if ref == "678":
            display.append(lines["669"].intersection(sh.box(774800,589100,776450,590000)))
        xmin, ymin, xmax, ymax = sh.union_all(display).bounds
        pad = max((xmax-xmin)*.11, 1700)
        window = sh.box(xmin-pad,ymin-pad,xmax+pad,ymax+pad)
        for tile in TILES.values():
            if window.intersects(tile):
                x,y,_,_ = tile.bounds
                ax.add_patch(Rectangle((x,y),T,T,facecolor="#d5dcd8",edgecolor="#9caaa4",lw=.45))
        for idx, road in enumerate(display):
            for part in sh.get_parts(road):
                ax.plot(*part.xy, color=colors[ref] if not idx else "#5a6260", lw=2 if not idx else 1.3,
                        zorder=3, linestyle="-" if not idx else "--")
        for name in [*LABELS[ref], *(["Wysokie Mazowieckie"] if ref=="678" else ["Mońki"] if ref=="670" else [])]:
            if name in places and window.covers(sh.Point(places[name])):
                x,y=places[name]
                ax.scatter(x,y,s=8,c="#28342f",zorder=4)
                ax.annotate(name, (x,y), xytext=nudges.get(name,(0,6)), textcoords="offset points",
                            fontsize=7, ha="center", color="#202824", zorder=5)
        ax.set(xlim=(xmin-pad,xmax+pad), ylim=(ymin-pad,ymax+pad), aspect="equal")
        scale = 2000 if ref == "669" else 10000
        bx = xmax+pad*.75-scale if ref == "678" else xmin-pad*.75
        by = ymin-pad*.74
        ax.plot([bx,bx+scale],[by,by],c="#343b37",lw=1.4)
        ax.annotate(f"{scale//1000} km", (bx,by), xytext=(0,3), textcoords="offset points", fontsize=8)
        ax.text(.97,.91,"N ↑",ha="right",transform=ax.transAxes,fontsize=8)
        ax.set_facecolor("#fdfcf9")
        ax.set_xticks([]); ax.set_yticks([])
        for spine in ax.spines.values():
            spine.set_color("#c4cbc6")
    fig.legend(handles=[Patch(facecolor="#d5dcd8",edgecolor="#9caaa4",label="Istniejący region"),
                        Line2D([0],[0],color="#5a6260",ls="--",label="Dojazd DK65 / sąsiednia DW669")],
               loc="lower center", bbox_to_anchor=(.5,.045), ncol=2, fontsize=9, frameon=False)
    fig.text(.5,.033,"© OpenStreetMap contributors · lokalny PBF 2026-11-08 · EPSG:2180",ha="center",fontsize=8)
    fig.subplots_adjust(left=.055,right=.97,top=.94,bottom=.1,wspace=.13,hspace=.28)
    fig.savefig(OUT/"korytarze.png")
    plt.close(fig)


def main():
    layers, counts = rasters()
    ways, obstacles, places = load_network()
    output = {"rasters": dict(counts), "places_xy": {k: point(v) for k,v in places.items()}}
    lines = {}
    for key, (ref, a, b, _) in RUNS.items():
        line, segments, nodes = route(ways, ref, a, b)
        lines[key] = line
        output[key] = metrics(line, segments, nodes, layers)
    output["670_plus_dk65_n"] = len(grid(sh.union_all([lines["670"],lines["670_dk65"]]),0))
    output["670_plus_dk65_n300"] = len(grid(sh.union_all([lines["670"],lines["670_dk65"]]),300))
    for ref in ("676", "678", "669", "670"):
        enriched = []
        for wid, loc, length, tags in DATA[ref]["events"]["bridge"]:
            way = line_of(next(w for w in DATA[ref]["ways"] if w["id"] == wid))
            near = [[oid, t.get("name"), t.get("waterway") or t.get("railway")] for oid,t,o in obstacles if o.distance(way) <= 2]
            if near:
                enriched.append([wid,loc,length,near])
        output[ref]["bridge_crossings"] = enriched
    for key, line in lines.items():
        output[key]["xy"] = [point(xy) for xy in line.coords]
    with (OUT/"korytarze-pomiar.json").open("w", encoding="utf-8") as f:
        json.dump(output,f,indent=1,ensure_ascii=False)
    draw(lines, places)


if __name__ == "__main__":
    if sys.argv[1:] == ["--rysuj"]:
        saved = json.loads((OUT / "korytarze-pomiar.json").read_text(encoding="utf-8"))
        lines = {key: sh.LineString(saved[key]["xy"]) for key in RUNS}
        draw(lines, saved["places_xy"])
    else:
        main()


