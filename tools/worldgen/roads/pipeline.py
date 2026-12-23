"""Road + terrain generation pipeline (in-memory). The CLI and the exporters live in build_world.py."""

from __future__ import annotations

import json
from dataclasses import dataclass, field
from pathlib import Path

import numpy as np
import yaml

from . import compact_roundabout as CR
from . import gores as GO
from . import junctions as J
from . import meshing as M
from . import network as Nw
from . import profile as P
from . import seam_p2a as SP
from . import seam_taper as ST

REPO = Path(__file__).resolve().parents[3]
REGIONS = REPO / "Data" / "Regions"


@dataclass
class World:
    region: dict
    origin: tuple
    net: Nw.Network
    junctions: list
    hf: P.Heightfield
    ctx: dict
    buf: M.MeshBuf
    profiles: dict
    stats: dict = field(default_factory=dict)
    bridges: list = field(default_factory=list)


def load_region(region_id: str) -> dict:
    d = REGIONS / region_id
    return yaml.safe_load((d / "region.yaml").read_text(encoding="utf-8"))


def load_overrides(region_id: str) -> list:
    p = REGIONS / region_id / "overrides.yaml"
    if not p.exists():
        return []
    data = yaml.safe_load(p.read_text(encoding="utf-8")) or {}
    return generated_overrides(region_id) + (data.get("overrides", []) or [])


def generated_overrides(region_id: str) -> list[dict]:
    """Override entries written by a tool from data (knyszyn-look-s23), in the order of GENERATED_OVERRIDES:
    overrides.class_fixes.json (qa/class_fixes_data.py: class of OSM-only footprints, pitched roofs with a measured
    LoD2 rise), overrides.ortho_roofs.json (qa/roof_tones_ortho.py: roof tones read off the orthophoto),
    overrides.ortho_lanes.json (ADR 0301), overrides.ortho_sidewalks.json (ADR 0349). They come
    BEFORE the hand-authored entries of overrides.yaml, so for the same target the authored `set` wins
    (buildings_mesh.target_sets merges in order). No file = no entries."""
    out = []
    for name in GENERATED_OVERRIDES:
        p = REGIONS / region_id / name
        if p.exists():
            out += json.loads(p.read_text(encoding="utf-8")).get("overrides", []) or []
    return out


GENERATED_OVERRIDES = ("overrides.class_fixes.json", "overrides.ortho_roofs.json",
                      "overrides.ortho_lanes.json",   # ADR 0301: qa/ortho_lane_fit.py (one-way lane layouts)
                      "overrides.ortho_sidewalks.json")   # ADR 0349: qa/ortho_sidewalks.py (sidewalks at the kerb)


def effective_graph(region_id: str, graph: dict | None = None, applied: list | None = None,
                    stale: list | None = None) -> dict:
    """roads.graph.json with the graph-level authored overrides applied (ADR 0274 `carriageway_split`): the graph the
    network is built from. Route search and anything else that walks graph edges next to the generated network uses
    this one, so its nodes and edge geometry match the chains. The one loader for every such reader (ADR 0274
    "Czytniki grafu"); `applied` / `stale` (optional lists) receive the override ids, so a reader can report them."""
    from . import carriageway_split as CS
    graph = graph or json.loads((REGIONS / region_id / "roads.graph.json").read_text(encoding="utf-8"))
    return CS.apply(graph, load_overrides(region_id), [] if applied is None else applied, [] if stale is None else stale)


def ctx_local(ctx, origin):
    ox, oy = origin
    pts = [dict(p, e=p["x"] - ox, n=p["y"] - oy) for p in ctx["points"]]
    from shapely.geometry import LineString
    foot = [LineString(np.array(f["geometry"]) - np.array([ox, oy])) for f in ctx["footways"]]
    return pts, foot


def _authored_paved_polygon(override, origin):
    """Place an authored paved footprint in local coordinates, including voids."""
    from shapely.geometry import Polygon
    offset = np.asarray(origin, float)
    return Polygon(np.asarray(override["polygon_epsg2180"], float) - offset,
                   [np.asarray(h, float) - offset for h in override.get("holes_epsg2180", [])])


