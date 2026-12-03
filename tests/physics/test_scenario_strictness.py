"""Regression guard: the Stage 2 scenario generator must not loosen checks (ADR 0032 context, ADR 0019 geometry).

Run: python tests/physics/test_scenario_strictness.py   (or pytest)

1. Regenerating into a temp dir must reproduce every committed scenario JSON (semantic equality). A generator that
   drifts from the committed files, in either direction, fails.
2. Hard ceilings on the kerb checks are pinned here independently of the generator and the JSON, so raising a
   tolerance in BOTH places still fails. Raise them only together with a documented physics change.
3. Kerb block geometry covers every left tyre patch (from dims.json) and none of the right ones.
"""
import json
import pathlib
import subprocess
import sys
import tempfile

ROOT = pathlib.Path(__file__).resolve().parents[2]
GEN = ROOT / "tests/physics/generate_stage2_scenarios.py"
SCEN = ROOT / "tests/physics/scenarios"
XFAIL = ROOT / "tests/physics/scenarios_expected_fail"
DIMS = json.loads((ROOT / "art-source/truck/dims.json").read_text(encoding="utf-8"))["values"]

# (scenario, metric, arg, variant) -> maximum allowed "max" (None variant = any)
CEILINGS = {
    ("curb_strike_5cm_50kmh_comb", "max_fz_ratio", 0, None): 2.2,
    ("curb_strike_5cm_50kmh_comb", "wheel_off_ground_time_s", 0, "empty"): 0.08,
    ("curb_strike_5cm_50kmh_comb", "wheel_off_ground_time_s", 0, "laden40"): 0.03,
    ("curb_strike_5cm_50kmh_comb", "max_wheel_airtime_s", 1, "empty"): 0.03,
    ("curb_strike_5cm_50kmh_comb", "max_wheel_airtime_s", 1, "laden40"): 0.03,
    ("curb_strike_14cm_50kmh_comb", "max_fz_ratio", 0, None): 4.2,
    ("curb_strike_14cm_50kmh_comb", "wheel_off_ground_time_s", 0, "empty"): 0.75,
    ("curb_strike_14cm_50kmh_comb", "wheel_off_ground_time_s", 0, "laden40"): 0.28,
    ("curb_strike_14cm_50kmh_comb", "max_wheel_airtime_s", 1, "empty"): 0.15,
    ("curb_strike_14cm_50kmh_comb", "max_wheel_airtime_s", 1, "laden40"): 0.12,
    ("curb_strike_14cm_50kmh_comb", "max_wheel_airtime_s", 0, "empty"): 0.25,
    ("curb_strike_14cm_50kmh_comb", "max_wheel_airtime_s", 0, "laden40"): 0.12,
    ("kerb_step_27cm_42kmh_comb", "max_fz_ratio", 0, None): 7.5,
    ("kerb_step_27cm_42kmh_comb", "max_wheel_airtime_s", 1, None): 0.5,
    # ADR 0165 / D58: the 27 cm step runs with the compliant chassis colliders; bumper crush bounded at 5 cm.
    ("kerb_step_27cm_42kmh_comb", "max_body_penetration_m", 0, None): 0.05,
}
for _s in ("curb_strike_5cm_50kmh_comb", "curb_strike_14cm_50kmh_comb", "kerb_step_27cm_42kmh_comb"):
    CEILINGS[(_s, "max_dv_step_ms", 0, None)] = 0.35
    CEILINGS[(_s, "max_pos_jump_m", 0, None)] = 1e-6
    CEILINGS[(_s, "max_fifth_wheel_error_mm", 0, None)] = 5


def _load(p):
    return json.loads(pathlib.Path(p).read_text(encoding="utf-8"))


def test_generator_reproduces_committed_scenarios():
    with tempfile.TemporaryDirectory() as tmp, tempfile.TemporaryDirectory() as tmp_xfail:
        r = subprocess.run([sys.executable, str(GEN), tmp, tmp_xfail], capture_output=True, text=True)
        assert r.returncode == 0, f"generator failed: {r.stdout}{r.stderr}"
        diffs = []
        for out, committed_dir in ((tmp, SCEN), (tmp_xfail, XFAIL)):
            for f in sorted(pathlib.Path(out).glob("*.json")):
                committed = committed_dir / f.name
                assert committed.exists(), f"generator emits {f.name} but it is not committed in {committed_dir.name}"
                if _load(f) != _load(committed):
                    diffs.append(f"{committed_dir.name}/{f.name}")
        assert not diffs, f"regeneration differs from committed scenarios (loosened or hand-edited): {diffs}"
        # D79 / ADR 0280: the turning ring is a regular (must-pass) scenario now, not a known failure
        assert (pathlib.Path(tmp) / "ring_96_53_comb.json").exists(), "generator no longer emits ring_96_53_comb"
        assert not (pathlib.Path(tmp_xfail) / "ring_96_53_comb.json").exists(), "ring_96_53_comb went back to known failures"


