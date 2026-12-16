"""Clearance for generated VQA cameras in local E/N and absolute U.

The camera pass can also run on exported High chunks without rebuilding a tile.
Distances for framing and lens clearance are WORKING_VALUE, in metres.
"""
from functools import lru_cache

import numpy as np

from streetscape import tree_crown_profile as crowns
from terrain_mesh.chunks import CHUNK_M, sample_surface


SOLIDS = {"buildings", "furniture", "bridge", "plots", "rail_crossing"}
ROAD_ORDER = ("motorway", "trunk", "primary", "secondary", "tertiary", "unclassified", "residential", "service")
SIDES = {"west": (0, 0), "east": (0, 1), "south": (1, 0), "north": (1, 1)}
LENS_M = 0.35


class Mesh:
    def __init__(self, triangles):
        self.tri = np.asarray(triangles, dtype=float).reshape(-1, 3, 3)
        self.lo = self.tri.min(axis=1)
        self.hi = self.tri.max(axis=1)

    def hit(self, start, end):
        """Two-sided segment/triangle test, including near-vertical walls."""
        lo, hi = np.minimum(start, end), np.maximum(start, end)
        tri = self.tri[np.all((self.lo <= hi) & (self.hi >= lo), axis=1)]
        if not len(tri):
            return False
        a, b, c = np.moveaxis(tri, 1, 0)
        ab, ac, d = b - a, c - a, end - start
        cross = np.cross(d, ac)
        det = np.einsum("ij,ij->i", ab, cross)
        valid = np.abs(det) > 1e-9
        inv = np.divide(1, det, out=np.zeros_like(det), where=valid)
        ao = start - a
        u = np.einsum("ij,ij->i", ao, cross) * inv
        q = np.cross(ao, ab)
        v = (q @ d) * inv
        t = np.einsum("ij,ij->i", q, ac) * inv
        return bool(np.any(valid & (u >= -1e-8) & (v >= -1e-8) & (u + v <= 1 + 1e-8) & (t >= 0) & (t <= 1)))


class Clearance:
    def __init__(self, bounds, terrain, load_chunk):
        self.bounds = np.asarray(bounds, dtype=float).reshape(2, 2)
        self.terrain = terrain
        self.load_chunk = lru_cache(maxsize=12)(load_chunk)

    def ground(self, xy):
        return sample_surface(self.terrain, self.bounds[0, 0], self.bounds[1, 1], *np.asarray(xy).T)

    def chunks_near(self, lo, hi, margin):
        origin = np.array([self.bounds[0, 0], self.bounds[1, 1]])
        a, b = ((np.asarray(p) - origin) * [1, -1] for p in (lo, hi))
        first = np.maximum(0, np.floor((np.minimum(a, b) - margin) / CHUNK_M)).astype(int)
        last = np.minimum(np.ceil(np.diff(self.bounds, axis=0)[0] / CHUNK_M) - 1,
                          np.floor((np.maximum(a, b) + margin) / CHUNK_M)).astype(int)
        for i in range(first[0], last[0] + 1):
            for j in range(first[1], last[1] + 1):
                yield self.load_chunk(i, j)

    def blocked(self, pos, target, distance=24.0):
        """Test the lens neighbourhood and sightline. Edges test to the seam."""
        pos, target = np.asarray(pos, float), np.asarray(target, float)
        if np.any(pos[:2] < self.bounds[0] + LENS_M) or np.any(pos[:2] > self.bounds[1] - LENS_M):
            return "tile"
        delta = target - pos
        length = np.linalg.norm(delta)
        if length < 1e-6:
            return "target"
        front = pos + delta * min(1.0, distance / length)
        samples = np.linspace(pos, front, 1 + int(np.ceil(np.linalg.norm(front - pos) / 0.5)))
        # A metre-grid height sample plus lens margin around the camera body.
        around = pos + np.vstack((np.eye(3), -np.eye(3))) * LENS_M
        if np.any(samples[:, 2] < self.ground(samples[:, :2]) + LENS_M) or np.any(
                around[:, 2] < self.ground(around[:, :2])):
            return "terrain"
        for solids, roofs, trees in self.chunks_near(np.minimum(pos, front)[:2], np.maximum(pos, front)[:2], 16):
            if roofs.hit(pos, pos + [0, 0, 100]):
                return "building"
            if solids.hit(pos, front) or any(solids.hit(pos, end) for end in around):
                return "mesh"
            if canopy_hit(trees, samples):
                return "canopy"
        return None


