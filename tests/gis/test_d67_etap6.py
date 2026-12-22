import csv
import json
import math
import shutil
import subprocess
from pathlib import Path

import pytest
import yaml

ROOT = Path(__file__).resolve().parents[2]
PLAN = ROOT / "Data/Plans/d67-etap6"


def rows(name, plan=PLAN):
    with (plan / name).open(encoding="utf8", newline="") as stream:
        return list(csv.DictReader(stream))


def test_route_and_dependencies():
    queue = rows("queue.csv")
    new = [r["tile"] for r in queue]
    visits = rows("przejazd.csv")
    route = [r["region"] for r in visits]
    build = json.loads((ROOT / "Data/build_regions.d67-etap6.json").read_text())["regions"]
    assert route[0] == "monki"
    assert build == ["d67-full", *dict.fromkeys(route[1:])]
    assert new == [f"dw670-{i:02}" for i in range(1,22)]
    assert route[route.index(new[0])-2:route.index(new[0])] == ["dk65-grajewo-07","dk65-grajewo-06"]
    assert route[-2:] == ["dw670-21","dw670-20"]
    assert [r["depends_on"] for r in queue] == [route[route.index(r)-1] for r in new]
    seams = rows("szwy.csv")
    assert len(seams) == len(visits)-1
    for a,b,s in zip(visits,visits[1:],seams):
        assert (a["region"],b["region"]) == (s["z"],s["do"])
        assert a["do_m"] == b["od_m"]
        xy = tuple(map(float,s["przecięcia_EPSG2180"].split()))
        for r, prefix in ((a,"koniec"),(b,"start")):
            assert math.dist(xy,[float(r[prefix+"_E"]),float(r[prefix+"_N"])]) < 0.001
            bounds = yaml.safe_load((ROOT/"Data/Regions"/r["region"]/"region.yaml").read_text("utf8"))["bbox"]
            assert min(abs(xy[i]-bounds[k]) for i,k in ((0,"xmin"),(0,"xmax"),(1,"ymin"),(1,"ymax"))) < 0.001


def test_region_contract_and_data():
    from tools.worldgen.regions import REGIONS
    for r in rows("queue.csv"):
        rid = r["tile"]
        folder = ROOT/"Data/Regions"/rid
        data = yaml.safe_load((folder/"region.yaml").read_text("utf8"))
        bounds = tuple(data["bbox"][k] for k in ("xmin","ymin","xmax","ymax"))
        assert bounds == REGIONS[rid].bbox
        if (folder / "roads.graph.json").exists():
            assert not data.get("definition_only", False)
            assert {"roads.graph.json", "terrain.json", "buildings.geojson", "ortho.json"} <= data["products"].keys()
            for product, path in data["products"].items():
                assert ROOT / path == folder / product and (ROOT / path).is_file()
        else:
            assert data["definition_only"]
        endpoints = json.loads((folder/"route_endpoints.json").read_text("utf8"))
        assert endpoints["description"] == data["title"]
        visit = next(v for v in rows("przejazd.csv") if v["region"]==rid)
        for key,prefix in (("start_epsg2180","start"),("end_epsg2180","koniec")):
            assert math.dist(endpoints[key],[float(visit[prefix+"_E"]),float(visit[prefix+"_N"])]) < 0.001
        assert {s["produkt"] for s in rows("arkusze.csv") if s["region"]==rid} == {"NMT","ORTO","NMPT"}
        assert any(p["region"]==rid for p in rows("paczki-powiatowe.csv"))
    assert rows("zlecenia.csv") and rows("hgv.csv")


def test_visits_cover_measured_axis():
    from shapely.geometry import LineString
    source = ROOT/"artifacts/codex-road-synthesis-s25/pomiary.json"
    route = next(r for r in json.loads(source.read_text("utf8"))["routes"] if r["label"]=="DW670")
    line = LineString(route["point_chain"])
    visits = rows("przejazd.csv")
    assert float(visits[0]["od_m"]) == 0
    assert abs(float(visits[-1]["do_m"])-line.length) < 0.001
    for v in visits:
        for column,prefix in (("od_m","start"),("do_m","koniec")):
            measured = line.interpolate(float(v[column])).coords[0]
            assert math.dist(measured,[float(v[prefix+"_E"]),float(v[prefix+"_N"])]) < 0.001
    short = ROOT/"Data/Regions/dw670-12/route_endpoints.json"
    assert json.loads(short.read_text("utf8"))["no_standalone_start"]