def build_network(region_id: str, graph: dict | None = None, seam_taper: bool = True, seam_built: bool = False):
    """The road network with its final centre lines and widths (before sides, junctions and heights): graph +
    overrides + width tapers + fork alignment + width transitions towards the neighbouring tiles (ADR 0275). Shared by build() and scripts/export-route.py, so the start route
    is laid on the lanes the generator builds, not on the raw OSM axes (ADR 0076)."""
    region = load_region(region_id)
    origin = (region["origin"]["x"], region["origin"]["y"])
    rdir = REGIONS / region_id
    graph = graph or json.loads((rdir / "roads.graph.json").read_text(encoding="utf-8"))
    overrides = load_overrides(region_id)
    net = Nw.load(graph, origin, overrides)
    stats = {"fork_tapers": [], "fork_shifts": [], "fork_abreast": []}
    Nw.taper_forks(net, stats["fork_tapers"])
    Nw.align_forks(net, stats["fork_shifts"])       # lane continuity at diverges / merges (ADR 0074)
    Nw.abreast_forks(net, stats["fork_abreast"])    # lane gain / drop merges laid side by side (ADR 0076)
    # ADR 0275: a road whose authored width differs across a tile seam gets half of an S-curve on each side (the
    # neighbours' graph + overrides are read from Data/Regions, their nominal section computed with this code)
    # seam_built (wada 3, helium-przeglad-szerokosci-s25): True tylko przy przebudowie CZĘŚCI kafli — wtedy sąsiad
    # spoza fali trzyma swój zbudowany GLB i trzeba do niego dojechać przejściem (roads_qa.json). Przy pełnej fali
    # (wszystkie kafle bieżącym kodem) zostaje False: obie strony liczą nominal i szew wychodzi symetryczny (ADR 0275).
    net.seam_tapers = ST.plan_region(net, region_id, use_built=seam_built) if seam_taper else []
    stats["seam_tapers"] = ST.apply_widths(net, net.seam_tapers)
    # wada 3 (helium-przeglad-szerokosci-s25): record the BUILT width at every seam end, so a neighbour rebuilt
    # later tapers towards this build instead of a nominal recomputed with different code
    stats["seam_ends"] = ST.built_ends(net) if seam_taper else []
    # helium-przeglad-szerokosci2-s25: hash of the inputs that produced seam_ends, so a reader can reject a stale
    # roads_qa.json instead of tapering towards widths built from different graph/overrides
    stats["seam_ends_input_hash"] = ST.seam_inputs_hash(rdir) if seam_taper else None
    return net, graph, overrides, stats


