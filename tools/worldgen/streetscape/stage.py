"""Streetscape stage of build_world: buildings + docks -> paved areas -> joint terrain conform -> furniture
-> vegetation -> ground-cover masks. Everything is added to w.buf (layers 'paved', 'buildings',
'buildings_low', 'furniture', 'collision') or returned as point instances."""

from __future__ import annotations

import json
import os
from types import SimpleNamespace

import numpy as np
import shapely
from scipy import ndimage

from roads import pipeline
from roads import standards as S
from terrain_mesh import conform as CF
from terrain_mesh import chunks as CH
from terrain_mesh import cuttings as CT

from . import buildings_mesh as BM
from . import forest_chm as FCH
from . import forest_hlod as FH
from . import frontage as FR
from . import furniture as FU
from .foundation_grade import FoundationGrade
from . import fab_details as FD
from . import limit_signs as LS
from . import signs_route as SR
from . import gate as GT
from . import depot_yard as DY
from . import hero_building as HBD
from . import knyszyn_church_0227 as KC
from . import knyszyn_townhall_0227 as KT
from . import knyszyn_dom_klattow_0305 as KDK
from . import knyszyn_lamus_0305 as KLM
from . import knyszyn_park_props_0227 as KP
from . import knyszyn_market_0227 as KM
from . import knyszyn_market_buildings_0227 as KMB
from . import knyszyn_fountain_0227 as KF
from . import tykocin_rynek_0320 as TYR
from . import hero_depot as HD
from . import landmarks as LM
from . import chain_bollards as CB
from . import construction_site as CS
from . import gate3_landmarks as G3
from . import life as LF
from . import masonry_gate as MG
from . import paved as PV
from . import plantings as PT
from . import plots as PLT
from . import runway_paint as RWP
from . import sources as SRC
from . import tree_rows as TRW
from . import vegetation as VG
from . import yard_wear as YW


def _yard_src(src, origin, overrides):
    out = [PV._poly_local(f["geometry"]["coordinates"], origin) for f in src["bdot10k"]["OT_PTPL_A"]
           if f["props"].get("materialnawierzchni") != "grunt naturalny"]
    out += [PV._poly_local(a["geometry"]["coordinates"], origin) for a in src["osm"]["areas"]
            if a["tags"].get("amenity") == "parking"]
    out += [shapely.geometry.Polygon(np.asarray(o["polygon_epsg2180"], float) - np.asarray(origin),
                                     [np.asarray(h, float) - np.asarray(origin) for h in o.get("holes_epsg2180", [])])
            for o in overrides
            if o.get("kind") == "paved_area"]
    return out


def plan_plots(w, rid, blds=None):
    """House plots of the region (ADR 0114), planned on the road geometry of `w` (pass 1 of build_world: the kerb
    drops of the driveways go into pass 2; the streetscape stage reuses the plan as w.plot_plan)."""
    import os
    origin = np.array(w.origin)
    src = SRC.load(rid)
    overrides = pipeline.load_overrides(rid)
    road_parts = [p for p in w.buf.parts if p.layer == "road"]
    roads_poly = PV.road_footprint_polygon(road_parts)
    if os.environ.get("KAMION_NO_PLOTS") == "1":      # budget measurement (ADR 0114): the world without house plots
        return {"plots": [], "drops": [], "roads_poly": roads_poly}
    carriage = PV.road_footprint_polygon([p for p in road_parts if p.mat.startswith("road_")])
    if blds is None:
        fc = json.loads((pipeline.REGIONS / rid / "buildings.geojson").read_text(encoding="utf-8"))
        blds = BM.load(fc, w.origin, overrides)
    yards = [g for p in _yard_src(src, w.origin, overrides) for g in getattr(shapely.make_valid(p), "geoms", [shapely.make_valid(p)])
             if g.geom_type == "Polygon"]
    bpoly = shapely.union_all([b["poly"] for b in blds])
    rp = PLT.region_plan(blds, roads_poly, carriage, yards, src, origin, bpoly, net=w.net)
    from . import plot_canopy as PCN                 # ADR 0132: crowns read off the orthophoto (None when not built)
    rp["canopy"] = PCN.load(rid)
    # ADR 0305: authored `kind: plot_canopy_exclude` (`polygons_en`, region-local rings): orthophoto "crowns" that are
    # a building's cast shadow on the lawn (dark green, evenly spaced along the north wall) are dropped before the
    # garden trees / shrubs are planned
    excl = [shapely.geometry.Polygon(r) for o in overrides if o.get("kind") == "plot_canopy_exclude"
            for r in o.get("polygons_en", [])]
    if excl and rp["canopy"] is not None and len(rp["canopy"]):
        inside = shapely.contains_xy(shapely.union_all(excl), rp["canopy"][:, 0], rp["canopy"][:, 1])
        rp["canopy_excluded"] = int(inside.sum())
        rp["canopy"] = rp["canopy"][~inside]
    # ADR 0237: kerbs lowered at the marked pedestrian crossings ride with the driveway drops into pass 2
    # (build_world applies plot_plan["drops"]); a region without `pavement_rules` gets none
    from . import pavements as PVM
    rp["crossing_drops"] = {}
    rp["drops"] = list(rp["drops"]) + PVM.crossing_drops(w.net, w.ctx["points"], overrides, rp["crossing_drops"])
    rp["driveway_paving_color"] = bool((PVM.rules_of(overrides) or {}).get("driveway_paving_color"))
    # weathering-s24: block / rendered fence variants (plots.block_variant), opt-in per region
    rp["fence_variants"] = any(o.get("kind") == "facade_rules" and o.get("block_fence_variants") for o in overrides)
    rp["bin_clearance"] = any(o.get("kind") == "facade_rules" and o.get("bin_clearance") for o in overrides)
    return rp


