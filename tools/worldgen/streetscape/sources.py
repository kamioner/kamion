"""Streetscape source data for a region tile: paved areas, street furniture hints, vegetation, fences.

Read once from the raw OSM extract (Geofabrik, ODbL) and the county BDOT10k GeoPackage (GUGiK) and
written to Data/Regions/<id>/generated/streetscape_sources.json (small, committed) so the streetscape
generator is reproducible without the raw files. Coordinates: EPSG:2180, 2 decimals.

OSM (© OpenStreetMap contributors, ODbL 1.0):
  areas  amenity=parking, area:highway=*, highway=* + area=yes, landuse=* (industrial, commercial,
         retail, grass), leisure, natural=wood/scrub
  ways   barrier=* (fence, wall, guard_rail, hedge, retaining_wall, kerb, jersey_barrier),
         natural=tree_row, highway=footway/cycleway/path (for set-back sidewalks)
  nodes  highway=street_lamp|traffic_signals|bus_stop|crossing|give_way|stop|speed_camera,
         traffic_sign=*, natural=tree, barrier=gate|lift_gate|bollard, power=pole|tower,
         man_made=street_cabinet, emergency=fire_hydrant, amenity=* (bench, waste_basket, bicycle_parking, ...)
BDOT10k (GUGiK, version 2024-09-23):
  OT_PTPL_A plac (MATERIALNAWIERZCHNI), OT_KUKO_A parking / fuel station, OT_PTKM_A road land,
  OT_SKRP_L footpaths/cycle paths (aleja lub pasaż, droga dla rowerów), OT_OIKM_L noise barriers,
  OT_OIKM_P bus/tram stops, OT_OIPR_P single trees / shrub clumps, OT_OIPR_L tree rows,
  OT_PTLZ_A forest (KATEGORIA iglasty/liściasty/mieszany), OT_PTTR_A grassland, OT_PTNZ_A unbuilt land,
  OT_PTZB_A built-up land (RODZAJ), OT_BUUO_L retaining walls, OT_BUWT_P poles/masts, OT_SULN_L power lines.
"""

from __future__ import annotations

import json
import math
from pathlib import Path

import numpy as np
import shapely
from shapely import wkb

SCHEMA = "truck-sim-pl/streetscape-sources/2"
REPO = Path(__file__).resolve().parents[3]

OSM_NODE_KEYS = {
    "public_transport": {"stop_position"},  # actual on-road stops, not platform/shelter projection (ADR0099)
    "highway": {"street_lamp", "traffic_signals", "bus_stop", "crossing", "give_way", "stop", "speed_camera",
                "milestone"},
    "barrier": {"gate", "lift_gate", "bollard", "swing_gate", "sliding_gate", "toll_booth", "block"},
    "natural": {"tree"},
    "power": {"pole", "tower"},
    "man_made": {"street_cabinet", "flagpole", "mast", "advertising"},
    "amenity": {"bench", "waste_basket", "parking_entrance", "post_box", "recycling", "vending_machine", "bicycle_parking"},
    "emergency": {"fire_hydrant"},
    "advertising": None,
    "traffic_sign": None,
    # restriction nodes on a way (hgv=no -> B-5 sign, roadgraph propagates the tags to edges)
    "hgv": {"no", "destination", "delivery"},
    "maxgvweightrating:hgv": None,
}
OSM_WAY_KEYS = {
    "barrier": None,
    "natural": {"tree_row"},
    "man_made": {"embankment"},
    "power": {"line", "minor_line"},
}
OSM_AREA_KEYS = {
    "amenity": {"parking", "fuel", "loading_dock"},
    "area:highway": None,
    "landuse": {"industrial", "commercial", "retail", "grass", "construction", "brownfield", "garages"},
    "natural": {"wood", "scrub", "grassland"},
    "leisure": {"park", "pitch", "playground"},
    "highway": None,           # only with area=yes
    "parking": None,
}
FURNITURE_NODE_KEYS = {
    "man_made": {"street_cabinet"},
    "emergency": {"fire_hydrant"},
    "amenity": {"bicycle_parking"},
}
KEEP_TAGS = ("amenity", "area:highway", "landuse", "natural", "leisure", "highway", "parking", "surface", "name",
             "barrier", "fence_type", "material", "colour", "height", "traffic_sign", "direction", "traffic_signals",
             "crossing", "power", "man_made", "operator", "access", "area", "access", "support", "lamp_mount",
             "light:count", "maxspeed", "ref", "shelter", "bench", "bin", "public_transport", "covered", "leaf_type",
             "genus", "species", "leaf_cycle", "denotation", "layer", "location", "advertising", "wall", "bus",
             "cables", "voltage", "circuits", "line", "emergency", "fire_hydrant:type", "street_cabinet", "bicycle_parking",
             # ADR 0279 P1 (D25): value of B-18 (node maxweight, e.g. Knyszyn osm:node/3047681870 maxweight=10 in the
             # OSM API 2026-11-16) and the direction key signs_route.osm_signs already reads
             "maxweight", "maxheight", "traffic_sign:direction",
             # restriction nodes (hgv=no / maxgvweightrating:hgv -> B-5, roadgraph.build edge propagation)
             "hgv", "maxgvweightrating:hgv", "maxgvweightrating:hgv:conditional", "source:maxgvweightrating:hgv",
             "agricultural", "goods", "side")

