"""ADR 0246: the pose list is derived from the photo-pair cameras, never authored by hand; and the Windows-player mode of
scripts/g3-poses.ps1 (-Exe, D73): command line, verdict over the output folder and the Player.log.

    uv run --no-project --with pytest pytest tests/gate3/test_g3_poses.py -q

The last block drives scripts/g3-poses.ps1 itself against a stand-in player (tests/gate3/fake_g3_player.py); it needs
PowerShell 7 (`pwsh` on PATH or KAMION_PWSH) and a POSIX host, and is skipped otherwise. It proves the script's launch /
wait / collect / exit-code path, NOT the game: the real Kamion.exe is exercised only on Windows by the leader.
"""
from __future__ import annotations

import hashlib
import importlib.util
import json
import os
import shutil
import stat
import struct
import subprocess
import sys
import zlib
from pathlib import Path

import pytest

from fake_g3_player import png, png_chunk

REPO = Path(__file__).resolve().parents[2]
spec = importlib.util.spec_from_file_location("g3_poses", REPO / "scripts" / "g3_poses.py")
gp = importlib.util.module_from_spec(spec)
spec.loader.exec_module(gp)

REGION = "bialystok-industrial-c"
SBS_CAMERA = "sbs-g3-a-2818555625124739"


def load(p: Path) -> dict:
    return json.loads(p.read_text(encoding="utf-8"))


def test_both_copies_are_current_and_identical():
    assert gp.main(["check", "--region", REGION]) == 0
    paths = gp.data_paths(REGION)
    assert paths["data_out"].read_bytes() == paths["resource_out"].read_bytes()


@pytest.fixture
def pose_cli(tmp_path):
    script = tmp_path / "scripts/g3_poses.py"
    script.parent.mkdir()
    shutil.copyfile(REPO / "scripts/g3_poses.py", script)
    shutil.copyfile(REPO / "scripts/png_structure.py", script.with_name("png_structure.py"))
    paths = {key: tmp_path / gp.rel(path) for key, path in gp.data_paths(REGION).items()}
    for key in ("cameras", "references", "p1b"):
        paths[key].parent.mkdir(parents=True, exist_ok=True)
        shutil.copyfile(gp.data_paths(REGION)[key], paths[key])

    def run(command):
        return subprocess.run(
            [sys.executable, "-B", str(script), command, "--region", REGION],
            cwd=tmp_path, capture_output=True, text=True, encoding="utf-8",
        )

    return run, paths


@pytest.mark.parametrize("conflicting", [False, True], ids=["identical", "conflicting"])
@pytest.mark.parametrize("prepend", [False, True], ids=["last", "first"])
@pytest.mark.parametrize("existing", [False, True], ids=["empty", "existing"])
def test_duplicate_sbs_reference_is_rejected(pose_cli, conflicting, prepend, existing):
    run, paths = pose_cli
    outputs = [paths["data_out"], paths["resource_out"]]
    if existing:
        for command in ("export", "check"):
            result = run(command)
            assert result.returncode == 0, result.stderr
        assert outputs[0].read_bytes() == outputs[1].read_bytes()
        doc = load(outputs[0])
        assert doc["count"] == len(doc["poses"]) == 46
        pose, = gp.select(doc, SBS_CAMERA)
        assert (pose["out_width"], pose["out_height"]) == (1280, 960)
        before = [(gp.sha256(path), path.stat().st_mtime_ns) for path in outputs]

    reference_file = paths["references"]
    doc = load(reference_file)
    references = doc["references"]
    original = next(row for row in references if row["camera"] == SBS_CAMERA)
    duplicate = dict(original)
    if conflicting:
        duplicate["height"] = 864
    references.insert(0 if prepend else len(references), duplicate)
    first, second = [i for i, row in enumerate(references, 1) if row["camera"] == SBS_CAMERA]
    reference_file.write_text(json.dumps(doc), encoding="utf-8")

    for command in ("export", "check"):
        result = run(command)
        assert result.returncode == 1, (command, result.stdout, result.stderr)
        assert f"Data/Regions/{REGION}/sbs_references.json" in result.stderr
        assert SBS_CAMERA in result.stderr
        assert f"entries {first} and {second}" in result.stderr
        if existing:
            assert [(gp.sha256(path), path.stat().st_mtime_ns) for path in outputs] == before
        else:
            assert all(not path.exists() for path in outputs)


def test_colliding_p1b_reference_is_rejected(pose_cli):
    run, paths = pose_cli
    p1b = load(paths["p1b"])
    pair = p1b["pairs"][0]
    pair["camera"]["id"] = pair["reference"]["camera"] = SBS_CAMERA
    paths["p1b"].write_text(json.dumps(p1b), encoding="utf-8")

    for command in ("export", "check"):
        result = run(command)
        assert result.returncode == 1, (command, result.stdout, result.stderr)
        assert f"{pair['id']}: unmatched or duplicate P1B reference" in result.stderr
        assert all(not paths[key].exists() for key in ("data_out", "resource_out"))


def test_every_pose_equals_its_photo_pair_camera():
    paths = gp.data_paths(REGION)
    doc = load(paths["resource_out"])
    cams = load(paths["cameras"])["cameras"]
    refs = {r["camera"]: r for r in load(paths["references"])["references"]}
    assert doc["schema"] == gp.SCHEMA
    assert len(cams) == 42
    assert doc["count"] == len(doc["poses"]) == 46
    for i, (p, c) in enumerate(zip(doc["poses"], cams)):
        assert p["index"] == i + 1
        assert p["source"]["cameras_index"] == i
        for k in ("id", "segment", "kind", "pos", "look_at", "fov_deg"):
            assert p[k] == c[k], (p["id"], k)
        r = refs[p["id"]]
        assert (p["reference"]["width"], p["reference"]["height"]) == (r["width"], r["height"])
        assert p["out_width"] == 1280
        assert p["out_height"] == round(1280 * r["height"] / r["width"])
    assert doc["inputs"][gp.rel(paths["cameras"])] == gp.sha256(paths["cameras"])


def test_p1b_appends_only_in_world_pairs_with_separate_eye_heights():
    paths = gp.data_paths(REGION)
    doc = load(paths["resource_out"])
    p1b = load(paths["p1b"])
    assert doc["inputs"][gp.rel(paths["p1b"])] == gp.sha256(paths["p1b"])
    selected = gp.select(doc, "p1b")
    assert [p["id"] for p in selected] == ["p1b-003", "p1b-007", "p1b-010", "p1b-027"]
    assert {p["id"] for p in p1b["outside_world"]} == {"P1B-018", "P1B-019", "P1B-020"}
    for i, (p, pair) in enumerate(zip(selected, p1b["pairs"], strict=True)):
        assert p["source"]["cameras_file"] == p["source"]["references_file"] == gp.rel(paths["p1b"])
        assert p["source"]["cameras_index"] == i
        assert p["index"] == 43 + i
        assert p["seat"] == "file"
        assert p["pos"] == pair["camera"]["pos"]
        assert p["look_at"] == pair["camera"]["look_at"]
        assert p["reference"]["source_id"] == pair["reference"]["source_id"]
        assert pair["reference"]["epoch"] == "geometry_only_historical"
        cal = pair["calibration"]
        assert p["pos"][2] - cal["road_surface_u_m"] == pytest.approx(cal["reference_eye_height_m"])
        assert cal["driver_eye_height_m"] == 2.5


