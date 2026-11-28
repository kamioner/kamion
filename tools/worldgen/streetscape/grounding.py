"""Final terrain contact for point instances that stand directly on the terrain."""
import numpy as np

from terrain_mesh.chunks import sample_surface

TREE_SINK_M = 0.15  # InstanceImporter
MAX_GAP_M = 0.15
BASE_OVERLAP_M = 0.01  # WORKING_VALUE: cover export rounding at the lower surface


def surface_floor(grids, e0, n0, e, n, *, max_step):
    """Lower envelope at the exported XY, including the High and Low terrain bands."""
    floor = np.minimum.reduce([sample_surface(z, e0, n0, e, n, step)
                               for step, z in grids.items() if step <= max_step])
    for step in (1, 2):
        z = grids[step]
        floor = np.minimum(floor, sample_surface(z, e0, n0, e, n, step, band="fine"))
        # TerrainBand also rebuilds coarse blocks from the same source grid.
        floor = np.minimum(floor, sample_surface(z[::2, ::2], e0, n0, e, n, step * 2, band="coarse"))
    return floor


def base_extension(anchor, floor):
    """Only request longer roots where the existing imported base would float."""
    gap = anchor - TREE_SINK_M - floor
    return np.where(gap > MAX_GAP_M, np.ceil((gap + BASE_OVERLAP_M) * 1000) / 1000, 0.)


def is_terrain_instance(item):
    return item["p"].startswith(("tree_", "bale_"))


def reseat(instances, zc, e0, n0, grids=None):
    """Refresh Z at the exported XY, after clearance moves and the final tunnel cut."""
    grounded = [item for item in instances if is_terrain_instance(item)]
    if grounded:
        e = np.fromiter((item["e"] for item in grounded), float, len(grounded))
        n = np.fromiter((item["n"] for item in grounded), float, len(grounded))
        for item, height in zip(grounded, np.round(sample_surface(zc, e0, n0, e, n), 3).tolist()):
            item["z"] = height
        if grids is not None:
            plants = [item for item in grounded if item["p"].startswith("tree_")]
            xy = np.array([(item["e"], item["n"]) for item in plants]).reshape(-1, 2)
            floor = surface_floor(grids, e0, n0, *xy.T, max_step=8)
            depths = base_extension(np.array([item["z"] for item in plants]), floor)
            for item, depth in zip(plants, depths.tolist()):
                if depth > 0:
                    item["ground_base_extend_m"] = depth
                else:
                    item.pop("ground_base_extend_m", None)
