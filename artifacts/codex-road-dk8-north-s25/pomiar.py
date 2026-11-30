from pathlib import Path

import networkx as nx
import osmium
from pyproj import Transformer
from shapely.geometry import LineString, Point
import yaml

OUT = Path(__file__).parent
PBF = Path("Data/raw/osm/podlaskie-261108.osm.pbf")
REGIONS = Path("Data/Regions")
ANCHOR = REGIONS / "dk8-korycin-01/region.yaml"
PROJECT = Transformer.from_crs(4326, 2180, always_xy=True)
WINDOW = (22.80, 53.13, 23.48, 54.03)


class Extract(osmium.SimpleHandler):
    def __init__(self):
        super().__init__()
        self.ways = {}
        self.points = {}
        self.counties = {}

    def node(self, node):
        if not len(node.tags):
            return
        if not (WINDOW[0] <= node.lon <= WINDOW[2] and WINDOW[1] <= node.lat <= WINDOW[3]):
            return
        tags = dict(node.tags)
        if any(key in tags for key in ("place", "highway", "railway", "historic", "tourism", "amenity", "barrier", "waterway")):
            self.points[node.id] = (PROJECT.transform(node.lon, node.lat), tags)

    def relation(self, relation):
        tags = dict(relation.tags)
        if tags.get("boundary") == "administrative" and tags.get("admin_level") == "6":
            self.counties[relation.id] = (tags, {m.ref for m in relation.members if m.type == "w" and m.role == "outer"})

    def way(self, way):
        tags = dict(way.tags)
        if tags and not any(key in tags for key in ("highway", "railway", "waterway", "building", "landuse", "natural", "boundary")):
            return
        if not all(n.location.valid() for n in way.nodes):
            return
        lonlat = [(n.lon, n.lat) for n in way.nodes]
        if not any(WINDOW[0] <= x <= WINDOW[2] and WINDOW[1] <= y <= WINDOW[3] for x, y in lonlat):
            return
        coordinates = list(zip(*PROJECT.transform(*zip(*lonlat))))
        if len(coordinates) > 1:
            self.ways[way.id] = ([n.ref for n in way.nodes], LineString(coordinates), tags)


def ref8(tags):
    return "8" in tags.get("ref", "").split(";")


def read_route(data):
    bounds = yaml.safe_load(ANCHOR.read_text(encoding="utf-8"))["bbox"]
    west = LineString([(bounds["xmin"], bounds["ymin"]), (bounds["xmin"], bounds["ymax"])])
    graph = nx.DiGraph()
    for wid, (ids, line, tags) in data.ways.items():
        highway = tags.get("highway")
        connector = highway == "trunk_link" or (
            tags.get("junction") in {"roundabout", "circular"} and highway in {"trunk", "primary", "secondary"}
        )
        if not (ref8(tags) or connector) or highway in {"construction", "proposed", None}:
            continue
        coords = list(line.coords)
        oneway = tags.get("oneway", "yes" if tags.get("junction") == "roundabout" else "no")
        for a, b, p, q in zip(ids, ids[1:], coords, coords[1:]):
            graph.add_node(a, xy=p)
            graph.add_node(b, xy=q)
            segment = LineString([p, q])
            edge = dict(wid=wid, length=segment.length)
            hit = segment.intersection(west) if wid == 808947563 else None
            if hit is not None and hit.geom_type == "Point" and not hit.is_empty:
                graph.add_node("seam", xy=(hit.x, hit.y))
                if p[0] > q[0] and oneway != "-1":
                    graph.add_edge("seam", b, wid=wid, length=hit.distance(Point(q)))
                if q[0] > p[0] and oneway != "yes":
                    graph.add_edge("seam", a, wid=wid, length=hit.distance(Point(p)))
            if oneway != "-1":
                graph.add_edge(a, b, **edge)
            if oneway != "yes":
                graph.add_edge(b, a, **edge)
    return graph, bounds


