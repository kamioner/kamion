"""The Supraśl hero assets replace surveyed footprints as a single gated set of LODs."""
import hashlib
import json
from pathlib import Path
import struct

import numpy as np

from conftest import require_lfs
from roads import pipeline
from roads.build_world import instance_ends
from streetscape import hero_building as HB

REGION = "dw676-suprasl-08"
DIR = Path(__file__).resolve().parents[2] / "art-source/world/landmarks/suprasl_church"


def test_suprasl_prototypes_replace_bdot_footprints_and_respect_budget():
    survey = json.loads((DIR / "survey.json").read_text(encoding="utf-8"))
    overrides = pipeline.load_overrides(REGION)
    origin = pipeline.load_region(REGION)["origin"]
    for row in overrides:
        if row.get("kind") == HB.KIND:
            require_lfs(HB.asset_paths(row["asset"])[1])
    qa, instances = {}, []
    heroes = HB.plan(REGION, overrides, survey["buildings"], (origin["x"], origin["y"]),
                     lambda e, n: 133.2, qa)
    assert len(heroes) == 7
    assert not qa["hero_buildings"]["stale"]

    from roads.meshing import MeshBuf
    buf = MeshBuf()
    budget = HB.apply(buf, heroes, instances, qa)
    assert len(instances) == len(budget) == 7
    counts = [0, 0, 0]
    for hero in heroes:
        asset = hero["override"]["asset"]
        meta = hero["meta"]
        lods = meta["tris"]
        assert lods[0] > lods[1] > lods[2] > 0
        assert instance_ends(meta["prototype"], 3)[0] == [95., 310., 20000.]
        _, glb, _ = HB.asset_paths(asset)
        payload = glb.read_bytes()
        assert hashlib.sha256(payload).hexdigest() == meta["glb_sha256"]
        size, _ = struct.unpack_from("<II", payload, 12)
        doc = json.loads(payload[20:20 + size])
        assert {n["name"] for n in doc["nodes"]} == {meta["prototype"] + suffix for suffix in ("", ".lod1", ".lod2")}
        assert not doc.get("images")
        for i, count in enumerate(lods):
            counts[i] += count
    for i, layer in enumerate(("buildings", "buildings_low")):
        counts[i] += sum(len(p.T) for p in buf.parts if p.layer == layer)
    assert all(n <= cap for n, cap in zip(counts, (14500, 3600, 450)))
    assert sum(row["fence_collision_boxes"] for row in qa["hero_buildings"]["applied"]) > 0

    gate, = (h for h in heroes if h["spec"]["asset"] == "suprasl_gate")
    assert HB.passage_targets(heroes) == set(gate["spec"]["buildings"])
    passage = gate["spec"]["dims"]["collision_passage"]
    centre = np.asarray(gate["spec"]["anchor"][:2]) + passage["centre_en_m"]
    lateral = np.array([-passage["axis_en"][1], passage["axis_en"][0]])
    boxes = [p for p in buf.parts if p.layer == "collision" and p.src.endswith(":passage")]
    assert len(boxes) == 4
    floor = gate["spec"]["anchor"][2]
    for box in boxes:
        width = (box.V[:, :2]-centre) @ lateral
        assert width.min() >= 1.64 or width.max() <= -1.64 or box.V[:, 2].min() >= floor + 4.44
