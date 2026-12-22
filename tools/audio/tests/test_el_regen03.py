"""GR-M (mistral-naprawy-audio-narzedzia-s25): el_regen03.best_window off-by-one.

The last admissible window starts (k up to len(lv)-n inclusive) were excluded from the cost, and a start
without WIN_S+SEAM_S behind it was not rejected (loopify would cut a short loop). Both are pinned here:
without the fix these tests fail (3.50 s / 0.00 s instead of 3.75 s / 0.25 s).
"""

import numpy as np

from el_prepare import FS
from el_regen03 import SEAM_S, WIN_S, best_window, loopify


def _blocks(spec: list[tuple[int, float]]) -> np.ndarray:
    """Signal of 0.25 s constant-amplitude blocks: [(n_blocks, level), ...]."""
    return np.concatenate([np.full(int(n * 0.25 * FS), lvl, dtype=np.float64) for n, lvl in spec])


def test_best_window_counts_last_admissible_start():
    # 10 s take, 40 blocks of 0.25 s. Blocks 0..14 wobble, blocks 15..39 are steady -> the steadiest
    # WIN_S window starts at block 15 = 3.75 s (the old range(0, len(lv)-n-1) stopped at 3.50 s).
    x = _blocks([(8, 2.0), (7, 0.5), (25, 1.0)])
    assert len(x) == int(10 * FS)
    assert best_window(x) == 3.75


def test_best_window_rejects_start_without_seam_tail():
    # 6.5 s take, 26 blocks. Steady from block 2 (0.50 s), but 0.50 s + WIN_S+SEAM_S = 6.54 s > 6.5 s,
    # so that start must be rejected and the best admissible one is block 1 = 0.25 s
    # (without the guard a range-only fix would pick 0.50 s; without any fix the old range gives 0.00 s).
    x = _blocks([(2, 2.0), (24, 1.0)])
    assert len(x) == int(6.5 * FS)
    assert best_window(x) == 0.25


def test_best_window_steady_take_picks_first_window():
    x = _blocks([(40, 1.0)])
    assert best_window(x) == 0.0


def test_best_window_start_always_has_full_loop_behind_it():
    rng = np.random.default_rng(7)
    for dur in (WIN_S + SEAM_S, 6.5, 10.0, 12.3):
        x = rng.standard_normal(int(dur * FS)) * 0.1
        t0 = best_window(x)
        assert len(loopify(x, t0)) == int(WIN_S * FS)
