"""Tests for separate KTL test launcher and unchanged normal launch (audit Astra pt 4)."""
import importlib.util
import json
import sys
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[2]
LOOP_REGIONS = json.loads((REPO / "Data/build_regions.petla.json").read_text(encoding="utf-8-sig"))["regions"]


def _load(name: str, rel: str):
    spec = importlib.util.spec_from_file_location(name, REPO / rel)
    mod = importlib.util.module_from_spec(spec)
    sys.modules[name] = mod
    spec.loader.exec_module(mod)
    return mod


pb = _load("postbuild_windows_ktl_test", "scripts/postbuild-windows.py")
pw = _load("package_windows_ktl_test", "scripts/package-windows.py")


def _loop_scenes() -> list[str]:
    scenes = ["Assets/_Project/Core/Scenes/Boot.unity"]
    for region in LOOP_REGIONS:
        for high in (False, True):
            for tile in (False, True):
                scenes.append(pb.scene_path(region, high, tile))
    return scenes


def _make_build(root: Path, log_text: str) -> tuple[Path, Path]:
    b = root / "kamion-0.1.0-deadbee-regions"
    data = b / pb.DATA_DIR
    data.mkdir(parents=True)
    (b / pb.EXE_NAME).write_bytes(b"MZ")
    (data / "globalgamemanagers").write_bytes(b"ggm")
    (b / "UnityPlayer.dll").write_bytes(b"up")
    log = root / "build-win.log"
    log.write_text(log_text, encoding="utf-8")
    return b, log


def test_normal_loop_launcher_unchanged():
    assert pb.LOOP_LAUNCHER == "Kamion-petla.cmd"
    assert pb.LOOP_BYTES == pb.launcher_text(pb.LOOP_ARGS).encode("ascii")
    assert b"-scene bialystok-industrial-c -stream 1 %*" in pb.LOOP_BYTES
    assert b"-ktl" not in pb.LOOP_BYTES
    assert b"Brak Kamion.exe" in pb.LOOP_BYTES
    assert pb.KTL_TEST_LAUNCHER == "Kamion-petla-ktl.cmd"
    assert pb.KTL_TEST_BYTES == pb.launcher_text(pb.KTL_TEST_ARGS).encode("ascii")
    assert b"-ktl 1" in pb.KTL_TEST_BYTES


@pytest.mark.parametrize("ktl_mode", ["none", "log-false", "log-true", "cli-flag"])
def test_ktl_test_launcher_emitted_only_for_ktl_build(tmp_path, capsys, ktl_mode):
    scenes = ", ".join(_loop_scenes())
    flag_part = ""
    extra = []
    if ktl_mode == "log-false":
        flag_part = ", experimentalKtl=False"
    elif ktl_mode == "log-true":
        flag_part = ", experimentalKtl=True"
    elif ktl_mode == "cli-flag":
        extra = ["--experimental-ktl"]

    b, log = _make_build(tmp_path, f"[BUILD] Windows x64 -> out (development=False, worldHigh=True{flag_part}) scenes=[{scenes}]\n")
    # Simulate stale test launcher from a previous KTL build.
    (b / pb.KTL_TEST_LAUNCHER).write_bytes(b"stale")
    assert pb.main([str(b), "--log", str(log), "--git-sha", "deadbee", *extra]) == 0
    out = json.loads(capsys.readouterr().out)

    expect_ktl = ktl_mode in ("log-true", "cli-flag")
    assert out["experimentalKtl"] is expect_ktl
    assert (b / pb.LOOP_LAUNCHER).read_bytes() == pb.LOOP_BYTES
    assert (b / pb.KTL_TEST_LAUNCHER).exists() is expect_ktl
    assert (pb.KTL_TEST_LAUNCHER in out["launchers"]) is expect_ktl
    if expect_ktl:
        assert (b / pb.KTL_TEST_LAUNCHER).read_bytes() == pb.KTL_TEST_BYTES
        # Test launcher must not ship in a normal player package plan.
        assert pw.launcher_ships(Path(pb.KTL_TEST_LAUNCHER), b, _loop_scenes()) is False


def test_ktl_test_launcher_not_emitted_without_loop_scenes(tmp_path, capsys):
    scenes = ", ".join(["Assets/_Project/Core/Scenes/Boot.unity", pb.scene_path("knyszyn")])
    b, log = _make_build(tmp_path, f"[BUILD] Windows x64 -> out (development=False, worldHigh=True, experimentalKtl=True) scenes=[{scenes}]\n")
    assert pb.main([str(b), "--log", str(log), "--git-sha", "deadbee", "--experimental-ktl"]) == 0
    out = json.loads(capsys.readouterr().out)
    assert out["experimentalKtl"] is True
    assert not (b / pb.LOOP_LAUNCHER).exists()
    assert not (b / pb.KTL_TEST_LAUNCHER).exists()


def test_build_commands_and_script_record_experimental_ktl():
    cs = (REPO / "game/Assets/_Project/Editor/Build/BuildCommands.cs").read_text(encoding="utf-8")
    assert "experimentalKtl={experimentalKtl}" in cs
    ps1 = (REPO / "scripts/build-windows.ps1").read_text(encoding="utf-8")
    assert "--experimental-ktl" in ps1
    assert "experimentalKtl = [bool]$ExperimentalKtl" in ps1
