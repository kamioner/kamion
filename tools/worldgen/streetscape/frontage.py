"""ADR 0126 - authored frontage of trade pavilions (pawilony handlowo-usługowe) along the route.

The generic generator gives every "obiekt handlowo-usługowy" under 1500 m2 the office facade (punched windows in
light render) and every "magazyn" the sheet-clad hall. The showrooms along the G3-B stretch are what a driver knows
the place by: a brown box with a dark band of glazing under an overhanging roof, a dark-fascia car showroom with a
glazed front, flag masts, an advertising totem and a lattice mast with an oval board. A building override
(`set.frontage` in overrides.yaml, an authored_override that survives every re-import) describes that per building:

    frontage:
      wall: <material>                       # wall colour (existing material of streetscape.materials.M)
      walls: {SW: <material>}                # other colour per facing (rear / side walls), optional
      plinth_m: 0.3
      fascia: {material, height_m, overhang_m, facings}     # band under the roof edge; overhang_m > 0 = roof slab
      glass: showroom_glass                  # pane material (default; ADR 0129: sky gradient instead of black)
      glass_lod1: hall_flashing              # optional pane material of LOD1 only (ADR 0167: a chunk whose LOD1 has
                                             # no glass draws the panes with the frame material instead of one more
                                             # primitive on the Low tier); mullions of such a run are not drawn
      frame: {material: window_frame, material_lod1: plaster_grey, width_m: 0.12}
                                             # optional light window frame (ADR 0171): a ring around every glazed run
                                             # and its mullions, flush with the wall on both LODs (LOD1: front faces
                                             # only, in material_lod1 - a material the LOD1 of the chunk draws already)
      recess_m: 0.24                         # optional: deeper reveals with joinery set back from the wall
      canopy: {facing: SW, span: [0.55, 0.98], z_m: 2.8, depth_m: 1.6, thickness_m: 0.28,
               min_len_m: 7.0, material: paint_ral3020}    # cantilever above an entrance, on both LODs
      glazing:                               # glazed runs (shopfronts, ribbon bands); z above the floor level
        - {facing: NE, span: [0, 1], z: [0.3, 3.6], pitch_m: 2.4, min_len_m: 6, margin_m: 0.6, transom_m: 2.4}
        - {facing: NW, z: [4.9, 6.3], window_m: [1.5, 1.5]}    # window_m [width, gap] (ADR 0171): the run is split
                                             # into separate punched windows of that width, centred on the run
                                             # guard_rail: true adds a French balcony rail to each opening on LOD0
                                             # frame_lod1: false leaves only the reveal and pane on LOD1
      accents:                               # wall fields in another colour
        - {facing: NE, span: [0, 0.3], material: <material>, z: [0, 99]}
      props:                                 # advertising structures in front of a wall (no lettering, no brands)
        - {kind: flag_row | totem | sign_mast | car_row, facing: NE, u: 0.5, out_m: 8, ...}
      sign: {code: serwis, facing: NE, u: 0.5, z_m: 4.9}    # functional fascia board (life_props facade_sign_<code>)

facing: N / NE / E / SE / S / SW / W / NW = the compass direction the wall looks to (+-30 deg); span: fractions of the
wall edge from left to right as seen from outside. Every piece is drawn on both building layers (LOD0 `buildings`,
LOD1 `buildings_low`) from the same numbers, so Low and High show the same frontage; only materials that already
exist are used (no new material = no new shader variant; a material new to a chunk is one draw per layer).

ADR 0129 (round 2, review REVIEW-2026-11-12-s12-0126): two material-parameter entries of the existing world shader
(`showroom_glass`: the large panes mirror the sky as a gradient instead of reading black; `frontage_galv`: matt
galvanised grey for masts - the metallic `downpipe` clipped to white under the overcast sky), a two-tone oval board
with a rim and thickness (still no lettering), bowed feather banners on a top arm, and `car_row`: display vehicles
on the lot of a car dealer (existing life_cars prototypes, placed as instances by `place_cars`).
"""
import math

import numpy as np

from . import facade_atlas as FA
from . import facade_kit as FK

BEARING = {"N": 0.0, "NE": 45.0, "E": 90.0, "SE": 135.0, "S": 180.0, "SW": 225.0, "W": 270.0, "NW": 315.0}
FACING_TOL_DEG = 30.0
GLASS_DEPTH = 0.10
FRAME = "hall_flashing"            # dark aluminium profiles; drawn by every building chunk already
MAST = "frontage_galv"             # matt galvanised grey (ADR 0129; `downpipe`, metal 0.7, read white at overcast)
GLASS = "showroom_glass"           # shopfront panes: sky gradient (ADR 0129), same shader and pass as `glass`
RIM = "window_frame"               # light rim / blank field of a sign board
PROP_KINDS = ("flag_row", "totem", "sign_mast", "car_row")


def bearing(nout):
    """Compass bearing (deg, 0 = north, clockwise) of an outward wall normal (E, N)."""
    return (math.degrees(math.atan2(float(nout[0]), float(nout[1]))) + 360.0) % 360.0


def faces(nout, facing):
    if facing in (None, "all", "*"):
        return True
    names = facing if isinstance(facing, (list, tuple)) else [facing]
    b = bearing(nout)
    return any(abs((b - BEARING[n] + 180.0) % 360.0 - 180.0) <= FACING_TOL_DEG for n in names)


def plan(spec, materials=None):
    """Validated copy of a `frontage` override with defaults; None when the building has none.
    materials: known material names (streetscape.materials.M) - an unknown name is an authoring error."""
    if not spec:
        return None
    s = {"wall": spec.get("wall", "plaster_light"), "walls": dict(spec.get("walls") or {}),
         "glass": spec.get("glass", GLASS), "glass_lod1": spec.get("glass_lod1"),
         "plinth_m": float(spec.get("plinth_m", 0.3)), "fascia": None, "glazing": [], "accents": [], "props": [],
         "sign": dict(spec["sign"]) if spec.get("sign") else None, "frame": None,
         "recess_m": spec.get("recess_m"), "canopy": None}
    if s["recess_m"] is not None:
        s["recess_m"] = float(s["recess_m"])
        if not math.isfinite(s["recess_m"]) or s["recess_m"] < GLASS_DEPTH:
            raise ValueError(f"frontage recess_m must be at least {GLASS_DEPTH} m")
    if spec.get("canopy"):
        canopy = dict(spec["canopy"])
        canopy["span"] = tuple(map(float, canopy["span"]))
        for field in ("z_m", "depth_m", "thickness_m", "min_len_m"):
            canopy[field] = float(canopy[field])
            if not math.isfinite(canopy[field]) or canopy[field] <= 0.0:
                raise ValueError(f"frontage canopy {field} must be positive")
        if len(canopy["span"]) != 2 or not 0 <= canopy["span"][0] < canopy["span"][1] <= 1:
            raise ValueError("frontage canopy span must be an increasing pair within [0, 1]")
        s["canopy"] = canopy
    fr = spec.get("frame")
    if fr:
        s["frame"] = {"material": fr.get("material", RIM), "width_m": float(fr.get("width_m", 0.12))}
        s["frame"]["material_lod1"] = fr.get("material_lod1", s["frame"]["material"])
    f = spec.get("fascia")
    if f:
        s["fascia"] = {"material": f.get("material", FRAME), "height_m": float(f.get("height_m", 1.0)),
                       "overhang_m": float(f.get("overhang_m", 0.0)), "facings": f.get("facings", "all")}
    for g in spec.get("glazing") or []:
        z = g.get("z", [0.3, 3.2])
        sp = g.get("span", [0.0, 1.0])
        s["glazing"].append({"facing": g["facing"], "span": (float(sp[0]), float(sp[1])), "z": (float(z[0]), float(z[1])),
                             "pitch_m": float(g.get("pitch_m", 2.4)), "min_len_m": float(g.get("min_len_m", 6.0)),
                             "margin_m": float(g.get("margin_m", 0.6)), "transom_m": g.get("transom_m"),
                             "window_m": tuple(float(x) for x in g["window_m"]) if g.get("window_m") else None,
                             "guard_rail": bool(g.get("guard_rail", False)),
                             "frame_lod1": bool(g.get("frame_lod1", True))})
    for a in spec.get("accents") or []:
        z = a.get("z", [0.0, 99.0])
        sp = a.get("span", [0.0, 1.0])
        s["accents"].append({"facing": a["facing"], "span": (float(sp[0]), float(sp[1])), "material": a["material"],
                             "z": (float(z[0]), float(z[1])), "min_len_m": float(a.get("min_len_m", 3.0))})
    for p in spec.get("props") or []:
        if p.get("kind") not in PROP_KINDS:
            raise ValueError(f"frontage prop kind {p.get('kind')!r}: expected one of {PROP_KINDS}")
        if p["kind"] == "car_row":
            bad = [x for x in p.get("protos") or [None] if not _vehicle_proto(x)]
            if bad:
                raise ValueError(f"frontage car_row protos {bad}: expected car_<body>_<colour> / van_<colour> (life_cars)")
        s["props"].append(dict(p))
    names = [s["wall"], s["glass"], *([s["glass_lod1"]] if s["glass_lod1"] else []), *s["walls"].values(), *[a["material"] for a in s["accents"]],
             *[p[k] for p in s["props"] for k in ("material", "rim_material", "bar_material") if p.get(k)]]
    if s["fascia"]:
        names.append(s["fascia"]["material"])
    if s["frame"]:
        names += [s["frame"]["material"], s["frame"]["material_lod1"]]
    if s["canopy"]:
        names.append(s["canopy"]["material"])
    for k in [*s["walls"], *[g["facing"] for g in s["glazing"]], *[a["facing"] for a in s["accents"]],
              *[p["facing"] for p in s["props"]], *([s["sign"]["facing"]] if s["sign"] else []),
              *([s["fascia"]["facings"]] if s["fascia"] and s["fascia"]["facings"] != "all" else []),
              *([s["canopy"]["facing"]] if s["canopy"] else [])]:
        for n in (k if isinstance(k, (list, tuple)) else [k]):
            if n not in BEARING:
                raise ValueError(f"frontage facing {n!r}: expected one of {sorted(BEARING)}")
    hw = sorted({n for n in names if n.startswith("hall_wall")})
    if hw:      # hall_wall_* needs the wall-top TEXCOORD_1 on every triangle (test_every_hall_wall_has_runoff_uv1)
        raise ValueError(f"frontage materials {hw}: hall_wall_* is reserved for the hall cladding")
    if materials is not None:
        bad = sorted({n for n in names if n not in materials})
        if bad:
            raise ValueError(f"frontage materials not in streetscape.materials.M: {bad}")
    return s


