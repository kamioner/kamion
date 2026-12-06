"""Measure the height step at a shared tile edge, on the same OSM way in High GLBs.

    python tools/worldgen/qa/seam_z.py a:b [a:b ...] [--ways 123,456] [--json out.json]
    [--world TILE=D:/scratch/world] [--overrides]

Exit codes: 0 for passing measurements on every requested pair, 1 for a measured
failure, 2 for incomplete measurement coverage (including unmatched pairs).
"""
from __future__ import annotations

import argparse
from dataclasses import dataclass
import json
from pathlib import Path
import sys

import numpy as np
import yaml

ROOT = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))
sys.path.insert(0, str(Path(__file__).resolve().parent))
from s8_seam_z import TOL_M  # noqa: E402
import seam_section as SS  # noqa: E402
from roads.seam_taper import shared_edge  # noqa: E402
from roads.network import SURFACE_MAT  # noqa: E402

MATCH_M = 0.05  # tolerance of the clipped graph coordinates
DISTANCES = (0.05, 0.15, 0.30, 0.50, 1.0, 2.0, 5.0, 10.0)
LATERALS = (-1.0, 0.0, 1.0)  # metres along the tile edge, relative to the axis
MATERIALS = set(SURFACE_MAT.values()) | {"road_asphalt", "road_asphalt_new"}
LAYER_RESOLUTION_M = 0.02  # keep separately resolved surfaces beyond this distance


@dataclass(frozen=True)
class End:
    node: str
    way: int
    highway: str
    xy: tuple
    inward: tuple
    bridge: bool
    surface: str | None


def boundary(tile: str) -> list[End]:
    graph = json.loads((ROOT / "Data/Regions" / tile / "roads.graph.json").read_bytes())
    nodes = {n["id"]: n for n in graph["nodes"] if n.get("boundary")}
    ends = {}
    for edge in graph["edges"]:
        attrs = {k: v["v"] for k, v in edge["attrs"].items()}
        way = int(edge["osm_way"])
        for side, index, step in (("from", 0, 1), ("to", -1, -1)):
            node_id = edge[side]
            if node_id not in nodes:
                continue
            node = nodes[node_id]
            xy = (node["x"], node["y"])
            geom = np.asarray(edge["geometry"], float)[:, :2]
            delta = geom[index + step] - geom[index]
            length = np.linalg.norm(delta)
            if length:
                # A reverse edge of a two-way carriageway describes the same physical end.
                tangent = tuple(np.round(delta / length, 8))
                end = End(node_id, way, attrs["highway"], xy, tangent,
                          attrs.get("bridge") not in (None, False, "no"), attrs.get("surface"))
                ends[(node_id, way, tangent)] = end
    return list(ends.values())


def matched_ends(a: list[End], b: list[End], seam: dict):
    axis = 0 if seam["axis"] == "x" else 1
    normal = np.asarray(seam["normal_ab"])
    left = [e for e in a if on_edge(e, seam, axis) and np.dot(e.inward, normal) < 0]
    right = [e for e in b if on_edge(e, seam, axis) and np.dot(e.inward, normal) > 0]

    def nearest(end, others):
        candidates = [e for e in others if e.way == end.way and
                      np.linalg.norm(np.subtract(e.xy, end.xy)) < MATCH_M]
        return min(candidates, key=lambda e: (np.linalg.norm(np.subtract(e.xy, end.xy)),
                                              np.dot(e.inward, end.inward), e.node, e.inward), default=None)

    for end in sorted(left, key=lambda e: (e.xy, e.way, e.node)):
        other = nearest(end, right)
        if other is not None and nearest(other, left) == end:
            yield end, other


def on_edge(end, seam, axis):
    return (abs(end.xy[axis] - seam["at"]) < MATCH_M and
            seam["lo"] <= end.xy[1 - axis] <= seam["hi"])


def road_hits(hits, end):
    """Use the tagged structure and prefer the tagged surface when two materials overlap."""
    layer = "bridge" if end.bridge else "road"
    candidates = [(k, z) for k, values in hits.items() for z in values if k.startswith(layer + "/")]
    expected = SURFACE_MAT.get(end.surface)
    preferred = [(k, z) for k, z in candidates if k.split("/")[1] == expected or
                 (expected == "road_asphalt" and k.endswith("/road_asphalt_new"))]
    return preferred or candidates


def section(tile, region, end, normal, tangent, world=None):
    origin = np.array([region["origin"]["x"], region["origin"]["y"]])
    centre = np.asarray(end.xy) - origin
    slope = np.asarray(end.inward) / np.dot(end.inward, normal)
    triangles = {}
    for layer in ("road", "bridge", "road_collision"):
        for material, tris in SS.tris(ROOT, tile, layer, centre, world=world).items():
            if material in MATERIALS or (layer == "road_collision" and material == "collision_asphalt"):
                triangles[f"{layer}/{material}"] = tris

    offsets = [(d, lateral) for d in DISTANCES for lateral in LATERALS]
    points = np.array([centre + d * slope + lateral * tangent for d, lateral in offsets])
    profiles = {key: SS.locate_all(tris, points) for key, tris in triangles.items()}
    rows = []
    for i, (d, lateral) in enumerate(offsets):
        hits = {key: sorted({round(float(z), 4) for z in values[i]})
                for key, values in profiles.items() if len(values[i])}
        candidates = road_hits(hits, end)
        values = sorted({z for _, z in candidates})
        material, z = (max(candidates, key=lambda hit: hit[1])
                       if values and values[-1] - values[0] <= LAYER_RESOLUTION_M else (None, None))
        colliders = hits.get("road_collision/collision_asphalt", ())
        physical = sorted({min(colliders, key=lambda h: abs(h - z0))
                           for z0 in values}) if colliders else []
        collision = min(physical, key=lambda h: abs(h - z)) if z is not None and physical else None
        rows.append(dict(inside_m=d, lateral_m=lateral, material=material, lod0=z,
                         collision=collision, lod0_candidates=values, collision_candidates=physical, hits=hits))
    return rows


