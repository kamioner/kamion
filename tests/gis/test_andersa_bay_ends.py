"""B-030. Local stations along Andersa NW from n131612943, metres (EPSG:2180)."""
import json
import sys
from pathlib import Path

import numpy as np
import shapely
import yaml

ROOT = Path(__file__).resolve().parents[2]
REGION = ROOT / "Data/Regions/bialystok-industrial-c"
sys.path.insert(0, str(ROOT / "tools/worldgen"))
from roads import aprons  # noqa: E402
from roads.meshing import MeshBuf  # noqa: E402


def test_andersa_bay_ends():
    rules = {r["id"]: r for r in yaml.safe_load((REGION / "overrides.yaml").read_bytes())["overrides"]}
    profile = rules["andersa-nw-xsec-bay-s1040-1080"]
    assert profile["set"] == {"center_offset": -1.15, "lane_edges": [0.65, 4.0, 7.4, 10.9]}
    graph = json.loads((REGION / "roads.graph.json").read_bytes())
    edge = next(e for e in graph["edges"] if e["id"] == profile["target"]["edge"])
    a, b = np.array(edge["geometry"]) - [777995, 596223]
    along = (b - a) / np.linalg.norm(b - a)
    right = along[::-1] * [1, -1]
    ends = [rules["andersa-bay-apron-" + side] for side in ("east", "west")]
    polygons = [shapely.Polygon(r["polygon_en"]) for r in ends]
    assert all(p.is_valid for p in polygons)
    assert polygons[0].disjoint(polygons[1])
    # ADR 0110 NW outline, unchanged within ORTO resolution.
    assert polygons[1].equals(shapely.Polygon([
        (-122, -313.08), (-98, -332.38), (-96.5, -331), (-96.5, -316), (-114, -313), (-122, -309.5)
    ]))
    # Previous SE footprint (37ae4ff05). Only expand in the P-7a entry taper.
    old = shapely.Polygon([(-66, -356.9), (-48, -368.95), (-46, -368), (-46, -358), (-66, -350)])
    taper = shapely.Polygon([a + s * along + d * right for s, d in
                             [(-9, 6), (14, 6), (14, 8.1), (-9, 8.1)]])
    assert polygons[0].covers(old)
    assert taper.covers(polygons[0].difference(old))

    # Sloped test plate around both complete masks. The real centre has a pre-existing
    # gore overlap, so test the partition introduced by aprons independently.
    xy = np.array([[-130, -380], [-40, -380], [-40, -300], [-130, -300]])
    vertices = np.column_stack((xy, xy @ [0.02, 0.03]))
    faces = np.array([[0, 1, 2], [0, 2, 3]])
    buf = MeshBuf()
    for layer in ("road", "collision"):
        buf.add(layer, layer + "_asphalt", vertices.copy(), xy, faces.copy())
    applied, stale = [], []
    aprons.apply(buf, ends, {}, applied, stale)
    assert len(applied) == 2 and not stale
    collision, = [p for p in buf.parts if p.layer == "collision"]
    np.testing.assert_array_equal(collision.V, vertices)
    np.testing.assert_array_equal(collision.T, faces)
    triangles, sett = [], []
    for part in buf.parts:
        if part.layer != "road":
            continue
        np.testing.assert_allclose(part.V[:, 2], part.V[:, :2] @ [0.02, 0.03], atol=1e-9, rtol=0)
        pieces = shapely.polygons(part.V[part.T, :2])
        triangles.extend(pieces)
        if part.mat == "road_sett":
            sett.extend(pieces)
    union = shapely.union_all(triangles)
    assert union.symmetric_difference(shapely.Polygon(xy)).area < 1e-7
    assert sum(t.area for t in triangles) - union.area < 1e-7
    mask = shapely.union_all(sett)
    assert mask.symmetric_difference(shapely.union_all(polygons)).area < 1e-7
    # GUGiK ORTO 2024-05-27, 0.25 m. Half-contrast estimates over 2 m strips.
    # At SE stop at P-7a (6.29 m), even though contrast extends into the lane.
    for s, expected in [(3, 6.29), (35, None), (65, 6.70)]:
        start = a + s * along
        cut = mask.intersection(shapely.LineString([start, start + 14 * right]))
        if expected is None:
            assert cut.is_empty
        else:
            assert cut.geom_type == "LineString"
            assert abs(cut.distance(shapely.Point(start)) - expected) < 0.01
