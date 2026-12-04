"""Authored pedestrian rail crossings, fitted to the emitted rail heads (B-272)."""

import numpy as np
from shapely import LineString, Point

from roads.meshing import grid_tris
from . import rail as RL
from .furniture import SurfaceTop

DECK_DROP_M = 0.015  # WORKING_VALUE: top of the pedestrian panels below the rail heads
EDGE_CLEARANCE_M = 0.005  # WORKING_VALUE: manufacturing/mesh clearance on the outside of each head
APPROACH_LIFT_M = 0.006  # WORKING_VALUE: separation from the terrain at the tie-in
SIDE_EMBED_M = 0.02  # WORKING_VALUE: overlap with the ground mesh at the sides of the raised panels
MESH_STEP_M = 0.25


def _section(edge, u, length):
    """Intersect the rail edge (u, v, z) with each section across the walking direction."""
    first, last = edge[:-1], edge[1:]
    delta = last - first
    hits = ((np.minimum(first[:, 0], last[:, 0]) <= u[:, None])
            & (np.maximum(first[:, 0], last[:, 0]) > u[:, None])
            & (np.minimum(first[:, 1], last[:, 1]) < length)
            & (np.maximum(first[:, 1], last[:, 1]) > 0))
    if not np.all(hits.sum(axis=1) == 1):
        raise ValueError("rail edge does not cross the full width exactly once")
    index = hits.argmax(axis=1)
    fraction = (u - first[index, 0]) / delta[index, 0]
    vz = first[index, 1:] + fraction[:, None] * delta[index, 1:]
    return vz, np.hypot(1, delta[index, 1] / delta[index, 0])


