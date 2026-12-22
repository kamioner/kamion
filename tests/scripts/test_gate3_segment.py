import hashlib
import importlib.util
import json
import math
import shutil
import subprocess
import sys
from pathlib import Path

import pytest
import yaml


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
    # main() reads the R16 decode from terrain.json (GR-K); region C's real values keep the exports identical
    (region / "terrain.json").write_text(json.dumps({"encoding": {
        "file": "Data/raw/derived/bialystok-industrial-c/heightmap_2049.r16",
        "decode": "z_m = offset_m + value * scale_m_per_unit",
        "offset_m": 120.0, "scale_m_per_unit": 0.000686655985351339,
    }}), encoding="utf-8")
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


def truncate_route(region, end):
    route_path = region / "route_start.json"
    route = json.loads(route_path.read_text(encoding="utf-8"))
    count = int(end / route["step_m"]) + 1
    for field in ("points_en", "edge", "maxspeed_kmh"):
        route[field] = route[field][:count]
    route["length_m"] = end
    route_path.write_text(json.dumps(route), encoding="utf-8")


@pytest.mark.parametrize(
    ("end", "subject", "sample", "required"),
    [
        (1694, "G3-B", "end", 1714),
        (1700, "G3-B", "end", 1714),
        (1712, "G3-B", "end", 1714),
        (1714, "g3b_eye_s1678", "look target", 1718),
        (1716, "g3b_eye_s1678", "look target", 1718),
    ],
)
def test_missing_route_station_preserves_exports(gate3, end, subject, sample, required):
    script, region, heightmap = gate3
    write_heightmap(heightmap)
    route_path = region / "route_start.json"
    full_route = route_path.read_bytes()
    truncate_route(region, end)

    fresh = export(script, heightmap)
    fresh_hashes = export_hashes(region)
    route_path.write_bytes(full_route)
    control = export(script, heightmap)
    assert control.returncode == 0, control.stderr
    before = export_hashes(region)
    assert len(before) == len(EXPORTS)
    truncate_route(region, end)

    retry = export(script, heightmap)

    for result in (fresh, retry):
        assert result.returncode == 2, result.stderr
        assert str(route_path) in result.stderr
        assert f"{subject} {sample} requires station {required} m" in result.stderr
        assert f"[0, {end}] m" in result.stderr
    assert fresh_hashes == {}
    assert export_hashes(region) == before


def test_last_required_route_station_is_inclusive(gate3):
    script, region, heightmap = gate3
    write_heightmap(heightmap)
    control = export(script, heightmap)
    assert control.returncode == 0, control.stderr
    full_cameras = (region / EXPORTS[1]).read_bytes()
    truncate_route(region, 1718)

    result = export(script, heightmap)

    assert result.returncode == 0, result.stderr
    assert (region / EXPORTS[1]).read_bytes() == full_cameras


def test_tangent_requires_route_station_before_camera_anchor(gate3):
    script, region, heightmap = gate3
    write_heightmap(heightmap)
    route_path = region / "route_start.json"
    route = json.loads(route_path.read_text(encoding="utf-8"))
    # A 100 m step snaps the first exterior camera's 40 m truck anchor to 0.
    stride = int(100 / route["step_m"])
    for field in ("points_en", "edge", "maxspeed_kmh"):
        route[field] = route[field][::stride]
    route["step_m"] = 100
    route["length_m"] = (len(route["points_en"]) - 1) * route["step_m"]
    route_path.write_text(json.dumps(route), encoding="utf-8")

    result = export(script, heightmap)

    assert result.returncode == 2, result.stderr
    assert str(route_path) in result.stderr
    assert "g3a_ext34_s0000 tangent backward requires station -2 m" in result.stderr
    assert f"[0, {route['length_m']}] m" in result.stderr
    assert export_hashes(region) == {}


