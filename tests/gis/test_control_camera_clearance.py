import numpy as np

from roads.control_camera_clearance import Clearance, Mesh, adjust, camera_chunk, edge_views, place


BOUNDS = [[0, 0], [100, 100]]


def scene(primitives=(), instances=(), terrain=None):
    chunk = camera_chunk(primitives, instances)
    if terrain is None:
        terrain = np.zeros((101, 101))
    return Clearance(BOUNDS, terrain, lambda i, j: chunk)


def camera(pos, target):
    return {"id": "route_s0010", "type": "persp", "note": "driver eye", "pos": pos, "look_at": target}


def test_two_sided_mesh_ray_even_for_thin_vertical_barrier():
    wall = np.array([[[10, 4, 0], [10, 4, 6], [10, 16, 0]]])
    start, end = np.array([8, 5, 2]), np.array([12, 5, 2])
    assert Mesh(wall).hit(start, end)
    assert Mesh(wall).hit(end, start)
    assert not Mesh(wall).hit(start + [0, 0, 10], end + [0, 0, 10])


def test_blocked_route_is_moved_and_clear_route_is_identical():
    wall = np.array([[10, 4, 0], [10, 4, 6], [10, 16, 0]])
    clearance = scene([("furniture", wall, [[0, 1, 2]])])
    blocked = camera([9.8, 5, 2.5], [35, 5, 2.5])
    assert clearance.blocked(blocked["pos"], blocked["look_at"]) == "mesh"
    fixed = adjust(blocked, clearance)
    assert fixed["id"] == blocked["id"]
    assert fixed["clearance"]["adjusted_from"] == "mesh"
    assert not clearance.blocked(fixed["pos"], fixed["look_at"])
    clean = camera([15, 5, 2.5], [35, 5, 2.5])
    assert adjust(clean, clearance) is clean


def test_blocks_building_interior_canopy_and_terrain():
    roof = np.array([[10, 10, 5], [16, 10, 5], [10, 16, 5]])
    clearance = scene([("buildings", roof, [[0, 1, 2]])],
                      [{"p": "tree_linden", "v": 0, "e": 25, "n": 20, "z": 0, "h": 12}])
    assert clearance.blocked([11, 11, 2], [25, 11, 2]) == "building"
    assert clearance.blocked([25, 20, 6], [50, 20, 6]) == "canopy"
    assert clearance.blocked([16, 20, 0.1], [50, 20, 0.1]) == "terrain"
    assert clearance.blocked([25, 20, 20], [50, 20, 20]) is None


def test_terrain_blocks_sightline_between_clear_endpoints():
    terrain = np.zeros((101, 101))
    terrain[:, 22] = 5
    clearance = scene(terrain=terrain)
    assert clearance.blocked([15, 30, 2], [30, 30, 2]) == "terrain"


def test_high_only_garden_canopy_width_is_included():
    tree = {"p": "tree_linden", "e": 25, "n": 20, "z": 0, "h": 12, "garden_canopy_width": 1.5}
    pos, target = [32, 20, 7], [50, 20, 7]
    assert scene(instances=[tree]).blocked(pos, target) is None
    assert scene(instances=[dict(tree, tier="high")]).blocked(pos, target) == "canopy"


def test_edge_prefers_real_crossing_and_slides_away_from_tree():
    graph = {"edges": [{"id": "road", "attrs": {"highway": {"v": "secondary"}}, "geometry": [[0, 20], [80, 20]]}]}
    clearance = scene(instances=[{"p": "tree_linden", "e": 38, "n": 20, "z": 0, "h": 12}])
    views = {c["id"]: c for c in edge_views(graph, [0, 0], clearance)}
    assert set(views) == {"edge-west", "edge-east", "edge-north", "edge-south"}
    assert views["edge-west"]["pos"] == [24, 20, 2.5]
    assert views["edge-west"]["look_at"] == [1, 20, 2.5]
    assert all(not clearance.blocked(c["pos"], c["look_at"], 100) for c in views.values())


def test_explicit_cameras_preserved_and_no_duplicate_edge():
    authored = dict(camera([10, 10, -5], [30, 10, 2.5]), note="place camera: reference")
    edge = dict(authored, id="edge_west")
    result = place([authored, edge], {"edges": []}, [0, 0], scene())
    assert result[:2] == [authored, edge]
    assert len(result) == 5


def test_unresolved_clearance_is_reported():
    roof = np.array([[0, 0, 50], [100, 0, 50], [0, 100, 50]])
    clearance = scene([("buildings", roof, [[0, 1, 2]])])
    original = camera([30, 10, 2], [80, 10, 2])
    result = adjust(original, clearance)
    assert result["clearance"]["unresolved"] == "building"
    assert result["pos"] == original["pos"]


def test_authored_deck_eye_and_underpass():
    import pytest
    from roads.control_camera_clearance import place_camera
    from roads.profile import Heightfield

    hf = Heightfield(np.zeros((3, 3)), [0, 0, 2, 2], [0, 0])
    entry = dict(id="deck", pos_en=[0.5, 0.5], heading_deg=0, note="", eye_m=1.6)
    deck = np.array([[0, 0, 4], [2, 0, 6], [0, 2, 8]])
    meshes = [(deck - [0, 0, dz], np.array([[0, 1, 2]])) for dz in (0, 4)]
    assert place_camera(entry, hf, meshes)["pos"][2] == 1.6
    entry["surface"] = "top_road"
    camera = place_camera(entry, hf, meshes)
    assert camera["pos"] == [0.5, 0.5, 7.1]
    assert camera["look_at"] == [0.5, 100.5, 7.1]
    with pytest.raises(ValueError, match="No road"):
        place_camera(entry, hf, [])


def test_siemiatycze_place_coordinates_are_local():
    import json
    from pathlib import Path
    import yaml

    root = Path(__file__).resolve().parents[2] / "Data/Regions/podlaskie-093-058"
    region = yaml.safe_load((root / "region.yaml").read_text(encoding="utf-8"))
    origin = np.array([region["origin"][k] for k in ("x", "y")])
    bbox = region["bbox"]
    cameras = json.loads((root / "control_cameras_place.authored.json").read_text(encoding="utf-8"))
    checks = json.loads((root / "junction_checks.authored.json").read_text(encoding="utf-8"))
    points = {c["id"]: origin + c["pos_en"] for c in cameras["cameras"]}
    assert len(points) == 8
    for x, y in points.values():
        assert bbox["xmin"] <= x <= bbox["xmax"] and bbox["ymin"] <= y <= bbox["ymax"]
    for check in checks["junctions"]:
        delta = points[check["id"]] - check["center_2180"]
        assert np.max(np.abs(delta)) <= check["size_m"] / 2

