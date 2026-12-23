"""Paved areas outside the road network: depot yards, parking lots, loading aprons, set-back footpaths.

Sources (priority order; a higher source wins where polygons overlap):
  1. authored overrides `paved_areas` (Data/Regions/<id>/overrides.yaml) - polygons the data does not describe
     (`kind: paved_area`, `polygon_epsg2180`, optional interior rings `holes_epsg2180`). Explicit holes remain ground
     against lower-priority paving. `kind: unpaved_area` (ADR 0161, region-local `polygon_en`) is the
     opposite: ground that the data paves but the orthophoto shows as lawn - nothing of any source is laid inside
     it, the terrain (grass) stays. An unpaved_area that removes nothing is reported stale.
  2. loading-dock aprons generated in front of dock doors (streetscape.buildings)
  3. OSM amenity=parking / area:highway with a `surface` tag
  4. BDOT10k OT_PTPL_A plac (MATERIALNAWIERZCHNI) and OT_KUKO_A parking / fuel station
  5. OSM amenity=parking without surface (asphalt default)
  6. BDOT10k OT_SKRP_L footpaths and cycle paths more than ~2 m from a carriageway (set-back sidewalks)
Everything is cut by the road surface footprint (roads own their kerbs and sidewalks) and by building
footprints. Surfaces sit on a smoothed NMT (sigma PAVED_SMOOTH_M) that is blended into the road edge
heights so yards meet flush service roads without steps; the terrain is then conformed to roads AND
paved areas together. Paving-block surfaces get a concrete edging strip (obrzeże) where they meet soil;
cast concrete and asphalt yards end flush (no kerb, standards.PAVED_EDGING).
"""

from __future__ import annotations

import hashlib
import math

import numpy as np
import shapely
from scipy import ndimage
from shapely.geometry import Polygon

from roads import standards as S
from streetscape import pavements as PVM
from terrain_mesh.chunks import fine_surface_profile, sample_surface
from terrain_mesh.conform import GRASS_STEEP_NZ, feather_grades

# surface -> material (MATERIALS in build_world)
BDOT_SURFACE = {"kostka prefabrykowana": "yard_paving", "beton": "yard_concrete", "masa bitumiczna": "yard_asphalt",
                "płyty betonowe": "yard_slabs", "grunt naturalny": "yard_gravel", "żwir": "yard_gravel"}
OSM_SURFACE = {"asphalt": "yard_asphalt", "paving_stones": "yard_paving", "concrete": "yard_concrete",
               "concrete:plates": "yard_slabs", "gravel": "yard_gravel", "compacted": "yard_gravel",
               "fine_gravel": "yard_gravel", "unpaved": "yard_gravel", "ground": "yard_gravel", "dirt": "yard_gravel",
               "sett": "yard_paving", "grass_paver": "yard_gravel"}
# ADR 0237: a footpath of "płyty betonowe" is laid in 35 x 35 cm sidewalk slabs (`sidewalk_slabs`), not in the
# 3.0 x 1.5 m road plates of `yard_slabs`
PATH_SURFACE = {"kostka prefabrykowana": "sidewalk_paving", "masa bitumiczna": "path_asphalt", "beton": "yard_concrete",
                "płyty betonowe": "sidewalk_slabs"}
# paving blocks need an edging restraint; asphalt paths and cycle tracks are laid between concrete edgings too (ADR 0188)
# ADR 0325: stone setts of authored squares (physics surface of block paving; laid flush, no concrete edging)
SETT_SURFACE = {"plaza_sett_lattice": "paving", "plaza_sett_red": "paving", "plaza_sett_grey": "paving"}
CYCLE_EDGED = {"cycle_red", "cycle_asphalt", "cycle_asphalt_red"}
EDGED = {"yard_paving", "yard_behaton", "sidewalk_paving", "sidewalk_paving_red", "sidewalk_slabs"} | CYCLE_EDGED
CYCLE_EDGE_FACE_M = 0.045  # WORKING_VALUE: allow GLB quantisation margin under the 50 mm limit
CYCLE_BATTER_MAX_M = 1.5   # WORKING_VALUE: limit the extent of local verge grading
CYCLE_BATTER_MAX_HEIGHT_M = 1.0  # WORKING_VALUE: limit vertical extent of a local grading face
CYCLE_BATTER_BURY_M = 0.06 # WORKING_VALUE: overlap the terrain between simplified edge stations
CYCLE_EDGE_CLEARANCE_M = 0.01  # WORKING_VALUE: clearance to other footprints
CYCLE_EDGE_WALL_MAT = "retaining_wall"
CYCLE_EDGE_WALL_SUFFIX = ":edge_retaining"
CELL = 4.0


def _poly_local(coords, origin):
    ox, oy = origin
    rings = [np.asarray(r, float) - [ox, oy] for r in coords]
    return Polygon(rings[0], rings[1:])


# ADR 0179: BDOT10k OT_KUKO_A "lotnisko lub lądowisko" is the land of an aerodrome (Krywlany: 57 ha of meadow with one
# asphalt runway), not a paved surface - as a yard it became 54 ha of concrete slabs with truck stands. Its real
# surfaces come from OT_PTPL_A or an authored `paved_area`.
KUKO_NOT_A_SURFACE = ("lotnisko lub lądowisko",)


