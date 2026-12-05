import csv
import hashlib
import json
import math
import re
import subprocess
from collections import Counter
from pathlib import Path

import shapely
from shapely.geometry import LineString, box

ROOT = Path.cwd()
ART = ROOT / "artifacts/codex-build12-delta2-s25"
CENTRAL = Path("C:/Users/matma/Documents/Claude/kamion/artifacts")
LEAD = CENTRAL / "lead-s25"
INTEG = CENTRAL / "codex-build12-integ-s25"
OLD_RUN = CENTRAL / "codex-redo-runner-s25/runs/build12-redo2"
REDO = "e46d3f5cf"
MAIN = "cf3f7948273c8fe1b9c6708abffb904c77c5062d"
SLOPE = "019163f42e9509a2c76f1116c39408e215a084f9"
DIRECT = ("dw669-wiadukt", "dw669-starosielce", "dw678-09")
RADIUS = 400 / math.cos(math.pi / 64)
RING = 4200


def git(*args):
    return subprocess.check_output(("git", *args))


def files(rev):
    return set(git("ls-tree", "-r", "--name-only", rev, "--", "Data/Regions").decode().splitlines())


def read(rev, path):
    return git("show", f"{rev}:{path}").replace(b"\r\n", b"\n")


def digest(data):
    return hashlib.sha256(data).hexdigest()


def csv_rows(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))


def save(name, rows):
    with (ART / name).open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)


def mask(inputs, geometries, registry_mask):
    return shapely.union_all([registry_mask, *(geometries[path, value] for path, value in inputs.items()
                                                if path.startswith("Data/Regions/"))])


