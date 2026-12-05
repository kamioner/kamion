"""Local grading for mapped retaining walls and paths in road cuttings."""

import numpy as np
from scipy import ndimage
from scipy.spatial import cKDTree
from shapely import LineString

from .chunks import sample_surface

# WORKING_VALUE: 0.5 m per axis metre bounds NW–SE facets at atan(sqrt(2)/2).
GRADE_PER_AXIS = 0.5
GRADE_REACH_M = 24
# The 2 m near terrain can triangulate across a wall from either diagonal.
WALL_BERM_M = 2 * np.sqrt(2)
CROSSING_DROP_M = 0.5  # WORKING_VALUE: separate levels from ordinary asphalt sampling differences
LOWER_ROAD_REACH_M = 8.0  # WORKING_VALUE: taper an open underpass shoulder into the existing bank


def lower_envelope(z):
    """Largest grid below z with adjacent heights at most GRADE_PER_AXIS apart."""
    out = np.asarray(z, dtype=float).copy()
    for axis in (0, 1):
        x = out if axis == 1 else out.T
        run = GRADE_PER_AXIS * np.arange(x.shape[1])
        x[:] = np.minimum(np.minimum.accumulate(x - run, axis=1) + run,
                          np.minimum.accumulate((x + run)[:, ::-1], axis=1)[:, ::-1] - run)
    return out


def window(hf, bounds, pad):
    west, south, east, north = bounds
    j0 = max(0, int(np.floor(hf.y1 - north - pad)))
    i0 = max(0, int(np.floor(west - hf.x0 - pad)))
    j1 = min(hf.z.shape[0], int(np.ceil(hf.y1 - south + pad)) + 1)
    i1 = min(hf.z.shape[1], int(np.ceil(east - hf.x0 + pad)) + 1)
    return np.s_[j0:j1, i0:i1], hf.x0 + i0, hf.y1 - j0


def plane_sampler(z, e0, n0):
    def sample(e, n):
        return sample_surface(z, e0, n0, e, n)
    return sample


def path_grades(hf, paved, source_ids, heights):
    """Use one continuous heightfield for both pavement triangles and edge strips."""
    items = [item for item in paved if item["id"].rsplit("#", 1)[0] in source_ids]
    if not items:
        return {}
    bounds = np.array([item["poly"].bounds for item in items])
    sub, e0, n0 = window(hf, (*bounds[:, :2].min(axis=0), *bounds[:, 2:].max(axis=0)), GRADE_REACH_M)
    grade = (sub, e0, n0, lower_envelope(heights[sub]))
    return {item["id"]: grade for item in items}


def grade_lower_road(z, floor, protected, paving):
    """Keep the soil under an open underpass and grade its shoulders."""
    rows, cols = np.nonzero(np.isfinite(floor))
    if not len(rows):
        return z
    pad = int(np.ceil(LOWER_ROAD_REACH_M))
    sub = np.s_[max(0, rows.min() - pad):rows.max() + pad + 1,
                max(0, cols.min() - pad):cols.max() + pad + 1]
    allowed = floor[sub]
    inside = np.isfinite(allowed)
    dist = ndimage.distance_transform_edt(~inside)
    original = z[sub]
    target = lower_envelope(np.minimum(original, allowed))
    blend = np.clip((LOWER_ROAD_REACH_M - dist) / (LOWER_ROAD_REACH_M - WALL_BERM_M), 0.0, 1.0)
    keep = protected[sub] | (paving[sub] & (dist > WALL_BERM_M))
    out = z.copy()
    out[sub] = np.where(keep, original, original + blend * (target - original))
    return out


def separate_upper_verges(buf, road_parts, hf, z, lowered):
    """Keep elevated verges separate from the lower terrain grid in a cut."""
    count = 0
    for p in road_parts:
        if not p.src.endswith(":vg") or not len(p.T):
            continue
        i = np.clip(np.rint(p.V[:, 0] - hf.x0).astype(int), 0, z.shape[1] - 1)
        j = np.clip(np.rint(hf.y1 - p.V[:, 1]).astype(int), 0, z.shape[0] - 1)
        elevated = lowered[j, i] & (p.V[:, 2] > z[j, i] + CROSSING_DROP_M)
        separate = elevated[p.T].any(axis=1)
        if separate.any():
            buf.add(p.layer, p.mat, p.V, p.UV, p.T[separate], src=p.src + ":upper", UV1=p.UV1, COL=p.COL)
            p.T = p.T[~separate]
            count += int(separate.sum())
    return count


def grade_wall_toes(z, hf, parts, protected, surface, *, carriage_floor=None, paving=None):
    """Keep 1–2 m terrain triangles meeting the wall on a low, continuous berm.

    Sample both sides before grading so adjacent runs cannot progressively lower
    one another. The high bank resumes behind the wall as the envelope meets NMT.
    """
    out = z.copy()
    for P in parts:
        line = LineString(P)
        sub, e0, n0 = window(hf, line.bounds, GRADE_REACH_M)
        ht = out[sub]
        tangent = np.gradient(P, axis=0)
        length = np.linalg.norm(tangent, axis=1)
        nrm = np.column_stack([-tangent[:, 1], tangent[:, 0]]) / np.maximum(length[:, None], 1e-9)
        a = surface(*(P + nrm * 3.0).T)
        b = surface(*(P - nrm * 3.0).T)
        low = ndimage.gaussian_filter1d(np.minimum(a, b), 2.0, mode="nearest")
        jj, ii = np.indices(ht.shape)
        xy = np.column_stack([(e0 + ii).ravel(), (n0 - jj).ravel()])
        dist, k = cKDTree(P).query(xy)
        dist, k = dist.reshape(ht.shape), k.reshape(ht.shape)
        berm = dist <= WALL_BERM_M
        seed = np.where(berm, low[k], np.inf)
        keep = protected[sub]
        if carriage_floor is not None:
            floor = carriage_floor[sub]
            # The footprint raster keeps the highest crossing. Use the lower
            # asphalt in every cell it touches, including between grid nodes.
            road = np.isfinite(floor) & (dist <= GRADE_REACH_M)
            seed = np.minimum(seed, np.where(road, floor, np.inf))
            # Upper pavement/deck nodes can be above the toe on the same side
            # of the wall as the lower road. Keep them outside the berm; the
            # coping and the rooted wall face cover the transition inside it.
            lower_crossing = road & (floor < z[sub] - CROSSING_DROP_M)
            side = np.sum((xy - P[k.ravel()]) * nrm[k.ravel()], axis=1).reshape(ht.shape)
            low_side = ndimage.gaussian_filter1d(b - a, 2.0, mode="nearest")[k]
            behind = side * low_side < 0
            keep = keep | ((paving[sub] | behind) & ~berm & ~lower_crossing)
        target = np.minimum(ht, lower_envelope(np.minimum(z[sub], seed)))
        # Taper the ends so the transition at a wall run or a protected crossing
        # joins the existing cutting farther away.
        blend = np.clip((GRADE_REACH_M - dist) / 4.0, 0.0, 1.0)
        graded = ht + blend * (target - ht)
        if carriage_floor is not None:
            # A portal can straddle the feather. Do not mix the upper level
            # back into a lower carriageway cell there.
            graded = np.where(road, np.minimum(graded, floor), graded)
        ht[:] = np.where(keep, ht, graded)
    return out
