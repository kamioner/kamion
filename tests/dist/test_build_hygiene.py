"""build-hygiene-s23: corridor / D3D12 opt-in launchers (D3D11 default since ADR 0291) (postbuild-windows.py), their way into the tester zip
(package-windows.py), the scene check before a full build (check-build-scenes.py) and the region catalog invariants of
the full build (d67-full). No Unity, no real build.

    uv run --no-project --with pytest pytest tests/dist -q
"""
from __future__ import annotations

import importlib.util
import json
import sys
from pathlib import Path

import pytest

REPO = Path(__file__).resolve().parents[2]


def load(name: str, file: str):
    spec = importlib.util.spec_from_file_location(name, REPO / "scripts" / file)
    m = importlib.util.module_from_spec(spec)
    sys.modules[spec.name] = m
    spec.loader.exec_module(m)
    return m


cbs = load("check_build_scenes_t", "check-build-scenes.py")
pw = cbs.pw          # package-windows.py (same module instance as check-build-scenes uses)
pb = pw.postbuild    # postbuild-windows.py
SHA = "e28533ca31"
W = "Assets/_Generated/World/"
BOOT = "Assets/_Project/Core/Scenes/Boot.unity"
DRIVING_LAB = "Assets/_Project/World/Scenes/DrivingLab.unity"
SUCCESS = "BUILD_RESULT: Succeeded errors=0 warnings=0 size=1000 time=1s output=C:/k/Kamion.exe\n"


def log_line(scenes: list[str], base_scenes: tuple[str, ...] = (BOOT,)) -> str:
    return ("[BUILD] Windows x64 \u2192 C:/k/Kamion.exe (development=False, worldHigh=True) scenes=["
            + ", ".join((*base_scenes, *scenes)) + "]\n")


def region_scenes(rid: str, tile: bool) -> list[str]:
    s = [f"{W}{rid}/World_{rid}.unity", f"{W}{rid}/World_{rid}_High.unity"]
    if tile:
        s += [f"{W}{rid}/World_{rid}_Tile.unity", f"{W}{rid}/World_{rid}_High_Tile.unity"]
    return s


CORRIDOR_LOG = log_line(region_scenes("knyszyn-s", True) + region_scenes("knyszyn", True) + region_scenes("dk65-11", False))
NO_TILE_LOG = log_line(region_scenes("knyszyn-s", False) + region_scenes("knyszyn", False))


def make_build(root: Path, log_text: str) -> Path:
    b = root / f"kamion-0.1.0-{SHA}-regions"
    for rel, data in {"Kamion.exe": b"MZ", "UnityPlayer.dll": b"MZ", "Kamion_Data/level0": b"s0",
                      "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll": b"MZ mono",
                      "Kamion_Data/globalgamemanagers": b"g"}.items():
        p = b / rel
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_bytes(data)
    log = root / "build-win.log"
    log.write_text(log_text, encoding="utf-8")
    (b / "build.json").write_text(json.dumps({"version": "0.1.0", "sha": SHA, "regions": "knyszyn-s,knyszyn,dk65-11",
                                              "worldHigh": True, "log": str(log)}), encoding="utf-8")
    return b


# ---------------------------------------------------------------- postbuild: tiles, corridor, D3D12 opt-in

def test_tile_regions_from_log():
    assert pb.tile_regions_from_log(CORRIDOR_LOG) == ["knyszyn-s", "knyszyn"]
    assert pb.tile_regions_from_log(NO_TILE_LOG) == []
    assert pb.tile_regions_from_log(log_line([f"{W}bialystok-industrial-c/WorldC_Tile.unity"])) == ["bialystok-industrial-c"]
    with pytest.raises(pb.PostBuildError):
        pb.tile_regions_from_log("BUILD_RESULT: Succeeded")


