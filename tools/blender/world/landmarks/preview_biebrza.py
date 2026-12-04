"""Export an isolated, surveyed A/B visual-QA crop. Writes only the task's artifacts."""

import json
import os
import subprocess
import sys
from pathlib import Path
from types import SimpleNamespace

import geopandas as gpd
import numpy as np
import rasterio
from shapely import LineString, box, contains_xy

ROOT = Path(__file__).resolve().parents[4]
sys.path.insert(0, str(ROOT / "tools/worldgen"))
from roads import markings, meshing, network, pipeline, profile, standards
from roads.build_world import MATERIALS, WATER_MATERIALS
from streetscape import beam_bridge, furniture, paved, rail_bridge_silhouette
from terrain_mesh import conform
from terrain_mesh.gltf import GLB

REGION = "dk65-grajewo-09"
JOB = "codex-hero-biebrza-s25"
OUTPUT = ROOT / "artifacts" / JOB
RESEARCH_REL = Path("artifacts/agy-hero-research-s25")
research_override = os.environ.get("KAMION_BIEBRZA_RESEARCH")
if research_override:
    RESEARCH = Path(research_override)
elif (ROOT / RESEARCH_REL).is_dir():
    RESEARCH = ROOT / RESEARCH_REL
else:
    common_git_dir = subprocess.check_output(
        ["git", "rev-parse", "--path-format=absolute", "--git-common-dir"], cwd=ROOT, text=True
    ).strip()
    RESEARCH = Path(common_git_dir).parent / RESEARCH_REL
RAW = ROOT / "Data/raw/gugik"
BOUNDS = (741130, 630200, 741500, 630540)
CENTRE = np.array([741311.0, 630354.0, 106.5])
WATER_Z = 106.72  # WORKING_VALUE, NMT samples of the water surface 106.37–106.82 m.


def ground(origin):
    source, = (RAW / "gugik-nmt-2024-d67-etap3").glob("*N-34-94-C-b-1-1.asc")
    with rasterio.open(source) as src:
        win = rasterio.windows.from_bounds(*BOUNDS, src.transform).round_offsets().round_lengths()
        z = src.read(1, window=win)
        tr = src.window_transform(win)
    if not np.all((z > 90) & (z < 160)):
        raise ValueError("Invalid NMT values in Biebrza crop")
    x, y = tr * (0.5, 0.5)
    return profile.Heightfield(z, (x, y - z.shape[0] + 1, x + z.shape[1] - 1, y), origin)


def roads():
    source = json.loads((RESEARCH / "osm_biebrza_dk65.json").read_text(encoding="utf-8"))
    ways = {w["id"]: w for w in source["ways"]}
    nodes, edges = {}, []
    for way in ("w98071030", "w58806560", "w272699574"):
        coords = list(LineString(ways[way]["coords_en"]).intersection(box(*BOUNDS).buffer(-2)).coords)
        end_ids = []
        for xy in (coords[0], coords[-1]):
            node = nodes.setdefault(tuple(xy), {"id": f"n{len(nodes) + 1}", "x": xy[0], "y": xy[1]})
            end_ids.append(node["id"])
        attrs = {k: {"v": v, "src": "osm"} for k, v in ways[way]["tags"].items()}
        attrs.update(oneway={"v": "no"}, width={"v": 7.0, "src": "bdot10k"})
        edges.append({"id": f"{way}:{end_ids[0][1:]}-{end_ids[1][1:]}", "from": end_ids[0], "to": end_ids[1],
                      "geometry": coords, "attrs": attrs, "osm_way": int(way[1:])})
    return {"nodes": list(nodes.values()), "edges": edges}


def world(graph, origin, hf, overrides, *, foot=(), built_up=False, clamp_decks=False):
    meshing.BRIDGE_STYLES = {str(w): o["set"] for o in overrides if o.get("kind") == "bridge_style"
                            for w in o["target"]["osm_way"]}
    net = network.load(graph, origin, overrides)
    net.authored = overrides
    network.assign_sides(net, foot, built_up=built_up)
    profile.build_profiles(net, hf)
    profile.mark_walled_ramps(net, hf)
    w = SimpleNamespace(buf=meshing.MeshBuf(), net=net, bridges=[], origin=origin)
    for c in net.chains:
        meshing.build_ribbon(w.buf, net, c)
    markings.build_markings(w.buf, net, [], [], {})
    frep = {}
    furniture.guardrails(furniture.Lin(w.buf, hf.sample), net, hf.sample, frep)
    targets, report = beam_bridge.plan(net, overrides)
    for c in net.chains:
        target = targets.get(c.id)
        meshing.build_bridge_supports(w.buf, c, hf, None, w.bridges, skip_run=target[1] if target else None)
    ground_parts = [p for p in w.buf.parts if p.layer == "road"]
    road_z, mask = conform.rasterise(ground_parts, hf)
    zc, _ = conform.conform(hf, road_z, mask, footprint=paved.road_footprint_polygon(ground_parts))
    # Match the production clearance under bridge and transition surfaces.
    if clamp_decks:
        deck = [p for p in w.buf.parts if p.layer == "bridge" and not p.src.endswith(":parapet")]
        for part in deck:
            part.footprint = True
        deck_z, deck_mask = conform.rasterise(deck, hf)
        zc = conform.clamp_under_decks(zc, deck_z, deck_mask,
                                      standards.BRIDGE_DECK_THICKNESS + standards.BRIDGE_KERB_H, mask)
    terrain = profile.Heightfield(zc, hf.bbox, origin)
    beam_bridge.apply(w, targets, report, terrain.sample)
    rail = rail_bridge_silhouette.apply(w, overrides, terrain.sample)
    return w, report, rail, terrain, frep