def collect(src, origin, overrides, docks, roads_poly, buildings_poly, report, truck_zone=None, cycle=None):
    """Return [{id, poly (local), mat, source, parking}] without overlaps, in priority order.

    truck_zone: polygon around halls / dock aprons; block-paved BDOT yards (> 800 m2) touching it are laid
    with I-shaped interlocking blocks (behaton, `yard_behaton`) as Polish truck yards are, while car parks and
    footways keep rectangular blocks.
    cycle: {"cands": cycleways.candidates(...), "bdot_replaced": [...]} (ADR 0188) - cycle tracks built from OSM; they
    come right after the dock aprons (a mapped track is a precise line, a yard is a blob) and the BDOT10k path lines
    that describe the same paths are not laid a second time."""
    cand = []
    # ADR 0325: `uv_frame: {origin_epsg2180: [E, N], angle_deg: a}` on an authored paved_area = UV0 in metres in that
    # frame (u along `angle_deg` from east), for a set whose pattern has a place in the world (lattice of a square)
    uv_frames = {}
    for o in overrides:
        if o.get("kind") == "paved_area" and isinstance(o.get("uv_frame"), dict):
            fr = o["uv_frame"]
            oe, on = (float(x) for x in fr["origin_epsg2180"])
            ang = float(fr.get("angle_deg", 0.0))
            if not all(math.isfinite(x) for x in (oe, on, ang)):
                raise ValueError(f"paved_area {o['id']}: uv_frame is not finite")
            uv_frames[o["id"]] = (oe - float(origin[0]), on - float(origin[1]), math.radians(ang))
    # An explicit authored opt-in: park paths and plazas meet lawn without
    # the concrete restraint and deep yard flange. Existing surfaces are unchanged.
    flush_ids = {o["id"] for o in overrides if o.get("kind") == "paved_area" and o.get("park_flush") is True}
    yard_joins = {o["id"] for o in overrides if o.get("kind") == "paved_area" and o.get("join_road") is True}
    keep_clear = {o["id"] for o in overrides if o.get("kind") == "paved_area" and o.get("keep_clear") is True}
    battered = {src for o in overrides if o.get("kind") == "yard_batter" for src in o["sources"]}
    tile_edges = {o["id"]: o["tile_edge"] for o in overrides if o.get("kind") == "paved_area" and "tile_edge" in o}
    if any(edge not in ("east", "west") for edge in tile_edges.values()):
        raise ValueError("paved_area tile_edge must be east or west")
    authored_hole_footprints = {}
    for o in overrides:
        if o.get("kind") != "paved_area":
            continue
        ring = np.asarray(o["polygon_epsg2180"], float) - origin
        holes = [np.asarray(h, float) - origin for h in o.get("holes_epsg2180", [])]
        poly = Polygon(ring, holes)
        if holes:
            outer = Polygon(ring)
            # Explicit voids must be unambiguous: silently repairing an invalid
            # inner ring could turn a planting island into solid paving.
            inner = [Polygon(h) for h in holes]
            if (not outer.is_valid or not poly.is_valid
                    or any(not h.is_valid or h.is_empty or h.area <= 0 or not outer.contains(h)
                           or not outer.boundary.disjoint(h.boundary) for h in inner)
                    or any(a.intersects(b) for i, a in enumerate(inner) for b in inner[i + 1:])):
                raise ValueError(f"paved_area {o['id']}: invalid or overlapping holes")
            # Reserve the full outside footprint against later, lower-priority
            # OSM/BDOT surfaces so an explicit planting island remains ground.
            authored_hole_footprints[o["id"]] = outer
        cand.append((o["id"], poly, o["material"], "authored_override", bool(o.get("parking"))))
    for d in docks:
        # the hero depot's apron (ADR 0071 r11): decades of trailers on the bumpers - darker, cracked, soiled concrete
        cand.append((d["id"], d["apron"], "yard_concrete_worn" if d.get("hero") else "yard_concrete", "dock_apron", False))
    cand += list((cycle or {}).get("cands", []))
    bdot_replaced = set((cycle or {}).get("bdot_replaced", []))
    osm_park = [a for a in src["osm"]["areas"] if a["tags"].get("amenity") == "parking" or "area:highway" in a["tags"]]
    for a in osm_park:
        if a["tags"].get("surface") in OSM_SURFACE:
            cand.append((f"osm:{a['osm_type']}/{a['osm_id']}:{a['part']}", _poly_local(a["geometry"]["coordinates"], origin),
                         OSM_SURFACE[a["tags"]["surface"]], "osm", a["tags"].get("amenity") == "parking"))
    for f in src["bdot10k"]["OT_PTPL_A"]:
        m = BDOT_SURFACE.get(f["props"].get("materialnawierzchni"), "yard_asphalt")
        pp = _poly_local(f["geometry"]["coordinates"], origin)
        if m == "yard_paving" and truck_zone is not None and pp.area > 800 and pp.intersects(truck_zone):
            m = "yard_behaton"
        cand.append((f"bdot:{f['id']}", pp, m, "bdot10k_PTPL", False))
    for f in src["bdot10k"]["OT_KUKO_A"]:
        if f["props"].get("rodzaj") in KUKO_NOT_A_SURFACE:
            report.setdefault("kuko_not_paved", []).append(f"bdot:{f['id']}")
            continue
        m = "yard_asphalt" if f["props"].get("rodzaj") == "parking" else "yard_concrete"
        cand.append((f"bdot:{f['id']}", _poly_local(f["geometry"]["coordinates"], origin), m, "bdot10k_KUKO",
                     f["props"].get("rodzaj") == "parking"))
    for a in osm_park:
        if a["tags"].get("surface") not in OSM_SURFACE:
            cand.append((f"osm:{a['osm_type']}/{a['osm_id']}:{a['part']}", _poly_local(a["geometry"]["coordinates"], origin),
                         "yard_asphalt", "osm(default surface)", a["tags"].get("amenity") == "parking"))
    for f in src["bdot10k"]["OT_SKRP_L"]:
        if f["id"] in bdot_replaced:
            continue
        pr = f["props"]
        mat = PATH_SURFACE.get(pr.get("materialnawierzchni"))
        if pr.get("rodzaj") == "droga dla rowerów":
            # ADR 0237: with the region's pavement_rules a block-paved one gets `cycle_paver_material` and a
            # bituminous one the grey DDR asphalt of ADR 0188; without them `cycle_red` as before
            mat = PVM.bdot_cycle_material(overrides, pr.get("materialnawierzchni"))
        if not mat:
            continue
        w = float(pr.get("szerokosc") or S.SETBACK_PATH_W)
        ln = shapely.LineString(np.asarray(f["geometry"]["coordinates"], float) - origin)
        cand.append((f"bdot:{f['id']}", ln.buffer(w / 2, cap_style="flat", join_style="mitre", mitre_limit=2.0),
                     mat, "bdot10k_SKRP", False))
    taken = shapely.union_all([roads_poly.buffer(0.02), buildings_poly]) if buildings_poly is not None else roads_poly
    # ADR 0161: authored lawns. Authored paved areas keep their priority over them (an authored footway may cross
    # an authored lawn); every data source (docks, OSM, BDOT10k) is cut by them.
    unpaved = [(o["id"], shapely.make_valid(Polygon(np.asarray(o["polygon_en"], float) if "polygon_en" in o
                                                    else np.asarray(o["polygon_epsg2180"], float) - origin)))
               for o in overrides if o.get("kind") == "unpaved_area"]
    lawn = shapely.union_all([p for _, p in unpaved]) if unpaved else None
    removed = {cid: 0.0 for cid, _ in unpaved}
    out = []
    for cid, poly, mat, srcname, is_parking in cand:
        poly = shapely.make_valid(poly)
        g = poly.difference(taken)
        if lawn is not None and srcname != "authored_override":
            for uid, up in unpaved:
                removed[uid] += g.intersection(up).area
            g = g.difference(lawn)
        if cid not in tile_edges:
            g = g.buffer(-0.05).buffer(0.05)       # drop slivers
            g = _trim_spikes(g)
        parts = [p for p in getattr(g, "geoms", [g]) if p.geom_type == "Polygon" and p.area > 3.0]
        kept = 0.0
        for k, p in enumerate(parts):
            if cid not in tile_edges:
                # The opt-in footprint carries an exact border segment shared by two tiles.
                p = p.simplify(0.05)
            if p.is_empty or p.area <= 3.0 or p.geom_type != "Polygon":
                continue
            item = {"id": f"{cid}#{k}", "poly": p, "mat": mat, "source": srcname, "parking": is_parking}
            if cid in keep_clear:
                item["keep_clear"] = True
            if cid in yard_joins:
                item["join_road"] = True
                item["yard_join"] = True
            if cid in battered and mat == "yard_asphalt":
                item["yard_batter"] = True
            if srcname == "authored_override" and cid in flush_ids:
                item["park_flush"] = True
            if srcname == "authored_override" and cid in uv_frames:
                item["uv_frame"] = uv_frames[cid]
            if srcname == "authored_override" and cid in tile_edges:
                item["tile_edge"] = tile_edges[cid]
            out.append(item)
            kept += p.area
        if kept:
            taken = shapely.union(taken, authored_hole_footprints.get(cid, poly))
        report.setdefault(srcname, [0, 0.0])
        report[srcname][0] += 1 if kept else 0
        report[srcname][1] = round(report[srcname][1] + kept, 1)
    if unpaved:
        report["unpaved_area"] = {uid: round(a, 1) for uid, a in removed.items()}
        report["unpaved_area_stale"] = sorted(uid for uid, a in removed.items() if a < 1.0)
    return out


