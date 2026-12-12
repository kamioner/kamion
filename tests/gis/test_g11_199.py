"""Offline inputs with real manifests and SHA reads in a temporary root."""
import hashlib
import json
import sys
from pathlib import Path

import pytest

from tools.worldgen import regions, wave_inputs, wave_preflight as wave


@pytest.fixture
def inventory(tmp_path, monkeypatch):
    manifests = tmp_path / "Data/SourceManifests"
    manifests.mkdir(parents=True)
    tile = tmp_path / "tiles/T"
    tile.mkdir(parents=True)
    (tile / "region.yaml").write_text(
        "teryt_powiat: 1\norigin: {x: 0, y: 0}\nbbox: {xmin: 0, ymin: 0, xmax: 1, ymax: 1}\n"
    )
    monkeypatch.setattr(wave, "ROOT", tmp_path)
    monkeypatch.setattr(wave, "REGIONS", tile.parent)
    monkeypatch.setattr(wave, "MANIFESTS", manifests)
    monkeypatch.setattr(wave.powiaty, "powiaty_for_bbox", lambda bbox: ["1"])
    monkeypatch.setattr(wave.fetch_osm, "cached_pbf", lambda: tmp_path)
    monkeypatch.setattr(wave, "restrictions", lambda tiles: None)
    monkeypatch.setattr(regions, "source_pins", lambda tile: {})

    def manifest(name, filename):
        path = tmp_path / filename
        path.write_bytes(filename.encode())
        digest = hashlib.sha256(path.read_bytes()).hexdigest()
        record = dict(local_path=filename, size_bytes=path.stat().st_size, sha256=digest, godlo=name)
        data = dict(files=[record], license="", attribution="", provider="", product=name)
        (manifests / f"gugik-{name}.json").write_text(json.dumps(data))
        return f"{name},gugik-{name},{filename},{digest}\n"

    manifest("bdot10k-1", "shared.zip")
    manifest("lod1-2024-1", "county.zip")
    manifest("lod2-2017-1", "model.zip")
    pins = manifest("nmt-a", "grid") + manifest("orto-b", "photo")
    (tmp_path / "cache.csv").write_text("godlo,manifest,local_path,sha256\n" + pins)
    (tmp_path / "queue.csv").write_text("tile\nT\n")
    (tmp_path / "arkusze.csv").write_text(
        "region,produkt,godło_1_5000,status\nT,NMT,nmt-a,LOKALNIE\nT,ORTO,orto-b,LOKALNIE\n",
        encoding="utf8",
    )
    (tmp_path / "paczki-powiatowe.csv").write_text("region,paczka,teryt,status\nT,bdot10k,1,LOKALNIE\n")
    return tmp_path


def test_reads(inventory, monkeypatch):
    opened = []
    original = Path.open

    def track(path, mode="r", *args, **kwargs):
        if mode == "rb" and path.parent == inventory:
            opened.append(path.name)
        return original(path, mode, *args, **kwargs)

    monkeypatch.setattr(Path, "open", track)
    monkeypatch.setattr(sys, "argv", ["wave_preflight", "inputs", str(inventory), "--tiles", "T"])
    wave.main()
    assert opened == ["shared.zip", "county.zip", "model.zip", "grid", "photo", "shared.zip"]
    print(opened, sum((inventory / name).stat().st_size for name in opened))