def test_ring_limits_pinned():
    """ADR 0280: the 96/53/EC Annex I 1.5 radii are pinned here, independently of the generator."""
    for path in (SCEN / "ring_96_53_comb.json",):
        sc = _load(path)
        assert "expectedFailMetrics" not in sc and "expectedFailReason" not in sc, path.name
        assert not sc.get("overrides"), f"{path.name}: the ring must run on the game geometry (no overrides)"
        checks = {c["metric"]: c for c in sc["checks"]}
        assert checks["swept_outer_radius_m"]["max"] <= 12.50 + 1e-12, path.name
        assert checks["swept_inner_radius_m"]["min"] >= 5.30 - 1e-12, path.name
        assert checks["swept_ring_width_m"]["max"] <= 7.18 + 1e-12, path.name     # 7.20 minus the 2 cm margin (D79 correction 7.63 m)
        env = _load(path)["envelope"]
        assert abs(env["trailerHalfWidth"] * 2 - DIMS["max_width_m"]["value"]) < 1e-9
        assert abs(env["tractorFrontZ"] - DIMS["wheelbase_m"]["value"] - DIMS["front_overhang_m"]["value"]) < 1e-9


def test_engine_connected_brake_gate_matches_limiter():
    tractor = ROOT / "game/Assets/_Project/Vehicle/Physics/Definitions/Data/tractor_4x2_generic.vehicle.json"
    vmax = _load(tractor)["driveline"]["speedLimiterKmh"]
    speed = min(0.8 * vmax, 90)
    sc = _load(SCEN / "brake_72_0_engine_connected.json")
    checks = {c["metric"]: c for c in sc["checks"]}

    assert sc["initial"]["speedKmh"] == speed
    assert sc["variants"] == ["laden40"]
    assert all(key["selector"] == "D" for key in sc["driver"]["keys"])
    assert speed - 0.5 <= checks["brake_start_speed_kmh"]["min"] <= speed
    assert speed <= checks["brake_start_speed_kmh"]["max"] <= speed + 0.5
    assert checks["brake_start_clutch_cmd"]["min"] >= 0.99
    assert checks["stop_distance_m"]["max"] <= 0.15 * speed + speed**2 / 103.5
    assert checks["mfdd_ms2"]["min"] >= 4.0


def test_kerb_ceilings_not_loosened():
    for (sid, metric, arg, variant), ceil in CEILINGS.items():
        checks = [c for c in _load(SCEN / f"{sid}.json")["checks"]
                  if c["metric"] == metric and c.get("arg", 0) == arg and c.get("variant") == variant and "max" in c]
        assert checks, f"{sid}: missing check {metric} arg={arg} variant={variant}"
        for c in checks:
            assert c["max"] <= ceil + 1e-12, f"{sid} {metric}@{variant}: max {c['max']} > pinned {ceil} (tolerance loosened)"


def test_kerb_block_covers_left_wheels_only():
    v = lambda k: DIMS[k]["value"]
    hs, ts = v("tyre_section_width_m") / 2, v("trailer_tyre_section_width_m") / 2
    patches = [(v("front_track_m") / 2 - hs, v("front_track_m") / 2 + hs),
               (v("rear_track_m") / 2 - v("dual_spacing_m") / 2 - hs, v("rear_track_m") / 2 + v("dual_spacing_m") / 2 + hs),
               (v("trailer_track_m") / 2 - ts, v("trailer_track_m") / 2 + ts)]
    assert abs(v("artic_length_m") - 16.47) < 1e-6 and v("artic_length_m") <= v("max_artic_length_m")
    for sid in ("curb_strike_5cm_50kmh_comb", "curb_strike_14cm_50kmh_comb", "kerb_step_27cm_42kmh_comb"):
        b = _load(SCEN / f"{sid}.json")["ground"]["boxes"][0]
        for inner, outer in patches:
            assert b["minX"] <= -outer and b["maxX"] >= -inner, f"{sid}: block does not cover left patch {inner:.3f}..{outer:.3f} m"
        assert b["maxX"] <= 0, f"{sid}: block touches right wheels"


if __name__ == "__main__":
    for n, f in list(globals().items()):
        if n.startswith("test_"):
            f()
            print("ok", n)
