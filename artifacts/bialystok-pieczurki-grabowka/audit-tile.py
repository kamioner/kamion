"""Verify artifacts against manifests and record the tile-side seam inventory."""
import argparse
from hashlib import file_digest, sha256
import json
from pathlib import Path
import re
import sys

import numpy as np
import rasterio
import yaml

ROOT = Path.cwd()
sys.path.insert(0, str(ROOT / "tools/worldgen"))
from roadgraph import edge_osm_way

TILE = "bialystok-pieczurki-grabowka"
BBOX = (783115, 593151, 785163, 595199)
region_dir = ROOT / "Data/Regions" / TILE
raw = ROOT / "Data/raw/derived" / TILE
output = ROOT / "artifacts" / TILE


def read(path):
    return json.loads(path.read_text(encoding="utf-8"))


def hash_file(path, normalise=False):
    if normalise:
        return sha256(path.read_bytes().replace(b"\r\n", b"\n")).hexdigest()
    with path.open("rb") as stream:
        return file_digest(stream, "sha256").hexdigest()


def verify(path, expected, normalise=False):
    actual = hash_file(path, normalise)
    if actual != expected:
        raise ValueError(f"{path}: {actual} != {expected}")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--region-only", action="store_true")
    args = parser.parse_args()
    region = yaml.safe_load((region_dir / "region.yaml").read_text(encoding="utf-8"))
    terrain = read(region_dir / "terrain.json")
    graph = read(region_dir / "roads.graph.json")
    build = read(region_dir / "build_manifest.json")
    for record in region["sources"]:
        verify(ROOT / record["manifest"], record["manifest_sha256"])
    heightmap = raw / "heightmap_2049.r16"
    for filename, digest in build["sha256"].items():
        verify(heightmap if filename.startswith("heightmap.") else region_dir / filename, digest)
    verify(heightmap, terrain["sha256_r16"])
    assert terrain["missing_samples"] == 0
    assert terrain["samples"] == [2049, 2049]
    assert tuple(terrain["bbox"]) == BBOX
    height = np.fromfile(heightmap, dtype="<u2").reshape(2049, 2049)
    encoding = terrain["encoding"]
    anchor = encoding["offset_m"] + height[1024, 1024] * encoding["scale_m_per_unit"]
    assert abs(anchor - region["origin"]["z"]) < 0.006
    ortho = raw / "ortho_0p25m.tif"
    with rasterio.open(ortho) as raster:
        assert (raster.width, raster.height, raster.count) == (8192, 8192, 3)
        assert tuple(raster.bounds) == BBOX and raster.crs.to_epsg() == 2180
        assert raster.res == (0.25, 0.25)
    stamp = (raw / "ortho_0p25m.src").read_text(encoding="utf-8").strip()
    assert stamp.endswith(":full-mask-v1")

    data = {"bbox_epsg2180": BBOX, "origin": region["origin"], "nodes": len(graph["nodes"]),
            "edges": len(graph["edges"]), "buildings": len(read(region_dir / "buildings.geojson")["features"]),
            "nmt": {"size": terrain["samples"], "missing": terrain["missing_samples"], "anchor_decoded_m": anchor,
                    "bytes": heightmap.stat().st_size, "sha256": terrain["sha256_r16"]},
            "ortho": {"size": [8192, 8192], "pixel_m": 0.25, "missing_source_pixels": 0,
                      "bytes": ortho.stat().st_size, "sha256": hash_file(ortho)}}

    seams = {side: [] for side in "NESW"}
    for node in graph["nodes"]:
        if not node.get("boundary"):
            continue
        x, y = node["x"], node["y"]
        side = next(side for side, value, limit in
                    (("N", y, BBOX[3]), ("E", x, BBOX[2]), ("S", y, BBOX[1]), ("W", x, BBOX[0])) if value == limit)
        adjacent = [e for e in graph["edges"] if node["id"] in (e["from"], e["to"])]
        seams[side].append({"node": node["id"], "e": x, "n": y, "nmt_z_m": node["z_terrain"],
                            "edges": [{"way": edge_osm_way(e["id"]), "ends_here": e["to"] == node["id"],
                                       "attributes": {k: v["v"] for k, v in e["attrs"].items()
                                                      if k in {"highway", "name", "lanes", "width", "oneway",
                                                               "hgv", "maxheight", "maxweight", "access"}}}
                                      for e in adjacent]})
    for side in seams:
        seams[side].sort(key=lambda row: (row["e"], row["n"]))
    data["boundary_counts"] = {side: len(rows) for side, rows in seams.items()}
    (output / "seam-own-side.json").write_text(json.dumps(seams, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    if not args.region_only:
        generated = region_dir / "generated"
        manifest = read(generated / "world_manifest.json")
        for key, digest in manifest["sources_sha256"].items():
            if key != "heightmap.r16 (Data/raw)" and digest:
                verify(region_dir / key, digest, normalise=True)
        chunks = manifest["chunks"]
        expected = {(i, j) for i in range(8) for j in range(8)}
        high_coords, low_files = set(), set()
        totals = {"high": 0, "low": 0}
        for chunk in chunks:
            high = ROOT / chunk["file"]
            low = ROOT / chunk["low"]["file"]
            match = re.fullmatch(r"chunk_(\d+)_(\d+)\.glb", high.name)
            high_coords.add(tuple(map(int, match.groups())))
            low_files.add(low.name)
            for path, tier, entry in [(high, "high", chunk), (low, "low", chunk["low"])]:
                verify(path, entry["sha256"])
                assert path.stat().st_size == entry["bytes"]
                totals[tier] += entry["bytes"]
            instance = chunk["instances"]
            verify(ROOT / instance["file"], instance["sha256"])
        assert len(chunks) == 64 and high_coords == expected and len(low_files) == 64
        qa = read(generated / "streetscape_qa.json")
        frames = qa["mesh_budget"]["frame_estimate"]
        data["world"] = {"chunks_high": len(high_coords), "chunks_low": len(low_files), "bytes": totals,
                         "derived_bytes": sum(p.stat().st_size for p in raw.rglob("*") if p.is_file()),
                         "peak_frame_estimate": {tier: max(frames, key=lambda fr: fr["tris_" + tier])
                                                 for tier in ("high", "low")}}
        route = read(region_dir / "route_start.json")
        data["route"] = {k: route[k] for k in ("region", "length_m") if k in route}
        data["route"]["fields"] = sorted(route)
    (output / ("audit-region.json" if args.region_only else "audit-world.json")).write_text(
        json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(data, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