@pytest.mark.parametrize(("scenes", "expected"), [
    pytest.param([
        f"{W}bialystok-industrial-c/WorldC.unity",
        f"{W}bialystok-industrial-c/WorldC_Tile.unity",
    ], ["bialystok-industrial-c"], id="canonical-world-c"),
    pytest.param([
        f"{W}other/WorldC.unity",
        f"{W}other/WorldC_Tile.unity",
    ], [], id="world-c-in-other-region"),
    pytest.param([
        f"{W}bialystok-industrial-c/World_bialystok-industrial-c.unity",
        f"{W}bialystok-industrial-c/World_bialystok-industrial-c_Tile.unity",
    ], [], id="generic-names-in-region-c"),
    pytest.param(region_scenes("other", True), ["other"], id="canonical-generic-region"),
    pytest.param([
        cbs.scene_path("bialystok-industrial-c", high=True),
        cbs.scene_path("bialystok-industrial-c", high=True, tile=True),
        cbs.scene_path("other", high=True),
        cbs.scene_path("other", high=True, tile=True),
    ], [], id="high-only"),
])
def test_postbuild_cli_uses_canonical_scene_rosters(tmp_path, capsys, scenes, expected):
    b = make_build(tmp_path, log_line(scenes))
    assert pb.main([str(b), "--log", str(tmp_path / "build-win.log")]) == 0
    result = json.loads(capsys.readouterr().out)
    assert (result["regionIds"], result["tileRegionIds"]) == (expected, expected)
    files = sorted(p.name for p in b.glob("Kamion-*.cmd"))
    assert files == sorted([pb.WINDOW_LAUNCHER, pb.D3D12_LAUNCHER, *(pb.launcher_name(r) for r in expected)])


def test_corridor_needs_the_neighbour_tile_scene(tmp_path):
    a = tmp_path / "a"; a.mkdir()
    written, _ = pb.write_launchers(a, ["knyszyn-s", "knyszyn"], tiles=[])
    assert "Kamion-korytarz.cmd" not in written and "Kamion-korytarz-d3d12.cmd" not in written
    assert not (a / "Kamion-korytarz.cmd").exists()
    b = tmp_path / "b"; b.mkdir()
    written, _ = pb.write_launchers(b, ["knyszyn-s", "knyszyn"], tiles=["knyszyn-s"])
    assert written[-2:] == ["Kamion-korytarz.cmd", "Kamion-korytarz-d3d12.cmd"]


def test_d3d12_launchers_exact_text(tmp_path):
    pb.write_launchers(tmp_path, ["knyszyn-s", "knyszyn"], tiles=["knyszyn-s"])
    assert (tmp_path / "Kamion-d3d12.cmd").read_bytes() == pb.launcher_text(pb.D3D12_ARG).encode("ascii")
    assert (tmp_path / "Kamion-korytarz-d3d12.cmd").read_bytes() == pb.corridor_d3d12_text().encode("ascii")
    assert b"-force-d3d12" in (tmp_path / "Kamion-korytarz-d3d12.cmd").read_bytes()
    assert b"Brak Kamion.exe" in (tmp_path / "Kamion-korytarz.cmd").read_bytes()
    # the D3D12 opt-in forces no screen mode (StartupDisplayPolicy: only -screen-* / -window-mode / -popupwindow do)
    for n in ("Kamion-d3d12.cmd", "Kamion-korytarz-d3d12.cmd"):
        t = (tmp_path / n).read_text(encoding="ascii")
        assert "-screen-" not in t and "-window-mode" not in t and "-popupwindow" not in t
    # ADR 0291: Direct3D 11 is the default, so no -force-d3d11 launcher any more
    assert not (tmp_path / "Kamion-d3d11.cmd").exists() and not (tmp_path / "Kamion-korytarz-d3d11.cmd").exists()


