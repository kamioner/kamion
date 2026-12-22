import hashlib
import importlib.util
import json
import os
import re
import runpy
import struct
import sys
from pathlib import Path
from zipfile import ZipFile

import pytest

REPO = Path(__file__).resolve().parents[2]
EXPORTER = REPO / "scripts/export-odbl-derivative.py"
EXPORTER_MODULE = runpy.run_path(str(EXPORTER))
EXPORT = EXPORTER_MODULE["export"]
NAV = Path("_Project/UI/Resources/CabDisplay/Nav")
STREAM = Path("_Project/World/Runtime/Streaming/Resources/WorldStreaming")
TILE_GRAPH = STREAM / "tile_graph.json"
ROUTE_LINKS = STREAM / "route_links.json"
MAP_PATH = NAV / "tile.bytes"
GRAPH_PATH = NAV / "tile_route.bytes"


def knav(*building_sources, last_index=2, mixed_road_name=0, route_names=(0,)):
    data = b"KNAV" + struct.pack("<H4f", 2, 0, 0, 20, 20)
    data += struct.pack("<HH", 1, 0)  # one empty name
    data += struct.pack("<H", 2)
    for source, width, name in [(1, 6, 0), (3, 9, mixed_road_name)]:
        data += struct.pack("<BBBfHH4f", source, 1, 0, width, name, 2, 0, 0, 20, 20)
    data += struct.pack("<H", len(building_sources))
    for number, source in enumerate(building_sources, start=1):
        index = last_index if number == len(building_sources) else 2
        data += struct.pack("<BH6f4H", source, 3, source, 1, 20, 1, 20, 20, 1, 0, 1, index)
    data += struct.pack("<BI", 3, len(route_names))
    for name in route_names:
        data += struct.pack("<ffHH", 20, 20, name, 50)
    return data


def krtg(version):
    data = b"KRTG" + struct.pack("<HHH", version, 1, 4) + b"Road"
    data += struct.pack("<IffBffB", 2, 0, 0, 0, 20, 20, 0)
    data += struct.pack("<IIIfBBHBBH", 1, 0, 1, 28.3, 1, 0, 0, 50, 1, 2)
    if version == 2:
        data += struct.pack("<HHHH", 1800, 800, 400, 1200)
    data += struct.pack("<4fHIIIB", 0, 0, 20, 20, 1, 0, 1, 0, 0)
    if version == 2:
        data += struct.pack("<IIBBBB", 1, 0, 1, 1, 4, 4)
    return data


@pytest.fixture
def assets(tmp_path):
    root = tmp_path / "Assets"
    inputs = {
        MAP_PATH: knav(2, 1, 3, 2),
        GRAPH_PATH: krtg(2),
    }
    for path in (
        Path("_Project/Gameplay/Resources/Regions/region_catalog.json"),
        ROUTE_LINKS,
        TILE_GRAPH,
        Path("_Project/Gameplay/Resources/Nav/nav_trips.json"),
    ):
        inputs[path] = (REPO / "game/Assets" / path).read_bytes()
    for path, data in inputs.items():
        source = root / path
        source.parent.mkdir(parents=True, exist_ok=True)
        source.write_bytes(data)
    (root / NAV / "tile.bytes.meta").write_text("Unity metadata", encoding="utf-8")
    (root / "unrelated.txt").write_text("Unrelated asset", encoding="utf-8")
    return root, inputs


@pytest.mark.parametrize("version", [1, 2, 3])
def test_export_preserves_valid_graph_bytes(assets, tmp_path, version):
    root, _ = assets
    if version == 3:
        graph = (REPO / "game/Assets" / NAV / "bialystok-bojary_route.bytes").read_bytes()
    else:
        graph = krtg(version)
    (root / GRAPH_PATH).write_bytes(graph)
    output = tmp_path / "graph.zip"
    EXPORT(root, output)
    with ZipFile(output) as archive:
        path = f"Assets/{GRAPH_PATH.as_posix()}"
        exported = archive.read(path)
        assert exported == graph
        manifest = json.loads(archive.read("manifest.json"))
        row = next(item for item in manifest["files"] if item["path"] == path)
        assert row["version"] == struct.unpack_from("<H", exported, 4)[0] == version
        assert row["size"] == len(exported)
        assert row["sha256"] == hashlib.sha256(exported).hexdigest()
        if version == 3:
            guide = archive.read("FORMAT.txt").decode("utf-8")
            assert "u16 version (1, 2 or 3)" in guide
            assert "v2/v3: u16 maxweight" in guide
            lane_offset = guide.index("v2/v3: u32 lane block count")
            via_offset = guide.index("v3 only: u32 via-way restriction count")
            assert lane_offset < via_offset
            via_layout = guide[via_offset:guide.index("Node flags", via_offset)]
            assert "u8 kind (0 no_*, 1 only_*), u16 directed edge count" in via_layout
            assert "u32 directed edge indexes" in via_layout
            assert "At least 3 edges" in via_layout
            assert "2 × edge index + reverse direction bit" in via_layout
            assert struct.unpack_from("<IBH3I", exported, len(exported) - 19) == (
                1, 1, 3, 1554, 1558, 652,
            )