def context(buf, hf, origin, *, teryt="2008", river="Biebrza", bounds=BOUNDS,
            water_z=WATER_Z, water_mat="preview_water"):
    path, = (RAW / f"bdot10k-{teryt}/gpkg").glob("*PTWP_A.gpkg")
    water = gpd.read_file(path, bbox=bounds)
    poly = water.loc[water["NAZWA"] == river, "geometry"].union_all().intersection(box(*bounds))
    if poly.is_empty:
        raise ValueError(f"No BDOT geometry for {river} in {bounds}")
    xy = paved.triangulate(poly, cell=9.0).reshape(-1, 2) - origin
    p = np.column_stack((xy, np.full(len(xy), water_z)))
    buf.add("context", water_mat, p, xy, np.arange(len(xy)).reshape(-1, 3))

    e, n = np.meshgrid(hf.x0 + np.arange(hf.z.shape[1]), hf.y1 - np.arange(hf.z.shape[0]))
    z = hf.sample(e, n)
    # Remove raster artefacts from the river surface, including under the deck. QA crop only.
    under = contains_xy(poly, e + origin[0], n + origin[1])
    z[under] = np.minimum(z[under], water_z - 0.19)
    points = np.column_stack((e.ravel(), n.ravel(), z.ravel()))
    buf.add("context", "plot_lawn", points, points[:, :2], meshing.grid_tris(*e.shape))


def cameras(w, hf, shift):
    rows = json.loads((pipeline.REGIONS / REGION / "control_cameras_place.authored.json").read_text(encoding="utf-8"))
    result = []
    for row in rows["cameras"]:
        xy = np.array(row["pos_en"])
        angle, pitch = np.radians([row["heading_deg"], row["pitch_deg"]])
        pos = np.r_[xy, hf.sample(*xy) + row["eye_m"]]
        look = pos + 100 * np.array([np.sin(angle), np.cos(angle), np.tan(pitch)])
        result.append((row["id"], pos, look, row["fov_deg"]))
    c, = beam_bridge.HB._chains(w.net, {"58806560"})
    span = np.flatnonzero(c.bridge & ~c.meta.get("walled", np.zeros_like(c.bridge)))
    start, end = c.line.s[span[[0, -1]]]
    mid = (start + end) / 2
    t, n = c.line.frame(mid)
    east = t * np.sign(t[0])
    south = -n * np.sign(n[1])
    for name, pos, direction, slope, fov in (
        ("biebrza_cab_rail", np.r_[c.line.point(mid) + 1.75 * south, c.zc(mid) + 2.55], south, -.035, 42),
        ("biebrza_dk65_west", np.r_[c.line.point(mid) - 65 * east + 1.75 * south, c.zc(mid) + 2.55], east, -.016, 35),
        ("biebrza_dk65_east", np.r_[c.line.point(mid) + 65 * east - 1.75 * south, c.zc(mid) + 2.55], -east, -.016, 35),
    ):
        result.append((name, pos, pos + np.r_[direction, slope] * 100, fov))
    return [{"id": name, "pos": (pos - shift).round(3).tolist(), "look_at": (look - shift).round(3).tolist(),
             "fov_deg": fov} for name, pos, look, fov in result]


def export(glb, buf, tag, shift):
    # Separate primitives by mesh part to retain normals and the real UV and vertex attributes.
    selected = [p for p in buf.parts if p.layer not in ("collision", "buildings_low")]
    for layer in sorted({p.layer for p in selected}):
        glb.add_mesh(f"{tag}_{layer}", [
            {"mat": p.mat, "V": p.V - shift, "T": p.T, "UV": p.UV, "UV1": p.UV1, "COL": p.COL}
            for p in selected if p.layer == layer])
    return selected


def main():
    OUTPUT.mkdir(parents=True, exist_ok=True)
    reg = pipeline.load_region(REGION)["origin"]
    origin = np.array([reg["x"], reg["y"]])
    shift = CENTRE - np.r_[origin, 0]
    hf = ground(origin)
    graph = roads()
    materials = {**MATERIALS, **WATER_MATERIALS,
                 "preview_water": {"color": [0.085, 0.108, 0.113], "rough": 0.26, "metal": 0.13}}
    glb = GLB(materials)
    audit = {}
    for tag in ("before", "after"):
        overrides = pipeline.load_overrides(REGION) if tag == "after" else []
        w, beam, rail, terrain, furniture_report = world(graph, origin, hf, overrides)
        if tag == "before":
            buf = meshing.MeshBuf()
            context(buf, terrain, origin)
            export(glb, buf, "site", shift)
        if tag == "after" and (len(beam) != 1 or beam[0]["status"] != "applied" or len(rail) != 1):
            raise RuntimeError(f"Biebrza overrides unresolved: {beam}, {rail}")
        parts = export(glb, w.buf, tag, shift)
        audit[tag] = {
            "road_structure_tris": sum(len(p.T) for p in parts if
                                       (p.layer == "bridge" and not p.src.endswith(":collision"))
                                       or p.src.startswith("beam:")),
            "guardrail_runs_m": [round(float(np.linalg.norm(np.diff(r["pts"], axis=0), axis=1).sum()), 2)
                                 for r in furniture_report["guardrail_runs"]],
            "rail": rail, "beam": beam, "generic_bridges": w.bridges,
        }
    (OUTPUT / "preview.glb").write_bytes(glb.bytes())
    settings = {p["name"]: materials[p["name"]] for p in glb.gmats}
    for name, value in (("cameras.json", {"cameras": cameras(w, hf, shift)}),
                        ("materials.json", settings), ("geometry-audit.json", audit)):
        (OUTPUT / name).write_text(json.dumps(value, indent=2), encoding="utf-8")
    print(json.dumps(audit, indent=2))


if __name__ == "__main__":
    main()
