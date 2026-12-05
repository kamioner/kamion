"""Local grading for mapped retaining walls and paths in road cuttings."""

from types import SimpleNamespace

import numpy as np
from scipy import ndimage
from scipy.spatial import cKDTree
import shapely
from shapely import LineString

from .chunks import sample_surface
from .conform import SOFT_UNDER, rasterise_floor

# WORKING_VALUE: 0.5 m per axis metre bounds NW–SE facets at atan(sqrt(2)/2).
GRADE_PER_AXIS = 0.5
GRADE_REACH_M = 24
# The 2 m near terrain can triangulate across a wall from either diagonal.
WALL_BERM_M = 2 * np.sqrt(2)
CROSSING_DROP_M = 0.5  # WORKING_VALUE: separate levels from ordinary asphalt sampling differences
LOWER_ROAD_REACH_M = 8.0  # WORKING_VALUE: taper an open underpass shoulder into the existing bank
PORTAL_FEATHER_M = 4.0  # WORKING_VALUE: taper to the bank outside the mapped lower cross-section
PORTAL_EDGE_RISE = 0.30  # WORKING_VALUE: maximum median/shoulder rise above the asphalt edge
TOE_BLEND_M = 2.0  # WORKING_VALUE: fade into the verge away from the mapped wall face
TOE_MAX_RISE_M = 1.0  # WORKING_VALUE: exclude upper-level verges from the toe adjustment
TOE_PROFILE_UNDER_M = 0.25  # WORKING_VALUE: terrace below the adjacent lower surface
BANK_ASPHALT_MARGIN_M = 0.25  # WORKING_VALUE: clearance for the strip between sampled stations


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


def grade_portal(z, hf, polygon, asphalt, verges, protected, road_under):
    """Carry the lower road level through its median and shoulders under a crossing."""
    sub, e0, n0 = window(hf, polygon.bounds, PORTAL_FEATHER_M + 2.0)
    original = z[sub]
    if not original.size:
        return z, 0
    j, i = np.indices(original.shape)
    distance = shapely.distance(shapely.points(e0 + i, n0 - j), polygon)
    strength = np.clip(1.0 - distance / PORTAL_FEATHER_M, 0.0, 1.0)
    strength = strength * strength * (3.0 - 2.0 * strength)
    grid = SimpleNamespace(z=original, x0=e0, y1=n0)
    floor = rasterise_floor(asphalt, grid)
    inside = np.isfinite(floor) & (strength > 0)
    if not inside.any():
        return z, 0
    run, nearest = ndimage.distance_transform_edt(~inside, return_indices=True)
    edge = floor[tuple(nearest)]
    # The asphalt cells keep their existing cover allowance. Beyond them
    # use a shallow rise, limited by any real lower-level grass/gravel in the cell.
    surface = rasterise_floor(verges, grid, include_non_footprint=True)
    cap = np.where(inside, floor - road_under, edge + np.minimum(PORTAL_EDGE_RISE, 0.15 * run))
    cap = np.minimum(cap, surface - SOFT_UNDER)
    graded = original + strength * (np.minimum(original, cap) - original)
    graded = np.where(protected[sub], original, graded)
    out = z.copy()
    out[sub] = graded
    return out, int(np.count_nonzero(graded < original - 0.001))


def fit_wall_verges(parts, walls, ground):
    """Sink the outer verge at the wall toe into the graded soil on the lower level."""
    band = walls.buffer(TOE_BLEND_M)
    west, south, east, north = band.bounds
    count = 0
    for p in parts:
        if p.mat not in ("verge_grass", "collision_grass") or not len(p.T):
            continue
        x, y, z = p.V.T
        ids = np.flatnonzero((x >= west) & (x <= east) & (y >= south) & (y <= north))
        if not len(ids):
            continue
        ids = ids[shapely.intersects_xy(band, x[ids], y[ids])]
        if not len(ids):
            continue
        base = ground(x[ids], y[ids])
        rise = z[ids] - base
        eligible = (rise > SOFT_UNDER) & (rise < TOE_MAX_RISE_M)
        ids = ids[eligible]
        if not len(ids):
            continue
        dist = shapely.distance(shapely.points(x[ids], y[ids]), walls)
        # Hold the last metre at the toe grade, including walls shifted slightly
        # into the upper bank to clear the road. Fade over the next metre.
        blend = np.clip(2.0 * (1.0 - dist / TOE_BLEND_M), 0.0, 1.0)
        p.V = p.V.copy()
        p.V[ids, 2] -= blend * (rise[eligible] - SOFT_UNDER)
        count += len(ids)
    return count


