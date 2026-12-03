"""Offline reference for the B-183 contract. This does not execute Unity code."""

import json
from pathlib import Path

import pytest


FIXTURE = json.loads((Path(__file__).parent / "fixtures" / "b183.json").read_text(encoding="utf-8"))
CASES = {case["id"]: case for case in FIXTURE["cases"]}


def project_contract(case):
    road = case["road_wetness"]
    glass = case["glass_wetness"]
    dry = FIXTURE["dry_asphalt_friction_scale"]
    wet = FIXTURE["wet_asphalt_friction_scale"]
    return {
        "road_shader": road,
        "glass_water": glass,
        "wiper_clip": "wet" if glass >= FIXTURE["wet_wiper_threshold"] else "dry",
        "friction_scale": wet if case["surface"] == "authored_wet_asphalt" else dry + (wet - dry) * road,
    }


@pytest.mark.parametrize("case", FIXTURE["cases"], ids=list(CASES))
def test_weather_state(case):
    assert case["surface"] in {"regional_asphalt", "authored_wet_asphalt"}
    for channel in ("precipitation", "road_wetness", "glass_wetness"):
        assert 0 <= case[channel] <= 1
    assert project_contract(case) == case["expected"]


@pytest.mark.parametrize(
    ("dry_glass", "wet_glass"),
    [("dry", "rain_onset"), ("wet_road_after_rain", "rain_on_wet_road")],
)
def test_same_road_different_glass(dry_glass, wet_glass):
    dry = project_contract(CASES[dry_glass])
    wet = project_contract(CASES[wet_glass])
    assert dry["road_shader"] == wet["road_shader"]
    assert dry["friction_scale"] == wet["friction_scale"]
    assert dry["glass_water"] < wet["glass_water"]
    assert dry["wiper_clip"] == "dry"
    assert wet["wiper_clip"] == "wet"


def test_precipitation_alone_does_not_change_consumers():
    wet = CASES["rain_on_wet_road"]
    assert project_contract(dict(wet, precipitation=0)) == project_contract(wet)


@pytest.mark.parametrize(("glass", "clip"), [(0.249, "dry"), (0.25, "wet")])
def test_wiper_clip_boundary(glass, clip):
    assert project_contract(dict(CASES["dry"], glass_wetness=glass))["wiper_clip"] == clip
