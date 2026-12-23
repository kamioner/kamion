"""Road furniture: placement rules (point instances) and linear features (meshed into the chunk GLBs).

Point instances (prototypes in streetscape.props):
  lamps        along GP/G/Z/L/D chains, outer side of one-way carriageways / right side of two-way roads,
               spacing + height by class (standards.LAMP, WORKING_VALUE); OSM highway=street_lamp nodes kept.
  signs        A-7 + C-12 on every roundabout entry; B-20 at OSM highway=stop; A-7 at OSM give_way and on minor
               (Z/L) arms of unsignalised junctions with a higher-class road, D-1 on the major arms there; B-33 at
               the start of every chain with maxspeed != 50 km/h (repeated after each junction, the limit ends
               there); D-6 both sides of unsignalised P-10 crossings; D-15 at bus stops; schematic E-2 boards at
               the start of *_link chains tagged `destination` (green with route shields for numbered roads,
               white for local destinations). Heights: [ZNAKI-Z1] Table 1.11 (standards.SIGN_H_*).
  signals      S-1 heads on every inbound arm of signalised junctions: pole at the right kerb at the stop line;
               approaches with >= 3 lanes also get a cantilever mast over the lanes.
  other        bus shelters (OSM highway=bus_stop, else BDOT10k OT_OIKM_P), lift gates / sliding gates (OSM),
               bollards, benches, bins, power poles (BDOT10k OT_BUWT_P słup energetyczny, OSM power=pole),
               lattice pylons (OSM power=tower).
Linear meshes (layer 'furniture' + 'collision'):
  fences       OSM barrier=fence/yes -> 3D welded panel fence on a concrete plinth; barrier=wall -> prefabricated
               concrete panel fence; cut where they cross a carriageway.
  guard rails  steel W-beam (U-11a family) on bridge caps, on rural medians, and on rural sides where the
               ground falls > GUARDRAIL_EMBANKMENT_H within 4 m of the shoulder.
  noise walls  BDOT10k OT_OIKM_L ekran akustyczny + OSM wall=noise_barrier (ADR 0069): dark absorbing cassettes on a
               concrete plinth, or (authored zones from Mapillary photos) a cassette band with clear panels above.
  walls        BDOT10k OT_BUUO_L ściana oporowa / OSM retaining_wall + a galvanised two-rail balustrade on top (not
               the yellow U-12a road panel of the ZDM standard: that one only where data shows it, ADR 0162).
  wires        BDOT10k OT_SULN_L power lines between the poles (catenary sag).
"""

from __future__ import annotations

import hashlib
import json
import math
import os
from functools import lru_cache

import numpy as np
import shapely
from shapely.geometry import LineString, Point
from shapely.ops import substring

from roads import standards as S
from roads.network import BRIDGE, MAT_FLUSH_ROAD, MEDIAN_RURAL, RURAL, URBAN, side_params, side_extent
from roads.geom import dp_keep
from roads.junctions import stop_on_approach
from roads.meshing import box, bridge_cap_w, bridge_style, grid_tris

from . import facade_atlas as FA
from . import props as PP

# ADR 0102 / ADR 0337: contact follows the prop axis on SurfaceTop/collision rather than raw smoothed zsurf.
# Benches and waste bins added in ADR 0337 so OSM benches and bus-stop bins never float above sidewalks/verges.
SEATED_POLES = ("lamp_", "signal_mast", "signal_pole", "sign_post", "power_pole", "bollard", "bench", "waste_bin")
# Low non-collidable street props (< 1 m tall, visible within 30/120 m where terrain_lod0/lod1 is drawn):
# outside road/sidewalk meshes (`surf.top` is NaN) seat on visible 1 m conformed terrain (`zvis`) rather than
# the min-filtered 4 m `terrain_lod2` collider (`zground_col`), which can dip > 1 m on steep embankments and
# bury a 0.94 m bin completely (ADR 0337 post-wave-8 fix, dk65-01).
LOW_SURFACE_PROPS = ("bench", "waste_bin")
SEAT_R = 0.35                 # m, footing radius probed (WORKING_VALUE)
SEAT_TOL = 0.30              # m, an explicit z this far below the local ground is raised to it (gate 3 tolerance)

RANK = {"A": 0, "S": 1, "GP": 2, "G": 3, "Z": 4, "L": 5, "D": 6}


def _h(key):
    return int(hashlib.sha1(key.encode()).hexdigest()[:8], 16)


SIGN_FACE_DEPTH = S.SIGN_POST_D / 2 + 0.012 + 0.025


def sign_footprint(p, yaw, width):
    """Conservative projection from the post axis to the front of a roadside plate."""
    right = np.array([math.cos(yaw), math.sin(yaw)])
    front = np.array([-right[1], right[0]]) * SIGN_FACE_DEPTH
    half = right * (width / 2)
    return np.array([p - half, p + half, p + half + front, p - half + front])


def yaw_of(f):
    """Yaw (rad) that turns local +y onto direction f (E, N)."""
    return math.atan2(f[1], f[0]) - math.pi / 2


class SurfaceTop:
    """Exact top of the generated ground meshes (road + paved layers: carriageway, kerb tops, island tops, aprons,
    footways, verges, yards) at plan points. The 1 m raster `zsurf` blends an island top with the carriageway and
    the terrain beside it, which left lamps 0.35 m in the air and C-9 posts on splitter islands buried 0.86 m
    (gate 3 audit). Upward faces only (|n.z| >= 0.5); bridge decks are a separate layer and are not sampled."""
    CELL = 4.0

    def __init__(self, parts, collision=False, layers=("road", "paved")):
        tris = []
        for p in parts:
            if collision:                 # the smooth collision surfaces (4 m stations) the player and the audit stand on
                if p.layer != "collision" or p.mat not in ("collision_asphalt", "collision_curb", "collision_paving",
                                                             "collision_grass"):
                    continue
            elif p.layer not in layers or p.mat.startswith("collision") or p.mat.startswith("marking"):
                continue
            A = p.V[p.T]
            nrm = np.cross(A[:, 1] - A[:, 0], A[:, 2] - A[:, 0])
            ln = np.linalg.norm(nrm, axis=1)
            ok = (ln > 1e-9) & (np.abs(nrm[:, 2]) >= 0.5 * np.maximum(ln, 1e-12))
            if ok.any():
                tris.append(A[ok])
        self.A = np.concatenate(tris) if tris else np.zeros((0, 3, 3))
        self.grid = {}
        if not len(self.A):
            return
        lo = np.floor(self.A[:, :, :2].min(1) / self.CELL).astype(int)
        hi = np.floor(self.A[:, :, :2].max(1) / self.CELL).astype(int)
        for t, (a, b) in enumerate(zip(lo, hi)):
            for i in range(a[0], b[0] + 1):
                for j in range(a[1], b[1] + 1):
                    self.grid.setdefault((i, j), []).append(t)

    def top(self, e, n, below=None):
        """highest surface at (e, n) (optionally only surfaces <= below), NaN where no ground mesh covers it"""
        ids = self.grid.get((int(math.floor(e / self.CELL)), int(math.floor(n / self.CELL))))
        if not ids:
            return float("nan")
        A = self.A[ids]
        a, b, c = A[:, 0], A[:, 1], A[:, 2]
        d = (b[:, 1] - c[:, 1]) * (a[:, 0] - c[:, 0]) + (c[:, 0] - b[:, 0]) * (a[:, 1] - c[:, 1])
        ok = np.abs(d) > 1e-12
        d = np.where(ok, d, 1.0)
        l1 = ((b[:, 1] - c[:, 1]) * (e - c[:, 0]) + (c[:, 0] - b[:, 0]) * (n - c[:, 1])) / d
        l2 = ((c[:, 1] - a[:, 1]) * (e - c[:, 0]) + (a[:, 0] - c[:, 0]) * (n - c[:, 1])) / d
        l3 = 1.0 - l1 - l2
        eps = -1e-6
        inside = ok & (l1 >= eps) & (l2 >= eps) & (l3 >= eps)
        if not inside.any():
            return float("nan")
        z = l1 * a[:, 2] + l2 * b[:, 2] + l3 * c[:, 2]
        z = z[inside]
        if below is not None:
            z = z[z <= below]
            if not len(z):
                return float("nan")
        return float(z.max())

    def max_over(self, corners):
        """Maximum elevation on the intersection of ground triangles and a plan polygon."""
        return self._height_over(corners, lowest=False)

    def min_over(self, corners):
        """Minimum elevation on the intersection, or +inf if there is no surface."""
        return self._height_over(corners, lowest=True)

    def _height_over(self, corners, *, lowest):
        footprint = shapely.Polygon(corners)
        lo = np.floor(corners.min(axis=0) / self.CELL).astype(int)
        hi = np.floor(corners.max(axis=0) / self.CELL).astype(int)
        ids = {i for e in range(lo[0], hi[0] + 1) for n in range(lo[1], hi[1] + 1)
               for i in self.grid.get((e, n), ())}
        extreme = min if lowest else max
        height = math.inf if lowest else -math.inf
        for i in ids:
            a, b, c = self.A[i]
            xy = self.A[i, :, :2]
            overlap = shapely.get_coordinates(footprint.intersection(shapely.Polygon(xy)))
            if len(overlap):
                edges = np.stack((b - a, c - a))
                grade = np.linalg.solve(edges[:, :2], edges[:, 2])
                height = extreme(height, extreme(a[2] + (overlap - a[:2]) @ grade))
        return float(height)


# footing radius per pole/prop family (m): the part of the footprint that must stand on the surface
FOOT_R = {"lamp_arc_": 0.28, "lamp_old_concrete_": 0.15, "lamp_old_steel_": 0.20, "lamp_heritage_": 0.18,
          "lamp_": 0.25, "signal_mast": 0.30, "signal_pole": 0.10, "sign_post": 0.04, "power_pole": 0.15,
          "bollard": 0.06, "bench": 0.75, "waste_bin": 0.22}


class Placer:
    def __init__(self, zsurf, zground=None, surf=None, col=None, zvis=None, road_surface=None, sidewalk_surface=None):
        self.col = col                  # SurfaceTop of the collision surfaces (coarser: may lie under the visual top)
        self.zground = zground          # conformed terrain / 4 m terrain_lod2 collider (for tall poles)
        self.zvis = zvis                # visible 1 m conformed terrain (for low street props outside road meshes)
        self.surf = surf                # SurfaceTop of the generated ground meshes (exact kerb / island tops)
        self.road_surface = road_surface
        self.sidewalk_surface = sidewalk_surface
        self.sign_assemblies = []
        self.items = []
        self.zsurf = zsurf
        self.reseated = 0
        self.seat_log = []
        self.support_moves = []
        self.pts = {}
        self.signal_masts = []

    def refit_sign_clearance(self):
        """Raise the stack and extend its post when a plate projects over a higher footway."""
        if self.sidewalk_surface is None:
            return
        live = {id(it) for it in self.items}
        for post, plates in self.sign_assemblies:
            if id(post) not in live:
                continue
            p = np.array([post["e"], post["n"]])
            tx, ty = map(math.radians, post["tilt"])
            sx, cx, sy, cy = math.sin(tx), math.cos(tx), math.sin(ty), math.cos(ty)
            boxes = []
            for plate, width, height, bottom in plates:
                # Importer rotates the whole stack about the foot: Z(-tx) then X(ty) in Unity.
                v = sign_footprint(np.zeros(2), plate["yaw"], width)
                u = plate["pivot_dy"] - bottom
                e, n = np.tile(v, (2, 1)).T
                h = np.repeat([u, u + height], len(v))
                across = e * cx + h * sx
                up = -e * sx + h * cx
                along = n * cy + up * sy
                hull = shapely.MultiPoint(p + np.column_stack((across, along))).convex_hull
                low = plate["z"] - plate["pivot_dy"] + min(up * cy - n * sy)
                boxes.append((np.asarray(hull.exterior.coords), low))
            direction = np.array([sx, cx * sy])
            vertical = cx * cy
            rise = 0.0
            while True:
                # The lean moves a raised plate sideways as well. Check the new projection after each rise.
                deficit = max((self.sidewalk_surface.max_over(corners + rise * direction)
                               + S.SIGN_H_SIDEWALK + 0.001 - (low + rise * vertical)
                               for corners, low in boxes), default=-math.inf)
                if deficit <= 1e-8:
                    break
                rise += math.ceil(1000 * deficit / vertical) / 1000
            if rise > 0:
                post["sz"] = round(post["sz"] + rise, 3)
                for plate, *_ in plates:
                    plate["z"] = round(plate["z"] + rise, 3)
                    plate["pivot_dy"] = round(plate["pivot_dy"] + rise, 3)

    def _low_z(self, e, n):
        zfn = self.zvis if self.zvis is not None else self.zsurf
        return zfn(e, n)

    def seat(self, proto, p):
        """Visible axis contact and surrounding terrain relief (not a corrected/zeroed QA metric).

        Foundations extend below their axis contact in the prototypes. Sampling the minimum lowered the entire
        lamp into the high bank; sampling the maximum raised it above the ground at its axis. A concrete footing
        may be partly exposed on the downhill face, as in a real installation. Dimensions are WORKING_VALUE.
        """
        r = next((v for k, v in FOOT_R.items() if proto.startswith(k)), SEAT_R)
        e = np.array([p[0], p[0] + r, p[0] - r, p[0], p[0]])
        n = np.array([p[1], p[1], p[1], p[1] + r, p[1] - r])
        if proto.startswith(LOW_SURFACE_PROPS):
            zt = self._low_z(e, n)
        else:
            zt = self.zground(e, n) if self.zground is not None else self.zsurf(e, n)
        z = []
        for k in range(5):
            m = self.surf.top(float(e[k]), float(n[k])) if self.surf is not None else float("nan")
            # Preserve the level selection of ADR 0076: a visual road/verge may overlap an underpass, or have a
            # small hole where the collision still covers it. Contact uses the centre, but cannot ignore that level.
            if self.col is not None:
                c = self.col.top(float(e[k]), float(n[k]), below=(m + 0.05) if math.isfinite(m) else None)
                if math.isfinite(c) and (not math.isfinite(m) or c < m):
                    m = c
                elif not math.isfinite(c) and math.isfinite(m):
                    m = min(m, float(zt[k]))
            z.append(m if math.isfinite(m) else float(zt[k]))
        return float(z[0]), float(max(z) - min(z))

    def near(self, group, p, r):
        for q in self.pts.get(group, []):
            if (q[0] - p[0]) ** 2 + (q[1] - p[1]) ** 2 < r * r:
                return True
        return False

    def lamp_support(self, proto, p):
        """Move a lamp at most 1.05 m off a sharp edge, never shorten it by burying its shaft.

        Deterministic local search; carriageway and deck keep-outs still run after placement. Collision is only a
        suitability check, not the visible seating height. Maximum shift/relief are WORKING_VALUE (ADR 0102).
        """
        p = np.asarray(p, float)

        def score(q):
            z, relief = self.seat(proto, q)
            c = self.col.top(float(q[0]), float(q[1]), below=z + 0.05) if self.col is not None else z
            mismatch = abs(z - c) if math.isfinite(c) else 0.0
            return max(relief, mismatch)

        before = score(p)
        if before <= 0.15:
            return p
        best, best_score = p, before
        for radius in (0.35, 0.70, 1.05):
            for a in np.arange(16) * math.pi / 8:
                q = p + radius * np.array([math.cos(a), math.sin(a)])
                s = score(q)
                if s < best_score - 1e-6:
                    best, best_score = q, s
            if best_score <= 0.15:
                break
        if not np.array_equal(best, p):
            self.support_moves.append({"p": proto, "from": p.tolist(), "to": best.tolist(),
                                       "before_m": round(before, 3), "after_m": round(best_score, 3)})
        return best

    def ground_min(self, p, r=None, on_verge=True):
        """lowest surface under a pole footing: centre + 4 points at r (the bilinear surface at a kerb / footway edge
        mixes the footway top with the terrain beside it, which left poles 0.2-0.44 m in the air, gate 3 audit)"""
        r = SEAT_R if r is None else r
        e = np.array([p[0], p[0] + r, p[0] - r, p[0], p[0]])
        n = np.array([p[1], p[1], p[1], p[1] + r, p[1] - r])
        z = np.min(self.zsurf(e, n))
        if self.zground is not None and on_verge:   # verge grass ribbons sit above the terrain collider
            z = min(z, np.min(self.zground(e, n)))
        return float(z)

    def add(self, proto, p, yaw, z=None, sz=1.0, src="", group=None):
        if proto.startswith("lamp_") and z is None and self.surf is not None:
            p = self.lamp_support(proto, p)
        if proto.startswith(SEATED_POLES):
            if self.surf is not None:
                zg, step = self.seat(proto, p)
                if step > 0.05:
                    self.seat_log.append({"p": proto, "e": round(float(p[0]), 1), "n": round(float(p[1]), 1),
                                          "step_m": round(step, 3)})
            else:   # legacy raster seat (no meshes)
                if proto.startswith(LOW_SURFACE_PROPS):
                    zg = float(self._low_z(np.array([p[0]]), np.array([p[1]]))[0])
                else:
                    zg = self.ground_min(p, on_verge=not proto.startswith("sign_post"))
            if z is None or z < zg - SEAT_TOL:          # an explicit z above the ground is a bridge deck: kept
                if z is not None:
                    self.reseated += 1
                z = zg
        if z is None:
            e, n = round(float(p[0]), 3), round(float(p[1]), 3)
            surface = self.surf.top(e, n) if self.surf is not None else float("nan")
            z = surface if math.isfinite(surface) else float(self._low_z(np.array([e]), np.array([n]))[0])
        it = {"p": proto, "e": round(float(p[0]), 3), "n": round(float(p[1]), 3), "z": round(z, 3),
              "yaw": round(float(yaw), 4), "src": src}
        if sz != 1.0:
            it["sz"] = round(float(sz), 3)
        self.items.append(it)
        if group:
            self.pts.setdefault(group, []).append((p[0], p[1]))
        return z

    def add_signal_mast(self, proto, p, arm, face, heads, lit, src, z=None):
        """Seat the mast and raise the whole assembly together to clear the road under every head."""
        z = self.add(proto, p, yaw_of(arm), z=z, src=src)
        mast = self.items[-1]
        start = len(self.items)
        for head in heads:
            self.add(f"signal_head_{lit}", head, yaw_of(face), z=z + S.SIGNAL_HEAD_CENTER_H, src=src)
        head_items = self.items[start:]
        self.fit_signal_mast(mast, head_items, face)
        self.signal_masts.append((mast, head_items, face, (mast["e"], mast["n"], mast["z"])))
        return z

    def fit_signal_mast(self, mast, heads, face):
        lo, hi = overhead_head_bounds()
        right = np.array([face[1], -face[0]])
        # Expand by 1 mm to include instance coordinate rounding.
        footprint = np.array([x * right + y * face for x, y in (
            (lo[0] - 0.001, lo[1] - 0.001), (hi[0] + 0.001, lo[1] - 0.001),
            (hi[0] + 0.001, hi[1] + 0.001), (lo[0] - 0.001, hi[1] + 0.001))])
        arm_axis = S.SIGNAL_MAST_H - S.SIGNAL_ARM_DROP_M
        clearance_z = mast["z"] + S.SIGNAL_HEAD_CENTER_H + lo[2]
        road_z = -math.inf
        for head in heads:
            p = np.array([head["e"], head["n"]])
            below = self.road_surface.max_over(p + footprint) if self.road_surface else -math.inf
            if not math.isfinite(below):
                below = float(self.zsurf(p[:1], p[1:])[0])
            road_z = max(road_z, below)
        rise = road_z + S.SIGNAL_HEAD_CLEARANCE_M + 0.001 - clearance_z  # 1 mm for instance Z rounding
        stretch_steps = max(0, math.ceil(1000 * rise / arm_axis))
        if stretch_steps:
            mast["sz"] = 1.0 + stretch_steps / 1000
        else:
            mast.pop("sz", None)
        head_z = mast["z"] + S.SIGNAL_HEAD_CENTER_H + arm_axis * stretch_steps / 1000
        for head in heads:
            head["z"] = round(head_z, 3)

    def refit_moved_signal_masts(self):
        """Keep overhead heads attached after carriageway and deck cleanup."""
        if not self.signal_masts:
            return
        live = {id(it) for it in self.items}
        drop = set()
        for i, (mast, heads, face, old) in enumerate(self.signal_masts):
            if id(mast) not in live:
                drop.update(id(it) for it in heads)
                continue
            current = (mast["e"], mast["n"], mast["z"])
            if current != old:
                de, dn = current[0] - old[0], current[1] - old[1]
                for head in heads:
                    head["e"], head["n"] = round(head["e"] + de, 3), round(head["n"] + dn, 3)
                self.fit_signal_mast(mast, heads, face)
                self.signal_masts[i] = (mast, heads, face, current)
        if drop:
            self.items[:] = [it for it in self.items if id(it) not in drop]


@lru_cache(maxsize=1)
def overhead_head_bounds():
    # All four light states share geometry. Measure the tilted ADR 0193 mesh across both LODs.
    vertices = np.concatenate([p["V"] for mesh in PP.signal_head("red")[:2] for p in mesh.out()])
    return vertices.min(axis=0), vertices.max(axis=0)


def side_surface_offset(c, side, s):
    kind, h, w, depth, mat = side_params(c, side, s)
    return kind, h, w, side_extent(kind, h, w, depth, mat)


# ------------------------------------------------------------------------------------------- carriageway check
GROUND_PROPS = ("lamp_", "sign_post", "signal_pole", "signal_mast", "signal_rail", "bollard", "waste_bin", "bench", "power_pole",
                "street_cabinet", "fire_hydrant", "bike_rack", "bus_shelter", "pylon")


def clear_carriageway(pl, carriage, zsurf, report):
    """Ground-standing props whose base lies on a carriageway (rule placement near junction patches, OSM nodes
    drawn on the road axis) are pushed 0.8 m beyond the nearest carriageway edge; everything stacked on the same
    base (sign plates) moves with it and keeps its height above the base. Overhead items (signal heads on masts,
    gantry boards, booms) are not touched. Lamp / sign counts on the road were reported by the Unity importer."""
    import shapely
    from shapely.geometry import Point
    from shapely.ops import nearest_points
    inner = carriage
    shapely.prepare(inner)
    groups = {}
    for it in pl.items:
        groups.setdefault((round(it["e"], 2), round(it["n"], 2)), []).append(it)
    moved, left, drop = 0, [], set()
    for (e, n), items in groups.items():
        base = [it for it in items if it["p"].startswith(GROUND_PROPS)]
        if not base:
            continue
        b0 = min(base, key=lambda it: it["z"])
        e0, n0 = b0["e"], b0["n"]
        if not inner.contains(Point(e0, n0)):
            continue
        if (e, n) in getattr(pl, "on_authored_island", ()) or (e0, n0) in getattr(pl, "on_authored_island", ()):
            continue        # ADR 0161: a pole authored onto a kerbed island (the island lies ON the carriageway footprint)
        q = nearest_points(carriage.boundary, Point(e0, n0))[0]
        v = np.array([q.x - e0, q.y - n0])
        L = float(np.hypot(*v))
        new = np.array([q.x, q.y]) + (v / L if L > 1e-6 else np.array([1.0, 0.0])) * 0.8
        if inner.contains(Point(*new)):
            left.append({"p": b0["p"], "at": [round(e0, 1), round(n0, 1)], "src": b0.get("src", "")})
            drop.update(id(it) for it in items)      # a pole in the middle of a lane is worse than a missing one
            continue
        if b0["p"].startswith(SEATED_POLES):
            if pl.surf is not None:
                z0 = pl.seat(b0["p"], new)[0]
            elif b0["p"].startswith(LOW_SURFACE_PROPS):
                z0 = float(pl._low_z(np.array([new[0]]), np.array([new[1]]))[0])
            else:
                z0 = pl.ground_min(new)
        else:
            z0 = float(zsurf(np.array([new[0]]), np.array([new[1]]))[0])
        dz = z0 - b0["z"]
        for it in items:
            it["e"], it["n"] = round(float(new[0]), 3), round(float(new[1]), 3)
            it["z"] = round(it["z"] + dz, 3)
        moved += 1
    if drop:
        pl.items[:] = [it for it in pl.items if id(it) not in drop]
    report["props_off_carriageway"] = {"moved": moved, "still_on_road": 0, "removed": left[:20]}


def clear_under_decks(pl, parts, report):
    """Ground-standing poles whose shaft would pierce a bridge deck above them are removed with everything stacked
    on the same base (ADR 0076, owner 2026-11-10: "a lamp stands in the middle of the lane" on the Andersa
    viaduct - a 12 m lamp of the road below came up through the deck). Lamps along a road that passes under a
    viaduct are placed by the same rule as anywhere else; under the deck there is no room for the column."""
    # ADR 0117 (REVIEW s10-0110 P1-4): the deck barriers live in the `bridge` layer since ADR 0110 - their rails
    # 0.7-1.1 m above the cap read as "a deck above the pole" and every lamp on the caps of the DK8 Putry decks was
    # removed (p0_lamp_putry_eye). Only the structure counts, not the steel on it.
    deck = SurfaceTop([p for p in parts if p.mat != "barrier_steel"], layers=("bridge",))
    groups = {}
    for it in pl.items:
        groups.setdefault((round(it["e"], 2), round(it["n"], 2)), []).append(it)
    drop, removed = set(), []
    for (e, n), items in groups.items():
        base = [it for it in items if it["p"].startswith(GROUND_PROPS)]
        if not base:
            continue
        b = min(base, key=lambda it: it["z"])
        h = S.ground_prop_height(b["p"])
        if b["p"] in S.SIGNAL_MAST_ARMS:
            h *= b.get("sz", 1.0)
        r = 0.6
        zs = [deck.top(e + dx, n + dy) for dx, dy in ((0, 0), (r, 0), (-r, 0), (0, r), (0, -r))]
        zs = [z for z in zs if math.isfinite(z)]
        if zs and any(b["z"] + 0.5 < z < b["z"] + h + 0.5 for z in zs):
            drop.update(id(it) for it in items)
            removed.append({"p": b["p"], "at": [round(e, 1), round(n, 1)], "base_z": round(b["z"], 2),
                            "deck_z": round(max(zs), 2), "src": b.get("src", "")})
    if drop:
        pl.items[:] = [it for it in pl.items if id(it) not in drop]
    report["poles_under_decks"] = {"removed": len(removed), "items": removed[:40]}


def clear_level_carriageways(pl, parts, report):
    """Ground-standing props whose base stands on a carriageway at its own level are removed with everything
    stacked on them (ADR 0076). clear_carriageway works on the 2D footprint of the ground roads only: a lamp of
    one deck carriageway placed 0.6 m beyond its edge landed in the lane of the carriageway laid abreast of it,
    and a ground lamp at a junction corner under another ribbon stayed (consistency.prop_on_carriageway: 2).
    Same criterion as that check: carriageway under the base and under 4 points PROP_INSET_M around it, within
    DZ_M of the base height, nothing else (kerb, sidewalk, island) on top."""
    from roads import consistency as CQ
    idx = CQ.SurfaceIndex(parts)
    groups = {}
    for it in pl.items:
        groups.setdefault((round(it["e"], 2), round(it["n"], 2)), []).append(it)
    ring = [(0.0, 0.0), (CQ.PROP_INSET_M, 0.0), (-CQ.PROP_INSET_M, 0.0), (0.0, CQ.PROP_INSET_M), (0.0, -CQ.PROP_INSET_M)]
    drop, removed = set(), []
    for (e, n), items in groups.items():
        base = [it for it in items if it["p"].startswith(CQ.GROUND_PROPS)]
        if not base:
            continue
        b = min(base, key=lambda it: it["z"])
        lab = idx.classify(np.array([[e + dx, n + dy, b["z"]] for dx, dy in ring]))
        if all(x == "carriageway" for x in lab):
            drop.update(id(it) for it in items)
            removed.append({"p": b["p"], "at": [round(e, 1), round(n, 1)], "src": b.get("src", "")})
    if drop:
        pl.items[:] = [it for it in pl.items if id(it) not in drop]
    report["props_on_level_carriageway"] = {"removed": len(removed), "items": removed[:40]}


# ------------------------------------------------------------------------------------------- authored lamp rows
CONSOLE_OUT_M = 0.30       # WORKING_VALUE: column axis outside the deck fascia on a console (ADR 0133)
CAP_IN_M = 0.35            # deck-top sample this far inside the fascia edge (cap top = console top)


