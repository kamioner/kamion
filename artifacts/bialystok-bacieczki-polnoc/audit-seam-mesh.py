"""Probe the realized road-collision deck at the ten south graph matches."""
import hashlib
import json
from pathlib import Path
import sys

import numpy as np
import shapely
import yaml

EVIDENCE = Path(__file__).resolve().parent
ROOT = EVIDENCE / "offline"
sys.path.insert(0, str(ROOT / "tools/worldgen/qa"))
from route_obstacles import _surface_z, read_glb  # noqa: E402

NORTH = "bialystok-bacieczki-polnoc"
SOUTH = "bialystok-kleeberga"
SEAM = 597247.0
STEPS = (0.02, 0.5, 2.0)
ROAD_MATS = {"collision_asphalt", "collision_paving", "collision_gravel", "collision_grass"}


def deck(tile, row):
    folder = ROOT / "Data/Regions" / tile
    region = yaml.safe_load((folder / "region.yaml").read_text(encoding="utf-8"))
    origin = np.array([region["origin"]["x"], region["origin"]["y"], 0])
    manifest = json.loads((folder / "generated/world_manifest.json").read_text(encoding="utf-8"))
    payloads = [x for x in manifest["chunks"] if x["id"].endswith(f"_{row}")]
    parts = []
    versions = {}
    for chunk in payloads:
        path = ROOT / chunk["file"]
        with path.open("rb") as stream:
            sha = hashlib.file_digest(stream, "sha256").hexdigest()
        versions[chunk["id"]] = {"sha256": sha, "matches_manifest": sha == chunk["sha256"]}
        for _, name, vertices, faces in read_glb(path, {"road_collision"}):
            if name in ROAD_MATS:
                parts.append((vertices + origin)[faces])
    faces = np.concatenate(parts)
    polygons = shapely.polygons(np.concatenate([faces[:, :, :2], faces[:, :1, :2]], axis=1))
    return faces, shapely.STRtree(polygons), versions


def main():
    north_faces, north_tree, north_sha = deck(NORTH, 7)
    south_faces, south_tree, south_sha = deck(SOUTH, 0)
    report = json.loads((EVIDENCE / "seam-kleeberga.json").read_text(encoding="utf-8"))
    roads = report["main"]["seams"][0]["roads"]
    result = []
    for road in roads:
        e, n = road["xy"]
        assert abs(n - SEAM) < 0.01
        source_z = next((p["left"] for p in road["rows"] if p["source"].startswith("graph:z_terrain")), None)
        heights = []
        for offset in STEPS:
            z_n = _surface_z(north_faces, north_tree, (e, SEAM + offset), source_z)
            z_s = _surface_z(south_faces, south_tree, (e, SEAM - offset), source_z)
            heights.append({"offset_each_side_m": offset, "north_m": z_n, "south_m": z_s,
                            "abs_diff_m": abs(z_n - z_s) if z_n is not None and z_s is not None else None})
        result.append({"osm_way": road["osm_way"], "en": (e, n), "heights": heights})
    out = {"calculation": "Road-collision surface at common graph easting and fixed northing offsets. "
                          "A difference between offset samples includes local slope.",
           "north_chunks": north_sha, "south_chunks": south_sha, "probes": result}
    (EVIDENCE / "seam-kleeberga-mesh.json").write_text(json.dumps(out, indent=2) + "\n", encoding="utf-8")
    print(f"{len(result)} przejść, po {len(STEPS)} próby geometrii kolizji z każdej strony.")


if __name__ == "__main__":
    main()