def build(region_id: str, built_up: bool = True, hf: P.Heightfield | None = None, side_edit=None,
          collision: bool = True, seam_built: bool = False) -> World:
    """collision=False skips the coarse collision ribbons / patches (layer 'collision' only): pass 1 of build_world
    reads only the road / bridge layers (ADR 0281 K1a)."""
    region = load_region(region_id)
    origin = (region["origin"]["x"], region["origin"]["y"])
    rdir = REGIONS / region_id
    ctx = json.loads((rdir / "generated" / "osm_context.json").read_text(encoding="utf-8"))
    terrain_meta = json.loads((rdir / "terrain.json").read_text(encoding="utf-8"))
    net, graph, overrides, net_stats = build_network(region_id, seam_built=seam_built)
    net.region_id = region_id
    net.authored = overrides                         # painted_zone etc. read by the marking stage (ADR 0093)
    from shapely.geometry import LineString as _LS
    net.foot_lines = [(_LS(np.array(f["geometry"]) - np.array(origin)), f["highway"]) for f in ctx["footways"]
                      if len(f["geometry"]) >= 2]      # which way crosses at a crossing node: P-10 or P-11
    M.BRIDGE_STYLES.clear()
    for o in overrides:
        if o.get("kind") == "bridge_style":
            ways = {str(e["id"]).split(":")[0].lstrip("w") for e in graph["edges"]}
            hit = [w for w in o["target"]["osm_way"] if str(w) in ways]
            for wid in hit:
                M.BRIDGE_STYLES[str(wid)] = o["set"]
            if hit:
                net.overrides_applied.append({"id": o["id"], "targets": [f"w{w}" for w in hit]})
            else:
                net.overrides_stale.append(o["id"])
    pts, foot = ctx_local(ctx, origin)
    # walkways that make a road "urban" (kerbed): OSM footway/cycleway + BDOT10k paved paths (not forest paths); paved
    # yards (BDOT10k plac, parking, authored paved_area) flatten the kerb of a service road. One definition with the
    # nominal seam sides (seams-side-s24) and qa.seams: roads.seam_taper.side_inputs
    from shapely.geometry import LineString
    ss = rdir / "generated" / "streetscape_sources.json"
    src = json.loads(ss.read_text(encoding="utf-8")) if ss.exists() else None
    foot, walk, yards = ST.side_inputs(ctx, src, overrides, origin)
    # ADR 0188: cycle tracks (OSM) planned once on the network; markings (P-11 + red crossing), the kerb drops of
    # build_world and the streetscape stage (surfaces, paint) all read net.cycle_items
    from streetscape import cycleways as CY
    net.cycle_report = {}
    net.cycle_items = CY.plan(CY.load(region_id), origin, overrides,
                              src["bdot10k"]["OT_SKRP_L"] if ss.exists() else [],
                              [LineString(c.line.p) for c in net.chains], net.cycle_report)
    net.overrides_stale += net.cycle_report.get("overrides_stale", [])
    Nw.assign_sides(net, foot, built_up=built_up, walkways=walk, yards=yards)
    ST.apply_shoulders(net, net.seam_tapers)         # ADR 0275: shoulder widths (ADR 0272 codes) follow the transitions
    juncs = J.build_junctions(net, pts)
    # seams-fix-s23: the rest of a neighbour's P-2a junction approach that the seam cut (markings read net.seam_p2a)
    net.seam_p2a = SP.plan(net, region_id)
    net_stats["seam_p2a"] = [{"chain": k[0], "end": k[1], "solid_m": v} for k, v in sorted(net.seam_p2a.items())]
    # second pass now that the junction trims are known: side profiles beside another carriageway are checked
    # right up to the junction patch (ADR 0076: verge / kerb of one branch on the lane of the other)
    Nw.assign_sides(net, foot, built_up=built_up, walkways=walk, yards=yards, trims=True)
    # seams-side-s24: the side kind at a seam end agreed with the neighbour (both tiles compute both nominal ends from
    # the data in git with the same code and impose the higher-ranked profile on their own end)
    net.seam_sides = ST.plan_sides_region(region_id) if built_up else []
    net_stats["seam_sides"] = ST.apply_sides(net, net.seam_sides)
    net_stats["seam_shoulders"] = ST.apply_shoulders(net, net.seam_tapers)
    hf = hf or P.load_heightfield(terrain_meta, REPO, origin)
    ties_f = rdir / "profile_ties.json"            # ADR 0146: authored profile ties (authored_override, own file)
    net.profile_ties = json.loads(ties_f.read_text(encoding="utf-8")).get("ties", []) if ties_f.exists() else []
    prof = P.build_profiles(net, hf, net.profile_ties)
    prof["walled_ramps"] = P.mark_walled_ramps(net, hf)
    # gaps between carriageways: island only where OSM / the orthophoto says so, otherwise paved (ADR 0077)
    gore_plan = GO.plan(net, juncs, overrides, origin)
    CR.plan_islands(net, juncs, gore_plan)           # ADR 0218 5c: splitter islands of compact roundabouts
    net.overrides_applied += gore_plan.overrides_applied
    net.overrides_stale += gore_plan.overrides_stale
    net.kerb_landings = [i.kerb_drop for i in gore_plan.islands if i.kerb_drop and len(i.kerb_drop.landings)]
    for override in overrides:
        if override.get("kind") != "yard_kerb_drop":
            continue
        # Reuse the ribbon and corner grading pass for both visual and collision strips.
        points = np.asarray(override["landings_epsg2180"], dtype=float) - origin
        delta = points[-1] - points[0]
        length = np.linalg.norm(delta)
        if not np.isfinite(points).all() or length < 1:
            raise ValueError(f"Invalid yard kerb extent: {override['id']}")
        net.kerb_landings.append(GO.IslandKerbDrop(
            center=(points[0] + points[-1]) / 2, axis=delta / length,
            half_width=length / 2 + 1.5, ramp=1.3, height=0.01,
            landings=points, landing_radius=2.8))  # WORKING_VALUE, metres

    buf = M.MeshBuf()
    stats = {"patch": {}}
    if side_edit is not None:            # ADR 0114: dropped kerbs at house driveways (streetscape.plots.apply_drops)
        stats["side_edit"] = side_edit(net)
    for c in net.chains:
        M.build_ribbon(buf, net, c)
        if collision:
            M.build_ribbon(buf, net, c, coarse=True)
    stats["median_fills"] = M.build_median_fills(buf, net)           # ADR 0146
    for j in juncs:
        M.build_patch(buf, net, j, stats=stats["patch"])
        if collision:
            M.build_patch(buf, net, j, coarse=True)
    stats["carriageway_priority"] = M.apply_carriageway_priority(buf, net, overrides)
    GO.build(buf, net, gore_plan)                                    # paved gores / P-21 (ADR 0077)
    net.gore_zones = GO.p21_zones(gore_plan)                         # ADR 0293 (B): painted by the marking stage
    stats["compact_roundabouts"] = CR.build(buf, net, juncs)         # ADR 0218 5c: apron annulus + centre island
    stats["sides_on_carriageway_culled"] = M.cull_sides_on_carriageway(buf)
    stats["kerb_tris_dropped_in_fills"] = GO.drop_kerbs_in_fills(buf, gore_plan)     # ADR 0093: removed, not sunk
    w = World(region=region, origin=origin, net=net, junctions=juncs, hf=hf, ctx={"points": pts, "foot": foot},
              buf=buf, profiles=prof, stats=stats)
    w.stats.update(net_stats)                                        # fork_tapers / fork_shifts (ADR 0074/0076)
    w.stats["gores"] = GO.report(gore_plan)
    w.gore_plan = gore_plan
    return w
