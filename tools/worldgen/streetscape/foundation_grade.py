"""Fit the ground to generated ground-floor levels on the 1 m terrain grid."""

import numpy as np
import shapely


APRON_M = 1.5             # WORKING_VALUE: covers the 1 m grid nodes at the wall on either diagonal
SHOULDER_M = 3.0          # WORKING_VALUE: blend back into the existing ground outside the apron
CLEARANCE_M = 0.05        # WORKING_VALUE: clearance below the floor or sill
FLOOR_CUT_M = 3.0         # WORKING_VALUE: limit for a cut around a full footprint
OPENING_CUT_M = 0.8       # WORKING_VALUE: isolated sills should not produce deep pits
OPENING_KINDS = frozenset(("window", "ribbon", "door", "gate", "barn_door", "shopfront"))


class FoundationGrade:
    def __init__(self):
        self.floors = []
        self.openings = []

    def add_floor(self, footprint, floor, footing):
        self.floors.append((footprint, max(floor - CLEARANCE_M, footing), FLOOR_CUT_M))

    def add_opening(self, start, end, sill, footing):
        segment = shapely.LineString([start, end])
        self.openings.append((segment, max(sill - CLEARANCE_M, footing), OPENING_CUT_M))

    def apply(self, z, hf, keep):
        """Lower only free terrain. Overlapping cuts take the lowest proposal from the original grid."""
        graded = z.copy()
        margin = APRON_M + SHOULDER_M
        for geometry, limit, max_cut in self.floors + self.openings:
            west, south, east, north = geometry.bounds
            # Keep the perimeter nodes of the tile on their shared datum.
            i0 = max(1, int(np.ceil(west - margin - hf.x0)))
            i1 = min(z.shape[1] - 1, int(np.floor(east + margin - hf.x0)) + 1)
            j0 = max(1, int(np.ceil(hf.y1 - north - margin)))
            j1 = min(z.shape[0] - 1, int(np.floor(hf.y1 - south + margin)) + 1)
            if i0 >= i1 or j0 >= j1:
                continue
            area = np.s_[j0:j1, i0:i1]
            free = ~keep[area] & (z[area] > limit)
            if not free.any():
                continue
            j, i = np.nonzero(free)
            distance = shapely.distance(geometry, shapely.points(hf.x0 + i0 + i, hf.y1 - j0 - j))
            weight = np.clip((margin - distance) / SHOULDER_M, 0, 1)
            current = z[area][j, i]
            cut = np.minimum(current - limit, max_cut)
            local = graded[area]
            local[j, i] = np.minimum(local[j, i], current - weight * cut)
        return graded
