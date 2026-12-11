import json
import runpy
import struct
import sys
import zlib
from pathlib import Path

import numpy as np
import pytest
from PIL import Image, ImageDraw


SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "paint-contrast.py"


def write_frame(directory, name, asphalt, paint=180, *, size=(100, 100), weather_marker=False):
    directory.mkdir(exist_ok=True)
    area = (35, 54, 64, 82)
    frame = Image.new("RGB", size, (asphalt,) * 3)
    ImageDraw.Draw(frame).rectangle(area, fill=(paint,) * 3)
    if weather_marker:
        # Distinguish two weather renders with identical samples in the measured region.
        frame.putpixel((0, 0), (0, 0, 255))
    frame.save(directory / f"{name}.png")
    mask = Image.new("RGB", frame.size)
    ImageDraw.Draw(mask).rectangle(area, fill=(255, 0, 255))
    mask.save(directory / f"{name}_mask.png")


def run_report(monkeypatch, output, *directories, expected=None, require_ratios=False, exit_code=0):
    argv = [str(SCRIPT), *map(str, directories), "--json", str(output)]
    if expected is not None:
        argv.extend(["--expect-cameras", expected])
    if require_ratios:
        argv.append("--require-ratios")
    monkeypatch.setattr(sys, "argv", argv)
    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(SCRIPT), run_name="__main__")
    assert exc.value.code == exit_code
    return json.loads(output.read_text(encoding="utf-8"))


@pytest.mark.parametrize("require_ratios", [False, True])
@pytest.mark.parametrize("invalid", ["g3a-eye-s0262", "g3a_eye_s0262"])
def test_wrong_size_alias_does_not_hide_valid_camera(tmp_path, monkeypatch, capsys, invalid, require_ratios):
    frames = tmp_path / "frames"
    valid = "g3a_eye_s0262" if "-" in invalid else "g3a-eye-s0262"
    write_frame(frames, valid, 90)
    write_frame(frames, invalid, 60)
    Image.new("RGB", (99, 100)).save(frames / f"{invalid}_mask.png")

    report = run_report(
        monkeypatch, tmp_path / "metrics.json", frames, expected="g3a-eye-s0262,g3a_eye_s0262",
        require_ratios=require_ratios,
    )[str(frames)]

    assert set(report) == {valid, "_summary"}
    frame = report[valid]
    assert (frame["paint_px"], frame["asphalt_px"]) == (650, 1520)
    assert frame["ratio_display"] == 2.0
    assert report["_summary"]["frames"] == 1
    assert capsys.readouterr().err == ""


def test_first_measured_alias_wins_in_sorted_order(tmp_path, monkeypatch):
    frames = tmp_path / "frames"
    write_frame(frames, "g3a_eye_s0262", 90)
    write_frame(frames, "g3a-eye-s0262", 60)

    report = run_report(monkeypatch, tmp_path / "metrics.json", frames, expected="g3a_eye_s0262")[str(frames)]

    assert set(report) == {"g3a-eye-s0262", "_summary"}
    assert report["_summary"]["frames"] == 1
    assert report["_summary"]["ratio_display_median"] == 3.0


@pytest.mark.parametrize(("clear_size", "overcast_size"), [
    ((100, 100), (90, 90)),
    ((90, 90), (100, 100)),
    ((100, 100), (90, 100)),
    ((100, 100), (100, 90)),
    ((90, 90), (90, 90)),
])
@pytest.mark.parametrize("reverse", [False, True])
def test_required_camera_size_matches_across_weather(
    tmp_path, monkeypatch, capsys, clear_size, overcast_size, reverse,
):
    clear, overcast = tmp_path / "clear", tmp_path / "overcast"
    weather = {clear: ("g3a-eye-s0262", clear_size), overcast: ("g3a_eye_s0262", overcast_size)}
    for directory, (alias, size) in weather.items():
        write_frame(directory, alias, 90, size=size, weather_marker=directory == overcast)
        write_frame(directory, "independent", 60, weather_marker=directory == overcast)
    directories = (overcast, clear) if reverse else (clear, overcast)
    output = tmp_path / "metrics.json"
    expected = "g3a-eye-s0262,independent"
    matches = clear_size == overcast_size

    report = run_report(
        monkeypatch, output, *directories, expected=expected, require_ratios=True,
        exit_code=0 if matches else 1,
    )
    for directory, (alias, _) in weather.items():
        per = report[str(directory)]
        assert per[alias]["ratio_display"] == 2.0
        assert per["independent"]["ratio_display"] == 3.0
        assert per["_summary"]["frames"] == (2 if matches else 1)
        assert per["_summary"]["ratio_display_median"] == (2.5 if matches else 3.0)

    errors = capsys.readouterr().err.splitlines()
    if matches:
        assert errors == []
    else:
        assert len(errors) == 1
        assert "camera g3a_eye_s0262" in errors[0]
        for directory, (_, (width, height)) in weather.items():
            assert f"{directory} ({width}x{height})" in errors[0]

    report = run_report(monkeypatch, output, *directories, expected=expected)
    assert all(per["_summary"]["ratio_display_median"] == 2.5 for per in report.values())
    assert capsys.readouterr().err == ""