SPIKE_OPEN_M = 0.5          # = half the terrain grid (1 m): a tip narrower than one cell has no terrain node under it
SPIKE_MAX_M2 = 2.0


def _trim_spikes(g):
    """Cut the acute tips a road / building outline leaves on a paved area (ADR 0093). A tip narrower than the 1 m
    terrain grid gets no conformed node, so it stood 0.28-0.35 m proud of the ground (terrain_walls skirt:yard_*:
    every remaining case was such a tip, and their number moved with every change of the road footprint). Only tips
    are cut (morphological opening, mitre joins keep straight edges and corners); a cut that would split the area
    is not made, so part numbering (ids `<source>#<k>`) is unchanged."""
    if g.is_empty:
        return g
    opened = g.buffer(-SPIKE_OPEN_M, join_style="mitre").buffer(SPIKE_OPEN_M, join_style="mitre")
    try:
        rest = g.difference(opened)
    except shapely.errors.GEOSException as exc:
        if "TopologyException" not in str(exc):
            raise
        # The mitred opening can recreate coincident edges with floating point
        # noise (071-088). Snap only this diagnostic overlay to graph precision.
        if not g.is_valid:
            g = shapely.make_valid(g).buffer(0)
        if not opened.is_valid:
            opened = shapely.make_valid(opened).buffer(0)
        rest = shapely.difference(g, opened, grid_size=0.001)
    spikes = [sp.buffer(0.01) for sp in getattr(rest, "geoms", [rest])
              if not sp.is_empty and sp.geom_type == "Polygon" and 1e-4 <= sp.area <= SPIKE_MAX_M2]
    if not spikes:
        return g
    nparts = len(getattr(g, "geoms", [g]))
    t = g.difference(shapely.union_all(spikes))
    if not t.is_empty and len(getattr(t, "geoms", [t])) == nparts:
        return t
    for sp in spikes:                              # some cut would split the area: take the others one by one
        t = g.difference(sp)
        if not t.is_empty and len(getattr(t, "geoms", [t])) == nparts:
            g = t
    return g


# ADR 0281 (K2): the footprint was unioned 5x per build_world (pass 1 plots, pass 2 stage, cycleway paint, gate 3
# signs) - the same triangles gave the same polygon at ~38 s a call. Memo keyed by the SHA-256 of the triangle array
# (shape + bytes) actually unioned: a hit returns the polygon of byte-identical input, a miss computes as before.
_FOOTPRINT_MEMO: dict = {}
_FOOTPRINT_MEMO_MAX = 4


def road_footprint_polygon(parts, bounds=None):
    """Union of ground road surface triangles (carriageways, kerbs, sidewalks, junction patches)."""
    tris = [p.V[p.T][:, :, :2] for p in parts if p.footprint]
    if not tris:
        return Polygon()
    T = np.concatenate(tris)
    if bounds is not None:
        x0, y0, x1, y1 = bounds
        mn, mx = T.min(1), T.max(1)
        T = T[(mx[:, 0] >= x0) & (mn[:, 0] <= x1) & (mx[:, 1] >= y0) & (mn[:, 1] <= y1)]
    T = np.ascontiguousarray(T, dtype=np.float64)
    key = (T.shape, hashlib.sha256(T.tobytes()).hexdigest())
    hit = _FOOTPRINT_MEMO.get(key)
    if hit is None:
        hit = _road_footprint_union(T)
        if len(_FOOTPRINT_MEMO) >= _FOOTPRINT_MEMO_MAX:
            _FOOTPRINT_MEMO.pop(next(iter(_FOOTPRINT_MEMO)))
        _FOOTPRINT_MEMO[key] = hit
    return hit


