import hashlib
import json
import os
import runpy
import sys
from pathlib import Path

import numpy as np
import pytest
import rasterio
from PIL import Image, ImageDraw
from rasterio.transform import Affine, from_origin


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


@pytest.mark.parametrize(("damage", "reason"), [
    ("header", "expected a PNG image"),
    ("missing-iend", "missing PNG IEND chunk"),
    ("iend-crc", "PNG IEND chunk CRC mismatch"),
])
def test_sheets_does_not_publish_partial_run(damage, reason, tmp_path, monkeypatch, capsys):
    renders = tmp_path / "renders"
    renders.mkdir()
    output = tmp_path / "audit"
    Image.new("RGB", (320, 160), "blue").save(renders / "au_01.png")
    broken = renders / "au_02.png"
    Image.new("RGB", (320, 160), "orange").save(broken)
    main = runpy.run_path(str(SCRIPT))["main"]

    def invoke(destination):
        monkeypatch.setattr(sys, "argv", [
            str(SCRIPT), "sheets", "--render-dir", str(renders), "--output-dir", str(destination),
            "--expect-camera", "au_01", "--expect-camera", "au_02",
        ])
        return main(), capsys.readouterr()

    status, messages = invoke(output)
    assert status == 0 and messages.err == ""
    latest = latest_manifest(output)
    previous_files = {path: path.read_bytes() for path in output.rglob("*") if path.is_file()}

    if damage == "header":
        Image.new("RGB", (320, 160), "orange").save(broken, format="JPEG")
    else:
        damage_iend(broken, damage)
    empty = tmp_path / "empty"
    for destination in (output, empty):
        status, messages = invoke(destination)
        assert status == 1 and messages.out == ""
        assert 'camera "au_02"' in messages.err and str(broken) in messages.err
        assert reason in messages.err and "Traceback" not in messages.err

    assert list(empty.rglob("*")) == []
    assert latest_manifest(output) == latest
    assert {path: path.read_bytes() for path in output.rglob("*") if path.is_file()} == previous_files
    assert list((output / "runs").iterdir()) == [output / latest["run"]]


def damage_iend(path, damage):
    data = path.read_bytes()
    assert data[-8:-4] == b"IEND"
    path.write_bytes(data[:-12] if damage == "missing-iend" else data[:-1] + bytes([data[-1] ^ 1]))


@pytest.mark.parametrize(
    "removed, extra",
    [
        (("au_f_02",), None),
        (("au_f_01", "au_f_02"), None),
        (("au_f_02",), "au_f_other"),
        ((), "au_f_other"),
    ],
    ids=["missing-one", "missing-all", "foreign-replacement", "foreign-extra"],
)
def test_sheets_requires_exact_expected_camera_set(removed, extra, tmp_path, monkeypatch, capsys):
    renders = tmp_path / "input frames"
    renders.mkdir()
    output = tmp_path / "audit"
    cameras = ["au_f_01", "au_f_02"]
    for camera, color in zip(cameras, ["blue", "orange"]):
        Image.new("RGB", (320, 160), color).save(renders / f"{camera}.png")
    # Neither a helper mask nor a file outside the prefix is eligible.
    (renders / "au_f_02_mask.png").touch()
    (renders / "au_other.png").touch()
    (renders / "au_f_directory.png").mkdir()

    argv = [
        str(SCRIPT), "sheets", "--render-dir", str(renders), "--prefix", "au_f_",
        "--expect-camera", "au_f_02", "--expect-camera", "au_f_01",
        "--output-dir", str(output),
    ]
    main = runpy.run_path(str(SCRIPT))["main"]
    monkeypatch.setattr(sys, "argv", argv)
    assert main() == 0
    manifest = latest_manifest(output)
    assert len(manifest["sheets"]) == 1
    assert [Path(path).stem for path in manifest["thumbnails"]] == cameras
    assert capsys.readouterr().err == ""

    def snapshot():
        return {
            path.relative_to(output): hashlib.sha256(path.read_bytes()).hexdigest() if path.is_file() else None
            for path in output.rglob("*")
        }

    before = snapshot()
    for camera in removed:
        (renders / f"{camera}.png").unlink()
    if extra:
        (renders / f"{extra}.png").touch()
    assert main() == 1
    captured = capsys.readouterr()
    assert captured.out == ""
    assert str(renders) in captured.err
    assert f"missing: {list(removed)}" in captured.err
    assert f"unexpected: {[extra] if extra else []}" in captured.err
    assert snapshot() == before


@pytest.mark.parametrize(
    "variant", ["bytes", "opaque-rgba", "rgb16", "mixed-depth", "gray16", "gray-mixed-depth", "transparent"],
)
def test_sheets_requires_distinct_native_frames(variant, tmp_path, monkeypatch, capsys):
    renders = tmp_path / "input frames"
    renders.mkdir()
    first = renders / "au_first.png"
    second = renders / "au_next.png"
    output = tmp_path / "audit"
    main = runpy.run_path(str(SCRIPT))["main"]
    argv = [
        str(SCRIPT), "sheets", "--render-dir", str(renders),
        "--expect-camera", first.stem, "--expect-camera", second.stem,
        "--output-dir", str(output),
    ]
    monkeypatch.setattr(sys, "argv", argv)

    if variant in ("rgb16", "mixed-depth"):
        sample = 0x4040 if variant == "mixed-depth" else 0x4000
        rgb = np.full((3, 8, 8), sample, dtype=np.uint16)
        for path in (first, second):
            with rasterio.open(path, "w", driver="PNG", dtype="uint16", count=3,
                               width=8, height=8, transform=from_origin(1, 1, 1, 1)) as png:
                png.write(rgb)
            rgb[0, 0, 0] += 1
        if variant == "mixed-depth":
            Image.new("RGB", (8, 8), (64, 64, 64)).save(first)
        with Image.open(first) as a, Image.open(second) as b:
            assert a.tobytes() == b.tobytes()
    elif variant in ("gray16", "gray-mixed-depth"):
        samples = np.full((8, 8), 0x4040, dtype=np.uint16)
        if variant == "gray16":
            Image.fromarray(samples).save(first)
        else:
            Image.new("L", (8, 8), 64).save(first)
        samples[0, 0] += 1
        Image.fromarray(samples).save(second)
    else:
        image = Image.new("RGB", (1024, 512), (20, 40, 60))
        image.save(first)
        image.putpixel((0, 0), (21, 40, 60))
        image.save(second)
    assert main() == 0
    latest = latest_manifest(output)
    assert len(latest["sheets"]) == 1
    assert len(latest["thumbnails"]) == 2
    published = [output / part for part in ["latest.json", *latest["sheets"], *latest["thumbnails"]]]
    previous = {path: hashlib.sha256(path.read_bytes()).digest() for path in published}
    capsys.readouterr()

    if variant == "mixed-depth":
        with rasterio.open(second, "w", driver="PNG", dtype="uint16", count=3,
                           width=8, height=8, transform=from_origin(1, 1, 1, 1)) as png:
            png.write(np.full((3, 8, 8), 0x4040, dtype=np.uint16))
    elif variant == "gray-mixed-depth":
        Image.fromarray(np.full((8, 8), 0x4040, dtype=np.uint16)).save(second)
    elif variant in ("bytes", "rgb16", "gray16"):
        second.write_bytes(first.read_bytes())
    else:
        with Image.open(first) as source:
            rgba = source.convert("RGBA")
            if variant == "transparent":
                rgba.putpixel((0, 0), (20, 40, 60, 254))
            rgba.save(second)

    assert main() == 1
    diagnostic = capsys.readouterr().err
    assert f'camera "{second.stem}"' in diagnostic
    assert str(second) in diagnostic
    if variant == "transparent":
        assert "contains transparent pixels" in diagnostic
    else:
        assert f'camera "{first.stem}"' in diagnostic
        assert str(first) in diagnostic
        assert "identical native RGB and dimensions" in diagnostic
    assert list((output / "runs").iterdir()) == [output / latest["run"]]
    assert {path: hashlib.sha256(path.read_bytes()).digest() for path in published} == previous

    empty = tmp_path / "empty audit"
    empty.mkdir()
    argv[-1] = str(empty)
    assert main() == 1
    assert not list(empty.iterdir())


