import json
from types import SimpleNamespace

import numpy as np
from shapely.geometry import LineString, Polygon, box

from roads import meshing, pipeline, standards
from roads.meshing import MeshBuf
from streetscape import cycleways, furniture, materials, paved
from terrain_mesh import chunks, conform, cuttings


def _normals(part):
    a, b, c = part.V[part.T].transpose(1, 0, 2)
    return np.cross(b - a, c - a)


def test_northern_cut_has_both_banks_at_the_crossing():
    from streetscape import sources

    region = "dw669-starosielce"
    ids = {way for o in pipeline.load_overrides(region) if o.get("kind") == "road_cutting"
           for way in o["retaining_osm_ways"]}
    bbox = json.loads((pipeline.REGIONS / region / "terrain.json").read_text())["bbox"]
    origin = np.mean(np.reshape(bbox, (2, 2)), axis=0)
    lines = [line for way, line in furniture.retaining_lines(sources.load(region), origin) if way in ids]
    # Local EN cross sections from the portal to the existing wall at s0157 + 12 m.
    for north in (855, 860, 865):
        for west in (-506, -482):
            section = LineString([(west, north), (west + 3, north)])
            assert any(line.intersects(section) for line in lines)


def test_cycle_edge_grass_uses_terrain_but_concrete_stays_in_paving():
    from roads import build_world

    buf = MeshBuf()
    grid = np.ones((17, 17))
    paved._edges(buf, {"id": "ddr", "poly": box(2, 8, 14, 10), "mat": "cycle_asphalt"},
                 grid, SimpleNamespace(x0=0, y1=16, step=1), ground=grid - 0.28)
    assert {p.mat for p in buf.parts if build_world._is_verge(p)} == {"verge_grass"}
    assert {p.mat for p in buf.parts if not build_world._is_verge(p)} == {"curb_concrete"}


def test_cutting_pavement_stays_on_the_graded_terrain_planes():
    j, i = np.indices((33, 33))
    heights = np.where(i < 12 + j / 5, 120.0, 128.0) + j * 0.1
    hf = SimpleNamespace(z=heights, x0=-0.25, y1=32.25)
    item = {"id": "bdot:cut#0", "poly": Polygon([(6.73, 4.1), (12.31, 24.9), (24., 26.),
                                                (25.5, 25.99), (16.2, 20.82), (10.45, 4.18)]),
            "mat": "sidewalk_paving", "edging": False}
    buf = MeshBuf()
    paved.build_meshes(buf, [item], heights, hf,
                       grades=cuttings.path_grades(hf, [item], {"bdot:cut"}, heights))
    surface, collision = buf.parts[:2]
    np.testing.assert_array_equal(surface.T, collision.T)
    np.testing.assert_array_equal(surface.V, collision.V)
    n = _normals(surface)
    assert np.min(n[:, 2]) > 2e-6
    assert np.max(np.linalg.norm(n[:, :2], axis=1) / n[:, 2]) <= np.sqrt(2) * cuttings.GRADE_PER_AXIS + 1e-8
    area = n[:, 2].sum() / 2
    assert abs(area - item["poly"].area) < 0.001


def test_cutting_wall_berm_grades_both_terrain_diagonals_and_preserves_a_road():
    j, i = np.indices((65, 65))
    z = np.where(j + i * 0.1 >= 30, 121.0, 127.0)
    hf = SimpleNamespace(z=z, x0=0., y1=64.)
    P = np.column_stack([np.arange(8, 57), 35 + np.arange(8, 57) * 0.1])
    road = j >= 35
    grade = cuttings.grade_wall_toes(z, hf, [P], road, cuttings.plane_sampler(z, hf.x0, hf.y1))
    np.testing.assert_array_equal(grade[road], z[road])
    assert grade[0, 32] == z[0, 32]
    for step in (1, 2, 4):
        on_wall = cuttings.sample_surface(grade[::step, ::step], hf.x0, hf.y1, *P[8:-8].T, step=step)
        assert on_wall.max() < 121.65
    section = grade[15:30, 20:40]
    gy = np.diff(section, axis=0)
    gx = np.diff(section, axis=1)
    assert max(np.abs(gy).max(), np.abs(gx).max()) <= cuttings.GRADE_PER_AXIS


