from types import SimpleNamespace

import numpy as np
import shapely

from streetscape.foundation_grade import FoundationGrade
from terrain_mesh.chunks import sample_surface


def test_floor_and_opening_clearance_on_the_exported_terrain():
    z = np.full((32, 32), 102.0)
    hf = SimpleNamespace(x0=0, y1=31)
    grade = FoundationGrade()
    footprint = shapely.box(10.3, 10.4, 17.6, 18.7)
    grade.add_floor(footprint, floor=101.2, footing=99.0)
    grade.add_opening((10.3, 13.4), (10.3, 14.6), sill=101.4, footing=99.0)
    grade.add_opening((19.3, 15.4), (19.8, 16.6), sill=101.4, footing=99.0)
    keep = np.zeros_like(z, dtype=bool)
    keep[20, 9] = True
    result = grade.apply(z, hf, keep)

    e, n = np.asarray(footprint.exterior.coords).T
    assert np.all(sample_surface(result, hf.x0, hf.y1, e, n) <= 101.2)
    assert sample_surface(result, hf.x0, hf.y1, 19.55, 16.0) <= 101.4
    assert result[20, 9] == 102.0
    assert 101.15 < result[16, 7] < 102.0
    assert result[16, 5] == 102.0
    assert np.all(result <= z)
    assert np.all(z == 102.0)


def test_cut_limits_footing_and_tile_boundary():
    z = np.full((16, 16), 105.0)
    hf = SimpleNamespace(x0=0, y1=15)
    grade = FoundationGrade()
    grade.add_floor(shapely.box(-1, 5, 6, 10), floor=100.0, footing=104.5)
    grade.add_opening((10, 5), (10, 9), sill=99.0, footing=99.0)
    result = grade.apply(z, hf, np.zeros_like(z, dtype=bool))

    assert result[8, 3] == 104.5
    assert result[8, 10] == 104.2
    np.testing.assert_array_equal(result[:, 0], z[:, 0])


def test_split_hall_door_on_slope_respects_road_and_supports_sill():
    # E350, local 1 m conform samples relative to the lower target, rounded to mm.
    hf = SimpleNamespace(x0=-588, y1=255)
    sill = 137.705114
    z = np.full((19, 19), sill + 1.0)
    z[7:12, 7:12] = sill - 0.05 + np.array([
        [1.894, 1.675, 1.264, 1.126, 1.044],
        [1.670, 1.485, 1.080, 0.863, 0.840],
        [1.527, 1.385, 1.029, 0.811, 0.729],
        [1.521, 1.395, 0.980, 0.759, 0.713],
        [1.596, 1.122, 0.933, 0.747, 0.725],
    ])
    start = np.array([-579.126215, 246.009914])
    end = np.array([-579.289143, 245.023276])
    grade = FoundationGrade()
    grade.add_opening(start, end, sill + 0.45, footing=136.0)
    grade.add_opening(start, end, sill, footing=136.0)
    keep = np.zeros_like(z, dtype=bool)
    keep[:, 6] = True  # road in the blend zone
    result = grade.apply(z, hf, keep)
    np.testing.assert_array_equal(result[keep], z[keep])
    e, n = np.linspace(start, end, 11).T
    np.testing.assert_allclose(sample_surface(result, hf.x0, hf.y1, e, n), sill - 0.05)

    keep[:, 8] = True  # road crossing the apron prevents a deeper cut
    guarded = grade.apply(z, hf, keep)
    np.testing.assert_array_equal(guarded[keep], z[keep])
    assert np.max(z - guarded) <= 0.8 + 1e-10
