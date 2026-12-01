"""Prepare the isolated Supraśl visual-QA crop. No tile products are written."""
import json
import math
from contextlib import ExitStack
from types import SimpleNamespace

import numpy as np
import rasterio
from rasterio.merge import merge
from scipy.ndimage import gaussian_filter
import shapely

from survey_suprasl import RAW, REPO, SOURCE
from roads import junctions, markings, meshing, network, pipeline, profile, standards
from roads.build_world import MATERIALS, region_water_materials
from streetscape import buildings_mesh as BM, furniture as FU, hero_building as HB, paved as PV, truss_bridge as TB
from terrain_mesh import conform as CF
from terrain_mesh.gltf import GLB

REGION = "dw676-suprasl-08"
ARTIFACT = REPO / "artifacts/codex-hero-suprasl-s25"
BOUNDS = (789284, 602596, 789726, 603345)
ORIGIN = np.array([790283, 602367])
SHIFT = np.array([789450, 602872, 127.0]) - np.r_[ORIGIN, 0]


def ground():
    names = []
    with ExitStack() as stack:
        sources = []
        for path in sorted((RAW / "gugik/gugik-nmt-2025-d67-etap4").glob("*.asc")):
            src = stack.enter_context(rasterio.open(path))
            w, s, e, n = BOUNDS
            if src.bounds.left < e and w < src.bounds.right and src.bounds.bottom < n and s < src.bounds.top:
                sources.append(src)
                names.append(path.name)
        data, tr = merge(sources, bounds=BOUNDS, res=1.0, masked=True)
    if data.mask.any():
        raise ValueError(f"NMT gap: {data.mask.sum()} cells")
    z = np.asarray(data[0], float)
    x, y = tr * (.5, .5)
    hf = profile.Heightfield(z, (x, y-z.shape[0]+1, x+z.shape[1]-1, y), ORIGIN)
    return hf, gaussian_filter(z, 1.5), names


def make_graph(ways):
    nodes, edges = {}, []
    for wid, way in sorted(ways.items()):
        tags, coords = way["tags"], way["en"]
        if tags.get("ref") != "676":
            continue
        ends = []
        for x, y in (coords[0], coords[-1]):
            n = nodes.setdefault((x, y), {"id": f"n{len(nodes)+1}", "x": x, "y": y})
            ends.append(n["id"])
        attrs = {k: {"v": v, "src": "osm"} for k, v in tags.items()}
        attrs.setdefault("oneway", {"v": "no", "src": "preview"})
        edges.append({"id": f"w{wid}:{ends[0]}-{ends[1]}", "from": ends[0], "to": ends[1],
                      "geometry": coords, "attrs": attrs, "osm_way": int(wid)})
    return {"nodes": list(nodes.values()), "edges": edges}


def roads(ways, hf, overrides):
    meshing.BRIDGE_STYLES = {str(w): o["set"] for o in overrides if o.get("kind") == "bridge_style"
                             for w in o["target"]["osm_way"]}
    net = network.load(make_graph(ways), ORIGIN, overrides)
    net.authored = overrides
    footway = shapely.LineString(np.asarray(ways["658394270"]["en"]) - ORIGIN)
    network.assign_sides(net, [footway], built_up=True)
    profile.build_profiles(net, hf)
    patches = junctions.build_junctions(net, [])
    profile.mark_walled_ramps(net, hf)
    buf = meshing.MeshBuf()
    targets = TB.chains_for(net, overrides)
    world = SimpleNamespace(buf=buf, net=net, bridges=[], stats={})
    for chain in net.chains:
        meshing.build_ribbon(buf, net, chain)
        if chain.id not in targets:
            meshing.build_bridge_supports(buf, chain, hf, None, world.bridges)
    for patch in patches:
        meshing.build_patch(buf, net, patch)
    markings.build_markings(buf, net, [], [], {})
    FU.guardrails(FU.Lin(buf, hf.sample), net, hf.sample, {})
    TB.apply(world, overrides, hf.sample, print)
    return world


