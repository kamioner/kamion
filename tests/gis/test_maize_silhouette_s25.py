"""corn-s25 (lead s25, regen wave 19 dw671-jezewo-03 chase: maize fields read as even green walls / boxes).

Cause: the wall cells of the verge atlas were 92-98 % opaque between knee and tassel, with a tassel line of +-0.1 m and
plants running through the cell lines, so every 3.2 x 2.2 m row card was a filled rectangle with ruled top and ends
(and stayed one in the coverage-keeping mips); every card drew its height from one range, so the tops lay in a plane.
These tests hold the silhouette of the card (streetscape.verge_atlas) and the uneven growth (streetscape.field_crops).
"""
import numpy as np
import pytest
from PIL import Image

from streetscape import field_crops as FC
from streetscape import verge_atlas as VA

import test_fields_r3_0334 as R3


@pytest.fixture(scope="module")
def atlas():
    return VA.texture()


def _runs(alpha):
    """Alpha (H, W) bool of each run of wall cells (the row card run, the short run)."""
    cw = VA.TEX_W // VA.N_MAIZE
    return [alpha[: VA.TEX_H // 2, a * cw:b * cw] for a, b in VA.MAIZE_CLUMPS]


def _top_m(run):
    """Metres from the cell top to the first plant texel, per column (columns without a plant left out)."""
    has = run.any(axis=0)
    return np.argmax(run, axis=0)[has] * VA.MAIZE_H_M / run.shape[0]


def test_wall_runs_cover_the_cells_the_cards_map():
    assert VA.MAIZE_CLUMPS == ((VA.MAIZE_ROW_CELL, VA.MAIZE_ROW_CELL + 2), (VA.MAIZE_CLUMP_CELL, VA.MAIZE_CLUMP_CELL + 1))
    assert VA.MAIZE_CLUMPS[-1][1] == VA.N_MAIZE_WALL == VA.MAIZE_EDGE_CELL
    u = np.linspace(0.0, 0.999, 50)
    row, _ = FC._cell_uv(u, u, 2)
    short, _ = FC._cell_uv(u, u, 1)
    assert np.allclose(np.sort(row[:, :2], axis=1), [VA.MAIZE_ROW_CELL / VA.N_MAIZE, (VA.MAIZE_ROW_CELL + 2) / VA.N_MAIZE])
    assert np.allclose(np.sort(short[:, :2], axis=1), [VA.MAIZE_CLUMP_CELL / VA.N_MAIZE, (VA.MAIZE_CLUMP_CELL + 1) / VA.N_MAIZE])
    assert (row[:, 0] > row[:, 1]).any() and (row[:, 0] < row[:, 1]).any()      # mirrored and not


def test_a_card_is_not_a_filled_rectangle(atlas):
    a = np.asarray(atlas)[..., 3] > 127
    cw = VA.TEX_W // VA.N_MAIZE
    for run in _runs(a):
        h, w = run.shape
        assert 0.42 < run.mean() < 0.68                              # r4: 0.72-0.76 of the whole cell
        assert not run[:, :2].any() and not run[:, -2:].any()        # no plant texel on the line where the card ends
        # the ends: leaf tips in the outer 0.15 m, the closed crop inside (r4: 0.95 / 0.94 - leaves cut on the line)
        m = int(0.15 / VA.MAIZE_CELL_M * cw)
        body = run[int(0.3 * h):int(0.85 * h)]
        assert body[:, 3 * m:-3 * m].mean() > 0.88
        assert body[:, :m].mean() < 0.2 and body[:, -m:].mean() < 0.2
        # ... and ragged: the first plant texel of a pixel row wanders by centimetres, it is not a vertical line
        first = np.argmax(body, axis=1)[body.any(axis=1)] * VA.MAIZE_CELL_M / cw
        assert first.std() > 0.04                                    # r4: 0.006 m
        # the top corners are open (shoulders), the middle of the run stands taller (r4: 0.74-0.87 against 0.8)
        band = run[int(0.12 * h):int(0.42 * h)]
        mid = band[:, w // 4:3 * w // 4].mean()
        assert mid > 0.4 and band[:, :m * 2].mean() < 0.5 * mid and band[:, -m * 2:].mean() < 0.5 * mid


def test_tassel_line_is_uneven_at_a_scale_the_mips_keep(atlas):
    a = np.asarray(atlas)[..., 3] > 127
    for run in _runs(a):
        top = _top_m(run)
        assert top.std() > 0.15                                      # r4: 0.10-0.11 m, tassels included (a ruled top)
    # mip 4 (16 x 16 texels -> 7.5 cm; a card ~30 px tall, i.e. ~80 m out on a phone): the top still steps
    cw = VA.TEX_W // VA.N_MAIZE
    row = atlas.crop((0, 0, 2 * cw, VA.TEX_H // 2)).resize((2 * cw // 16, VA.TEX_H // 32), Image.BOX)
    m = np.asarray(row)[..., 3] > 127
    cols = m[:, 3:-3]                                                # the body of the run, without its shoulders
    top = np.argmax(cols, axis=0)[cols.any(axis=0)] * 16 * VA.MAIZE_H_M / (VA.TEX_H // 2)
    assert top.max() - top.min() >= 0.5 and top.std() > 0.13 and len(np.unique(top)) >= 7     # r4: 0.375 / 0.11 / 6
    assert m[int(0.4 * m.shape[0]):int(0.85 * m.shape[0]), 3:-3].mean() > 0.9     # and the body stays closed far out


def test_every_wall_plant_stands_whole_inside_its_run(atlas):
    """A stalk never stands on a run end, and the foot row is stalks only (the transition to the ground)."""
    a = np.asarray(atlas)[..., 3] > 127
    px_m = (VA.TEX_W // VA.N_MAIZE) / VA.MAIZE_CELL_M
    for run in _runs(a):
        foot = run[-8:-3].any(axis=0)
        xs = np.nonzero(foot)[0]
        assert xs.min() >= 0.04 * px_m and xs.max() <= run.shape[1] - 0.04 * px_m
        assert 0.08 < run[-8:-3].mean() < 0.45                       # stalks with ground between, not a hem


def test_the_stand_grows_unevenly_in_patches():
    o = R3._maize_origin()
    rng = np.random.default_rng(3)
    P = rng.uniform(-400.0, 400.0, (40000, 2))
    g = FC.maize_growth(P, o)
    assert g.min() >= FC.MAIZE_GROWTH[0] - 1e-9 and g.max() <= FC.MAIZE_GROWTH[1] + 1e-9
    assert g.std() > 0.04 and (g < 0.88).mean() > 0.08 and (g > 0.98).mean() > 0.08
    # patches, not salt: neighbours 1.5 m apart (the next card row) agree, 40 m apart they do not
    near = FC.maize_growth(P + np.array([1.5, 0.0]), o)
    far = FC.maize_growth(P + np.array([40.0, 0.0]), o)
    assert np.abs(near - g).mean() < 0.035 and np.corrcoef(g, far)[0, 1] < 0.35
    # a function of the EPSG:2180 position: two tiles agree at their seam
    assert np.allclose(FC.maize_growth(P - np.array([500.0, 0.0]), (o[0] + 500.0, o[1])), g)
    assert FC.MAIZE_H[0] * FC.MAIZE_GROWTH[0] >= 1.55 and FC.MAIZE_H[1] * FC.MAIZE_GROWTH[1] <= 2.6


def test_card_tops_of_a_stand_do_not_lie_in_one_plane():
    o = R3._maize_origin()
    buf, hf, col, dist = R3._crop_world()
    FC.build(buf, col, hf, np.zeros(hf.z.shape), o, dist, None, {})
    V = next(p for p in buf.parts if p.src == "field_crops:maize").V.reshape(-1, 4, 3)
    h = V[:, 2:, 2] - V[:, :2, 2] - FC.MAIZE_SINK_M                  # both ends of every row card
    assert h.std() > 0.17 and np.percentile(h, 95) - np.percentile(h, 5) > 0.55      # r4: 0.14 m / 0.43 m
    mid = V[:, :2, :2].mean(1)
    assert np.corrcoef(h.mean(1), FC.maize_growth(mid, o))[0, 1] > 0.5               # the patches carry it
    E = next(p for p in buf.parts if p.src == "field_crops:maize_edge").V.reshape(-1, 4, 3)
    he = E[:, 2:, 2].mean(1) - E[:, :2, 2].mean(1)
    assert he.max() <= FC.MAIZE_H[1] * FC.MAIZE_GROWTH[1] * 1.06 + FC.MAIZE_SINK_M + 0.01
