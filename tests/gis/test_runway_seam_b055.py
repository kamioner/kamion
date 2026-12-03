import numpy as np
from shapely.geometry import GeometryCollection, LineString

from roads.meshing import MeshBuf
from roads.profile import Heightfield
from streetscape import paved


def test_runway_joins_at_the_tile_edge_without_a_flange():
    empty = GeometryCollection()
    src = {"bdot10k": {"OT_PTPL_A": [], "OT_KUKO_A": [], "OT_SKRP_L": []}, "osm": {"areas": []}}
    seam = LineString([(16, 0), (16, 16)])
    profiles = []
    for edge, start, end, side in (("east", 0, 16, -1), ("west", 16, 32, 1)):
        polygon = [(start, 3.2), (end, 3.2), (end, 13.7), (start, 13.7)]
        overrides = [{"id": "runway", "kind": "paved_area", "material": "runway_asphalt",
                      "tile_edge": edge, "polygon_epsg2180": polygon}]
        items = paved.collect(src, np.array([0, 0]), overrides, [], empty, empty, {})
        assert items[0]["poly"].intersection(seam).bounds == (16.0, 3.2, 16.0, 13.7)
        height = Heightfield(np.full((17, 17), 150.), [start, 0, end, 16], (0, 0))
        grade = np.full((17, 17), 150. + side * 0.06)
        paved.match_paving_tile_edges(grade, height, items, np.zeros(grade.shape, bool))
        i = -1 if edge == "east" else 0
        profiles.append(grade[4:14, i])
        buf = MeshBuf()
        paved.build_meshes(buf, items, grade, height)
        top = next(p for p in buf.parts if p.layer == "paved" and p.src == items[0]["id"])
        assert np.any(np.isclose(top.V[:, 0], 16.))
        for part in buf.parts:
            if part.src.endswith(":edge"):
                centres = part.V[part.T].mean(axis=1)
                assert not np.any(((centres[:, 0] - 16.) * side < 0.) & (centres[:, 1] > 4.) & (centres[:, 1] < 13.))
    np.testing.assert_array_equal(profiles[0], profiles[1])
