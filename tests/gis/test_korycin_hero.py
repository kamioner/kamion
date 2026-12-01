"""Korycin uses the authored landmark and fieldstone wall on both render LODs."""
import json

import pytest

from conftest import require_lfs
from roads import pipeline
from roads.meshing import MeshBuf
from streetscape import hero_building as HB


def test_korycin_landmarks_and_fieldstone_wall(monkeypatch):
    region = "dk8-korycin-17"
    assets = ("korycin_church", "korycin_belfry")
    for asset in assets:
        require_lfs(HB.asset_paths(asset)[1])
    directory = HB.asset_paths(assets[0])[0]
    footprints = json.loads((directory / "bdot-shells.geojson").read_text(encoding="utf-8"))
    origin = pipeline.load_region(region)["origin"]
    monkeypatch.setattr(HB, "write_spec", lambda *_: pytest.fail("expected prebuilt Korycin assets"))
    report, instances, buf = {}, [], MeshBuf()
    heroes = HB.plan(region, pipeline.load_overrides(region), footprints, (origin["x"], origin["y"]),
                     lambda e, n: 150 + 0.001 * e, report)
    HB.apply(buf, heroes, instances, report)

    assert not report["hero_buildings"]["stale"]
    assert [row["p"] for row in instances] == [f"landmark_{asset}" for asset in assets]
    church = report["hero_buildings"]["applied"][0]
    assert church["site_fence_tris"]["lod0"] > church["site_fence_tris"]["lod1"] > 0
    assert church["fence_collision_boxes"] > 0
    for layer in ("buildings", "buildings_low"):
        assert {part.mat for part in buf.parts if part.layer == layer and part.src == "hero:korycin-church-s25:fence"} == {
            "fieldstone_plinth", "plinth_grey",
        }
