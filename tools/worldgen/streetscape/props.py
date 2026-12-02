"""Street-furniture prototypes (our own procedural meshes) -> art-source/world/props/street_props.glb.

Local frame of every prototype: x = right, y = front (the face a driver sees / the side toward the road),
z = up, origin at the ground point. Instances (streetscape.furniture) carry (E, N, U, yaw, scale_z) where
yaw rotates local +y onto the facing direction. Nodes: "<proto>" (LOD0), "<proto>.lod1", "<proto>.col"
(collision, simplified). Dimensions: roads.standards (cited / WORKING_VALUE).
"""

from __future__ import annotations

import math

import numpy as np

from roads import standards as S

from . import signs as SG


class Mesh:
    def __init__(self, pole_height=None):
        self.prims = {}
        self.pole_height = pole_height
        self.ground_z = 0.0          # ADR 0162: atlas v counts metres above this (a mast sunk under a viaduct)

    def add(self, mat, V, T, UV=None):
        V = np.asarray(V, float)
        UV = np.zeros((len(V), 2)) if UV is None else np.asarray(UV, float)
        p = self.prims.setdefault(mat, [[], [], []])
        off = sum(len(v) for v in p[0])
        p[0].append(V)
        p[1].append(np.asarray(T, np.int64).reshape(-1, 3) + off)
        p[2].append(UV)

    def tube(self, mat, p0, p1, r0, r1=None, seg=10, cap=True):
        r1 = r0 if r1 is None else r1
        p0, p1 = np.asarray(p0, float), np.asarray(p1, float)
        ax = p1 - p0
        L = np.linalg.norm(ax)
        ax /= L
        ref = np.array([0, 0, 1.0]) if abs(ax[2]) < 0.9 else np.array([1.0, 0, 0])
        u = np.cross(ax, ref)
        u /= np.linalg.norm(u)
        v = np.cross(ax, u)
        a = np.linspace(0, 2 * math.pi, seg + 1)
        ring = np.cos(a)[:, None] * u + np.sin(a)[:, None] * v
        V = np.concatenate([p0 + ring * r0, p1 + ring * r1])
        UV = np.column_stack([np.tile(a / (2 * math.pi), 2), np.repeat([0, L], seg + 1)])
        n = seg + 1
        T = [(i, i + 1, n + i + 1) for i in range(seg)] + [(i, n + i + 1, n + i) for i in range(seg)]
        self.add(mat, V, T, UV)
        if cap:
            self.add(mat, np.concatenate([[p1], p1 + ring[:-1] * r1]),
                     [(0, 1 + (i + 1) % seg, 1 + i) for i in range(seg)][::1])

    def box(self, mat, c, hx, hy, hz):
        c = np.asarray(c, float)
        P = [c + [sx * hx, sy * hy, sz * hz] for sz in (-1, 1) for sy in (-1, 1) for sx in (-1, 1)]
        faces = [(0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3), (0, 4, 6, 2), (1, 3, 7, 5)]
        for f in faces:
            q = [P[i] for i in f]
            e1 = np.linalg.norm(q[1] - q[0])
            e2 = np.linalg.norm(q[3] - q[0])
            self.add(mat, q, [(0, 1, 2), (0, 2, 3)], [[0, 0], [e1, 0], [e1, e2], [0, e2]])

    def quad(self, mat, a, b, c, d, uv=((0, 0), (1, 0), (1, 1), (0, 1))):
        self.add(mat, [a, b, c, d], [(0, 1, 2), (0, 2, 3)], uv)

    def out(self):
        res = []
        for mat, (Vs, Ts, UVs) in sorted(self.prims.items()):
            V, UV = np.concatenate(Vs), np.concatenate(UVs)
            # ADR 0102: atlas height is the physical pole height, not one repeating dirt band every metre.
            if self.pole_height and mat in ("steel_galv", "steel_painted_grey", "concrete_pole", "steel_painted", "concrete_base"):
                mat = {"steel_galv": "furniture_galv", "steel_painted_grey": "furniture_grey",
                       "concrete_pole": "furniture_concrete", "steel_painted": "furniture_bollard",
                       "concrete_base": "furniture_footing"}[mat]
                atlas_height = 0.9 if self.pole_height <= 1 else 9.0
                UV = np.column_stack([UV[:, 0], np.clip((V[:, 2] - self.ground_z) / atlas_height, 0.002, 0.998)])
            res.append({"V": V, "T": np.concatenate(Ts), "UV": UV, "mat": mat})
        return res


LAMP_OLD = (("concrete", 9), ("steel", 8))     # (kind, height m) of the older side-street family

# ------------------------------------------------------------------------------------------- builders
# ZDM Białystok PFU (research G5-010 / G5-011 rows, SOURCED): galvanised tapered steel columns, luminaires "do 11 m",
# a door recess of at least 600 x 130 mm, the lowest ~0.3 m of the column painted grey (the paint band is drawn in
# the furniture_galv atlas, furniture_textures.pole_texture: no extra material). Door position UNVERIFIED: lower edge
# 0.5 m (WORKING_VALUE), on the side away from the road.
LAMP_DOOR = (0.60, 0.13)
LAMP_DOOR_Z = 0.5


