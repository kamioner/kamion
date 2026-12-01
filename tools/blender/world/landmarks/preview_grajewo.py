"""Prepare isolated Grajewo A/B previews and a placement audit on the local GUGiK NMT."""
import json
import math
from contextlib import ExitStack
from pathlib import Path

import numpy as np
import rasterio
import shapely
from rasterio.merge import merge
from scipy.ndimage import gaussian_filter

from survey_grajewo import ARTIFACT, RAW, SOURCE
from roads import pipeline
from roads import standards as S
from roads.meshing import MeshBuf
from streetscape import buildings_mesh as BM, furniture as FU, hero_building as HB, paved as PV
from streetscape.materials import M
from terrain_mesh.gltf import GLB

REGION = "dk65-grajewo-23"
FRAME = np.array([728295, 648095, 123.0])
BOUNDS = (728149, 647886, 728481, 648271)


class Ground:
    def __init__(self, origin, bounds=BOUNDS, directory="gugik-nmt-2025-d67-etap3"):
        sources = []
        with ExitStack() as stack:
            for path in sorted((RAW / directory).glob("*.asc")):
                src = stack.enter_context(rasterio.open(path))
                w, s, e, n = bounds
                if src.bounds.left < e and w < src.bounds.right and src.bounds.bottom < n and s < src.bounds.top:
                    sources.append(src)
            if not sources:
                raise FileNotFoundError(f"No NMT sheets in {directory} at {bounds}")
            data, tr = merge(sources, bounds=bounds, res=1.0, masked=True)
            if data.mask.any():
                raise ValueError(f"NMT gap in preview: {data.mask.sum()} cells")
            self.z = np.asarray(data[0], float)
            self.source = [Path(src.name).name for src in sources]
        self.x0, self.y1 = np.array(tr * (.5, .5)) - origin
        self.smooth = gaussian_filter(self.z, S.PAVED_SMOOTH_M)

    def sample(self, e, n):
        return PV.bilinear(self.z, self, np.asarray(e), np.asarray(n))

    def level(self, e, n):
        return PV.bilinear(self.smooth, self, np.asarray(e), np.asarray(n))


def surface(buf, poly, mat, ground, lift, layer):
    shapes = PV.triangulate(poly, cell=3).reshape(-1, 2)
    if shapes.size:
        e, n = shapes.T
        v = np.column_stack((e, n, ground.level(e, n) + lift))
        buf.add(layer, mat, v, shapes, np.arange(len(v)).reshape(-1, 3))


def context(buf, ground, origin):
    # Only a context proxy, traced from the 2025 orthophoto. The game places
    # its actual carriageways, sidewalks and vegetation through build_world.
    proxy = [
        ("road_asphalt", 6.0, [(728270, 647892), (728271, 647969), (728275, 648030),
                               (728277, 648091), (728283, 648145), (728277, 648265)]),
        ("sidewalk_paving", 2.4, [(728260, 647900), (728261, 647975), (728265, 648034),
                                  (728267, 648094), (728273, 648147), (728268, 648265)]),
        ("sidewalk_paving_red", 2.1, [(728279, 647894), (728280, 647975), (728284, 648036),
                                      (728287, 648091), (728293, 648148), (728287, 648265)]),
    ]
    for mat, half, coords in proxy:
        surface(buf, shapely.LineString(np.asarray(coords) - origin).buffer(half, cap_style="flat"),
                mat, ground, .052, "context")
    terrain_surface(buf, ground)


def terrain_surface(buf, ground):
    e, n = np.meshgrid(np.arange(ground.x0, ground.x0 + ground.z.shape[1], 3),
                       np.arange(ground.y1, ground.y1 - ground.z.shape[0], -3))
    e, n = e.ravel(), n.ravel()
    width = math.ceil(ground.z.shape[1] / 3)
    i = np.arange(len(e) - width).reshape(-1, width)[:, :-1].ravel()
    t = np.column_stack((i, i + width, i + 1, i + width + 1))
    t = np.concatenate((t[:, [0, 1, 2]], t[:, [2, 1, 3]]))
    buf.add("context", "plot_lawn", np.column_stack((e, n, ground.level(e, n) - .035)),
            np.column_stack((e, n)), t)


def primitives(buf, layer, shift):
    # Merge by material for the preview. Shipping geometry is chunked by the
    # world generator. Preserve the real metre UVs.
    mats = sorted({p.mat for p in buf.parts if p.layer == layer})
    for mat in mats:
        points, indices, uv = [], [], []
        offset = 0
        for part in buf.parts:
            if part.layer != layer or part.mat != mat:
                continue
            points.append(part.V - shift)
            indices.append(part.T + offset)
            uv.append(part.UV)
            offset += len(part.V)
        yield {"mat": mat, "V": np.concatenate(points), "T": np.concatenate(indices), "UV": np.concatenate(uv)}


