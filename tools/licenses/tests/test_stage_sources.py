import json
import runpy
import shutil

import pytest

from stage_sources import INDEX, MANIFESTS, PLANS, ROOT, STAGES, read_csv, read_json, render_index, stage_sources
from test_attributions import LICENSES_MD, visible_text


PRODUCT_NOTICES = {
    "NMT": "numeryczny model terenu (NMT)",
    "NMPT": "Numeryczny model pokrycia terenu (NMPT)",
    "ORTO": "ortofotomapa",
    "BDOT10k": "BDOT10k",
    "Budynki3D LoD1": "LoD1 (2024)",
    "Budynki3D LoD2": "LoD2 (2017)",
    "PRG": "Państwowy Rejestr Granic (PRG)",
}


@pytest.mark.parametrize("status", ["LOKLANIE", ""])
@pytest.mark.parametrize("previous_index", [None, b"previous index\r\n"])
def test_invalid_county_status_stops_cli_before_index_write(tmp_path, status, previous_index):
    script = tmp_path / "tools/licenses/stage_sources.py"
    script.parent.mkdir(parents=True)
    shutil.copyfile(ROOT / "tools/licenses/stage_sources.py", script)

    plan = tmp_path / "Data/Plans/d67-etap1"
    plan.mkdir(parents=True)
    (plan / "cache.csv").write_text("manifest\n", encoding="utf-8")
    table = plan / "paczki-powiatowe.csv"
    table.write_text(
        'region,teryt,paczka,status\n"first\ntile",2002,bdot10k,LOKALNIE\n\n'
        f'"second\ntile",2008,bdot10k,{status}\n',
        encoding="utf-8-sig",
    )
    index = tmp_path / "docs/LICENSES-ETAPY.md"
    index.parent.mkdir()
    if previous_index is not None:
        index.write_bytes(previous_index)

    with pytest.raises(SystemExit) as failure:
        runpy.run_path(str(script), run_name="__main__")

    assert failure.value.code == f"{table}:5: invalid status {status!r}; expected 'LOKALNIE'"
    if previous_index is None:
        assert not index.exists()
    else:
        assert index.read_bytes() == previous_index


@pytest.mark.parametrize(("header", "record", "field", "positions"), [
    ("region,teryt,paczka,status,teryt", "tile,2008,bdot10k,LOKALNIE,2002", "teryt", "2, 5"),
    ("teryt,region,teryt,paczka,status", "2002,tile,2008,bdot10k,LOKALNIE", "teryt", "1, 3"),
    ("region,teryt,paczka,status,teryt", "tile,2008,bdot10k,LOKALNIE,2008", "teryt", "2, 5"),
    ("region,teryt,paczka,status,paczka", "tile,2008,bdot10k,LOKALNIE,orto", "paczka", "3, 5"),
    ("region,teryt,paczka,status,status", "tile,2008,bdot10k,LOKLANIE,LOKALNIE", "status", "4, 5"),
])
@pytest.mark.parametrize("previous_index", [None, b"previous index\r\n"])
def test_duplicate_county_header_stops_cli_before_index_write(tmp_path, header, record, field, positions, previous_index):
    script = tmp_path / "tools/licenses/stage_sources.py"
    script.parent.mkdir(parents=True)
    shutil.copyfile(ROOT / "tools/licenses/stage_sources.py", script)

    plan = tmp_path / "Data/Plans/d67-etap1"
    plan.mkdir(parents=True)
    (plan / "cache.csv").write_text("manifest\n", encoding="utf-8")
    table = plan / "paczki-powiatowe.csv"
    table.write_text(f"{header}\n{record}\n", encoding="utf-8-sig")

    index = tmp_path / "docs/LICENSES-ETAPY.md"
    index.parent.mkdir()
    if previous_index is not None:
        index.write_bytes(previous_index)

    with pytest.raises(SystemExit) as failure:
        runpy.run_path(str(script), run_name="__main__")

    assert failure.value.code == f"{table}:1: duplicate {field!r} header at columns {positions}"
    if previous_index is None:
        assert not index.exists()
    else:
        assert index.read_bytes() == previous_index


