"""Weryfikacja M10/M25 z zrodel pierwotnych: stale oznakowania poziomego vs rozporzadzenie (zadania 18, 25).

P-11 zostalo skorygowane w zadaniu 25 (M25) do wartosci z rys. 4.2.2.1 - test przechodzi.
Oba warianty P-21 sprawdzamy na generowanej geometrii po decyzji właściciela B-002.

Zrodlo pierwotne: zalacznik nr 2 do rozporzadzenia Ministra Infrastruktury z dnia
3 lipca 2003 r. w sprawie szczegolowych warunkow technicznych dla znakow i sygnalow
drogowych oraz urzadzen bezpieczenstwa ruchu drogowego i warunkow ich umieszczania
na drogach - tekst jednolity Dz.U. 2019 poz. 2311 (WDU20190002311, status "obowiazujacy",
zmieniony m.in. Dz.U. 2021 poz. 2066, Dz.U. 2022 poz. 2377, Dz.U. 2026 poz. 132;
odczyt 2026-11-12 z ISAP/ELI: api.sejm.gov.pl / isap.sejm.gov.pl, zalacznik nr 2 =
strony Dz.U. 526-906). Numery stron ponizej to strony Dziennika Ustaw poz. 2311.

Uruchomienie: uv run --project tools/worldgen pytest tests/gis/test_markings_pl_verify.py -q
"""

import sys
from pathlib import Path

import numpy as np
import pytest

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / "tools" / "worldgen"))
from roads import p21_hatch  # noqa: E402
from roads import standards as S  # noqa: E402

pytestmark = pytest.mark.unit


def test_p11_square_and_gap_vs_rys_4_2_2_1():
    # M25: skorygowane do rys. 4.2.2.1 (zal. nr 2, Dz.U. 2019 poz. 2311, str. 569, PDF
    # D2019000231102.pdf on isap.sejm.gov.pl): kwadraty 0,5 m, odstep 0,5 m; pkt 4.2.2
    # (str. 569): "Powierzchnie przejazdu wyznaczaja dwie linie przerywane, poprzeczne
    # do osi jezdni... nie mniejsza niz 1,8 m (jednokierunkowy) / 3,0 m (dwukierunkowy)".
    assert S.P11_SQUARE == 0.50
    assert S.P11_GAP == 0.50


@pytest.mark.parametrize(("spec", "width", "gap"), [
    ({}, 0.24, 0.39),
    ({"p21_variant": "P-21a"}, 0.24, 0.39),
    ({"p21_variant": "P-21b"}, 0.60, 0.98),
    ({"p21_variant": "P-21a", "stripe_w_m": 0.28, "stripe_gap_m": 0.28}, 0.28, 0.28),
])
def test_p21_hatch_vs_pkt_5_2_7_1(spec, width, gap):
    # Zał. nr 2, Dz.U. 2019 poz. 2311, str. 587. Szerokość i odstęp mierzone prostopadle do pasów.
    geometry = p21_hatch.hatch({
        "polygon_en": [[0, 0], [20, 0], [20, 4], [0, 4]],
        "axis": [[0, 2], [20, 2]],
        **spec,
    })
    normal = np.array([-1.0, 1.0]) / np.sqrt(2.0)  # pasy pod 45°
    spans = sorted((min(q @ normal), max(q @ normal)) for q in geometry["stripes"])
    assert len(spans) > 2
    for lo, hi in spans:
        assert hi - lo == pytest.approx(width)
    for (_, prev_hi), (lo, _) in zip(spans, spans[1:]):
        assert lo - prev_hi == pytest.approx(gap)
    assert geometry["border"][0][2:, 1] == pytest.approx([0.24, 0.24])
