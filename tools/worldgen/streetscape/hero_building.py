"""Hero buildings: authored override `kind: hero_building` (ADR 0070).

Spec-based assets (the fire station) sample terrain and write a spec. The
planner can run Blender when the spec changes. For an initial flat-ground spec:
    uv run --project tools/worldgen python tools/worldgen/streetscape/hero_building.py --region <id> --override <id>

Prebuilt terrain-independent shells and hero props validate dimensions, GLB
hash, ground clearance and, for shells, the primary BDOT polygon. Rebuild them
with their asset generator and surveyed inputs. The planner reports the inputs
on a stale override and leaves the rule geometry available.

Approved claims suppress the rule mesh only for the validated polygon. The
collision prism stays unless the asset supplies an authored passage.
"""
from __future__ import annotations

import hashlib
import json
import math
import os
import shutil
import subprocess
from pathlib import Path

import numpy as np

REPO = Path(__file__).resolve().parents[3]
KIND = "hero_building"
PROP_KIND = "hero_prop"
SCHEMA = "truck-sim-pl/hero-building-spec/1"
BLENDER_SCRIPTS = {"fire_station_jrg2": REPO / "tools" / "blender" / "world" / "landmarks" / "make_fire_station.py"}
PREBUILT_GENERATORS = {
    "radule": ("make_radule_church.py", "radule_church/lod2-bdot.json"),
    "grajewo": ("make_grajewo_church.py", "grajewo_church/bdot-shells.geojson"),
    "korycin": ("make_korycin.py", "korycin_church/bdot-shells.geojson"),
    "suprasl": ("make_suprasl.py", "suprasl_church/survey.json"),
    "goniadz": ("make_goniadz.py", "goniadz_church/bdot-shells.geojson"),
    "suchowola": ("make_suchowola.py", "suchowola_church/bdot-shell.geojson"),
}
LOD_ENDS_M = [150.0, 450.0, 20000.0]     # at lodBias 1 (InstanceImporter.Policy / build_world.instance_ends)


def _sha(obj) -> str:
    return hashlib.sha256(json.dumps(obj, sort_keys=True, separators=(",", ":")).encode("utf-8")).hexdigest()


def _r(v, n=3):
    return round(float(v), n)


def asset_paths(asset: str):
    d = REPO / "art-source" / "world" / "landmarks" / asset
    return d, d / f"{asset}.glb", d / f"{asset}_meta.json"


def spec_path(region_id: str, asset: str) -> Path:
    return REPO / "Data" / "Regions" / region_id / "generated" / "landmarks" / f"{asset}.spec.json"


def _hash01(*k) -> float:
    return int(hashlib.sha1(repr(k).encode()).hexdigest()[:8], 16) / 0xFFFFFFFF


def _subdivide(line, step):
    """Points along a polyline every <= step metres (vertices kept)."""
    out = [np.asarray(line[0], float)]
    for a, b in zip(line[:-1], line[1:]):
        a, b = np.asarray(a, float), np.asarray(b, float)
        n = max(1, int(math.ceil(np.linalg.norm(b - a) / step - 1e-6)))
        out += [a + (b - a) * k / n for k in range(1, n + 1)]
    return out


class InvalidAnchor(ValueError):
    """An authored building set has no valid anchor footprint."""


def _anchor_building(o, building_ids):
    if "anchor_building" in o:
        anchor = o["anchor_building"]
        if anchor not in building_ids:
            raise InvalidAnchor(f"anchor_building {anchor!r} must identify a member of buildings")
        return anchor
    if len(building_ids) > 1:
        raise InvalidAnchor("anchor_building is required when buildings has multiple members")
    return building_ids[0] if building_ids else None


