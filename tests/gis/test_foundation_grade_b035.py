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
