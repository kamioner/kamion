"""Pokrycie PBF vs bbox kafla dk65-grajewo-12 (EPSG:2180 -> WGS84)."""
import sys

from pyproj import Transformer

sys.path.insert(0, "tools/worldgen")
import osm_extract as o  # noqa: E402

BBOX = (736011, 632063, 738059, 634111)
tr = Transformer.from_crs("EPSG:2180", "EPSG:4326", always_xy=True)
corners = [
    (BBOX[0], BBOX[1]),
    (BBOX[2], BBOX[1]),
    (BBOX[0], BBOX[3]),
    (BBOX[2], BBOX[3]),
]
ll = [tr.transform(x, y) for x, y in corners]
lons = [p[0] for p in ll]
lats = [p[1] for p in ll]
print("tile WGS84 lon", min(lons), max(lons), "lat", min(lats), max(lats))
print("extract BBOX_WGS84", o.BBOX_WGS84)
print("pbf header", (21.58465, 52.27112, 24.31467, 55.08646))
inside_extract = (
    min(lons) >= o.BBOX_WGS84[0]
    and min(lats) >= o.BBOX_WGS84[1]
    and max(lons) <= o.BBOX_WGS84[2]
    and max(lats) <= o.BBOX_WGS84[3]
)
print("inside extract bbox:", inside_extract)
print("north margin deg:", o.BBOX_WGS84[3] - max(lats))