def test_cutting_keeps_lower_asphalt_open_where_an_upper_road_masks_it():
    z = np.full((65, 65), 127.0)
    hf = SimpleNamespace(z=z, x0=0., y1=64.)
    road = MeshBuf()
    for level, outline in (
        (121., [(2, 28.3), (62, 33.3), (62, 37.3), (2, 32.3)]),
        (127., [(31, 10), (40, 10), (40, 58), (31, 58)]),
    ):
        xy = np.array(outline)
        road.add("road", "road_asphalt", np.column_stack([xy, np.full(4, level)]),
                 xy, np.array([[0, 1, 2], [0, 2, 3]]), footprint=True)
    upper, mask = conform.rasterise(road.parts, hf)
    z[mask] = upper[mask] - standards.TERRAIN_UNDER_ROAD
    floor = conform.rasterise_floor(road.parts, hf)
    wall = np.column_stack([np.arange(5., 30.), 27 + np.arange(5., 30.) / 12])
    proposed = cuttings.grade_wall_toes(
        z, hf, [wall], np.zeros(z.shape, bool),
        cuttings.plane_sampler(np.minimum(z, floor), hf.x0, hf.y1),
        carriage_floor=floor - standards.TERRAIN_UNDER_ROAD, paving=mask,
    )
    x = np.arange(32.125, 39.9, 0.25)
    y = 30.3 + (x - 2) / 12
    assert chunks.sample_surface(z, 0, 64, x, y).min() > 126
    for step, grid in chunks.lod_grids(proposed, mask).items():
        assert chunks.sample_surface(grid, 0, 64, x, y, step).max() < 121.
    # Upper pavement beyond the wall berm and away from the lower road.
    assert proposed[64 - 47, 34] == z[64 - 47, 34]
    np.testing.assert_array_equal(proposed[:, -1], z[:, -1])


def test_wall_toe_interpolates_one_profile_across_the_near_grid_cells():
    j, i = np.indices((41, 41))
    z = 120. + .02 * i + .4 * ((i + j) % 2)
    hf = SimpleNamespace(z=z, x0=0., y1=40.)
    x = np.arange(6., 35.)
    wall = np.column_stack([x, np.full_like(x, 20.25)])
    floor = np.full_like(z, np.inf)
    floor[21:23, 8:32] = 119.6
    result = cuttings.grade_wall_toes(
        z, hf, [wall], np.zeros(z.shape, bool),
        lambda e, n: 120. + .02 * e + np.where(n > 20.25, 6., 0.),
        carriage_floor=floor, paving=np.isfinite(floor),
    )
    at_face = chunks.sample_surface(result, 0, 40, x[6:-6], np.full_like(x[6:-6], 20.25))
    np.testing.assert_allclose(at_face, 120. + .02 * x[6:-6] - cuttings.TOE_PROFILE_UNDER_M, atol=1e-4)
    assert np.all(result[21:23, 8:32] <= floor[21:23, 8:32])


def test_open_underpass_holds_the_lower_asphalt_and_grades_the_berm():
    z = np.full((65, 65), 127.0)
    floor = np.full(z.shape, np.inf)
    floor[18:46, 28:36] = 120.65
    hard = np.zeros(z.shape, bool)
    hard[8, 32] = True
    paving = np.zeros(z.shape, bool)
    paving[25:40, 35:39] = True
    grade = cuttings.grade_lower_road(z, floor, hard, paving)
    np.testing.assert_allclose(grade[18:46, 28:36], 120.65)
    assert grade[31, 37] <= 121.65
    assert grade[31, 44] == z[31, 44]
    np.testing.assert_array_equal(grade[hard], z[hard])
    assert grade[31, 38] == z[31, 38]
    assert grade[22, 40] > grade[22, 38] > grade[22, 36]


