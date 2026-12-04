"""Compare the top triangle edges of the terrain export, including mixed LODs."""

from itertools import product

import numpy as np
import pytest

from tools.worldgen.terrain_mesh import chunks, seams
from tools.worldgen.terrain_mesh.gltf import to_gltf

SIZE = chunks.CHUNK_M


def triangle_profile(primitives, side, line, step, metres):
    coord = {"east": 0, "west": 0, "north": 1, "south": 1}[side]
    samples = {}
    for primitive in primitives:
        # Decode the exported position axes and 1 mm quantization. Exclude
        # skirt triangles, whose projected edge coincides with the terrain.
        gltf = np.round(to_gltf(primitive["V"]), 3).astype("<f4")
        positions = np.column_stack((-gltf[:, 0], gltf[:, 2], gltf[:, 1]))
        cells = (chunks.SUB_M if step == 1 else SIZE) // step
        top = primitive["T"][np.all(primitive["T"] < (cells + 1)**2, axis=1)]
        for at in np.unique(top):
            point = positions[at]
            if point[coord] == line:
                samples[point[1 - coord]] = point[2]
    x = sorted(samples)
    assert len(x) == SIZE // step + 1
    return np.interp(metres, x, [samples[t] for t in x])


def _tile(terrain, mask, bounds, low_cut=None):
    grids = chunks.lod_grids(terrain.copy(), mask, low_cut)
    return grids, seams.snapshot(bounds, grids)


@pytest.mark.parametrize("transpose", [False, True])
def test_exported_seam_below_legacy_for_all_lod_pairs(transpose):
    uz = np.full((SIZE + 1, SIZE + 1), 100.)
    uz[:, :] += np.linspace(0, 0.8, SIZE + 1)[:, None]
    vz = uz.copy()
    uz[96, -2] -= 1
    umask, vmask = (np.zeros_like(uz, dtype=bool) for _ in range(2))
    umask[89:107, -5:] = True
    vmask[95:110, :2] = True
    cut = np.zeros_like(uz, dtype=bool)
    cut[104, 0] = True
    west, east = (0, 0, SIZE, SIZE), (SIZE, 0, 2 * SIZE, SIZE)
    a_side, b_side, line = "east", "west", SIZE
    if transpose:
        uz, vz, umask, vmask, cut = (g.T for g in (uz, vz, umask, vmask, cut))
        east = (0, -SIZE, SIZE, 0)
        a_side, b_side, line = "south", "north", 0
    a, sa = _tile(uz, umask, west)
    b, sb = _tile(vz, vmask, east, (cut, vz - .75))
    np.testing.assert_array_equal(a[1][seams.SIDES[a_side]], b[1][seams.SIDES[b_side]])
    assert np.abs(a[2][seams.SIDES[a_side]] - b[2][seams.SIDES[b_side]]).max() > .99
    old_a, old_b = ({step: grid.copy() for step, grid in g.items()} for g in (a, b))
    plan = seams.make_plan({"a": sa, "b": sb})
    assert plan == seams.make_plan({"b": sb, "a": sa})
    for name, source, grids in (("a", sa, a), ("b", sb, b)):
        seams.apply(plan, name, source, grids)
    for step in chunks.LODS:
        for new, old in ((a[step], old_a[step]), (b[step], old_b[step])):
            np.testing.assert_array_equal(new[1:-1, 1:-1], old[1:-1, 1:-1])
            assert np.all(new <= old + 1e-10)
    mesh_a = chunks.build_chunks(uz, umask, west[0], west[3], SIZE, grids=a)[0, 0]
    mesh_b = chunks.build_chunks(vz, vmask, east[0], east[3], SIZE, grids=b)[0, 0]
    for terrain, mask, bounds, old, mesh in ((uz, umask, west, old_a, mesh_a),
                                             (vz, vmask, east, old_b, mesh_b)):
        base = chunks.build_chunks(terrain, mask, bounds[0], bounds[3], SIZE, grids=old)[0, 0]
        for lod, primitives in base.items():
            assert len(primitives) == len(mesh[lod])
            for before, after in zip(primitives, mesh[lod]):
                np.testing.assert_array_equal(before["T"], after["T"])
                assert before["V"].shape == after["V"].shape
    # 1/4 m includes points strictly between vertices even in the finest LOD.
    points = np.linspace(0, SIZE, 4 * SIZE + 1)
    left = [triangle_profile(mesh_a[i], a_side, line, step, points) for i, step in enumerate(chunks.LODS)]
    right = [triangle_profile(mesh_b[i], b_side, line, step, points) for i, step in enumerate(chunks.LODS)]
    for l, r in product(left, right):
        np.testing.assert_allclose(l, r, rtol=0, atol=8e-6)  # float32 GLB at elevation ~100 m
    start = 96 if transpose else SIZE - 104
    road_span = (points >= start) & (points <= start + 8)
    for l, r in product(left, right):
        assert np.min(100.65 - l[road_span]) > .30
        assert np.min(100.65 - r[road_span]) > .30


def test_corner_shared_by_four_tiles_and_stale_plan_is_rejected():
    built = {}
    for x, y in product((0, 8), repeat=2):
        name = f"{x},{y}"
        z = np.full((9, 9), 100. - (x + y) / 8)
        built[name] = _tile(z, z < 0, (x, y, x + 8, y + 8))
    plan = seams.make_plan({name: s for name, (_, s) in built.items()})
    for x, y in product((0, 8), repeat=2):
        name = f"{x},{y}"
        grids, source = built[name]
        seams.apply(plan, name, source, grids)
        assert all(g[0 if y == 0 else -1, -1 if x == 0 else 0] == 98 for g in grids.values())
    grids, stale = built["0,0"]
    stale["edges"]["north"][0] -= 1
    prior = grids[1].copy()
    with pytest.raises(ValueError, match="inputs changed"):
        seams.apply(plan, "0,0", stale, grids)
    np.testing.assert_array_equal(grids[1], prior)