def _vehicle_proto(name):
    from . import life_cars as LC
    t = str(name).split("_")
    return (len(t) == 3 and t[0] == "car" and t[1] in LC.CARS and t[2] in LC.CAR_COLOURS) or (
        len(t) == 2 and t[0] == "van" and t[1] in LC.VAN_COLOURS)


def wall_material(spec, nout):
    for facing, mat in spec["walls"].items():
        if faces(nout, facing):
            return mat
    return spec["wall"]


def openings(spec, nout, L, zref, zt):
    """Glazed runs of one wall edge as wall_with_openings openings (kind `shopfront`: reveals + one glass pane)."""
    f = spec["fascia"]
    ztop = zt - (f["height_m"] if f and faces(nout, f["facings"]) else 0.0) - 0.05
    ops = []
    for g in spec["glazing"]:
        if not faces(nout, g["facing"]) or L < g["min_len_m"]:
            continue
        u0, u1 = max(g["margin_m"], L * g["span"][0]), min(L - g["margin_m"], L * g["span"][1])
        z0, z1 = zref + g["z"][0], min(zref + g["z"][1], ztop)
        if u1 - u0 < 1.0 or z1 - z0 < 0.5 or any(o[0] < u1 and o[1] > u0 and o[2] < z1 and o[3] > z0 for o in ops):
            continue
        runs = [(u0, u1)]
        if g.get("window_m"):                  # punched windows: n x width with gaps, centred on the run
            w, gap = g["window_m"]
            n = int((u1 - u0 + gap) // (w + gap))
            s0 = 0.5 * (u0 + u1) - 0.5 * (n * w + (n - 1) * gap)
            runs = [(s0 + i * (w + gap), s0 + i * (w + gap) + w) for i in range(n)]
        for ua, ub in runs:
            ops.append((ua, ub, z0, z1, spec.get("recess_m") or GLASS_DEPTH, "shopfront", spec["glass"], g))
    return ops


def _frontage_colors(key, a):
    edge = key or f"{a[0]:.1f}:{a[1]:.1f}:0"
    building = edge.rsplit(":", 1)[0]
    light = 0.90 + 0.16 * FK.hfloat(edge, "fr_wl")
    warm = (FK.hfloat(building, "fr_ww") - 0.5) * 0.04
    wall = [round(0.5 * light * k, 4) for k in (1 + warm, 1, 1 - warm)] + [1.0]
    plinth = [round(0.42 + 0.11 * FK.hfloat(building, "fr_pl"), 4)] * 3 + [1.0]
    return wall, plinth


def wall(acc, wwo, spec, a, c_, nout, L, zbot, zref, zt, u_acc, ground=None, layers=(FK.L0, FK.L1), key="",
         flat_frames=False):
    """One wall edge of a pavilion on both LODs: plinth, wall colour (accent fields), fascia band, glazed runs with
    mullions, roof slab or coping. wwo = buildings_mesh.wall_with_openings. Returns the openings.
    layers (ADR 0238): the rule shopfront of a pavilion draws LOD0 here and its LOD1 with wall_lod1_flat."""
    d = (c_ - a) / L
    wmat = wall_material(spec, nout)
    zpl = zref + spec["plinth_m"]
    f = spec["fascia"] if spec["fascia"] and faces(nout, spec["fascia"]["facings"]) else None
    zf = zt - f["height_m"] if f else None
    ops = openings(spec, nout, L, zref, zt)
    acc_here = [(L * x["span"][0], L * x["span"][1], zref + x["z"][0], zref + x["z"][1], x["material"])
                for x in spec["accents"] if faces(nout, x["facing"]) and L >= x["min_len_m"]]

    def mat_fn(u0, u1, z0, z1):
        if z1 <= zpl + 1e-6:
            return "plinth_dark"
        um, zm = 0.5 * (u0 + u1), 0.5 * (z0 + z1)
        if zf is not None and z0 >= zf - 1e-6:
            return f["material"]
        for x0, x1, y0, y1, m in acc_here:
            if x0 - 1e-6 <= um <= x1 + 1e-6 and y0 - 1e-6 <= zm <= y1 + 1e-6:
                return m
        return wmat
    zs = [zpl, zf] + [z for x in acc_here for z in x[2:4]]
    us = [FK.safe_u(u, ops, L) for x in acc_here for u in x[:2]]
    d3, n3 = np.append(d, 0.0), np.append(nout, 0.0)
    building = key.rsplit(":", 1)[0] or f"{a[0]:.1f}:{a[1]:.1f}"
    ro = (zf if zf is not None else zt, 24.0 * FK.hfloat(building, "fr_ro_u"),
          0.70 + 0.55 * FK.hfloat(building, "fr_ro_l"))
    col_wall, col_pl = _frontage_colors(key, a)

    def col_fn(u0, u1, z0, z1, mat_):
        if mat_ == "plinth_dark":
            return col_pl
        return col_wall if str(mat_).startswith("plaster_") else None

    for layer in layers:
        low = layer == FK.L1
        flat_skip = (0, 1, 2, 4, 5) if low or flat_frames else None
        gl1 = spec.get("glass_lod1") if low else None
        FK.wall_pieces(wwo, acc, a, d, nout, L, zbot, zt, [(*o[:6], gl1 or o[6]) for o in ops], u_acc, zref, zs, us,
                       mat_fn, layer=layer, reveal=FRAME, ground=ground, runoff=ro, col_fn=col_fn,
                       sill_single=not low, reveal_ao=not low)
        fr = spec.get("frame")
        fmat = (fr["material_lod1"] if low else fr["material"]) if fr else FRAME
        for (u0, u1, z0, z1, depth, _, _, g) in ops:
            profile_depth = min(depth, 0.045) if spec.get("recess_m") else depth
            inset = nout * (depth - profile_depth / 2)
            profile_axis = n3 * (profile_depth / 2)
            if fr and (not low or g.get("frame_lod1", True)):
                w = fr["width_m"]
                # The reveal covers the outside of an inset frame. Its narrow inside return reads as part of the pane.
                sk = (0, 1, 2, 4, 5) if spec.get("recess_m") else flat_skip or (2,)
                for uc, hu, zc, hz in ((u0 + w / 2, w / 2, 0.5 * (z0 + z1), (z1 - z0) / 2),
                                       (u1 - w / 2, w / 2, 0.5 * (z0 + z1), (z1 - z0) / 2),
                                       (0.5 * (u0 + u1), (u1 - u0) / 2 - w, z0 + w / 2, w / 2),
                                       (0.5 * (u0 + u1), (u1 - u0) / 2 - w, z1 - w / 2, w / 2)):
                    acc.box(layer, fmat, np.append(a + d * uc - inset, zc), d3 * hu, profile_axis,
                            [0, 0, hz], skip=sk)
            elif gl1 == FRAME:                 # panes in the frame material: mullions would not show
                continue
            if low and spec.get("recess_m"):   # keep the outline of each recessed run and omit fine interior profiles
                continue
            n = max(1, int(round((u1 - u0) / g["pitch_m"])))
            # Mullions sit on the same plane as the frame (LOD1: front face only).
            for i in range(1, n):
                c = np.append(a + d * (u0 + (u1 - u0) * i / n) - inset, 0.5 * (z0 + z1))
                mw, mz = (fr["width_m"] / 2, (z1 - z0) / 2 - fr["width_m"]) if fr else (0.035, (z1 - z0) / 2)
                acc.box(layer, fmat, c, d3 * mw, profile_axis, [0, 0, mz],
                        skip=flat_skip or (0, 1, 2))
            zt_ = g.get("transom_m")
            if zt_ is not None and z0 + 0.4 < zref + zt_ < z1 - 0.4:      # transom over the door height
                c = np.append(a + d * (0.5 * (u0 + u1)) - inset, zref + zt_)
                acc.box(layer, fmat, c, d3 * ((u1 - u0) / 2), profile_axis, [0, 0, 0.04],
                        skip=flat_skip or (2, 4, 5))
            if not low and g.get("guard_rail"):
                # WORKING_VALUE from P11-005: three horizontal rails with a jamb bracket at each end.
                for u in (u0 - 0.05, u1 + 0.05):
                    c = np.append(a + d * u + nout * 0.06, z0 + 0.19)
                    acc.box(layer, fmat, c, d3 * 0.024, n3 * 0.06, [0, 0, 0.31], skip=(2,))
                for z in (z0 - 0.04, z0 + 0.18, z0 + 0.40):
                    c = np.append(a + d * ((u0 + u1) / 2) + nout * 0.10, z)
                    acc.box(layer, fmat, c, d3 * ((u1 - u0) / 2 + 0.05), n3 * 0.02, [0, 0, 0.025], skip=(4, 5))
        if f and f["overhang_m"] > 0.0:        # roof slab over the wall: soffit + edge, mitred by overlap at the corners
            o = f["overhang_m"]
            c = np.append(0.5 * (a + c_) + nout * (o / 2), zt - 0.11)
            acc.box(layer, f["material"], c, d3 * (L / 2 + o), n3 * (o / 2), [0, 0, 0.16], skip=(2,))
        elif low:                              # LOD1 coping ledge (as buildings_mesh.lod1_wall)
            P = lambda q, z: [float(q[0]), float(q[1]), float(z)]
            acc.quad(layer, FRAME, P(a + nout * 0.12, zt - 0.25), P(c_ + nout * 0.12, zt - 0.25), P(c_, zt + 0.05),
                     P(a, zt + 0.05))
        else:
            FK.coping(acc, a, c_, nout, zt, mat=FRAME)
        canopy = spec.get("canopy")
        if canopy and L >= canopy["min_len_m"] and faces(nout, canopy["facing"]):
            u0, u1 = (L * x for x in canopy["span"])
            half_depth = canopy["depth_m"] / 2
            half_height = canopy["thickness_m"] / 2
            center = np.append(a + d * ((u0 + u1) / 2) + nout * half_depth, zref + canopy["z_m"] - half_height)
            acc.box(layer, canopy["material"], center, d3 * ((u1 - u0) / 2), n3 * half_depth, [0, 0, half_height],
                    skip=(2,))
    return ops


def wall_lod1_flat(acc, spec, a, c_, nout, L, zbot, zref, zt, u_acc, ground=None, key=""):
    """Flat LOD1 wall with the same window positions as wall(), including authored frames and accent fields."""
    d = (c_ - a) / L
    wmat = wall_material(spec, nout)
    zpl = zref + spec["plinth_m"]
    f = spec["fascia"] if spec["fascia"] and faces(nout, spec["fascia"]["facings"]) else None
    zf = zt - f["height_m"] if f else zt
    lay = FK.L1
    col_wall, col_pl = _frontage_colors(key, a)

    def P(q, z):
        return [float(q[0]), float(q[1]), float(z)]

    def band(z0, z1, mat, v=None, col=None):
        if z1 - z0 < 0.02:
            return
        v0, v1 = v if v is not None else ((z0 - zref, z0 - zref), (z1 - zref, z1 - zref))
        acc.quad(lay, mat, P(a, z0), P(c_, z0), P(c_, z1), P(a, z1),
                 uv=[[u_acc, v0[0]], [u_acc + L, v0[1]], [u_acc + L, v1[1]], [u_acc, v1[0]]], col=col)
    if ground is not None:                   # plinth: v above the terrain, as LOD0
        ga, gb = ground(u_acc), ground(u_acc + L)
        band(zbot, zpl, "plinth_dark", ((zbot - ga, zbot - gb), (zpl - ga, zpl - gb)), col=col_pl)
    else:
        band(zbot, zpl, "plinth_dark", col=col_pl)
    band(zpl, zf, wmat, col=col_wall if wmat.startswith("plaster_") else None)
    if f:
        band(zf, zt, f["material"])
    pane = spec.get("glass_lod1") or spec["glass"]

    def field(mat, u0, u1, z0, z1, proud):
        if u1 <= u0 or z1 <= z0:
            return
        x0, x1 = a + d * u0 + nout * proud, a + d * u1 + nout * proud
        acc.quad(lay, mat, P(x0, z0), P(x1, z0), P(x1, z1), P(x0, z1))

    for accent in spec["accents"]:
        if faces(nout, accent["facing"]) and L >= accent["min_len_m"]:
            u0, u1 = (L * x for x in accent["span"])
            z0, z1 = (zref + x for x in accent["z"])
            field(accent["material"], u0, u1, max(zpl, z0), min(zf, z1), 0.02)
    fr = spec["frame"]
    for u0, u1, z0, z1, _, _, _, run in openings(spec, nout, L, zref, zt):
        if fr is None:
            field(pane, u0, u1, z0, z1, LOD1_PANE_PROUD_M)
            continue
        field(fr["material_lod1"], u0, u1, z0, z1, LOD1_PANE_PROUD_M)
        w = fr["width_m"]
        count = max(1, round((u1 - u0) / run["pitch_m"]))
        pitch = (u1 - u0) / count
        heights = [(z0 + w, z1 - w)]
        if run["transom_m"] is not None:
            zt_ = zref + run["transom_m"]
            if z0 + 0.4 < zt_ < z1 - 0.4:
                heights = [(z0 + w, zt_ - 0.04), (zt_ + 0.04, z1 - w)]
        for i in range(count):
            left = u0 + i * pitch + (w if i == 0 else w / 2)
            right = u0 + (i + 1) * pitch - (w if i == count - 1 else w / 2)
            for bottom, top in heights:
                field(pane, left, right, bottom, top, LOD1_PANE_PROUD_M + 0.01)
    acc.quad(lay, FRAME, P(a + nout * 0.12, zt - 0.25), P(c_ + nout * 0.12, zt - 0.25), P(c_, zt + 0.05), P(a, zt + 0.05))


LOD1_PANE_PROUD_M = 0.05       # as the LOD1 openings of houses (buildings_mesh, ADR 0124)


# --------------------------------------------------------------------------------------------- props
def _anchor(p, edges):
    """Ground point of a prop: the longest wall edge looking to p.facing, u (fraction of it, left to right from
    outside) and out_m metres in front of it. Returns (point, edge direction, outward normal) or None."""
    best = None
    for a, c_ in edges:
        L = float(np.linalg.norm(c_ - a))
        if L < 0.5:
            continue
        d = (c_ - a) / L
        nout = np.array([d[1], -d[0]])
        if faces(nout, p["facing"]) and (best is None or L > best[0]):
            best = (L, a, d, nout)
    if best is None:
        return None
    L, a, d, nout = best
    return a + d * (L * float(p.get("u", 0.5))) + nout * float(p.get("out_m", 6.0)), d, nout


def flag_row(acc, p, q, d, nout, zg):
    """Row of flag masts with feather banners (plain colour, no lettering): a sleeve along the mast, a short top arm,
    the free edge bowed by the wind (more towards the hem, a little differently on every mast; LOD1: fewer rows).
    The row runs along the wall, turned clockwise by rotate_deg (seen from above); banners hang towards banner_dir
    (out = away from the wall)."""
    n, sp = int(p.get("count", 3)), float(p.get("spacing_m", 4.0))
    rot = math.radians(float(p.get("rotate_deg", 0.0)))
    row = np.array([d[0] * math.cos(rot) + d[1] * math.sin(rot), -d[0] * math.sin(rot) + d[1] * math.cos(rot)])
    h, bw, bh = float(p.get("height_m", 8.0)), float(p.get("banner_w_m", 1.0)), float(p.get("banner_h_m", 3.6))
    bow = float(p.get("bow_m", 0.16))
    bd = nout if p.get("banner_dir", "out") == "out" else d
    d3, n3, b3 = np.append(d, 0.0), np.append(nout, 0.0), np.append(bd, 0.0)
    w3 = np.array([bd[1], -bd[0], 0.0])                  # across the banner (the way the wind pushes it)
    mat = p.get("material", "paint_yellow")
    for i in range(n):
        m = q + row * ((i - (n - 1) / 2) * sp)
        k = 0.7 + 0.6 * ((i * 0.618 + 0.25) % 1.0)       # bow of this banner
        ztop = zg + h - 0.1
        for layer in (FK.L0, FK.L1):
            low = layer == FK.L1
            acc.box(layer, MAST, [m[0], m[1], zg + h / 2], d3 * 0.04, n3 * 0.04, [0, 0, h / 2], skip=(0,))
            acc.box(layer, MAST, np.array([m[0], m[1], ztop + 0.02]) + b3 * (0.03 + bw / 2), b3 * (bw / 2 + 0.03),
                    w3 * 0.02, [0, 0, 0.02], skip=(4,) if low else ())                   # top arm
            rows, cols = (3, 1) if low else (6, 2)
            G = []
            for r in range(rows + 1):
                t = r / rows                              # 0 = top arm, 1 = hem
                off = bow * k * (t ** 1.5 + 0.25 * math.sin(math.pi * t))
                wid = bw * (1.0 - 0.12 * t * t)           # the hem swings in a little
                G.append([np.array([m[0], m[1], ztop - bh * t]) + b3 * (0.06 + wid * c / cols)
                          + w3 * (off * (c / cols) ** 1.6) for c in range(cols + 1)])
            for r in range(rows):
                for c in range(cols):
                    a0, a1, c1, c0 = G[r + 1][c], G[r + 1][c + 1], G[r][c + 1], G[r][c]
                    acc.quad(layer, mat, a0, a1, c1, c0)
                    acc.quad(layer, mat, a1, a0, c0, c1)


def totem(acc, p, q, d, nout, zg):
    """Advertising totem (pylon): a plain slab standing across the wall line, dark base."""
    w, t, h = float(p.get("width_m", 1.6)), float(p.get("depth_m", 0.4)), float(p.get("height_m", 6.0))
    wd = nout if p.get("across", True) else d
    td = np.array([wd[1], -wd[0]])
    for layer in (FK.L0, FK.L1):
        acc.box(layer, p.get("material", "plaster_white"), [q[0], q[1], zg + 0.4 + (h - 0.4) / 2], np.append(wd * w / 2, 0),
                np.append(td * t / 2, 0), [0, 0, (h - 0.4) / 2], skip=(0,))
        acc.box(layer, "plinth_dark", [q[0], q[1], zg + 0.2], np.append(wd * (w / 2 - 0.05), 0),
                np.append(td * (t / 2 - 0.05), 0), [0, 0, 0.2], skip=(0, 1))


def _poly(acc, layer, mat, pts, bd3):
    """Convex polygon (CCW seen from the front) as a fan; coincident corners are dropped (a quad may be a triangle)."""
    P = []
    for q_ in pts:
        if not P or np.linalg.norm(q_ - P[-1]) > 1e-6:
            P.append(q_)
    if len(P) > 1 and np.linalg.norm(P[0] - P[-1]) <= 1e-6:
        P.pop()
    if len(P) < 3:
        return
    V = np.array(P)
    acc.add(layer, mat, V, [[0, i, i + 1] for i in range(1, len(P) - 1)],
            [[float(np.dot(v, bd3)), float(v[2])] for v in V])


def oval_board(acc, layer, ctr, bd, bw, bh, mat, rim_mat, rim, bar, thick, seg, edge, bar_mat=None):
    """Two-sided oval sign board without lettering: a light rim, the colour field and (bar = (width, height, gap) as
    fractions of the board) two blank blocks in a mid tone where the two words of the real board are - greeking, no
    glyphs. One coplanar tessellation per side (horizontal strips, columns at the rim / field / block limits):
    nothing overlaps, so nothing z-fights. edge: the rim of the box (board thickness) is drawn too (LOD0)."""
    a, b = bw / 2, bh / 2
    ai, bi = max(a - rim, 0.0), max(b - rim, 0.0)
    bx, s = (bar[0] * a, bar[1] * b) if bar else (0.0, 0.0)
    gap = bar[2] * a if bar and len(bar) > 2 else 0.0
    bar_mat = bar_mat or rim_mat
    bd3, up = np.append(bd, 0.0), np.array([0.0, 0.0, 1.0])
    bn3 = np.array([bd[1], -bd[0], 0.0])                 # right of bd: (bd, up) is counter-clockwise seen from +bn
    lev = {round(b * math.sin(math.pi * (k / seg - 0.5)), 5) for k in range(seg + 1)} | {-b, b}
    if rim > 0.0:
        lev |= {-bi, bi}
    if bar:
        lev |= {-s, s}
    lev = sorted(lev)

    def xo(z):
        return a * math.sqrt(max(0.0, 1.0 - (z / b) ** 2))

    def xi(z):
        return ai * math.sqrt(max(0.0, 1.0 - (z / bi) ** 2)) if bi > 0.0 and abs(z) < bi else 0.0

    def cols(z):
        i_ = min(xi(z), xo(z)) if rim > 0.0 else xo(z)
        x_ = min(bx, i_)
        g_ = min(gap, x_)
        return [-xo(z), -i_, -x_, -g_, g_, x_, i_, xo(z)]
    for side, flip in ((thick / 2, False), (-thick / 2, True)):
        o3 = ctr + bn3 * side
        for z0, z1 in zip(lev[:-1], lev[1:]):
            c0, c1 = cols(z0), cols(z1)
            inbar = bar and abs(0.5 * (z0 + z1)) < s
            b_ = bar_mat if inbar else mat
            for j, m_ in enumerate((rim_mat, mat, b_, mat, b_, mat, rim_mat)):
                pts = [o3 + bd3 * c0[j] + up * z0, o3 + bd3 * c0[j + 1] + up * z0,
                       o3 + bd3 * c1[j + 1] + up * z1, o3 + bd3 * c1[j] + up * z1]
                _poly(acc, layer, m_, pts[::-1] if flip else pts, bd3)
    if edge:
        ring = [(xo(z), z) for z in lev] + [(-xo(z), z) for z in lev[-2:0:-1]]
        for (x0, z0), (x1, z1) in zip(ring, ring[1:] + ring[:1]):
            p_, q_ = ctr + bd3 * x0 + up * z0, ctr + bd3 * x1 + up * z1
            acc.quad(layer, FRAME, p_ + bn3 * (thick / 2), p_ - bn3 * (thick / 2), q_ - bn3 * (thick / 2),
                     q_ + bn3 * (thick / 2))


def sign_mast(acc, p, q, d, nout, zg):
    """Lattice mast with an oval board on top. The board has a light rim and two blank mid-tone blocks on the colour
    field (what makes it read as a sign board and not as a disc, review 0126 P1) and carries no name and no logo."""
    h, s = float(p.get("height_m", 9.0)), float(p.get("base_m", 0.9)) / 2
    bw, bh = float(p.get("board_w_m", 4.6)), float(p.get("board_h_m", 1.3))
    bd = nout if p.get("board_dir", "along") == "out" else d
    d3, n3 = np.append(d, 0.0), np.append(nout, 0.0)
    zb = zg + h - bh
    leg0 = float(p.get("leg_m", 0.11)) / 2      # LOD0: an open lattice from close up (0.16 read as scaffolding)
    rim = float(p.get("rim_m", 0.09))
    bar = p.get("bar", [0.64, 0.30, 0.03])
    for layer in (FK.L0, FK.L1):
        low = layer == FK.L1
        leg = max(leg0, 0.07) if low else leg0  # LOD1: 0.10 m legs vanished at 80 m on Low (0126 build 1)
        for sx in (-1, 1):
            for sy in (-1, 1):
                c = np.array([*(q + d * (sx * s) + nout * (sy * s)), zg + (h - bh) / 2])
                acc.box(layer, MAST, c, d3 * leg, n3 * leg, [0, 0, (h - bh) / 2], skip=(0, 1))
        rings = max(2, int((h - bh) // 1.5))
        wr = 0.04 if low else 0.03
        for k in range(1, rings + 1):
            z = zg + (h - bh) * k / rings
            for ax_, ay_ in ((d, nout), (nout, d)):
                for sy in (-1, 1):
                    c = np.array([*(q + ay_ * (sy * s)), z])
                    acc.box(layer, MAST, c, np.append(ax_ * s, 0), np.append(ay_ * wr, 0), [0, 0, wr],
                            skip=(0, 1, 4, 5) if low else (4, 5))
            z0 = zg + (h - bh) * (k - 1) / rings     # one diagonal per bay and side, alternating (both LODs: without
            for ax_, ay_ in ((d, nout), (nout, d)):  # them the mast is a ladder, not a lattice)
                for sy in (-1, 1):
                    sg = 1 if (k + (sy > 0)) % 2 else -1
                    p0 = np.array([*(q + ay_ * (sy * s) - ax_ * (sg * s)), z0])
                    p1 = np.array([*(q + ay_ * (sy * s) + ax_ * (sg * s)), z])
                    w3 = np.array([0.0, 0.0, 0.05 if low else 0.04])
                    acc.quad(layer, MAST, p0 - w3, p1 - w3, p1 + w3, p0 + w3)
                    acc.quad(layer, MAST, p1 - w3, p0 - w3, p0 + w3, p1 + w3)
        oval_board(acc, layer, np.array([q[0], q[1], zb + bh / 2]), bd, bw, bh, p.get("material", "bin_plastic_blue"),
                   p.get("rim_material", RIM), rim, bar, float(p.get("thick_m", 0.18)), 12 if low else 16, not low,
                   bar_mat=p.get("bar_material", MAST))


def car_row(p, q, d, nout):
    """Display vehicles on the lot of a car dealer: a tidy row (rotate_deg as flag_row), noses towards `nose`
    (out = away from the wall). Prototypes are the existing life_cars instances (no geometry here); a dealer row
    repeats models, so there is no neighbour rule. Returns the instances for place_cars."""
    n, sp = int(p.get("count", 4)), float(p.get("spacing_m", 2.8))
    rot = math.radians(float(p.get("rotate_deg", 0.0)))
    row = np.array([d[0] * math.cos(rot) + d[1] * math.sin(rot), -d[0] * math.sin(rot) + d[1] * math.cos(rot)])
    nose = np.array([row[1], -row[0]])
    if (float(np.dot(nose, nout)) < 0.0) == (p.get("nose", "out") == "out"):
        nose = -nose
    protos = list(p.get("protos") or ["van_white"])
    out = []
    for i in range(n):
        j = math.sin(12.9898 * (i + 1) + 78.233 * float(p.get("u", 0.5)))      # deterministic +-1
        c = q + row * ((i - (n - 1) / 2) * sp) + nose * (0.12 * j)
        yaw = math.atan2(nose[1], nose[0]) - math.pi / 2 + math.radians(1.2) * math.sin(7.1 * (i + 1))
        out.append({"p": protos[i % len(protos)], "e": round(float(c[0]), 3), "n": round(float(c[1]), 3),
                    "yaw": round(float(yaw), 4)})
    return out


def place_cars(pl, props, report=None):
    """Instances of every `car_row` (buildings report `frontage_props`) on the furniture placer; a vehicle within
    2.2 m of one already standing there (rule car park) is left out. Returns the number placed."""
    n = skipped = 0
    for pr in props or []:
        for c in pr.get("cars", []):
            if any(it["p"].startswith(("car_", "van_")) and math.hypot(it["e"] - c["e"], it["n"] - c["n"]) < 2.2
                   for it in pl.items):
                skipped += 1
                continue
            pl.add(c["p"], np.array([c["e"], c["n"]]), c["yaw"], src=f"frontage:{pr.get('building', '')}:car_row")
            n += 1
    if report is not None:
        report["frontage_cars"] = {"placed": n, "skipped": skipped}
    return n


def props(acc, spec, edges, zground):
    """Advertising structures of the frontage; zground(e, n) = terrain height. Returns their descriptions (QA)."""
    out = []
    for p in spec["props"]:
        an = _anchor(p, edges)
        if an is None:
            out.append({"kind": p["kind"], "placed": False, "reason": f"no wall faces {p['facing']}"})
            continue
        q, d, nout = an
        zg = float(zground(float(q[0]), float(q[1])))
        item = {"kind": p["kind"], "placed": True, "e": round(float(q[0]), 2), "n": round(float(q[1]), 2),
                "z": round(zg, 2)}
        if p["kind"] == "car_row":
            item["cars"] = car_row(p, q, d, nout)
        else:
            {"flag_row": flag_row, "totem": totem, "sign_mast": sign_mast}[p["kind"]](acc, p, q, d, nout, zg)
        out.append(item)
    return out


# --------------------------------------------------------------------------------------------- roof masts (ADR 0190)
# Authored antenna structures on a flat roof (override `set.roof_masts`, an authored_override): generic cellular /
# radio-link hardware, no operator marks.
#
#     roof_masts:
#       - {kind: lattice, facing: SW, u: 0.3, inset_m: 4.0, height_m: 9.5, side_m: 0.5, sectors: 3, dishes: 1}
#       - {kind: pole, facing: SE, u: 0.2, inset_m: 0.8, height_m: 3.0, dishes: 1, aim_deg: 30}
#
# Anchor: the longest wall looking to `facing`, u = fraction of it (left to right seen from outside), inset_m into
# the roof - stable against a footprint update, no coordinates. kind: lattice (square lattice mast: 4 legs, rings,
# one diagonal per bay and face) or pole (one tube). sectors: panel antennas (0.28 x 0.12 x 2.0 m) round the top,
# evenly spread, the first one looking out of the wall (+ aim_deg, clockwise seen from above); dishes: radio-link drums
# (0.6 m) below them. LOD1 keeps every structure (the roof silhouette is what is read from 150 m): thicker legs,
# half the bays, no rings, boxes for the drums. Materials: galvanised steel and a light render the building chunk
# draws on both LODs already (ROOF_MAST_MAT / ROOF_PANEL_MAT) - the caller's budget check, not a rule here.
ROOF_MAST_KINDS = ("lattice", "pole")
ROOF_MAST_MAT = "downpipe"            # galvanised grey (metal 0.7); gutters / downpipes of both LODs
ROOF_PANEL_MAT = "plaster_white"      # light grey radomes of panels and drums
ROOF_PANEL_M = (0.28, 0.12, 2.0)      # sector panel antenna w x d x h (typical 1.3-2.6 m panels; WORKING_VALUE)
ROOF_DISH_M = (0.6, 0.25)             # radio-link drum diameter x depth (0.3 / 0.6 m classes; WORKING_VALUE)
# ADR 0200 (review REVIEW-2026-11-14-s20-0190 P2-A / P2-G): a white drum on the top of a thin pole read as a garden
# globe lamp and two panels 0.2 m from a pole as one white pipe. The drum is galvanised grey like its shroud and hangs
# below the pole top (the pole runs on above it); panels of a pole stand off on bracket arms.
ROOF_POLE_ARM_M = 0.32                # axis of a pole to the back of its panel antennas (bracket arm; WORKING_VALUE)
ROOF_DISH_DROP = 0.38                 # top of the first drum of a pole without panels: this share of the pole below its top


def roof_mast_specs(spec, materials=None):
    """Validated `roof_masts` override with defaults; None when the building has none."""
    if not spec:
        return None
    if materials is None:
        from . import materials as MT
        materials = MT.M
    out = []
    for r in spec:
        kind = r.get("kind", "pole")
        if kind not in ROOF_MAST_KINDS:
            raise ValueError(f"roof_masts kind {kind!r}: expected one of {ROOF_MAST_KINDS}")
        if r.get("facing") not in BEARING:
            raise ValueError(f"roof_masts facing {r.get('facing')!r}: expected one of {sorted(BEARING)}")
        h, u = float(r.get("height_m", 3.0)), float(r.get("u", 0.5))
        side = float(r.get("side_m", 0.5 if kind == "lattice" else 0.09))
        ns, nd = int(r.get("sectors", 0)), int(r.get("dishes", 0))
        ph, dm = float(r.get("panel_h_m", ROOF_PANEL_M[2])), float(r.get("dish_m", ROOF_DISH_M[0]))
        if not (1.0 <= h <= 15.0 and 0.0 <= u <= 1.0 and 0.05 <= side <= 1.2 and 0 <= ns <= 6 and 0 <= nd <= 3
                and 0.8 <= ph <= 2.7 and ph < h and 0.3 <= dm <= 1.2):
            raise ValueError(f"roof_masts {r}: height_m 1..15, u 0..1, side_m 0.05..1.2, sectors 0..6, dishes 0..3, "
                             "panel_h_m 0.8..2.7 (under height_m), dish_m 0.3..1.2")
        mat, pmat = r.get("material", ROOF_MAST_MAT), r.get("panel_material", ROOF_PANEL_MAT)
        bad = [m for m in (mat, pmat) if m not in materials]
        if bad:
            raise ValueError(f"roof_masts materials not in streetscape.materials.M: {bad}")
        out.append({"kind": kind, "facing": r["facing"], "u": u, "inset_m": float(r.get("inset_m", 1.0)), "height_m": h,
                    "side_m": side, "sectors": ns, "dishes": nd, "aim_deg": float(r.get("aim_deg", 0.0)),
                    "material": mat, "panel_material": pmat, "panel_h_m": ph, "dish_m": dm})
    return out


def _roof_mast(acc, p, q, nout, z0):
    h, s, mat, pm = p["height_m"], p["side_m"] / 2, p["material"], p["panel_material"]
    d = np.array([-nout[1], nout[0]])
    d3, n3 = np.append(d, 0.0), np.append(nout, 0.0)
    lattice = p["kind"] == "lattice"
    for layer in (FK.L0, FK.L1):
        low = layer == FK.L1
        if lattice:
            leg = 0.045 if low else 0.03
            for sx in (-1, 1):
                for sy in (-1, 1):
                    c = np.array([*(q + d * (sx * s) + nout * (sy * s)), z0 + h / 2])
                    # LOD1 (ADR 0200): only the two faces of a leg that look out of the mast
                    acc.box(layer, mat, c, d3 * leg, n3 * leg, [0, 0, h / 2],
                            skip=(0, 1, 2 if sy > 0 else 3, 4 if sx > 0 else 5) if low else (0, 1))
            bays = max(2, int(round(h / (1.8 if low else 0.9))))
            w3 = np.array([0.0, 0.0, 0.05 if low else 0.025])
            for k in range(1, bays + 1):
                za, zb = z0 + h * (k - 1) / bays, z0 + h * k / bays
                for ax_, ay_ in ((d, nout), (nout, d)):
                    for sy in (-1, 1):
                        if not low:                       # ring member of this face
                            c = np.array([*(q + ay_ * (sy * s)), zb])
                            acc.box(layer, mat, c, np.append(ax_ * s, 0), np.append(ay_ * 0.02, 0), [0, 0, 0.02],
                                    skip=(0, 1, 4, 5))
                        sg = 1 if (k + (sy > 0)) % 2 else -1
                        p0 = np.array([*(q + ay_ * (sy * s) - ax_ * (sg * s)), za])
                        p1 = np.array([*(q + ay_ * (sy * s) + ax_ * (sg * s)), zb])
                        # LOD1 (ADR 0200): the diagonal of a face is drawn from outside the mast only
                        out_ = float(np.cross(p1 - p0, w3)[:2] @ (ay_ * sy))
                        if not low or out_ > 0:
                            acc.quad(layer, mat, p0 - w3, p1 - w3, p1 + w3, p0 + w3)
                        if not low or out_ <= 0:
                            acc.quad(layer, mat, p1 - w3, p0 - w3, p0 + w3, p1 + w3)
            acc.box(layer, mat, np.array([*q, z0 + h + 0.6]), d3 * 0.03, n3 * 0.03, [0, 0, 0.6], skip=(0,))   # spike
        else:
            t = max(s, 0.05) if low else s
            acc.box(layer, mat, np.array([*q, z0 + h / 2]), d3 * t, n3 * t, [0, 0, h / 2], skip=(0,))
        pw, pd, ph = ROOF_PANEL_M[0], ROOF_PANEL_M[1], p.get("panel_h_m", ROOF_PANEL_M[2])
        base = math.atan2(nout[0], nout[1]) + math.radians(p["aim_deg"])        # bearing of the first panel
        r = s + pd / 2 + (0.18 if lattice else ROOF_POLE_ARM_M)
        ns = p["sectors"]
        for i in range(ns):
            b = base + (2 * math.pi * i / ns if ns != 2 else math.radians(90.0) * (i - 0.5))
            o = np.array([math.sin(b), math.cos(b)])
            t_ = np.array([o[1], -o[0]])
            c = np.array([*(q + o * r), z0 + h - ph / 2 - 0.1])
            acc.box(layer, pm, c, np.append(t_ * pw / 2, 0), np.append(o * pd / 2, 0), [0, 0, ph / 2],
                    skip=(0,) if low else ())
            if not lattice and not low:               # two bracket arms from the pole to the back of the panel
                for za in (c[2] - ph * 0.3, c[2] + ph * 0.3):
                    acc.box(layer, mat, np.array([*(q + o * (r / 2)), za]), np.append(o * (r / 2), 0),
                            np.append(t_ * 0.02, 0), [0, 0, 0.02])
        dd, dz = p.get("dish_m", ROOF_DISH_M[0]), ROOF_DISH_M[1]
        for i in range(p["dishes"]):
            b = base + math.radians(70.0 + 115.0 * i)
            o = np.array([math.sin(b), math.cos(b)])
            t_ = np.array([o[1], -o[0]])
            zc = z0 + h - (ph + 0.6 if ns else ROOF_DISH_DROP * h + dd / 2) - 0.9 * i
            c = q + o * (s + 0.12 + dz / 2)
            dmat = mat                                # ADR 0200: the drum is galvanised grey, not a white radome
            if low:
                acc.box(layer, dmat, np.array([*c, zc]), np.append(t_ * dd * 0.44, 0), np.append(o * dz / 2, 0),
                        [0, 0, dd * 0.44], skip=(2,))
                continue
            ring = [np.array([*(c + t_ * (dd / 2 * math.cos(a_))), zc + dd / 2 * math.sin(a_)])
                    for a_ in np.arange(8) * (math.pi / 4) + math.pi / 8]
            o3 = np.append(o * dz / 2, 0.0)
            for j in range(8):
                a_, b_ = ring[j], ring[(j + 1) % 8]
                acc.quad(layer, dmat, b_ - o3, a_ - o3, a_ + o3, b_ + o3)                       # drum shell
            for j in range(1, 7):                                                               # front face
                acc.add(layer, dmat, [ring[0] + o3, ring[j + 1] + o3, ring[j] + o3], [[0, 1, 2]])


def roof_masts(acc, specs, edges, zroof):
    """Draws the authored roof masts of one building on both LODs (zroof = roof surface level). Returns their
    descriptions (QA report)."""
    out = []
    for p in specs or []:
        an = _anchor({"facing": p["facing"], "u": p["u"], "out_m": -p["inset_m"]}, edges)
        if an is None:
            out.append({"kind": p["kind"], "placed": False, "reason": f"no wall faces {p['facing']}"})
            continue
        q, _, nout = an
        _roof_mast(acc, p, q, nout, zroof)
        out.append({"kind": p["kind"], "placed": True, "e": round(float(q[0]), 2), "n": round(float(q[1]), 2),
                    "z": round(float(zroof), 2), "height_m": p["height_m"]})
    return out


# --------------------------------------------------------------------------------------------- office facades (ADR 0180)
# Authored window rule per facing of an office building (override `set.facades`, an authored_override). The hashed
# office facade is one pattern on every wall (a grid of punched windows or ribbon rows); a photographed tower has a
# blank gable with one stair column of windows and long walls with one window band per storey in a second wall colour:
#
#     facades:
#       - {facing: [SW, NE], min_len_m: 8, windows: column, u: 0.5, window_w_m: 1.8, wall_material: plaster_beige}
#       - {facing: SE, min_len_m: 18, max_len_m: 19, windows: ribbon, spans: [[0.06, 0.4], [0.6, 1.0]]}
#       - {facing: [SE, NW], min_len_m: 5, windows: ribbon, sill_m: 1.0, head_m: 2.3}
#
# windows: ribbon (one band per storey from pier to pier of each span of the wall, in lights of ~1.5 m; spans = fractions of the wall
# from left to right seen from outside, default the whole wall), column (one window per storey at u = fraction of the
# wall), blank. sill_m / head_m: above the floor of each storey. The first rule that faces the wall (+-30 deg) and
# whose length range holds the wall applies; other walls keep the hashed rule and the building's wall colour. Both
# LODs read the same rectangles (facade_windows): LOD0 cuts them as openings with facade-atlas cells, LOD1 draws them
# as quads of the far-row atlas inside the plain strip of the same <wall>__far_<kind> material (no opening geometry),
# so a rule needs no material the generic office does not have. An optional storefront uses frontage glazing
# fields (span, z, pitch_m, transom_m) and an awning_depth_m. It occupies the ground floor below the window plan.
FACADE_WINDOWS = ("ribbon", "column", "blank")
FACADE_GROUP = {"ribbon": "ribbon", "column": "office"}        # <wall>__far_<kind> material of the LOD1 wall; also the
# far-row group the windows are read from, except `glazing: light` bands: white-framed windows of the `office` rows
# side by side (one quad per light on LOD1) in the same __far_ribbon material - every __far_* material maps the same
# far-row atlas, so the rows of another group cost no draw
# v range of the plain wall of the far-row atlas used by authored walls: FA.FAR_PLAIN_V runs to 0.95, where the first
# row's balcony slab edge already starts (measured on T_facade_far_BaseColor: 187 / 255 up to v 0.85, 196-206 from
# 0.88) - one tall quad hides that, a plain piece between two windows of every storey would show it as a stripe
FACADE_PLAIN_V = (0.65, 0.85)
RIBBON_LIGHT_M = FA.FAR_PITCH / 2      # one light of a ribbon band
RIBBON_END_M = 0.4
# ADR 0190: lights of a `glazing: light` band. Mapillary 177786140912399 / 178689077481862: under the dark lintel
# line the windows of the white wall are as light as the wall, with a few dark panes. (share %, variant, crop):
#   variant None = white vertical blind down over the whole light. No window cell of the atlas is lighter than 172 /
#     255 (the `off` 4 blind: 163; in the engine, Low, 112 against a wall of 153), so the blind is the lightest ribbed
#     white surface the atlas has - the inside of the white trapezoid sheet cell `balf` 1 (202 / 255; far rows 213 against
#     the neutral wall 187, i.e. lighter than the wall it is tinted by). BLIND_CELL: kind, variant, v range of the
#     sheet between its rails (fractions of the cell height), width of the piece one light shows (m).
#   variant 4 = `off` window with the blind 2 / 3 down (dark glass up to 0.30 of the cell height), 2 = clear glass;
#     crop = fraction of the cell cut off at the bottom.
# Shares: WORKING_VALUE (photo: mostly light).
BAND_LIGHTS = ((62, None, 0.0), (28, 4, 0.0), (10, 2, 0.0))
BLIND_CELL = ("balf", 1, (0.14, 0.78), 1.2)
BLIND_ROW = -1                         # `row` of a blind light in band_lights (bay = which piece of the sheet)
BRIGHT_BLIND_ROW = -2                  # bay selects one of the bright office cells
LINTEL_PROUD_M = (0.08, 0.06)          # dark lintel line above a band: LOD0 box / LOD1 quad, proud of the wall face
LINTEL_MAT = FRAME                     # dark sheet, drawn by every building chunk on both LODs (coping)


def facade_rules(spec, wall, materials=None):
    """Validated `facades` override (list of rules) with defaults; None when the building has none. wall = the
    building's wall material (a rule without wall_material keeps it)."""
    if not spec:
        return None
    if materials is None:
        from . import materials as MT
        materials = MT.M
    out = []
    for r in spec:
        kind = r.get("windows", "blank")
        if kind not in FACADE_WINDOWS:
            raise ValueError(f"facades windows {kind!r}: expected one of {FACADE_WINDOWS}")
        fac = r.get("facing")
        for n in (fac if isinstance(fac, (list, tuple)) else [fac]):
            if n not in BEARING:
                raise ValueError(f"facades facing {n!r}: expected one of {sorted(BEARING)}")
        w = r.get("wall_material", wall)
        far = f"{w}__far_{FACADE_GROUP[kind]}" if kind in FACADE_GROUP else None
        bad = [m for m in (w, far) if m and m not in materials]
        if bad:
            raise ValueError(f"facades materials not in streetscape.materials.M: {bad}")
        sill, head = float(r.get("sill_m", FA.FAR_SILL["office"])), float(r.get("head_m", FA.FAR_TOP["office"]))
        if not 0.0 < sill < head:
            raise ValueError(f"facades sill_m / head_m {sill} / {head}: expected 0 < sill < head")
        u = float(r.get("u", 0.5))
        spans = sorted((float(x0), float(x1)) for x0, x1 in r.get("spans") or [(0.0, 1.0)])
        if not 0.0 <= u <= 1.0 or any(not 0.0 <= x0 < x1 <= 1.0 for x0, x1 in spans) or any(
                p[1] > q[0] for p, q in zip(spans, spans[1:])):
            raise ValueError(f"facades u {u} / spans {spans}: fractions of the wall 0..1, spans apart and ascending")
        out.append({"facing": fac, "min_len_m": float(r.get("min_len_m", 5.0)), "max_len_m": float(r.get("max_len_m", 1e9)),
                    "windows": kind, "wall": w, "far": far, "sill_m": sill, "head_m": head, "u": u, "spans": spans,
                    "window_w_m": float(r.get("window_w_m", FA.KINDS["off"][0])),
                    "from_storey": int(r.get("from_storey", 1)),
                    "group": "office" if kind == "column" or r.get("glazing", "dark") == "light" else "ribbon",
                    "variants": [int(v) for v in r["variants"]] if r.get("variants") else None,
                    "lintel_m": float(r.get("lintel_m", 0.0)), "reveal_m": float(r.get("reveal_m", 0.12)),
                    "light_m": float(r.get("light_m", RIBBON_LIGHT_M)), "sashes": int(r.get("light_sashes", 2)),
                    "mix": tuple(int(x) for x in r["light_mix"]) if r.get("light_mix") else None,
                    "bright_blinds": r.get("bright_blinds", False),
                    "wall_tint": tuple(float(x) for x in r.get("wall_tint", ())),
                    "ac_from_top": tuple(r["ac_from_top"]) if "ac_from_top" in r else None,
                    # ADR 0200: authored entrance - True: this wall carries the door, False: it never does (the
                    # entrance is in an annex); None: the door goes to the main facade (edge nearest a road)
                    "door": None if r.get("door") is None else bool(r["door"])})
        light = r.get("glazing", "dark") == "light" and kind == "ribbon"
        rule = out[-1]
        rule["glazed_frontage"] = None
        if "glazed_frontage" in r:
            if kind != "blank" or rule["door"] is not False:
                raise ValueError("facades glazed_frontage needs windows: blank and door: false")
            glazed = r["glazed_frontage"]
            rule["glazed_frontage"] = plan({
                "wall": w,
                "glass": glazed.get("glass", GLASS),
                "glass_lod1": glazed.get("glass_lod1"),
                "frame": glazed.get("frame"),
                "glazing": [dict(run, facing=fac) for run in glazed["glazing"]],
                "accents": [dict(accent, facing=fac) for accent in glazed.get("accents", [])],
            }, materials)
            front = rule["glazed_frontage"]
            if not front["frame"] or not 0.02 <= front["frame"]["width_m"] <= 0.20:
                raise ValueError("facades glazed_frontage needs a frame width of 0.02..0.20 m")
            for run in front["glazing"]:
                if not (0 <= run["span"][0] < run["span"][1] <= 1
                        and 0 <= run["z"][0] < run["z"][1]
                        and run["pitch_m"] >= 0.6 and run["margin_m"] >= 0):
                    raise ValueError("facades glazed_frontage needs ordered spans and heights, a pitch >= 0.6 m"
                                     " and a nonnegative margin")
        rule["storefront"] = None
        if "storefront" in r:
            shop = r["storefront"]
            depth = float(shop.get("awning_depth_m", 0))
            if rule["from_storey"] < 2 or rule["door"] is not False or not 0.5 <= depth <= 3.0:
                raise ValueError("facades storefront needs from_storey >= 2, door: false and awning_depth_m in 0.5..3.0")
            spec = plan({"glass_lod1": FRAME, "glazing": [dict(shop, facing=fac)]}, materials)
            run = spec["glazing"][0]
            transom = run["transom_m"]
            if not (0 <= run["span"][0] < run["span"][1] <= 1 and
                    0 <= run["z"][0] < run["z"][1] and 0.6 <= run["pitch_m"] <= 4.0 and
                    (transom is None or run["z"][0] + 0.4 < transom < run["z"][1] - 0.4)):
                raise ValueError("facades storefront needs ordered span and z ranges and pitch_m in 0.6..4.0")
            rule["storefront"] = spec, depth
        if not isinstance(rule["bright_blinds"], bool) or (
                rule["bright_blinds"] and (not light or rule["sashes"] != 2 or not rule["mix"] or rule["mix"][0] <= 0)):
            raise ValueError("facades bright_blinds needs a light ribbon with two sashes and a positive blind share")
        if "wall_tint" in r and (not w.startswith("plaster_") or len(rule["wall_tint"]) != 3 or
                                 not all(0.0 < x <= 2.0 for x in rule["wall_tint"])):
            raise ValueError("facades wall_tint needs three linear multipliers in (0, 2] on plaster")
        floors = rule["ac_from_top"]
        if floors is not None and (kind != "column" or any(type(i) is not int or i < 1 for i in floors) or
                                   len(set(floors)) != len(floors)):
            raise ValueError("facades ac_from_top needs distinct positive floor numbers on a window column")
        if r.get("far_kind"):                # ADR 0200: far-row material of the LOD1 wall (every __far_* maps the
            far = f"{w}__far_{r['far_kind']}"            # same atlas) - one the chunk draws already costs no draw
            if not light or far not in materials:
                raise ValueError(f"facades far_kind {r['far_kind']!r}: a `glazing: light` band only, material {far}")
            out[-1]["far"] = far
        if (not light and any(k in r for k in ("light_m", "light_sashes", "light_mix"))) or not (
                0.6 <= out[-1]["light_m"] <= 2.5) or out[-1]["sashes"] not in (1, 2) or (
                out[-1]["mix"] is not None and (len(out[-1]["mix"]) != len(BAND_LIGHTS) or sum(out[-1]["mix"]) != 100
                                                or min(out[-1]["mix"]) < 0)):
            raise ValueError(f"facades light_m / light_sashes / light_mix {r}: `glazing: light` bands only; "
                             "0.6..2.5 m, 1 or 2 sashes, three shares (blind, blind 2/3 down, clear glass) = 100")
        reveal = rule["reveal_m"]
        if not 0.0 <= rule["lintel_m"] <= 0.5 or not (reveal == 0.0 or 0.02 <= reveal <= 0.4):
            raise ValueError(f"facades lintel_m / reveal_m {out[-1]['lintel_m']} / {out[-1]['reveal_m']}: "
                             "expected 0..0.5 / 0 or 0.02..0.4")
        if r.get("glazing", "dark") not in ("dark", "light"):
            raise ValueError(f"facades glazing {r.get('glazing')!r}: expected dark or light")
        if kind != "blank" and not _bays(out[-1]["group"], out[-1]["variants"]):
            raise ValueError(f"facades variants {out[-1]['variants']}: no such window in the far rows {out[-1]['group']!r}")
    return out


def _bays(group, variants):
    """(row, bay) of the far rows of a group whose window variant is one of `variants` (None = every bay)."""
    return [(r, b) for r, row in enumerate(FA.FAR_ROWS[group]) for b, e in enumerate(row)
            if e is not None and (variants is None or e[1] in variants)]


def ribbon_lights(length, light_m=RIBBON_LIGHT_M):
    """Lights of a ribbon band of that length: about RIBBON_LIGHT_M each (half a bay = one `off` cell of the facade
    atlas = the mullion pitch of the far ribbon rows), stretched to fill the run (1.25-1.9 m). light_m: authored
    width of one light of a `glazing: light` band (ADR 0200)."""
    return int(round(length / light_m))


def facade_rule(rules, nout, L):
    """The rule of one wall edge: the first one facing it whose length range holds the edge; None = hashed facade."""
    for r in rules or []:
        if r["min_len_m"] <= L <= r["max_len_m"] and faces(nout, r["facing"]):
            return r
    return None


def _column_u(rule, L):
    w = min(rule["window_w_m"], L - 1.2)
    return min(max(L * rule["u"], w / 2 + 0.6), L - w / 2 - 0.6), w


def facade_runs(rule, L):
    """(u0, u1) of the window runs of one authored wall: ribbon - every span of the wall, 0.4 m kept clear at the
    wall ends (the pier at a footprint step), when at least two lights fit it (ribbon_lights: the run is divided into
    lights of about 1.5 m, so a band runs from pier to pier whatever the wall length); column - the one window."""
    if rule["windows"] == "ribbon":
        out = []
        for x0, x1 in rule["spans"]:
            ua, ub = max(L * x0, RIBBON_END_M), min(L * x1, L - RIBBON_END_M)
            if ribbon_lights(ub - ua, rule.get("light_m", RIBBON_LIGHT_M)) >= 2:
                out.append((ua, ub))
        return out
    if rule["windows"] == "column":
        uc, w = _column_u(rule, L)
        return [(uc - w / 2, uc + w / 2)] if w >= 0.6 else []
    return []


def band_lights(key, n, mix=None, sashes=2, bright_blinds=False):
    """The n lights of one `glazing: light` band (ADR 0190): [(row, bay, crop)] - the office-row bay whose window the
    light shows and the fraction of that window cut off at the bottom (BAND_LIGHTS), hashed per light. mix: authored
    shares of the three kinds of light (rule `light_mix`, ADR 0200) instead of those of BAND_LIGHTS. sashes 1 (rule
    `light_sashes`): a light is one sash of a two-sash window - lights 2k and 2k + 1 are the two sashes of one hashed
    window (LOD1 draws the pair as one quad)."""
    if sashes == 1:
        pairs = band_lights(key, (n + 1) // 2, mix)
        return [pairs[i // 2] for i in range(n)]
    out = []
    dark_run = 0
    for i in range(n):
        h, top = FA.hint(key, "light", i) % 100, 0
        for k, (share, var, crop) in enumerate(BAND_LIGHTS):
            top += mix[k] if mix else share
            if h < top:
                break
        if bright_blinds:
            if var is None or dark_run == 2:
                out.append((BRIGHT_BLIND_ROW, FA.hint(key, "lbay", i) % len(FA.BRIGHT_OFFICE_NEAR), 0.0))
                dark_run = 0
                continue
            dark_run += 1
        if var is None:
            out.append((BLIND_ROW, FA.hint(key, "lbay", i) % 2, crop))
            continue
        bays = _bays("office", [var])
        out.append((*bays[FA.hint(key, "lbay", i) % len(bays)], crop))
    return out


def blind_rect(piece):
    """(u0, v0, w, h) in the facade atlas (metres) of the blind a light shows on LOD0: piece 0 / 1 of BLIND_CELL."""
    kind, var, (f0, f1), w = BLIND_CELL
    cu, cv, cw, ch = FA.cell(kind, var)
    return (cu + 0.1 + piece * (cw - 0.2 - w), cv + ch * f0, w, ch * (f1 - f0))


def blind_far_uv(piece):
    """UV0 (far-row atlas metres) of the same blind on LOD1: the balustrade front of bay 0 of the first row of its
    balcony group (sets_buildings.facade_far pastes the cell at xc - 1.3, row floor + 0.02)."""
    kind, var, (f0, f1), w = BLIND_CELL
    cw, ch = FA.KINDS[kind][0], FA.KINDS[kind][1]
    g = f"balcony_{var}"
    bay = next(i for i, e in enumerate(FA.FAR_ROWS[g][0]) if e[0] == "bal")
    x0 = (bay + 0.5) * FA.FAR_PITCH - 1.3 + 0.1 + piece * (cw - 0.2 - w)
    v0 = FA.far_row_v(g, 0) + 0.02
    return [[x0, v0 + ch * f0], [x0 + w, v0 + ch * f0], [x0 + w, v0 + ch * f1], [x0, v0 + ch * f1]]


def facade_lintels(rule, wins):
    """Dark lintel line above every band / window of an authored wall (`lintel_m`, ADR 0190): [(u0, u1, z0, z1)],
    5 cm past the run at either end."""
    if rule["lintel_m"] <= 0.0:
        return []
    return [(w[0] - 0.05, w[1] + 0.05, w[3], w[3] + rule["lintel_m"]) for w in wins]


def facade_windows(rule, L, zref, zbase, sh, zt, storeys, key, door=False):
    """Window rectangles of one authored wall, the single source of both LODs, run by run and bottom-up:
    [(u0, u1, z0, z1, group, row, bay offset, lights)]; lights = band_lights() of a `glazing: light` band, else None. door: the wall carries the entrance, so its ground floor has no band /
    window (the door takes the column axis or the middle of the wall). Storeys whose window head would come within
    0.3 m of the wall top are left out (as FA.far_storeys)."""
    g = rule["group"]
    bays = _bays(g, rule["variants"]) if rule["windows"] != "blank" else []
    out = []
    for i, (u0, u1) in enumerate(facade_runs(rule, L)):
        for s in range(max(rule["from_storey"] - 1, 1 if door else 0), storeys):
            z0 = zref + zbase + s * sh
            if z0 + rule["head_m"] > zt - 0.3:
                break
            row, off = bays[FA.hint(key, i, s, "bay") % len(bays)]      # a window: that bay; a band: its first light
            lights = (band_lights(f"{key}:{i}:{s}", ribbon_lights(u1 - u0, rule.get("light_m", RIBBON_LIGHT_M)),
                                  rule.get("mix"), rule.get("sashes", 2), rule.get("bright_blinds", False))
                      if rule["windows"] == "ribbon" and g == "office" else None)
            out.append((u0, u1, z0 + rule["sill_m"], z0 + rule["head_m"], g, row, off, lights))
    return out


def facade_door_u(rule, L):
    """Axis of the entrance on an authored wall: under the stair column, else the middle of the wall."""
    return _column_u(rule, L)[0] if rule["windows"] == "column" else L / 2


def facade_storefront(acc, storefront, a, d, nout, L, zref, zt, windows):
    """Recessed ground-floor glass on LOD0, a flat shopfront on LOD1, and a sloping awning on both."""
    spec, projection = storefront

    def point(u, z, offset):
        return [*(a + d * u + nout * offset), z]

    ops = openings(spec, nout, L, zref, zt)
    for u0, u1, z0, z1, _, _, _, g in ops:
        if any(z1 + 0.55 > w[2] for w in windows):
            raise ValueError("facades storefront and awning must end below the upper-storey windows")
        # A stand-in for the darker glass at distance, proud of the uncut LOD1 wall.
        p = LOD1_PANE_PROUD_M
        acc.quad(FK.L1, spec["glass_lod1"], point(u0, z0, p), point(u1, z0, p), point(u1, z1, p), point(u0, z1, p))
        bays = max(1, round((u1 - u0) / g["pitch_m"]))
        trim = [(u - 0.04, u + 0.04, z0, z1)
                for u in (u0 + (u1 - u0) * i / bays for i in range(1, bays))]
        if g["transom_m"] is not None:
            transom = zref + g["transom_m"]
            trim.append((u0, u1, transom - 0.04, transom + 0.04))
            if bays % 2:
                # The middle bay reads as a double-leaf glazed entrance below the transom.
                u = (u0 + u1) / 2
                trim.append((u - 0.025, u + 0.025, z0, transom - 0.04))
        for layer, offset, color in ((FK.L0, -0.07, None), (FK.L1, p + 0.01, (0.85, 0.85, 0.85, 1.0))):
            for left, right, bottom, top in trim:
                # A shallower offset for the horizontal transom avoids coplanar intersections with the mullions.
                off = offset + (0.003 if right - left > 0.1 else 0)
                acc.quad(layer, FRAME, point(left, bottom, off), point(right, bottom, off),
                         point(right, top, off), point(left, top, off), col=color)

        u0, u1 = max(0, u0 - 0.20), min(L, u1 + 0.20)
        rear = [point(u, z1 + 0.52, -0.02) for u in (u0, u1)]
        front = [point(u, z1 + 0.14, projection) for u in (u0, u1)]
        hem = [point(u, z1 - 0.03, projection) for u in (u0, u1)]
        fabric = (0.95, 0.22, 0.14, 1.0)
        for layer in (FK.L0, FK.L1):
            acc.quad(layer, FRAME, *rear, *front[::-1], col=fabric)
            acc.quad(layer, FRAME, *front, *rear[::-1], col=fabric)
            acc.quad(layer, FRAME, *hem, *front[::-1], col=fabric)
    return ops


def sash_half(i, sashes):
    """Which half of a two-sash window cell light i of a band shows (rule `light_sashes: 1`, ADR 0200: one sash per
    light, left and right halves in turn so every light keeps a frame on both sides); None = the whole window."""
    return None if sashes != 1 else i % 2


def far_uv(win, crop=0.0, half=None):
    """UV0 (far-row atlas metres) of a window rectangle on LOD1: the glazed part of its row - the run of a ribbon row
    from its bay offset on, or the one window of an office-row bay (crop: fraction cut off at its bottom; half: 0 / 1
    = only its left / right sash)."""
    u0, u1, _, _, g, row, off = win[:7]
    v = FA.far_row_v(g, row)
    v0, v1 = v + FA.FAR_SILL[g], v + FA.FAR_TOP[g]
    v0 += (v1 - v0) * crop
    if g == "ribbon":
        x0, x1 = off * FA.FAR_PITCH, off * FA.FAR_PITCH + ribbon_lights(u1 - u0) * RIBBON_LIGHT_M
    else:
        xc, hw = (off + 0.5) * FA.FAR_PITCH, FA.KINDS["off"][0] / 2
        x0, x1 = xc - hw, xc + hw
        if half is not None:
            x0, x1 = (x0, xc) if half == 0 else (xc, x1)
    return [[x0, v0], [x1, v0], [x1, v1], [x0, v1]]


def bright_blind_far_uv(bay):
    x, y = FA.BRIGHT_OFFICE_FAR[bay]
    w, h = FA.BRIGHT_OFFICE_SIZE
    return [[x, y], [x + w, y], [x + w, y + h], [x, y + h]]


def lod1_facade(acc, rule, wins, a, d, L, z0, zt):
    """LOD1 of an authored wall above the plinth (z0..zt) in the <wall>__far_<kind> material: columns from left to
    right - plain wall (the plain strip of the far-row atlas), then per window run a stack of plain piece / window
    quad (far_uv) / plain piece. Nothing overlaps (no z-fighting). Returns the number of quads."""
    pv0, pv1 = FACADE_PLAIN_V
    pu0, pu1 = FA.FAR_PLAIN_U          # ADR 0184: a bay without a balcony slab edge
    plain = [[pu0, pv0], [pu1, pv0], [pu1, pv1], [pu0, pv1]]
    mat = rule["far"]
    tint = (*[x / 2 for x in rule["wall_tint"]], 1.0) if rule.get("wall_tint") else None

    def q(u0, u1, za, zb, uv=plain):
        if u1 - u0 < 0.02 or zb - za < 0.02:
            return 0
        acc.quad(FK.L1, mat, [*(a + d * u0), za], [*(a + d * u1), za], [*(a + d * u1), zb], [*(a + d * u0), zb],
                 uv=uv, col=tint if uv is plain else None)
        return 1
    n, u = 0, 0.0
    for u0, u1 in sorted({w[:2] for w in wins}):
        n += q(u, u0, z0, zt)
        z = z0
        for w in sorted((w for w in wins if w[:2] == (u0, u1)), key=lambda w: w[2]):
            n += q(u0, u1, z, w[2])
            if w[7]:                           # light band: one office-row window per light (band_lights)
                k = len(w[7])
                step = 2 if rule.get("sashes", 2) == 1 else 1      # ADR 0200: two sashes = one window quad
                for i in range(0, k, step):
                    row, bay, crop = w[7][i]
                    j = min(i + step, k)
                    n += q(u0 + (u1 - u0) * i / k, u0 + (u1 - u0) * j / k, w[2], w[3],
                           bright_blind_far_uv(bay) if row == BRIGHT_BLIND_ROW else
                           blind_far_uv(bay) if row == BLIND_ROW else
                           far_uv((*w[:5], row, bay), crop, 0 if step == 2 and j - i == 1 else None))
            else:
                n += q(u0, u1, w[2], w[3], far_uv(w))
            z = w[3]
        n += q(u0, u1, z, zt)
        u = u1
    return n + q(u, L, z0, zt)