def move_route_sample(region, station, location):
    config = yaml.safe_load((region / "region.yaml").read_text(encoding="utf-8"))
    bounds = config["bbox"]
    ox, oy = config["origin"]["x"], config["origin"]["y"]
    route_path = region / "route_start.json"
    route = json.loads(route_path.read_text(encoding="utf-8"))
    index = round(station / route["step_m"])
    assert index * route["step_m"] == station
    point = route["points_en"][index]
    for boundary, offset in location.items():
        axis, origin = (0, ox) if boundary.startswith("x") else (1, oy)
        point[axis] = bounds[boundary] + offset - origin
    route_path.write_text(json.dumps(route), encoding="utf-8")
    return (point[0] + ox, point[1] + oy), bounds


@pytest.mark.parametrize("existing", [False, True], ids=["fresh", "existing"])
@pytest.mark.parametrize(
    ("station", "boundary", "offset"),
    [
        (30, "xmin", -8),  # Driver-eye position, shifted forward from spawn.
        (30, "xmax", 8),
        (30, "ymin", -8),
        (30, "ymax", 8),
        (12, "xmin", -8),  # First route height.
        (70, "xmax", 8),  # First driver-eye look target.
    ],
)
def test_outside_r16_preserves_exports(gate3, station, boundary, offset, existing):
    script, region, heightmap = gate3
    write_heightmap(heightmap)
    if existing:
        result = export(script, heightmap)
        assert result.returncode == 0, result.stderr
    before = export_hashes(region)
    (easting, northing), bounds = move_route_sample(region, station, {boundary: offset})

    result = export(script, heightmap)

    assert result.returncode == 2, result.stderr
    assert export_hashes(region) == before
    assert str(heightmap) in result.stderr
    assert f"E={easting}, N={northing}" in result.stderr
    assert f"E=[{bounds['xmin']}, {bounds['xmax']}]" in result.stderr
    assert f"N=[{bounds['ymin']}, {bounds['ymax']}]" in result.stderr


@pytest.mark.parametrize(
    "edges",
    [
        ("xmin",), ("xmax",), ("ymin",), ("ymax",),
        ("xmin", "ymin"), ("xmin", "ymax"), ("xmax", "ymin"), ("xmax", "ymax"),
    ],
)
def test_r16_edges_and_corners_are_inclusive(gate3, edges):
    script, region, heightmap = gate3
    write_heightmap(heightmap)
    move_route_sample(region, 30, dict.fromkeys(edges, 0))

    result = export(script, heightmap)

    assert result.returncode == 0, result.stderr
    cameras = json.loads((region / EXPORTS[1]).read_text(encoding="utf-8"))["cameras"]
    assert len(cameras) == 30
    camera = next(camera for camera in cameras if camera["id"] == "g3a_eye_s0012")
    assert camera["pos"][2] == 145.0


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


def test_gate3_height_decode_comes_from_terrain_json(gate3):
    """GR-K: main() passes terrain.json's offset_m / scale_m_per_unit to Height (they used to be
    hardcoded in Height.z); changing the encoding must move every exported camera height."""
    script, region, heightmap = gate3
    write_heightmap(heightmap)  # every sample = 0x8000 = 32768
    assert export(script, heightmap).returncode == 0
    before = json.loads((region / "gate3_cameras.json").read_text(encoding="utf-8"))["cameras"][0]["pos"][2]
    terrain = json.loads((region / "terrain.json").read_text(encoding="utf-8"))
    terrain["encoding"]["offset_m"] = 200.0
    terrain["encoding"]["scale_m_per_unit"] = 0.001
    (region / "terrain.json").write_text(json.dumps(terrain), encoding="utf-8")
    assert export(script, heightmap).returncode == 0
    after = json.loads((region / "gate3_cameras.json").read_text(encoding="utf-8"))["cameras"][0]["pos"][2]
    assert after - before == pytest.approx((200.0 - 120.0) + 32768 * (0.001 - 0.000686655985351339), abs=1e-3)