BDOT_LAYERS = {
    "OT_PTPL_A": ("MATERIALNAWIERZCHNI",), "OT_KUKO_A": ("RODZAJ",), "OT_PTKM_A": (),
    "OT_SKRP_L": ("RODZAJ", "MATERIALNAWIERZCHNI", "SZEROKOSC"), "OT_OIKM_L": ("RODZAJ",),
    "OT_OIKM_P": ("RODZAJ", "NAZWA"), "OT_OIPR_P": ("RODZAJ",), "OT_OIPR_L": ("RODZAJ",),
    "OT_PTLZ_A": ("RODZAJ", "KATEGORIA"), "OT_PTTR_A": ("RODZAJ",), "OT_PTNZ_A": ("RODZAJ",),
    "OT_PTZB_A": ("RODZAJ",), "OT_BUUO_L": ("RODZAJ",), "OT_BUWT_P": ("RODZAJ", "WYSOKOSC"),
    "OT_SULN_L": ("RODZAJ",), "OT_PTRK_A": ("RODZAJ",),
}


def _round_geom(g):
    if g.geom_type == "Point":
        return {"type": "Point", "coordinates": [round(g.x, 2), round(g.y, 2)]}
    if g.geom_type == "LineString":
        return {"type": "LineString", "coordinates": [[round(x, 2), round(y, 2)] for x, y in g.coords]}
    if g.geom_type == "Polygon":
        return {"type": "Polygon", "coordinates": [[[round(x, 2), round(y, 2)] for x, y in r.coords]
                                                  for r in [g.exterior, *g.interiors]]}
    raise ValueError(g.geom_type)


def _parts(g):
    if g.is_empty:
        return []
    if hasattr(g, "geoms"):
        out = []
        for p in g.geoms:
            out += _parts(p)
        return out
    return [g]


def _tags(t) -> dict:
    return {k: t.get(k) for k in KEEP_TAGS if t.get(k) is not None}


def _match(t, spec) -> bool:
    for k, vals in spec.items():
        v = t.get(k)
        if v is None:
            continue
        if k == "highway" and spec is OSM_AREA_KEYS and t.get("area") != "yes":
            continue
        if vals is None or v in vals:
            return True
    return False


def _osm_way_points(way):
    pts = []
    for node in way.nodes:
        try:
            loc = node.location
            if not loc.valid():
                return []
            pts.append((loc.lon, loc.lat))
        except Exception as exc:
            if type(exc).__name__ == "InvalidLocationError":
                return []
            raise
    return pts


def _clip_osm_way(way_id: int, tags: dict, line, tile, *, directed=False) -> list[dict]:
    if not line.intersects(tile):
        return []
    out = []
    for k, part in enumerate(_parts(line.intersection(tile))):
        if part.geom_type == "LineString" and part.length >= 0.5:
            if directed and line.project(shapely.Point(part.coords[0])) > line.project(shapely.Point(part.coords[-1])):
                part = part.reverse()
            out.append({"osm_way": way_id, "part": k, "tags": tags, "geometry": _round_geom(part.simplify(0.1))})
    return out


