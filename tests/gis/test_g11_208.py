import json

import numpy as np
import pytest
import rasterio
from rasterio.transform import from_origin
from shapely.geometry import LineString, box, mapping

from tools.worldgen.qa.ortho_year_breaks import analyse, main

A = "N-34-107-A-d-4-4"
B = "N-34-107-A-d-4-3"
C = "N-34-107-C-b-2-2"


def test_cli_dataset_masks(tmp_path, capsys):
    axis = tmp_path / "axis.json"
    axis.write_text(json.dumps(mapping(LineString([(100, 100.5), (106, 100.5)]))))
    args = ["--axis", str(axis)]
    # Identical raster bounds. Only the valid pixels locate the two breaks.
    for i, sheet in enumerate([A, B, C]):
        path = tmp_path / f"{sheet}.tif"
        with rasterio.open(path, "w", driver="GTiff", width=6, height=1, count=1,
                           dtype="uint8", crs="EPSG:2180",
                           transform=from_origin(100, 101, 1, 1)) as dst:
            dst.write(np.ones((1, 6), dtype="uint8"), 1)
            dst.write_mask((np.arange(6)[None, :] // 2 == i))
        args.extend(["--mask", f"{sheet}={path}"])
    main(args)
    output = capsys.readouterr().out
    print(output)
    assert json.loads(output)["changes"] == [
        dict(distance_m=2, from_sheet=A, to_sheet=B, from_year=2024, to_year=2022),
        dict(distance_m=4, from_sheet=B, to_sheet=C, from_year=2022, to_year=2024),
    ]


@pytest.mark.parametrize("start,status", [(1, "overlap"), (3, "gap"), (2, "ok")])
def test_no_false_change(start, status):
    masks = {A: (2024, box(0, -1, 2, 1)),
             C: (2024 if start == 2 else 2022, box(start, -1, 4, 1))}
    report = analyse(LineString([(0, 0), (4, 0)]), masks)
    assert not report["changes"]
    spans = report["spans"]
    if start == 2:
        assert [s["status"] for s in spans] == ["ok", "ok"]
    else:
        assert [s["status"] for s in spans] == ["ok", status, "ok"]
        assert (spans[1]["start_m"], spans[1]["end_m"]) == tuple(sorted([2, start]))


def test_return_trip():
    report = analyse(LineString([(0, 3), (0, 0), (4, 0), (0, 0)]),
                     {A: (2024, box(-1, -1, 2, 4)), B: (2022, box(2, -1, 5, 4))})
    assert [c["distance_m"] for c in report["changes"]] == [5, 9]


def test_year_selection_and_crs(tmp_path, capsys):
    axis = tmp_path / "line.json"
    mask = tmp_path / "mask.json"
    axis.write_text(json.dumps(mapping(LineString([(0, 0), (2, 0)]))))
    obj = mapping(box(0, -1, 2, 1))
    mask.write_text(json.dumps(obj))
    args = ["--axis", str(axis), "--mask"]
    for tag in ["N-34-107-A-d-3-4", B + "@2024"]:
        with pytest.raises(SystemExit):
            main(args + [f"{tag}={mask}"])
        assert "@YEAR" in capsys.readouterr().err
    spec = f"N-34-107-A-d-3-4@2024={mask}"
    main(args + [spec])
    assert json.loads(capsys.readouterr().out)["spans"][0]["year"] == 2024
    obj["crs"] = {"type": "name", "properties": {"name": "EPSG:4326"}}
    mask.write_text(json.dumps(obj))
    with pytest.raises(SystemExit):
        main(args + [spec])
    assert "EPSG:2180" in capsys.readouterr().err
