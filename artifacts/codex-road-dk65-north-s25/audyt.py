"""Lokalny audyt OSM dla DK65 i pętli Mońki–Knyszyn–Tykocin."""
import collections
import csv
import hashlib
import json
import math
import pickle
from pathlib import Path
from statistics import median

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.collections import LineCollection
import networkx as nx
import numpy as np
import osmium
from pyproj import Transformer
import rasterio
from shapely.geometry import LineString, Point, box
from shapely.ops import unary_union
import yaml

OUT = Path(__file__).resolve().parent
PBF = Path("Data/raw/osm/podlaskie-261108.osm.pbf")
ROAD = {"primary", "primary_link", "secondary", "secondary_link", "tertiary",
        "tertiary_link", "unclassified", "residential", "living_street"}
PROJ = Transformer.from_crs(4326, 2180, always_xy=True)

class Extract(osmium.SimpleHandler):
    def __init__(self):
        super().__init__()
        self.ways = {}
        self.nodes = {}
        self.places = []
        self.water = []
        self.rail = []
        self.features = []
        self.restrictions = []


    def node(self, n):
        if not n.tags or not n.location.valid():
            return
        x, y = n.location.lon, n.location.lat
        if not 22.32 <= x <= 23.05 or not 53.10 <= y <= 53.73:
            return
        xy = PROJ.transform(x, y)
        tags = dict(n.tags)
        if tags.get("place") in {"city", "town", "village", "hamlet", "suburb"} and "name" in tags:
            self.places.append((n.id, xy, tags))
        if any(k in tags for k in ("railway", "highway", "historic", "tourism", "amenity", "man_made")):
            self.features.append((n.id, xy, tags))
        self.nodes[n.id] = tags

    def way(self, w):
        t = dict(w.tags)
        if not ({"highway", "railway", "waterway"} & t.keys()):
            return
        refs = [(n.ref, n.lon, n.lat) for n in w.nodes if n.location.valid()]
        if len(refs) < 2:
            return
        in_window = any(22.32 <= x <= 23.05 and 53.10 <= y <= 53.73 for _, x, y in refs)
        if not in_window:
            return
        pts = [PROJ.transform(x, y) for _, x, y in refs]
        if "highway" in t:
            self.ways[w.id] = ([n for n, _, _ in refs], pts, t)
        if t.get("railway") in {"rail", "narrow_gauge"}:
            self.rail.append((w.id, pts, t))
        if t.get("waterway") in {"river", "stream", "canal"}:
            self.water.append((w.id, pts, t))

    def relation(self, r):
        t = dict(r.tags)
        if t.get("type") == "restriction":
            self.restrictions.append((r.id, t, [(m.type, m.ref, m.role) for m in r.members]))

def line(edges):
    return LineString([edges[0]["p"], *(e["q"] for e in edges)])

def find_path(graph, start, end):
    return [graph[u][v] for u, v in nx.utils.pairwise(nx.shortest_path(graph, start, end, weight="cost"))]

def nearest(graph, xy, allowed=None):
    p = PROJ.transform(*xy)
    return min(allowed if allowed is not None else graph, key=lambda n: math.dist(graph.nodes[n]["xy"], p))

