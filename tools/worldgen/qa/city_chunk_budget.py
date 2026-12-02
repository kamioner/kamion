"""Estimate one forward pass over chunk meshes from GLB headers for every catalog camera.
No instances, shadows, far field, neighbouring tiles or mirrors. Terrain band uses the
profile's estimated fine share. Report the worst camera separately for triangles and DC.
"""
import csv
import json
import math
import struct
import sys

from city_budget_analysis import (
    REPO, HIGH_LODS, LOW_LODS, PROFILES, _bbox_dist, _center, _chunk_in_frustum,
    _hfov_deg, _lod_ends, classify_tile,
)


def read_json(path):
    return json.loads(path.read_text(encoding="utf8"))


def layers(file):
    with (REPO / file).open("rb") as stream:
        magic, version, _, size, kind = struct.unpack("<4sIII4s", stream.read(20))
        if (magic, version, kind) != (b"glTF", 2, b"JSON"):
            raise ValueError(file)
        gltf = json.loads(stream.read(size))
    result = {}
    for node in gltf["nodes"]:
        if "mesh" in node:
            primitives = gltf["meshes"][node["mesh"]]["primitives"]
            tris = sum(gltf["accessors"][p["indices"]]["count"] // 3 for p in primitives)
            result[node["name"]] = tris, len(primitives)
    return result


def chunks(manifest, route, tier):
    profile = PROFILES["pc_" + tier.lower()]
    for chunk in manifest["chunks"]:
        bounds = chunk["bounds_local_m"]
        data = layers(chunk["file"] if tier == "High" else chunk["low"]["file"])
        if tier == "Low":
            box = [bounds[k] for k in ("e_min", "n_min", "e_max", "n_max")]
            if any(_bbox_dist(box, p) <= 60 for p in route):
                data["buildings"] = layers(chunk["file"]).get("buildings", data.get("buildings_lod1", (0, 0)))
        fine = data["terrain_lod0" if tier == "High" else "terrain_lod1"][0]
        data["terrain_band"] = round(fine * (profile.band_fine + (1 - profile.band_fine) / 4)), 1
        yield chunk, data


def estimate(source, manifest, cam, tier, dense):
    prof = PROFILES["pc_" + tier.lower()]
    switches = [level["suggested_switch_m"] for level in manifest["terrain_lods"]]
    size = manifest["chunk_size_m"]
    vfov = cam["fov_deg"]
    ends = _lod_ends(switches, size, prof.lod_bias, vfov)
    mid = _lod_ends([0, switches[1] / 2], size, prof.lod_bias, vfov)[0]
    hfov = _hfov_deg(vfov, prof.aspect)
    px, py, ph = cam["pos"]
    tris = dc = 0
    for chunk, data in source:
        if not _chunk_in_frustum(chunk["bounds_local_m"], cam, hfov, prof.far_clip):
            continue
        x, y = _center(chunk)
        distance = math.dist((x, y, 140), (px, py, ph))
        lod = sum(distance >= end for end in ends)
        names = list((HIGH_LODS if tier == "High" else LOW_LODS)[lod])
        names += ["rail_lod0" if tier == "High" and lod == 0 else "rail_lod1" if lod < 2 else "rail_lod2"]
        if lod < 3:
            names.append("rail_crossing")
        for name in names:
            name = {"plots_low": "plots", "banks_low": "banks"}.get(name, name)
            if dense and lod == 1 and name in ("plots", "furniture"):
                continue
            if name == "buildings" and ("buildings" not in data or
                    (dense and distance >= mid and "buildings_lod1" in data)):
                name = "buildings_lod1"
            triangles, draws = data.get(name, (0, 0))
            tris += triangles
            dc += draws
    return tris, dc


def rows():
    catalog = read_json(REPO / "game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json")
    for entry in catalog["regions"]:
        region = entry["id"]
        root = REPO / "Data/Regions" / region
        gen = root / "generated"
        manifest = read_json(gen / "world_manifest.json")
        cameras = [c for c in read_json(gen / "control_cameras.json")["cameras"] if c["type"] == "persp"]
        qa = read_json(gen / "streetscape_qa.json")
        kind = classify_tile(region, sum(qa["buildings"]["subtypes"].values()))
        route = read_json(root / "route_start.json")["points_en"]
        for tier in ("High", "Low"):
            source = list(chunks(manifest, route, tier))
            for mode in ("A", "B"):
                dense = mode == "B" and region in DENSE
                costs = {c["id"]: estimate(source, manifest, c, tier, dense) for c in cameras}
                tri_cam = max(costs, key=lambda c: costs[c][0])
                dc_cam = max(costs, key=lambda c: costs[c][1])
                yield region, kind, tier, mode, tri_cam, costs[tri_cam][0], dc_cam, costs[dc_cam][1]


DENSE = {"bialystok-" + tile for tile in (
    "bojary", "wygoda", "mickiewicza", "maczka", "kleeberga", "krywlany", "knyszynska", "porosly", "dojlidy", "industrial-c"
)} | {"dw669-starosielce", "dw669-wiadukt"}

if __name__ == "__main__":
    writer = csv.writer(sys.stdout, lineterminator="\n")
    writer.writerow("region type tier mode tris_cam chunk_tris_est dc_cam chunk_dc_est".split())
    writer.writerows(rows())