def test_cli_warns_when_corridor_tiles_missing(tmp_path, capsys):
    b = make_build(tmp_path, NO_TILE_LOG)
    assert pb.main([str(b), "--log", str(tmp_path / "build-win.log"), "--git-sha", SHA]) == 0
    cap = capsys.readouterr()
    out = json.loads(cap.out)
    assert out["tileRegionIds"] == [] and "Kamion-korytarz.cmd" not in out["launchers"]
    assert "Kamion-d3d12.cmd" in out["launchers"]
    assert "Kamion-korytarz.cmd not written" in cap.err


@pytest.mark.parametrize("existing", [False, True], ids=["fresh", "repeat"])
def test_postbuild_without_log_leaves_corridor_launchers_untouched(tmp_path, capsys, existing):
    build = make_build(tmp_path, CORRIDOR_LOG)
    args = [str(build), "--git-sha", SHA]
    with_log = [*args, "--log", str(tmp_path / "build-win.log")]
    corridor = [build / name for name in pb.CORRIDOR_LAUNCHERS]
    if existing:
        assert pb.main(with_log) == 0
        before = json.loads(capsys.readouterr().out)
        original = [path.read_bytes() for path in corridor]

    assert pb.main(args) == 0
    result = capsys.readouterr()
    after = json.loads(result.out)
    assert "scene scope is unknown without --log" in result.err
    assert after["launchers"] == [pb.WINDOW_LAUNCHER, pb.D3D12_LAUNCHER]
    if existing:
        assert [path.read_bytes() for path in corridor] == original
        assert after["contentHash"] == before["contentHash"]
        assert pb.main(with_log) == 0
        assert json.loads(capsys.readouterr().out)["contentHash"] == before["contentHash"]
        assert [path.read_bytes() for path in corridor] == original
    else:
        assert not any(path.exists() for path in corridor)


# ---------------------------------------------------------------- postbuild -> package (zip plan)

def test_postbuild_launchers_reach_the_zip_with_readme(tmp_path, capsys):
    b = make_build(tmp_path, CORRIDOR_LOG)
    assert pb.main([str(b), "--log", str(tmp_path / "build-win.log"), "--git-sha", SHA]) == 0
    capsys.readouterr()
    plan = pw.plan_package(b)
    shipped = {f.as_posix() for f in plan.files}
    for n in ("Kamion-okno.cmd", "Kamion-d3d12.cmd", "Kamion-korytarz.cmd", "Kamion-korytarz-d3d12.cmd",
              "Kamion-knyszyn.cmd", "Kamion-knyszyn-s.cmd", "Kamion-dk65-11.cmd", "build-id.json"):
        assert n in shipped, n
    ex = pw.extras(plan)
    readme = ex["README.txt"].decode("utf-8-sig")
    for must in ("Kamion-korytarz.cmd", "Kamion-<region>.cmd", "Kamion-d3d12.cmd", "Kamion-korytarz-d3d12.cmd",
                 r"%LOCALAPPDATA%\CrashDumps"):
        assert must in readme, must
    assert "Zbierz-logi.cmd" in ex and "collect-logs.ps1" in ex


def test_corridor_launcher_left_out_of_zip_when_knyszyn_not_built(tmp_path, capsys):
    b = make_build(tmp_path, CORRIDOR_LOG)
    assert pb.main([str(b), "--log", str(tmp_path / "build-win.log"), "--git-sha", SHA]) == 0
    capsys.readouterr()
    (tmp_path / "build-win.log").write_text(log_line(region_scenes("dk65-11", False)), encoding="utf-8")
    plan = pw.plan_package(b)
    assert "Kamion-korytarz.cmd" in plan.excluded and "Kamion-korytarz-d3d12.cmd" in plan.excluded
    assert "Kamion-d3d12.cmd" in {f.as_posix() for f in plan.files}