def lamp_rows(pl, parts, path, report):
    """Authored lamp rows (ADR 0133 / 0146, `<region>/lamp_rows.json`, survives every regeneration): positions
    measured on the GUGiK 0.08 m orthophoto replace the rule lamps of the named chains within `within_m` of the row.
    Runs after the carriageway / island / deck clearing passes: the row is authored, and a mast in the gap between
    two decks stands above the ground roads under it (clear_carriageway would push it away).
    A point within `deck_snap_m` of a bridge deck, outside it:
      - `proto_mast` (ADR 0146): the mast stays at the measured point (its base is on the ground under the viaduct,
        orthophoto: the pole shadow starts on the gravel in the gap) and its origin is the cap-top height of the
        nearest deck edge, so the luminaires keep their height above the road;
      - else `proto_console` (ADR 0133): on a console at the nearest deck edge (fascia), arms across the road.
    A point on a deck-level surface (median fill between two walled ramps) is a ground column on that surface;
    otherwise a ground column on the terrain."""
    import json
    from pathlib import Path
    from shapely.ops import nearest_points
    from roads import consistency as CQ
    path = Path(path)
    if not path.exists():
        return
    rows = json.loads(path.read_text(encoding="utf-8")).get("rows", [])
    tops = [p for p in parts if p.layer == "bridge" and p.mat not in ("barrier_steel", "noise_glass")
            and not p.src.endswith(":parapet")]
    deck = SurfaceTop(tops, layers=("bridge",))
    idx = CQ.SurfaceIndex(parts)
    out = {}
    for row in rows:
        P = np.asarray(row["points_en"], float)
        line = LineString(P)
        sup = row.get("suppress_rule_lamps", {})
        pre = tuple(f"rule:c:w{w}:" for w in sup.get("osm_way", []))
        zone = line.buffer(float(sup.get("within_m", 0.0)))
        groups = {}
        for it in pl.items:
            groups.setdefault((round(it["e"], 2), round(it["n"], 2)), []).append(it)
        drop, removed = set(), 0
        for (e, n), items in groups.items():
            b = [it for it in items if it["p"].startswith("lamp_") and it.get("src", "").startswith(pre)] if pre else []
            if b and zone.contains(Point(e, n)):
                drop.update(id(it) for it in items)
                removed += 1
        if drop:
            pl.items[:] = [it for it in pl.items if id(it) not in drop]
        # deck plan footprint near the row (upward faces of the bridge layer)
        box = line.buffer(row.get("deck_snap_m", 2.6) + 2.0)
        A = deck.A
        if len(A):
            x0, y0, x1, y1 = box.bounds
            lo, hi = A[:, :, :2].min(1), A[:, :, :2].max(1)
            cand = A[(hi[:, 0] >= x0) & (lo[:, 0] <= x1) & (hi[:, 1] >= y0) & (lo[:, 1] <= y1)]
            polys = shapely.polygons(np.concatenate([cand[:, :, :2], cand[:, :1, :2]], axis=1)) if len(cand) else []
            polys = [g for g in polys if g.intersects(box)]
            foot = shapely.union_all(polys).buffer(0.02).buffer(-0.02) if polys else None
        else:
            foot = None
        placed = []
        for k, p in enumerate(P):
            t = P[min(k + 1, len(P) - 1)] - P[max(k - 1, 0)]
            t = t / np.linalg.norm(t)
            nrm = np.array([-t[1], t[0]])
            q, z, proto, u = p, None, row["proto"], nrm
            if foot is not None and not foot.is_empty:
                inside = foot.contains(Point(*p))
                a, _ = nearest_points(foot.boundary if inside else foot, Point(*p))
                edge = np.array([a.x, a.y])
                d = float(np.hypot(*(edge - p)))
                if not inside and d <= float(row.get("deck_snap_m", 2.6)):
                    u = (edge - p) / max(d, 1e-9)                 # toward the deck, across the road
                    u = u if abs(float(u @ nrm)) > 0.7 else nrm * np.sign(float((edge - p) @ nrm) or 1.0)
                    zc = deck.top(*(edge + u * CAP_IN_M))
                    if math.isfinite(zc) and row.get("proto_mast"):
                        z, proto = float(zc), row["proto_mast"]
                    elif math.isfinite(zc):
                        q, z, proto = edge - u * CONSOLE_OUT_M, float(zc), row["proto_console"]
                elif inside:
                    zc = deck.top(*p)
                    z = float(zc) if math.isfinite(zc) else None
            lab = idx.classify(np.array([[q[0], q[1], z if z is not None else float(pl.seat(proto, q)[0])]]))[0]
            if lab == "carriageway":
                placed.append({"k": k, "at": [round(float(q[0]), 1), round(float(q[1]), 1)], "skipped": "carriageway"})
                continue
            zb = pl.add(proto, q, yaw_of(u), z=z, src=f"authored:{row['id']}:{k}", group="lamp")
            placed.append({"k": k, "p": proto, "at": [round(float(q[0]), 2), round(float(q[1]), 2)], "z": round(zb, 2),
                           "shift_m": round(float(np.hypot(*(np.asarray(q) - p))), 2)})
        out[row["id"]] = {"rule_lamps_removed": removed, "placed": sum(1 for x in placed if "p" in x),
                          "console": sum(1 for x in placed if "p" in x and x["p"] == row.get("proto_console")),
                          "mast": sum(1 for x in placed if "p" in x and x["p"] == row.get("proto_mast")), "items": placed}
    report["lamp_rows"] = out


NARROW_ISLAND_R = 1.0      # WORKING_VALUE: carriageway within this distance on two opposite sides = separation < ~2 m


def clear_narrow_islands(pl, parts, net, report):
    """No lamp on a separation narrower than ~2 m (ADR 0093, REVIEW 0076 #7: a lamp on the needle tip of an island
    at E -774.5 N 77.5, luminaire over the lane). A rule-placed lamp with carriageway within NARROW_ISLAND_R on two
    opposite sides is moved to the other edge of its own carriageway (the outer side of a ramp) when that spot is
    clear, otherwise removed with everything stacked on it."""
    from roads import consistency as CQ
    idx = CQ.SurfaceIndex(parts)
    ang = np.arange(8) * (math.pi / 4)
    ring = np.column_stack([np.cos(ang), np.sin(ang)]) * NARROW_ISLAND_R
    chains = {c.id: c for c in net.chains}

    def narrow(e, n, z):
        lab = idx.classify(np.array([[e + dx, n + dy, z] for dx, dy in ring]))
        return any(lab[k] == "carriageway" and lab[k + 4] == "carriageway" for k in range(4))

    groups = {}
    for it in pl.items:
        groups.setdefault((round(it["e"], 2), round(it["n"], 2)), []).append(it)
    drop, moved, removed, add = set(), [], [], []
    for (e, n), items in groups.items():
        base = [it for it in items if it["p"].startswith("lamp_")]
        if not base:
            continue
        b = min(base, key=lambda it: it["z"])
        if not narrow(e, n, b["z"]):
            continue
        drop.update(id(it) for it in items)
        c = chains.get(b.get("src", "")[5:]) if b.get("src", "").startswith("rule:") else None
        q = None
        # first choice: the outer edge of the carriageway on the far side of the island (a ramp beside the main
        # carriageway keeps its lamps on its outer edge), then the other edge of the lamp's own carriageway
        tries = []
        if c is not None:
            s_own, lat_own = c.line.project(np.array([e, n]))
            best = None
            for c2 in net.chains:
                if c2 is c or c2.meta.get("absorbed") or c2.roundabout:
                    continue
                lo, hi = c2.line.p.min(0) - 12, c2.line.p.max(0) + 12
                if not (lo[0] <= e <= hi[0] and lo[1] <= n <= hi[1]):
                    continue
                s2, lat2 = c2.line.project(np.array([e, n]))
                if not (0.0 < s2 < c2.length):
                    continue
                gap = abs(lat2) - float(c2.hw_at(s2))
                if -0.2 < gap < 2 * NARROW_ISLAND_R and (best is None or gap < best[0]):
                    best = (gap, c2, float(s2), -1.0 if lat2 > 0 else 1.0)
            if best is not None:
                tries.append(best[1:])
            tries.append((c, float(np.clip(s_own, 0.0, c.length)), -1.0 if lat_own > 0 else 1.0))
        for c, s, sgn in tries:
            if q is not None:
                break
            if not bool(c.bridge[c.idx(s)]):
                kind, h, w, ext = side_surface_offset(c, "L" if sgn > 0 else "R", s)
                if kind != MEDIAN_RURAL:
                    hw = float(c.hw_at(s))
                    off = hw + (S.KERB_TOP_W + S.LAMP_OFFSET if kind == URBAN else ext + 0.8)
                    q = np.asarray(c.line.offset_point(s, sgn * off), float).reshape(-1)[:2]
                    zq = float(c.crossfall_z(s, sgn * hw))
                    lab = idx.classify(np.array([[q[0], q[1], zq]] + [[q[0] + dx * 0.25, q[1] + dy * 0.25, zq]
                                                                    for dx, dy in ring[::2]]))
                    if any(x == "carriageway" for x in lab) or narrow(q[0], q[1], zq) or pl.near("lamp", q, 8.0):
                        q = None
                    else:
                        t, nn = c.line.frame(s)
                        add.append((b["p"], q, yaw_of(-np.asarray(nn) * sgn), b.get("src", "")))
        (moved if q is not None else removed).append({"p": b["p"], "from": [round(e, 1), round(n, 1)],
                                                      "to": None if q is None else [round(float(q[0]), 1), round(float(q[1]), 1)],
                                                      "src": b.get("src", "")})
    if drop:
        pl.items[:] = [it for it in pl.items if id(it) not in drop]
    for proto, q, yaw, src in add:
        pl.add(proto, q, yaw, src=src, group="lamp")
    report["lamps_on_narrow_islands"] = {"moved": len(moved), "removed": len(removed), "radius_m": NARROW_ISLAND_R,
                                         "items": (moved + removed)[:60]}


# ------------------------------------------------------------------------------------------- lamps
def lamp_policy(overrides):
    """ADR 0216: the region's authored `kind: lamp_policy` override ({} when absent). `family: led` = every street
    luminaire of the region is LED (owner D65 p.8): the older side-street poles keep their shape and stand where the
    rule puts them, with the LED retrofit head (props.lamp_old(led=True)) instead of the sodium one.
    ADR 0216b: with `target: {osm_way: [...]}` only the streets of those ways are LED (Bialystok: streets named in a
    city LED tender); other families (`unchanged`) change nothing."""
    for o in overrides or []:
        if o.get("kind") == "lamp_policy":
            return o
    return {}


def _edge_way(edge_id):
    """OSM way id (str) of a roads.graph edge id `w<way>:<from>-<to>`."""
    return str(edge_id).split(":")[0].lstrip("w")


def lamp_led_scope(overrides):
    """(led_all, led_ways) of the region's lamp policy: every older-family head LED, or only on these OSM ways."""
    pol = lamp_policy(overrides)
    led = pol.get("family") == "led"
    return led and not pol.get("target"), {str(w) for w in (pol.get("target") or {}).get("osm_way", [])} if led else set()


def chain_lamp_proto(c, net, led_all=False, led_ways=frozenset()):
    """(street-lamp prototype, mid section) of chain c for the rule placement, or (None, sec) when the rule puts no
    lamps on it. One family per street; shared by lamps() and qa/lamp_family_audit.py (ADR 0216b)."""
    if c.meta.get("absorbed") or c.roundabout:
        return None, None
    sec = c.section(c.length / 2, net.sec_list)
    if sec.cls not in S.LAMP or sec.highway in ("service",) and c.length < 60:
        return None, sec
    if sec.provenance.get("no_lamps"):           # ADR 0204: authored `set: {lamps: false}` - unlit rural road
        return None, sec
    spec = S.LAMP[sec.cls]
    # older side-street family (critic R2 #10): one family per street (hash of the chain), never on G/GP;
    # residential streets 65 % old (spun-concrete poles dominate), other L/D roads 30 % (grey steel)
    proto = f"lamp_{int(spec['h'])}m"
    if sec.cls in ("L", "D", "Z") and sec.highway not in ("primary", "secondary", "trunk"):
        u = _h(c.id + ":lampfamily") % 100
        res = sec.highway in ("residential", "living_street")
        if u < (65 if res else 30):
            proto = "lamp_old_concrete_9m" if (res and u < 50) or (not res and u < 8) else "lamp_old_steel_8m"
            if led_all or _edge_way(sec.edge_id) in led_ways:   # ADR 0216 / 0216b: same pole, LED head
                proto = proto.replace("lamp_old_concrete_", "lamp_old_concrete_led_").replace("lamp_old_steel_", "lamp_old_steel_led_")
    return proto, sec


def osm_lamp_overrides(overrides):
    """Authored overrides targeting OSM `highway=street_lamp` nodes (`kind: lamp_nodes`, `target: {osm_node: [...]}`)."""
    out = {}
    for o in overrides or []:
        if o.get("kind") != "lamp_nodes":
            continue
        s = dict(o.get("set") or {})
        for nid in (o.get("target") or {}).get("osm_node") or []:
            out[int(nid)] = s
    return out


def _nearest_road_yaw(net, p):
    """Yaw (rad) turning local +y toward the nearest non-absorbed road chain point from `p`, else 0.0."""
    chains = [c for c in getattr(net, "chains", ()) if not c.meta.get("absorbed")]
    if not chains:
        return 0.0
    q_pt = np.asarray(p, float)
    best_d, best_v = float("inf"), None
    for c in chains:
        s, lat = c.line.project(q_pt)
        if abs(lat) < best_d:
            best_d = abs(lat)
            best_v = np.asarray(c.line.point(s), float) - q_pt
    if best_v is None or float(np.hypot(*best_v)) < 1e-6:
        return 0.0
    return yaw_of(best_v)


def lamps(pl, net, osm_nodes, origin, report, overrides=None):
    led_all, led_ways = lamp_led_scope(overrides)
    node_ovr = osm_lamp_overrides(overrides)
    n0 = n_ov = 0
    for nd in osm_nodes:
        if nd["tags"].get("highway") == "street_lamp":
            x, y = np.asarray(nd["geometry"]["coordinates"]) - origin
            ov = node_ovr.get(int(nd["osm_node"]))
            proto = ov.get("proto", "lamp_10m") if ov else "lamp_10m"
            if ov and "yaw_deg" in ov:
                yaw = math.radians(float(ov["yaw_deg"]))
            elif ov and ov.get("face_nearest_road"):
                yaw = _nearest_road_yaw(net, (x, y))
            else:
                yaw = 0.0
            pl.add(proto, (x, y), yaw, src=f"osm:node/{nd['osm_node']}", group="lamp")
            n0 += 1
            if ov:
                n_ov += 1
    n = 0
    for c in net.chains:
        proto, sec = chain_lamp_proto(c, net, led_all, led_ways)
        if proto is None:
            continue
        spec = S.LAMP[sec.cls]
        oneway = sec.oneway
        sides = ["R"] if (oneway and (c.dirn > 0).mean() >= 0.5) or not oneway else ["L"]
        s0, s1 = c.t_a + 4, c.length - c.t_b - 4
        if s1 - s0 < spec["spacing"] * 0.6:
            continue
        for side in sides:
            sgn = 1.0 if side == "L" else -1.0
            for s in np.arange(s0 + (_h(c.id) % 7), s1, spec["spacing"]):
                if c.bridge[c.idx(s)] and bridge_style(c).get("lamps") is False:
                    continue
                kind, h, w, ext = side_surface_offset(c, side, s)
                if kind == MEDIAN_RURAL:
                    continue
                hw = float(c.hw_at(s))
                off = hw + (S.KERB_TOP_W + S.LAMP_OFFSET if kind == URBAN else ext + 0.8)
                p = c.line.offset_point(s, sgn * off)
                if pl.near("lamp", p, spec["spacing"] * 0.45):
                    continue
                t, nn = c.line.frame(s)
                face = -nn * sgn                       # bracket toward the road
                z = None
                if c.bridge[c.idx(s)]:
                    z = float(c.crossfall_z(s, sgn * hw)) + S.BRIDGE_KERB_H
                    # ADR 0117: on a narrow cap (bridge_style cap_w < 1.3 m) the barrier stands 0.7 m behind the kerb
                    # face - the pole goes behind it, at the cap edge (0.6 m would put it in the barrier line)
                    cw = bridge_cap_w(c)
                    p = c.line.offset_point(s, sgn * (hw + S.KERB_TOP_W + (0.6 if cw >= 1.3 else cw - 0.12)))
                pl.add(proto if z is None else f"lamp_{int(spec['h'])}m", p, yaw_of(face), z=z, src=f"rule:{c.id}",
                       group="lamp")
                n += 1
    pol_rep = {"policy": "led"} if led_all else {}
    if led_ways:                                 # ADR 0216b: LED heads on the tender streets only
        known = {_edge_way(e) for e in net.sections}
        pol_rep = {"policy": "led-target", "led_target_ways": len(led_ways),
                   "led_target_stale": sorted(led_ways - known)}
    report["lamps"] = {"osm": n0, "osm_overridden": n_ov, "rule": n, **pol_rep,
                       "support_adjustments": pl.support_moves,
                       "by_family": {k: sum(1 for it in pl.items if it["p"] == k) for k in
                                     sorted({it["p"] for it in pl.items if it["p"].startswith("lamp_")})}}


def bridge_median_lamps(pl, net, report):
    """ADR 0123 (REVIEW s10-0117 P2-1, RING-B): bridge_style `lamps: {side: median, spacing_m, anchor_en}` - the lamps
    of a twin-deck viaduct stand between the decks with two arms (orthophoto of the Andersa viaduct over Rondo
    Biezenstwa: twin-arm columns in the gap every ~32 m; Mapillary 454716650857984 / 2948595898752384 from the deck),
    not one per deck on the outer cap as the one-way rule of lamps() puts them. The rule lamps standing on those decks
    are removed and twin lamps (two `lamp_<h>m` back to back on one base: no new prototype, no extra draw call) are set
    on the inner cap edge of the first deck, at stations spacing_m apart through the point of the deck edge nearest
    to anchor_en (a column read off the orthophoto)."""
    groups = {}
    for c in net.chains:
        if c.meta.get("absorbed") or c.bridge is None or not c.bridge.any():
            continue
        st = bridge_style(c).get("lamps")
        if isinstance(st, dict) and st.get("side") == "median":
            groups.setdefault(json.dumps(st, sort_keys=True), []).append(c)
    out = {"removed": 0, "placed": 0}
    for key, chains in sorted(groups.items()):
        st = json.loads(key)
        chains = sorted(chains, key=lambda c: c.id)
        lead = chains[0]
        srcs = {f"rule:{c.id}" for c in chains}

        def on_deck(it):
            for c in chains:
                if it.get("src") == f"rule:{c.id}":
                    s_, _ = c.line.project(np.array([it["e"], it["n"]]))
                    return bool(c.bridge[c.idx(float(s_))])
            return False
        drop = [it for it in pl.items if it["p"].startswith("lamp_") and it.get("src") in srcs and on_deck(it)]
        if drop:
            ids = {id(it) for it in drop}
            pl.items[:] = [it for it in pl.items if id(it) not in ids]
            gone = {(round(it["e"], 3), round(it["n"], 3)) for it in drop}
            pl.pts["lamp"] = [q for q in pl.pts.get("lamp", []) if (round(float(q[0]), 3), round(float(q[1]), 3)) not in gone]
            out["removed"] += len(drop)
        # the median is on the side of the other deck
        sm = lead.length / 2
        if len(chains) > 1:
            other = np.asarray(chains[1].line.point(chains[1].length / 2), float)
            sm, _ = lead.line.project(other)
            t, nn = lead.line.frame(float(sm))
            sgn = 1.0 if float(np.dot(other - np.asarray(lead.line.point(float(sm)), float), nn)) > 0 else -1.0
        else:
            sgn = 1.0
        sec = lead.section(lead.length / 2, net.sec_list)
        h = int(S.LAMP.get(sec.cls, S.LAMP["GP"])["h"])
        spacing = float(st.get("spacing_m") or S.LAMP.get(sec.cls, S.LAMP["GP"])["spacing"])
        s0 = lead.t_a + 4.0
        if st.get("anchor_en"):
            s0, _ = lead.line.project(np.asarray(st["anchor_en"], float))
        s_lo, s_hi = lead.t_a + 4.0, lead.length - lead.t_b - 4.0
        k0 = int(math.floor((s_lo - s0) / spacing))
        cw = bridge_cap_w(lead)
        for k in range(k0, int((s_hi - s0) / spacing) + 2):
            sx = float(s0 + k * spacing)
            if not (s_lo <= sx <= s_hi) or not lead.bridge[lead.idx(sx)]:
                continue
            hw = float(lead.hw_at(sx))
            p_ = lead.line.offset_point(sx, sgn * (hw + S.KERB_TOP_W + cw - 0.12))
            t, nn = lead.line.frame(sx)
            z = float(lead.crossfall_z(sx, sgn * hw)) + S.BRIDGE_KERB_H
            for f_ in (-1.0, 1.0):
                pl.add(f"lamp_{h}m", p_, yaw_of(np.asarray(nn) * sgn * f_), z=z, src=f"rule:median:{lead.id}", group="lamp")
            out["placed"] += 1
    report["bridge_median_lamps"] = out


# ------------------------------------------------------------------------------------------- signs
SIGN_MAX_TILT_DEG = 1.5   # WORKING_VALUE: subtle real-world post lean (+-1.5 deg)


def sign_wear_params(p, src, road_cls=None, sidewalk=False, allow_u=True):
    """Deterministic per-sign wear, post finish, U-channel flag and +-1.5 deg tilt (0 extra draw calls).

    Returns (tilt_deg_xy, post_wear, plate_wear):
      tilt_deg_xy = [tx, ty] in degrees about world (E, N) with hypot <= SIGN_MAX_TILT_DEG
      post_wear   = [paint_mix, u_channel, post_age, seed]   (0..1 each)
      plate_wear  = [plate_age, dirt, flags, seed]           (0..1 each; flags packs edge-rust + sticker)
    """
    import struct
    key = f"{round(float(p[0]), 2)}:{round(float(p[1]), 2)}:{src}"
    u = [v / 65536.0 for v in struct.unpack(">8H", hashlib.sha1(key.encode("utf-8")).digest()[:16])]
    tx = (u[0] * 2.0 - 1.0) * SIGN_MAX_TILT_DEG
    ty = (u[1] * 2.0 - 1.0) * SIGN_MAX_TILT_DEG
    mag = math.hypot(tx, ty)
    if mag > SIGN_MAX_TILT_DEG - 1e-3:
        k = (SIGN_MAX_TILT_DEG - 1e-3) / mag
        tx *= k
        ty *= k
    painted_share = 0.50 if road_cls in ("L", "D") else 0.40 if road_cls == "Z" else 0.30 if road_cls in ("G", "GP", "S", "A") else 0.35
    paint_mix = 1.0 if u[2] < painted_share else 0.0
    u_channel = 1.0 if (allow_u and road_cls in ("L", "D")) else 0.0
    local = road_cls in ("Z", "L", "D")
    post_age = (0.35 + 0.65 * u[3]) if local else (0.20 + 0.80 * u[3])
    plate_age = (0.35 + 0.65 * u[5]) if local else (0.15 + 0.85 * u[5])
    dirt = (0.15 + 0.35 * u[6]) if sidewalk else (0.30 + 0.65 * u[6])
    has_rust = 1 if (plate_age > 0.42 and ((u[3] + u[6]) % 1.0) < 0.70) else 0
    has_sticker = 1 if u[7] < 0.32 else 0
    flags = {0: 0.0, 1: 0.35, 2: 0.68, 3: 1.0}[has_rust + 2 * has_sticker]
    plate_seed = (u[4] + 0.5 * u[7]) % 1.0
    return (
        [round(tx, 3), round(ty, 3)],
        [round(paint_mix, 3), round(u_channel, 3), round(post_age, 3), round(u[4], 3)],
        [round(plate_age, 3), round(dirt, 3), flags, round(plate_seed, 3)],
    )


def sign_assembly(pl, p, face, plates, src, z=None, sidewalk=False, road_cls=None):
    """Post + plates stacked from the lower edge ([ZNAKI-Z1] Tabela 1.11, Dz.U. 2019 poz. 2311 / 2022 poz. 2377:
    >= 2.00 m off-sidewalk, >= 2.20 m on/over a sidewalk).

    ADR 0337: post top terminates cleanly behind the upper clamp of the topmost plate instead of poking 10 cm above
    diamond (D-1) / upright-triangle (A-8) tips, while staying above the upper clamp (+0.22 * hh + 0.04 m).
    """
    import streetscape.signs as SG
    yaw = yaw_of(face)
    zb = pl.add("sign_post", p, yaw, z=z, sz=1.0, src=src)
    post_item = pl.items[-1]
    tilt_xy, post_wear, plate_wear = sign_wear_params(p, src, road_cls=road_cls, sidewalk=sidewalk)
    post_item["tilt"] = tilt_xy
    post_item["wear"] = post_wear
    zc = zb + (S.SIGN_H_SIDEWALK if sidewalk else S.SIGN_H_MIN)
    centres = []
    top_plate_top = zc
    top_clamp_min = zc
    top_shape = None
    for code in reversed(plates):              # plates listed top first
        shape, _ = SG.face(code)
        if shape == "rect":                    # ADR 0279: D-42 / D-43 boards, T-1 plates under a warning sign
            size = SG.rect_size(code)[1]
        else:
            size = S.SIGN_SIZE["triangle" if shape == "triangle_up" else shape] * (
                math.sqrt(3) / 2 if shape in ("triangle", "triangle_up") else 1.0)
        zcen = zc + size / 2
        if shape == "triangle":                # inverted triangle: centroid 1/3 from the top edge
            zcen = zc + 2 * size / 3
        elif shape == "triangle_up":           # upright triangle (A-8): centroid 1/3 from the bottom edge
            zcen = zc + size / 3
        width = SG.rect_size(code)[0] if shape == "rect" else S.SIGN_SIZE[
            "triangle" if shape == "triangle_up" else shape]
        centres.append((code, zcen, width, size, zcen - zc))
        top_plate_top = zc + size
        top_clamp_min = zcen + 0.22 * size + 0.04
        top_shape = shape
        zc += size + 0.05
    # Pointed tops (diamond D-1, upright triangle A-8/A-9/A-10) narrow to a vertex: inset 14 cm so the Ø60 mm tube
    # never sticks out past the edges; flat/round tops inset 4 cm flush behind the plate rim.
    top_inset = 0.14 if top_shape in ("diamond", "triangle_up") else 0.04
    post_top = max(top_clamp_min, top_plate_top - top_inset)
    post_item["sz"] = round(max(post_top - zb, 0.5), 3)
    fitted = []
    for idx, (code, zcen, width, height, bottom) in enumerate(centres):
        pl.add(f"plate_{code}", p, yaw, z=zcen, src=src)
        it = pl.items[-1]
        it["tilt"] = tilt_xy
        it["pivot_dy"] = round(zcen - zb, 3)
        fitted.append((it, width, height, bottom))
        if idx == 0:
            it["wear"] = plate_wear
        else:
            pw = list(plate_wear)
            pw[3] = round((pw[3] + 0.37 * idx) % 1.0, 3)
            it["wear"] = pw
    pl.sign_assemblies.append((post_item, fitted))
    return [c for c, *_ in centres]


def junction_signs(pl, net, juncs, ctx_points, report, codes):
    cnt = {}

    def put(arm, plates, src, extra=None):
        d = arm.chain.t_a if arm.end == "a" else arm.chain.t_b
        d = d + 3.0
        if d > arm.L - 2:
            return
        c = arm.chain
        s = float(arm.s(d))
        side = "L" if arm.end == "a" else "R"         # right of inbound traffic = left of outward direction
        kind, h, w, ext = side_surface_offset(c, side, s)
        off = S.KERB_TOP_W + S.SIGN_LATERAL if kind != RURAL else ext + 0.5
        p = arm.gutter(d, +1, extra=off if extra is None else extra)
        face = arm.direction(d)
        if hasattr(pl, "priority") and plates[0] in ("A-7", "B-20"):
            site = pl.priority.find(pl, c, s, -1 if arm.end == "a" else 1, src)
            if site is None:
                return
            p, face, w, s = site
            j.priority_distances = getattr(j, "priority_distances", {})
            j.priority_distances[j.arms.index(arm)] = abs(s - arm.s(0))
        if pl.near("sign", p, 1.5):
            return
        z = None
        if c.bridge[c.idx(s)]:
            return
        for cd in sign_assembly(pl, p, face, plates, src, z=z, sidewalk=w > 0.5, road_cls=arm.cls(net.sec_list)):
            codes.add(cd)
            cnt[cd] = cnt.get(cd, 0) + 1
        pl.pts.setdefault("sign", []).append((p[0], p[1]))
        return True

    pts = {}
    for q in ctx_points:
        pts.setdefault(q["kind"], []).append(np.array([q["e"], q["n"]]))
    for j in juncs:
        inb = [a for a in j.arms if a.inbound_dirn() >= 0 and not a.is_ring()]
        if j.roundabout:
            for a in inb:
                put(a, ["A-7", "C-12"], f"rule:roundabout:{j.id}")
            continue
        if j.signalized:
            continue
        ranks = [RANK[a.cls(net.sec_list)] for a in j.arms]
        best = min(ranks)
        ctr = j.center if j.center is not None else np.mean([net.nodes[n]["xy"] for n in j.nodes], axis=0)
        give = any(np.hypot(*(q - ctr)) < 25 for q in pts.get("highway=give_way", []))
        for a in inb:
            cls = a.cls(net.sec_list)
            r = RANK[cls]
            stop = stop_on_approach(j, a, best < r < RANK["D"])
            if stop or (r > best and (cls in ("Z", "L", "G") or (give and r < RANK["D"]))):
                code = "B-20" if stop else "A-7"
                if put(a, [code], f"rule:minor:{j.id}"):
                    # ADR 0279 P1: built_up.advance_signs adds A-7 + T-1 / "Stop" 150-300 m before (v > 60 km/h)
                    j.minor_signs = list(getattr(j, "minor_signs", None) or []) + [(j.arms.index(a), code)]
            elif r == best and best <= RANK["Z"] and max(ranks) > best and max(ranks) < 6:
                put(a, ["D-1"], f"rule:major:{j.id}")
    report["junction_signs"] = cnt


def zone_entries(net):
    # At a junction require a non-zone approach. No entrances at dead ends or tile cuts.
    outside = set()
    for c in net.chains:
        if c.meta.get("absorbed"):
            continue
        for node, i in ((c.node_a, 0), (c.node_b, -1)):
            if net.sec_list[c.sec_idx[i]].highway != "living_street":
                outside.add(node)
    for c in net.chains:
        if c.meta.get("absorbed") or c.roundabout:
            continue
        zone = np.array([net.sec_list[i].highway == "living_street" for i in c.sec_idx])
        for dn, node in ((1, c.node_a), (-1, c.node_b)):
            prev = node not in outside
            for i in range(len(zone))[::dn]:
                if zone[i] and not prev:
                    start = max(c.line.s[i], c.t_a) if dn > 0 else min(c.line.s[i], c.length - c.t_b)
                    s = start + dn * 3.0  # WORKING_VALUE setback from junction trim
                    if c.t_a < s < c.length - c.t_b and zone[c.idx(s)] and c.dirn[c.idx(s)] * dn >= 0:
                        yield c, dn, s
                prev = zone[i]


