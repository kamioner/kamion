import csv
import json
import math
from pathlib import Path

import yaml

ROOT = Path(__file__).resolve().parents[2]
PLAN = ROOT / "Data/Plans/d67-etap6"


def rows(name):
    with (PLAN / name).open(encoding="utf8", newline="") as stream:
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