def join_upper_batters(parts, zone, ground, lower_asphalt=None):
    """Extend elevated verge skirts down to the bank, clear of the lower asphalt."""
    clearance = lower_asphalt.buffer(BANK_ASPHALT_MARGIN_M) if lower_asphalt is not None else None
    count = 0
    for p in parts:
        if not p.src.endswith(":vg") or p.footprint or not len(p.T) or len(p.V) % 2:
            continue
        top, toe = p.V[0::2], p.V[1::2]
        drop = top[:, 2] - toe[:, 2]
        stations = np.flatnonzero((drop > 0.05) & shapely.intersects_xy(zone, *toe[:, :2].T))
        if not len(stations):
            continue
        feet = toe[stations].copy()
        bank = ground(*feet[:, :2].T)
        gap = feet[:, 2] - bank
        # Fade at the authored limits and avoid changing an ordinary buried skirt.
        inset = shapely.distance(shapely.points(feet[:, :2]), zone.boundary)
        blend = np.clip(inset / PORTAL_FEATHER_M, 0.0, 1.0)
        use = gap > CROSSING_DROP_M
        if clearance is not None and not clearance.is_empty:
            for k in np.flatnonzero(use):
                crown = top[stations[k], :2]
                ray = LineString([crown, feet[k, :2]])
                overlap = shapely.get_coordinates(ray.intersection(clearance))
                if len(overlap):
                    run = np.linalg.norm(overlap - crown, axis=1).min()
                    use[k] = run > 0.05
                    if use[k]:
                        feet[k, :2] = ray.interpolate(run).coords[0]
        if use.any():
            idx = 2 * stations[use] + 1
            p.V = p.V.copy()
            p.UV = p.UV.copy()
            p.V[idx, :2] = feet[use, :2]
            bottom = ground(*p.V[idx, :2].T) - SOFT_UNDER
            p.V[idx, 2] -= blend[use] * np.maximum(p.V[idx, 2] - bottom, 0.0)
            p.UV[idx] = p.V[idx, :2]
            count += len(idx)
    return count


def separate_upper_verges(buf, road_parts, hf, z, lowered):
    """Keep elevated verges separate from the lower terrain grid in a cut."""
    nearby = ndimage.maximum_filter(lowered, size=3)
    soil = ndimage.minimum_filter(z, size=3)
    count = 0
    for p in road_parts:
        if not p.src.endswith(":vg") or not len(p.T):
            continue
        i = np.clip(np.rint(p.V[:, 0] - hf.x0).astype(int), 0, z.shape[1] - 1)
        j = np.clip(np.rint(hf.y1 - p.V[:, 1]).astype(int), 0, z.shape[0] - 1)
        elevated = nearby[j, i] & (p.V[:, 2] > soil[j, i] + CROSSING_DROP_M)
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
            # A common longitudinal profile on both sides of the face
            # prevents each grid diagonal from following a different soil
            # level at the toe. Interpolate between wall stations across
            # the full width of the near-terrain cells.
            chainage = np.r_[0., np.cumsum(np.linalg.norm(np.diff(P, axis=0), axis=1))]
            unit = tangent / np.maximum(length[:, None], 1e-9)
            along = np.sum((xy - P[k.ravel()]) * unit[k.ravel()], axis=1).reshape(ht.shape)
            profile = np.interp(chainage[k] + along, chainage, low) - TOE_PROFILE_UNDER_M
            toe = np.clip((WALL_BERM_M - dist) / (WALL_BERM_M - TOE_BLEND_M), 0.0, 1.0)
            toe = toe * toe * (3.0 - 2.0 * toe)
            graded += toe * (profile - graded)
            # A portal can straddle the feather. Do not mix the upper level
            # back into a lower carriageway cell there.
            graded = np.where(road, np.minimum(graded, floor), graded)
        ht[:] = np.where(keep, ht, graded)
    return out