def run(w, road_z, rmask, deck, deck_mask, thick, log):
    rid = w.region["id"]
    rep = {}
    origin = np.array(w.origin)
    src = SRC.load(rid)
    overrides = pipeline.load_overrides(rid)
    graph = json.loads((pipeline.REGIONS / rid / "roads.graph.json").read_text(encoding="utf-8"))
    hf = w.hf
    road_parts = [p for p in w.buf.parts if p.layer == "road"]
    roads_poly = PV.road_footprint_polygon(road_parts)
    log(f"streetscape: road footprint polygon {roads_poly.area:.0f} m2")
    sm = ndimage.gaussian_filter(hf.z, S.PAVED_SMOOTH_M)

    def zsmooth(e, n):
        return PV.bilinear(sm, hf, np.asarray(e, float), np.asarray(n, float))

    # buildings (+ docks facing yards described by the raw paved sources)
    fc = json.loads((pipeline.REGIONS / rid / "buildings.geojson").read_text(encoding="utf-8"))
    # hero buildings (override kind: hero_building, ADR 0070): authored asset instead of the rule facade
    heroes = HBD.plan(rid, overrides, fc, w.origin, lambda e, n: float(np.asarray(zsmooth(e, n)).ravel()[0]), rep, log)
    blds = BM.load(fc, w.origin, overrides,
                   hero={**HBD.targets(heroes), **KC.hero_targets(rid, fc), **KT.hero_targets(rid, fc),
                         **KMB.hero_targets(rid, fc), **KDK.hero_targets(rid, fc),
                         **KLM.hero_targets(rid, fc)},
                   hero_collision=HBD.passage_targets(heroes))
    yard_src = _yard_src(src, w.origin, overrides)
    yard_union = shapely.union_all([shapely.make_valid(p) for p in yard_src] + [roads_poly])
    brep = {}
    facade_signs = []
    rural_walls = {}
    foundation = FoundationGrade() if rid == "bialystok-industrial-c" else None
    depots = HD.plan(w, rid, overrides, blds, zsmooth, log)      # hero depot halls (override kind: hero_depot, ADR 0071)
    docks = BM.build(w.buf, blds, hf, zsmooth, yard_union, roads_poly, brep, sign_out=facade_signs, heroes=depots,
                     rural_walls=rural_walls, foundation=foundation)
    KC.build(w.buf, rid, blds, zsmooth, rep)
    KT.build(w.buf, rid, blds, zsmooth, rep)
    KMB.build(w.buf, rid, blds, zsmooth, rep, overrides)     # ADR 0227 D41: pavilion form from overrides
    if KDK.hero_targets(rid, fc):                            # ADR 0305: Dom Klattow from the owner's photos
        from . import furniture as _FU
        KDK.build(w.buf, rid, blds, zsmooth, rep, roads_poly,
                  carriage=PV.road_footprint_polygon([p for p in road_parts if p.mat.startswith("road_")]),
                  surface=_FU.SurfaceTop(road_parts))
    KLM.build(w.buf, rid, blds, zsmooth, rep)                # ADR 0305: timber granary by the presbytery
    rep["buildings"] = brep
    log("buildings", brep["typologies"], "docks", brep["docks"])
    bpoly = shapely.union_all([b["poly"] for b in blds])

    # paved areas
    prep = {}
    truck_zone = shapely.union_all([b["poly"].buffer(40.0) for b in blds if b["typ"] == "hall"] +
                                   [d["apron"].buffer(10.0) for d in docks])
    # ADR 0188: cycle tracks from OSM (planned on the network in roads.pipeline.build)
    from . import cycleways as CY
    cyc_items = getattr(w.net, "cycle_items", [])
    cuttings = [o for o in overrides if o.get("kind") == "road_cutting"]
    wall_ids = {int(i) for o in cuttings for i in o.get("retaining_osm_ways", [])}
    path_ids = {i for o in cuttings for i in o.get("paved_sources", [])}
    lower_roads = []
    lower_edges = set()
    if wall_ids:
        # A lower road tagged layer=-1 can continue through an open
        # overpass outside the mapped wall runs. Cut-and-cover tunnels
        # have their own slab and terrain stage (ADR 0211).
        from roads import tunnels as TN
        tunnels = TN.tunnel_edge_ids(graph)
        widths = {s.edge_id: s.width for s in w.net.sec_list if s.layer < 0 and not s.bridge}
        lower_edges = widths.keys() - tunnels
        lower_roads = [shapely.LineString(np.asarray(e["geometry"]) - origin).buffer(widths[e["id"]] / 2 + 2.0)
                       for e in graph["edges"] if e["id"] in lower_edges]
    lower_zone = shapely.union_all(lower_roads)
    cutting_bridges = [it for it in cyc_items if it.get("bridge") and it["line"].intersects(lower_zone)]
    bridge_ids = {it["id"] for it in cutting_bridges}
    ground_cycleways = [it for it in cyc_items if it["id"] not in bridge_ids]
    cyc_rep = dict(getattr(w.net, "cycle_report", {}))
    paved = PV.collect(src, origin, overrides, docks, roads_poly, bpoly, prep, truck_zone=truck_zone,
                       cycle={"cands": CY.candidates(ground_cycleways), "bdot_replaced": cyc_rep.get("bdot_replaced", [])})
    _cyc = [p for p in paved if p["source"] == "osm_cycleway"]
    for p in _cyc:          # the two strips of one way do not edge against each other (paved._edges)
        sib = [q["poly"] for q in _cyc if q is not p and q["id"].rsplit(":", 1)[0] == p["id"].rsplit(":", 1)[0]]
        if sib:
            p["skip_edge"] = shapely.union_all(sib)
    rep["paved_m2_by_source"] = prep
    # house plots (ADR 0114): lawn / driveway / path are paved-area items of their own list (yard life, wear and
    # gate logic keep reading `paved` only)
    plot_plan = getattr(w, "plot_plan", None) or plan_plots(w, rid, blds)
    plot_paved = PLT.paved_items(plot_plan, roads_poly, bpoly, paved)
    pmask = PV.rasterize_polys([p["poly"] for p in paved + plot_paved], hf) & ~rmask
    pz = PV.paved_heights(hf, road_z, rmask, None if path_ids else pmask, overrides)
    PV.match_paving_tile_edges(pz, hf, paved, rmask)
    path_grades = CT.path_grades(hf, paved, path_ids, pz)
    if path_ids:
        pz = np.where(pmask, pz, np.nan)
    if path_grades:
        sub, e0, n0, field = next(iter(path_grades.values()))
        local_grid = SimpleNamespace(z=field, x0=e0, y1=n0)
        polys = [item["poly"] for item in paved if item["id"] in path_grades]
        nodes = PV.rasterize_polys(polys, local_grid) & pmask[sub]
        local_pz = pz[sub]
        local_pz[nodes] = field[nodes]
    shapely.prepare(roads_poly)
    rep["cycleways"] = cyc_rep
    # ADR 0124 r2: the ground of the house plots reads the ROAD height on the nodes of the road footprint (the yards
    # above read the smoothed terrain there). A driveway that comes down from a plot 0.3-0.5 m above the street ended
    # 15-20 cm over the lowered kerb, and the terrain showed under that lip as a wedge of grass (`r16_kerb_0`).
    sidewalk_top = (FU.SurfaceTop([p for p in road_parts if p.mat == "sidewalk_paving"])
                    if any(p.get("join_road") for p in plot_paved) else None)
    mats = {}
    for p in paved:
        mats[p["mat"]] = round(mats.get(p["mat"], 0) + p["poly"].area)
    rep["paved_m2_by_material"] = mats
    log("paved", len(paved), "areas", mats)

    # joint conform: roads + paved
    mask = rmask | pmask
    zjoin = np.where(rmask, road_z, np.where(pmask, pz, -np.inf))
    # grass verge / island strips (road layer, verge_grass only): terrain stays just under them (CF.conform)
    _, vmask = CF.rasterise([p for p in road_parts if p.mat == "verge_grass"], hf)
    _, hmask = CF.rasterise([p for p in road_parts if p.mat != "verge_grass"], hf)
    soft = vmask & ~hmask & ~pmask
    surface_outline = shapely.union_all([roads_poly] + [p["poly"] for p in paved + plot_paved])
    # ADR 0321: soft nodes also stay under the lowest verge surface in their cells (rural ditch creases)
    soft_floor = CF.rasterise_floor([p for p in road_parts if p.mat == "verge_grass"], hf) if soft.any() else None
    zc, dist = CF.conform(hf, zjoin, mask, soft=soft, footprint=surface_outline, soft_floor=soft_floor)
    if soft_floor is not None:
        rep["terrain_soft_floor_lowered_nodes"] = int((soft & (soft_floor - CF.SOFT_UNDER < zjoin - CF.SOFT_UNDER - 0.01)).sum())
    rep["terrain_soft_nodes"] = int(soft.sum())
    # c-p1-s23 (REVIEW s20 gate3-phone P1-2): a walled ramp is a fill, not a span - the ground beside it is not
    # pushed under a soffit (the clamp dug a 1.5 m pit beside the wall end at the ramp toe, g3b_ext34_s1482)
    _wr = getattr(w, "walled_ramp_mask", None)
    zc = CF.clamp_under_decks(zc, deck, deck_mask, thick, mask if _wr is None else (mask | _wr))
    if _wr is not None and _wr.any():
        # ... but never through the ramp surface itself: at the toe the fill meets the ground road and the cone of the
        # conform reached the deck shoulder (-0.003 m at E -386.8 N -104.2); kept CF.TERRAIN_UNDER_WALLED below it
        zc = CF.clamp_under_decks(zc, deck, deck_mask & _wr, CF.TERRAIN_UNDER_WALLED - 0.3, mask)
    zc = CF.tidy(zc, zjoin, mask, dist, smooth_slopes=surface_outline.is_empty)
    # c-p2-s23: ... and never through the face of the retaining walls (CF.level_under_walled)
    _wf = getattr(w, "walled_fill_mask", None)
    if _wf is not None and _wf.any():
        zc, rep["terrain_walled_fill_lowered_nodes"] = CF.level_under_walled(zc, _wf, mask)
    # Explicit park surfaces use lawn-level paving instead of deep yard skirts.
    # Keep all other ground and surfaces on the existing conformance path.
    flush_items = [p for p in paved if p.get("park_flush") is True]
    if flush_items:
        flush_mask = PV.rasterize_polys([p["poly"] for p in flush_items], hf)
        other_mask = PV.rasterize_polys([p["poly"] for p in paved if p.get("park_flush") is not True] +
                                        [p["poly"] for p in plot_paved], hf)
        zc = PV.conform_park_flush(zc, pz, flush_mask, rmask | other_mask | deck_mask)
    bmask = PV.rasterize_polys([b["poly"] for b in blds], hf)
    zc = np.where(bmask & ~mask, np.minimum(zc, sm), zc)        # ground under buildings never above the floor
    if any(o.get("kind") == "terrain_grade" for o in overrides):
        grade_keep = mask | bmask
        for keep in (_wr, _wf):
            if keep is not None:
                grade_keep |= keep
        graded = CF.feather_grades(zc, hf, overrides, grade_keep)
        # A local grade can remove the LiDAR teeth beside an abutment but must respect the span clearance.
        capped = CF.clamp_under_decks(graded, deck, deck_mask, thick, grade_keep)
        zc = np.where(graded != zc, capped, zc)
    for hero in heroes:
        grading = hero["override"].get("foundation_grading")
        if not grading:
            continue
        spec = hero["spec"]
        footprint = shapely.union_all([shapely.Polygon(ring) for ring in spec["footprints"].values()])
        west, south, east, north = footprint.buffer(grading["shoulder_m"]).bounds
        rows, cols = np.ogrid[:hf.z.shape[0], :hf.z.shape[1]]
        e, n = hf.x0 + cols, hf.y1 - rows
        near = (e >= west) & (e <= east) & (n >= south) & (n <= north) & ~mask & ~deck_mask
        r, c = np.where(near)
        zc[r, c] = HBD.foundation_grade(hf.x0 + c, hf.y1 - r, zc[r, c], footprint, spec["anchor"][2], grading)
    wkeep = np.zeros(mask.shape, bool)
    if getattr(w, "water", None) is not None:      # ADR 0210 (opt-in): river / pond bed, shallow banks, shore lip
        zc0 = zc
        zc = w.water.carve(zc, mask, log)
        wkeep = np.abs(np.asarray(zc, float) - np.asarray(zc0, float)) > 1e-3     # bed, banks and shore lip
    from . import rail as RL
    from . import rail_props as RP
    RP.PROTOS.clear()                              # crossing devices are registered only by the rail stage below
    rail_road_z = None
    if getattr(w, "rail", None) is not None:       # ADR 0217 (opt-in): ground levelled under the track bed
        rail_road_z = RL.grid_sampler(road_z, hf, fallback=RL.grid_sampler(zc, hf))
        # ADR 0223 (REVIEW s21 #102 P1-4): every node the water stage carved is kept - the half-disc of the bed
        # conform at a railway-bridge abutment (dk65-03, bridge over the Supraśl) must not refill the river
        zc = w.rail.conform(zc, mask | bmask | wkeep, hf, rail_road_z, log)
        rep["rail_conform_water_kept_nodes"] = int(wkeep.sum())
    # ADR 0214: expressway construction sites (override kind: construction_site) - sand platform + spoil heaps
    bbx = w.region["bbox"]
    sites = CS.plan(overrides, origin, roads_poly, rep, tile=shapely.box(bbx["xmin"] - origin[0], bbx["ymin"] - origin[1],
                                                                       bbx["xmax"] - origin[0], bbx["ymax"] - origin[1]))
    zc, site_mask = CS.shape_terrain(zc, mask | bmask, hf, sites, PV.rasterize_polys, rep)
    if sites:
        log("construction sites", rep["construction_sites"])

    bank = cutting_verge_mask = None
    if wall_ids:
        original = zc
        bank = CT.plane_sampler(original, hf.x0, hf.y1)
        matched_walls = [(i, line) for i, line in FU.retaining_lines(src, origin)
                         if i in wall_ids and line.length > 1.0]
        portals = []
        if matched_walls:
            asphalt = [p for p in road_parts if p.mat.startswith("road_")]
            carriage_floor = CF.rasterise_floor(asphalt, hf)
            surface_levels = np.minimum(np.where(mask, zjoin, original), carriage_floor)
            surface = CT.plane_sampler(surface_levels, hf.x0, hf.y1)
            cutting_lin = FU.Lin(w.buf, surface)
            wall_lines = [cutting_lin.dens(line, 1.0) for _, line in matched_walls]
            protected = bmask | site_mask | wkeep
            zc = CT.grade_wall_toes(original, hf, wall_lines, protected, surface,
                                    carriage_floor=carriage_floor - S.TERRAIN_UNDER_ROAD, paving=mask | deck_mask)
            if lower_roads:
                lower_mask = PV.rasterize_polys(lower_roads, hf)
                lower_floor = np.where(lower_mask, carriage_floor - S.TERRAIN_UNDER_ROAD, np.inf)
                zc = CT.grade_lower_road(zc, lower_floor, protected, mask | deck_mask)
            portal_stats = {}
            for portal in (p for o in cuttings for p in o.get("portals", [])):
                ways = {f"w{way}" for way in portal["lower_osm_ways"]}
                chains = {c.id for c in w.net.chains if any(e.split(":", 1)[0] in ways for e, _ in c.edges)}
                side_prefixes = tuple(c + ":" for c in chains)
                polygon = shapely.Polygon(portal["polygon_en"])
                portals.append(polygon)
                zc, changed = CT.grade_portal(
                    zc, hf, polygon, [p for p in asphalt if p.src in chains],
                    [p for p in road_parts if p.src.startswith(side_prefixes)
                     and p.mat in ("verge_grass", "shoulder_gravel")],
                    protected, S.TERRAIN_UNDER_ROAD,
                )
                portal_stats[portal["id"]] = changed
            ground = CT.plane_sampler(zc, hf.x0, hf.y1)
            toe_vertices = CT.fit_wall_verges(
                w.buf.parts, shapely.union_all([line for _, line in matched_walls]), ground)
            bank_join = shapely.union_all([shapely.Polygon(ring) for o in cuttings for ring in o.get("bank_joins_en", [])])
            bank_stations = 0
            if not bank_join.is_empty:
                lower_chains = {c.id for c in w.net.chains if any(e in lower_edges for e, _ in c.edges)}
                lower_asphalt = PV.road_footprint_polygon(
                    [p for p in asphalt if p.src in lower_chains], bounds=bank_join.bounds)
                bank_stations = CT.join_upper_batters(road_parts, bank_join, ground, lower_asphalt)
        cutting_lowered = zc < original - 0.001
        cutting_verge_mask = cutting_lowered | PV.rasterize_polys(portals, hf) if portals else cutting_lowered
        rep["road_cutting"] = {"wall_lines": len(matched_walls), "paved_parts": sorted(path_grades),
                               "terrain_nodes_lowered": int(cutting_lowered.sum())}
        if matched_walls:
            rep["road_cutting"].update(portal_nodes=portal_stats, wall_toe_vertices=toe_vertices,
                                       bank_join_stations=bank_stations)
        unmatched_ways = sorted(wall_ids.difference(i for i, _ in matched_walls))
        if unmatched_ways:
            rep["road_cutting"]["unmatched_ways"] = unmatched_ways

    if foundation is not None:
        keep = mask | deck_mask | site_mask | wkeep
        for wall_mask in (_wr, _wf):
            if wall_mask is not None:
                keep |= wall_mask
        graded = foundation.apply(zc, hf, keep)
        rep["foundation_grade"] = {"lowered_nodes": int(np.count_nonzero(graded < zc)),
                                   "max_cut_m": round(float(np.max(zc - graded)), 3)}
        zc = graded

    # The cycle-path batter toe follows the finished ground mesh, while the pavement follows pz.
    occupied = shapely.union_all([surface_outline, bpoly]) if any(p["mat"] in PV.CYCLE_EDGED for p in paved) else None
    if occupied is not None:
        shapely.prepare(occupied)
    yard_top = FU.SurfaceTop(road_parts) if any(p.get("yard_join") for p in paved) else None
    PV.build_meshes(w.buf, paved, np.where(np.isfinite(pz), pz, sm), hf, walls=bpoly.boundary, roads_poly=roads_poly,
                    ground=zc, occupied=occupied, grades=path_grades, road_surface=yard_top)
    if ground_cycleways:
        CY.paint(w.buf, ground_cycleways, PV.road_footprint_polygon([p for p in road_parts if p.mat.startswith("road_")]), cyc_rep)
    if cutting_bridges:
        cyc_rep["cutting_bridges"] = CY.build_cutting_bridges(w.buf, cutting_bridges, hf.sample)
    log("cycleways", {k: v for k, v in cyc_rep.items() if k != "bdot_replaced"})
    plot_grid = np.where(np.isfinite(pz), pz, np.where(rmask, road_z, sm))
    PV.build_meshes(w.buf, plot_paved, plot_grid, hf,
                    walls=bpoly.boundary, roads_poly=roads_poly, road_surface=sidewalk_top)
    zsurf_g = np.where(mask, zjoin, zc)

    def zsurf(e, n):
        return PV.bilinear(zsurf_g, hf, np.asarray(e, float), np.asarray(n, float))

    KP.build(w.buf, rid, w.origin, overrides, zsurf, rep)
    KM.build(w.buf, rid, w.origin, overrides, zsurf, rep)
    KF.build(w.buf, rid, w.origin, overrides, zsurf, rep)
    TYR.build(w.buf, rid, w.origin, overrides, zsurf, rep)   # ADR 0320: Plac Czarnieckiego, Tykocin

    def zground(e, n):
        return CH.sample_surface(zc, hf.x0, hf.y1, e, n)

    # terrain collider (RegionImporter: the 4 m terrain_lod2 grid of terrain_mesh.chunks, min-filtered next to roads):
    # a pole on a verge must not stand above it either (3 lamps hung 0.30 m over it at the 1 m conformed terrain)
    z4 = CH.lod_grid(zc, mask, 4)

    def zcollider(e, n):
        return CH.sample_surface(z4, hf.x0, hf.y1, e, n, step=4)

    def zground_col(e, n):
        return np.minimum(zground(e, n), zcollider(e, n))

    # authored plantings (hedges traced from the orthophoto, kerb-enclosed islands filled to the kerb top; r6 W-N12)
    def deck_at(e, n):
        i, j = int(round(e - hf.x0)), int(round(hf.y1 - n))
        return bool(0 <= j < deck_mask.shape[0] and 0 <= i < deck_mask.shape[1] and deck_mask[j, i])
    plant_blocked = PT.build(w.buf, overrides, origin, roads_poly, road_parts, zground, deck_at, rep)
    if rep.get("plantings", {}).get("hedges") or rep.get("plantings", {}).get("islands"):
        log("plantings", {k: v for k, v in rep["plantings"].items() if k != "islands"})
    # OSM barrier=hedge (fence hedges, gaps at gates); none in tile C
    PT.osm_hedges(w.buf, src, origin, roads_poly, zground, rep)

    # furniture
    has_signals = any(j.signalized for j in w.junctions) or any(o.get("kind") == G3.KIND_SIGNAL for o in overrides)
    signal_road = FU.SurfaceTop([p for p in road_parts if p.mat.startswith("road_")]) if has_signals else None
    walk_bdot = {"bdot:" + f["id"] for f in src["bdot10k"].get("OT_SKRP_L", [])
                 if f["props"].get("rodzaj") != "droga dla rowerów"}
    sidewalk = FU.SurfaceTop([
        p for p in w.buf.parts if p.mat.startswith("sidewalk_")
        or (p.mat == "path_asphalt" and
            (p.layer == "road" or p.src.split("#", 1)[0] in walk_bdot or ":foot#" in p.src))
    ])
    pl = FU.Placer(zsurf, zground_col, surf=FU.SurfaceTop(w.buf.parts),
                   col=FU.SurfaceTop(w.buf.parts, collision=True), zvis=zground, road_surface=signal_road,
                   sidewalk_surface=sidewalk)
    from .priority_sites import PrioritySites
    road_triangles = [part.V[part.T, :2] for part in w.buf.parts
                      if part.layer in ("road", "bridge") and part.mat.startswith(("road_", "apron_"))]
    roads = shapely.STRtree(shapely.polygons(np.concatenate(road_triangles)) if road_triangles else [])
    pl.priority = PrioritySites(roads, w.junctions, w.gore_plan.islands, w.ctx["points"], overrides)
    codes, boards = set(), {}
    frep = {}
    attrs = {e["id"]: e["attrs"] for e in graph["edges"]}
    FU.signals(pl, w.net, w.junctions, frep)
    FU.junction_signs(pl, w.net, w.junctions, w.ctx["points"], frep, codes)
    FU.speed_signs(pl, w.net, frep, codes)
    FU.crossing_signs(pl, w.net, w.ctx["points"], frep, codes)
    FU.direction_boards(pl, w.net, attrs, frep, boards)
    SR.osm_signs(pl, w.net, src, origin, w.junctions, frep, codes)
    LS.limit_signs(pl, w.net, attrs, frep, codes)                # ADR 0307: B-16 / B-18 before limited structures
    SR.roundabout_signs(pl, w.net, w.junctions, attrs, frep, codes, boards, src=src, origin=origin)
    LM.build(pl, w.net, graph, overrides, origin, boards, frep)
    SR.drop_rule_diagrams_near_gantries(pl, boards, frep)       # ADR 0236: the authored portal replaces the rule E-1
    FU.misc_points(pl, w.net, src, origin, frep, codes, overrides)
    if getattr(w, "rail", None) is not None:       # ADR 0217: G-3 / G-4 crosses, barriers, signals of level crossings
        RP.place(pl, w.rail, rail_road_z, frep, net=w.net, codes=codes)     # + ADR 0268 approach signs / posts
    FU.lamps(pl, w.net, src["osm"]["nodes"], origin, frep, overrides)
    FU.bridge_median_lamps(pl, w.net, frep)          # ADR 0123: twin-arm lamps between the decks (bridge_style `lamps`)
    lin = FU.Lin(w.buf, zsurf)
    # authored fences of hero buildings replace the generic panel fence of the same OSM way (ADR 0070 r3)
    mg_kits = MG.plan(overrides)                 # ADR 0189: brick gate kits; the rule fence is cut at their walls
    decks = [p for p in w.buf.parts if p.layer == "bridge" and p.mat.startswith("road_")]
    cutting_carriageway = (FU.SurfaceTop([p for p in road_parts if p.mat.startswith("road_")] + decks,
                                       layers=("road", "bridge")) if wall_ids else None)
    FU.fences(lin, src, origin, shapely.union_all([roads_poly] + HBD.fence_cut(heroes) + MG.fence_cut(mg_kits)), frep,
              styles=FU.fence_styles(overrides), net=w.net, decks=decks, cutting_walls=wall_ids,
              bank=bank, overrides=overrides, cutting_ground=zground, cutting_carriageway=cutting_carriageway)
    CS.fences(lin, sites, roads_poly, rep)          # ADR 0214: temporary site fence facing the road
    def znat(e, n):                              # natural ground (NMT, decks removed): embankment height
        return PV.bilinear(hf.z, hf, np.asarray(e, float), np.asarray(n, float))
    FU.guardrails(lin, w.net, znat, frep)
    from . import built_up as _BU               # ADR 0324: U-1a guide posts on rural sections of numbered roads
    from . import guide_posts as GP
    GP.place(pl, w.net, _BU.zone_for(w.net, src, origin), frep,
             rails=[r["P"] for r in (getattr(lin, "rail_runs", None) or [])])
    log("guide posts U-1a", frep.get("guide_posts_u1a"))
    FU.noise_barriers(lin, src, origin, roads_poly, frep, overrides, pl=pl, net=w.net,       # ADR 0300: deck lanes
                      decks=[p for p in w.buf.parts if p.layer == "bridge" and p.mat.startswith("road_")])
    FU.power_lines(lin, src, origin, frep, pl=pl, roads_poly=roads_poly)
    GT.build(pl, lin, w.net, graph, overrides, roads_poly, bpoly, origin, frep, paved=paved)
    DY.apply(pl, overrides, origin, None, frep)                 # authored depot yards (override kind: depot_yard)
    pl.items.extend(facade_signs)
    hero_tris = HD.apply(w, depots, pl, log)
    rep["hero_depots"] = w.stats.get("hero_depots", {})
    from roads import build_world as BW
    try:
        route_P = BW.route_polyline(rid, w)[0]
    except Exception as e:                      # no candidate route for this region: no corridor
        log("life: no start route", e)
        route_P = None
    park_polys = [PV._poly_local(a["geometry"]["coordinates"], w.origin) for a in src["osm"]["areas"]
                  if a["tags"].get("amenity") == "parking" and a["geometry"]["type"] == "Polygon"]
    park_polys += [PV._poly_local(f["geometry"]["coordinates"], w.origin) for f in src["bdot10k"]["OT_KUKO_A"]
                   if f["props"].get("rodzaj") == "parking" and f["geometry"]["type"] == "Polygon"]
    carriage = PV.road_footprint_polygon([p for p in road_parts if p.mat.startswith("road_")])
    # A truck manoeuvring apron is drivable but does not offer space for parking or yard props.
    prop_areas = [p for p in paved if not p.get("keep_clear")]
    LF.place(pl, docks, prop_areas, blds, roads_poly, bpoly, route_P, frep, buf=w.buf, zsurf=zsurf, park_polys=park_polys,
             no_parking=DY.no_parking(overrides, origin) + GT.no_parking(frep), authored_trailers=DY.dock_trailers(overrides),
             tyre_keep_off=roads_poly.buffer(0.5) if any(o.get("kind") == "life_rules" and o.get("tyre_scrub_off_roads")
                                                           for o in overrides) else None,   # ADR 0179
             parking_ways=src["osm"].get("parking_ways"), origin=origin, carriage=carriage)
    RWP.build(w.buf, overrides, zsurf, frep)                    # runway paint on an authored paved area (ADR 0196)
    FR.place_cars(pl, brep.get("frontage_props"), frep)         # display vehicles of authored frontages (ADR 0129)
    YW.apply(w.buf, overrides, origin, docks, paved, roads_poly, zsurf, frep)     # authored yard wear (ADR 0071 r11)
    FD.apply(w, pl, roads_poly, bpoly, paved, park_polys, route_P, frep, log, overrides=overrides, deck_at=deck_at)   # Fab Megascans (ADR 0084)
    G3.build(pl, w.net, graph, overrides, origin, boards, frep, carriage=carriage,   # ADR 0125 gate 3 signs
             islands=[i for i in getattr(getattr(w, "gore_plan", None), "islands", []) if i.built])   # ADR 0128
    if mg_kits:
        MG.build(pl, mg_kits, boards, frep, carriage=carriage)
    FU.clear_carriageway(pl, carriage, zsurf, frep)
    pl.refit_moved_signal_masts()
    FU.clear_narrow_islands(pl, w.buf.parts, w.net, frep)        # ADR 0093: no lamp on a separation < ~2 m
    FU.clear_under_decks(pl, w.buf.parts, frep)
    FU.clear_level_carriageways(pl, w.buf.parts, frep)
    pl.refit_moved_signal_masts()
    pl.refit_sign_clearance()
    pl.priority.verify(pl.items)
    frep["priority_dropped"] = pl.priority.dropped
    FU.lamp_rows(pl, w.buf.parts, pipeline.REGIONS / rid / "lamp_rows.json", frep)   # ADR 0133: authored rows
    CB.apply(pl, overrides, origin, frep)                        # ADR 0183: authored rows of chain posts
    frep["poles_reseated"] = pl.reseated
    frep["low_props_vis_ground"] = True
    frep["pole_footing_steps"] = {"count": len(pl.seat_log), "max_m": max([r["step_m"] for r in pl.seat_log], default=0.0),
                                  "worst": sorted(pl.seat_log, key=lambda r: -r["step_m"])[:20]}
    SR.route_audit(pl.items, route_P, w.net, w.junctions, frep)
    rep["furniture"] = frep
    log("furniture", {k: v for k, v in frep.items() if k not in ("junction_signs", "guardrail_runs")})

    # house plots (ADR 0107 / 0114): fences, gates and garden as chunk geometry in one material (`plot_kit`)
    def zplot(q):
        return float(np.asarray(zsurf(np.array([q[0]]), np.array([q[1]]))).ravel()[0])

    def zgarden(q):
        return float(zground(*q))

    def zpaving(q):
        return float(PV.bilinear(plot_grid, hf, *q)) + S.PAVED_LIFT

    # ADR 0163 (G7): front hedges / shrub strips and broadleaf garden trees of the house plots are planned and meshed
    # by streetscape.plantings; KAMION_GARDENS_0163=0 reproduces the world without them (baseline ablation only)
    gardens_0163 = os.environ.get("KAMION_GARDENS_0163", "1") != "0"
    plot_plan.pop("front_green", None)
    plot_plan.pop("garden_trees", None)
    if gardens_0163:
        PT.plan_house_greenery(plot_plan, rep)
    plots = PLT.build(w.buf, plot_plan, zplot, FU.SurfaceTop([p_ for p_ in w.buf.parts if p_.layer == "road"]), rep,
                      items=pl.items, driveway_carriage=carriage, plant_zf=zgarden, paving_zf=zpaving)
    if gardens_0163:
        PT.front_gardens(w.buf, plot_plan, zgarden, rep, half=float(w.region["bbox"]["width_m"]) / 2)
        log("garden fronts", {k: v for k, v in rep["garden_fronts"].items() if k != "list"})
    log("plots", {k: v for k, v in rep["plots"].items() if k != "list"})

    # vegetation
    blocked = ndimage.binary_dilation(mask | bmask, iterations=3)
    if plots["keepout"]:
        blocked |= PV.rasterize_polys(plots["keepout"], hf)
    if plant_blocked:
        blocked |= PV.rasterize_polys(plant_blocked, hf)
    hero_keepout = HBD.keepout(heroes)
    if hero_keepout:
        blocked |= PV.rasterize_polys(hero_keepout, hf)
    if getattr(w, "water", None) is not None:      # ADR 0210: no trees in the water
        blocked |= w.water.blocked()
    if getattr(w, "rail", None) is not None:       # ADR 0217: no trees on the track bed / in the clearance
        blocked |= w.rail.blocked(hf)
    blocked |= site_mask                          # ADR 0214: no trees on a construction site
    saplings = [o for o in overrides if o.get("kind") == "tree_groups"
                and o.get("crown_model") in PT.ROADSIDE_SAPLING_MODELS]
    if saplings:
        points = shapely.MultiPoint([q[:2] for o in saplings for q in o["points_en"]])
        bounds = points.buffer(2).bounds
        hard_road = PV.road_footprint_polygon([p for p in road_parts if p.mat != "verge_grass"], bounds)
        hard_surface = shapely.union_all([hard_road, bpoly, *plant_blocked,
                                         *(p["poly"] for p in paved + plot_paved)])
        occupied = shapely.MultiPoint([(p["e"], p["n"]) for p in pl.items])
        overrides = PT.plan_staked_trees(overrides, hard_surface, carriage, occupied, deck_at, rep)
    vrep = {}
    tree_rows = TRW.region_plan(rid, overrides, src, graph, origin)     # ADR 0222: None unless the region opts in
    # ADR 0334: baulk / fallow plants of the field mosaic on rural tiles only (BDOT grassland inside Białystok = lawns
    # and waste ground, not strip farms)
    # ADR 0339: canopy height model of the tile (GUGiK NMPT - NMT, Data/Regions/<id>/forest_chm.png); None without it
    # (KAMION_FOREST_CHM=0: the class rule on such a tile - baseline for before / after renders and budgets only)
    chm = FCH.load(rid, origin) if os.environ.get("KAMION_FOREST_CHM", "1") != "0" else None
    if chm is not None:
        log("forest chm", chm.meta["stats"])
    trees, forests = VG.place(src, origin, hf, zc, blocked, vrep, overrides, hard=mask | bmask, tree_rows=tree_rows,
                              field_plants_on=not str(rid).startswith("bialystok-"), chm=chm)
    forest_mix = vrep.pop("_forest_mix")
    crown_bands = vrep.pop("_forest_crown_bands")
    forest_cleared = vrep.pop("_forest_cleared", [])
    rep["vegetation"] = vrep
    log("trees", vrep["trees"])
    # forest HLOD cells (canopy + edge walls) replacing far stands
    no_forest = shapely.union_all([roads_poly, bpoly] + [p["poly"] for p in paved] + [s_["poly"] for s_ in sites]).buffer(2.5)
    half = w.region["bbox"]["width_m"] / 2
    match_wall_height = any(o.get("kind") == "forest_hlod_match_wall_height" for o in overrides)
    hlod = FH.build(trees, forest_mix, no_forest, zground, half, vrep, chm=chm, crown_bands=crown_bands,
                    match_wall_height=match_wall_height)
    log("forest hlod", vrep["forest_hlod"])
    col = VG.ground_masks(src, origin, hf, dist, forests, forest_cleared, report=vrep)
    col = PLT.lawn_mask(col, plots["lawns"], hf, PV.rasterize_polys)     # no grit strip around the lawns (ADR 0114)
    col = CS.ground_colour(col, site_mask, hf, sites, PV.rasterize_polys)   # ADR 0214: sand on construction sites
    col = VG.authored_bare_ground(col, hf, origin, overrides, mask | bmask)
    VG.authored_meadow(col, hf, origin, overrides, mask | bmask | deck_mask | site_mask | wkeep)
    barn_cards = []
    if rural_walls:
        from . import barn_yards as BY
        paint, barn_cards, barn_rep = BY.plan_region(rural_walls, w.region, src, origin, roads_poly,
                                                     blds, paved, plot_paved, plot_plan["plots"], sites)
        barn_rep.update(BY.paint_ground(col, hf, paint, mask | bmask | deck_mask | site_mask | wkeep))
        rep["barn_yards"] = barn_rep
    trees = VG.oak_share(trees, vrep)     # ADR 0352: oaks among the mature roadside / field lindens and maples
    log("oak share", vrep["oak_share"])
    # ADR 0132: grown garden trees of the house plots (orthophoto crowns) join the tree instances - same prototypes,
    # LODs and impostors as every street tree; none closer than 2.5 m to a tree the region already has there
    ptrees = plots.get("trees") or []
    lib = []
    if ptrees and trees:
        from scipy.spatial import cKDTree
        kd = cKDTree(np.array([[t_["e"], t_["n"]] for t_ in trees]))
        dd, _ = kd.query(np.array([[t_["e"], t_["n"]] for t_ in ptrees]))
        ptrees = [t_ for t_, d_ in zip(ptrees, dd) if d_ >= 2.5]
    if gardens_0163:
        mg_conifers = MG.conifers(mg_kits)
        if mg_conifers:
            plot_plan.setdefault("garden_trees", []).extend(mg_conifers)
        PT.garden_trees(w.buf, plot_plan, zgarden, rep, half=float(w.region["bbox"]["width_m"]) / 2, region_trees=trees)
        log("garden trees", {k: v for k, v in rep["garden_trees"].items() if k not in ("list", "conifers", "library_instances")})
        ptrees = VG.garden_canopies(ptrees, plot_plan, rep)
        lib = rep["garden_trees"].pop("library_instances", [])      # ADR 0308: High-tier library crowns of the gardens
        rep["garden_trees"]["library_instances"] = len(lib)
        ptrees = ptrees + lib
    if any(o.get("kind") == "tree_groups" and o.get("form") == "kit" for o in overrides or []):     # ADR 0186
        PT.authored_trees(w.buf, overrides, zgarden, rep, half=float(w.region["bbox"]["width_m"]) / 2)
        log("authored trees", {k: v for k, v in rep["authored_trees"].items() if k != "list"})
    # ADR 0163 counts legacy plot instances; ADR 0308 library crowns have
    # their own garden_trees counter and must not masquerade as old pines.
    rep["plots"]["inst_trees_kept"] = len(ptrees) - len(lib)
    for t_ in ptrees:
        vrep["trees"][t_["p"]] = vrep["trees"].get(t_["p"], 0) + 1
    wtrees = []
    if getattr(w, "water", None) is not None:      # ADR 0213: reed belt ribbons + willow / alder scrub on the banks
        from . import water_banks as WB      # ADR 0321: + footways / promenades (no reed card over a walk)
        bank_keep = shapely.union_all([shapely.union_all([roads_poly, bpoly] + [p_["poly"] for p_ in paved]).buffer(1.0),
                                       WB.walk_polys(rid, w.origin)])
        wtrees = w.water.bank_vegetation(w.buf, zground, bank_keep, trees + ptrees, blocked, rep, log)
        for t_ in wtrees:
            vrep["trees"][t_["p"]] = vrep["trees"].get(t_["p"], 0) + 1
    # ADR 0308: no crown below cab height over the carriageway (rule trees, rows, garden and bank trees alike)
    def _free(P):       # ADR 0347: a shifted tree may only land on a cell that is not road / paved / building
        i_ = np.clip(np.rint(P[:, 0] - hf.x0).astype(int), 0, blocked.shape[1] - 1)
        j_ = np.clip(np.rint(hf.y1 - P[:, 1]).astype(int), 0, blocked.shape[0] - 1)
        return ~blocked[j_, i_]
    cleared = VG.road_clearance(trees + ptrees + wtrees, carriage, rep, free_fn=_free)
    log("road clearance", rep["road_clearance"])
    # ADR 0346: round straw / silage bales on rural fields of the ADR 0334 mosaic (deterministic, rural tiles only)
    from . import field_bales as FB
    bales = FB.place(src, origin, hf, zc, blocked, rep, trees=cleared,
                     enabled=not str(rid).startswith("bialystok-"))
    if bales:
        log("field bales", rep["field_bales"])
    instances = pl.items + cleared + bales
    hero_tris = {**hero_tris, **HBD.apply(w.buf, heroes, instances, rep, log)}      # depot halls + hero buildings
    if heroes or rep.get("hero_buildings", {}).get("stale"):
        log("hero buildings", {k: [x["id"] for x in v] for k, v in rep["hero_buildings"].items()})
    return {"zc": zc, "dist": dist, "mask": mask, "rmask": rmask, "col": col, "instances": instances,
            "codes": codes, "boards": boards, "report": rep, "docks": docks, "carriage": carriage, "paved": paved,
            "forest_hlod": hlod, "hero_tris": hero_tris, "barn_cards": barn_cards,
            "cutting_carriageway": cutting_carriageway, "cutting_verge_mask": cutting_verge_mask}