@pytest.mark.parametrize("copy_format", ["bytes", "opaque-rgba"])
def test_montage_skips_all_cameras_with_duplicate_native_frames(copy_format, tmp_path, monkeypatch, capsys):
    cameras = tmp_path / "cameras"
    cameras.mkdir()
    (cameras / "audit_cameras.index.csv").write_text(
        "id,E,N,heading_deg,kind\n"
        "au_first,0,0,0,rondo_above\n"
        "au_next,20,20,0,rondo_above\n"
        "au_independent,40,40,0,rondo_above\n"
        "au_bad,60,60,0,rondo_above\n",
        encoding="utf-8",
    )
    first, second, independent, bad = (
        tmp_path / f"au_{name}.png" for name in ("first", "next", "independent", "bad")
    )
    image = Image.new("RGB", (80, 80), (64, 64, 64))
    image.save(first)
    image.resize((81, 80)).save(independent)
    samples = np.full((3, 80, 80), 0x4040, dtype=np.uint16)
    samples[0, 0, 0] += 1
    with rasterio.open(second, "w", driver="PNG", dtype="uint16", count=3,
                       width=80, height=80, transform=from_origin(1, 1, 1, 1)) as png:
        png.write(samples)
    with Image.open(second) as decoded:
        assert decoded.tobytes() == image.tobytes()
    bad.write_bytes(first.read_bytes())
    damage_iend(bad, "missing-iend")

    main = runpy.run_path(str(SCRIPT))["main"]
    monkeypatch.setitem(main.__globals__, "AUD", tmp_path)
    monkeypatch.setitem(main.__globals__, "ortho_top", lambda *_: (Image.new("RGB", (80, 80)), 1.0))

    def invoke(case, *frames):
        output = tmp_path / case
        monkeypatch.setattr(sys, "argv", [
            str(SCRIPT), "montage", *(frame.stem for frame in frames),
            "--render-dir", str(tmp_path), "--output-dir", str(output),
        ])
        status = main()
        hashes = {path.stem: hashlib.sha256(path.read_bytes()).digest() for path in output.glob("*.jpg")}
        return status, capsys.readouterr().err, hashes

    status, diagnostic, control = invoke("control", first, second, independent)
    assert status == 0 and not diagnostic
    assert control.keys() == {first.stem, second.stem, independent.stem}
    status, diagnostic, partial = invoke("invalid", bad, first, second)
    assert status == 1 and "missing PNG IEND chunk" in diagnostic
    assert partial == {frame.stem: control[frame.stem] for frame in (first, second)}

    if copy_format == "bytes":
        second.write_bytes(first.read_bytes())
    else:
        image.convert("RGBA").save(second, compress_level=1)
        assert first.read_bytes() != second.read_bytes()

    frames = (first, second, independent)
    expected = {independent.stem: control[independent.stem]}
    status, diagnostic, partial = invoke("collision", *frames)
    assert status == 1 and partial == expected
    assert "identical native RGB and dimensions" in diagnostic
    for frame in (first, second):
        assert f'camera "{frame.stem}": "{frame}"' in diagnostic
    assert invoke("reversed", *reversed(frames)) == (1, diagnostic, expected)
    status, errors, partial = invoke("collision-and-invalid", *frames, bad)
    assert status == 1 and partial == expected
    assert diagnostic in errors and str(bad) in errors and "missing PNG IEND chunk" in errors
    assert invoke("single", first) == (0, "", {first.stem: control[first.stem]})

    status, errors, existing = invoke("control", *frames)
    assert status == 1 and diagnostic in errors and "output already exists" in errors
    assert existing == control


@pytest.mark.parametrize("command", ["montage", "ortho"])
def test_expect_camera_applies_only_to_sheets(command, monkeypatch, capsys):
    main = runpy.run_path(str(SCRIPT))["main"]
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), command, "--expect-camera", "au_f_01"])
    with pytest.raises(SystemExit) as error:
        main()
    assert error.value.code == 2
    assert "--expect-camera applies only to sheets" in capsys.readouterr().err


@pytest.mark.parametrize(
    ("camera", "with_expected"),
    [("au_missing", False), ("au_first", False), ("au_missing", True)],
    ids=["unknown", "known", "with-expect-camera"],
)
def test_sheets_rejects_positional_camera_ids(camera, with_expected, tmp_path, monkeypatch, capsys):
    renders = tmp_path / "renders"
    renders.mkdir()
    output = tmp_path / "audit"
    Image.new("RGB", (32, 16), "blue").save(renders / "au_first.png")
    Image.new("RGB", (32, 16), "orange").save(renders / "au_second.png")
    options = ["--render-dir", str(renders), "--output-dir", str(output)]
    expected = ["--expect-camera", "au_first", "--expect-camera", "au_second"]
    main = runpy.run_path(str(SCRIPT))["main"]
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), "sheets", *options, *expected])
    assert main() == 0
    latest = latest_manifest(output)
    paths = [output / part for part in ["latest.json", *latest["sheets"], *latest["thumbnails"]]]
    previous = {path: hashlib.sha256(path.read_bytes()).digest() for path in paths}
    capsys.readouterr()

    flags = expected if with_expected else []
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), "sheets", camera, *options, *flags])
    with pytest.raises(SystemExit) as error:
        main()
    assert error.value.code == 2
    captured = capsys.readouterr()
    assert captured.out == ""
    assert "use --expect-camera" in captured.err
    assert list((output / "runs").iterdir()) == [output / latest["run"]]
    assert {path: hashlib.sha256(path.read_bytes()).digest() for path in paths} == previous


@pytest.mark.parametrize("variant", ["alpha-0", "alpha-128", "single-pixel", "palette-key", "rgb-key", "gray16-key"])
def test_transparent_game_frame_is_not_published(variant, tmp_path, monkeypatch, capsys):
    renders = tmp_path / "renders"
    renders.mkdir()
    cameras = tmp_path / "cameras"
    cameras.mkdir()
    (cameras / "audit_cameras.index.csv").write_text(
        "id,E,N,heading_deg,kind\n"
        "au_keep,0,0,0,rondo_above\n"
        "au_probe,0,0,0,rondo_above\n",
        encoding="utf-8",
    )
    frame = renders / "au_probe.png"
    rgb = Image.new("RGB", (320, 160), (10, 30, 60))
    rgb.save(frame)
    Image.new("RGB", rgb.size, (25, 45, 70)).save(renders / "au_keep.png")
    main = runpy.run_path(str(SCRIPT))["main"]
    monkeypatch.setitem(main.__globals__, "AUD", tmp_path)
    monkeypatch.setitem(main.__globals__, "ortho_top", lambda *_: (Image.new("RGB", (300, 160)), 1.0))

    def invoke(command, output, *ids):
        monkeypatch.setattr(sys, "argv", [
            str(SCRIPT), command, *ids, "--render-dir", str(renders), "--output-dir", str(output),
        ])
        return main(), capsys.readouterr()

    def jpeg_bytes(folder):
        return {p.name: p.read_bytes() for p in folder.rglob("*.jpg")}

    ids = ("au_probe", "au_keep")
    sheets_out = tmp_path / "sheets"
    control = tmp_path / "montage-rgb"
    assert invoke("sheets", sheets_out)[0] == 0
    assert invoke("montage", control, *ids)[0] == 0
    rgb_sheets = jpeg_bytes(sheets_out)

    rgba = rgb.convert("RGBA")
    rgba.save(frame)
    assert invoke("sheets", sheets_out)[0] == 0
    assert jpeg_bytes(sheets_out / latest_manifest(sheets_out)["run"]) == rgb_sheets
    opaque = tmp_path / "montage-rgba"
    assert invoke("montage", opaque, *ids)[0] == 0
    assert jpeg_bytes(opaque) == jpeg_bytes(control)
    previous_files = {p: p.read_bytes() for p in sheets_out.rglob("*") if p.is_file()}

    if variant == "palette-key":
        rgb.quantize().save(frame, transparency=0)
    elif variant == "rgb-key":
        rgb.save(frame, transparency=rgb.getpixel((0, 0)))
    elif variant == "gray16-key":
        gray = np.full((160, 320), 0x4040, dtype=np.uint16)
        gray[0, 0] = 0x4041
        Image.fromarray(gray).save(frame, transparency=0x4041)
    else:
        if variant == "single-pixel":
            rgba.putpixel((0, 0), (*rgb.getpixel((0, 0)), 0))
        else:
            rgba.putalpha(int(variant.removeprefix("alpha-")))
        rgba.save(frame)

    partial = tmp_path / "montage-partial"
    for command, output, cameras in [("sheets", sheets_out, ()), ("montage", partial, ids)]:
        status, messages = invoke(command, output, *cameras)
        assert status == 1
        assert 'camera "au_probe"' in messages.err
        assert str(frame) in messages.err
        assert "contains transparent pixels" in messages.err
        assert "Traceback" not in messages.err

    assert {p: p.read_bytes() for p in sheets_out.rglob("*") if p.is_file()} == previous_files
    assert jpeg_bytes(partial) == {"au_keep.jpg": (control / "au_keep.jpg").read_bytes()}


def test_gray16_game_frame_rounds_native_samples(tmp_path):
    load = runpy.run_path(str(SCRIPT))["_load_game_frame"]
    path = tmp_path / "gray16.png"
    samples = np.array([[0, 128, 129, 256, 385, 386, 65406, 65407, 65535]], dtype=np.uint16)
    Image.fromarray(samples).save(path, transparency=1)
    frame, _ = load(path)
    expected = [0, 0, 1, 1, 1, 2, 254, 255, 255]
    assert frame.mode == "RGB"
    np.testing.assert_array_equal(np.asarray(frame), [[(value, value, value) for value in expected]])


