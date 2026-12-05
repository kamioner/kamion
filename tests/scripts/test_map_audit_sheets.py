import hashlib
import json
import os
import runpy
import sys
from pathlib import Path

import pytest
from PIL import Image, ImageDraw, UnidentifiedImageError


SCRIPT = Path(__file__).resolve().parents[2] / "scripts/map-audit-sheets.py"
LAT, LON = 53, 23


def latest_manifest(output):
    return json.loads((output / "latest.json").read_text(encoding="utf-8"))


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

    pages = [audit / path for path in latest_manifest(audit)["sheets"]]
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
        assert main() == 0
        latest = latest_manifest(audit)
        return (
            (audit / latest["thumbnails"][0]).read_bytes(),
            (audit / latest["sheets"][0]).read_bytes(),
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


@pytest.mark.parametrize("layout", ["default-shared", "explicit-shared", "per-weather"])
def test_sheets_publish_complete_run(layout, tmp_path, monkeypatch, capsys):
    clear = tmp_path / "High-clear"
    overcast = tmp_path / "High-overcast"
    for folder, count, color in [(clear, 7, "brown"), (overcast, 6, "blue")]:
        folder.mkdir()
        for i in range(1, count + 1):
            Image.new("RGB", (320, 160), color).save(folder / f"au_f_{i:02}.png")
    Image.new("RGB", (320, 160), "green").save(overcast / "alt_01.png")

    audit = tmp_path / "audit"
    clear_output = audit / "clear" if layout == "per-weather" else audit
    overcast_output = audit / "overcast" if layout == "per-weather" else audit
    legacy = clear_output / "sheets/sheet_archived.jpg"
    legacy.parent.mkdir(parents=True)
    Image.new("RGB", (320, 160), "white").save(legacy)
    legacy_bytes = legacy.read_bytes()
    main = runpy.run_path(str(SCRIPT))["main"]
    monkeypatch.setitem(main.__globals__, "AUD", audit)

    def invoke(folder, output, prefix):
        argv = [str(SCRIPT), "sheets", "--render-dir", str(folder), "--prefix", prefix]
        if layout != "default-shared":
            argv += ["--output-dir", str(output)]
        monkeypatch.setattr(sys, "argv", argv)
        return main()

    def check(folder, output, prefix, pages, frames):
        assert invoke(folder, output, prefix) == 0
        assert f"{pages} sheets and {len(frames)} thumbnails" in capsys.readouterr().out
        latest = latest_manifest(output)
        assert latest["prefix"] == prefix
        assert latest["render_dir"] == str(folder)
        run = output / latest["run"]
        assert json.loads((run / "manifest.json").read_text(encoding="utf-8")) == latest
        sheets = [output / path for path in latest["sheets"]]
        thumbs = [output / path for path in latest["thumbnails"]]
        assert len(sheets) == pages
        assert len(thumbs) == len(frames)
        assert {path.stem for path in thumbs} == frames
        assert set(run.rglob("*.jpg")) == set(sheets + thumbs)
        return {path: hashlib.sha256(path.read_bytes()).hexdigest() for path in sheets + thumbs}

    clear_products = check(clear, clear_output, "au_", 2, {f"au_f_{i:02}" for i in range(1, 8)})
    overcast_products = check(overcast, overcast_output, "au_", 1, {f"au_f_{i:02}" for i in range(1, 7)})
    assert clear_products.keys().isdisjoint(overcast_products)
    alt_products = check(overcast, overcast_output, "alt_", 1, {"alt_01"})
    assert alt_products.keys().isdisjoint(overcast_products)

    latest = overcast_output / "latest.json"
    previous_latest = latest.read_bytes()
    previous_runs = sorted((overcast_output / "runs").iterdir())
    assert invoke(overcast, overcast_output, "absent_") == 1
    assert "no new sheets" in capsys.readouterr().err
    assert latest.read_bytes() == previous_latest
    assert sorted((overcast_output / "runs").iterdir()) == previous_runs
    if layout == "per-weather":
        clear_latest = latest_manifest(clear_output)
        assert {clear_output / p for p in clear_latest["sheets"] + clear_latest["thumbnails"]} == clear_products.keys()
    assert legacy.read_bytes() == legacy_bytes
    for path, digest in (clear_products | overcast_products | alt_products).items():
        assert hashlib.sha256(path.read_bytes()).hexdigest() == digest


def test_sheets_does_not_publish_partial_run(tmp_path):
    renders = tmp_path / "renders"
    renders.mkdir()
    output = tmp_path / "audit"
    Image.new("RGB", (320, 160), "blue").save(renders / "au_01.png")
    sheets = runpy.run_path(str(SCRIPT))["sheets"]
    assert sheets(renders, "au_", output_dir=output) == 0
    latest = latest_manifest(output)
    previous_files = {path: path.read_bytes() for path in output.rglob("*") if path.is_file()}

    (renders / "au_02.png").write_bytes(b"broken PNG")
    with pytest.raises(UnidentifiedImageError):
        sheets(renders, "au_", output_dir=output)
    assert latest_manifest(output) == latest
    assert {path: path.read_bytes() for path in output.rglob("*") if path.is_file()} == previous_files
    assert list((output / "runs").iterdir()) == [output / latest["run"]]


@pytest.mark.parametrize("tag", ["B-523", None], ids=["tagged", "untagged"])
def test_montage_keeps_both_weathers_and_rejects_collisions(tag, tmp_path, monkeypatch, capsys):
    repo = tmp_path / "repo"
    audit = repo / "audit"
    cameras = audit / "cameras"
    cameras.mkdir(parents=True)
    camera = "au_probe"
    (cameras / "audit_cameras.index.csv").write_text(
        f"id,E,N,heading_deg,kind,lat,lon\n{camera},0,0,0,road,{LAT},{LON}\n",
        encoding="utf-8",
    )
    clear = tmp_path / "High-clear"
    overcast = tmp_path / "High-overcast"
    colors = {clear: (184, 197, 112), overcast: (86, 107, 138)}
    for folder, color in colors.items():
        folder.mkdir()
        Image.new("RGB", (480, 210), color).save(folder / f"{camera}.png")

    photo = tmp_path / "photo.png"
    Image.new("RGB", (480, 210), (74, 97, 158)).save(photo)
    manifest = photo.with_name("manifest.jsonl")
    manifest.write_text(json.dumps({
        "id": "fixture", "file": photo.name, "lat": LAT, "lon": LON,
        "compass_angle": 0, "captured_at": "2026-01-01", "author": "Autor testowy",
    }), encoding="utf-8")
    main = runpy.run_path(str(SCRIPT))["main"]
    monkeypatch.setitem(main.__globals__, "REPO", repo)
    monkeypatch.setitem(main.__globals__, "AUD", audit)
    monkeypatch.setitem(main.__globals__, "raw", lambda path: tmp_path / Path(path).name)
    monkeypatch.setitem(main.__globals__, "ortho_crop", lambda *_: Image.new("RGB", (480, 210), "gray"))
    labels = []
    label = main.__globals__["label"]

    def record_label(image, caption, size):
        labels.append(caption)
        return label(image, caption, size)

    monkeypatch.setitem(main.__globals__, "label", record_label)

    def invoke(source, output=None):
        argv = [str(SCRIPT), "montage", camera, "--render-dir", str(source)]
        if tag is not None:
            argv += ["--tag", tag]
        if output is not None:
            argv += ["--output-dir", str(output)]
        monkeypatch.setattr(sys, "argv", argv)
        return main(), capsys.readouterr()

    filename = f"{tag}_{camera}.jpg" if tag else f"{camera}.jpg"
    clear_out = tmp_path / "output" / "clear"
    overcast_out = tmp_path / "output" / "overcast"
    first, second = clear_out / filename, overcast_out / filename
    status, messages = invoke(clear, clear_out)
    assert status == 0
    assert str(first) in messages.out
    assert "mapillary=fixture" in messages.out
    first_digest = hashlib.sha256(first.read_bytes()).hexdigest()

    assert invoke(overcast, overcast_out)[0] == 0
    assert set(clear_out.parent.rglob("*.jpg")) == {first, second}
    for source, target in [(clear, first), (overcast, second)]:
        with Image.open(target) as montage:
            assert montage.size == (1448, 210)
            assert montage.getpixel((300, 150)) == pytest.approx(colors[source], abs=2)
            assert montage.getpixel((724, 150)) == (128, 128, 128)
            assert montage.getpixel((1208, 150)) == pytest.approx((74, 97, 158), abs=2)
    assert hashlib.sha256(first.read_bytes()).hexdigest() == first_digest
    assert labels.count("Mapillary fixture 2026-01-01 d=0m dh=0 CC BY-SA Autor testowy") == 2
    assert labels.count("GUGiK orto 2024 (kierunek jazdy w gore)") == 2

    status, messages = invoke(overcast, clear_out)
    assert status == 1
    assert str(first) in messages.err
    assert hashlib.sha256(first.read_bytes()).hexdigest() == first_digest

    assert invoke(clear)[0] == 0
    default = audit / "montage" / filename
    assert default.read_bytes() == first.read_bytes()
    status, messages = invoke(overcast)
    assert status == 1
    assert str(default) in messages.err
    assert hashlib.sha256(default.read_bytes()).hexdigest() == first_digest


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