def graph_for(src, mode, banned=()):
    g = nx.DiGraph()
    for wid, (refs, pts, t) in src.ways.items():
        h = t["highway"]
        ref = t.get("ref")
        if wid in banned or h not in ROAD:
            continue
        if mode == "65" and not (ref == "65" or h in {"primary", "primary_link"} or t.get("junction") == "roundabout"):
            continue
        if mode == "671" and not (ref == "671" or h in {"secondary", "secondary_link"} or t.get("junction") == "roundabout"):
            continue
        if mode.startswith("local") and ref in {"65", "671"}:
            continue
        if t.get("access") in {"no", "private"} or t.get("motor_vehicle") in {"no", "private"} or t.get("hgv") in {"no", "private"}:
            continue
        weight = 1 if mode.startswith("local") or ref == mode or t.get("junction") == "roundabout" else 6
        if mode == "local-main":
            weight = {"unclassified": 1.12, "residential": 1.7, "living_street": 2.0}.get(h, 1)
        if mode.startswith("local") and t.get("surface") in {"unpaved", "gravel", "dirt", "ground", "sand", "compacted"}:
            weight *= 5
        direction = t.get("oneway", "yes" if t.get("junction") == "roundabout" else "no")
        for (u, p), (v, q) in nx.utils.pairwise(zip(refs, pts)):
            g.add_node(u, xy=p)
            g.add_node(v, xy=q)
            d = math.dist(p, q)
            for a, b, aa, bb in ((u, v, p, q), (v, u, q, p)):
                if (a == u and direction == "-1") or (a == v and direction in {"yes", "1", "true"}):
                    continue
                if not g.has_edge(a, b) or d * weight < g[a][b]["cost"]:
                    g.add_edge(a, b, u=a, v=b, p=aa, q=bb, m=d, cost=d * weight, way=wid, tags=t,
                               forward=(a == u))
    return g

def ref_nodes(g, ref):
    return {n for a,b,e in g.edges(data=True) if e["tags"].get("ref") == ref for n in (a,b)}

def load_tiles():
    tiles = {}
    for f in Path("Data/Regions").glob("*/region.yaml"):
        r = yaml.safe_load(f.read_text(encoding="utf-8"))
        b = r["bbox"]
        tiles[f.parent.name] = box(b["xmin"], b["ymin"], b["xmax"], b["ymax"])
    return tiles