def test_gray16_matches_l8_and_rgb8_in_sheets_and_montage(tmp_path, monkeypatch):
    module = runpy.run_path(str(SCRIPT))
    main = module["main"]
    context = main.__globals__
    cameras = tmp_path / "cameras"
    cameras.mkdir()
    ids = ("au_first", "au_next")
    (cameras / "audit_cameras.index.csv").write_text(
        "id,E,N,heading_deg,kind\n"
        + "".join(f"{camera},0,0,0,rondo_above\n" for camera in ids),
        encoding="utf-8",
    )
    ortho = tmp_path / "ortho.tif"
    with rasterio.open(
        ortho, "w", driver="GTiff", width=256, height=128, count=3, dtype="uint8",
        crs="EPSG:2180", transform=from_origin(module["OX"] - 128, module["OY"] + 64, 1, 1),
    ) as raster:
        raster.write(np.full((3, 128, 256), 160, dtype=np.uint8))
    monkeypatch.setitem(context, "AUD", tmp_path)
    monkeypatch.setitem(context, "raw", lambda _: ortho)
    monkeypatch.setitem(context, "_ORTHO", None)

    def invoke(command, inputs, output, *args):
        monkeypatch.setattr(sys, "argv", [
            str(SCRIPT), command, *args, "--render-dir", str(inputs), "--output-dir", str(output),
        ])
        assert main() == 0

    levels = (64, 192)
    products = {}
    try:
        for variant in ("rgb8", "l8", "l16"):
            inputs = tmp_path / variant
            inputs.mkdir()
            sheets_out = inputs / "sheets"
            montage_out = inputs / "montage"
            for camera, level in zip(ids, levels):
                path = inputs / f"{camera}.png"
                if variant == "l16":
                    Image.fromarray(np.full((128, 256), level * 257, dtype=np.uint16)).save(path)
                else:
                    gray = Image.new("L", (256, 128), level)
                    (gray.convert("RGB") if variant == "rgb8" else gray).save(path)
            invoke("sheets", inputs, sheets_out, "--expect-camera", ids[0], "--expect-camera", ids[1])
            invoke("montage", inputs, montage_out, *ids)
            manifest = latest_manifest(sheets_out)
            assert len(manifest["sheets"]) == 1
            assert len(manifest["thumbnails"]) == 2
            paths = [sheets_out / name for name in manifest["thumbnails"] + manifest["sheets"]]
            paths += [montage_out / f"{camera}.jpg" for camera in ids]
            data = [path.read_bytes() for path in paths]
            assert data[0] != data[1]
            products[variant] = data
            for path, level in zip(paths[-2:], levels):
                with Image.open(path) as montage:
                    assert montage.getpixel((128, 96)) == (level, level, level)
                    assert montage.getpixel((montage.width - 30, 96)) == (160, 160, 160)
    finally:
        if context["_ORTHO"] is not None:
            context["_ORTHO"].close()
    assert products["l16"] == products["l8"] == products["rgb8"]


@pytest.mark.parametrize("tag", ["B-523", None], ids=["tagged", "untagged"])
def test_montage_keeps_both_weathers_and_rejects_collisions(tag, tmp_path, monkeypatch, capsys):
    repo = tmp_path / "repo"
    audit = repo / "audit"
    cameras = audit / "cameras"
    cameras.mkdir(parents=True)
    camera = "au_probe"
    (cameras / "audit_cameras.index.csv").write_text(
        f"id,E,N,heading_deg,kind,lat,lon\n{camera},0,0,0,driver_eye,{LAT},{LON}\n",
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
        "sha256": hashlib.sha256(photo.read_bytes()).hexdigest(),
        "compass_angle": 0, "captured_at": "2026-01-01", "author": "Autor testowy",
    }), encoding="utf-8")
    main = runpy.run_path(str(SCRIPT))["main"]
    monkeypatch.setitem(main.__globals__, "REPO", repo)
    monkeypatch.setitem(main.__globals__, "AUD", audit)
    monkeypatch.setitem(main.__globals__, "raw", lambda path: tmp_path / Path(path).name)
    monkeypatch.setitem(main.__globals__, "ortho_crop", lambda *_: (Image.new("RGB", (480, 210), "gray"), 1.0))
    labels = []
    label = main.__globals__["label"]

    def record_label(image, caption, size, **kwargs):
        labels.append(caption)
        return label(image, caption, size, **kwargs)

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


@pytest.mark.parametrize("command", ["montage", "ortho"])
@pytest.mark.parametrize("ids", [
    ("au_unknown", "au_next"),
    ("au_next", "au_unknown"),
    ("au_unknown", "au_other"),
])
def test_unknown_camera_is_reported_without_aborting_batch(command, ids, tmp_path, monkeypatch, capsys):
    for camera, color in zip(("au_first", "au_next"), ("blue", "orange")):
        Image.new("RGB", (480, 210), color).save(tmp_path / f"{camera}.png")

    main = runpy.run_path(str(SCRIPT))["main"]

    def crop(*_):
        return Image.new("RGB", (300, 210)), 1.0

    monkeypatch.setitem(main.__globals__, "ortho_top", crop)
    monkeypatch.setitem(main.__globals__, "ortho_crop", crop)

    def invoke(requested, folder):
        audit = folder / "audit"
        monkeypatch.setitem(main.__globals__, "AUD", audit)
        index_path = audit / "cameras/audit_cameras.index.csv"
        index_path.parent.mkdir(parents=True)
        index_path.write_text(
            "id,E,N,heading_deg,kind\n"
            "au_first,0,0,0,rondo_above\n"
            "au_next,20,20,0,rondo_above\n",
            encoding="utf-8",
        )
        argv = [str(SCRIPT), command, *requested, "--render-dir", str(tmp_path)]
        monkeypatch.setattr(sys, "argv", argv)
        status = main()
        messages = capsys.readouterr()
        outputs = {
            path.name: hashlib.sha256(path.read_bytes()).digest()
            for path in (audit / command).glob("*.jpg")
        }
        return status, messages, outputs, index_path

    status, messages, control, _ = invoke(("au_first", "au_next"), tmp_path / "control")
    assert status == 0 and messages.err == ""
    assert set(control) == {"au_first.jpg", "au_next.jpg"}

    status, messages, outputs, index_path = invoke(ids, tmp_path / "partial")
    assert status == 1
    unknown_ids = [cid for cid in ids if cid != "au_next"]
    diagnostics = messages.err.splitlines()
    assert len(diagnostics) == len(unknown_ids)
    for diagnostic, cid in zip(diagnostics, unknown_ids, strict=True):
        assert diagnostic.startswith(f'{command}: unknown camera "{cid}"')
        assert str(index_path) in diagnostic
    assert outputs == ({"au_next.jpg": control["au_next.jpg"]} if "au_next" in ids else {})


@pytest.mark.parametrize(("command", "field", "invalid"), [
    (command, field, invalid)
    for command in ("montage", "ortho")
    for field, invalid in (("E", ""), ("E", "NaN"), ("E", "inf"), ("N", "-inf"), ("heading_deg", "bad"))
] + [("montage", "lat", "NaN"), ("montage", "lon", "")])
@pytest.mark.parametrize("ids", [("au_bad", "au_good"), ("au_good", "au_bad")])
def test_invalid_camera_coordinates_skip_only_that_camera(command, field, invalid, ids, tmp_path, monkeypatch, capsys):
    for camera, color in zip(ids, ("blue", "orange")):
        Image.new("RGB", (480, 210), color).save(tmp_path / f"{camera}.png")

    main = runpy.run_path(str(SCRIPT))["main"]
    cropped = []

    def crop(e, n, heading):
        cropped.append((e, n, heading))
        return Image.new("RGB", (300, 210)), 1.0

    monkeypatch.setitem(main.__globals__, "ortho_crop", crop)
    monkeypatch.setitem(main.__globals__, "_read_mapillary_manifest", lambda: ([], [], []))
    fields = ("E", "N", "heading_deg", "lat", "lon")
    good = ["20", "30", "40", "53", "23"]

    def invoke(folder, bad):
        audit = tmp_path / folder
        monkeypatch.setitem(main.__globals__, "AUD", audit)
        index_path = audit / "cameras/audit_cameras.index.csv"
        index_path.parent.mkdir(parents=True)
        index_path.write_text(
            "id,kind," + ",".join(fields) + "\n"
            "au_bad,driver_eye," + ",".join(bad) + "\n"
            "au_good,driver_eye," + ",".join(good) + "\n",
            encoding="utf-8",
        )
        monkeypatch.setattr(sys, "argv", [str(SCRIPT), command, *ids, "--render-dir", str(tmp_path)])
        status = main()
        errors = capsys.readouterr().err
        outputs = {path.name: path.read_bytes() for path in (audit / command).glob("*.jpg")}
        return status, errors, outputs, index_path

    status, errors, control, _ = invoke("control", good)
    assert (status, errors) == (0, "")
    assert set(control) == {"au_bad.jpg", "au_good.jpg"}
    cropped.clear()

    bad = good.copy()
    bad[fields.index(field)] = invalid
    status, errors, outputs, index_path = invoke("partial", bad)
    assert status == 1
    assert "Traceback" not in errors
    assert len(errors.splitlines()) == 1
    assert f'{command}: camera "au_bad"' in errors
    assert f'"{index_path}" at line 2' in errors
    assert f'field "{field}"' in errors
    assert cropped == [(20.0, 30.0, 40.0)]
    assert outputs == {"au_good.jpg": control["au_good.jpg"]}


