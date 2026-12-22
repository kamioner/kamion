"""scripts/postbuild-windows.py (ADR 0276): content hash of Kamion_Data, build-id.json, region launchers. No Unity.

    uv run --no-project --with pytest pytest tests/dist -q
"""
from __future__ import annotations

import hashlib
import importlib.util
import json
import os
import shutil
import subprocess
import sys
import time
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[2]


def load():
    spec = importlib.util.spec_from_file_location("postbuild_windows_t", REPO / "scripts" / "postbuild-windows.py")
    m = importlib.util.module_from_spec(spec)
    sys.modules[spec.name] = m
    spec.loader.exec_module(m)
    return m


pb = load()
SHA = "e28533ca31"

# The real line of BuildCommands.BuildWindowsPlayer (d67-full build of INTEGRATION-2026-11-15-int-pc-s23, shortened).
LOG_LINE = ("[BUILD] Windows x64 \u2192 C:/kamion/artifacts/win/kamion-0.1.0-e28533ca31-regions/Kamion.exe "
            "(development=False, worldHigh=True) scenes=[Assets/_Project/Scenes/Boot.unity, "
            "Assets/_Project/Scenes/DrivingLab.unity, Assets/_Generated/World/bialystok-industrial-c/WorldC.unity, "
            "Assets/_Generated/World/bialystok-industrial-c/WorldC_High.unity, "
            "Assets/_Generated/World/dk65-01/World_dk65-01.unity, Assets/_Generated/World/dk65-01/World_dk65-01_High.unity, "
            "Assets/_Generated/World/knyszyn/World_knyszyn.unity, Assets/_Generated/World/knyszyn/World_knyszyn_High.unity, "
            "Assets/_Generated/World/knyszyn-w/World_knyszyn-w.unity]")


def make_build(root: Path, data: dict[str, bytes] | None = None) -> Path:
    b = root / f"kamion-0.1.0-{SHA}-regions"
    files = {
        "Kamion.exe": b"MZ stub",
        "UnityPlayer.dll": b"MZ player",
        "Kamion_Data/globalgamemanagers": b"ggm",
        "Kamion_Data/level0": b"scene0",
        "Kamion_Data/Managed/Assembly-CSharp.dll": b"MZ managed",
        "Kamion_Data/Plugins/x86_64/x.pdb": b"pdb in data - not hashed (not shipped)",
        "Kamion_Data/StreamingAssets/a b/\u017c\u00f3\u0142w.txt": b"unicode path",
        "Kamion_BurstDebugInformation_DoNotShip/Data/x.txt": b"dbg",
    }
    files.update(data or {})
    for rel, d in files.items():
        p = b / rel
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_bytes(d)
    return b


def test_manifest_scope_sorted_and_hash_definition(tmp_path):
    b = make_build(tmp_path)
    entries = pb.data_manifest(b)
    paths = [e[0] for e in entries]
    assert all(p.startswith("Kamion_Data/") for p in paths)
    assert not any(p.endswith(".pdb") for p in paths)
    assert paths == sorted(paths, key=lambda p: p.encode("utf-8"))
    assert len(paths) == 4
    text = "".join(f"{hashlib.sha256((b / p).read_bytes()).hexdigest()}  {p}\n" for p in paths)
    full = hashlib.sha256(text.encode("utf-8")).hexdigest()
    doc = pb.build_id(entries, SHA)
    assert doc["contentSha256"] == full and doc["contentHash"] == full[:12]
    assert doc["contentFiles"] == 4 and doc["gitSha"] == SHA and doc["schema"] == "kamion/build-id/1"


def test_hash_ignores_root_files_and_its_own_output(tmp_path):
    """build-id.json / launchers / the manifest live next to the exe: writing them never changes the hash."""
    b = make_build(tmp_path)
    before = pb.build_id(pb.data_manifest(b), SHA)["contentSha256"]
    pb.write_build_id(b, pb.data_manifest(b), SHA)
    pb.write_launchers(b, ["knyszyn"])
    (b / "build.json").write_text("{}")
    (b / "Kamion.exe").write_bytes(b"MZ another stub")
    assert pb.build_id(pb.data_manifest(b), SHA)["contentSha256"] == before
    assert (b / "Kamion_Data.sha256").read_text().count("\n") == 4


