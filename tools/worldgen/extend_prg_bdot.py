"""Extend the tracked PRG selection from local PRG-derived BDOT10k county boundaries."""
import json
import warnings
from zipfile import ZipFile

import pyogrio
import shapely
import yaml
from shapely.geometry import box, mapping

from .powiaty import BDOT_BOUNDARIES, REPO, load, ring_bbox
from .wave_inputs import rows
from .sources import sha256_of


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
    features = []
    for code in ("2001", "2004", "2008", "2011"):
        manifest = REPO / f"Data/SourceManifests/gugik-bdot10k-{code}.json"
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
        geom = shapely.set_precision(shapely.make_valid(geom).intersection(extent), 0.01)
        if not geom.is_empty:
            features.append(dict(type="Feature", geometry=mapping(shapely.normalize(geom)), properties=dict(
                teryt=code, name=chosen.iloc[0]["NAZWA"], manifest=manifest.stem, member=member,
                sha256=record["sha256"])))
    doc = dict(type="FeatureCollection", crs={"type": "name", "properties": {"name": "EPSG:2180"}},
               note="PRG via BDOT10k OT_ADJA_A, clipped to rings of stages 3 and 6 outside the original AOI.",
               features=features)
    BDOT_BOUNDARIES.write_text(json.dumps(doc, ensure_ascii=False, separators=(",", ":")) + "\n",
                               encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