@pytest.mark.parametrize("role", ["frame", "mask"])
@pytest.mark.parametrize("weather", ["clear", "overcast"])
@pytest.mark.parametrize(
    ("defect", "reason"),
    [
        ("missing-iend", "missing PNG IEND chunk"),
        ("IEND", "PNG IEND chunk CRC mismatch"),
        ("IDAT", "PNG IDAT chunk CRC mismatch"),
        ("BMP", "expected a PNG image (invalid signature)"),
    ],
)
def test_strict_png_integrity_keeps_healthy_pairs(tmp_path, monkeypatch, capsys, role, weather, defect, reason):
    clear, overcast = tmp_path / "clear", tmp_path / "overcast"
    first, second = "g3a_eye_s0262", "g3b_eye_s1582"
    write_frame(clear, first, 90)
    write_frame(clear, second, 60)
    write_frame(overcast, first, 120)
    write_frame(overcast, second, 90, weather_marker=True)
    output = tmp_path / "metrics.json"
    expected = f"{first},{second}"
    control = run_report(monkeypatch, output, clear, overcast, expected=expected, require_ratios=True)
    assert capsys.readouterr().err == ""

    changed = tmp_path / weather
    healthy = overcast if changed == clear else clear
    filename = f"{first}.png" if role == "frame" else f"{first}_mask.png"
    target = changed / filename
    data = target.read_bytes()
    if defect == "BMP":
        with Image.open(target) as image:
            rgb = image.convert("RGB")
        rgb.save(target, format="BMP")
    elif defect == "missing-iend":
        target.write_bytes(data[:-12])
    else:
        offset = 8
        while offset < len(data):
            length, kind = struct.unpack_from(">I4s", data, offset)
            offset += length + 12
            if kind == defect.encode("ascii"):
                target.write_bytes(data[:offset - 1] + bytes([data[offset - 1] ^ 1]) + data[offset:])
                break
        else:
            pytest.fail(f"missing {defect} in test input")

    # Outside strict acceptance, Pillow still reads all four variants with the original pixels.
    assert run_report(monkeypatch, output, clear, overcast, expected=expected) == control
    assert capsys.readouterr().err == ""
    report = run_report(
        monkeypatch, output, clear, overcast, expected=expected, require_ratios=True, exit_code=1,
    )
    assert set(report[str(changed)]) == {second, "_summary"}
    assert report[str(changed)][second] == control[str(changed)][second]
    summary = report[str(changed)]["_summary"]
    assert (summary["frames"], summary["valid_ratio_frames"]) == (1, 1)
    assert summary["ratio_display_median"] == control[str(changed)][second]["ratio_display"]
    assert report[str(healthy)] == control[str(healthy)]
    assert report[str(healthy)]["_summary"]["valid_ratio_frames"] == 2
    assert capsys.readouterr().err.splitlines() == [
        f"{changed}: camera {first}: cannot read {role} {filename}: {reason}",
    ]


@pytest.mark.parametrize("role", ["frame", "mask"])
@pytest.mark.parametrize("expected", [None, "g3a-eye-s0262,g3b_eye_s1582"])
@pytest.mark.parametrize("reuse_report", [False, True])
def test_unreadable_image_keeps_remaining_measurements(tmp_path, monkeypatch, capsys, role, expected, reuse_report):
    clear, overcast = tmp_path / "clear", tmp_path / "overcast"
    first, second = "g3a_eye_s0262", "g3b_eye_s1582"
    write_frame(clear, first, 90)
    write_frame(clear, second, 60)
    write_frame(overcast, first, 120)
    write_frame(overcast, second, 90)
    output = tmp_path / "metrics.json"
    if reuse_report:
        control = run_report(monkeypatch, output, clear, overcast, expected=expected)
        assert control[str(clear)]["_summary"]["ratio_display_median"] == 2.5
        assert control[str(overcast)]["_summary"]["ratio_display_median"] == 1.75
        assert all(weather["_summary"]["frames"] == 2 for weather in control.values())
        assert capsys.readouterr().err == ""

    filename = f"{first}.png" if role == "frame" else f"{first}_mask.png"
    broken = clear / filename
    broken.write_bytes(broken.read_bytes()[:48])

    report = run_report(monkeypatch, output, clear, overcast, expected=expected, exit_code=1)

    assert set(report[str(clear)]) == {second, "_summary"}
    assert report[str(clear)]["_summary"]["frames"] == 1
    assert report[str(clear)]["_summary"]["ratio_display_median"] == 3.0
    assert report[str(overcast)]["_summary"]["frames"] == 2
    assert report[str(overcast)]["_summary"]["ratio_display_median"] == 1.75
    errors = capsys.readouterr().err.splitlines()
    assert len(errors) == 1
    assert errors[0].startswith(f"{clear}: camera {first}: cannot read {role} {filename}:")


@pytest.mark.parametrize("require_ratios", [False, True])
@pytest.mark.parametrize("broken", ["g3a-eye-s0262", "g3a_eye_s0262"])
@pytest.mark.parametrize("suffix", [".png", "_mask.png"])
def test_unreadable_alias_does_not_hide_valid_camera(tmp_path, monkeypatch, capsys, require_ratios, broken, suffix):
    valid = "g3a_eye_s0262" if "-" in broken else "g3a-eye-s0262"
    write_frame(tmp_path, broken, 60)
    write_frame(tmp_path, valid, 90)
    (tmp_path / f"{broken}{suffix}").write_bytes(b"not a PNG")

    report = run_report(
        monkeypatch, tmp_path / "metrics.json", tmp_path, expected="g3a-eye-s0262,g3a_eye_s0262",
        require_ratios=require_ratios, exit_code=1,
    )[str(tmp_path)]

    assert set(report) == {valid, "_summary"}
    assert report["_summary"]["frames"] == 1
    assert report["_summary"]["ratio_display_median"] == 2.0
    role = "mask" if suffix == "_mask.png" else "frame"
    assert f"{tmp_path}: camera g3a_eye_s0262: cannot read {role} {broken}{suffix}:" in capsys.readouterr().err


