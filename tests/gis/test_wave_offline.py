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


def test_full_wave_offline(tmp_path):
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


@pytest.mark.parametrize("hole", [(2, 2), (0, 0), None])
def test_terrain_margin(tmp_path, monkeypatch, hole):
    asc = tmp_path / "sheet.asc"
    grid = [["123"] * 5 for _ in range(5)]
    if hole:
        grid[hole[0]][hole[1]] = "9999"
    asc.write_text("ncols 5\nnrows 5\nxllcenter 0\nyllcenter 0\ncellsize 1\nNODATA_value 9999\n"
                   + "\n".join(" ".join(row) for row in grid))
    monkeypatch.setattr(build_region, "manifest_files", lambda ident: [asc])
    region = SimpleNamespace(id="fixture", bbox=(1, 1, 3, 3))
    if hole:
        with pytest.raises(ValueError, match="1 missing NMT"):
            build_region.build_terrain(region, tmp_path, tmp_path, "fixture", margin=1)
        assert not list(tmp_path.glob("*.r16"))
    else:
        meta, grid = build_region.build_terrain(region, tmp_path, tmp_path, "fixture", margin=1)
        assert meta["missing_samples"] == 0 and grid.shape == (3, 3)

def test_wave20_requires_accepted_inventory(tmp_path):
    plan = tmp_path / "plan"
    shutil.copytree(ROOT / "Data/Plans/d67-etap2", plan)
    assert len(rows(plan / "queue.csv")) == 13
    with pytest.raises(FileNotFoundError, match="cache.csv"):
        regional_inputs(tmp_path, plan, write=True)
    (plan / "cache.csv").write_text("manifest,godlo,local_path,sha256\n", encoding="utf8")
    with pytest.raises(ValueError, match="odbioru"):
        regional_inputs(tmp_path, plan, write=True)
    assert not list(tmp_path.rglob("*.gugik-availability.json"))
