"""Szuka railway=* w PBF w bbox kafla dk65-grajewo-12 (pickle nie ma warstwy kolei)."""
import sys

from pyproj import Transformer
from shapely.geometry import LineString, box

try:
    import osmium
except ImportError:
    print("osmium missing")
    sys.exit(2)

BBOX = (736011, 632063, 738059, 634111)
tr = Transformer.from_crs("EPSG:4326", "EPSG:2180", always_xy=True)
tile = box(*BBOX).buffer(50)
PBF = "Data/raw/osm/podlaskie-261108.osm.pbf"


class H(osmium.SimpleHandler):
    def __init__(self):
        super().__init__()
        self.hits = []

    def way(self, w):
        railway = w.tags.get("railway")
        if not railway:
            return
        coords = []
        try:
            for n in w.nodes:
                if n.location.valid():
                    x, y = tr.transform(n.location.lon, n.location.lat)
                    coords.append((x, y))
        except osmium.InvalidLocationError:
            return
        if len(coords) < 2:
            return
        geom = LineString(coords)
        if geom.intersects(tile):
            self.hits.append((w.id, railway, w.tags.get("name"), round(geom.intersection(tile).length, 1)))


h = H()
h.apply_file(PBF)
print("railway ways intersecting tile+50m:", len(h.hits))
for row in h.hits:
    print("  way", row)
