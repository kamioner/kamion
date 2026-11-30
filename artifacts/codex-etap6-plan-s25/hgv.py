"""Tagi HGV na osi syntezy i jej dojazdach w pasie 100 m (WORKING_VALUE)."""
import csv
import json
from pathlib import Path

import osmium
from pyproj import Transformer
from shapely.geometry import LineString, Point

root = Path(__file__).resolve().parents[2]
data = json.loads((root/"artifacts/codex-road-synthesis-s25/pomiary.json").read_text(encoding="utf8"))
axis = LineString(next(r for r in data["routes"] if r["label"] == "DW670")["point_chain"])
to_xy = Transformer.from_crs(4326,2180,always_xy=True).transform
pbf = root/"Data/raw/osm/podlaskie-261108.osm.pbf"
rows = []
for obj in osmium.FileProcessor(pbf).with_locations():
    if obj.is_relation():
        continue
    tags = [(t.k,t.v) for t in obj.tags if t.k.split(":")[0] in {"maxheight","maxweight","hgv","maxaxleload","maxlength","maxwidth","goods","hazmat","access","motor_vehicle"}]
    if not tags:
        continue
    if obj.is_node():
        geom = Point(to_xy(obj.lon,obj.lat))
    elif obj.tags.get("highway") and len(obj.nodes) >= 2:
        geom = LineString([to_xy(n.lon,n.lat) for n in obj.nodes])
    else:
        continue
    distance = axis.distance(geom)
    if distance <= 100:
        for k,v in tags:
            rows.append((obj.type_str(),obj.id,obj.tags.get("ref",""),k,v,round(distance,2)))
with (root/"Data/Plans/d67-etap6/hgv.csv").open("w",encoding="utf8",newline="") as out:
    writer = csv.writer(out,lineterminator="\n")
    writer.writerow(["typ","osm_id","ref","tag","wartość","odległość_od_osi_m"])
    writer.writerows(rows)

