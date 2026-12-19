import numpy as np
import pytest
from tools.worldgen.podlasie_gaps import fill


def test_measured_first_and_idw_on_plane():
    z = np.indices((101, 101))[0].astype(float)
    extra = np.full_like(z, np.nan)
    extra[50, 50] = 50
    z[50, 50] = z[60, 60] = np.nan
    mask = fill(z, np.ones_like(z, bool), extra)
    assert (mask[50, 50], mask[60, 60]) == (1, 2)
    assert z[60, 60] == pytest.approx(60)
    assert np.isfinite(z).all()


def test_limit_and_no_anchor():
    z = np.ones((100, 100))
    extra = np.full_like(z, np.nan)
    z[40, 40:47] = np.nan
    with pytest.raises(ValueError, match="exceeds"):
        fill(z, np.ones_like(z, bool), extra)
    z[40, 46] = 1
    fill(z, np.ones_like(z, bool), extra)
    z[:32, :32] = np.nan
    z[32, 0] = z[0, 32] = np.nan
    with pytest.raises(ValueError, match="32 m"):
        fill(z, np.ones_like(z, bool), extra)


def test_border_preserves_polish_nodes_and_replaces_foreign_data():
    z = np.full((100, 100), 123.0)
    country = np.indices(z.shape)[1] < 40
    z[:, 40:] = -1
    z[:, 60:] = np.nan
    mask = fill(z, country, np.full_like(z, np.nan))
    assert np.array_equal(mask == 3, ~country)
    assert np.allclose(z, 123)