@pytest.mark.parametrize("command", ["ortho", "montage"])
@pytest.mark.parametrize("ids", [("au_top", "au_road"), ("au_road", "au_top")])
@pytest.mark.parametrize("kind", ["rondo_abvoe", "", " \t", None])
def test_invalid_camera_kind_skips_only_that_camera(command, ids, kind, tmp_path, monkeypatch, capsys):
    main = runpy.run_path(str(SCRIPT))["main"]
    monkeypatch.setitem(main.__globals__, "_read_mapillary_manifest", lambda: ([], [], []))
    monkeypatch.setitem(main.__globals__, "ortho_top", lambda *_: (Image.new("RGB", (360, 360)), 1.0))
    monkeypatch.setitem(main.__globals__, "ortho_crop", lambda *_: (Image.new("RGB", (279, 339)), 1.0))
    for camera, color in zip(ids, ("blue", "orange")):
        Image.new("RGB", (480, 210), color).save(tmp_path / f"{camera}.png")
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), command, *ids, "--render-dir", str(tmp_path)])

    def invoke(folder, header_suffix, top_suffix, road_suffix):
        audit = tmp_path / folder
        monkeypatch.setitem(main.__globals__, "AUD", audit)
        index_path = audit / "cameras/audit_cameras.index.csv"
        index_path.parent.mkdir(parents=True)
        index_path.write_text(
            f"id,E,N,heading_deg,lat,lon{header_suffix}\n"
            f"au_top,0,0,0,53,23{top_suffix}\n"
            f"au_road,20,30,40,53,23{road_suffix}\n",
            encoding="utf-8",
        )
        status = main()
        errors = capsys.readouterr().err
        outputs = {path.name: path.read_bytes() for path in (audit / command).glob("*.jpg")}
        return status, errors, outputs, index_path

    status, errors, control, _ = invoke("control", ",kind", ",rondo_above", ",driver_eye")
    assert (status, errors) == (0, "")
    assert set(control) == {"au_top.jpg", "au_road.jpg"}

    status, errors, legacy, _ = invoke("legacy", "", "", "")
    assert (status, errors) == (0, "")
    assert set(legacy) == set(control)
    assert legacy["au_road.jpg"] == control["au_road.jpg"]
    assert legacy["au_top.jpg"] != control["au_top.jpg"]

    status, errors, outputs, index_path = invoke(
        "partial", ",kind", "" if kind is None else f",{kind}", ",driver_eye",
    )
    assert status == 1
    assert len(errors.splitlines()) == 1
    assert f'{command}: camera "au_top" in index "{index_path}" at line 2' in errors
    assert 'field "kind"' in errors
    assert f"got {kind!r}" in errors
    assert outputs == {"au_road.jpg": control["au_road.jpg"]}


@pytest.mark.parametrize(("command", "field", "original", "duplicate"), [
    (command, field, original, duplicate)
    for command in ("montage", "ortho")
    for field, original, duplicate in (
        ("E", "-60", "60"),
        ("E", "60", "-60"),
        ("id", "au_first", "au_other"),
        ("N", "0", "20"),
        ("heading_deg", "0", "90"),
        ("kind", "rondo_above", "driver_eye"),
    )
] + [
    ("montage", "lat", "53", "54"),
    ("montage", "lon", "23", "24"),
])
def test_duplicate_required_camera_header(command, field, original, duplicate, tmp_path, monkeypatch, capsys):
    main = runpy.run_path(str(SCRIPT))["main"]
    monkeypatch.setitem(main.__globals__, "AUD", tmp_path)
    index_path = tmp_path / "cameras/audit_cameras.index.csv"
    index_path.parent.mkdir()
    fields = ["id", "E", "N", "heading_deg", "kind", "lat", "lon"]
    first = ["au_first", "-60", "0", "0", "rondo_above", "53", "23"]
    second = ["au_next", "20", "20", "0", "rondo_above", "53", "23"]
    position = fields.index(field)
    first[position] = original
    index_path.write_text(
        "\n".join(",".join(row) for row in (
            fields + [field], first + [duplicate], second + [second[position]],
        )) + "\n",
        encoding="utf-8",
    )

    def unexpected_crop(*_):
        pytest.fail("an ambiguous index must fail before reading ortho data")

    monkeypatch.setitem(main.__globals__, "ortho_top", unexpected_crop)
    monkeypatch.setitem(main.__globals__, "ortho_crop", unexpected_crop)
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), command, "au_first", "au_next", "--render-dir", str(tmp_path)])
    for camera in ("au_first", "au_next"):
        Image.new("RGB", (4, 4), "blue").save(tmp_path / f"{camera}.png")

    output = tmp_path / command
    diagnostic = (
        f'{command}: duplicate header "{field}" in camera index "{index_path}" '
        f"at columns {position + 1}, {len(fields) + 1}\n"
    )
    assert main() == 1
    assert capsys.readouterr().err == diagnostic
    assert not list(output.glob("*.jpg"))

    output.mkdir(exist_ok=True)
    existing = output / "au_first.jpg"
    Image.new("RGB", (4, 4), "red").save(existing)
    before = existing.read_bytes()
    assert main() == 1
    assert capsys.readouterr().err == diagnostic
    assert {path.name: path.read_bytes() for path in output.glob("*.jpg")} == {existing.name: before}


@pytest.mark.parametrize("command", ["montage", "ortho"])
def test_camera_index_utf8_bom_and_required_id(command, tmp_path, monkeypatch, capsys):
    main = runpy.run_path(str(SCRIPT))["main"]
    monkeypatch.setitem(main.__globals__, "_read_mapillary_manifest", lambda: ([], [], []))
    monkeypatch.setitem(
        main.__globals__, "ortho_crop",
        lambda east, *_: (Image.new("RGB", (279, 339), (int(east), 80, 120)), 1.0),
    )
    camera_ids = ("au_first", "au_next")
    for camera, color in zip(camera_ids, ("blue", "orange")):
        Image.new("RGB", (480, 210), color).save(tmp_path / f"{camera}.png")
    monkeypatch.setattr(
        sys, "argv", [str(SCRIPT), command, *camera_ids, "--render-dir", str(tmp_path)],
    )

    header = "id,E,N,heading_deg,kind,lat,lon"
    first = "au_first,0,0,0,driver_eye,53,23"
    second = "au_next,20,20,0,driver_eye,53,23"

    def invoke(folder, rows, encoding):
        audit = tmp_path / folder
        monkeypatch.setitem(main.__globals__, "AUD", audit)
        path = audit / "cameras/audit_cameras.index.csv"
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_text("\n".join((*rows, "")), encoding=encoding)
        status = main()
        errors = capsys.readouterr().err
        outputs = {jpeg.name: jpeg.read_bytes() for jpeg in (audit / command).glob("*.jpg")}
        return status, errors, outputs, path

    valid = (header, first, second)
    status, errors, control, _ = invoke("control", valid, "utf-8")
    assert (status, errors) == (0, "")
    assert set(control) == {f"{camera}.jpg" for camera in camera_ids}
    assert control["au_first.jpg"] != control["au_next.jpg"]
    assert invoke("bom", valid, "utf-8-sig")[:3] == (0, "", control)

    invalid_indexes = (
        ("duplicate", (header + ",id", first + ",au_next", second + ",au_first")),
        ("missing", ("camera_" + header, first, second)),
        ("empty", ()),
    )
    for encoding in ("utf-8", "utf-8-sig"):
        for variant, rows in invalid_indexes:
            for folder, expected in ((f"{variant}-{encoding}", {}), ("control", control)):
                status, errors, outputs, path = invoke(folder, rows, encoding)
                if variant == "duplicate":
                    diagnostic = f'duplicate header "id" in camera index "{path}" at columns 1, 8'
                else:
                    diagnostic = f'missing header "id" in camera index "{path}"'
                assert (status, errors, outputs) == (1, f"{command}: {diagnostic}\n", expected)


@pytest.mark.parametrize("command", ["montage", "ortho"])
@pytest.mark.parametrize("ids", [("au_first", "au_next"), ("au_next", "au_first")])
@pytest.mark.parametrize(("records", "lines"), [
    (("first", "next", "conflict"), "2, 4"),
    (("conflict", "first", "next"), "2, 3"),
    (("first", "next", "first"), "2, 4"),
])
def test_duplicate_camera_is_skipped_without_aborting_batch(
    command, ids, records, lines, tmp_path, monkeypatch, capsys,
):
    rows = {
        "first": "au_first,0,0,0,rondo_above",
        "next": "au_next,20,20,0,rondo_above",
        "conflict": "au_first,20,20,0,rondo_above",
    }
    for camera, color in zip(("au_first", "au_next"), ("blue", "orange")):
        Image.new("RGB", (480, 210), color).save(tmp_path / f"{camera}.png")

    main = runpy.run_path(str(SCRIPT))["main"]

    def crop(east, *_):
        return Image.new("RGB", (300, 210), (int(east), 80, 120)), 1.0

    monkeypatch.setitem(main.__globals__, "ortho_top", crop)
    monkeypatch.setitem(main.__globals__, "ortho_crop", crop)

    def invoke(audit, keys, requested, existing=None):
        monkeypatch.setitem(main.__globals__, "AUD", audit)
        index_path = audit / "cameras/audit_cameras.index.csv"
        index_path.parent.mkdir(parents=True)
        index_path.write_text(
            "id,E,N,heading_deg,kind\n" + "\n".join(rows[key] for key in keys) + "\n",
            encoding="utf-8",
        )
        out = audit / command
        if existing is not None:
            out.mkdir()
            (out / "au_first.jpg").write_bytes(existing)
        argv = [str(SCRIPT), command, *requested, "--render-dir", str(tmp_path)]
        monkeypatch.setattr(sys, "argv", argv)
        status = main()
        return status, capsys.readouterr().err, {p.name: p.read_bytes() for p in out.glob("*.jpg")}

    status, stderr, control = invoke(tmp_path / "control", ("first", "next"), ids)
    assert (status, stderr) == (0, "")
    assert set(control) == {"au_first.jpg", "au_next.jpg"}

    partial = tmp_path / "partial"
    status, stderr, outputs = invoke(partial, records, ids)
    assert status == 1
    assert stderr == (
        f'{command}: duplicate camera "au_first" in index "{partial / "cameras/audit_cameras.index.csv"}" '
        f"at lines {lines}; camera skipped\n"
    )
    assert outputs == {"au_next.jpg": control["au_next.jpg"]}

    status, _, outputs = invoke(tmp_path / "existing", records, ids, control["au_first.jpg"])
    assert status == 1
    assert outputs == control

    assert invoke(tmp_path / "unrequested", records, ["au_next"]) == (0, "", {
        "au_next.jpg": control["au_next.jpg"],
    })


