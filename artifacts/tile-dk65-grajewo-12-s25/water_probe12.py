"""Szuka waterway/natural=water w PBF w bbox kafla dk65-grajewo-12 + 50 m."""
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
        t = w.tags
        if not (t.get("waterway") or t.get("natural") == "water"):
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
            self.hits.append(("way", w.id, t.get("waterway") or "natural=water", t.get("name"), round(geom.intersection(tile).length, 1)))

    def node(self, n):
        t = n.tags
        if t.get("natural") == "water" or t.get("waterway"):
            if n.location.valid():
                x, y = tr.transform(n.location.lon, n.location.lat)
                if tile.intersects(box(x - 0.5, y - 0.5, x + 0.5, y + 0.5)):
                    self.hits.append(("node", n.id, t.get("natural") or t.get("waterway"), t.get("name"), 0.0))


h = H()
h.apply_file(PBF)
print("water features intersecting tile+50m:", len(h.hits))
for row in h.hits:
    print(" ", row)
