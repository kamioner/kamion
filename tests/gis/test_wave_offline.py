import csv
import hashlib
import json
import shutil
from pathlib import Path
from types import SimpleNamespace

import pytest

import build_region
from wave_inputs import regional_inputs, rows

ROOT = Path(__file__).resolve().parents[2]


@pytest.fixture
def offline_inventory(tmp_path):
    """Use the tracked sheet assignments and source metadata with tiny synthetic cache files."""
    plan = tmp_path / "plan"
    shutil.copytree(ROOT / "Data/Plans/d67-etap1", plan)
    directory = tmp_path / "Data/SourceManifests"
    directory.mkdir(parents=True)
    pins = rows(plan / "cache.csv")
    ids = {p["manifest"] for p in pins}
    ids.update(f"gugik-{p['paczka']}-{p['teryt']}" for p in rows(plan / "paczki-powiatowe.csv"))
    for ident in ids:
        source = json.loads((ROOT / "Data/SourceManifests" / (ident + ".json")).read_text(encoding="utf8"))
        for record in source["files"]:
            path = tmp_path / record["local_path"]
            path.parent.mkdir(parents=True, exist_ok=True)
            data = record["sha256"].encode("ascii")
            path.write_bytes(data)
            digest = hashlib.sha256(data).hexdigest()
            for pin in pins:
                if pin["manifest"] == ident and pin["local_path"] == record["local_path"]:
                    assert pin["sha256"] == record["sha256"]
                    pin["sha256"] = digest
            record.update(sha256=digest, size_bytes=len(data))
        (directory / (ident + ".json")).write_text(json.dumps(source), encoding="utf8")
    with (plan / "cache.csv").open("w", newline="", encoding="utf8") as stream:
        writer = csv.DictWriter(stream, fieldnames=pins[0])
        writer.writeheader()
        writer.writerows(pins)
    return plan, directory, pins


def test_full_wave_offline(tmp_path, offline_inventory):
    plan, directory, pins = offline_inventory
    with pytest.raises(ValueError, match="indeks"):
        regional_inputs(tmp_path, plan)
    regional_inputs(tmp_path, plan, write=True)
    regional_inputs(tmp_path, plan)
    indexes = list(directory.glob("*.gugik-availability.json"))
    assert len(indexes) == 14
    indexes[0].write_text("{}", encoding="utf8")
    with pytest.raises(ValueError, match="indeks"):
        regional_inputs(tmp_path, plan)
    (tmp_path / pins[0]["local_path"]).write_bytes(b"damage")
    with pytest.raises(ValueError, match="cache"):
        regional_inputs(tmp_path, plan, write=True)


