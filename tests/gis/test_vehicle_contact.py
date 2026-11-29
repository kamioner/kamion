"""ADR 0050: contact shadow / AO patch of parked vehicles (life_props.contact_spec + Kamion/World Vehicle Contact).
The occlusion below is a numpy port of the shader's fragment function (keep the two in sync)."""

from __future__ import annotations

import sys
from pathlib import Path

import numpy as np
import pytest

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "tools" / "worldgen"))

from streetscape import life_props as LP  # noqa: E402


def _strip(x, a, h):
    l, r = a - x, a + x
    return 0.5 * (l / np.sqrt(l * l + h * h) + r / np.sqrt(r * r + h * h))


def _slab(px, pz, s):
    return np.clip(_strip(px, s[1], s[3]), 0, 1) * np.clip(_strip(pz - s[0], s[2], s[3]), 0, 1)


def occlusion(spec, px, pz):
    st = spec["strength"]
    op = (1 - st[0] * _slab(px, pz, spec["slab0"])) * (1 - st[1] * _slab(px, pz, spec["slab1"]))
    ty = spec["tyre"]
    tx = np.clip(_strip(np.abs(px) - ty[0], ty[1], ty[3]), 0, 1)
    for a in spec["axles"]:
        op = op * (1 - st[2] * tx * np.clip(_strip(pz - a, ty[2], ty[3]), 0, 1))
    pa = spec["patch"]
    edge = np.minimum(pa[1] - np.abs(px), pa[2] - np.abs(pz - pa[0]))
    f = np.clip(edge / pa[3], 0, 1)
    f = f * f * (3 - 2 * f)
    return (1 - op) * f


NAMES = [f"car_{b}_silver" for b in LP.CARS] + ["van_white", "tractor_white", "trailer_curtain_0", "trailer_box_0"]


def test_every_vehicle_has_a_spec_and_others_none():
    for n in NAMES:
        s = LP.contact_spec(n)
        assert s is not None, n
        assert all(len(v) == 4 for v in s.values()), n
    for n in ("bench", "sign_post", "lamp_double_mast_10m"):
        assert LP.contact_spec(n) is None
    # Static yard props & street-lamp footings (propcontact_* in InstanceImporter)
    for n in ("container_20_0", "container_40_3", "gatehouse", "barrier_base",
              "pallets_empty_4", "pallets_empty_12", "pallet_load",
              "lamp_8m", "lamp_arc_9m", "lamp_heritage_4m", "lamp_old_steel_8m", "lamp_old_concrete_9m"):
        s = LP.contact_spec(n)
        assert s is not None and all(len(v) == 4 for v in s.values()) and s["strength"][2] == 0.0, n
    sb = LP.contact_spec("bin_1100_green")
    assert sb is not None and all(len(v) == 4 for v in sb.values()) and sb["strength"][2] > 0.0
    assert sb["axles"][:2] == pytest.approx([0.36, -0.36])


@pytest.mark.parametrize("name,half_width,z", [
    ("container_20_0", LP.CONTAINER_W / 2, 0.0),
    ("container_40_3", LP.CONTAINER_W / 2, 0.0),
    ("trailer_curtain_0", LP.TRAILER_W / 2, 9.0),
])
def test_yard_ao_extends_past_body_with_smooth_fade(name, half_width, z):
    spec = LP.contact_spec(name)
    xs = np.linspace(half_width, spec["patch"][1], 200)
    assert np.all(np.diff(occlusion(spec, xs, z)) <= 1e-6)
    op = 1 - occlusion(spec, half_width + 0.50, z)
    assert 0.34 < 1 - op * (3 + 4 * np.sqrt(op)) / 7 < 0.55
    assert occlusion(spec, spec["patch"][1] - 0.01, z) < 0.001


