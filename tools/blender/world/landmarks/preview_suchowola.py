"""Build only an A/B Unity stage, with a height-surface proxy for the real DK8 sight lines."""
import json
from contextlib import ExitStack

import numpy as np
import rasterio
from rasterio.enums import Resampling
from rasterio.merge import merge
import shapely

from preview_grajewo import Ground, camera_entries, primitives, surface
from roads import pipeline
from roads.meshing import MeshBuf
from sightlines_suchowola import ARTIFACT, BOUNDS, NMPT, NMT, ORIGIN
from streetscape import buildings_mesh as BM, hero_building as HB
from streetscape.materials import M
from survey_suchowola import RAW, SOURCE
from terrain_mesh.gltf import GLB

REGION = "dw670-20"
FRAME = np.array([0, 0, 143.0])  # E,N are already region-local.
ORTHO = "gugik-orto-2024-rgb-0p25-d67-etap6"
DETAIL_BOUNDS = (771590, 642355, 771960, 642995)


def context_primitive(ground, bounds, objects=None, exclusion=None):
    # Draped ortho on NMT/NMPT for A/B only. Keep the two authored sites as NMT so
    # their existing photogrammetric shapes cannot leak into the before view.
    with ExitStack() as stack:
        sources = []
        w, s, e, n = bounds
        for path in sorted((RAW / ORTHO).glob("*.tif")):
            item = stack.enter_context(rasterio.open(path))
            if item.bounds.left < e and w < item.bounds.right and item.bounds.bottom < n and s < item.bounds.top:
                sources.append(item)
        rgb, transform = merge(sources, bounds=bounds, res=2, indexes=[1, 2, 3],
                               resampling=Resampling.average, masked=True)
        if rgb.mask.any():
            raise ValueError(f"Orthophoto gaps in QA extent: {int(rgb.mask.sum())} channels")
    rows, cols = rgb.shape[1:]
    x, y = transform * np.meshgrid(np.arange(cols)+.5, np.arange(rows)+.5)
    points = np.column_stack((x.ravel(), y.ravel())) - ORIGIN
    height = ground.sample(*points.T)
    if objects is not None:
        elevated = objects.sample(*points.T)
        mask = shapely.contains_xy(exclusion, *points.T)
        height = np.where(mask | (elevated-height < 1.65), height, elevated)
    # Orthophoto is sRGB, GLB vertex albedo is linear. Soften baked aerial shadows
    # for the lit Unity preview without trying to recover physical reflectance.
    pixels = rgb.astype(float).reshape(3, -1).T / 255
    albedo = np.minimum(.025 + .90 * pixels**2.2, 1)
    idx = np.arange(rows*cols).reshape(rows, cols)
    tl, tr, bl, br = (idx[:-1, :-1], idx[:-1, 1:], idx[1:, :-1], idx[1:, 1:])
    faces = np.column_stack((tl.ravel(), bl.ravel(), tr.ravel(), tr.ravel(), bl.ravel(), br.ravel())).reshape(-1, 3)
    return {"mat": "far_field_buildings", "V": np.column_stack((points, height)) - FRAME,
            "T": faces, "UV": points, "UV1": np.zeros_like(points),
            "COL": np.column_stack((albedo, np.zeros(len(albedo))))}


def count(buf, layer):
    return sum(len(part.T) for part in buf.parts if part.layer == layer)


def main():
    origin = pipeline.load_region(REGION)["origin"]
    assert np.array_equal(ORIGIN, [origin["x"], origin["y"]])
    ground, objects = [Ground(ORIGIN, BOUNDS, directory) for directory in (NMT, NMPT)]
    source = json.loads((SOURCE / "bdot-shell.geojson").read_text(encoding="utf-8"))
    sightlines = json.loads((ARTIFACT / "sightlines.json").read_text(encoding="utf-8"))
    overrides = pipeline.load_overrides(REGION)
    report, instances, before, after = {}, [], MeshBuf(), MeshBuf()
    heroes = HB.plan(REGION, overrides, source, ORIGIN, ground.level, report, print)
    assert len(heroes) == 2 and not report["hero_buildings"]["stale"], report
    BM.build(before, BM.load(source, ORIGIN, []), ground, ground.level, shapely.Polygon(), None, {})
    BM.build(after, BM.load(source, ORIGIN, overrides, hero=HB.targets(heroes)), ground, ground.level,
             shapely.Polygon(), None, {})
    HB.apply(after, heroes, instances, report, print)
    assert count(before, "collision") == count(after, "collision") > 0
    assert not count(after, "buildings") and not count(after, "buildings_low")
    footprint = shapely.Polygon(heroes[0]["spec"]["footprints"][source["features"][0]["id"]])
    arch_dims = heroes[1]["spec"]["dims"]
    arch_origin = np.array(arch_dims["axis"]["origin_en"])
    axis = np.array(arch_dims["axis"]["u"])
    arch_spec = arch_dims["authored_overrides"]
    ends = arch_origin + np.outer([-arch_spec["span_m"]/2, arch_spec["span_m"]/2], axis)
    arch = shapely.LineString(ends).buffer(arch_spec["transverse_width_m"]/2, cap_style="square")
    foundation_centres = arch_origin + np.outer(
        [-(arch_spec["span_m"]-arch_spec["truss_depth_m"])/2, (arch_spec["span_m"]-arch_spec["truss_depth_m"])/2], axis)
    arch_base = heroes[1]["spec"]["anchor"][2]
    base_deltas = ground.sample(*foundation_centres.T) - arch_base
    assert max(np.abs(base_deltas)) < arch_dims["min_plinth_depth_m"], base_deltas

    roads = MeshBuf()
    dk8 = shapely.LineString(np.asarray(sightlines["dk8_tail_e_n"])-ORIGIN)
    # Approximate carriageway width for the preview. The raster carries the surrounding geometry.
    surface(roads, dk8.buffer(3.55, cap_style="flat"), "road_asphalt", ground, .11, "road")
    glb = GLB(M)
    exclusion = footprint.buffer(1.7).union(arch.buffer(1.2))
    glb.add_mesh("context", [context_primitive(ground, BOUNDS, objects, exclusion),
                            *primitives(roads, "road", FRAME)])
    glb.add_mesh("context_detail", [context_primitive(ground, DETAIL_BOUNDS)])
    glb.add_mesh("baseline", list(primitives(before, "buildings", FRAME)))
    (ARTIFACT / "preview.glb").write_bytes(glb.bytes())
    origin_en = ORIGIN.tolist()
    report.update(
        origin_epsg2180=origin_en, frame_offset_en_up=FRAME.tolist(), nmt=ground.source, nmpt=objects.source,
        baseline_triangles={layer: count(before, layer) for layer in ("buildings", "buildings_low", "collision")},
        remaining_collision_triangles=count(after, "collision"),
        arch_foundation_centres_nmt_minus_anchor_m=base_deltas.round(3).tolist(),
        cameras=list(camera_entries(ground, FRAME, REGION)),
        preview_instances=[{"p": i["p"], "pos": (np.array([i["e"], i["n"], i["z"]]) - FRAME).round(3).tolist()}
                           for i in instances],
    )
    (ARTIFACT / "gis-placement.json").write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n",
                                                encoding="utf-8")
    print("Triangle totals (baseline; hero):", report["baseline_triangles"],
          [hero["meta"]["tris"] for hero in heroes])


if __name__ == "__main__":
    main()
