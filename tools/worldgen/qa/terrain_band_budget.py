"""Count imported near terrain exactly (RegionImporter and WorldMeshBake.TerrainBandData)."""
import hashlib
import json
import struct
from city_chunk_budget import chunks, estimate, read_json, REPO

import numpy as np
from scipy.ndimage import maximum_filter


def band_triangles(red, high):
    # Every block includes both boundaries. Only High dilates by one block.
    blocks = np.lib.stride_tricks.sliding_window_view(red, (9, 9))[::8, ::8]
    near = blocks.min(axis=(-1, -2)) < round((15 if high else 10) / 20 * 255)
    fine = maximum_filter(near, size=3) if high else near
    rows, cols = fine.shape
    assert red.shape == (8 * rows + 1, 8 * cols + 1)
    return int(32 * fine.size + 96 * fine.sum() + 32 * (rows + cols))


def _grid(blob, node_name, x0, z0, cells, spacing):
    size, = struct.unpack_from("<I", blob, 12)
    doc = json.loads(blob[20:20 + size])
    node = next(n for n in doc["nodes"] if n["name"] == node_name)

    def array(index, kind, dtype, width):
        a = doc["accessors"][index]
        view = doc["bufferViews"][a["bufferView"]]
        assert a["componentType"] == kind and "byteStride" not in view
        start = 28 + size + view.get("byteOffset", 0) + a.get("byteOffset", 0)
        return np.frombuffer(blob, dtype, a["count"] * width, start).reshape(-1, width)

    vertices = []
    for p in doc["meshes"][node["mesh"]]["primitives"]:
        attrs = p["attributes"]
        xyz = array(attrs["POSITION"], 5126, "<f4", 3)
        color = attrs["COLOR_0"]
        assert doc["accessors"][color]["normalized"]
        if doc["accessors"][color]["componentType"] == 5121:
            red = array(color, 5121, "u1", 4)[:, 0]
        else:
            red = np.rint(array(color, 5123, "<u2", 4)[:, 0] / 257)
        vertices.append(np.column_stack((xyz, red)))
    x, y, z, red = np.concatenate(vertices).T
    # GlbReader mirrors X. Keep the highest vertex at each grid point, ignoring skirts.
    fx, fz = (-x - x0) / spacing, (z - z0) / spacing
    i, j = np.rint(fx).astype(int), np.rint(fz).astype(int)
    valid = ((abs(fx - i) <= .01) & (abs(fz - j) <= .01)
             & (i >= 0) & (j >= 0) & (i <= cells) & (j <= cells))
    order = np.argsort(-y, kind="stable")
    order = order[valid[order]]
    keys, first = np.unique(j[order] * (cells + 1) + i[order], return_index=True)
    assert len(keys) == (cells + 1)**2
    return red[order[first]].reshape(cells + 1, cells + 1)



def imported_frames(region, frames, tier):
    """Use the PC chunk model for all cameras, retaining the GIS instance estimates.

    Unlike the chunk matrix, use measured terrain bands instead of the average
    fine share. No dense-city discount. Reject missing or mismatched geometry.
    """
    folder = REPO / "Data/Regions" / region
    gen = folder / "generated"
    manifest = read_json(gen / "world_manifest.json")
    route = read_json(folder / "route_start.json")["points_en"]
    cameras = {c["id"]: c for c in read_json(gen / "control_cameras.json")["cameras"]
               if c["type"] == "persp"}
    assert sorted(cameras) == sorted(f["camera"] for f in frames)
    source = list(chunks(manifest, route, tier.title()))
    high = tier == "high"
    spacing = 1 if high else 2
    for ch, layers in source:
        file = ch if high else ch["low"]
        blob = (REPO / file["file"]).read_bytes()
        assert hashlib.sha256(blob).hexdigest() == file["sha256"], file["file"]
        bounds = ch["bounds_local_m"]
        grid = _grid(blob, "terrain_lod0" if high else "terrain_lod1",
                     bounds["e_min"], bounds["n_min"], int(manifest["chunk_size_m"] / spacing), spacing)
        layers["terrain_band"] = band_triangles(grid, high), 1

    for frame in frames:
        cam = cameras[frame["camera"]]
        tris, _ = estimate(source, manifest, cam, tier.title(), dense=False)
        categories = frame["by_category_" + tier]
        # Replace only mesh categories. Keep forest HLOD, trees, props and any new categories.
        meshes = {"roads", "terrain", "buildings", "furniture", "water"}
        instances = sum(v for k, v in categories.items() if k not in meshes)
        assert sum(categories.values()) == frame["tris_" + tier]
        yield tris + instances, cam["id"]
