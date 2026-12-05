import hashlib
import json
import os
import runpy
import sys
from pathlib import Path

import pytest
from PIL import Image, ImageDraw


SCRIPT = Path(__file__).resolve().parents[2] / "scripts/map-audit-sheets.py"
LAT, LON = 53, 23


@pytest.mark.parametrize(
    "sizes",
    [
        [(400, 160), (400, 360), (400, 160), (400, 240)],
        [(400, 360), (400, 160), (400, 240), (400, 160)],
        [(400, 160)] * 6 + [(160, 400)],
    ],
    ids=["mixed", "reversed", "partial-last-page"],
)
def test_contact_sheet_keeps_every_frame_in_its_cell(sizes, tmp_path, monkeypatch):
    renders = tmp_path / "renders"
    renders.mkdir()
    for index, (width, height) in enumerate(sizes):
        with Image.new("RGB", (width, height), "#4e6946") as frame:
            draw = ImageDraw.Draw(frame)
            draw.rectangle((0, 0, width - 1, 15), fill="#21d9ef")
            draw.rectangle((50, height - 40, width - 51, height - 11), fill="#ef21d9")
            frame.save(renders / f"au_f_{index:02}.png")

    audit = tmp_path / "audit"
    main = runpy.run_path(str(SCRIPT))["main"]
    monkeypatch.setitem(main.__globals__, "AUD", audit)
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), "sheets", "--render-dir", str(renders)])
    assert main() == 0

    pages = sorted((audit / "sheets").glob("*.jpg"))
    assert len(pages) == (len(sizes) + 5) // 6
    for start, page in zip(range(0, len(sizes), 6), pages, strict=True):
        chunk = sizes[start:start + 6]
        with Image.open(page) as sheet:
            y = 0
            for row_start in range(0, len(chunk), 2):
                row = chunk[row_start:row_start + 2]
                heights = []
                for column, (width, height) in enumerate(row):
                    scale = 800 / max(width, height)
                    frame_width = round(width * scale)
                    frame_height = round(height * scale)
                    x = column * 804 + (800 - frame_width) // 2
                    caption = sheet.crop((column * 804, y, column * 804 + 100, y + 28))
                    ink = (caption.getpixel((u, v)) for v in range(caption.height) for u in range(caption.width))
                    assert any(r > 160 and g > 160 and b < 120 for r, g, b in ink)
                    r, g, b = sheet.getpixel((x + 25, y + 28 + 8))
                    assert r < 100 and g > 160 and b > 160
                    r, g, b = sheet.getpixel((x + frame_width // 2, y + 28 + frame_height - round(25 * scale)))
                    assert r > 160 and g < 100 and b > 160
                    r, g, b = sheet.getpixel((x + frame_width // 2, y + 28 + frame_height - 5))
                    assert g > r and g > b
                    heights.append(frame_height)
                if len(row) == 1:
                    assert sheet.getpixel((1200, y + 40)) == (40, 40, 40)
                y += 28 + max(heights) + 4
            assert sheet.size == (1604, y - 4)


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


@pytest.mark.parametrize("input_kind", ["missing", "empty", "unmatched", "mask-only"])
def test_sheets_reports_no_matching_frames_without_touching_outputs(
    input_kind, tmp_path, monkeypatch, capsys
):
    render_dir = tmp_path / "input frames"
    prefix = "au_f_"
    if input_kind != "missing":
        render_dir.mkdir()
    if input_kind in ("unmatched", "mask-only"):
        name = "other.png" if input_kind == "unmatched" else f"{prefix}probe_mask.png"
        Image.new("RGB", (320, 160)).save(render_dir / name)

    main = runpy.run_path(str(SCRIPT))["main"]
    monkeypatch.setattr(
        sys, "argv", [str(SCRIPT), "sheets", "--render-dir", str(render_dir), "--prefix", prefix]
    )

    def run_and_check_error(audit):
        monkeypatch.setitem(main.__globals__, "AUD", audit)
        assert main() == 1
        captured = capsys.readouterr()
        assert captured.out == ""
        assert "no new sheets" in captured.err
        assert str(render_dir) in captured.err
        assert prefix in captured.err

    fresh = tmp_path / "fresh"
    run_and_check_error(fresh)
    assert not fresh.exists()

    used = tmp_path / "used"
    for product in (used / "sheets/sheet_probe__probe.jpg", used / "renders_960/probe.jpg"):
        product.parent.mkdir(parents=True)
        Image.new("RGB", (320, 160)).save(product)

    def hashes():
        return {p: hashlib.sha256(p.read_bytes()).hexdigest() for p in used.rglob("*.jpg")}

    before = hashes()
    run_and_check_error(used)
    assert hashes() == before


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
