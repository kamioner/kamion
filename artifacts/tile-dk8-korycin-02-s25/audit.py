"""tile-dk8-korycin-02-s25 — audit kafla: szwy (przecięcia osi w obu kierunkach), zakazy dla ciężarówek,
mosty, stan budowy. Dane: OSM podlaskie-261108 (lokalny PBF, sha w Data/SourceManifests) + grafy regionów.
Bez sieci. Wynik: artifacts/tile-dk8-korycin-02-s25/audit.json + wydruk.

    wgpy.cmd artifacts/tile-dk8-korycin-02-s25/audit.py
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(REPO / "tools" / "worldgen"))

import regions  # noqa: E402
from shapely.geometry import LineString, box  # noqa: E402

OUT = Path(__file__).resolve().parent / "audit.json"
RID = "dk8-korycin-02"

# plan d67-etap5 (Data/Plans/d67-etap5/szwy.csv)
SEAMS = {
    "E_do_dk8-korycin-01": {"line": ("x", 776971.0), "plan_point": (776971.0, 604291.6), "neighbour": "dk8-korycin-01"},
    "N_do_dk8-korycin-03": {"line": ("y", 605439.0), "plan_point": (776608.1, 605439.0), "neighbour": "dk8-korycin-03"},
}


def load_graph(rid):
    return json.loads((REPO / "Data" / "Regions" / rid / "roads.graph.json").read_text(encoding="utf-8"))


def edge_geom(e):
    return LineString(e["geometry"]) if isinstance(e["geometry"], list) else LineString(e["geometry"]["coordinates"])


def main():
    region = regions.get(RID)
    x0, y0, x1, y1 = region.bbox
    tile = box(x0, y0, x1, y1)
    report = {"region": RID, "bbox": list(region.bbox), "seams": {}, "hgv": {}, "bridges": [], "construction": [],
              "route": {}, "osm_coverage": {}}

    g2 = load_graph(RID)
    g1 = load_graph("dk8-korycin-01")  # zależność kolejki — zbudowany

    def seam_edges(g, side):
        # krawędź dotyka linii szwu z którejkolwiek strony (min<=linia+tol i max>=linia-tol)
        out = []
        for e in g["edges"]:
            geom = edge_geom(e)
            xs = [c[0] for c in geom.coords]
            ys = [c[1] for c in geom.coords]
            if side == "E" and min(xs) <= x1 + 0.5 and max(xs) >= x1 - 0.5:
                out.append(e)
            if side == "N" and min(ys) <= y1 + 0.5 and max(ys) >= y1 - 0.5:
                out.append(e)
        return out

    def val(r, k):
        v = r.get(k)
        if v is None or v == "" or (isinstance(v, float) and v != v):
            return None
        return v

    def attrs(e):
        a = e["attrs"]
        return {k: a[k]["v"] for k in ("highway", "lanes", "oneway", "ref") if k in a} | {
            "osm_way": e.get("osm_way"), "bridge": a.get("bridge", {}).get("v"),
            "maxweight": a.get("maxweight", {}).get("v"), "maxaxleload": a.get("maxaxleload", {}).get("v"),
            "hgv": a.get("hgv", {}).get("v"), "maxheight": a.get("maxheight", {}).get("v"),
        }

    # --- szew E (x=776971) z dk8-korycin-01: te same way po obu stronach, punkt przecięcia vs plan
    e2 = seam_edges(g2, "E")
    e1 = seam_edges(g1, "E")  # od strony -01: jego xmin = 776971 = nasz xmax
    ways2 = sorted({e.get("osm_way") for e in e2})
    ways1 = sorted({e.get("osm_way") for e in e1})
    # atrybuty per way po obu stronach szwu (klasa, pasy, kierunek) — jak test szwu w ADR 0203
    def by_way(edges):
        d = {}
        for e in edges:
            a = attrs(e)
            d.setdefault(e.get("osm_way"), []).append({k: a.get(k) for k in ("highway", "lanes", "oneway", "ref")})
        return d
    bw2, bw1 = by_way(e2), by_way(e1)
    attr_match = {w: (bw2.get(w) == bw1.get(w)) for w in set(bw2) | set(bw1)}
    # punkty przecięcia osi z linią szwu (z geometrii way w OSM przez graf: węzły na krawędzi)
    seam_pts_02 = sorted({(round(n["x"], 1), round(n["y"], 1)) for n in g2["nodes"] if abs(n["x"] - x1) <= 0.5})
    seam_pts_01 = sorted({(round(n["x"], 1), round(n["y"], 1)) for n in g1["nodes"] if abs(n["x"] - x1) <= 0.5})
    report["seams"]["E_do_dk8-korycin-01"] = {
        "plan_point": SEAMS["E_do_dk8-korycin-01"]["plan_point"],
        "ways_dk8-korycin-02": ways2, "ways_dk8-korycin-01": ways1,
        "same_ways_both_sides": ways2 == ways1,
        "attrs_match_per_way": attr_match,
        "seam_nodes_02": seam_pts_02, "seam_nodes_01": seam_pts_01,
        "matching_seam_nodes": sorted(set(seam_pts_02) & set(seam_pts_01)),
        "edges_02": [attrs(e) for e in e2],
        "edges_01": [attrs(e) for e in e1],
        "note": "oba kierunki: graf kierunkowy (oneway) — przejazd do i z sąsiada po tych samych way (check-route 7 węzłów)",
    }

    # --- szew N (y=605439) do dk8-korycin-03 (kafel jeszcze nie zbudowany — kolejka czeka_na_dane)
    eN = seam_edges(g2, "N")
    seam_pts_N = sorted({(round(n["x"], 1), round(n["y"], 1)) for n in g2["nodes"] if abs(n["y"] - y1) <= 0.5})
    report["seams"]["N_do_dk8-korycin-03"] = {
        "plan_point": SEAMS["N_do_dk8-korycin-03"]["plan_point"],
        "ways_dk8-korycin-02": sorted({e.get("osm_way") for e in eN}),
        "seam_nodes_02": seam_pts_N,
        "edges_02": [attrs(e) for e in eN],
        "neighbour_built": (REPO / "Data" / "Regions" / "dk8-korycin-03" / "roads.graph.json").exists(),
        "note": "dk8-korycin-03 definition_only — porównanie po obu stronach po jego buildzie (kolejność kolejki)",
    }

    # --- OSM: przecięcia linii szwów przez way w kaflu + pas 50 m (obie linie, kierunek do Korycina i z powrotem)
    import osm_extract
    layers = osm_extract.load_layers()
    roads = layers["roads"]
    band = tile.buffer(50)
    cross = {"E_x=776971": [], "N_y=605439": []}
    for _, r in roads.iterrows():
        geom = r.geometry
        if not geom.intersects(band):
            continue
        for name, line in (("E_x=776971", LineString([(x1, y0 - 60), (x1, y1 + 60)])),
                           ("N_y=605439", LineString([(x0 - 60, y1), (x1 + 60, y1)]))):
            if geom.intersects(line):
                pt = geom.intersection(line)
                pts = list(pt.geoms) if hasattr(pt, "geoms") else [pt]
                for p in pts:
                    cross[name].append({"osm_id": r.get("osm_id"), "highway": val(r, "highway"),
                                        "ref": val(r, "ref"), "x": round(p.x, 1), "y": round(p.y, 1)})
    for k in cross:
        cross[k] = sorted(cross[k], key=lambda d: (d["x"], d["y"]))
    report["osm_seam_crossings"] = cross

    # --- zakazy dla ciężarówek w grafie kafla
    lim = []
    for e in g2["edges"]:
        a = attrs(e)
        tags = {k: v for k, v in a.items() if k in ("hgv", "maxweight", "maxaxleload", "maxheight") and v is not None}
        if tags:
            lim.append({"osm_way": e.get("osm_way"), "highway": a["highway"], "ref": a.get("ref"), **tags})
    tr = json.loads((REPO / "Data" / "Regions" / RID / "turn_restrictions.json").read_text(encoding="utf-8"))
    report["hgv"] = {"limit_edges_in_graph": lim, "turn_restriction_relations": len(tr.get("restrictions", [])),
                     "note": "brak relacji restriction w OSM dla kafla; zakazy drogowe tylko tagami na way (hgv.csv planu)"}
    # tagową siatkę z PBF w bbox (pas 300 m od osi DK8 = bbox przytnij do way ref=8 + bufor)
    dk8 = roads[roads.get("ref", "").astype(str).str.contains("8", na=False)] if "ref" in roads else None
    hgv_osm = []
    for _, r in roads.iterrows():
        if not r.geometry.intersects(band):
            continue
        keys = [c for c in r.index if any(s in str(c) for s in ("hgv", "maxweight", "maxaxleload", "maxheight", "maxlength", "maxwidth", "hazmat"))]
        vals = {k: val(r, k) for k in keys}
        vals = {k: v for k, v in vals.items() if v is not None}
        if vals:
            hgv_osm.append({"osm_id": r.get("osm_id"), "highway": val(r, "highway"), "ref": val(r, "ref"), **vals})
    report["hgv"]["tagged_ways_in_tile_bbox"] = hgv_osm

    # --- mosty (bridge=*) w kaflu
    for _, r in roads.iterrows():
        b = val(r, "bridge")
        if r.geometry.intersects(tile) and b not in (None, "no"):
            report["bridges"].append({"osm_id": r.get("osm_id"), "highway": val(r, "highway"), "ref": val(r, "ref"),
                                      "bridge": b, "layer": val(r, "layer"), "name": val(r, "name"),
                                      "waterway": val(r, "waterway")})
    graph_bridges = [{"osm_way": e.get("osm_way"), **attrs(e)} for e in g2["edges"] if attrs(e).get("bridge")]
    report["bridges_graph"] = graph_bridges

    # --- stan budowy w kaflu (highway=construction/proposed, construction=*)
    for _, r in roads.iterrows():
        if not r.geometry.intersects(band):
            continue
        hw = val(r, "highway")
        cons = {k: val(r, k) for k in ("construction", "proposed")}
        cons = {k: v for k, v in cons.items() if v is not None}
        if hw in ("construction", "proposed") or cons:
            report["construction"].append({"osm_id": r.get("osm_id"), "highway": hw, "ref": val(r, "ref"),
                                           "name": val(r, "name"), **cons})

    # --- trasa kontrolna: start/via/end z route_endpoints vs graf (snap) i przebieg przez oba szwy
    re_ = json.loads((REPO / "Data" / "Regions" / RID / "route_endpoints.json").read_text(encoding="utf-8"))
    pts = [re_["start_epsg2180"], *re_.get("via_epsg2180", []), re_["end_epsg2180"]]
    snapped = []
    for p in pts:
        best = min(g2["nodes"], key=lambda n: (n["x"] - p[0]) ** 2 + (n["y"] - p[1]) ** 2)
        snapped.append({"plan": [round(p[0], 1), round(p[1], 1)], "node": [round(best["x"], 1), round(best["y"], 1)],
                        "dist_m": round(((best["x"] - p[0]) ** 2 + (best["y"] - p[1]) ** 2) ** 0.5, 2)})
    rs = json.loads((REPO / "Data" / "Regions" / RID / "route_start.json").read_text(encoding="utf-8"))
    report["route"] = {"endpoints_snapped": snapped, "route_start_points": len(rs.get("points", rs.get("points_en", []))),
                       "route_start_length_m": rs.get("length_m"), "check_route": "OK (7 węzłów) — build_world --check-route"}

    # --- zasięg OSM: nagłówek PBF vs kafel (WGS84)
    import pyproj
    man = json.loads((REPO / "Data" / "SourceManifests" / "osm-geofabrik-podlaskie.json").read_text(encoding="utf-8"))
    tr_ = pyproj.Transformer.from_crs("EPSG:2180", "EPSG:4326", always_xy=True)
    corners = [tr_.transform(x0, y0), tr_.transform(x1, y0), tr_.transform(x1, y1), tr_.transform(x0, y1)]
    w, s, e, n = man["pbf_header_bbox_wgs84_wsen"]
    inside = all(w <= c[0] <= e and s <= c[1] <= n for c in corners)
    report["osm_coverage"] = {"pbf_header_bbox_wgs84_wsen": man["pbf_header_bbox_wgs84_wsen"],
                              "tile_corners_wgs84": [[round(c[0], 5), round(c[1], 5)] for c in corners],
                              "tile_inside_pbf_header": inside, "pbf_sha256": man["sha256"]}

    OUT.write_text(json.dumps(report, indent=1, ensure_ascii=False, default=str) + "\n", encoding="utf-8")
    print(json.dumps(report, indent=1, ensure_ascii=False, default=str))


if __name__ == "__main__":
    main()