@pytest.mark.parametrize(("datasets", "diagnostic"), [
    (None, "missing required keys: datasets.NMT, datasets.ORTO"),
    ({}, "missing required keys: datasets.NMT, datasets.ORTO"),
    ({"NMT": "nmt"}, "missing required keys: datasets.ORTO"),
    ({"ORTO": "orto"}, "missing required keys: datasets.NMT"),
    ({"NMT": "nmt", "ORTO": ""}, "datasets.ORTO must name a source manifest"),
    ({"NMT": "nmt", "ORTO": "absent"}, "datasets.ORTO references missing source manifest absent.json"),
    (
        {"NMT": "neighbor", "ORTO": "orto"},
        "datasets.NMT references neighbor.json with region 'neighbor'; expected 'offline'",
    ),
    (
        {"NMT": "orto", "ORTO": "nmt"},
        "datasets.NMT references orto.json with product 'ORTO'; expected 'NMT'",
    ),
])
@pytest.mark.parametrize("previous_index", [None, b"previous index\r\n"])
def test_invalid_availability_stops_cli_before_index_write(tmp_path, datasets, diagnostic, previous_index):
    script = tmp_path / "tools/licenses/stage_sources.py"
    script.parent.mkdir(parents=True)
    shutil.copyfile(ROOT / "tools/licenses/stage_sources.py", script)

    plan = tmp_path / "Data/Plans/d67-etap1"
    plan.mkdir(parents=True)
    (plan / "cache.csv").write_text("manifest\n", encoding="utf-8")
    (plan / "paczki-powiatowe.csv").write_text("status\n", encoding="utf-8")
    (plan / "queue.csv").write_text("tile\nawaiting-data\noffline\n", encoding="utf-8")

    manifest = tmp_path / "Data/SourceManifests/offline.gugik-availability.json"
    manifest.parent.mkdir()
    payload = {"region": "neighbor", "products": {"NMT": [{}], "ORTO": [{}], "NMPT": []}}
    if datasets is not None:
        payload["datasets"] = datasets
    manifest.write_text(json.dumps(payload), encoding="utf-8")
    for source, product, region in (
        ("nmt", "NMT", "offline"),
        ("orto", "ORTO", "offline"),
        ("neighbor", "NMT", "neighbor"),
    ):
        (manifest.parent / f"{source}.json").write_text(
            json.dumps({"product": product, "region": region}), encoding="utf-8"
        )

    index = tmp_path / "docs/LICENSES-ETAPY.md"
    index.parent.mkdir()
    if previous_index is not None:
        index.write_bytes(previous_index)

    with pytest.raises(SystemExit) as failure:
        runpy.run_path(str(script), run_name="__main__")

    assert failure.value.code == f"{manifest}: {diagnostic}"
    if previous_index is None:
        assert not index.exists()
    else:
        assert index.read_bytes() == previous_index