@pytest.mark.parametrize("changed", ["frame", "mask"])
@pytest.mark.parametrize("alias", ["g3a-eye-s0262", "g3a_eye_s0262"])
def test_conflicting_expected_alias_is_excluded(tmp_path, monkeypatch, capsys, changed, alias):
    clear, overcast = tmp_path / "clear", tmp_path / "overcast"
    primary = "g3a_eye_s0262" if "-" in alias else "g3a-eye-s0262"
    other = "g3b_eye_s1582"
    write_frame(clear, primary, 90)
    write_frame(clear, alias, 90, paint=130 if changed == "frame" else 180)
    if changed == "mask":
        mask = Image.new("RGB", (100, 100))
        ImageDraw.Draw(mask).rectangle((35, 54, 65, 82), fill=(255, 0, 255))
        mask.save(clear / f"{alias}_mask.png")
    write_frame(clear, other, 60)
    write_frame(overcast, primary, 120)
    write_frame(overcast, other, 90)

    report = run_report(
        monkeypatch, tmp_path / "metrics.json", clear, overcast, expected=f"{primary},{other}",
        require_ratios=True, exit_code=1,
    )

    assert set(report[str(clear)]) == {other, "_summary"}
    summary = report[str(clear)]["_summary"]
    assert (summary["frames"], summary["valid_ratio_frames"], summary["ratio_display_median"]) == (1, 1, 3.0)
    assert report[str(overcast)]["_summary"]["ratio_display_median"] == 1.75
    first, second = sorted((primary, alias))
    assert capsys.readouterr().err.splitlines() == [
        f"{clear}: camera g3a_eye_s0262: conflicting alias pairs: "
        f"{first}.png + {first}_mask.png vs {second}.png + {second}_mask.png"
    ]


@pytest.mark.parametrize("compress_level", [6, 0])
def test_identical_expected_alias_counts_once(tmp_path, monkeypatch, capsys, compress_level):
    primary, alias = "g3a_eye_s0262", "g3a-eye-s0262"
    write_frame(tmp_path, primary, 90)
    write_frame(tmp_path, "g3b_eye_s1582", 60)
    for suffix in (".png", "_mask.png"):
        source = tmp_path / f"{primary}{suffix}"
        duplicate = tmp_path / f"{alias}{suffix}"
        with Image.open(source) as image:
            image.save(duplicate, compress_level=compress_level)
        assert (source.read_bytes() == duplicate.read_bytes()) == (compress_level == 6)

    report = run_report(
        monkeypatch, tmp_path / "metrics.json", tmp_path, expected=f"{primary},g3b_eye_s1582",
        require_ratios=True,
    )[str(tmp_path)]

    assert set(report) == {alias, "g3b_eye_s1582", "_summary"}
    summary = report["_summary"]
    assert (summary["frames"], summary["valid_ratio_frames"], summary["ratio_display_median"]) == (2, 2, 2.5)
    assert capsys.readouterr().err == ""


@pytest.mark.parametrize(
    ("encoding", "reverse_ids", "extra_camera"),
    [("bytes", False, False), ("RGBA", True, False), ("bytes", True, True), ("RGBA", False, True)],
)
@pytest.mark.parametrize("shared_mask", [False, True])
def test_required_cameras_cannot_share_a_frame(
    tmp_path, monkeypatch, capsys, encoding, reverse_ids, extra_camera, shared_mask,
):
    clear, overcast = tmp_path / "clear", tmp_path / "overcast"
    first, second, third = "g3a_eye_s0262", "g3b_eye_s1582", "g3c_eye"
    cameras = [first, second]
    for weather, asphalt_levels in ((clear, (90, 60)), (overcast, (120, 90))):
        for camera, asphalt in zip(cameras, asphalt_levels):
            write_frame(weather, camera, asphalt, weather_marker=weather == overcast)
        if not shared_mask:
            path = weather / f"{second}_mask.png"
            with Image.open(path) as source:
                mask = source.copy()
            mask.putpixel((0, 0), (255, 0, 255))
            mask.save(path)
    if extra_camera:
        cameras.append(third)
        write_frame(clear, third, 72)
        write_frame(overcast, third, 100)
    expected = ",".join(reversed(cameras) if reverse_ids else cameras)
    output = tmp_path / "metrics.json"
    control = run_report(monkeypatch, output, clear, overcast, expected=expected, require_ratios=True)
    assert control[str(clear)]["_summary"]["ratio_display_median"] == 2.5
    assert control[str(overcast)]["_summary"]["ratio_display_median"] == (1.8 if extra_camera else 1.75)
    assert all(report["_summary"]["valid_ratio_frames"] == len(cameras) for report in control.values())
    assert capsys.readouterr().err == ""

    for suffix in ((".png", "_mask.png") if shared_mask else (".png",)):
        source = clear / f"{first}{suffix}"
        duplicate = clear / f"{second}{suffix}"
        if encoding == "bytes":
            duplicate.write_bytes(source.read_bytes())
        else:
            with Image.open(source) as image:
                image.convert("RGBA").save(duplicate)
            assert source.read_bytes() != duplicate.read_bytes()

    report = run_report(
        monkeypatch, output, clear, overcast, expected=expected, require_ratios=True, exit_code=1,
    )
    assert report[str(overcast)] == control[str(overcast)]
    if extra_camera:
        assert set(report[str(clear)]) == {third, "_summary"}
        assert report[str(clear)][third] == control[str(clear)][third]
        summary = report[str(clear)]["_summary"]
        assert (summary["frames"], summary["valid_ratio_frames"], summary["ratio_display_median"]) == (1, 1, 2.5)
    else:
        assert report[str(clear)] == {}
    duplicate_kind = "frame-mask pair" if shared_mask else "frame"
    assert capsys.readouterr().err.splitlines() == [
        f"{clear}: duplicate {duplicate_kind} across required cameras: "
        f"{first}: {first}.png + {first}_mask.png; {second}: {second}.png + {second}_mask.png"
    ]