def build_spec(region_id, o, footprints, zground) -> dict | None:
    """footprints: {building id: ring [[e, n], ...]} (region-local); zground(e, n) -> z."""
    asset = o["asset"]
    dims_p = asset_paths(asset)[0] / "dims.json"
    building_ids = [] if o.get("kind") == PROP_KIND else o["buildings"]
    anchor_building = _anchor_building(o, building_ids)
    # Keep the main footprint first in the spec and make annex order irrelevant to the asset hash.
    building_ids = sorted(building_ids, key=lambda bid: (bid != anchor_building, bid))
    if not dims_p.exists() or any(b not in footprints for b in building_ids):
        return None
    dims = json.loads(dims_p.read_text(encoding="utf-8"))
    A = np.array(dims["axis"]["origin_en"], float)
    U = np.array(dims["axis"]["u"], float)
    U /= np.linalg.norm(U)
    V = np.array([-U[1], U[0]])

    def en(p):
        return A + U * p[0] + V * p[1]

    def pz(p):
        e, n = en(p)
        return [_r(e), _r(n), _r(zground(e, n))]

    rings = {b: [[_r(x), _r(y)] for x, y in footprints[b]] for b in building_ids}
    support = footprints[anchor_building] if anchor_building is not None else [A]
    zg = [float(zground(x, y)) for x, y in support]
    floor = float(np.median(zg)) + dims["floor_above_ground_m"]
    fence = dims.get("fence", {})
    ground = {
        "footprint_min": _r(min(zg)), "footprint_max": _r(max(zg)),
        "fence": [[pz(p) for p in _subdivide(ln, fence.get("bay", 2.5))] for ln in fence.get("lines_uv", [])],
        "gate": [pz(p) for p in _subdivide(fence["gate_parked_uv"], fence.get("bay", 2.5))] if fence.get("gate_parked_uv") else [],
        "flagpoles": [pz(p) for p in dims.get("flagpoles", {}).get("uv", [])],
    }
    if "gate_leaves_uv" in fence:
        ground["gate_leaves"] = [[pz(p) for p in leaf] for leaf in fence["gate_leaves_uv"]]
    th = dims.get("thuja")
    shrubs = []
    if th:
        a, b = np.array(th["row_uv"][0], float), np.array(th["row_uv"][1], float)
        n = th["count"]
        for k in range(n):
            t = (k + 0.5) / n + (_hash01(asset, "t", k) - 0.5) * th.get("jitter", 0.35) / n
            p = a + (b - a) * t + np.array([0.0, (_hash01(asset, "o", k) - 0.5) * 0.5])
            hh = th["h"][0] + (th["h"][1] - th["h"][0]) * _hash01(asset, "h", k)
            rr = th.get("r", [0.5, 0.78])
            shrubs.append(pz(p) + [_r(hh, 2), _r(rr[0] + (rr[1] - rr[0]) * _hash01(asset, "r", k), 2), k])
    ground["thuja"] = shrubs
    # r6: single conifers (spruce) of the plot: [e, n, z, height, radius, index]
    ground["spruce"] = [pz(it[:2]) + [_r(it[2], 2), _r(it[3], 2), k]
                        for k, it in enumerate(dims.get("spruce", {}).get("items", []))]
    return {
        "schema": SCHEMA, "id": o["id"], "asset": asset, "region": region_id,
        "osm_way": o.get("osm_way"), "buildings": list(building_ids),
        "frame": "local E, N (EPSG:2180 minus region origin), U absolute EVRF2007; metres; dims in the building "
                 "frame (u, v, z above the floor) of dims.axis",
        "anchor": [_r(A[0]), _r(A[1]), _r(floor)],
        "footprints": rings, "ground": ground, "dims": dims, "lod_ends_m": LOD_ENDS_M,
        "confidence": dims.get("confidence", {"plan_and_heights": "BDOT10k footprint + GUGiK LoD2 roof planes: medium-high",
                       "facades": "by eye from CC0 / CC BY-SA photos (pattern only): medium for the street side, "
                                  "low (WORKING_VALUE) for the yard sides"}),
    }


def _asset_meta(asset, sha):
    _, glb, meta = asset_paths(asset)
    if not (glb.exists() and meta.exists()):
        return None, "missing"
    m = json.loads(meta.read_text(encoding="utf-8"))
    if m.get("spec_sha256") != sha:
        return None, "stale"
    if m.get("glb_sha256") != hashlib.sha256(glb.read_bytes()).hexdigest():
        return None, "glb_changed"
    return m, "ok"


def _terrain_independent_meta(asset, spec, *, is_prop=False, defer_plinth=False):
    """Validate an authored shell whose absolute height follows the terrain at placement time."""
    import shapely

    _, glb, meta = asset_paths(asset)
    if not (glb.exists() and meta.exists()):
        return None, "missing"
    m = json.loads(meta.read_text(encoding="utf-8"))
    if m.get("dims_sha256") != _sha(spec["dims"]):
        return None, "dims_changed"
    outlines = list(spec["footprints"].values())
    if is_prop:
        if outlines or "footprint_local_en" in m:
            return None, "unexpected_prop_footprint"
    else:
        if len(outlines) != 1 or "footprint_local_en" not in m:
            return None, "missing_footprint"
        surveyed = shapely.Polygon(m["footprint_local_en"])
        current = shapely.Polygon(outlines[0])
        # Allow coordinate rounding, closing vertex and ring orientation changes.
        if not (current.is_valid and surveyed.is_valid and
                current.buffer(0.02).covers(surveyed) and surveyed.buffer(0.02).covers(current)):
            return None, "footprint_changed"
    if (is_prop or not defer_plinth) and spec["anchor"][2] - spec["ground"]["footprint_min"] > spec["dims"]["min_plinth_depth_m"]:
        return None, "terrain_below_plinth"
    if m.get("glb_sha256") != hashlib.sha256(glb.read_bytes()).hexdigest():
        return None, "glb_changed"
    return m, "ok"