def test_filter_rule_matches_the_game():
    pose = {"index": 7, "id": "sbs-g3-a-1406533339711789"}
    assert gp.matches(pose, "")
    assert gp.matches(pose, "7")
    assert not gp.matches(pose, "8")
    assert gp.matches(pose, "1-9") and gp.matches(pose, "9-1")
    assert not gp.matches(pose, "8-12")
    assert gp.matches(pose, "140653")          # > 3 digits: id substring, not an index
    assert gp.matches(pose, "SBS_G3_A")
    assert not gp.matches(pose, "g3-b")
    assert gp.matches(pose, "3-a")


# ---------------------------------------------------------------- Windows player: command line (g3_poses.win_player_args)

def pairs(args: list[str]) -> dict[str, str]:
    return {args[i]: args[i + 1] for i in range(0, len(args), 2)}


def test_win_args_one_process_for_all_poses():
    a = gp.win_player_args(run_id="20261116-101500-overcast", lighting="overcast", tier="High",
                           out_dir=r"C:\kamion\artifacts\g3-poses\win\20261116-101500\overcast",
                           log_file=r"C:\kamion\artifacts\g3-poses\win\20261116-101500\Player-overcast.log")
    assert len(a) % 2 == 0
    d = pairs(a)
    # Unity player arguments as in ADR 0261 / 0266: windowed, explicit size, own log file.
    assert (d["-screen-fullscreen"], d["-screen-width"], d["-screen-height"]) == ("0", "1600", "900")
    assert d["-logFile"].endswith("Player-overcast.log")
    # Game arguments ("-key value", DefaultPlatformServices.GetLaunchArgument); keys = G3PoseArgs.Key*.
    assert (d["-scene"], d["-tier"], d["-lighting"]) == ("WorldC", "High", "overcast")
    assert (d["-g3pose"], d["-g3pose_run"], d["-g3pose_width"], d["-g3pose_quit"]) == ("1", "20261116-101500-overcast", "1280", "1")
    assert d["-g3pose_dir"].endswith(r"\overcast")
    assert "-g3pose_only" not in d and "-fps" not in d            # all poses, player default frame cap
    assert "-shot" not in d and "-quit_t" not in d                 # DesktopAutoShot is not used: the runner quits itself
    cs = (REPO / "game/Assets/_Project/Gameplay/G3Poses/G3PoseArgs.cs").read_text(encoding="utf-8")
    for k in d:
        if k.startswith("-g3pose"):
            assert f'"{k[1:]}"' in cs, k


def test_win_args_options_and_refusals():
    base = dict(run_id="r-clear", lighting="clear", tier="Low", out_dir="/o/clear", log_file="/o/Player-clear.log")
    d = pairs(gp.win_player_args(**base, only=" 1-3, cm924 ", width=640, fps=30, screen=(1920, 1080), extra=["g3pose_warmup_s=15"]))
    assert (d["-g3pose_only"], d["-g3pose_width"], d["-fps"], d["-tier"]) == ("1-3,cm924", "640", "30", "Low")
    assert (d["-screen-width"], d["-screen-height"], d["-g3pose_warmup_s"]) == ("1920", "1080", "15")
    for bad in (dict(run_id="a b"), dict(run_id="../x"), dict(run_id=""), dict(lighting="dusk"), dict(lighting="over cast"),
                dict(out_dir=""), dict(width=8), dict(extra=["novalue"])):
        with pytest.raises(ValueError):
            gp.win_player_args(**{**base, **bad})


def test_quote_windows():
    assert gp.quote_windows(["-g3pose_dir", r"C:\Users\Jan Kowalski\k\overcast", "-g3pose", "1"]) == \
        r'-g3pose_dir "C:\Users\Jan Kowalski\k\overcast" -g3pose 1'
    with pytest.raises(ValueError):
        gp.quote_windows(['a"b'])


def test_frame_name_matches_the_game_rule():
    assert gp.frame_name({"index": 7, "id": "sbs-g3-a-1406533339711789"}, "overcast") == "07_sbs-g3-a-1406533339711789_overcast.png"
    assert gp.frame_name({"index": 12, "id": "a b/c"}, "") == "12_abc.png"
    assert gp.sanitize_token("../../etc", 64) == "etc"


# ---------------------------------------------------------------- Windows player: verdict (g3_poses.verify_capture)

RUN = "t-overcast"


def make_run(tmp_path: Path, n: int = 3, *, skip: set[int] = frozenset(), same: bool = False, extra_log: str = "",
             done: bool = True, manifest: bool = True, failed: int = 0, lighting: str = "overcast"):
    poses = [{"index": i, "id": f"sbs-g3-a-{i}00"} for i in range(1, n + 1)]
    d = tmp_path / lighting
    d.mkdir()
    shots, log = [], ["[BOOT] Kamion 0.1.0 dev", f"[G3POSE] BEGIN run={RUN} poses={n} tier=High lighting={lighting} dir={d}"]
    for p in poses:
        if p["index"] in skip:
            continue
        name = gp.frame_name(p, lighting)
        (d / name).write_bytes(png(0 if same else p["index"]))
        shots.append({"index": p["index"], "id": p["id"], "file": name, "status": "OK", "width": 8, "height": 8})
        log.append(f"[G3POSE] SHOT {p['index']}/{n} id={p['id']} file={name}")
    if manifest:
        (d / "manifest.json").write_text(json.dumps({"schema": gp.CAPTURE_SCHEMA, "run": RUN, "lighting": lighting,
                                                     "tier": "High", "captured": len(shots), "failed": failed,
                                                     "timeout": 0, "errors": [], "shots": shots}),
                                          encoding="utf-8")
    if extra_log:
        log.append(extra_log)
    if done:
        log.append(f"[G3POSE] DONE run={RUN} captured={len(shots)} failed={failed} timeout=0 dir=C:\\Users\\Jan Kowalski\\out")
    return d, poses, "\r\n".join(log)


def test_verify_clean_run(tmp_path):
    d, poses, log = make_run(tmp_path)
    v = gp.verify_capture(d, poses, "overcast", log, RUN, exit_code=0)
    assert v["ok"], v["problems"]
    assert (v["planned"], v["pngs"], v["log"]["shots"]) == (3, 3, 3)
    assert v["log"]["done"] == {"captured": 3, "failed": 0, "timeout": 0, "dir": "C:\\Users\\Jan Kowalski\\out"}


@pytest.mark.parametrize("lighting", ["clear", "overcast"])
@pytest.mark.parametrize(("counter", "clean_value", "bad_value"), [
    ("captured", 1, 0), ("failed", 0, 1), ("timeout", 0, 1),
])
@pytest.mark.parametrize("bad_first", [True, False])
def test_cli_verify_conflicting_done(tmp_path, capsys, monkeypatch, lighting, counter, clean_value, bad_value, bad_first):
    folder, poses, log = make_run(tmp_path, n=1, lighting=lighting)
    pose_file = tmp_path / "poses.json"
    pose_file.write_text(json.dumps({"poses": poses}), encoding="utf-8")
    monkeypatch.setattr(gp, "data_paths", lambda region: {"data_out": pose_file})
    lines = log.splitlines()
    clean = lines[-1]
    bad = clean.replace(f" {counter}={clean_value} ", f" {counter}={bad_value} ")
    lines[-1:] = [bad, clean] if bad_first else [clean, bad]
    log_path = tmp_path / "Player.log"
    log_path.write_text("\n".join(lines), encoding="utf-8")

    code = gp.main(["verify", "--dir", str(folder), "--log", str(log_path), "--run", RUN, "--lighting", lighting])
    output = capsys.readouterr()
    verdict = json.loads(output.out)
    first, second = (bad_value, clean_value) if bad_first else (clean_value, bad_value)
    assert code == 6 and not verdict["ok"] and not output.err
    assert verdict["planned"] == verdict["pngs"] == 1
    assert verdict["manifest"] and verdict["badPng"] == []
    assert (f"player log: conflicting DONE run={RUN} {counter}: "
            f"line 4 has {first}, line 5 has {second}") in verdict["problems"]


