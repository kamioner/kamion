"""Reproduce the B-263 measurements without Unity or writing any world data."""

import csv
import json
import math
import subprocess
import sys
import types
from pathlib import Path

import numpy as np
import shapely
from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[1]
sys.path.insert(0, str(ROOT / "tools/worldgen"))
sys.path.insert(0, str(ROOT / "tests/gis"))
from fetch_osm import cached_pbf
from powiaty import merge_layers, package_files, powiaty_for_bbox
from regions import REGIONS
from roads.meshing import MeshBuf
from streetscape import water
from test_water_0210 import _HF

BASE = "18edbd96a"
before = types.ModuleType("water_before")
before.__file__ = water.__file__
exec(subprocess.check_output(["git", "show", f"{BASE}:tools/worldgen/streetscape/water.py"], cwd=ROOT), vars(before))


def sources(region, pbf):
    p = water.sources_path(region.id)
    if p.is_file():
        return water.load(region.id), "water_sources.json"
    if pbf is None:
        raise ValueError("Brak lokalnego PBF zgodnego z manifestem")
    bdot = {}
    for code in powiaty_for_bbox(region.bbox):
        packages = package_files("bdot10k", code)
        if not packages or not packages[0].is_file():
            raise ValueError(f"Brak lokalnej paczki BDOT10k {code}")
        # Extract into the audit directory only. Raw archives are opened read-only.
        more = water.extract_bdot(region.bbox, packages[0], OUT / "cache" / code)
        bdot = merge_layers(bdot, more)
    return {"bdot10k": bdot, "osm": water.extract_osm(region.bbox, pbf)}, "lokalny BDOT10k + przypiety PBF"


def draw_plan(path, title, bbox, plan, axes, added=None, triangles=()):
    image = Image.new("RGB", (880, 660), "#f6f7fa")
    draw = ImageDraw.Draw(image)
    xmin, ymin, xmax, ymax = bbox
    scale = min(780 / (xmax - xmin), 510 / (ymax - ymin))
    xoff = (880 - (xmax - xmin) * scale) / 2
    yoff = 65 + (510 - (ymax - ymin) * scale) / 2

    def coords(points):
        return [(xoff + (x - xmin) * scale, yoff + (ymax - y) * scale) for x, y in points]

    def polygons(geom, color):
        for poly in water._parts(geom.intersection(shapely.box(*bbox))):
            if poly.geom_type == "Polygon":
                draw.polygon(coords(poly.exterior.coords), fill=color)
                for ring in poly.interiors:
                    draw.polygon(coords(ring.coords), fill="#ffffff")

    draw.rectangle([(xoff, yoff), coords([(xmax, ymin)])[0]], fill="#ffffff", outline="#d1d8e2")
    polygons(plan.still, "#96c1d8")
    polygons(plan.flow, "#4785ab")
    for tri in triangles:
        draw.line(coords(np.vstack([tri, tri[0]])), fill="#8ecdcd", width=1)
    for axis in axes:
        for line in water._parts(axis.intersection(shapely.box(*bbox))):
            if line.geom_type == "LineString":
                draw.line(coords(line.coords), fill="#bd5730", width=2)
    if added is not None and not triangles:
        polygons(added, "#187d6c")
    draw.text((40, 26), title, fill="#192530", font_size=22)
    draw.text((40, 596), "BDOT axis", fill="#9e4625", font_size=16)
    draw.text((162, 596), "Flowing water", fill="#31698d", font_size=16)
    draw.text((322, 596), "Still water", fill="#4a7184", font_size=16)
    draw.text((446, 596), "Added outline", fill="#187d6c", font_size=16)
    draw.text((40, 624), "Offline plan view, EPSG:2180 / metres", fill="#34485a", font_size=14)
    image.save(path)


def synthetic():
    axis = shapely.LineString([(4, 10), (16, 10)])
    src = {"bdot10k": {"OT_SWRS_L": [{"id": "test:0", "props": {"szerokosc": 4.0},
                                    "geometry": shapely.geometry.mapping(axis)}]},
           "osm": {"lines": [], "areas": []}}
    bounds = (0, 0, 20, 20)
    for phase, module in (("przed", before), ("po", water)):
        hf = _HF(np.full((21, 21), 100.0))
        p = module.Plan(src, (0, 0), hf, shapely.box(*bounds), shapely.Polygon())
        buf = MeshBuf()
        p.carve(hf.z.copy(), np.zeros_like(p.mask), log=lambda *_: None)
        n = p.sheet(buf, 8.0, log=lambda *_: None)
        tris = [part.V[t, :2] for part in buf.parts for t in part.T]
        print(phase, p.report["water_nodes"], p.flow.area, n, p.report["bodies"], flush=True)
        draw_plan(OUT / f"syntetyczny-{phase}.png", f"12 m x 4 m: {p.report['water_nodes']} nodes, {n} triangles",
                  bounds, p, [axis], triangles=tris)


