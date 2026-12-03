"""Hero viaduct at Rondo Bieżeństwa (override kind: hero_bridge, ADR 0067).

Checks the versioned outputs of the last generator run (spec, asset meta, QA, manifest), like the other world tests:
the override survives a regeneration only when the asset was built from exactly the current spec.
"""
import hashlib
import json
import struct
import math
from pathlib import Path

import pytest

from conftest import require_lfs

REPO = Path(__file__).resolve().parents[2]
REGION = "bialystok-industrial-c"
GEN = REPO / "Data" / "Regions" / REGION / "generated"
ASSET = "viaduct_biezenstwa"
ADIR = REPO / "art-source" / "world" / "landmarks" / ASSET
OID = "andersa-viaduct-biezenstwa-hero"


def _json(p):
    return json.loads(Path(p).read_text(encoding="utf-8"))


def _sha(obj):
    return hashlib.sha256(json.dumps(obj, sort_keys=True, separators=(",", ":")).encode("utf-8")).hexdigest()


@pytest.fixture(scope="module")
def spec():
    return _json(GEN / "landmarks" / f"{ASSET}.spec.json")


@pytest.fixture(scope="module")
def meta():
    require_lfs(ADIR / f"{ASSET}.glb")
    return _json(ADIR / f"{ASSET}_meta.json")


@pytest.fixture(scope="module")
def qa(read_generated_json):
    return read_generated_json(GEN / "streetscape_qa.json")


def test_asset_matches_spec(spec, meta, qa):
    assert meta["spec_sha256"] == _sha(spec), "asset is stale: rerun tools/blender/world/landmarks/make_viaduct.py"
    glb = (ADIR / f"{ASSET}.glb").read_bytes()
    assert meta["glb_sha256"] == hashlib.sha256(glb).hexdigest()
    applied = next(item for item in qa["hero_bridges"]["applied"] if item["id"] == OID)
    for key in ("spec_sha256", "glb_sha256"):
        assert applied[key] == meta[key], key


def test_spec_and_meta_use_lf():
    for path in (GEN / "landmarks" / f"{ASSET}.spec.json", ADIR / f"{ASSET}_meta.json"):
        payload = path.read_bytes()
        assert b"\r" not in payload and payload.endswith(b"\n"), path


def test_override_applied_not_stale(qa, read_generated_json):
    hb = qa["hero_bridges"]
    assert [a["id"] for a in hb["applied"]] == [OID], hb
    assert hb["stale"] == []
    man = read_generated_json(GEN / "world_manifest.json")
    assert OID in [o["id"] for o in man["overrides_applied"]]
    assert OID not in man["overrides_stale"]
    a = hb["applied"][0]
    assert a["generic_tris_removed"]["parapet"] > 10000 and a["generic_tris_removed"]["soffit"] > 0
    assert a["collision_boxes"] >= 2 * a["pier_lines"] * 2


def test_spec_follows_the_generated_road(spec):
    from roads import standards as S
    assert spec["osm_ways"] == ["175157461", "177895177"]
    assert len(spec["decks"]) == 2
    for dk in spec["decks"]:
        so = dk["s_open"]
        assert 150.0 < so[1] - so[0] < 260.0, so                      # part on piers (WORLD_GENERATION.md, mosty)
        ss = [s["s"] for s in dk["stations"]]
        assert ss == sorted(ss) and max(b - a for a, b in zip(ss, ss[1:])) <= spec["params"]["station_step_m"] * 1.25  # chain vertices are kept, measured max 4.565 m
        for s in dk["stations"][1:-1]:                                 # chain end stations taper to the road (9.95 m)
            w = ((s["l"][0] - s["r"][0]) ** 2 + (s["l"][1] - s["r"][1]) ** 2) ** 0.5
            # D94 widens the carriageway; bridge-kerb-cli adds the explicit
            # asphalt safety buffer. Verify the cap against the saved road
            # edges rather than the pre-D94 fixed total width.
            carriageway = math.dist(s['lg'][:2], s['rg'][:2])
            extensions = [math.dist(s[k][:2], s[k + 'g'][:2]) for k in ('l', 'r')]
            cap_limit = S.BRIDGE_CLEAR_M + S.KERB_TOP_W + 1.0  # authored ADR 0117 cap_w
            assert all(0.0 <= v <= cap_limit + 0.002 for v in extensions), s
            assert w == pytest.approx(carriageway + sum(extensions), abs=0.003), s
            assert carriageway >= 8.0 - 0.002 and w > carriageway, s
            if s["open"] and so[0] + 45 < s["s"] < so[1] - 45:
                # middle of the open range (ring + island); the ends run down to the abutments. Measured 3.27-4.99 m:
                # 4.5 m + margin over the ring carriageways, less over the island mound of the generated terrain.
                low = min(s["l"][2], s["r"][2]) - spec["params"]["girder_depth_m"]
                assert low - max(s["zc"], s["zl"], s["zr"]) > 3.0, s
        assert 5 <= len(dk["piers"]) <= 9
        gaps = [b["s"] - a["s"] for a, b in zip(dk["piers"], dk["piers"][1:])]
        assert all(8.0 <= g <= 46.0 for g in gaps), gaps
        for p in dk["piers"]:
            assert all(p["top"] - c[2] > 2.0 for c in p["cols"])