@pytest.mark.parametrize("selection", ["all", "queue", "refresh"])
def test_regional_inputs_valid_selection(tmp_path, offline_inventory, selection):
    plan, directory, _ = offline_inventory
    queued = rows(plan / "queue.csv")
    pilot, refreshed = queued[0]["tile"], queued[-1]["tile"]
    with (plan / "queue.csv").open("w", encoding="utf8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=queued[0])
        writer.writeheader()
        writer.writerows(queued[:-1])
    (plan / "odswiezane.csv").write_text(f"tile\n{refreshed}\n", encoding="utf8")
    tiles, expected = {
        "all": ([], {row["tile"] for row in queued}),
        "queue": ([pilot], {pilot}),
        "refresh": ([refreshed], {refreshed}),
    }[selection]
    regional_inputs(tmp_path, plan, write=True, tiles=tiles)
    regional_inputs(tmp_path, plan, tiles=tiles)
    assert {path.name for path in directory.glob("*.gugik-availability.json")} == {
        f"{tile}.gugik-availability.json" for tile in expected
    }


@pytest.mark.parametrize("mixed", [False, True], ids=["typo", "mixed"])
def test_regional_inputs_rejects_unknown_selection(tmp_path, offline_inventory, mixed):
    plan, directory, _ = offline_inventory
    pilot = rows(plan / "queue.csv")[0]["tile"]
    tiles = [pilot, "z-unknown", "pliot"] if mixed else ["pliot"]
    message = "Nieznane ID kafli: pliot, z-unknown" if mixed else "Nieznane ID kafli: pliot"
    before = {path.name: path.read_bytes() for path in directory.iterdir()}
    with pytest.raises(ValueError, match=message):
        regional_inputs(tmp_path, plan, write=True, tiles=tiles)
    assert {path.name: path.read_bytes() for path in directory.iterdir()} == before
    with pytest.raises(ValueError, match=message):
        regional_inputs(tmp_path, plan, tiles=tiles, check_indexes=False)


@pytest.mark.parametrize("product", ["NMT", "ORTO"])
@pytest.mark.parametrize("field", ["attribution", "license", "provider", "product"])
def test_regional_manifest_rejects_mixed_metadata(tmp_path, product, field):
    directory = tmp_path / "Data/SourceManifests"
    directory.mkdir(parents=True)
    plan = tmp_path / "plan"
    plan.mkdir()
    (plan / "queue.csv").write_text("tile\nfixture\n", encoding="utf8")
    (plan / "paczki-powiatowe.csv").write_text(
        "region,paczka,teryt,status\nfixture,bdot10k,2002,LOKALNIE\n", encoding="utf8",
    )

    def write_source(ident, **metadata):
        data = ident.encode("ascii")
        filename = f"{ident}.bin"
        (tmp_path / filename).write_bytes(data)
        record = dict(godlo=ident, local_path=filename, sha256=hashlib.sha256(data).hexdigest(),
                      size_bytes=len(data))
        (directory / f"{ident}.json").write_text(
            json.dumps(dict(metadata, files=[record])), encoding="utf8",
        )
        return record

    write_source("gugik-bdot10k-2002")
    sheets = []
    pins = []
    records = {}
    metadata = dict(attribution="Źródło testowe", license="Licencja testowa", provider="Dostawca testowy")
    for kind in ("NMT", "ORTO"):
        records[kind] = []
        for suffix in ("a", "b"):
            ident = f"gugik-{kind.lower()}-{suffix}"
            record = write_source(ident, product=kind, **metadata)
            records[kind].append(record)
            sheets.append(dict(region="fixture", produkt=kind, godło_1_5000=ident, status="LOKALNIE"))
            pins.append(dict(manifest=ident, **record))

    def write_csv(name, entries):
        with (plan / name).open("w", encoding="utf8", newline="") as stream:
            writer = csv.DictWriter(stream, fieldnames=entries[0])
            writer.writeheader()
            writer.writerows(entries)

    write_csv("arkusze.csv", sheets)
    write_csv("cache.csv", pins)
    regional_inputs(tmp_path, plan, write=True)
    indexes = sorted(directory.glob("wave-offline-*.json")) + [directory / "fixture.gugik-availability.json"]
    before = [path.read_bytes() for path in indexes]
    for kind, raw in zip(("NMT", "ORTO"), before):
        assert json.loads(raw) == dict(metadata, id=f"wave-offline-{kind.lower()}-fixture",
                                       region="fixture", product=kind, files=records[kind])
    assert json.loads(before[2])["products"] == records

    left = f"gugik-{product.lower()}-a"
    right = f"gugik-{product.lower()}-b"
    write_source(right, **(dict(metadata, product=product) | {field: "Inna wartość testowa"}))
    errors = []
    for order in (1, -1):
        write_csv("arkusze.csv", sheets[::order])
        write_csv("cache.csv", pins[::order])
        for options in ({"write": True}, {"check_indexes": False}):
            with pytest.raises(ValueError, match=field) as error:
                regional_inputs(tmp_path, plan, **options)
            errors.append(str(error.value))
            assert [path.read_bytes() for path in indexes] == before
    assert len(set(errors)) == 1
    assert all(value in errors[0] for value in ("fixture", product, left, right))


@pytest.mark.parametrize(("hole", "road", "error"), [
    (None, False, None),
    ((1, 3), False, None),  # outer margin
    ((3, 3), False, None),  # tile interior
    ((3, 3), True, None),
    ((1, 3), True, None),  # same road continues into the margin
    ((0, 0), False, "not enclosed"),
])
def test_terrain_margin(tmp_path, monkeypatch, hole, road, error):
    import shapely

    asc = tmp_path / "sheet.asc"
    grid = [[str(100 + r + c) for c in range(7)] for r in range(7)]
    if hole:
        grid[hole[0]][hole[1]] = "9999"
    asc.write_text("ncols 7\nnrows 7\nxllcenter 773041\nyllcenter 594266\ncellsize 1\nNODATA_value 9999\n"
                   + "\n".join(" ".join(row) for row in grid))
    monkeypatch.setattr(build_region, "manifest_files", lambda ident: [asc])
    monkeypatch.setattr(build_region, "load_manifest", lambda ident: {"files": [{"godlo": "N-34-107-C-a-2-3"}]})
    region = SimpleNamespace(id="fixture", bbox=(773043, 594268, 773045, 594270))
    polygons = [shapely.box(773043, 594269, 773045, 594271)] if road else []
    def build():
        return build_region.build_terrain(region, tmp_path, tmp_path, "fixture", margin=2,
                                          road_footprints=lambda: shapely.STRtree(polygons))
    if error:
        with pytest.raises(ValueError, match=error):
            build()
        assert not list(tmp_path.glob("*.r16"))
        return
    meta, z = build()
    assert meta["missing_samples"] == 0 and z.shape == (3, 3)
    assert z[1, 1] == pytest.approx(106)
    if hole:
        x, y = 773041 + hole[1], 594272 - hole[0]
        assert meta["nmt_gap_fill"]["areas"] == [{"method": "IDW", "in_road": road, "samples": 1, "bbox_epsg2180": [x, y, x, y]}]
    else:
        assert "nmt_gap_fill" not in meta


def test_terrain_fallback_supplies_only_missing_nodes(tmp_path, monkeypatch):
    header = "ncols 2\nnrows 2\nxllcenter 0\nyllcenter 0\ncellsize 1\nNODATA_value -9999\n"
    primary = tmp_path / "primary.asc"
    primary.write_text(header + "101 -9999\n103 104\n", encoding="ascii")
    fallback = tmp_path / "fallback.asc"
    fallback.write_text(header + "201 202\n203 204\n", encoding="ascii")
    sheets = {"primary": primary, "fallback": fallback}
    digest = hashlib.sha256(fallback.read_bytes()).hexdigest()
    monkeypatch.setattr(build_region, "manifest_files", lambda ident: [sheets[ident]])
    monkeypatch.setattr(build_region, "load_manifest", lambda ident: {"files": [{"sha256": digest}]})
    region = SimpleNamespace(id="fixture", bbox=(0, 0, 1, 1))

    meta, z = build_region.build_terrain(region, tmp_path, tmp_path, "primary", fallback_nmt_id="fallback")
    assert z.tolist() == [[101, 202], [103, 104]]
    assert meta["missing_samples"] == 0
    assert meta["nmt_fallback"] == {"source_manifest": "fallback", "samples": 1, "margin_m": 0}
    assert "nmt_gap_fill" not in meta

    fallback.write_text(header + "201 222\n203 204\n", encoding="ascii")
    with pytest.raises(ValueError, match="SHA-256 mismatch"):
        build_region.build_terrain(region, tmp_path, tmp_path, "primary", fallback_nmt_id="fallback")


def test_large_gap_and_missing_sheet():
    import numpy as np
    import terrain
    z = np.zeros((10, 10))
    z[2:7, 2:6] = np.nan
    bounds = (773041, 594266, 773050, 594275)
    with pytest.raises(ValueError, match="20 samples"):
        terrain.repair_nmt(z, bounds, {"N-34-107-C-a-2-3"}, None)
    with pytest.raises(ValueError, match="Missing NMT sheet N-34-107-C-a-2-3"):
        terrain.repair_nmt(z, bounds, set(), None)


def test_wave20_requires_accepted_inventory(tmp_path):
    plan = tmp_path / "plan"
    shutil.copytree(ROOT / "Data/Plans/d67-etap2", plan, ignore=shutil.ignore_patterns("cache.csv"))
    assert len(rows(plan / "queue.csv")) == 13
    with pytest.raises(FileNotFoundError, match="cache.csv"):
        regional_inputs(tmp_path, plan, write=True)
    (plan / "cache.csv").write_text("manifest,godlo,local_path,sha256\n", encoding="utf8")
    with pytest.raises(ValueError, match="odbioru"):
        regional_inputs(tmp_path, plan, write=True)
    assert not list(tmp_path.rglob("*.gugik-availability.json"))


@pytest.mark.parametrize("offset", [(0, 1), (1, 1)])
def test_adjacent_road_holes_fail(offset):
    import numpy as np
    import shapely
    import terrain

    z = np.zeros((7, 7))
    z[3, 3] = z[3 + offset[0], 3 + offset[1]] = np.nan
    roads = shapely.STRtree([shapely.Point(773044, 594269)])
    with pytest.raises(ValueError, match="road footprint"):
        terrain.repair_nmt(z, (773041, 594266, 773047, 594272),
                           {"N-34-107-C-a-2-3"}, lambda: roads)
