"""Read the cached Geofabrik extract and return Białystok layers as GeoDataFrames in EPSG:2180.

Layers:
  roads       – highway=* ways (LineString) with node ids + tags of interest
  landuse     – landuse=industrial / railway / commercial / retail / farmyard (areas)
  buildings   – building=* (areas)
  points      – highway=traffic_signals|stop|give_way|crossing|motorway_junction|mini_roundabout,
                door=loading_dock, amenity=fuel, etc. (nodes)

The parsed result is cached as GeoParquet-free pickles in Data/raw/derived/ (gitignored)
keyed by extract SHA, parser version, road/building tags and bbox.
"""

from __future__ import annotations

import hashlib
import pickle
from pathlib import Path

import geopandas as gpd
import osmium
import shapely
from shapely import wkb

from fetch_osm import REPO_ROOT, download, load_manifest
from roadgraph import SPEED_OVERRIDE_TAGS
from sources import atomic_output

WORK_CRS = "EPSG:2180"
# Białystok + ring road/S8/S19 surroundings + the DK65 corridor to Knyszyn (ADR 0203/0204), WGS84
# (lon_min, lat_min, lon_max, lat_max). The bbox is part of the cache key.
# world2-s23 (ADR 0231 ring): west to 22.60 and north to 53.50 - the old box (22.80 / 53.38) cut the tiles `monki`,
# `monki-e`, `dk65-monki-07`, `tykocin`, `dw671-tykocin-09` (their roads.graph.json came out empty or without DK65).
# The ring tiles + 600 m span lon 22.740-23.211, lat 53.087-53.426 (EPSG:2180 -> WGS84, computed from regions.py).
# D67 stages 2-6 + stage 8 (western/southern 4200 m neighbourhoods 22.19372 E / 52.96211 N) + stage 9 (Sokółka far_field ring).
BBOX_WGS84 = (22.19, 52.96, 23.65, 53.66)

ROAD_TAGS = (
    "highway", "name", "ref", "lanes", "lanes:forward", "lanes:backward", "maxspeed",
    "turn:lanes", "turn:lanes:forward", "turn:lanes:backward", "oneway", "junction",
    "surface", "bridge", "tunnel", "layer", "maxweight", "maxheight", "hgv", "goods", "toll:hgv", "access",
    "width", "sidewalk", "lit", "destination", "destination:ref", "int_ref", "service",
    # ADR 0164: truck limits (kept in sync with roadgraph.TRUCK_LIMIT_TAGS)
    "maxaxleload", "maxlength", "maxweight:hgv", "hgv:conditional", "maxgvweightrating:hgv",
    # ADR 0272: shoulder of the carriageway (kept in sync with roadgraph.SHOULDER_TAGS)
    "shoulder", "shoulder:width", "shoulder:surface",
    *SPEED_OVERRIDE_TAGS,
)
AREA_KEYS_LANDUSE = {"industrial", "railway", "commercial", "retail", "farmyard", "construction"}
POINT_KEYS = {
    "highway": {"traffic_signals", "stop", "give_way", "crossing", "motorway_junction",
                "mini_roundabout", "bus_stop", "street_lamp"},
    "door": {"loading_dock"},
    "amenity": {"fuel", "loading_dock"},
    "railway": {"level_crossing", "crossing"},
    # restriction nodes on a way (ADR 0164): hgv=no etc. govern the way forward - roadgraph.build propagates
    # them onto the edges. None = any value.
    "hgv": {"no", "destination", "delivery"},
    "maxgvweightrating:hgv": None,
}
CACHE_DIR = REPO_ROOT / "Data" / "raw" / "derived"


def _in_bbox(lon: float, lat: float, bbox=None) -> bool:
    x0, y0, x1, y1 = bbox or BBOX_WGS84
    return x0 <= lon <= x1 and y0 <= lat <= y1


# Bump when selection rules (including POINT_KEYS and AREA_KEYS_LANDUSE),
# geometry handling or output fields change for any layer. Road/building
# tag lists and bbox already have their own cache key components.
# v3: merged codex sign keys (traffic_sign/direction/maxspeed) with hgv restriction nodes; B1 fix
# (`vals is None` now means key-present). v2 caches are stale on both sides (codex fields vs broken
# hgv=None flood) — helium-przeglad-znaki-s25 B2.
PARSE_VERSION = 3