@pytest.mark.parametrize("substitution", ["same-camera", "swapped", "opaque-rgba", "opaque-rgba16", "one-camera"])
def test_weather_frame_collision(tmp_path, monkeypatch, capsys, substitution):
    clear, overcast = tmp_path / "clear", tmp_path / "overcast"
    first, second = "route-s0470", "route-s0783"
    for directory, asphalt_levels in ((clear, (90, 60)), (overcast, (120, 100))):
        for camera, asphalt in zip((first, second), asphalt_levels):
            write_frame(directory, camera, asphalt)

    output = tmp_path / "metrics.json"
    strict = {"expected": f"{first},{second}", "require_ratios": True}
    control = run_report(monkeypatch, output, clear, overcast, **strict)
    assert all(per["_summary"]["valid_ratio_frames"] == 2 for per in control.values())
    assert capsys.readouterr().err == ""

    copies = [(clear, first, overcast, first), (clear, second, overcast, second)]
    if substitution == "swapped":
        copies = [(overcast, first, clear, second), (overcast, second, clear, first)]
    if substitution == "one-camera":
        copies = copies[:1]
    for source_dir, source_id, target_dir, target_id in copies:
        source = source_dir / f"{source_id}.png"
        target = target_dir / f"{target_id}.png"
        if substitution == "opaque-rgba":
            with Image.open(source) as image:
                image.convert("RGBA").save(target)
            assert source.read_bytes() != target.read_bytes()
        elif substitution == "opaque-rgba16":
            with Image.open(source) as image:
                write_rgba16(target, image, 65535)
        else:
            target.write_bytes(source.read_bytes())

    report = run_report(monkeypatch, output, overcast, clear, exit_code=1, **strict)
    errors = capsys.readouterr().err.splitlines()
    assert len(errors) == len(copies)
    for source_dir, source_id, target_dir, target_id in copies:
        source_label = f"{source_dir}: camera {source_id.replace('-', '_')}: {source_id}.png"
        target_label = f"{target_dir}: camera {target_id.replace('-', '_')}: {target_id}.png"
        assert any(source_label in line and target_label in line for line in errors)
        assert report[str(source_dir)][source_id] == report[str(target_dir)][target_id]
    for directory in (clear, overcast):
        per = report[str(directory)]
        assert {first, second} <= per.keys()
        if substitution == "one-camera":
            assert per[second] == control[str(directory)][second]
            assert per["_summary"]["valid_ratio_frames"] == 1
            assert per["_summary"]["ratio_display_median"] == per[second]["ratio_display"]
        else:
            assert "_summary" not in per
        independent = run_report(monkeypatch, output, directory, **strict)
        assert independent[str(directory)]["_summary"]["valid_ratio_frames"] == 2
    loose = run_report(monkeypatch, output, clear, overcast, expected=strict["expected"])
    assert all(per["_summary"]["valid_ratio_frames"] == 2 for per in loose.values())
    assert capsys.readouterr().err == ""


@pytest.mark.parametrize(("expected", "require_ratios"), [("first,second", False), ("first", True)])
@pytest.mark.parametrize("shared_mask", [False, True])
def test_shared_frame_is_allowed_outside_required_ratio_set(
    tmp_path, monkeypatch, capsys, expected, require_ratios, shared_mask,
):
    write_frame(tmp_path, "first", 90)
    write_frame(tmp_path, "second", 90)
    if not shared_mask:
        path = tmp_path / "second_mask.png"
        with Image.open(path) as source:
            mask = source.copy()
        mask.putpixel((0, 0), (255, 0, 255))
        mask.save(path)

    report = run_report(
        monkeypatch, tmp_path / "metrics.json", tmp_path, expected=expected, require_ratios=require_ratios,
    )[str(tmp_path)]

    assert {"first", "second"} <= report.keys()
    assert report["_summary"]["valid_ratio_frames"] == (1 if require_ratios else 2)
    assert capsys.readouterr().err == ""


@pytest.mark.parametrize("extra_count", [0, 1, 3])
def test_required_ratio_summary_uses_only_expected_cameras(tmp_path, monkeypatch, capsys, extra_count):
    clear, overcast = tmp_path / "clear", tmp_path / "overcast"
    expected = "g3a_eye_s0262, g3b-eye-s1582"
    output = tmp_path / "metrics.json"
    for weather, asphalt in ((clear, 90), (overcast, 120)):
        write_frame(weather, "g3a-eye-s0262", asphalt)
        write_frame(weather, "g3b_eye_s1582", asphalt + 10)
    control = run_report(monkeypatch, output, clear, overcast, expected=expected, require_ratios=True)
    for weather in (clear, overcast):
        for index in range(extra_count):
            write_frame(weather, f"extra-{index}", 40, paint=240)

    report = run_report(monkeypatch, output, clear, overcast, expected=expected, require_ratios=True)
    for weather, measurements in report.items():
        assert measurements["_summary"] == control[weather]["_summary"]
        assert measurements["_summary"]["frames"] == 2
        assert len(measurements) == 3 + extra_count
    for camera_list in (None, expected):
        diagnostic = run_report(monkeypatch, output, clear, overcast, expected=camera_list)
        for measurements in diagnostic.values():
            assert measurements["_summary"]["frames"] == 2 + extra_count
            assert measurements["_summary"]["paint_maxch_p99_max"] == (240 if extra_count else 180)
    assert capsys.readouterr().err == ""