def test_asset_lods_and_budget(meta, qa):
    t0, t1, t2 = meta["tris_total"]
    assert t0 > t1 > t2 > 0
    assert t1 <= 0.6 * t0 and t2 <= 0.25 * t0
    assert meta["materials"] == ["viaduct_concrete", "viaduct_steel"]
    removed = sum(qa["hero_bridges"]["applied"][0]["generic_tris_removed"].values())
    assert t0 <= removed + 2400, (t0, removed)          # never more triangles than the dressing it replaces (+ headroom)
    fr = {f["camera"]: f for f in qa["mesh_budget"]["frame_estimate"]}
    assert fr["stretch_04"]["tris_high"] <= 2_000_000, fr["stretch_04"]
    for s in meta["segments"]:
        assert s["name"].startswith("landmark_viaduct_biezenstwa_") and len(s["tris"]) == 3


def test_glb_nodes(meta):
    data = (ADIR / f"{ASSET}.glb").read_bytes()
    magic, _, _ = struct.unpack_from("<III", data, 0)
    assert magic == 0x46546C67
    n, _ = struct.unpack_from("<II", data, 12)
    doc = json.loads(data[20:20 + n])
    names = {nd["name"] for nd in doc["nodes"]}
    for s in meta["segments"]:
        assert {s["name"], s["name"] + ".lod1", s["name"] + ".lod2"} <= names
    assert f"{ASSET}.collision" in names
    assert not any(nm.endswith(".col") for nm in names)      # InstanceImporter would box it across the road
    assert {m["name"] for m in doc["materials"]} == {"viaduct_concrete", "viaduct_steel"}
    assert not doc.get("images")                             # material names only: textures come from the sets


def test_instances_emitted(meta):
    world = REPO / "Data" / "raw" / "derived" / REGION / "world"
    if not world.exists():
        pytest.skip("world chunks not generated here")
    found = {}
    for f in world.glob("instances_*.json"):
        for it in _json(f)["instances"]:
            if it["p"].startswith("landmark_viaduct_biezenstwa_"):
                found[it["p"]] = it
    assert set(found) == {s["name"] for s in meta["segments"]}
    for s in meta["segments"]:
        it = found[s["name"]]
        assert [it["e"], it["n"], it["z"]] == pytest.approx(s["anchor"], abs=2e-3) and it["yaw"] == 0.0


def test_materials_and_island(qa):
    man = _json(GEN / "world_manifest.json")
    m = man["materials"]
    assert m["viaduct_concrete"]["texture_set"] == "viaduct_concrete"
    assert m["viaduct_steel"]["texture"] == "viaduct_steel" and m["viaduct_steel"]["alpha_cutoff"] == 0.5
    sets = _json(REPO / "art-source" / "world" / "materials" / "materials_spec.json")["sets"]
    vc = sets["viaduct_concrete"]
    assert vc["uv"].startswith("mesh_uv0_metres") and vc["kind"] == "tiling_set"
    assert m["viaduct_concrete"]["color"] == pytest.approx(vc["albedo"]["mean_rgb_linear"], abs=2e-3)   # tint 1
    lum = sum(a * b for a, b in zip(vc["concrete_mean_rgb_linear"], (0.2126, 0.7152, 0.0722)))
    assert 0.30 <= lum <= 0.42, lum
    isl = [i for i in qa["plantings"]["islands"] if i["id"].endswith("island1") and i["fill"] == "gravel"]
    assert isl, qa["plantings"]["islands"]


