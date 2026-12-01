"""Exercise production placement and stage a matched Unity A/B on the Goniądz NMT."""
import json

import numpy as np
import shapely
from shapely.geometry import shape
from shapely.ops import nearest_points

from survey_goniadz import ARTIFACT, SOURCE
from preview_grajewo import Ground, camera_entries, primitives, surface, terrain_surface
from roads import pipeline
from roads.build_world import instance_rule
from roads.meshing import MeshBuf
from streetscape import buildings_mesh as BM, hero_building as HB
from streetscape.materials import M
from terrain_mesh.gltf import GLB

REGION = "dw670-02"
FRAME = np.array([747739, 631109, 139.0])
BOUNDS = (747350, 630565, 748140, 631385)


def triangle_count(buf, layer):
    return sum(len(p.T) for p in buf.parts if p.layer == layer)


def main():
    orig = pipeline.load_region(REGION)["origin"]
    origin = np.array([orig["x"], orig["y"]])
    shift = FRAME - np.r_[origin, 0]
    ground = Ground(origin, BOUNDS, "gugik-nmt-2025-d67-etap6")
    source = json.loads((SOURCE / "bdot-shells.geojson").read_text(encoding="utf-8"))
    survey = json.loads((ARTIFACT / "survey.json").read_text(encoding="utf-8"))
    neighbours = json.loads((ARTIFACT / "context-bdot.geojson").read_text(encoding="utf-8"))
    overrides = pipeline.load_overrides(REGION)
    report, instances = {}, []
    heroes = HB.plan(REGION, overrides, source, origin, ground.level, report, print)
    if len(heroes) != 1 or report["hero_buildings"]["stale"]:
        raise ValueError(f"Goniądz override did not resolve: {report}")
    before, after, context = MeshBuf(), MeshBuf(), MeshBuf()
    empty = shapely.Polygon()
    BM.build(before, BM.load(source, origin, []), ground, ground.level, empty, None, {})
    BM.build(after, BM.load(source, origin, overrides, hero=HB.targets(heroes)), ground, ground.level, empty, None, {})
    collision = triangle_count(before, "collision")
    if not collision or collision != triangle_count(after, "collision") or any(
        p.layer.startswith("buildings") for p in after.parts
    ):
        raise ValueError("The replacement should remove the rule mesh and keep the BDOT collision")
    HB.apply(after, heroes, instances, report, print)

    # Reuse the same rule buildings for context in both variants. The preview
    # clips at the surveyed NMT window and does not simulate full tile streaming.
    BM.build(context, BM.load(neighbours, origin, []), ground, ground.level, empty, None, {})
    terrain_surface(context, ground)
    road = shapely.union_all([shapely.LineString(line) for line in survey["dw670"]])
    local_road = shapely.union_all([shapely.LineString(np.asarray(line)-origin) for line in survey["dw670"]])
    pad = shapely.box(*(np.array(BOUNDS) - np.tile(origin, 2))).buffer(-2)
    surface(context, local_road.buffer(3.55, cap_style="flat").intersection(pad),
            "road_asphalt", ground, .075, "context")

    glb = GLB(M)
    glb.add_mesh("context", [*primitives(context, "context", shift),
                             *primitives(context, "buildings_low", shift)])
    glb.add_mesh("baseline", list(primitives(before, "buildings", shift)))
    (ARTIFACT / "preview.glb").write_bytes(glb.bytes())

    cameras = list(camera_entries(ground, shift, REGION))
    instance = instances[0]
    instance_pos = np.array([instance["e"], instance["n"], instance["z"]]) - shift
    ends = instance_rule(instance["p"], 3, 1.5)
    for camera in cameras:
        delta = np.asarray(camera["pos"]) - instance_pos
        distance = float(np.linalg.norm(delta))
        camera["distance_horizontal_m"] = round(float(np.linalg.norm(delta[:2])), 2)
        camera["distance_to_anchor_m"] = round(distance, 2)
        camera["expected_high_lod"] = next(lod for end, lod in ends if distance <= end)

    anchor = shapely.Point(*FRAME[:2])
    footprint = shape(source["features"][0]["geometry"])
    report.update(
        origin_epsg2180=origin.tolist(), nmt=ground.source, preview_frame_epsg2180_e_n_z=FRAME.tolist(),
        closest_road_en=list(nearest_points(road, anchor)[0].coords[0]),
        road_to_anchor_m=round(road.distance(anchor), 2), road_to_footprint_m=round(road.distance(footprint), 2),
        baseline_triangles={layer: triangle_count(before, layer) for layer in ("buildings", "buildings_low")},
        bdot_collision_triangles=collision, cameras=cameras,
        preview_instances=[{"p": instance["p"], "pos": instance_pos.round(3).tolist()}],
    )
    (ARTIFACT / "gis-placement.json").write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n",
                                                encoding="utf-8")
    print("Triangle totals (baseline; hero):", report["baseline_triangles"], heroes[0]["meta"]["tris"])


if __name__ == "__main__":
    main()