@pytest.mark.parametrize(("version", "end"), [(1, 6), (2, 6), (1, -1), (2, -1), (2, -9), (2, 12)])
def test_export_rejects_truncated_graph(assets, tmp_path, version, end):
    root, _ = assets
    (root / GRAPH_PATH).write_bytes(krtg(version)[:end])
    output = tmp_path / "graph.zip"
    output.write_bytes(b"previous archive")
    with pytest.raises(ValueError, match="tile_route.bytes: truncated KRTG"):
        EXPORT(root, output)
    assert output.read_bytes() == b"previous archive"


def test_export_is_deterministic_and_omits_only_standalone_bdot_buildings(assets, tmp_path):
    root, inputs = assets
    first, second = tmp_path / "a.zip", tmp_path / "b.zip"
    assert EXPORT(root, first) == len(inputs)
    os.utime(root / NAV / "tile.bytes", (1_720_000_000, 1_720_000_000))
    EXPORT(root, second)
    assert first.read_bytes() == second.read_bytes()

    expected = {f"Assets/{path.as_posix()}": data for path, data in inputs.items()}
    map_entry = f"Assets/{MAP_PATH.as_posix()}"
    expected[map_entry] = knav(1, 3)
    with ZipFile(first) as archive:
        names = archive.namelist()
        assert names == sorted(set(expected) | {"FORMAT.txt", "README.txt", "ODbL-1.0.txt", "manifest.json"})
        assert archive.testzip() is None
        assert "© OpenStreetMap contributors" in archive.read("README.txt").decode("utf-8")
        license_text = archive.read("ODbL-1.0.txt").decode("utf-8")
        assert license_text == (REPO / "scripts/licenses/ODbL-1.0.txt").read_text(encoding="utf-8")
        assert "4.6 Access to Derivative Databases" in license_text
        manifest = json.loads(archive.read("manifest.json"))
        assert manifest["schema"] == "kamion/odbl-navigation-export/2"
        attribution = manifest["additional_attributions"]["bdot10k"]
        assert "Główny Urząd Geodezji i Kartografii" in attribution
        assert attribution in archive.read("README.txt").decode("utf-8")
        assert manifest["license"] == "https://opendatacommons.org/licenses/odbl/1-0/"
        assert manifest["license_file"] == "ODbL-1.0.txt"
        assert {row["path"] for row in manifest["files"]} == set(expected)
        for row in manifest["files"]:
            data = expected[row["path"]]
            assert archive.read(row["path"]) == data
            assert row["size"] == len(data)
            assert row["sha256"] == hashlib.sha256(data).hexdigest()
            kind = data[:4].decode("ascii") if row["path"].endswith(".bytes") else "JSON"
            assert row["format"] == kind
            assert row["version"] == (1 if kind == "JSON" else 2)
            if kind == "KNAV":
                assert row["input_sha256"] == hashlib.sha256(inputs[MAP_PATH]).hexdigest()
                assert row["omitted_bdot_buildings"] == 2
                assert row["exported_sources"] == {
                    "roads": {"osm": 1, "bdot": 0, "mixed": 1},
                    "buildings": {"osm": 1, "bdot": 0, "mixed": 1},
                    "start_route": {"source": "mixed", "point_count": 1},
                }


@pytest.mark.parametrize("source", [1, 3])
def test_export_rejects_retained_outline_index_equal_to_vertex_count(assets, tmp_path, source):
    root, _ = assets
    output = tmp_path / "nav.zip"
    (root / MAP_PATH).write_bytes(knav(2, source, last_index=2))
    EXPORT(root, output)
    with ZipFile(output) as archive:
        assert archive.read(f"Assets/{MAP_PATH.as_posix()}") == knav(source, last_index=2)
    previous = output.read_bytes()

    (root / MAP_PATH).write_bytes(knav(2, source, last_index=3))
    with pytest.raises(ValueError, match=r"tile\.bytes: KNAV building #2 triangle index 3 out of range for 3 vertices"):
        EXPORT(root, output)
    assert output.read_bytes() == previous