@pytest.mark.parametrize("keep_neighbour", [False, True], ids=["no-neighbour", "high-tile-only"])
@pytest.mark.parametrize("rerun_postbuild", [False, True], ids=["package-only", "repeat-postbuild"])
def test_corridor_launchers_after_scope_change(tmp_path, capsys, keep_neighbour, rerun_postbuild):
    build = make_build(tmp_path, CORRIDOR_LOG)
    log = tmp_path / "build-win.log"
    args = [str(build), "--log", str(log), "--git-sha", SHA]
    corridor = {pb.CORRIDOR_LAUNCHER, pb.CORRIDOR_D3D12_LAUNCHER}
    other = {"Kamion-okno.cmd", "Kamion-d3d12.cmd", "Kamion-knyszyn.cmd", "Kamion-dk65-11.cmd"}
    custom = "Kamion-wlasny.cmd"
    (build / custom).write_bytes(pb.launcher_text("-scene knyszyn").encode("ascii"))
    other.add(custom)
    assert pb.main(args) == 0
    capsys.readouterr()
    assert corridor | other <= {p.name for p in pw.plan_package(build).files}
    original = {name: (build / name).read_bytes() for name in other}

    reduced = region_scenes("knyszyn", True) + region_scenes("dk65-11", False)
    if keep_neighbour:
        reduced += region_scenes("knyszyn-s", False) + [f"{W}knyszyn-s/World_knyszyn-s_High_Tile.unity"]
        other.add("Kamion-knyszyn-s.cmd")
    log.write_text(log_line(reduced), encoding="utf-8")
    if rerun_postbuild:
        assert pb.main(args) == 0
        assert corridor.isdisjoint(json.loads(capsys.readouterr().out)["launchers"])
    plan = pw.plan_package(build)
    assert {p.name for p in plan.files if p.suffix == ".cmd"} == other
    assert all((build / name).read_bytes() == data for name, data in original.items())
    if rerun_postbuild:
        assert all(not (build / name).exists() for name in corridor)
        log.write_text(CORRIDOR_LOG, encoding="utf-8")
        assert pb.main(args) == 0
        assert corridor <= {p.name for p in pw.plan_package(build).files}
    else:
        assert corridor <= set(plan.excluded)


def test_collect_logs_takes_wer_crash_dumps():
    ps = (REPO / "scripts/collect-logs.ps1").read_text(encoding="utf-8-sig")
    assert "CrashDumps" in ps and "'Kamion*.dmp'" in ps and "$MaxDumpMB" in ps and "$MaxDumps" in ps
    assert "if ($NoCrashes) { $notes.Add(\"skipped $DumpDir (-NoCrashes)\") }" in ps


# ---------------------------------------------------------------- check-build-scenes.py

def fake_project(root: Path, scenes: list[str]) -> Path:
    for s in scenes:
        p = root / s
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text("%YAML", encoding="utf-8")
    return root


def fake_catalog(root: Path, ids: list[str], full: list[str]) -> Path:
    cat = {"schema": "truck-sim-pl/region-catalog/1", "regions": [{"id": i} for i in ids], "aliases": [],
           "sets": [{"name": "d67-full", "regions": full}]}
    p = root / "catalog.json"
    p.write_text(json.dumps(cat), encoding="utf-8")
    return p


def fake_regions_dir(root: Path, ids: list[str]) -> Path:
    for i in ids:
        (root / "Regions" / i).mkdir(parents=True, exist_ok=True)
        (root / "Regions" / i / "route_start.json").write_text("{}", encoding="utf-8")
    return root / "Regions"


