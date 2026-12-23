"""Regression for the four S25 ramps. Maneuver limits are WORKING_VALUE."""
import json
import math
from pathlib import Path

import pytest
import yaml
from shapely.geometry import LineString, Point, Polygon

ROOT = Path(__file__).resolve().parents[2]
TRIPS = ROOT / "game/Assets/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json"
JOBS = {job["id"]: job for job in json.loads(TRIPS.read_bytes())["trips"]}


def overrides(tile):
    source = ROOT / "Data/Regions" / tile / "overrides.yaml"
    return {entry["id"]: entry for entry in yaml.safe_load(source.read_bytes())["overrides"]}


@pytest.mark.parametrize("job_id,area_id,yaw", [
    ("etap2-tam", "dw678-06-etap2-tam-plac", 2.6735),
    ("etap2-powrot", "dw669-wiadukt-magazyn-plac", -2.3916),
    ("dw669-palety", "dw669-palety-plac", -2.47),
    ("jezewo-materialy", "tykocin-jezewo-materialy-plac", 1.7426),
])
def test_trailer_fits_clear_apron_at_all_three_offsets(job_id, area_id, yaw):
    trip = JOBS[job_id]
    assert (trip["dockWidthM"], trip["dockLengthM"], trip["dockYawRad"]) == (4, 17, yaw)
    area = overrides(trip["goalTile"])[area_id]
    assert area["keep_clear"] and area["join_road"] and not area["parking"]
    apron = Polygon(area["polygon_epsg2180"])
    assert apron.is_valid
    for along in (-6.8, 6.8):
        for lateral in (-1.525, 1.525):
            x = trip["dockX"] + along * math.sin(yaw) + lateral * math.cos(yaw)
            y = trip["dockY"] + along * math.cos(yaw) - lateral * math.sin(yaw)
            assert apron.covers(Point(x, y)), (x, y)


def test_opening_follows_existing_fence():
    gate = overrides("dw669-wiadukt")["dw669-wiadukt-magazyn-brama"]
    opening = LineString(gate["opening_epsg2180"])
    assert 10.2 < opening.length < 10.4
    for jamb in [(776192.71, 589632.51), (776195.40, 589626.25)]:
        assert opening.distance(Point(jamb)) < 0.01


@pytest.mark.parametrize("tile,key", [
    ("dw669-wiadukt", "dw669-palety-zjazd"),
    ("dw678-06", "dw678-06-etap2-tam-zjazd"),
])
def test_kerb_drop_has_no_gaps(tile, key):
    entry = overrides(tile)[key]
    assert entry["kind"] == "yard_kerb_drop"
    centers = entry["landings_epsg2180"]
    # Two landing radii from roads.pipeline.
    assert max(math.dist(a, b) for a, b in zip(centers, centers[1:])) < 2 * 2.8


def test_return_dock_unchanged():
    trip = JOBS["jezewo-powrot"]
    assert (trip["dockX"], trip["dockY"], trip["dockYawRad"]) == (778632.24, 595726.5, 2.0649)
