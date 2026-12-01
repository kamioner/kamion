"""Read-only review reproductions. All scratch files live beside this script."""
import csv
import importlib.util
import json
from pathlib import Path
import struct
import sys
from tempfile import TemporaryDirectory
from unittest.mock import patch

ROOT = Path.cwd()
sys.path[:0] = [str(ROOT), str(ROOT / "tests/gis"), str(ROOT / "tools/worldgen")]
import conftest
from route_corridor import read_glb
from tools.worldgen import wave_preflight as wave


def review(work):
    region = work / "regions"
    current, neighbor = region / "tile", region / "neighbor"
    for folder in (current, neighbor):
        (folder / "generated").mkdir(parents=True)
        for name in ("region.yaml", "roads.graph.json", "route_start.json"):
            (folder / name).write_text("{}")
    nav = work / "nav"
    nav.mkdir()
    for name in ("tile.bytes", "tile_route.bytes"):
        (nav / name).write_bytes(b"nav")
    with (
        patch.multiple(wave, ROOT=work, REGIONS=region, DERIVED=work / "derived", NAV=nav),
        patch.object(wave, "config_files", side_effect=lambda plan: set()),
        patch.object(wave, "anchor_files"),
        patch.object(wave.seam_taper, "neighbours", return_value=[("neighbor", "E")]),
    ):
        for name in ("scripts/export-route.py", "scripts/import-region.ps1"):
            path = work / name
            path.parent.mkdir(exist_ok=True)
            path.touch()
        generated = neighbor / "generated/osm_context.json"
        generated.write_text('{"footways":[]}')
        before = wave.signature(work, "world", ["tile"])
        generated.write_text('{"footways":[{"geometry":[[1,2],[5,2]],"highway":"footway"}]}')
        after = wave.signature(work, "world", ["tile"])
        assert before == after
        print("W1 world stamp after neighbor osm_context change:", before == after)
        before = wave.signature(work, "prepare", ["neighbor"])
        (neighbor / "roads.graph.json").write_text('{"nodes":[{"id":"new"}]}')
        after = wave.signature(work, "prepare", ["neighbor"])
        assert before == after
        print("W2 prepare stamp after anchor graph change:", before == after)

    file = work / "qa.json"
    file.write_text('{"mesh_budget":{"limit":500}}')
    reader = conftest.read_generated_json.__wrapped__()
    assert reader(file)["mesh_budget"]["limit"] == 500
    reader(file)["mesh_budget"]["limit"] = 1
    assert reader(file)["mesh_budget"]["limit"] == 1
    print("G1 JSON disk/cached:", json.loads(file.read_text())["mesh_budget"]["limit"],
          reader(file)["mesh_budget"]["limit"])

    header = b'{"meshes": []}   '
    glb = work / "chunk.glb"
    glb.write_bytes(struct.pack("<4sIIII", b"glTF", 2, 28 + len(header), len(header), 0x4E4F534A)
                    + header + struct.pack("<II", 0, 0x004E4942))
    read_glb(glb)[0]["meshes"].append({"name": "modified"})
    assert read_glb(glb)[0]["meshes"] == [{"name": "modified"}]
    print("G1 GLB header on next read:", read_glb(glb)[0]["meshes"])

    spec = importlib.util.spec_from_file_location("catalog", ROOT / "scripts/export-region-catalog.py")
    catalog = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(catalog)
    scenes = work / "scenes"
    with catalog.MENU_TEXT.open(encoding="utf-8") as file:
        ids = [row["id"] for row in csv.DictReader(file) if row["stage"] == "2"]
    for rid in ids:
        folder = scenes / rid
        folder.mkdir(parents=True)
        for suffix in ("", "_Tile"):
            (folder / f"World_{rid}{suffix}.unity").touch()
    doc = {"regions": []}
    with patch.object(catalog, "SCENES", scenes):
        catalog.register_stage(doc, 2)
    assert len(doc["regions"]) == len(ids)
    assert not list(scenes.rglob("*High*.unity"))
    print("UI1 registered stage-2 entries with empty Low scenes and zero High scenes:", len(doc["regions"]))


if __name__ == "__main__":
    with TemporaryDirectory(dir=Path(__file__).resolve().parent) as tmp:
        review(Path(tmp))
