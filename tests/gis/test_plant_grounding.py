import numpy as np
import pytest

from conftest import is_lfs_pointer
from streetscape.furniture import Placer
from streetscape.grounding import reseat
from streetscape.tree_crown_profile import GLB, _glb, _positions
from terrain_mesh.chunks import grid_mesh, normals, sample_surface


def test_ground_sampler_matches_both_triangles_and_grid_edges():
    z = np.array([[0., 4.], [8., 0.]])
    vertices, _, triangles = grid_mesh(z, normals(z, 1), 10, 20, 1, 0, 1, 0, 1)
    for tri in vertices[triangles[:2]]:
        point = np.array([.2, .3, .5]) @ tri
        assert sample_surface(z, 10, 20, *point[:2]) == pytest.approx(point[2])
    assert sample_surface(z, 10, 20, [9, 12], [18, 21]).tolist() == [8., 4.]


def test_reseat_uses_final_position_and_keeps_explicit_levels():
    z = np.array([[120., 124.], [128., 120.]])
    items = [
        dict(p="tree_pineyoung", e=.75, n=.75, z=127, h=4.7, src="shifted"),
        dict(p="bale_straw", e=.25, n=.25, z=120),
        dict(p="sign_post", e=.75, n=.75, z=140),
        dict(p="plate_D_1", e=.75, n=.75, z=142),
    ]
    reseat(items, z, 0, 1)
    assert [item["z"] for item in items] == [122., 124., 140., 142.]
    assert items[0] == dict(p="tree_pineyoung", e=.75, n=.75, z=122., h=4.7, src="shifted")


def test_implicit_prop_uses_exact_paving_or_visible_ground():
    class Surface:
        def top(self, e, n):
            return 22. if e == 1. else float("nan")

    placer = Placer(lambda e, n: e * 0 + 25, surf=Surface(), zvis=lambda e, n: e * 0 + 20)
    assert placer.add("bus_shelter", (1, 0), 0) == 22.
    assert placer.add("bus_shelter", (2, 0), 0) == 20.
    assert placer.add("bus_shelter", (2, 0), 0, z=30.) == 30.


def test_young_pine_lod1_has_a_trunk_from_root_into_crown():
    if not GLB.exists() or is_lfs_pointer(GLB):
        pytest.skip("tree GLB requires Git LFS assets")
    doc, data = _glb(GLB)
    node = next(node for node in doc["nodes"] if node["name"] == "tree_pineyoung_0.lod1")
    mesh = doc["meshes"][node["mesh"]]
    parts = {doc["materials"][p["material"]]["name"]: p for p in mesh["primitives"]}
    bark = parts["bark_pine"]
    assert doc["accessors"][bark["indices"]]["count"] // 3 == 16
    bark_y = _positions({"meshes": [{"primitives": [bark]}], "bufferViews": doc["bufferViews"],
                         "accessors": doc["accessors"]}, data, 0)[:, 1]
    crown = doc["accessors"][parts["leaves_pine"]["attributes"]["POSITION"]]
    assert bark_y.min() < 0 < crown["min"][1] < bark_y.max()