def test_verify_repeated_done_for_current_run(tmp_path):
    folder, poses, log = make_run(tmp_path, n=1)
    clean = log.splitlines()[-1]
    foreign = clean.replace(f"run={RUN} ", f"run={RUN}-other ").replace(" failed=0 ", " failed=9 ")
    verdict = gp.verify_capture(folder, poses, "overcast", f"{log}\n{foreign}\n{clean}", RUN)
    assert verdict["ok"], verdict["problems"]

    bad = clean.replace("captured=1 failed=0 timeout=0", "captured=0 failed=1 timeout=1")
    verdict = gp.verify_capture(folder, poses, "overcast", f"{log}\n{clean}\n{bad}\n{clean}", RUN)
    assert not verdict["ok"] and verdict["pngs"] == 1
    assert verdict["problems"] == [
        f"player log: conflicting DONE run={RUN} captured: line 4 has 1, line 6 has 0",
        f"player log: conflicting DONE run={RUN} failed: line 4 has 0, line 6 has 1",
        f"player log: conflicting DONE run={RUN} timeout: line 4 has 0, line 6 has 1",
    ]


@pytest.mark.parametrize(("manifest_tier", "begin_fields", "foreign", "diagnostic"), [
    ("High", "tier=High", True, None),
    ("Low", "tier=Low", False, None),
    ("Low", "tier=High", False, "tier mismatch"),
    ("High", "tier=Low", True, "tier mismatch"),
    (..., "tier=High", False, "invalid or missing manifest tier"),
    ("", "tier=High", False, "invalid or missing manifest tier"),
    ("  ", "tier=High", False, "invalid or missing manifest tier"),
    (None, "tier=High", False, "invalid or missing manifest tier"),
    (42, "tier=High", False, "invalid or missing manifest tier"),
    ([], "tier=High", False, "invalid or missing manifest tier"),
    ("Other", "tier=Other", False, "invalid or missing manifest tier"),
    ("High", "tier=", False, "invalid or missing BEGIN tier"),
    ("High", "width=1280", False, "invalid or missing BEGIN tier"),
    ("High", None, True, "UNVERIFIED"),
    ("High", None, False, "UNVERIFIED"),
])
def test_cli_verify_manifest_tier(tmp_path, capsys, monkeypatch, manifest_tier, begin_fields, foreign, diagnostic):
    folder, poses, log = make_run(tmp_path, n=2)
    pose_file = tmp_path / "poses.json"
    pose_file.write_text(json.dumps({"poses": poses}), encoding="utf-8")
    monkeypatch.setattr(gp, "data_paths", lambda region: {"data_out": pose_file})
    manifest_path = folder / gp.MANIFEST_NAME
    manifest = load(manifest_path)
    if manifest_tier is ...:
        del manifest["tier"]
    else:
        manifest["tier"] = manifest_tier
    manifest_path.write_text(json.dumps(manifest), encoding="utf-8")
    lines = [line for line in log.splitlines() if "[G3POSE] BEGIN" not in line]
    if begin_fields is not None:
        lines.insert(0, f"[G3POSE] BEGIN run={RUN} poses=2 {begin_fields} dir=/capture tier=High")
    if foreign:
        foreign_tier = "Low" if diagnostic is None else "High"
        lines.insert(0, f"[G3POSE] BEGIN run={RUN}-old poses=2 tier={foreign_tier} dir=/previous")
    log_path = tmp_path / "Player.log"
    log_path.write_text("\n".join(lines), encoding="utf-8")

    code = gp.main(["verify", "--dir", str(folder), "--log", str(log_path),
                    "--run", RUN, "--lighting", "overcast"])
    output = capsys.readouterr()
    verdict = json.loads(output.out)
    archive = diagnostic == "UNVERIFIED"
    assert code == (0 if diagnostic is None or archive else 6)
    assert verdict["ok"] is (code == 0)
    assert not output.err and verdict["pngs"] == 2 and not verdict["badPng"]
    problems, warnings = verdict["problems"], verdict["warnings"]
    assert len(problems) == (code == 6) and len(warnings) == archive
    assert (verdict["log"]["begin"] is None) is (begin_fields is None)
    if diagnostic:
        message = (warnings or problems)[0]
        assert diagnostic in message and f"run={RUN}:" in message
        manifest_value = "<missing>" if manifest_tier is ... else repr(manifest_tier)
        assert f"manifest.json tier={manifest_value}" in message
        logged_tier = verdict["log"]["beginTier"]
        log_value = "<missing>" if logged_tier is None else repr(logged_tier)
        assert f"player log BEGIN tier={log_value}" in message


def test_verify_missing_png(tmp_path):
    d, poses, log = make_run(tmp_path, skip={2})
    v = gp.verify_capture(d, poses, "overcast", log, RUN)
    assert not v["ok"]
    assert v["missing"] == ["02_sbs-g3-a-200_overcast.png"]


def test_verify_exception_in_log(tmp_path):
    d, poses, log = make_run(tmp_path, extra_log="NullReferenceException: Object reference not set to an instance of an object")
    v = gp.verify_capture(d, poses, "overcast", log, RUN)
    assert not v["ok"] and len(v["log"]["suspiciousLines"]) == 1
    d2, poses2, log2 = make_run(tmp_path / "b" if (tmp_path / "b").mkdir() is None else tmp_path, extra_log="Crash!!!")
    assert not gp.verify_capture(d2, poses2, "overcast", log2, RUN)["ok"]


def test_verify_timeout_no_done_duplicates_and_stale(tmp_path):
    d, poses, log = make_run(tmp_path, done=False)
    v = gp.verify_capture(d, poses, "overcast", log, RUN, timed_out=True)
    assert not v["ok"] and any(p.startswith("TIMEOUT") for p in v["problems"]) and v["log"]["done"] is None
    assert not gp.verify_capture(d, poses, "overcast", log + f"\n[G3POSE] DONE run=other captured=3 failed=0 timeout=0 dir=x", RUN)["ok"]
    good = log + f"\n[G3POSE] DONE run={RUN} captured=3 failed=0 timeout=0 dir=x"
    assert gp.verify_capture(d, poses, "overcast", good, RUN)["ok"]
    assert not gp.verify_capture(d, poses, "overcast", good, RUN, exit_code=1)["ok"]          # player exit code
    assert not gp.verify_capture(d, poses, "overcast", good, "t-clear")["ok"]                 # another run's folder / log
    assert not gp.verify_capture(d, poses + [{"index": 4, "id": "x"}], "overcast", good, RUN)["ok"]   # fewer frames than planned
    (d / "99_stray_overcast.png").write_bytes(png(99))
    assert gp.verify_capture(d, poses, "overcast", good, RUN)["unexpected"] == ["99_stray_overcast.png"]


