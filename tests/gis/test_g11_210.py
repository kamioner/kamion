"""B-210. Syntetyczny piksel 32 m, wyłącznie pliki tmp_path."""
import csv
import json

import numpy as np
import pytest
import rasterio
from rasterio.transform import from_origin
from shapely.geometry import box, mapping

from tools.worldgen.qa import seam_coverage_delta as seam


def raster(path, values, mask=None):
    with rasterio.open(path, "w", driver="GTiff", width=3, height=2, count=1,
                       dtype="uint8", nodata=0, crs="EPSG:2180",
                       transform=from_origin(0, 64, 32, 32)) as dst:
        dst.write(np.array(values, dtype="uint8"), 1)
        if mask is not None:
            dst.write_mask(np.array(mask, dtype="uint8") * 255)
    return str(path)


def test_shift_east_32m(tmp_path, capsys):
    prg = tmp_path / "powiaty.geojson"
    features = [
        {"type": "Feature", "properties": {"teryt": code}, "geometry": mapping(geom)}
        for code, geom in [("0202", box(32, 0, 96, 64)), ("0101", box(0, 0, 32, 64))]
    ]
    prg.write_text(json.dumps({"type": "FeatureCollection", "features": features}))
    # Liczby ważnych pikseli w kolejnych kolumnach: 2,1,0 oraz 0,1,2.
    west = raster(tmp_path / "west.tif", [[1, 1, 0], [1, 0, 0]])
    east = raster(tmp_path / "east.tif", [[1, 1, 1]] * 2, [[0, 0, 1], [0, 1, 1]])
    seam.main(["--region", "syntetyczny", "--before", "0", "0", "64", "64",
               "--after", "32", "0", "96", "64", "--counties", str(prg),
               "--NMT", west, "--ORTO", west, east, west,
               "--NMPT", east, "--NMPT_KRON86", west])
    output = capsys.readouterr().out
    print(output)
    rows = list(csv.DictReader(output.splitlines()))
    assert [r["wariant"] for r in rows] == ["przed", "po", "delta_pp_px"]
    assert [r["powiaty_kafel"] for r in rows] == ["0101 0202", "0202", "-0101"]
    assert [r["powiaty_far_field"] for r in rows] == ["0101 0202", "0101 0202", ""]
    for layer, percentages, gaps in [
        ("NMT", [75, 25, -50], [1, 3, 2]),
        ("ORTO", [100, 100, 0], [0, 0, 0]),
        ("NMPT", [25, 75, 50], [3, 1, -2]),
        ("NMPT_KRON86", [75, 25, -50], [1, 3, 2]),
    ]:
        assert [float(r[layer + "_proc_bbox"]) for r in rows] == percentages
        assert [int(r[layer + "_luki_px"]) for r in rows] == gaps


def test_outside_and_missing_are_distinct(tmp_path):
    with rasterio.open(raster(tmp_path / "full.tif", [[1, 1, 1]] * 2)) as src:
        rows = seam.compare("test", (64, 0, 128, 64), (96, 0, 160, 64), [],
                            {"NMT": [src]})
        assert [r["NMT_proc_bbox"] for r in rows] == [50, 0, -50]
        assert all(r["NMPT_proc_bbox"] is None for r in rows)
        with pytest.raises(ValueError, match="krawędziach"):
            seam.coverage((1, 0, 65, 64), [src])