def _road_footprint_union(T):
    polys = shapely.polygons(np.concatenate([T, T[:, :1]], axis=1))
    polys = polys[shapely.area(polys) > 1e-4]
    return shapely.make_valid(shapely.union_all(polys, grid_size=0.01))


# ------------------------------------------------------------------------------------------- heights
def rasterize_polys(polys, hf):
    from rasterio import features
    from rasterio.transform import Affine
    H, W = hf.z.shape
    tr = Affine(1.0, 0, hf.x0 - 0.5, 0, -1.0, hf.y1 + 0.5)
    shapes = [(p, 1) for p in polys if not p.is_empty]
    if not shapes:
        return np.zeros((H, W), bool)
    return features.rasterize(shapes, out_shape=(H, W), transform=tr, all_touched=True).astype(bool)


def paved_heights(hf, road_z, road_mask, pmask, overrides=()):
    """Smoothed NMT inside paved areas, blended into the adjacent road heights (flush joins)."""
    sm = ndimage.gaussian_filter(hf.z, S.PAVED_SMOOTH_M)
    delta = np.where(road_mask, road_z - sm, 0.0)
    d, (jj, ii) = ndimage.distance_transform_edt(~road_mask, return_indices=True)
    w = np.clip(1.0 - d / S.PAVED_BLEND_M, 0.0, 1.0)
    z = sm + delta[jj, ii] * w
    z = feather_grades(z, hf, overrides, road_mask, paving=True)
    return z if pmask is None else np.where(pmask, z, np.nan)


def match_paving_tile_edges(z, hf, paved, road_mask):
    """Fade onto shared NMT nodes at an authored east/west paving join.

    Independently smoothed half-tiles have different boundary heights. Both
    owners use the same raw border samples, with 8 m of transition (WORKING_VALUE).
    """
    for edge in ("west", "east"):
        polys = [item["poly"] for item in paved if item.get("tile_edge") == edge]
        if not polys:
            continue
        columns = slice(0, 9) if edge == "west" else slice(-9, None)
        weight = np.linspace(1., 0., 9) if edge == "west" else np.linspace(0., 1., 9)
        mask = rasterize_polys(polys, hf)[:, columns] & ~road_mask[:, columns]
        use = mask & np.isfinite(z[:, columns]) & (weight > 0)
        delta = np.where(use, hf.z[:, columns] - z[:, columns], 0.)
        z[:, columns] += delta * weight


def conform_park_flush(zc, pz, flush_mask, hard_mask, blend_m=3.0, under_m=0.03):
    """Bring the terrain close under opt-in park paving and blend its grassy margin.

    `hard_mask` protects roads and non-park paving; outside the park's influence
    the result is exactly the original terrain. Both arrays use the NMT 1 m grid.
    """
    if not flush_mask.any():
        return zc
    selected = flush_mask & ~hard_mask & np.isfinite(pz)
    if not selected.any():
        return zc
    distance, (jj, ii) = ndimage.distance_transform_edt(~selected, return_indices=True)
    target = pz[jj, ii] - under_m
    weight = np.clip(1.0 - distance / blend_m, 0.0, 1.0)
    weight[hard_mask] = 0.0
    return np.where(weight > 0, zc + weight * (target - zc), zc)


def bilinear(grid, hf, e, n):
    fi = np.clip(e - hf.x0, 0, grid.shape[1] - 1.001)
    fj = np.clip(hf.y1 - n, 0, grid.shape[0] - 1.001)
    i0, j0 = np.floor(fi).astype(int), np.floor(fj).astype(int)
    a, b = fi - i0, fj - j0
    g = grid
    return ((1 - a) * (1 - b) * g[j0, i0] + a * (1 - b) * g[j0, i0 + 1] + (1 - a) * b * g[j0 + 1, i0] +
            a * b * g[j0 + 1, i0 + 1])


# ------------------------------------------------------------------------------------------- mesh
def triangulate(poly, cell=CELL, plane_grid=None):
    """Triangles (m, 3, 2) covering the polygon, split on a world-aligned grid so the surface can
    follow the ground (vertices at least every `cell` metres)."""
    x0, y0, x1, y1 = poly.bounds
    ox, oy = plane_grid if plane_grid is not None else (0., 0.)
    gx = np.arange(ox + math.floor((x0 - ox) / cell) * cell, x1, cell)
    gy = np.arange(oy + math.floor((y0 - oy) / cell) * cell, y1, cell)
    X, Y = np.meshgrid(gx, gy)
    boxes = shapely.box(X.ravel(), Y.ravel(), X.ravel() + cell, Y.ravel() + cell)
    shapely.prepare(poly)
    inside = shapely.contains(poly, boxes)
    out = []
    for b in boxes[inside]:
        bx0, by0, bx1, by1 = b.bounds
        if plane_grid is not None:
            out.append([[bx0, by0], [bx1, by0], [bx0, by1]])
            out.append([[bx1, by0], [bx1, by1], [bx0, by1]])
        else:
            out.append([[bx0, by0], [bx1, by0], [bx1, by1]])
            out.append([[bx0, by0], [bx1, by1], [bx0, by1]])
    edge = boxes[~inside]
    edge = edge[shapely.intersects(poly, edge)]
    if plane_grid is not None:
        # Match the NW–SE diagonal of chunks.grid_mesh exactly. A skinny
        # intersection across two height planes can otherwise become a fin.
        xy = shapely.bounds(edge)[:, :2]
        corners = xy[:, None, :] + cell * np.array([[0, 0], [1, 0], [1, 1], [0, 1]])
        edge = shapely.polygons(np.concatenate([corners[:, [0, 1, 3]], corners[:, [1, 2, 3]]]))
    pieces = shapely.intersection(poly, edge)
    for pc in pieces:
        for g in getattr(pc, "geoms", [pc]):
            if g.geom_type != "Polygon" or g.area < 1e-4:
                continue
            tri = shapely.constrained_delaunay_triangles(g)
            for t in tri.geoms:
                c = np.asarray(t.exterior.coords)[:3]
                out.append(c.tolist())
    T = np.asarray(out, float).reshape(-1, 3, 2)
    # CCW
    cr = (T[:, 1, 0] - T[:, 0, 0]) * (T[:, 2, 1] - T[:, 0, 1]) - (T[:, 1, 1] - T[:, 0, 1]) * (T[:, 2, 0] - T[:, 0, 0])
    T[cr < 0] = T[cr < 0][:, [0, 2, 1]]
    return T[np.abs(cr) > 1e-6]