def test_verify_duplicates_bad_png_manifest_refused(tmp_path):
    (tmp_path / "a").mkdir(); (tmp_path / "b").mkdir(); (tmp_path / "c").mkdir(); (tmp_path / "e").mkdir()
    d, poses, log = make_run(tmp_path / "a", same=True)
    v = gp.verify_capture(d, poses, "overcast", log, RUN)
    assert not v["ok"] and len(v["duplicateFrames"]) == 2
    d, poses, log = make_run(tmp_path / "b")
    (d / gp.frame_name(poses[0], "overcast")).write_bytes(b"not a png")
    assert gp.verify_capture(d, poses, "overcast", log, RUN)["badPng"] == ["01_sbs-g3-a-100_overcast.png"]
    d, poses, log = make_run(tmp_path / "c", manifest=False)
    assert not gp.verify_capture(d, poses, "overcast", log, RUN)["ok"]
    v = gp.verify_capture(tmp_path / "nowhere", poses, "overcast",
                          f"[G3POSE] REFUSED: not a Development build\n[G3POSE] DONE run={RUN} captured=0 failed=0 timeout=0 dir=-", RUN)
    assert not v["ok"] and v["log"]["refused"] and v["pngs"] == 0
    # A failed frame reported by the game: FAIL line + failed=1, counted once (its exception text is not "suspicious").
    d, poses, log = make_run(tmp_path / "e", skip={3}, failed=1, extra_log="[G3POSE] FAIL 3/3 id=sbs-g3-a-300 reason=IOException: disk full")
    manifest_path = d / gp.MANIFEST_NAME
    manifest = load(manifest_path)
    manifest["shots"].append({"index": 3, "id": poses[2]["id"], "status": "FAIL", "reason": "IOException: disk full"})
    manifest_path.write_text(json.dumps(manifest), encoding="utf-8")
    v = gp.verify_capture(d, poses, "overcast", log, RUN)
    assert not v["ok"] and v["log"]["suspiciousLines"] == [] and len(v["log"]["failLines"]) == 1
    assert not any("shots list" in problem for problem in v["problems"])