def speed_signs(pl, net, report, codes):
    n = 0
    for c in net.chains:
        if c.meta.get("absorbed") or c.roundabout or c.length < 80:
            continue
        dirs = [1] if (c.dirn > 0).mean() >= 0.5 else [-1] if (c.dirn < 0).mean() >= 0.5 else [1, -1]
        for dn in dirs:
            s = (c.t_a + S.SPEED_SIGN_AFTER_JUNCTION) if dn > 0 else (c.length - c.t_b - S.SPEED_SIGN_AFTER_JUNCTION)
            if not (0 < s < c.length) or c.bridge[c.idx(s)]:
                continue
            # the limit of the section the sign stands on (a chain spans several OSM ways: MA-007 showed 90 where
            # the way under the sign has maxspeed=70)
            sec = c.section(s, net.sec_list)
            # Chain construction and oneway=-1 normalization can each reverse the source way.
            reversed_way = bool(c.meta["rev"][c.idx(s)]) != sec.source_reversed
            forward = (dn > 0) != reversed_way
            v = sec.maxspeed_forward if forward else sec.maxspeed_backward
            if v is None:
                v = sec.maxspeed
            # Authored speed fallbacks restore a statutory limit; they are not evidence of a posted B-33.
            if sec.highway == "living_street" and v == 20:
                continue
            if not v or int(v) == 50 or sec.maxspeed_src == "authored_override":
                continue
            side = "R" if dn > 0 else "L"
            sgn = -1.0 if side == "R" else 1.0
            kind, h, w, ext = side_surface_offset(c, side, s)
            off = float(c.hw_at(s)) + (S.KERB_TOP_W + S.SIGN_LATERAL if kind != RURAL else ext + 0.5)
            p = c.line.offset_point(s, sgn * off)
            t, _ = c.line.frame(s)
            code = f"B-33_{int(v)}"
            sign_assembly(pl, p, -t * dn, [code], f"rule:maxspeed:{c.id}", sidewalk=w > 0.5,
                          road_cls=sec.cls)
            codes.add(code)
            n += 1
    for c, dn, s in zone_entries(net):
        kind, _, w, ext = side_surface_offset(c, "R" if dn > 0 else "L", s)
        off = float(c.hw_at(s)) + (S.KERB_TOP_W + S.SIGN_LATERAL if kind != RURAL else ext + 0.5)
        p = c.line.offset_point(s, -dn * off)
        t, _ = c.line.frame(s)
        sign_assembly(pl, p, -t * dn, ["D-40"], f"rule:zone:{c.id}:{s}", sidewalk=w > 0.5,
                      road_cls=c.section(s, net.sec_list).cls)
        codes.add("D-40")
        n += 1
    report["speed_signs"] = n


def nearest_chain(net, p, maxd=25.0):
    best = None
    for c in net.chains:
        lo, hi = c.line.p.min(0) - maxd, c.line.p.max(0) + maxd
        if not (lo[0] <= p[0] <= hi[0] and lo[1] <= p[1] <= hi[1]):
            continue
        s, lat = c.line.project(np.asarray(p, float))
        d = abs(lat) - float(c.hw_at(s))
        if d < maxd and (best is None or d < best[0]):
            best = (d, c, s, lat)
    return best


# ADR 0326: an OSM gate node belongs to the way it sits on. Only a node that lies on a modelled carriageway
# (|lat| <= hw + GATE_ON_CARRIAGEWAY_TOL_M) is turned across that carriageway; a node beside it is on a side way
# that is not in the road net (track / driveway / service, e.g. Maczka osm:node/13072640312 on track
# way/1422488642, ~5 m outside the edge) and stays at its own position, spanning the side way, which meets the
# road roughly at a right angle, i.e. parallel to the road. Before ADR 0326 any gate within 6 m of the EDGE was
# snapped onto the centreline of the nearest road and closed it (build #4, P1).
GATE_ON_CARRIAGEWAY_TOL_M = 1.0
GATE_SPAN_M = {"sliding_gate": (-4.2, 4.2), "lift_gate": (0.0, 5.2)}   # local x extent of props.sliding_gate/lift_gate
GATE_CLEAR_M = 0.3


def _gate_span_points(proto, p, yaw, step=0.5):
    x0, x1 = GATE_SPAN_M[proto]
    xs = np.linspace(x0, x1, max(2, int(math.ceil((x1 - x0) / step)) + 1))
    d = np.array([math.cos(yaw), math.sin(yaw)])
    return np.asarray(p, float)[None, :] + xs[:, None] * d[None, :]


def gate_on_foreign_carriageway(net, proto, p, yaw, host=None):
    """True when the gate's span enters a carriageway (+GATE_CLEAR_M) of any chain other than its host."""
    for P in _gate_span_points(proto, p, yaw):
        for c in net.chains:
            if c is host:
                continue
            lo, hi = c.line.p.min(0) - 30.0, c.line.p.max(0) + 30.0
            if not (lo[0] <= P[0] <= hi[0] and lo[1] <= P[1] <= hi[1]):
                continue
            s, lat = c.line.project(P)
            if 0.0 < s < c.length and abs(lat) < float(c.hw_at(s)) + GATE_CLEAR_M:
                return True
    return False


def gate_pose(net, proto, q):
    """(p, yaw) of an OSM gate node, or None when it cannot stand without closing a road (ADR 0326)."""
    q = np.asarray(q, float)
    hit = nearest_chain(net, q, 6.0)
    host = None
    if hit is None:
        p, yaw = q, 0.0
    else:
        _, c, s, lat = hit
        tt, nn = c.line.frame(s)
        hw = float(c.hw_at(s))
        if abs(lat) <= hw + GATE_ON_CARRIAGEWAY_TOL_M:          # the gate is on this carriageway's own way
            host = c
            yaw = math.atan2(nn[1], nn[0])                      # local +x -> chain left normal (across)
            p = c.line.offset_point(s, -(hw + 0.5)) if proto == "lift_gate" else c.line.offset_point(s, 0.0)
        else:                                                    # side way: keep the node, span parallel to road
            p = q
            yaw = math.atan2(tt[1], tt[0])
            if proto == "lift_gate":                             # boom (x 0..5.2 m) centred on the node
                p = q - 2.6 * np.array([math.cos(yaw), math.sin(yaw)])
    if gate_on_foreign_carriageway(net, proto, p, yaw, host):
        return None
    return p, yaw


def crossing_signs(pl, net, ctx_points, report, codes):
    n = 0
    for q in ctx_points:
        if q["kind"] != "highway=crossing" or q.get("crossing") in ("unmarked", "no", "traffic_signals") \
                or q.get("crossing") == "uncontrolled" and False:
            continue
        hit = nearest_chain(net, (q["e"], q["n"]), 3.0)
        if not hit:
            continue
        _, c, s, _ = hit
        if c.roundabout or c.bridge[c.idx(s)]:
            continue
        hw = float(c.hw_at(s))
        t, _ = c.line.frame(s)
        dirs = [1] if (c.dirn > 0).mean() >= 0.5 else [-1] if (c.dirn < 0).mean() >= 0.5 else [1, -1]
        for dn in dirs:
            side = "R" if dn > 0 else "L"
            sgn = -1.0 if side == "R" else 1.0
            ss = s - dn * (S.P10_WIDTH / 2 + 0.5)
            kind, h, w, ext = side_surface_offset(c, side, ss)
            p = c.line.offset_point(ss, sgn * (hw + S.KERB_TOP_W + S.SIGN_LATERAL))
            if pl.near("sign", p, 1.0):
                continue
            sign_assembly(pl, p, -t * dn, ["D-6"], f"osm:node/{q['osm_node']}", sidewalk=w > 0.5,
                          road_cls=c.section(float(np.clip(ss, 0.5, c.length - 0.5)), net.sec_list).cls)
            pl.pts.setdefault("sign", []).append((p[0], p[1]))
            codes.add("D-6")
            n += 1
    report["crossing_signs"] = n


def direction_boards(pl, net, graph_attrs, report, boards):
    """Schematic E-2 boards at the start of *_link chains with a destination tag."""
    import streetscape.signs as SG
    n = 0
    for c in net.chains:
        if c.meta.get("absorbed"):
            continue
        fwd = (c.dirn > 0).mean() >= 0.5
        entry = c.node_a if fwd else c.node_b
        if net.nodes[entry]["boundary"]:
            continue                        # an OSM way cut by the tile seam is already signed at its actual start
        start = c.t_a + 1 if fwd else c.length - c.t_b - 1
        sec = c.section(start, net.sec_list)
        if not sec.highway.endswith("_link") or not sec.oneway:
            continue
        a = graph_attrs.get(sec.edge_id, {})
        dest = (a.get("destination") or {}).get("v")
        if not dest:
            continue
        refs = SG.direction_refs(a)
        s = c.t_a + 6 if fwd else c.length - c.t_b - 6
        if not (0 < s < c.length):
            continue
        dn = 1 if fwd else -1
        sgn = -1.0 if fwd else 1.0
        hw = float(c.hw_at(s))
        side = "R" if fwd else "L"
        kind, h, w, ext = side_surface_offset(c, side, s)
        t, _ = c.line.frame(s)
        key = f"E-2_{_h(dest + ';'.join(refs)) % 100000:05d}"
        from . import brand_filter as BF
        names, _dropped = BF.neutral_destinations([x.strip() for x in dest.split(";") if x.strip()])
        if not names:                       # ADR 0236: no company / brand on a board (as signs_route._arm_label)
            continue
        if key not in boards:
            im, wm, hm = SG.direction_board(names, refs, green=bool(refs))
            boards[key] = (round(wm, 3), round(hm, 3), im)
        wm, hm, _ = boards[key]
        # ADR 0236: the boards have the norm's letter size now (wider): the board edge keeps >= 0.50 m from the
        # carriageway edge (pkt 1.5.3 of Dz.U. 2019 poz. 2311 zał. 1)
        clear = max(1.2, wm / 2 + 0.5)
        p = c.line.offset_point(s, sgn * (hw + (S.KERB_TOP_W + clear if kind != RURAL else ext + clear - 0.2)))
        bsrc = f"rule:destination:{c.id}"
        z = pl.add("sign_post", p - t * dn * 0 + np.array([0, 0]), yaw_of(-t * dn), sz=S.SIGN_H_MIN + hm, src=bsrc)
        tilt_xy, post_wear, plate_wear = sign_wear_params(p, bsrc, road_cls=sec.cls, sidewalk=w > 0.5, allow_u=False)
        pl.items[-1]["tilt"] = tilt_xy
        pl.items[-1]["wear"] = post_wear
        pl.add(f"board_{key}", p, yaw_of(-t * dn), z=z + S.SIGN_H_MIN + hm / 2, src=bsrc)
        pl.items[-1]["tilt"] = tilt_xy
        pl.items[-1]["pivot_dy"] = round(S.SIGN_H_MIN + hm / 2, 3)
        pl.items[-1]["wear"] = plate_wear
        n += 1
    report["direction_boards"] = n


# ------------------------------------------------------------------------------------------- signals
def signals(pl, net, juncs, report):
    n = 0
    for j in juncs:
        emerg = getattr(j, "emergency_signals", False)
        if not (j.signalized or emerg):
            continue
        for k, a in enumerate(j.arms):
            if a.inbound_dirn() < 0 or a.is_ring():
                continue
            if emerg and a.cls(net.sec_list) in ("D",):
                continue                    # emergency signals face the main road, not the fire-station exit

            d = (a.chain.t_a if a.end == "a" else a.chain.t_b) + S.SIGNAL_AFTER_TRIM
            if d > a.L - 1:
                continue
            c = a.chain
            s = float(a.s(d))
            if c.bridge[c.idx(s)]:
                continue
            p = a.gutter(d, +1, extra=S.KERB_TOP_W + 0.6)
            face = a.direction(d)
            lit = "red" if (_h(j.id) + k) % 2 == 0 else "green"
            if emerg:
                lit = "off"                 # traffic_signals=emergency: dark at rest (ADR 0074)
            sec = c.section(s, net.sec_list)
            lanes_in = S.signal_lanes_in(sec, a.end)
            right = np.array([face[1], -face[0]])                # from the right kerb toward the carriageway
            if S.signal_overhead(sec, a.end, emerg):
                z = pl.add_signal_mast("signal_mast", p, right, face, [p + right * 5.0], lit, f"rule:signal:{j.id}")
            else:
                z = pl.add("signal_pole", p, yaw_of(face), src=f"rule:signal:{j.id}")
            pl.add(f"signal_head_side_{lit}", p + face * S.SIGNAL_HEAD_FWD, yaw_of(face), z=z + 2.9, src=f"rule:signal:{j.id}")
            # repeater on the left (median kerb) of one-way approaches with >= 2 lanes, as on the Andersa / Maczka
            # photos (S-1 repeated on the left side; Dz.U. 2019 poz. 2311 zał. 3 - paragraph UNVERIFIED, not re-read)
            if sec.oneway and lanes_in >= 2:
                pL = a.gutter(d, -1, extra=S.KERB_TOP_W + 0.6)
                zl = pl.add("signal_pole", pL, yaw_of(face), src=f"rule:signal:{j.id}:left")
                pl.add(f"signal_head_side_{lit}", pL + face * S.SIGNAL_HEAD_FWD, yaw_of(face), z=zl + 2.9, src=f"rule:signal:{j.id}:left")
                rep_left = report.setdefault("signal_repeaters_left", 0)
                report["signal_repeaters_left"] = rep_left + 1
            n += 1
    report["signal_approaches"] = n


# ------------------------------------------------------------------------------------------- misc points
# ADR 0162: BKM shelter lengths in the proportion of the 2020 order (research G5, Zał. 8: 80 shelters = 44 of 3
# modules, 29 of 2, 7 of 4 -> 55 / 36 / 9 %, SOURCED; which stop has which length is not in the data: a stable hash of
# the stop position picks it). The older graphite shelters (G5-020, Commons, ul. Lipowa): share WORKING_VALUE.
SHELTER_LENGTH_SHARE = (("bus_shelter", 44), ("bus_shelter_5m", 29), ("bus_shelter_9m", 7))
SHELTER_BLACK_SHARE = 0.15


# ADR 0162 d. props-fix-s24: rural steel shelter colours (opt-in per region, `facade_rules: rural_shelters: true`): graphite / green /
# brown / galvanised. Shares WORKING_VALUE (village shelters on Commons and owner frames of DK65; no inventory).
RURAL_SHELTER_SHARE = (("bus_shelter_rural", 12), ("bus_shelter_rural_green", 34), ("bus_shelter_rural_brown", 20),
                       ("bus_shelter_rural_galv", 34))


def rural_shelters_enabled(overrides):
    return any(o.get("kind") == "facade_rules" and o.get("rural_shelters") for o in overrides or [])


def shelter_variant(q, rural=False):
    """Prototype of the shelter at stop position q (region-local E, N): deterministic, survives a re-import.
    rural (ADR 0162 d. props-fix-s24): a steel village shelter instead of the BKM one."""
    key = f"{float(q[0]):.0f},{float(q[1]):.0f}"
    if rural:
        total = sum(w for _, w in RURAL_SHELTER_SHARE)
        u = _h(key + ":rural") % total
        for name, w in RURAL_SHELTER_SHARE:
            if u < w:
                return name
            u -= w
    if _h(key + ":black") % 1000 < SHELTER_BLACK_SHARE * 1000:
        return "bus_shelter_black"
    total = sum(w for _, w in SHELTER_LENGTH_SHARE)
    u = _h(key + ":len") % total
    for name, w in SHELTER_LENGTH_SHARE:
        if u < w:
            return name
        u -= w
    return "bus_shelter"


def misc_points(pl, net, src, origin, report, codes, overrides=None):
    cnt = {}
    rural_shelters = rural_shelters_enabled(overrides)
    stop_rules = [o for o in overrides or [] if o.get("kind") == "bus_stop_rules"]
    respect_shelter_no = any(o.get("respect_shelter_no") for o in stop_rules)
    # B-042: shelter_variant_by_node maps OSM node IDs (numeric or quoted YAML keys) to existing props.
    shelter_by_node = {}
    for rule in stop_rules:
        for key, model in rule.get("shelter_variant_by_node", {}).items():
            node_id = int(key)
            if model not in PP.SHELTER_MODULES and model not in PP.RURAL_SHELTERS and model != "bus_shelter_black":
                raise ValueError(f"Unknown shelter variant {model!r} for OSM node {node_id}")
            shelter_by_node[node_id] = model
    authored_gates = {int(o["osm_node"]) for o in overrides or [] if o.get("kind") == "open_sliding_gate"}
    # JSON-safe source metadata only. Actual road/whole-footprint validation happens before decal emission.
    report["bus_stop_wear_candidates"] = [
        {"osm_node": nd["osm_node"], "ref": nd["tags"].get("ref"), "bus": nd["tags"].get("bus"),
         "local_en": (np.asarray(nd["geometry"]["coordinates"], float) - origin).tolist(),
         "half_m": (src["bbox"][2] - src["bbox"][0]) * .5}
        for nd in src["osm"]["nodes"] if nd["tags"].get("public_transport") == "stop_position"
    ]
    stops = [(np.asarray(nd["geometry"]["coordinates"]) - origin, nd) for nd in src["osm"]["nodes"]
             if nd["tags"].get("highway") == "bus_stop"]
    for f in src["bdot10k"]["OT_OIKM_P"]:
        q = np.asarray(f["geometry"]["coordinates"]) - origin
        if all(np.hypot(*(q - s)) > 30 for s, _ in stops):
            stops.append((q, None))
    for q, node in stops:
        hit = nearest_chain(net, q, 20.0)
        if not hit:
            continue
        _, c, s, lat = hit
        sgn = 1.0 if lat > 0 else -1.0
        side = "L" if sgn > 0 else "R"
        kind, h, w, ext = side_surface_offset(c, side, s)
        hw = float(c.hw_at(s))
        t, nn = c.line.frame(s)
        p = c.line.offset_point(s, sgn * (hw + max(ext, 2.2) + 1.0))
        proto = shelter_variant(q, rural_shelters)
        if respect_shelter_no and node is not None and node["tags"].get("shelter") == "no":
            # B-042: OSM confirms the stop and explicitly rules out the roof. Keep D-15 facing approaching buses.
            source = f"bus_stop:osm:node/{node['osm_node']}"
            codes.update(sign_assembly(pl, p, t * sgn, ["D-15"], source, sidewalk=w > 0.5))
            report.setdefault("bus_stops_without_shelter", []).append(node["osm_node"])
        else:
            # ADR 0162: D-15 is built into the shelter rack.
            if node is not None and shelter_by_node:
                proto = shelter_by_node.get(int(node["osm_node"]), proto)
            pl.add(proto, p, yaw_of(-nn * sgn), src="bus_stop")
            cnt[proto] = cnt.get(proto, 0) + 1
        half = (PP.RURAL_SHELTER_HALF_M if proto in PP.RURAL_SHELTERS
                else PP.SHELTER_MODULES.get(proto, 3) * PP.SHELTER_MODULE_M / 2 + PP.SHELTER_SIDE_OVERHANG_M)
        pb = c.line.offset_point(s + (half + 0.6) * (1 if _h(f"{q[0]:.1f},{q[1]:.1f}:bin") % 2 else -1),
                                 sgn * (hw + max(ext, 2.2) + 0.4))
        pl.add("waste_bin", pb, yaw_of(-nn * sgn), src="bus_stop:bin")
        cnt["bus_stop"] = cnt.get("bus_stop", 0) + 1
    for nd in src["osm"]["nodes"]:
        t = nd["tags"]
        q = np.asarray(nd["geometry"]["coordinates"]) - origin
        proto = None
        if t.get("barrier") == "lift_gate":
            proto = "lift_gate"
        elif t.get("barrier") in ("gate", "sliding_gate", "swing_gate"):
            proto = "sliding_gate"
        elif t.get("barrier") == "cycle_barrier" or t.get("bollard") == "hoop":
            proto = "bollard_hoop"
        elif t.get("barrier") == "bollard":
            proto = "bollard"
        elif t.get("amenity") == "bench":
            proto = "bench"
        elif t.get("amenity") == "waste_basket":
            proto = "waste_bin"
        elif t.get("man_made") == "street_cabinet":
            proto = {"gas": "street_cabinet_gas", "telecom": "street_cabinet_telecom"}.get(
                t.get("street_cabinet"), "street_cabinet")
        elif t.get("emergency") == "fire_hydrant" and t.get("fire_hydrant:type") == "pillar":
            proto = "fire_hydrant"
        elif t.get("amenity") == "bicycle_parking" and t.get("bicycle_parking") == "stands":
            proto = "bike_rack"
        if not proto:
            continue
        yaw = 0.0
        p = q
        if proto in ("lift_gate", "sliding_gate"):
            if int(nd["osm_node"]) in authored_gates:
                continue
            pose = gate_pose(net, proto, q)
            if pose is None:
                report.setdefault("gates_dropped_on_carriageway", []).append(nd["osm_node"])
                continue
            p, yaw = pose
        # Mapped individual racks can stand closer than the general point deduplication radius.
        if pl.near(proto, p, 0.1 if proto == "bike_rack" else 3.0):
            continue
        pl.add(proto, p, yaw, src=f"osm:node/{nd['osm_node']}", group=proto)
        cnt[proto] = cnt.get(proto, 0) + 1
    place_mapped_power_supports(pl, src, origin, cnt=cnt)
    report["points"] = cnt


# ------------------------------------------------------------------------------------------- linear
class Lin:
    def __init__(self, buf, zsurf):
        self.buf, self.zsurf = buf, zsurf

    def z(self, P):
        return self.zsurf(P[:, 0], P[:, 1])

    def dens(self, line, step):
        L = line.length
        n = max(1, int(math.ceil(L / step)))
        P = np.array([line.interpolate(L * k / n).coords[0] for k in range(n + 1)])
        return P

    def ribbon(self, mat, P, zb, zt, offset=0.0, src="", both=True, collision=None):
        """Vertical strip along P from zb to zt (arrays), both faces."""
        d = np.gradient(P, axis=0)
        d /= np.maximum(np.hypot(d[:, 0], d[:, 1]), 1e-9)[:, None]
        nrm = np.column_stack([-d[:, 1], d[:, 0]])
        Q = P + nrm * offset
        s = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(Q, axis=0).T))])
        n = len(Q)
        V = np.concatenate([np.column_stack([Q, zb]), np.column_stack([Q, zt])])
        UV = np.column_stack([np.tile(s, 2), np.concatenate([zb - zb, zt - zb])])
        T = [(k, k + 1, n + k + 1) for k in range(n - 1)] + [(k, n + k + 1, n + k) for k in range(n - 1)]
        T = np.array(T)
        self.buf.add("furniture", mat, V, UV, T, src=src)
        if both:
            self.buf.add("furniture", mat, V, UV, T[:, [0, 2, 1]], src=src)
        if collision:
            self.buf.add("collision", collision, V, UV, np.concatenate([T, T[:, [0, 2, 1]]]), src=src)

    def slab(self, mat, P, zb, zt, thick, src="", collision=None):
        # right face (offset -t/2) keeps the ribbon winding (faces right), the left face is flipped; the top faces up
        # only (nobody sees its underside). Before v3 both sides had the same winding -> see-through from one side.
        self.ribbon(mat, P, zb, zt, -thick / 2, src, both=False, collision=None)
        self.ribbon(mat, P[::-1], zb[::-1] if np.ndim(zb) else zb, zt[::-1] if np.ndim(zt) else zt, -thick / 2, src,
                    both=False, collision=None)
        d = np.gradient(P, axis=0)
        d /= np.maximum(np.hypot(d[:, 0], d[:, 1]), 1e-9)[:, None]
        nrm = np.column_stack([-d[:, 1], d[:, 0]])
        A, B = P - nrm * thick / 2, P + nrm * thick / 2
        n = len(P)
        V = np.concatenate([np.column_stack([A, zt]), np.column_stack([B, zt])])
        T = np.array([(k, k + 1, n + k + 1) for k in range(n - 1)] + [(k, n + k + 1, n + k) for k in range(n - 1)])
        self.buf.add("furniture", mat, V, V[:, :2], T, src=src)
        if collision:
            self.ribbon(collision, P, zb, zt, 0.0, src, both=False, collision=None)
            self.buf.parts[-1].layer = "collision"

    def posts(self, mat, P, spacing, w, d, h, zb=None, src="", ground_feet=False, end_post_min=None, top=True):
        """Box posts (4 sides + top; top=False: open top - the panel fence's 60 x 40 mm profile at 2.08 m is seen
        edge-on from the cab and costs 2 of its 10 triangles, budget wave 11)."""
        line = LineString(P)
        L = line.length
        ss = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(P, axis=0).T))]) if spacing is None else np.arange(0, L + 1e-6, spacing)
        if spacing is not None and end_post_min is not None and len(ss) and L - ss[-1] > end_post_min:
            ss = np.append(ss, L)       # c-p2-s23: the run ends on a post (see noise_wall)
        Q = np.asarray(P) if spacing is None else np.array([line.interpolate(s).coords[0] for s in ss])
        if len(Q) < 1:
            return
        Z = self.z(Q) if zb is None else np.interp(ss, np.concatenate([[0], np.cumsum(np.hypot(*np.diff(P, axis=0).T))]), zb)
        dd = np.gradient(Q, axis=0) if len(Q) > 1 else np.array([[1.0, 0.0]])
        dd /= np.maximum(np.hypot(dd[:, 0], dd[:, 1]), 1e-9)[:, None]
        Vs, Ts = [], []
        for q, z, ground, t in zip(Q, Z, self.z(Q) if ground_feet else Z, dd):
            nn = np.array([-t[1], t[0]])
            c = [q[0], q[1], (ground - 0.3 + z + h) / 2]
            hx, hy, hz = t * w / 2, nn * d / 2, (z + h - ground + 0.3) / 2
            P8 = [np.array(c) + np.append(sx * hx + sy * hy, sz * hz) for sz in (-1, 1) for sy in (-1, 1) for sx in (-1, 1)]
            faces = [(4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)][0 if top else 1:]
            base = len(Vs)
            Vs += P8
            for f in faces:
                Ts += [(base + f[0], base + f[1], base + f[2]), (base + f[0], base + f[2], base + f[3])]
        V = np.array(Vs)
        self.buf.add("furniture", mat, V, V[:, :2], np.array(Ts), src=src)


def cut_by(line, poly):
    if poly is None or poly.is_empty:
        return [line]
    g = line.difference(poly)
    return [p for p in getattr(g, "geoms", [g]) if p.geom_type == "LineString" and p.length > 1.0]


_cut_by = cut_by


def concrete_fence(lin, line, key, style_key):
    """Prefabricated concrete fence (ADR 0081, typical plot fence of the Bialystok industrial area): bays of
    S.CONCRETE_FENCE_POST between H-posts; every bay is level and steps at the posts with the ground (the plates are
    cast flat, nobody rakes them), four stacked 0.5 m plates or one framed panel per bay from the fence_concrete atlas
    (UV0 = atlas metres, facade_atlas.fence_uv), a different cast on the two faces, posts 12 x 14 cm standing 8 cm
    above the plates. One fence = one style; sprayed / painted-over bays stay rare (1 in ~7). Returns the bay count."""
    L = line.length
    nb = max(1, int(round(L / S.CONCRETE_FENCE_POST)))
    Q = np.array([line.interpolate(L * k / nb).coords[0] for k in range(nb + 1)])
    Zg = lin.z(Q)
    style = "frame" if _h(style_key + ":style") % 10 < 3 else "plate"
    nv = FA.FENCE_VARIANTS[style]
    marked = {"plate": (1, 5, 6), "frame": (3,)}[style]
    H, T2 = S.CONCRETE_FENCE_H, 0.025
    Vs, UVs, Ts, Cv = [], [], [], []

    def quad(P4, uv):
        b = len(Vs)
        Vs.extend(P4)
        UVs.extend(uv)
        Ts.extend([(b, b + 1, b + 2), (b, b + 2, b + 3)])

    pu, pv, pw, ph = FA.fence_post_uv()
    tops = []
    for i in range(nb):
        q0, q1 = Q[i], Q[i + 1]
        t = (q1 - q0) / max(np.hypot(*(q1 - q0)), 1e-6)
        nn = np.array([-t[1], t[0]])
        zb = min(Zg[i], Zg[i + 1]) - 0.05
        zt = zb + H
        tops.append(zt)
        for side in (1, -1):
            v_ = (_h(f"{key}:{i}:{side}") >> 3) % nv
            if v_ in marked and _h(f"{key}:{i}:{side}:m") % 7:
                v_ = [x for x in range(nv) if x not in marked][_h(f"{key}:{i}:{side}:p") % (nv - len(marked))]
            u0, v0, w, h = FA.fence_uv(style, v_)
            o = nn * T2 * side
            A_, B_ = (q0, q1) if side < 0 else (q1, q0)             # CCW seen from the side the face looks at
            quad([[A_[0] + o[0], A_[1] + o[1], zb], [B_[0] + o[0], B_[1] + o[1], zb],
                  [B_[0] + o[0], B_[1] + o[1], zt], [A_[0] + o[0], A_[1] + o[1], zt]],
                 [[u0, v0], [u0 + w, v0], [u0 + w, v0 + h], [u0, v0 + h]])
        o = nn * T2                                                    # top edge of the upper plate
        quad([[q0[0] - o[0], q0[1] - o[1], zt], [q1[0] - o[0], q1[1] - o[1], zt],
              [q1[0] + o[0], q1[1] + o[1], zt], [q0[0] + o[0], q0[1] + o[1], zt]],
             [[pu + 0.02, pv + 0.1], [pu + 0.02, pv + 1.9], [pu + 0.07, pv + 1.9], [pu + 0.07, pv + 0.1]])
        Cv.append([[q0[0], q0[1], zb - 0.3], [q1[0], q1[1], zb - 0.3], [q1[0], q1[1], zt], [q0[0], q0[1], zt]])
    for i in range(nb + 1):                                            # H-posts
        q = Q[i]
        t = Q[min(i + 1, nb)] - Q[max(i - 1, 0)]
        t = t / max(np.hypot(*t), 1e-6)
        nn = np.array([-t[1], t[0]])
        z0 = Zg[i] - 0.3
        z1 = max(tops[max(i - 1, 0)], tops[min(i, nb - 1)]) + 0.08
        hx, hy = t * 0.06, nn * 0.07
        c = [q + sx * hx + sy * hy for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1))]
        vv = ph * min(1.0, (z1 - z0) / 2.4)
        for j in range(4):
            a_, b_ = c[j], c[(j + 1) % 4]
            uu = pu + 0.02 + 0.07 * j
            quad([[a_[0], a_[1], z0], [b_[0], b_[1], z0], [b_[0], b_[1], z1], [a_[0], a_[1], z1]],
                 [[uu, pv], [uu + 0.06, pv], [uu + 0.06, pv + vv], [uu, pv + vv]])
        quad([[c[0][0], c[0][1], z1], [c[1][0], c[1][1], z1], [c[2][0], c[2][1], z1], [c[3][0], c[3][1], z1]],
             [[pu + 0.05, pv + 1.0], [pu + 0.15, pv + 1.0], [pu + 0.15, pv + 1.1], [pu + 0.05, pv + 1.1]])
    T = np.array(Ts)
    lin.buf.add("furniture", "concrete_fence", np.array(Vs, float), np.array(UVs, float), T, src=key)
    CV = np.array(Cv, float).reshape(-1, 3)
    CT = np.array([(4 * k + j[0], 4 * k + j[1], 4 * k + j[2]) for k in range(nb) for j in ((0, 1, 2), (0, 2, 3), (0, 2, 1), (0, 3, 2))])
    lin.buf.add("collision", "collision_fence", CV, CV[:, :2], CT, src=key)
    return nb