def test_strict_report_still_diagnoses_unreadable_extra_camera(tmp_path, monkeypatch, capsys):
    write_frame(tmp_path, "required", 90)
    write_frame(tmp_path, "extra-camera", 40)
    (tmp_path / "extra-camera.png").write_bytes(b"corrupt")

    report = run_report(
        monkeypatch, tmp_path / "metrics.json", tmp_path, expected="required", require_ratios=True, exit_code=1,
    )[str(tmp_path)]

    assert report["_summary"]["frames"] == 1
    assert "camera extra_camera: cannot read frame extra-camera.png" in capsys.readouterr().err


def test_zero_asphalt_keeps_valid_frame_and_next_weather(tmp_path, monkeypatch, capsys):
    clear = tmp_path / "clear"
    overcast = tmp_path / "overcast"
    write_frame(clear, "a_black_asphalt", 0)
    write_frame(clear, "b_valid", 90)
    write_frame(overcast, "valid", 60)

    report = run_report(monkeypatch, tmp_path / "metrics.json", clear, overcast)

    black = report[str(clear)]["a_black_asphalt"]
    assert black["status"] == "zero_asphalt_median"
    assert black["asphalt_median"] == 0
    assert black["paint_median"] == 180
    assert black["ratio_display"] is None
    assert black["ratio_linear"] is None
    assert "zero_asphalt_median" in capsys.readouterr().out
    valid = report[str(clear)]["b_valid"]
    assert valid["ratio_display"] == 2.0
    assert valid["ratio_linear"] == 4.464
    summary = report[str(clear)]["_summary"]
    assert (summary["frames"], summary["valid_ratio_frames"], summary["invalid_ratio_frames"]) == (2, 1, 1)
    assert summary["ratio_display_median"] == summary["ratio_display_min"] == 2.0
    assert summary["asphalt_median_median"] == 45.0
    assert report[str(overcast)]["_summary"]["ratio_display_median"] == 3.0


def test_all_zero_asphalt_has_no_ratio_aggregates(tmp_path, monkeypatch):
    overcast = tmp_path / "overcast"
    write_frame(overcast, "all_black", 0, paint=0)

    report = run_report(monkeypatch, tmp_path / "metrics.json", overcast, expected="all-black")[str(overcast)]

    assert report["all_black"]["ratio_linear"] is None
    summary = report["_summary"]
    assert (summary["frames"], summary["valid_ratio_frames"], summary["invalid_ratio_frames"]) == (1, 0, 1)
    assert summary["ratio_display_median"] is None
    assert summary["ratio_display_min"] is None
    assert summary["paint_median_max"] == 0


@pytest.mark.parametrize("require_ratios", [False, True])
@pytest.mark.parametrize(
    ("failure", "diagnostic"),
    [
        ("missing_mask", "missing mask g3a_eye_s0262_mask.png"),
        ("missing_frame", "missing frame g3a_eye_s0262.png"),
        ("empty_mask", "insufficient sample (paint=0, asphalt=0; need 200 pixels each)"),
        ("wrong_size", "frame and mask dimensions differ"),
        ("no_files", "missing frame g3a_eye_s0262.png and mask g3a_eye_s0262_mask.png"),
    ],
)
def test_expected_camera_is_checked_in_each_directory(
    tmp_path, monkeypatch, capsys, failure, diagnostic, require_ratios,
):
    clear, overcast = tmp_path / "clear", tmp_path / "overcast"
    camera = "g3a_eye_s0262"
    for directory in (clear, overcast):
        write_frame(directory, camera, 90, weather_marker=directory == overcast)
        write_frame(directory, "g3b_eye_s1582", 60, weather_marker=directory == overcast)
    frame = clear / f"{camera}.png"
    mask = clear / f"{camera}_mask.png"
    if failure in ("missing_mask", "no_files"):
        mask.unlink()
    if failure in ("missing_frame", "no_files"):
        frame.unlink()
    if failure == "empty_mask":
        Image.new("RGB", (100, 100)).save(mask)
    if failure == "wrong_size":
        Image.new("RGB", (99, 100)).save(mask)

    report = run_report(
        monkeypatch, tmp_path / "metrics.json", clear, overcast,
        expected="g3a-eye-s0262, g3b_eye_s1582", require_ratios=require_ratios, exit_code=1,
    )
    stderr = capsys.readouterr().err
    assert f"{clear}: camera {camera}:" in stderr
    assert diagnostic in stderr
    assert str(overcast) not in stderr
    assert report[str(clear)]["_summary"]["frames"] == 1
    assert report[str(clear)]["_summary"]["ratio_display_median"] == 3.0
    assert report[str(overcast)]["_summary"]["frames"] == 2
    assert report[str(overcast)]["_summary"]["ratio_display_median"] == 2.5


def test_expected_camera_cannot_pair_files_from_different_aliases(tmp_path, monkeypatch, capsys):
    write_frame(tmp_path, "g3a_eye_s0262", 90)
    mask = tmp_path / "g3a_eye_s0262_mask.png"
    mask.rename(tmp_path / "g3a-eye-s0262_mask.png")

    report = run_report(monkeypatch, tmp_path / "metrics.json", tmp_path, expected="g3a_eye_s0262", exit_code=1)
    assert report[str(tmp_path)] == {}
    stderr = capsys.readouterr().err
    assert "missing frame g3a-eye-s0262.png" in stderr
    assert "missing mask g3a_eye_s0262_mask.png" in stderr


