"""Extract the surveyed Supraśl landmark footprints, CityGML faces and OSM axes."""
import json
import sys
from pathlib import Path
from xml.etree.ElementTree import iterparse
from zipfile import ZipFile

import geopandas as gpd
import numpy as np
import osmium
from pyproj import Transformer

REPO = Path(__file__).resolve().parents[4]
sys.path.insert(0, str(REPO / "tools/worldgen"))
import buildings as B
from build_region import buildings_geojson

RAW = REPO / "Data/raw"
SOURCE = REPO / "art-source/world/landmarks/suprasl_church"
BOUNDS = (789365, 602675, 789556, 602820)
SITE = {
    "church": "2C9A9AB4-047E-0F0D-E053-CA2BA8C04DCD",
    "gate": "2C9A9AB3-D3E0-0F0D-E053-CA2BA8C04DCD",
    "sw": "2C9A9AB4-B948-0F0D-E053-CA2BA8C04DCD",
    "palace": "2C9A9AB3-C3A8-0F0D-E053-CA2BA8C04DCD",
    "north": "2C9A9AB4-8908-0F0D-E053-CA2BA8C04DCD",
    "west": "2C9A9AB3-F8A1-0F0D-E053-CA2BA8C04DCD",
    "theologian": "2C9A9AB4-047D-0F0D-E053-CA2BA8C04DCD",
}
WAYS = {61216958, 658394270, 542750326, 312183553, 427783635, 427783637,
        61216971, 307726267, 815069898, 543377734, 543377740, 307726264,
        307726265, 307726269, 705264367, 815069899, 815069900}


def surveyed():
    raw = RAW / "gugik"
    archive = raw / "bdot10k-2002/2002_GPKG.zip"
    with ZipFile(archive) as z:
        dataset = next(n for n in z.namelist() if n.endswith("BUBD_A.gpkg"))
    bdot = gpd.read_file(f"/vsizip/{archive.as_posix()}/{dataset}", bbox=BOUNDS)
    bdot = bdot[bdot.LOKALNYID.str.upper().isin(SITE.values())]
    lod1 = B.parse_citygml_zip(raw / "lod1-2024-2002/2002_lod1_2024.zip", BOUNDS, 1)
    lod2 = {}
    surfaces = {}
    with ZipFile(raw / "lod2-2017-2002/2002_lod2_gml.zip") as z:
        with z.open("Modele_3D/2002_N-34-107-B-c-2-3.gml") as stream:
            for _, element in iterparse(stream, events=("end",)):
                if element.tag != f"{B.BLDG}Building":
                    continue
                rec = B._building_record(element, 2)
                if rec and rec["id"] in SITE.values():
                    lod2[rec["id"]] = rec
                    surfaces[rec["id"]] = {
                        name: [(ring - [0, 0, rec["zmin"]]).round(3).tolist()
                               for surface in element.iter(f"{B.BLDG}{name}Surface")
                               for ring in B._rings(surface)]
                        for name in ("Ground", "Wall", "Roof")
                    }
                element.clear()
    osm = gpd.GeoDataFrame({"osm_type": [], "osm_id": []}, geometry=[], crs=2180)
    fc = buildings_geojson(B.merge(bdot, lod1, lod2, osm, BOUNDS))
    assert {f["id"][5:].upper() for f in fc["features"]} == set(SITE.values()) == set(surfaces)
    return {"building_ids": SITE, "buildings": fc, "surfaces": {k: surfaces[v] for k, v in SITE.items()}}


def axes():
    data = {}
    project = Transformer.from_crs(4326, 2180, always_xy=True).transform
    for way in osmium.FileProcessor(RAW / "osm/podlaskie-261108.osm.pbf").with_locations().with_filter(
            osmium.filter.EntityFilter(osmium.osm.WAY)):
        if way.id in WAYS:
            coords = np.array([project(n.lon, n.lat) for n in way.nodes])
            data[str(way.id)] = {"tags": dict(way.tags), "en": coords.round(3).tolist()}
            if len(data) == len(WAYS):
                break
    assert len(data) == len(WAYS)
    return data


if __name__ == "__main__":
    SOURCE.mkdir(parents=True, exist_ok=True)
    survey = surveyed()
    survey["osm_ways"] = axes()
    (SOURCE / "survey.json").write_text(json.dumps(survey, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    print(SOURCE / "survey.json")
