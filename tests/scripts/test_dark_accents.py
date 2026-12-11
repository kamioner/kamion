import json
import runpy
import struct
import subprocess
import sys
import warnings
import zlib
from pathlib import Path

import pytest
from PIL import Image


SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "dark-accents.py"


def reject_nonfinite(value):
    pytest.fail(f"Invalid JSON constant: {value}")


@pytest.mark.parametrize(
    "native,gray", [(0, 0), (128, 0), (129, 1), (65406, 254), (65407, 255), (65535, 255)]
)
def test_gray16_samples_round_to_rgb8(tmp_path, native, gray):
    baseline, candidate = (tmp_path / name for name in ("baseline", "candidate"))
    baseline.mkdir()
    candidate.mkdir()
    Image.new("RGB", (1100, 2), (gray,) * 3).save(baseline / "edge.png")
    Image.new("I;16", (1100, 2), native).save(candidate / "edge.png")

    set_stats = runpy.run_path(str(SCRIPT))["set_stats"]
    expected = set_stats(baseline)
    assert expected["n"] == 1
    expected["dir"] = str(candidate)
    assert set_stats(candidate) == expected


def test_report_includes_empty_sets_and_preserves_world_metrics(tmp_path, monkeypatch, capsys):
    empty, cab_only, mixed = (tmp_path / name for name in ("empty", "cab_only", "mixed"))
    for folder in (empty, cab_only, mixed):
        folder.mkdir()

    excluded = Image.new("RGB", (32, 32), "white")
    excluded.save(cab_only / "cab-driver.png")
    for name in ("cab-driver", "truck-rear", "hedge_close", "road_mask", "world-envcube"):
        excluded.save(mixed / f"{name}.png")
    Image.new("RGB", (32, 32), (64, 64, 64)).save(mixed / "road.png")

    output = tmp_path / "report.json"
    monkeypatch.setattr(sys, "argv", list(map(str, [SCRIPT, empty, cab_only, mixed, "--json", output])))
    with warnings.catch_warnings():
        warnings.simplefilter("error", RuntimeWarning)
        runpy.run_path(str(SCRIPT), run_name="__main__")

    report = json.loads(output.read_text(encoding="utf-8"), parse_constant=reject_nonfinite)
    stdout = capsys.readouterr().out
    for folder, row in zip((empty, cab_only), report[:2], strict=True):
        assert row == {
            "dir": str(folder), "n": 0, "frames": {},
            "mean": {"p05": None, "p10": None, "p50": None, "lt28": None, "sat50": None,
                     "grass_sat": None, "grass_frames": 0},
            "p50_min": None, "p50_max": None,
        }
        assert f"{folder}: n=0 (no eligible world camera frames)" in stdout

    world = report[2]
    assert world["n"] == 1
    assert list(world["frames"]) == ["road"]
    assert world["mean"] == {
        "p05": 25.1, "p10": 25.1, "p50": 25.1, "lt28": 100.0,
        "sat50": 0.0, "grass_sat": None, "grass_frames": 0,
    }
    assert world["p50_min"] == world["p50_max"] == 25.1
    assert f"{mixed}: n=1 mean" in stdout