def extract_osm(bbox, pbf: Path, *, node_keys=None, parking_only=False) -> dict:
    import osmium
    from pyproj import Transformer
    tr = Transformer.from_crs("EPSG:4326", "EPSG:2180", always_xy=True)
    inv = Transformer.from_crs("EPSG:2180", "EPSG:4326", always_xy=True)
    lo = inv.transform(bbox[0] - 50, bbox[1] - 50)
    hi = inv.transform(bbox[2] + 50, bbox[3] + 50)
    ll_box = shapely.box(*lo, *hi)
    tile = shapely.box(*bbox)

    def proj(g):
        return shapely.transform(g, lambda xy: np.column_stack(tr.transform(xy[:, 0], xy[:, 1])))

    nodes, ways, areas, parking_ways = [], [], [], []
    kerbs = []
    fp = osmium.FileProcessor(str(pbf))
    if parking_only:
        keys = ["highway", "barrier"]
        fp = fp.with_locations().with_filter(osmium.filter.EntityFilter(osmium.osm.WAY))
    elif node_keys is None:
        node_spec = OSM_NODE_KEYS
        keys = sorted(set(node_spec) | set(OSM_WAY_KEYS) | set(OSM_AREA_KEYS))
        wkbf = osmium.geom.WKBFactory()
        fp = fp.with_locations().with_areas(osmium.filter.KeyFilter(*OSM_AREA_KEYS.keys()))
    else:
        node_spec = node_keys
        keys = sorted(node_spec)
        fp = fp.with_filter(osmium.filter.EntityFilter(osmium.osm.NODE))
    fp = fp.with_filter(osmium.filter.KeyFilter(*keys))
    for obj in fp:
        t = obj.tags
        if obj.is_node():
            loc = obj.location
            if not loc.valid() or not (lo[0] <= loc.lon <= hi[0] and lo[1] <= loc.lat <= hi[1]):
                continue
            if not _match(t, node_spec):
                continue
            g = proj(shapely.Point(loc.lon, loc.lat))
            if tile.contains(g):
                nodes.append({"osm_node": obj.id, "tags": _tags(t), "geometry": _round_geom(g)})
        elif obj.is_way():
            normal = not parking_only and _match(t, OSM_WAY_KEYS)
            parking_tags = {k: v for k, v in t if k.startswith("parking:")} if t.get("highway") else {}
            kerb = (t.get("barrier") == "kerb" and t.get("layer", "0") == "0"
                    and t.get("bridge", "no") == t.get("tunnel", "no") == "no")
            if not normal and not parking_tags and not kerb:
                continue
            pts = _osm_way_points(obj)
            if len(pts) < 2:
                continue
            line = shapely.LineString(pts)
            if line.intersects(ll_box):
                local = proj(line)
                if kerb:
                    kerbs.extend(g for g in _parts(local.intersection(tile)) if g.geom_type == "LineString")
                if normal:
                    ways.extend(_clip_osm_way(obj.id, _tags(t), local, tile))
                if parking_tags:
                    if "half_on_kerb" in parking_tags.values():
                        parking_tags.update((k, v) for k, v in t if k.startswith("sidewalk"))
                    grade = {k: t[k] for k in ("bridge", "tunnel") if k in t}
                    parking_ways.extend(_clip_osm_way(obj.id, {**_tags(t), **parking_tags, **grade},
                                                     local, tile, directed=True))
        elif obj.is_area():
            if not _match(t, OSM_AREA_KEYS):
                continue
            try:
                g = wkb.loads(wkbf.create_multipolygon(obj), hex=True)
            except Exception:
                continue
            if not g.intersects(ll_box):
                continue
            g = shapely.make_valid(proj(g)).intersection(tile)
            for k, part in enumerate(_parts(g)):
                if part.geom_type == "Polygon" and part.area >= 4.0:
                    areas.append({"osm_id": obj.orig_id(), "osm_type": "way" if obj.from_way() else "relation",
                                  "part": k, "tags": _tags(t), "geometry": _round_geom(part.simplify(0.1))})
    if kerbs:
        tree = shapely.STRtree(kerbs)
        for way in parking_ways:
            if "half_on_kerb" in way["tags"].values():
                axis = shapely.LineString(way["geometry"]["coordinates"])
                ids = tree.query(axis, predicate="dwithin", distance=14.0)  # roadside_parking ray
                way["kerbs"] = [_round_geom(kerbs[i]) for i in sorted(ids)]
    key = (lambda d: (d.get("osm_type", ""), d.get("osm_id", d.get("osm_way", d.get("osm_node"))), d.get("part", 0)))
    data = {"nodes": sorted(nodes, key=key), "ways": sorted(ways, key=key), "areas": sorted(areas, key=key)}
    if node_keys is None:
        data["parking_ways"] = sorted(parking_ways, key=key)
    return data