def summary(src, edges, geometry, tiles):
    tags = {}
    for key in ("highway", "ref", "surface", "lanes", "maxspeed", "maxspeed_w_kierunku", "name",
                "hgv", "maxweight", "maxweight:hgv", "maxaxleload", "maxheight", "width"):
        values = collections.defaultdict(float)
        for e in edges:
            t = e["tags"]
            v = t.get(key, "brak")
            if key == "maxspeed_w_kierunku":
                v = t.get("maxspeed:forward" if e["forward"] else "maxspeed:backward", t.get("maxspeed", "brak"))
            values[v] += e["m"]
        tags[key] = {k: round(v, 1) for k,v in sorted(values.items(), key=lambda i:-i[1])}
    near_places = []
    for nid, xy, t in src.places:
        p = Point(xy)
        d = geometry.distance(p)
        if d < 850:
            near_places.append([round(geometry.project(p), 1), round(d, 1), t["name"], nid, t["place"]])
    route_ways = {e["way"] for e in edges}
    nodes = {e["u"]:e["p"] for e in edges} | {edges[-1]["v"]:edges[-1]["q"]}
    junctions = collections.defaultdict(set)
    for wid, (refs, pts, t) in src.ways.items():
        if wid in route_ways or t["highway"] not in ROAD - {"residential", "living_street"}:
            continue
        for nid in set(refs).intersection(nodes):
            junctions[nid].add(wid)
    points = []
    for nid, xy in nodes.items():
        t = src.nodes.get(nid, {})
        if nid in junctions or t.get("railway") in {"level_crossing", "crossing"} or t.get("highway") in {"traffic_signals", "mini_roundabout"}:
            connections = {wid: src.ways[wid][2] for wid in sorted(junctions[nid])}
            points.append([round(geometry.project(Point(xy)), 1), nid, xy, t, connections])
    structures = []
    for wid in sorted(route_ways):
        t = src.ways[wid][2]
        keys = {"bridge", "tunnel", "junction", "maxheight", "maxweight", "maxweight:hgv", "maxaxleload", "hgv",
                "maxheight:physical", "access", "maxwidth", "motor_vehicle"}
        if keys & t.keys():
            selected = [e for e in edges if e["way"] == wid]
            structures.append([round(geometry.project(Point(selected[0]["p"])), 1), round(sum(e["m"] for e in selected), 1), wid, t])
    surroundings = []
    for kind, objects in [("kolej",src.rail), ("woda",src.water)]:
        for wid, coords, t in objects:
            intersection = geometry.intersection(LineString(coords))
            if not intersection.is_empty:
                surroundings.append([round(geometry.project(intersection.representative_point()), 1), kind, wid, t])
    intersections = {}
    for name, tile in tiles.items():
        hit = geometry.intersection(tile)
        if hit.length > 0.05:
            intersections[name] = [round(geometry.project(hit.boundary.geoms[0]),1) if hit.geom_type == "LineString" and not hit.boundary.is_empty else None, round(hit.length,1)]
    def grid_index(x, y):
        return math.floor((x-776971)/2048), math.floor((y-595199)/2048)
    i0,j0 = grid_index(*geometry.bounds[:2])
    i1,j1 = grid_index(*geometry.bounds[2:])
    missing = []
    coverage = unary_union(list(tiles.values()))
    for i in range(i0,i1+1):
        for j in range(j0,j1+1):
            x,y = 776971+2048*i,595199+2048*j
            tile = box(x,y,x+2048,y+2048)
            hit = geometry.intersection(tile).difference(coverage)
            if hit.length > 0.05:
                missing.append([i,j,round(hit.length,1),round(geometry.project(hit.representative_point()),1)])
    seams = []
    for name in intersections:
        for p in geometry.intersection(tiles[name].boundary).geoms if hasattr(geometry.intersection(tiles[name].boundary), "geoms") else [geometry.intersection(tiles[name].boundary)]:
            if p.geom_type == "Point" and not p.is_empty:
                s = geometry.project(p)
                before, after = (geometry.interpolate(s + d) for d in (-0.2, 0.2))
                if tiles[name].covers(before) != tiles[name].covers(after):
                    e = min(edges,key=lambda e: LineString([e["p"],e["q"]]).distance(p))
                    seams.append([round(s,1),name,round(p.x,2),round(p.y,2),e["way"]])
    restrictions = [[rid,t,m] for rid,t,m in src.restrictions
                    if any(role == "via" and typ == "n" and ref in nodes for typ,ref,role in m)
                    and any(role=="from" and ref in route_ways for _,ref,role in m)]
    landmarks = []
    for nid,xy,t in src.features:
        if not (t.get("name") and ({"historic", "tourism", "man_made"} & t.keys())):
            continue
        p = Point(xy)
        if geometry.distance(p) < 450:
            landmarks.append([round(geometry.project(p),1),round(geometry.distance(p),1),nid,t])
    return dict(landmarks=sorted(landmarks), km=round(geometry.length/1000,4), tags_m=tags, places=sorted(near_places),
                junctions=sorted(points), structures=sorted(structures), crossings=sorted(surroundings),
                existing_tiles=intersections, new_tiles=sorted(missing,key=lambda x:x[3]),
                seams=sorted(seams), restrictions=restrictions)

