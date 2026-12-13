"""Verify the tile's raster and world products against the accepted manifest values."""
import argparse
import hashlib
import json
from pathlib import Path

import numpy as np
import rasterio
import yaml


RID = "bialystok-dojlidy-gorne"
BBOX = [781067, 587007, 783115, 589055]


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8"))


def record(root, entry, digest_key="sha256"):
    relative = entry["file"]
    path = root / relative
    with path.open("rb") as stream:
        digest = hashlib.file_digest(stream, "sha256").hexdigest()
    length = path.stat().st_size
    if digest != entry[digest_key] or length != entry.get("bytes", length):
        raise ValueError(f"Niezgodny produkt: {relative}")
    return {"file": relative, "sha256": digest, "bytes": length}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("staging", type=Path)
    parser.add_argument("output", type=Path)
    parser.add_argument("--world", action="store_true")
    args = parser.parse_args()
    root = args.staging.resolve()
    region = root / "Data/Regions" / RID
    meta = yaml.safe_load((region / "region.yaml").read_text(encoding="utf-8"))
    terrain = read_json(region / "terrain.json")
    ortho = read_json(region / "ortho.json")
    assert [meta["bbox"][key] for key in ("xmin", "ymin", "xmax", "ymax")] == BBOX
    assert [meta["origin"][axis] for axis in ("x", "y")] == [782091, 588031]
    assert terrain["bbox"] == ortho["bounds"] == BBOX
    assert terrain["samples"] == [2049, 2049] and terrain["missing_samples"] == 0
    assert ortho["source_mask"] == {"total_pixels": 8192**2, "missing_pixels": 0}
    assert terrain["height_datum"] == "PL-EVRF2007-NH (EPSG:9651)"
    height = record(root, {"file": terrain["encoding"]["file"], "sha256": terrain["sha256_r16"],
                           "bytes": 2049**2 * 2})
    values = np.memmap(root / height["file"], dtype="<u2", mode="r", shape=(2049, 2049))
    z0 = terrain["encoding"]["offset_m"] + int(values[1024, 1024]) * terrain["encoding"]["scale_m_per_unit"]
    assert abs(z0 - meta["origin"]["z"]) <= 0.006
    image = record(root, ortho)
    with rasterio.open(root / image["file"]) as dataset:
        assert (dataset.height, dataset.width, dataset.count) == (8192, 8192, 3)
        assert tuple(dataset.bounds) == tuple(BBOX) and dataset.crs.to_epsg() == 2180
        assert dataset.res == (0.25, 0.25)
    report = {"bbox": BBOX, "origin": meta["origin"], "r16": height, "ortho": image,
              "build_region_source_manifests": [
                  record(root, {"file": m["manifest"], "sha256": m["manifest_sha256"]})
                  for m in meta["sources"]]}
    if args.world:
        manifest = read_json(region / "generated/world_manifest.json")
        chunks = manifest["chunks"]
        assert {chunk["id"] for chunk in chunks} == {f"{i}_{j}" for i in range(8) for j in range(8)}
        assert len(chunks) == 64
        report.update(chunks_high=[record(root, chunk) for chunk in chunks],
                      chunks_low=[record(root, chunk["low"]) for chunk in chunks],
                      chunk_instances=[record(root, chunk["instances"]) for chunk in chunks])
    args.output.write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"Zgodne bbox, kotwica, 2049² r16 i RGB 8192², SHA-256 manifestów i rastrów. Z: {z0:.4f} m.")
    if args.world:
        print("64 High, 64 Low i 64 pliki instancji: zgodne SHA-256.")


if __name__ == "__main__":
    main()
