import json
import struct

import numpy as np
import pytest

from tools.worldgen.qa.seam_section import acc
from tools.worldgen.terrain_mesh import chunks, edge_lighting, seams
from tools.worldgen.terrain_mesh.gltf import GLB


SIZE = chunks.CHUNK_M


def _read_edge(tile, side, lod, compact=False):
    glb = GLB({"terrain_grass": {"color": [0.4, 0.4, 0.4], "rough": 1.0}}, compact=compact)
    glb.add_mesh(f"terrain_lod{lod}", tile[(0, 0)][lod])
    data = glb.bytes({})
    length, = struct.unpack_from("<I", data, 12)
    doc, off = json.loads(data[20:20 + length]), 28 + length
    step = chunks.LODS[lod]
    cells = (chunks.SUB_M if lod == 0 else SIZE) // step
    axis = 0 if side in ("east", "west") else 2
    along = 2 if axis == 0 else 0
    vertices, normals, segments = {}, {}, set()
    for primitive in doc["meshes"][0]["primitives"]:
        attrs = primitive["attributes"]
        positions = acc(doc, data, off, attrs["POSITION"])
        if compact:
            accessor = doc["accessors"][attrs["NORMAL"]]
            assert accessor["componentType"] == 5120 and accessor["normalized"]
            view = doc["bufferViews"][accessor["bufferView"]]
            stride = view["byteStride"]
            normal = np.ndarray((len(positions), 3), "i1", data, off + view["byteOffset"],
                                strides=(stride, 1))
        else:
            normal = acc(doc, data, off, attrs["NORMAL"])
        top = (cells + 1)**2
        on_edge = set(np.flatnonzero(positions[:top, axis] == 0))
        for i in on_edge:
            k = positions[i, along]
            if k in normals:
                np.testing.assert_array_equal(normals[k], normal[i])
            normals[k] = normal[i]
            vertices[k] = positions[i]
        faces = acc(doc, data, off, primitive["indices"]).reshape(-1, 3)
        edge_faces = (positions[faces, axis] == 0).sum(axis=1) == 2
        for face in faces[edge_faces & (faces.max(axis=1) < top)]:
            edge = [positions[i, along] for i in face if i in on_edge]
            if len(edge) == 2:
                segments.add(tuple(sorted(edge)))
    keys = sorted(vertices)
    return np.array([vertices[k] for k in keys]), np.array([normals[k] for k in keys]), segments


def _tiles(direction):
    row, col = np.indices((SIZE + 1, SIZE + 1), dtype=float)
    if direction == "east":
        return {
            "a": ((-SIZE, 0, 0, SIZE), 100 + 0.125 * row),
            "b": ((0, 0, SIZE, SIZE), 100 + 0.125 * row + col),
        }, ("east", "west")
    return {
        "a": ((0, 0, SIZE, SIZE), 100 + 0.125 * col),
        "b": ((0, -SIZE, SIZE, 0), 100 + 0.125 * col + row),
    }, ("south", "north")


@pytest.mark.parametrize("direction", ["east", "south"])
def test_exported_normals_and_segments(direction):
    pair, sides = _tiles(direction)
    snapshots = {name: edge_lighting.snapshot(bounds, z) for name, (bounds, z) in pair.items()}
    plan = edge_lighting.make_plan(snapshots)
    assert plan == edge_lighting.make_plan(dict(reversed(list(snapshots.items()))))
    for crease in (False, True):
        if crease:
            plan = edge_lighting.make_plan(snapshots, [{"kind": "terrain_crease", "tiles": ["a", "b"]}])
        before, after = [], []
        for name, (bounds, z) in pair.items():
            xmin, _, _, ymax = bounds
            mask = np.zeros_like(z, dtype=bool)
            profiles = edge_lighting.profiles(plan, name, snapshots[name])
            before.append(chunks.build_chunks(z, mask, xmin, ymax, SIZE))
            after.append(chunks.build_chunks(z, mask, xmin, ymax, SIZE, edge_normals=profiles))
        for lod, step in enumerate(chunks.LODS):
            for compact in (False, True) if lod else (False,):
                a, b = [_read_edge(tile, side, lod, compact) for tile, side in zip(after, sides)]
                ref_a, ref_b = [_read_edge(tile, side, lod, compact) for tile, side in zip(before, sides)]
                np.testing.assert_array_equal(a[0], b[0])
                assert a[2] == b[2] == ref_a[2] == ref_b[2] and len(a[2]) == SIZE // step
                assert not np.array_equal(ref_a[1], ref_b[1])
                if crease:
                    np.testing.assert_array_equal(a[1], ref_a[1])
                    np.testing.assert_array_equal(b[1], ref_b[1])
                else:
                    np.testing.assert_array_equal(a[1], b[1])
                    if not compact:
                        expected = (0.5, 1, .125) if direction == "east" else (.125, 1, .5)
                        np.testing.assert_allclose(a[1][0], expected / np.linalg.norm(expected), atol=0.00005)
            for old, new in zip(before, after):
                for p, q in zip(old[(0, 0)][lod], new[(0, 0)][lod]):
                    np.testing.assert_array_equal(p["T"], q["T"])
                    np.testing.assert_array_equal(p["V"], q["V"])