def plot(src, routes, tiles, results):
    fig, axes = plt.subplots(1,3, figsize=(14,8), layout="constrained")
    for ax, keys in zip(axes,[["DK65 północ"],["DK65 Mońki–Knyszyn","DW671 do Tykocina","Łącznik A","Łącznik B"],
                               ["DK65 Mońki–Knyszyn","DW671 do Tykocina","Łącznik C"]]):
        region = unary_union([routes[k] for k in keys]).buffer(2100)
        for x in (src.water,src.rail):
            ax.add_collection(LineCollection([p for _,p,_ in x if LineString(p).intersects(region)],
                              colors="#75a9bf" if x is src.water else "#888477", lw=.75, linestyles="solid" if x is src.water else "dashed"))
        roads = [pts for _,pts,t in src.ways.values() if t["highway"] in ROAD and LineString(pts).intersects(region)]
        ax.add_collection(LineCollection(roads,colors="#d4d5d0",lw=.55))
        for tile in tiles.values():
            if tile.intersects(region):
                ax.fill(*tile.exterior.xy,facecolor="#c5dbc6",edgecolor="#86ab92",alpha=.46,lw=.6)
        planned = dict.fromkeys((i,j) for key in keys for i,j,*_ in results[key]["new_tiles"])
        for i,j in planned:
            x,y = 776971+i*2048,595199+j*2048
            ax.plot(*box(x,y,x+2048,y+2048).exterior.xy,color="#a4967c",lw=.6,ls=":")
        for i,key in enumerate(keys):
            ax.plot(*routes[key].xy,color={"DK65 północ":"#a52f24","DK65 Mońki–Knyszyn":"#245576","DW671 do Tykocina":"#227b7e",
                                        "Łącznik A":"#a76310","Łącznik B":"#704295","Łącznik C":"#a34a2b"}[key],lw=2 if i<3 else 1.2,
                    ls="--" if i==3 else "-",label=key)
        named = {"Grajewo","Mońki","Knyszyn","Tykocin","Osowiec","Downary","Olszowa Droga","Ruda","Białaszewo",
                 "Trzcianne","Krypno Kościelne","Osowiec-Twierdza","Downary-Plac","Ciemnoszyje","Koszarówka",
                 "Dziękonie","Morusy","Boguszewo","Strękowa Góra","Zawady","Kulesze-Chobotki","Laskowiec"}
        placed = set()
        for _,xy,t in src.places:
            if t["name"] in named and t["name"] not in placed and region.covers(Point(xy)):
                placed.add(t["name"])
                ax.scatter(*xy,s=6,color="#282622",zorder=6)
                ax.annotate(t["name"],xy,xytext=(3,4),textcoords="offset points",fontsize=8,
                            bbox=dict(facecolor="white",edgecolor="none",alpha=.8,pad=.35),zorder=7)
        for k in keys[:2]:
            for _,_,xy,t,_ in results[k]["junctions"]:
                if t.get("railway") == "level_crossing":
                    ax.scatter(*xy,marker="x",s=30,color="#181411",zorder=7)
        xmin,ymin,xmax,ymax = region.bounds
        ax.set(xlim=(xmin,xmax),ylim=(ymin,ymax),aspect="equal",facecolor="#faf9f4")
        ax.set_xticks([])
        ax.set_yticks([])
        ax.legend(loc="upper right",fontsize=8)
        x,y = xmin+600,ymin+1000
        ax.plot([x,x+5000],[y,y],lw=2,color="#222")
        ax.text(x,y+270,"5 km",fontsize=8)
        ax.text(xmax-900,ymin+650,"↑ N",fontsize=9,ha="right")
    axes[0].set_title("Z Moniek w stronę Grajewa")
    axes[1].set_title("A i B · włączenie do DW671 od zachodu")
    axes[2].set_title("C · dojście do Tykocina od południa")
    fig.suptitle("DK65 i pętla Mońki–Knyszyn–Tykocin", fontsize=17)
    fig.supxlabel("© OpenStreetMap contributors · wyciąg lokalny 2026-11-08 · EPSG:2180\n"
                  "Zielony: istniejący kafel · kropki: proponowana siatka · ×: przejazd kolejowy", fontsize=9)
    fig.savefig(OUT / "korytarze.png",dpi=130)

