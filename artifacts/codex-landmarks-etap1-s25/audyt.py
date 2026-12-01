"""Read-only inventory of recognisable objects near the Stage 1 road axes."""
import csv
import hashlib
import json
from pathlib import Path

import osmium
import yaml
from pyproj import Transformer
from shapely import make_valid, transform, wkb
from shapely.geometry import LineString, Point, Polygon, box
from shapely.ops import unary_union

OUT = Path(__file__).resolve().parent
REGIONS = Path("Data/Regions")
TAGS = ("historic", "tourism", "amenity", "man_made", "bridge", "landmark",
        "building", "highway", "ref", "power", "tower:type", "height",
        "layer", "denomination", "site_type", "place", "waterway")
WORSHIP = {"church", "chapel", "cathedral", "synagogue", "mosque"}
STRUCTURES = {"tower", "water_tower", "chimney", "mast", "bridge", "windmill",
              "lighthouse", "obelisk", "silo", "works", "watermill"}
PUBLIC_AMENITIES = {"place_of_worship", "monastery"}
RADIUS_M = 350  # WORKING_VALUE, candidate search radius
TILE_MARGIN_M = 150  # WORKING_VALUE, include objects just outside the corridor tiles


def main():
    with Path("Data/Plans/d67-etap1/queue.csv").open(newline="", encoding="utf-8-sig") as file:
        tiles = {row["tile"] for row in csv.DictReader(file)}
    tiles.add("tykocin")
    bounds = {}
    for tile in sorted(tiles):
        bbox = yaml.safe_load((REGIONS / tile / "region.yaml").read_text(encoding="utf-8"))["bbox"]
        bounds[tile] = box(bbox["xmin"], bbox["ymin"], bbox["xmax"], bbox["ymax"])
    search = unary_union(list(bounds.values())).buffer(TILE_MARGIN_M)
    project = Transformer.from_crs(4326, 2180, always_xy=True).transform
    unproject = Transformer.from_crs(2180, 4326, always_xy=True).transform
    lon0, lat0, lon1, lat1 = transform(search, unproject, interleaved=False).bounds
    manifest = json.loads(Path("Data/SourceManifests/osm-geofabrik-podlaskie.json").read_text(encoding="utf-8"))
    pbf = Path(manifest["local_path"])
    with pbf.open("rb") as file:
        digest = hashlib.file_digest(file, "sha256").hexdigest()
    if digest != manifest["sha256"]:
        raise ValueError(f"Unexpected PBF SHA-256: {digest}")

    def in_window(lon, lat):
        return lon0 <= lon <= lon1 and lat0 <= lat <= lat1

    def candidate(t):
        return (
            any(key in t and t[key] != "no" for key in ("historic", "tourism", "landmark", "bridge"))
            or t.get("building") in WORSHIP or t.get("amenity") in PUBLIC_AMENITIES
            or t.get("man_made") in STRUCTURES or t.get("power") == "tower"
            or t.get("highway") in {"services", "rest_area"}
            or t.get("place") == "village"
        )

    def route(t):
        return bool(t.get("highway") and set(t.get("ref", "").split(";")) & {"669", "678", "S8", "671"})

    features = {}
    axes = {}
    factory = osmium.geom.WKBFactory()

    def record(osm_id, t, geom):
        if route(t):
            axes[osm_id] = (t["ref"], geom)
        if candidate(t) and geom.intersects(search):
            tags = {key: t[key] for key in TAGS if key in t}
            public = (
                t.get("amenity") in PUBLIC_AMENITIES or t.get("building") in WORSHIP
                or t.get("place") == "village" or "historic" in t
                or t.get("highway") in {"rest_area", "services"}
            )
            if public and not any(k in t for k in ("brand", "shop", "operator")) and "name" in t:
                tags["name"] = t["name"]
            features[osm_id] = (tags, geom)

    class Grab(osmium.SimpleHandler):
        def node(self, node):
            lon, lat = node.location.lon, node.location.lat
            if in_window(lon, lat) and candidate(node.tags):
                record(f"n{node.id}", node.tags, Point(project(lon, lat)))

        def way(self, way):
            t = way.tags
            if not (route(t) or candidate(t)):
                return
            coords = [(n.lon, n.lat) for n in way.nodes if n.location.valid()]
            if len(coords) < 2:
                return
            lons, lats = zip(*coords)
            if max(lons) < lon0 or min(lons) > lon1 or max(lats) < lat0 or min(lats) > lat1:
                return
            xy = [project(*coord) for coord in coords]
            geom = LineString(xy)
            if len(xy) >= 4 and xy[0] == xy[-1] and (not t.get("highway") or t.get("area") == "yes"):
                geom = make_valid(Polygon(xy))
            record(f"w{way.id}", t, geom)

        def area(self, area):
            if area.from_way() or not candidate(area.tags):
                return
            try:
                geom = wkb.loads(factory.create_multipolygon(area), hex=True)
            except (RuntimeError, ValueError):
                return
            if geom.intersects(box(lon0, lat0, lon1, lat1)):
                record(f"r{area.orig_id()}", area.tags, transform(geom, project, interleaved=False))

    Grab().apply_file(str(pbf), locations=True)
    by_tile = {}
    for tile, bbox in bounds.items():
        refs = {"669", "678"} if tile == "dw669-wiadukt" else {"669"} if tile.startswith("dw669") else {"S8", "671"} if tile in {"s8-11", "s8-12"} else {"S8"} if tile.startswith("s8-") else {"671"}
        clipped = [(way, ref, geom.intersection(bbox)) for way, (ref, geom) in axes.items()
                   if refs.intersection(ref.split(";")) and geom.intersects(bbox)]
        by_tile[tile] = [(way, ref, geom) for way, ref, geom in clipped if geom.length]
    rows = []
    for osm_id, (tags, geom) in features.items():
        center = geom.centroid
        for tile, bbox in bounds.items():
            if not geom.intersects(bbox.buffer(TILE_MARGIN_M)) or not by_tile[tile]:
                continue
            distance, way, ref = min((geom.distance(axis), way, ref) for way, ref, axis in by_tile[tile])
            if distance <= RADIUS_M or tags.get("place") == "village":
                lon, lat = unproject(center.x, center.y)
                rows.append(dict(tile=tile, osm_id=osm_id, x=round(center.x, 1),
                                 y=round(center.y, 1), lat=round(lat, 6), lon=round(lon, 6),
                                 distance_m=round(distance, 1), axis_way=way, axis_ref=ref,
                                 in_tile=bbox.covers(center), tags=json.dumps(tags, ensure_ascii=False)))
    rows.sort(key=lambda r: (r["tile"], r["distance_m"], r["osm_id"]))
    with (OUT / "osm-kandydaci.csv").open("w", newline="", encoding="utf-8") as file:
        writer = csv.DictWriter(file, fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)
    print(f"{len(bounds)} tiles; {len(rows)} tile-object matches; "
          f"{len({r['osm_id'] for r in rows})} unique OSM IDs; SHA-256 {digest}")


if __name__ == "__main__":
    main()