def extract_bdot(bbox, gpkg_zip: Path, gdir: Path) -> dict:
    import pyogrio
    import sys
    sys.path.insert(0, str(REPO / "tools" / "worldgen"))
    from build_region import extract_from_zip
    tile = shapely.box(*bbox)
    out = {}
    for layer, cols in BDOT_LAYERS.items():
        try:
            gp = extract_from_zip(gpkg_zip, f"__{layer}.gpkg", gdir)
        except StopIteration:      # ADR 0204: a powiat without objects of a class ships no file for it (2008: OIKM_L)
            out[layer] = []
            continue
        df = pyogrio.read_dataframe(gp, bbox=bbox)
        df = df.sort_values("LOKALNYID").reset_index(drop=True)
        feats = []
        for r in df.itertuples():
            g = shapely.make_valid(r.geometry).intersection(tile)
            props = {}
            for c in cols:
                v = getattr(r, c, None)
                if v is None or (isinstance(v, float) and math.isnan(v)):
                    continue
                props[c.lower()] = v.item() if hasattr(v, "item") else v
            for k, part in enumerate(_parts(g)):
                if part.geom_type not in ("Point", "LineString", "Polygon"):
                    continue
                if part.geom_type == "Polygon" and part.area < 2.0:
                    continue
                if part.geom_type != "Point":
                    part = part.simplify(0.1)
                feats.append({"id": f"{r.LOKALNYID}:{k}", "props": props, "geometry": _round_geom(part)})
        out[layer] = feats
    return out


def extract(region: dict) -> dict:
    import sys
    sys.path.insert(0, str(REPO / "tools" / "worldgen"))
    from build_region import manifest_files
    from fetch_osm import download
    b = region["bbox"]
    bbox = (b["xmin"], b["ymin"], b["xmax"], b["ymax"])
    t = region["teryt_powiat"]
    z = manifest_files(f"gugik-bdot10k-{t}")[0]
    gdir = REPO / "Data" / "raw" / "gugik" / f"bdot10k-{t}" / "gpkg"
    bdot = extract_bdot(bbox, z, gdir)
    extra = region.get("teryt_powiat_extra") or []
    for tx in extra:                 # ADR 0208: tile across a powiat boundary - every powiat's package, merged by id
        more = extract_bdot(bbox, manifest_files(f"gugik-bdot10k-{tx}")[0],
                            REPO / "Data" / "raw" / "gugik" / f"bdot10k-{tx}" / "gpkg")
        for layer, feats in more.items():
            seen = {f["id"] for f in bdot[layer]}
            bdot[layer] = sorted(bdot[layer] + [f for f in feats if f["id"] not in seen], key=lambda f: f["id"])
        t = ", ".join([t, tx])
    return {"schema": SCHEMA, "crs": "EPSG:2180", "bbox": list(bbox),
            "license": {"osm": "ODbL 1.0, © OpenStreetMap contributors",
                        "bdot10k": "GUGiK BDOT10k (powiat %s), free use, art. 40a ust. 2 pkt 1 Pgik" % t},
            "osm": extract_osm(bbox, download()), "bdot10k": bdot}


def write(region_id: str, data: dict) -> Path:
    p = REPO / "Data" / "Regions" / region_id / "generated" / "streetscape_sources.json"
    p.write_text(json.dumps(data, ensure_ascii=False, sort_keys=True, separators=(",", ":")) + "\n",
                 encoding="utf-8", newline="\n")
    return p


def load(region_id: str) -> dict:
    p = REPO / "Data" / "Regions" / region_id / "generated" / "streetscape_sources.json"
    return json.loads(p.read_text(encoding="utf-8"))


def to_shape(g: dict):
    return shapely.geometry.shape(g)


def extract_osm_power_ways_by_bboxes(bboxes: dict[str, tuple[float, float, float, float]], pbf: Path | None = None) -> dict[str, list[dict]]:
    """Extract OSM power=line|minor_line ways clipped to each bbox in a single PBF pass."""
    import sys
    import osmium
    from pyproj import Transformer
    if pbf is None:
        sys.path.insert(0, str(REPO / "tools" / "worldgen"))
        from fetch_osm import download
        pbf = download()
    tr = Transformer.from_crs("EPSG:4326", "EPSG:2180", always_xy=True)
    boxes = {rid: shapely.box(*b) for rid, b in bboxes.items()}
    out = {rid: [] for rid in bboxes}

    class _PowerHandler(osmium.SimpleHandler):
        def way(self, w):
            pw = w.tags.get("power")
            if pw not in ("line", "minor_line"):
                return
            pts = _osm_way_points(w)
            if len(pts) < 2:
                return
            lons, lats = zip(*pts)
            xs, ys = tr.transform(lons, lats)
            ls = shapely.LineString(np.column_stack([xs, ys]))
            tags = _tags(w.tags)
            for rid, tile in boxes.items():
                out[rid].extend(_clip_osm_way(w.id, tags, ls, tile))

    _PowerHandler().apply_file(str(pbf), locations=True)
    key = lambda d: (d["osm_way"], d["part"])
    return {rid: sorted(ws, key=key) for rid, ws in out.items()}