def test_portal_caps_the_median_and_shoulders_where_upper_paving_has_no_lower_asphalt():
    z = np.full((41, 41), 129.)
    hf = SimpleNamespace(z=z, x0=0., y1=40.)
    ground = MeshBuf()
    for mat, x0, x1, level in (("road_asphalt", 10., 14., 123.),
                               ("road_asphalt", 20., 24., 123.),
                               ("verge_grass", 16., 18., 123.21)):
        xy = np.array([[x0, 5.], [x1, 5.], [x1, 35.], [x0, 35.]])
        ground.add("road", mat, np.column_stack([xy, np.full(4, level)]),
                   xy, np.array([[0, 1, 2], [0, 2, 3]]), footprint=mat == "road_asphalt")
    protected = np.zeros_like(z, dtype=bool)
    protected[20, 7] = True
    graded, count = cuttings.grade_portal(z, hf, box(7, 12, 27, 28), ground.parts[:2],
                                          ground.parts[2:], protected, standards.TERRAIN_UNDER_ROAD)
    assert count > 0
    assert graded[20, 17] <= 123.21 - conform.SOFT_UNDER
    assert graded[20, 25] <= 123.30
    assert graded[20, 29] > graded[20, 27]
    assert graded[20, 7] == graded[20, 32] == z[20, 7]
    for step, grid in chunks.lod_grids(graded, graded < z).items():
        en = np.array([[12.0, 20.0], [22.0, 20.0]])
        assert chunks.sample_surface(grid, 0, 40, *en.T, step=step).max() < 123.


def test_wall_toe_lowers_only_low_grass_and_its_collision():
    buf = MeshBuf()
    xy = np.array([[0., 0.], [1., 0.8], [2., 2.2]])
    for layer, mat, level in (("road", "verge_grass", 123.5), ("collision", "collision_grass", 123.5),
                              ("road", "verge_grass", 129.), ("road", "road_asphalt", 123.5)):
        buf.add(layer, mat, np.column_stack([xy, np.full(3, level)]), xy, [[0, 1, 2]])
    ground = lambda e, n: np.full_like(e, 123.)
    assert cuttings.fit_wall_verges(buf.parts, LineString([(-1, 0), (3, 0)]), ground) == 4
    np.testing.assert_allclose(buf.parts[0].V[:, 2], [123.04, 123.04, 123.5])
    np.testing.assert_array_equal(buf.parts[1].V, buf.parts[0].V)
    np.testing.assert_array_equal(buf.parts[2].V[:, 2], [129., 129., 129.])
    np.testing.assert_array_equal(buf.parts[3].V[:, 2], [123.5, 123.5, 123.5])


def test_upper_batter_reaches_the_bank_without_lowering_its_crown():
    buf = MeshBuf()
    xy = np.array([[0., 6.], [1., 6.], [0., 8.], [1., 8.]])
    buf.add("road", "verge_grass", np.column_stack([xy, [129.5, 129., 129.5, 129.]]),
             xy, [[0, 1, 2], [2, 1, 3]], src="test:vg")
    ground = lambda e, n: np.full_like(e, 124.)
    assert cuttings.join_upper_batters(buf.parts, box(-5, 0, 6, 14), ground) == 2
    np.testing.assert_allclose(buf.parts[0].V[:, 2], [129.5, 123.96, 129.5, 123.96])
    np.testing.assert_array_equal(buf.parts[0].V[:, :2], xy)
    buf.add("road", "verge_grass", np.column_stack([xy, [129.5, 129., 129.5, 129.]]),
             xy, [[0, 1, 2], [2, 1, 3]], src="test:roadside:vg")
    asphalt = box(0.75, 4, 3, 10)
    assert cuttings.join_upper_batters(buf.parts, box(-5, 0, 6, 14), ground, asphalt) == 2
    np.testing.assert_allclose(buf.parts[1].V[1::2, 0], 0.75 - cuttings.BANK_ASPHALT_MARGIN_M)


