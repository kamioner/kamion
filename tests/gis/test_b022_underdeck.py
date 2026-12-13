"""B-022 / ADR 0172: validate both exported Putry decks, including stale exports."""
import json
from pathlib import Path
from types import SimpleNamespace

from roads.meshing import MeshBuf
from streetscape import hero_bridge


REGION = Path(__file__).resolve().parents[2] / "Data/Regions/bialystok-industrial-c"


def read_region(name):
    return json.loads((REGION / name).read_text(encoding="utf-8"))


def test_putry_export_matches_local_material_on_both_decks():
    cfg = read_region("viaduct_underdeck.json")
    reports = read_region("generated/streetscape_qa.json")["hero_bridges"]["underdeck"]
    specs = read_region("generated/landmarks/viaduct_putry_underdeck.spec.json")
    material = cfg["soffit_material"]
    assert material == "bridge_soffit_putry"
    assert len(specs) == len(reports) == 2
    assert {r["chain"].split(":")[1] for r in reports} == {
        f"w{way}" for way in cfg["pier_lines_en"]
    }
    world = SimpleNamespace(buf=MeshBuf(), stats={"hero_bridges": {}})
    for report, spec in zip(reports, specs, strict=True):
        assert report["id"] == cfg["id"]
        assert report["soffit_material"] == material
        assert report["new_materials"] == [material]
        assert report["deck_before_sha256"] == report["deck_after_sha256"]
        start = len(world.buf.parts)
        chain = SimpleNamespace(id=report["chain"])
        hero_bridge._apply_underdeck(world, dict(spec=spec, chains=[chain], override=cfg))
        parts = world.buf.parts[start:]
        assert all(p.mat != "bridge_soffit" for p in parts)
        for suffix, expected in ((":girder", material), (":drip", material),
                                 (":column", "pier_yellow"), (":head", "pier_yellow")):
            assert {p.mat for p in parts if p.layer == "bridge" and p.src.endswith(suffix)} == {expected}