def test_car_pallet_bin_and_lamp_profiles():
    # Cars / van: bumper & sill zone stronger without spilling far outside
    for n, hl, hw in [("car_hatch_silver", LP.CARS["hatch"]["L"] / 2, LP.CARS["hatch"]["W"] / 2),
                      ("van_white", LP.VAN["L"] / 2, LP.VAN["W"] / 2)]:
        s = LP.contact_spec(n)
        assert occlusion(s, 0.0, hl) > 0.45, n
        assert occlusion(s, 0.0, hl + 0.15) > 0.25, n
        assert occlusion(s, hw + 0.30, 0.0) < 0.25, n
        assert occlusion(s, hw + 0.60, 0.0) < 0.05, n

    # Pallets: tight contact core, distinct low (4) vs tall stacks, smooth falloff
    sp4, sp12, spl = LP.contact_spec("pallets_empty_4"), LP.contact_spec("pallets_empty_12"), LP.contact_spec("pallet_load")
    assert sp12 == spl and sp12["strength"][1] > sp4["strength"][1]
    assert occlusion(spl, 0.60, 0.0) > 0.50 and occlusion(spl, 0.60 + 0.35, 0.0) < 0.10

    # Bins: 4 colours share one spec, tyre blobs under the 4 castors
    assert LP.contact_spec("bin_1100_blue") == LP.contact_spec("bin_1100_yellow")
    sb = LP.contact_spec("bin_1100_green")
    assert occlusion(sb, 0.50, 0.36) > occlusion(sb, 0.0, 0.0) * 0.7

    # Ground-standing lamps read at the footing and fade within a few decimetres.
    for name, hw in (("lamp_double_10m", 0.25), ("lamp_old_concrete_9m", 0.15)):
        sl = LP.contact_spec(name)
        assert 0.33 < occlusion(sl, hw, 0.0) < 0.55
        assert 0.06 < occlusion(sl, hw + 0.20, 0.0) < 0.10
        assert occlusion(sl, hw + 0.40, 0.0) < 0.01


def test_car_occlusion_profile():
    """Darkest under the body, ~half at the sill line, soft edge ~0.3 m outside, nothing at the patch edge."""
    for b, d in LP.CARS.items():
        s = LP.contact_spec(f"car_{b}_silver")
        hw = d["W"] / 2
        assert occlusion(s, 0.0, 0.0) > 0.9, b
        at_edge = occlusion(s, hw, 0.0)
        assert 0.35 < at_edge < 0.75, (b, at_edge)
        out = occlusion(s, hw + 0.30, 0.0)
        assert out < 0.25, (b, out)
        assert occlusion(s, hw + 0.60, 0.0) < 0.05, b
        assert occlusion(s, s["patch"][1] - 0.01, 0.0) < 0.01
        assert occlusion(s, 0.0, s["patch"][0] + s["patch"][2] - 0.01) < 0.01
        # monotone falloff across the sill (no ring, no step)
        xs = np.linspace(0, s["patch"][1], 200)
        o = occlusion(s, xs, np.zeros_like(xs))
        assert np.all(np.diff(o) <= 1e-6), b


def test_patch_covers_footprint_with_margin():
    for n in NAMES:
        s = LP.contact_spec(n)
        cz, hx, hz, fade = s["patch"]
        assert fade > 0.2
        for key in ("slab0", "slab1", "sun_box"):
            c, a, b = s[key][0], s[key][1], s[key][2]
            assert hx >= a + 0.5 and cz - hz <= c - b - 0.5 and cz + hz >= c + b + 0.5, (n, key)


def test_trailer_darkest_at_axles_open_under_floor():
    s = LP.contact_spec("trailer_curtain_0")
    hw = LP.TRAILER_W / 2
    tyre = occlusion(s, hw - 0.27, LP.TRAILER_AXLES[1])
    floor = occlusion(s, 0.0, 9.0)
    assert tyre > 0.85 and 0.4 < floor < 0.9, (tyre, floor)


def test_cie_overcast_band_fraction():
    """Shader overcast correction: a horizon band up to elevation E of the CIE standard overcast sky (L ~ 1 + 2 sin e)
    carries o (3 + 4 sqrt(o)) / 7 of the horizontal irradiance, o = sin^2 E the uniform-sky cosine-weighted fraction."""
    e = np.linspace(0, np.pi / 2, 20001)
    w = (1 + 2 * np.sin(e)) * np.sin(e) * np.cos(e)
    total = np.trapezoid(w, e)
    for E in (0.05, 0.2, 0.5, 1.0, np.pi / 2):
        m = e <= E
        num = np.trapezoid(w[m], e[m]) / total
        o = np.sin(E) ** 2
        assert abs(num - o * (3 + 4 * np.sqrt(o)) / 7) < 1e-3, (E, num)