def refresh_power_ways(region: dict, data: dict) -> dict:
    """Merge freshly extracted OSM power=line|minor_line ways into an existing streetscape_sources dict."""
    b = region["bbox"]
    bbox = (b["xmin"], b["ymin"], b["xmax"], b["ymax"])
    rid = region["id"]
    pw = extract_osm_power_ways_by_bboxes({rid: bbox})[rid]
    ways = [w for w in data["osm"]["ways"] if w["tags"].get("power") not in ("line", "minor_line")] + pw
    ways.sort(key=lambda d: (d.get("osm_type", ""), d.get("osm_way", 0), d.get("part", 0)))
    return {**data, "schema": SCHEMA, "osm": {**data["osm"], "ways": ways}}


def refresh_furniture_nodes(region: dict, data: dict, pbf: Path) -> dict:
    """Update B-008 OSM inputs while retaining unrelated OSM and BDOT entries."""
    b = region["bbox"]
    bbox = (b["xmin"], b["ymin"], b["xmax"], b["ymax"])
    fresh = extract_osm(bbox, pbf, node_keys=FURNITURE_NODE_KEYS)["nodes"]
    nodes = {nd["osm_node"]: nd for nd in data["osm"]["nodes"]
             if not _match(nd["tags"], FURNITURE_NODE_KEYS)}
    nodes.update((nd["osm_node"], nd) for nd in fresh)
    return {**data, "osm": {**data["osm"], "nodes": [nodes[k] for k in sorted(nodes)]}}


def main():
    import argparse
    import sys
    sys.path.insert(0, str(REPO / "tools" / "worldgen"))
    from roads import pipeline
    ap = argparse.ArgumentParser(description="Extract or refresh streetscape_sources.json")
    mode = ap.add_mutually_exclusive_group()
    mode.add_argument("--refresh-power", action="store_true", help="Refresh OSM power ways in existing files")
    mode.add_argument("--refresh-furniture", action="store_true", help="Refresh cabinet, hydrant and bicycle parking nodes")
    mode.add_argument("--refresh-parking", action="store_true", help="Refresh OSM roadside parking ways only")
    ap.add_argument("--regions", nargs="*")
    a = ap.parse_args()
    rids = a.regions or sorted(d.name for d in pipeline.REGIONS.iterdir() if (d / "region.yaml").exists())
    if a.refresh_furniture:
        from fetch_osm import download
        pbf = download()
        for rid in rids:
            path = pipeline.REGIONS / rid / "generated" / "streetscape_sources.json"
            if path.exists():
                write(rid, refresh_furniture_nodes(pipeline.load_region(rid), load(rid), pbf))
    elif a.refresh_parking:
        from fetch_osm import download
        pbf = download()
        for rid in rids:
            data = load(rid)
            data["osm"]["parking_ways"] = extract_osm(data["bbox"], pbf, parking_only=True)["parking_ways"]
            write(rid, data)
    elif a.refresh_power:
        regs = {rid: pipeline.load_region(rid) for rid in rids
                if (pipeline.REGIONS / rid / "generated" / "streetscape_sources.json").exists()}
        bboxes = {rid: (r["bbox"]["xmin"], r["bbox"]["ymin"], r["bbox"]["xmax"], r["bbox"]["ymax"])
                  for rid, r in regs.items()}
        pw_map = extract_osm_power_ways_by_bboxes(bboxes)
        for rid, r in regs.items():
            data = load(rid)
            ways = [w for w in data["osm"]["ways"] if w["tags"].get("power") not in ("line", "minor_line")] + pw_map[rid]
            ways.sort(key=lambda d: (d.get("osm_type", ""), d.get("osm_way", 0), d.get("part", 0)))
            write(rid, {**data, "schema": SCHEMA, "osm": {**data["osm"], "ways": ways}})


if __name__ == "__main__":
    main()