def test_scene_check_missing_low_tile_high(tmp_path):
    proj = fake_project(tmp_path / "game", region_scenes("a-1", True) + [f"{W}b-2/World_b-2.unity"])
    cat = fake_catalog(tmp_path, ["a-1", "b-2", "c-3"], ["a-1", "b-2", "c-3"])
    rd = fake_regions_dir(tmp_path, ["a-1", "b-2", "c-3"])
    res = cbs.check("d67-full", proj, cat, rd, require_tiles=False, require_high=False)
    assert res["counts"] == {"low": 2, "lowTile": 1, "high": 1, "highTile": 1}
    assert [f.split(":")[0] for f in res["failures"]] == ["c-3"]          # Low missing = the build would fail
    # RegionBuildList.ComposeScenes order: Low, Low tile, High, High tile; a missing region is left out
    assert res["expectedRegionScenes"] == [f"{W}a-1/World_a-1.unity", f"{W}a-1/World_a-1_Tile.unity",
                                           f"{W}a-1/World_a-1_High.unity", f"{W}a-1/World_a-1_High_Tile.unity",
                                           f"{W}b-2/World_b-2.unity"]
    strict = cbs.check("d67-full", proj, cat, rd, require_tiles=True, require_high=True)
    assert sum(f.startswith("b-2: tile") for f in strict["failures"]) == 1
    assert sum(f.startswith("b-2: High") for f in strict["failures"]) == 1


def test_scene_check_d86_low_tile_needs_high_tile(tmp_path):
    """D86: dk65-04 imported with only a Low tile forced FALLBACK Low in every PC build (INTEGRATION int-ui-s23)."""
    only_low_tile = [f"{W}dk65-04/World_dk65-04.unity", f"{W}dk65-04/World_dk65-04_Tile.unity"]
    proj = fake_project(tmp_path / "game", region_scenes("a-1", True) + only_low_tile)
    cat = fake_catalog(tmp_path, ["a-1", "dk65-04"], ["a-1", "dk65-04"])
    rd = fake_regions_dir(tmp_path, ["a-1", "dk65-04"])
    fails = cbs.check("d67-full", proj, cat, rd, False, False)["failures"]
    assert len(fails) == 1 and fails[0].startswith("dk65-04: D86")
    assert cbs.check("d67-full", proj, cat, rd, False, False, with_high=False)["failures"] == []   # -WorldLow build


@pytest.mark.parametrize(
    ("absent", "flags", "planned", "exit_code", "reason"),
    [
        (None, ["--require-tiles"], (0, 1, 2, 3), 0, None),
        (2, ["--require-tiles"], (0, 1), 1, "full High scene is missing"),
        (3, ["--require-tiles"], (0, 1, 2), 1, "High tile scene missing on disk"),
        (2, ["--require-tiles", "--no-high"], (0, 1), 0, None),
        (1, [], (0, 2, 3), 0, None),
    ],
    ids=["complete", "orphan-high-tile", "missing-high-tile", "low-only-build", "missing-optional-low-tile"],
)
def test_scene_check_d86_uses_build_plan(tmp_path, capsys, absent, flags, planned, exit_code, reason):
    region = "dk65-03"
    scenes = [f"{W}{region}/World_{region}{suffix}.unity" for suffix in ("", "_Tile", "_High", "_High_Tile")]
    proj = fake_project(tmp_path / "game", [s for index, s in enumerate(scenes) if index != absent])
    cat = fake_catalog(tmp_path, [region], [region])
    rd = fake_regions_dir(tmp_path, [region])

    assert cbs.main(["--project", str(proj), "--catalog", str(cat), "--regions-dir", str(rd), "--json",
                     *flags]) == exit_code
    result = json.loads(capsys.readouterr().out)
    assert result["expectedRegionScenes"] == [scenes[index] for index in planned]
    assert result["rows"][0]["highTile"]["exists"] is (absent != 3)
    if reason is None:
        assert result["failures"] == []
    else:
        failure, = result["failures"]
        assert failure.startswith(f"{region}: D86")
        assert scenes[3] in failure and reason in failure
        if absent == 2:
            assert scenes[2] in failure


