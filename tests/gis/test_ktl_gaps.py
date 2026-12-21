import base64
import hashlib
import zlib

import numpy as np
import pytest

from tools.worldgen.ktl.gaps import CORE, repair


def decode(meta, name):
    record = meta[name]
    raw = zlib.decompress(base64.b64decode(record["zlib_base64"]))
    assert hashlib.sha256(raw).hexdigest() == record["sha256"]
    return np.frombuffer(raw, "u1").reshape(meta["shape"])


@pytest.mark.parametrize("holes", [1, 2])
def test_threshold_and_halo(holes):
    z = np.full((74, 84), 123.)
    z[CORE][0, :holes] = np.nan
    country = np.ones_like(z, bool)
    alt = np.zeros_like(country)
    alt[CORE][-1, -1] = True
    out, meta = repair(z, country, alt, lambda: np.full((10, 20), 125.))
    assert meta["small"] == (holes == 1)
    assert meta["counts"] == [199-holes, 1, holes, 0, 0]
    np.testing.assert_allclose(out, 123.)
    assert decode(meta, "repairs")[0, 0] == 2


def test_prg_and_distant_donors():
    z = np.full((144, 144), 140.)
    country = np.ones_like(z, bool)
    country[:, 72:] = False
    z[:, 72:] = 999.
    z[:72, :72] = np.nan
    out, meta = repair(z, country, np.zeros_like(country), lambda: np.full((80,80), 120.))
    mask = decode(meta, "repairs")
    np.testing.assert_array_equal(decode(meta, "country"), country[CORE])
    assert mask[0, 0] == 4 and np.all(mask[:, 40:] == 3)
    assert out[0, 0] == out[-1, -1] == 120
    assert 120 < out[-1, 50] < 140
    assert np.isfinite(out).all()


def test_no_neighbours():
    z = np.full((80, 80), np.nan)
    with pytest.raises(ValueError, match="neighbours"):
        repair(z, np.ones_like(z, bool), np.zeros_like(z, bool), lambda: z[CORE])

def test_stitch_preserves_interior_measurements():
    from tools.worldgen.ktl.gaps import edge_adjustment
    z = np.full((129,129), 15000)
    codes = np.full_like(z, 3)
    codes[1, 60] = 0
    target = [r.copy() for r in (z[0], z[-1], z[:,0], z[:,-1])]
    target[0][1:-1] += 100
    delta = edge_adjustment(z, codes, target)
    np.testing.assert_array_equal((z+delta)[0], target[0])
    assert delta[1,60] == 0 and delta[32,64] == 50 and delta[64,64] == 0
