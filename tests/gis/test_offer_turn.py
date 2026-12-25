"""Regression for D94 offer-only swept-path width floors (metres)."""
from pathlib import Path
import yaml
import numpy as np
from roads import network as N


def test_wiadukt_offer_turns():
    path = Path(__file__).parents[2] / "Data/Regions/dw669-wiadukt/overrides.yaml"
    entries = yaml.safe_load(path.read_bytes())["overrides"]
    for way in ("967906969", "1363615465", "646816239"):
        spec = next(o["set"] for o in entries
                    if o.get("target", {}).get("edge", "").startswith(f"w{way}:"))
        assert spec["offer_route"] and "offer_taper_end" not in spec
        profile = spec["offer_turn_width_m"]
        assert min(w for t, w in profile) >= 6.5
        assert max(w for t, w in profile) > 6.5


def test_turn_floor_preserves_clearance():
    prov = dict(offer_turn_width_m=[[0, 7], [1, 10]], gameplay_widen_m=1.5,
                gameplay_shift_left_m=0, gameplay_clearance_m=[None, 1.25])
    # 0.75 already spent on the right, so only another 0.50 per side.
    actual = N.offer_turn_floor(prov, np.array([0., .5, 1.]), np.array([3.25]*3))
    np.testing.assert_allclose(actual, [3.5, 3.75, 3.75])
