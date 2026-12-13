"""B-134. Axes from OSM contributors (ODbL), podlaskie-261108, EPSG:2180.
Seam coordinates from d67-etap8/9 szwy.csv. Heights are synthetic WORKING_VALUE.
"""
from types import SimpleNamespace

import numpy as np
import pytest
from shapely.geometry import LineString, box

from roads import meshing as M, network


def _mesh(line, bounds, way, lanes, approach=False):
    part = line.intersection(box(*bounds))
    a, b = part.coords
    nodes = [dict(id=name, x=p[0], y=p[1], boundary=p != original)
             for name, p, original in zip(("a", "b"), (a, b), line.coords)]
    tags = dict(highway="trunk" if lanes == 3 else "motorway", lanes=lanes, oneway="yes", bridge=True)
    edge = {"id": f"w{way}:1-2", "from": "a", "to": "b", "osm_way": way, "geometry": [a, b],
            "attrs": {k: {"v": v, "src": "osm"} for k, v in tags.items()}, "length_m": part.length}
    edges = [edge]
    if approach and a == line.coords[0]:
        # Synthetic straight approach (30 m WORKING_VALUE). The DK19 cut is
        # closer to the span start than the oblique cross-section extends.
        start = np.array(a) - 30 * (np.array(b) - a) / part.length
        nodes.append(dict(id="0", x=start[0], y=start[1]))
        edges.append({**edge, "id": "w0:0-1", "from": "0", "to": "a", "osm_way": 0,
                      "geometry": [start, a], "length_m": 30.,
                      "attrs": {**edge["attrs"], "bridge": {"v": False}}})
    net = network.load(dict(nodes=nodes, edges=edges, bbox=bounds), line.coords[0])
    c, = net.chains
    c.z = np.full_like(c.line.s, 120.)
    c.e = np.zeros_like(c.z)
    network.assign_sides(net, [])
    buf = M.MeshBuf()
    M.build_ribbon(buf, net, c)
    M.build_bridge_supports(buf, c, SimpleNamespace(sample=lambda x, y: 110.), None, [])
    return buf.parts


def _ends(parts):
    return sorted(tuple(p.V[:, :2].mean(axis=0)) for p in parts if p.src.endswith(":abutment"))


# Synthetic box margins. S8 runs through two perpendicular sides of tile 17.
ALL = (700000, 550000, 800000, 650000)
x, y, X, Y = ALL
DK = [(x, y, X, 603391), (x, 603391, X, Y)]
S8 = [(725771, y, X, Y), (x, 580863, 725771, Y), (x, y, 725771, 580863)]
PILOTS = [
    (269075493, 3, (781304.6137, 603387.7088), (781329.8837, 603408.0356), DK),
    (372723840, 2, (725831.6148, 580960.6631), (725701.1734, 580850.1540), S8),
    (372723841, 2, (725715.7428, 580837.7161), (725848.1429, 580948.9751), S8[::-1]),
]


@pytest.mark.parametrize("way,lanes,a,b,tiles", PILOTS)
def test_only_real_ends_get_abutments(way, lanes, a, b, tiles):
    line = LineString([a, b])
    whole = _ends(_mesh(line, ALL, way, lanes))
    pieces = [_mesh(line, bounds, way, lanes) for bounds in tiles]
    assert len(whole) == 2
    assert [len(_ends(p)) for p in pieces] == [1] + [0] * (len(tiles) - 2) + [1]
    np.testing.assert_allclose(_ends(sum(pieces, [])), whole, atol=1e-6)


@pytest.mark.parametrize("way,lanes,a,b,tiles", PILOTS)
def test_deck_section(way, lanes, a, b, tiles):
    line = LineString([a, b])
    whole = _mesh(line, ALL, way, lanes)
    pieces = [_mesh(line, bounds, way, lanes, approach=way == 269075493) for bounds in tiles]
    direction = (np.array(b) - a) / line.length
    normal = np.array([-direction[1], direction[0]])
    for i, (left, right) in enumerate(zip(pieces, pieces[1:])):
        cut = np.array(line.intersection(box(*tiles[i])).coords[-1]) - a
        for mat in ("road_asphalt", "bridge_soffit"):
            rows = []
            for parts in (left, right, whole):
                p, = [p for p in parts if p.layer == "bridge" and p.mat == mat
                      and (mat == "bridge_soffit" or p.src == parts[0].src)]
                # Project the two outer vertices of the end row onto the normal.
                n = 2 if mat == "bridge_soffit" else len(np.unique(np.round(p.V[:, :2] @ normal, 5)))
                row = p.V[-n:] if parts is left else p.V[:n]
                rows.append(row[np.argsort(row[:, :2] @ normal)[[0, -1]]])
            np.testing.assert_allclose(rows[0], rows[1], atol=1e-6)
            np.testing.assert_allclose(rows[0][:, :2] @ normal, rows[2][:, :2] @ normal, atol=1e-6)
            np.testing.assert_allclose(rows[0][:, 2], rows[2][:, 2], atol=1e-6, rtol=0)
            axis = 0 if abs(cut[0] + a[0] - 725771) < 1e-6 else 1
            np.testing.assert_allclose(rows[0][:, axis], cut[axis], atol=1e-6)
            assert np.linalg.norm(rows[0].mean(axis=0)[:2] - cut) < 1e-6


def test_short_cut_preserves_real_node_on_box_edge():
    # Synthetic 3 m stub. Only the second endpoint was created by clipping.
    line = LineString([(0, 0), (20, 0)])
    parts = _mesh(line, (0, -20, 3, 20), 1, 2)
    np.testing.assert_allclose(_ends(parts), [[0., 0.]], atol=1e-6)