def test_scene_check_catalog_coverage(tmp_path):
    proj = fake_project(tmp_path / "game", region_scenes("a-1", False) + region_scenes("b-2", False))
    cat = fake_catalog(tmp_path, ["a-1", "b-2"], ["a-1"])                 # b-2 in the catalog, not in d67-full
    rd = fake_regions_dir(tmp_path, ["a-1", "b-2", "ring-9"])             # ring-9 has data, no catalog entry
    res = cbs.check("d67-full", proj, cat, rd, False, False)
    assert len(res["failures"]) == 1 and "ring-9" in res["failures"][0] and "not in the catalog" in res["failures"][0]
    assert res["warnings"] == ["catalog region b-2 is not in set d67-full"]      # warning only (no owner rule)
    assert cbs.check("a-1", proj, cat, rd, False, False)["warnings"] == []


@pytest.mark.parametrize(
    ("variant", "suffix", "planned"),
    [("low", "", 0), ("lowTile", "_Tile", 3), ("high", "_High", 2), ("highTile", "_High_Tile", 3)],
)
def test_scene_check_rejects_empty_required_scene(tmp_path, capsys, variant, suffix, planned):
    region = "dk65-03"
    scenes = region_scenes(region, True)
    project = fake_project(tmp_path / "game", scenes)
    catalog = fake_catalog(tmp_path, [region], [region])
    regions_dir = fake_regions_dir(tmp_path, [region])
    scene = f"{W}{region}/World_{region}{suffix}.unity"
    path = project / scene
    path.write_bytes(b"")
    log = tmp_path / "build.log"
    log.write_text(log_line(scenes), encoding="utf-8")

    assert cbs.main(["--project", str(project), "--catalog", str(catalog), "--regions-dir", str(regions_dir),
                     "--require-tiles", "--require-high", "--log", str(log), "--json"]) == 1
    result = json.loads(capsys.readouterr().out)
    assert result["counts"] == {key: int(key != variant) for key, _, _ in cbs.SCENE_VARIANTS}
    assert result["rows"][0][variant]["exists"] is False
    assert len(result["expectedRegionScenes"]) == planned
    assert scene not in result["expectedRegionScenes"]
    assert result["log"]["missingInLog"] == []
    assert any("pusty plik" in failure and str(path) in failure for failure in result["failures"])


@pytest.mark.parametrize("development", ["False", "True"], ids=["release", "development"])
def test_scene_check_against_a_build_log(tmp_path, capsys, development):
    proj = fake_project(tmp_path / "game", region_scenes("a-1", True) + region_scenes("b-2", False))
    cat = fake_catalog(tmp_path, ["a-1", "b-2"], ["a-1", "b-2"])
    rd = fake_regions_dir(tmp_path, ["a-1", "b-2"])
    scenes = region_scenes("a-1", True) + region_scenes("b-2", False)
    log = tmp_path / "build-win.log"
    log.write_text(log_line(scenes).replace("development=False", f"development={development}") + SUCCESS,
                   encoding="utf-8")
    assert cbs.main(["--project", str(proj), "--catalog", str(cat), "--regions-dir", str(rd),
                     "--log", str(log), "--json"]) == 0
    captured = capsys.readouterr()
    good = json.loads(captured.out)
    assert not captured.err
    assert good["failures"] == [] and good["log"]["tileRegionsInLog"] == ["a-1"]
    old = cbs.check("d67-full", proj, cat, rd, False, False, log_text=log_line(region_scenes("a-1", False) + region_scenes("b-2", False)))
    assert len(old["log"]["missingInLog"]) == 2                            # tiles imported after the build