def test_upper_verge_cannot_raise_a_grid_vertex_of_the_lower_cut():
    buf = MeshBuf()
    v = np.array([[3.008, 4.001, 126.], [4, 4, 126.], [4, 5, 126.],
                  [6, 4, 120.], [7, 4, 120.], [7, 5, 120.]])
    t = np.array([[0, 1, 2], [3, 4, 5]])
    buf.add("road", "verge_grass", v, v[:, :2], t, src="test:vg")
    height = np.full((10, 10), 120.)
    hf = SimpleNamespace(x0=0., y1=9.)
    lowered = np.zeros(height.shape, bool)
    lowered[5, 3] = True
    assert cuttings.separate_upper_verges(buf, list(buf.parts), hf, height, lowered) == 1
    ground, detached = buf.parts
    np.testing.assert_array_equal(ground.T, t[1:])
    np.testing.assert_array_equal(detached.T, t[:1])
    assert detached.src == "test:vg:upper"
    assert detached.layer == ground.layer == "road"


def test_tagged_cycle_footbridge_stays_on_both_banks_above_the_cut():
    planned = cycleways.plan({"ways": [{"osm_way": 123, "part": 0, "geometry": [(0., 0.), (24., 0.)],
                                        "tags": {"highway": "path", "bicycle": "designated", "foot": "designated",
                                                 "segregated": "yes", "surface": "paved", "bridge": "yes"}}]},
                            (0., 0.), [], [], [])
    assert planned[0]["bridge"]
    buf = MeshBuf()
    report = cycleways.build_cutting_bridges(buf, planned, lambda e, n: np.where((e < 0) | (e > 24), 130., 124.))
    assert report[0]["deck_end_z_m"] == [130., 130.]
    for suffix in (":ddr", ":foot"):
        matching = [p for p in buf.parts if p.src.endswith(suffix)]
        assert {p.layer for p in matching} == {"bridge", "collision"}
        for p in matching:
            assert np.any((p.V[:, 0] > 4) & (p.V[:, 0] < 20))
            np.testing.assert_allclose(p.V[:, 2], 130.)
    for p in buf.parts:
        if p.mat == "bridge_soffit":
            np.testing.assert_allclose(p.V[:, 2], 129.70)


def test_cutting_wall_outward_winding_and_metre_uvs():
    buf = MeshBuf()
    P = np.array([[0, 0], [1, 0], [1, 0], [1.04, 0.03], [2, 0.8], [2.4, 1.8]])
    lin = furniture.Lin(buf, lambda e, n: 120.0 + e * 0.04)
    furniture.cutting_wall(lin, P, "test:cutting", lambda e, n: 124.0 + e * 0.04)
    right, left, cap, collision = buf.parts[:4]
    assert {p.mat for p in (right, left, cap)} == {"retaining_wall"}
    spec = json.loads((pipeline.REPO / "art-source/world/materials/materials_spec.json").read_text(encoding="utf-8"))
    assert materials.M[right.mat]["texture_set"] == "retaining_wall_cast"
    texture = spec["sets"]["retaining_wall_cast"]
    assert right.mat in texture["slots"]
    px_per_m = np.asarray(texture["files"]["High"]["res"]) / texture["tile_m"]
    assert np.max(px_per_m) / np.min(px_per_m) < 1.01
    for face, direction in ((right, -1), (left, 1)):
        cross = _normals(face)
        assert np.all(cross[:, 1] * direction > 0)
        assert np.allclose(cross[:, 2], 0)
        assert np.allclose(face.UV[1::2, 1], np.diff(face.V[:, 2].reshape(-1, 2), axis=1)[:, 0])
        assert np.allclose(np.diff(face.UV[::2, 0]), np.linalg.norm(np.diff(face.V[::2, :2], axis=0), axis=1))
        texture_pixels = np.diff(face.UV[::2, 0]) * px_per_m[0]
        assert np.allclose(texture_pixels / np.linalg.norm(np.diff(face.V[::2, :2], axis=0), axis=1), px_per_m[0])
        assert np.all(face.UV1[1::2, 1] == 1)
    assert np.all(_normals(cap)[:, 2] > 0)
    assert collision.layer == "collision"
    for part in buf.parts:
        assert np.all(np.linalg.norm(_normals(part), axis=1) > 2e-6)


