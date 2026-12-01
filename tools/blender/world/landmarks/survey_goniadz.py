"""Read the Goniądz BDOT/LoD building and the local DW670 axis without building a tile."""
import json
from xml.etree.ElementTree import iterparse
from zipfile import ZipFile

import numpy as np
import osmium
from pyproj import Transformer
from shapely import LineString, box, union_all

from survey_grajewo import ROOT, RAW, buildings, buildings_geojson, gpd

SOURCE = ROOT / "art-source/world/landmarks/goniadz_church"
ARTIFACT = ROOT / "artifacts/codex-hero-goniadz-s25"
BOUNDS = (747140, 630550, 748230, 631390)
ID = "2002917F-A879-5C99-E053-CC2BA8C01CFC"
WAY = 301589039
LOD2 = RAW / "lod2-2017-2008/2008_lod2_gml.zip"


def roof_rings():
    with ZipFile(LOD2) as archive:
        name = next(n for n in archive.namelist() if n.lower().endswith("94-c-b-2-2.gml"))
        with archive.open(name) as stream:
            for _, element in iterparse(stream, events=("end",)):
                if element.tag != f"{buildings.BLDG}Building":
                    continue
                record = buildings._building_record(element, 2)
                if record and record["id"] == ID:
                    return [r.tolist() for surface in element.iter(f"{buildings.BLDG}RoofSurface")
                            for r in buildings._rings(surface)]
                element.clear()
    raise ValueError(f"{ID} missing from GUGiK LoD2")


def road_axis():
    transform = Transformer.from_crs(4326, 2180, always_xy=True).transform
    clip = box(*BOUNDS)
    roads = []
    pbf = ROOT / "Data/raw/osm/podlaskie-261108.osm.pbf"
    for way in osmium.FileProcessor(pbf, osmium.osm.NODE | osmium.osm.WAY).with_locations().with_filter(
            osmium.filter.EntityFilter(osmium.osm.WAY)):
        if not way.tags.get("highway") or "670" not in way.tags.get("ref", "").split(";"):
            continue
        coords = [transform(p.lon, p.lat) for p in way.nodes if p.location.valid()]
        if len(coords) > 1:
            roads.append(LineString(coords).intersection(clip))
    network = union_all(roads)
    return [np.asarray(g.coords).round(3).tolist() for g in network.geoms if g.geom_type == "LineString"]


def main():
    dataset = next((RAW / "bdot10k-2008").rglob("*BUBD_A.gpkg"))
    bdot = gpd.read_file(dataset, bbox=BOUNDS)
    church = bdot.loc[bdot.LOKALNYID == ID, "geometry"].item()
    l1 = buildings.parse_citygml_zip(RAW / "lod1-2024-2008/2008_lod1_2024.zip", BOUNDS, 1)
    l2 = buildings.parse_citygml_zip(LOD2, BOUNDS, 2)
    osm = gpd.GeoDataFrame({"osm_type": ["way"], "osm_id": [WAY], "building": ["church"]},
                           geometry=[church], crs=2180)
    data = buildings_geojson(buildings.merge(bdot, l1, l2, osm, BOUNDS))
    target = next(f for f in data["features"] if f["id"] == f"bdot:{ID}")
    SOURCE.mkdir(parents=True, exist_ok=True)
    ARTIFACT.mkdir(parents=True, exist_ok=True)
    (SOURCE / "bdot-shells.geojson").write_text(json.dumps({**data, "features": [target]}, indent=2,
                                                              ensure_ascii=False) + "\n", encoding="utf-8")
    (ARTIFACT / "survey.json").write_text(json.dumps({"roof_en_z": roof_rings(), "dw670": road_axis()}),
                                          encoding="utf-8")
    data["features"].remove(target)
    (ARTIFACT / "context-bdot.geojson").write_text(json.dumps(data, ensure_ascii=False), encoding="utf-8")


if __name__ == "__main__":
    main()
