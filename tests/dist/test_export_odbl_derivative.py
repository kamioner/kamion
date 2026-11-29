import hashlib
import json
import os
import runpy
from pathlib import Path
from zipfile import ZipFile

import pytest

REPO = Path(__file__).resolve().parents[2]
EXPORTER = REPO / "scripts/export-odbl-derivative.py"
EXPORT = runpy.run_path(str(EXPORTER))["export"]
NAV = Path("_Project/UI/Resources/CabDisplay/Nav")
STREAM = Path("_Project/World/Runtime/Streaming/Resources/WorldStreaming")


@pytest.fixture
def assets(tmp_path):
    root = tmp_path / "Assets"
    inputs = {
        NAV / "tile.bytes": b"KNAV\x01\x00test-map",
        NAV / "tile_route.bytes": b"KRTG\x02\x00test-graph",
    }
    for path, schema in {
        Path("_Project/Gameplay/Resources/Regions/region_catalog.json"): "region-catalog",
        STREAM / "route_links.json": "route-links",
        STREAM / "tile_graph.json": "tile-graph",
        Path("_Project/Gameplay/Resources/Nav/nav_trips.json"): "nav-trips",
    }.items():
        inputs[path] = json.dumps({"schema": f"truck-sim-pl/{schema}/1"}).encode("utf-8")
    for path, data in inputs.items():
        source = root / path
        source.parent.mkdir(parents=True, exist_ok=True)
        source.write_bytes(data)
    (root / NAV / "tile.bytes.meta").write_text("Unity metadata", encoding="utf-8")
    (root / "unrelated.txt").write_text("Unrelated asset", encoding="utf-8")
    return root, inputs


def test_export_is_deterministic_and_copies_only_navigation_data(assets, tmp_path):
    root, inputs = assets
    first, second = tmp_path / "a.zip", tmp_path / "b.zip"
    assert EXPORT(root, first) == len(inputs)
    os.utime(root / NAV / "tile.bytes", (1_720_000_000, 1_720_000_000))
    EXPORT(root, second)
    assert first.read_bytes() == second.read_bytes()

    expected = {f"Assets/{path.as_posix()}": data for path, data in inputs.items()}
    with ZipFile(first) as archive:
        names = archive.namelist()
        assert names == sorted(set(expected) | {"FORMAT.txt", "README.txt", "ODbL-1.0.txt", "manifest.json"})
        assert archive.testzip() is None
        assert "© OpenStreetMap contributors" in archive.read("README.txt").decode("utf-8")
        license_text = archive.read("ODbL-1.0.txt").decode("utf-8")
        assert license_text == (REPO / "scripts/licenses/ODbL-1.0.txt").read_text(encoding="utf-8")
        assert "4.6 Access to Derivative Databases" in license_text
        manifest = json.loads(archive.read("manifest.json"))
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
            assert row["version"] == (2 if kind == "KRTG" else 1)


@pytest.mark.parametrize(("path", "contents", "error"), [
    (NAV / "tile_route.bytes", None, "unmatched regions"),
    (NAV / "tile.bytes", b"KNAV\x02\x00", "unexpected KNAV header/version"),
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
