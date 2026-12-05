import hashlib
import importlib.util
import json
import math
import shutil
import subprocess
import sys
from pathlib import Path

import pytest


REPO = Path(__file__).resolve().parents[2]
REGION = Path("Data/Regions/bialystok-industrial-c")
EXPORTS = ("gate3_segment.json", "gate3_cameras.json")
HEIGHTMAP_BYTES = 2049 * 2049 * 2


@pytest.fixture
def gate3(tmp_path):
    script = tmp_path / "scripts/gate3-segment.py"
    script.parent.mkdir()
    shutil.copyfile(REPO / "scripts/gate3-segment.py", script)
    region = tmp_path / REGION
    region.mkdir(parents=True)
    for name in ("region.yaml", "roads.graph.json", "route_start.json", "buildings.geojson"):
        shutil.copyfile(REPO / REGION / name, region / name)
    heightmap = tmp_path / "map input.r16"
    return script, region, heightmap


def export(script, heightmap):
    return subprocess.run(
        [sys.executable, "-B", str(script), "--heightmap", str(heightmap)],
        capture_output=True,
        text=True,
        encoding="utf-8",
        errors="replace",
        check=False,
    )


def write_heightmap(heightmap):
    heightmap.write_bytes(b"\x00\x80" * (HEIGHTMAP_BYTES // 2))


def reject_constant(token):
    raise ValueError(f"Invalid JSON constant: {token}")


def test_valid_gate3_exports(gate3):
    script, region, heightmap = gate3
    write_heightmap(heightmap)
    result = export(script, heightmap)
    assert result.returncode == 0, result.stderr
    segment, cameras = [
        json.loads((region / name).read_text(encoding="utf-8"), parse_constant=reject_constant)
        for name in EXPORTS
    ]
    assert segment["source"]["heightmap_sha256"] == hashlib.sha256(heightmap.read_bytes()).hexdigest()
    assert cameras["heightmap_available"] is True
    assert len(cameras["cameras"]) == 30
    assert all(
        math.isfinite(camera[field][2])
        for camera in cameras["cameras"]
        for field in ("pos", "look_at")
    )


@pytest.mark.parametrize("existing", [False, True], ids=["fresh", "existing"])
@pytest.mark.parametrize("invalid", ["missing", "truncated", "extra-byte"])
def test_invalid_heightmap_preserves_exports(gate3, invalid, existing):
    script, region, heightmap = gate3
    if existing:
        write_heightmap(heightmap)
        result = export(script, heightmap)
        assert result.returncode == 0, result.stderr
    before = export_hashes(region)
    invalid_map = heightmap.with_name(f"{invalid} input.r16")
    if invalid == "truncated":
        invalid_map.write_bytes(b"\x00\x80")
    elif invalid == "extra-byte":
        write_heightmap(invalid_map)
        with invalid_map.open("ab") as stream:
            stream.write(b"\x00")

    result = export(script, invalid_map)

    assert export_hashes(region) == before
    assert result.returncode != 0
    assert str(invalid_map) in result.stderr
    if invalid != "missing":
        assert str(HEIGHTMAP_BYTES) in result.stderr


def export_hashes(region):
    return {
        name: hashlib.sha256((region / name).read_bytes()).hexdigest()
        for name in EXPORTS
        if (region / name).exists()
    }


def test_gate3_rejects_nonfinite_json_before_writing_either_export(gate3):
    script, region, heightmap = gate3
    write_heightmap(heightmap)
    route_path = region / "route_start.json"
    route = json.loads(route_path.read_text(encoding="utf-8"))
    route["frame"] = float("nan")
    route_path.write_text(json.dumps(route), encoding="utf-8")

    result = export(script, heightmap)

    assert export_hashes(region) == {}
    assert result.returncode != 0
    assert "Gate 3 JSON" in result.stderr


def test_height_import_contract(gate3):
    script, _, heightmap = gate3
    spec = importlib.util.spec_from_file_location("gate3_segment", script)
    gate3_segment = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(gate3_segment)
    bbox = [0, 0, 2048, 2048]
    assert gate3_segment.Height(str(heightmap), bbox).ok is False
    write_heightmap(heightmap)
    height = gate3_segment.Height(str(heightmap), bbox)
    assert height.ok is True
    assert height.z(100.5, 200.5) == pytest.approx(142.50034332799267)
