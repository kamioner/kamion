"""Plan DW678 i ciągłość trasy względem lokalnego pomiaru OSM."""
import csv
import json
from pathlib import Path
import sys

import pytest
import yaml
from shapely.geometry import LineString, Point, box

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/worldgen"))
from powiaty import powiaty_for_bbox
from regions import REGIONS

DATA = ROOT / "Data"
PLAN = DATA / "Plans/d67-etap2"


def read_json(path):
    return json.loads(path.read_text(encoding="utf8"))


def rows(name):
    with (PLAN / name).open(encoding="utf8", newline="") as stream:
        return list(csv.DictReader(stream))


route = next(r for r in read_json(ROOT / "artifacts/codex-road-synthesis-s25/pomiary.json")["routes"]
             if r["label"] == "DW678")
axis = LineString(route["point_chain"])
stage = read_json(DATA / "build_regions.d67-etap2.json")["regions"]
tiles = stage[2:]


def test_queue_seams_and_scope():
    assert stage[:2] == ["d67-full", "dw669-wiadukt"]
    assert len(tiles) == len(set(tiles)) == 13
    assert not set(tiles).intersection(read_json(DATA / "build_regions.d67-etap1.json")["regions"])
    assert [r["tile"] for r in rows("queue.csv")] == tiles
    assert [r["depends_on"] for r in rows("queue.csv")] == stage[1:-1]
    chain = ["bialystok-krywlany", *stage[1:]]
    seams = rows("szwy.csv")
    assert [(r["z"],r["do"]) for r in seams] == list(zip(chain,chain[1:]))
    for row in seams:
        axis_point, *other_carriageways = (
            Point(tuple(map(float, xy.split()))) for xy in row["przecięcia_EPSG2180"].split("/")
        )
        for point in (axis_point, *other_carriageways):
            for key in ("z", "do"):
                assert box(*REGIONS[row[key]].bbox).boundary.distance(point) < 1e-5
        assert axis.distance(axis_point) < 1e-5


@pytest.mark.parametrize("index,rid",list(enumerate(tiles)))
def test_region_and_route(index,rid):
    reg = REGIONS[rid]
    folder = DATA / "Regions" / rid
    conf = yaml.safe_load((folder / "region.yaml").read_text(encoding="utf8"))
    i,j = route["cells"][index+2]["ij"]
    x,y = 776971+2048*i,595199+2048*j
    assert reg.bbox == tuple(conf["bbox"][k] for k in ("xmin","ymin","xmax","ymax")) == (x,y,x+2048,y+2048)
    assert reg.origin == (conf["origin"]["x"],conf["origin"]["y"]) == (x+1024,y+1024)
    assert conf["id"] == rid
    if conf.get("definition_only"):
        assert not conf["products"]
    else:
        assert {"buildings.geojson", "ortho.json", "roads.graph.json", "terrain.json"} <= conf["products"].keys()
        assert all((ROOT / path).is_file() for path in conf["products"].values())
    assert reg.powiaty == (conf["teryt_powiat"],*conf.get("teryt_powiat_extra",[])) == powiaty_for_bbox(reg.bbox)
    piece = axis.intersection(box(*reg.bbox))
    endpoints = read_json(folder / "route_endpoints.json")
    assert endpoints["description"].strip()
    # At the first seam the survey follows the opposite carriageway of DW678.
    expected_start = (775907.803, 589055.0) if rid == "dw678-01" else piece.coords[0]
    assert endpoints["start_epsg2180"] == pytest.approx(expected_start,abs=1e-6,rel=0)
    assert endpoints["end_epsg2180"] == pytest.approx(piece.coords[-1],abs=1e-6,rel=0)
    assert all(piece.distance(Point(p)) < 1e-6 for p in endpoints.get("via_epsg2180", []))
    assert {r["produkt"] for r in rows("arkusze.csv") if r["region"] == rid} == {"NMT","ORTO"}
    assert {r["teryt"] for r in rows("paczki-powiatowe.csv")
            if r["region"] == rid and "kafel" in r["zasięg"]} == set(reg.powiaty)


def test_local_source_coverage():
    sheets = rows("arkusze.csv")
    packages = rows("paczki-powiatowe.csv")
    assert {r["status"] for r in sheets + packages} == {"LOKALNIE"}
    manifests = DATA / "SourceManifests"
    available = set()
    for pattern in ("gugik-nmt-*.json", "gugik-orto-*-rgb-0p25-*.json"):
        for path in manifests.glob(pattern):
            # KTL raw ASC/XYZ manifests use a different schema without 1:5000 sheet godlo.
            if path.name.startswith("gugik-nmt-ktl-"):
                continue
            manifest = read_json(path)
            available.update((manifest["product"], f["godlo"]) for f in manifest["files"])
    assert {(r["produkt"], r["godło_1_5000"]) for r in sheets} <= available
    for row in packages:
        assert (manifests / f"gugik-{row['paczka']}-{row['teryt']}.json").is_file()
    coverage = rows("pokrycie.csv")
    assert {r["region"] for r in coverage} == set(tiles)
    assert all(float(r[col]) == 100 for r in coverage for col in ("NMT_proc_bbox", "ORTO_proc_bbox"))
