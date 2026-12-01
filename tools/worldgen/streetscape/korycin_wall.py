"""Low fieldstone boundary at the Korycin church, following the sampled terrain."""
import numpy as np

TRIANGLES = np.array(((0, 1, 2), (0, 2, 3)))


def build(buf, lines, src, height):
    counts = {}
    for level, layer in enumerate(("buildings", "buildings_low")):
        start = len(buf.parts)

        def face(points, material):
            v = np.asarray(points, float)
            tangent = v[1] - v[0]
            tangent /= np.linalg.norm(tangent)
            across = v[3] - v[0]
            normal = np.cross(tangent, across)
            normal /= np.linalg.norm(normal)
            uv = np.column_stack((v @ tangent, v @ np.cross(normal, tangent)))
            buf.add(layer, material, v, uv, TRIANGLES, src=src)

        for line in lines:
            p = np.asarray(line, float)
            edges = np.diff(p[:, :2], axis=0)
            lengths = np.linalg.norm(edges, axis=1)
            edges = edges[lengths >= .05]
            p = p[np.r_[True, lengths >= .05]]
            if not len(edges):
                continue
            lateral = edges[:, ::-1] * [-1, 1] / lengths[lengths >= .05, None]
            joins = np.vstack((lateral[0], lateral[:-1] + lateral[1:], lateral[-1]))
            # Miter the two runs so the top and the side faces share their corners.
            joins /= np.linalg.norm(joins, axis=1, keepdims=True)
            joins /= np.einsum("ij,ij->i", joins, np.vstack((lateral, lateral[-1])))[:, None]
            offset = np.column_stack((joins, np.zeros(len(joins))))
            bottom = p - [0, 0, .28]
            shoulder = p + [0, 0, height - (.12 if level == 0 else 0)]
            crown = p + [0, 0, height]
            for i, j in zip(range(len(p)-1), range(1, len(p))):
                for sign, a, b in ((1, j, i), (-1, i, j)):
                    side = offset * (.24 * sign)
                    face([bottom[a]+side[a], bottom[b]+side[b],
                          shoulder[b]+side[b], shoulder[a]+side[a]], "fieldstone_plinth")
                    if level == 0:
                        cap = offset * (.285 * sign)
                        face([shoulder[a]+side[a], shoulder[b]+side[b],
                              crown[b]+cap[b], crown[a]+cap[a]], "fieldstone_plinth")
                width = .285 if level == 0 else .24
                face([crown[i]-width*offset[i], crown[j]-width*offset[j],
                      crown[j]+width*offset[j], crown[i]+width*offset[i]], "plinth_grey")
            for k, sign in ((0, 1), (-1, -1)):
                side = offset[k] * (.24 * sign)
                cap = offset[k] * (width * sign)
                face([bottom[k]+side, bottom[k]-side, crown[k]-cap, crown[k]+cap], "fieldstone_plinth")
        counts["lod" + str(level)] = sum(len(p.T) for p in buf.parts[start:])
    return counts