class PanelPlinthDetail:
    """Furniture-only COLOR_0 contract; no new material, and no changes to Lin/barrier helpers.

    B=64/255, A=128/255 mark our concrete boards. R is a per-bay scan phase;
    G encodes height above the sampled ground + 0.25 m. UNorm8 survives mobile mesh packing.
    Unmarked concrete (gates/noise walls) keeps the old shader path.
    """
    def __init__(self, lin, phase):
        self.lin, self.phase = lin, phase

    def add(self, layer, mat, V, UV, T, **kwargs):
        assert layer == "furniture" and mat == "concrete_plinth"
        V = np.asarray(V, float)
        colors = np.empty((len(V), 4))
        colors[:, 0] = self.phase
        colors[:, 1] = np.clip(V[:, 2] - self.lin.z(V[:, :2]) + 0.25, 0, 1)
        colors[:, 2] = 64 / 255
        colors[:, 3] = 128 / 255
        self.lin.buf.add(layer, mat, V, UV, T, COL=colors, **kwargs)


def panel_fence(lin, line, col, key, flexible=False, *, height_m=S.FENCE_H, post_material=None):
    """ADR0120: standard support spacing, low stepped boards and grade-following mesh.

    Splitting a board on a bank must not create another steel post. The continuous mesh is supported
    at the original <=2.5 m stations; its lower edge sits behind the stepped concrete. Dimensions,
    the occasional 12–25 mm bow and the 8 mm board joints are WORKING_VALUE.
    """
    P = [np.asarray(line.coords[0], float)]
    for a, b in zip(np.asarray(line.coords)[:-1], np.asarray(line.coords)[1:]):
        count = max(1, int(math.ceil(np.linalg.norm(b-a) / S.FENCE_PANEL_W)))
        P.extend(a + (b-a)*j/count for j in range(1, count+1))
    P = np.asarray(P)
    Z = lin.z(P)
    for i, ends in enumerate(zip(P[:-1], P[1:])):
        a, b = ends
        direction = b-a
        length = np.linalg.norm(direction)
        if length < 1e-6:
            continue
        direction /= length
        lateral = np.array([-direction[1], direction[0]])
        boards = [a]

        def split(p, q, depth=0):
            sample = np.array([p, (p+q)/2, q])
            if depth < 10 and np.ptp(lin.z(sample)) > 0.25:
                mid = (p+q)/2
                split(p, mid, depth+1); split(mid, q, depth+1)
            else:
                boards.append(q)

        split(a, b)
        boards = np.asarray(boards)
        ground = lin.z(boards)
        levels = np.maximum(ground[:-1], ground[1:]) + S.FENCE_PLINTH_H
        lowest_concrete = float('inf')
        for j, level in enumerate(levels):
            segment = boards[j:j+2]
            inset = min(0.008, np.linalg.norm(segment[1]-segment[0])*.1)
            board = segment + np.array([direction*inset, -direction*inset])
            low = lin.z(board)-.2
            lowest_concrete = min(lowest_concrete, float(np.min(low)))
            top = np.full(2, level)
            detail = PanelPlinthDetail(lin, (_h(f"{key}:concrete:{i}:{j}") % 256)/255)
            Lin(detail, lin.zsurf).slab("concrete_plinth", board, low, top, .05, key)
            # Closed prefab ends make the small joints readable without a new material. Budget wave 11 (C stretch_04):
            # a board end at a bay station sits 8 mm inside the steel post (+-30 mm along the run), so its cap is
            # hidden behind the post - only the step joints between boards inside a bay keep their caps.
            for end in (0,1):
                if (end == 0 and j == 0) or (end == 1 and j == len(levels) - 1):
                    continue
                q = board[end]
                v = np.array([[*(q-lateral*.025),low[end]], [*(q+lateral*.025),low[end]],
                              [*(q+lateral*.025),level], [*(q-lateral*.025),level]])
                triangles = [(0,1,2),(0,2,3)] if end else [(0,2,1),(0,3,2)]
                detail.add("furniture", "concrete_plinth", v,
                           np.array([[0,0],[.05,0],[.05,level-low[end]],[0,level-low[end]]]), triangles, src=key)

        stations = np.linalg.norm(boards-a, axis=1)/length
        bottom = np.r_[levels[0], np.minimum(levels[:-1], levels[1:]), levels[-1]]
        seed = _h(f"{key}:bay:{i}")
        bow = (0.012 + (seed % 14) * 0.001) * (1 if seed & 16 else -1)
        if flexible or seed % 4 == 0:
            expanded = np.unique(np.r_[stations, .5])
            bottom = np.interp(expanded, stations, bottom)
            stations = expanded
            offset = np.sin(stations*np.pi)*bow
        else:
            offset = np.zeros(len(stations))
        Q = a + (b-a)*stations[:,None] + lateral*offset[:,None]
        upper = np.interp(stations, [0,1], Z[i:i+2]+height_m)
        if flexible:
            upper -= np.sin(stations*np.pi)*.045
        upper = np.maximum(upper, bottom+.4)
        n = len(Q)
        V = np.concatenate([np.column_stack([Q,bottom]), np.column_stack([Q,upper])])
        s = np.r_[0,np.cumsum(np.linalg.norm(np.diff(Q,axis=0),axis=1))]
        # Horizontal wires retain their physical height; the ground does not shear the texture grid.
        UV = np.column_stack([np.tile(s,2),V[:,2]-math.floor(Z[i])])
        T = np.array([(k,k+1,n+k+1) for k in range(n-1)]+[(k,n+k+1,n+k) for k in range(n-1)])
        # Collision retains every original station, independently of render simplification.
        collision = V.copy()
        collision[:n,2] = lin.z(Q)-.1
        lin.buf.add("collision","collision_fence",collision,UV,np.concatenate([T,T[:,[0,2,1]]]),src=key)
        # The concrete/terrain hides the wire's lower boundary. Avoid tessellating the visible
        # wire at every short concrete step, while keeping its world-height UV pattern.
        # Preserve the detailed shape on unusual cross-slopes where this would deepen the bounds.
        indices = ([0,int(np.flatnonzero(np.isclose(stations,.5))[0]),len(Q)-1]
                   if flexible or seed % 4 == 0 else [0,len(Q)-1])
        probe_s = np.linspace(0,1,max(2,int(math.ceil(length/.25))+1))
        probe_q = np.column_stack([np.interp(probe_s,stations[indices],Q[indices,axis]) for axis in (0,1)])
        render_floor = float(min(np.min(ground),np.min(lin.z(probe_q))))-.1
        upper_error = np.max(np.abs(np.interp(stations,stations[indices],upper[indices])-upper))
        # Preserve a raised upper boundary over local terrain humps. Only the flexible mesh's
        # shallow sine-to-chord difference is allowed (under 1 cm, WORKING_VALUE pending renders).
        upper_tolerance = .01 if flexible else 1e-6
        if len(Q) > len(indices) and render_floor >= lowest_concrete and upper_error <= upper_tolerance:
            reduced_q, reduced_top = Q[indices], upper[indices]
            count = len(reduced_q)
            V = np.concatenate([np.column_stack([reduced_q,np.full(count,render_floor)]),
                                np.column_stack([reduced_q,reduced_top])])
            s = np.r_[0,np.cumsum(np.linalg.norm(np.diff(reduced_q,axis=0),axis=1))]
            UV = np.column_stack([np.tile(s,2),V[:,2]-math.floor(Z[i])])
            T = np.array([(k,k+1,count+k+1) for k in range(count-1)]+
                         [(k,count+k+1,count+k) for k in range(count-1)])
        lin.buf.add("furniture",f"{col}_mesh",V,UV,T,src=key)
        lin.buf.add("furniture",f"{col}_mesh",V,UV,T[:,[0,2,1]],src=key)
    lin.posts(post_material or col,P,None,.06,.04,height_m+.05,zb=Z,src=key,ground_feet=True,top=False)


FENCE_COLOURS = ("fence_green", "fence_anthracite", "fence_galv")


def fence_styles(overrides):
    """kind: fence_style -> {osm way id: panel fence colour} (authored: the colour of an OSM fence is not in the data,
    the rule hashes it; ADR 0129)."""
    out = {}
    for o in overrides or []:
        if o.get("kind") != "fence_style" or "colour" not in o:
            continue
        col = f"fence_{o['colour']}"
        if col not in FENCE_COLOURS:
            raise ValueError(f"override {o.get('id')}: fence colour {o['colour']!r}, expected one of "
                             f"{[c[6:] for c in FENCE_COLOURS]}")
        for w in o["osm_way"]:
            out[int(w)] = col
    return out


def sliding_gate_opening(line, gate, origin):
    """Project the authored jamb positions onto this part of the OSM fence."""
    jambs = [Point(q) for q in np.asarray(gate["opening_epsg2180"], float) - origin]
    if any(line.distance(q) > 0.5 for q in jambs):
        return None
    stations = [line.project(q) for q in jambs]
    low, high = sorted(stations)
    if high - low <= 1.0 or high - low > jambs[0].distance(jambs[1]) + 0.5:
        raise ValueError(f"{gate['id']}: gate jambs do not bound a single straight opening")
    runs = [substring(line, start, end) for start, end in [(0, low), (high, line.length)] if end > start]
    points = np.array([line.interpolate(s).coords[0] for s in stations])
    return runs, points


def open_sliding_gate(lin, jambs, gate, height_m, material):
    """A fixed open leaf parked beyond the second jamb, with collision only where the leaf sits."""
    delta = jambs[1] - jambs[0]
    span = np.linalg.norm(delta)
    along = delta / span
    inward = np.array([-along[1], along[0]])
    # Rail and picket dimensions are WORKING_VALUE. Leave the leading edge clear of the jamb.
    start = jambs[1] + along * 0.12 + inward * float(gate["setback_m"])
    end = start + along * (span + 0.20)
    ground = lin.z(lin.dens(LineString([start, end]), 0.5))
    sill = float(ground.max()) + 0.06
    top = sill + height_m - 0.06
    key = f"override:{gate['id']}"
    for z in (sill, top - 0.06):
        lin.slab(material, np.array([start, end]), np.full(2, z), np.full(2, z + 0.06), 0.07, key)
    for station in np.linspace(0.03, span + 0.17, math.ceil(span / 0.12) + 1):
        box(lin.buf, "furniture", material, start + along * station, along, 0.013, 0.017,
            sill + 0.06, top - 0.06, key)
    for point in (start + along * 0.035, end - along * 0.035):
        box(lin.buf, "furniture", material, point, along, 0.035, 0.035, sill, top, key)
    # Cantilever guides on the yard side carry the leaf above the sloping pavement.
    guides = start + np.array([0.25, 1.25])[:, None] * along + inward * 0.085
    for point, base in zip(guides, lin.z(guides)):
        box(lin.buf, "furniture", material, point, along, 0.055, 0.055, base - 0.10, top - 0.02, key)
        box(lin.buf, "collision", "collision_fence", point, along, 0.055, 0.055, base - 0.10, top - 0.02, key)
    box(lin.buf, "collision", "collision_fence", (start + end) / 2, along, (span + 0.20) / 2,
        0.035, float(ground.min()) - 0.1, top, key)


def ramp_wall_keepout(net, r=2.5):
    """ADR 0146 r2: plan corridor along both edges of the walled ramps (roads.profile.mark_walled_ramps). BDOT10k /
    OSM map the ramp's own retaining wall as a line; rebuilt by retaining() it stood as a 1 m concrete wall with a
    railing 0.5 m in front of the block wall of the Andersa ramp (E -428 N -74; not on Mapillary 810525063224609 /
    209622370971977). r WORKING_VALUE."""
    polys = []
    for c in net.chains:
        wl = c.meta.get("walled")
        if c.meta.get("absorbed") or wl is None or not np.any(wl):
            continue
        idx = np.where(wl)[0]
        for run in np.split(idx, np.where(np.diff(idx) > 1)[0] + 1):
            if len(run) < 2:
                continue
            # c-p1-s23 (REVIEW s20 gate3-phone P1-2): the block wall runs one station past each walled run
            # (meshing: wr +-1) and a 1.6 m BDOT/OSM retaining stub with a railing stood at its free end
            # (E -388.6..-387 N -104, g3b_ext34_s1482): the corridor follows the wall and ends round
            run = np.arange(max(0, run[0] - 1), min(len(wl) - 1, run[-1] + 1) + 1)
            ss = np.asarray(c.line.s)[run]
            P = c.line.point(ss)
            _, N = c.line.frame(ss)
            off = c.hw_at(ss) + S.KERB_TOP_W + bridge_cap_w(c)
            for sgn in (1.0, -1.0):
                polys.append(LineString(P + N * (sgn * off)[:, None]).buffer(r, cap_style="round"))
    return shapely.union_all(polys) if polys else None


LANE_FLOOR_M = 0.3         # the QA furniture_in_lane window starts 0.3 m below the lane surface (roads/consistency.py)


class DeckKeepout:
    """ADR 0208: walls and fences must not stand on a deck carriageway. roads_poly (the road-layer cut of fences()) has
    no bridge-layer triangles, so at a deck end where the width of the next way (lane gain) is already blended into
    the deck, a BDOT10k retaining wall on the deck edge line stood ~1 m high in the added lane (bialystok-maczka,
    E 919-926 N 30-31, ADR 0203 Otwarte 1). A wall point is blocked when it lies on a deck carriageway triangle and its
    top - as retaining() / panel_fence() build it from the ground beside it - rises above that lane surface less
    LANE_FLOOR_M (the same window as the QA). A wall under a deck that clears it stays. The cut polygon is the union of
    the blocking triangles + 0.3 m (as the road cut)."""

    def __init__(self, lin, decks):
        tris = [p.V[p.T] for p in decks or [] if len(p.T)]
        self.T = np.concatenate(tris) if tris else np.zeros((0, 3, 3))
        if len(self.T):
            a2 = np.abs((self.T[:, 1, 0] - self.T[:, 0, 0]) * (self.T[:, 2, 1] - self.T[:, 0, 1])
                        - (self.T[:, 2, 0] - self.T[:, 0, 0]) * (self.T[:, 1, 1] - self.T[:, 0, 1]))
            self.T = self.T[a2 > 2e-4]
        self.lin = lin
        self.poly = shapely.polygons(np.concatenate([self.T[:, :, :2], self.T[:, :1, :2]], axis=1))             if len(self.T) else None
        self.tree = shapely.STRtree(self.poly) if self.poly is not None else None
        self.cut_m = 0.0

    def cut(self, line, top_above_ground):
        """Parts of `line` off the blocking deck triangles. top_above_ground(za, zb) -> wall top z per point."""
        if self.tree is None or not len(self.tree.query(line)):
            return [line]
        P = self.lin.dens(line, 0.5)
        d = np.gradient(P, axis=0)
        d /= np.maximum(np.hypot(d[:, 0], d[:, 1]), 1e-9)[:, None]
        nrm = np.column_stack([-d[:, 1], d[:, 0]])
        top = top_above_ground(self.lin.z(P + nrm * 2.0), self.lin.z(P - nrm * 2.0))
        pi, ti = self.tree.query(shapely.points(P), predicate="within")
        hit = set()
        for a, b in zip(pi.tolist(), ti.tolist()):
            if top[a] > self.T[b, :, 2].min() - LANE_FLOOR_M:
                hit.add(b)
        if not hit:
            return [line]
        ko = shapely.union_all(self.poly[sorted(hit)], grid_size=0.01).buffer(0.3)
        out = _cut_by(line, ko)
        self.cut_m += line.length - sum(q.length for q in out)
        return out


def _retaining_top(za, zb):
    """Highest point of what retaining() builds: wall top = max(ground) + 0.15, at least 1.0 m over min(ground) - 0.4,
    plus the railing that stands on it. r1 of bialystok-maczka judged the wall alone: its top (130.54) stayed 0.8 m
    under the deck lane (131.31) and only the railing (131.64) came up through the asphalt."""
    return np.maximum(np.maximum(za, zb) + 0.15, np.minimum(za, zb) - 0.4 + 1.0) + S.RAILING_H


def _fence_top(za, zb):                # panel / concrete fence: posts on the ground, ~2 m high
    return np.maximum(za, zb) + S.FENCE_H


def retaining_lines(src, origin):
    """Local source lines indexed by the same OSM id used in authored overrides."""
    for f in src["osm"]["ways"]:
        if f["tags"].get("barrier") == "retaining_wall":
            yield int(f["osm_way"]), LineString(np.asarray(f["geometry"]["coordinates"], float) - origin)


def fences(lin, src, origin, roads_poly, report, styles=None, net=None, decks=None, cutting_walls=(), bank=None,
           *, overrides=(), cutting_ground=None, cutting_carriageway=None):
    """styles: {osm way id: colour material} of the authored fence_style overrides (fence_styles).
    decks: bridge-layer carriageway parts (low_deck_keepout, ADR 0208)."""
    n = {"panel_m": 0.0, "concrete_m": 0.0, "retaining_m": 0.0, "retaining_on_ramp_wall_m": 0.0}
    ramp_cut = ramp_wall_keepout(net) if net is not None else None
    styles = styles or {}
    profiles = {int(way): o for o in overrides if o.get("kind") == "fence_style" for way in o["osm_way"]}
    gates = {int(o["osm_way"]): o for o in overrides if o.get("kind") == "open_sliding_gate"}
    opened = {}
    seen = set()
    cutter = roads_poly.buffer(0.3) if roads_poly is not None else None
    dk = DeckKeepout(lin, decks)
    cutting_lin = Lin(lin.buf, cutting_ground) if cutting_ground is not None else lin

    def road_cut(line, top):           # the road cut, then the deck carriageways the wall would stand in (ADR 0208)
        return [y for x in cut_by(line, cutter) for y in dk.cut(x, top)]
    styled = styles.keys() | profiles.keys()
    for f in src["osm"]["ways"]:
        b = f["tags"].get("barrier")
        if b not in ("fence", "yes", "wall", "retaining_wall") or is_noise_wall(f["tags"]):
            continue                         # noise walls: noise_barriers() (ADR 0069)
        line = LineString(np.asarray(f["geometry"]["coordinates"], float) - origin)
        key = f"osm:way/{f['osm_way']}:{f['part']}"
        way = int(f["osm_way"])
        if b == "retaining_wall" and way in cutting_walls:
            # A mapped wall can support the underside of an adjacent upper
            # lane. A plan-only road cut discarded that entire wall.
            runs = cut_by(line, ramp_cut)
            for part in runs:
                cutting_wall(cutting_lin, lin.dens(part.simplify(0.05), 2.0), key, bank, cutting_carriageway)
            kept = sum(part.length for part in runs)
            n["retaining_m"] += kept
            n["retaining_on_ramp_wall_m"] += line.length - kept
            continue
        gate = gates.get(way)
        profile = profiles.get(way, {})
        height_m = float(profile.get("height_m", S.FENCE_H))
        lines = [line]
        if gate and b in ("fence", "yes") and way not in opened:
            opening = sliding_gate_opening(line, gate, origin)
            if opening is not None:
                lines, jambs = opening
                open_sliding_gate(lin, jambs, gate, height_m, styles.get(way, "fence_anthracite"))
                opened[way] = round(float(np.linalg.norm(jambs[1] - jambs[0])), 3)
        top = _retaining_top if b == "retaining_wall" else _fence_top
        if height_m != S.FENCE_H and b in ("fence", "yes"):
            top = lambda za, zb: np.maximum(za, zb) + height_m + 0.05
        for part in (part for run in lines for part in road_cut(run, top)):
            P = lin.dens(part, 2.0)              # 2 m: the Low terrain band is 2 m, posts sample the ground themselves
            if b in ("fence", "yes"):
                col = styles.get(way, FENCE_COLOURS[_h(key) % 3])
                if way in styled:
                    seen.add(way)
                panel_fence(lin, part, col, key, flexible=f["tags"].get("fence_type") in ("chain_link", "wire"),
                            height_m=height_m, post_material=profile.get("post_material"))
                n["panel_m"] += part.length
            elif b == "wall":
                cc = np.asarray(part.simplify(0.15).coords)            # bays run corner to corner
                for si in range(len(cc) - 1):
                    if np.hypot(*(cc[si + 1] - cc[si])) >= 0.8:
                        n["concrete_bays"] = n.get("concrete_bays", 0) + concrete_fence(
                            lin, LineString([cc[si], cc[si + 1]]), f"{key}:{si}", key)
                n["concrete_m"] += part.length
            else:
                for sub in cut_by(part, ramp_cut):
                    retaining(lin, lin.dens(sub, 2.0), key)
                    n["retaining_m"] += sub.length
                n["retaining_on_ramp_wall_m"] += part.length - sum(x.length for x in cut_by(part, ramp_cut))
    for f in src["bdot10k"]["OT_BUUO_L"]:
        line = LineString(np.asarray(f["geometry"]["coordinates"], float) - origin)
        for part in road_cut(line, _retaining_top):
            for sub in cut_by(part, ramp_cut):
                retaining(lin, lin.dens(sub, 1.0), f"bdot:{f['id']}")
                n["retaining_m"] += sub.length
            n["retaining_on_ramp_wall_m"] += part.length - sum(x.length for x in cut_by(part, ramp_cut))
    if dk.cut_m > 0:
        n["cut_on_deck_carriageway_m"] = dk.cut_m
    report["fences"] = {k: round(v) for k, v in n.items()}
    if styled:      # a styled way that is no longer in the data is reported, never silently dropped
        report["fences"]["styled_ways"] = sorted(seen)
        report["fences"]["style_stale"] = sorted(styled - seen)
    if gates:
        report["fences"]["gate_opening_m"] = {gates[way]["id"]: width for way, width in opened.items()}
        report["fences"]["gate_stale"] = sorted(gates[way]["id"] for way in gates.keys() - opened.keys())


def retaining(lin, P, key):
    d = np.gradient(P, axis=0)
    d /= np.maximum(np.hypot(d[:, 0], d[:, 1]), 1e-9)[:, None]
    nrm = np.column_stack([-d[:, 1], d[:, 0]])
    za, zb = lin.z(P + nrm * 2.0), lin.z(P - nrm * 2.0)
    top = np.maximum(za, zb) + 0.15
    bot = np.minimum(za, zb) - 0.4
    top = np.maximum(top, bot + 1.0)
    lin.slab("concrete_wall", P, bot, top, 0.35, key, collision="collision_fence")
    hi = np.where((za > zb)[:, None], nrm, -nrm)
    rail = P + hi * 0.0
    lin.posts("steel_galv", rail, 2.0, 0.05, 0.05, S.RAILING_H, zb=top, src=key + ":railing")
    for zr in (S.RAILING_H - 0.05, 0.55):
        lin.slab("steel_galv", rail, top + zr - 0.03, top + zr + 0.03, 0.05, key + ":railing")


CUTTING_BANK_REACH_M = 4.0  # WORKING_VALUE: reach the upper terrace behind the graded berm
CUTTING_WALL_OFFSETS_M = (0.25, 0.5, 0.75)   # WORKING_VALUE: move a wall clear of a widened lower carriageway


def cutting_wall(lin, P, key, bank, carriageway=None):
    """Mapped cutting wall with outward faces and metre UVs on each surface."""
    segment = np.diff(P, axis=0)
    span = np.linalg.norm(segment, axis=1)
    if len(span) == 0:
        return
    P = P[np.r_[True, span > 0.001]]
    segment = np.diff(P, axis=0)
    span = np.linalg.norm(segment, axis=1)
    if len(span) == 0:
        return
    tangent = segment / span[:, None]
    join = np.vstack([tangent[0], tangent[:-1] + tangent[1:], tangent[-1]])
    nrm = np.column_stack([-join[:, 1], join[:, 0]])
    nrm /= np.maximum(np.linalg.norm(nrm, axis=1)[:, None], 1e-9)
    # Short rounded corners must not fold the coping or reverse a face.
    half_width = np.minimum(0.175, 0.24 * np.minimum(np.r_[span[0], span], np.r_[span, span[-1]]))
    right, left = P - nrm * half_width[:, None], P + nrm * half_width[:, None]
    left_bank = np.maximum(bank(*(P + nrm * 2.0).T), bank(*(P + nrm * CUTTING_BANK_REACH_M).T))
    right_bank = np.maximum(bank(*(P - nrm * 2.0).T), bank(*(P - nrm * CUTTING_BANK_REACH_M).T))
    bank_height = np.maximum(left_bank, right_bank)
    railing = np.ones(len(span), bool)
    if carriageway is not None:
        corners = np.stack([left[:-1], left[1:], right[1:], right[:-1]], axis=1)
        covers = np.array([carriageway.min_over(quad) for quad in corners]) - LANE_FLOOR_M
        # A small encroachment on the lower lane can bury a whole span and
        # expose the grid cliff behind it. Move that span toward its bank.
        side = np.sign(left_bank - right_bank)
        shifts = np.zeros(len(P))
        bank_end = np.minimum(bank_height[:-1], bank_height[1:])
        for i in np.flatnonzero((covers + 2.0 < bank_end) & (side[:-1] == side[1:]) & (side[:-1] != 0)):
            offsets = nrm[[i, i + 1, i + 1, i]] * side[i]
            for distance in CUTTING_WALL_OFFSETS_M:
                if carriageway.min_over(corners[i] + offsets * distance) + 2.0 >= bank_end[i]:
                    shifts[i:i + 2] = np.maximum(shifts[i:i + 2], distance)
                    break
        if shifts.any():
            shift = nrm * (shifts * side)[:, None]
            P = P + shift
            left += shift
            right += shift
            span = np.linalg.norm(np.diff(P, axis=0), axis=1)
            corners = np.stack([left[:-1], left[1:], right[1:], right[:-1]], axis=1)
            covers = np.array([carriageway.min_over(quad) for quad in corners]) - LANE_FLOOR_M
    foot = np.minimum(lin.z(right), lin.z(left)) - 0.4
    top = np.maximum(bank_height + 0.15, foot + 1.0)
    if carriageway is not None:
        # A linear cap never rises above the lowest overlapping lane plane
        # within the span. Either endpoint also belongs to the adjacent span.
        top = np.minimum(top, np.minimum(np.r_[np.inf, covers], np.r_[covers, np.inf]))
        foot = np.minimum(foot, top - 0.1)
        railing = np.maximum(top[:-1], top[1:]) + S.RAILING_H <= covers
    mat = "retaining_wall"
    for face, flip in ((right, False), (left, True)):
        along = np.r_[0., np.cumsum(np.linalg.norm(np.diff(face, axis=0), axis=1))]
        h = top - foot
        vb, vt = np.column_stack([face, foot]), np.column_stack([face, top])
        V = np.stack([vb, vt], axis=1).reshape(-1, 3)
        uv = np.column_stack([np.repeat(along, 2), np.stack([np.zeros_like(h), h], axis=1).ravel()])
        runoff = np.column_stack([uv[:, 0], np.stack([1 + h, np.ones_like(h)], axis=1).ravel()])
        T = grid_tris(len(P), 2, flip=flip)
        lin.buf.add("furniture", mat, V, uv, T, src=key, UV1=runoff)
    cap = np.stack([np.column_stack([left, top]), np.column_stack([right, top])], axis=1).reshape(-1, 3)
    along = np.r_[0., np.cumsum(np.hypot(span, np.diff(top)))]
    uv = np.column_stack([np.repeat(along, 2), np.stack([np.zeros_like(half_width), 2 * half_width], axis=1).ravel()])
    T = grid_tris(len(P), 2, flip=True)
    # At a hairpin even a short averaged offset can collapse. Keep only the
    # upward triangles of the coping; the vertical faces have their own winding.
    a, b, c = cap[T].transpose(1, 0, 2)
    T = T[np.cross(b - a, c - a)[:, 2] > 1e-8]
    lin.buf.add("furniture", mat, cap, uv, T, src=key,
                UV1=np.column_stack([uv[:, 0], np.zeros(len(cap))]))
    collision = np.stack([np.column_stack([P, foot]), np.column_stack([P, top])], axis=1).reshape(-1, 3)
    T = grid_tris(len(P), 2)
    lin.buf.add("collision", "collision_fence", collision, collision[:, :2], np.concatenate([T, T[:, ::-1]]), src=key)
    indices = np.flatnonzero(np.diff(np.r_[False, railing, False]))
    for start, stop in indices.reshape(-1, 2):
        run = slice(start, stop + 1)
        lin.posts("steel_galv", P[run], 2.0, 0.05, 0.05, S.RAILING_H, zb=top[run], src=key + ":railing")
        for zr in (S.RAILING_H - 0.05, 0.55):
            lin.slab("steel_galv", P[run], top[run] + zr - 0.03, top[run] + zr + 0.03, 0.05, key + ":railing")


# ADR 0117 (REVIEW s10-0110 P1-1): the W-beam as the folded sheet it is - 310 mm high, 83 mm deep, two flat crests and
# a valley (the "A" guide rail of the SP-05 family; depth/height from the review table, fold positions WORKING_VALUE).
# (offset towards the road from the back plane of the beam, height below its top edge). Every facet has its own
# vertices: the exporter smooths normals inside a part, so shared rows shaded the beam as one tube.
W_PROFILE = ((0.020, 0.0), (0.083, -0.040), (0.083, -0.105), (0.0, -0.155), (0.083, -0.205), (0.083, -0.270),
             (0.020, -0.310))
W_BACK = 0.05               # m: back plane (valley) of the beam in front of the post line P -> crest face at 0.133
#                             (0.13 before: the collision face and the swept-path clearance stay where they were)
POST_FRONT = -0.05          # m: road-side flange of the post behind P; the spacer fills POST_FRONT .. W_BACK (0.10 m)
POST_C = (0.10, 0.055)      # ground post: C / sigma 100 x 55 (web across the road, flanges along it), WORKING_VALUE
POST_C_DECK = (0.12, 0.064)  # deck post (heavier section on a foot plate, Mapillary 454716650857984), WORKING_VALUE
# UV0 of the `barrier_galv` set (4.0 x 0.5 m tile, u along the beam, v = unrolled metres across the profile from the
# bottom edge): posts / spacers / plates sample the plain sheet between the splices
POST_U0 = 1.3
RAIL_DP_M = 0.02            # Douglas-Peucker tolerance of the beams (ADR 0110: 0.01; 0117: 6 facets instead of 4 strips)


def _w_unrolled():
    v = [0.0]
    pr = W_PROFILE[::-1]
    for (o0, z0), (o1, z1) in zip(pr[:-1], pr[1:]):
        v.append(v[-1] + math.hypot(o1 - o0, z1 - z0))
    return v[::-1]            # per W_PROFILE point, top edge first


