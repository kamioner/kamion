"""Experimental GRF1 profiles. Supply adjacent KTL2 files together, including context.
All distances in cm. Widths, clearance, slope and sampling are WORKING_VALUE.
"""
import json
import math
from collections import defaultdict

from . import heights, schema

SIZE = 204800


def xy(p):
    return round(p.real), round(p.imag)


def width(kind):
    if kind in ("primary", "trunk", "motorway"):
        return 350
    return 175 if kind in ("service", "track") else 300


def load(path):
    header, sections = schema.decode(path.read_bytes())
    raw = sections[1][2]
    if not raw.startswith(b"GRF1"):
        raise ValueError("expected GRF1")
    return header, sections, json.loads(raw[4:])


def encode(tile):
    header, sections, graph = tile
    # First station absolute, then per-column signed deltas for LZ4.
    def delta(rows):
        yield rows[0]
        for prev, row in zip(rows, rows[1:]):
            yield [[x-y for x, y in zip(a, b)] for a, b in zip(row, prev)]

    edges = []
    for edge in graph["edges"]:
        record = edge.copy()
        record["profiles_delta_cm"] = [list(delta(rows)) for rows in record.pop("profiles_cm")]
        edges.append(record)
    raw = b"GRF1" + json.dumps(dict(graph, edges=edges), separators=(",", ":"), allow_nan=False).encode()
    return schema.encode(header, (schema.Section(k, version, count, raw if k == 1 else data)
                                  for k, (version, count, data) in sections.items()))


def terrain(tiles):
    grids = {}
    for h, s, _ in tiles:
        z, _ = heights.unpack(s[4][2], h.base_evrf_cm)
        grids[complex(h.east_cm, h.north_cm)] = z

    def sample(p, origin):
        # Prefer the same owner for both sides, including exact borders.
        dx, dy = xy(p - origin)
        key = origin + SIZE * complex(dx // SIZE, dy // SIZE)
        if key not in grids:
            key = origin
        z = grids[key]
        x, y = xy(p - key)
        x = min(SIZE, max(0, x)) / 200
        y = min(SIZE, max(0, SIZE - y)) / 200
        i, j = min(1023, int(x)), min(1023, int(y))

        def node(a, b):
            if not z.mask[b, a]:
                return int(z.data[b, a])
            return round(interpolate(a // 4 * 4, b // 4 * 4, a, b, 4,
                                     lambda u, v: int(z.data[v, u])))

        # TerrainJobs splits fine cells on NE-SW, not a bilinear surface.
        if all(not z.mask[b, a] for b in (j, j+1) for a in (i, i+1)):
            return round(triangle_height(x-i, y-j, node(i, j), node(i+1, j),
                                         node(i, j+1), node(i+1, j+1)))
        return round(interpolate(i, j, x, y, 1, node))
    return sample


def triangle_height(u, v, nw, ne, sw, se):
    if u + v <= 1:
        return nw + u*(ne-nw) + v*(sw-nw)
    return se + (1-u)*(sw-se) + (1-v)*(ne-se)


def interpolate(i, j, x, y, step, node):
    u, v = (x - i) / step, (y - j) / step
    def line(b):
        return (1-u)*node(i, b) + u*node(i+step, b)
    return (1-v)*line(j) + v*line(j+step)


def join(legs):
    # Both segments use the same bisector. Cap miter length at 1.5 widths.
    (a, w), (b, v) = legs
    u = a/abs(a) - b/abs(b)
    if abs(u) < 1e-6:
        return None
    d = u/abs(u)
    half = max(w, v)
    cosine = (d.conjugate()*a).real/abs(a)
    return -1j*d*min(1.5, 1/cosine), half


def valid(rows):
    for a, b in zip(rows, rows[1:]):
        for k in range(4):
            for p, q, r in ((a[k], b[k], b[k+1]), (a[k], b[k+1], a[k+1])):
                if (q[2]-p[2])*(r[0]-p[0]) <= (q[0]-p[0])*(r[2]-p[2]):
                    return False
    return True


def generate(tiles):
    sample = terrain(tiles)
    nodes = defaultdict(list)
    segments = []
    for h, _, graph in tiles:
        origin = complex(h.east_cm, h.north_cm)
        for edge in graph["edges"]:
            w = edge.get("half_width_cm", width(edge["highway"]))
            points = [origin + 4*complex(*p) for p in edge["coords_cm4"]]
            edge["profiles_cm"] = []
            for a, b in zip(points, points[1:]):
                if a == b:
                    continue
                nodes[a].append((b-a, w))
                nodes[b].append((a-b, w))
                segments.append((origin, edge, a, b, w))

    joins = {p: join(legs) for p, legs in nodes.items() if len(legs) == 2}
    # WORKING_VALUE 40 cm. Avoid rotating a full-width row over a tiny clip.
    for _, _, a, b, w in segments:
        if abs(b-a) < 40:
            for p in (a, b):
                if p in joins:
                    joins[p] = (-1j*(b-a)/abs(b-a), max(v for _, v in nodes[p]))
    for origin, edge, a, b, w in segments:
        right = -1j*(b-a)/abs(b-a)
        def offsets(p):
            d, half = joins.get(p) or (right, w)
            if (right.conjugate()*d).real < 0:
                d = -d
            return [d*k for k in (-half-75, -half, 0, half, half+75)]

        start, end = offsets(a), offsets(b)
        steps = math.ceil(abs(b-a)/200)
        rows = []
        for j in range(steps+1):
            t = j/steps
            points = [complex(*xy(a+(b-a)*t + x*(1-t)+y*t)) for x, y in zip(start, end)]
            ground = [sample(p, origin) for p in points]
            drop = edge.get("edge_drop_cm", 0)
            crown = max(ground[2]+8, ground[1]+2+drop, ground[3]+2+drop)
            if drop:
                # WORKING_VALUE 8 cm reserve across the pavement, not just at the axis.
                crown = max(crown, max(ground[1:4])+8+drop)
            ground[1:4] = [crown-drop, crown, crown-drop]
            center = origin + complex(SIZE//2, SIZE//2)
            rows.append([[round((p-center).real), ground[k],
                          round((p-center).imag)] for k, p in enumerate(points)])
        if not valid(rows):
            raise ValueError(f"fold near {a} -> {b}")
        edge["profiles_cm"].append(rows)
    return nodes
