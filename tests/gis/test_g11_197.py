"""B-197: cały filtr musi należeć do planu przed sprawdzaniem cache."""
import hashlib
import json

import pytest

from tools.worldgen import regions, wave_inputs


@pytest.fixture
def plan(tmp_path, monkeypatch):
    monkeypatch.setattr(regions, "source_pins", lambda tile: {})
    directory = tmp_path / "Data/SourceManifests"
    directory.mkdir(parents=True)
    (tmp_path / "sample").write_bytes(b"x")
    digest = hashlib.sha256(b"x").hexdigest()
    record = dict(godlo="A", local_path="sample", sha256=digest, size_bytes=1)
    pins = ["manifest,godlo,local_path,sha256"]
    sheets = ["region,produkt,godło_1_5000,status"]
    for product in ("NMT", "ORTO"):
        name = f"gugik-{product.lower()}-sample"
        source = dict(license="", attribution="", provider="", product=product, files=[record])
        (directory / f"{name}.json").write_text(json.dumps(source), encoding="utf8")
        pins.append(f"{name},A,sample,{digest}")
        sheets.append(f"pilot,{product},A,LOKALNIE")
    (directory / "gugik-test-A.json").write_text(json.dumps({"files": [record]}), encoding="utf8")
    (tmp_path / "queue.csv").write_text("tile\npilot\n", encoding="utf8")
    (tmp_path / "cache.csv").write_text("\n".join(pins), encoding="utf8")
    (tmp_path / "arkusze.csv").write_text("\n".join(sheets), encoding="utf8")
    (tmp_path / "paczki-powiatowe.csv").write_text(
        "region,paczka,teryt,status\npilot,test,A,LOKALNIE\n", encoding="utf8")
    return tmp_path


@pytest.mark.parametrize("tiles", [["pliot"], ["pilot", "pliot"]])
def test_unknown_tile_rejects_entire_write(plan, tiles):
    directory = plan / "Data/SourceManifests"
    before = set(directory.iterdir())
    with pytest.raises(ValueError, match="pliot"):
        wave_inputs.regional_inputs(plan, plan, write=True, tiles=tiles)
    assert set(directory.iterdir()) == before


def test_preflight_reports_all_unknown_before_cache(plan, monkeypatch):
    monkeypatch.setattr(wave_inputs, "sha256_of", lambda path: pytest.fail("Odczyt cache"))
    with pytest.raises(ValueError, match="abc, pliot$"):
        wave_inputs.regional_inputs(plan, plan, tiles=["pliot", "pilot", "abc", "pliot"],
                                    check_indexes=False)


@pytest.mark.parametrize("tiles", [[], ["pilot"]])
def test_valid_selection_writes_index(plan, tiles):
    wave_inputs.regional_inputs(plan, plan, write=True, tiles=tiles)
    assert (plan / "Data/SourceManifests/pilot.gugik-availability.json").is_file()


def test_refresh_is_selectable_without_processing_other_tiles(plan):
    (plan / "queue.csv").write_text("tile\nother\n", encoding="utf8")
    (plan / "odswiezane.csv").write_text("tile\npilot\n", encoding="utf8")
    wave_inputs.regional_inputs(plan, plan, write=True, tiles=["pilot"])
    assert (plan / "Data/SourceManifests/pilot.gugik-availability.json").is_file()