def dominant_angle(poly):
    r = poly.minimum_rotated_rectangle
    c = np.asarray(r.exterior.coords)
    d = np.diff(c, axis=0)
    k = int(np.argmax(np.hypot(d[:, 0], d[:, 1])))
    return math.atan2(d[k, 1], d[k, 0])


def build_meshes(buf, paved, zgrid, hf, walls=None, roads_poly=None, road_surface=None, ground=None, occupied=None,
                 grades=None):
    """Paved surface parts (layer 'paved', footprint) + edging / flange strips + collision."""
    # ADR 0281 (K4a): the NaN-filled grids are the same for every item / ring - built once per call (lazily, so an
    # empty `paved` costs nothing), not 748 + 818 times over the full 2049^2 grid
    zfill = zf0 = None
    road_edge = roads_poly.boundary if road_surface is not None and roads_poly is not None else None
    for item in paved:
        poly, mat = item["poly"], item["mat"]
        grade = (grades or {}).get(item["id"])
        if grade is None:
            T2 = triangulate(poly)
            sample = None
        else:
            from terrain_mesh.cuttings import plane_sampler
            _, e0, n0, field = grade
            sample = plane_sampler(field, e0, n0)
            T2 = triangulate(poly, cell=1.0, plane_grid=(e0, n0))
        if not len(T2):
            continue
        P = T2.reshape(-1, 2)
        q = np.round(P * 1000).astype(np.int64)
        u, first, inv = np.unique(q, axis=0, return_index=True, return_inverse=True)
        P = P[first]
        if zfill is None:
            zfill = np.nan_to_num(zgrid, nan=np.nanmean(zgrid[np.isfinite(zgrid)]) if np.isfinite(zgrid).any() else 0)
        Z = (bilinear(zfill, hf, *P.T) if sample is None else sample(*P.T)) + S.PAVED_LIFT
        if item.get("join_road") and road_edge is not None:
            x0, y0, x1, y1 = poly.bounds
            # Yards have a 2 cm road exclusion and up to 5 cm of plan simplification.
            pad = 0.08 if item.get("yard_join") else 0.01
            edge = shapely.clip_by_rect(road_edge, x0 - pad, y0 - pad, x1 + pad, y1 + pad)
            seam = shapely.dwithin(shapely.points(P), edge, pad if item.get("yard_join") else 1e-6)
            for i in np.flatnonzero(seam):
                e, n = P[i]
                if item.get("yard_join"):
                    e, n = shapely.shortest_line(shapely.Point(e, n), edge).coords[-1]
                # The road outline is snapped to a 1 cm grid. Try the exact point first, then look
                # just inside the sidewalk mesh if rounding moved the point outside it.
                for de, dn in ((0., 0.), (0.015, 0.), (-0.015, 0.), (0., 0.015), (0., -0.015)):
                    z = road_surface.top(e + de, n + dn)
                    if np.isfinite(z):
                        Z[i] = z
                        break
        V = np.column_stack([P, Z])
        T = inv.ravel().reshape(-1, 3)
        if sample is not None:
            a, b, c = V[T].transpose(1, 0, 2)
            T = T[np.cross(b - a, c - a)[:, 2] > 2e-6]
        if item.get("uv_frame") is not None:           # ADR 0325: authored frame (pattern anchored in the world)
            ox, oy, a = item["uv_frame"]
            Q = P - [ox, oy]
        else:
            a = dominant_angle(poly)
            Q = P
        ca, sa = math.cos(-a), math.sin(-a)
        UV = np.column_stack([Q[:, 0] * ca - Q[:, 1] * sa, Q[:, 0] * sa + Q[:, 1] * ca])
        pts = shapely.points(P)
        dedge = shapely.distance(pts, poly.exterior)
        dwall = shapely.distance(pts, walls) if walls is not None and not walls.is_empty else np.full(len(P), 50.0)
        UV1 = np.column_stack([np.minimum(dedge, 50.0), np.minimum(dwall, 50.0)])
        buf.add(item.get("layer", "paved"), mat, V, UV, T, footprint=True, src=item["id"], UV1=UV1)      # layer: ADR 0114
        buf.add("collision", "collision_" + (SETT_SURFACE.get(mat) or S.SURFACE_OF.get(mat, "asphalt")), V, UV, T, src=item["id"])
        if zf0 is None:
            zf0 = np.nan_to_num(zgrid, nan=0.0)
        _edges(buf, item, zgrid, hf, roads_poly, zf=zf0, ground=ground, occupied=occupied, sample=sample)


EDGE_TOL_XY_M = 0.002       # ADR 0221: an edge vertex may be dropped when it lies this close to the chord in plan
EDGE_NORMAL_COS = 0.9998    # normals of neighbouring edge samples more than ~1 deg apart = the outline turns there
EDGE_TOL_Z_M = 0.005        # ... and this close in height (edging top is 30 mm proud, the skirt 300 mm deep) WORKING_VALUE