def raster_coverage(tiles, results):
    raw = Path("Data/raw/gugik")
    ext = {".tif",".tiff",".asc",".jpg",".jpeg",".jp2",".img"}
    candidates = collections.defaultdict(list)
    errors = []
    for f in sorted(raw.rglob("*")):
        group = next((kind for kind in ("nmpt","nmt","orto") if f.relative_to(raw).parts[0].startswith(f"gugik-{kind}-")), None)
        if not group or (f.suffix.lower() not in ext and f.name != "dsm_1m.npz"):
            continue
        try:
            if group == "nmpt" and f.name == "dsm_1m.npz":
                with np.load(f) as dsm:
                    candidates[group].append((box(*dsm["bbox"]), f.relative_to(raw).as_posix()))
                continue
            with rasterio.open(f) as ds:
                if ds.crs and ds.crs.to_epsg() != 2180:
                    from rasterio.warp import transform_bounds
                    bounds = transform_bounds(ds.crs, "EPSG:2180", *ds.bounds)
                else:
                    bounds = ds.bounds
                    if not ds.crs and not (300000 < bounds.left < 900000 and 100000 < bounds.bottom < 900000):
                        raise ValueError("brak georeferencji EPSG:2180")
                candidates[group].append((box(*bounds), f.relative_to(raw).as_posix()))
        except Exception as e:
            errors.append([f.relative_to(raw).as_posix(), str(e)])
    output = {}
    for key,r in results.items():
        boxes = {name: tiles[name] for name in r["existing_tiles"]}
        for i,j,*_ in r["new_tiles"]:
            x,y = 776971+i*2048,595199+j*2048
            boxes[f"{i},{j}"] = box(x,y,x+2048,y+2048)
        output[key] = {}
        for name,tile in boxes.items():
            result = {}
            for kind in ("nmpt","nmt","orto"):
                hits = [(tile.intersection(g),f) for g,f in candidates[kind] if tile.intersects(g)]
                hits = [(g,f) for g,f in hits if g.area > 0]
                result[kind] = [round(unary_union([g for g,f in hits]).area/tile.area*100,2),[f for g,f in hits]]
            output[key][name] = result
    return dict(tiles=output, counts={k:len(v) for k,v in candidates.items()}, unreadable=errors)