def main():
    namespace = {"__name__": "delta2_registry"}
    import sys
    from types import ModuleType
    registry = ModuleType(namespace["__name__"])
    sys.modules[registry.__name__] = registry
    registry_path = "tools/worldgen/regions.py"
    registry_bytes = read(MAIN, registry_path)
    assert registry_bytes == read(REDO, registry_path) == read(SLOPE, registry_path)
    exec(compile(registry_bytes, registry_path, "exec"), registry.__dict__)
    regions = registry.REGIONS
    footprints = {name: box(*reg.bbox) for name, reg in regions.items()}
    registry_mask = shapely.union_all(list(footprints.values()))
    rings = {name: box(reg.origin[0] - RING, reg.origin[1] - RING,
                       reg.origin[0] + RING, reg.origin[1] + RING) for name, reg in regions.items()}
    clearance_rings = {name: shapely.box(*(x + sign * (RING + RADIUS) for x, sign in
                          zip(reg.origin * 2, [-1, -1, 1, 1]))) for name, reg in regions.items()}

    inputs_by_rev = {}
    geometries = {}
    for rev in (REDO, MAIN, SLOPE):
        available = files(rev)
        inputs = {registry_path: digest(registry_bytes)}
        for name, reg in regions.items():
            path = f"Data/Regions/{name}/route_start.json"
            if path not in available:
                continue
            data = read(rev, path)
            key = inputs[path] = digest(data)
            if (path, key) not in geometries:
                ox, oy = reg.origin
                points = json.loads(data)["points_en"]
                geometries[path, key] = LineString([(ox + e, oy + n) for e, n in points]).buffer(
                    RADIUS, quad_segs=16)
        inputs_by_rev[rev] = inputs
    current = inputs_by_rev[MAIN]
    assert all(inputs_by_rev[SLOPE][path] in (key, inputs_by_rev[REDO].get(path)) for path, key in current.items())
    current_mask = mask(current, geometries, registry_mask)
    source_audit = {row["tile"]: row for row in csv_rows(INTEG / "far-field-inputs.csv")}
    source_manifests = {row["tile"]: row for row in csv_rows(INTEG / "source-manifests.csv")}
    main_paths = files(MAIN)
    queue = csv_rows(LEAD / "redo-runner/queue-build12.csv")
    assert set(source_audit) == {row["tile"] for row in queue}

    results, neighbors, timings = [], [], []
    masks = {}
    for row in queue:
        tile = row["tile"]
        assert tile in regions
        for direct in DIRECT:
            if tile == direct:
                continue
            a, b = footprints[tile], footprints[direct]
            if a.intersects(b) or clearance_rings[tile].intersects(b) or clearance_rings[direct].intersects(a):
                neighbors.append({"changed": direct, "neighbor": tile, "bbox_contact": a.intersects(b),
                                  "ring_reads_changed": clearance_rings[tile].intersects(b),
                                  "changed_ring_reads_neighbor": clearance_rings[direct].intersects(a)})

        qa_path = f"Data/Regions/{tile}/generated/far_field_qa.json"
        qa = json.loads(read(MAIN, qa_path))
        previous = qa["streaming_building_policy"]["inputs_sha256"]
        old_manifest = json.loads(read(MAIN, f"Data/SourceManifests/{tile}-far-field.manifest.json"))
        differences = sorted(path for path in previous.keys() | current.keys() if previous.get(path) != current.get(path))
        known = sorted(path for path in differences if previous.get(path) == inputs_by_rev[REDO].get(path))
        unknown = sorted(set(differences) - set(known))
        assert set(differences) == set(source_audit[tile]["paths"].split("; ")), tile
        signature = tuple(sorted(previous.items()))
        is_equal = False
        area = ring_area = ""
        if not unknown:
            if signature not in masks:
                original = mask(previous, geometries, registry_mask)
                masks[signature] = original.symmetric_difference(current_mask)
            delta = masks[signature]
            is_equal = delta.is_empty
            area = round(delta.area, 6)
            ring_area = round(delta.intersection(rings[tile]).area, 6)
        reconstructed = dict(old_manifest)
        for key in ("appearance_policy", "streaming_building_policy", "feature_counts",
                    "lod1_height_audit", "building_height_sources"):
            reconstructed[key] = qa[key]
        buildings = f"Data/Regions/{tile}/buildings.geojson"
        reconstructed["region_inputs_sha256"] = (
            {"region/buildings.geojson": digest(read(MAIN, buildings))} if buildings in main_paths else {})
        encoded = (json.dumps(reconstructed, ensure_ascii=False, indent=2, sort_keys=True) + "\n").encode()
        reconstructed_sha = digest(encoded)
        results.append({
            "reconstructed_redo2_matches": reconstructed_sha == source_manifests[tile]["lane_sha"],
            "reconstructed_redo2_sha": reconstructed_sha,
            "tile": tile, "lane_redo2": source_audit[tile]["lane"], "hash_mismatches": len(differences),
            "unknown_route_versions": "; ".join(unknown), "union_equal": is_equal,
            "union_delta_m2": area, "ring_delta_m2": ring_area,
            "old_manifest_same_policy": old_manifest.get("streaming_building_policy") == qa["streaming_building_policy"],
            "old_manifest_same_counts": old_manifest["feature_counts"] == qa["feature_counts"],
            "route_paths": "; ".join(differences),
        })

        if tile in {*DIRECT, "monki"}:
            log = (OLD_RUN / "logs" / f"{tile}.log").read_text(encoding="utf-8-sig", errors="replace")
            timings.extend({"tile": tile, "step": step, "seconds": seconds}
                           for step, seconds in re.findall(r" END (.+?) exit=0 seconds=([0-9.]+)", log)
                           if not step.startswith("slot "))

    save("far-field-audit.csv", results)
    save("neighbors.csv", neighbors)
    save("historical-timings.csv", timings)
    print("Registry:", len(regions), "routes:", len(current) - 1, "runner radius:", RING + RADIUS)
    print("Distinct known masks:", len(masks))
    print("Reconstruction matches:", Counter(row["reconstructed_redo2_matches"] for row in results))
    print("Union equality, unknown route versions:", Counter((r["union_equal"], bool(r["unknown_route_versions"])) for r in results))
    print("Positive in-ring differences:", [r["tile"] for r in results if r["ring_delta_m2"] and r["ring_delta_m2"] > 0])
    print("Positive global differences:", Counter(r["union_delta_m2"] for r in results))
    print("Bbox neighbors:", [r for r in neighbors if r["bbox_contact"]])
    print("Runner neighbor counts:", Counter(r["changed"] for r in neighbors))
    print("Old manifests policy/counts matches:", Counter((r["old_manifest_same_policy"], r["old_manifest_same_counts"]) for r in results))


if __name__ == "__main__":
    main()