def context(ways, hf, road_parts):
    buf = meshing.MeshBuf()
    step = 2
    ground = [p for p in road_parts if p.layer == "road"]
    deck = [p for p in road_parts if p.layer == "bridge" and not p.src.endswith(":parapet")]
    for part in deck:
        part.footprint = True
    deck_z, deck_mask = CF.rasterise(deck, hf)
    thickness = standards.BRIDGE_DECK_THICKNESS + standards.BRIDGE_KERB_H
    clean, replaced = CF.clean_under_bridges(hf.z, deck_z, deck_mask, thickness)
    hf = profile.Heightfield(clean, hf.bbox, (hf.ox, hf.oy))
    road_z, road_mask = CF.rasterise(ground, hf)
    terrain, _ = CF.conform(hf, road_z, road_mask)
    terrain = CF.clamp_under_decks(terrain, deck_z, deck_mask, thickness, road_mask)
    line = shapely.LineString(np.asarray(ways["542750326"]["en"]) - ORIGIN)
    area = line.buffer(7.5).intersection(shapely.box(*(np.array(BOUNDS) - np.tile(ORIGIN, 2))))
    # Give the flat stand-in water sheet a bank on the same outline without z-fighting with raw NMT cells.
    rr, cc = np.ogrid[:hf.z.shape[0], :hf.z.shape[1]]
    wet = shapely.intersects_xy(area.buffer(1.0), hf.x0 + cc, hf.y1 - rr) & ~road_mask
    terrain[wet] = np.minimum(terrain[wet], 121.90)
    shape = terrain[::step, ::step].shape
    rr, cc = np.indices(shape)
    e = hf.x0 + cc.ravel() * step
    n = hf.y1 - rr.ravel() * step
    i = np.arange(e.size).reshape(shape)[:-1, :-1].ravel()
    cols = shape[1]
    t = np.concatenate((np.column_stack((i, i+cols, i+1)), np.column_stack((i+1, i+cols, i+cols+1))))
    coords = np.column_stack((e, n))
    buf.add("context", "plot_lawn", np.column_stack((coords, terrain[::step, ::step].ravel()-.11)), coords, t)
    # OSM course + orthophoto approximate bank width; preview water level WORKING_VALUE.
    w = PV.triangulate(area, cell=4).reshape(-1, 2)
    shore = shapely.distance(shapely.points(w), area.boundary)
    color = np.column_stack((np.clip(shore / 8.0, 0, 1), np.clip(shore / 3.0, 0, 1),
                             np.full(len(w), .78), np.full(len(w), .32)))
    buf.add("context", "water", np.column_stack((w, np.full(len(w), 122.20))), w,
            np.arange(len(w)).reshape(-1, 3), COL=color)
    return buf, int(replaced.sum())


def preview_mesh(glb, node, parts, layers):
    # Group per material, retaining the channels for asphalt wear and illumination.
    from itertools import groupby

    merged = []
    for mat, grp in groupby(sorted((p for p in parts if p.layer in layers), key=lambda p: p.mat), key=lambda p: p.mat):
        batches = list(grp)
        offsets = np.cumsum([0] + [len(p.V) for p in batches[:-1]])
        primitive = {"mat": mat, "V": np.concatenate([p.V - SHIFT for p in batches]),
                     "UV": np.concatenate([p.UV for p in batches]),
                     "T": np.concatenate([p.T + i for p, i in zip(batches, offsets)])}
        if any(p.UV1 is not None for p in batches):
            primitive["UV1"] = np.concatenate([p.UV1 if p.UV1 is not None else np.zeros((len(p.V), 2)) for p in batches])
        if any(p.COL is not None for p in batches):
            primitive["COL"] = np.concatenate([p.COL if p.COL is not None else np.ones((len(p.V), 4)) for p in batches])
        merged.append(primitive)
    glb.add_mesh(node, merged)


