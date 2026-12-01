"""Granice powiatów do planu poza lokalnym wycinkiem PRG."""
import json
from pathlib import Path
import osmium
from shapely import from_wkb
from shapely.ops import transform
from pyproj import Transformer

factory = osmium.geom.WKBFactory()
metric = Transformer.from_crs(4326, 2180, always_xy=True).transform
out = {}
for obj in osmium.FileProcessor("Data/raw/osm/podlaskie-261108.osm.pbf").with_areas().with_filter(osmium.filter.EntityFilter(osmium.osm.AREA)).with_filter(osmium.filter.KeyFilter("admin_level")):
    if obj.tags.get("admin_level") != "6":
        continue
    code = obj.tags.get("teryt:terc")
    if code in {"2008", "2011", "2004", "2001"}:
        out[code] = transform(metric, from_wkb(factory.create_multipolygon(obj))).wkb_hex
Path(__file__).with_name("granice.json").write_text(json.dumps(out))
print("Powiaty OSM:", sorted(out))