def test_any_data_change_changes_the_hash(tmp_path):
    a = pb.build_id(pb.data_manifest(make_build(tmp_path / "a")), SHA)["contentHash"]
    b = pb.build_id(pb.data_manifest(make_build(tmp_path / "b", {"Kamion_Data/level0": b"scene0 "})), SHA)["contentHash"]
    c = pb.build_id(pb.data_manifest(make_build(tmp_path / "c", {"Kamion_Data/level1": b"new"})), SHA)["contentHash"]
    d_dir = make_build(tmp_path / "d")
    (d_dir / "Kamion_Data/level0").rename(d_dir / "Kamion_Data/level9")       # same bytes, other name
    d = pb.build_id(pb.data_manifest(d_dir), SHA)["contentHash"]
    assert len({a, b, c, d}) == 4


def test_regions_from_log_expanded_low_scenes_in_order(tmp_path):
    log = "noise\n[BUILD] regions (3/4 in the APK): dk65-01, knyszyn, knyszyn-w, missing-one\n" + LOG_LINE + "\nmore\n"
    assert pb.regions_from_log(log) == ["bialystok-industrial-c", "dk65-01", "knyszyn", "knyszyn-w"]
    no_regions = "[BUILD] Windows x64 \u2192 x/Kamion.exe (development=False, worldHigh=True) scenes=[Assets/_Project/Scenes/Boot.unity]"
    assert pb.regions_from_log(no_regions) == []
    with pytest.raises(pb.PostBuildError):
        pb.regions_from_log("BUILD_RESULT: Succeeded")


def test_launchers_window_and_one_per_region(tmp_path):
    b = make_build(tmp_path)
    written, skipped = pb.write_launchers(b, ["knyszyn", "dk65-01", "bad id & del *", "okno", "korytarz", "d3d12"])
    assert written == ["Kamion-okno.cmd", "Kamion-d3d12.cmd", "Kamion-knyszyn.cmd", "Kamion-dk65-01.cmd"]
    assert skipped == ["bad id & del *", "okno", "korytarz", "d3d12"]
    k = (b / "Kamion-knyszyn.cmd").read_bytes().decode("ascii")
    # Region launchers force no screen mode (settings file / PlayerSettings: borderless full screen, Alt+Enter).
    assert 'set launch="%~dp0Kamion.exe" -scene knyszyn %*\r\n' in k
    assert "WaitForExit(2000)" in k
    w = (b / "Kamion-okno.cmd").read_bytes().decode("ascii")
    # The windowed launcher keeps a 1600x900 starting window (resizable via PlayerSettings.resizableWindow).
    assert 'set launch="%~dp0Kamion.exe" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 %*\r\n' in w


@pytest.mark.skipif(sys.platform != "win32", reason="Windows CMD launcher")
def test_early_exit_and_live_process(tmp_path):
    build = tmp_path / "Łódź i żółć"
    cwd = tmp_path / "obcy katalog"
    build.mkdir()
    cwd.mkdir()
    launcher = build / "test.cmd"
    launcher.write_bytes(pb.launcher_text(r"/d /c .\stub.cmd").encode("ascii"))

    def run(mode):
        return subprocess.run(
            f'cmd.exe /d /s /c ""{launcher}" {mode} "dwa slowa""',
            cwd=cwd, stdin=subprocess.DEVNULL, capture_output=True, timeout=15,
        )

    missing = run("missing")
    assert missing.returncode == 1 and b"Brak Kamion.exe" in missing.stderr
    assert b"Zbierz-logi.cmd" in missing.stderr
    shutil.copyfile(os.environ["COMSPEC"], build / pb.EXE_NAME)
    (cwd / "stub.cmd").write_text(
        '@echo off\n>>starts.txt echo %1:%~2\nif "%1"=="fail" exit /b 23\n'
        'ping.exe -n 5 127.0.0.1 >nul\necho done>done.txt\n', encoding="ascii",
    )
    failed = run("fail")
    assert failed.returncode == 23 and b"kod 23" in failed.stderr
    assert b"Zbierz-logi.cmd" in failed.stderr
    live = run("live")
    done = cwd / "done.txt"
    assert live.returncode == 0 and not live.stderr and not done.exists()
    deadline = time.monotonic() + 8
    while not done.exists() and time.monotonic() < deadline:
        time.sleep(0.1)
    assert done.exists()
    assert (cwd / "starts.txt").read_text().splitlines() == ["fail:dwa slowa", "live:dwa slowa"]


