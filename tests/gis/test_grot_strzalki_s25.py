"""P0-G1 (raport artifacts/helium-strzalki-pasow-s25/WYNIKI.md): `arrow_glyph()` przy `long=True`
urywał groty strzałek skrętu — ramię i grot stykały się tylko krawędzią na czubku ramienia,
`union_all().buffer(0)` dawał MultiPolygon, a `max(geoms, key=area)` cicho zostawiał sam trzon
(13/13 strzałek long=True bez grotu, pole 0,669 m² zamiast ~1,36 m²).

Ten test pilnuje, że KAŻDA kombinacja skrętów i OBIE długości dają JEDEN spójny, walidny
wielokąt z grotem. Wymiary z rozporządzenia (rys. 3.2.1.2: len 5,00/7,50 m, head_len 2,05 m,
head_w 0,75 m, shaft_w 0,15 m) siedzą w standards.py i są tu tylko czytane.
Kąt/długość ramienia skrętu (60°/45°, 1,1 m) nie mają źródła w rozporządzeniu — UNVERIFIED.

Uruchomienie: wgpy -m pytest tests/gis/test_grot_strzalki_s25.py -q
"""

import sys
from pathlib import Path

import numpy as np
import pytest
from shapely.geometry import Polygon

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))
from roads import standards as S  # noqa: E402
from roads.markings import arrow_glyph  # noqa: E402

pytestmark = pytest.mark.unit

# wszystkie kombinacje skrętów, jakie przechodzą przez filtr w _build_markings (turn:lanes)
ALL_TURNS = [
    [],
    ["through"],
    ["left"],
    ["right"],
    ["slight_left"],
    ["slight_right"],
    ["through", "left"],
    ["through", "right"],
    ["left", "through"],
    ["right", "through"],
    ["through", "slight_left"],
    ["through", "slight_right"],
    ["left", "right"],
    ["left", "slight_left"],
    ["right", "slight_right"],
    ["through", "left", "right"],
    ["slight_left", "through"],
    ["slight_right", "through"],
]
LONGS = [False, True]

SIDE_TURNS = ("left", "right", "slight_left", "slight_right")


def _gw(g):
    ys = np.asarray(g.exterior.coords)[:, 1]
    return float(np.abs(ys).max())


@pytest.mark.parametrize("turns", ALL_TURNS, ids=[";".join(t) or "(puste)" for t in ALL_TURNS])
@pytest.mark.parametrize("long", LONGS)
def test_arrow_is_single_valid_polygon(turns, long):
    """Jeden spójny wielokąt (nie MultiPolygon), walidny, bez dziur."""
    g = arrow_glyph(list(turns), long)
    assert isinstance(g, Polygon), f"{turns} long={long}: {g.geom_type}"
    assert g.is_valid
    assert g.geom_type == "Polygon"          # unia nie może się rozpaść na części (P0-G1)
    assert len(g.interiors) == 0
    assert g.area > 0.3                       # bryła, nie igła


@pytest.mark.parametrize("turns", ALL_TURNS, ids=[";".join(t) or "(puste)" for t in ALL_TURNS])
@pytest.mark.parametrize("long", LONGS)
def test_arrow_side_head_present(turns, long):
    """Każdy skręt boczny ma grot: najdalszy punkt w kierunku skrętu >= 1,5 m od osi pasa
    (bez grotu zostaje samo ramię: gw ~0,99 m przy long=True — P0-G1)."""
    g = arrow_glyph(list(turns), long)
    if not any(t in SIDE_TURNS for t in turns):
        pytest.skip("brak skrętu bocznego")
    assert _gw(g) >= 1.5, f"{turns} long={long}: gw={_gw(g):.3f} (grot ucięty?)"


@pytest.mark.parametrize("turns", ALL_TURNS, ids=[";".join(t) or "(puste)" for t in ALL_TURNS])
@pytest.mark.parametrize("long", LONGS)
def test_arrow_head_area_not_dropped(turns, long):
    """Pole strzałki ze skrętem >= pole trzonu + ramię + grot (grot ~0,6-0,7 m²).
    Przy long=True bez grotu było 0,669 m²; z grotem >= 1,28 m²."""
    g = arrow_glyph(list(turns), long)
    if not any(t in SIDE_TURNS for t in turns):
        pytest.skip("brak skrętu bocznego")
    d = S.ARROW_LONG if long else S.ARROW_SHORT
    stem_end = d["len"] - d["head_len"] if ("through" in turns or not turns) else d["len"] * 0.45
    shaft_area = stem_end * d["shaft_w"]
    assert g.area >= shaft_area + 0.55, f"{turns} long={long}: area={g.area:.3f}"


@pytest.mark.parametrize("long", LONGS)
def test_arrow_through_length_from_regulation(long):
    """Strzałka wprost ma dokładnie długość z rys. 3.2.1.2 (5,00 / 7,50 m) i grot na końcu."""
    d = S.ARROW_LONG if long else S.ARROW_SHORT
    g = arrow_glyph(["through"], long)
    xs = np.asarray(g.exterior.coords)[:, 0]
    assert xs.max() - xs.min() == pytest.approx(d["len"], abs=0.02)
    assert _gw(g) == pytest.approx(d["head_w"] / 2, abs=0.02)


@pytest.mark.parametrize("long", LONGS)
@pytest.mark.parametrize("turn", ["left", "right", "slight_left", "slight_right"])
def test_arrow_left_right_mirror_symmetric(turn, long):
    """left vs right (i slight_*) to dokładnie odbite lustrzanie — oba mają grot, oba spójne."""
    mirror = {"left": "right", "right": "left", "slight_left": "slight_right", "slight_right": "slight_left"}
    g1 = arrow_glyph([turn], long)
    g2 = arrow_glyph([mirror[turn]], long)
    assert g1.area == pytest.approx(g2.area, abs=1e-6)
    assert _gw(g1) == pytest.approx(_gw(g2), abs=1e-6)
    assert isinstance(g1, Polygon) and isinstance(g2, Polygon)


@pytest.mark.parametrize("long", LONGS)
def test_arrow_side_turn_stays_within_arrow_length(long):
    """Strzałka skrętu nie wystaje poza długość strzałki w osi pasa (rys. 3.2.1.2)."""
    d = S.ARROW_LONG if long else S.ARROW_SHORT
    for turn in SIDE_TURNS:
        for combo in ([turn], [turn, "through"], ["through", turn]):
            g = arrow_glyph(list(combo), long)
            xs = np.asarray(g.exterior.coords)[:, 0]
            assert xs.max() <= d["len"] + 0.01, f"{combo} long={long}: {xs.max():.3f} > {d['len']}"


def test_p9_guidance_arrow_unchanged():
    """P-9 (guide_left/guide_right) nie przechodzi przez ścieżkę P-8 — regresja: nadal jeden wielokąt."""
    for turn, sg in (("guide_left", 1.0), ("guide_right", -1.0)):
        g = arrow_glyph([turn], False)
        assert isinstance(g, Polygon) and g.is_valid
        ys = np.asarray(g.exterior.coords)[:, 1]
        tip = max(g.exterior.coords, key=lambda c: c[0])
        assert sg * tip[1] > 2.0
        assert 1.0 < _gw(g) < 3.2
