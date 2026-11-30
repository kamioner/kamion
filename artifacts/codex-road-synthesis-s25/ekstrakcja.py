"""Odczyt lokalnego PBF do analizy korytarzy. Wynik pośredni pozostaje w artifacts."""
import json
from collections import Counter
from pathlib import Path

import osmium
from pyproj import Transformer
from shapely import wkb
from shapely.geometry import mapping

OUT = Path(__file__).parent
PBF = Path("Data/raw/osm/podlaskie-261108.osm.pbf")
TRANSFORM = Transformer.from_crs(4326, 2180, always_xy=True)
REFS = {"8", "S8", "19", "S19", "65", "676", "678", "669", "670", "671"}
AOI = (708000, 542000, 826000, 649000)
AREAS = {"industrial", "residential", "forest", "commercial", "retail"}
PLACES = {"city", "town", "village"}
KEYS = ("ref", "highway", "construction", "oneway", "junction", "hgv", "hgv:conditional",
        "maxweight", "maxweight:hgv", "maxweight:conditional", "maxheight", "maxwidth",
        "maxlength", "access", "access:conditional", "motor_vehicle", "bridge")


def categories(t):
    result = []
    if t.get("amenity") == "fuel":
        result.append("fuel")
        if t.get("fuel:HGV_diesel") == "yes" or t.get("hgv") in ("yes", "designated"):
            result.append("fuel_hgv")
    if t.get("building") == "warehouse" or t.get("industrial") in ("warehouse", "logistics"):
        result.append("warehouse")
    if t.get("man_made") == "works":
        result.append("works")
    if t.get("amenity") == "parking" and (t.get("hgv") in ("yes", "designated") or t.get("parking") == "truck"):
        result.append("truck_parking")
    return result


class Extract(osmium.SimpleHandler):
    def __init__(self):
        super().__init__()
        self.roads, self.places, self.objects, self.land = [], [], [], []
        self.boundary = None
        self.buildings = []
        self.counts = Counter()
        self.factory = osmium.geom.WKBFactory()

    def node(self, n):
        t = n.tags
        cats = categories(t) if len(t) else []
        place = t.get("place")
        if not cats and place not in PLACES:
            return
        x, y = TRANSFORM.transform(n.location.lon, n.location.lat)
        if cats and self.near(x, y):
            self.objects.append([f"n{n.id}", x, y, cats])
        if place in PLACES and t.get("name"):
            self.places.append([t["name"], place, x, y])

    @staticmethod
    def near(x, y):
        return AOI[0] <= x <= AOI[2] and AOI[1] <= y <= AOI[3]

    def way(self, way):
        t = way.tags
        refs = {ref.strip() for ref in t.get("ref", "").split(";")}
        main = bool(refs & REFS) and t.get("highway")
        cats = categories(t) if not way.is_closed() else []
        if not main and not cats:
            return
        if not all(n.location.valid() for n in way.nodes):
            self.counts["ways_missing_location"] += 1
            return
        xs, ys = TRANSFORM.transform([n.location.lon for n in way.nodes], [n.location.lat for n in way.nodes])
        if main:
            self.roads.append([way.id, {k: t[k] for k in KEYS if k in t}, list(zip([n.ref for n in way.nodes], xs, ys))])
        if cats and xs and self.near(xs[0], ys[0]):
            self.objects.append([f"w{way.id}", xs[0], ys[0], cats])

    def area(self, a):
        t = a.tags
        kind = t.get("landuse")
        if t.get("natural") == "wood":
            kind = "forest"
        name = t.get("name", "").lower()
        boundary = t.get("boundary") == "administrative" and t.get("admin_level") == "4" and "podlaskie" in name
        building = t.get("building") not in (None, "no")
        cats = categories(t)
        if not (boundary or building or kind in AREAS or cats):
            return
        try:
            geom = wkb.loads(self.factory.create_multipolygon(a), hex=True)
        except RuntimeError:
            self.counts["areas_geometry_error"] += 1
            return
        p = geom.representative_point()
        x, y = TRANSFORM.transform(p.x, p.y)
        if boundary:
            self.boundary = mapping(geom.simplify(0.001, preserve_topology=True))
        if building and self.near(x, y):
            self.buildings.append([x, y])
        osm_id = f"{'w' if a.from_way() else 'r'}{a.orig_id()}"
        if cats and self.near(x, y):
            self.objects.append([osm_id, x, y, cats])
        if kind in AREAS:
            minx, miny, maxx, maxy = geom.bounds
            x0, y0 = TRANSFORM.transform(minx, miny)
            x1, y1 = TRANSFORM.transform(maxx, maxy)
            if x0 < AOI[2] + 15000 and x1 > AOI[0] - 15000 and y0 < AOI[3] + 15000 and y1 > AOI[1] - 15000:
                self.land.append([osm_id, kind, mapping(geom)])


def main():
    extract = Extract()
    extract.apply_file(str(PBF), locations=True)
    result = {k: getattr(extract, k) for k in ("roads", "places", "objects", "buildings", "land", "boundary", "counts")}
    (OUT / "osm-pomiar.json").write_text(json.dumps(result, ensure_ascii=False, separators=(",", ":")), encoding="utf8")
    print({key: len(value) if value is not None else None for key, value in result.items()})


if __name__ == "__main__":
    main()