@pytest.mark.skipif(sys.platform != "win32", reason="Windows CMD launcher")
@pytest.mark.parametrize("name,payload", [
    ("Kamion-petla.cmd", lambda: pb.LOOP_BYTES),
    ("Kamion-korytarz.cmd", lambda: pb.CORRIDOR_TEXT.encode("ascii")),
    ("Kamion-korytarz-d3d12.cmd", lambda: pb.corridor_d3d12_text().encode("ascii")),
    ("Kamion-petla-ktl.cmd", lambda: pb.KTL_TEST_BYTES),
])
def test_loop_and_corridor_launchers_report_missing_exe(tmp_path, name, payload):
    build = tmp_path / "Łódź i żółć"
    cwd = tmp_path / "obcy katalog"
    build.mkdir()
    cwd.mkdir()
    launcher = build / name
    launcher.write_bytes(payload())
    proc = subprocess.run(
        f'cmd.exe /d /s /c ""{launcher}""',
        cwd=cwd, stdin=subprocess.DEVNULL, capture_output=True, timeout=15,
    )
    assert proc.returncode == 1
    assert b"Brak Kamion.exe" in proc.stderr
    assert b"Zbierz-logi.cmd" in proc.stderr


def test_only_the_window_launcher_forces_a_screen_mode(tmp_path):
    written, _ = pb.write_launchers(tmp_path, ["knyszyn", "knyszyn-s", "dk65-01"])
    for name in written:
        text = (tmp_path / name).read_bytes().decode("ascii")
        forced = "-screen-" in text or "-window-mode" in text or "-popupwindow" in text
        assert forced == (name == pb.WINDOW_LAUNCHER), name


def test_cli_writes_build_id_and_check(tmp_path, capsys):
    b = make_build(tmp_path)
    log = tmp_path / "build.log"
    log.write_text(LOG_LINE + "\n", encoding="utf-8")
    assert pb.main([str(b), "--log", str(log), "--git-sha", SHA]) == 0
    out = json.loads(capsys.readouterr().out)
    assert out["regionIds"] == ["bialystok-industrial-c", "dk65-01", "knyszyn", "knyszyn-w"]
    assert "Kamion-knyszyn-w.cmd" in out["launchers"] and (b / "Kamion-knyszyn-w.cmd").is_file()
    doc = json.loads((b / "build-id.json").read_text(encoding="utf-8"))
    assert doc["contentHash"] == out["contentHash"] and len(doc["contentHash"]) == 12
    assert pb.main([str(b), "--check"]) == 0
    capsys.readouterr()
    (b / "Kamion_Data/level0").write_bytes(b"patched")
    assert pb.main([str(b), "--check"]) == 1
    capsys.readouterr()
    assert pb.main([str(b), "--check", "--check-manifest"]) == 1
    mismatches = json.loads(capsys.readouterr().out)["mismatches"]
    assert "contentSha256" in mismatches and "Kamion_Data.sha256" in mismatches


@pytest.mark.parametrize(("variant", "diagnostic"), [
    ("canonical", None),
    ("missing", "file missing"),
    ("missing-row", "length differs"),
    ("truncated-row", "length differs"),
    ("wrong-hash", "bytes differ"),
    ("crlf", "length differs"),
])
def test_check_manifest_validates_saved_bytes(tmp_path, capsys, variant, diagnostic):
    build = make_build(tmp_path)
    assert pb.main([str(build)]) == 0
    capsys.readouterr()
    manifest = build / "Kamion_Data.sha256"
    canonical = manifest.read_bytes()
    if variant == "missing":
        manifest.unlink()
    elif variant == "missing-row":
        manifest.write_bytes(canonical.split(b"\n", 1)[1])
    elif variant == "truncated-row":
        manifest.write_bytes(canonical[:-5])
    elif variant == "wrong-hash":
        changed_digit = b"1" if canonical[:1] == b"0" else b"0"
        manifest.write_bytes(changed_digit + canonical[1:])
    elif variant == "crlf":
        manifest.write_bytes(canonical.replace(b"\n", b"\r\n"))

    def snapshot():
        return {p: (p.read_bytes(), p.stat().st_mtime_ns) for p in build.rglob("*") if p.is_file()}

    before = snapshot()
    assert pb.main([str(build), "--check"]) == 0
    assert json.loads(capsys.readouterr().out)["mismatches"] == []

    assert pb.main([str(build), "--check", "--check-manifest"]) == (0 if diagnostic is None else 1)
    result = capsys.readouterr()
    assert json.loads(result.out)["mismatches"] == ([] if diagnostic is None else [manifest.name])
    if diagnostic is not None:
        assert f"{manifest.name}: {diagnostic}" in result.err
    assert snapshot() == before