def camera_chunk(primitives, instances):
    solids, roofs, trees = [], [], {}
    for name, vertices, faces in primitives:
        if name in SOLIDS:
            tri = vertices[faces]
            solids.append(tri)
            if name == "buildings":
                roofs.append(tri)
    for item in instances:
        name = item["p"]
        if not name.startswith("tree_"):
            continue
        proto = crowns.proto_name(name[5:], item.get("v", 0))
        if proto is not None:
            width = item.get("garden_canopy_width", 1.0)
            if item.get("tier") != "high" or not 1 <= width <= 1.5:
                width = 1.0
            trees.setdefault(proto, []).append([item["e"], item["n"], item["z"],
                                                crowns.scale_for(proto, item["h"]), abs(item.get("lean", 0)), width])
    return (Mesh(np.concatenate(solids) if solids else []), Mesh(np.concatenate(roofs) if roofs else []),
            {name: np.asarray(rows) for name, rows in trees.items()})


def canopy_hit(trees, samples):
    profile = crowns.table()
    lo, hi = samples.min(axis=0), samples.max(axis=0)
    for name, rows in trees.items():
        entry = profile["protos"][name]
        radii = np.asarray(entry["r_cum"])
        reach = rows[:, 3] * (radii[-1] * rows[:, 5] + len(radii) * profile["step_m"] * rows[:, 4]) + LENS_M
        near = np.all((rows[:, :2] + reach[:, None] >= lo[:2]) &
                      (rows[:, :2] - reach[:, None] <= hi[:2]), axis=1)
        e, n, z, scale, lean, width = rows[near].T[:, :, None]
        height = samples[:, 2] - z + crowns.SUNK_M
        model_z = (height + LENS_M) / scale
        bins = np.clip(np.ceil(model_z / profile["step_m"]).astype(int) - 1, 0, len(radii) - 1)
        radius = radii[bins] * scale * width + np.maximum(height, 0) * lean + LENS_M
        if np.any((model_z >= 0) & (height - LENS_M <= scale * len(radii) * profile["step_m"]) &
                  (np.hypot(samples[:, 0] - e, samples[:, 1] - n) <= radius)):
            return True
    return False


def pose(pos, target):
    return {"pos": np.round(pos, 3).tolist(), "look_at": np.round(target, 3).tolist()}


def adjust(camera, clearance):
    """Keep the original shot if clear. Try a short translation, then elevation and aim."""
    p, q = (np.asarray(camera[key], float) for key in ("pos", "look_at"))
    reason = clearance.blocked(p, q)
    if not reason:
        return camera
    direction = q[:2] - p[:2]
    direction /= max(np.linalg.norm(direction), 1e-9)
    side = direction[::-1] * [-1, 1]
    for lift in (0, 1.5, 3, 6, 12, 24):
        for along, across in ((0, 0), (0, -1), (0, 1), (8, 0), (-8, 0), (16, 0), (-16, 0), (24, 0)):
            xy = p[:2] + along * direction + across * side
            if along > 0 and np.dot(q[:2] - xy, direction) < 4:
                continue
            z = max(p[2], clearance.ground(xy) + 2.5) if along or across else p[2]
            for turn in (0, -6, 6):
                candidate = pose([*xy, z + lift], q + [*(side * turn), 0])
                if not clearance.blocked(candidate["pos"], candidate["look_at"]):
                    return {**camera, **candidate, "clearance": {"adjusted_from": reason}}
    return {**camera, "clearance": {"unresolved": reason}}