def test_report_preserves_luminance_and_grass_sampling_in_mixed_set(tmp_path, monkeypatch):
    frames = tmp_path / "frames"
    frames.mkdir()
    gray, green = (64, 64, 64), (32, 160, 32)
    Image.new("RGB", (64, 64), gray).save(frames / "gray.png")
    Image.new("RGB", (64, 64), green).save(frames / "green.png")
    for count in (400, 401):
        image = Image.new("RGB", (200, 110), gray)
        for i in range(count):
            image.putpixel((i % image.width, 60 + i // image.width), green)
        image.save(frames / f"grass-{count}.png")

    output = tmp_path / "report.json"
    monkeypatch.setattr(sys, "argv", list(map(str, [SCRIPT, frames, "--json", output])))
    runpy.run_path(str(SCRIPT), run_name="__main__")

    [report] = json.loads(output.read_text(encoding="utf-8"), parse_constant=reject_nonfinite)
    assert report["n"] == 4
    gray_frame = report["frames"]["gray"]
    assert gray_frame["grass_sat"] is None
    assert gray_frame["grass_px"] == 0.0
    assert gray_frame["p05"] == gray_frame["p10"] == gray_frame["p50"] == 25.1
    green_frame = report["frames"]["green"]
    assert green_frame["grass_sat"] == 80.0
    assert green_frame["grass_px"] == 56.25
    assert green_frame["p05"] == green_frame["p10"] == green_frame["p50"] == 48.45
    assert report["frames"]["grass-400"]["grass_sat"] is None
    assert report["frames"]["grass-401"]["grass_sat"] == 80.0
    assert report["frames"]["grass-401"]["grass_px"] == 1.82
    assert report["mean"]["grass_sat"] == 80.0
    assert report["mean"]["grass_frames"] == 1


@pytest.mark.parametrize(
    "baseline_ids,candidate_ids,status,shared,baseline_only,candidate_only",
    [
        ("abc", "abc", "matched", ["a", "b", "c"], [], []),
        ("ab", "bc", "partial", ["b"], ["a"], ["c"]),
        ("bc", "ab", "partial", ["b"], ["c"], ["a"]),
        ("a", "bc", "no_overlap", [], ["a"], ["b", "c"]),
        ("", "bc", "no_overlap", [], [], ["b", "c"]),
        ("", "", "empty", [], [], []),
    ],
)
def test_compare_grass_uses_actual_aggregate_members(
    tmp_path, baseline_ids, candidate_ids, status, shared, baseline_only, candidate_only,
):
    baseline, candidate = tmp_path / "baseline", tmp_path / "candidate"
    # 440 pixels are exactly 2%; 441 are above 2% but also display as 2.00.
    for folder, eligible, green in (
        (baseline, baseline_ids, (40, 160, 40)),
        (candidate, candidate_ids, (60, 160, 60)),
    ):
        folder.mkdir()
        for camera_id, gray in zip("abcd", (64, 80, 96, 112), strict=True):
            image = Image.new("RGB", (200, 110), (gray,) * 3)
            for i in range(441 if camera_id in eligible else 440):
                image.putpixel((i % 200, 60 + i // 200), green)
            image.save(folder / f"{camera_id}.png")

    output = tmp_path / "report.json"
    result = subprocess.run(
        [sys.executable, str(SCRIPT), "--compare", str(baseline), str(candidate), "--json", str(output)],
        capture_output=True, text=True, check=True,
    )
    report = json.loads(output.read_text(encoding="utf-8"), parse_constant=reject_nonfinite)
    assert result.stderr == ""
    assert report["comparison"]["status"] == "complete"
    assert report["grass_comparison"] == {
        "status": status, "shared_ids": shared, "baseline_only_ids": baseline_only,
        "candidate_only_ids": candidate_only, "shared_count": len(shared),
        "baseline_mean_sat": 75.0 if shared else None,
        "candidate_mean_sat": 62.5 if shared else None,
    }
    assert f"D38 grass coverage {status}: {len(shared)} shared" in result.stdout
    for row, eligible, saturation in zip(report["sets"], (baseline_ids, candidate_ids), (75.0, 62.5), strict=True):
        assert row["n"] == 4
        assert row["mean"]["grass_frames"] == len(eligible)
        assert row["mean"]["grass_sat"] == (saturation if eligible else None)
        assert all(frame["grass_px"] == 2.0 and frame["grass_sat"] == saturation for frame in row["frames"].values())


def test_report_excludes_vehicle_cameras_from_world_aggregates(tmp_path):
    set_stats = runpy.run_path(str(SCRIPT))["set_stats"]
    world, mixed, vehicles = (tmp_path / name for name in ("world", "mixed", "vehicles"))
    for folder in (world, mixed, vehicles):
        folder.mkdir()

    gray = Image.new("RGB", (32, 32), (64, 64, 64))
    for name in ("route-approach", "edge-bridge", "bokiny-cab-east", "chaseway"):
        for folder in (world, mixed):
            gray.save(folder / f"{name}.png")
    black = Image.new("RGB", (32, 32), "black")
    for name in ("chase", "chase-hud", "lamp-trailer", "plate-trailer", "trailer-side"):
        for folder in (mixed, vehicles):
            black.save(folder / f"{name}.png")

    world_report, mixed_report, vehicles_report = map(set_stats, (world, mixed, vehicles))
    assert mixed_report == world_report | {"dir": str(mixed)}
    assert mixed_report["n"] == 4
    assert set(mixed_report["frames"]) == {"route-approach", "edge-bridge", "bokiny-cab-east", "chaseway"}
    assert mixed_report["mean"]["p10"] == 25.1
    assert all(frame["grass_sat"] is None for frame in mixed_report["frames"].values())
    assert vehicles_report == {
        "dir": str(vehicles), "n": 0, "frames": {},
        "mean": {"p05": None, "p10": None, "p50": None, "lt28": None, "sat50": None,
                 "grass_sat": None, "grass_frames": 0},
        "p50_min": None, "p50_max": None,
    }


@pytest.mark.parametrize("names", [
    ("mirror_L.png", "mirror_R.png"),
    ("MiRrOr_l.png", "MIRROR_r.PNG" if sys.platform == "win32" else "MIRROR_r.png"),
], ids=["canonical", "mixed-case"])
@pytest.mark.parametrize("corrupt", [False, True], ids=["valid", "corrupt"])
def test_mirror_dumps_are_excluded_from_all_measurements(tmp_path, monkeypatch, capsys, names, corrupt):
    clean, mixed, mirrors = (tmp_path / name for name in ("clean", "mixed", "mirrors"))
    for folder in (clean, mixed, mirrors):
        folder.mkdir()
    for folder in (clean, mixed):
        Image.new("RGB", (32, 32), "gray").save(folder / "road.png")
        Image.new("RGB", (32, 32), "green").save(folder / "mirror_L-detail.png")
    for folder in (mixed, mirrors):
        for name, color in zip(names, ("black", "white"), strict=True):
            if corrupt:
                (folder / name).write_bytes(b"invalid")
            else:
                Image.new("RGB", (12, 24), color).save(folder / name)

    output = tmp_path / "report.json"

    def measure(*args, expected_code=0):
        monkeypatch.setattr(sys, "argv", list(map(str, [SCRIPT, *args, "--json", output])))
        if expected_code:
            with pytest.raises(SystemExit) as exc:
                runpy.run_path(str(SCRIPT), run_name="__main__")
            assert exc.value.code == expected_code
        else:
            runpy.run_path(str(SCRIPT), run_name="__main__")
        stderr = capsys.readouterr().err
        assert all(name not in stderr for name in names)
        if expected_code == 0:
            assert stderr == ""
        return json.loads(output.read_text(encoding="utf-8"), parse_constant=reject_nonfinite)

    control, mixed_result, empty = measure(clean, mixed, mirrors)
    assert control["n"] == 2
    assert set(control["frames"]) == {"road", "mirror_L-detail"}
    assert mixed_result == control | {"dir": str(mixed)}
    assert empty["n"] == 0 and empty["frames"] == {}
    assert "errors" not in empty

    control_comparison = measure("--compare", clean, clean)
    assert control_comparison["comparison"]["status"] == "complete"
    for baseline, candidate in ((mixed, mixed), (clean, mixed), (mixed, clean)):
        report = measure("--compare", baseline, candidate)
        assert report["comparison"] == control_comparison["comparison"]
        assert report["sets"] == [control | {"dir": str(folder)} for folder in (baseline, candidate)]

    report = measure("--compare", mirrors, mirrors, expected_code=2)
    assert report["comparison"] == {
        "status": "incomplete", "missing_ids": [], "extra_ids": [],
        "empty_dirs": [str(mirrors), str(mirrors)], "dimension_mismatches": [],
        "cross_directory_pixel_collisions": [],
    }
    assert report["sets"] == [empty, empty]


def test_cli_measures_both_sets_with_an_unreadable_png(tmp_path):
    clear, overcast = (tmp_path / name for name in ("clear", "overcast"))
    clear.mkdir()
    overcast.mkdir()
    for folder, name, gray in ((clear, "edge-a", 64), (clear, "edge-b", 128), (overcast, "edge-c", 96)):
        Image.new("RGB", (192, 108), (gray,) * 3).save(folder / f"{name}.png")
    (clear / "cab-broken.png").write_bytes(b"invalid")
    output = tmp_path / "report.json"

    def measure(*args):
        return subprocess.run(
            [sys.executable, "-X", "utf8", "-B", str(SCRIPT), *map(str, args)],
            capture_output=True, encoding="utf-8", check=False,
        )

    control = measure(clear, overcast, "--json", output)
    assert control.returncode == 0
    assert control.stderr == ""
    original = output.read_bytes()
    clear_control, overcast_control = json.loads(original, parse_constant=reject_nonfinite)
    broken = clear / "edge-a.png"
    broken.write_bytes(broken.read_bytes()[:24])
    for dirs in ((clear, overcast), (overcast, clear)):
        result = measure(*dirs, "--json", output)
        assert result.returncode == 2
        assert f"{clear}: edge-a.png: OSError:" in result.stderr
        assert "Traceback" not in result.stderr
        assert "cab-broken" not in result.stderr
        assert len(result.stdout.splitlines()) == 2
        assert f"{clear}: n=1/2 (partial)" in result.stdout
        assert f"{overcast}: n=1 mean" in result.stdout
        assert output.read_bytes() != original
        rows = json.loads(output.read_bytes(), parse_constant=reject_nonfinite)
        assert [row["dir"] for row in rows] == list(map(str, dirs))
        by_dir = {row["dir"]: row for row in rows}
        partial = by_dir[str(clear)]
        assert partial["status"] == "partial"
        assert len(partial["errors"]) == 1
        [error] = partial["errors"]
        assert error["camera_id"] == "edge-a"
        assert error["reason"].startswith("OSError: ")
        assert partial["n"] == 1
        assert partial["frames"] == {"edge-b": clear_control["frames"]["edge-b"]}
        assert partial["mean"]["p10"] == 50.20
        assert by_dir[str(overcast)] == overcast_control
        assert overcast_control["mean"]["p10"] == 37.65
        before_text_only = output.read_bytes()
        text_only = measure(*dirs)
        assert (text_only.returncode, text_only.stdout, text_only.stderr) == (
            result.returncode, result.stdout, result.stderr,
        )
        assert output.read_bytes() == before_text_only


def test_all_unreadable_frames_preserve_empty_metrics(tmp_path):
    set_stats = runpy.run_path(str(SCRIPT))["set_stats"]
    empty = set_stats(tmp_path)
    broken = tmp_path / "road.png"
    Image.new("RGB", (192, 108), "gray").save(broken)
    broken.write_bytes(broken.read_bytes()[:150])

    report = set_stats(tmp_path)

    assert report.pop("status") == "partial"
    [error] = report.pop("errors")
    assert error["camera_id"] == "road"
    assert "truncated" in error["reason"]
    assert report == empty


@pytest.mark.parametrize(
    "baseline_ids,candidate_ids,missing,extra,empty_dirs,broken",
    [
        pytest.param(("a", "b"), ("a", "b"), [], [], [], (), id="matching"),
        pytest.param(("a", "b"), ("a", "c"), ["b"], ["c"], [], (), id="swapped"),
        pytest.param(("a",), (), ["a"], [], ["candidate"], (), id="empty-candidate"),
        pytest.param((), (), [], [], ["baseline", "candidate"], (), id="both-empty"),
        pytest.param(("a", "b"), ("a",), ["b"], [], [], ("candidate",), id="unreadable"),
        pytest.param(("a",), ("a",), [], [], [], ("baseline", "candidate"), id="both-unreadable"),
    ],
)
def test_compare_measured_camera_ids(
    tmp_path, baseline_ids, candidate_ids, missing, extra, empty_dirs, broken,
):
    baseline, candidate = (tmp_path / name for name in ("baseline", "candidate"))
    for folder, ids in ((baseline, baseline_ids), (candidate, candidate_ids)):
        folder.mkdir()
        for camera_id in ids:
            gray = 64 + ord(camera_id) - ord("a")
            image = Image.new("RGB", (32, 32), (gray,) * 3)
            image.save(folder / f"{camera_id}.png")
        if folder.name in broken:
            (folder / "b.png").write_bytes(b"invalid")
    (candidate / "cab-invalid.png").write_bytes(b"invalid")
    Image.new("RGB", (32, 32), (64, 64, 64)).save(baseline / "preview_mask.png")

    output = tmp_path / "report.json"
    result = subprocess.run(
        [sys.executable, "-X", "utf8", "-B", str(SCRIPT), "--compare",
         str(baseline), str(candidate), "--json", str(output)],
        capture_output=True, encoding="utf-8", check=False,
    )
    incomplete = bool(missing or extra or empty_dirs or broken)
    status = "incomplete" if incomplete else "complete"
    assert result.returncode == (2 if incomplete else 0)
    report = json.loads(output.read_text(encoding="utf-8"), parse_constant=reject_nonfinite)
    assert report["comparison"] == {
        "status": status, "missing_ids": missing, "extra_ids": extra,
        "empty_dirs": [str(tmp_path / name) for name in empty_dirs],
        "dimension_mismatches": [], "cross_directory_pixel_collisions": [],
    }
    summary = result.stderr if incomplete else result.stdout
    assert f"Comparison {status}: baseline {baseline}, candidate {candidate}" in summary
    if incomplete:
        assert f"missing IDs in candidate: {', '.join(missing) or '(none)'}" in result.stderr
        assert f"extra IDs in candidate: {', '.join(extra) or '(none)'}" in result.stderr
    else:
        assert result.stderr == ""

    for row, folder, ids in zip(report["sets"], (baseline, candidate), (baseline_ids, candidate_ids), strict=True):
        assert row["dir"] == str(folder)
        assert list(row["frames"]) == list(ids)
        assert row["n"] == len(ids)
        expected = round(sum((64 + ord(i) - ord("a")) * 100 / 255 for i in ids) / len(ids), 2) if ids else None
        assert row["mean"]["p10"] == row["mean"]["p50"] == expected
        if folder.name in broken:
            assert row["status"] == "partial"
            assert [error["camera_id"] for error in row["errors"]] == ["b"]
            assert f"{folder}: b.png:" in result.stderr
    assert "cab-invalid" not in result.stderr


@pytest.mark.parametrize("side", ["baseline", "candidate"])
@pytest.mark.parametrize(
    "chunk,reason",
    [(None, "missing PNG IEND chunk"), (b"IEND", "PNG IEND chunk CRC mismatch"),
     (b"IDAT", "PNG IDAT chunk CRC mismatch")],
    ids=["missing-IEND", "bad-IEND-CRC", "bad-IDAT-CRC"],
)
def test_compare_rejects_decodable_png_with_invalid_structure(tmp_path, side, chunk, reason):
    baseline, candidate = (tmp_path / name for name in ("baseline", "candidate"))
    for folder in (baseline, candidate):
        folder.mkdir()
        Image.new("RGB", (32, 32), "white").save(folder / "edge-a.png")
        Image.new("RGB", (32, 32), "black").save(folder / "edge-b.png")

    affected = tmp_path / side
    broken = affected / "edge-a.png"
    png = bytearray(broken.read_bytes())
    if chunk is None:
        assert png[-8:-4] == b"IEND"
        del png[-12:]
    else:
        offset = 8
        while offset < len(png):
            length, kind = struct.unpack_from(">I4s", png, offset)
            crc_offset = offset + 8 + length
            if kind == chunk:
                png[crc_offset] ^= 1
                break
            offset = crc_offset + 4
        else:
            pytest.fail(f"Missing fixture chunk {chunk!r}")
    broken.write_bytes(png)

    output = tmp_path / "report.json"
    command = [sys.executable, "-X", "utf8", "-B", str(SCRIPT), str(baseline), str(candidate),
               "--json", str(output)]
    measured = subprocess.run(command, capture_output=True, encoding="utf-8", check=False)
    assert measured.returncode == 0
    assert measured.stderr == ""
    sets = json.loads(output.read_bytes(), parse_constant=reject_nonfinite)
    assert sets[0]["frames"] == sets[1]["frames"]
    assert [row["n"] for row in sets] == [2, 2]

    compared = subprocess.run([*command, "--compare"], capture_output=True, encoding="utf-8", check=False)
    assert compared.returncode == 2
    assert f"{affected}: edge-a.png: ValueError: {reason}" in compared.stderr
    assert f"{affected}: n=1/2 (partial)" in compared.stdout
    report = json.loads(output.read_bytes(), parse_constant=reject_nonfinite)
    assert report["comparison"]["status"] == "incomplete"
    affected_index = 0 if side == "baseline" else 1
    partial = report["sets"][affected_index]
    assert partial["status"] == "partial"
    assert partial["n"] == 1
    assert partial["errors"] == [{"camera_id": "edge-a", "reason": f"ValueError: {reason}"}]
    assert partial["frames"] == {"edge-b": sets[affected_index]["frames"]["edge-b"]}
    assert partial["mean"]["p10"] == partial["mean"]["p50"] == 0
    assert report["sets"][1 - affected_index] == sets[1 - affected_index]


@pytest.mark.parametrize("side", ["baseline", "candidate"])
@pytest.mark.parametrize("copy_kind", ["copy", "recompressed", "rgba"])
def test_compare_reports_duplicate_rgb_frames_and_keeps_metrics(tmp_path, side, copy_kind):
    baseline, candidate = (tmp_path / name for name in ("baseline", "candidate"))
    image = Image.new("RGB", (64, 32), (64, 64, 64))
    for folder in (baseline, candidate):
        folder.mkdir()
        image.save(folder / "edge-a.png", compress_level=0)
        Image.new("RGB", image.size, "white").save(folder / "edge-b.png")

    folder = tmp_path / side
    original, duplicate = (folder / f"edge-{camera}.png" for camera in ("a", "b"))
    if copy_kind == "copy":
        duplicate.write_bytes(original.read_bytes())
    else:
        if copy_kind == "rgba":
            image = image.convert("RGBA")
        image.save(duplicate, compress_level=9)
        assert duplicate.read_bytes() != original.read_bytes()

    output = tmp_path / "report.json"
    command = [sys.executable, "-X", "utf8", "-B", str(SCRIPT), str(baseline), str(candidate),
               "--json", str(output)]
    measured = subprocess.run(command, capture_output=True, encoding="utf-8", check=False)
    assert measured.returncode == 0
    assert measured.stderr == ""
    measured_sets = json.loads(output.read_bytes(), parse_constant=reject_nonfinite)
    assert all("duplicate_camera_ids" not in row for row in measured_sets)

    compared = subprocess.run([*command, "--compare"], capture_output=True, encoding="utf-8", check=False)
    assert compared.returncode == 2
    assert f"{folder}: duplicate RGB frames for camera IDs: edge-a, edge-b" in compared.stderr
    report = json.loads(output.read_bytes(), parse_constant=reject_nonfinite)
    assert report["comparison"] == {
        "status": "incomplete", "missing_ids": [], "extra_ids": [], "empty_dirs": [],
        "dimension_mismatches": [],
        "cross_directory_pixel_collisions": [
            {
                "baseline_camera_id": "edge-b" if side == "baseline" else "edge-a",
                "baseline_path": str(baseline / ("edge-b.png" if side == "baseline" else "edge-a.png")),
                "candidate_camera_id": "edge-a" if side == "baseline" else "edge-b",
                "candidate_path": str(candidate / ("edge-a.png" if side == "baseline" else "edge-b.png")),
            },
        ],
    }
    for row in report["sets"]:
        assert row.pop("duplicate_camera_ids", None) == ([["edge-a", "edge-b"]] if row["dir"] == str(folder) else None)
        assert row["n"] == 2
    assert report["sets"] == measured_sets


@pytest.mark.parametrize(
    "mode,sources,expected_pairs,shared",
    [
        ("RGB", "abc", [], ["a", "b", "c"]),
        ("RGB", "bac", [("a", "b"), ("b", "a")], ["c"]),
        ("RGBA", "bac", [("a", "b"), ("b", "a")], ["c"]),
        ("RGBA", "dac", [("a", "b")], ["c"]),
    ],
)
def test_compare_detects_cross_directory_pixel_collisions(tmp_path, mode, sources, expected_pairs, shared):
    baseline, candidate = (tmp_path / name for name in ("baseline", "candidate"))
    baseline.mkdir()
    candidate.mkdir()
    images = {
        camera_id: Image.new("RGB", (64, 64), (value, 160, value))
        for camera_id, value in zip("abcd", (24, 40, 56, 72), strict=True)
    }
    for camera_id, source in zip("abc", sources, strict=True):
        images[camera_id].save(baseline / f"{camera_id}.png")
        images[source].convert(mode).save(candidate / f"{camera_id}.png")

    output = tmp_path / "report.json"
    command = [sys.executable, "-X", "utf8", "-B", str(SCRIPT), str(baseline), str(candidate),
               "--json", str(output)]
    measured = subprocess.run(command, capture_output=True, encoding="utf-8", check=True)
    assert measured.stderr == ""
    measured_sets = json.loads(output.read_bytes())

    result = subprocess.run([*command, "--compare"], capture_output=True, encoding="utf-8", check=False)
    report = json.loads(output.read_bytes())
    assert result.returncode == (2 if expected_pairs else 0)
    assert report["comparison"]["status"] == ("incomplete" if expected_pairs else "complete")
    assert report["comparison"]["cross_directory_pixel_collisions"] == [
        {
            "baseline_camera_id": before,
            "baseline_path": str(baseline / f"{before}.png"),
            "candidate_camera_id": after,
            "candidate_path": str(candidate / f"{after}.png"),
        }
        for before, after in expected_pairs
    ]
    assert result.stderr.count("Identical native RGB under different camera IDs") == len(expected_pairs)
    for before, after in expected_pairs:
        assert f"baseline {before} ({baseline / f'{before}.png'})" in result.stderr
        assert f"candidate {after} ({candidate / f'{after}.png'})" in result.stderr
    assert report["sets"] == measured_sets
    assert report["grass_comparison"] == {
        "status": "matched", "shared_ids": shared, "baseline_only_ids": [], "candidate_only_ids": [],
        "shared_count": len(shared),
        "baseline_mean_sat": 65.0 if expected_pairs else 75.0,
        "candidate_mean_sat": 65.0 if expected_pairs else 75.0,
    }


@pytest.mark.parametrize(
    "first,second,duplicate",
    [
        pytest.param("rgb16-low-bit", "rgb16-low-bit", True, id="rgb16-copy"),
        pytest.param("rgb16", "rgb16-low-bit", False, id="rgb16-distinct"),
        pytest.param("rgb8", "rgb16", True, id="mixed-depth-copy"),
        pytest.param("rgb8", "rgb16-low-bit", False, id="mixed-depth-distinct"),
        pytest.param("rgb16-low-bit", "rgba16-low-bit", True, id="opaque-rgba16-copy"),
        pytest.param("rgb16", "rgba16-low-bit", False, id="opaque-rgba16-distinct"),
        pytest.param("l8", "l16", True, id="mixed-gray-depth-copy"),
        pytest.param("l8", "l16-low-bit", False, id="mixed-gray-depth-distinct"),
    ],
)
def test_compare_uses_native_rgb_precision(tmp_path, first, second, duplicate):
    baseline, candidate = (tmp_path / name for name in ("baseline", "candidate"))
    baseline.mkdir()
    candidate.mkdir()
    rgb8 = (64, 128, 192)
    Image.new("RGB", (2, 1), rgb8).save(baseline / "edge-a.png")
    Image.new("RGB", (2, 1), "white").save(baseline / "edge-b.png")

    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    for camera, kind in zip(("edge-a", "edge-b"), (first, second), strict=True):
        path = candidate / f"{camera}.png"
        if kind == "rgb8":
            Image.new("RGB", (2, 1), rgb8).save(path)
            continue
        if kind == "l8":
            Image.new("L", (2, 1), 64).save(path)
            continue
        if kind.startswith("l16"):
            gray = 64 * 257
            image = Image.new("I;16", (2, 1), gray)
            if kind.endswith("low-bit"):
                image.putpixel((0, 0), gray + 1)
            image.save(path)
            continue
        rgb16 = tuple(value * 257 for value in rgb8)
        first_pixel = rgb16
        if kind.endswith("low-bit"):
            first_pixel = (rgb16[0] ^ 1, *rgb16[1:])
        rgba = kind.startswith("rgba")
        alpha = (65535,) if rgba else ()
        header = struct.pack(">IIBBBBB", 2, 1, 16, 6 if rgba else 2, 0, 0, 0)
        samples = (*first_pixel, *alpha, *rgb16, *alpha)
        pixels = zlib.compress(b"\x00" + struct.pack(f">{len(samples)}H", *samples))
        path.write_bytes(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header)
                         + chunk(b"IDAT", pixels) + chunk(b"IEND", b""))

    output = tmp_path / "report.json"
    command = [sys.executable, "-X", "utf8", "-B", str(SCRIPT), str(baseline), str(candidate),
               "--json", str(output)]
    measured = subprocess.run(command, capture_output=True, encoding="utf-8", check=False)
    assert measured.returncode == 0
    assert measured.stderr == ""
    measured_sets = json.loads(output.read_bytes(), parse_constant=reject_nonfinite)
    assert measured_sets[1]["frames"]["edge-a"] == measured_sets[1]["frames"]["edge-b"]
    assert all("duplicate_camera_ids" not in row for row in measured_sets)

    compared = subprocess.run([*command, "--compare"], capture_output=True, encoding="utf-8", check=False)
    assert compared.returncode == (2 if duplicate else 0)
    report = json.loads(output.read_bytes(), parse_constant=reject_nonfinite)
    assert report["comparison"] == {
        "status": "incomplete" if duplicate else "complete",
        "missing_ids": [], "extra_ids": [], "empty_dirs": [], "dimension_mismatches": [],
        "cross_directory_pixel_collisions": [
            {
                "baseline_camera_id": "edge-a",
                "baseline_path": str(baseline / "edge-a.png"),
                "candidate_camera_id": "edge-b",
                "candidate_path": str(candidate / "edge-b.png"),
            },
        ] if second == "rgb16" else [],
    }
    if duplicate:
        assert report["sets"][1].pop("duplicate_camera_ids") == [["edge-a", "edge-b"]]
        assert f"{candidate}: duplicate RGB frames for camera IDs: edge-a, edge-b" in compared.stderr
    else:
        assert compared.stderr == ""
    assert report["sets"] == measured_sets


@pytest.mark.parametrize("side", ["baseline", "candidate"])
@pytest.mark.parametrize(
    "mode,color,transparency,rejected",
    [
        ("RGBA", (64, 64, 64, 0), None, True),
        ("RGBA", (64, 64, 64, 254), None, True),
        ("RGBA", (64, 64, 64, 255), None, False),
        ("LA", (64, 254), None, True),
        ("P", 1, bytes([255, 254]), True),
        ("P", 1, bytes([0, 255]), False),
        ("P", 1, bytes([0]), False),  # Only an unused palette entry is explicit.
        ("RGB", (64, 64, 64), (64, 64, 64), True),
        ("RGB", (64, 64, 64), (65, 65, 65), False),
        ("L", 64, 64, True),
        ("L", 64, 65, False),
        ("I;16", 1024, 1024, True),
        ("I;16", 1024, 1025, False),
    ],
)
def test_compare_requires_effective_opacity_at_native_size(
    tmp_path, side, mode, color, transparency, rejected,
):
    baseline, candidate = (tmp_path / name for name in ("baseline", "candidate"))
    size = (2048, 32)
    for folder in (baseline, candidate):
        folder.mkdir()
        Image.new("RGB", size, (64, 64, 64)).save(folder / "edge-a.png")
        Image.new("RGB", size, (128, 128, 128)).save(folder / "edge-b.png")

    folder = tmp_path / side
    image = Image.new(mode, size)
    if mode == "P":
        image.putpalette([0, 0, 0, 64, 64, 64, 32, 32, 32])
    opaque = {
        "RGBA": (64, 64, 64, 255), "LA": (64, 255), "P": 2,
        "RGB": (32, 32, 32), "L": 32, "I;16": 1030,
    }
    image.paste(opaque[mode], (0, 0, *size))
    image.putpixel((0, 0), color)
    save_options = {} if transparency is None else {"transparency": transparency}
    image.save(folder / "edge-a.png", **save_options)

    output = tmp_path / "report.json"
    command = [sys.executable, "-X", "utf8", "-B", str(SCRIPT), str(baseline), str(candidate),
               "--json", str(output)]
    measured = subprocess.run(command, capture_output=True, encoding="utf-8", check=False)
    assert measured.returncode == 0
    measured_sets = json.loads(output.read_bytes(), parse_constant=reject_nonfinite)
    assert [row["n"] for row in measured_sets] == [2, 2]

    result = subprocess.run([*command, "--compare"], capture_output=True, encoding="utf-8", check=False)
    assert result.returncode == (2 if rejected else 0)
    report = json.loads(output.read_bytes(), parse_constant=reject_nonfinite)
    status = "incomplete" if rejected else "complete"
    assert report["comparison"] == {
        "status": status, "missing_ids": ["edge-a"] if rejected and side == "candidate" else [],
        "extra_ids": ["edge-a"] if rejected and side == "baseline" else [],
        "empty_dirs": [], "dimension_mismatches": [], "cross_directory_pixel_collisions": [],
    }
    if rejected:
        assert f"{folder}: edge-a.png: ValueError: frame contains transparent or translucent pixels" in result.stderr
        affected = next(row for row in report["sets"] if row["dir"] == str(folder))
        assert affected["status"] == "partial"
        assert affected["n"] == 1
        assert [error["camera_id"] for error in affected["errors"]] == ["edge-a"]
        assert list(affected["frames"]) == ["edge-b"]
        assert affected["mean"]["p10"] == affected["mean"]["p50"] == 50.20
        other_index = 1 if side == "baseline" else 0
        assert report["sets"][other_index] == measured_sets[other_index]
    else:
        assert result.stderr == ""
        assert report["sets"] == measured_sets


@pytest.mark.parametrize(
    "depth,sample,key,rejected",
    [
        (1, 0, 0, True),
        (1, 1, 1, True),
        (1, 1, 0, False),
        (1, 0, 0xFFFE, True),
        (2, 1, None, False),
        (2, 1, 1, True),
        (2, 1, 0xFEA1, True),
        (2, 1, 0xFEA2, False),
        (2, 0, 0, True),
        (4, 7, None, False),
        (4, 7, 7, True),
        (4, 7, 0xFEA7, True),
        (4, 7, 0xFEA8, False),
        (4, 0, 0, True),
    ],
)
def test_compare_grayscale_packed_transparency(tmp_path, depth, sample, key, rejected):
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    baseline, candidate = (tmp_path / name for name in ("baseline", "candidate"))
    header = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", 1, 1, depth, 0, 0, 0, 0))
    data = chunk(b"IDAT", zlib.compress(bytes([0, sample << (8 - depth)]))) + chunk(b"IEND", b"")
    for folder, color_key in ((baseline, None), (candidate, key)):
        folder.mkdir()
        trns = b"" if color_key is None else chunk(b"tRNS", struct.pack(">H", color_key))
        (folder / "edge-a.png").write_bytes(header + trns + data)
        Image.new("RGB", (1, 1), (64, 128, 32)).save(folder / "edge-b.png")

    output = tmp_path / "report.json"
    command = [sys.executable, "-X", "utf8", "-B", str(SCRIPT), "--compare",
               str(baseline), str(candidate), "--json", str(output)]
    result = subprocess.run(command, capture_output=True, encoding="utf-8", check=False)
    assert result.returncode == (2 if rejected else 0)
    report = json.loads(output.read_bytes(), parse_constant=reject_nonfinite)
    assert report["comparison"]["status"] == ("incomplete" if rejected else "complete")
    before, after = report["sets"]
    assert before["n"] == 2
    assert after["n"] == (1 if rejected else 2)
    assert before["frames"]["edge-b"] == after["frames"]["edge-b"]
    if rejected:
        assert [error["camera_id"] for error in after["errors"]] == ["edge-a"]
        assert "edge-a.png: ValueError: frame contains transparent or translucent pixels" in result.stderr
    else:
        assert result.stderr == ""
        assert before["frames"] == after["frames"]


@pytest.mark.parametrize(
    "color_type,samples,color_key,rejected",
    [
        (6, (100, 200, 300, 65534), None, True),
        (6, (100, 200, 300, 65535), None, False),
        (4, (300, 65534), None, True),
        (4, (300, 65535), None, False),
        (2, (100, 200, 300), (100, 200, 300), True),
        (2, (100, 200, 300), (101, 200, 300), False),
    ],
)
def test_opacity_uses_full_precision_for_16bit_png(tmp_path, color_type, samples, color_key, rejected):
    def chunk(kind, data):
        return struct.pack(">I", len(data)) + kind + data + struct.pack(">I", zlib.crc32(kind + data))

    header = struct.pack(">IIBBBBB", 1, 1, 16, color_type, 0, 0, 0)
    trns = chunk(b"tRNS", struct.pack(">3H", *color_key)) if color_key else b""
    pixels = zlib.compress(b"\x00" + struct.pack(f">{len(samples)}H", *samples))
    (tmp_path / "edge.png").write_bytes(
        b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", header) + trns + chunk(b"IDAT", pixels) + chunk(b"IEND", b"")
    )
    set_stats = runpy.run_path(str(SCRIPT))["set_stats"]

    result = set_stats(tmp_path, require_opaque=True)

    assert result["n"] == (0 if rejected else 1)
    assert bool(result.get("errors")) == rejected


def test_compare_uses_full_resolution_pixels_and_dimensions(tmp_path):
    set_stats = runpy.run_path(str(SCRIPT))["set_stats"]
    original = Image.new("RGB", (2048, 32), (64, 64, 64))
    changed = original.copy()
    changed.putpixel((0, 0), (65, 64, 64))
    assert original.resize((1024, 16), Image.Resampling.BILINEAR).tobytes() == (
        changed.resize((1024, 16), Image.Resampling.BILINEAR).tobytes()
    )
    reshaped = Image.frombytes("RGB", (1024, 64), original.tobytes())
    for name, image in (("original", original), ("changed", changed), ("reshaped", reshaped)):
        image.save(tmp_path / f"{name}.png")

    result = set_stats(tmp_path, check_duplicates=True)
    assert result["n"] == 3
    assert "duplicate_camera_ids" not in result


@pytest.mark.parametrize("candidate_size", [(2048, 64), (1024, 32), (2048, 32), (1024, 64)])
def test_compare_matches_native_dimensions_per_camera(tmp_path, candidate_size):
    baseline, candidate = (tmp_path / name for name in ("baseline", "candidate"))
    baseline_size = (2048, 64)
    for folder, size in ((baseline, baseline_size), (candidate, candidate_size)):
        folder.mkdir()
        Image.new("RGB", size, "gray").save(folder / "edge-a.png")
        Image.new("RGB", (192, 108), "white").save(folder / "edge-b.png")
    output = tmp_path / "report.json"

    def measure(*args):
        run = subprocess.run(
            [sys.executable, "-X", "utf8", "-B", str(SCRIPT), *map(str, args), "--json", str(output)],
            capture_output=True, encoding="utf-8", check=False,
        )
        return run, json.loads(output.read_bytes(), parse_constant=reject_nonfinite)

    measured, sets = measure(baseline, candidate)
    assert measured.returncode == 0
    assert measured.stderr == ""
    assert [row["n"] for row in sets] == [2, 2]
    assert sets[0]["mean"] == sets[1]["mean"]

    for dirs, sizes, expected_sets in (
        ((baseline, candidate), (baseline_size, candidate_size), sets),
        ((candidate, baseline), (candidate_size, baseline_size), sets[::-1]),
    ):
        run, report = measure("--compare", *dirs)
        assert report["sets"] == expected_sets
        comparison = report["comparison"]
        assert comparison["missing_ids"] == comparison["extra_ids"] == comparison["empty_dirs"] == []
        if candidate_size == baseline_size:
            assert run.returncode == 0
            assert run.stderr == ""
            assert comparison["status"] == "complete"
            assert comparison["dimension_mismatches"] == []
        else:
            assert run.returncode == 2
            assert comparison["status"] == "incomplete"
            assert comparison["dimension_mismatches"] == [{
                "camera_id": "edge-a",
                "baseline_dir": str(dirs[0]),
                "candidate_dir": str(dirs[1]),
                "baseline_size": list(sizes[0]),
                "candidate_size": list(sizes[1]),
            }]
            first, second = ("x".join(map(str, size)) for size in sizes)
            assert f"edge-a.png: native dimensions differ: {dirs[0]} ({first}) vs {dirs[1]} ({second})" in run.stderr