def _edge_keep(P, Z, skip, nout=None):
    """Indices of the edge vertices that carry shape (Douglas-Peucker in plan and in height, ADR 0221). Vertices where
    the built / skipped state changes are always kept, so every remaining segment is built or skipped as a whole.
    nout: outward normals of the dense vertices; where a kept vertex has a normal that differs from its dense
    neighbours (a corner: the normal there is the bisector) the neighbours stay too, so the edging keeps its full
    width and the skirt its batter right up to the corner instead of tapering along the whole side."""
    n = len(P)
    Q = np.column_stack([P * (EDGE_TOL_Z_M / EDGE_TOL_XY_M), Z])
    must = np.zeros(n, bool)
    must[[0, n - 1]] = True
    must[1:-1] = skip[1:] != skip[:-1]
    if n > 3 and float(np.hypot(*(P[0] - P[-1]))) < 1e-6:      # closed ring: one more anchor, far from the start
        must[int(np.argmax(np.hypot(*(P - P[0]).T)))] = True
    anchors = np.flatnonzero(must)
    keep = must.copy()
    stack = [(int(a), int(b)) for a, b in zip(anchors[:-1], anchors[1:])]
    while stack:
        a, b = stack.pop()
        if b - a < 2:
            continue
        ab = Q[b] - Q[a]
        L2 = float(ab @ ab)
        w = Q[a + 1:b] - Q[a]
        if L2 < 1e-12:
            d = np.linalg.norm(w, axis=1)
        else:
            tpar = np.clip(w @ ab / L2, 0.0, 1.0)
            d = np.linalg.norm(w - np.outer(tpar, ab), axis=1)
        k = int(np.argmax(d))
        if d[k] > EDGE_TOL_Z_M:
            keep[a + 1 + k] = True
            stack += [(a, a + 1 + k), (a + 1 + k, b)]
    if nout is not None and n > 2:
        turn = np.einsum("ij,ij->i", nout[1:], nout[:-1]) < EDGE_NORMAL_COS      # dense segment k: normals k, k+1 differ
        for i in np.flatnonzero(keep):
            if i > 0 and turn[i - 1]:
                keep[i - 1] = True
            if i < n - 1 and turn[i]:
                keep[i + 1] = True
    return np.flatnonzero(keep)


NEAR_CLIP_PAD_M = 1.0       # ADR 0281 K4b: window margin around the query points (> any distance tested)
NEAR_RECHECK_M = 1e-6       # ... and the band around the threshold re-tested against the whole polygon


def near_road(pts_xy, roads_poly, dist):
    """shapely.distance(points, roads_poly) < dist, without measuring every point against the footprint of the whole
    tile (71 k vertices on C: 12.6 s -> 0.4 s per build_meshes, ADR 0281 K4b). The polygon is clipped to the points'
    box + NEAR_CLIP_PAD_M: every nearest point closer than `dist` lies inside that window, so the distances below `dist`
    are the same. Only the clipped edges carry new end points (round-off ~1e-13 m), so a distance within
    NEAR_RECHECK_M of the threshold is measured again on the whole polygon - the boolean equals the original call."""
    pts_xy = np.asarray(pts_xy, float)
    pts = shapely.points(pts_xy)
    if not len(pts_xy) or dist >= NEAR_CLIP_PAD_M:
        return shapely.distance(pts, roads_poly) < dist
    x0, y0 = pts_xy.min(0) - NEAR_CLIP_PAD_M
    x1, y1 = pts_xy.max(0) + NEAR_CLIP_PAD_M
    d = shapely.distance(pts, shapely.clip_by_rect(roads_poly, x0, y0, x1, y1))
    out = d < dist                       # NaN (nothing of the polygon in the window): the true distance is > pad
    amb = np.abs(d - dist) < NEAR_RECHECK_M
    if amb.any():
        out[amb] = shapely.distance(pts[amb], roads_poly) < dist
    return out


def _cycle_edge_reach(P, outward, skip, neighbors):
    """Cap both ends of each span, including obstacles between retained stations."""
    width = S.EDGING_W + CYCLE_BATTER_MAX_M
    reach = np.full(len(P), width)
    if neighbors is not None and not neighbors.is_empty:
        far = P + outward * width
        spans = np.flatnonzero(~skip)
        corners = np.stack([P[spans], P[spans + 1], far[spans + 1], far[spans]], axis=1)
        envelope = shapely.convex_hull(shapely.multipoints(corners))
        hits = spans[shapely.intersects(neighbors, envelope)]
        segments = shapely.linestrings(np.stack([P[hits], P[hits + 1]], axis=1))
        safe = np.maximum(0.0, shapely.distance(neighbors, segments) - CYCLE_EDGE_CLEARANCE_M)
        # Any point in a triangle lies within the larger of its endpoint reaches from
        # the base segment, so the same bound protects both concrete and grass.
        reach[hits] = safe
        reach[hits + 1] = np.minimum(reach[hits + 1], safe)
        reach[[0, -1]] = min(reach[0], reach[-1])
    return reach


def _cycle_batter_toe(lip, outward, ground, hf, limit, occupied):
    """Grade a verge from the bottom of the curb and mark usable toe stations."""
    xy = lip[:, :2]
    valid = (np.isfinite(lip).all(axis=1) & np.isfinite(outward).all(axis=1)
             & np.any(outward != 0, axis=1) & np.isfinite(limit))
    outward = np.where(valid[:, None], outward, 0.0)
    limit = np.where(valid, limit, 0.0)
    if occupied is not None:
        end = xy + outward * limit[:, None]
        # GEOS can report a hit for a collapsed ray and still return an empty intersection.
        probe = np.flatnonzero(valid & (limit > 0) & np.isfinite(end).all(axis=1) & np.any(end != xy, axis=1))
        rays = shapely.linestrings(np.stack([xy[probe], end[probe]], axis=1))
        hits = shapely.intersects(occupied, rays)
        cut = shapely.intersection(occupied, rays[hits])
        hit = probe[hits]
        safe = shapely.distance(shapely.points(xy[hit]), cut) - CYCLE_EDGE_CLEARANCE_M
        valid[hit] = np.isfinite(safe)
        limit[hit] = np.where(valid[hit], np.maximum(0.0, safe), 0.0)

    lo = [hf.x0, hf.y1 - (ground.shape[0] - 1)]
    hi = [hf.x0 + (ground.shape[1] - 1), hf.y1]

    def toe_xy(run):
        return np.clip(xy + outward * run[:, None], lo, hi)

    def grade(toe):
        valid[:] &= np.isfinite(toe).all(axis=1)
        height = lip[:, 2].copy()
        height[valid] = sample_surface(ground, hf.x0, hf.y1, *toe[valid].T, band="fine")
        valid[:] &= np.isfinite(height)
        return height

    slope = S.VERGE_SKIRT_SLOPE
    run = np.minimum(limit, S.PAVED_FLANGE * slope)
    for _ in range(3):
        depth = np.maximum(lip[:, 2] - grade(toe_xy(run)), 0.0) + CYCLE_BATTER_BURY_M
        run = np.where(valid, np.minimum(limit, np.maximum(run, depth * slope)), 0.0)

    # Reduce the reach where neighbouring normals converge and would fold the toe back at a corner.
    along = np.diff(xy, axis=0)
    for _ in range(3):
        toe_along = np.diff(toe_xy(run), axis=0)
        folded = np.einsum("ij,ij->i", along, toe_along) < 0.5 * np.einsum("ij,ij->i", along, along)
        folded &= valid[:-1] & valid[1:]
        reduce = np.r_[folded, False] | np.r_[False, folded]
        reduce[[0, -1]] = reduce[0] | reduce[-1]
        if not reduce.any():
            break
        run[reduce] *= 0.5
    toe = toe_xy(run)
    base = np.minimum(lip[:, 2], grade(toe)) - CYCLE_BATTER_BURY_M
    # A lip beyond the tile can clamp back towards the pavement.
    valid &= np.einsum("ij,ij->i", toe - xy, outward) >= 0
    return np.where(valid[:, None], np.column_stack([toe, base]), lip), valid


