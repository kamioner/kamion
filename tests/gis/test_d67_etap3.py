"""Offline contract for the northbound DK65 planning set."""
import csv
import json
import sys
from pathlib import Path

import yaml
from shapely.geometry import Point, box

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools/worldgen"))
from regions import REGIONS
import regions
from powiaty import powiaty_for_bbox, ring_bbox

DATA = ROOT / "Data"
PLAN = DATA / "Plans/d67-etap3"


def rows(name):
    with (PLAN / name).open(encoding="utf8", newline="") as stream:
        return list(csv.DictReader(stream))


def route(rid):
    return json.loads((DATA / "Regions" / rid / "route_endpoints.json").read_text("utf8"))


def test_derive_uses_authored_route(monkeypatch, capsys):
    rid = "dk65-grajewo-01"
    region = REGIONS[rid]
    exported_path = DATA / "Regions" / rid / "route_start.json"
    monkeypatch.setattr(sys, "argv", ["regions.py", "--derive", rid])

    if exported_path.is_file():
        regions.main()
        out = capsys.readouterr().out
        exported = json.loads(exported_path.read_text("utf8"))
        pts = [(region.origin[0] + e, region.origin[1] + n) for e, n in exported["points_en"]]
        xs, ys = zip(*pts)
        bounds = [round(v, 1) for v in (min(xs), min(ys), max(xs), max(ys))]
        assert "route source: exported route_start.json" in out
        assert f"route bounds {bounds}" in out

    real_is_file = Path.is_file
    monkeypatch.setattr(Path, "is_file", lambda self: False if self == exported_path else real_is_file(self))
    regions.main()
    out = capsys.readouterr().out
    endpoints = route(rid)
    xs, ys = zip(endpoints["start_epsg2180"], *endpoints.get("via_epsg2180", []), endpoints["end_epsg2180"])
    bounds = [round(v, 1) for v in (min(xs), min(ys), max(xs), max(ys))]
    assert "route source: authored EPSG:2180 points" in out
    assert f"route bounds {bounds}" in out


def test_northbound_chain():
    ids = [f"dk65-grajewo-{i:02d}" for i in range(1, 24)]
    stage = json.loads((DATA / "build_regions.d67-etap3.json").read_text("utf8"))
    assert stage["regions"] == ["d67-full", *ids]
    chain = list(zip(["monki", *ids[:-1]], ids))
    assert [(r["depends_on"], r["tile"]) for r in rows("queue.csv")] == chain
    seams = rows("szwy.csv")
    assert [(r["z"], r["do"]) for r in seams] == chain
    for seam, (prev, rid) in zip(seams, chain):
        a, b = REGIONS[prev], REGIONS[rid]
        x, y, east, north = b.bbox
        assert east-x == north-y == 2048
        assert (x-776971) % 2048 == (y-595199) % 2048 == 0
        assert all(other.id == rid or not box(*other.bbox).intersection(box(*b.bbox)).area for other in REGIONS.values())
        shared = box(*a.bbox).intersection(box(*b.bbox))
        assert route(rid)["description"].strip()
        p = Point(route(rid)["start_epsg2180"])
        assert shared.length == 2048 and shared.covers(p)
        assert p.distance(Point(route(prev)["end_epsg2180"])) < 0.051
        assert p.distance(Point(list(map(float, seam["przecięcia_EPSG2180"].split())))) < 0.001
        folder = DATA / "Regions" / rid
        spec = yaml.safe_load((folder / "region.yaml").read_text("utf8"))
        assert tuple(spec["bbox"][k] for k in ("xmin","ymin","xmax","ymax")) == b.bbox
        assert (spec["origin"]["x"], spec["origin"]["y"]) == b.origin
        assert (spec["teryt_powiat"], *spec.get("teryt_powiat_extra", [])) == b.powiaty
        assert not spec.get("definition_only") and spec.get("products")
        assert (folder / "roads.graph.json").is_file()
    assert box(*REGIONS[ids[-1]].bbox).contains(Point(route(ids[-1])["end_epsg2180"]))


def test_procurement_and_hgv():
    tiles = {r["tile"] for r in rows("queue.csv")}
    assert {r["region"] for r in rows("pokrycie.csv")} == tiles
    assert {r["region"] for r in rows("paczki-powiatowe.csv")} == tiles
    sheets = rows("arkusze.csv")
    for product in ("NMT", "ORTO"):
        assert {r["region"] for r in sheets if r["produkt"] == product} == tiles
    segments = rows("hgv.csv")
    assert float(segments[0]["od_m"]) == 0
    assert 34664 < float(segments[-1]["do_m"]) < 34666
    assert all(a["do_m"] == b["od_m"] for a,b in zip(segments,segments[1:]))
    assert all(r["maxaxleload"] == "10" for r in segments)


def test_corner_routes_are_streaming_only():
    marked = set()
    for row in rows("queue.csv"):
        rid = row["tile"]
        endpoints = route(rid)
        if not endpoints.get("no_standalone_start"):
            continue
        marked.add(rid)
        xmin, ymin, xmax, ymax = REGIONS[rid].bbox
        a = endpoints["start_epsg2180"]
        b = endpoints["end_epsg2180"]
        # Two adjacent tile edges, with no start via the standalone menu.
        assert ((a[0] in (xmin, xmax) and b[1] in (ymin, ymax)) or
                (a[1] in (ymin, ymax) and b[0] in (xmin, xmax)))
    assert marked == {f"dk65-grajewo-{i:02d}" for i in (6, 11, 13, 22)}


def test_local_procurement():
    sheets = rows("arkusze.csv")
    assert all(r["status"] == "LOKALNIE" and r["lata_lokalne"] for r in sheets)
    local_sheets = set()
    for pattern in ("gugik-nmt-*.json", "gugik-orto-*-rgb-0p25-*.json"):
        for path in (DATA / "SourceManifests").glob(pattern):
            # KTL raw ASC/XYZ manifests use a different schema without 1:5000 sheet godlo/akt_rok.
            if path.name.startswith("gugik-nmt-ktl-"):
                continue
            manifest = json.loads(path.read_text("utf8"))
            for entry in manifest["files"]:
                local_sheets.add((manifest["product"], entry["godlo"], entry["akt_rok"]))
    for sheet in sheets:
        for year in sheet["lata_lokalne"].split():
            assert (sheet["produkt"], sheet["godło_1_5000"], year) in local_sheets
    packages = rows("paczki-powiatowe.csv")
    products = {"bdot10k", "lod1-2024", "lod2-2017"}
    for entry in rows("queue.csv"):
        tile = REGIONS[entry["tile"]]
        core = set(powiaty_for_bbox(tile.bbox)) | set(tile.powiaty)
        ring = set(powiaty_for_bbox(ring_bbox(tile.origin)))
        if tile.id in {"dk65-grajewo-22", "dk65-grajewo-23"}:
            assert core == {"2004"}
            assert ring == {"2004", "2805"}
        expected = {(code, product, "kafel i far_field" if code in core else "far_field")
                    for code in core | ring for product in products}
        actual = [(row["teryt"], row["paczka"], row["zasięg"])
                  for row in packages if row["region"] == tile.id]
        assert len(actual) == len(expected) and set(actual) == expected
    for package in packages:
        assert package["status"] == "LOKALNIE"
        manifest = DATA / "SourceManifests" / f"gugik-{package['paczka']}-{package['teryt']}.json"
        assert manifest.is_file()
    for tile in rows("pokrycie.csv"):
        assert float(tile["NMT_proc_bbox"]) == float(tile["ORTO_proc_bbox"]) == 100