def _quads(lin, layer, mat, quads, src, both=True):
    """Flat-shaded quad soup: quads = [(4 points CCW seen from the front, 4 uv)]."""
    V, UV, T = [], [], []
    for pts, uv in quads:
        b = len(V)
        V += [np.asarray(q, float) for q in pts]
        UV += list(uv)
        T += [(b, b + 1, b + 2), (b, b + 2, b + 3)]
        if both:
            b = len(V)
            V += [np.asarray(q, float) for q in pts]
            UV += list(uv)
            T += [(b, b + 2, b + 1), (b, b + 3, b + 2)]
    if V:
        lin.buf.add(layer, mat, np.array(V), np.array(UV, float), np.array(T), src=src)


def _rail_posts(lin, Q, Zq, Tq, top, deck, key, mat=None):
    """C posts at Q (n, 2) with the open side downstream, a spacer block between post and beam, and on a deck a foot
    plate. `top` = top of the W-beam above Zq per post; deck posts carry on to BRIDGE_BARRIER_H (upper beam)."""
    quads, flanges = [], []
    dep, fl = POST_C_DECK if deck else POST_C
    f, bk = POST_FRONT, POST_FRONT - dep

    def uv(u0, u1, h):
        h = min(h, 0.44)
        return ((POST_U0 + u0, 0.02), (POST_U0 + u1, 0.02), (POST_U0 + u1, 0.02 + h), (POST_U0 + u0, 0.02 + h))

    def frame(q, t):
        nn = np.array([-t[1], t[0]])                  # towards the road (beam side)
        return lambda o, a, zz: np.append(q + nn * o + t * a, zz)

    for q, z, t, tp in zip(Q, Zq, Tq, top):
        P3 = frame(q, t)
        z0 = z if deck else z - 0.3                    # ground posts are driven in
        z1 = z + (S.BRIDGE_BARRIER_H if deck else tp - 0.03)
        h = z1 - z0
        # road-side flange, web, back flange (thin sheet, drawn from both sides)
        # web from both sides; the flanges only from outside (ADR 0117 budget: 8 triangles per post)
        quads.append(([P3(f, -fl / 2, z0), P3(bk, -fl / 2, z0), P3(bk, -fl / 2, z1), P3(f, -fl / 2, z1)],
                      uv(0.1, 0.1 + dep, h)))
        flanges.append(([P3(f, fl / 2, z0), P3(f, -fl / 2, z0), P3(f, -fl / 2, z1), P3(f, fl / 2, z1)], uv(0.0, fl, h)))
        flanges.append(([P3(bk, -fl / 2, z0), P3(bk, fl / 2, z0), P3(bk, fl / 2, z1), P3(bk, -fl / 2, z1)],
                        uv(0.3, 0.3 + fl, h)))
    mat = mat or POST_MAT
    _quads(lin, "furniture", mat, quads, key, both=True)
    solid = flanges
    u = POST_U0 + 0.5
    for q, z, t, tp in zip(Q, Zq, Tq, top):
        P3 = frame(q, t)
        # spacer ("przekladka"): block between the post flange and the valley of the beam; top + the two sides
        a_, zs0, zs1 = 0.045, z + tp - 0.235, z + tp - 0.075
        for sg in (1.0, -1.0):
            pts = [P3(POST_FRONT, sg * a_, zs0), P3(W_BACK, sg * a_, zs0), P3(W_BACK, sg * a_, zs1),
                   P3(POST_FRONT, sg * a_, zs1)]
            solid.append((pts if sg > 0 else pts[::-1], ((u, 0.20), (u + 0.1, 0.20), (u + 0.1, 0.36), (u, 0.36))))
        # ADR 0144 (REVIEW s14-0123 P1-1): no foot plate under a deck post - the up-facing galvanised quad mirrored
        # the sky and read as a white square on the cap / paving (p0_kerb_merge_eye); 2 triangles per post saved
    _quads(lin, "furniture", mat, solid, key, both=False)


def _stations(P, Z, top, spacing, lo, hi):
    """Post stations every ~`spacing` along P[lo:hi + 1] (both ends included): points, foot z, tangents, beam top."""
    Pp = P[lo:hi + 1]
    s = np.concatenate([[0.0], np.cumsum(np.hypot(*np.diff(Pp, axis=0).T))])
    L = float(s[-1])
    n = max(1, int(round(L / spacing)))
    u = np.linspace(0.0, L, n + 1)
    Q = np.column_stack([np.interp(u, s, Pp[:, 0]), np.interp(u, s, Pp[:, 1])])
    d = np.gradient(Pp, axis=0)
    d /= np.maximum(np.hypot(d[:, 0], d[:, 1]), 1e-9)[:, None]
    Tq = np.column_stack([np.interp(u, s, d[:, 0]), np.interp(u, s, d[:, 1])])
    Tq /= np.maximum(np.hypot(Tq[:, 0], Tq[:, 1]), 1e-9)[:, None]
    return Q, np.interp(u, s, Z[lo:hi + 1]), Tq, np.interp(u, s, top[lo:hi + 1])


