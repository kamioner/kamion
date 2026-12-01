"""Compare the Radule BDOT target with the pinned local OSM way without writing caches."""
import hashlib
import json
from pathlib import Path

import osmium
from pyproj import Transformer
from shapely import Polygon, make_valid

ROOT = Path.cwd()
manifest = json.loads((ROOT / "Data/SourceManifests/osm-geofabrik-podlaskie.json").read_text())
pbf = ROOT / manifest["local_path"]
with pbf.open("rb") as stream:
    assert hashlib.file_digest(stream, "sha256").hexdigest() == manifest["sha256"]
target = 224157807


class Way(osmium.SimpleHandler):
    coordinates = None
    tags = None

    def way(self, way):
        if way.id == target:
            self.coordinates = [(node.lon, node.lat) for node in way.nodes]
            self.tags = {key: way.tags[key] for key in ("building",) if key in way.tags}
            return True


way = Way()
# Explicit in-memory index, local file only.
way.apply_file(str(pbf), locations=True, idx="flex_mem")
assert way.coordinates is not None, target
to_en = Transformer.from_crs(4326, 2180, always_xy=True)
osm = make_valid(Polygon([to_en.transform(*point) for point in way.coordinates]))
data = json.loads((ROOT / "art-source/world/landmarks/radule_church/lod2-bdot.json").read_text())
bdot = make_valid(Polygon([(e + 753419, n + 594175) for e, n in data["footprint_local_en"]]))
share = osm.intersection(bdot).area / osm.area
print(f"OSM way {target}: building={way.tags['building']}, area={osm.area:.2f} m²")
print(f"BDOT overlap: {share:.6%}, OSM generic geometry suppressed at >=30%: {share >= 0.3}")
assert share >= 0.3