@pytest.fixture(scope="module")
def shifted_plan(tmp_path_factory):
    root = tmp_path_factory.mktemp("etap6-szew")
    paths = ["tools/worldgen/regions.py", "Data/Plans/d67-etap6/przejazd.csv", "Data/Plans/d67-etap6/szwy.csv"]
    paths += [
        f"Data/Regions/dw670-{i:02}/{name}"
        for i in range(7, 10)
        for name in ("region.yaml", "route_endpoints.json")
    ]
    for path in paths:
        target = root / path
        target.parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(ROOT / path, target)
    patch = str(PLAN / "szew-07-08.patch")
    applied = subprocess.run(["git", "apply", "--reverse", "--check", patch], cwd=root, capture_output=True)
    if applied.returncode != 0:
        subprocess.run(["git", "apply", patch], cwd=root, check=True, capture_output=True)
    return root


def test_bridge_and_water_in_shifted_plan(shifted_plan):
    from runpy import run_path

    region_defs = run_path(str(shifted_plan / "tools/worldgen/regions.py"))["REGIONS"]
    plan = shifted_plan / "Data/Plans/d67-etap6"
    visits = {v["region"]: v for v in rows("przejazd.csv", plan)}
    for i, west in enumerate((752427, 754475, 756523), 7):
        tile = f"dw670-{i:02}"
        region = region_defs[tile]
        assert region.bbox == (west, 634111, west + 2048, 636159)
        assert region.origin == (west + 1024, 635135)
        assert region.water
        folder = shifted_plan / "Data/Regions" / tile
        bbox = yaml.safe_load((folder / "region.yaml").read_text("utf8"))["bbox"]
        assert tuple(bbox[k] for k in ("xmin", "ymin", "xmax", "ymax")) == region.bbox
        assert (bbox["width_m"], bbox["height_m"]) == (2048, 2048)
        endpoints = json.loads((folder / "route_endpoints.json").read_text("utf8"))
        for key, prefix in (("start_epsg2180", "start"), ("end_epsg2180", "koniec")):
            assert endpoints[key] == [float(visits[tile][f"{prefix}_{axis}"]) for axis in ("E", "N")]

    seams = [s for s in rows("szwy.csv", plan) if (s["z"], s["do"]) in (
        ("dw670-07", "dw670-08"), ("dw670-08", "dw670-09"),
    )]
    assert len(seams) == 2
    for seam in seams:
        a, b = seam["z"], seam["do"]
        xy = list(map(float, seam["przecięcia_EPSG2180"].split()))
        assert xy[0] == region_defs[a].bbox[2] == region_defs[b].bbox[0]
        for tile, prefix in ((a, "koniec"), (b, "start")):
            assert math.dist(xy, [float(visits[tile][f"{prefix}_{axis}"]) for axis in ("E", "N")]) < 0.001

    # OSM way 325485661: EPSG:2180 bounds measured in the pinned PBF.
    west, south, east, north = region_defs["dw670-07"].bbox
    assert west < 754436.84 < 754447.78 < east
    assert south < 634295.00 < 634304.36 < north
    assert region_defs["dw670-18"].water


def test_route_link_draft_covers_each_visit(shifted_plan):
    draft = yaml.safe_load((PLAN / "route_links.WORKING_VALUE.yaml").read_text("utf8"))
    links = {f'link:{link["id"]}': link for link in draft["links"]}
    assert len(links) == len(draft["links"])
    visits = rows("przejazd.csv", shifted_plan / "Data/Plans/d67-etap6")
    used = set()
    for corridor, ordered, start, end in zip(
        draft["corridors"], (visits, visits[::-1]), ("start", "koniec"), ("koniec", "start"), strict=True,
    ):
        assert corridor["tiles"] == [v["region"] for v in ordered]
        assert len(set(zip(corridor["tiles"], corridor["paths"]))) == len(ordered)
        for visit, path in zip(ordered, corridor["paths"], strict=True):
            if path == "route":
                continue
            used.add(path)
            link = links[path]
            assert link["tile"] == visit["region"]
            assert link["destination"] == corridor["destination"]
            assert link["end_epsg2180"] == [float(visit[f"{end}_{axis}"]) for axis in ("E", "N")]
            if "replaces_route" in link:
                assert link["replaces_route"] == visit["region"]
            else:
                assert link["start_epsg2180"] == [float(visit[f"{start}_{axis}"]) for axis in ("E", "N")]
    assert used == links.keys()