@pytest.mark.parametrize(("filename", "product"), [("terrain.json", "nmt"), ("ortho.json", "orto")])
@pytest.mark.parametrize("previous_index", [None, b"previous index\r\n"])
def test_missing_availability_with_offline_pin_stops_cli_before_index_write(tmp_path, filename, product, previous_index):
    script = tmp_path / "tools/licenses/stage_sources.py"
    script.parent.mkdir(parents=True)
    shutil.copyfile(ROOT / "tools/licenses/stage_sources.py", script)

    plan = tmp_path / "Data/Plans/d67-etap1"
    plan.mkdir(parents=True)
    (plan / "cache.csv").write_text("manifest\ngugik-nmt-cache\n", encoding="utf-8")
    (plan / "paczki-powiatowe.csv").write_text("status\n", encoding="utf-8")
    (plan / "queue.csv").write_text("tile\nawaiting-data\ncached\noffline\n", encoding="utf-8")

    manifests = tmp_path / "Data/SourceManifests"
    manifests.mkdir()
    (manifests / "wave-offline-nmt-awaiting-data.json").write_text("{}", encoding="utf-8")
    for tile, name, source in (
        ("cached", "terrain.json", "gugik-nmt-cache"),
        ("offline", filename, f"wave-offline-{product}-offline"),
    ):
        metadata = tmp_path / "Data/Regions" / tile / name
        metadata.parent.mkdir(parents=True)
        metadata.write_text(json.dumps({"source_manifest": source}), encoding="utf-8")

    index = tmp_path / "docs/LICENSES-ETAPY.md"
    index.parent.mkdir()
    if previous_index is not None:
        index.write_bytes(previous_index)

    with pytest.raises(SystemExit) as failure:
        runpy.run_path(str(script), run_name="__main__")

    availability = manifests / "offline.gugik-availability.json"
    assert failure.value.code == (
        f"{availability}: stage 1, tile offline: missing availability for offline sources "
        f"wave-offline-{product}-offline"
    )
    if previous_index is None:
        assert not index.exists()
    else:
        assert index.read_bytes() == previous_index


def test_stage_manifests_have_registered_and_visible_attributions():
    sources = stage_sources()
    assert INDEX.read_text(encoding="utf-8") == render_index(sources)
    assert f"({INDEX.name})" in LICENSES_MD.read_text(encoding="utf-8")

    text = visible_text()
    osm = text.split("\nOpenStreetMap\n", 1)[1].split("\nGłówny Urząd", 1)[0]
    gugik = text.split("\nGłówny Urząd Geodezji i Kartografii\n", 1)[1].split("\nBank Danych", 1)[0]
    for source in sources:
        manifest = read_json(MANIFESTS / f"{source}.json")
        # The in-game text derives the licence and product notice from the
        # manifest, with punctuation adapted for shared provider paragraphs.
        credit = manifest["attribution"].replace(", CC BY 4.0", "")
        if source == "osm-geofabrik-podlaskie":
            assert credit in osm and manifest["license"] in osm, source
        else:
            assert credit in gugik and PRODUCT_NOTICES[manifest["product"]] in gugik, source
            if manifest["product"].startswith("Budynki3D"):
                assert "CC BY 4.0" in manifest["license"] and "CC BY 4.0" in gugik, source


@pytest.mark.parametrize("stage", STAGES)
def test_stage_cache_pins_files_from_the_attributed_manifests(stage):
    manifests = {}
    for row in read_csv(PLANS / f"d67-etap{stage}" / "cache.csv"):
        source = row["manifest"]
        if source not in manifests:
            manifest = read_json(MANIFESTS / f"{source}.json")
            manifests[source] = {(entry["local_path"], entry["sha256"]) for entry in manifest["files"]}
        assert (row["local_path"], row["sha256"]) in manifests[source], (source, row["local_path"])


def test_cc0_manifest_has_registered_attributions_and_current_screen_text():
    manifest = read_json(ROOT / "art-source/world/cc0/cc0_manifest.json")
    registry = LICENSES_MD.read_text(encoding="utf-8")
    for asset in manifest["assets"]:
        register_rows = [line for line in registry.splitlines() if line.startswith(f'| `{asset["id"]}` |')]
        assert any(asset["page"] in line and asset["license"] in line for line in register_rows), asset["id"]

    text = visible_text()
    draft = (ROOT / "docs/owner/ATTRIBUTION-SCREEN-DRAFT.md").read_text(encoding="utf-8")
    assets = {asset["id"]: asset for asset in manifest["assets"]}
    for asset_id in ("cobblestone_03", "cobblestone_floor_08"):
        asset = assets[asset_id]
        assert asset["name"] in text and asset["name"] in draft
        assert all(author in text for author in asset["authors"])
    assert ("ambientCG" in text) == any(asset["source"] == "ambientcg" for asset in assets.values())