@pytest.mark.parametrize("damage", ["missing", "header", "pixels", "missing-iend", "iend-crc"])
@pytest.mark.parametrize("ids", [("au_first", "au_next"), ("au_next", "au_first")])
def test_montage_skips_unavailable_game_frame(damage, ids, tmp_path, monkeypatch, capsys):
    cameras = tmp_path / "cameras"
    cameras.mkdir()
    (cameras / "audit_cameras.index.csv").write_text(
        "id,E,N,heading_deg,kind\n"
        "au_first,0,0,0,rondo_above\n"
        "au_next,20,20,0,rondo_above\n",
        encoding="utf-8",
    )
    for camera, color in zip(ids, ("blue", "orange")):
        Image.new("RGB", (480, 210), color).save(tmp_path / f"{camera}.png")

    main = runpy.run_path(str(SCRIPT))["main"]
    monkeypatch.setitem(main.__globals__, "AUD", tmp_path)
    monkeypatch.setitem(main.__globals__, "ortho_top", lambda *_: (Image.new("RGB", (300, 210)), 1.0))

    def invoke(output):
        monkeypatch.setattr(sys, "argv", [
            str(SCRIPT), "montage", *ids, "--render-dir", str(tmp_path), "--output-dir", str(output),
        ])
        return main(), capsys.readouterr()

    control = tmp_path / "control"
    status, messages = invoke(control)
    assert status == 0 and messages.err == ""
    assert {file.name for file in control.glob("*.jpg")} == {"au_first.jpg", "au_next.jpg"}
    expected_next = hashlib.sha256((control / "au_next.jpg").read_bytes()).digest()

    frame = tmp_path / "au_first.png"
    if damage == "missing":
        frame.unlink()
        reason = "FileNotFoundError"
    elif damage == "header":
        frame.write_bytes(frame.read_bytes()[:24])
        reason = "incomplete PNG IHDR chunk payload"
    elif damage == "pixels":
        data = frame.read_bytes()
        frame.write_bytes(data[:len(data) // 2])
        with Image.open(frame) as source, pytest.raises(OSError):
            source.load()
        reason = "incomplete PNG IDAT chunk payload"
    else:
        damage_iend(frame, damage)
        reason = (
            "missing PNG IEND chunk" if damage == "missing-iend" else "PNG IEND chunk CRC mismatch"
        )

    partial = tmp_path / "partial"
    status, messages = invoke(partial)
    assert status == 1
    assert 'camera "au_first"' in messages.err
    assert str(frame) in messages.err and reason in messages.err
    assert "montage skipped" in messages.err and "Traceback" not in messages.err
    assert {file.name for file in partial.glob("*.jpg")} == {"au_next.jpg"}
    assert hashlib.sha256((partial / "au_next.jpg").read_bytes()).digest() == expected_next


@pytest.fixture(params=[("au_first", "au_next"), ("au_next", "au_first")])
def two_camera_montage(request, tmp_path, monkeypatch, capsys):
    ids = request.param
    cameras = tmp_path / "cameras"
    cameras.mkdir()
    (cameras / "audit_cameras.index.csv").write_text(
        "id,E,N,heading_deg,kind,lat,lon\n"
        f"au_first,0,0,0,driver_eye,{LAT},{LON}\n"
        f"au_next,20,20,0,driver_eye,{LAT + 0.01},{LON}\n",
        encoding="utf-8",
    )
    records = []
    for i, (camera, color) in enumerate(zip(("au_first", "au_next"), ("blue", "orange"))):
        Image.new("RGB", (480, 210), color).save(tmp_path / f"{camera}.png")
        photo = f"photo-{camera}.jpg"
        Image.new("RGB", (480, 210), "green").save(tmp_path / photo)
        records.append(json.dumps({
            "id": f"ref-{camera}", "file": photo, "lat": LAT + i * 0.01, "lon": LON,
            "sha256": hashlib.sha256((tmp_path / photo).read_bytes()).hexdigest(),
            "compass_angle": 0, "captured_at": "2026-01-01", "author": "Autor testowy",
        }))
    manifest = tmp_path / "manifest.jsonl"
    manifest.write_text("\n".join(records), encoding="utf-8")

    main = runpy.run_path(str(SCRIPT))["main"]
    globals_ = main.__globals__
    monkeypatch.setitem(globals_, "AUD", tmp_path)
    monkeypatch.setitem(globals_, "raw", lambda path: tmp_path / Path(path).name)
    monkeypatch.setitem(globals_, "ortho_crop", lambda *_: (Image.new("RGB", (300, 210), "gray"), 1.0))
    labels = []
    label = globals_["label"]

    def record_label(image, caption, size, **kwargs):
        labels.append(caption)
        return label(image, caption, size, **kwargs)

    monkeypatch.setitem(globals_, "label", record_label)

    def invoke(output):
        monkeypatch.setattr(sys, "argv", [
            str(SCRIPT), "montage", *ids, "--render-dir", str(tmp_path), "--output-dir", str(output),
        ])
        return main(), capsys.readouterr()

    return manifest, records, labels, invoke


def test_montage_is_pano_json_type(two_camera_montage, tmp_path):
    manifest, records, _, invoke = two_camera_montage
    control = tmp_path / "legacy"
    assert invoke(control)[0] == 0
    record = json.loads(records[0])
    for name, value in (("normal", False), ("pano", True), ("text", "false"),
                        ("number", 0), ("null", None), ("duplicate", 1)):
        record["is_pano"] = value
        previous = records[0] if name == "duplicate" else ""
        manifest.write_text("\n".join((previous, json.dumps(record), records[1])), encoding="utf-8")
        output = tmp_path / name
        status, messages = invoke(output)
        if isinstance(value, bool):
            assert status == 0 and not messages.err
        else:
            assert status == 1
            assert all(s in messages.err for s in ("line 2", "ref-au_first", "is_pano"))
        assert ("mapillary=ref-au_first" in messages.out) == (value is False)
        assert (output / "au_next.jpg").read_bytes() == (control / "au_next.jpg").read_bytes()
        if value is False:
            assert (output / "au_first.jpg").read_bytes() == (control / "au_first.jpg").read_bytes()
        else:
            with Image.open(output / "au_first.jpg") as montage:
                assert montage.size == (784, 210)


@pytest.mark.parametrize("damage", ["missing", "header", "pixels", "swap", "legacy", "invalid"])
def test_montage_keeps_processing_after_unavailable_photo(damage, two_camera_montage, tmp_path):
    manifest, records, labels, invoke = two_camera_montage
    control = tmp_path / "control"
    assert invoke(control)[0] == 0
    expected_next = hashlib.sha256((control / "au_next.jpg").read_bytes()).digest()

    photo = tmp_path / "photo-au_first.jpg"
    if damage == "swap":
        Image.new("RGB", (480, 210), "red").save(photo)
    elif damage in ("legacy", "invalid"):
        record = json.loads(records[0])
        del record["sha256"]
        if damage == "invalid":
            record["sha256"] = "g" * 64
        manifest.write_text(json.dumps(record) + "\n" + records[1], encoding="utf-8")
    elif damage == "missing":
        photo.unlink()
    elif damage == "header":
        photo.write_bytes(photo.read_bytes()[:24])
    else:
        photo.write_bytes(photo.read_bytes()[:-2])
        with Image.open(photo) as source, pytest.raises(OSError):
            source.load()

    labels.clear()
    partial = tmp_path / "partial"
    status, messages = invoke(partial)
    assert status == 1
    assert 'camera "au_first"' in messages.err and 'photo "ref-au_first"' in messages.err
    assert "photo-au_first.jpg" in messages.err
    if damage == "swap":
        assert str(photo) in messages.err and "SHA-256 mismatch" in messages.err
        assert json.loads(records[0])["sha256"] in messages.err
        assert hashlib.sha256(photo.read_bytes()).hexdigest() in messages.err
    elif damage in ("legacy", "invalid"):
        assert ("missing SHA-256" if damage == "legacy" else "invalid SHA-256") in messages.err
    assert "Traceback" not in messages.err
    assert {file.name for file in partial.glob("*.jpg")} == {"au_first.jpg", "au_next.jpg"}
    assert hashlib.sha256((partial / "au_next.jpg").read_bytes()).digest() == expected_next
    assert "Referencja Mapillary niedostępna" in labels
    assert "Mapillary ref-au_next 2026-01-01 d=0m dh=0 CC BY-SA Autor testowy" in labels
    with Image.open(partial / "au_first.jpg") as montage:
        assert montage.size == (784, 210)

    manifest.write_text(records[1], encoding="utf-8")
    labels.clear()
    unmatched = tmp_path / "unmatched"
    status, messages = invoke(unmatched)
    assert status == 0 and messages.err == ""
    assert "Referencja Mapillary niedostępna" not in labels
    assert (unmatched / "au_first.jpg").read_bytes() != (partial / "au_first.jpg").read_bytes()


@pytest.mark.parametrize("changes", [
    {"file": "B.jpg", "author": "B", "captured_at": "2024-02-01"},
    {"author": "B"},
    {"id": "972001", "author": "B"},
    {"lat": LAT + 0.02},
    {"compass_angle": None},
])
def test_montage_excludes_conflicting_mapillary_id(changes, tmp_path, monkeypatch, capsys):
    cameras = tmp_path / "cameras"
    cameras.mkdir()
    (cameras / "audit_cameras.index.csv").write_text(
        "id,E,N,heading_deg,kind,lat,lon\n"
        f"au_first,0,0,0,driver_eye,{LAT},{LON}\n"
        f"au_next,20,20,0,driver_eye,{LAT + 0.01},{LON}\n",
        encoding="utf-8",
    )
    for camera, color in zip(("au_first", "au_next"), ("blue", "orange")):
        Image.new("RGB", (480, 210), color).save(tmp_path / f"{camera}.png")
    for name in ("A.jpg", "B.jpg", "next.jpg", "fallback.jpg"):
        Image.new("RGB", (480, 210), "green").save(tmp_path / name)

    first = dict(id=972001, lat=LAT, lon=LON, compass_angle=0,
                 sha256=hashlib.sha256((tmp_path / "A.jpg").read_bytes()).hexdigest(),
                 file="A.jpg", captured_at="2024-01-01", author="A")
    second = dict(first, **changes)
    next_photo = dict(first, id="next", lat=LAT + 0.01, file="next.jpg")
    fallback = dict(first, id="fallback", lat=LAT + 0.0001, file="fallback.jpg")
    manifest = tmp_path / "manifest.jsonl"

    main = runpy.run_path(str(SCRIPT))["main"]
    globals_ = main.__globals__
    monkeypatch.setitem(globals_, "AUD", tmp_path)
    monkeypatch.setitem(globals_, "raw", lambda path: tmp_path / Path(path).name)
    monkeypatch.setitem(globals_, "ortho_crop", lambda *_: (Image.new("RGB", (300, 210), "gray"), 1.0))
    labels = []
    label = globals_["label"]

    def record_label(image, caption, size, **kwargs):
        labels.append(caption)
        return label(image, caption, size, **kwargs)

    monkeypatch.setitem(globals_, "label", record_label)

    def invoke(case, *records):
        labels.clear()
        manifest.write_text("\n\n".join(json.dumps(record) for record in records), encoding="utf-8")
        out = tmp_path / case
        monkeypatch.setattr(sys, "argv", [
            str(SCRIPT), "montage", "au_first", "au_next",
            "--render-dir", str(tmp_path), "--output-dir", str(out),
        ])
        status = main()
        return status, capsys.readouterr(), out

    status, messages, control = invoke("single", first, next_photo)
    assert status == 0 and not messages.err and "mapillary=972001 (A.jpg" in messages.out
    expected = {path.name: path.read_bytes() for path in control.glob("*.jpg")}
    assert set(expected) == {"au_first.jpg", "au_next.jpg"}
    for case, duplicate in (("identical", first), ("text-id", dict(first, id="972001"))):
        status, messages, out = invoke(case, first, duplicate, next_photo)
        assert status == 0 and not messages.err
        assert {path.name: path.read_bytes() for path in out.glob("*.jpg")} == expected

    conflict_jpegs = []
    for case, pair in (("AB", (first, second)), ("BA", (second, first))):
        status, messages, out = invoke(case, *pair, next_photo)
        assert status == 1
        assert str(manifest) in messages.err and 'ID "972001" at lines 1, 3' in messages.err
        assert messages.err.count("conflicting Mapillary ID") == 1
        assert "mapillary=972001" not in messages.out and "mapillary=next" in messages.out
        assert "Sprzeczna referencja Mapillary pominięta" in labels
        assert {path.name for path in out.glob("*.jpg")} == set(expected)
        conflict_jpegs.append((out / "au_first.jpg").read_bytes())
        assert (out / "au_next.jpg").read_bytes() == expected["au_next.jpg"]
        with Image.open(out / "au_first.jpg") as sheet:
            assert sheet.size == (784, 210)

        status, messages, _ = invoke(case, *pair, next_photo)
        assert status == 1 and "output already exists" in messages.err
        assert (out / "au_first.jpg").read_bytes() == conflict_jpegs[-1]
        assert (out / "au_next.jpg").read_bytes() == expected["au_next.jpg"]

    assert conflict_jpegs[0] == conflict_jpegs[1]
    status, messages, _ = invoke("fallback", first, second, next_photo, fallback)
    assert status == 1 and "mapillary=fallback" in messages.out
    assert "Sprzeczna referencja Mapillary pominięta" in labels


@pytest.mark.parametrize(
    ("damage", "reason"),
    [
        ("missing", ""),
        ("directory", ""),
        (b"{\n", "expecting property name"),
        (b"\xff\n", "utf-8"),
        (b"[]\n", "expected a JSON object"),
        (b'{"id":"photo","compass_angle":0}\n', "lat must be a finite number"),
        (b'{"id":"other","compass_angle":180,"compass_angle":0}\n', "duplicate key 'compass_angle'"),
        (b'{"id":"other","compass_angle":0,"compass_angle":180}\n', "duplicate key 'compass_angle'"),
        (b'{"id":"other","compass_angle":0,"compass_angle":0}\n', "duplicate key 'compass_angle'"),
        (b'{"is_pano":true,"author":"A","author":"A"}\n', "duplicate key 'author'"),
    ],
)
def test_montage_keeps_road_and_top_when_reference_index_fails(
    damage, reason, tmp_path, monkeypatch, capsys,
):
    cameras = tmp_path / "cameras"
    cameras.mkdir()
    (cameras / "audit_cameras.index.csv").write_text(
        "id,E,N,heading_deg,kind,lat,lon\n"
        f"au_road,0,0,0,driver_eye,{LAT},{LON}\n"
        f"au_top,0,0,0,rondo_above,{LAT},{LON}\n",
        encoding="utf-8",
    )
    for camera, color in zip(("au_road", "au_top"), ("blue", "orange")):
        Image.new("RGB", (480, 210), color).save(tmp_path / f"{camera}.png")
    Image.new("RGB", (480, 210), "green").save(tmp_path / "photo.jpg")
    manifest = tmp_path / "manifest.jsonl"
    record = (json.dumps({
        "id": "photo", "file": "photo.jpg", "lat": LAT, "lon": LON,
        "sha256": hashlib.sha256((tmp_path / "photo.jpg").read_bytes()).hexdigest(),
        "compass_angle": 0, "captured_at": "2026-01-01", "author": "Autor testowy",
    }) + "\n").encode()
    manifest.write_bytes(record)

    main = runpy.run_path(str(SCRIPT))["main"]
    globals_ = main.__globals__
    reads = []
    labels = []
    label = globals_["label"]

    def raw(path):
        target = tmp_path / Path(path).name
        reads.append(target)
        return target

    def record_label(image, caption, size, **kwargs):
        labels.append(caption)
        return label(image, caption, size, **kwargs)

    def ortho(*_):
        return Image.new("RGB", (300, 210), "gray"), 1.0

    monkeypatch.setitem(globals_, "AUD", tmp_path)
    monkeypatch.setitem(globals_, "raw", raw)
    monkeypatch.setitem(globals_, "ortho_crop", ortho)
    monkeypatch.setitem(globals_, "ortho_top", ortho)
    monkeypatch.setitem(globals_, "label", record_label)

    def invoke(output, *ids):
        labels.clear()
        reads.clear()
        monkeypatch.setattr(sys, "argv", [
            str(SCRIPT), "montage", *ids, "--render-dir", str(tmp_path), "--output-dir", str(output),
        ])
        return main(), capsys.readouterr()

    ids = ("au_road", "au_top")
    control = tmp_path / "control"
    assert invoke(control, *ids)[0] == 0
    assert "Mapillary photo 2026-01-01 d=0m dh=0 CC BY-SA Autor testowy" in labels
    control_top = (control / "au_top.jpg").read_bytes()

    manifest.write_bytes(b"")
    empty = tmp_path / "empty"
    code, messages = invoke(empty, *ids)
    assert code == 0 and not messages.err
    assert {path.name for path in empty.glob("*.jpg")} == {"au_road.jpg", "au_top.jpg"}
    assert "Indeks Mapillary niedostępny" not in labels

    if damage == "missing":
        manifest.unlink()
    elif damage == "directory":
        manifest.unlink()
        manifest.mkdir()
    else:
        manifest.write_bytes(record + damage)

    top_only = tmp_path / "top-only"
    code, messages = invoke(top_only, ids[1])
    assert code == 0 and not messages.err and not reads
    assert (top_only / "au_top.jpg").read_bytes() == control_top

    sheets = []
    for order, cameras in enumerate((ids, ids[::-1])):
        partial = tmp_path / f"partial-{order}"
        code, messages = invoke(partial, *cameras)
        assert code == 1
        assert "Mapillary manifest unavailable" in messages.err and str(manifest) in messages.err
        assert "Traceback" not in messages.err
        if reason:
            assert "line 2" in messages.err and reason.lower() in messages.err.lower()
        assert reads == [manifest]
        assert {file.name for file in partial.glob("*.jpg")} == {"au_road.jpg", "au_top.jpg"}
        assert (partial / "au_top.jpg").read_bytes() == control_top
        assert labels.count("Indeks Mapillary niedostępny") == 1
        road = partial / "au_road.jpg"
        sheets.append(road.read_bytes())
        with Image.open(road) as sheet:
            assert sheet.size == (784, 210)

        assert invoke(partial, *cameras)[0] == 1
        assert road.read_bytes() == sheets[-1]
        assert (partial / "au_top.jpg").read_bytes() == control_top
    assert sheets[0] == sheets[1]
    assert sheets[0] != (empty / "au_road.jpg").read_bytes()


@pytest.mark.parametrize(("kind", "heading"), [("rondo_above", 0), ("driver_eye", 45)])
@pytest.mark.parametrize("case", ["full", "outside", "edge", "nodata", "all-nodata", "mask"])
def test_ortho_commands_share_camera_window_and_coverage(kind, heading, case, tmp_path, monkeypatch, capsys):
    main = runpy.run_path(str(SCRIPT))["main"]
    globals_ = main.__globals__
    audit = tmp_path / "audit"
    cameras = audit / "cameras"
    cameras.mkdir(parents=True)
    camera = "au_probe"
    (cameras / "audit_cameras.index.csv").write_text(
        f"id,E,N,heading_deg,kind,lat,lon\n{camera},0,0,{heading},{kind},{LAT},{LON}\n",
        encoding="utf-8",
    )
    Image.new("RGB", (480, 270), (83, 97, 112)).save(tmp_path / f"{camera}.png")
    (tmp_path / "manifest.jsonl").write_text("", encoding="utf-8")
    raster = tmp_path / "ortho_0p25m.tif"
    shift = {"outside": 1000, "edge": 120}.get(case, 0)
    transform = from_origin(globals_["OX"] - 128 + shift, globals_["OY"] + 128, 0.5, 0.5)
    pixels = np.full((3, 512, 512), 110, dtype=np.uint8)
    if case == "nodata":
        pixels[0, 226:264, 246:280] = 0  # Invalid even when the other two RGB bands have values.
    if case == "all-nodata":
        pixels[:] = 0
    if case == "mask":
        pixels[:, 226:264, 226:246] = 0  # Valid black samples next to an internal mask gap.
    with rasterio.open(
        raster, "w", driver="GTiff", width=512, height=512, count=3, dtype="uint8",
        crs="EPSG:2180", transform=transform, nodata=0 if case in ("nodata", "all-nodata") else None,
    ) as ds:
        ds.write(pixels)
        if case == "mask":
            valid = np.full((512, 512), 255, dtype=np.uint8)
            valid[226:264, 246:280] = 0
            ds.write_mask(valid)

    output = tmp_path / "montage"
    monkeypatch.setitem(globals_, "AUD", audit)
    monkeypatch.setitem(globals_, "raw", lambda path: tmp_path / Path(path).name)
    crop_name = "ortho_top" if kind == "rondo_above" else "ortho_crop"
    crop = globals_[crop_name]
    samples = []

    def capture_crop(*args):
        image, coverage = crop(*args)
        samples.append((image.size, image.tobytes(), coverage))
        return image, coverage

    monkeypatch.setitem(globals_, crop_name, capture_crop)
    if case == "edge":
        mark = globals_["_mark_nodata"]

        def check_edge_rgb(image, mask):
            valid = np.asarray(mask, dtype=bool)
            assert valid.any() and not valid.all()
            np.testing.assert_array_equal(np.asarray(image)[valid], 110)
            return mark(image, mask)

        monkeypatch.setitem(globals_, "_mark_nodata", check_edge_rgb)
    target = output / f"{camera}.jpg"
    standalone = audit / "ortho" / f"{camera}.jpg"
    empty = case in ("outside", "all-nodata")
    try:
        monkeypatch.setattr(sys, "argv", [str(SCRIPT), "ortho", camera])
        assert main() == (1 if empty else 0)
        ortho_messages = capsys.readouterr()

        monkeypatch.setattr(sys, "argv", [
            str(SCRIPT), "montage", camera, "--render-dir", str(tmp_path), "--output-dir", str(output),
        ])
        assert main() == (1 if empty else 0)
        messages = capsys.readouterr()
        assert len(samples) == 2
        assert samples[0] == samples[1]
        if empty:
            for diagnostic in (ortho_messages.err, messages.err):
                assert camera in diagnostic and str(raster) in diagnostic and "0%" in diagnostic
            assert not standalone.exists() and not target.exists()
            return

        with Image.open(standalone) as image:
            assert image.size == samples[0][0]
        assert ("coverage=100%" in messages.out) == (case == "full")
        with Image.open(target) as montage:
            panel = np.asarray(montage.crop((484, 44, montage.width, montage.height)), dtype=int)
        hatch = (panel[:, :, 2] - panel[:, :, 1] > 28) & (panel[:, :, 0] - panel[:, :, 1] > 15)
        assert bool(hatch.any()) == (case != "full")
        if case == "mask":
            assert (panel.max(axis=2) < 12).any()
        if kind == "driver_eye":
            marker = (panel[:, :, 0] > 180) & (panel[:, :, 1] < 65) & (panel[:, :, 2] < 65)
            assert marker.any()
    finally:
        if globals_["_ORTHO"] is not None:
            globals_["_ORTHO"].close()


def test_ortho_rotation_uses_only_valid_rgb_at_mask_edges():
    rotate = runpy.run_path(str(SCRIPT))["_rotate_ortho"]
    valid = np.ones((100, 100), dtype=bool)
    valid[35:65, 35:65] = False
    mask = Image.fromarray(valid)
    center, box = (50, 50), (25, 25, 75, 75)
    expected_mask = np.asarray(mask.rotate(37, resample=Image.NEAREST, center=center).crop(box))
    for valid_color in [(0, 0, 0), (111, 130, 102)]:
        for invalid_color in [(0, 0, 0), (255, 0, 255)]:
            rgb = np.empty((100, 100, 3), dtype=np.uint8)
            rgb[valid] = valid_color
            rgb[~valid] = invalid_color
            panel, rotated_mask = rotate(Image.fromarray(rgb), mask, 37, center, box)
            np.testing.assert_array_equal(rotated_mask, expected_mask)
            colors = np.asarray(panel)[expected_mask]
            np.testing.assert_array_equal(colors, np.broadcast_to(valid_color, colors.shape))


def test_ortho_rotation_preserves_bicubic_for_full_coverage():
    rotate = runpy.run_path(str(SCRIPT))["_rotate_ortho"]
    rng = np.random.default_rng(42)
    frame = Image.fromarray(rng.integers(0, 256, size=(100, 100, 3), dtype=np.uint8))
    full_mask = Image.new("1", frame.size, 1)
    center, box = (50, 50), (25, 25, 75, 75)
    panel, mask = rotate(frame, full_mask, 37, center, box)
    assert np.asarray(mask).all()
    expected = frame.rotate(37, resample=Image.BICUBIC, center=center).crop(box)
    np.testing.assert_array_equal(panel, expected)


@pytest.mark.parametrize(
    ("crs", "grid", "dtype", "count", "photometric"),
    [
        pytest.param("EPSG:3857", Affine.scale(0.5, -0.5), "uint8", 3, "RGB", id="wrong-crs"),
        pytest.param(None, Affine.scale(0.5, -0.5), "uint8", 3, "RGB", id="missing-crs"),
        pytest.param("EPSG:2180", Affine.scale(0.25, -1), "uint8", 3, "RGB", id="rectangular"),
        pytest.param("EPSG:2180", Affine.rotation(10) @ Affine.scale(0.5, -0.5), "uint8", 3, "RGB", id="rotated"),
        pytest.param("EPSG:2180", Affine(0.5, 0.1, 0, 0, -0.5, 0), "uint8", 3, "RGB", id="sheared"),
        pytest.param("EPSG:2180", Affine.scale(0.5, 0.5), "uint8", 3, "RGB", id="south-up"),
        pytest.param("EPSG:2180", Affine.scale(-0.5, -0.5), "uint8", 3, "RGB", id="west-up"),
        pytest.param("EPSG:2180", Affine.scale(0.5, -0.5), "uint16", 3, "RGB", id="rgb16"),
        pytest.param("EPSG:2180", Affine.scale(0.5, -0.5), "uint8", 1, "MINISBLACK", id="gray8"),
        pytest.param("EPSG:2180", Affine.scale(0.5, -0.5), "uint8", 3, "MINISBLACK", id="gray-with-extra-bands"),
    ],
)
def test_ortho_commands_reject_invalid_rasters_and_keep_published_jpegs(
    crs, grid, dtype, count, photometric, tmp_path, monkeypatch, capsys,
):
    cameras = tmp_path / "cameras"
    cameras.mkdir()
    (cameras / "audit_cameras.index.csv").write_text(
        "id,E,N,heading_deg,kind,lat,lon\n"
        "au_road,0,0,45,driver_eye,53,23\n"
        "au_top,0,0,0,rondo_above,53,23\n",
        encoding="utf-8",
    )
    manifest = tmp_path / "manifest.jsonl"
    manifest.write_text("", encoding="utf-8")
    for camera, color in zip(("au_road", "au_top"), ((83, 97, 112), (112, 97, 83))):
        Image.new("RGB", (480, 270), color).save(tmp_path / f"{camera}.png")

    origin = Affine.translation(777995 - 128, 596223 + 128)

    def write_raster(name, raster_crs, transform, dtype="uint8", count=3, photometric="RGB"):
        path = tmp_path / name
        with rasterio.open(
            path, "w", driver="GTiff", width=512, height=512, count=count, dtype=dtype,
            crs=raster_crs, transform=transform, photometric=photometric,
        ) as dataset:
            samples = (160, 96, 48)
            for band, sample in enumerate(samples[:count], start=1):
                value = sample * 256 if dtype == "uint16" else sample
                dataset.write(np.full((512, 512), value, dtype=dtype), band)
        return path

    valid = write_raster("valid.tif", "EPSG:2180", origin @ Affine.scale(0.5, -0.5))
    invalid_transform = origin @ grid
    invalid = write_raster("invalid.tif", crs, invalid_transform, dtype, count, photometric)

    def invoke(command, raster):
        main = runpy.run_path(str(SCRIPT))["main"]
        globals_ = main.__globals__
        monkeypatch.setitem(globals_, "AUD", tmp_path)
        monkeypatch.setitem(globals_, "raw", lambda path: raster if path.endswith(".tif") else manifest)
        args = ["au_road", "au_top"]
        if command == "montage":
            args += ["--render-dir", str(tmp_path)]
        monkeypatch.setattr(sys, "argv", [str(SCRIPT), command, *args])
        try:
            return main(), capsys.readouterr()
        finally:
            if globals_["_ORTHO"] is not None:
                globals_["_ORTHO"].close()

    def jpeg_hashes():
        return {p.relative_to(tmp_path).as_posix(): hashlib.sha256(p.read_bytes()).hexdigest()
                for p in tmp_path.glob("*/*.jpg")}

    def check_rejection(command):
        with monkeypatch.context() as patch:
            patch.setattr(rasterio.windows, "from_bounds", lambda *_: pytest.fail("invalid raster reached cropping"))
            code, messages = invoke(command, invalid)
        assert code == 1
        assert not messages.out
        assert messages.err.startswith(f"{command}: ")
        assert str(invalid) in messages.err
        if dtype != "uint8" or photometric != "RGB":
            assert f"band dtypes {(dtype,) * count}" in messages.err
            assert "expected RGB8" in messages.err
        elif crs == "EPSG:2180":
            assert str(tuple(invalid_transform)[:6]) in messages.err
            assert "expected a north-up grid with square pixels and no rotation or shear" in messages.err
        else:
            assert f"has CRS {crs or 'missing'}; expected EPSG:2180" in messages.err

    for command in ("montage", "ortho"):
        check_rejection(command)
    assert jpeg_hashes() == {}

    code, messages = invoke("montage", valid)
    assert code == 0
    assert messages.out.count("coverage=100%") == 2
    assert invoke("ortho", valid)[0] == 0
    published = jpeg_hashes()
    assert published.keys() == {
        f"{command}/{camera}.jpg" for command in ("montage", "ortho") for camera in ("au_road", "au_top")
    }

    for command in ("montage", "ortho"):
        check_rejection(command)
        assert jpeg_hashes() == published


def test_ortho_coverage_excludes_pixels_outside_rotated_crop(tmp_path, monkeypatch, capsys):
    main = runpy.run_path(str(SCRIPT))["main"]
    globals_ = main.__globals__
    cameras = tmp_path / "cameras"
    cameras.mkdir()
    (cameras / "audit_cameras.index.csv").write_text(
        "id,E,N,heading_deg\nbehind,0,0,90\ninside,-40,0,90\n", encoding="utf-8",
    )
    # The entire raster is behind the first camera (facing east), inside the padded read.
    raster = tmp_path / "ortho.tif"
    with rasterio.open(
        raster, "w", driver="GTiff", width=40, height=40, count=3, dtype="uint8",
        crs="EPSG:2180", transform=from_origin(globals_["OX"] - 50, globals_["OY"] + 10, 0.5, 0.5),
    ) as ds:
        ds.write(np.full((3, 40, 40), 140, dtype=np.uint8))
    monkeypatch.setitem(globals_, "AUD", tmp_path)
    monkeypatch.setitem(globals_, "raw", lambda _: raster)
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), "ortho", "behind", "inside"])
    try:
        assert main() == 1
        assert "behind" in capsys.readouterr().err
        assert {p.name for p in (tmp_path / "ortho").glob("*.jpg")} == {"inside.jpg"}
    finally:
        if globals_["_ORTHO"] is not None:
            globals_["_ORTHO"].close()