def test_biezenstwa_gravel_rim_does_not_tint_the_centre():
    import numpy as np
    from shapely.geometry import box

    from roads.pipeline import load_overrides
    from streetscape.plantings import gravel_colors

    overrides = load_overrides(REGION)
    plantings = next(o for o in overrides if o["id"] == "biezenstwa-plantings")
    island = next(i for i in plantings["islands"] if i["name"] == "ring-centre")
    rim = island["gravel_rim_grime"]
    points = np.column_stack(([0.0, rim["reach_m"] / 2, 8.0], np.full(3, 5.0)))
    boundary = box(0.0, 0.0, 20.0, 10.0).boundary

    colors = gravel_colors(points, boundary, [10.0, 5.0], rim)
    assert 0.0 < colors[1, 0] < colors[0, 0] <= rim["strength"]
    assert not colors[2].any()
    assert not colors[:, 1:].any()
    assert not gravel_colors(points, boundary, [10.0, 5.0], None).any()


def test_osowiec_rail_pair_uses_surveyed_axes_and_has_a_bounded_silhouette():
    from types import SimpleNamespace

    import numpy as np

    from roads import meshing, pipeline
    from streetscape import rail_bridge_silhouette

    region = "dk65-grajewo-09"
    origin = pipeline.load_region(region)["origin"]
    overrides = pipeline.load_overrides(region)
    world = SimpleNamespace(origin=np.array([origin["x"], origin["y"]]),
                            buf=meshing.MeshBuf(), net=SimpleNamespace(overrides_applied=[]))
    row, = rail_bridge_silhouette.apply(world, overrides, lambda e, n: 106.65)
    spans = row["spans"]
    assert [s["osm_way"] for s in spans] == ["w1039136843", "w1039136842"]
    assert [s["length_m"] for s in spans] == pytest.approx([64.32, 63.62], abs=0.02)
    assert 0 < sum(s["tris"]["buildings"] for s in spans) <= 13000
    assert 0 < sum(s["tris"]["buildings_low"] for s in spans) <= 800
    track_parts = [p for p in world.buf.parts if p.src.endswith(":track")]
    assert {p.src for p in track_parts} == {"rail_bridge:osowiec-biebrza-rail:w1039136843:track"}
    assert {p.layer for p in track_parts} == {"buildings"}
    assert {"bed_stones", "truss_concrete", "steel_painted_grey"} == {p.mat for p in track_parts}
    assert 0 < sum(len(p.T) for p in track_parts) <= 500
    for way, steel in zip(("w1039136843", "w1039136842"), ("truss_steel", "bridge_steel_oxide")):
        parts = [p for p in world.buf.parts if p.src.endswith(way) and p.mat == steel]
        assert {p.layer for p in parts} == {"buildings", "buildings_low"}
        points = np.concatenate([p.V for p in parts])
        assert np.isfinite(points).all()
        assert points[:, 2].max() > 119
    assert world.net.overrides_applied == [{"id": row["id"], "targets": ["w1039136843", "w1039136842"]}]