def camera_entries(ground, shift, region=REGION):
    path = pipeline.REGIONS / region / "control_cameras_place.authored.json"
    for entry in json.loads(path.read_text(encoding="utf-8"))["cameras"]:
        p = np.array(entry["pos_en"])
        h = float(ground.sample(*p)) + entry["eye_m"]
        hd, pi = np.radians([entry["heading_deg"], entry["pitch_deg"]])
        target = np.r_[p + 100.0 * np.array([np.sin(hd), np.cos(hd)]), h + 100.0 * np.tan(pi)]
        yield {"id": entry["id"], "pos": (np.r_[p, h] - shift).round(3).tolist(),
               "look_at": (target - shift).round(3).tolist(), "fov_deg": entry["fov_deg"]}


def main():
    ARTIFACT.mkdir(parents=True, exist_ok=True)
    orig = pipeline.load_region(REGION)["origin"]
    origin = np.array([orig["x"], orig["y"]])
    shift = FRAME - np.r_[origin, 0]
    ground = Ground(origin)
    fc = json.loads((SOURCE / "bdot-shells.geojson").read_text(encoding="utf-8"))
    overrides = pipeline.load_overrides(REGION)
    report, instances = {}, []
    heroes = HB.plan(REGION, overrides, fc, origin, ground.level, report, print)
    assert len(heroes) == 3, report
    before, after = MeshBuf(), MeshBuf()
    BM.build(before, BM.load(fc, origin, []), ground, ground.level, shapely.Polygon(), None, {})
    BM.build(after, BM.load(fc, origin, overrides, hero=HB.targets(heroes)), ground, ground.level,
             shapely.Polygon(), None, {})
    HB.apply(after, heroes, instances, report, print)
    assert not [p for p in after.parts if p.layer.startswith("buildings") and not p.src.endswith(":fence")]
    for line in heroes[0]["spec"]["ground"]["fence"]:
        FU.panel_fence(FU.Lin(before, ground.level), shapely.LineString([p[:2] for p in line]).simplify(.003),
                       "fence_anthracite", "qa:osm:fence")
    ctx = MeshBuf()
    context(ctx, ground, origin)
    plan = next(o for o in overrides if o["kind"] == "paved_area")
    pavement = shapely.Polygon(np.asarray(plan["polygon_epsg2180"]) - origin)
    empty_source = {"osm": {"areas": []}, "bdot10k": {k: [] for k in ("OT_PTPL_A", "OT_KUKO_A", "OT_SKRP_L")}}
    paving = PV.collect(empty_source, origin, [plan], [], shapely.Polygon(), shapely.Polygon(), {})
    assert paving and pavement.covers(shapely.Point(instances[-1]["e"], instances[-1]["n"]))
    PV.build_meshes(after, paving, ground.smooth, ground)
    glb = GLB(M)
    glb.add_mesh("context", list(primitives(ctx, "context", shift)))
    glb.add_mesh("baseline", list(primitives(before, "buildings", shift)))
    glb.add_mesh("baseline_fence", list(primitives(before, "furniture", shift)))
    glb.add_mesh("fence", list(primitives(after, "buildings", shift)))
    glb.add_mesh("paving", list(primitives(after, "paved", shift)))
    (ARTIFACT / "preview.glb").write_bytes(glb.bytes())
    square = heroes[-1]["spec"]
    dims = square["dims"]
    u = np.asarray(dims["axis"]["u"], float)
    u /= np.linalg.norm(u)
    points = np.asarray(dims["authored_overrides"]["lamps_uv"] + dims["authored_overrides"]["bollards_uv"])
    points = points @ np.array([u, [-u[1], u[0]]]) + square["anchor"][:2]
    ground_deltas = ground.level(*points.T) - square["anchor"][2]
    report.update(
        nmt=ground.source, preview_frame_epsg2180_e_n_z=FRAME.tolist(),
        baseline_properties=[f["properties"] for f in fc["features"]],
        baseline_triangles={layer: sum(len(p.T) for p in before.parts if p.layer == layer)
                            for layer in ("buildings", "buildings_low", "furniture")},
        paving_area_m2=round(pavement.area, 2),
        paving_triangles=sum(len(p.T) for p in after.parts if p.layer == "paved"),
        square_ground_below_anchor_m=(-ground_deltas).round(3).tolist(),
        cameras=list(camera_entries(ground, shift)),
        preview_instances=[{"p": i["p"], "pos": (np.array([i["e"], i["n"], i["z"]]) - shift).round(3).tolist()}
                           for i in instances],
    )
    (ARTIFACT / "gis-placement.json").write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n",
                                                 encoding="utf-8")
    print("Triangle totals (rule; paving):", report["baseline_triangles"], report["paving_triangles"])


if __name__ == "__main__":
    main()