def test_manifest_option_without_check_does_not_run_postbuild(tmp_path, capsys):
    build = make_build(tmp_path)
    with pytest.raises(SystemExit) as exc:
        pb.main([str(build), "--check-manifest"])
    assert exc.value.code == 2
    assert "--check-manifest requires --check" in capsys.readouterr().err
    assert not (build / "build-id.json").exists()
    assert not (build / "Kamion_Data.sha256").exists()


def test_rerun_reconciles_region_launchers_with_build_log(tmp_path, capsys):
    wide = make_build(tmp_path / "wide")
    clean = make_build(tmp_path / "clean")
    log = tmp_path / "build.log"
    scenes = [pb.scene_path("dk65-03"), pb.scene_path("dk65-04")]

    def run(build, current_scenes):
        log.write_text(f"[BUILD] Windows x64 -> Kamion.exe scenes=[{', '.join(current_scenes)}]", encoding="utf-8")
        assert pb.main([str(build), "--log", str(log)]) == 0
        return json.loads(capsys.readouterr().out)

    def on_disk(build):
        return sorted(path.name for path in build.glob("*.cmd"))

    initial = run(wide, scenes)
    assert len(initial["launchers"]) == 4
    stale = wide / "Kamion-dk65-04.cmd"
    original = stale.read_bytes()
    control = run(clean, scenes[:1])
    narrowed = run(wide, scenes[:1])
    assert narrowed == control
    assert len(narrowed["launchers"]) == 3
    assert on_disk(wide) == on_disk(clean) == sorted(control["launchers"])

    assert run(wide, scenes) == initial
    assert stale.read_bytes() == original

    stale.write_bytes(original + b"rem Local customization\r\n")
    custom_hash = hashlib.sha256(stale.read_bytes()).hexdigest()
    assert run(wide, scenes[:1]) == control
    assert hashlib.sha256(stale.read_bytes()).hexdigest() == custom_hash

    assert pb.main([str(clean)]) == 0
    assert (clean / "Kamion-dk65-03.cmd").is_file()


@pytest.mark.parametrize("field", ["contentFiles", "contentBytes"])
@pytest.mark.parametrize("invalid", ["zero", "missing", "float", "string", "boolean"])
def test_check_rejects_invalid_recorded_counter(tmp_path, capsys, field, invalid):
    b = tmp_path
    path = b / "Kamion_Data" / "level0"
    path.parent.mkdir()
    path.write_bytes(b"x")
    doc = pb.write_build_id(b, pb.data_manifest(b), SHA)
    if invalid == "missing":
        del doc[field]
    else:
        doc[field] = {"zero": 0, "float": float(doc[field]), "string": str(doc[field]), "boolean": True}[invalid]
    p = b / pb.BUILD_ID
    payload = json.dumps(doc).encode("utf-8")
    p.write_bytes(payload)

    assert pb.main([str(b), "--check"]) == 1
    out = json.loads(capsys.readouterr().out)
    assert out["ok"] is False
    assert out["mismatches"] == [field]
    assert out["contentHash"] == out["recorded"] == doc["contentHash"]
    assert p.read_bytes() == payload


def test_check_accepts_original_v1_identity(tmp_path, capsys):
    # Original ADR 0276 shape, before the optional ODbL snapshot hash.
    data = b"scene"
    path = tmp_path / "Kamion_Data" / "level0"
    path.parent.mkdir()
    path.write_bytes(data)
    manifest = f"{hashlib.sha256(data).hexdigest()}  Kamion_Data/level0\n"
    full = hashlib.sha256(manifest.encode("utf-8")).hexdigest()
    doc = {
        "schema": "kamion/build-id/1",
        "gitSha": SHA,
        "contentHash": full[:12],
        "contentSha256": full,
        "contentFiles": 1,
        "contentBytes": 5,
        "scope": "Kamion_Data/ (sha256 manifest, sorted; *.pdb and *_DoNotShip excluded)",
    }
    (tmp_path / "build-id.json").write_text(json.dumps(doc), encoding="utf-8")

    assert pb.main([str(tmp_path), "--check"]) == 0
    assert json.loads(capsys.readouterr().out)["ok"] is True


