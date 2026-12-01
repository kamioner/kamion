"""Run production placement and make an isolated A/B stage on the Korycin NMT."""
import json

import numpy as np
import shapely

from survey_korycin import ARTIFACT, BOUNDS, SOURCE
from preview_grajewo import Ground, camera_entries, primitives, surface, terrain_surface
from roads import pipeline
from roads.meshing import MeshBuf
from streetscape import buildings_mesh as BM, furniture as FU, hero_building as HB
from streetscape.materials import M
from terrain_mesh.gltf import GLB

REGION = "dk8-korycin-17"
FRAME = np.array([771907, 627352, 139.0])


def main():
    orig = pipeline.load_region(REGION)["origin"]
    origin = np.array([orig["x"], orig["y"]])
    shift = FRAME - np.r_[origin, 0]
    ground = Ground(origin, BOUNDS, "gugik-nmt-2025-d67-etap5")
    source = json.loads((SOURCE / "bdot-shells.geojson").read_text(encoding="utf-8"))
    survey = json.loads((ARTIFACT / "survey.json").read_text(encoding="utf-8"))
    overrides = pipeline.load_overrides(REGION)
    report, instances = {}, []
    heroes = HB.plan(REGION, overrides, source, origin, ground.level, report, print)
    if len(heroes) != 2 or report["hero_buildings"]["stale"]:
        raise ValueError(f"Expected both production overrides: {report}")
    before, after = MeshBuf(), MeshBuf()
    buildings = BM.load(source, origin, [])
    BM.build(before, buildings, ground, ground.level, shapely.Polygon(), None, {})
    BM.build(after, BM.load(source, origin, overrides, hero=HB.targets(heroes)), ground, ground.level,
             shapely.Polygon(), None, {})
    collision_before = sum(len(p.T) for p in before.parts if p.layer == "collision")
    collision_after = sum(len(p.T) for p in after.parts if p.layer == "collision")
    if not collision_before or collision_before != collision_after or any(p.layer.startswith("buildings") for p in after.parts):
        raise ValueError("Hero placement must retain exactly the two BDOT collision shells")
    HB.apply(after, heroes, instances, report, print)
    for line in heroes[0]["spec"]["ground"]["fence"]:
        shape = shapely.LineString([p[:2] for p in line]).simplify(.003)
        FU.panel_fence(FU.Lin(before, ground.level), shape, "fence_anthracite", "qa:osm:fence")
    ctx = MeshBuf()
    # OSM centerlines for framing. Widths and courtyard paths are WORKING_VALUE preview geometry.
    lanes = shapely.union_all([shapely.LineString(np.asarray(line)-origin).buffer(3.55, cap_style="flat")
                               for line in survey["dk8"]])
    surface(ctx, lanes, "road_asphalt", ground, .09, "context")
    for mat, half, line in (
        ("sidewalk_paving", 2.45, [(771909, 627338), (771923, 627342)]),
        ("sidewalk_paving", 1.15, [(771903, 627363), (771925, 627368), (771947, 627370)]),
    ):
        surface(ctx, shapely.LineString(np.asarray(line)-origin).buffer(half, cap_style="flat"),
                mat, ground, .085, "context")
    terrain_surface(ctx, ground)
    glb = GLB(M)
    for buf, layer, node in (
        (ctx, "context", "context"), (before, "buildings", "baseline"),
        (before, "furniture", "baseline_fence"), (after, "buildings", "fence"),
    ):
        glb.add_mesh(node, list(primitives(buf, layer, shift)))
    (ARTIFACT / "preview.glb").write_bytes(glb.bytes())
    report.update(
        origin_epsg2180=origin.tolist(), nmt=ground.source, preview_frame_epsg2180_e_n_z=FRAME.tolist(),
        baseline_properties=[f["properties"] for f in source["features"]],
        baseline_triangles={layer: sum(len(p.T) for p in before.parts if p.layer == layer)
                            for layer in ("buildings", "buildings_low", "furniture")},
        bdot_collision_triangles=collision_before,
        wall_length_m=round(sum(shapely.LineString([p[:2] for p in line]).length
                                for line in heroes[0]["spec"]["ground"]["fence"]), 2),
        cameras=list(camera_entries(ground, shift, REGION)),
        preview_instances=[{"p": i["p"], "pos": (np.array([i["e"], i["n"], i["z"]]) - shift).round(3).tolist()}
                           for i in instances],
    )
    applied = report["hero_buildings"]["applied"]
    wall = applied[0]["site_fence_tris"]
    total = [sum(o["tris"][f"lod{k}"] for o in applied) + wall.get(f"lod{k}", 0) for k in range(3)]
    budgets = [9500, 2400, 350]
    if any(t > b for t, b in zip(total, budgets)):
        raise ValueError(f"Korycin exceeds the site triangle budget {total} > {budgets}")
    report.update(hero_triangles=total, hero_budget=budgets)
    (ARTIFACT / "gis-placement.json").write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n",
                                                encoding="utf-8")
    print("Triangle totals (baseline; hero):", report["baseline_triangles"], total)


if __name__ == "__main__":
    main()