def lamp(h, bracket, double=False, *, footing=True, base_radius=0.085):
    m, l1, col = Mesh(), Mesh(), Mesh()
    m.pole_height = l1.pole_height = h
    for mm, seg in ((m, 12), (l1, 6)):
        # ADR 0102: buried footing, 8 cm cap above the local surface. Same primitive/material budget.
        if footing:
            mm.box("concrete_base", [0, 0, -0.01], 0.25, 0.25, 0.09)
        base_z = 0.06 if footing else -0.03
        mm.tube("steel_galv", [0, 0, base_z], [0, 0, h - 0.3], base_radius, 0.040, seg)
        if seg > 6:                     # ADR 0162: door of the cable recess (same galv material, LOD0 only)
            door_fraction = (LAMP_DOOR_Z + LAMP_DOOR[0] / 2 - base_z) / (h - 0.3 - base_z)
            r_door = base_radius - (base_radius - 0.040) * door_fraction
            mm.box("steel_galv", [0, -r_door + 0.004, LAMP_DOOR_Z + LAMP_DOOR[0] / 2], LAMP_DOOR[1] / 2, 0.008,
                   LAMP_DOOR[0] / 2)
        for sgn in ((1, -1) if double else (1,)):
            top = np.array([0, 0, h - 0.4])
            end = np.array([0, sgn * bracket, h])
            mm.tube("steel_galv", top, end, 0.03, 0.03, seg // 2)
            mm.box("luminaire_housing", end + [0, sgn * 0.32, -0.03], 0.16, 0.34, 0.05)
            mm.quad("lamp_glass", end + [-0.13, sgn * 0.04, -0.081], end + [0.13, sgn * 0.04, -0.081],
                    end + [0.13, sgn * 0.6, -0.081], end + [-0.13, sgn * 0.6, -0.081])
    col.tube("collision_steel", [0, 0, 0], [0, 0, h], 0.12, 0.12, 6)
    return m, l1, col


# Luminaire height of the DK8 median columns above the road (ADR 0146), WORKING_VALUE 9.4-11.3 m: Mapillary
# 494288258686575 with the focal length measured in the frame (1900 px of 2048: 5.57 m lane-dash module of the 0.08 m
# orthophoto, eye 1.0 m from the 3.5 m lane) -> head 9.0 m above the eye = 10.0 m above the deck; orthophoto shadows:
# luminaire shadow on the NE deck 11.3 m, fork shadow of ground column 1 10.8 m at 1.05-1.13 m of shadow per metre.
LAMP_Y_H_M = 10.3
LAMP_MAST_SINK_M = 7.5        # WORKING_VALUE: deepest gap floor under the Putry decks is 6.2 m below the deck (NMT)
LAMP_Y_ARM_R_LOD1 = 0.06     # WORKING_VALUE (ADR 0146): arm radius of the Low mesh, so a 7-9 cm tube does not alias away


def lamp_y(h=10.3, reach=1.3, rise=1.0, console=False, sink=0.0):
    """Median double-arm column of DK8 / Andersa at Rondo Putry (ADR 0133, reshaped in ADR 0146): tapered galvanised
    column, two arms leaving the column top steeply and bending out in an arc to a flat LED housing on each side
    (+y and -y, across both carriageways). Luminaires at `h` above the origin.
    ADR 0146, GUGiK orthophoto 0.08 m (ground column at E -759.9 N 63.5): arm tips 3.8-4.0 m apart including the
    0.65 m housings (-> `reach` 1.3 m to the arm end), arm rise ~1.0 m (shadow of both arms); Mapillary
    494288258686575: rise / half span ~0.5, arc shape. WORKING_VALUE +-0.2 m.
    sink > 0: a mast standing on the ground in the gap between two decks (origin = deck level, shaft continues `sink`
    m below it into the ground under the viaduct, no footing in the mesh). console=True (ADR 0133, kept for other
    rows): column on a steel console bolted to the deck fascia on its +y side."""
    m, l1, col = Mesh(), Mesh(), Mesh()
    m.pole_height = l1.pole_height = h
    if sink > 0:                     # ADR 0162: the grey foot band of the galv atlas belongs on the real ground
        m.ground_z = l1.ground_z = -sink
    hj = h - rise
    for mm, seg, bends, r_arm in ((m, 12, 5, None), (l1, 6, 3, LAMP_Y_ARM_R_LOD1)):
        if console:
            mm.box("steel_galv", [0, 0, 0.015], 0.17, 0.17, 0.015)                      # base plate on the console
            mm.box("steel_galv", [0, 0.105, -0.17], 0.13, 0.255, 0.17)                 # console into the fascia
        elif sink <= 0:
            mm.box("concrete_base", [0, 0, -0.01], 0.25, 0.25, 0.09)
        z0 = -sink if sink > 0 else (0.03 if console else 0.06)
        r_base = 0.095 + 0.0035 * sink                                                # same taper continued downward
        mm.tube("steel_galv", [0, 0, z0], [0, 0, hj + 0.12], r_base, 0.055, seg)
        for sgn in (1, -1):
            pts = [np.array([0.0, 0.0, hj])]
            for k in range(1, bends + 1):                # quarter ellipse: vertical at the column, flat at the housing
                a = k / bends * math.pi / 2
                pts.append(np.array([0.0, sgn * reach * (1 - math.cos(a)), hj + rise * math.sin(a)]))
            for k, (a_, b_) in enumerate(zip(pts[:-1], pts[1:])):
                r0 = r_arm or (0.045 - 0.010 * k / bends)
                r1 = r_arm or (0.045 - 0.010 * (k + 1) / bends)
                mm.tube("steel_galv", a_, b_, r0, r1, max(4, seg // 2), cap=False)
            end = pts[-1]
            mm.box("luminaire_housing", end + [0, sgn * 0.32, -0.03], 0.16, 0.34, 0.05)
            mm.quad("lamp_glass", end + [-0.13, sgn * 0.04, -0.081], end + [0.13, sgn * 0.04, -0.081],
                    end + [0.13, sgn * 0.6, -0.081], end + [-0.13, sgn * 0.6, -0.081])
    col.tube("collision_steel", [0, 0, -sink], [0, 0, hj], 0.12, 0.12, 6)
    return m, l1, col


def lamp_old(h, kind, led=False):
    """led=True (ADR 0216, owner D65 p.8 "white LED"): the same pole and arm with the sodium head replaced by a flat LED
    housing and clear glass (materials of lamp(): luminaire_housing, lamp_glass) - a retrofit, triangle count unchanged.
    Second lamp family for side streets (critic R2 #10): older installations still common on Polish residential
    and industrial access roads (shapes typical, no product copied; dimensions WORKING_VALUE).
      kind "concrete": spun-concrete pole (żerdź wirowana, 0.30 -> 0.14 m) with a steel arm rising in an arc and an
        elongated "cobra" sodium luminaire (orange-tinted bowl);
      kind "steel":    thin grey-painted steel pole with a straight arm tilted up 15 deg and a box luminaire."""
    m, l1, col = Mesh(), Mesh(), Mesh()
    m.pole_height = l1.pole_height = h
    for mm, seg in ((m, 10), (l1, 5)):
        if kind == "concrete":
            mm.tube("concrete_pole", [0, 0, -0.3], [0, 0, 0], 0.15, 0.15, seg, cap=False)
            mm.tube("concrete_pole", [0, 0, 0], [0, 0, h], 0.15, 0.07, seg)
            pts = [np.array([0.0, 0.05, h - 1.4])]
            bends = 6 if seg > 5 else 3
            for k in range(1, bends + 1):              # same silhouette, fewer sections on Low
                a = k / bends * math.pi / 2
                pts.append(np.array([0.0, 0.05 + 1.2 * math.sin(a), h - 1.4 + 1.0 * (1 - math.cos(a)) + 0.35 * math.sin(a)]))
            pts.append(pts[-1] + [0, 0.5, 0.06])
            for a_, b_ in zip(pts[:-1], pts[1:]):
                mm.tube("steel_painted_grey", a_, b_, 0.03, 0.03, max(4, seg // 2), cap=False)
            for zb in (h - 1.4, h - 0.7):               # clamp bands
                rr = 0.15 - 0.08 * zb / h + 0.004
                mm.tube("steel_painted_grey", [0, 0, zb], [0, 0, zb + 0.08], rr, rr, seg, cap=False)
            e = pts[-1]
            # A sloped, bevelled sodium housing rather than a flat LED box; same 12 housing triangles.
            # Generic proportions, WORKING_VALUE; no manufacturer's model or branding.
            housing = e + np.array([[-.11,.06,-.10], [.11,.06,-.10], [-.12,.66,-.10], [.12,.66,-.10],
                                    [-.17,-.05,.10], [.17,-.05,.10], [-.16,.78,.06], [.16,.78,.06]])
            faces = [(0,2,3,1), (4,5,7,6), (0,1,5,4), (2,6,7,3), (0,4,6,2), (1,3,7,5)]
            triangles = [t for a,b,c,d in faces for t in ((a,b,c),(a,c,d))]
            if led:                                    # flat LED box on the arm end (12 triangles, as the old housing)
                mm.box("luminaire_housing", e + [0, 0.36, -0.03], 0.16, 0.34, 0.05)
                mm.quad("lamp_glass", e + [-.13,.08,-.081], e + [.13,.08,-.081], e + [.13,.64,-.081], e + [-.13,.64,-.081])
            else:
                mm.add("luminaire_old", housing, triangles)
                mm.quad("lamp_glass_sodium", e + [-.10,.09,-.102], e + [-.11,.63,-.102],
                        e + [.11,.63,-.102], e + [.10,.09,-.102])
        else:
            mm.box("concrete_base", [0, 0, -0.01], 0.2, 0.2, 0.09)
            mm.tube("steel_painted_grey", [0, 0, 0.06], [0, 0, h - 0.2], 0.075, 0.05, seg)
            if seg > 5:
                mm.box("steel_painted_grey", [0, -0.073, 0.55], 0.033, 0.005, 0.13)  # flush service hatch
            top = np.array([0, 0, h - 0.35])
            end = top + np.array([0, 1.4 * math.cos(math.radians(15)), 1.4 * math.sin(math.radians(15))])
            mm.tube("steel_painted_grey", top, end, 0.03, 0.03, max(4, seg // 2))
            mm.box("luminaire_housing" if led else "luminaire_old", end + [0, 0.28, 0.0], 0.14, 0.3, 0.07 if not led else 0.05)
            mm.quad("lamp_glass" if led else "lamp_glass_sodium", end + [-0.11, 0.04, -0.072], end + [0.11, 0.04, -0.072],
                    end + [0.11, 0.52, -0.072], end + [-0.11, 0.52, -0.072])
    col.tube("collision_steel", [0, 0, 0], [0, 0, h],
             0.16 if kind == "concrete" else 0.13, 0.08 if kind == "concrete" else 0.13, 6)
    return m, l1, col


def lamp_arc(h=9.0, reach=2.2, double=False):
    """Arched single / double arm column ("pastoral"): tapered galvanised steel column, arm rising in one continuous
    arc to `reach`, elongated sodium "cobra" luminaire. The lamp family of the Kwadrat Park access road and yard
    (CC0 photo 20210904_101250, Rakoon, Commons: tall arched columns along the lane; reference only, proportions
    by eye: column ~9 m, arm ~2 m; WORKING_VALUE). Arm along +y."""
    m, l1, col = Mesh(), Mesh(), Mesh()
    m.pole_height = l1.pole_height = h
    for mm, seg in ((m, 10), (l1, 5)):
        mm.box("concrete_base", [0, 0, -0.01], 0.28, 0.28, 0.09)
        mm.tube("steel_galv", [0, 0, 0.08], [0, 0, 1.1], 0.095, 0.085, seg)             # base section with the hatch
        mm.tube("steel_galv", [0, 0, 1.1], [0, 0, h - 1.6], 0.075, 0.045, seg)
        if seg > 5:
            mm.box("steel_galv", [0, -0.092, 0.62], 0.045, 0.006, 0.16)                 # service hatch
            mm.tube("steel_galv", [0, 0, 1.08], [0, 0, 1.13], 0.10, 0.08, seg)          # collar
        for sgn in ((1, -1) if double else (1,)):
            pts = [np.array([0.0, 0.0, h - 1.6])]
            n = 8 if seg > 5 else 4
            for k in range(1, n + 1):                                                    # quarter ellipse up and out
                a = k / n * math.pi / 2
                pts.append(np.array([0.0, sgn * reach * (1 - math.cos(a)), h - 1.6 + 1.6 * math.sin(a)]))
            for a_, b_ in zip(pts[:-1], pts[1:]):
                mm.tube("steel_galv", a_, b_, 0.04, 0.035, max(4, seg // 2), cap=False)
            e = pts[-1]
            mm.box("luminaire_old", e + [0, sgn * 0.34, -0.02], 0.13, 0.38, 0.07)
            mm.quad("lamp_glass_sodium", e + [-0.10, sgn * 0.05, -0.092], e + [0.10, sgn * 0.05, -0.092],
                    e + [0.10, sgn * 0.66, -0.092], e + [-0.10, sgn * 0.66, -0.092])
    col.tube("collision_steel", [0, 0, 0], [0, 0, h], 0.13, 0.13, 6)
    return m, l1, col


LAMP_HERITAGE_H_M = 4.50        # WORKING_VALUE: total height to lantern finial (Tykocin Rynek Commons cs153250600, cs202183436)
LAMP_HERITAGE_REACH_M = 0.68    # WORKING_VALUE: half-span between lantern centres along +-y (ratio ~0.152 * H)


def _frustum(mm, mat, z0, z1, r0, r1, seg=6, xy=(0.0, 0.0), cap_bot=False, cap_top=False, ang_off=0.0):
    """Vertical frustum centred at `xy` with outward-wound side quads and optional outward-wound caps."""
    ox, oy = xy
    a = np.linspace(0, 2 * math.pi, seg, endpoint=False) + ang_off
    cx, cy = np.cos(a), np.sin(a)
    V = np.vstack([
        np.column_stack([ox + r0 * cx, oy + r0 * cy, np.full(seg, z0)]),
        np.column_stack([ox + r1 * cx, oy + r1 * cy, np.full(seg, z1)]),
    ])
    T = []
    for i in range(seg):
        j = (i + 1) % seg
        T += [(i, j, seg + j), (i, seg + j, seg + i)]
    UV = np.column_stack([np.tile(np.arange(seg) / seg, 2), np.repeat([z0, z1], seg)])
    mm.add(mat, V, T, UV)
    if cap_bot:
        Vb = np.vstack([[ox, oy, z0], V[:seg]])
        Tb = [(0, 1 + (i + 1) % seg, 1 + i) for i in range(seg)]
        mm.add(mat, Vb, Tb)
    if cap_top:
        Vt = np.vstack([[ox, oy, z1], V[seg:]])
        Tt = [(0, 1 + i, 1 + (i + 1) % seg) for i in range(seg)]
        mm.add(mat, Vt, Tt)


def _sweep(mm, mat, pts, r0, r1=None, seg=4):
    """Continuous shared-ring tube sweep along 3D polyline `pts` (smooth mitered rings, no kinks or gaps)."""
    pts = [np.asarray(p, float) for p in pts]
    r1 = r0 if r1 is None else r1
    n_pts = len(pts)
    a = np.linspace(0, 2 * math.pi, seg, endpoint=False)
    V, T, UV = [], [], []
    cum_s = 0.0
    for i, p in enumerate(pts):
        if i == 0:
            tan = pts[1] - pts[0]
        elif i == n_pts - 1:
            tan = pts[-1] - pts[-2]
        else:
            t0 = pts[i] - pts[i - 1]
            t1 = pts[i + 1] - pts[i]
            t0 /= max(1e-9, float(np.linalg.norm(t0)))
            t1 /= max(1e-9, float(np.linalg.norm(t1)))
            tan = t0 + t1
        ln = float(np.linalg.norm(tan))
        tan = tan / ln if ln > 1e-9 else np.array([0.0, 0.0, 1.0])
        ref = np.array([1.0, 0.0, 0.0]) if abs(tan[0]) < 0.9 else np.array([0.0, 0.0, 1.0])
        u = np.cross(tan, ref)
        u /= np.linalg.norm(u)
        v = np.cross(tan, u)
        r = r0 + (r1 - r0) * (i / max(1, n_pts - 1))
        if i > 0:
            cum_s += float(np.linalg.norm(pts[i] - pts[i - 1]))
        ring = p + (np.cos(a)[:, None] * u + np.sin(a)[:, None] * v) * r
        V.append(ring)
        UV.append(np.column_stack([np.arange(seg) / seg, np.full(seg, cum_s)]))
    V = np.vstack(V)
    UV = np.vstack(UV)
    for i in range(n_pts - 1):
        b0, b1 = i * seg, (i + 1) * seg
        for j in range(seg):
            jn = (j + 1) % seg
            T += [(b0 + j, b0 + jn, b1 + jn), (b0 + j, b1 + jn, b1 + j)]
    mm.add(mat, V, T, UV)


def _heritage_lantern(mm, iron, glass, cy, k_h, detailed=True):
    """Hexagonal lantern head centred at (0, cy) with tapered glass, corner ribs and stepped roof."""
    seg = 6 if detailed else 5
    xy = (0.0, cy)
    _frustum(mm, iron, 3.80 * k_h, 3.88 * k_h, 0.042, 0.092, seg=seg, xy=xy, cap_bot=True)
    _frustum(mm, glass, 3.88 * k_h, 4.20 * k_h, 0.088, 0.152, seg=seg, xy=xy, cap_bot=True, cap_top=True)
    if detailed:
        for k in range(seg):
            ang = 2 * math.pi * k / seg
            ca, sa = math.cos(ang), math.sin(ang)
            mm.tube(iron, [0.094 * ca, cy + 0.094 * sa, 3.88 * k_h],
                    [0.158 * ca, cy + 0.158 * sa, 4.20 * k_h], 0.008, 0.008, 3, cap=False)
        _frustum(mm, iron, 4.20 * k_h, 4.34 * k_h, 0.200, 0.075, seg=seg, xy=xy, cap_bot=True)
        _frustum(mm, iron, 4.34 * k_h, 4.41 * k_h, 0.085, 0.028, seg=seg, xy=xy, cap_bot=True)
        _frustum(mm, iron, 4.41 * k_h, 4.50 * k_h, 0.018, 0.004, seg=seg, xy=xy, cap_top=True)
    else:
        _frustum(mm, iron, 4.20 * k_h, 4.42 * k_h, 0.195, 0.020, seg=seg, xy=xy, cap_bot=True, cap_top=True)


def lamp_heritage(h=LAMP_HERITAGE_H_M, reach=LAMP_HERITAGE_REACH_M):
    """Historic double-arm cast-iron plaza lamp ("pastorał" scroll brackets, hexagonal lanterns) for Tykocin Rynek.

    Local frame: +y/-y = arm plane (facing road / square), z = up, origin at paving level (base extends to z = -0.08 m
    inside the 15 cm contact window so slopes never expose a gap). References: Wikimedia Commons cs153250600,
    cs202183436, cs202183366, cs152250554 (reference only). All dimensions WORKING_VALUE.
    """
    m, l1, col = Mesh(), Mesh(), Mesh()
    iron = "fence_anthracite"
    glass = "lamp_glass"
    k_h = h / LAMP_HERITAGE_H_M
    z_top = 4.12 * k_h

    # LOD0 pole & cast-iron base
    _frustum(m, iron, -0.08, 0.07, 0.155, 0.135, seg=8, cap_bot=True, cap_top=True)
    _frustum(m, iron, 0.07, 0.92 * k_h, 0.115, 0.100, seg=8)
    _frustum(m, iron, 0.92 * k_h, 1.00 * k_h, 0.125, 0.105, seg=8, cap_bot=True)
    _frustum(m, iron, 1.00 * k_h, 1.12 * k_h, 0.095, 0.062, seg=8, cap_bot=True)
    _frustum(m, iron, 1.12 * k_h, z_top, 0.058, 0.040, seg=8)
    _frustum(m, iron, z_top, 4.20 * k_h, 0.048, 0.012, seg=8, cap_bot=True, cap_top=True)

    # LOD1 simplified pole
    _frustum(l1, iron, -0.08, 0.96 * k_h, 0.14, 0.10, seg=5, cap_bot=True)
    _frustum(l1, iron, 0.96 * k_h, z_top, 0.062, 0.042, seg=5, cap_bot=True, cap_top=True)

    for sgn in (1.0, -1.0):
        # LOD0 lyre/scroll bracket (continuous swept tubes: no kinks or gaps)
        for z_bar in (3.82 * k_h, 4.00 * k_h):
            m.tube(iron, [0.0, 0.0, z_bar], [0.0, sgn * 0.13, z_bar], 0.014, 0.014, 4, cap=False)
        m.tube(iron, [0.0, sgn * 0.13, 3.68 * k_h], [0.0, sgn * 0.13, 4.06 * k_h], 0.016, 0.016, 4, cap=False)
        _frustum(m, iron, 4.06 * k_h, 4.10 * k_h, 0.019, 0.008, seg=4, xy=(0.0, sgn * 0.13), cap_top=True)
        # Smooth U/J lower arm: drops steeply from upright, curves through a round bottom arc up to the lantern base
        arm_pts = [
            [0.0, sgn * 0.13, 3.74 * k_h],
            [0.0, sgn * 0.145, 3.56 * k_h],
            [0.0, sgn * 0.22, 3.42 * k_h],
            [0.0, sgn * 0.34, 3.35 * k_h],
            [0.0, sgn * 0.47, 3.36 * k_h],
            [0.0, sgn * 0.58, 3.46 * k_h],
            [0.0, sgn * 0.65, 3.62 * k_h],
            [0.0, sgn * reach, 3.80 * k_h],
        ]
        _sweep(m, iron, arm_pts, 0.018, 0.015, seg=4)

        # Smooth S/C inner scroll curling around a solid oval medallion
        scroll_pts = [
            [0.0, sgn * 0.13, 3.88 * k_h],
            [0.0, sgn * 0.23, 3.83 * k_h],
            [0.0, sgn * 0.34, 3.75 * k_h],
            [0.0, sgn * 0.43, 3.63 * k_h],
            [0.0, sgn * 0.41, 3.52 * k_h],
            [0.0, sgn * 0.33, 3.48 * k_h],
            [0.0, sgn * 0.26, 3.54 * k_h],
            [0.0, sgn * 0.28, 3.62 * k_h],
            [0.0, sgn * 0.35, 3.64 * k_h],
        ]
        _sweep(m, iron, scroll_pts, 0.010, 0.009, seg=4)
        # Solid medallion disc inside the scroll loop (faces +-x)
        med_a = np.linspace(0, 2 * math.pi, 6, endpoint=False)
        for sx in (-0.008, 0.008):
            mc = np.array([[sx, sgn * 0.35, 3.57 * k_h]])
            mr = np.column_stack([np.full(6, sx), sgn * 0.35 + 0.042 * np.cos(med_a), 3.57 * k_h + 0.032 * np.sin(med_a)])
            mt = [(0, 1 + i, 1 + (i + 1) % 6) for i in range(6)]
            if sx < 0:  # both arms use the same winding of the YZ ring
                mt = [(a_, c_, b_) for a_, b_, c_ in mt]
            m.add(iron, np.vstack([mc, mr]), mt)
        _heritage_lantern(m, iron, glass, sgn * reach, k_h, detailed=True)

        # LOD1 simplified continuous curved arm + lantern
        arm1 = [
            [0.0, sgn * 0.05, 3.74 * k_h],
            [0.0, sgn * (reach * 0.35), 3.43 * k_h],
            [0.0, sgn * (reach * 0.65), 3.43 * k_h],
            [0.0, sgn * reach, 3.80 * k_h],
        ]
        _sweep(l1, iron, arm1, 0.028, 0.025, seg=4)
        _heritage_lantern(l1, iron, glass, sgn * reach, k_h, detailed=False)

    col.tube("collision_steel", [0, 0, 0], [0, 0, h], 0.16, 0.16, 6)
    return m, l1, col


SIGN_POST_LOD1_SCALE = 1.20     # WORKING_VALUE (ADR 0337): LOD1 tube radius boost so a Ø60 mm post stays legible at 50-250 m


def sign_post():
    """Ø60.3 mm galvanised / painted road-sign post (ADR 0337, critic build #5 pkt 10; wear/U-channel addendum).

    Local z runs 0..1 and is scaled per instance by `sz` (~2.7-3.5 m). Uses a single material slot (`sign_post_galv`,
    weathered matte hot-dip zinc reusing `furniture_galv` grain + foot splash: +0 draws). The 12-sided LOD0 ring lets
    `Kamion/Furniture Post` reshape municipal-road instances (`wear.y > 0.5`) into a 50x30 mm U-channel profile and
    switch painted grey-white vs weathered zinc per instance (`wear.x`) without extra prototypes or draw calls.
    The buried end (-0.04 in unit scale = ~11-14 cm embedded at typical sign heights) stays inside the 15 cm
    contact-audit window (ADR 0102), and a subtle ground collar anchors the post visually into verges and paving.
    LOD1 uses a 6-sided tube scaled by `SIGN_POST_LOD1_SCALE` so posts do not sub-pixel away against rural fields.
    """
    m, l1, col = Mesh(), Mesh(), Mesh()
    r = S.SIGN_POST_D / 2
    # LOD0: 12-sided shaft + subtle ground collar (same single material slot, UV v maps foot splash to the bottom)
    m.tube("sign_post_galv", [0, 0, -0.04], [0, 0, 1.0], r, None, 12)
    m.tube("sign_post_galv", [0, 0, -0.025], [0, 0, 0.022], r * 1.85, r * 1.18, 12)
    # Remap vertical UVs on LOD0 to the lower 35 % of furniture_galv (foot splash at z <= 0.06, clean zinc above)
    for Vs, _, UVs in [m.prims["sign_post_galv"]]:
        for V, UV in zip(Vs, UVs):
            UV[:, 1] = np.clip((V[:, 2] + 0.02) * 0.35, 0.002, 0.38)
    # LOD1: 6-sided tube (was 4-sided 42.6 mm across diagonal) with slight anti-alias boost
    l1.tube("sign_post_galv", [0, 0, -0.04], [0, 0, 1.0], r * SIGN_POST_LOD1_SCALE, None, 6)
    for Vs, _, UVs in [l1.prims["sign_post_galv"]]:
        for V, UV in zip(Vs, UVs):
            UV[:, 1] = np.clip((V[:, 2] + 0.02) * 0.35, 0.002, 0.38)
    col.tube("collision_steel", [0, 0, 0], [0, 0, 1.0], 0.05, None, 4)
    return m, l1, col


def plate(code):
    """Sign plate centred at (0, 0, 0), facing +y, on the post (axis at y = 0).

    Polish plates are aluminium sheet with a folded (double-bent) edge, ~25 mm deep (catalogue practice,
    WORKING_VALUE): face (retroreflective foil, our weathered texture), rim, grey mill-finish back with a label
    (signs.plate_back) and two galvanised clamps (obejmy) around the Ø60 mm post."""
    shape, _ = SG.face(code)
    size = S.SIGN_SIZE["triangle" if shape == "triangle_up" else "square" if shape == "rect" else shape]
    m, l1 = Mesh(), Mesh()
    rim = 0.025
    y = S.SIGN_POST_D / 2 + 0.012 + rim             # face; the back clears the post by 12 mm
    n = {"disc": 32, "octagon": 8, "triangle": 3, "diamond": 4, "square": 4, "triangle_up": 3, "rect": 4}[shape]
    r = size / 2
    uvc = (0.5, 0.5)                # texture coordinate of the fan centre (plate origin)
    rect_h = None
    if shape == "triangle_up":      # ADR 0268: upright warning triangle (A-9 / A-10), origin at the centroid
        h = size * math.sqrt(3) / 2
        pts2 = [(-size / 2, -h / 3), (size / 2, -h / 3), (0, 2 * h / 3)]
        top = SG.TRI_UP_TOP
        hp = (SG.S - 16) * math.sqrt(3) / 2
        uvs = [(8 / 512, 1 - (top + hp) / 512), (504 / 512, 1 - (top + hp) / 512), (0.5, 1 - top / 512)]
        uvc = (0.5, 1 - (top + 2 * hp / 3) / 512)
    elif shape == "rect":           # ADR 0268: rectangular plate (G-1, G-2, board), size per code (signs.RECT)
        rw, rect_h = SG.rect_size(code)
        pts2 = [(-rw / 2, -rect_h / 2), (rw / 2, -rect_h / 2), (rw / 2, rect_h / 2), (-rw / 2, rect_h / 2)]
        uvs = [(0.0, 0.0), (1.0, 0.0), (1.0, 1.0), (0.0, 1.0)]
    elif shape == "triangle":       # inverted triangle (A-7), side = size
        h = size * math.sqrt(3) / 2
        pts2 = [(-size / 2, h / 3), (size / 2, h / 3), (0, -2 * h / 3)]
        top = (512 - 496 * math.sqrt(3) / 2) / 2          # signs.a7(): side 496 px centred in 512
        uvs = [(8 / 512, 1 - top / 512), (504 / 512, 1 - top / 512), (0.5, 1 - (512 - top) / 512)]
    else:
        rot = {"disc": 0, "octagon": math.pi / 8, "diamond": 0, "square": math.pi / 4}[shape]
        rr = r * (1 / math.cos(math.pi / 4) if shape == "square" else 1)
        pts2 = [(rr * math.cos(rot + 2 * math.pi * k / n), rr * math.sin(rot + 2 * math.pi * k / n)) for k in range(n)]
        if shape == "square":
            pts2 = [(max(-r, min(r, x)), max(-r, min(r, z))) for x, z in pts2]
        uvs = [(0.5 + x / size, 0.5 + z / size) for x, z in pts2]
    # one winding for every shape (clockwise in (x, z), as the triangle): the counter-clockwise discs / octagons /
    # squares had their face culled from the front, so B-33 / C-12 showed the grey back to the driver (review r4 W-H3:
    # "one grey plate seen from behind")
    area2 = sum(pts2[k][0] * pts2[(k + 1) % len(pts2)][1] - pts2[(k + 1) % len(pts2)][0] * pts2[k][1] for k in range(len(pts2)))
    if area2 > 0:
        pts2, uvs = pts2[::-1], uvs[::-1]
    k_ = len(pts2)
    hh = rect_h if rect_h else size * (math.sqrt(3) / 2 if shape in ("triangle", "triangle_up") else 1.0)
    for mm, full in ((m, True), (l1, False)):
        V = [[0, y, 0]] + [[x, y, z] for x, z in pts2]
        # u runs against local +x: seen from the front (+y) in Unity, local +x is on the viewer's left (the C-12 arrows
        # turned clockwise and digits would read mirrored; checked on route-putry-entry-signs, ADR 0023)
        UV = [(1.0 - uvc[0], uvc[1])] + [(1.0 - u, v) for u, v in uvs]
        T = [(0, 1 + (k + 1) % k_, 1 + k) for k in range(k_)]
        T = [(a, c, b) for a, b, c in T]        # face +y
        mm.add(f"sign_{code}", V, T, UV)
        yb = y - rim if full else y - 0.004
        Vb = [[0, yb, 0]] + [[x, yb, z] for x, z in pts2]
        # ADR0120: one 1 m atlas width, with the same normalised clamp heights for every shape.
        # The 0.6 vertical inset keeps the A-7 centroid-based triangle inside the texture.
        UVb = [(0.5, 0.5)] + [(0.5 - x, 0.5 + 0.6 * z / hh) for x, z in pts2]
        mm.add("plate_back", Vb, [(0, 1 + (k + 1) % k_, 1 + k) for k in range(k_)], UVb)
        if full:                                    # folded rim (outward normals)
            Vr, Tr, UVr = [], [], []
            for k in range(k_):
                (x0, z0), (x1, z1) = pts2[k], pts2[(k + 1) % k_]
                o = len(Vr)
                Vr += [[x0, y, z0], [x1, y, z1], [x1, yb, z1], [x0, yb, z0]]
                UVr += [(0.05, 0.05), (0.20, 0.05), (0.20, 0.20), (0.05, 0.20)]
                # ADR 0236 (budget): outward side only. The rim closes the volume between face and back, its inner
                # side can never be seen (it was 64 of the 240 triangles of a disc).
                nrm = np.cross(np.subtract(Vr[o + 2], Vr[o]), np.subtract(Vr[o + 1], Vr[o]))
                out_ = nrm[0] * (x0 + x1) + nrm[2] * (z0 + z1) > 0
                Tr += [(o, o + 2, o + 1), (o, o + 3, o + 2)] if out_ else [(o, o + 1, o + 2), (o, o + 2, o + 3)]
            mm.add("plate_back", Vr, Tr, UVr)
    for zc in (-hh * 0.28, hh * 0.22):              # clamps around the post, behind the plate
        m.box("steel_galv", [0, 0.0, zc], S.SIGN_POST_D / 2 + 0.008, S.SIGN_POST_D / 2 + 0.008, 0.022)
        m.box("steel_galv", [0, (S.SIGN_POST_D / 2 + y - rim) / 2 + 0.004, zc], 0.06, (y - rim - S.SIGN_POST_D / 2) / 2, 0.018)
    # ADR0120 r2: retain rear mounting hardware on Low without another material slot.
    # Low reuses its EXISTING plate_back slot. steel_galv would add a draw on every Low sign.
    # Two simple rear spacers stand in for the High collar/rail assembly: 24 triangles total.
    hardware = Mesh()
    for zc in (-hh * 0.28, hh * 0.22):
        hardware.box("plate_back", [0, 0.012, zc], 0.065, y - 0.004 - 0.012, 0.018)
    for part in hardware.out():
        l1.add("plate_back", part["V"], part["T"], np.full((len(part["V"]), 2), 0.10))
    return m, l1, None


# ADR 0162 (budget): OB code -> v height of the plain grey back band that export.py appends under the board face in
# the board's own texture. Face, back sheet and rails then share ONE material: 1 instanced draw per board, not 3
# (the 3 new al. Tysiąclecia portals added 5 boards = +15 draws on the Putry approach cameras).
BOARD_BAND = {}
BOARD_BAND_PX = 16
BOARD_BACK_SRGB = (126, 128, 128)        # = materials "board_back" colour 0.21/0.22/0.22 linear (ADR 0127 plain back)


def board(code, w, h):
    m, l1 = Mesh(), Mesh()
    y = 0.06
    band = BOARD_BAND.get(code) if code.startswith("OB_") else None
    v0 = band or 0.0
    # face normal +y like the plates (the old winding showed every E-2 / gantry board's grey back to the driver)
    # ADR 0236 (budget): LOD1 = face + back sheet (4 triangles); the two rails behind the sheet (24 of the 28
    # triangles) are not visible from the LOD1 distance (>= 50 m at lodBias 1).
    for mm in (m, l1):
        mm.quad(f"sign_{code}", [-w / 2, y, -h / 2], [-w / 2, y, h / 2], [w / 2, y, h / 2], [w / 2, y, -h / 2],
                uv=((1, v0), (1, 1), (0, 1), (0, v0)))   # u mirrored as on the plates
    if band:
        # overhead board with a back band: back sheet + rails sample the band centre (plain grey, ADR 0127)
        buv = (0.5, band / 2)
        for mm in (m, l1):
            mm.quad(f"sign_{code}", [w / 2, y - 0.01, -h / 2], [w / 2, y - 0.01, h / 2], [-w / 2, y - 0.01, h / 2],
                    [-w / 2, y - 0.01, -h / 2], uv=(buv,) * 4)
        tmp = Mesh()
        for sx in (-1, 1):
            tmp.box("rail", [sx * w / 2 * 0.7, 0.02, 0], 0.03, 0.03, h / 2)
        for V, T, _ in zip(*tmp.prims["rail"]):
            m.add(f"sign_{code}", V, T - T.min(), np.tile(buv, (len(V), 1)))
        return m, l1, None
    # overhead boards (gantries, "OB_") without a band: plain grey sheet back (ADR 0127), other boards the plate back
    for mm in (m, l1):
        mm.quad("board_back" if code.startswith("OB_") else "plate_back",
                [w / 2, y - 0.01, -h / 2], [w / 2, y - 0.01, h / 2], [-w / 2, y - 0.01, h / 2],
                [-w / 2, y - 0.01, -h / 2],
                uv=((0.05, 0.05), (0.05, 0.20), (0.20, 0.20), (0.20, 0.05)))
    for sx in (-1, 1):
        m.box("steel_galv", [sx * w / 2 * 0.7, 0.02, 0], 0.03, 0.03, h / 2)   # rails (Z-profile)
    return m, l1, None


# Signal head variants (ADR 0193, research M66 / Dz.U. 2019 poz. 2311 zał. 3 pkt 3.3.5.6 & rys. 10.28).
# key -> (chambers, lens diameter m, contrast back plate, lit sequence top->bottom)
# Overhead heads on mast arms (`signal_head`) carry the 0.85 x 1.40 m black contrast plate with a 40 mm white border
# inset 20 mm from the R70 outer edge, behind the 280 mm deep housing, tilted 7 deg down toward oncoming traffic.
# Side-mounted pole heads (`signal_head_side`) and pedestrian heads (`signal_ped`, S-5) have NO contrast plate.
SIGNAL_VARIANTS = {
    "signal_head": (3, 0.30, True, ("red", "yellow", "green")),
    "signal_head_side": (3, 0.30, False, ("red", "yellow", "green")),
    "signal_head2": (2, 0.30, True, ("red", "green")),
    "signal_head1": (1, 0.30, True, ("red",)),
    "signal_ped": (2, 0.20, False, ("red", "green")),
    "signal_bike": (3, 0.20, False, ("red", "yellow", "green")),
}

SIGNAL_PLATE_W_M = 0.85              # Dz.U. rys. 10.28a: 850 x 1400 mm overhead contrast plate for S-1 (Ø300)
SIGNAL_PLATE_H_M = 1.40
SIGNAL_PLATE_R_M = 0.070             # R70 corner radius
SIGNAL_BORDER_W_M = 0.040            # 40 mm white border strip
SIGNAL_BORDER_MARGIN_M = 0.020       # 20 mm black outer margin
SIGNAL_VISOR_L_M = 0.22              # >= 0.20 m (Dz.U. s. 709), WORKING_VALUE 0.22 m (M66)
SIGNAL_OVERHEAD_TILT_DEG = 7.0       # 5-10 deg downward toward oncoming traffic (Dz.U. s. 755), WORKING_VALUE 7 deg


def _rrect_cw(hx, hz, r, seg):
    """Clockwise 2D rounded-rectangle perimeter in (x, z) with half-extents (hx, hz) and corner radius r."""
    r = max(0.0, min(float(r), float(hx) - 1e-4, float(hz) - 1e-4))
    corners = (
        (-hx + r, hz - r, math.pi, math.pi / 2),
        (hx - r, hz - r, math.pi / 2, 0.0),
        (hx - r, -hz + r, 0.0, -math.pi / 2),
        (-hx + r, -hz + r, -math.pi / 2, -math.pi),
    )
    pts = []
    for cx, cz, a0, a1 in corners:
        for k in range(seg + 1):
            a = a0 + (a1 - a0) * k / seg
            pts.append((cx + r * math.cos(a), cz + r * math.sin(a)))
    return pts


def _tilt_mesh_down(mm, deg):
    if not deg:
        return
    a = math.radians(deg)
    ca, sa = math.cos(a), math.sin(a)
    for Vs, _, _ in mm.prims.values():
        for V in Vs:
            y, z = V[:, 1].copy(), V[:, 2].copy()
            V[:, 1] = y * ca + z * sa
            V[:, 2] = -y * sa + z * ca


def _signal_head(lit, n=3, d=0.30, plate=True, order=("red", "yellow", "green"), tilt_deg=None):
    """Signal head, front (lenses) towards +y, stack symmetric in z.

    Layout (head frame, before tilt): housing y = -0.080..+0.200 (280 mm deep); when `plate=True`, contrast backplate
    (tarcza kontrastowa, 0.85 x 1.40 m, R70 corners) sits at the rear plane of the chamber (y = -0.085..-0.075, BEHIND
    the housing) so the 280 mm black housing and 220 mm visors protrude in front of the plate toward the driver, while
    the rear of both plate and housing is black. White border (`signal_border`, 40 mm wide, inset 20 mm from the outer
    edge) sits 3 mm proud of the plate front face (`y = -0.072`, normal +y). Overhead (`plate=True`) heads tilt 7 deg
    downward toward oncoming traffic (+y)."""
    if tilt_deg is None:
        tilt_deg = SIGNAL_OVERHEAD_TILT_DEG if plate else 0.0
    m, l1 = Mesh(), Mesh()
    pitch = d + 0.06
    hw = d / 2 + 0.04
    hh = n * pitch / 2 + 0.02
    ph = SIGNAL_PLATE_W_M / 2
    pz = SIGNAL_PLATE_H_M / 2 - (3 - n) * pitch / 2
    yb0, yb1 = -0.085, -0.075
    yh0, yh1 = -0.080, 0.200                             # 280 mm deep black chamber housing
    for mm, cseg in ((m, 3), (l1, 1)):
        mm.box("signal_housing", [0, (yh0 + yh1) / 2, 0], hw, (yh1 - yh0) / 2, hh)
        if plate:
            outer = _rrect_cw(ph, pz, SIGNAL_PLATE_R_M, cseg)
            K = len(outer)
            Vf = [[0.0, yb1, 0.0]] + [[x, yb1, z] for x, z in outer]
            Vb = [[0.0, yb0, 0.0]] + [[x, yb0, z] for x, z in outer]
            mm.add("signal_backplate", Vf, [(0, 1 + i, 1 + (i + 1) % K) for i in range(K)])
            mm.add("signal_backplate", Vb, [(0, 1 + (i + 1) % K, 1 + i) for i in range(K)])
            if mm is m:
                Vr, Tr = [], []
                for i in range(K):
                    (x0, z0), (x1, z1) = outer[i], outer[(i + 1) % K]
                    o = len(Vr)
                    Vr += [[x0, yb1, z0], [x1, yb1, z1], [x1, yb0, z1], [x0, yb0, z0]]
                    Tr += [(o, o + 2, o + 1), (o, o + 3, o + 2)]
                mm.add("signal_backplate", Vr, Tr)
            bm, bw = SIGNAL_BORDER_MARGIN_M, SIGNAL_BORDER_W_M
            b_out = _rrect_cw(ph - bm, pz - bm, SIGNAL_PLATE_R_M - bm, cseg)
            b_in = _rrect_cw(ph - bm - bw, pz - bm - bw, SIGNAL_PLATE_R_M - bm - bw, cseg)
            yb = yb1 + 0.003                             # 3 mm proud of the plate front face, normal +y
            Vb_ring, Tb_ring = [], []
            for i in range(K):
                j = (i + 1) % K
                o = len(Vb_ring)
                Vb_ring += [[b_out[i][0], yb, b_out[i][1]], [b_out[j][0], yb, b_out[j][1]],
                            [b_in[j][0], yb, b_in[j][1]], [b_in[i][0], yb, b_in[i][1]]]
                Tb_ring += [(o, o + 1, o + 2), (o, o + 2, o + 3)]
            mm.add("signal_border", Vb_ring, Tb_ring)
    y0 = yh1 + 0.003
    seq = order[:n] if n == len(order) else tuple(order)
    for k in range(n):
        col = seq[k]
        z = (n - 1) / 2 * pitch - k * pitch
        on = col == lit
        mat = f"signal_{col}_{'on' if on else 'off'}"
        N = 16
        ang = [-2 * math.pi * i / N for i in range(N)]       # clockwise in (x, z) = normal +y
        V = [[0, y0, z]] + [[d / 2 * math.cos(t), y0, z + d / 2 * math.sin(t)] for t in ang]
        T = [(0, 1 + i, 1 + (i + 1) % N) for i in range(N)]
        m.add(mat, V, T)
        l1.add(mat, V, T)
        t_, L = 0.008, SIGNAL_VISOR_L_M                      # visor: top slab + cheeks, projecting L = 0.22 m from the face
        yc = yh1 + L / 2
        m.box("signal_housing", [0, yc, z + d / 2 + 0.03], d / 2 + 0.03, L / 2, t_ / 2)
        for sx in (-1, 1):
            m.box("signal_housing", [sx * (d / 2 + 0.03), yc, z + d * 0.12], t_ / 2, L / 2 * 0.85, d / 2 * 0.85 + 0.01)
    _tilt_mesh_down(m, tilt_deg)
    _tilt_mesh_down(l1, tilt_deg)
    if plate:
        # WORKING_VALUE: bracket reaches the arm axis; the housing tilts independently of the bracket.
        for mm in (m, l1):
            mm.tube("signal_housing", [0, 0, hh - 0.08], [0, 0, S.SIGNAL_HEAD_ARM_OFFSET_M],
                    0.035, seg=3, cap=False)
    return m, l1, None


def signal_head(lit, variant="signal_head"):
    n, d, plate, order = SIGNAL_VARIANTS[variant]
    return _signal_head(lit, n, d, plate, order)


def signal_pole(h=S.SIGNAL_POLE_H, arm=0.0):
    """S-1 pole, or (arm > 0) a mast with a curved arm (ADR 0069, Mapillary p42 / p45 / p47 2024: the tapered pole
    bends over in a ~1.5 m radius into a horizontal arm; the arm is at h - 0.4). Arm along local +y."""
    m, l1, col = Mesh(), Mesh(), Mesh()
    R = S.SIGNAL_MAST_BEND_R
    za = h - S.SIGNAL_ARM_DROP_M                          # arm axis height
    for mm, seg, nb in ((m, 10, 6), (l1, 5, 2)):
        if not arm:
            mm.tube("steel_galv", [0, 0, -0.1], [0, 0, h], 0.07, 0.06, seg)
            continue
        mm.tube("steel_galv", [0, 0, -0.1], [0, 0, za - R], 0.13, 0.11, seg, cap=False)
        prev, r_prev = np.array([0.0, 0.0, za - R]), 0.11
        for k in range(1, nb + 1):                      # quarter bend: centre (0, R, za - R)
            a = 0.5 * math.pi * k / nb
            q = np.array([0.0, R - R * math.cos(a), za - R + R * math.sin(a)])
            r = 0.11 - 0.03 * k / nb
            mm.tube("steel_galv", prev, q, r_prev, r, seg, cap=False)
            prev, r_prev = q, r
        mm.tube("steel_galv", prev, [0, arm, za], r_prev, 0.05, seg, cap=True)
    col.tube("collision_steel", [0, 0, 0], [0, 0, h], 0.15, None, 6)
    return m, l1, col


# ---------------------------------------------------------------- BKM bus shelter (ADR 0162, research G5)
# Białystok city shelters, BKM "Wzór plastyczny wiaty przystankowej" (SIWZ 2019 zał. 1 / 2020 zał. 6, research
# G5-001 / G5-005, SOURCED): modular steel frame, module 2 m; roof length n x 2 m + "dwa występy boczne zadaszenia po
# min 0,5 m" -> 5 / 7 / 9 m for 2 / 3 / 4 modules (3 modules = the standard shelter); 2.6 m from the pavement to the
# roof; wall 1.07 m deep, roof 0.55 m beyond the back posts and 1.4 m from the back posts to the road-side edge; glass
# 0.6 x 0.99 m, lowest edge 0.15 m above the pavement; bench seat 0.4 m, 2 seat slats + 3 back slats; two lit
# timetable cases in the back wall of the module opposite the bench; gutter along the low edge with a downpipe; frame
# powder-coated RAL 3020 (traffic red); roof smoked multiwall polycarbonate. D-15 rack (zał. 07c, G5-004, typ B over
# the roof): panel 0.55 x 0.805 m. Read off the drawings, WORKING_VALUE: roof rise 0.25 m toward the road (2019 side
# view: 0.26 m over 1.7 m; 2020: 0.21 m over 1.95 m), post section 80 x 60 mm, frame bars 40 mm, timetable case
# 0.92 x 0.78 m with its lower edge at 1.1 m (2020 elevation "1,1 m"). The older black shelters (Commons, ul. Lipowa,
# G5-020) are the same frame in graphite - their share is WORKING_VALUE (furniture.SHELTER_BLACK_SHARE).
SHELTER_MODULE_M = 2.0
SHELTER_SIDE_OVERHANG_M = 0.5
SHELTER_H_M = 2.6
SHELTER_WALL_D_M = 1.07
SHELTER_BACK_OVERHANG_M = 0.55
SHELTER_ROOF_FROM_BACK_M = 1.4
SHELTER_PANE_W_M, SHELTER_PANE_H_M = 0.99, 0.6
SHELTER_PANE_BOTTOM_M = 0.15
SHELTER_SEAT_H_M = 0.4
SHELTER_ROOF_RISE_M = 0.25          # WORKING_VALUE
SHELTER_POST = (0.08, 0.06)         # WORKING_VALUE (profile zamknięte o przekroju prostokątnym)
SHELTER_BAR = 0.04                  # WORKING_VALUE
D15_RACK_W_M, D15_RACK_H_M = 0.55, 0.805
SHELTER_MODULES = {"bus_shelter_5m": 2, "bus_shelter": 3, "bus_shelter_9m": 4}
# shelter atlas (furniture_textures.shelter_atlas, 512 x 512, v up): uv of the flat swatches and the picture regions
SHELTER_UV = {"red": (0.125, 0.94), "black": (0.375, 0.94), "wood": (0.625, 0.94), "roof": (0.875, 0.94)}
SHELTER_UV_BAND = (0.0, 0.76, 1.0, 0.86)          # blue information board on the road-side roof edge
SHELTER_UV_TIMETABLE = (0.02, 0.27, 0.48, 0.73)   # timetable poster behind the case glass
SHELTER_UV_D15 = (0.53, 0.25, 0.87, 0.75)         # D-15 rack face (0.55 x 0.805 m)


def _flat_copy(dst, mat, uv, src):
    """Copy every primitive of `src` into `dst` as `mat` with one constant uv (a flat atlas swatch)."""
    for _, (Vs, Ts, _) in sorted(src.prims.items()):
        V = np.concatenate(Vs)
        dst.add(mat, V, np.concatenate(Ts), np.tile(np.asarray(uv, float), (len(V), 1)))


def _uv_quad(mm, mat, a, b, c, d, reg):
    """Quad a-b-c-d mapped to the atlas rectangle reg = (u0, v0, u1, v1): a -> (u0, v0), b -> (u1, v0), c -> (u1, v1),
    d -> (u0, v1). Seen from the front, local +x is on the viewer's left (props.plate), so a is the bottom corner on
    +x when the image must read left to right."""
    u0, v0, u1, v1 = reg
    mm.quad(mat, a, b, c, d, uv=((u0, v0), (u1, v0), (u1, v1), (u0, v1)))


def bus_shelter_bkm(modules=3, colour="red"):
    """BKM shelter (constants above). Local frame: +y = the road side (the open front and the high roof edge), origin
    on the pavement in the middle of the wall depth. Materials: shelter_paint (one atlas for the frame, roof sheet,
    bench, timetable posters, information board and D-15 rack) and shelter_glass_clear - two slots (the old generic
    shelter had four): every slot is a draw per prototype on Low."""
    paint = SHELTER_UV[colour]
    L = modules * SHELTER_MODULE_M
    RL = L + 2 * SHELTER_SIDE_OVERHANG_M
    yb, yf = -SHELTER_WALL_D_M / 2, SHELTER_WALL_D_M / 2              # back / front post lines
    y_back_edge = yb - SHELTER_BACK_OVERHANG_M
    y_front_edge = yb + SHELTER_ROOF_FROM_BACK_M
    z0 = SHELTER_H_M                                                   # roof underside at the low (back) edge

    def zr(y):                                                         # roof underside above the pavement at y
        return z0 + SHELTER_ROOF_RISE_M * (y - y_back_edge) / (y_front_edge - y_back_edge)

    m, l1, col = Mesh(), Mesh(), Mesh()
    fr, fr1 = Mesh(), Mesh()                                           # frame (flat paint), LOD0 / LOD1
    px, py = SHELTER_POST[0] / 2, SHELTER_POST[1] / 2
    xs = [-L / 2 + k * SHELTER_MODULE_M for k in range(modules + 1)]
    for x in xs:
        for y in (yb, yf):
            fr.box("p", [x, y, zr(y) / 2], px, py, zr(y) / 2)
            fr1.box("p", [x, y, zr(y) / 2], px, py, zr(y) / 2)
    b = SHELTER_BAR / 2
    z_rows = [SHELTER_PANE_BOTTOM_M + k * SHELTER_PANE_H_M for k in range(4)]   # 0.15 / 0.75 / 1.35 / 1.95
    for z in z_rows:                                                   # back wall rails and the side wall rails
        fr.box("p", [0, yb, z], L / 2, b, b)
        for x in (-L / 2, L / 2):
            fr.box("p", [x, 0, z], b, SHELTER_WALL_D_M / 2, b)
    fr1.box("p", [0, yb, z_rows[-1]], L / 2, b, b)
    for k in range(modules):                                           # one mullion per module: 2 panes of 0.99 m
        xm = -L / 2 + (k + 0.5) * SHELTER_MODULE_M
        fr.box("p", [xm, yb, (z_rows[0] + z_rows[-1]) / 2], b, b, (z_rows[-1] - z_rows[0]) / 2)
    # roof frame: low back edge, high road-side fascia, end rafters and one rafter per post pair, Y brackets at the
    # back posts carrying the 0.55 m overhang (2019 / 2020 side views)
    for mm in (fr, fr1):
        mm.box("p", [0, y_back_edge + 0.03, z0 + 0.03], RL / 2, 0.03, 0.04)
        mm.box("p", [0, y_front_edge - 0.03, zr(y_front_edge) + 0.04], RL / 2, 0.03, 0.06)
    for x in [-RL / 2 + 0.03] + xs + [RL / 2 - 0.03]:
        fr.tube("p", [x, y_back_edge, z0 + 0.04], [x, y_front_edge, zr(y_front_edge) + 0.04], 0.03, None, 4, cap=False)
    for x in xs:
        fr.tube("p", [x, yb, z0 - 0.42], [x, y_back_edge + 0.08, z0 + 0.02], 0.025, None, 4, cap=False)
        fr.tube("p", [x, yb, z0 - 0.42], [x, yb + 0.25, zr(yb + 0.25) + 0.02], 0.025, None, 4, cap=False)
    # gutter along the low edge and the downpipe to the pavement at the -x end
    fr.tube("p", [-RL / 2, y_back_edge - 0.04, z0 - 0.02], [RL / 2, y_back_edge - 0.04, z0 - 0.02], 0.045, None, 6)
    fr.tube("p", [-L / 2 - 0.12, y_back_edge - 0.04, z0 - 0.06], [-L / 2 - 0.12, yb - 0.1, 0.05], 0.035, None, 6)
    # D-15 rack over the roof (typ B) at the +x end, panel across the road direction, readable from both sides
    xr, yr = L / 2 - 0.2, y_front_edge - 0.45
    zr0 = zr(yr) + 0.15
    for mm in (fr, fr1):
        mm.box("p", [xr, yr - D15_RACK_W_M / 2 - 0.03, (zr0 + D15_RACK_H_M + zr(yr)) / 2], 0.03, 0.03,
               (zr0 + D15_RACK_H_M - zr(yr)) / 2)
    _flat_copy(m, "shelter_paint", paint, fr)
    _flat_copy(l1, "shelter_paint", paint, fr1)
    for mm in (m, l1):
        for sx in (1, -1):                                             # D-15 faces, back to back
            x = xr + sx * 0.012
            a = [x, yr + sx * D15_RACK_W_M / 2, zr0]
            bb = [x, yr - sx * D15_RACK_W_M / 2, zr0]
            _uv_quad(mm, "shelter_paint", a, bb, [bb[0], bb[1], zr0 + D15_RACK_H_M],
                     [a[0], a[1], zr0 + D15_RACK_H_M], SHELTER_UV_D15)
        # blue information board along the road-side roof edge (no logo, no text of a real operator); the older
        # graphite shelters have none (G5-020 Lipowa photo, review s17-0162)
        if colour == "black":
            continue
        yf_b = y_front_edge + 0.005
        zb0 = zr(y_front_edge) - 0.02
        _uv_quad(mm, "shelter_paint", [L / 2 + 0.3, yf_b, zb0], [-L / 2 - 0.3, yf_b, zb0],
                 [-L / 2 - 0.3, yf_b, zb0 + 0.24], [L / 2 + 0.3, yf_b, zb0 + 0.24], SHELTER_UV_BAND)
    # timetable cases: two in the back wall of the +x module (the viewer's left seen from the road), faces +y
    for mm in (m, l1):
        for k in range(2 if mm is m else 1):
            xc = L / 2 - SHELTER_MODULE_M * (0.27 + 0.48 * k)
            tmp = Mesh()
            tmp.box("p", [xc, yb + 0.045, 1.1 + 0.39], 0.46, 0.03, 0.39)
            _flat_copy(mm, "shelter_paint", paint, tmp)
            y = yb + 0.077
            _uv_quad(mm, "shelter_paint", [xc + 0.42, y, 1.14], [xc - 0.42, y, 1.14], [xc - 0.42, y, 1.84],
                     [xc + 0.42, y, 1.84], SHELTER_UV_TIMETABLE)
    # bench in the -x module: 2 seat slats 160 x 45 mm at 0.4 m, 3 back slats 80 x 30 mm, two brackets on the wall
    tw, t1 = Mesh(), Mesh()
    xb = -L / 2 + SHELTER_MODULE_M / 2
    for k in range(2):
        tw.box("p", [xb, yb + 0.12 + k * 0.175, SHELTER_SEAT_H_M - 0.0225], 0.92, 0.08, 0.0225)
    for k in range(3):
        tw.box("p", [xb, yb + 0.05, SHELTER_SEAT_H_M + 0.2 + k * 0.13], 0.92, 0.015, 0.04)
    t1.box("p", [xb, yb + 0.2, SHELTER_SEAT_H_M - 0.0225], 0.92, 0.17, 0.0225)
    _flat_copy(m, "shelter_paint", SHELTER_UV["wood"], tw)
    _flat_copy(l1, "shelter_paint", SHELTER_UV["wood"], t1)
    br = Mesh()
    for x in (xb - 0.75, xb + 0.75):
        br.box("p", [x, yb + 0.2, SHELTER_SEAT_H_M / 2], 0.02, 0.02, SHELTER_SEAT_H_M / 2)
        br.box("p", [x, yb + 0.18, SHELTER_SEAT_H_M - 0.06], 0.02, 0.16, 0.015)
    _flat_copy(m, "shelter_paint", paint, br)
    # glass: back wall and both side walls, one double-sided sheet each between the lowest and the highest rail;
    # UV0 v = 1 at the foot -> 0 at the top (road film of the clear-sheet shader, as the noise screens)
    zg0, zg1 = z_rows[0], z_rows[-1]
    for mm in (m, l1):
        sheets = [([L / 2, yb, zg0], [-L / 2, yb, zg0], [-L / 2, yb, zg1], [L / 2, yb, zg1])]
        for x in (-L / 2, L / 2):
            sheets.append(([x, yf, zg0], [x, yb, zg0], [x, yb, zg1], [x, yf, zg1]))
        for a, bq, c, d in sheets:
            uv = ((0, 1), (1, 1), (1, 0), (0, 0))
            mm.quad("shelter_glass_clear", a, bq, c, d, uv=uv)
            mm.quad("shelter_glass_clear", bq, a, d, c, uv=((1, 1), (0, 1), (0, 0), (1, 0)))
    # roof sheet (double sided: seen from under the shelter and from a truck cab above)
    for mm in (m, l1):
        a = [RL / 2, y_back_edge, z0 + 0.06]
        bq = [-RL / 2, y_back_edge, z0 + 0.06]
        c = [-RL / 2, y_front_edge, zr(y_front_edge) + 0.06]
        d = [RL / 2, y_front_edge, zr(y_front_edge) + 0.06]
        ru = (SHELTER_UV["roof"],) * 4                  # smoked polycarbonate swatch of the atlas (one slot less)
        mm.quad("shelter_paint", d, c, bq, a, uv=ru)
        mm.quad("shelter_paint", a, bq, c, d, uv=ru)
    # collision: the walled part up to the roof, the roof slab (a truck mirror reaches 2.6-2.9 m)
    col.box("collision_steel", [0, 0, z0 / 2], L / 2 + 0.05, SHELTER_WALL_D_M / 2 + 0.05, z0 / 2)
    col.box("collision_steel", [0, (y_back_edge + y_front_edge) / 2, (z0 + zr(y_front_edge)) / 2 + 0.05], RL / 2,
            (y_front_edge - y_back_edge) / 2, (zr(y_front_edge) - z0) / 2 + 0.1)
    return m, l1, col


def bus_shelter():
    """Default prototype "bus_shelter": the standard BKM shelter of 3 modules (7 m roof), red RAL 3020."""
    return bus_shelter_bkm(3, "red")


# ---------------------------------------------------------------- rural steel shelter (ADR 0162 d. props-fix-s24)
# Village / gmina stops along DK65 and DW671 (no BKM): a small steel shelter - 3.0 m of roof run, 1.25 m deep, a mono
# roof of trapezoidal sheet falling to the back, an OPAQUE back wall and one opaque end wall of sheet with vertical
# ribs, the other end open, a timber bench along the back wall, a timetable case on the back wall and the D-15 rack
# over the road-side corner. One material slot (shelter_paint: atlas swatches green / brown / galvanised / graphite).
# The glass-only BKM frame read as a red outline from the road (review s24 wave 11, P1 7: LOD1 beyond 60 m had posts
# and a 10 % clear sheet only). Dimensions WORKING_VALUE read off village shelters (Commons, owner frames of DK65).
RURAL_SHELTER_L_M = 3.0
RURAL_SHELTER_D_M = 1.25
RURAL_SHELTER_H_BACK_M = 2.25
RURAL_SHELTER_H_FRONT_M = 2.50
RURAL_SHELTER_OVER_BACK_M = 0.25
RURAL_SHELTER_OVER_FRONT_M = 0.30
RURAL_SHELTER_OVER_SIDE_M = 0.25
RURAL_SHELTER_POST_M = 0.09
RURAL_SHELTER_RIB_M = 0.20          # pitch of the sheet ribs
SHELTER_UV.update({"green": (0.125, 0.10), "brown": (0.375, 0.10), "galv": (0.625, 0.10), "sheet": (0.875, 0.10)})
RURAL_SHELTERS = {"bus_shelter_rural": "black", "bus_shelter_rural_green": "green", "bus_shelter_rural_brown": "brown",
                  "bus_shelter_rural_galv": "galv"}
RURAL_SHELTER_HALF_M = RURAL_SHELTER_L_M / 2 + RURAL_SHELTER_OVER_SIDE_M


def bus_shelter_rural(colour="black"):
    """Rural steel shelter (constants above). Local frame as bus_shelter_bkm: +y = the road side, +x = the open end,
    origin on the pavement in the middle of the wall depth. Returns (LOD0, LOD1, collision) meshes."""
    paint, sheet = SHELTER_UV[colour], SHELTER_UV["sheet"]
    L, D = RURAL_SHELTER_L_M, RURAL_SHELTER_D_M
    yb, yf = -D / 2, D / 2
    y_back = yb - RURAL_SHELTER_OVER_BACK_M
    y_front = yf + RURAL_SHELTER_OVER_FRONT_M
    xe = L / 2 + RURAL_SHELTER_OVER_SIDE_M
    hb, hf = RURAL_SHELTER_H_BACK_M, RURAL_SHELTER_H_FRONT_M

    def zr(y):                                         # roof underside above the pavement at y
        return hb + (hf - hb) * (y - y_back) / (y_front - y_back)

    px = RURAL_SHELTER_POST_M / 2
    m, l1, col = Mesh(), Mesh(), Mesh()
    fr, fr1, sh_, sh1 = Mesh(), Mesh(), Mesh(), Mesh()   # frame (colour swatch), sheet (sheet swatch), LOD0 / LOD1
    xs = (-L / 2, 0.0, L / 2)
    for x in xs:
        for y in (yb, yf):
            for mm in (fr, fr1):
                mm.box("p", [x, y, zr(y) / 2], px, px, zr(y) / 2)
    for mm in (fr, fr1):                                # roof frame: fascia boards on the four edges
        mm.box("p", [0, y_back + 0.03, hb + 0.05], xe, 0.03, 0.07)
        mm.box("p", [0, y_front - 0.03, zr(y_front) + 0.06], xe, 0.03, 0.09)
        for sx in (-1, 1):
            mm.box("p", [sx * (xe - 0.03), (y_back + y_front) / 2, (zr(y_back) + zr(y_front)) / 2 + 0.07], 0.03,
                   (y_front - y_back) / 2, 0.06)
    # back wall: sheet between the foot rail and the roof, rails top / bottom, ribs (LOD0)
    zb0, zb1 = 0.22, zr(yb) - 0.04
    for mm in (sh_, sh1):
        mm.quad("p", [L / 2, yb - px, zb0], [-L / 2, yb - px, zb0], [-L / 2, yb - px, zb1], [L / 2, yb - px, zb1])
        mm.quad("p", [-L / 2, yb + px, zb0], [L / 2, yb + px, zb0], [L / 2, yb + px, zb1], [-L / 2, yb + px, zb1])
    # end wall at -x
    for mm in (sh_, sh1):
        mm.quad("p", [-L / 2 - px, yf, zb0], [-L / 2 - px, yb, zb0], [-L / 2 - px, yb, zr(yb) - 0.04],
                [-L / 2 - px, yf, zr(yf) - 0.04])
        mm.quad("p", [-L / 2 + px, yb, zb0], [-L / 2 + px, yf, zb0], [-L / 2 + px, yf, zr(yf) - 0.04],
                [-L / 2 + px, yb, zr(yb) - 0.04])
    for mm in (fr, fr1):
        mm.box("p", [0, yb, zb0 - 0.03], L / 2, 0.035, 0.035)      # foot rail
        mm.box("p", [0, yb, zb1 + 0.02], L / 2, 0.035, 0.035)      # head rail under the roof
    n_rib = int(round(L / RURAL_SHELTER_RIB_M))
    for k in range(1, n_rib):                                       # trapezoidal ribs on the outside of the back wall
        x = -L / 2 + k * L / n_rib
        fr.box("p", [x, yb - px - 0.012, (zb0 + zb1) / 2], 0.022, 0.012, (zb1 - zb0) / 2)
    n_ribe = int(round(D / RURAL_SHELTER_RIB_M))
    for k in range(1, n_ribe):                                      # and on the -x end wall
        y = yb + k * D / n_ribe
        fr.box("p", [-L / 2 - px - 0.012, y, (zb0 + zr(y) - 0.04) / 2], 0.012, 0.022, (zr(y) - 0.04 - zb0) / 2)
    # roof: trapezoidal sheet, double sided, ribs along the fall (LOD0)
    for mm in (sh_, sh1):
        a = [xe, y_back, hb + 0.08]
        b = [-xe, y_back, hb + 0.08]
        c = [-xe, y_front, zr(y_front) + 0.10]
        d = [xe, y_front, zr(y_front) + 0.10]
        mm.quad("p", d, c, b, a)
        mm.quad("p", a, b, c, d)
    n_rr = int(round(2 * xe / 0.25))
    for k in range(n_rr + 1):
        x = -xe + 0.05 + k * (2 * xe - 0.10) / n_rr
        fr.tube("p", [x, y_back, hb + 0.10], [x, y_front, zr(y_front) + 0.12], 0.012, None, 4, cap=False)
    # D-15 rack over the road-side corner at +x (as props.bus_shelter_bkm, typ B) and a timetable case on the back wall
    xr, yr = L / 2 - 0.15, y_front - 0.30
    zr0 = zr(yr) + 0.15
    for mm in (fr, fr1):
        mm.box("p", [xr, yr - D15_RACK_W_M / 2 - 0.03, (zr0 + D15_RACK_H_M + zr(yr)) / 2], 0.03, 0.03,
               (zr0 + D15_RACK_H_M - zr(yr)) / 2)
    tmp = Mesh()
    tmp.box("p", [L / 2 - 0.55, yb + px + 0.02, 1.45], 0.32, 0.02, 0.45)
    # bench along the back wall (timber slats on two steel legs), as the BKM shelter's bench
    tw = Mesh()
    for k in range(2):
        tw.box("p", [-0.1, yb + px + 0.14 + k * 0.17, SHELTER_SEAT_H_M - 0.0225], 1.05, 0.08, 0.0225)
    for k in range(2):
        tw.box("p", [-0.1, yb + px + 0.05, SHELTER_SEAT_H_M + 0.24 + k * 0.16], 1.05, 0.015, 0.05)
    legs = Mesh()
    for x in (-1.0, 0.8):
        legs.box("p", [x, yb + px + 0.2, SHELTER_SEAT_H_M / 2 - 0.02], 0.025, 0.14, SHELTER_SEAT_H_M / 2 - 0.02)
    for mm, fm, sm in ((m, fr, sh_), (l1, fr1, sh1)):
        _flat_copy(mm, "shelter_paint", paint, fm)
        _flat_copy(mm, "shelter_paint", sheet if colour == "black" else paint, sm)
        _flat_copy(mm, "shelter_paint", SHELTER_UV["wood"], tw)
        _flat_copy(mm, "shelter_paint", SHELTER_UV["galv"], legs)
        _flat_copy(mm, "shelter_paint", paint, tmp)
        for sx in (1, -1):                              # D-15 faces, back to back
            x = xr + sx * 0.012
            a = [x, yr + sx * D15_RACK_W_M / 2, zr0]
            bb = [x, yr - sx * D15_RACK_W_M / 2, zr0]
            _uv_quad(mm, "shelter_paint", a, bb, [bb[0], bb[1], zr0 + D15_RACK_H_M],
                     [a[0], a[1], zr0 + D15_RACK_H_M], SHELTER_UV_D15)
        y = yb + px + 0.042
        xc = L / 2 - 0.55
        _uv_quad(mm, "shelter_paint", [xc + 0.28, y, 1.15], [xc - 0.28, y, 1.15], [xc - 0.28, y, 1.75],
                 [xc + 0.28, y, 1.75], SHELTER_UV_TIMETABLE)
    # collision: the walled part and the roof slab
    col.box("collision_steel", [0, 0, hb / 2], L / 2 + 0.05, D / 2 + 0.05, hb / 2)
    col.box("collision_steel", [0, (y_back + y_front) / 2, (hb + zr(y_front)) / 2 + 0.05], xe,
            (y_front - y_back) / 2, (zr(y_front) - hb) / 2 + 0.1)
    return m, l1, col


# ---------------------------------------------------------------- road barriers of the ZDM standard (ADR 0162, G5)
# ZDM Białystok, standard 2018 (research G5-010, SOURCED): panel U-12a "olsztyński": two posts of Ø60.3 mm galvanised
# tube 2.0 m apart, 1.10 m above the ground (1.50 m long), a loop of Ø48.3 mm tube between them, 0.64 m high (G5
# manifest), painted yellow RAL 1012. Segment fence U-12: 2.50 x 0.83 m (5 flat horizontal wires 15 x 6 mm, verticals
# every 5 cm), yellow RAL 1012, posts 60 x 40 mm red RAL 3020 (post height WORKING_VALUE). Pylon U-5a: polyethylene,
# yellow RAL 1012 with retroreflective foil, 0.90 m high, Ø0.20 m, base 0.30 m. Placed only where data shows them:
# the region's OSM / BDOT10k carry none (no barrier=guard_rail / handrail / bollard=U-5a), so ADR 0162 builds the
# prototypes and places none; a placement needs a photo-read authored run first (backlog in the ADR).
U12A_POST_D = 0.0603
U12A_RAIL_D = 0.0483
U12A_BAY_M = 2.0
U12A_H_M = 1.10
U12A_LOOP_H_M = 0.64
U12_PANEL = (2.50, 0.83)
U5A_H_M, U5A_D_M, U5A_BASE_M = 0.90, 0.20, 0.30


def railing_u12a():
    """One 2.0 m bay of U-12a, post at local x = -1.0 (a run adds the closing post as `railing_u12a_post`); the bay
    runs along local x, origin at the ground under the bay centre."""
    m, l1, col = Mesh(), Mesh(), Mesh()
    for mm, seg, bends in ((m, 8, 5), (l1, 4, 2)):
        mm.tube("paint_ral1012", [-U12A_BAY_M / 2, 0, -0.05], [-U12A_BAY_M / 2, 0, U12A_H_M], U12A_POST_D / 2, None, seg)
        r = U12A_LOOP_H_M / 2
        ztop = U12A_H_M - 0.03
        zc = ztop - r
        xa, xb = -U12A_BAY_M / 2 + U12A_POST_D / 2 + r, U12A_BAY_M / 2 - U12A_POST_D / 2 - r
        loop = []
        for k in range(bends + 1):                                    # right end: half circle, top -> bottom
            a = math.pi / 2 - math.pi * k / bends
            loop.append([xb + r * math.cos(a), 0, zc + r * math.sin(a)])
        for k in range(bends + 1):                                    # left end: bottom -> top
            a = -math.pi / 2 - math.pi * k / bends
            loop.append([xa + r * math.cos(a), 0, zc + r * math.sin(a)])
        loop.append(loop[0])
        for p0, p1 in zip(loop[:-1], loop[1:]):
            mm.tube("paint_ral1012", p0, p1, U12A_RAIL_D / 2, None, max(4, seg - 2), cap=False)
    col.box("collision_steel", [0, 0, U12A_H_M / 2], U12A_BAY_M / 2, 0.04, U12A_H_M / 2)
    return m, l1, col


def railing_u12a_post():
    m, l1 = Mesh(), Mesh()
    m.tube("paint_ral1012", [0, 0, -0.05], [0, 0, U12A_H_M], U12A_POST_D / 2, None, 8)
    l1.tube("paint_ral1012", [0, 0, -0.05], [0, 0, U12A_H_M], U12A_POST_D / 2, None, 4)
    return m, l1, None


def fence_u12():
    """One U-12 segment (2.50 x 0.83 m) between two red posts; origin at the ground under the segment centre."""
    m, l1, col = Mesh(), Mesh(), Mesh()
    w, h = U12_PANEL
    z0 = 0.12                                                         # WORKING_VALUE: clearance under the segment
    for mm, verticals in ((m, True), (l1, False)):
        for x in (-w / 2, w / 2):
            mm.box("paint_ral3020", [x, 0, (z0 + h + 0.05) / 2 - 0.02], 0.02, 0.03, (z0 + h + 0.05) / 2)
        for k in range(5):
            mm.box("paint_ral1012", [0, 0, z0 + k * h / 4], w / 2 - 0.02, 0.003, 0.0075)
        if verticals:
            for x in np.arange(-w / 2 + 0.05, w / 2 - 0.01, 0.05):
                mm.box("paint_ral1012", [x, 0, z0 + h / 2], 0.0025, 0.0025, h / 2)
        else:
            mm.quad("paint_ral1012", [w / 2, 0, z0], [-w / 2, 0, z0], [-w / 2, 0, z0 + h], [w / 2, 0, z0 + h])
            mm.quad("paint_ral1012", [-w / 2, 0, z0], [w / 2, 0, z0], [w / 2, 0, z0 + h], [-w / 2, 0, z0 + h])
    col.box("collision_steel", [0, 0, (z0 + h) / 2], w / 2, 0.04, (z0 + h) / 2)
    return m, l1, col


def pylon_u5a():
    m, l1, col = Mesh(), Mesh(), Mesh()
    for mm, seg in ((m, 12), (l1, 6)):
        mm.tube("paint_ral1012", [0, 0, 0], [0, 0, 0.06], U5A_BASE_M / 2, U5A_BASE_M / 2, seg)
        mm.tube("paint_ral1012", [0, 0, 0.06], [0, 0, U5A_H_M - 0.15], U5A_D_M / 2, U5A_D_M / 2 * 0.85, seg, cap=False)
        mm.tube("paint_white_reflective", [0, 0, U5A_H_M - 0.15], [0, 0, U5A_H_M - 0.04], U5A_D_M / 2 * 0.85,
                U5A_D_M / 2 * 0.8, seg, cap=False)
        mm.tube("paint_ral1012", [0, 0, U5A_H_M - 0.04], [0, 0, U5A_H_M], U5A_D_M / 2 * 0.8, U5A_D_M / 2 * 0.6, seg)
    col.tube("collision_steel", [0, 0, 0], [0, 0, U5A_H_M], U5A_D_M / 2, None, 6)
    return m, l1, col


def lift_gate():
    m, col = Mesh(), Mesh()
    m.box("steel_painted", [0, 0, 0.5], 0.17, 0.17, 0.5)
    m.box("gate_boom", [2.6, 0, 0.95], 2.5, 0.035, 0.05)
    m.box("steel_galv", [5.2, 0, 0.45], 0.04, 0.04, 0.45)
    col.box("collision_steel", [0, 0, 0.5], 0.17, 0.17, 0.5)
    return m, m, col


def sliding_gate(w=8.0):
    m, col = Mesh(), Mesh()
    m.box("fence_green", [0, 0, 1.0], w / 2, 0.03, 0.04)
    m.box("fence_green", [0, 0, 0.1], w / 2, 0.03, 0.04)
    for x in np.arange(-w / 2, w / 2 + 0.01, 0.12):
        m.box("fence_green", [x, 0, 1.0], 0.012, 0.012, 0.95)
    for x in (-w / 2 - 0.2, w / 2 + 0.2):
        m.box("fence_green", [x, 0, 1.05], 0.06, 0.06, 1.05)
    col.box("collision_steel", [0, 0, 1.0], w / 2, 0.05, 1.0)
    return m, m, col


def bollard():
    m, col = Mesh(), Mesh()
    m.pole_height = 0.9
    m.tube("steel_painted", [0, 0, -0.1], [0, 0, 0.9], 0.06, None, 10)
    m.tube("paint_white_reflective", [0, 0, 0.75], [0, 0, 0.82], 0.062, None, 10, cap=False)
    col.tube("collision_steel", [0, 0, 0], [0, 0, 0.9], 0.07, None, 6)
    return m, m, col


def hoop_bollard():
    """OSM barrier=cycle_barrier / bollard=hoop only; no invented placements. Dimensions WORKING_VALUE."""
    m, l1, col = Mesh(1.0), Mesh(1.0), Mesh()
    for mm, seg, bends in ((m, 8, 6), (l1, 4, 3), (col, 4, 3)):
        mat = "collision_steel" if mm is col else "steel_painted"
        for x in (-0.45, 0.45):
            mm.tube(mat, [x, 0, -0.3], [x, 0, 0.8], 0.03, seg=seg, cap=False)
        pts = [[0.45 * math.cos(k * math.pi / bends), 0, 0.8 + 0.2 * math.sin(k * math.pi / bends)]
               for k in range(bends + 1)]
        for a, b in zip(pts[:-1], pts[1:]):
            mm.tube(mat, a, b, 0.03, seg=seg, cap=False)
    return m, l1, col


def power_pole():
    """Spun-concrete distribution pole. ADR 0162: ONE height for the mesh, the wire attachment (furniture.power_lines)
    and the deck-clearance check (standards.GROUND_PROP_H["power_pole"], was 10 m against this 12 m mesh). No source
    gives the pole series of the region (research G5: UNVERIFIED); 12.0 m above the ground stays WORKING_VALUE."""
    H = S.GROUND_PROP_H["power_pole"]
    m, l1, col = Mesh(), Mesh(), Mesh()
    for mm, seg in ((m, 8), (l1, 4)):
        # E 12/6 and E 12/12 catalogue profile (M50), used as a proxy for the local series.
        mm.tube("concrete_pole", [0, 0, -0.5], [0, 0, H], 0.398 / 2, 0.218 / 2, seg)
        mm.box("steel_galv", [0, 0, H - 0.5], 0.9, 0.05, 0.05)
        for x in (-0.8, 0, 0.8):
            mm.tube("insulator", [x, 0, H - 0.45], [x, 0, H - 0.15], 0.04, 0.04, 6)
    col.tube("collision_steel", [0, 0, 0], [0, 0, H], 0.2, None, 6)
    return m, l1, col


# 110 kV double-circuit lattice tower (ADR 0127). Shape read off Mapillary 3678296072299092 (grobin 2019, the tower
# at region-local E,N = -369,-69 beside Andersa): slender square shaft, three cross-arm levels of about equal
# length, a short peak with the earth wire. BDOT10k OT_BUWT_P carries no height: total 32 m, arm levels and lengths
# are WORKING_VALUE (typical 110 kV double-circuit series; arm spacing ~4 m, lowest arm ~20 m).
PYLON_ARM_Z = (20.0, 24.0, 28.0)     # cross-arm levels (m above ground) for h = 32
PYLON_ARM_L = 4.3                    # arm tip from the axis (m): 8.6 m tip to tip on the GUGiK hi-res orthophoto of
#                                      the tower at Andersa (ADR 0139, artifacts/g3b-r2/crops/ortho-pylon-hr.jpg); was 3.3
PYLON_INSULATOR_M = 1.3              # suspension string: conductor hangs this far under the arm tip
PYLON_PANELS = (0.0, 4.5, 8.5, 12.0, 15.0, 17.5, 20.0, 22.0, 24.0, 26.0, 28.0, 30.0)
PYLON_PANELS_LOD1 = (0.0, 6.5, 12.0, 16.5, 20.0, 22.0, 24.0, 26.0, 28.0, 30.0)


def pylon_half_width(z, h=32.0):
    """Half width of the square shaft at height z: 2.3 m at the foot, 0.75 m under the lowest arm, 0.45 m at the
    top arm, closing to the peak."""
    k = h / 32.0
    return float(np.interp(z, [0.0, 19.0 * k, 29.0 * k, h], [2.3, 0.75, 0.45, 0.08]))


def pylon(h=32.0):
    """LOD0: legs + horizontal and X lacing per panel, trussed arms, insulator strings. LOD1 (from 80 m x lodBias,
    i.e. 40 m on Low): the same silhouette with 3-sided members about 1.6 x thicker and no horizontals, so the
    shaft still reads as a dark lattice at 150-400 m instead of dissolving into single pixels (review s11-0125 P1)."""
    m, l1, col = Mesh(), Mesh(), Mesh()
    k = h / 32.0
    mat = "pylon_steel"
    faces = (((-1, -1), (1, -1)), ((1, -1), (1, 1)), ((1, 1), (-1, 1)), ((-1, 1), (-1, -1)))
    for lod, mm in enumerate((m, l1)):
        r_leg, r_lace, seg = ((0.085, 0.035, 4), (0.13, 0.06, 3))[lod]
        zs = [z * k for z in (PYLON_PANELS, PYLON_PANELS_LOD1)[lod]] + [h]
        for z0, z1 in zip(zs[:-1], zs[1:]):
            w0, w1 = pylon_half_width(z0, h), pylon_half_width(z1, h)
            for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1)):
                mm.tube(mat, [sx * w0, sy * w0, z0], [sx * w1, sy * w1, z1], r_leg, None, seg, cap=False)
            if z1 >= h - 1e-6:
                continue                                       # peak: legs only
            for (ax, ay), (bx_, by) in faces:
                mm.tube(mat, [ax * w0, ay * w0, z0], [bx_ * w1, by * w1, z1], r_lace, None, 3, cap=False)
                mm.tube(mat, [bx_ * w0, by * w0, z0], [ax * w1, ay * w1, z1], r_lace, None, 3, cap=False)
                if lod == 0:
                    mm.tube(mat, [ax * w1, ay * w1, z1], [bx_ * w1, by * w1, z1], r_lace, None, 3, cap=False)
        for za in PYLON_ARM_Z:
            za *= k
            w = pylon_half_width(za, h)
            wu = pylon_half_width(za + 1.3 * k, h)
            for sx in (-1, 1):
                tip = [sx * PYLON_ARM_L, 0.0, za]
                for sy in (-1, 1):                              # two bottom chords + two ties from 1.3 m above
                    mm.tube(mat, [sx * w, sy * w, za], tip, r_leg * 0.8, None, seg, cap=False)
                    mm.tube(mat, [sx * wu, sy * wu, za + 1.3 * k], tip, r_lace * 1.3, None, 3, cap=False)
                if lod == 0:
                    mm.tube("insulator", tip, [tip[0], 0.0, za - PYLON_INSULATOR_M], 0.07, None, 6)
                else:
                    mm.tube("insulator", tip, [tip[0], 0.0, za - PYLON_INSULATOR_M], 0.08, None, 3, cap=False)
    b = pylon_half_width(0.0, h)
    col.box("collision_steel", [0, 0, h / 2], b, b, h / 2)
    return m, l1, col


def bench():
    """Polish municipal park bench (ADR 0337, critic build #5 pkt 10): open 4-leg dark steel frame with backrest
    uprights, seat support rails, armrests, under-seat tie-rail and wooden slats (3 seat + 2 reclined back).
    Legs extend 10 cm below origin (within the 15 cm ADR 0102 contact-audit window) so slopes never leave a floating
    foot. Same 2 materials (`bench_wood`, `steel_painted`); lighter LOD1 keeps all 4 grounded legs. WORKING_VALUE."""
    m, l1 = Mesh(), Mesh()
    # LOD0 wooden slats: 3 seat planks + 2 backrest planks (ergonomically stepped back)
    for y in (-0.14, 0.01, 0.16):
        m.box("bench_wood", [0.0, y, 0.438], 0.91, 0.0525, 0.018)
    m.box("bench_wood", [0.0, -0.23, 0.642], 0.91, 0.018, 0.0525)
    m.box("bench_wood", [0.0, -0.25, 0.798], 0.91, 0.018, 0.0525)
    # LOD0 open steel leg frames (left & right): front leg, rear leg/upright, seat rail, armrest + tie beam
    for x in (-0.72, 0.72):
        m.box("steel_painted", [x, 0.17, 0.25], 0.0275, 0.0275, 0.35)          # front leg + armrest post: z -0.10..0.60
        m.box("steel_painted", [x, -0.22, 0.385], 0.0275, 0.0275, 0.485)      # rear leg + backrest upright: z -0.10..0.87
        m.box("steel_painted", [x, -0.025, 0.398], 0.0225, 0.215, 0.0225)     # seat support cross-rail: y -0.24..+0.19
        m.box("steel_painted", [x, -0.025, 0.591], 0.0275, 0.215, 0.016)      # armrest bar: y -0.24..+0.19
    m.box("steel_painted", [0.0, -0.02, 0.385], 0.72, 0.022, 0.025)           # longitudinal under-seat tie-rail
    # LOD1: 1 seat slab + 1 backrest slab + 4 grounded legs (no floating backrest, 72 tris)
    l1.box("bench_wood", [0.0, 0.01, 0.438], 0.91, 0.20, 0.022)
    l1.box("bench_wood", [0.0, -0.24, 0.72], 0.91, 0.022, 0.13)
    for x in (-0.72, 0.72):
        l1.box("steel_painted", [x, 0.17, 0.175], 0.028, 0.028, 0.275)        # front leg: z -0.10..0.45
        l1.box("steel_painted", [x, -0.22, 0.38], 0.028, 0.028, 0.48)         # rear leg + upright: z -0.10..0.86
    return m, l1, None


def waste_bin():
    """Grounded Polish street waste bin (ADR 0337): dark base plinth buried 10 cm, tapered bin body, side straps and
    rain hood. Reuses existing 2 material slots (`steel_painted`, `steel_galv`). Dimensions WORKING_VALUE."""
    m, l1 = Mesh(), Mesh()
    # LOD0
    m.tube("steel_painted", [0, 0, -0.10], [0, 0, 0.12], 0.21, 0.19, 10)      # buried pedestal plinth
    m.tube("steel_painted", [0, 0, 0.12], [0, 0, 0.72], 0.18, 0.21, 10)       # main bin drum
    m.tube("steel_galv", [0, 0, 0.71], [0, 0, 0.745], 0.22, 0.22, 10)         # metal rim collar
    for sx in (-1, 1):
        m.box("steel_galv", [sx * 0.20, 0.0, 0.81], 0.015, 0.022, 0.09)       # hood support struts
    m.tube("steel_painted", [0, 0, 0.88], [0, 0, 0.94], 0.22, 0.16, 10)       # rain hood cap
    # LOD1
    l1.tube("steel_painted", [0, 0, -0.10], [0, 0, 0.74], 0.20, 0.21, 6)
    l1.tube("steel_galv", [0, 0, 0.72], [0, 0, 0.92], 0.22, 0.17, 6)
    return m, l1, None


def street_cabinet(proto="street_cabinet", width=0.90, depth=0.40):
    """P9 cabinet envelopes. Untyped OSM cabinets keep the generic envelope."""
    m, l1, col = Mesh(), Mesh(), Mesh()
    h = S.GROUND_PROP_H[proto]
    for mm, mat in ((l1, "cabinet_grey"), (col, "collision_steel")):
        mm.box(mat, [0, 0, h / 2], width / 2, depth / 2, h / 2)
    if proto == "street_cabinet":
        return l1, l1, col
    door_depth, gap = 0.012, 0.015  # WORKING_VALUE: inset door and edge reveal
    m.box("cabinet_grey", [0, -door_depth / 2, h / 2], width / 2, (depth - door_depth) / 2, h / 2)
    m.box("cabinet_grey", [0, (depth - door_depth) / 2, h / 2],
          width / 2 - gap, door_depth / 2, h / 2 - gap)
    return m, l1, col


def fire_hydrant():
    """P9 above-ground DN80 proxy, 0.65 m high with an Ø101.6 mm column."""
    m, l1, col = Mesh(), Mesh(), Mesh()
    h = S.GROUND_PROP_H["fire_hydrant"]
    for mm, seg in ((m, 12), (l1, 6)):
        # Fittings and paint appearance are WORKING_VALUE. Reuse the existing red street paint.
        mm.tube("paint_ral3020", [0, 0, -0.08], [0, 0, h - 0.08], 0.1016 / 2, seg=seg, cap=False)
        mm.tube("paint_ral3020", [0, 0, h - 0.08], [0, 0, h - 0.025], 0.077, 0.065, seg)
        mm.tube("paint_ral3020", [0, 0, h - 0.025], [0, 0, h], 0.027, seg=6)
        mm.tube("paint_ral3020", [0, 0, h - 0.19], [0, 0.12, h - 0.19], 0.043, seg=seg)
    col.box("collision_steel", [0, 0.02, h / 2], 0.077, 0.10, h / 2)
    return m, l1, col


def bike_rack():
    """Białystok ZMK/M50 inverted U, 0.80 × 0.80 m outside, Ø48.3 mm stainless tube."""
    m, l1, col = Mesh(), Mesh(), Mesh()
    r = 0.0483 / 2
    w, h = 0.80 / 2 - r, S.GROUND_PROP_H["bike_rack"] - r
    bend = 0.10  # WORKING_VALUE: centre-line bend radius
    for mm, mat, seg, steps in ((m, "steel_galv", 8, 4), (l1, "steel_galv", 4, 2),
                                (col, "collision_steel", 4, 2)):
        points = [(w, 0, -0.1)]
        for x, start in ((w - bend, 0.0), (-w + bend, math.pi / 2)):
            points.extend((x + bend * math.cos(a), 0, h - bend + bend * math.sin(a))
                          for a in np.linspace(start, start + math.pi / 2, steps + 1))
            if x > 0:
                points.append((0, 0, h))
        points.append((-w, 0, -0.1))
        _sweep(mm, mat, points, r, seg=seg)
    return m, l1, col


def build_all(sign_codes, boards):
    """{proto: (lod0 Mesh, lod1 Mesh, collision Mesh|None)} for every prototype used."""
    P = {}
    for cls, d in S.LAMP.items():
        P[f"lamp_{int(d['h'])}m"] = lamp(d["h"], d["bracket"])
    # B-022, EC island: ~210 mm shaft at the paving (ADR 0172), without a projecting concrete cap.
    P["lamp_flush_10m"] = lamp(S.LAMP["G"]["h"], S.LAMP["G"]["bracket"], footing=False, base_radius=0.105)
    for kind, hh in LAMP_OLD:
        P[f"lamp_old_{kind}_{hh}m"] = lamp_old(float(hh), kind)
        P[f"lamp_old_{kind}_led_{hh}m"] = lamp_old(float(hh), kind, led=True)     # ADR 0216: LED retrofit of the family
    P["lamp_arc_9m"] = lamp_arc(9.0)
    P["lamp_arc_9m_double"] = lamp_arc(9.0, double=True)
    P["lamp_heritage_4m"] = lamp_heritage()
    # ADR 0133 / 0146: DK8 median row (authored lamp_rows.json). Luminaires LAMP_Y_H_M above the road; in the gap
    # between the decks the mast stands on the ground under the viaduct (LAMP_MAST_SINK_M of shaft below deck level).
    P["lamp_double_10m"] = lamp_y(LAMP_Y_H_M)
    P["lamp_double_mast_10m"] = lamp_y(LAMP_Y_H_M, sink=LAMP_MAST_SINK_M)
    P["sign_post"] = sign_post()
    for c in sorted(sign_codes):
        P[f"plate_{c}"] = plate(c)
    for c, (w, h) in sorted(boards.items()):
        P[f"board_{c}"] = board(c, w, h)
    for lit in ("red", "yellow", "green", "off"):    # off: emergency signals at rest (ADR 0074)
        for var in SIGNAL_VARIANTS:                   # ADR 0193: overhead S-1, side S-1, 2- / 1-chamber, pedestrian, cyclist
            P[f"{var}_{lit}"] = signal_head(lit, var)
    P["signal_pole"] = signal_pole()
    for name, arm in S.SIGNAL_MAST_ARMS.items():     # ADR 0172: signal_mast (6.0 m, rule) / signal_mast_9m (8.8 m)
        P[name] = signal_pole(S.SIGNAL_MAST_H, arm)
    for name, n in SHELTER_MODULES.items():          # ADR 0162: BKM 5 / 7 / 9 m red, older 7 m graphite
        P[name] = bus_shelter_bkm(n, "red")
    P["bus_shelter_black"] = bus_shelter_bkm(3, "black")
    for name, colour in RURAL_SHELTERS.items():      # ADR 0162 d. props-fix-s24: rural steel shelters, opt-in per region (furniture.shelter_variant)
        P[name] = bus_shelter_rural(colour)
    P["railing_u12a"] = railing_u12a()
    P["railing_u12a_post"] = railing_u12a_post()
    P["fence_u12"] = fence_u12()
    P["pylon_u5a"] = pylon_u5a()
    P["lift_gate"] = lift_gate()
    P["sliding_gate"] = sliding_gate()
    P["bollard"] = bollard()
    P["bollard_hoop"] = hoop_bollard()
    P["power_pole"] = power_pole()
    P["pylon"] = pylon()
    P["bench"] = bench()
    P["waste_bin"] = waste_bin()
    P["street_cabinet"] = street_cabinet()
    P["street_cabinet_gas"] = street_cabinet("street_cabinet_gas", 0.60, 0.25)
    P["street_cabinet_telecom"] = street_cabinet("street_cabinet_telecom", 0.865, 0.66)
    P["fire_hydrant"] = fire_hydrant()
    P["bike_rack"] = bike_rack()
    from . import life_props as LP
    P.update(LP.build_all())
    P.update(LP.build_registered())
    from . import chain_bollards as CB          # ADR 0183: red-white posts with chains
    P.update(CB.prototypes())
    from . import gate3_landmarks as G3          # ADR 0125: sign assemblies registered by gate3_landmarks.build
    P.update(G3.prototypes())
    from . import masonry_gate as MG            # ADR 0189: brick gate kits registered by masonry_gate.build
    P.update(MG.prototypes())
    from . import rail_props as RP              # ADR 0217: level-crossing devices, only in regions with the rail stage
    P.update(RP.prototypes())
    from . import guide_posts as GP             # ADR 0324: U-1a guide posts of rural numbered roads
    P.update(GP.prototypes())
    from . import field_bales as FB             # ADR 0346: round straw / silage bales on rural fields
    P.update(FB.prototypes())
    return P