@pytest.mark.parametrize(("invalid_log", "diagnostic"), [
    pytest.param(None, "build.log", id="missing"),
    pytest.param("BUILD_RESULT: Failed", "scenes=[...]", id="no-scene-list"),
    pytest.param(LOG_LINE[:-1], "scenes=[...]", id="truncated"),
    pytest.param(LOG_LINE[:-1] + "\n[BUILD_RESULT]", "scenes=[...]", id="truncated-before-next-line"),
    pytest.param(LOG_LINE.split("scenes=[")[0] + "scenes=[]", "empty scene list", id="empty-scene-list"),
])
def test_invalid_log_preserves_previous_outputs_and_allows_retry(tmp_path, capsys, invalid_log, diagnostic):
    b = make_build(tmp_path)
    log = tmp_path / "build.log"
    previous_log = tmp_path / "previous.log"
    previous_log.write_text(LOG_LINE, encoding="utf-8")
    assert pb.main([str(b), "--log", str(previous_log), "--git-sha", SHA]) == 0
    previous = json.loads(capsys.readouterr().out)

    products = [pb.BUILD_ID, pb.MANIFEST, *previous["launchers"]]
    launcher = b / pb.WINDOW_LAUNCHER
    launcher.write_bytes(launcher.read_bytes() + b"rem previous output\r\n")
    previous_hashes = {name: hashlib.sha256((b / name).read_bytes()).hexdigest() for name in products}
    previous_names = {path.name for path in b.iterdir()}

    (b / "Kamion_Data/level0").write_bytes(b"rebuilt scene")
    if invalid_log is not None:
        log.write_text(invalid_log, encoding="utf-8")
    args = [str(b), "--log", str(log), "--git-sha", SHA]
    result = pb.main(args)
    failure = capsys.readouterr()
    assert {name: hashlib.sha256((b / name).read_bytes()).hexdigest() for name in products} == previous_hashes
    assert {path.name for path in b.iterdir()} == previous_names
    assert result == 2
    assert failure.out == "" and diagnostic in failure.err

    log.write_text(LOG_LINE, encoding="utf-8")
    assert pb.main(args) == 0
    current = json.loads(capsys.readouterr().out)
    assert current["contentHash"] != previous["contentHash"]
    assert current["launchers"] == previous["launchers"]
    manifest = (b / pb.MANIFEST).read_bytes()
    assert hashlib.sha256(manifest).hexdigest() == current["contentSha256"]
    assert b"rem previous output" not in launcher.read_bytes()
    assert pb.main([str(b), "--check"]) == 0


def test_missing_data_is_an_error(tmp_path):
    b = tmp_path / "empty"
    b.mkdir()
    assert pb.main([str(b)]) == 2


def test_csharp_reader_agrees_with_the_writer():
    """Game.Core.BuildInfo reads exactly what this script writes (file name, key, 12 hex digits)."""
    cs = (REPO / "game/Assets/_Project/Core/BuildInfo.cs").read_text(encoding="utf-8")
    assert f'BuildIdFileName = "{pb.BUILD_ID}"' in cs
    assert f"ContentHashLength = {pb.SHORT}" in cs
    assert '\\"contentHash\\"' in cs


def test_corridor_launcher_only_with_knyszyn_and_knyszyn_s(tmp_path):
    """int-stream-s23: Kamion-korytarz.cmd = knyszyn + streaming; screen mode from settings (default borderless)."""
    b = tmp_path / "a"; b.mkdir()
    written, _ = pb.write_launchers(b, ["knyszyn", "dk65-11"])
    assert "Kamion-korytarz.cmd" not in written
    b2 = tmp_path / "b"; b2.mkdir()
    written, _ = pb.write_launchers(b2, ["knyszyn-s", "knyszyn"])
    assert written[-2:] == ["Kamion-korytarz.cmd", "Kamion-korytarz-d3d12.cmd"]
    k = (b2 / "Kamion-korytarz.cmd").read_bytes().decode("ascii")
    assert k == pb.launcher_text("-scene knyszyn -stream 1")
    assert "-scene knyszyn -stream 1 %*" in k and "-screen-" not in k
    assert "Brak Kamion.exe" in k
