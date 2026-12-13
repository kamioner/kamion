"""Reapply the paired Starosielce overrides after build_region, before build_world.

Run with --output <staging> to stage the two graphs, manifests and heightmap.
The shared raw cache and generated worlds are never written here.
"""
import argparse
import json
import os
from pathlib import Path

import numpy as np
import pandas as pd
import pyogrio
from shapely.geometry import LineString, box
from PIL import Image

import osm_extract
import regions
import roadgraph
import terrain
from build_region import REGIONS_DIR, RAW_ROOT, REPO_ROOT, load_manifest, sha256_of, sha_bytes, write_json

CONFIG = REGIONS_DIR / "bialystok-starosielce-zachod/seams.authored.json"


def open_loop(roads, config):
    """Split at one omitted OSM segment. Preserve both directions and all source node IDs."""
    way = config["service_way"]
    loop = roads[roads.osm_id == way]
    row, = loop.itertuples()
    if row.highway != "service":
        raise ValueError(f"Stale service override w{way}")
    ids = row.node_ids
    i, = [j for j in range(1, len(ids)-2) if list(ids[j:j+2]) == config["omit_segment"]]
    parts = []
    for span in (slice(None, i+1), slice(i+1, None)):
        part = loop.copy()
        part.at[row.Index, "node_ids"] = ids[span]
        part.at[row.Index, "geometry"] = LineString(row.geometry.coords[span])
        parts.append(part)
    return pd.concat([roads[roads.osm_id != way], *parts], ignore_index=True)


def east_seam(z, bbox, spec):
    """Use the adjoining survey at the east edge, with a smooth transition on the 1 m grid."""
    record, = [f for f in load_manifest(spec["source"])["files"] if f["godlo"] == spec["sheet"]]
    path = REPO_ROOT / record["local_path"]
    if sha256_of(path) != record["sha256"]:
        raise ValueError(f"Wrong NMT sheet {path}")
    width = spec["blend_m"]
    _, south, east, north = bbox
    strip = terrain.mosaic_nodes([path], (east-width, south, east, north))
    rows = np.isfinite(strip[:, -1])
    if not rows.any():
        raise ValueError("Incomplete east seam coverage")
    u = np.linspace(0, 1, width+1)
    # Narrow the transition near the southern neighbour. Keep its entire row,
    # including the common corner, and match the eastern survey everywhere above it.
    south_dist = np.arange(len(z))[::-1, None]
    east_dist = np.arange(width+1)[::-1]
    v = np.clip(south_dist / np.maximum(1, east_dist), 0, 1)
    w = (u*u*(3-2*u))[None, :] * (v*v*(3-2*v))
    local = z[:, -width-1:]
    # The sheet footprint is oblique. Outside it the two tiles use the same 2022 survey.
    mask = np.isfinite(strip)
    local[mask] += (strip[mask] - local[mask]) * w[mask]


def road_layers(region):
    frames = []
    for layer in ("OT_SKJZ_L", "OT_SKDR_L"):
        for county in region.powiaty:
            path, = (RAW_ROOT / "gugik" / f"bdot10k-{county}" / "gpkg").glob(f"*__{layer}.gpkg")
            frame = pyogrio.read_dataframe(path, bbox=box(*region.bbox).buffer(50).bounds)
            frame["layer"] = layer
            frames.append(frame)
    keys = ["layer", "LOKALNYID"]
    return pd.concat(frames, ignore_index=True).sort_values(keys).drop_duplicates(keys).reset_index(drop=True)


def stage(rid, layers, config, output):
    region = regions.get(rid)
    src, dst = REGIONS_DIR / rid, output / rid
    dst.mkdir(parents=True, exist_ok=True)
    graph = json.loads((src / "roads.graph.json").read_bytes())
    manifest = json.loads((src / "build_manifest.json").read_bytes())
    hashes = manifest["sha256"]
    roads = layers["roads"]
    roads = open_loop(roads[roads.geometry.intersects(box(*region.bbox).buffer(1))], config)
    rebuilt = roadgraph.build(roads, layers["points"], region.bbox, bdot_roads=road_layers(region),
                              authored_speeds=roadgraph.load_authored_speeds(),
                              authored_truck_access=roadgraph.load_authored_truck_access())
    # Keep unrelated pinned edges, including the older Porosly attribute schema.
    def selected(e):
        if e["osm_way"] == config["service_way"]:
            return True
        return rid == config["tiles"][0] and e["id"] in config["junction_edges"]

    before = [e for e in graph["edges"] if selected(e)]
    after = [e for e in rebuilt["edges"] if selected(e)]
    if not any(e["osm_way"] == config["service_way"] for e in after):
        raise ValueError(f"No service road in {rid}")
    edges = [e for e in graph["edges"] if not selected(e)] + after
    graph["edges"] = sorted(edges, key=lambda e: e["id"])
    affected = {e[k] for e in before + after for k in ("from", "to")}
    nodes = {n["id"]: n for n in graph["nodes"] if n["id"] not in affected}
    nodes.update({n["id"]: n for n in rebuilt["nodes"] if n["id"] in affected})
    graph["nodes"] = [nodes[k] for k in sorted(nodes)]
    if {e[k] for e in edges for k in ("from", "to")} != set(nodes):
        raise ValueError(f"Unmatched graph nodes in {rid}")
    meta = json.loads((src / "terrain.json").read_bytes())
    sheets = []
    for f in load_manifest(meta["source_manifest"])["files"]:
        path = REPO_ROOT / f["local_path"]
        if sha256_of(path) != f["sha256"]:
            raise ValueError(f"Wrong NMT sheet {path}")
        sheets.append(path)
    z = terrain.mosaic_nodes(sheets, region.bbox)
    western = rid == config["tiles"][1]
    if western:
        east_seam(z, region.bbox, config["east_nmt"])
        q, enc = terrain.encode_u16(z)
        meta["encoding"].update(enc)
        meta["sampling"] = "Exact NMT nodes except the east survey transition documented in seam_override."
        meta["seam_override"] = config["east_nmt"]
        meta["stats_m"] = {k: round(float(fn(z)), 3) for k, fn in
                           (("min", np.min), ("max", np.max), ("mean", np.mean))}
        data = q.tobytes()
        meta["sha256_r16"] = hashes["heightmap.r16 (not in git)"] = sha_bytes(data)
        (dst / "heightmap_2049.r16").write_bytes(data)
        Image.fromarray(q).save(dst / "heightmap_2049.png")
        hashes["terrain.json"] = write_json(dst / "terrain.json", meta)
    for n in graph["nodes"]:
        if n["id"] in affected or (western and region.bbox[2] - n["x"] <= config["east_nmt"]["blend_m"]):
            height = terrain.sample(z, region.bbox, n["x"], n["y"])
            n["z_terrain"] = round(height, 2) if np.isfinite(height) else None
    hashes["roads.graph.json"] = write_json(dst / "roads.graph.json", graph, compact=True)
    write_json(dst / "build_manifest.json", manifest)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", required=True, type=Path)
    args = parser.parse_args()
    os.environ["KAMION_OFFLINE"] = "1"
    osm_extract.CACHE_DIR = args.output / "cache"
    layers = osm_extract.load_layers()
    config = json.loads(CONFIG.read_bytes())
    for rid in config["tiles"]:
        stage(rid, layers, config, args.output)