@pytest.mark.parametrize("ktl", [None, "True", "False"], ids=["old-header", "ktl-true", "ktl-false"])
def test_windows_build_header_accepts_optional_experimental_ktl(ktl):
    """GR-I: since 121e194368 BuildCommands.cs also logs experimentalKtl=...; old logs without it still pass."""
    flag = "" if ktl is None else f", experimentalKtl={ktl}"
    header = ("[BUILD] Windows x64 \u2192 C:/k/Kamion.exe (development=False, worldHigh=True"
              + flag + ") scenes=[Assets/_Project/Core/Scenes/Boot.unity]")
    match = cbs.WINDOWS_BUILD_HEADER.fullmatch(header)
    assert match is not None and match["development"] == "False"
    assert (match["experimentalKtl"] if ktl else None) == ktl
    assert cbs.successful_windows_scenes(header + "\n" + SUCCESS) == ["Assets/_Project/Core/Scenes/Boot.unity"]
    # malformed variants stay rejected
    assert cbs.WINDOWS_BUILD_HEADER.fullmatch(header.replace("worldHigh=True", "worldHigh=true")) is None
    if ktl is not None:
        assert cbs.WINDOWS_BUILD_HEADER.fullmatch(header.replace("experimentalKtl=", "ktl=")) is None
    assert cbs.WINDOWS_BUILD_HEADER.fullmatch(header.replace(") scenes=", " scenes=")) is None


def test_scene_check_cli_exit_codes(tmp_path, capsys):
    proj = fake_project(tmp_path / "game", region_scenes("a-1", False))
    cat = fake_catalog(tmp_path, ["a-1"], ["a-1"])
    rd = fake_regions_dir(tmp_path, ["a-1"])
    args = ["--project", str(proj), "--catalog", str(cat), "--regions-dir", str(rd)]
    assert cbs.main(args) == 0
    assert cbs.main(args + ["--require-tiles"]) == 1
    assert cbs.main(args + ["--regions", "nope"]) == 1
    assert cbs.main(args + ["--log", str(tmp_path / "missing.log")]) == 2
    capsys.readouterr()


@pytest.mark.parametrize("repeated_scene", [None, "region", "base"])
def test_build12_scene_log(tmp_path, monkeypatch, capsys, repeated_scene):
    monkeypatch.syspath_prepend(str(REPO / "scripts"))
    build12 = load("build12_scope_t", "build12-scope.py")
    monkeypatch.setattr(build12, "ROOT", tmp_path)
    regions = ["a-1", "b-2"]
    catalog = fake_catalog(tmp_path, regions, regions)
    monkeypatch.setattr(build12.cbs.pw, "REGION_CATALOG", catalog)
    first_queue = tmp_path / "artifacts/regen-wave-18-s25/queue-full.csv"
    second_queue = tmp_path / "Data/Plans/d67-etap1/queue.csv"
    for queue, region in zip((first_queue, second_queue), regions):
        queue.parent.mkdir(parents=True)
        queue.write_text(f"tile\n{region}\n", encoding="utf-8")
    (tmp_path / "Data/build_regions.d67-etap1.json").write_text(
        json.dumps({"schema": "truck-sim-pl/build-regions/1", "regions": ["d67-full"]}), encoding="utf-8"
    )
    project = fake_project(tmp_path / "game", region_scenes("a-1", True) + region_scenes("b-2", True))
    regions_dir = fake_regions_dir(tmp_path / "Data", regions)
    boot = "Assets/_Project/Core/Scenes/Boot.unity"
    scenes = ["Assets/_Project/World/Scenes/DrivingLab.unity"] + region_scenes("a-1", True) + region_scenes("b-2", True)
    repeated_path = {"region": scenes[1], "base": boot}.get(repeated_scene)
    added = [repeated_path] if repeated_path else []
    log = tmp_path / "build-win.log"
    log.write_text(log_line([boot]) + log_line(scenes + added) + SUCCESS, encoding="utf-8")
    monkeypatch.setattr(sys, "argv", ["build12-scope.py", "--stage", "1", "--mode", "scenes", "--log", str(log)])
    expected_exit = 1 if repeated_path else 0
    assert build12.main() == expected_exit
    scope_output = capsys.readouterr()
    if repeated_path:
        assert scope_output.err.splitlines() == [f"log: duplicate scene path (2 entries): {repeated_path}"]
    else:
        scope_log = json.loads(scope_output.out)["log"]
        assert scope_log["scenes"] == scope_log["uniqueScenes"] == 10

    assert cbs.main(["--project", str(project), "--catalog", str(catalog), "--regions-dir", str(regions_dir),
                     "--require-tiles", "--require-high", "--log", str(log), "--json"]) == expected_exit
    checked = json.loads(capsys.readouterr().out)
    assert checked["log"]["scenes"] == 10 + len(added)
    assert checked["log"]["uniqueScenes"] == 10
    assert checked["log"]["duplicateScenes"] == ({repeated_path: 2} if repeated_path else {})


