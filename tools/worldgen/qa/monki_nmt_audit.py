"""Verify the Mońki NMT inputs offline without writing any region products."""

import json
from collections import Counter

import numpy as np
from scipy import ndimage

from tools.worldgen import regions, terrain
from tools.worldgen.sources import MANIFEST_DIR, REPO_ROOT, load_manifest, sha256_of


def checked_sheets(manifest_id):
    manifest_path = MANIFEST_DIR / f"{manifest_id}.json"
    print(f"{manifest_id} manifest SHA-256: {sha256_of(manifest_path)}")
    for record in load_manifest(manifest_id)["files"]:
        path = REPO_ROOT / record["local_path"]
        if path.stat().st_size != record["size_bytes"] or sha256_of(path) != record["sha256"]:
            raise SystemExit(f"Size or SHA-256 mismatch: {path}")
        print(f"  {path.name}: {record['size_bytes']} B | {record['sha256']}")
        yield record["godlo"], path


def main():
    region = regions.get("monki")
    bbox = region.bbox
    west_x, south_y, _, north_y = bbox
    config = regions.authored_sources(region.id)
    year = config["pins"]["nmt_year"]
    primary = dict(checked_sheets(f"gugik-nmt-{year}-{region.id}"))
    fallback = dict(checked_sheets(config["nmt_fallback_manifest"]))
    original = terrain.mosaic_nodes(list(primary.values()), bbox)
    missing = ~np.isfinite(original)
    rows, cols = np.nonzero(missing)
    xs, ys = west_x + cols, north_y - rows
    # Inspect the values straight from the ASC files at all missing coordinates.
    raw_nodata = np.zeros(len(rows), dtype=bool)
    for sheet, path in primary.items():
        hdr, asc = terrain.read_asc(path)
        i = (xs - hdr["xllcenter"]).astype(int)
        j = (hdr["yllcenter"] + asc.shape[0] - 1 - ys).astype(int)
        within = (i >= 0) & (i < asc.shape[1]) & (j >= 0) & (j < asc.shape[0])
        values = asc[j[within], i[within]]
        is_nodata = values == hdr["nodata_value"]
        raw_nodata[within] |= is_nodata
        print(f"ASC {sheet}: {is_nodata.sum()}/{within.sum()} raw NoData among missing nodes within raster")
        if not is_nodata.all():
            raise SystemExit(f"Missing node with a non-NoData raw value: {sheet}")
    if not raw_nodata.all():
        raise SystemExit("Some missing nodes are outside the ASC extents")
    labels, count = ndimage.label(missing, structure=np.ones((3, 3)))
    sizes = Counter(np.bincount(labels.ravel())[1:].tolist())
    print(f"NoData components: {count}; sizes (samples: components) {sorted(sizes.items())}")
    print(f"West edge missing: {list(zip(xs[cols == 0].tolist(), ys[cols == 0].tolist()))}")
    east = cols == original.shape[1] - 1
    print(f"East edge missing: {list(zip(xs[east].tolist(), ys[east].tolist()))}")

    repaired = original.copy()
    filled = terrain.fill_nmt_from_sheets(repaired, bbox, list(fallback.values()))
    source_hits = np.zeros(len(rows), dtype=int)
    for sheet, path in fallback.items():
        candidate = terrain.mosaic_nodes([path], bbox)
        hits = np.isfinite(candidate[rows, cols])
        np.testing.assert_array_equal(repaired[rows[hits], cols[hits]], candidate[rows[hits], cols[hits]])
        source_hits += hits
        print(f"2025 {sheet}: {hits.sum()} source samples supplied")
    if np.count_nonzero(~np.isfinite(repaired)) or not np.all(source_hits == 1) or filled != len(rows):
        raise SystemExit("Incomplete or ambiguous fallback coverage")
    np.testing.assert_array_equal(repaired[~missing], original[~missing])
    print(f"Core NoData: {len(rows)} -> 0; existing nodes changed: 0; IDW: 0")

    pilot = dict(checked_sheets("wave-offline-nmt-dk65-grajewo-01"))
    edge = terrain.mosaic_nodes(list(pilot.values()), (west_x, south_y, west_x, north_y))[:, 0]
    np.testing.assert_array_equal(repaired[missing[:, 0], 0], edge[missing[:, 0]])
    graph_path = REPO_ROOT / "Data" / "Regions" / region.id / "roads.graph.json"
    graph = json.loads(graph_path.read_text(encoding="utf-8"))
    crossing, = {y for e in graph["edges"] if e["osm_way"] == 98072434
                 for x, y in (e["geometry"][0], e["geometry"][-1]) if x == west_x}
    grid_y = np.arange(south_y, north_y + 1)
    for label, heights in (("before", original), ("after", repaired)):
        valid = np.isfinite(heights[:, 0]) & np.isfinite(edge)
        delta = np.abs(heights[valid, 0] - edge[valid])
        dk65 = np.interp(crossing, grid_y, heights[::-1, 0]) - np.interp(crossing, grid_y, edge[::-1])
        print(f"West seam {label}: {valid.sum()}/{len(edge)} pairs; "
              f"p50/p95/max = {np.median(delta):.3f}/{np.percentile(delta, 95):.3f}/{delta.max():.3f} m; "
              f"DK65 |delta| = {abs(dk65):.3f} m")


if __name__ == "__main__":
    main()
