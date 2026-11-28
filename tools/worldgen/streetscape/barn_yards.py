"""Rural shed surroundings (ADR 0238). Terrain masks and the existing High verge atlas.

Geometry and coverage parameters are WORKING_VALUE. Doors come from the facade
pass, so the apron follows the opening actually emitted for this footprint.
"""

from itertools import groupby

import numpy as np
import shapely
from shapely.ops import nearest_points

from terrain_mesh import chunks as CH
from . import buildings_mesh as BM, grounding, verge_flora as VF

MAX_ACCESS_M = 24.0
WEEDS = ("dock", "mugwort", "tussock", "stalks")
CARD_TRIS = np.array([[0, 1, 3], [0, 3, 2]])


def field_polys(src, origin):
    """Local mapped farmland, including meadow where BDOT classifies it as a field."""
    fields = [f["geometry"] for f in src["bdot10k"].get("OT_PTTR_A", [])]
    fields += [f["geometry"] for f in src["osm"]["areas"]
               if f["tags"].get("landuse") in ("farmland", "farmfield", "meadow")]
    return [shapely.make_valid(shapely.transform(shapely.geometry.shape(g), lambda xy: xy - origin))
            for g in fields if g["type"] in ("Polygon", "MultiPolygon")]


def barriers(src, origin, plots):
    lines = [shapely.LineString(np.asarray(f["geometry"]["coordinates"]) - origin)
             for f in src["osm"]["ways"] if f["geometry"]["type"] == "LineString"
             and f["tags"].get("barrier") in ("fence", "wall", "retaining_wall", "hedge", "yes")]
    lines += [shapely.LineString([r["a"], r["b"]]) for p in plots for r in p["lay"]["runs"]]
    return [line.buffer(.3) for line in lines]


def plan_region(walls, region, src, origin, roads, blds, paved, plot_paved, plots, sites):
    bounds = region["bbox"]
    ox, oy = origin
    tile = shapely.box(bounds["xmin"] - ox, bounds["ymin"] - oy, bounds["xmax"] - ox, bounds["ymax"] - oy)
    # The dissolved road footprint has no individual source IDs.
    targets = [("roads", g) for g in shapely.get_parts(roads)]
    targets += [(p["id"].rsplit("#", 1)[0], p["poly"]) for p in paved if p["mat"].startswith("yard_")]
    targets += [(f"plot:{p['key']}", p["drive"]) for p in plots if p.get("drive") is not None]
    obstacles = [roads] + [p["poly"] for p in paved + plot_paved] + [b["poly"] for b in blds]
    obstacles += [s["poly"] for s in sites] + field_polys(src, origin) + barriers(src, origin, plots)
    return plan(walls, tile, obstacles, targets)


def _ordered_targets(pt, links, surfaces):
    def rank(k):
        source, geom = surfaces[k]
        return pt.distance(geom), source

    ranked = sorted((rank(k), k) for k in links)
    for _, tied in groupby(ranked, key=lambda item: item[0]):
        group = [surfaces[k][1] for _, k in tied]
        # Serialize the geometry only when distance and source ID both tie.
        yield from sorted(group, key=lambda g: (g.bounds, g.wkb)) if len(group) > 1 else group


