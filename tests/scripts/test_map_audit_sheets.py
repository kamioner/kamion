import json
import runpy
from pathlib import Path

import pytest


SCRIPT = Path(__file__).resolve().parents[2] / "scripts/map-audit-sheets.py"
LAT, LON = 53, 23


@pytest.fixture
def match(tmp_path, monkeypatch):
    find = runpy.run_path(str(SCRIPT))["mapillary_near"]
    manifest = tmp_path / "manifest.jsonl"
    monkeypatch.setitem(find.__globals__, "raw", lambda _: manifest)

    def search(records, heading, **options):
        manifest.write_text(
            "\n".join(json.dumps({"lat": LAT, "lon": LON, **record}) for record in records),
            encoding="utf-8",
        )
        return find(LAT, LON, heading, **options)

    return search


@pytest.mark.parametrize("unknown", [{}, {"compass_angle": None}], ids=["missing", "null"])
def test_explicit_north_beats_closer_unknown_heading(match, unknown):
    records = [
        {"id": "unknown", **unknown},
        {"id": "north", "lat": LAT + 0.00001, "compass_angle": 0},
    ]
    _, photo, distance, deviation = match(records, heading=0)

    assert photo["id"] == "north"
    assert distance == pytest.approx(1.1132)
    assert deviation == 0


def test_unknown_heading_is_not_used_when_no_direction_matches(match):
    records = [
        {"id": "missing"},
        {"id": "null", "compass_angle": None},
        {"id": "south", "compass_angle": 180},
    ]

    assert match(records, heading=0) is None


@pytest.mark.parametrize(("heading", "angle"), [(359, 1), (1, 359)])
def test_matching_across_north_uses_shortest_angle(match, heading, angle):
    records = [{"id": "near-north", "compass_angle": angle}]
    _, photo, distance, deviation = match(records, heading, tol=2)

    assert photo["id"] == "near-north"
    assert distance == 0
    assert deviation == 2
    assert match(records, heading, tol=1) is None