def guardrail(lin, P, Z, key, tall=None, term=(False, False), term_tall=(False, False), dense=None, dark=None):
    """Steel W-beam on posts (top GUARDRAIL_H), Z = ground/surface height along P (points ~1 m apart). P is the post
    line; the road is on its LEFT normal side (beam face W_BACK + 0.083 in front of it).

    ADR 0110: `tall` (bool per point) = deck barrier of the Andersa viaducts. `term` = (start, end): the beam is
    turned down to the ground over GUARDRAIL_TERMINAL_M at that end (a free end on the ground).
    ADR 0117: folded W profile with hard arrises (W_PROFILE), C posts with a spacer behind the beam (the beam hangs on
    the face of the post, not on its top), ground posts every GUARDRAIL_POST_SPACING_GROUND; deck runs: heavier posts
    on foot plates every GUARDRAIL_POST_SPACING with a box beam above the W-beam (Mapillary 454716650857984: low
    W-beam + upper beam on short posts; the handrail with horizontal bars at the deck edge is a separate railing -
    hero asset / roads.meshing.build_bridge_extras).
    ADR 0144: `term_tall` = (start, end): that end of a DECK run is free (no other rail carries on from it,
    _mark_free_deck_ends) - it is turned down like a ground end instead of stopping in the air.
    ADR 0159: `dense` (bool per point) = ground posts every GUARDRAIL_POST_SPACING (2 m) instead of 4 m there.
    `dark` (bool per point, deck points only) = painted bridge barrier of bridge_style `barrier: dark_rails`
    (Mapillary 494288258686575): beam, posts and upper beam in DARK_BARRIER_MAT plus DARK_BARRIER_RAILS flat rails
    under the W-beam, so the barrier is no longer a galvanised W-beam with an open view under it."""
    n = len(P)
    tall = np.zeros(n, bool) if tall is None else np.asarray(tall, bool)
    dense = np.zeros(n, bool) if dense is None else np.asarray(dense, bool)
    dark = np.zeros(n, bool) if dark is None else (np.asarray(dark, bool) & tall)
    cls = tall.astype(int) * 2 + (dense & ~tall) + dark.astype(int) * 4
    first = len(lin.buf.parts)
    top = np.full(n, S.GUARDRAIL_H)
    tl = int(S.GUARDRAIL_TERMINAL_M)
    lo, hi = 0, n
    # ADR 0159 (REVIEW s16-world-int P1 "bariery zaczynajace sie w powietrzu", g3b-eye-s1482): a turned-down end
    # used to stop with the beam top 0.33 m above the foot line (bottom edge 0.02 m above it - over grass that lies
    # lower than the kerb the run stands on it hung in the air) and carried no post over its 4 m. Now the end is
    # sunk (beam top GUARDRAIL_TERMINAL_END_TOP, the whole section below the foot line), a short post stands in the
    # middle of the terminal, and runs too short for two 4 m terminals get 2 m ones instead of none.
    if n <= 2 * tl + 4:
        tl = 2 if n >= 8 else 0
    s_all = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(P, axis=0).T))])
    term_posts = []
    if tl:
        if term[0] and (term_tall[0] or not tall[:tl + 1].any()):
            lo = tl
            if tl >= 4:
                term_posts.append(tl // 2)
        if term[1] and (term_tall[1] or not tall[-tl - 1:].any()):
            hi = n - tl
            if tl >= 4:
                term_posts.append(n - 1 - tl // 2)
    # Ease the terminal into the rail along the actual station distances. Seat the
    # tip on the ground, then blend that one correction back to the rail. Sampling
    # every terminal station made the W-beam kink over the gravel/ditch transition.
    if tl and (lo > 0 or hi < n):
        Z = np.asarray(Z, float).copy()
        try:
            zg_ = np.asarray(lin.z(P), float)
        except Exception:                                   # noqa: BLE001 - a Lin without a ground sampler (tests)
            zg_ = np.full(n, np.nan)
        terminals = ([np.arange(lo + 1)] if lo > 0 else []) + ([np.arange(n - 1, hi - 2, -1)] if hi < n else [])
        for idx in terminals:
            tip = idx[0]
            on_ground = not tall[idx].any()
            weight = np.linspace(1.0, 0.0, len(idx))
            if on_ground:
                distance = np.abs(s_all[idx] - s_all[tip])
                t = distance / max(distance[-1], 1e-9)
                weight = 1 - t**2 * (3 - 2 * t)
            top[idx] -= (S.GUARDRAIL_H - S.GUARDRAIL_TERMINAL_END_TOP) * weight
            if on_ground and np.isfinite(zg_[tip]):
                drop = np.clip(Z[tip] - zg_[tip], 0.0, TERMINAL_GROUND_DROP_M)
                Z[idx] -= drop * weight
    d = np.gradient(P, axis=0)
    d /= np.maximum(np.hypot(d[:, 0], d[:, 1]), 1e-9)[:, None]
    nrm = np.column_stack([-d[:, 1], d[:, 0]])
    # posts: one family per run of low / tall points (shared boundary point belongs to the tall run)
    k = lo
    while k < hi:
        kk = k
        while kk + 1 < hi and cls[kk + 1] == cls[k]:
            kk += 1
        if kk > k:
            deck = bool(tall[k])
            Q, Zq, Tq, tq = _stations(P, Z, top, S.GUARDRAIL_POST_SPACING if deck or dense[k]
                                      else S.GUARDRAIL_POST_SPACING_GROUND, k, kk)
            if k > lo and (cls[k - 1] > cls[k]):
                Q, Zq, Tq, tq = Q[1:], Zq[1:], Tq[1:], tq[1:]          # the boundary post is the deck (denser) post
            dk = bool(dark[k])
            if len(Q):
                _rail_posts(lin, Q, Zq, Tq, tq, deck, key, DARK_BARRIER_MAT if dk else POST_MAT)
            if deck:
                # upper box beam (100 x 80) on the road face of the posts; at an end where the W-beam carries on
                # along the ground it slopes down behind the W-beam over 2 m instead of stopping in the air
                zt = np.full(kk - k + 1, S.BRIDGE_BARRIER_H)
                if kk - k >= 6:                       # every end (also a run end: no beam stopping in the air)
                    zt[:3] = np.linspace(S.GUARDRAIL_H - 0.02, S.BRIDGE_BARRIER_H, 3)
                    zt[-3:] = np.linspace(S.BRIDGE_BARRIER_H, S.GUARDRAIL_H - 0.02, 3)
                kp = dp_keep(np.column_stack([P[k:kk + 1], Z[k:kk + 1] + zt]), RAIL_DP_M)
                Pt, zz, nt, st = P[k:kk + 1][kp], (Z[k:kk + 1] + zt)[kp], nrm[k:kk + 1][kp], s_all[k:kk + 1][kp]
                box = ((POST_FRONT, 0.0), (POST_FRONT + 0.08, 0.0), (POST_FRONT + 0.08, -0.10), (POST_FRONT, -0.10))
                uvv = (0.40, 0.46, 0.34, 0.42)
                for (o0, z0), (o1, z1), v0 in list(zip(box, box[1:] + box[:1], uvv))[:2] + [(box[3], box[0], uvv[3])]:
                    A = np.column_stack([Pt + nt * o0, zz + z0])
                    B = np.column_stack([Pt + nt * o1, zz + z1])
                    m_ = len(Pt)
                    V = np.concatenate([A, B])
                    UV = np.column_stack([np.tile(st, 2), np.repeat([v0, v0 + 0.06], m_)])
                    T = [(i, i + 1, m_ + i + 1) for i in range(m_ - 1)] + [(i, m_ + i + 1, m_ + i) for i in range(m_ - 1)]
                    lin.buf.add("furniture", DARK_BARRIER_MAT if dk else "barrier_steel", V, UV, np.array(T), src=key)
                if dk:
                    # flat rails between the cap and the W-beam (both windings: the median-side barrier of the other
                    # deck is seen from behind)
                    for r0, r1 in DARK_BARRIER_RAILS:
                        A = np.column_stack([Pt + nt * (W_BACK + 0.02), zz - zt[kp] + r0])
                        B = np.column_stack([Pt + nt * (W_BACK + 0.02), zz - zt[kp] + r1])
                        m_ = len(Pt)
                        V = np.concatenate([A, B])
                        UV = np.column_stack([np.tile(st, 2), np.repeat([0.34, 0.34 + (r1 - r0)], m_)])
                        T = [(i, i + 1, m_ + i + 1) for i in range(m_ - 1)] + [(i, m_ + i + 1, m_ + i) for i in range(m_ - 1)]
                        T = np.array(T)
                        lin.buf.add("furniture", DARK_BARRIER_MAT, V, UV, np.concatenate([T, T[:, [0, 2, 1]]]), src=key)
        k = kk + 1
    if term_posts:                    # ADR 0159: short post in the middle of each turned-down terminal
        ti = np.array(term_posts)
        _rail_posts(lin, P[ti], Z[ti], d[ti], top[ti], False, key)
    # ADR 0110: the beam keeps only the points a 1 cm Douglas-Peucker needs (it was meshed every metre: 16 triangles
    # per metre also on straights; the posts above keep their spacing)
    kp = dp_keep(np.column_stack([P, Z + top]), RAIL_DP_M)
    P, Z, top, nrm, s = P[kp], Z[kp], top[kp], nrm[kp], s_all[kp]
    n = len(P)
    vv = _w_unrolled()
    rows, uvr = [], []
    for (o0, z0), (o1, z1), v0, v1 in zip(W_PROFILE[:-1], W_PROFILE[1:], vv[:-1], vv[1:]):
        rows.append(np.column_stack([P + nrm * (W_BACK + o0), Z + top + z0]))
        rows.append(np.column_stack([P + nrm * (W_BACK + o1), Z + top + z1]))
        uvr += [v0, v1]
    V = np.concatenate(rows)
    UV = np.column_stack([np.tile(s, len(rows)), np.repeat(uvr, n)])
    T = []
    for r in range(0, len(rows), 2):
        a, b = r * n, (r + 1) * n
        T += [(a + k, a + k + 1, b + k + 1) for k in range(n - 1)] + [(a + k, b + k + 1, b + k) for k in range(n - 1)]
    T = np.array(T)
    dkp = dark[kp]
    if dkp.any():
        seg_dark = (dkp[:-1] & dkp[1:])
        td = seg_dark[(T[:, 0] % n)]
        if (~td).any():
            lin.buf.add("furniture", "barrier_steel", V, UV, T[~td], src=key)
        lin.buf.add("furniture", DARK_BARRIER_MAT, V, UV, T[td], src=key)
    else:
        lin.buf.add("furniture", "barrier_steel", V, UV, T, src=key)
    # back of the sheet: two facets (top edge - valley - bottom edge); the folds are a road-side thing (budget)
    bi = [0, 5, 6, 11]
    Vb = np.concatenate([rows[i] for i in bi])
    UVb = np.column_stack([np.tile(s, 4), np.repeat([uvr[i] for i in bi], n)])
    Tb = []
    for r in (0, 2):
        a, b = r * n, (r + 1) * n
        Tb += [(a + k, b + k + 1, a + k + 1) for k in range(n - 1)] + [(a + k, b + k, b + k + 1) for k in range(n - 1)]
    Tb = np.array(Tb)
    if dkp.any():
        tdb = (dkp[:-1] & dkp[1:])[(Tb[:, 0] % n)]
        if (~tdb).any():
            lin.buf.add("furniture", "barrier_steel", Vb, UVb, Tb[~tdb], src=key)
        lin.buf.add("furniture", DARK_BARRIER_MAT, Vb, UVb, Tb[tdb], src=key)
    else:
        lin.buf.add("furniture", "barrier_steel", Vb, UVb, Tb, src=key)
    if tall.any() or key.endswith(":structure"):
        # ADR 0110: a run on a deck, and a run beside a viaduct, belong to the bridge mesh of their chunk (drawn with
        # the deck; one barrier_steel primitive for both), not to the furniture mesh (fences, hedges: its bounds grew
        # by the viaduct and 8 more draws entered frames beside it)
        for prt in lin.buf.parts[first:]:
            if prt.layer == "furniture":
                prt.layer = "bridge"
    # collision: the road face of the beam only (top edge - crests - bottom edge), where it was before ADR 0117
    cr = [0, 1, 3, 7, 9, 11]
    Vc = np.concatenate([rows[i] for i in cr])
    Tc = []
    for r in range(len(cr) - 1):
        a, b = r * n, (r + 1) * n
        Tc += [(a + k, a + k + 1, b + k + 1) for k in range(n - 1)] + [(a + k, b + k + 1, b + k) for k in range(n - 1)]
    Tc = np.array(Tc)
    lin.buf.add("collision", "collision_steel", Vc, Vc[:, :2], np.concatenate([Tc, Tc[:, [0, 2, 1]]]), src=key)


# ADR 0110: posts share the material of the beam (galvanised steel both): one draw call per furniture chunk instead of two
# (the decks of the hero viaduct got barriers in three chunks that had none; draw budget of the A16)
POST_MAT = "barrier_steel"
# ADR 0159: painted deck barrier (bridge_style `barrier: dark_rails`). The material is the paint of the screen posts
# of the same deck (no new material = no new draw call in the bridge chunk). Rails: (bottom, top) above the cap, m.
TERMINAL_GROUND_DROP_M = 0.8     # WORKING_VALUE (ADR 0159): a terminal follows the ground at most this far below its foot line
DARK_BARRIER_MAT = "noise_post"
DARK_BARRIER_RAILS = ((0.08, 0.20), (0.25, 0.37))     # WORKING_VALUE: closes the 0.44 m under the W-beam to 5-8 cm slots
GUARDRAIL_DEDUP_M = 1.0     # ADR 0100 (REVIEW s10-0095 P1-10): a run within this of an already built rail is not built twice
GUARDRAIL_DEDUP_GROUND_M = 2.5   # ADR 0110 (REVIEW s10-0100 P1-6): ground runs - one rail per separator also when the
#                                  two edges that want it are 1-2.5 m apart (decks keep 1 m: two decks, two rails)
GUARDRAIL_MIN_RUN = 8       # points (1 m apart) of a run left after the dedup; shorter leftovers are dropped


RAIL_DIP_M = 8             # ADR 0144: points (1 m) - a dip of an authored rail shorter than this is bridged
RAIL_DIP_MIN = 0.25         # ... when it is deeper than this below the line between its shoulders


def _bridge_dips(Z):
    """Foot heights with short dips (< RAIL_DIP_M points, > RAIL_DIP_MIN deep) replaced by the straight line between
    their shoulders; a dip at an end of the run is levelled to its one shoulder."""
    Z = np.asarray(Z, float).copy()
    n = len(Z)
    i = 0
    while i < n:
        best = None
        for j in range(min(n - 1, i + RAIL_DIP_M), i + 1, -1):
            line = np.linspace(Z[i], Z[j], j - i + 1)
            if (line[1:-1] - Z[i + 1:j] > RAIL_DIP_MIN).any() and (Z[i + 1:j] <= line[1:-1] + 1e-9).all():
                best = (j, line)
                break
        if best:
            Z[i:best[0] + 1] = best[1]
            i = best[0]
        else:
            i += 1
    h = RAIL_DIP_M
    if n > 2 * h + 1:               # ends: a drop over the last / first h points of a run that was level before them
        if (Z[n - h - 1] - Z[n - h:] > RAIL_DIP_MIN).any() and abs(Z[n - h - 1] - Z[n - 2 * h - 1]) < 0.15:
            Z[n - h:] = np.maximum(Z[n - h:], Z[n - h - 1])
        if (Z[h] - Z[:h] > RAIL_DIP_MIN).any() and abs(Z[h] - Z[2 * h]) < 0.15:
            Z[:h] = np.maximum(Z[:h], Z[h])
    return Z


GUARDRAIL_JOIN_M = 4.0      # ADR 0117: a run cut by the dedup is led onto the rail that cut it when that is this close
GUARDRAIL_JOIN_BLEND = 8    # points (1 m) over which the cut end swings onto the other rail


GUARDRAIL_DEDUP_DZ = 0.8     # c-regress-cli (= roads.barrier_audit.FREE_END_DZ): a rail this much higher / lower is
                             # another level (deck beside a deck), not a duplicate of the run


def _keep_other_level(P, Z, tall, built, keep, allb):
    """c-regress-cli: the dedup was plan-only. Where two decks run side by side at different levels (C, decks
    w177895177 / w175157461 at E 426 N -649: 1.0 m apart in height, the cap edges 0.02 m apart in plan after the
    ADR 0964 cap buffer) the lower deck barrier was cut and swung onto the upper one: a beam end in the air 1 m
    below it. A point is a duplicate only of a rail at a similar level; rails built without heights (pier pass on
    net.guardrail_built) keep the plan-only rule. Returns (keep, the rails a cut end may join)."""
    from shapely.geometry import Point
    Z = np.asarray(Z, float)
    lvl = [b for b in built if b.has_z]
    if not lvl or keep.all():
        return keep, allb
    keep = keep.copy()
    rad = np.where(tall, GUARDRAIL_DEDUP_M, GUARDRAIL_DEDUP_GROUND_M)
    for i in np.where(~keep)[0]:
        if not np.isfinite(Z[i]):
            continue
        pt = Point(P[i])
        same = False
        for b in built:
            if b.distance(pt) >= rad[i]:
                continue
            if not b.has_z or abs(b.interpolate(b.project(pt)).z - Z[i]) <= GUARDRAIL_DEDUP_DZ:
                same = True
                break
        keep[i] = not same
    zr = Z[np.isfinite(Z)]
    if len(zr):
        near = [b for b in built if not b.has_z or
                (min(c[2] for c in b.coords) <= zr.max() + GUARDRAIL_DEDUP_DZ and
                 max(c[2] for c in b.coords) >= zr.min() - GUARDRAIL_DEDUP_DZ)]
        allb = shapely.union_all(near) if near else allb
    return keep, allb


def _dedup_guardrail(lin, P, Z, key, built, m, tall=None, term=(True, True), dense=None, dark=None):
    """Build the parts of run P that are not within the dedup distance of a rail built before (two chains / a chain
    and an authored rail on the same separator crossed and overlapped at E -782 and on the viaduct approaches).

    ADR 0117 (REVIEW s10-0110 P1-6, p0_kerb_merge_eye): a cut end used to stop in the air beside the other rail,
    which itself dived into the ground 2 m further (two runs at two angles, two posts side by side). Now the cut
    end swings onto the nearest point of the rail that cut it (GUARDRAIL_JOIN_M) and, when runs are queued
    (`lin.rail_queue`, guardrails()), the end of that rail it lands on loses its turned-down terminal: one rail."""
    from shapely.geometry import LineString, Point
    from shapely.ops import nearest_points
    P = np.array(P, float)
    keep = np.ones(len(P), bool)
    tall = np.zeros(len(P), bool) if tall is None else np.asarray(tall, bool)
    allb = None
    if built:
        near = shapely.union_all([b.buffer(GUARDRAIL_DEDUP_M) for b in built])
        far = shapely.union_all([b.buffer(GUARDRAIL_DEDUP_GROUND_M) for b in built])
        allb = shapely.union_all(built)
        shapely.prepare(near)
        shapely.prepare(far)
        keep = ~np.where(tall, shapely.contains_xy(near, P[:, 0], P[:, 1]), shapely.contains_xy(far, P[:, 0], P[:, 1]))
        keep, allb = _keep_other_level(P, Z, tall, built, keep, allb)
    queue = getattr(lin, "rail_queue", None)

    def join(Ps, Zs, end):
        """Swing end `end` (0 / -1) of segment Ps onto the rail that cut it; True when joined."""
        q = nearest_points(allb, Point(Ps[end]))[0]
        xy = np.array([q.x, q.y])
        dv = xy - Ps[end]
        if float(np.hypot(*dv)) > GUARDRAIL_JOIN_M or len(Ps) < GUARDRAIL_JOIN_BLEND + 2:
            return False
        u = np.linspace(1.0, 0.0, GUARDRAIL_JOIN_BLEND + 1)[:-1]
        w = u * u * (3 - 2 * u)
        idx = np.arange(GUARDRAIL_JOIN_BLEND) if end == 0 else len(Ps) - 1 - np.arange(GUARDRAIL_JOIN_BLEND)
        Ps[idx] += dv[None, :] * w[:, None]
        # nearest_points is a plan query. Interpolate the actual rail height
        # at the splice so matching post lines also meet vertically.
        height_rails = [line for line in built if line.has_z and line.distance(q) < 1e-5]
        if height_rails:
            heights = [line.interpolate(line.project(q)).z for line in height_rails]
            dz = min((z - Zs[end] for z in heights), key=abs)
            if abs(dz) <= RAIL_CONTINUE_DZ:
                Zs[idx] += dz * w
        m["joined_ends"] = m.get("joined_ends", 0) + 1
        if queue:
            for it in queue:                       # the rail it lands on: no turned-down terminal at that end
                for e_ in (0, -1):
                    if float(np.hypot(*(it["P"][e_] - xy))) < 6.0:
                        t_ = list(it["term"])
                        t_[e_] = False
                        it["term"] = tuple(t_)
        return True

    k = 0
    while k < len(P):
        if not keep[k]:
            k += 1
            continue
        kk = k
        while kk + 1 < len(P) and keep[kk + 1]:
            kk += 1
        if kk - k + 1 >= GUARDRAIL_MIN_RUN:
            Ps = P[k:kk + 1].copy()
            Zs = np.asarray(Z[k:kk + 1], float).copy()
            # a cut made by the dedup is not a free end (the other rail carries on there)
            t0, t1 = term[0] and k == 0, term[1] and kk == len(P) - 1
            if allb is not None:
                if k > 0:
                    join(Ps, Zs, 0)
                if kk < len(P) - 1:
                    join(Ps, Zs, -1)
            it = {"P": Ps, "Z": Zs, "key": key, "tall": tall[k:kk + 1], "term": (t0, t1),
                  "dense": None if dense is None else np.asarray(dense, bool)[k:kk + 1],
                  "dark": None if dark is None else np.asarray(dark, bool)[k:kk + 1]}
            if queue is not None:
                queue.append(it)
            else:
                direct = [it]
                _clip_rails_to_pavement(direct, lin.buf.parts, m)
                for safe in direct:
                    guardrail(lin, safe["P"], safe["Z"], key, safe["tall"], safe["term"],
                              dense=safe["dense"], dark=safe["dark"])
                    built.append(LineString(np.column_stack([safe["P"], safe["Z"]])))
            if queue is not None:
                built.append(LineString(np.column_stack([Ps, Zs])))
        else:
            m["dedup_dropped_pts"] = m.get("dedup_dropped_pts", 0) + (kk - k + 1)
        k = kk + 1
    m["dedup_skipped_pts"] = m.get("dedup_skipped_pts", 0) + int((~keep).sum())


def _join_free_ends(queue, m):
    """ADR 0117 (p0_kerb_merge_eye): an end of a run that stops within GUARDRAIL_JOIN_M of ANOTHER rail (a deck
    barrier starting 2 m beside the separator rail of the gore, two rails of one nose) swings onto it: the rails meet
    in a V / Y as on the orthophoto (E -781 N 76.5) instead of ending side by side. The end loses its terminal."""
    from shapely.geometry import LineString, Point
    from shapely.ops import nearest_points
    lines = [LineString(it["P"]) for it in queue]
    for i, it in enumerate(queue):
        Ps = it["P"]
        if len(Ps) < GUARDRAIL_JOIN_BLEND + 4:
            continue
        for end in (0, -1):
            # ADR 0123 (p0_kerb_merge_eye): the end of a DECK barrier stays on its cap - the barrier of the ramp deck
            # (E -750 N 77.4) was swung 2.5 m across the gap onto the barrier of the DK8 deck beside it (zigzag, a post
            # left alone, a beam end in the air). Ground rails still come to it.
            if it["tall"] is not None and bool(np.asarray(it["tall"])[end]):
                continue
            if end in it.get("nojoin", ()):
                continue
            pe = Point(Ps[end])
            # rails at the same level only (a deck rail passes over a ground rail without meeting it)
            others = []
            for j, l in enumerate(lines):
                if j == i or l.distance(pe) > GUARDRAIL_JOIN_M:
                    continue
                Pj = queue[j]["P"]
                kj = int(np.argmin(np.hypot(Pj[:, 0] - Ps[end][0], Pj[:, 1] - Ps[end][1])))
                if abs(float(queue[j]["Z"][kj]) - float(it["Z"][end])) < 1.0:
                    others.append(l)
            if not others:
                continue
            allb = shapely.union_all(others)
            d = allb.distance(pe)
            if not (0.3 < d <= GUARDRAIL_JOIN_M):
                continue
            q = nearest_points(allb, pe)[0]
            dv = np.array([q.x, q.y]) - Ps[end]
            u = np.linspace(1.0, 0.0, GUARDRAIL_JOIN_BLEND + 1)[:-1]
            w = u * u * (3 - 2 * u)
            idx = np.arange(GUARDRAIL_JOIN_BLEND) if end == 0 else len(Ps) - 1 - np.arange(GUARDRAIL_JOIN_BLEND)
            Ps[idx] += dv[None, :] * w[:, None]
            t_ = list(it["term"])
            t_[end] = False
            it["term"] = tuple(t_)
            m["joined_free_ends"] = m.get("joined_free_ends", 0) + 1
        lines[i] = LineString(Ps)


RAIL_CONTINUE_M = 2.5       # ADR 0144: a deck run end with another rail end this close (and within RAIL_CONTINUE_DZ) carries on
RAIL_CONTINUE_DZ = 0.8


def _mark_free_deck_ends(queue, m=None):
    """ADR 0144 (REVIEW s14-0123 P1-1, "koniec tasmy wisi bez zakonczenia"): it["term_tall"] = (start, end), True where
    a DECK end of a run has no other rail end within RAIL_CONTINUE_M at its level - that end gets a turned-down
    terminal. Ends that another run continues (next chain of the same deck, a ground rail led onto it) stay as they
    are, as do ends whose terminal was cancelled (authored `free_ends`, joins)."""
    ends = []
    for i, it in enumerate(queue):
        for e_ in (0, -1):
            ends.append((i, np.asarray(it["P"][e_], float), float(it["Z"][e_])))
    for i, it in enumerate(queue):
        tl = it.get("tall")
        flags = []
        for e_ in (0, -1):
            free = False
            if tl is not None and len(tl) and bool(np.asarray(tl)[e_]) and it["term"][0 if e_ == 0 else 1]:
                p, z = np.asarray(it["P"][e_], float), float(it["Z"][e_])
                free = not any(j != i and float(np.hypot(*(q - p))) <= RAIL_CONTINUE_M and abs(zq - z) <= RAIL_CONTINUE_DZ
                               for j, q, zq in ends)
            flags.append(free)
        it["term_tall"] = tuple(flags)
        if m is not None:
            m["deck_free_ends"] = m.get("deck_free_ends", 0) + int(sum(flags))


ROW_DUP_GAP_M = 0.5       # M29 / ADR 0141 P2 (edge-west): two rail rows running parallel closer than this ...
ROW_DUP_COMMON_M = 0.5    # ... over a common span longer than this are one doubled row: the shorter is dropped
ROW_DUP_ANGLE_DEG = 25.0
ROW_DUP_JOIN_ZONE = 10    # points (1 m) at a run end: a join there (V / Y at a nose, ADR 0117) is not a doubling


def _drop_doubled_rows(queue, m=None):
    """M29 / ADR 0141 P2: remove doubled rail rows - pairs that run parallel (within ROW_DUP_ANGLE_DEG),
    come closer than ROW_DUP_GAP_M over a common span longer than ROW_DUP_COMMON_M. The shorter run is
    dropped (authored rails are traced, they stay). Proximity within ROW_DUP_JOIN_ZONE of a run end is an
    intended join (_join_free_ends), not a doubling."""
    from scipy.spatial import cKDTree
    keep = [True] * len(queue)
    lines = [np.asarray(it["P"], float) for it in queue]
    lens = [float(np.hypot(*np.diff(P, axis=0).T).sum()) if len(P) > 1 else 0.0 for P in lines]
    dense = []
    for P in lines:
        s = np.concatenate([[0.0], np.cumsum(np.hypot(*np.diff(P, axis=0).T))])
        u = np.arange(0.0, max(s[-1], 1e-9), 0.5)
        dense.append(np.column_stack([np.interp(u, s, P[:, 0]), np.interp(u, s, P[:, 1])]))
    trees = [cKDTree(d) for d in dense]
    for i in range(len(queue)):
        if not keep[i]:
            continue
        for j in range(i + 1, len(queue)):
            if not keep[j]:
                continue
            A, B = lines[i], lines[j]
            a, b = A[-1] - A[0], B[-1] - B[0]
            na, nb = np.hypot(*a), np.hypot(*b)
            if na < 1e-9 or nb < 1e-9 or abs(float(a @ b) / (na * nb)) < np.cos(np.radians(ROW_DUP_ANGLE_DEG)):
                continue
            d, kj = trees[j].query(dense[i])
            sa = np.concatenate([[0.0], np.cumsum(np.hypot(*np.diff(dense[i], axis=0).T))])
            sb = np.concatenate([[0.0], np.cumsum(np.hypot(*np.diff(dense[j], axis=0).T))])
            za = min(ROW_DUP_JOIN_ZONE, 0.3 * sa[-1])      # a join sits at a run end; shorter runs have a shorter zone
            zb_ = min(ROW_DUP_JOIN_ZONE, 0.3 * sb[-1])
            inner = ((sa > za) & (sa < sa[-1] - za) & (sb[kj] > zb_) & (sb[kj] < sb[-1] - zb_))
            if float(np.where(inner, d, np.inf).min()) >= ROW_DUP_GAP_M:
                continue
            u = (A[-1] - A[0]) / na
            t = (dense[j] - A[0]) @ u
            if float(min(t.max(), na) - max(t.min(), 0.0)) <= ROW_DUP_COMMON_M:
                continue
            # the shorter run is the duplicate; an authored (traced) rail is never the one dropped
            cand = [k for k in (i, j) if not str(queue[k]["key"]).startswith("authored:")]
            if not cand:
                continue
            drop = min(cand, key=lambda k: lens[k])
            keep[drop] = False
    removed = [it["key"] for it, kp in zip(queue, keep) if not kp]
    if removed:
        queue[:] = [it for it, kp in zip(queue, keep) if kp]
        if m is not None:
            m["doubled_rows_removed"] = m.get("doubled_rows_removed", 0) + len(removed)
            m["doubled_rows_keys"] = removed


# WORKING_VALUE: clear pavement + hardware envelope + beam simplification tolerance.
GUARDRAIL_PAVEMENT_CLEAR_M = 0.25
GUARDRAIL_ENVELOPE_M = 0.20 + RAIL_DP_M
AUTHORED_RAIL_FIT_MAX_M = 0.75  # bounded adaptation of traced posts to the final generated carriageway
RULE_RAIL_FIT_MAX_M = 0.25      # WORKING_VALUE (c-regress-cli): ... of rule runs (offset rules, not traced posts)


def _fit_authored_rails_to_pavement(queue, parts, m=None, rule=False):
    """Keep traced rails behind the final road edge after width/placement changes.

    A small lateral correction is preferable to deleting a whole median rail.
    Only move to the exterior of the complete road clearance envelope; a narrow
    median with no room remains blocked and is cut by the segment safety pass.
    """
    from shapely.ops import nearest_points
    from roads.surface_safety import SurfaceIndex, carriageway, island, own_shoulder
    # rule=True (c-regress-cli): rule runs too, by at most RULE_RAIL_FIT_MAX_M and with their own flush shoulder
    # exempt as in _clip_rails_to_pavement. C, w173956078 R deck->approach transition at E -731 N 49: the twin
    # carriageway w173956079 widened by D94 left the post line 0.41 m from its lanes (0.47 m needed) and 5 m of
    # the transition were cut, leaving the deck barrier end in the air; 0.06 m towards its own road clears both.
    if rule:
        authored = [it for it in queue if own_shoulder(it["key"]) is not None]
        fit_max = RULE_RAIL_FIT_MAX_M
    else:
        authored = [it for it in queue if str(it["key"]).startswith("authored:")]
        fit_max = AUTHORED_RAIL_FIT_MAX_M
    if not authored:
        return
    road, islands = SurfaceIndex(parts, carriageway), SurfaceIndex(parts, island)
    radius = GUARDRAIL_PAVEMENT_CLEAR_M + GUARDRAIL_ENVELOPE_M
    moved = 0
    for it in authored:
        P, Z = np.asarray(it["P"], float).copy(), np.asarray(it["Z"], float)
        excl = own_shoulder(it["key"]) if rule else None
        for k, (p, z) in enumerate(zip(P, Z)):
            point = Point(p)
            zone = point.buffer(radius + fit_max + 0.02)
            driven = road.near(zone, z, z, exclude=excl).difference(islands.near(zone, z, z))
            blocked = driven.buffer(radius + 0.01)
            if blocked.is_empty or not blocked.covers(point):
                continue
            q = np.asarray(nearest_points(point, blocked.boundary)[1].coords[0])
            if np.linalg.norm(q - p) <= fit_max:
                P[k] = q
                moved += 1
        it["P"] = P
    if m is not None:
        m["rule_pavement_fit_pts" if rule else "authored_pavement_fit_pts"] = moved


def _clip_rails_to_pavement(queue, parts, m=None):
    """Check whole segments AFTER smoothing/joins; never reconnect across a cut.

    Height filtering preserves rails above underpasses. Raised islands are refuges,
    including where an underlying carriageway ribbon has not been cut out.
    """
    from roads.surface_safety import SurfaceIndex, carriageway, island, own_shoulder
    road, islands = SurfaceIndex(parts, carriageway), SurfaceIndex(parts, island)
    out, removed = [], 0
    radius = GUARDRAIL_PAVEMENT_CLEAR_M + GUARDRAIL_ENVELOPE_M
    for it in queue:
        P, Z = np.asarray(it["P"]), np.asarray(it["Z"])
        # c-regress-cli: a rule run is checked against every surface except the flush asphalt shoulder of the side
        # profile it was laid out from (posts on the gravel shoulder 0.25 m behind it, ADR 0272): with it, the
        # deck->approach transitions of all seven C deck ends were cut and the deck barriers ended in the air
        excl = own_shoulder(it["key"])
        safe = []
        for k in range(len(P) - 1):
            seg = shapely.LineString(P[k:k + 2])
            zone = seg.buffer(radius)
            lo, hi = float(min(Z[k:k + 2])), float(max(Z[k:k + 2]))
            driven = road.near(zone, lo, hi, exclude=excl).difference(islands.near(zone, lo, hi))
            safe.append(driven.is_empty or not seg.intersects(driven.buffer(radius)))
        k = 0
        while k < len(safe):
            if not safe[k]:
                removed += 1
                k += 1
                continue
            end = k
            while end + 1 < len(safe) and safe[end + 1]:
                end += 1
            if end - k + 2 >= GUARDRAIL_MIN_RUN:
                item = dict(it)
                for field in ("P", "Z", "tall", "dense", "dark"):
                    if it.get(field) is not None:
                        item[field] = np.asarray(it[field])[k:end + 2].copy()
                item["term"] = (it["term"][0] if k == 0 else True,
                                it["term"][1] if end == len(safe) - 1 else True)
                out.append(item)
            k = end + 1
    queue[:] = out
    if m is not None:
        m["pavement_cut_segments"] = m.get("pavement_cut_segments", 0) + removed


def _flush_rails(lin, m=None):
    queue = getattr(lin, "rail_queue", None) or []
    _fit_authored_rails_to_pavement(queue, lin.buf.parts, m)
    _fit_authored_rails_to_pavement(queue, lin.buf.parts, m, rule=True)
    _join_authored_deck_ends(queue, m)
    if queue and m is not None:
        _join_free_ends(queue, m)
    _drop_doubled_rows(queue, m)
    _clip_rails_to_pavement(queue, lin.buf.parts, m)
    _mark_free_deck_ends(queue, m)
    for it in queue:
        guardrail(lin, it["P"], it["Z"], it["key"], it["tall"], it["term"], it.get("term_tall", (False, False)),
                  dense=it.get("dense"), dark=it.get("dark"))
    lin.rail_queue = None
    lin.rail_runs = [{"key": it["key"], "P": np.asarray(it["P"], float), "Z": np.asarray(it["Z"], float),
                      "tall": np.zeros(len(it["P"]), bool) if it["tall"] is None else np.asarray(it["tall"], bool),
                      "term": tuple(it["term"]), "term_tall": tuple(it.get("term_tall", (False, False)))} for it in queue]
    return [bool(np.all(it["tall"])) for it in queue]


def _join_authored_deck_ends(queue, m=None):
    """Adapt pinned expansion joints to the final deck cap, never to another traced rail.

    ``nojoin`` prevents the two rails of a separator being swung onto one another.
    A continued deck endpoint is different: widening or the bridge asphalt buffer
    can move it away from the original trace. Match its level and outgoing tangent
    before blending the traced end onto it. The final pavement pass still checks
    every resulting segment.
    """
    joined = 0
    for it in queue:
        if not str(it["key"]).startswith("authored:") or len(it["P"]) < GUARDRAIL_JOIN_BLEND + 2:
            continue
        for end in it.get("nojoin", ()):
            p = it["P"][end]
            incoming = p - it["P"][1 if end == 0 else -2]
            incoming /= max(np.linalg.norm(incoming), 1e-9)
            candidates = []
            for other in queue:
                if other is it or str(other["key"]).startswith("authored:") or other.get("tall") is None:
                    continue
                for e in (0, -1):
                    if not other["tall"][e]:
                        continue
                    q = other["P"][e]
                    d = float(np.linalg.norm(q - p))
                    outgoing = other["P"][1 if e == 0 else -2] - q
                    outgoing /= max(np.linalg.norm(outgoing), 1e-9)
                    if (d <= RAIL_CONTINUE_M and abs(float(other["Z"][e] - it["Z"][end])) <= RAIL_CONTINUE_DZ
                            and float(incoming @ outgoing) >= 0.5 and float((q - p) @ incoming) >= -0.1):
                        candidates.append((d, other, e))
            if not candidates:
                continue
            _, other, e = min(candidates, key=lambda x: x[0])
            idx = np.arange(GUARDRAIL_JOIN_BLEND) if end == 0 else len(it["P"]) - 1 - np.arange(GUARDRAIL_JOIN_BLEND)
            u = np.linspace(1., 0., GUARDRAIL_JOIN_BLEND + 1)[:-1]
            weight = u * u * (3 - 2 * u)
            it["P"][idx] += (other["P"][e] - p)[None, :] * weight[:, None]
            it["Z"][idx] += (other["Z"][e] - it["Z"][end]) * weight
            terms = list(other["term"])
            terms[0 if e == 0 else 1] = False
            other["term"] = tuple(terms)
            joined += 1
    if m is not None:
        m["authored_deck_joins"] = joined


PARAPET_BARRIER_MIN_M = 1.0   # ADR 0144: no generic deck balustrade within this of a road barrier (W-beam + upper beam)


def drop_parapets_at_barriers(buf, runs, m=None, extra=()):
    """ADR 0144 (REVIEW s14-0123 P1-1): the generic balustrade of a deck edge (roads.meshing.build_bridge_extras, src
    "<chain>:parapet", 0.15 m in from the cap edge) and the road barrier of the same cap (posts 0.2-0.4 m in from that
    edge) are two rail systems 0.1-0.3 m apart: on p0_kerb_merge_eye the W-beam ran through the balustrade posts for
    ~10 m. One system per edge: where a deck barrier (W-beam + upper box beam at BRIDGE_BARRIER_H - a barrier-railing)
    runs within PARAPET_BARRIER_MIN_M, the balustrade triangles are dropped. Hero viaducts carry their authored
    railing in the asset (measured off photos, e.g. Mapillary 454716650857984); their generic balustrade goes either way (here or in
    hero_bridge.apply, which counts both). Returns the
    number of triangles removed."""
    from scipy.spatial import cKDTree
    pts = []
    for r in runs:
        tl = np.asarray(r["tall"], bool)
        if tl.sum() < 2:
            continue
        P3 = np.column_stack([r["P"], r["Z"]])[tl]
        # runs are sampled every ~1 m: densify to 0.25 m so the distance to the polyline is right to a few cm
        u = np.linspace(0.0, len(P3) - 1.0, 4 * (len(P3) - 1) + 1)
        pts.append(np.column_stack([np.interp(u, np.arange(len(P3)), P3[:, d]) for d in range(3)]))
    # ADR 0159: cap edges whose barrier is a plain ground W-beam (filled median) or is authored away (no_guardrail)
    # do not get the generic balustrade back either (it reappeared on the SW median cap of the Putry SE ramp)
    pts += [np.asarray(e, float) for e in extra if len(e)]
    if not pts:
        return 0
    A = np.concatenate(pts)
    tree = cKDTree(A[:, :2])
    removed = 0
    for p in buf.parts:
        if p.layer != "bridge" or not p.src.endswith(":parapet") or not len(p.T):
            continue
        cen = p.V[p.T].mean(1)
        d, k = tree.query(cen[:, :2])
        near = (d < PARAPET_BARRIER_MIN_M) & (np.abs(cen[:, 2] - A[k, 2]) < 2.5)
        if near.any():
            removed += int(near.sum())
            p.T = p.T[~near]
            # per part, for the accounting of hero viaducts (hero_bridge.apply: "generic dressing the asset replaces")
            by_src = buf.__dict__.setdefault("parapet_dropped", {})
            by_src[p.src] = by_src.get(p.src, 0) + int(near.sum())
    if m is not None:
        m["parapet_tris_dropped"] = removed
    return removed


STRUCT_GUARD_GAP_M = 8.0     # WORKING_VALUE (ADR 0110): a ground carriageway edge this close to a viaduct / walled ramp
STRUCT_GUARD_MIN_H = 1.0     # ... standing at least this high above it gets a barrier on that side


def _structures(net):
    """[(chain id, deck polygon, KD-tree of deck axis points, their heights)] of bridges and walled ramps."""
    from scipy.spatial import cKDTree
    from shapely.geometry import LineString
    out = []
    for c in net.chains:
        if c.meta.get("absorbed"):
            continue
        msk = np.asarray(c.bridge, bool).copy()
        wl = c.meta.get("walled")
        if wl is not None:
            msk |= np.asarray(wl, bool)
        idx = np.where(msk)[0]
        if len(idx) < 3:
            continue
        for run in np.split(idx, np.where(np.diff(idx) > 1)[0] + 1):
            if len(run) < 3:
                continue
            pts = c.line.p[run]
            half = float(np.max(c.hw[run])) + S.KERB_TOP_W + bridge_cap_w(c)
            out.append((c.id, LineString(pts).buffer(half, cap_style="flat"), cKDTree(pts),
                        np.asarray(c.crossfall_z(c.line.s[run], 0.0), float)))
    return out


# build #3 / world-fix-b3-s24: twin decks side by side with a narrow gap (C, DK8 eastbound w173956078 beside the Putry
# ramp w173956079 at E -749...-740 N 50: cap 0.145 m, the ramp lanes 1.15-1.65 m beyond it after D94). A cap narrower
# than 0.30 m carries no barrier (deck_edge), so the deck barrier stopped in the air before the ramp deck.
# Road practice for parallel structures with a narrow joint: the gap is covered and ONE double-sided barrier stands
# in the central reserve between the two carriageways instead of a barrier on each inner deck edge (EN 1317-2 median
# use; GDDKiA "Wytyczne stosowania drogowych barier ochronnych na drogach krajowych" 2010 - clause UNVERIFIED).
# The rail is placed in the middle of the clear gap; below TWIN_SHARED_MIN_M there is no room for it (post line
# GUARDRAIL_PAVEMENT_CLEAR_M + envelope from each carriageway), above TWIN_SHARED_MAX_M the decks are separate.
TWIN_SHARED_MAX_M = 2.5      # WORKING_VALUE: clear gap between the two carriageways (lane edge to lane edge)
TWIN_SHARED_MIN_M = 1.0      # WORKING_VALUE: 2 x (0.25 m clear + 0.22 m hardware envelope) + tolerance
TWIN_SHARED_DZ = 0.8         # same level (a deck over a ground road is not a twin)


def _deck_carriageways(net):
    """[(chain id, carriageway polygon of its deck stretches (lanes only, no cap), KD-tree of axis points, heights)]."""
    from scipy.spatial import cKDTree
    from shapely.geometry import LineString
    out = []
    for c in net.chains:
        if c.meta.get("absorbed"):
            continue
        idx = np.where(np.asarray(c.bridge, bool))[0]
        if len(idx) < 3:
            continue
        for run in np.split(idx, np.where(np.diff(idx) > 1)[0] + 1):
            if len(run) < 3:
                continue
            pts = c.line.p[run]
            polys = [LineString(pts[i:i + 2]).buffer(float(max(c.hw[run[i]], c.hw[run[i + 1]])), cap_style="flat")
                     for i in range(len(run) - 1)]
            out.append((c.id, shapely.union_all(polys), cKDTree(pts),
                        np.asarray(c.crossfall_z(c.line.s[run], 0.0), float)))
    return out


def _twin_deck_gap(c, ss, sgn, hw, zg, decks):
    """Clear gap (m) from the edge of chain c on side sgn to the carriageway of ANOTHER deck at the same level, per
    station; inf where there is none within TWIN_SHARED_MAX_M."""
    E = c.line.offset_point(ss, sgn * hw)
    E_out = c.line.offset_point(ss, sgn * (hw + TWIN_SHARED_MAX_M + 0.5))
    gap = np.full(len(ss), np.inf)
    if not len(ss):
        return gap
    lo, hi = E.min(0) - 5.0, E.max(0) + 5.0
    for cid, poly, tree, z in decks:
        if cid == c.id:
            continue
        b = poly.bounds
        if b[0] > hi[0] or b[2] < lo[0] or b[1] > hi[1] or b[3] < lo[1]:
            continue
        pts = shapely.points(E)
        d = shapely.distance(poly, pts)
        # on the outer side only: the other deck is crossed by the probe going outwards, not behind this chain
        hit = shapely.intersects(poly, shapely.linestrings(np.stack([E, E_out], axis=1)))
        cand = hit & (d < TWIN_SHARED_MAX_M) & ~shapely.contains(poly, pts)
        if not cand.any():
            continue
        _, k = tree.query(E[cand])
        same = np.abs(z[k] - zg[cand]) <= TWIN_SHARED_DZ
        ii = np.where(cand)[0][same]
        gap[ii] = np.minimum(gap[ii], d[ii])
    return gap


def _twin_gap_cover(lin, c, ss, sgn, o_in, o_out, z, src):
    """Concrete cover strip over this deck's half of a twin-deck gap (contiguous 1 m stations only)."""
    quads = []
    for i in range(len(ss) - 1):
        if ss[i + 1] - ss[i] > 1.01 or o_out[i] <= o_in[i] or o_out[i + 1] <= o_in[i + 1]:
            continue
        s2 = ss[i:i + 2]
        a = c.line.offset_point(s2, sgn * o_in[i:i + 2])
        b = c.line.offset_point(s2, sgn * o_out[i:i + 2])
        pts = [(*a[0], z[i]), (*a[1], z[i + 1]), (*b[1], z[i + 1]), (*b[0], z[i])]
        if sgn < 0:
            pts = pts[::-1]
        quads.append((pts, [(0, 0), (1, 0), (1, 1), (0, 1)]))
    _quads(lin, "bridge", "bridge_concrete", quads, src)


def _beside_structure(c, ss, sgn, hw, zg, structs):
    """Stations of chain c whose edge on side sgn runs beside (not under) a viaduct / walled ramp of another chain."""
    E = c.line.offset_point(ss, sgn * (hw + 0.75))
    Eo = c.line.offset_point(ss, sgn * (hw + 4.75))
    res = np.zeros(len(ss), bool)
    lo, hi = E.min(0) - 15.0, E.max(0) + 15.0
    for cid, poly, tree, z in structs:
        if cid == c.id:
            continue
        b = poly.bounds
        if b[0] > hi[0] or b[2] < lo[0] or b[1] > hi[1] or b[3] < lo[1]:
            continue
        d0 = shapely.distance(poly, shapely.points(E))
        d1 = shapely.distance(poly, shapely.points(Eo))
        cand = (d0 > 1.0) & (d0 < STRUCT_GUARD_GAP_M) & (d1 < d0 - 1.0)
        if not cand.any():
            continue
        _, k = tree.query(E[cand])
        ok = z[k] - zg[cand] > STRUCT_GUARD_MIN_H
        res[np.where(cand)[0][ok]] = True
    return res


def _approach_transition_mask(br, transition_m):
    """M29 / ADR 0144 pkt 3: bool mask of the ground stations within transition_m past an end of a bridge
    stretch where the chain continues - the approach the deck barrier is extended onto (przejście z pomostu
    na dojazd; § 80 rozporządzenia o drogowych obiektach inżynierskich: the barrier of the bridge structure
    is carried past the structure onto the approach). Stations are 1 m apart."""
    br = np.asarray(br, bool)
    n = len(br)
    t = int(round(transition_m))
    mask = np.zeros(n, bool)
    idx = np.where(br)[0]
    for run in np.split(idx, np.where(np.diff(idx) > 1)[0] + 1):
        if len(run) < 2:
            continue
        a, b = int(run[0]), int(run[-1])
        if a > 0:
            mask[max(0, a - t):a] = True
        if b < n - 1:
            mask[b + 1:min(n, b + 1 + t)] = True
    return mask


def rural_barrier_line(mats, hw, zg):
    """Post line of a W-beam on a kerbless (RURAL) edge: lateral offset from the chain axis and base height, per
    station, from the shoulder the station carries in its side `mat` (ADR 0272, roads.xsec.decode).

    Legacy profile (mat 0: 1.00 m paved + 0.75 m ground): GUARDRAIL_OFFSET behind the paved shoulder, base at the
    height of the paved edge - exactly as before ADR 0272, so regions without a shoulder code keep their barriers.
    Coded shoulders: GUARDRAIL_OFFSET behind the paved part but never closer than GUARDRAIL_GROUND_EDGE_M to the
    outer edge of the ground part (the post stands on the shoulder, not in the ditch slope), base on the shoulder
    surface there (paved crossfall, then SHOULDER_CROSSFALL)."""
    from roads import xsec as XS
    mats = np.asarray(mats)
    hw = np.asarray(hw, float)
    zg = np.asarray(zg, float)
    dims = np.array([XS.decode(int(v)) for v in mats], float).reshape(-1, 2)
    paved, ground = dims[:, 0], dims[:, 1]
    coded = mats >= XS.SHOULDER_CODE
    into = np.where(coded, np.clip(np.minimum(S.GUARDRAIL_OFFSET, ground - GUARDRAIL_GROUND_EDGE_M), 0.0, None),
                    S.GUARDRAIL_OFFSET)
    off = hw + paved + into
    zb = zg - S.CROSSFALL * paved - np.where(coded, S.SHOULDER_CROSSFALL * into, 0.0)
    return off, zb


GUARDRAIL_GROUND_EDGE_M = 0.25      # WORKING_VALUE (ADR 0272): post line at least this far inside the ground shoulder edge


def guardrails(lin, net, zground, report):
    from scipy import ndimage
    m = {"bridge": 0.0, "median": 0.0, "embankment": 0.0, "structure": 0.0, "approach": 0.0}
    names = ["", "bridge", "median", "embankment", "structure", "approach"]
    built = []
    drops, runs = [], []
    structs = _structures(net)
    twin_decks = None            # world-fix-b3-s24: built lazily (only chains with a cap < 0.30 m need it)
    # ADR 0117: authored rails are built FIRST (they are traced; the rule runs give way and join them); runs are
    # queued so that a later join can still cancel the turned-down terminal of the rail it lands on
    lin.rail_queue = []
    # ADR 0100: authored guardrails on kerbed separators traced on the orthophoto (`kind: guardrail`, polyline_en in
    # region-local E/N). ADR 0159 after4: the beam face is on the LEFT normal (-dy, dx) of the drawing direction, as for
    # every run (guardrail()); the earlier wording "road on the RIGHT" was wrong - the median rail of the Putry SE
    # ramp, drawn that way, showed its posts to the carriageway (SBS frame 3678296072299092)
    m["authored"] = 0.0
    surf_top = None
    for o in getattr(net, "authored", None) or []:
        if o.get("kind") != "guardrail":
            continue
        Q = np.asarray(o.get("polyline_en") or [], float)
        if Q.ndim != 2 or len(Q) < 2:
            net.overrides_stale.append(o["id"])
            continue
        sq = np.concatenate([[0.0], np.cumsum(np.hypot(*np.diff(Q, axis=0).T))])
        u = np.linspace(0.0, sq[-1], max(2, int(np.ceil(sq[-1])) + 1))
        P = np.column_stack([np.interp(u, sq, Q[:, 0]), np.interp(u, sq, Q[:, 1])])
        Z = lin.z(P)
        if not np.isfinite(Z).all():
            net.overrides_stale.append(o["id"])
            continue
        # ADR 0144: an authored rail stands on the exact top of the surface under it (island paving, kerb top), not on
        # the 1 m raster that blends an island top with the carriageway beside it (the rails of dk8-ramp-split-island
        # stood 0.65 m into the paving: beam top 0.10 m above it), and it does not dive into a short dip of the ground
        # (the 3 m of grass between the island end and the deck joint: the beam end hung 0.75 m low beside the deck
        # barrier it leads to) - dips shorter than RAIL_DIP_M are bridged at the height of their shoulders.
        if surf_top is None:
            surf_top = SurfaceTop(lin.buf.parts)
        zt = np.array([surf_top.top(float(e_), float(n_)) for e_, n_ in P])
        Z = np.where(np.isfinite(zt), np.maximum(Z, zt), Z)
        Z = _bridge_dips(Z)
        # ADR 0123: authored rails are not deduplicated against each other (two traced rails of one separator, 1.5 m
        # apart: the second was cut away by the 2.5 m ground rule) - only the rule runs give way to them
        own = []
        # ADR 0159: `post_spacing_m` <= 2 = posts every 2 m (read off the orthophoto), else the 4 m ground rule
        dn = np.ones(len(P), bool) if float(o.get("post_spacing_m") or 4.0) <= 2.0 else None
        # ADR 0159 after5: `beside_structure: true` = the rail continues a run of the "beside a viaduct" rule: its key
        # ends with ":structure", so it goes to the bridge mesh of its chunk like that run (ADR 0110). As a furniture
        # part the 14 m of biezenstwa-link-barrier-se-end were a new barrier_steel primitive of chunk 6_6 (+1 draw,
        # +1 shadow caster on twelve control cameras).
        akey = f"authored:{o['id']}" + (":structure" if o.get("beside_structure") else "")
        _dedup_guardrail(lin, P, Z, akey, own, m, dense=dn)
        # ADR 0123 b4: `free_ends: [start, end]` (drawing order), False = that end stays where it was traced, without
        # a turned-down terminal (the east end of dk8-ramp-split-barrier-n stops at the expansion joint of the ramp
        # deck: _join_free_ends swung its last 8 m onto the OTHER rail of the separator, 1.4 m away)
        fe = o.get("free_ends")
        mine = [it for it in lin.rail_queue if it["key"] == akey]
        if fe and mine:
            for it, e_, keep_ in ((mine[0], 0, fe[0]), (mine[-1], -1, fe[1])):
                if not keep_:
                    it.setdefault("nojoin", set()).add(e_)
                    t_ = list(it["term"])
                    t_[e_] = False
                    it["term"] = tuple(t_)
        built.extend(own)
        net.overrides_applied.append({"id": o["id"], "targets": [f"guardrail@{P[0][0]:.0f},{P[0][1]:.0f}"]})
        m["authored"] += float(sq[-1])
    # ADR 0159: authored `kind: no_guardrail` zones (polygon_en) - no RULE barrier inside (photo / orthophoto shows
    # none); authored rails are not affected
    nozones = []
    for o in getattr(net, "authored", None) or []:
        if o.get("kind") != "no_guardrail":
            continue
        Q = np.asarray(o.get("polygon_en") or [], float)
        if Q.ndim != 2 or len(Q) < 3:
            net.overrides_stale.append(o["id"])
            continue
        nozones.append((o["id"], shapely.Polygon(Q), [0]))
    m["no_guardrail"] = 0.0
    par_extra = []
    for c in net.chains:
        if c.meta.get("absorbed"):
            continue
        s0, s1 = c.t_a, c.length - c.t_b
        if s1 - s0 < 10:
            continue
        ss = np.arange(s0, s1, 1.0)
        hw = c.hw_at(ss)
        br = c.bridge[c.idx(ss)]
        # ADR 0159: bridge_style `barrier: dark_rails` - painted deck barrier with rails under the W-beam
        dark_style = bridge_style(c).get("barrier") == "dark_rails"
        # ADR 0330: bridge_style `barrier: wbeam` - a plain W-beam on posts on the deck, no upper box beam (Tykocin DW671
        # truss bridge: Commons "Tykocin Most drogowy 08 / 09", single W-beam at the truss line)
        wbeam_style = bridge_style(c).get("barrier") == "wbeam"
        for side, sgn in (("L", 1.0), ("R", -1.0)):
            prm = [side_params(c, side, s) for s in ss]
            kinds = np.array([p[0] for p in prm])
            kh = np.array([p[1] for p in prm])
            kw = np.array([p[2] for p in prm])
            kmat = np.array([p[4] for p in prm])
            ext = np.array([side_extent(*p) for p in prm])
            zg = c.crossfall_z(ss, sgn * hw)
            want = np.zeros(len(ss), int)            # 1 bridge, 2 median, 3 embankment, 4 beside a structure, 5 deck->approach transition (M29)
            off = np.zeros(len(ss))
            zb = zg.copy()
            # bridges: barrier-railing on the cap, BRIDGE_BARRIER_EDGE_M in from its outer edge (ADR 0110: the
            # orthophoto of the Biezenstwa decks has it 0.2-0.4 m from the deck edge, 0.8-1.0 m behind the kerb)
            # Match the active cap used by build_bridge_extras. A smoothed cap
            # narrows below 0.90 m near the abutment: dropping it there left a
            # several-metre gap before the ground approach barrier.
            deck_edge = br & (kmat != MAT_FLUSH_ROAD) & (kw >= 0.30)
            want[deck_edge] = 1
            # ADR 0117: the post line keeps BRIDGE_BARRIER_EDGE_M to the cap edge on a 1.5 m cap; on a narrower cap
            # (bridge_style cap_w, Biezenstwa 1.0 m) the beam face stands BRIDGE_BARRIER_FACE_M behind the kerb face
            # (Mapillary 454716650857984: edge line -> face ~1.25 m, kerb -> face ~0.7 m) but never closer than
            # BRIDGE_BARRIER_EDGE_MIN_M to the cap edge
            # ADR 0123: on a narrow cap the face distance rules (0.42 m: the post line may stand further than
            # BRIDGE_BARRIER_EDGE_M from the cap edge); the 1.5 m caps keep BRIDGE_BARRIER_EDGE_M as before
            # ADR 0146: bridge_style `barrier_face_m` (Putry decks: posts ~0.7 m behind the kerb face on 494288)
            face_m = float(bridge_style(c).get("barrier_face_m") or S.BRIDGE_BARRIER_FACE_M)
            edge = kw[br] + S.KERB_TOP_W - (face_m + W_BACK + 0.083)
            edge = np.where((kw[br] < 1.3) | bool(bridge_style(c).get("barrier_at_kerb")),
                            np.maximum(edge, S.BRIDGE_BARRIER_EDGE_MIN_M),
                            np.clip(edge, S.BRIDGE_BARRIER_EDGE_MIN_M, S.BRIDGE_BARRIER_EDGE_M))
            off[br] = hw[br] + S.KERB_TOP_W + kw[br] - edge + np.where(kinds[br] == BRIDGE, S.BRIDGE_CLEAR_M, 0.0)
            zb[br] = zg[br] + S.BRIDGE_KERB_H
            # world-fix-b3-s24: a cap too narrow for a barrier beside a twin deck -> one shared median rail in the
            # middle of the gap (TWIN_SHARED_*); the other deck's inner rule rail is deduplicated onto it
            narrow = br & (kmat != MAT_FLUSH_ROAD) & (kw < 0.30)
            if narrow.any():
                if twin_decks is None:
                    twin_decks = _deck_carriageways(net)
                ni = np.where(narrow)[0]
                gap = _twin_deck_gap(c, ss[ni], sgn, hw[ni], zg[ni], twin_decks)
                ok = (gap >= TWIN_SHARED_MIN_M) & (gap <= TWIN_SHARED_MAX_M)
                if ok.any():
                    tw = ni[ok]
                    deck_edge[tw] = True
                    want[tw] = 1
                    off[tw] = hw[tw] + 0.5 * gap[ok]
                    zb[tw] = zg[tw] + S.BRIDGE_KERB_H
                    m["twin_shared_pts"] = m.get("twin_shared_pts", 0) + int(ok.sum())
                    # gap cover plate under the shared rail: this deck's half, cap edge -> middle of the gap, 2 cm
                    # below the cap top (a wider cap of the other deck, if it reaches past the middle, stays on top)
                    _twin_gap_cover(lin, c, ss[tw], sgn, hw[tw] + S.KERB_TOP_W + kw[tw], hw[tw] + 0.5 * gap[ok],
                                    zg[tw] + S.BRIDGE_KERB_H - 0.02, f"{c.id}:{side}:twin_cover")
            med = (kinds == MEDIAN_RURAL) & ~br
            want[med] = 2
            off[med] = hw[med] + S.PAVED_SHOULDER_MEDIAN + S.GUARDRAIL_OFFSET
            zb[med] = zg[med] - 0.02
            rur = (kinds == RURAL) & ~br
            r_off, r_zb = rural_barrier_line(kmat, hw, zg)     # ADR 0272: on the shoulder the station really has
            drop = np.full(len(ss), -1e9)
            if rur.any():
                # embankment height = road edge minus the ground at the toe of the fill slope: berm 1 m +
                # slope 1:1.5 of a 2 m fill + 1 m = profile end + 5 m (the old probe at +2 m only ever saw
                # the berm, so the rule never fired); take the lowest of three probes (5, 7, 9 m)
                for extra in (5.0, 7.0, 9.0):          # zground = natural ground (NMT), not the conformed terrain
                    P_out = c.line.offset_point(ss, sgn * (hw + ext + extra))
                    drop = np.maximum(drop, zg - zground(P_out[:, 0], P_out[:, 1]))
                drops.append(float(drop[rur].max()))
                emb = rur & (drop > S.GUARDRAIL_EMBANKMENT_H)
                # extend 12 m each way (approach), close small gaps
                emb = ndimage.binary_dilation(emb, iterations=12) & rur
                want[emb] = 3
                off[emb], zb[emb] = r_off[emb], r_zb[emb]
            # ADR 0110 (gate-3 side-by-side #4b): W-beam along a ground carriageway that runs beside a viaduct or a
            # walled ramp, on the side facing it (Mapillary 500263111404933, 1259231227807789, 751431972202262: the
            # links at Rondo Biezenstwa). Rural edge: behind the paved shoulder; kerbed edge without a sidewalk:
            # GUARDRAIL_OFFSET behind the kerb. WORKING rule.
            if structs:
                kerbed = (kinds == URBAN) & (kw < 0.05) & (kh > 0.05) & (kmat == 0)
                bs = _beside_structure(c, ss, sgn, hw, zg, structs) & (want == 0) & ~br & (rur | kerbed)
                bs = ndimage.binary_closing(bs, iterations=6) & (want == 0) & ~br & (rur | kerbed)
                want[bs] = 4
                off[bs] = np.where(rur[bs], r_off[bs], hw[bs] + S.KERB_TOP_W + S.GUARDRAIL_OFFSET)
                zb[bs] = np.where(rur[bs], r_zb[bs], zg[bs] + kh[bs])
            # M29 / ADR 0144 pkt 3: a deck barrier end where the chain continues on the ground is not a real
            # end - the barrier is carried past the structure onto the approach (§ 80 rozporządzenia o drogowych
            # obiektach inżynierskich; DECK_APPROACH_TRANSITION_M is WORKING_VALUE). The approach stations join
            # the bridge stretch in ONE run (blended offset/height), so the run end - not the deck end - is
            # where the turned-down ground terminal lands.
            # ADR 0159: the side of a walled ramp that faces a filled grass median (roads.meshing.build_median_fills)
            # carries a plain W-beam on posts every 2 m (orthophoto / Mapillary 810896133189484), not the deck
            # barrier with the upper beam
            mf = c.meta.get("median_fill_s", {}).get(side)
            gnd = np.zeros(len(ss), bool) if mf is None else (ss >= mf[0]) & (ss <= mf[1]) & br
            if gnd.any():
                # a few deck stations left between the end of the fill (2 m steps) and the end of the walled ramp
                # would stand as a stub of deck barrier with an upper beam: they follow the median rail
                gi = np.where(gnd)[0]
                for a_, b_, st_ in ((gi[-1] + 1, len(ss), 1), (gi[0] - 1, -1, -1)):
                    idx = []
                    for q in range(a_, b_, st_):
                        if not br[q]:
                            break
                        idx.append(q)
                    if 0 < len(idx) <= 8 and (not idx or (idx[-1] + st_ in (len(ss), -1) or not br[idx[-1] + st_])):
                        gnd[idx] = True
            tr = _approach_transition_mask(br, S.DECK_APPROACH_TRANSITION_M) & (want == 0)
            want[tr] = 5
            off[tr] = np.where(rur[tr], r_off[tr], hw[tr] + S.KERB_TOP_W + S.GUARDRAIL_OFFSET)
            zb[tr] = np.where(rur[tr], r_zb[tr], zg[tr] + kh[tr])
            # A flush internal deck edge has no cap to carry a barrier. The
            # approach transition must not put the barrier back on that lane.
            want[br & ~deck_edge] = 0
            if nozones and want.any():
                Pw = c.line.offset_point(ss, sgn * off)
                for _zid, zpoly, zcnt in nozones:
                    ins = shapely.contains_xy(zpoly, Pw[:, 0], Pw[:, 1]) & (want != 0)
                    if (ins & br).any():
                        par_extra.append(np.column_stack([Pw[ins & br], zb[ins & br]]))
                    if ins.any():
                        want[ins] = 0
                        zcnt[0] += int(ins.sum())
                        m["no_guardrail"] += float(ins.sum())
            if gnd.any():
                par_extra.append(np.column_stack([c.line.offset_point(ss[gnd], sgn * off[gnd]), zb[gnd]]))
            # runs: ONE rail per contiguous stretch that wants a barrier, whatever the rule (ADR 0110: the bridge
            # rail, the approach embankment rail and the median rail were separate runs at different offsets and
            # crossed / doubled where they met, REVIEW s10-0100 P1-6); the offset and the foot height blend over 9 m
            k = 0
            while k < len(ss):
                if want[k] == 0:
                    k += 1
                    continue
                kk = k
                while kk + 1 < len(ss) and want[kk + 1] != 0:
                    kk += 1
                if kk - k >= 8:
                    sl = slice(k, kk + 1)
                    o_, z_ = off[sl].copy(), zb[sl].copy()
                    if len(set(want[sl].tolist())) > 1:
                        o_ = ndimage.uniform_filter1d(o_, 9, mode="nearest")
                        z_ = ndimage.uniform_filter1d(z_, 9, mode="nearest")
                    elif len(o_) > 5 and float(np.abs(np.diff(o_)).max()) > 0.2:
                        # ADR 0144 (p0_kerb_merge_eye): one rule, but the cap width steps between two stations (deck stub
                        # at a junction mouth) - the post line jumped 0.5 m sideways within 1 m (zigzag); eased over 5 m
                        o_ = ndimage.uniform_filter1d(o_, 5, mode="nearest")
                    P = c.line.offset_point(ss[sl], sgn * o_)
                    tall = (want[sl] == 1) & ~gnd[sl]
                    dn = gnd[sl].copy()
                    if wbeam_style:              # ADR 0330: deck rail as a ground W-beam, posts at the deck spacing
                        dn |= tall
                        tall = np.zeros_like(tall)
                    dk = tall & dark_style
                    if sgn > 0:                          # beam faces the road: road is on the right of travel
                        P, z_, tall, dn, dk = P[::-1], z_[::-1], tall[::-1], dn[::-1], dk[::-1]
                    kind = names[int(np.bincount(want[sl]).argmax())]
                    _dedup_guardrail(lin, P, z_, f"{c.id}:{side}:{kind}", built, m, tall, dense=dn if dn.any() else None,
                                     dark=dk if dk.any() else None)
                    w3 = want[sl] == 3
                    if w3.any():
                        runs.append({"chain": c.id, "side": side, "s": [round(float(ss[k]), 1), round(float(ss[kk]), 1)],
                                     "max_drop_m": round(float(drop[sl][w3].max()), 2),
                                     "at": [round(float(v), 1) for v in c.line.offset_point(ss[(k + kk) // 2], 0.0)]})
                    for q in (1, 2, 3, 4, 5):
                        m[names[q]] += float((want[sl] == q).sum())
                k = kk + 1
    for zid, _zp, zcnt in nozones:
        (net.overrides_applied.append({"id": zid, "targets": [f"rule guardrail points removed: {zcnt[0]}"]})
         if zcnt[0] else net.overrides_stale.append(zid))
    _flush_rails(lin, m)
    drop_parapets_at_barriers(lin.buf, lin.rail_runs, m, extra=par_extra)
    # m also carries "doubled_rows_keys" (list of dropped run keys, _drop_doubled_rows): round only the numbers
    # (regen-wave-6-s24: bialystok-maczka failed with TypeError once a doubled row was dropped there)
    report["guardrails_m"] = {k: (round(v) if isinstance(v, (int, float)) else v) for k, v in m.items()}
    # ADR 0144: every built run (1 m points: E, N, foot z, deck flag) for tests/gis/test_guardrail_overlap.py
    report["guardrail_runs"] = [{"key": r["key"], "term": [bool(x) for x in r["term"]],
                                 "term_tall": [bool(x) for x in r["term_tall"]],
                                 "pts": [[round(float(a), 2), round(float(b), 2), round(float(z_), 2), int(t_)]
                                         for (a, b), z_, t_ in zip(r["P"], r["Z"], r["tall"])]} for r in lin.rail_runs]
    # pier_guardrails (after the bridge supports exist) dedups against the GROUND rails (deck rails pass overhead)
    net.guardrail_built = [shapely.LineString(r["P"]) for r in lin.rail_runs if not np.all(r["tall"])]
    d = np.array(drops) if drops else np.zeros(1)
    report["embankment_check"] = {"rural_sides": len(drops), "max_drop_m": round(float(d.max()), 2),
                                  "p95_drop_m": round(float(np.percentile(d, 95)), 2),
                                  "threshold_m": S.GUARDRAIL_EMBANKMENT_H, "runs": runs,
                                  "ground": "NMT (decks removed) at the profile end + 5 / 7 / 9 m"}


PIER_GUARD_GAP_M = 4.5       # WORKING_VALUE (ADR 0117, REVIEW s10-0110 P1-7): pier axis this close to a carriageway edge
PIER_GUARD_REACH_M = 8.0     # ... gets a W-beam reaching this far past it both ways (+ the turned-down terminals)
PIER_R_M = 0.5               # half size of a pier across (hero column 0.8 x 1.0 m, generic cylinder r 0.6 m)


def pier_guardrails(lin, net, piers, parts, report):
    """ADR 0117: W-beam between a ground carriageway and a viaduct pier standing closer than PIER_GUARD_GAP_M to its
    edge (Mapillary 177786140912399: W-beam in front of a pier of the Biezenstwa viaduct at the roundabout kerb).
    `piers` = (n, 2) pier axes: hero spec columns + the generic cylinders (roads.meshing.build_bridge_supports), so
    it runs after them, not in guardrails(). The edge is the outline of the ground asphalt (chains, junction plates and
    roundabout rings alike), the post line GUARDRAIL_OFFSET behind the kerb (closer when the pier leaves no room);
    runs are deduplicated against the rails built before. WORKING rule."""
    from scipy.spatial import cKDTree
    from shapely.geometry import LineString, Point, Polygon
    from shapely.ops import substring, unary_union
    piers = np.asarray(piers, float).reshape(-1, 2)
    m = {}
    total, hits = 0.0, []
    built = getattr(net, "guardrail_built", None)
    if built is None:
        built = net.guardrail_built = []
    reach = PIER_GUARD_REACH_M + S.GUARDRAIL_TERMINAL_M
    tri, kerb = [], []
    for p in parts:
        if p.layer != "road" or not len(p.T):
            continue
        # ADR 0123: the truck apron of a roundabout is driven on too - the edge beside a pier on the centre island is
        # the inner kerb of the apron (Mapillary 177786140912399: W-beam right behind the island kerb), not the
        # asphalt 2.5 m further out (the run stood on the apron or was not built at all)
        if (p.mat.startswith("road_asphalt") or p.mat in ("apron_sett", "apron_paving_light")) and not p.src.endswith(":vg"):
            tri.append(p.V[p.T])
        elif p.mat == "curb_concrete":
            kerb.append(p.V[:, :2])
    if len(piers) and tri:
        A = np.concatenate(tri)
        cen = A[:, :, :2].mean(1)
        ktree = cKDTree(np.concatenate(kerb)) if kerb else None
        for i, q in enumerate(piers):
            sel = np.hypot(cen[:, 0] - q[0], cen[:, 1] - q[1]) < PIER_GUARD_GAP_M + reach + 6.0
            if not sel.any():
                continue
            loc = A[sel]
            U = unary_union([Polygon(t[:, :2]).buffer(0.03) for t in loc]).buffer(-0.03)
            pq = Point(q)
            dq = float(U.distance(pq))
            if dq <= 0.0 or dq > PIER_GUARD_GAP_M:
                continue
            rings = []
            for g in getattr(U, "geoms", [U]):
                rings += [g.exterior] + list(g.interiors)
            ring = min(rings, key=lambda r: r.distance(pq))
            off = min(S.KERB_TOP_W + S.GUARDRAIL_OFFSET, dq - PIER_R_M - 0.35)
            if off < 0.3 or ring.length < 2 * reach + 2:
                continue
            # start the ring opposite the pier so the stretch beside it does not cross the seam
            C = np.asarray(ring.coords)[:-1]
            k0 = int(np.argmax(np.hypot(C[:, 0] - q[0], C[:, 1] - q[1])))
            line = LineString(np.vstack([C[k0:], C[:k0 + 1]]))
            s0 = line.project(pq)
            seg = substring(line, max(s0 - reach, 0.0), min(s0 + reach, line.length)).simplify(0.05)
            n = max(2, int(round(seg.length)) + 1)
            P = np.array([seg.interpolate(t).coords[0] for t in np.linspace(0.0, seg.length, n)])
            if len(P) < 2 * S.GUARDRAIL_TERMINAL_M + 6:
                continue
            d = np.gradient(P, axis=0)
            d /= np.maximum(np.hypot(d[:, 0], d[:, 1]), 1e-9)[:, None]
            nrm = np.column_stack([-d[:, 1], d[:, 0]])
            j = int(np.argmin(np.hypot(P[:, 0] - q[0], P[:, 1] - q[1])))
            sg = 1.0 if float((q - P[j]) @ nrm[j]) > 0 else -1.0
            E = P + nrm * sg * off
            # foot height: nearest asphalt vertex + kerb (when a kerb runs along this edge)
            V3 = loc.reshape(-1, 3)
            _, kk = cKDTree(V3[:, :2]).query(P)
            z = V3[kk, 2]
            if ktree is not None:
                dk, _ = ktree.query(P)
                z = z + np.where(dk < 0.6, S.KERB_HEIGHT, -0.02)
            z = np.convolve(np.pad(z, 2, mode="edge"), np.ones(5) / 5, mode="valid")
            if sg > 0:                       # guardrail(): the road is on the LEFT of the post line
                E, z = E[::-1], z[::-1]
            n0 = len(built)
            _dedup_guardrail(lin, E, z, f"pier{i}:structure", built, m)
            got = sum(b_.length for b_ in built[n0:])
            total += got
            for b_ in built[n0:]:              # ADR 0144: QA list of every built run (tests/gis/test_guardrail_overlap.py)
                C_ = np.asarray(b_.coords)[:, :2]      # c-regress-cli: built runs carry Z
                kz = np.argmin(np.hypot(E[None, :, 0] - C_[:, None, 0], E[None, :, 1] - C_[:, None, 1]), axis=1)
                report.setdefault("guardrail_runs", []).append({
                    "key": f"pier{i}:structure", "term": [True, True], "term_tall": [False, False],
                    "pts": [[round(float(a), 2), round(float(b), 2), round(float(z[k_]), 2), 0] for (a, b), k_ in zip(C_, kz)]})
            if got > 0:
                hits.append({"pier": [round(float(q[0]), 1), round(float(q[1]), 1)], "edge_m": round(dq, 2),
                             "offset_m": round(off, 2), "built_m": round(got, 1)})
    report.setdefault("guardrails_m", {})["pier"] = round(total)
    report["guardrails_pier"] = {"piers": int(len(piers)), "gap_m": PIER_GUARD_GAP_M, "built_m": round(total, 1),
                                 "runs": hits, **{k: int(v) for k, v in m.items()}}


def is_noise_wall(tags):
    """OSM barrier=wall + wall=noise_barrier (19 ways in tile C) is a noise barrier, not a plot fence."""
    return tags.get("barrier") == "noise_barrier" or (tags.get("barrier") == "wall" and tags.get("wall") == "noise_barrier")


# Noise-barrier styles (ADR 0069, Mapillary references p37/p38/p40 2018-2024, CC BY-SA, reference only; heights read off
# the photos against the 0.15 m kerb and the 2.5 m car, WORKING_VALUE):
#   solid    dark absorbing cassettes from a 0.5 m concrete plinth to the top (2018 photo at g3b_eye_s1482)
#   glazed   light concrete plinth to 0.6 m, dark cassette band to `band_m` (p38 1.0 m, p40 1.6 m), clear panels above,
#            green-grey steel posts every 4 m, a top rail (p38 / p40 2024)
#   clear    ADR 0293: light concrete plinth to 0.6 m, clear panels from the plinth to the top, light galvanised posts and
#            rails (Rondo Meyera / Nowowarszawska DK19, Ciolkowskiego DW678, Sulika DK65: Wikimedia Commons cm106568383,
#            cm106790713, cm94000570 CC0; Mapillary 1032387041872194, 1035629900575719 CC BY-SA, reference only)
NOISE_STYLES = {
    "solid": {"plinth_m": 0.5, "band_m": None, "post_mat": "noise_post", "panel": "noise_panel_dark"},
    "glazed": {"plinth_m": 0.6, "band_m": 1.0, "post_mat": "noise_post", "panel": "noise_panel_dark"},
    "clear": {"plinth_m": 0.6, "band_m": 0.0, "post_mat": "noise_post_light", "panel": "noise_panel_dark",
              "rail_m": 1.0},
}
NOISE_DEFAULT_STYLE = "solid"
# ADR 0293: style of a barrier with no authored zone. Neither OSM (184 ways in Bialystok: barrier=wall +
# wall=noise_barrier, no material / colour tag, checked 2026-11-18 on podlaskie-261108) nor BDOT10k OT_OIKM_L (RODZAJ
# only) says what the panels are, so: (1) OSM material=* when a way has it; (2) a region with authored style zones
# keeps `solid` (its unzoned barriers were checked against photos, ADR 0069); (3) road rule (WORKING_VALUE): next to
# a motorway / expressway or a road >= 100 km/h -> solid absorbing cassettes; next to a city arterial (GP / G / Z,
# <= 70 km/h) -> clear (4 of 4 city locations with open photos are clear, list above; Andersa / Putry are authored).
NOISE_GLASS_MATERIALS = {"glass", "acrylic_glass", "plexiglass", "pmma", "plastic", "polycarbonate", "acrylic"}
NOISE_SOLID_MATERIALS = {"concrete", "metal", "steel", "aluminium", "wood", "brick", "stone", "reinforced_concrete",
                         "plaster", "gabion", "earth"}
NOISE_CTX_M = 30.0           # WORKING_VALUE: carriageways within this of the barrier decide the road rule
NOISE_CITY_MAX_KMH = 70.0    # WORKING_VALUE
NOISE_POST_W = 0.22
NOISE_DEDUP_M = 4.0          # an OSM way within this of a BDOT10k barrier is the same object (BDOT geometry kept)


def _noise_style_overrides(overrides, origin):
    """kind: noise_barrier_style -> [(Point zone (local), radius, style dict, id)], kind: noise_barrier -> lines."""
    zones, lines = [], []
    for o in overrides or []:
        if o.get("kind") == "noise_barrier_style":
            for z in o.get("zones", []):
                c = np.asarray(z["center_epsg2180"], float) - origin
                st = dict(NOISE_STYLES[z.get("style", NOISE_DEFAULT_STYLE)])
                if "band_m" in z:
                    st["band_m"] = float(z["band_m"])
                if "height_m" in z:                        # ADR 0127: authored barrier height inside the zone
                    st["height_m"] = float(z["height_m"])
                if "post_mat" in z:                        # ADR 0139: authored post / rail material of the zone
                    st["post_mat"] = str(z["post_mat"])
                st["name"] = z.get("style", NOISE_DEFAULT_STYLE)
                zones.append((c, float(z.get("radius_m", 30.0)), st, o["id"]))
        elif o.get("kind") == "noise_barrier":
            P = np.asarray(o["line_epsg2180"], float) - origin
            lines.append((LineString(P), o.get("style", NOISE_DEFAULT_STYLE), float(o.get("height_m", S.NOISE_BARRIER_H)),
                          f"override:{o['id']}"))
    return zones, lines


def _noise_runs(P, zones, default):
    """Split the densified polyline P into runs of one style: (slice, style). Zones are circles; later zones win."""
    names = []
    for p in P:
        st = default
        for c, r, s, _ in zones:
            if np.hypot(*(p - c)) <= r:
                st = s
        names.append(st)
    runs, k = [], 0
    while k < len(P):
        kk = k
        while kk + 1 < len(P) and names[kk + 1] is names[k]:
            kk += 1
        runs.append((slice(k, min(kk + 2, len(P))), names[k]))      # overlap one vertex: no gap at the style joint
        k = kk + 1
    return [(sl, st) for sl, st in runs if sl.stop - sl.start >= 2]


NOISE_END_POST_MIN_M = 0.3   # WORKING_VALUE: a panel end this far past the last post gets its own end post


def noise_wall(lin, P, Z, st, H, key, end_post=True):
    """One noise-barrier run along P (densified, Z = ground). Collision: one wall ribbon to the top.
    c-p2-s23 (REVIEW s23 c-p1 P2, g3b_rondo_putry_approach): posts stand every NOISE_BARRIER_POST from the start of
    the run, so the plinth and the panels ran up to that far past the last post (1.9 m at E -446.7 N -26.7: the
    open plinth end read as a pale wedge). `end_post`: the run ends on a post (not at a style joint inside a part,
    where the next run starts with its own post)."""
    zp = Z + st["plinth_m"]
    lin.slab("concrete_plinth", P, Z - 0.4, zp, 0.2, key)
    if st["band_m"] is None:                                   # solid absorbing cassettes to the top
        lin.slab(st["panel"], P, zp, Z + H, 0.12, key)
    else:
        if st["band_m"] <= st["plinth_m"]:                     # ADR 0293 `clear`: glass from the plinth, framed
            zb = zp + 0.06
            lin.slab(st["post_mat"], P, zp, zb, 0.10, key + ":rail")          # bottom frame on the plinth
        else:
            zb = Z + max(st["band_m"], st["plinth_m"] + 0.2)
            lin.slab(st["panel"], P, zp, zb, 0.12, key)
        # clear panel, one double-sided sheet (alpha blended). Kamion/World Car Glass dust mask as on the viaduct
        # screens (roads.meshing): u = 0, v = 1 at the foot -> -0.25 at the top
        lin.ribbon("noise_glass", P, zb, Z + H, 0.0, key, both=True)
        for prt in lin.buf.parts[-2:]:
            k = len(prt.V) // 2
            prt.UV = np.column_stack([np.zeros(2 * k), np.concatenate([np.ones(k), np.full(k, -0.25)])])
        lin.slab(st["post_mat"], P, Z + H - 0.08, Z + H, 0.10, key + ":rail")        # top rail
        if st.get("rail_m"):                                 # ADR 0293 `clear`: framed panels rail_m high (photos)
            n_r = max(1, int(round(float(H - (zb - Z).max()) / float(st["rail_m"]))))
            for k_r in range(1, n_r):
                zm = zb + (Z + H - zb) * k_r / n_r
                lin.slab(st["post_mat"], P, zm - 0.03, zm + 0.03, 0.08, key + ":rail")
        elif Z is not None and H - (zb - Z).max() > 2.0:    # ADR 0125: panel joint rail at mid height of the glazing
            zm = (zb + Z + H) / 2                           # (frames read at distance where the clear sheet does not)
            lin.slab(st["post_mat"], P, zm - 0.04, zm + 0.04, 0.08, key + ":rail")
    lin.ribbon("collision_fence", P, Z - 0.2, Z + H, 0.0, key, both=False)
    lin.buf.parts[-1].layer = "collision"
    # ADR 0127: posts NOISE_POST_W wide (HEB 200 class; 0.16 m read as fence wire at 80 m on Low), WORKING_VALUE
    lin.posts(st["post_mat"], P, S.NOISE_BARRIER_POST, NOISE_POST_W, NOISE_POST_W, H + 0.1, src=key,
              end_post_min=NOISE_END_POST_MIN_M if end_post else None)


NOISE_ON_DECK_M = 2.5     # WORKING_VALUE: a mapped noise barrier this close to a screened deck edge IS that screen


def deck_screen_keepout(net):
    """ADR 0146: plan corridor along the deck / ramp edges that carry the noise screen of a bridge_style. OSM and
    BDOT10k map that screen as a barrier line; built again as a ground wall it stood 0.5 m outside the ramp wall of
    Andersa (E -428 N -74), base on the ground 3 m below the deck, in front of the wall and its red band
    (Mapillary 810525063224609 / 209622370971977: one screen, on the wall)."""
    from roads.meshing import screen_sides
    polys = []
    for c in net.chains:
        if c.meta.get("absorbed") or c.bridge is None or not c.bridge.any():
            continue
        sides = screen_sides(c, bridge_style(c))
        if not sides:
            continue
        idx = np.where(c.bridge)[0]
        for run in np.split(idx, np.where(np.diff(idx) > 1)[0] + 1):
            if len(run) < 2:
                continue
            ss = np.asarray(c.line.s)[run]
            P = c.line.point(ss)
            _, N = c.line.frame(ss)
            off = c.hw_at(ss) + S.KERB_TOP_W + bridge_cap_w(c)
            for side in sides:
                sgn = 1.0 if side == "L" else -1.0
                polys.append(LineString(P + N * (sgn * off)[:, None]).buffer(NOISE_ON_DECK_M, cap_style="flat"))
    return shapely.union_all(polys) if polys else None


def noise_material_style(tags):
    """ADR 0293 (1): style from OSM material=* of a noise barrier way, None when the tag is missing / unknown."""
    m = str(tags.get("material", "") or "").strip().lower()
    if m in NOISE_GLASS_MATERIALS:
        return "clear"
    if m in NOISE_SOLID_MATERIALS:
        return "solid"
    return None


def _noise_tags(tags):
    """Keep the panel colour separate from its construction: green can be painted metal or glazing."""
    colour = str(tags.get("colour") or "").strip().lower()
    return noise_material_style(tags), colour in {"green", "darkgreen", "dark_green"}


class _NoiseRoadContext:
    """ADR 0293 (3): the carriageways within NOISE_CTX_M of a barrier decide its style (WORKING_VALUE rule)."""

    def __init__(self, net):
        self.net = net
        self.chains = [c for c in net.chains if not c.meta.get("absorbed")]
        self.tree = shapely.STRtree([LineString(c.line.p) for c in self.chains]) if self.chains else None

    def style(self, part):
        if self.tree is None:
            return NOISE_DEFAULT_STYLE, "no road"
        fast = city = False
        for f in (0.25, 0.5, 0.75):
            q = part.interpolate(f, normalized=True)
            for k in self.tree.query(q.buffer(NOISE_CTX_M + 15.0)):
                c = self.chains[int(k)]
                s_, lat = c.line.project(np.array([q.x, q.y]))
                if s_ <= 0.0 or s_ >= c.length or abs(lat) - float(c.hw_at(s_)) > NOISE_CTX_M:
                    continue
                sec = c.section(s_, self.net.sec_list)
                v = sec.maxspeed or 50.0
                if S.is_express_main(sec) or sec.cls == "A" or v >= 100.0:
                    fast = True
                elif sec.cls in ("GP", "G", "Z") and v <= NOISE_CITY_MAX_KMH:
                    city = True
        if fast:
            return "solid", "rule: motorway / expressway"
        if city:
            return "clear", "rule: city arterial"
        return NOISE_DEFAULT_STYLE, "rule: other road"


def noise_barriers(lin, src, origin, roads_poly, report, overrides=None, pl=None, net=None, decks=None):
    """BDOT10k OT_OIKM_L + OSM barrier=wall/wall=noise_barrier (parts > NOISE_DEDUP_M from BDOT) + authored lines,
    styled by authored zones (kind: noise_barrier_style, Mapillary image ids as provenance), default `solid`.
    Parts along a deck edge that carries a bridge_style screen are not built (deck_screen_keepout, ADR 0146).
    decks: bridge-layer carriageway parts. ADR 0300: roads_poly has no bridge-layer triangles, so a ground barrier
    mapped along the at-grade road beside a viaduct ramp came up through the low end of the deck and stood in its
    right lane (bialystok-kleeberga E -700..-663 N -545..-496, Kleeberga westbound w301702368: the autopilot truck
    drove into it). The same DeckKeepout as fences() (ADR 0208) cuts the parts whose top (ground + H + post cap)
    reaches the deck lane surface less LANE_FLOOR_M; a barrier under a deck that clears it stays."""
    L = {"bdot": 0.0, "osm": 0.0, "override": 0.0}
    by_style = {}
    cutter = roads_poly.buffer(0.2) if roads_poly is not None else None
    zones, extra = _noise_style_overrides(overrides, np.asarray(origin, float))
    default = dict(NOISE_STYLES[NOISE_DEFAULT_STYLE], name=NOISE_DEFAULT_STYLE)
    bdot = [LineString(np.asarray(f["geometry"]["coordinates"], float) - origin) for f in src["bdot10k"]["OT_OIKM_L"]]
    feats = [(ln, f"bdot:{f['id']}", "bdot", S.NOISE_BARRIER_H, (None, False, None))
             for ln, f in zip(bdot, src["bdot10k"]["OT_OIKM_L"])]
    near_bdot = shapely.union_all([b.buffer(NOISE_DEDUP_M) for b in bdot]) if bdot else None
    # A fallback for named OSM ways does not turn the whole tile into an audited region (unlike photo zones).
    targets = {str(way): o for o in overrides or [] if o.get("kind") == "noise_barrier_style"
               for way in o.get("osm_ways", [])}
    osm_looks = []
    for f in src["osm"]["ways"]:
        if not is_noise_wall(f["tags"]):
            continue
        ln = LineString(np.asarray(f["geometry"]["coordinates"], float) - origin)
        mst, green = _noise_tags(f["tags"])
        target = targets.get(str(f["osm_way"]))
        look = (mst, green, target)
        if any(look):
            osm_looks.append((ln, look))     # The BDOT copy can inherit the same panel appearance.
        for part in cut_by(ln, near_bdot):
            if part.length > 6.0:
                feats.append((part, f"osm:way/{f['osm_way']}:{f['part']}", "osm", S.NOISE_BARRIER_H, look))
    for ln, style, H, key in extra:
        feats.append((ln, key, "override", H, (style, False, None)))
    audited = bool(zones)            # ADR 0293 (2): a region with authored style zones keeps `solid` elsewhere
    if os.environ.get("WORLDGEN_NOISE_RULE_OFF"):        # A/B switch for the "before" renders (ADR 0293)
        audited = True
    ctx = _NoiseRoadContext(net) if net is not None and not audited else None
    why = {}
    used_zones = set()
    walls = []
    on_deck = deck_screen_keepout(net) if net is not None else None
    if on_deck is not None:
        cutter = on_deck if cutter is None else cutter.union(on_deck)
    m_on_deck = sum(f[0].intersection(on_deck).length for f in feats if f[2] != "override") if on_deck is not None else 0.0
    dk = DeckKeepout(lin, decks)
    for line, key, kind, H, look in feats:
        def top(za, zb, H=H):                     # posts stand 0.1 m over the panels (noise_wall)
            return np.maximum(za, zb) + H + 0.1
        for part in (y for x in cut_by(line, cutter) for y in dk.cut(x, top)):
            walls.append(part)
            P = lin.dens(part, 2.0)
            Z = lin.z(P)
            name, green, target = look
            if kind == "bdot":
                matches = [(ln_, candidate) for ln_, candidate in osm_looks if ln_.distance(part) <= NOISE_DEDUP_M]
                tagged = next((candidate for _, candidate in matches if candidate[0]), None)
                matched_target = next((candidate for ln_, candidate in matches if candidate[2] is not None
                                       and ln_.buffer(NOISE_DEDUP_M).covers(part)), None)
                name, green, target = tagged or matched_target or (None, any(a[1] for _, a in matches), None)
            appearance = {}
            reason = "override" if kind == "override" else "osm material"
            if name is None and target is not None:
                name, reason = target["style"], f"override:{target['id']}"
                appearance = {k: target[k] for k in ("post_mat", "band_m") if k in target}
            if name is None:
                name, reason = (NOISE_DEFAULT_STYLE, "audited region") if audited else (
                    ctx.style(part) if ctx is not None else (NOISE_DEFAULT_STYLE, "no network"))
            why[reason] = why.get(reason, 0.0) + part.length
            dflt = dict(NOISE_STYLES[name], name=name, **appearance)
            if green and name == "solid":
                dflt["panel"] = "noise_panel"
            for sl, st in _noise_runs(P, zones, dflt):
                noise_wall(lin, P[sl], Z[sl], st, st.get("height_m", H), key, end_post=sl.stop >= len(P))
                seg = float(np.sum(np.hypot(*np.diff(P[sl], axis=0).T)))
                by_style[st["name"]] = by_style.get(st["name"], 0.0) + seg
            for c, r, s, oid in zones:
                if part.distance(shapely.Point(c)) <= r:
                    used_zones.add(oid)
            L[kind] += part.length
    report["noise_barriers_m"] = round(sum(L.values()))
    report["noise_barriers"] = {"m_by_source": {k: round(v) for k, v in L.items()},
                                "m_by_style": {k: round(v) for k, v in by_style.items()},
                                "zones_stale": sorted({z[3] for z in zones} - used_zones),
                                "style_rule_m": {k: round(v) for k, v in why.items()}}          # ADR 0293
    report["noise_barriers"]["on_screened_deck_m"] = round(float(m_on_deck), 1)       # ADR 0146: not built twice
    report["noise_barriers"]["cut_on_deck_carriageway_m"] = round(float(dk.cut_m), 1)  # ADR 0300
    if pl is not None:
        report["noise_barriers"]["signs_moved_off_wall"] = _signs_off_walls(pl, walls, roads_poly)


SIGN_WALL_CLEAR_M = 0.9     # sign post in front of a noise barrier, road side (map audit MA-007 / MA-021, WORKING_VALUE)


def _signs_off_walls(pl, walls, roads_poly):
    """Sign assemblies placed by rule before the barriers existed can stand in a barrier (map audit MA-007 / MA-021:
    the B-33 plate cut by the panels). Moves the whole assembly (same src) to the road side of the wall,
    SIGN_WALL_CLEAR_M in front of it, never onto the carriageway. Returns the moved assembly sources."""
    if not walls or roads_poly is None:
        return []
    tree = shapely.STRtree(walls)
    rb = roads_poly.boundary
    moved = {}
    for it in pl.items:
        if not it["p"].startswith("sign_post") or it["src"] in moved:
            continue
        q = shapely.Point(it["e"], it["n"])
        near = tree.query(q, predicate="dwithin", distance=SIGN_WALL_CLEAR_M)
        if not len(near):
            continue
        w = min((walls[i] for i in near), key=q.distance)
        on_w = np.array(w.interpolate(w.project(q)).coords[0])
        kerb = np.array(rb.interpolate(rb.project(shapely.Point(*on_w))).coords[0])
        to_road = kerb - on_w
        gap = float(np.hypot(*to_road))
        if gap < 1e-3:
            continue
        d = min(SIGN_WALL_CLEAR_M, max(0.0, gap - 0.5))
        target = on_w + to_road / gap * d
        moved[it["src"]] = target - np.array([it["e"], it["n"]])
    for it in pl.items:
        v = moved.get(it["src"])
        if v is None:
            continue
        e0, n0 = it["e"], it["n"]
        e1, n1 = e0 + v[0], n0 + v[1]
        dz = float(pl.zsurf(np.array([e1]), np.array([n1]))[0] - pl.zsurf(np.array([e0]), np.array([n0]))[0])
        it["e"], it["n"], it["z"] = round(float(e1), 3), round(float(n1), 3), round(it["z"] + dz, 3)
    return sorted(moved)


WIRE_HALF_W = 0.012          # m; conductor ~24 mm incl. sag ripple (WORKING_VALUE, AFL-6 70-120 mm2 class)


# Supports of BDOT10k power lines (OT_SULN_L). The line vertices are the angle points; BDOT / OSM poles (OT_BUWT_P,
# power=pole/tower) cover only part of them (tile C: 44 of 74 vertices without a pole within 10 m), so conductors hung
# in the air (REVIEW r4 W-H2). Every angle point gets a support unless a mapped one stands within SUPPORT_SNAP_M (the
# span then ends on that pole), and straight runs get intermediate supports every <= span max. WORKING_VALUE: typical
# MV overhead line spans 60-100 m on concrete poles, HV 110 kV 250-400 m on lattice towers (no source in repo).
SUPPORT_SNAP_M = {"power_pole": 10.0, "pylon": 15.0}
SPAN_MAX_M = {"power_pole": 80.0, "pylon": 350.0}


def _nearest_support(pl, q, r):
    best, bd = None, r * r
    for g in ("power_pole", "pylon"):
        for p in pl.pts.get(g, []):
            d = (p[0] - q[0]) ** 2 + (p[1] - q[1]) ** 2
            if d < bd:
                best, bd = np.array([p[0], p[1]], float), d
    return best


def _plan_supports(pl, P, hv, roads_poly, skip_covered_spans=None):
    """Compute ordered support entries (point, mapped, tangent_dir) along polyline P without mutating pl."""
    proto = "pylon" if hv else "power_pole"
    span, snap_r = SPAN_MAX_M[proto], SUPPORT_SNAP_M[proto]
    P = np.asarray(P, float)
    line = LineString(P)
    if line.length < 1e-6:
        return []
    cand = []                                          # (s along the line, point, mapped)
    for p in pl.pts.get(proto, []):
        q = Point(float(p[0]), float(p[1]))
        if line.distance(q) <= snap_r:
            cand.append((float(line.project(q)), np.array([p[0], p[1]], float), True))
    for v in P:
        snap = _nearest_support(pl, v, snap_r)
        if snap is not None:
            cand.append((float(line.project(Point(float(snap[0]), float(snap[1])))), snap, True))
        else:
            vp = Point(float(v[0]), float(v[1]))
            if skip_covered_spans and any(
                sl.distance(vp) <= snap_r and 1.0 < sl.project(vp) < sl.length - 1.0
                for sl in skip_covered_spans
            ):
                continue
            cand.append((float(line.project(vp)), v.copy(), False))
    cand.sort(key=lambda c: (c[0], not c[2]))
    seq = []
    for c in cand:
        if seq and np.hypot(*(c[1] - seq[-1][1])) < 1.0:
            if c[2] and not seq[-1][2]:
                seq[-1] = c                            # a mapped support replaces the rule point on the same spot
            continue
        if seq and c[2] and any(m and np.hypot(*(c[1] - q)) < 1e-3 for _, q, m in seq):
            continue                                   # mapped support reached twice (projection + vertex snap)
        seq.append(c)
    full = [seq[0]]
    for a, b in zip(seq, seq[1:]):
        gap = b[0] - a[0]
        k = max(1, int(math.ceil(gap / span - 1e-9)))
        for i in range(1, k):
            g = line.interpolate(a[0] + gap * i / k)
            full.append((a[0] + gap * i / k, np.array([g.x, g.y], float), False))
        full.append(b)
    entries = []
    pts = [c[1] for c in full]
    for i, (_s, q, mapped) in enumerate(full):
        if not mapped and roads_poly is not None and roads_poly.contains(Point(float(q[0]), float(q[1]))):
            continue                                   # never on a carriageway: the span runs on to the next support
        d = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)])
        d = d / max(np.linalg.norm(d), 1e-9)
        entries.append((q, mapped, d))
    return entries


def _commit_supports(pl, entries, hv, key, report, wired=None):
    """Materialize planned support entries into pl (updating yaws and adding missing rule supports)."""
    proto = "pylon" if hv else "power_pole"
    out = []
    for q, mapped, d in entries:
        if mapped:
            out.append(q)
            report["mapped_supports"] = report.get("mapped_supports", 0) + 1
            if wired is None or (round(float(q[0]), 2), round(float(q[1]), 2)) not in wired:
                for it in pl.items:                    # mapped pole: turn its cross-arm across the line
                    if it["p"] in ("power_pole", "pylon") and abs(it["e"] - q[0]) < 2e-3 and abs(it["n"] - q[1]) < 2e-3:
                        it["yaw"] = round(float(yaw_of(d)), 4)
            continue
        if not pl.near(proto, q, 1.0):
            pl.add(proto, q, yaw_of(d), src=f"rule:power_support:{key}", group=proto)  # arms (local x) across the line
            report["supports_added"] = report.get("supports_added", 0) + 1
        out.append(np.asarray(q, float))
    return np.array(out) if out else np.zeros((0, 2), float)


def power_supports(pl, P, hv, key, roads_poly, report):
    """Support points of one line (E, N), in order along it: mapped supports of the line's class standing on it,
    angle points / ends (snapped to a mapped support within SUPPORT_SNAP_M) and intermediate supports wherever two
    neighbours are more than SPAN_MAX_M apart; adds the missing supports as instances. Returns the support polyline.

    ADR 0351: a mapped tower between two BDOT10k vertices used to be ignored - the intermediate supports were equal
    subdivisions of each BDOT segment, so the conductors passed beside a real OSM power=tower (31 of 298 mapped
    pylons over all tiles stood with no span ending on them) while a rule pylon stood tens of metres from it. Now
    every mapped support of the class within SUPPORT_SNAP_M of the line is a support at its projection on the line
    and only the gaps between supports are subdivided."""
    P = np.asarray(P, float)
    entries = _plan_supports(pl, P, hv, roads_poly)
    if not entries:
        return P[:1]
    return _commit_supports(pl, entries, hv, key, report)


WIRE_SAG_RATIO = 0.015       # mid-span sag / span of a level span (WORKING_VALUE: MV / HV lines at ~15-20 C, no source)
WIRE_SAMPLE_M = 5.0          # max chord length of the sampled catenary (REVIEW r6 W-P0: <= 5 m, no zigzags)


def catenary_span(L, za, zb, sag_ratio=WIRE_SAG_RATIO, step=WIRE_SAMPLE_M):
    """Conductor between supports at heights za (x = 0) and zb (x = L): a catenary z = c (cosh((x - x0) / c) -
    cosh(x0 / c)) + za whose parameter c gives a level span the sag sag_ratio * L (c = L^2 / (8 sag), the parabola
    limit; exact enough for sag / span < 5 %) and whose vertex x0 makes it pass through zb (closed form). Sampled at
    equal arc length, every <= step m of conductor (chords <= step also on steep spans). Returns (t = x / L, z, dz/dx)."""
    sag = max(sag_ratio * L, 1e-3)
    c = L * L / (8.0 * sag)
    x0 = L / 2.0 - c * math.asinh((zb - za) / (2.0 * c * math.sinh(L / (2.0 * c))))
    s0 = math.sinh(-x0 / c)
    arc = c * (math.sinh((L - x0) / c) - s0)               # conductor length between the supports
    k = max(2, int(math.ceil(arc / step - 1e-9)))
    x = x0 + c * np.arcsinh(s0 + np.linspace(0.0, arc, k + 1) / c)
    x[0], x[-1] = 0.0, L
    z = za + c * (np.cosh((x - x0) / c) - math.cosh(x0 / c))
    z[-1] = zb                                   # exact end (float round-off only)
    return x / L, z, np.sinh((x - x0) / c)


def _max_turn_deg(xz):
    """Largest direction change (deg) between neighbouring segments of a polyline (n, 2|3)."""
    d = np.diff(np.asarray(xz, float), axis=0)
    if len(d) < 2:
        return 0.0
    d /= np.linalg.norm(d, axis=1, keepdims=True)
    return float(np.degrees(np.arccos(np.clip((d[1:] * d[:-1]).sum(1), -1.0, 1.0))).max())


def is_osm_power_line(tags) -> bool:
    """True for overhead OSM power=line|minor_line ways (excludes substation busbars/bays and underground lines)."""
    return (tags.get("power") in ("line", "minor_line")
            and tags.get("line") not in ("busbar", "bay")
            and tags.get("location") not in ("underground", "underwater"))


def _osm_way_is_hv(tags: dict, line: LineString, pl: Placer | None) -> bool:
    volts = []
    for v in str(tags.get("voltage", "")).replace(",", ";").split(";"):
        try:
            volts.append(float(v.strip()))
        except ValueError:
            pass
    if tags.get("power") == "minor_line":
        return bool(volts and max(volts) >= 60000.0)
    if volts:
        return max(volts) >= 60000.0
    if pl is None:
        return False
    return sum(1 for p in pl.pts.get("pylon", [])
               if line.distance(Point(float(p[0]), float(p[1]))) <= SUPPORT_SNAP_M["pylon"]) >= 2


def power_line_geoms(src, origin, pl=None):
    """Return (hv_lines, all_lines, counts) in local coordinates for BDOT10k OT_SULN_L and OSM power=line|minor_line."""
    origin = np.asarray(origin, float)
    bdot_lines = src.get("bdot10k", {}).get("OT_SULN_L", [])
    hv_lines, all_lines = [], []
    bdot_hv = 0
    for f in bdot_lines:
        coords = f["geometry"]["coordinates"]
        if len(coords) < 2:
            continue
        ls = LineString(np.asarray(coords, float) - origin)
        all_lines.append(ls)
        if "wysokiego" in (f.get("props", {}).get("rodzaj") or ""):
            hv_lines.append(ls)
            bdot_hv += 1
    osm_cnt = 0
    for w in src.get("osm", {}).get("ways", []):
        tags = w.get("tags") or {}
        coords = w["geometry"]["coordinates"]
        if not is_osm_power_line(tags) or len(coords) < 2:
            continue
        ls = LineString(np.asarray(coords, float) - origin)
        if ls.length >= 1e-6:
            all_lines.append(ls)
            osm_cnt += 1
            if _osm_way_is_hv(tags, ls, pl):
                hv_lines.append(ls)
    return hv_lines, all_lines, {"hv_lines": bdot_hv, "mv_lines": len(bdot_lines) - bdot_hv, "osm_lines": osm_cnt}


def place_mapped_power_supports(pl, src, origin, cnt=None):
    """Place mapped OSM power=tower|pole and BDOT10k OT_BUWT_P power supports with shared HV/MV classification.

    ADR 0351: BDOT10k records HV lattice towers as "słup energetyczny" too; one standing within SUPPORT_SNAP_M["pylon"]
    of a HV line (BDOT10k OT_SULN_L "... wysokiego napięcia" or OSM HV power=line|minor_line) is a pylon.
    """
    origin = np.asarray(origin, float)
    for nd in src.get("osm", {}).get("nodes", []):
        t = nd["tags"]
        proto = {"tower": "pylon", "pole": "power_pole"}.get(t.get("power"))
        if not proto:
            continue
        q = np.asarray(nd["geometry"]["coordinates"], float) - origin
        if pl.near(proto, q, 3.0):
            continue
        pl.add(proto, q, 0.0, src=f"osm:node/{nd['osm_node']}", group=proto)
        if cnt is not None:
            cnt[proto] = cnt.get(proto, 0) + 1
    hv_lines, _, _ = power_line_geoms(src, origin, pl)
    for f in src.get("bdot10k", {}).get("OT_BUWT_P", []):
        if f.get("props", {}).get("rodzaj") != "słup energetyczny":
            continue
        q = np.asarray(f["geometry"]["coordinates"], float) - origin
        if pl.near("power_pole", q, 4.0) or pl.near("pylon", q, 8.0):
            continue
        proto = "pylon" if any(ln.distance(Point(float(q[0]), float(q[1]))) <= SUPPORT_SNAP_M["pylon"]
                               for ln in hv_lines) else "power_pole"
        pl.add(proto, q, (_h(f["id"]) % 360) * math.pi / 180, src=f"bdot:{f['id']}", group=proto)
        if cnt is not None:
            cnt[proto] = cnt.get(proto, 0) + 1


def _span_matches(a, b, spans, tol=1.0) -> bool:
    ax, ay = float(a[0]), float(a[1])
    bx, by = float(b[0]), float(b[1])
    for ea, eb in spans:
        if (math.hypot(ax - ea[0], ay - ea[1]) <= tol and math.hypot(bx - eb[0], by - eb[1]) <= tol) or (
            math.hypot(ax - eb[0], ay - eb[1]) <= tol and math.hypot(bx - ea[0], by - ea[1]) <= tol
        ):
            return True
    return False


def plan_power_lines(src, origin, pl, roads_poly=None, report=None):
    """Plan supports and spans for BDOT10k OT_SULN_L lines plus OSM power=line|minor_line spans not already wired
    by BDOT10k of the same voltage class. Shared by power_lines() and qa/hv_wires_audit.py."""
    sup_rep = {} if report is None else report
    origin = np.asarray(origin, float)
    wired_by_hv = {False: set(), True: set()}
    spans_by_hv = {False: [], True: []}
    span_lines_by_hv = {False: [], True: []}
    mapped_pts = {g: [np.asarray(p, float) for p in pl.pts.get(g, [])] for g in ("power_pole", "pylon")}
    planned = []

    def _record_line(S, hv):
        wset = wired_by_hv[hv]
        slist = spans_by_hv[hv]
        llist = span_lines_by_hv[hv]
        for a, b in zip(S, S[1:]):
            if float(np.hypot(*(b - a))) < 5.0:
                continue
            slist.append((a, b))
            llist.append(LineString([a, b]))
            for q in (a, b):
                wset.add((round(float(q[0]), 2), round(float(q[1]), 2)))

    for f in src.get("bdot10k", {}).get("OT_SULN_L", []):
        hv = "wysokiego" in (f.get("props", {}).get("rodzaj") or "")
        P = np.asarray(f["geometry"]["coordinates"], float) - origin
        if len(P) < 2:
            continue
        S = power_supports(pl, P, hv, f["id"], roads_poly, sup_rep)
        if len(S) < 2:
            continue
        _record_line(S, hv)
        planned.append((S, hv, f"bdot:{f['id']}"))

    for w in src.get("osm", {}).get("ways", []):
        tags = w.get("tags") or {}
        if not is_osm_power_line(tags):
            continue
        P = np.asarray(w["geometry"]["coordinates"], float) - origin
        if len(P) < 2:
            continue
        line = LineString(P)
        if line.length < 1e-6:
            continue
        hv = _osm_way_is_hv(tags, line, pl)
        proto = "pylon" if hv else "power_pole"
        snap_r = SUPPORT_SNAP_M[proto]
        if not any(line.distance(Point(float(p[0]), float(p[1]))) <= snap_r for p in mapped_pts[proto]):
            continue
        entries = _plan_supports(pl, P, hv, roads_poly, skip_covered_spans=span_lines_by_hv[hv])
        if len(entries) < 2:
            continue
        # Compare snapped spans per voltage class so an OSM line overlapping BDOT keeps only non-duplicate spans
        keep_span = [not _span_matches(entries[k][0], entries[k + 1][0], spans_by_hv[hv])
                     for k in range(len(entries) - 1)]
        i = 0
        part_idx = 0
        while i < len(keep_span):
            if not keep_span[i]:
                i += 1
                continue
            j = i
            while j < len(keep_span) and keep_span[j]:
                j += 1
            sub_entries = entries[i:j + 1]
            i = j
            if not any(float(np.hypot(*(sub_entries[k + 1][0] - sub_entries[k][0]))) >= 5.0
                       for k in range(len(sub_entries) - 1)):
                continue
            key = f"osm_w{w['osm_way']}_{w.get('part', 0)}_{part_idx}"
            part_idx += 1
            S = _commit_supports(pl, sub_entries, hv, key, sup_rep, wired=wired_by_hv[hv])
            if len(S) < 2:
                continue
            _record_line(S, hv)
            planned.append((S, hv, f"osm:way/{w['osm_way']}"))
    return planned


def power_lines(lin, src, origin, report, pl=None, roads_poly=None):
    n = 0
    sup_rep = {}
    if roads_poly is not None:
        from shapely.prepared import prep
        roads_poly = prep(roads_poly.buffer(1.0))
    if pl is not None:
        lines = plan_power_lines(src, origin, pl, roads_poly=roads_poly, report=sup_rep)
    else:
        lines = []
        for f in src["bdot10k"]["OT_SULN_L"]:
            hv = "wysokiego" in (f["props"].get("rodzaj") or "")
            P = np.asarray(f["geometry"]["coordinates"], float) - origin
            if len(P) >= 2:
                lines.append((P, hv, f"bdot:{f['id']}"))
    for P, hv, line_src in lines:
        # attachment points (lateral offset, height above ground). HV (ADR 0127): the six phase conductors hang
        # under the arm tips of streetscape.props.pylon (three levels, both sides) + the earth wire on the peak;
        # the old three wires at 23 m, +-5 m met no arm of the tower. MV: three conductors on the pole cross-arm.
        if hv:
            from . import props as PR
            hang = [(sx * PR.PYLON_ARM_L, za - PR.PYLON_INSULATOR_M) for za in PR.PYLON_ARM_Z for sx in (-1.0, 1.0)]
            hang.append((0.0, 32.0))
        else:
            # ADR 0162: from the one pole height (standards.GROUND_PROP_H, props.power_pole insulator tops at H - 0.15)
            hang = [(o, S.GROUND_PROP_H["power_pole"] - 0.3) for o in (-0.8, 0.0, 0.8)]
        h = max(z for _, z in hang)
        for a, b in zip(P, P[1:]):
            L = float(np.hypot(*(b - a)))
            if L < 5:
                continue
            za, zb = lin.z(a[None])[0] + h, lin.z(b[None])[0] + h
            t, Z, dz = catenary_span(L, za, zb)
            Q = a + (b - a) * t[:, None]
            dvec = (b - a) / L
            nn = np.array([-dvec[1], dvec[0]])
            # analytic 3D tangent of the catenary per sample (engine ribbon, ADR 0022 / REVIEW r6 W-P0)
            tan = np.column_stack([np.repeat(dvec[None], len(t), 0), dz])
            tan /= np.linalg.norm(tan, axis=1, keepdims=True)
            turn = _max_turn_deg(np.column_stack([t * L, Z]))
            report["wire_max_turn_deg"] = round(max(report.get("wire_max_turn_deg", 0.0), turn), 3)
            report["wire_max_seg_m"] = round(max(report.get("wire_max_seg_m", 0.0),
                                                 float(np.max(np.hypot(np.diff(t * L), np.diff(Z))))), 3)
            for o, zh in hang:
                QQ = Q + nn * o
                Zw = Z - (h - zh)
                V = np.concatenate([np.column_stack([QQ, Zw - WIRE_HALF_W]), np.column_stack([QQ, Zw + WIRE_HALF_W])])
                m = len(QQ)
                T = np.array([(i, i + 1, m + i + 1) for i in range(m - 1)] + [(i, m + i + 1, m + i) for i in range(m - 1)])
                # layer "wires": the engine re-expands each ribbon towards the camera to >= 1 px with coverage alpha
                # (Kamion/World Wire): UV0 = (side -1/+1, physical half width m), COLOR_0 = tangent * 0.5 + 0.5
                uv = np.column_stack([np.repeat([-1.0, 1.0], m), np.full(2 * m, WIRE_HALF_W)])
                col = np.concatenate([tan, tan]) * 0.5 + 0.5
                col = np.column_stack([col, np.ones(2 * m)])
                lin.buf.add("wires", "wire", V, uv, T, src=line_src, COL=col)
        n += 1
    report["power_lines"] = n
    report["power_supports_added"] = sup_rep.get("supports_added", 0)
