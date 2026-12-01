"""Extend the tracked PRG selection from BDOT10k and a shared PRG WFS extract."""
import json
import warnings
from zipfile import ZipFile

import pyogrio
import shapely
import yaml
from shapely.geometry import box, mapping, shape

from .powiaty import BDOT_BOUNDARIES, REPO, load, ring_bbox
from .wave_inputs import rows
from .sources import sha256_of

WFS_PATCH_MANIFEST = "gugik-prg-grajewo-22-23"


def main():
    plans = REPO / "Data/Plans"
    regions = REPO / "Data/Regions"
    rings = []
    for stage in (3, 6):
        for row in rows(plans / f"d67-etap{stage}/queue.csv"):
            region = yaml.safe_load((regions / row["tile"] / "region.yaml").read_text(encoding="utf-8"))
            origin = region["origin"]
            rings.append(box(*ring_bbox((origin["x"], origin["y"]))))
    aoi, _ = load()
    extent = shapely.union_all(rings).difference(box(*aoi))
    directory = REPO / "Data/SourceManifests"
    patch_doc = json.loads((directory / f"{WFS_PATCH_MANIFEST}.json").read_text(encoding="utf-8"))
    patch_record, = patch_doc["files"]
    patch_path = REPO / patch_record["local_path"]
    if sha256_of(patch_path) != patch_record["sha256"]:
        raise ValueError(f"SHA256: {patch_path}")
    patch = json.loads(patch_path.read_text(encoding="utf-8"))
    patch_extent = box(*patch["aoi_epsg2180"])
    patch_geoms = {f["properties"]["teryt"]: shape(f["geometry"])
                   for f in patch["features"]}
    features = []
    for code in ("2001", "2004", "2008", "2011"):
        manifest = directory / f"gugik-bdot10k-{code}.json"
        record, = json.loads(manifest.read_text(encoding="utf-8"))["files"]
        source = REPO / record["local_path"]
        if sha256_of(source) != record["sha256"]:
            raise ValueError(f"SHA256: {source}")
        with ZipFile(source) as archive:
            member, = [name for name in archive.namelist() if name.endswith("__OT_ADJA_A.gpkg")]
            with warnings.catch_warnings():
                warnings.filterwarnings("ignore", message="File /vsimem/.*non conformant file extension")
                frame = pyogrio.read_dataframe(archive.read(member))
        chosen = frame[(frame["IDENTYFIKATORTERYTJEDNOSTKI"].astype(str) == code) &
                       (frame["RODZAJ"] == "powiat") & (frame["ZRODLODANYCHGEOMETRYCZNYCH"] == "PRG")]
        geom, = chosen.geometry
        if frame.crs.to_epsg() != 2180:
            raise ValueError(f"CRS: {source}")
        geom = shapely.make_valid(geom).intersection(extent)
        properties = dict(teryt=code, name=chosen.iloc[0]["NAZWA"], manifest=manifest.stem,
                          member=member, sha256=record["sha256"])
        if geom.intersects(patch_extent):
            geom = geom.difference(patch_extent)
            properties["patch_manifest"] = WFS_PATCH_MANIFEST
        if code in patch_geoms:
            geom = geom.union(patch_geoms.pop(code).intersection(extent))
            properties["patch_manifest"] = WFS_PATCH_MANIFEST
        geom = shapely.set_precision(geom, 0.01)
        if not geom.is_empty:
            features.append(dict(type="Feature", geometry=mapping(shapely.normalize(geom)), properties=properties))
    for f in patch["features"]:
        code = f["properties"]["teryt"]
        if code in patch_geoms:
            geom = shapely.set_precision(patch_geoms[code].intersection(extent), 0.01)
            if not geom.is_empty:
                properties = dict(f["properties"], manifest=WFS_PATCH_MANIFEST, sha256=patch_record["sha256"])
                features.append(dict(type="Feature", geometry=mapping(shapely.normalize(geom)), properties=properties))
    doc = dict(type="FeatureCollection", crs={"type": "name", "properties": {"name": "EPSG:2180"}},
               note="PRG via BDOT10k OT_ADJA_A and PRG WFS for Grajewo 22–23, clipped to rings outside the original AOI.",
               features=features)
    BDOT_BOUNDARIES.write_text(json.dumps(doc, ensure_ascii=False, separators=(",", ":")) + "\n",
                               encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