@pytest.mark.parametrize(
    ("clear_asphalt", "valid", "median"), [((90, 60), 2, 2.5), ((0, 60), 1, 3.0), ((0, 0), 0, None)],
)
def test_require_ratios_checks_each_expected_camera_in_each_weather(
    tmp_path, monkeypatch, capsys, clear_asphalt, valid, median,
):
    clear, overcast = tmp_path / "clear", tmp_path / "overcast"
    cameras = ("g3a_eye_s0262", "g3b_eye_s1582")
    for camera, clear_level, overcast_level in zip(cameras, clear_asphalt, (120, 90)):
        write_frame(clear, camera, clear_level)
        write_frame(overcast, camera, overcast_level, weather_marker=True)
    output = tmp_path / "metrics.json"
    expected = ",".join(cameras)
    diagnostic_report = run_report(monkeypatch, output, clear, overcast, expected=expected)
    assert capsys.readouterr().err == ""
    report = run_report(
        monkeypatch, output, clear, overcast, expected=expected, require_ratios=True, exit_code=int(valid < 2),
    )

    for weather, measurements in report.items():
        for camera in cameras:
            assert measurements[camera] == diagnostic_report[weather][camera]
    clear_summary = report[str(clear)].get("_summary")
    if valid:
        assert (clear_summary["frames"], clear_summary["valid_ratio_frames"], clear_summary["invalid_ratio_frames"]) == (
            valid, valid, 0,
        )
        assert clear_summary["ratio_display_median"] == median
    else:
        assert clear_summary is None
    assert report[str(overcast)]["_summary"]["valid_ratio_frames"] == 2
    assert report[str(overcast)]["_summary"]["ratio_display_median"] == 1.75
    assert capsys.readouterr().err.splitlines() == [
        f"{clear}: camera {camera}: {camera}.png + {camera}_mask.png: zero_asphalt_median"
        for camera, level in zip(cameras, clear_asphalt) if level == 0
    ]


@pytest.mark.parametrize("require_ratios", [False, True])
def test_expected_alias_with_ratio_can_replace_zero_asphalt(tmp_path, monkeypatch, capsys, require_ratios):
    write_frame(tmp_path, "g3a-eye-s0262", 0)
    write_frame(tmp_path, "g3a_eye_s0262", 90)
    write_frame(tmp_path, "extra", 0)

    report = run_report(
        monkeypatch, tmp_path / "metrics.json", tmp_path, expected="g3a_eye_s0262", require_ratios=require_ratios,
    )[str(tmp_path)]

    selected = "g3a_eye_s0262" if require_ratios else "g3a-eye-s0262"
    assert set(report) == {selected, "extra", "_summary"}
    assert report[selected]["ratio_display"] == (2.0 if require_ratios else None)
    assert report["extra"]["status"] == "zero_asphalt_median"
    assert report["_summary"]["frames"] == (1 if require_ratios else 2)
    assert report["_summary"]["valid_ratio_frames"] == int(require_ratios)
    assert capsys.readouterr().err == ""


def test_require_ratios_requires_expected_ids(tmp_path, monkeypatch, capsys):
    output = tmp_path / "metrics.json"
    monkeypatch.setattr(sys, "argv", [str(SCRIPT), str(tmp_path), "--require-ratios", "--json", str(output)])

    with pytest.raises(SystemExit) as exc:
        runpy.run_path(str(SCRIPT), run_name="__main__")

    assert exc.value.code == 2
    assert "--require-ratios requires --expect-cameras" in capsys.readouterr().err
    assert not output.exists()


@pytest.mark.parametrize(
    ("encoding", "changed_weathers"),
    [
        ("RGB", (0, 1)),
        (255, (0, 1)),
        (0, (0, 1)),
        (254, (0, 1)),
        ("tRNS", (0, 1)),
        ("unused tRNS", (0, 1)),
        (0, (0,)),
        (254, (1,)),
    ],
)
def test_require_ratios_rejects_transparent_masks(tmp_path, monkeypatch, capsys, encoding, changed_weathers):
    weathers = (tmp_path / "clear", tmp_path / "overcast")
    camera, control = "g3a_eye_s0262", "g3b_eye_s1582"
    expected = f"{camera},{control}"
    has_transparency = encoding in (0, 254, "tRNS")
    diagnostics = []
    for index, (weather, asphalt, control_asphalt) in enumerate(zip(weathers, (90, 120), (60, 90))):
        write_frame(weather, camera, asphalt)
        write_frame(weather, control, control_asphalt, weather_marker=index == 1)
        if index not in changed_weathers:
            continue
        path = weather / f"{camera}_mask.png"
        with Image.open(path) as source:
            mask = source.copy()
        if isinstance(encoding, int):
            alpha = Image.new("L", mask.size, 255)
            ImageDraw.Draw(alpha).rectangle((35, 54, 64, 82), fill=encoding)
            mask.putalpha(alpha)
            mask.save(path)
        elif encoding == "tRNS":
            mask.save(path, transparency=(255, 0, 255))
        elif encoding == "unused tRNS":
            mask.save(path, transparency=(0, 255, 0))
        if has_transparency:
            diagnostics.append(f"{weather}: camera {camera}: mask {path.name} must be fully opaque")

    output = tmp_path / "metrics.json"
    exploratory = run_report(monkeypatch, output, *weathers, expected=expected)
    assert capsys.readouterr().err == ""
    accepted = run_report(
        monkeypatch, output, *weathers, expected=expected, require_ratios=True, exit_code=int(bool(diagnostics)),
    )
    assert capsys.readouterr().err.splitlines() == diagnostics
    for index, (weather, control_ratio, full_median) in enumerate(zip(weathers, (3.0, 2.0), (2.5, 1.75))):
        original, measured = exploratory[str(weather)], accepted[str(weather)]
        assert original["_summary"]["valid_ratio_frames"] == 2
        assert original["_summary"]["ratio_display_median"] == full_median
        if has_transparency and index in changed_weathers:
            assert set(measured) == {control, "_summary"}
            assert measured[control] == original[control]
            assert measured["_summary"]["valid_ratio_frames"] == 1
            assert measured["_summary"]["ratio_display_median"] == control_ratio
        else:
            assert measured == original