def _blender():
    exe = os.environ.get("KAMION_BLENDER") or shutil.which("blender")
    return exe if exe and Path(exe).exists() else None


def rebuild_asset(asset, spec_file: Path, log) -> bool:
    exe = _blender()
    script = BLENDER_SCRIPTS.get(asset)
    if exe is None or script is None or os.environ.get("KAMION_NO_BLENDER"):
        return False
    log(f"hero building: asset stale -> blender {script.name}")
    r = subprocess.run([exe, "-b", "--factory-startup", "-P", str(script), "--", "--spec", str(spec_file)],
                       capture_output=True, text=True)
    if r.returncode != 0:
        log("hero building: blender failed:", (r.stdout + r.stderr)[-600:])
        return False
    return True


def write_spec(region_id, spec) -> Path:
    sp = spec_path(region_id, spec["asset"])
    sp.parent.mkdir(parents=True, exist_ok=True)
    text = json.dumps(spec, sort_keys=True, indent=1, ensure_ascii=False) + "\n"
    if not sp.exists() or sp.read_text(encoding="utf-8") != text:
        sp.write_text(text, encoding="utf-8", newline="\n")
    return sp


def prebuilt_rebuild(asset):
    generator = PREBUILT_GENERATORS.get(asset.split("_", 1)[0])
    dims = f"art-source/world/landmarks/{asset}/dims.json"
    if generator is None:
        return f"Review {dims} and the asset's generator"
    script, source = generator
    return (f"blender -b --factory-startup --python-exit-code 1 -P tools/blender/world/landmarks/{script} "
            f"(inputs: {dims}, art-source/world/landmarks/{source})")


def plan(region_id, overrides, fc, origin, zground, report, log=lambda *a: None, *, defer_plinth=False) -> list:
    """[{override, spec, meta, sha}] of the hero buildings whose asset matches the current spec.
    fc = buildings.geojson feature collection (EPSG:2180), origin = region origin.
    With defer_plinth, finish shell validation on the conformed grid with fit_plinths."""
    from .buildings_mesh import target_sets

    out = []
    owners = {bid: "lod2_shell" for bid, settings in target_sets(overrides).items() if settings.get("lod2_shell")}
    rep = report.setdefault("hero_buildings", {"applied": [], "stale": []})
    ox, oy = origin
    rings = {}
    unsupported = set()
    for f in fc["features"]:
        polygons = f["geometry"]["coordinates"]
        if not polygons or len(polygons[0]) != 1:
            unsupported.add(f["id"])
            continue
        rings[f["id"]] = [[x - ox, y - oy] for x, y in polygons[0][0]]
    for o in overrides:
        if o.get("kind") not in (KIND, PROP_KIND):
            continue
        is_prop = o["kind"] == PROP_KIND
        prebuilt = is_prop or o.get("terrain_independent")
        ids = () if is_prop else o["buildings"]
        if part := next((bid for bid in ids if bid in unsupported), None):
            rep["stale"].append({"id": o["id"], "why": f"unsupported footprint topology: {part}"})
            continue
        if conflict := next((bid for bid in ids if bid in owners), None):
            rep["stale"].append({"id": o["id"], "why": f"target {conflict} already owned by {owners[conflict]}"})
            continue
        try:
            spec = build_spec(region_id, o, rings, zground)
        except InvalidAnchor as exc:
            rep["stale"].append({"id": o["id"], "why": str(exc)})
            continue
        if spec is None:
            stale = {"id": o["id"], "why": "target building or dims.json missing"}
            if prebuilt:
                stale["rebuild"] = prebuilt_rebuild(o["asset"])
            rep["stale"].append(stale)
            continue
        sha = _sha(spec)
        if prebuilt:
            meta, why = _terrain_independent_meta(o["asset"], spec, is_prop=is_prop, defer_plinth=defer_plinth)
            if meta is None:
                rebuild = prebuilt_rebuild(o["asset"])
                rep["stale"].append({"id": o["id"], "why": f"asset {why}", "rebuild": rebuild})
                log("hero building", o["id"], "STALE:", why, "-", rebuild)
            else:
                out.append({"override": o, "spec": spec, "meta": meta, "sha": sha})
                owners.update(dict.fromkeys(ids, o["id"]))
            continue
        sp = write_spec(region_id, spec)
        meta, why = _asset_meta(o["asset"], sha)
        if meta is None and why != "glb_changed" and rebuild_asset(o["asset"], sp, log):
            meta, why = _asset_meta(o["asset"], sha)
        if meta is None:
            script = BLENDER_SCRIPTS.get(o["asset"])
            rep["stale"].append({"id": o["id"], "why": f"asset {why}: run blender -b --factory-startup -P "
                                                       f"{script.relative_to(REPO).as_posix() if script else '<script>'} "
                                                       f"-- --spec {sp.relative_to(REPO).as_posix()}"})
            log("hero building", o["id"], "STALE:", why, "- generic geometry kept")
            continue
        out.append({"override": o, "spec": spec, "meta": meta, "sha": sha})
        owners.update(dict.fromkeys(ids, o["id"]))
    # ADR 0116 r3: own EC landmark assets reuse the hero apply/triangle path.
    # They replace no BDOT building and retain the generic chimney if unverified.
    from . import ec_chimneys
    out.extend(ec_chimneys.plan(region_id, overrides, origin, zground, report, log))
    return out