def plan(walls, tile, obstacles, targets):
    """Return paint polygons and weed cards. Targets are geometries or (source ID, geometry) pairs."""
    hard = shapely.STRtree([g for g in obstacles if not g.is_empty])
    surfaces = [target if isinstance(target, tuple) else ("", target) for target in targets]
    surfaces = [(source, g) for source, g in surfaces if not g.is_empty]
    access = shapely.STRtree([g for _, g in surfaces])
    paint, cards = [], []
    apron_count = path_count = 0
    for key, edges in sorted(walls.items()):
        # A local union avoids repeated differences against entire tile-wide land-use layers.
        border = shapely.MultiLineString([(a, a + d * length) for a, d, _, length, _ in edges])
        nearby = hard.query(border.buffer(MAX_ACCESS_M + 7), predicate="intersects")
        exclusion = shapely.union_all(hard.geometries[nearby])
        shapely.prepare(exclusion)
        aprons = []
        for i, (a, d, outward, _, doors) in enumerate(edges):
            for j, (u0, u1) in enumerate(doors):
                if u1 - u0 < 2.0:
                    continue
                seed = f"{key}:{i}:{j}"
                h = lambda salt: BM.hfloat(seed, salt)
                front = a + d * ((u0 + u1) / 2)
                depth = 3.0 + 3.0 * h("depth")
                width = (u1 - u0) / 2 + 0.4 + 0.6 * h("width")
                tip = front + outward * depth + d * (h("offset") - 0.5)
                apron = shapely.Polygon([
                    front + outward * .05 - d * width, front - d * (width + .45) + outward * depth * .55,
                    tip - d * width * .65, tip + d * width * .60, front + d * (width + .35) + outward * depth * .64,
                    front + outward * .05 + d * width,
                ])
                clipped = apron.intersection(tile).difference(exclusion)
                if clipped.area < .70 * apron.area:
                    continue
                aprons.append(clipped)
                paint.append((clipped, .83 + .16 * h("soil")))
                apron_count += 1
                pt = shapely.Point(tip)
                links = access.query(pt.buffer(MAX_ACCESS_M), predicate="intersects")
                for geom in _ordered_targets(pt, links, surfaces):
                    _, end = nearest_points(pt, geom)
                    v = np.asarray(end.coords[0]) - tip
                    length = np.linalg.norm(v)
                    if not 1.2 <= length <= MAX_ACCESS_M or v @ outward < .15 * length:
                        continue
                    # A gentle bend with a grass median between the worn wheel paths.
                    side = np.array([-v[1], v[0]]) / length
                    axis = np.array([tip - outward * .8,
                                     tip + .45 * v + side * (h("bend") - .5) * min(2.8, length * .18),
                                     tip + v])
                    corridor = shapely.LineString(axis).buffer(1.55, cap_style="flat")
                    free = corridor.intersection(tile).difference(exclusion)
                    if free.area < .90 * corridor.area or not free.buffer(.10).covers(
                            shapely.LineString([axis[0], axis[1], tip + .90 * v])):
                        continue
                    for offset in (-.88, .88):
                        rut = shapely.LineString(axis + side * offset).buffer(.62 + .15 * h("rut"), cap_style="flat")
                        paint.append((rut.intersection(free), .63 + .20 * h("wear")))
                    aprons.append(free)
                    path_count += 1
                    break
        wear = shapely.union_all(aprons)
        for i, (a, d, outward, length, doors) in enumerate(edges):
            seed = f"{key}:{i}"
            h = lambda salt: BM.hfloat(seed, salt)
            if h("wall") < .25:
                continue
            # A corner colony and occasional mid-wall colony, with independent positions and sizes.
            anchors = [.16 if h("corner") < .5 else .84]
            if length > 8 and h("middle") < .55:
                anchors.append(.35 + .30 * h("anchor"))
            for j, anchor in enumerate(anchors):
                for k in range(2 + int(4 * h(f"count:{j}"))):
                    tag = f"{j}:{k}"
                    u = np.clip(length * anchor + (h(tag + ":x") - .5) * 1.9, .18, length - .18)
                    if any(lo - .55 <= u <= hi + .55 for lo, hi in doors):
                        continue
                    p = a + d * u + outward * (.30 + .48 * h(tag + ":y"))
                    angle = 2 * np.pi * h(tag + ":angle")
                    along = np.array([np.cos(angle), np.sin(angle)])
                    delta = along * (.14 + .16 * h(tag + ":width"))
                    lean = np.array([-along[1], along[0]]) * (.14 * (h(tag + ":lean") - .5))
                    xy = np.array([p - delta, p + delta, p - delta + lean, p + delta + lean])
                    footprint = shapely.MultiPoint(xy).convex_hull
                    if not tile.covers(footprint) or exclusion.intersects(footprint) or wear.intersects(footprint):
                        continue
                    form = WEEDS[int(len(WEEDS) * h(tag + ":form"))]
                    cards.append((xy, .30 + .66 * h(tag + ":height"), form, outward))
    return paint, cards, {"aprons": apron_count, "access_paths": path_count}