def write_rgba16(path, frame, alpha, low_bit=0):
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    width, height = frame.size
    header = struct.pack(">IIBBBBB", width, height, 16, 6, 0, 0, 0)
    samples = bytearray()
    for y in range(height):
        samples.append(0)  # PNG filter None
        for x in range(width):
            rgb = tuple(value * 257 for value in frame.getpixel((x, y)))
            if low_bit and (x, y) == (0, 0):
                rgb = (rgb[0] + low_bit, *rgb[1:])
            samples.extend(struct.pack(">4H", *rgb, alpha if (x, y) == (0, 0) else 65535))
    path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header)
                     + chunk(b"IDAT", zlib.compress(samples)) + chunk(b"IEND", b""))


def test_l16_frame_rounds_to_nearest_rgb8_sample(tmp_path):
    native = np.array([[0, 128, 129, 385, 386, 65406, 65407, 65535]], dtype=np.uint16)
    path = tmp_path / "gray.png"
    Image.fromarray(native).save(path)

    read_rgb = runpy.run_path(str(SCRIPT))["read_rgb"]
    frame, _ = read_rgb(path, "frame")

    assert np.asarray(frame).tolist() == [[[value] * 3 for value in (0, 0, 1, 1, 2, 254, 255, 255)]]


@pytest.mark.parametrize("require_ratios", [False, True])
def test_l16_frame_matches_rgb8_contrast_in_both_weathers(tmp_path, monkeypatch, capsys, require_ratios):
    clear, overcast = tmp_path / "clear", tmp_path / "overcast"
    output = tmp_path / "metrics.json"
    for directory, asphalt in ((clear, 90), (overcast, 80)):
        write_frame(directory, "primary", asphalt, paint=2 * asphalt)
        write_frame(directory, "control", asphalt, paint=2 * asphalt - 20)

    options = dict(expected="primary,control", require_ratios=require_ratios)
    baseline = run_report(monkeypatch, output, clear, overcast, **options)
    for directory in (clear, overcast):
        path = directory / "primary.png"
        with Image.open(path) as frame:
            native = np.asarray(frame.convert("L"), dtype=np.uint16) * 257
        Image.fromarray(native).save(path)

    assert run_report(monkeypatch, output, clear, overcast, **options) == baseline
    assert all(rows["primary"]["ratio_display"] == 2 for rows in baseline.values())
    assert all(rows["_summary"]["valid_ratio_frames"] == 2 for rows in baseline.values())
    assert capsys.readouterr().err == ""


@pytest.mark.parametrize("case", ["matching-alias", "conflict", "duplicate", "transparency"])
def test_l16_frame_keeps_native_checks(tmp_path, monkeypatch, capsys, case):
    first = "road-eye"
    second = "road_eye"
    expected = "road_eye,control"
    if case == "duplicate":
        second = "another"
        expected = "road_eye,another,control"
    write_frame(tmp_path, "control", 80)
    write_frame(tmp_path, first, 90)
    write_frame(tmp_path, second, 90)
    path = tmp_path / f"{second}.png"
    with Image.open(path) as frame:
        native = np.asarray(frame.convert("L"), dtype=np.uint16) * 257
    if case in ("conflict", "transparency"):
        native[0, 0] += 1
    # The key targets only the sample that shares an RGB8 value with the rest of the asphalt.
    options = {"transparency": int(native[0, 0])} if case == "transparency" else {}
    Image.fromarray(native).save(path, **options)

    report = run_report(
        monkeypatch, tmp_path / "metrics.json", tmp_path, expected=expected, require_ratios=True,
        exit_code=int(case != "matching-alias"),
    )[str(tmp_path)]
    stderr = capsys.readouterr().err
    if case == "matching-alias":
        assert stderr == ""
    elif case == "conflict":
        assert "conflicting alias pairs" in stderr
    elif case == "duplicate":
        assert "duplicate frame-mask pair across required cameras" in stderr
    else:
        assert f"frame {second}.png must be fully opaque" in stderr
    assert report["control"]["ratio_display"] == 2.25
    assert report["_summary"]["valid_ratio_frames"] == (1 if case in ("conflict", "duplicate") else 2)


@pytest.mark.parametrize("low_bit", [0, 1])
@pytest.mark.parametrize("mixed_depth", [False, True])
def test_required_frame_identity_uses_native_rgb16(tmp_path, monkeypatch, capsys, low_bit, mixed_depth):
    for camera in ("first", "second"):
        write_frame(tmp_path, camera, 90)
        if mixed_depth and camera == "first":
            continue
        path = tmp_path / f"{camera}.png"
        with Image.open(path) as source:
            frame = source.copy()
        write_rgba16(path, frame, 65535, low_bit=low_bit if camera == "second" else 0)

    report = run_report(
        monkeypatch, tmp_path / "metrics.json", tmp_path, expected="first,second", require_ratios=True,
        exit_code=int(low_bit == 0),
    )[str(tmp_path)]

    if low_bit:
        assert report["_summary"]["valid_ratio_frames"] == 2
        assert capsys.readouterr().err == ""
    else:
        assert report == {}
        assert "duplicate frame-mask pair across required cameras" in capsys.readouterr().err