def targets(heroes) -> dict:
    """{building id: asset} of the buildings replaced by an asset."""
    return {b: h["spec"]["asset"] for h in heroes for b in h["spec"]["buildings"]}


def passage_targets(heroes):
    return {b for h in heroes if h["spec"]["dims"].get("collision_passage") for b in h["spec"]["buildings"]}


def foundation_grade(e, n, z, footprint, floor, grading):
    """Blend a bounded cut away from a foundation into the existing terrain."""
    import shapely

    weight = np.clip(1.0 - shapely.distance(shapely.points(e, n), footprint) / grading["shoulder_m"], 0, 1)
    cut = np.clip(z - (floor - grading["reveal_m"]), 0, grading["max_cut_m"])
    return z - cut * weight**2 * (3 - 2*weight)


def plinth_contact(ring, grid, e0, n0, plinth_bottom):
    """Measure the least overlap of the plinth with the fine terrain along a closed contour."""
    from terrain_mesh.chunks import fine_surface_profile

    vertices = np.asarray(ring, dtype=float)
    if not np.array_equal(vertices[0], vertices[-1]):
        vertices = np.vstack((vertices, vertices[0]))
    minimum = None
    for start, end in zip(vertices[:-1], vertices[1:]):
        fractions, heights = fine_surface_profile(grid, e0, n0, start, end)
        i = int(np.argmin(heights))
        if minimum is None or heights[i] < minimum[2]:
            e, n = start + fractions[i] * (end - start)
            minimum = float(e), float(n), float(heights[i])
    e, n, ground = minimum
    return {"local_en": [e, n], "ground_m": ground, "plinth_bottom_m": plinth_bottom,
            "clearance_m": ground - plinth_bottom}


def fit_plinths(heroes, grid, e0, n0, report, log=lambda *a: None):
    """Keep approved shells whose foundation reaches the conformed fine terrain."""
    fitted = []
    for hero in heroes:
        override, spec = hero["override"], hero["spec"]
        if override.get("kind") == KIND and override.get("terrain_independent"):
            ring = next(iter(spec["footprints"].values()))
            bottom = spec["anchor"][2] - spec["dims"]["min_plinth_depth_m"]
            contact = plinth_contact(ring, grid, e0, n0, bottom)
            # Ignore floating-point noise at exact contact (grid heights and spec coordinates have mm precision).
            if round(contact["clearance_m"], 9) < 0:
                report["hero_buildings"]["stale"].append({
                    "id": override["id"], "why": "asset terrain_below_plinth",
                    "plinth_contact": contact, "rebuild": prebuilt_rebuild(spec["asset"]),
                })
                log("hero building", override["id"], "STALE: terrain_below_plinth", contact)
                continue
        fitted.append(hero)
    return fitted