def at_edge(section, key):
    """Extrapolate the nearest two centre hits to the tile edge."""
    near = [r for r in section if r["lateral_m"] == 0 and r["inside_m"] <= 0.30 and r[key + "_candidates"]]
    if len(near) < 2:
        return None, []
    a, b = near[:2]
    da, db = a["inside_m"], b["inside_m"]

    def extrapolate(za, zb):
        return round(za - da * (zb - za) / (db - da), 3)

    estimate = extrapolate(a[key], b[key]) if a[key] is not None and b[key] is not None else None
    bounds = [extrapolate(za, zb) for za in a[key + "_candidates"] for zb in b[key + "_candidates"]]
    return estimate, bounds


def compare(sa, sb, key):
    (za, a), (zb, b) = [at_edge(s, key) for s in (sa, sb)]
    limits = [round(min(b) - max(a), 3), round(max(b) - min(a), 3)] if a and b else None
    delta = round(zb - za, 3) if za is not None and zb is not None else None
    if delta is not None:
        status = "FAIL" if abs(delta) > TOL_M else "PASS"
    elif limits is None:
        status = "UNVERIFIED"
    elif limits[0] > TOL_M or limits[1] < -TOL_M:
        status = "FAIL"
    elif max(abs(x) for x in limits) <= TOL_M:
        status = "PASS"
    else:
        status = "UNVERIFIED"
    return za, zb, delta, limits, status


def measure(ta: str, tb: str, ways: set[int] | None = None, worlds=None) -> list[dict]:
    regions = [yaml.safe_load((ROOT / "Data/Regions" / t / "region.yaml").read_bytes()) for t in (ta, tb)]
    boxes = [tuple(r["bbox"][k] for k in ("xmin", "ymin", "xmax", "ymax")) for r in regions]
    seam = shared_edge(*boxes)
    if seam is None:
        return []
    normal = np.asarray(seam["normal_ab"])
    tangent = np.array([-normal[1], normal[0]])
    worlds = worlds or {}
    rows = []
    for a, b in matched_ends(boundary(ta), boundary(tb), seam):
        if ways and a.way not in ways:
            continue
        sa = section(ta, regions[0], a, -normal, tangent, worlds.get(ta))
        sb = section(tb, regions[1], b, normal, tangent, worlds.get(tb))
        za, zb, dz, lod0_range, render = compare(sa, sb, "lod0")
        ca, cb, dc, collision_range, physics = compare(sa, sb, "collision")
        status = next((s for s in ("FAIL", "UNVERIFIED") if s in (render, physics)), "PASS")
        rows.append(dict(a=ta, b=tb, osm_way=a.way, highway=a.highway, node_a=a.node, node_b=b.node,
                         xy=list(a.xy), z_a=za, z_b=zb, dz=dz, collision_a=ca, collision_b=cb,
                         collision_dz=dc, lod0_dz_range=lod0_range, collision_dz_range=collision_range,
                         ok=status == "PASS", status=status,
                         sections={ta: sa, tb: sb}))
    return rows


def main(argv=None) -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("pairs", nargs="+")
    parser.add_argument("--ways")
    parser.add_argument("--json", type=Path)
    parser.add_argument("--world", action="append", default=[], metavar="TILE=PATH")
    parser.add_argument("--overrides", action="store_true")
    args = parser.parse_args(argv)
    ways = {int(w) for w in args.ways.split(",")} if args.ways else None
    worlds = {tile: Path(path) for tile, path in (item.split("=", 1) for item in args.world)}
    rows = []
    missing = False
    for pair in args.pairs:
        ta, tb = pair.split(":")
        pair_rows = measure(ta, tb, ways, worlds)
        if not pair_rows:
            scope = f" (--ways {args.ways})" if ways else ""
            print(f"{ta} | {tb}: no matching boundary endpoints on the same OSM way{scope}")
            missing = True
        rows.extend(pair_rows)
    for r in rows:
        print(f"{r['a']} | {r['b']} way {r['osm_way']} {tuple(r['xy'])}: {r['z_a']} / {r['z_b']} "
              f"dz {r['dz'] if r['dz'] is not None else r['lod0_dz_range']}, "
              f"collision {r['collision_dz'] if r['collision_dz'] is not None else r['collision_dz_range']} {r['status']}")
        if args.overrides and r["status"] == "FAIL" and r["dz"] is not None and abs(r["dz"]) > TOL_M:
            zm = round((r["z_a"] + r["z_b"]) / 2, 3)
            for tile, node in ((r["a"], r["node_a"]), (r["b"], r["node_b"])):
                print(f'# {tile}\n  - id: seam-z-w{r["osm_way"]}-{int(r["xy"][0])}-{int(r["xy"][1])}\n'
                      f'    target: {{node: "{node}"}}\n'
                      f'    reason: "Candidate seam datum from GLB. Verify clearance and approach grades (ADR 0292)."\n'
                      f'    confidence: "WORKING_VALUE"\n    set: {{z: {zm}}}')
    if args.json:
        args.json.parent.mkdir(parents=True, exist_ok=True)
        args.json.write_text(json.dumps(rows, indent=1), encoding="utf-8")
    return 1 if any(r["status"] == "FAIL" for r in rows) else 2 if missing or not all(r["ok"] for r in rows) else 0


if __name__ == "__main__":
    sys.exit(main())