def cameras(hf):
    cfg = pipeline.REGIONS / REGION / "control_cameras_place.authored.json"
    for entry in json.loads(cfg.read_text(encoding="utf-8"))["cameras"]:
        p = np.array(entry["pos_en"])
        z = float(hf.sample(*p)) + entry["eye_m"]
        a, b = np.radians([entry["heading_deg"], entry["pitch_deg"]])
        direction = np.array([math.cos(b)*math.sin(a), math.cos(b)*math.cos(a), math.sin(b)])
        pos = np.r_[p, z] - SHIFT
        yield {"id": entry["id"], "pos": pos.tolist(), "look_at": (pos + 20*direction).tolist(),
               "fov_deg": entry["fov_deg"]}


def main():
    ARTIFACT.mkdir(parents=True, exist_ok=True)
    hf, smooth, sheets = ground()

    def level(e, n):
        return PV.bilinear(smooth, hf, np.asarray(e), np.asarray(n))

    data = json.loads((SOURCE / "survey.json").read_text(encoding="utf-8"))
    ways, features = data["osm_ways"], data["buildings"]
    ovs = pipeline.load_overrides(REGION)
    before, after = roads(ways, hf, []), roads(ways, hf, ovs)
    report, instances = {}, []
    heroes = HB.plan(REGION, ovs, features, ORIGIN, level, report, print)
    assert len(heroes) == len(features["features"]), report
    BM.build(before.buf, BM.load(features, ORIGIN, []), hf, level, shapely.Polygon(), None, {})
    for id_ in ("427783635", "427783637"):
        line = shapely.LineString(np.array(ways[id_]["en"]) - ORIGIN)
        for i, (a, b) in enumerate(zip(line.coords[:-1], line.coords[1:])):
            FU.concrete_fence(FU.Lin(before.buf, level), shapely.LineString([a, b]), f"qa:wall:{id_}:{i}", id_)
    HB.apply(after.buf, heroes, instances, report, print)
    materials = MATERIALS | region_water_materials(pipeline.load_region(REGION))
    glb = GLB(materials)
    context_mesh, replaced = context(ways, hf, after.buf.parts)
    preview_mesh(glb, "context", context_mesh.parts, {"context"})
    show = {"buildings", "road", "bridge", "markings", "furniture", "verge", "paved"}
    preview_mesh(glb, "before", before.buf.parts, show)
    preview_mesh(glb, "after", after.buf.parts, show)
    (ARTIFACT / "preview.glb").write_bytes(glb.bytes())
    keys = glb.mat_index.keys() | {"road_asphalt"} | {
        mat for hero in heroes for mat in hero["meta"]["materials"]
    }
    catalog = {key: materials[key] for key in sorted(keys)}
    (ARTIFACT / "preview-materials.json").write_text(json.dumps(catalog), encoding="utf-8")
    report.update(
        nmt_sheets=sheets,
        nmt_replaced_under_decks=replaced,
        cameras=list(cameras(hf)),
        preview_instances=[{"p": i["p"], "pos": (np.array([i["e"], i["n"], i["z"]]) - SHIFT).round(3).tolist()}
                           for i in instances],
        bridges_before=before.bridges, bridges_after=after.bridges,
        truss_bridges=after.stats["truss_bridges"],
        baseline_monastery_tris={layer: sum(len(p.T) for p in before.buf.parts
                    if p.layer == layer and not p.src.endswith((":abutment", ":pier")))
                                 for layer in ("buildings", "buildings_low")},
        mesh_tris={name: sum(len(p.T) for p in w.buf.parts if p.layer in show)
                   for name, w in (("before", before), ("after", after))},
    )
    (ARTIFACT / "gis-placement.json").write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n",
                                                 encoding="utf-8")
    print(report["truss_bridges"])


if __name__ == "__main__":
    main()
