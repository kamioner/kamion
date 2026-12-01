import json
from types import SimpleNamespace

import numpy as np
from shapely.geometry import Polygon

from roads import pipeline
from roads.meshing import MeshBuf
from streetscape import furniture, materials, paved
from terrain_mesh import cuttings


def _normals(part):
    a, b, c = part.V[part.T].transpose(1, 0, 2)
    return np.cross(b - a, c - a)


def test_cutting_pavement_stays_on_the_graded_terrain_planes():
    j, i = np.indices((33, 33))
    heights = np.where(i < 12 + j / 5, 120.0, 128.0) + j * 0.1
    hf = SimpleNamespace(z=heights, x0=-0.25, y1=32.25)
    item = {"id": "bdot:cut#0", "poly": Polygon([(6.73, 4.1), (12.31, 24.9), (24., 26.),
                                                (25.5, 25.99), (16.2, 20.82), (10.45, 4.18)]),
            "mat": "sidewalk_paving", "edging": False}
    buf = MeshBuf()
    paved.build_meshes(buf, [item], heights, hf,
                       grades=cuttings.path_grades(hf, [item], {"bdot:cut"}, heights))
    surface, collision = buf.parts[:2]
    np.testing.assert_array_equal(surface.T, collision.T)
    np.testing.assert_array_equal(surface.V, collision.V)
    n = _normals(surface)
    assert np.min(n[:, 2]) > 2e-6
    assert np.max(np.linalg.norm(n[:, :2], axis=1) / n[:, 2]) <= np.sqrt(2) * cuttings.GRADE_PER_AXIS + 1e-8
    area = n[:, 2].sum() / 2
    assert abs(area - item["poly"].area) < 0.001


def test_cutting_wall_berm_grades_both_terrain_diagonals_and_preserves_a_road():
    j, i = np.indices((65, 65))
    z = np.where(j + i * 0.1 >= 30, 121.0, 127.0)
    hf = SimpleNamespace(z=z, x0=0., y1=64.)
    P = np.column_stack([np.arange(8, 57), 35 + np.arange(8, 57) * 0.1])
    road = j >= 35
    grade = cuttings.grade_wall_toes(z, hf, [P], road, cuttings.plane_sampler(z, hf.x0, hf.y1))
    np.testing.assert_array_equal(grade[road], z[road])
    assert grade[0, 32] == z[0, 32]
    for step in (1, 2, 4):
        on_wall = cuttings.sample_surface(grade[::step, ::step], hf.x0, hf.y1, *P[8:-8].T, step=step)
        assert on_wall.max() < 121.65
    section = grade[15:30, 20:40]
    gy = np.diff(section, axis=0)
    gx = np.diff(section, axis=1)
    assert max(np.abs(gy).max(), np.abs(gx).max()) <= cuttings.GRADE_PER_AXIS


def test_cutting_wall_outward_winding_and_metre_uvs():
    buf = MeshBuf()
    P = np.array([[0, 0], [1, 0], [1, 0], [1.04, 0.03], [2, 0.8], [2.4, 1.8]])
    lin = furniture.Lin(buf, lambda e, n: 120.0 + e * 0.04)
    furniture.cutting_wall(lin, P, "test:cutting", lambda e, n: 124.0 + e * 0.04)
    right, left, cap, collision = buf.parts[:4]
    assert {p.mat for p in (right, left, cap)} == {"retaining_wall"}
    spec = json.loads((pipeline.REPO / "art-source/world/materials/materials_spec.json").read_text(encoding="utf-8"))
    assert materials.M[right.mat]["texture_set"] == "retaining_wall_cast"
    texture = spec["sets"]["retaining_wall_cast"]
    assert right.mat in texture["slots"]
    px_per_m = np.asarray(texture["files"]["High"]["res"]) / texture["tile_m"]
    assert np.max(px_per_m) / np.min(px_per_m) < 1.01
    for face, direction in ((right, -1), (left, 1)):
        cross = _normals(face)
        assert np.all(cross[:, 1] * direction > 0)
        assert np.allclose(cross[:, 2], 0)
        assert np.allclose(face.UV[1::2, 1], np.diff(face.V[:, 2].reshape(-1, 2), axis=1)[:, 0])
        assert np.allclose(np.diff(face.UV[::2, 0]), np.linalg.norm(np.diff(face.V[::2, :2], axis=0), axis=1))
        texture_pixels = np.diff(face.UV[::2, 0]) * px_per_m[0]
        assert np.allclose(texture_pixels / np.linalg.norm(np.diff(face.V[::2, :2], axis=0), axis=1), px_per_m[0])
        assert np.all(face.UV1[1::2, 1] == 1)
    assert np.all(_normals(cap)[:, 2] > 0)
    assert collision.layer == "collision"
    for part in buf.parts:
        assert np.all(np.linalg.norm(_normals(part), axis=1) > 2e-6)