def _cycle_edge_support(buf, layer, src, lip, toe, faces, s, ground, hf):
    """Emit grading only where both triangles of a span fit the grass envelope."""
    n = len(lip)
    grass = np.vstack([lip, toe])
    tris = grass[faces]
    normals = np.cross(tris[:, 1] - tris[:, 0], tris[:, 2] - tris[:, 0])
    acceptable = ((normals[:, 2] > 0)
                  & (normals[:, 2] >= GRASS_STEEP_NZ * np.linalg.norm(normals, axis=1))
                  & (np.ptp(tris[:, :, 2], axis=1) <= CYCLE_BATTER_MAX_HEIGHT_M))
    use_grass = acceptable.reshape(-1, 2).all(axis=1)
    if use_grass.any():
        buf.add(layer, "verge_grass", grass, grass[:, :2].copy(), faces[np.repeat(use_grass, 2)],
                src=src + ":edge_batter")
    if use_grass.all():
        return

    # Put the footing under the lip, not at the outer toe. This keeps the
    # retaining face clear of neighbouring paving even at zero available run.
    wall_faces = faces[np.repeat(~use_grass, 2)]
    wall_spans = wall_faces[::2, 0]
    stations = np.unique(np.r_[wall_spans, wall_spans + 1])
    ground_z = lip[:, 2].copy()
    ground_z[stations] = sample_surface(ground, hf.x0, hf.y1, *lip[stations, :2].T, band="fine")
    finite = np.isfinite(ground_z)
    keep = finite[wall_spans] & finite[wall_spans + 1]
    footing = lip.copy()
    footing[:, 2] = np.minimum(lip[:, 2], np.where(finite, ground_z, lip[:, 2])) - CYCLE_BATTER_BURY_M
    # The footing and terrain are linear between triangle boundaries. Lower
    # both ends by the greatest deficit to keep a continuous wall with the
    # same two triangles and the original, unsplit concrete lip above it.
    lowering = np.zeros(n)
    for i in np.flatnonzero(keep):
        k = wall_spans[i]
        fractions, heights = fine_surface_profile(ground, hf.x0, hf.y1, lip[k, :2], lip[k + 1, :2])
        if not np.isfinite(heights).all():
            keep[i] = False
            continue
        bottom = footing[k, 2] + fractions * (footing[k + 1, 2] - footing[k, 2])
        deficit = max(0.0, np.max(bottom + CYCLE_BATTER_BURY_M - heights))
        lowering[k:k + 2] = np.maximum(lowering[k:k + 2], deficit)
    lowering[[0, -1]] = max(lowering[0], lowering[-1])
    footing[:, 2] -= lowering
    wall_faces = wall_faces[np.repeat(keep, 2)]
    if not len(wall_faces):
        return

    # Close the side of the sloped strip where it meets a vertical face.
    # The first and last stations of the ring share the same plan position.
    grass_spans = np.zeros(n - 1, bool)
    wall_mask = np.zeros(n - 1, bool)
    grass_spans[faces[::2, 0][use_grass]] = True
    wall_mask[wall_spans[keep]] = True
    starts = np.flatnonzero(grass_spans & np.roll(wall_mask, 1))
    ends = np.flatnonzero(wall_mask & np.roll(grass_spans, 1))
    caps = np.vstack([np.column_stack([starts, n + starts, 2 * n + starts]),
                      np.column_stack([ends, 2 * n + ends, n + ends])])
    vertices = np.vstack([lip, footing, toe])
    along = np.tile(s, 3)
    uv = np.column_stack([along, vertices[:, 2] - np.tile(footing[:, 2], 3)])
    uv1 = np.column_stack([along, 1.0 + np.tile(lip[:, 2], 3) - vertices[:, 2]])
    buf.add(layer, CYCLE_EDGE_WALL_MAT, vertices, uv, np.vstack([wall_faces, caps]),
            src=src + CYCLE_EDGE_WALL_SUFFIX, UV1=uv1)


def _yard_offsets(ring):
    """Offset a closed CCW ring to the right by one unit (CW for holes).

    Intersect offset lines using unit directions. A centred difference of
    unequal spans can send the toe almost parallel to the shorter edge.
    Limit long mitres at acute tips to twice the run (WORKING_VALUE).
    """
    spans = np.diff(ring, axis=0)
    tangents = spans / np.maximum(np.linalg.norm(spans, axis=1, keepdims=True), 1e-9)
    normals = np.column_stack((tangents[:, 1], -tangents[:, 0]))
    bisector = normals + np.roll(normals, 1, axis=0)
    length = np.linalg.norm(bisector, axis=1, keepdims=True)
    offsets = bisector / np.maximum(length, 1e-9) * (2 / np.maximum(length, 1))
    return np.vstack((offsets, offsets[0]))