def geometry_plans(src, tile):
    plans = []
    for module in (before, water):
        class GeometryPlan(module.Plan):
            def _fields(self):
                pass
        plans.append(GeometryPlan(src, (0, 0), None, tile, shapely.Polygon()))
    return plans


def pilot():
    rid = "dk65-03"
    src = water.load(rid)
    tile = shapely.box(*REGIONS[rid].bbox)
    old, new = geometry_plans(src, tile)
    added = new.flow.difference(old.flow).intersection(tile)
    axis = next(shapely.geometry.shape(f["geometry"]) for f in src["bdot10k"]["OT_SWRS_L"]
                if f["props"].get("nazwa") is None)
    xmin, ymin, xmax, ymax = added.bounds
    bounds = (xmin - 25, ymin - 25, xmax + 25, ymax + 25)
    for phase, plan in (("przed", old), ("po", new)):
        draw_plan(OUT / f"{rid}-{phase}.png", f"{rid}: {phase}, BDOT10k / OSM", bounds, plan, [axis],
                  added if phase == "po" else None)
    camera_source = water.sources_path(rid).with_name("control_cameras.json")
    cameras = json.loads(camera_source.read_text(encoding="utf-8"))
    reference = next(c for c in cameras["cameras"] if c["id"] == "ortho_tile")
    origin_e, origin_n = REGIONS[rid].origin
    e = round((xmin + xmax) / 2 - origin_e, 3)
    n = round((ymin + ymax) / 2 - origin_n, 3)
    fov = 50.0  # same field of view as existing dk65-03 top-water cameras
    camera_z = reference["height"] + (bounds[3] - bounds[1]) / (2 * math.tan(math.radians(fov / 2)))
    cameras["cameras"].append({"id": "b263_fallback", "type": "persp", "fov_deg": fov,
                               "pos": [e, n, round(camera_z, 3)], "look_at": [e, n + 0.1, reference["height"]],
                               "note": "B-263, viewport for the measured BDOT fallback on dk65-03"})
    (OUT / "b263-kamery.json").write_text(json.dumps(cameras, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def inventory():
    pbf = cached_pbf()
    fields = ("tile", "source", "axes", "fallback_axes", "full_axes", "fallback_m", "skipped_bdot",
              "flow_before_m2", "flow_after_m2", "flow_added_m2", "flow_removed_m2", "profiles_changed",
              "still_changed", "error")
    with (OUT / "inwentaryzacja.csv").open("w", newline="", encoding="utf-8") as file:
        writer = csv.DictWriter(file, fieldnames=fields)
        writer.writeheader()
        for rid, region in sorted(REGIONS.items()):
            if not region.water:
                continue
            try:
                src, source = sources(region, pbf)
            except (OSError, ValueError, RuntimeError) as error:
                writer.writerow({"tile": rid, "error": str(error)})
                file.flush()
                continue
            tile = shapely.box(*region.bbox)
            old, new = geometry_plans(src, tile)
            old_flow = old.flow.intersection(tile)
            new_flow = new.flow.intersection(tile)
            added = new_flow.difference(old_flow)
            removed = old_flow.difference(new_flow)
            measured = {f["id"]: shapely.geometry.shape(f["geometry"])
                        for f in src["bdot10k"].get("OT_SWRS_L", [])}
            fallback = [b for b in new.report["bodies"] if b.get("representation") == "centerline_buffer"]
            used = [(b, measured[b["src"].rsplit("OT_SWRS_L:", 1)[1]]) for b in fallback]
            row = dict(tile=rid, source=source, axes=sum(g.intersection(tile).length > 0 for g in measured.values()),
                       fallback_axes=len(used),
                       full_axes=sum(abs(b["axis_m"] - g.intersection(tile).length) <= 0.005001 for b, g in used),
                       fallback_m=round(sum(b["axis_m"] for b, _ in used), 2),
                       skipped_bdot=sum(s["src"].startswith("bdot10k:OT_SWRS_L:") for s in new.report["skipped"]),
                       flow_before_m2=round(old_flow.area, 2), flow_after_m2=round(new_flow.area, 2),
                       flow_added_m2=round(added.area, 2), flow_removed_m2=round(removed.area, 2),
                       profiles_changed=int([x["src"] for x in old.lines] != [x["src"] for x in new.lines]),
                       still_changed=int(not old.still.equals(new.still)))
            writer.writerow(row)
            file.flush()
            print(row, flush=True)
            if rid == "dw671-tykocin-08" and used:
                bounds = region.bbox
                axes = [g for _, g in used]
                draw_plan(OUT / f"{rid}-przed.png", f"{rid}: current outlines", bounds, old, axes)
                draw_plan(OUT / f"{rid}-po.png", f"{rid}: added {added.area:.1f} m2", bounds, new, axes, added)


if __name__ == "__main__":
    synthetic()
    pilot()
    if "--images-only" not in sys.argv:
        inventory()