def paint_ground(col, hf, paint, blocked):
    """Paint soil coverage in the existing terrain vertex stream and report changed nodes."""
    count = 0
    touched = set()
    rows, cols = col.shape[:2]
    for poly, strength in paint:
        if poly.is_empty:
            continue
        x0, y0, x1, y1 = poly.bounds
        i0, i1 = max(0, int(np.ceil(x0 - hf.x0))), min(cols, int(np.floor(x1 - hf.x0)) + 1)
        j0, j1 = max(0, int(np.ceil(hf.y1 - y1))), min(rows, int(np.floor(hf.y1 - y0)) + 1)
        if i0 >= i1 or j0 >= j1:
            continue
        j, i = np.mgrid[j0:j1, i0:i1]
        en = (hf.x0 + i, hf.y1 - j)
        dest = col[j0:j1, i0:i1, 3]
        sel = shapely.contains_xy(poly, *en) & ~blocked[j0:j1, i0:i1]
        if not sel.any():
            continue
        d = shapely.distance(poly.boundary, shapely.points(en[0][sel], en[1][sel]))
        values = (strength * np.clip(.42 + d / .85, 0, 1)).astype(dest.dtype)
        changed = values > dest[sel]
        if changed.any():
            dest[sel] = np.maximum(dest[sel], values)
            touched.update(zip(j[sel][changed], i[sel][changed]))
            count += 1
    return {"painted_shapes": count, "soil_nodes": len(touched)}


def emit_cards(buf, cards, zc, hf, chunk_of, *, grids=None):
    """Add cards only where both triangles already have a verge-atlas primitive."""
    cells = set()
    for p in buf.parts:
        if (p.layer, p.mat) == (VF.LAYER, VF.MAT):
            xy = p.V[p.T].mean(axis=1)
            cells.update(zip(*chunk_of(xy[:, 0], xy[:, 1])))
    accepted = []
    for card in cards:
        xy = card[0]
        centers = xy[CARD_TRIS].mean(axis=1)
        if all(cell in cells for cell in zip(*chunk_of(centers[:, 0], centers[:, 1]))):
            accepted.append(card)
    if not accepted:
        return {"weed_candidates": len(cards), "weed_cards": 0, "weed_tris": 0}
    e, n = np.array([xy[:2] for xy, *_ in accepted]).transpose(2, 0, 1)
    fine = CH.sample_surface(zc, hf.x0, hf.y1, e, n)
    floor = fine if grids is None else grounding.surface_floor(grids, hf.x0, hf.y1, e, n, max_step=4)
    V, UV, T, colors = [], [], [], []
    for (xy, height, form, outward), upper, base in zip(accepted, fine, floor):
        V.extend(np.column_stack((xy, np.r_[base - VF.SINK_M, upper + height])))
        u0, u1, v0, v1 = VF.form_uv(form)
        UV.extend([(u0, v0), (u1, v0), (u0, v1), (u1, v1)])
        T.extend(CARD_TRIS + len(V) - 4)
        normal = (*(.25 * outward), 1.)
        colors.extend([VF._fol(normal, VF.OCC[0])] * 2 + [VF._fol(normal, VF.OCC[1])] * 2)
    if T:
        buf.add(VF.LAYER, VF.MAT, V, UV, T, src="barn_yards:weeds", COL=colors)
    return {"weed_candidates": len(cards), "weed_cards": len(T) // 2, "weed_tris": len(T)}