@pytest.mark.parametrize(("section", "bad_names"), [
    ("road", {"mixed_road_name": 1}),
    ("start route point", {"route_names": (0, 1)}),
])
def test_b531_export_cli_preserves_archive_on_invalid_name_index(
    assets, tmp_path, monkeypatch, capsys, section, bad_names,
):
    root, _ = assets
    output = tmp_path / "nav.zip"
    valid = knav(1, 3, route_names=(0, 0))
    (root / MAP_PATH).write_bytes(valid)
    monkeypatch.setattr(sys, "argv", [str(EXPORTER), "--assets-root", str(root), "--output", str(output)])
    EXPORTER_MODULE["main"]()
    assert "6 data files" in capsys.readouterr().out
    with ZipFile(output) as archive:
        assert archive.read(f"Assets/{MAP_PATH.as_posix()}") == valid
    previous_sha = hashlib.sha256(output.read_bytes()).hexdigest()

    (root / MAP_PATH).write_bytes(knav(1, 3, **({"route_names": (0, 0)} | bad_names)))
    with pytest.raises(SystemExit) as exc:
        EXPORTER_MODULE["main"]()
    assert exc.value.code == 1
    assert f"tile.bytes: KNAV {section} #2 name index 1 out of range (name count: 1)" in capsys.readouterr().err
    assert hashlib.sha256(output.read_bytes()).hexdigest() == previous_sha


def test_generator_labels_footprints_by_geometry_and_widths_by_source(assets, tmp_path, monkeypatch):
    spec = importlib.util.spec_from_file_location("build_nav_map", REPO / "tools/ui/build_nav_map.py")
    generator = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(generator)
    monkeypatch.setattr(generator, "REPO", str(tmp_path))
    region = tmp_path / "Data/Regions/tile"
    region.mkdir(parents=True)
    (region / "region.yaml").write_text("origin:\n  x: 0\n  y: 0\n", encoding="utf-8")
    (region / "route_start.json").write_text('{"points_en": [[20, 20]], "maxspeed_kmh": [50]}', encoding="utf-8")
    features = [
        {
            "properties": {"footprint_source": footprint, "height_source": "gugik_lod1_2024"},
            "geometry": {"type": "Polygon", "coordinates": [[[x, 1], [20, 1], [20, 20], [x, 1]]]},
        }
        for x, footprint in [(1, "osm"), (2, "bdot10k")]
    ]
    (region / "buildings.geojson").write_text(json.dumps({"features": features}), encoding="utf-8")
    edges = [
        {
            "id": str(width),
            "geometry": [[0, 0], [20, 20]],
            "attrs": {"highway": {"v": "residential", "src": "osm"}, "width": {"v": width, "src": source}},
        }
        for width, source in [(6, "osm"), (9, "bdot10k")]
    ]
    monkeypatch.setattr(generator, "load_graph", lambda _: {"edges": edges})

    root, _ = assets
    generator.main(["--region", "tile", "--out-dir", str(root / NAV)])
    assert (root / MAP_PATH).read_bytes() == knav(1, 2)
    output = tmp_path / "nav.zip"
    EXPORT(root, output)
    with ZipFile(output) as archive:
        assert archive.read(f"Assets/{MAP_PATH.as_posix()}") == knav(1)


@pytest.mark.parametrize(("path", "contents", "error"), [
    (NAV / "tile_route.bytes", None, "unmatched regions"),
    (MAP_PATH, b"KNAV\x01\x00", "KNAV v1 has no source markers"),
    (MAP_PATH, b"KNAV\x03\x00", "unexpected KNAV header/version"),
    (MAP_PATH, knav(0), "invalid KNAV source 0"),
    (MAP_PATH, knav(1)[:-1], "truncated KNAV"),
    (MAP_PATH, knav(1) + b"0", "KNAV trailing bytes"),
    (GRAPH_PATH, krtg(2) + b"0", "tile_route.bytes: trailing bytes"),
    (NAV / "new.json", b"{}", "unexpected navigation asset"),
    (STREAM / "route_links.json", b"{}", "unexpected JSON schema"),
])
def test_invalid_input_preserves_existing_archive(assets, tmp_path, path, contents, error):
    root, _ = assets
    output = tmp_path / "nav.zip"
    EXPORT(root, output)
    previous = output.read_bytes()
    if contents is None:
        (root / path).unlink()
    else:
        (root / path).write_bytes(contents)

    with pytest.raises(ValueError, match=error):
        EXPORT(root, output)
    assert output.read_bytes() == previous