def encode_test_rgb_png(pixels, *, level=6, split_idat=False, filters=(0,)):
    width = len(pixels[0]) // 3
    header = png_chunk(b"IHDR", struct.pack(">IIBBBBB", width, len(pixels), 8, 2, 0, 0, 0))
    encoded = bytearray()
    above = bytes(width * 3)
    for y, row in enumerate(pixels):
        filter_type = filters[y % len(filters)]
        encoded.append(filter_type)
        for i, sample in enumerate(row):
            left = row[i - 3] if i >= 3 else 0
            upper_left = above[i - 3] if i >= 3 else 0
            up = above[i]
            estimate = left + up - upper_left
            paeth = min((left, up, upper_left), key=lambda candidate: abs(estimate - candidate))
            prediction = (0, left, up, (left + up) // 2, paeth)[filter_type]
            encoded.append((sample - prediction) % 256)
        above = row
    compressed = zlib.compress(encoded, level)
    parts = (compressed[:5], compressed[5:]) if split_idat else (compressed,)
    return (gp.PNG_MAGIC + header + b"".join(png_chunk(b"IDAT", part) for part in parts)
            + png_chunk(b"IEND", b""))


@pytest.mark.parametrize("lighting", ["clear", "overcast"])
@pytest.mark.parametrize("variant", [
    "byte_copy", "compression", "split_idat", "filters", "changed_pixel", "changed_dimensions",
])
def test_cli_verify_identical_pixels(tmp_path, capsys, monkeypatch, lighting, variant):
    folder, poses, log = make_run(tmp_path, n=2, lighting=lighting)
    pose_file = tmp_path / "poses.json"
    pose_file.write_text(json.dumps({"poses": poses}), encoding="utf-8")
    monkeypatch.setattr(gp, "data_paths", lambda region: {"data_out": pose_file})
    log_path = tmp_path / "Player.log"
    log_path.write_text(log, encoding="utf-8")
    first, second = [gp.frame_name(pose, lighting) for pose in poses]

    pixels = [bytes((x * 53 + y * 71 + x * y * 11) % 256 for x in range(24)) for y in range(8)]
    original = encode_test_rgb_png(pixels)
    if variant == "changed_pixel":
        pixels[-1] = pixels[-1][:-1] + bytes([pixels[-1][-1] ^ 1])
    if variant == "changed_dimensions":
        pixels = [half for row in pixels for half in (row[:12], row[12:])]
        manifest_path = folder / gp.MANIFEST_NAME
        manifest = load(manifest_path)
        manifest["shots"][1].update(width=4, height=16)
        manifest_path.write_text(json.dumps(manifest), encoding="utf-8")
    replacement = encode_test_rgb_png(
        pixels,
        level=0 if variant == "compression" else 6,
        split_idat=variant == "split_idat",
        filters=(4, 1, 2, 3, 0) if variant in ("filters", "changed_pixel") else (0,),
    )
    assert (original == replacement) is (variant == "byte_copy")
    (folder / first).write_bytes(original)
    (folder / second).write_bytes(replacement)

    code = gp.main(["verify", "--dir", str(folder), "--log", str(log_path),
                    "--run", RUN, "--lighting", lighting])
    verdict = json.loads(capsys.readouterr().out)
    distinct = variant in ("changed_pixel", "changed_dimensions")
    assert verdict["pngs"] == verdict["planned"] == 2
    assert verdict["badPng"] == []
    assert code == (0 if distinct else 6)
    assert verdict["duplicateFrames"] == ([] if distinct else [f"{second} == {first}"])


def test_cli_winargs_and_verify(tmp_path, capsys):
    assert gp.main(["winargs", "--run", "r-overcast", "--lighting", "overcast", "--out-dir", "/o/overcast", "--log", "/o/p.log"]) == 0
    out = json.loads(capsys.readouterr().out)
    assert out["args"][out["args"].index("-tier") + 1] == "High" and out["line"].startswith("-screen-fullscreen 0 ")
    assert gp.main(["winargs", "--run", "r", "--lighting", "dusk", "--out-dir", "/o", "--log", "/o/p.log"]) == 2
    capsys.readouterr()
    assert gp.main(["verify", "--dir", str(tmp_path), "--log", str(tmp_path / "none.log"), "--run", "r", "--lighting", "overcast"]) == 6
    v = json.loads(capsys.readouterr().out)
    assert v["planned"] == 46 and len(v["missing"]) == 46 and "player log missing" in v["problems"][0]


@pytest.mark.parametrize(("target", "value", "expected_problem"), [
    ("valid", None, None),
    ("root", None, "expected a JSON object at the root"),
    ("root", [], "expected a JSON object at the root"),
    ("root", "capture", "expected a JSON object at the root"),
    ("root", 42, "expected a JSON object at the root"),
    ("root", False, "expected a JSON object at the root"),
    ("shots", None, "shots must be a JSON array"),
    ("shots", {}, "shots must be a JSON array"),
    ("shots", "capture", "shots must be a JSON array"),
    ("shots", 42, "shots must be a JSON array"),
    ("shots", False, "shots must be a JSON array"),
    ("shots_missing", None, "shots must be a JSON array"),
    ("shot", None, "shots[1] must be a JSON object"),
    ("shot", [], "shots[1] must be a JSON object"),
    ("shot", "capture", "shots[1] must be a JSON object"),
    ("truncated", None, "unreadable"),
    ("missing", None, "missing"),
])
def test_cli_verify_manifest_structure(tmp_path, capsys, monkeypatch, target, value, expected_problem):
    folder, poses, log = make_run(tmp_path, n=1)
    pose_file = tmp_path / "poses.json"
    pose_file.write_text(json.dumps({"poses": poses}), encoding="utf-8")
    monkeypatch.setattr(gp, "data_paths", lambda region: {"data_out": pose_file})
    log_path = tmp_path / "Player.log"
    log_path.write_text(log, encoding="utf-8")
    manifest_path = folder / gp.MANIFEST_NAME
    manifest = load(manifest_path)
    if target == "root":
        manifest = value
    elif target == "shots":
        manifest["shots"] = value
    elif target == "shots_missing":
        del manifest["shots"]
    elif target == "shot":
        manifest["shots"].append(value)
    if target == "missing":
        manifest_path.unlink()
    else:
        data = '{"schema":' if target == "truncated" else json.dumps(manifest)
        manifest_path.write_text(data, encoding="utf-8")

    exit_code = gp.main(["verify", "--dir", str(folder), "--log", str(log_path), "--run", RUN, "--lighting", "overcast"])
    output = capsys.readouterr()
    verdict = json.loads(output.out)
    assert output.err == ""
    assert verdict["pngs"] == verdict["planned"] == verdict["log"]["done"]["captured"] == 1
    assert verdict["badPng"] == []
    assert verdict["manifest"] is (target not in {"root", "missing", "truncated"})
    assert verdict["ok"] is (expected_problem is None)
    assert exit_code == (0 if expected_problem is None else 6)
    if expected_problem is None:
        assert verdict["problems"] == []
    else:
        assert gp.MANIFEST_NAME in verdict["problems"][0]
        assert expected_problem in verdict["problems"][0]
        if target == "shot":
            assert len(verdict["problems"]) == 1


@pytest.mark.parametrize(("lighting", "recorded", "problem"), [
    ("clear", "clear", None),
    ("overcast", "overcast", None),
    ("lowsun", "lowsun", None),
    ("LP_Clear", "LP_Clear", None),
    ("overcast", "clear", "manifest lighting mismatch: got 'clear', expected 'overcast'"),
    ("overcast", None, "manifest lighting missing (expected 'overcast')"),
    ("overcast", "", "manifest lighting missing (expected 'overcast')"),
    ("overcast", 42, "manifest lighting unknown: got 42, expected 'overcast'"),
    ("foggy", "foggy", "manifest lighting unknown: got 'foggy', expected 'foggy'"),
])
def test_cli_verify_manifest_lighting(tmp_path, capsys, monkeypatch, lighting, recorded, problem):
    folder, poses, log = make_run(tmp_path, n=1, lighting=lighting)
    pose_file = tmp_path / "poses.json"
    pose_file.write_text(json.dumps({"poses": poses}), encoding="utf-8")
    monkeypatch.setattr(gp, "data_paths", lambda region: {"data_out": pose_file})
    log_path = tmp_path / "Player.log"
    log_path.write_text(log, encoding="utf-8")
    manifest_path = folder / gp.MANIFEST_NAME
    manifest = load(manifest_path)
    if recorded is None:
        del manifest["lighting"]
    else:
        manifest["lighting"] = recorded
    manifest_path.write_text(json.dumps(manifest), encoding="utf-8")

    exit_code = gp.main(["verify", "--dir", str(folder), "--log", str(log_path), "--run", RUN, "--lighting", lighting])
    verdict = json.loads(capsys.readouterr().out)
    assert exit_code == (0 if problem is None else 6)
    assert verdict["problems"] == ([] if problem is None else [problem])
    assert verdict["pngs"] == 1
    assert verdict["log"]["done"]["captured"] == 1


@pytest.mark.parametrize("case", ["full", "signature_only", "ihdr_only", "bad_zlib", "bad_filter", "missing_iend", "bad_crc"])
def test_cli_verify_png_integrity(tmp_path, capsys, monkeypatch, case):
    folder, poses, log = make_run(tmp_path, n=1)
    pose_file = tmp_path / "poses.json"
    pose_file.write_text(json.dumps({"poses": poses}), encoding="utf-8")
    monkeypatch.setattr(gp, "data_paths", lambda region: {"data_out": pose_file})
    log_path = tmp_path / "Player.log"
    log_path.write_text(log, encoding="utf-8")
    filename = gp.frame_name(poses[0], "overcast")
    full = (folder / filename).read_bytes()
    header = full[:33]
    invalid_rows = b"\x05" + bytes(8 * 9 - 1)
    samples = {
        "full": full,
        "signature_only": full[:8] + bytes(80),
        "ihdr_only": header,
        "bad_zlib": header + png_chunk(b"IDAT", b"not zlib") + png_chunk(b"IEND", b""),
        "bad_filter": header + png_chunk(b"IDAT", zlib.compress(invalid_rows)) + png_chunk(b"IEND", b""),
        "missing_iend": full[:-12],
        "bad_crc": full[:-1] + bytes([full[-1] ^ 1]),
    }
    (folder / filename).write_bytes(samples[case])

    exit_code = gp.main(["verify", "--dir", str(folder), "--log", str(log_path), "--run", RUN, "--lighting", "overcast"])
    verdict = json.loads(capsys.readouterr().out)
    assert exit_code == (0 if case == "full" else 6)
    assert verdict["badPng"] == ([] if case == "full" else [filename])
    assert verdict["ok"] is (case == "full")


@pytest.mark.parametrize(("actual", "recorded", "problem"), [
    ((1280, 960), {"width": 1280, "height": 960}, None),
    ((1280, 720), {"width": 1280, "height": 960}, "expected 1280x960, read 1280x720"),
    ((1024, 960), {"width": 1280, "height": 960}, "expected 1280x960, read 1024x960"),
    ((640, 480), {"width": 640, "height": 480}, None),
    ((1280, 960), {"height": 960}, "dimensions missing"),
    ((1280, 960), {"width": 1280}, "dimensions missing"),
    ((1280, 960), {"width": 0, "height": 960}, "invalid manifest shot dimensions"),
    ((1280, 960), {"width": 1280, "height": -1}, "invalid manifest shot dimensions"),
    ((1280, 960), {"width": "1280", "height": 960}, "invalid manifest shot dimensions"),
    ((1280, 960), {"width": 1280, "height": 960.0}, "invalid manifest shot dimensions"),
    ((1280, 960), {"width": 1280, "height": None}, "invalid manifest shot dimensions"),
    ((1280, 960), {"width": 1280, "height": 2**31}, "invalid manifest shot dimensions"),
    ((1280, 1), {"width": 1280, "height": True}, "invalid manifest shot dimensions"),
])
def test_cli_verify_manifest_dimensions(tmp_path, capsys, monkeypatch, actual, recorded, problem):
    folder, poses, log = make_run(tmp_path, n=2, lighting="clear")
    pose_file = tmp_path / "poses.json"
    pose_file.write_text(json.dumps({"poses": poses}), encoding="utf-8")
    monkeypatch.setattr(gp, "data_paths", lambda region: {"data_out": pose_file})
    log_path = tmp_path / "Player.log"
    manifest_path = folder / gp.MANIFEST_NAME
    manifest = load(manifest_path)
    shot = manifest["shots"][0]
    filename = shot["file"]
    # Reverse the manifest order and give the two files different sizes. TIMEOUT still has a capture.
    del shot["width"], shot["height"]
    shot.update(recorded, status="TIMEOUT")
    manifest["shots"].reverse()
    manifest["timeout"] = 1
    manifest_path.write_text(json.dumps(manifest), encoding="utf-8")
    log_path.write_text(log.replace(" timeout=0 ", " timeout=1 "), encoding="utf-8")
    (folder / filename).write_bytes(png(1, *actual))

    exit_code = gp.main(["verify", "--dir", str(folder), "--log", str(log_path), "--run", RUN, "--lighting", "clear"])
    verdict = json.loads(capsys.readouterr().out)
    assert verdict["badPng"] == []
    assert exit_code == (0 if problem is None else 6)
    if problem is None:
        assert verdict["problems"] == []
    else:
        assert len(verdict["problems"]) == 1
        assert filename in verdict["problems"][0] and problem in verdict["problems"][0]


@pytest.mark.parametrize("lighting", ["clear", "overcast"])
@pytest.mark.parametrize("case", [
    "reordered", "swapped", "id_mismatch", "index_mismatch", "id_missing", "index_missing",
    "id_number", "id_null", "index_string", "index_float", "index_bool", "index_null",
])
def test_cli_verify_manifest_shot_identity(tmp_path, capsys, monkeypatch, lighting, case):
    folder, poses, log = make_run(tmp_path, n=2, lighting=lighting)
    pose_file = tmp_path / "poses.json"
    pose_file.write_text(json.dumps({"poses": poses}), encoding="utf-8")
    monkeypatch.setattr(gp, "data_paths", lambda region: {"data_out": pose_file})
    log_path = tmp_path / "Player.log"
    log_path.write_text(log.replace(" timeout=0 ", " timeout=1 "), encoding="utf-8")
    manifest_path = folder / gp.MANIFEST_NAME
    manifest = load(manifest_path)
    first, second = manifest["shots"]
    second["status"] = "TIMEOUT"
    manifest["timeout"] = 1
    problems = []
    if case == "swapped":
        for field in ("id", "index"):
            first[field], second[field] = second[field], first[field]
        for shot, pose in ((second, poses[1]), (first, poses[0])):
            for field in ("id", "index"):
                problems.append(f"{shot['file']}: manifest shot {field} mismatch: "
                                f"got {shot[field]!r}, expected {pose[field]!r}")
    elif case != "reordered":
        field, variant = case.split("_", 1)
        planned = poses[0][field]
        prefix = f"{first['file']}: "
        if variant == "missing":
            del first[field]
            problems.append(f"{prefix}manifest shot {field} missing (expected {planned!r})")
        elif variant == "mismatch":
            first[field] = poses[1][field]
            problems.append(f"{prefix}manifest shot {field} mismatch: got {first[field]!r}, expected {planned!r}")
        else:
            first[field] = {"number": 100, "null": None, "string": "1", "float": 1.0, "bool": True}[variant]
            json_type = "string" if field == "id" else "integer"
            problems.append(f"{prefix}invalid manifest shot {field}: got {first[field]!r}, "
                            f"expected {planned!r} (JSON {json_type})")
    manifest["shots"].reverse()
    manifest_path.write_text(json.dumps(manifest), encoding="utf-8")

    exit_code = gp.main(["verify", "--dir", str(folder), "--log", str(log_path), "--run", RUN,
                         "--lighting", lighting, "--only", "1-2"])
    output = capsys.readouterr()
    verdict = json.loads(output.out)
    assert output.err == ""
    assert exit_code == (6 if problems else 0)
    assert verdict["ok"] is (not problems)
    assert verdict["pngs"] == verdict["planned"] == verdict["log"]["done"]["captured"] == 2
    assert verdict["manifest"] and verdict["settleTimeouts"] == 1
    assert verdict["problems"] == problems


@pytest.mark.parametrize("lighting", ["clear", "overcast"])
@pytest.mark.parametrize(("case", "captured", "shots", "pngs", "done_captured"), [
    ("clean", 2, 2, 2, 2),
    ("timeout", 2, 2, 2, 2),
    ("missing", None, 2, 2, 2),
    ("zero", 0, 2, 2, 2),
    ("low", 1, 2, 2, 2),
    ("high", 3, 2, 2, 2),
    ("bool", True, 2, 2, 2),
    ("text", "2", 2, 2, 2),
    ("negative", -1, 2, 2, 2),
    ("float", 2.0, 2, 2, 2),
    ("null", None, 2, 2, 2),
    ("missing-shot", 2, 1, 2, 2),
    ("bad-png", 2, 2, 1, 2),
    ("wrong-done", 2, 2, 2, 1),
])
def test_cli_verify_capture_counts(tmp_path, capsys, monkeypatch, lighting, case, captured, shots, pngs, done_captured):
    folder, poses, log = make_run(tmp_path, n=2, lighting=lighting)
    pose_file = tmp_path / "poses.json"
    pose_file.write_text(json.dumps({"poses": poses}), encoding="utf-8")
    monkeypatch.setattr(gp, "data_paths", lambda region: {"data_out": pose_file})
    manifest_path = folder / gp.MANIFEST_NAME
    manifest = load(manifest_path)
    manifest["captured"] = captured
    if case == "missing":
        del manifest["captured"]
    if case == "timeout":
        manifest["shots"][1]["status"] = "TIMEOUT"
        manifest["timeout"] = 1
        log = log.replace(" timeout=0 ", " timeout=1 ")
    if case == "missing-shot":
        manifest["shots"].pop()
    if case == "bad-png":
        (folder / manifest["shots"][1]["file"]).write_bytes(gp.PNG_MAGIC)
    manifest_path.write_text(json.dumps(manifest), encoding="utf-8")
    log_path = tmp_path / "Player.log"
    log_path.write_text(log.replace(" captured=2 ", f" captured={done_captured} ") +
                        "\n[G3POSE] DONE run=other captured=9 failed=0 timeout=0 dir=x", encoding="utf-8")

    exit_code = gp.main(["verify", "--dir", str(folder), "--log", str(log_path), "--run", RUN,
                         "--lighting", lighting, "--only", "1-2"])
    output = capsys.readouterr()
    verdict = json.loads(output.out)
    valid = case in ("clean", "timeout")
    assert output.err == ""
    assert exit_code == (0 if valid else 6)
    assert verdict["ok"] is valid
    assert verdict["planned"] == verdict["pngs"] == 2
    assert verdict["settleTimeouts"] == manifest["timeout"]
    assert verdict["log"]["done"]["captured"] == done_captured
    if valid:
        assert verdict["problems"] == []
    else:
        value = "<missing>" if case == "missing" else repr(captured)
        details = (f"run={RUN}: manifest.json: captured={value}, OK/TIMEOUT shots={shots}, "
                   f"verified PNGs={pngs}, DONE captured={done_captured}")
        assert any(problem.startswith(details) for problem in verdict["problems"])


@pytest.mark.parametrize("lighting", ["clear", "overcast"])
@pytest.mark.parametrize(("shot_timeouts", "manifest_timeout", "done_timeout", "expected_problems"), [
    (0, 0, 0, []),
    (1, 1, 1, []),
    (1, 0, 1, ["manifest.json: timeout=0"]),
    (1, 1, 0, [f"DONE run={RUN} timeout=0"]),
    (1, 0, 0, ["manifest.json: timeout=0", f"DONE run={RUN} timeout=0"]),
    (0, 1, 1, ["manifest.json: timeout=1", f"DONE run={RUN} timeout=1"]),
    (1, "missing", 1, ["manifest.json: missing timeout"]),
    (1, -1, 1, ["manifest.json: invalid timeout -1"]),
    (1, "1", 1, ["manifest.json: invalid timeout '1'"]),
    (1, "bad", 1, ["manifest.json: invalid timeout 'bad'"]),
    (1, True, 1, ["manifest.json: invalid timeout True"]),
    (0, False, 0, ["manifest.json: invalid timeout False"]),
    (1, 1.0, 1, ["manifest.json: invalid timeout 1.0"]),
    (0, None, 0, ["manifest.json: invalid timeout None"]),
])
def test_cli_verify_settle_timeout_counts(tmp_path, capsys, monkeypatch, lighting, shot_timeouts,
                                          manifest_timeout, done_timeout, expected_problems):
    folder, poses, log = make_run(tmp_path, n=2, lighting=lighting)
    pose_file = tmp_path / "poses.json"
    pose_file.write_text(json.dumps({"poses": poses}), encoding="utf-8")
    monkeypatch.setattr(gp, "data_paths", lambda region: {"data_out": pose_file})
    manifest_path = folder / gp.MANIFEST_NAME
    manifest = load(manifest_path)
    if shot_timeouts:
        manifest["shots"][1]["status"] = "TIMEOUT"
    if manifest_timeout == "missing":
        del manifest["timeout"]
    else:
        manifest["timeout"] = manifest_timeout
    manifest_path.write_text(json.dumps(manifest), encoding="utf-8")
    log_path = tmp_path / "Player.log"
    # A later DONE from another run must not influence the verdict.
    log_path.write_text(log.replace(" timeout=0 ", f" timeout={done_timeout} ") +
                        "\n[G3POSE] DONE run=other captured=2 failed=0 timeout=9 dir=x", encoding="utf-8")

    exit_code = gp.main(["verify", "--dir", str(folder), "--log", str(log_path), "--run", RUN, "--lighting", lighting])
    output = capsys.readouterr()
    verdict = json.loads(output.out)
    assert not output.err
    assert verdict["planned"] == verdict["pngs"] == 2
    assert verdict["manifest"] and verdict["badPng"] == [] and verdict["duplicateFrames"] == []
    assert verdict["log"]["done"]["timeout"] == done_timeout
    assert verdict["settleTimeouts"] == shot_timeouts
    assert verdict["ok"] is (not expected_problems)
    assert exit_code == (6 if expected_problems else 0)
    assert len(verdict["problems"]) == len(expected_problems)
    for problem, expected in zip(verdict["problems"], expected_problems):
        assert expected in problem


@pytest.mark.parametrize("lighting", ["clear", "overcast"])
@pytest.mark.parametrize(("failed", "done_failed", "problem_fragments"), [
    (0, 0, []),
    ("missing", 0, ["manifest.json: missing failed"]),
    (None, 0, ["manifest.json: invalid failed None"]),
    (-1, 0, ["manifest.json: invalid failed -1"]),
    (0.9, 0, ["manifest.json: invalid failed 0.9"]),
    (0.0, 0, ["manifest.json: invalid failed 0.0"]),
    (False, 0, ["manifest.json: invalid failed False"]),
    (True, 0, ["manifest.json: invalid failed True"]),
    ("brak", 0, ["manifest.json: invalid failed 'brak'"]),
    ("0", 0, ["manifest.json: invalid failed '0'"]),
    (1, 1, ["manifest.json: failed=1: render error", "DONE failed=1"]),
    (1, 0, ["manifest.json: failed=1: render error", f"failed=1, but player log DONE run={RUN} failed=0",
            f"player log: DONE run={RUN} failed=0, but manifest.json shots list 0 FAIL frame(s) and errors list 1"]),
    (0, 1, [f"failed=0, but player log DONE run={RUN} failed=1",
            f"player log: DONE run={RUN} failed=1, but manifest.json shots list 0 FAIL frame(s) and errors list 0",
            "DONE failed=1"]),
])
def test_cli_verify_failed_counts(tmp_path, capsys, monkeypatch, lighting, failed, done_failed, problem_fragments):
    folder, poses, log = make_run(tmp_path, n=2, lighting=lighting, failed=done_failed)
    pose_file = tmp_path / "poses.json"
    pose_file.write_text(json.dumps({"poses": poses}), encoding="utf-8")
    monkeypatch.setattr(gp, "data_paths", lambda region: {"data_out": pose_file})
    manifest_path = folder / gp.MANIFEST_NAME
    manifest = load(manifest_path)
    if type(failed) is int and failed == 1:
        manifest["errors"] = ["render error"]
    if failed == "missing":
        del manifest["failed"]
    else:
        manifest["failed"] = failed
    manifest_path.write_text(json.dumps(manifest), encoding="utf-8")
    log_path = tmp_path / "Player.log"
    log_path.write_text(log + "\n[G3POSE] DONE run=other captured=2 failed=9 timeout=0 dir=x", encoding="utf-8")

    exit_code = gp.main(["verify", "--dir", str(folder), "--log", str(log_path), "--run", RUN, "--lighting", lighting])
    output = capsys.readouterr()
    verdict = json.loads(output.out)
    assert output.err == ""
    assert verdict["planned"] == verdict["pngs"] == 2
    assert verdict["manifest"] and verdict["badPng"] == [] and verdict["duplicateFrames"] == []
    assert verdict["log"]["done"]["failed"] == done_failed
    assert verdict["settleTimeouts"] == 0
    assert verdict["ok"] is (not problem_fragments)
    assert exit_code == (6 if problem_fragments else 0)
    assert len(verdict["problems"]) == len(problem_fragments)
    for problem, expected in zip(verdict["problems"], problem_fragments):
        assert expected in problem


@pytest.mark.parametrize("lighting", ["clear", "overcast"])
@pytest.mark.parametrize(("shot", "expected_problems"), [
    ({"status": "FAIL"}, ["manifest.json: failed=0, but shots list 1 FAIL frame(s)",
                          f"player log: DONE run={RUN} failed=0, but manifest.json shots list 1 FAIL frame(s)"]),
    ({}, ["shots[2].status=<missing>"]),
    ({"status": "SKIPPED"}, ["shots[2].status='SKIPPED'"]),
    ({"status": ["OK"]}, ["shots[2].status=['OK']"]),
    ({"status": "OK", "file": ""}, ["shots[2].file=''"]),
    ({"status": "OK", "file": 7}, ["shots[2].file=7"]),
    ({"status": "TIMEOUT"}, ["shots[2].file=<missing>"]),
    ({"status": "TIMEOUT", "file": "frame.jpg"}, ["shots[2].file='frame.jpg'"]),
])
def test_cli_verify_rejects_malformed_manifest_shot(tmp_path, capsys, monkeypatch, lighting, shot, expected_problems):
    folder, poses, log = make_run(tmp_path, n=2, lighting=lighting)
    pose_file = tmp_path / "poses.json"
    pose_file.write_text(json.dumps({"poses": poses}), encoding="utf-8")
    monkeypatch.setattr(gp, "data_paths", lambda region: {"data_out": pose_file})
    manifest_path = folder / gp.MANIFEST_NAME
    manifest = load(manifest_path)
    manifest["shots"].append(shot)
    manifest_path.write_text(json.dumps(manifest), encoding="utf-8")
    log_path = tmp_path / "Player.log"
    log_path.write_text(log, encoding="utf-8")

    assert gp.main(["verify", "--dir", str(folder), "--log", str(log_path), "--run", RUN, "--lighting", lighting]) == 6
    output = capsys.readouterr()
    verdict = json.loads(output.out)
    assert output.err == "" and not verdict["ok"]
    assert verdict["planned"] == verdict["pngs"] == 2
    for problem in expected_problems:
        assert any(problem in actual for actual in verdict["problems"]), verdict["problems"]


def test_verify_png_rgba_with_split_idat_and_partial_rows():
    width, height = 257, 129
    header = png_chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0))
    row = b"\xff\x22\xab\x80" * width
    rows = b"\x00" + row + (b"\x02" + bytes(width * 4)) * (height - 1)
    compressed = zlib.compress(rows)
    png_data = (gp.PNG_MAGIC + header + png_chunk(b"IDAT", compressed[:5])
                + png_chunk(b"IDAT", compressed[5:]) + png_chunk(b"IEND", b""))
    assert gp.capture_png_signature(png_data) == ((width, height), hashlib.sha256(row * height).digest())