def main():
    src = Extract()
    cache = OUT / "_osm-cache.pkl"
    if cache.exists() and cache.stat().st_mtime >= PBF.stat().st_mtime:
        src.__dict__.update(pickle.loads(cache.read_bytes()))
    else:
        src.apply_file(str(PBF),locations=True)
        cache.write_bytes(pickle.dumps(src.__dict__))
    print("Wycinek OSM:", len(src.ways), flush=True)
    dk = graph_for(src, "65")
    dw = graph_for(src, "671")
    dr = ref_nodes(dk,"65")
    wr = ref_nodes(dw,"671")
    mo = nearest(dk, (22.7951,53.4097), dr)
    gr = nearest(dk, (22.4568,53.6490), dr)
    kn = min(dr & wr, key=lambda n: math.dist(dk.nodes[n]["xy"],PROJ.transform(22.918,53.314)))
    # Begin DW671 at the same shared node and include the bridge and the market.
    ty = nearest(dw,(22.7709,53.2050),wr)
    local = graph_for(src, "local-main")
    join = dr & set(local)
    # Anchor at the accessible DK65 junction closest to central Mońki.
    to_tykocin = nx.single_source_dijkstra_path_length(dw.reverse(copy=False), ty, weight="cost")
    end_candidates = {n for n in wr & set(local) & to_tykocin.keys()
                      if 600180 < local.nodes[n]["xy"][1] < 611000}

    def connector_graph(candidates):
        g = local.copy()
        g.add_node(-1)
        for n in sorted(candidates):
            g.add_edge(n, -1, cost=to_tykocin[n])
        return g

    all_exits = connector_graph(end_candidates)
    toward_dw = nx.single_source_dijkstra_path_length(all_exits.reverse(copy=False), -1, weight="cost")
    distance_to_monki = lambda n: math.dist(local.nodes[n]["xy"], dk.nodes[mo]["xy"])
    mo_local = min((n for n in join if n in toward_dw and nx.has_path(dk, n, kn)), key=distance_to_monki)

    def connector(candidates):
        g = connector_graph(candidates)
        nodes = nx.shortest_path(g, mo_local, -1, weight="cost")[:-1]
        return [local[u][v] for u, v in nx.utils.pairwise(nodes)]

    krypno = {n for n in end_candidates if local.nodes[n]["xy"][1] > 608000}
    # A separate approach on the south side of the Narew bridge.
    bridge = src.ways[96942026][1]
    south = {n for n in end_candidates if local.nodes[n]["xy"][1] < min(y for _,y in bridge)}
    north = find_path(dk, mo, gr)
    edges = {
        "DK65 północ": north,
        "DK65 Mońki–Knyszyn": find_path(dk, mo_local, kn),
        "DW671 do Tykocina": find_path(dw, kn, ty),
        "Łącznik A": connector(krypno),
        "Łącznik B": connector(end_candidates),
        "Łącznik C": connector(south),
    }
    print("Węzły Mońki/Knyszyn/Tykocin:", mo_local, kn, ty, flush=True)
    tiles = load_tiles()
    # North starts at the first exit from the union of existing tiles.
    full = line(north)
    existing = unary_union(list(tiles.values()))
    exit_pt = full.difference(existing).geoms[0].coords[0] if full.difference(existing).geom_type == "MultiLineString" else full.difference(existing).coords[0]
    cut = full.project(Point(exit_pt))
    trimmed = []
    s = 0
    for native in north:
        e = native.copy()
        s += e["m"]
        if s <= cut:
            continue
        if not trimmed:
            e["m"] = s-cut
            e["p"] = exit_pt
            e["u"] = None
        trimmed.append(e)
    edges["DK65 północ"] = trimmed
    routes = {k:line(v) for k,v in edges.items()}
    results = {k:summary(src,edges[k],geom,tiles) for k,geom in routes.items()}
    for k in ("Łącznik A","Łącznik B","Łącznik C"):
        n = edges[k][-1]["v"]
        onward = find_path(dw, n, ty)
        return_dw = find_path(dw, n, kn)
        return_dk = find_path(dk, kn, mo_local)
        full_loop = edges[k] + return_dw + return_dk
        assert all(a["v"] == b["u"] for a,b in nx.utils.pairwise(full_loop))
        assert full_loop[0]["u"] == full_loop[-1]["v"]
        results[k]["onward_km"] = round(sum(e["m"] for e in onward)/1000,4)
        results[k]["closed_loop_km"] = round(sum(e["m"] for e in full_loop)/1000,4)
        results[k]["closed_loop_return"] = [round(sum(e["m"] for e in path)/1000,4) for path in (return_dw,return_dk)]
        results[k]["dw671_join"] = [n, local.nodes[n]["xy"]]
        results[k]["closed_loop_turn_restrictions"] = [
            [rid,t,m] for rid,t,m in src.restrictions
            if any((a["way"] in {ref for _,ref,role in m if role=="from"} and
                    a["v"] in {ref for typ,ref,role in m if typ=="n" and role=="via"} and 
                    ((b["way"] in {ref for _,ref,role in m if role=="to"}) == t.get("restriction","").startswith("no_")))
                   for a,b in nx.utils.pairwise(full_loop))
        ]
    queue = Path(r"C:\Users\matma\Documents\Claude\kamion\artifacts\regen-wave-18-s25\queue-full.csv")
    with queue.open(encoding="utf-8-sig") as f:
        relevant = [r for r in csv.DictReader(f) if r["tile"].startswith(("dk65-monki-","dw671-tykocin-"))]
    print("Trasy i kafle gotowe",flush=True)
    plot(src,routes,tiles,results)
    coverage = raster_coverage(tiles,results)
    with PBF.open("rb") as f:
        sha = hashlib.file_digest(f,"sha256").hexdigest()
    (OUT/"pomiary.json").write_text(json.dumps(dict(
        routes=results,north_seam=[cut,exit_pt],sha256=sha,raster=coverage,
        analogues=dict(count=len(relevant),build_median=median(int(r["build_s"]) for r in relevant),
                       total_median=median(int(r["total_s"]) for r in relevant),
                       total_range=[min(int(r["total_s"]) for r in relevant),max(int(r["total_s"]) for r in relevant)])),
        ensure_ascii=False,indent=2),encoding="utf-8")
    with (OUT/"odcinki.csv").open("w",encoding="utf-8-sig",newline="") as f:
        writer = csv.writer(f)
        writer.writerow(["trasa","od_m","do_m","way","węzeł_od","węzeł_do","E_od","N_od","E_do","N_do","tagi"])
        for k, path in edges.items():
            s = 0
            for e in path:
                writer.writerow([k,round(s,2),round(s+e["m"],2),e["way"],e["u"],e["v"],*e["p"],*e["q"],json.dumps(e["tags"],ensure_ascii=False)])
                s += e["m"]

if __name__ == "__main__":
    main()

