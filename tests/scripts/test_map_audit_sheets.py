import json
import os
import runpy
import sys
from pathlib import Path

import pytest
from PIL import Image


SCRIPT = Path(__file__).resolve().parents[2] / "scripts/map-audit-sheets.py"
LAT, LON = 53, 23


def test_sheets_refresh_same_camera_from_current_render(tmp_path, monkeypatch):
    clear = tmp_path / "clear"
    overcast = tmp_path / "overcast"
    clear.mkdir()
    overcast.mkdir()
    name = "au_f_probe"
    clear_frame = clear / f"{name}.png"
    overcast_frame = overcast / f"{name}.png"
    Image.new("RGB", (320, 160), (79, 91, 107)).save(clear_frame)
    Image.new("RGB", (320, 160), (169, 147, 101)).save(overcast_frame)

    main = runpy.run_path(str(SCRIPT))["main"]

    def render(folder, audit):
        monkeypatch.setitem(main.__globals__, "AUD", audit)
        monkeypatch.setattr(sys, "argv", [str(SCRIPT), "sheets", "--render-dir", str(folder)])
        main()
        return (
            (audit / "renders_960" / f"{name}.jpg").read_bytes(),
            (audit / "sheets" / f"sheet_{name}__{name}.jpg").read_bytes(),
        )

    shared = tmp_path / "shared"
    clear_products = render(clear, tmp_path / "fresh-clear")
    overcast_products = render(overcast, tmp_path / "fresh-overcast")
    assert all(a != b for a, b in zip(clear_products, overcast_products))

    assert render(clear, shared) == clear_products
    assert render(overcast, shared) == overcast_products

    # Replace the PNG in place while preserving its timestamp.
    original = overcast_frame.stat()
    overcast_frame.write_bytes(clear_frame.read_bytes())
    os.utime(overcast_frame, ns=(original.st_atime_ns, original.st_mtime_ns))
    assert render(overcast, shared) == clear_products
    assert render(overcast, shared) == clear_products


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