@pytest.mark.parametrize(("color", "samples", "color_key", "rgba"), [
    (0, (17, 91), None, (17, 17, 17, 255, 91, 91, 91, 255)),
    (0, (17, 91), (91,), (17, 17, 17, 255, 91, 91, 91, 0)),
    (2, (17, 91, 88, 17, 90, 88), None, (17, 91, 88, 255, 17, 90, 88, 255)),
    (2, (17, 91, 88, 17, 90, 88), (17, 91, 88), (17, 91, 88, 0, 17, 90, 88, 255)),
    (4, (17, 42, 91, 255), None, (17, 17, 17, 42, 91, 91, 91, 255)),
])
def test_verify_png_normalizes_channel_layout_and_preserves_alpha(color, samples, color_key, rgba):
    def frame(color_type, row, transparency=b""):
        header = png_chunk(b"IHDR", struct.pack(">IIBBBBB", 2, 1, 8, color_type, 0, 0, 0))
        return (gp.PNG_MAGIC + header + transparency + png_chunk(b"IDAT", zlib.compress(b"\x00" + bytes(row)))
                + png_chunk(b"IEND", b""))

    trns = png_chunk(b"tRNS", struct.pack(">" + "H" * len(color_key), *color_key)) if color_key else b""
    signature = gp.capture_png_signature(frame(color, samples, trns))
    assert signature == gp.capture_png_signature(frame(6, rgba))
    assert signature != gp.capture_png_signature(frame(6, (*rgba[:-1], rgba[-1] ^ 1)))


