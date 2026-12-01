"""Extract the production BDOT footprints for the Korycin landmark previews."""
import json
from xml.etree.ElementTree import iterparse
from zipfile import ZipFile

import osmium
from pyproj import Transformer
from shapely.geometry import LineString, box

from survey_grajewo import ROOT, RAW, buildings, buildings_geojson, gpd

SOURCE = ROOT / "art-source/world/landmarks/korycin_church"
ARTIFACT = ROOT / "artifacts/codex-hero-korycin-s25"
BOUNDS = (771794, 627239, 772065, 627486)
IDS = ("2ED380A8-3E12-5AC4-E053-CA2BA8C0AB34", "2ED380A8-51FE-5AC4-E053-CA2BA8C0AB34")
LOD2 = RAW / "lod2-2017-2011/2011_lod2_gml.zip"


def roof_survey():
    with ZipFile(LOD2) as archive:
        name = next(n for n in archive.namelist() if n.lower().endswith("95-c-a-4-2.gml"))
        with archive.open(name) as stream:
            for _, element in iterparse(stream, events=("end",)):
                if element.tag != f"{buildings.BLDG}Building":
                    continue
                record = buildings._building_record(element, 2)
                if record and record["id"] == IDS[0]:
                    return [(r[:, :2].mean(axis=0).round(2).tolist(),
                             round(r[:, 2].min() - record["zmin"], 2),
                             round(r[:, 2].max() - record["zmin"], 2))
                            for surface in element.iter(f"{buildings.BLDG}RoofSurface")
                            for r in buildings._rings(surface)]
                element.clear()
    raise ValueError("Missing GUGiK LoD2 church")


def osm_context():
    transform = Transformer.from_crs(4326, 2180, always_xy=True).transform
    boundary, roads = [], []
    pbf = ROOT / "Data/raw/osm/podlaskie-261108.osm.pbf"
    clip = box(*BOUNDS)
    for way in osmium.FileProcessor(pbf, osmium.osm.NODE | osmium.osm.WAY).with_locations().with_filter(
            osmium.filter.EntityFilter(osmium.osm.WAY)):
        if way.id != 495563771 and not (way.tags.get("highway") and way.tags.get("ref") == "8"):
            continue
        line = [transform(p.lon, p.lat) for p in way.nodes if p.location.valid()]
        if way.id == 495563771:
            boundary = line
        elif len(line) > 1:
            segment = LineString(line).intersection(clip)
            if segment.geom_type == "LineString" and not segment.is_empty:
                roads.append([[round(x, 2), round(y, 2)] for x, y in segment.coords])
    if not boundary or not roads:
        raise ValueError("Missing OSM context")
    return {"fence": boundary, "dk8": roads}


def main():
    archive = RAW / "bdot10k-2011/2011_GPKG.zip"
    with ZipFile(archive) as z:
        dataset = next(n for n in z.namelist() if n.endswith("BUBD_A.gpkg"))
    bdot = gpd.read_file(f"/vsizip/{archive.as_posix()}/{dataset}", bbox=BOUNDS)
    bdot = bdot[bdot.LOKALNYID.isin(IDS)]
    if set(bdot.LOKALNYID) != set(IDS):
        raise ValueError("Both Korycin BDOT10k footprints are required")
    l1 = buildings.parse_citygml_zip(RAW / "lod1-2024-2011/2011_lod1_2024.zip", BOUNDS, 1)
    l2 = buildings.parse_citygml_zip(LOD2, BOUNDS, 2)
    church = bdot.loc[bdot.LOKALNYID == IDS[0], "geometry"].iloc[0]
    osm = gpd.GeoDataFrame({"osm_type": ["way"], "osm_id": [250614678], "building": ["church"]},
                           geometry=[church], crs=2180)
    data = buildings_geojson(buildings.merge(bdot, l1, l2, osm, BOUNDS))
    (SOURCE / "bdot-shells.geojson").write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n",
                                              encoding="utf-8")
    ARTIFACT.mkdir(parents=True, exist_ok=True)
    (ARTIFACT / "survey.json").write_text(json.dumps({"roof_en_lo_hi": roof_survey(), **osm_context()}, indent=2)
                                          + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
