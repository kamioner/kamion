"""Final terrain contact for point instances that stand directly on the terrain."""
import numpy as np

from terrain_mesh.chunks import sample_surface


def is_terrain_instance(item):
    return item["p"].startswith(("tree_", "bale_"))


def reseat(instances, zc, e0, n0):
    """Refresh Z at the exported XY, after clearance moves and the final tunnel cut."""
    grounded = [item for item in instances if is_terrain_instance(item)]
    if grounded:
        e = np.fromiter((item["e"] for item in grounded), float, len(grounded))
        n = np.fromiter((item["n"] for item in grounded), float, len(grounded))
        for item, height in zip(grounded, np.round(sample_surface(zc, e0, n0, e, n), 3).tolist()):
            item["z"] = height