@pytest.fixture
def match(tmp_path, monkeypatch):
    find = runpy.run_path(str(SCRIPT))["mapillary_near"]
    manifest = tmp_path / "manifest.jsonl"
    monkeypatch.setitem(find.__globals__, "raw", lambda _: manifest)

    def search(records, heading, **options):
        manifest.write_text(
            "\n".join(json.dumps({
                "lat": LAT, "lon": LON, "file": "photo.jpg",
                "captured_at": None, "author": None, **record,
            }) for record in records),
            encoding="utf-8",
        )
        references, _, _ = find.__globals__["_read_mapillary_manifest"]()
        return find(references, LAT, LON, heading, **options)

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


@pytest.mark.parametrize(("angle", "winner"), [(350, "10"), (350.00000001, "2")])
def test_montage_breaks_only_exact_ties_by_text_id(angle, winner, tmp_path, monkeypatch, capsys):
    cameras = ("au_first", "au_next")
    (tmp_path / "cameras").mkdir()
    (tmp_path / "cameras/audit_cameras.index.csv").write_text(
        "id,E,N,heading_deg,kind,lat,lon\n"
        f"au_first,0,0,0,driver_eye,{LAT},{LON}\n"
        f"au_next,20,20,0,driver_eye,{LAT + 0.01},{LON}\n", encoding="utf-8",
    )
    for camera, color in zip(cameras, ("blue", "orange")):
        Image.new("RGB", (480, 210), color).save(tmp_path / f"{camera}.png")

    records = []
    for pid, lat, heading, color in [(10, LAT, 10, "green"), (2, LAT, angle, "red"),
                                     (3, LAT + 0.01, 0, "gray")]:
        photo = tmp_path / f"{pid}.jpg"
        Image.new("RGB", (480, 210), color).save(photo)
        records.append(dict(id=pid, file=photo.name, lat=lat, lon=LON, compass_angle=heading,
                            captured_at="2026-01-01", author=f"Author {pid}",
                            sha256=hashlib.sha256(photo.read_bytes()).hexdigest()))

    main = runpy.run_path(str(SCRIPT))["main"]
    env = main.__globals__
    monkeypatch.setitem(env, "AUD", tmp_path)
    monkeypatch.setitem(env, "raw", lambda path: tmp_path / Path(path).name)
    monkeypatch.setitem(env, "ortho_crop", lambda *_: (Image.new("RGB", (300, 210), "gray"), 1.0))
    label = env["label"]
    captions = []

    def record_label(image, caption, size, **kwargs):
        if caption.startswith("Mapillary "):
            captions.append(caption)
        return label(image, caption, size, **kwargs)

    monkeypatch.setitem(env, "label", record_label)
    expected = {}
    for i, rows in enumerate((records, records[::-1])):
        (tmp_path / "manifest.jsonl").write_text("\n".join(map(json.dumps, rows)), encoding="utf-8")
        for j, ids in enumerate((cameras, cameras[::-1])):
            out = tmp_path / f"case-{i}-{j}"
            captions.clear()
            monkeypatch.setattr(sys, "argv", [
                str(SCRIPT), "montage", *ids, "--render-dir", str(tmp_path), "--output-dir", str(out),
            ])
            assert main() == 0
            messages = capsys.readouterr()
            assert messages.err == ""
            assert sorted(captions) == sorted([
                f"Mapillary {winner} 2026-01-01 d=0m dh=10 CC BY-SA Author {winner}",
                "Mapillary 3 2026-01-01 d=0m dh=0 CC BY-SA Author 3",
            ])
            for camera, pid in zip(cameras, (winner, "3")):
                assert any(f"{camera}.jpg coverage=" in line and f"mapillary={pid} (" in line
                           for line in messages.out.splitlines())
                data = (out / f"{camera}.jpg").read_bytes()
                assert data == expected.setdefault(camera, data)