def edge_views(graph, origin, clearance, skip=()):
    """Choose a road crossing per side, or view the seam from nearby open ground."""
    bounds = clearance.bounds
    middle = bounds.mean(axis=0)
    for side, (axis, limit) in SIDES.items():
        if f"edge-{side}" in skip:
            continue
        border = bounds[limit, axis]
        inward = np.eye(2)[axis] * (1 if limit == 0 else -1)
        lateral = np.eye(2)[1 - axis]
        crossings = []
        for edge in graph["edges"]:
            highway = str(edge.get("attrs", {}).get("highway", {}).get("v", "")).removesuffix("_link")
            if highway not in ROAD_ORDER:
                continue
            line = np.asarray(edge["geometry"]) - origin
            for points in (line, line[::-1]):
                seam = points[0]
                if abs(seam[axis] - border) > 0.1 or len(points) < 2:
                    continue
                stations = np.r_[0, np.cumsum(np.linalg.norm(np.diff(points, axis=0), axis=1))]
                if stations[-1] >= 14:
                    crossings.append((ROAD_ORDER.index(highway), abs((seam - middle)[1 - axis]),
                                      edge["id"], seam, stations, points))
        seeds = []
        for _, _, _, seam, stations, points in sorted(crossings, key=lambda row: row[:3])[:6]:
            for s in (38, 24, 14):
                if s <= stations[-1]:
                    seeds.append((np.array([np.interp(s, stations, col) for col in points.T]), seam))
        half_span = (bounds[1, 1 - axis] - bounds[0, 1 - axis]) / 2
        for offset in (0, -60, 60, -120, 120, -240, 240, -0.5 * half_span, 0.5 * half_span,
                       -0.75 * half_span, 0.75 * half_span, -0.9 * half_span, 0.9 * half_span):
            seam = middle + offset * lateral
            seam[axis] = border
            seam = np.clip(seam, bounds[0] + LENS_M, bounds[1] - LENS_M)
            seam[axis] = border
            seeds.append((seam + inward * 38, seam))
        camera = {"id": f"edge-{side}", "type": "persp", "fov_deg": 60.0, "note": f"View of the {side} seam."}
        for lift in (2.5, 5, 9, 15, 25, 40):
            found = False
            for xy, seam in seeds:
                aim = seam + inward
                eye, ground = clearance.ground(xy) + lift, clearance.ground(aim)
                for target_height in (2.5, 6, 12, 20):
                    if target_height > 2.5 and ground + target_height > eye:
                        continue
                    candidate = pose([*xy, eye], [*aim, ground + target_height])
                    if not clearance.blocked(candidate["pos"], candidate["look_at"], distance=100):
                        found = True
                        break
                if found:
                    break
            if found:
                break
        else:
            camera["clearance"] = {"unresolved": "seam"}
        yield {**camera, **candidate}


def place(cameras, graph, origin, clearance):
    result = [adjust(c, clearance) if c["id"].startswith(("route_s", "roundabout_"))
              and not c["note"].startswith(("photo match", "place camera:")) else c for c in cameras]
    ids = {c["id"].replace("_", "-") for c in cameras}
    result.extend(edge_views(graph, origin, clearance, ids))
    return result


def top_road_height(xy, collision):
    """Highest vertical intersection with a drivable triangle, only for explicit deck views."""
    heights = []
    for vertices, faces in collision:
        if np.any(xy < vertices[:, :2].min(axis=0)) or np.any(xy > vertices[:, :2].max(axis=0)):
            continue
        triangles = vertices[faces]
        en = triangles[:, :, :2]
        inside = ((en.min(axis=1) <= xy) & (xy <= en.max(axis=1))).all(axis=1)
        for tri in triangles[inside]:
            try:
                weights = np.linalg.solve(np.vstack((tri[:, :2].T, np.ones(3))), [*xy, 1])
            except np.linalg.LinAlgError:
                continue
            if weights.min() >= -1e-8:
                heights.append(float(weights @ tri[:, 2]))
    if not heights:
        raise ValueError(f"No road surface below top_road camera at {xy}")
    return max(heights)


def place_camera(entry, hf, collision):
    """Authored local EN. Keep terrain as default, including views under bridges."""
    import math

    xy = np.asarray(entry["pos_en"], dtype=float)
    surface = entry.get("surface", "terrain")
    if surface == "top_road":
        base = top_road_height(xy, collision)
    elif surface == "terrain":
        base = float(hf.sample(*xy))
    else:
        raise ValueError(f"Unknown camera surface {surface}")
    eye = base + float(entry.get("eye_m", 1.7))
    heading = math.radians(float(entry["heading_deg"]))
    target = xy + 100 * np.array([math.sin(heading), math.cos(heading)])
    z = eye + 100 * math.tan(math.radians(float(entry.get("pitch_deg", 0))))
    return {"id": entry["id"], "type": "persp", "fov_deg": float(entry.get("fov_deg", 60)),
            "pos": [round(float(x), 3) for x in (*xy, eye)],
            "look_at": [round(float(x), 3) for x in (*target, z)],
            "note": f"place camera: {entry['note']}"}