# ---------------------------------------------------------------- scripts/g3-poses.ps1 -Exe against a stand-in player

PWSH = os.environ.get("KAMION_PWSH") or shutil.which("pwsh")
needs_pwsh = pytest.mark.skipif(not PWSH or os.name == "nt", reason="needs PowerShell 7 (pwsh / KAMION_PWSH) on a POSIX host")


def run_ps(tmp_path: Path, mode: str, *extra: str, exe: bool = True):
    fake = tmp_path / "Kamion.exe"
    if exe:
        fake.write_text("#!" + sys.executable + "\n" + (REPO / "tests/gate3/fake_g3_player.py").read_text(encoding="utf-8"), encoding="utf-8")
        fake.chmod(fake.stat().st_mode | stat.S_IXUSR)
    # UNITY_EDITOR_ROOT: scripts/env.ps1 builds Windows tool paths from it (its C:\ default does not resolve on POSIX).
    env = {**os.environ, "KAMION_ARTIFACTS_DIR": str(tmp_path / "artifacts"), "G3_FAKE_REPO": str(REPO), "G3_FAKE_MODE": mode,
           "UNITY_EDITOR_ROOT": str(tmp_path / "no-unity"), "NO_COLOR": "1"}
    r = subprocess.run([PWSH, "-NoProfile", "-File", str(REPO / "scripts/g3-poses.ps1"), "-Exe", str(fake), "-SkipCompare", *extra],
                       env=env, capture_output=True, text=True, timeout=300)
    roots = sorted((tmp_path / "artifacts/g3-poses/win").glob("*")) if (tmp_path / "artifacts/g3-poses/win").is_dir() else []
    return r, (roots[-1] if roots else None)