def _parse(pbf: Path, bbox=None) -> dict[str, list[dict]]:
    bbox_poly = shapely.box(*(bbox or BBOX_WGS84))
    wkbf = osmium.geom.WKBFactory()
    roads, landuse, buildings, points = [], [], [], []

    fp = (osmium.FileProcessor(str(pbf))
          .with_locations()
          .with_areas(osmium.filter.KeyFilter("landuse", "building"))
          .with_filter(osmium.filter.KeyFilter("highway", "landuse", "building", "door",
                                               "amenity", "railway", "traffic_sign",
                                               "hgv", "maxgvweightrating:hgv")))
    for obj in fp:
        if obj.is_node():
            loc = obj.location
            if not loc.valid() or not _in_bbox(loc.lon, loc.lat, bbox):
                continue
            t = obj.tags
            # vals is None means "key present with any value" (e.g. maxgvweightrating:hgv) — NOT
            # "every node"; the old `vals is None or ...` matched every KeyFilter-passing node and
            # injected 12 202 junk points (helium-przeglad-znaki-s25 B1).
            hit = [k for k, vals in POINT_KEYS.items()
                   if (k in t if vals is None else t.get(k) in vals)]
            if t.get("traffic_sign") == "maxspeed" or "B-33" in (t.get("traffic_sign") or ""):
                hit.append("traffic_sign")
            if not hit:
                continue
            points.append({
                "osm_id": obj.id, "kind": f"{hit[0]}={t.get(hit[0])}",
                **{k: t.get(k) for k in ("highway", "door", "amenity", "railway", "name", "ref",
                                         "crossing", "traffic_signals", "traffic_sign", "direction",
                                         "traffic_sign:direction", "maxspeed",
                                         # restriction-node tags kept for roadgraph.build propagation
                                         "hgv", "maxgvweightrating:hgv", "maxgvweightrating:hgv:conditional",
                                         "maxweight", "maxheight", "goods", "access", "side")},
                "geometry": shapely.Point(loc.lon, loc.lat),
            })
        elif obj.is_way():
            t = obj.tags
            if "highway" not in t:
                continue
            try:
                nodes = [(n.ref, n.location.lon, n.location.lat) for n in obj.nodes]
            except osmium.InvalidLocationError:
                continue
            if len(nodes) < 2:
                continue
            geom = shapely.LineString([(lo, la) for _, lo, la in nodes])
            if not geom.intersects(bbox_poly):
                continue
            rec = {"osm_id": obj.id, "node_ids": [n[0] for n in nodes]}
            rec.update({k: t.get(k) for k in ROAD_TAGS})
            rec["geometry"] = geom
            roads.append(rec)
        elif obj.is_area():
            t = obj.tags
            lu = t.get("landuse")
            b = t.get("building")
            if lu not in AREA_KEYS_LANDUSE and b is None:
                continue
            try:
                geom = wkb.loads(wkbf.create_multipolygon(obj), hex=True)
            except Exception:  # broken multipolygon in source data – skipped, counted by caller
                continue
            if not geom.intersects(bbox_poly):
                continue
            base = {"osm_id": obj.orig_id(), "osm_type": "way" if obj.from_way() else "relation",
                    "name": t.get("name"), "geometry": geom}
            if b is not None:
                buildings.append({**base, "building": b, "levels": t.get("building:levels"),
                                  "height": t.get("height"), "industrial": t.get("industrial"),
                                  "roof_shape": t.get("roof:shape"),          # ADR 0238 (BUILDING_TAGS: cache key)
                                  "shop": t.get("shop"), "landuse": lu})
            if lu in AREA_KEYS_LANDUSE:
                landuse.append({**base, "landuse": lu, "industrial": t.get("industrial"),
                                "operator": t.get("operator")})
    return {"roads": roads, "landuse": landuse, "buildings": buildings, "points": points}


BUILDING_TAGS = ("roof:shape",)      # building tags added after the first cache format; part of the cache key


def load_layers(bbox=None) -> dict[str, gpd.GeoDataFrame]:
    pbf = download()
    sha = load_manifest()["sha256"]
    CACHE_DIR.mkdir(parents=True, exist_ok=True)
    # the kept tag list is part of the key (ADR 0069 added destination:ref; a stale pickle silently dropped it)
    tags_key = hashlib.sha1(repr((ROAD_TAGS, BUILDING_TAGS) if BUILDING_TAGS else ROAD_TAGS).encode()).hexdigest()[:8]
    bbox_key = hashlib.sha1(repr(tuple(bbox or BBOX_WGS84)).encode()).hexdigest()[:8]
    cache = CACHE_DIR / f"bialystok_layers_{sha[:16]}_{tags_key}_{bbox_key}_v{PARSE_VERSION}.pkl"
    if cache.exists():
        raw = pickle.loads(cache.read_bytes())
    else:
        print(f"[osm_extract] parsing {pbf.name} (one-off, cached afterwards)")
        raw = _parse(pbf, bbox) if bbox else _parse(pbf)
        with atomic_output(cache) as temp, temp.open("wb") as stream:
            pickle.dump(raw, stream)
    out = {}
    for name, recs in raw.items():
        gdf = gpd.GeoDataFrame(recs, geometry="geometry", crs="EPSG:4326")
        sort_cols = [c for c in ("osm_type", "osm_id") if c in gdf.columns]
        gdf = gdf.sort_values(sort_cols).reset_index(drop=True)  # determinism
        out[name] = gdf.to_crs(WORK_CRS)
    return out


if __name__ == "__main__":
    layers = load_layers()
    for k, v in layers.items():
        print(k, len(v))