# ---------------------------------------------------------------- the real catalog (data-driven, no hard-coded counts)

@pytest.mark.parametrize(("stage", "region_count"), [(1, 68), (2, 81)])
@pytest.mark.parametrize(
    ("base_scenes", "expected_errors"),
    [
        ((BOOT, DRIVING_LAB), []),
        ((DRIVING_LAB, BOOT), [f"log: expected first scene {BOOT}, found {DRIVING_LAB}"]),
        ((DRIVING_LAB,), [f"log: expected scene not in the build: {BOOT}"]),
        ((BOOT,), [f"log: expected scene not in the build: {DRIVING_LAB}"]),
        ((), [f"log: expected scene not in the build: {s}" for s in (BOOT, DRIVING_LAB)]),
        ((BOOT, DRIVING_LAB, BOOT), [f"log: duplicate scene path (2 entries): {BOOT}"]),
    ],
    ids=["complete", "swapped", "without-boot", "without-driving-lab", "without-both", "duplicate-boot"],
)
def test_build12_startup_scenes(stage, region_count, base_scenes, expected_errors,
                                tmp_path, monkeypatch, capsys):
    monkeypatch.syspath_prepend(str(REPO / "scripts"))
    build12 = load("build12_scope_t", "build12-scope.py")
    plan = build12.scope(stage)
    assert plan["errors"] == []
    assert len(plan["regionIds"]) == region_count
    scenes = [build12.cbs.scene_path(region, high, tile) for region in plan["regionIds"]
              for high in (False, True) for tile in (False, True)]
    project = fake_project(tmp_path / "game", [BOOT, DRIVING_LAB, *scenes])
    log = tmp_path / "build-win.log"
    log.write_text(log_line(scenes, base_scenes) + SUCCESS, encoding="utf-8")
    monkeypatch.setattr(build12, "scope", lambda stage: plan)
    monkeypatch.setattr(build12, "ROOT", tmp_path)
    monkeypatch.setattr(sys, "argv", ["build12-scope.py", "--stage", str(stage), "--mode", "scenes", "--log", str(log)])

    exit_code = build12.main()
    captured = capsys.readouterr()
    if expected_errors:
        assert exit_code == 1, captured.out[-400:]
        assert captured.err.splitlines() == expected_errors
        assert captured.out == ""
    else:
        assert exit_code == 0, captured.err
        result = json.loads(captured.out)
        assert result["log"]["scenes"] == 4 * region_count + 2
        assert result["log"]["missingInLog"] == []

    if base_scenes == (DRIVING_LAB, BOOT):
        assert cbs.main(["--project", str(project), "--regions", plan["spec"],
                         "--regions-dir", str(tmp_path / "Data/Regions"), "--log", str(log), "--json"]) == 0
        general = json.loads(capsys.readouterr().out)
        assert general["log"]["uniqueScenes"] == 4 * region_count + 2
        assert general["failures"] == []


def test_real_catalog_resolves_and_covers_region_data():
    cat = json.loads(pw.REGION_CATALOG.read_text(encoding="utf-8-sig"))
    errors: list[str] = []
    full = pw.resolve_regions(cat, cbs.FULL_SET, errors)
    assert errors == []
    assert cbs.catalog_problems(cat, REPO / "Data/Regions") == []
    # the regions this task was asked about by name
    assert {"dk65-03", "dk65-04"} <= set(full)
