"""Masonry fence with gabled piers and iron bays at the Grajewo church."""
import numpy as np

from roads import meshing as M

FOOTING, PIER, CAP, IRON = "fieldstone_plinth", "grajewo_plaster", "grajewo_roof_graphite", "fence_anthracite"
COPING = "brick_red"
FOOTING_HALF_WIDTH = .20
PIER_HALF_LENGTH, PIER_HALF_WIDTH = .33, .28
TRIANGLES = np.array(((0, 1, 2), (0, 2, 3)))


def _piers(pts):
    for i, p in enumerate(pts):
        d = pts[min(i + 1, len(pts) - 1), :2] - pts[max(i - 1, 0), :2]
        length = np.linalg.norm(d)
        if length >= .05:
            yield i, p, d / length


def pier_collision(buf, lines, src):
    count = 0
    for line in lines:
        for _, p, tangent in _piers(np.asarray(line, float)):
            M.box(buf, "collision", "collision_fence", p[:2], tangent,
                  PIER_HALF_LENGTH, PIER_HALF_WIDTH, p[2] - .25, p[2] + 1.78, src)
            count += 1
    return count


def build(buf, lines, src, gate_leaves=()):
    counts = {}
    for fine, layer in ((True, "buildings"), (False, "buildings_low")):
        start = len(buf.parts)

        def face(points, mat, both=False):
            v = np.asarray(points, float)
            u = v[1] - v[0]
            u /= np.linalg.norm(u)
            n = np.cross(u, v[-1] - v[0])
            n /= np.linalg.norm(n)
            uv = np.column_stack((v @ u, v @ np.cross(n, u)))
            tris = TRIANGLES[:len(v) - 2]
            if both:
                tris = np.concatenate((tris, tris[:, ::-1] + len(v)))
                v = np.concatenate((v, v))
                uv = np.concatenate((uv, uv))
            buf.add(layer, mat, v, uv, tris, src=src)

        for line in lines:
            pts = np.asarray(line, float)
            for i, (a, b) in enumerate(zip(pts[:-1], pts[1:])):
                d = b - a
                length = np.linalg.norm(d[:2])
                if length < .05:
                    continue
                tangent = d[:2] / length
                lateral = np.r_[-tangent[1], tangent[0], 0]
                wall_lo, wall_hi = np.array([0, 0, -.26]), np.array([0, 0, .46 if fine else .54])
                coping = np.array([0, 0, .54])
                left, right = lateral * FOOTING_HALF_WIDTH, lateral * -FOOTING_HALF_WIDTH
                face([b+left+wall_lo, a+left+wall_lo, a+left+wall_hi, b+left+wall_hi], FOOTING)
                face([a+right+wall_lo, b+right+wall_lo, b+right+wall_hi, a+right+wall_hi], FOOTING)
                face([a+right+coping, b+right+coping, b+left+coping, a+left+coping], COPING)
                if fine:
                    face([b+left+wall_hi, a+left+wall_hi, a+left+coping, b+left+coping], COPING)
                    face([a+right+wall_hi, b+right+wall_hi, b+right+coping, a+right+coping], COPING)
                if i == 0:
                    face([a+left+wall_lo, a+right+wall_lo, a+right+wall_hi, a+left+wall_hi], FOOTING)
                if i == len(pts) - 2:
                    face([b+right+wall_lo, b+left+wall_lo, b+left+wall_hi, b+right+wall_hi], FOOTING)

                def rail(s, t, lo, hi):
                    # The quads face both sides of the street with each end on its own ground level.
                    p, q = a + s * d, a + t * d
                    face([p+[0, 0, lo], q+[0, 0, lo], q+[0, 0, hi], p+[0, 0, hi]], IRON, both=True)

                if fine:
                    for j in range(1, 11):
                        s = j / 11
                        rail(s - .020 / length, s + .020 / length, .54, 1.48)
                    rail(0, 1, .63, .67)
                rail(0, 1, 1.35, 1.40)
            for i, p, tangent in _piers(pts):
                if not fine and i % 2 and i < len(pts) - 1:
                    continue
                M.box(buf, layer, PIER, p[:2], tangent, PIER_HALF_LENGTH, PIER_HALF_WIDTH, p[2] - .25, p[2] + 1.78, src)
                if fine:
                    u = np.r_[tangent * .39, 0]
                    v = np.array([-tangent[1], tangent[0], 0]) * .34
                    base = p + [0, 0, 1.76]
                    ridge = p + [0, 0, 1.97]
                    face([base+u-v, base+u+v, ridge+v, ridge-v], CAP)
                    face([base-u+v, base-u-v, ridge-v, ridge+v], CAP)
                    face([base+u+v, base-u+v, ridge+v], PIER)
                    face([base-u-v, base+u-v, ridge-v], PIER)
        if fine:
            for hinge, tip in np.asarray(gate_leaves, float):
                d = tip - hinge
                length = np.linalg.norm(d[:2])
                for lo, hi in ((.22, .28), (.76, .81), (1.42, 1.48)):
                    face([hinge+[0, 0, lo], tip+[0, 0, lo], tip+[0, 0, hi], hinge+[0, 0, hi]], IRON, both=True)
                for s in np.linspace(.035, .98, 13):
                    a, b = (hinge + (s + offset / length) * d for offset in (-.025, .025))
                    face([a+[0, 0, .22], b+[0, 0, .22], b+[0, 0, 1.5], a+[0, 0, 1.5]], IRON, both=True)
        counts[layer] = sum(len(p.T) for p in buf.parts[start:])
    return {"lod0": counts["buildings"], "lod1": counts["buildings_low"]}