def _rail_bands(parts, u, start, frame, length, head_count):
    # Each part has one ribbon per head: outer bottom, outer top, inner top, inner bottom.
    # Group by track before choosing the gauge side, independently of walking direction.
    by_track = {}
    for part in parts:
        head = part.V.reshape(-1, 4, 3)[:, 1:3].copy()
        head[:, :, :2] = (head[:, :, :2] - start) @ frame
        edges = sorted((_section(head[:, k], u, length) for k in (0, 1)), key=lambda edge: edge[0][len(u) // 2, 0])
        by_track.setdefault(part.src, []).append(edges)
    bands = []
    for heads in by_track.values():
        heads.sort(key=lambda edges: edges[0][0][len(u) // 2, 0])
        if len(heads) % 2:
            raise ValueError("incomplete rail pair")
        for i, edges in enumerate(heads):
            low, high = (edge.copy() for edge, _ in edges)
            low[:, 0] -= edges[0][1] * (RL.FLANGEWAY if i % 2 else EDGE_CLEARANCE_M)
            high[:, 0] += edges[1][1] * (EDGE_CLEARANCE_M if i % 2 else RL.FLANGEWAY)
            bands.append((low, high))
    if len(bands) != head_count:
        raise ValueError(f"expected {head_count} rail heads, found {len(bands)}")
    return sorted(bands, key=lambda band: band[0][len(u) // 2, 0])


def _make(buf, plan, entry, ground_at):
    start, end = np.asarray(entry["axis_epsg2180"], float) - plan.origin
    axis = end - start
    length = float(np.linalg.norm(axis))
    width = float(entry["width_m"])
    if not np.isfinite([*start, *end, width]).all() or length <= 0 or width <= 0:
        raise ValueError("finite axis and positive length/width required")
    forward = axis / length
    # Columns of the frame are transverse u (right) and along v (forward), in CCW order.
    frame = np.column_stack(([forward[1], -forward[0]], forward))
    outline = LineString([start, end]).buffer(width / 2, cap_style="flat")
    if (plan.tile_local is not None and not plan.tile_local.covers(outline)) or outline.intersects(plan.road_poly):
        raise ValueError("outline crosses the tile boundary or overlaps a road")
    if any(t.a["bridge"] and t.line.intersects(outline) for t in plan.tracks):
        raise ValueError("outline intersects a rail bridge")
    ids = entry["osm_nodes"]
    if len(set(ids)) != len(ids) or not ids:
        raise ValueError("expected distinct pedestrian crossing node IDs")
    source_nodes = {n["osm_node"]: n for n in plan.pedestrian_nodes}
    for node_id in ids:
        if node_id not in source_nodes or not outline.covers(Point(source_nodes[node_id]["xy"] - plan.origin)):
            raise ValueError(f"pedestrian node {node_id} missing from the source or outline")

    rails = [p for p in buf.parts if p.layer == "rail_lod0" and p.src.endswith(":rail")
             and LineString(p.V[1::4, :2]).intersects(outline)]
    u = np.linspace(-width / 2, width / 2, int(np.ceil(width / MESH_STEP_M)) + 1)
    bands = _rail_bands(rails, u, start, frame, length, 2 * len(ids))
    min_xy, max_xy = np.asarray(outline.bounds).reshape(2, 2)
    paving = SurfaceTop([p for p in buf.parts if p.layer == "paved"
                         and np.all(p.V[:, :2].max(axis=0) >= min_xy)
                         and np.all(p.V[:, :2].min(axis=0) <= max_xy)], layers=("paved",))
    ends = []
    tie_ins = []
    for v in (0.0, length):
        xy = start + np.column_stack([u, np.full(len(u), v)]) @ frame.T
        z = np.array([paving.top(*p) for p in xy])
        tie_ins.append(int(np.count_nonzero(np.isfinite(z))))
        z = np.where(np.isfinite(z), z, ground_at(*xy.T) + APPROACH_LIFT_M)
        ends.append(np.column_stack([np.full(len(u), v), z + DECK_DROP_M]))
    left = [ends[0]] + [band[1] for band in bands]
    right = [band[0] for band in bands] + [ends[1]]
    if any(np.any(b[:, 0] <= a[:, 0]) for a, b in zip(left, right)):
        raise ValueError("rail cuts overlap or leave the outline")
    vertices, uv, faces = [], [], []
    first = 0
    max_grade = 0.0
    for a, b in zip(left, right):
        span = int(np.ceil(np.max(b[:, 0] - a[:, 0]) / MESH_STEP_M))
        f = np.linspace(0, 1, span + 1)
        vz = a[None] * (1 - f[:, None, None]) + b[None] * f[:, None, None]
        local = np.column_stack([np.tile(u, span + 1), vz[:, :, 0].ravel()])
        xy = start + local @ frame.T
        z = vz[:, :, 1].ravel() - DECK_DROP_M
        deck = np.column_stack([xy, z])
        triangles = grid_tris(span + 1, len(u), flip=True)
        vertices.append(deck)
        uv.append(local)
        faces.append(triangles + first)
        first += len(local)
        tri = deck[triangles]
        delta = tri[:, 1:] - tri[:, :1]
        gradient = np.linalg.solve(delta[:, :, :2], delta[:, :, 2:3])[:, :, 0]
        max_grade = max(max_grade, float(np.max(np.abs(gradient @ forward))))

        # Close the two exposed side faces of each strip. The cuts at the heads stay open.
        for column, flip in ((0, True), (-1, False)):
            edge = deck.reshape(span + 1, len(u), 3)[:, column]
            base = edge.copy()
            base[:, 2] = np.minimum(ground_at(*base[:, :2].T), edge[:, 2]) - SIDE_EMBED_M
            wall = np.stack([base, edge], axis=1).reshape(-1, 3)
            vertices.append(wall)
            uv.append(np.column_stack([(wall[:, :2] - start) @ forward, wall[:, 2]]))
            faces.append(grid_tris(span + 1, 2, flip=flip) + first)
            first += len(wall)

    src = f"rail:pedestrian:{entry['id']}"
    buf.add("rail_crossing", "rail_crossing_panel", np.concatenate(vertices), np.concatenate(uv),
            np.concatenate(faces), src=src)
    return {"override": entry["id"], "osm_nodes": ids, "width_m": width, "length_m": round(length, 3),
            "heads": len(bands), "paving_tie_in_samples": tie_ins, "cross_section_samples": len(u),
            "max_longitudinal_grade_pct": round(max_grade * 100, 2), "triangles": len(buf.parts[-1].T)}


def emit(buf, plan, ground_at):
    """Reject stale or incompatible layouts and record the reason in rail.json."""
    for entry in plan.pedestrian_overrides:
        try:
            item = _make(buf, plan, entry, ground_at)
        except ValueError as exc:
            plan.report["warnings"].append({"src": f"override:{entry['id']}", "why": str(exc)})
            continue
        plan.report.setdefault("pedestrian_crossings", []).append(item)
        plan.report["triangles"]["rail_crossing"] += item["triangles"]
        consumed = {f"osm:node/{node}" for node in item["osm_nodes"]}
        plan.report["skipped"] = [node for node in plan.report["skipped"] if node["src"] not in consumed]