@needs_pwsh
def test_ps1_dry_run_needs_no_exe(tmp_path):
    r, root = run_ps(tmp_path, "ok", "-DryRun", exe=False)
    assert r.returncode == 0, r.stdout + r.stderr
    assert "WINDOWS player" in r.stdout and "46/46 poses, tier High" in r.stdout
    assert r.stdout.count("would run [") == 2 and "-lighting overcast" in r.stdout and "-lighting clear" in r.stdout
    assert root is None                                           # a dry run writes nothing
    r, _ = run_ps(tmp_path, "ok", "-DryRun", "-Lighting", "dusk", exe=False)
    assert r.returncode == 2
    r, _ = run_ps(tmp_path, "ok", "-Serial", "X", "-DryRun", exe=False)      # -Exe and -Serial exclude each other
    assert r.returncode != 0 and "Parameter set cannot be resolved" in (r.stdout + r.stderr)
    r, _ = run_ps(tmp_path, "ok", exe=False)                                 # real run without the exe
    assert r.returncode == 2 and "-Exe not found" in r.stdout


@needs_pwsh
def test_ps1_full_run_collects_all_frames_per_lighting(tmp_path):
    r, root = run_ps(tmp_path, "ok", "-Width", "640")
    assert r.returncode == 0, r.stdout + r.stderr
    res = json.loads((root / "g3poses-result.json").read_text(encoding="utf-8-sig"))
    assert res["valid"] is True and res["platform"] == "windows" and res["tier"] == "High" and res["posesPlanned"] == 46
    assert [x["status"] for x in res["runs"]] == ["DONE", "DONE"]
    for light in ("overcast", "clear"):
        assert len(list((root / light).glob("*.png"))) == 46
        shots = load(root / light / "manifest.json")["shots"]
        assert (shots[0]["width"], shots[0]["height"]) == (640, 480)
        assert (root / f"Player-{light}.log").is_file()
    assert (root / "overcast" / "07_sbs-g3-a-1406533339711789_overcast.png").is_file() or \
        any(f.name.startswith("07_") for f in (root / "overcast").glob("*.png"))


@needs_pwsh
@pytest.mark.parametrize("mode,status", [("missing", "INCOMPLETE"), ("exception", "INCOMPLETE"), ("refused", "REFUSED_BY_GAME"), ("hang", "TIMEOUT")])
def test_ps1_exit_6_on_missing_png_exception_refusal_timeout(tmp_path, mode, status):
    r, root = run_ps(tmp_path, mode, "-Only", "1-3", "-Lighting", "overcast", "-TimeoutSeconds", "6")
    assert r.returncode == 6, r.stdout + r.stderr
    res = json.loads((root / "g3poses-result.json").read_text(encoding="utf-8-sig"))
    assert res["valid"] is False and res["runs"][0]["status"] == status and res["runs"][0]["problems"]
    if mode == "hang":
        assert "TIMEOUT" in r.stdout