def test_suprasl_tied_arch_matches_osm_deck_and_keeps_clearance():
    from types import SimpleNamespace

    import numpy as np
    from roads import meshing, network, pipeline
    from streetscape import truss_bridge

    region = "dw676-suprasl-08"
    survey = _json(REPO / "art-source/world/landmarks/suprasl_church/survey.json")
    way = survey["osm_ways"]["61216958"]
    xy = way["en"]
    graph = {
        "nodes": [{"id": k, "x": p[0], "y": p[1]} for k, p in zip(("S", "N"), (xy[0], xy[-1]))],
        "edges": [{"id": "w61216958:S-N", "from": "S", "to": "N", "geometry": xy,
                   "attrs": {k: {"v": v, "src": "osm"} for k, v in (way["tags"] | {"oneway": "no"}).items()},
                   "osm_way": 61216958}],
    }
    origin = pipeline.load_region(region)["origin"]
    overrides = pipeline.load_overrides(region)
    net = network.load(graph, (origin["x"], origin["y"]), overrides)
    network.assign_sides(net, [], built_up=True)
    chain, = net.chains
    chain.z = np.linspace(125., 126., len(chain.line.s))
    chain.e = np.full_like(chain.z, np.nan)
    world = SimpleNamespace(buf=meshing.MeshBuf(), net=net, bridges=[], stats={})
    meshing.build_ribbon(world.buf, net, chain)
    route = [part for part in world.buf.parts if part.layer in ("road", "collision")]
    result = truss_bridge.apply(world, overrides, lambda e, n: 122.)
    row, = result["truss_bridges"]
    assert row["status"] == "applied"
    assert row["run_m"] == pytest.approx(72.75, abs=.05)
    assert row["generic_parapet_tris_removed"] > 0
    assert [p["kind"] for p in row["piers"]] == ["abutment", "abutment"]
    span, = row["spans"]
    assert span["arch_m"] == pytest.approx(55., abs=.05)
    assert (span["hanger_pairs"], span["x_bays"]) == (8, 7)
    assert span["clearance_lower_bound_m"] >= 4.65
    assert 0 < row["tris"]["buildings"] <= 12000
    assert 0 < row["tris"]["buildings_low"] <= 3200
    assert all(any(part is current for current in world.buf.parts) for part in route)
    assert {"id": row["id"], "targets": ["w61216958"]} in net.overrides_applied
    generated = [p for p in world.buf.parts if p.src.startswith("truss:suprasl")]
    assert generated and all(np.isfinite(p.V).all() for p in generated)
    options = next(o["tied_arch"] for o in overrides if "tied_arch" in o)
    assert len(span["east_rail_ends"]) == 2
    axis = np.asarray(xy[-1]) - xy[0]
    axis /= np.linalg.norm(axis)
    for inward, rail, pier in zip((axis, -axis), span["east_rail_ends"], row["piers"]):
        start, tip = np.asarray(rail["full_height_en_z"]), np.asarray(rail["tip_en_z"])
        assert (start - tip)[:2] @ inward == pytest.approx(options["rail_return_m"], abs=.005)
        assert start[2] - tip[2] > 1.15
        assert -.30 < rail["tip_z_above_cap_m"] < 0
        section = pier["bank_apron"]
        crest, toe = np.asarray(section["crest_en_z"]), np.asarray(section["toe_en_z"])
        assert (toe - crest)[:2] @ inward == pytest.approx(options["bank_apron"]["run_m"], abs=.005)
        assert crest[2] > toe[2]
        assert toe[2] == pytest.approx(122. - .10)
    slopes = [p for p in generated if p.mat == "bridge_concrete_revetment"]
    assert {p.layer: len(p.T) for p in slopes} == {"buildings": 40, "buildings_low": 24}
    for part in slopes:
        tris = part.V[part.T]
        normals = np.cross(tris[:, 1] - tris[:, 0], tris[:, 2] - tris[:, 0])
        assert np.all(normals[:, 2] > 0)  # all panels face up and have a nonzero footprint
    # Tie colliders rise .85 m above the cap, itself slightly above the lane.
    # The overhead bracing must never contribute any collision geometry.
    collision_top = max(p.V[:, 2].max() for p in generated if p.layer == "collision")
    assert collision_top <= chain.z.max() + 1.10


@pytest.mark.parametrize("owners", [("hero", "truss"), ("hero", "beam"), ("truss", "beam"), ("hero", "hero")])
def test_competing_bridge_replacements_fail_before_emission(owners):
    from types import SimpleNamespace
    from roads.build_world import validate_bridge_owners

    heroes, trusses, beams = [], {}, {}
    for i, kind in enumerate(owners):
        entry = {"id": f"override-{i}"}
        if kind == "hero":
            heroes.append({"override": entry, "chains": [SimpleNamespace(id="chain-a")]})
        elif kind == "truss":
            trusses["chain-a"] = entry
        else:
            beams["chain-a"] = (entry, (10., 50.))
    with pytest.raises(ValueError, match=r"chain-a.*override-[01].*override-[01]"):
        validate_bridge_owners(heroes, trusses, beams)
