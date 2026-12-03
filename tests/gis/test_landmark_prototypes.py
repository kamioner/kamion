"""Check the landmark import contract without Unity or generated tiles."""
import hashlib
import json
from collections import Counter
from types import SimpleNamespace

import pytest

from conftest import REPO, require_lfs
from roads.build_world import HERO_LOD_POLICY, instance_ends, landmark_prototypes
from route_corridor import read_glb
from streetscape import hero_bridge, hero_building, hero_depot


LIBRARY = REPO / "art-source/world/landmarks"
# The foliage report describes textures. The monument is baked into world chunks from NPZ.
NON_PROTOTYPE_METADATA = {
    "fire_station_jrg2/conifer_foliage_meta.json",
    "tykocin_czarniecki/tykocin_czarniecki_meta.json",
}
METADATA = sorted(
    path for path in LIBRARY.glob("*/*_meta.json")
    if path.relative_to(LIBRARY).as_posix() not in NON_PROTOTYPE_METADATA
)


def applied_requirements(asset, meta):
    """Run the same report producers as build_world, with no placement geometry."""
    spec = {
        "asset": asset, "anchor": [0, 0, 0], "dims": {}, "ground": {"fence": []},
        "buildings": [], "confidence": {}, "params": {}, "decks": [],
        "osm_ways": [], "pier_lines": [], "pier_lines_skipped": [],
    }
    hero = {
        "override": {"id": asset, "asset": asset}, "spec": spec,
        "sha": meta.get("spec_sha256", ""), "meta": meta, "docks": [], "chains": [],
    }
    report = {}
    world = SimpleNamespace(stats=report, net=SimpleNamespace(overrides_applied=[]))
    if "prototype" in meta:
        hero_building.apply(None, [hero], [], report)
    elif meta["segments"][0]["name"].startswith("landmark_depot"):
        hero_depot.apply(world, {asset: hero}, SimpleNamespace(items=[]))
    else:
        hero_bridge.apply(world, [hero], [])
    return landmark_prototypes(*(
        report.get(family, {}).get("applied", [])
        for family in ("hero_buildings", "hero_depots", "hero_bridges")
    ))


@pytest.fixture(params=METADATA, ids=lambda path: path.parent.name)
def landmark(request):
    meta = json.loads(request.param.read_text(encoding="utf-8"))
    asset = request.param.parent.name
    counts = (
        {meta["prototype"]: meta["tris"]} if "prototype" in meta else
        {segment["name"]: segment["tris"] for segment in meta["segments"]}
    )
    return asset, meta, counts


def test_all_landmark_glbs_have_metadata():
    assert {path.parent / f"{path.parent.name}.glb" for path in METADATA} == set(LIBRARY.glob("*/*.glb"))


def test_landmark_manifest_and_policy(landmark):
    asset, meta, counts = landmark
    requirements = applied_requirements(asset, meta)
    assert requirements.keys() == counts.keys()
    if "segments" in meta:
        assert len(counts) == len(meta["segments"])
        assert [sum(tris[lod] for tris in counts.values()) for lod in range(3)] == meta["tris_total"]

    for name, tris in counts.items():
        requirement = requirements[name]
        lod_count = requirement["lod_count"]
        assert 1 <= lod_count <= 3
        assert all(type(count) is int and count > 0 for count in tris)
        assert lod_count == len(tris) == meta.get("lod_nodes", lod_count)
        assert requirement["file"] == f"{asset}/{asset}.glb"
        assert requirement["sha256"] == meta["glb_sha256"]

        ends, fixed_cull = instance_ends(name, lod_count)
        assert not fixed_cull
        assert len(ends) == lod_count
        assert all(a < b for a, b in zip([0, *ends], ends))
        # Legacy manifests use the raw policy length as their import requirement.
        policy = next((p for prefix, p in HERO_LOD_POLICY.items() if name.startswith(prefix)), None)
        if policy is not None:
            assert ends == policy["ends_m"]
            assert 0 <= policy["shadow_mask"] < (1 << lod_count)
        if "lod_ends_m" in meta:
            assert ends == meta["lod_ends_m"]


def test_landmark_glb_matches_metadata(landmark):
    asset, meta, counts = landmark
    path = LIBRARY / asset / f"{asset}.glb"
    require_lfs(path)
    doc, payload, _ = read_glb(path)
    assert hashlib.sha256(payload).hexdigest() == meta["glb_sha256"]

    nodes = [
        node for node in doc["nodes"]
        if "mesh" in node and node["name"].startswith("landmark_")
    ]
    expected = {
        name if lod == 0 else f"{name}.lod{lod}": count
        for name, tris in counts.items() for lod, count in enumerate(tris)
    }
    assert Counter(node["name"] for node in nodes) == Counter(expected.keys())
    for node in nodes:
        primitives = doc["meshes"][node["mesh"]]["primitives"]
        index_counts = [doc["accessors"][p["indices"]]["count"] for p in primitives]
        assert all(p.get("mode", 4) == 4 for p in primitives)
        assert index_counts and all(count >= 3 and count % 3 == 0 for count in index_counts)
        assert sum(index_counts) // 3 == expected[node["name"]], node["name"]
