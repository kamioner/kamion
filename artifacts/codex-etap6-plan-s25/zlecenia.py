"""Place przy osi z lokalnego OSM. Punkt wewnątrz obrysu służy wyłącznie do rekonesansu."""
import csv
import json
from pathlib import Path
import osmium
from shapely.geometry import LineString, Polygon
from pyproj import Transformer

root = Path(__file__).resolve().parents[2]
route = next(r for r in json.loads((root/"artifacts/codex-road-synthesis-s25/pomiary.json").read_text("utf8"))["routes"] if r["label"]=="DW670")
line = LineString(route["point_chain"])
project = Transformer.from_crs(4326,2180,always_xy=True).transform
rows = []
for way in osmium.FileProcessor(root/"Data/raw/osm/podlaskie-261108.osm.pbf").with_locations().with_filter(osmium.filter.EntityFilter(osmium.osm.WAY)).with_filter(osmium.filter.TagFilter(("landuse","farmyard"),("landuse","industrial"))):
    if not way.is_closed() or len(way.nodes)<4:
        continue
    first = way.nodes[0]
    if not 22.4 < first.lon < 23.3 or not 53.38 < first.lat < 53.65:
        continue
    poly = Polygon([project(n.lon,n.lat) for n in way.nodes])
    p = poly.representative_point()
    if p.distance(line) <= 500:
        rows.append((round(line.project(p)),way.id,way.tags["landuse"],round(p.x,1),round(p.y,1),round(p.distance(line)), "UNVERIFIED"))
with (root/"Data/Plans/d67-etap6/zlecenia.csv").open("w",encoding="utf8",newline="") as f:
    w=csv.writer(f,lineterminator="\n")
    w.writerow("od_startu_m osm_way typ E N od_osi_m wjazd_HGV".split())
    w.writerows(sorted(rows))