def keepout(heroes) -> list:
    """Polygons (region-local) where generated trees must not stand: the fence lines and the shrub row."""
    import shapely
    out = []
    for h in heroes:
        g = h["spec"]["ground"]
        for ln in g["fence"] + ([g["gate"]] if g["gate"] else []):
            if len(ln) >= 2:
                out.append(shapely.LineString([p[:2] for p in ln]).buffer(1.5))
        out += [shapely.Point(t[0], t[1]).buffer(1.6) for t in g["thuja"]]
        out += [shapely.Point(t[0], t[1]).buffer(t[4] + 1.0) for t in g.get("spruce", [])]
        out += [shapely.Point(t[0], t[1]).buffer(1.5) for t in g["flagpoles"]]
    return out


def fence_cut(heroes) -> list:
    """Polygons (region-local) along the authored fence lines, the parked gate and the gate opening: the generic OSM
    fence (furniture.fences) is cut there, so a surveyed barrier way is not drawn twice."""
    import shapely
    out = []
    for h in heroes:
        g, d = h["spec"]["ground"], h["spec"]["dims"]
        lines = [[p[:2] for p in ln] for ln in g["fence"] + ([g["gate"]] if g["gate"] else [])]
        op = d.get("fence", {}).get("opening_uv")
        if op:
            A = np.array(d["axis"]["origin_en"], float)
            U = np.array(d["axis"]["u"], float)
            U /= np.linalg.norm(U)
            V = np.array([-U[1], U[0]])
            lines.append([list(A + U * p[0] + V * p[1]) for p in op])
        out += [shapely.LineString(ln).buffer(1.2, cap_style="flat") for ln in lines if len(ln) >= 2]
    return out


def _masonry_wall(buf, lines, height, src):
    """Plastered boundary wall with a ceramic coping, following the sampled terrain."""
    from .buildings_mesh import Acc

    acc = Acc()
    up = np.array([0., 0., 1.])
    for line in lines:
        for a, b in zip(np.asarray(line)[:-1], np.asarray(line)[1:]):
            axis = b - a
            lateral = np.cross(up, axis)
            if np.linalg.norm(lateral) < .05:
                continue
            lateral /= np.linalg.norm(lateral)
            mid = (a + b) / 2
            for layer in ("buildings", "buildings_low"):
                acc.box(layer, "plaster_white", mid + up * (height / 2 - .18),
                        axis / 2, lateral * .19, up * height / 2, skip=(1,))
                acc.box(layer, "roof_tiles_red", mid + up * (height - .09),
                        axis / 2, lateral * .235, up * .09, skip=(1,))
    counts = {layer: sum(len(p[1]) for (lay, _), items in acc.d.items() if lay == layer for p in items)
              for layer in ("buildings", "buildings_low")}
    acc.flush(buf, src)
    return {"lod0": counts["buildings"], "lod1": counts["buildings_low"]}


def _grajewo_fence(buf, ground, src, height):
    from . import grajewo_fence

    return grajewo_fence.build(buf, ground["fence"], src, ground.get("gate_leaves", ()))


def _korycin_fence(buf, ground, src, height):
    from . import korycin_wall

    return korycin_wall.build(buf, ground["fence"], src, height)


def _suprasl_fence(buf, ground, src, height):
    return _masonry_wall(buf, ground["fence"], height, src)


def _fence_boxes(buf, lines, src, half_width, bottom, top):
    from roads import meshing as M

    count = 0
    for line in lines:
        pts = np.asarray(line)
        for p, q in zip(pts[:-1], pts[1:]):
            d = q[:2] - p[:2]
            length = float(np.linalg.norm(d))
            if length < 0.05:
                continue
            M.box(buf, "collision", "collision_fence", (p[:2] + q[:2]) / 2, d / length, length / 2,
                  half_width, min(p[2], q[2]) + bottom, max(p[2], q[2]) + top, src)
            count += 1
    return count


def _grajewo_collision(buf, lines, src, height):
    from . import grajewo_fence as GF

    return (_fence_boxes(buf, lines, src, GF.FOOTING_HALF_WIDTH, -.26, .54)
            + _fence_boxes(buf, lines, src, .05, .54, height)
            + GF.pier_collision(buf, lines, src))


# Renderer and collision plan for each authored fence profile. The spec-based
# remiza embeds its fence render in the landmark GLB.
FENCE_PROFILES = {
    "grajewo_masonry": (_grajewo_fence, _grajewo_collision),
    "korycin_fieldstone": (_korycin_fence, .24),
    "suprasl_masonry": (_suprasl_fence, .05),
    None: (None, .05),
}