@pytest.mark.parametrize(("path", "key", "prefix"), [
    (TILE_GRAPH, "tiles", b'"tiles": [], '),
    (TILE_GRAPH, "id", br'"\u0069d": "unknown-tile", '),
    (ROUTE_LINKS, "tile", b'"tile": "unknown-tile", '),
    (Path("_Project/Gameplay/Resources/Nav/nav_trips.json"), "schema", b'"schema": null, '),
    (Path("_Project/Gameplay/Resources/Regions/region_catalog.json"), "schema", b'"schema": null, '),
])
def test_export_rejects_duplicate_json_keys(assets, tmp_path, path, key, prefix):
    root, inputs = assets
    output = tmp_path / "nav.zip"
    EXPORT(root, output)
    previous = output.read_bytes()

    original = inputs[path]
    member = f'"{key}":'.encode()
    ambiguous = original.replace(member, prefix + member, 1)
    assert ambiguous != original
    assert json.loads(ambiguous) == json.loads(original)
    (root / path).write_bytes(ambiguous)

    error = f"{path.name}: invalid JSON: duplicate key {key!r}"
    with pytest.raises(ValueError, match=re.escape(error)):
        EXPORT(root, output)
    assert output.read_bytes() == previous


@pytest.mark.parametrize(("path", "keys", "value"), [
    (TILE_GRAPH, ("tiles",), []),
    (TILE_GRAPH, ("tiles",), {}),
    (TILE_GRAPH, ("tiles", 0, "anchorX"), True),
    (TILE_GRAPH, ("tiles", 0, "neighbors"), {}),
    (TILE_GRAPH, ("portals", 0, "to"), "unknown-region"),
    (TILE_GRAPH, ("corridors", 0, "tiles", 0), "unknown-region"),
    (ROUTE_LINKS, ("links",), {}),
    (ROUTE_LINKS, ("links", 0, "tile"), "unknown-region"),
    (ROUTE_LINKS, ("links", 0, "n"), []),
])
def test_export_rejects_malformed_streaming_data(assets, tmp_path, path, keys, value):
    root, inputs = assets
    document = json.loads(inputs[path])
    record = document
    field = ""
    for key in keys[:-1]:
        record = record[key]
        field += f"[{key}]" if isinstance(key, int) else f".{key}"
    key = keys[-1]
    record[key] = value
    field += f"[{key}]" if isinstance(key, int) else f".{key}"
    (root / path).write_text(json.dumps(document), encoding="utf-8")

    with pytest.raises(ValueError, match=re.escape(f"{path.name}: {field.lstrip('.')}")):
        EXPORT(root, tmp_path / "nav.zip")


@pytest.mark.parametrize(("path", "field"), [(TILE_GRAPH, "tiles"), (ROUTE_LINKS, "links")])
def test_export_rejects_schema_only_streaming_data(assets, tmp_path, path, field):
    root, inputs = assets
    output = tmp_path / "nav.zip"
    EXPORT(root, output)
    previous = output.read_bytes()
    schema = json.loads(inputs[path])["schema"]
    (root / path).write_text(json.dumps({"schema": schema}), encoding="utf-8")

    with pytest.raises(ValueError, match=re.escape(f"{path.name}: {field}")):
        EXPORT(root, output)
    assert output.read_bytes() == previous


def test_export_accepts_empty_streaming_connections(assets, tmp_path):
    root, inputs = assets
    graph = json.loads(inputs[TILE_GRAPH])
    tile = next(tile for tile in graph["tiles"] if tile["id"] == "knyszyn")
    tile["neighbors"] = []
    graph.update(tiles=[tile], portals=[], corridors=[])
    links = json.loads(inputs[ROUTE_LINKS])
    links.update(links=[], corridors=[])
    inputs = {TILE_GRAPH: json.dumps(graph).encode(), ROUTE_LINKS: json.dumps(links).encode()}
    for path, data in inputs.items():
        (root / path).write_bytes(data)
    output = tmp_path / "nav.zip"

    EXPORT(root, output)
    with ZipFile(output) as archive:
        for path, data in inputs.items():
            assert archive.read(f"Assets/{path.as_posix()}") == data


def test_repo_nav_assets_have_complete_knav_krtg_pairs_and_collect():
    repo_assets = REPO / "game/Assets"
    nav_dir = repo_assets / NAV
    knav_regions = {p.stem for p in nav_dir.glob("*.bytes") if not p.stem.endswith("_route")}
    krtg_regions = {p.stem.removesuffix("_route") for p in nav_dir.glob("*_route.bytes")}
    assert knav_regions == krtg_regions, (
        f"unpaired nav assets: only_krtg={sorted(krtg_regions - knav_regions)}, "
        f"only_knav={sorted(knav_regions - krtg_regions)}"
    )
    collected = EXPORTER_MODULE["collect_assets"](repo_assets)
    assert len(collected) == 2 * len(knav_regions) + len(EXPORTER_MODULE["JSON_ASSETS"])
    for path, (data, kind, version) in collected.items():
        if kind == "KNAV":
            assert version == 2, path
            EXPORTER_MODULE["export_knav"](data)

