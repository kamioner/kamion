"""Extract the pinned BDOT and GUGiK inputs for the Suchowola church."""
import json
from xml.etree.ElementTree import iterparse
from zipfile import ZipFile

from survey_grajewo import ROOT, RAW, buildings, buildings_geojson, gpd

SOURCE = ROOT / "art-source/world/landmarks/suchowola_church"
CHURCH = "2ED380A8-4129-5AC4-E053-CA2BA8C0AB34"
WAY = 250863145
BOUNDS = (771710, 642660, 771795, 642725)
SHEET = "2011_n-34-95-a-c-2-2.gml"
LOD2 = RAW / "lod2-2017-2011/2011_lod2_gml.zip"


def shell():
    with ZipFile(LOD2) as archive:
        name = next(n for n in archive.namelist() if n.lower().endswith(SHEET))
        with archive.open(name) as stream:
            for _, element in iterparse(stream, events=("end",)):
                if element.tag != f"{buildings.BLDG}Building":
                    continue
                record = buildings._building_record(element, 2)
                if record and record["id"] == CHURCH:
                    return {
                        "sheet": name,
                        "base_kron86_m": record["zmin"],
                        **{kind: [r.round(3).tolist() for s in element.iter(f"{buildings.BLDG}{kind}Surface")
                                  for r in buildings._rings(s)] for kind in ("Roof", "Wall", "Ground")},
                    }
                element.clear()
    raise ValueError(f"{CHURCH} missing in {SHEET}")


def main():
    archive = RAW / "bdot10k-2011/2011_GPKG.zip"
    with ZipFile(archive) as z:
        dataset = next(n for n in z.namelist() if n.endswith("BUBD_A.gpkg"))
    bdot = gpd.read_file(f"/vsizip/{archive.as_posix()}/{dataset}", bbox=BOUNDS)
    bdot = bdot[bdot.LOKALNYID == CHURCH]
    if len(bdot) != 1:
        raise ValueError(f"Expected one BDOT10k footprint for {CHURCH}")
    osm = gpd.GeoDataFrame({"osm_type": ["way"], "osm_id": [WAY], "building": ["church"]},
                           geometry=bdot.geometry.reset_index(drop=True), crs=2180)
    lod1 = buildings.parse_citygml_zip(RAW / "lod1-2024-2011/2011_lod1_2024.zip", BOUNDS, 1)
    lod2 = buildings.parse_citygml_zip(LOD2, BOUNDS, 2)
    footprint = buildings_geojson(buildings.merge(bdot, lod1, lod2, osm, BOUNDS))
    SOURCE.mkdir(parents=True, exist_ok=True)
    for name, data in (("bdot-shell.geojson", footprint), ("lod2-shell.json", shell())):
        (SOURCE / name).write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n",
                                  encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