def apply(buf, heroes, instances: list, report, log=lambda *a: None) -> dict:
    """Add the instances and the fence collision. Returns {prototype: {tris_lod0, tris_lod1, tris_lod2}}."""
    from roads import meshing as M
    rep = report.setdefault("hero_buildings", {"applied": [], "stale": []})
    tris = {}
    for h in heroes:
        o, spec, meta = h["override"], h["spec"], h["meta"]
        a = spec["anchor"]
        name = meta["prototype"]
        instances.append({"p": name, "e": _r(a[0]), "n": _r(a[1]), "z": _r(a[2]), "yaw": 0.0,
                          "src": f"override:{o['id']}"})
        tris[name] = {f"tris_lod{k}": int(count) for k, count in enumerate(meta["tris"])}
        fence = spec["dims"].get("fence", {})
        height = fence.get("h", 1.6)
        ground = spec["ground"]
        src = f"hero:{o['id']}:fence"
        render, collision = FENCE_PROFILES.get(fence.get("profile"), FENCE_PROFILES[None])
        extra = {"site_fence_tris": render(buf, ground, src, height)} if render else {}
        if o.get("kind") == PROP_KIND and (boxes := spec["dims"].get("collision_boxes_m")):
            u = np.asarray(spec["dims"]["axis"]["u"], float)
            u /= np.linalg.norm(u)
            for width, depth, bottom, top in boxes:
                M.box(buf, "collision", "collision_building", a[:2], u, width / 2, depth / 2,
                      a[2] + bottom, a[2] + top, f"hero:{o['id']}:prop")
        if passage := spec["dims"].get("collision_passage"):
            u = np.asarray(passage["axis_en"], float)
            u /= np.linalg.norm(u)
            v = np.array([-u[1], u[0]])
            centre = np.asarray(a[:2]) + passage["centre_en_m"]
            for x, y, width, depth, bottom, top in passage["boxes_uv_m"]:
                M.box(buf, "collision", "collision_building", centre+x*u+y*v, u, width/2, depth/2,
                      a[2]+bottom, a[2]+top, f"hero:{o['id']}:passage")
        nbox = (collision(buf, ground["fence"], src, height) if callable(collision)
                else _fence_boxes(buf, ground["fence"], src, collision, -.3, height))
        applied = {
            "id": o["id"], "asset": spec["asset"], "prototype": name, "spec_sha256": h["sha"],
            "glb_sha256": meta["glb_sha256"], "buildings": spec["buildings"], "anchor": a,
            "tris": {f"lod{k}": int(count) for k, count in enumerate(meta["tris"])}, "materials": meta["materials"],
            "fence_collision_boxes": nbox, "confidence": spec["confidence"], **extra}
        if "lod_nodes" in meta:
            applied["lod_nodes"] = meta["lod_nodes"]
        rep["applied"].append(applied)
        log(f"hero building {o['id']}: instance {name} at {a}, tris {meta['tris']}")
    return tris


def main() -> None:
    import argparse
    import sys
    sys.path.insert(0, str(REPO / "tools" / "worldgen"))
    from roads import pipeline
    ap = argparse.ArgumentParser(description="Write the spec of a spec-based hero building with flat ground.")
    ap.add_argument("--region", required=True)
    ap.add_argument("--override", required=True)
    a = ap.parse_args()
    o = next(x for x in pipeline.load_overrides(a.region) if x.get("id") == a.override)
    if o.get("kind") == PROP_KIND or o.get("terrain_independent"):
        ap.error(prebuilt_rebuild(o["asset"]))
    reg = pipeline.load_region(a.region)
    ox, oy = reg["origin"]["x"], reg["origin"]["y"]
    fc = json.loads((pipeline.REGIONS / a.region / "buildings.geojson").read_text(encoding="utf-8"))
    rings = {f["id"]: [[x - ox, y - oy] for x, y in f["geometry"]["coordinates"][0][0]] for f in fc["features"]}
    props = {f["id"]: f["properties"] for f in fc["features"]}
    try:
        anchor_building = _anchor_building(o, o["buildings"])
    except InvalidAnchor as exc:
        ap.error(str(exc))
    z0 = float(props[anchor_building]["ground_z_evrf2007"])
    spec = build_spec(a.region, o, rings, lambda e, n: z0)
    print(write_spec(a.region, spec), "sha", _sha(spec)[:12])


if __name__ == "__main__":
    main()