def test_corner_and_stale_plan():
    row, col = np.indices((9, 9), dtype=float)
    tiles = {
        name: edge_lighting.snapshot((x, y, x + 8, y + 8), (1 + x) * col + (1 + y) * row)
        for name, x, y in (("nw", 0, 8), ("ne", 8, 8), ("sw", 0, 0), ("se", 8, 0))
    }
    plan = edge_lighting.make_plan(tiles)
    centre = [edge_lighting.profiles(plan, name, tiles[name])[side][end]
              for name, side, end in (("nw", "south", -1), ("ne", "west", -1),
                                      ("sw", "east", 0), ("se", "north", 0))]
    assert all(np.array_equal(centre[0], normal) for normal in centre[1:])
    with pytest.raises(ValueError, match="reconnects"):
        edge_lighting.make_plan(tiles, [{"kind": "terrain_crease", "tiles": ["nw", "ne"]}])
    tiles["nw"]["strips"]["east"][1][4] += 1
    with pytest.raises(ValueError, match="inputs changed"):
        edge_lighting.profiles(plan, "nw", tiles["nw"])
    assert edge_lighting.chunk_mask({"north": 1, "west": 1}, 0, 0, 8) == 9
    assert edge_lighting.chunk_mask({"north": 1, "west": 1}, 6, 6, 8) == 0


def test_normal_plan_uses_reconciled_geometry():
    pair, sides = _tiles("east")
    pair["b"][1][:] += 2
    grids = {name: chunks.lod_grids(z.copy(), z < 0) for name, (_, z) in pair.items()}
    original = {name: edge_lighting.snapshot(bounds, grids[name][1])
                for name, (bounds, _) in pair.items()}
    old_lighting = edge_lighting.make_plan(original)
    geometry = {name: seams.snapshot(bounds, grids[name]) for name, (bounds, _) in pair.items()}
    plan = seams.make_plan(geometry)
    for name in pair:
        seams.apply(plan, name, geometry[name], grids[name])
    adjusted = {name: edge_lighting.snapshot(bounds, grids[name][1])
                for name, (bounds, _) in pair.items()}
    with pytest.raises(ValueError, match="inputs changed"):
        edge_lighting.profiles(old_lighting, "b", adjusted["b"])

    lighting = edge_lighting.make_plan(adjusted)
    exports = [chunks.build_chunks(z, z < 0, xmin, ymax, SIZE, grids=grids[name],
                                   edge_normals=edge_lighting.profiles(lighting, name, adjusted[name]))
               for name, ((xmin, _, _, ymax), z) in pair.items()]
    for lod in range(len(chunks.LODS)):
        west, east = [_read_edge(tile, side, lod) for tile, side in zip(exports, sides)]
        np.testing.assert_array_equal(west[0], east[0])
        np.testing.assert_array_equal(west[1], east[1])


def test_smooth_quadratic_uses_two_sided_gradient():
    row, col = np.indices((17, 17), dtype=float)
    def ground(e):
        return 100 + 0.125 * row + 0.25 * e + 0.125 * e**2

    left, right = ground(col - 16), ground(col)
    tiles = {
        "left": edge_lighting.snapshot((-16, 0, 0, 16), left),
        "right": edge_lighting.snapshot((0, 0, 16, 16), right),
    }
    plan = edge_lighting.make_plan(tiles)
    a = edge_lighting.profiles(plan, "left", tiles["left"])["east"]
    b = edge_lighting.profiles(plan, "right", tiles["right"])["west"]
    expected = np.array([-.25, .125, 1])
    expected /= np.linalg.norm(expected)
    np.testing.assert_array_equal(a, b)
    np.testing.assert_allclose(a, np.broadcast_to(expected, a.shape))
    assert not np.allclose(chunks.normals(left, 1)[:, -1], chunks.normals(right, 1)[:, 0])