def _edges(buf, item, zgrid, hf, roads_poly=None, zf=None, ground=None, occupied=None, sample=None):
    """Outer edge: concrete edging strip (paving blocks) or flush flange (concrete / asphalt)."""
    if item.get("park_flush") is True:
        return
    poly, mat = item["poly"], item["mat"]
    edged = mat in EDGED and item.get("edging", True)      # ADR 0114: plot driveways end flush (no extra material)
    cycle_batter = edged and mat in CYCLE_EDGED and ground is not None
    neighbors = None
    if cycle_batter and occupied is not None:
        pad = S.EDGING_W + CYCLE_BATTER_MAX_M
        x0, y0, x1, y1 = poly.bounds
        occupied = shapely.clip_by_rect(occupied, x0 - pad, y0 - pad, x1 + pad, y1 + pad)
        if not occupied.is_valid:
            occupied = shapely.make_valid(occupied)
        neighbors = occupied.difference(poly)
        shapely.prepare(neighbors)
    for ri, ring in enumerate([poly.exterior, *poly.interiors]):
        c = np.asarray(ring.coords)
        if len(c) < 3:
            continue
        # poly.exterior is a Shapely property that returns a new LinearRing wrapper per call, so `ring is poly.exterior`
        # evaluated False and inverted CW exteriors (e.g. Tykocin church footpath), folding the battered skirt inward.
        is_ext = ri == 0
        if ring.is_ccw != is_ext:
            c = c[::-1]                           # exterior CCW, holes CW: outward normal on the right
        seg = np.diff(c, axis=0)
        L = np.hypot(seg[:, 0], seg[:, 1])
        # densify every 2 m to follow the ground
        pts = [c[0]]
        for k in range(len(seg)):
            nsub = max(1, int(math.ceil(L[k] / 2.0)))
            for t in range(1, nsub + 1):
                pts.append(c[k] + seg[k] * t / nsub)
        P = np.asarray(pts)
        if len(P) < 3:
            continue
        d = np.gradient(P, axis=0)
        if cycle_batter:
            d[0] = d[-1] = P[1] - P[-2]           # join the start and end of the closed ring
        d /= np.maximum(np.hypot(d[:, 0], d[:, 1]), 1e-9)[:, None]
        nout = np.column_stack([d[:, 1], -d[:, 0]])        # right of travel = outside for CCW ring
        if item.get("yard_batter"):
            nout = _yard_offsets(P)
        if zf is None:
            zf = np.nan_to_num(zgrid, nan=0.0)
        Z = (bilinear(zf, hf, *P.T) if sample is None else sample(*P.T)) + S.PAVED_LIFT
        n = len(P)
        s = np.concatenate([[0], np.cumsum(np.hypot(*np.diff(P, axis=0).T))])
        if edged:
            ew, eh = S.EDGING_W, S.EDGING_H
            A = np.column_stack([P, Z + eh])
            B = np.column_stack([P + nout * ew, Z + eh])
            C = B.copy()
            C[:, 2] = B[:, 2] - CYCLE_EDGE_FACE_M if cycle_batter else Z - S.PAVED_FLANGE
            D = np.column_stack([P, Z])
            rows = [D, A, B, C]
        else:
            # Plot lawns end at the fence. Keep the seam cover inside their outline so the
            # brighter lawn material cannot extend over the roadside grass.
            run = 0.0 if mat == "plot_lawn" else S.PAVED_FLANGE * S.EMBANKMENT_SLOPE
            rows = [np.column_stack([P, Z]), np.column_stack([P + nout * run, Z - S.PAVED_FLANGE])]
        # no edging / flange where the area meets a road surface (the road owns that edge)
        if roads_poly is not None and not roads_poly.is_empty:
            mid = 0.5 * (P[1:] + P[:-1])
            skip = near_road(mid, roads_poly, 0.6)
        else:
            skip = np.zeros(n - 1, bool)
        # ADR 0188: no edging / flange either where the area abuts its sibling strip (cycle track | footway of one
        # segregated path: one flush edging between them is laid by cycleways.paint)
        if item.get("skip_edge") is not None:
            skip |= shapely.distance(shapely.points(0.5 * (P[1:] + P[:-1])), item["skip_edge"]) < 0.3
        if edge := item.get("tile_edge"):
            border = hf.x0 if edge == "west" else hf.x0 + hf.z.shape[1] - 1
            at_border = np.isclose(P[:, 0], border, rtol=0., atol=0.005)
            skip |= at_border[:-1] & at_border[1:]
        # ADR 0221: the 2 m samples are needed only where the ground bends; on a straight edge over smoothed ground
        # they were 6 triangles every 2 m for nothing (77 k triangles in one view of region C)
        keep = _edge_keep(P, Z, skip, nout)
        rows = [r_[keep] for r_ in rows]
        skip = skip[keep[:-1]]
        if cycle_batter:
            reach = _cycle_edge_reach(P[keep], nout[keep], skip, neighbors)
            curb_width = np.where(np.isfinite(reach), np.minimum(S.EDGING_W, reach), S.EDGING_W)
            outer_xy = P[keep] + nout[keep] * curb_width[:, None]
            rows[2][:, :2] = rows[3][:, :2] = outer_xy
        s, n = s[keep], len(keep)
        V = np.concatenate(rows)
        UV = np.column_stack([np.tile(s, len(rows)), np.repeat(np.arange(len(rows)) * 0.1, n)])
        T = []
        for r in range(len(rows) - 1):
            a0 = r * n
            b0 = (r + 1) * n
            for k in range(n - 1):
                if skip[k]:
                    continue
                T.append((a0 + k, b0 + k + 1, a0 + k + 1))      # faces to the right of travel (outward)
                T.append((a0 + k, b0 + k, b0 + k + 1))
        if T:
            layer = item.get("layer", "paved")
            T = np.asarray(T)
            buf.add(layer, "curb_concrete" if edged else mat, V, UV, T, src=item["id"] + ":edge")
            if cycle_batter:
                lip = rows[-1]
                toe, valid = _cycle_batter_toe(lip, nout[keep], ground, hf, reach - curb_width, occupied)
                outer = T[T.min(axis=1) >= 2 * n] - 2 * n
                spans = valid[:-1] & valid[1:] & np.any(np.diff(P[keep], axis=0) != 0, axis=1)
                outer = outer[spans[outer.min(axis=1)]]
                if len(outer):
                    _cycle_edge_support(buf, layer, item["id"], lip, toe, outer, s, ground, hf)