def test_cutting_wall_supports_upper_lane_from_below_without_rail_in_lane():
    buf = MeshBuf()
    xy = np.array([[0, -0.5], [6, -0.5], [6, 0.5], [0, 0.5]])
    z = 126.0 + 0.1 * xy[:, 0]
    buf.add("road", "road_asphalt", np.column_stack([xy, z]), xy, np.array([[0, 1, 2], [0, 2, 3]]))
    roadway = furniture.SurfaceTop(buf.parts)
    lin = furniture.Lin(buf, lambda e, n: np.full_like(e, 120.0))
    p = np.column_stack([np.linspace(0.5, 5.5, 6), np.zeros(6)])
    furniture.cutting_wall(lin, p, "test:under-upper-road", lambda e, n: np.full_like(e, 126.0), roadway)
    assert {part.mat for part in buf.parts[1:]} == {"retaining_wall", "collision_fence"}
    for part in buf.parts[1:]:
        assert np.min(part.V[:, 2]) >= 119.6
        assert np.max(part.V[:, 2]) > 125.5
        assert np.all(part.V[:, 2] <= 126.0 + 0.1 * part.V[:, 0] - furniture.LANE_FLOOR_M + 1e-8)


def test_cutting_wall_reaches_terrace_beyond_near_bank_sample():
    buf = MeshBuf()
    lin = furniture.Lin(buf, lambda e, n: np.full_like(e, 120.0))
    p = np.column_stack([np.linspace(0., 8., 5), np.zeros(5)])
    furniture.cutting_wall(lin, p, "test:terrace", lambda e, n: np.where(n > 2.5, 126., 120.))
    np.testing.assert_allclose(buf.parts[0].V[1::2, 2], 126.15)


def test_cutting_wall_moves_clear_of_a_small_overlap_with_the_lower_lane():
    buf = MeshBuf()
    for level, ymin, ymax in ((120., -5., -0.05), (126., 0.3, 5.)):
        xy = np.array([[-1., ymin], [9., ymin], [9., ymax], [-1., ymax]])
        buf.add("road", "road_asphalt", np.column_stack([xy, np.full(4, level)]),
                xy, np.array([[0, 1, 2], [0, 2, 3]]))
    roadway = furniture.SurfaceTop(buf.parts)
    lin = furniture.Lin(buf, lambda e, n: np.full_like(e, 120.0))
    p = np.column_stack([np.linspace(0., 8., 5), np.zeros(5)])
    furniture.cutting_wall(lin, p, "test:near-lower-lane", lambda e, n: np.where(n > 2.5, 126., 120.), roadway)
    right, _, cap, _ = buf.parts[2:]
    assert right.V[:, 1].min() >= 0.075 - 1e-8
    np.testing.assert_allclose(cap.V[:, 2], 126.0 - furniture.LANE_FLOOR_M)


def test_bridge_span_end_over_cut_does_not_emit_full_width_abutment():
    buf = MeshBuf()
    xy = np.array([[-1., -8.], [1., -8.], [1., 8.], [-1., 8.]])
    buf.add("road", "road_asphalt", np.column_stack([xy, np.full(4, 121.)]),
            xy, np.array([[0, 1, 2], [0, 2, 3]]))
    line = SimpleNamespace(s=np.array([0., 8.]), point=lambda s: np.array([s, 0.]),
                           frame=lambda s: (np.array([1., 0.]), np.array([0., 1.])))
    chain = SimpleNamespace(id="test:span", line=line, hw=np.array([3., 3.]), zc=lambda s: 127.,
                            bridge=np.array([True, True]), edges=[], meta={})
    hf = SimpleNamespace(sample=lambda e, n: 121.)
    report = []
    floor = furniture.SurfaceTop(buf.parts).min_over
    meshing.build_bridge_supports(buf, chain, hf, None, report, carriageway_floor=floor)
    abutments = [p for p in buf.parts if p.src.endswith(":abutment")]
    assert len(abutments) == 1
    assert abutments[0].V[:, 0].min() > 7.
    assert report[0]["abutments_skipped_over_cut_m"] == [0.]