@pytest.mark.parametrize("variant", ["low-bit-first", "low-bit-second", "matching-16", "mixed-depth"])
def test_required_alias_mask_identity_uses_native_rgb16(tmp_path, monkeypatch, capsys, variant):
    first, second, control = "g3a-eye-s0262", "g3a_eye_s0262", "g3b_eye_s1582"
    clear, overcast = tmp_path / "clear", tmp_path / "overcast"
    expected = f"{second},{control}"
    output = tmp_path / "metrics.json"
    for directory, asphalt in ((clear, 90), (overcast, 120)):
        for camera in (first, second, control):
            write_frame(directory, camera, asphalt, paint=210 if camera == control else 180)

    baseline = run_report(monkeypatch, output, clear, overcast, expected=expected, require_ratios=True)
    capsys.readouterr()

    for directory in (clear, overcast):
        for camera, position in ((first, "first"), (second, "second")):
            if variant == "mixed-depth" and camera == first:
                continue
            path = directory / f"{camera}_mask.png"
            with Image.open(path) as source:
                mask = source.copy()
            low_bit = int(variant in ("matching-16", f"low-bit-{position}"))
            write_rgba16(path, mask, 65535, low_bit=low_bit)

    conflict = variant.startswith("low-bit")
    report = run_report(
        monkeypatch, output, clear, overcast, expected=expected, require_ratios=True, exit_code=int(conflict),
    )
    stderr = capsys.readouterr().err
    if not conflict:
        assert stderr == ""
        assert report == baseline
        assert all(measured["_summary"]["valid_ratio_frames"] == 2 for measured in report.values())
        return

    assert stderr.splitlines() == [
        f"{directory}: camera {second}: conflicting alias pairs: "
        f"{first}.png + {first}_mask.png vs {second}.png + {second}_mask.png"
        for directory in (clear, overcast)
    ]
    for directory, measured in report.items():
        assert set(measured) == {control, "_summary"}
        assert measured[control] == baseline[directory][control]
        assert measured["_summary"]["valid_ratio_frames"] == 1
        assert measured["_summary"]["ratio_display_median"] == measured[control]["ratio_display"]


@pytest.mark.parametrize(
    ("encoding", "rejected"),
    [("RGB", False), ("RGBA", False), (0, True), (128, True), ("single-pixel", True),
     (65534, True), (65535, False), ("used-tRNS", True), ("unused-tRNS", False)],
)
def test_require_ratios_checks_native_frame_opacity(tmp_path, monkeypatch, capsys, encoding, rejected):
    clear, overcast = tmp_path / "clear", tmp_path / "overcast"
    camera, control = "g3a-eye-s0262", "g3b_eye_s1582"
    expected = f"{camera},{control}"
    output = tmp_path / "metrics.json"
    for directory, asphalt in ((clear, 90), (overcast, 120)):
        write_frame(directory, camera, asphalt)
        write_frame(directory, control, asphalt - 30, weather_marker=directory == overcast)

    baseline = run_report(monkeypatch, output, clear, overcast, expected=expected, require_ratios=True)
    assert capsys.readouterr().err == ""
    for directory in (clear, overcast):
        path = directory / f"{camera}.png"
        with Image.open(path) as source:
            frame = source.copy()
        if encoding in (65534, 65535):
            write_rgba16(path, frame, encoding)
        elif encoding in ("used-tRNS", "unused-tRNS"):
            color_key = frame.getpixel((0, 0)) if encoding == "used-tRNS" else (0, 255, 0)
            frame.save(path, transparency=color_key)
        elif encoding != "RGB":
            rgba = frame.convert("RGBA")
            if encoding == "single-pixel":
                rgba.putpixel((0, 0), (*frame.getpixel((0, 0)), 254))
            else:
                rgba.putalpha(255 if encoding == "RGBA" else encoding)
            rgba.save(path)

    exploratory = run_report(monkeypatch, output, clear, overcast, expected=expected)
    assert exploratory == baseline
    assert capsys.readouterr().err == ""
    actual = run_report(
        monkeypatch, output, clear, overcast, expected=expected, require_ratios=True, exit_code=int(rejected),
    )
    messages = capsys.readouterr()
    if rejected:
        assert messages.err.splitlines() == [
            f"{directory}: camera g3a_eye_s0262: frame {camera}.png must be fully opaque"
            for directory in (clear, overcast)
        ]
        assert camera not in messages.out
        assert control in messages.out
        for directory in (clear, overcast):
            measured = actual[str(directory)]
            assert set(measured) == {control, "_summary"}
            assert measured[control] == baseline[str(directory)][control]
            assert measured["_summary"]["valid_ratio_frames"] == 1
            assert measured["_summary"]["ratio_display_median"] == measured[control]["ratio_display"]
    else:
        assert messages.err == ""
        assert actual == baseline


@pytest.mark.parametrize("role", ["frame", "mask"])
@pytest.mark.parametrize("transparent", ["g3a-eye-s0262", "g3a_eye_s0262"])
def test_transparent_alias_does_not_hide_opaque_camera(tmp_path, monkeypatch, capsys, transparent, role):
    aliases = ("g3a-eye-s0262", "g3a_eye_s0262")
    valid = aliases[1] if transparent == aliases[0] else aliases[0]
    for alias in aliases:
        write_frame(tmp_path, alias, 90)
    suffix = "_mask" if role == "mask" else ""
    path = tmp_path / f"{transparent}{suffix}.png"
    with Image.open(path) as source:
        image = source.convert("RGBA")
    image.putpixel((0, 0), (*image.getpixel((0, 0))[:3], 254))
    image.save(path)

    report = run_report(
        monkeypatch, tmp_path / "metrics.json", tmp_path,
        expected="g3a_eye_s0262", require_ratios=True, exit_code=1,
    )[str(tmp_path)]

    assert set(report) == {valid, "_summary"}
    assert report["_summary"]["valid_ratio_frames"] == 1
    assert report[valid]["ratio_display"] == 2.0
    assert capsys.readouterr().err.splitlines() == [
        f"{tmp_path}: camera g3a_eye_s0262: {role} {path.name} must be fully opaque",
    ]
