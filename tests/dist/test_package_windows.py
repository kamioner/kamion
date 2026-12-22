"""scripts/package-windows.py (ADR 0271) on a synthetic Windows player folder. No Unity, no real build.

    uv run --no-project --with pytest pytest tests/dist -q
"""
from __future__ import annotations

import csv
import hashlib
import importlib.util
import io
import json
import runpy
import shutil
import sys
import zipfile
from pathlib import Path

import pytest
from test_export_odbl_derivative import GRAPH_PATH, MAP_PATH, NAV, assets, knav

REPO = Path(__file__).resolve().parents[2]


def load():
    spec = importlib.util.spec_from_file_location("package_windows", REPO / "scripts" / "package-windows.py")
    m = importlib.util.module_from_spec(spec)
    sys.modules[spec.name] = m  # dataclasses resolve annotations through sys.modules
    spec.loader.exec_module(m)
    return m


pw = load()
SHA = "4ee3e02626"


def make_build(root: Path, name: str = f"kamion-0.1.0-{SHA}-regions", dev: bool = False, build_json: dict | None = None) -> Path:
    """Folder shaped like build-windows.ps1 output (ADR 0261) incl. the files that must not ship."""
    b = root / name
    files = {
        "Kamion.exe": b"MZ exe",
        "UnityPlayer.dll": b"MZ player",
        "UnityCrashHandler64.exe": b"MZ crash",
        "Kamion_Data/globalgamemanagers": b"ggm",
        "Kamion_Data/data.unity3d": b"x" * 4096,
        "Kamion_Data/Managed/Assembly-CSharp.dll": b"MZ managed",
        "Kamion_Data/Plugins/x86_64/lib_burst_generated.dll": b"MZ burst",
        "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll": b"MZ mono",
        "Kamion-okno.cmd": b"@echo off\r\n",
        # must not ship
        "Kamion_BurstDebugInformation_DoNotShip/Data/Plugins/lib_burst_generated.txt": b"dbg",
        "Kamion_BackUpThisFolder_ButDontShipItWithYourGame/il2cppOutput/a.cpp": b"cpp",
        "UnityPlayer.pdb": b"pdb",
        "Kamion_Data/Plugins/x86_64/something.PDB": b"pdb2",
        "build.json": json.dumps(build_json if build_json is not None else
                                 {"version": "0.1.0", "sha": SHA, "worldHigh": True, "development": dev}).encode("utf-8-sig"),
        "Kamion.content.json": b"{}",
        "Kamion.top.txt": b"top",
        "Kamion.variants.txt": b"v",
        # region launchers (build-windows.ps1); the default build.json has no regions -> both stay out (int-h3-s23 rule)
        "Kamion-knyszyn.cmd": b'@echo off\r\nstart "" "%~dp0Kamion.exe" -screen-fullscreen 0 -scene knyszyn %*\r\n',
        "Kamion-knyszyn-w.cmd": b'@echo off\r\nstart "" "%~dp0Kamion.exe" -screen-fullscreen 0 -scene knyszyn-w %*\r\n',
        "Kamion_Data.sha256": b"manifest\n",
    }
    files["Kamion.exe.sha256"] = f"{hashlib.sha256(files['Kamion.exe']).hexdigest()}  Kamion.exe\r\n".encode("ascii")
    if dev:
        files["WinPixEventRuntime.dll"] = b"MZ pix"
    for rel, data in files.items():
        p = b / rel
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_bytes(data)
    return b


def content(b: Path) -> str:
    """Content hash (ADR 0276) of a synthetic build, as package-windows.py computes it."""
    return pw.postbuild.build_id(pw.postbuild.data_manifest(b), SHA)["contentHash"]


def zname(b: Path, flags: str = "-regions") -> str:
    return f"kamion-0.1.0-{SHA}{flags}-{content(b)}-win64"


def names(zip_path: Path) -> set[str]:
    with zipfile.ZipFile(zip_path) as z:
        return set(z.namelist())


def test_package_excludes_debug_and_metadata(tmp_path):
    b = make_build(tmp_path)
    out = tmp_path / "dist"
    assert pw.main([str(b), "--out-dir", str(out)]) == 0
    zp = out / f"{zname(b)}.zip"
    assert zp.is_file()
    root = f"{zname(b)}/"
    got = names(zp)
    for must in ("Kamion.exe", "UnityPlayer.dll", "UnityCrashHandler64.exe", "Kamion_Data/data.unity3d",
                 "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll", "Kamion-okno.cmd", "build-id.json",
                 "THIRD_PARTY_NOTICES.txt", "README.txt", "SHA256SUMS.txt", "collect-logs.ps1", "Zbierz-logi.cmd"):
        assert root + must in got, must
    for n in got:
        assert n.startswith(root)
        low = n.lower()
        assert "donotship" not in low and "dontship" not in low and not low.endswith(".pdb"), n
    for meta in ("build.json", "Kamion.exe.sha256", "Kamion.content.json", "Kamion.top.txt", "Kamion.variants.txt",
                 "Kamion-knyszyn.cmd", "Kamion-knyszyn-w.cmd", "Kamion_Data.sha256"):
        assert root + meta not in got


def test_sha256_sidecar_and_sums(tmp_path):
    b = make_build(tmp_path)
    out = tmp_path / "dist"
    assert pw.main([str(b), "--out-dir", str(out)]) == 0
    zp = out / f"{zname(b)}.zip"
    side = (out / (zp.name + ".sha256")).read_text(encoding="ascii")
    assert side == f"{hashlib.sha256(zp.read_bytes()).hexdigest()}  {zp.name}\n"
    with zipfile.ZipFile(zp) as z:
        root = f"{zname(b)}/"
        sums = z.read(root + "SHA256SUMS.txt").decode()
        lines = dict(reversed(l.split("  ", 1)) for l in sums.splitlines())
        assert hashlib.sha256(z.read(root + "Kamion.exe")).hexdigest() == lines["Kamion.exe"]
        assert z.testzip() is None
    manifest = json.loads((out / f"{zname(b)}.json").read_text(encoding="utf-8"))
    assert manifest["contentHash"] == content(b) and manifest["regions"] is True
    assert manifest["zipSha256"] in side
    assert "Kamion_BurstDebugInformation_DoNotShip/" in manifest["excluded"]
    assert "Kamion_BackUpThisFolder_ButDontShipItWithYourGame/" in manifest["excluded"]
    assert "UnityPlayer.pdb" in manifest["excluded"]


@pytest.mark.parametrize("recorded", [False, True])
@pytest.mark.parametrize("mixed_case", [False, True])
def test_b480_generated_root_paths_are_reserved(tmp_path, capsys, recorded, mixed_case):
    build = make_build(tmp_path)
    (build / "Kamion_Data" / "README.txt").write_bytes(b"player data")
    if recorded:
        identity = {**pw.postbuild.build_id(pw.postbuild.data_manifest(build), SHA), "marker": "recorded"}
        id_bytes = json.dumps(identity).encode("utf-8")
        # A recorded ID is preserved byte for byte, even if its source name differs in case.
        (build / ("BUILD-ID.JSON" if mixed_case else "build-id.json")).write_bytes(id_bytes)
    out = tmp_path / "dist"
    args = [str(build), "--out-dir", str(out)]
    stem = zname(build)
    assert pw.main(args) == 0
    clean = (out / f"{stem}.zip").read_bytes()
    generated = (
        "README.txt", "SHA256SUMS.txt", "collect-logs.ps1", "Zbierz-logi.cmd",
        "THIRD_PARTY_NOTICES.txt", "kamion-nav-odbl.zip",
    )
    for name in generated:
        (build / (name.swapcase() if mixed_case else name)).write_bytes(b"stale")
    capsys.readouterr()
    assert pw.main([*args, "--dry-run"]) == 0
    dry_run = capsys.readouterr().out
    for name in generated:
        assert f"exclude {name.casefold()}" in dry_run.casefold()
    assert pw.main(args) == 0
    archive = out / f"{stem}.zip"
    assert archive.read_bytes() == clean
    with zipfile.ZipFile(archive) as z:
        assert z.testzip() is None
        prefix = stem + "/"
        paths = [name.removeprefix(prefix) for name in z.namelist()]
        assert len(paths) == len({name.casefold() for name in paths})
        sums = [line.split("  ", 1) for line in z.read(prefix + "SHA256SUMS.txt").decode("ascii").splitlines()]
        assert sorted(name for _, name in sums) == sorted(set(paths) - {"SHA256SUMS.txt"})
        for digest, name in sums:
            assert hashlib.sha256(z.read(prefix + name)).hexdigest() == digest
        for name in generated[:-1]:
            assert paths.count(name) == 1
            assert z.read(prefix + name) != b"stale"
        assert "kamion-nav-odbl.zip" not in paths
        packaged_id = z.read(prefix + "build-id.json")
        if recorded:
            assert packaged_id == id_bytes
        else:
            assert json.loads(packaged_id) == pw.postbuild.build_id(pw.postbuild.data_manifest(build), SHA)
        assert z.read(prefix + "Kamion_Data/README.txt") == b"player data"

    # Windows extraction also requires a reserved root file to have no descendant paths.
    stale_sums = build / ("SHA256SUMS.txt".swapcase() if mixed_case else "SHA256SUMS.txt")
    stale_sums.unlink()
    stale_sums.mkdir()
    (stale_sums / "old.txt").write_bytes(b"stale")
    assert pw.main(args) == 0
    assert archive.read_bytes() == clean


def test_same_name_publishers_cannot_mix_zip_and_manifest(tmp_path, monkeypatch, capsys):
    first = make_build(tmp_path / "first")
    second = make_build(tmp_path / "second")
    (second / "UnityPlayer.dll").write_bytes(b"MZ different runtime")
    assert zname(first) == zname(second)
    out = tmp_path / "dist"
    archive = out / f"{zname(first)}.zip"
    replace = Path.replace
    other_exit = []

    def competing_publish(source, target):
        result = replace(source, target)
        if target == archive and not other_exit:
            other_exit.append(None)
            other_exit[0] = pw.main([str(second), "--out-dir", str(out)])
        return result

    monkeypatch.setattr(Path, "replace", competing_publish)
    assert pw.main([str(first), "--out-dir", str(out)]) == 0
    manifest = json.loads(archive.with_suffix(".json").read_bytes())
    with zipfile.ZipFile(archive) as zf:
        for entry in manifest["entries"]:
            payload = zf.read(f"{zname(first)}/{entry['path']}")
            assert (hashlib.sha256(payload).hexdigest(), len(payload)) == (entry["sha256"], entry["bytes"])
    digest = hashlib.sha256(archive.read_bytes()).hexdigest()
    assert manifest["zipSha256"] == digest
    assert archive.with_suffix(".zip.sha256").read_text() == f"{digest}  {archive.name}\n"
    assert other_exit == [2]
    assert "publication already in progress" in capsys.readouterr().err
    assert len(list(out.iterdir())) == 3


@pytest.mark.parametrize("existing", [False, True])
@pytest.mark.parametrize("suffix", [".json", ".zip"])
def test_failed_publication_restores_previous_output(tmp_path, monkeypatch, existing, suffix):
    build = make_build(tmp_path)
    out = tmp_path / "dist"
    argv = [str(build), "--out-dir", str(out)]
    if existing:
        assert pw.main(argv) == 0
    before = {p.name: p.read_bytes() for p in out.iterdir()} if existing else {}
    (build / "UnityPlayer.dll").write_bytes(b"MZ different runtime")
    blocked_path = out / f"{zname(build)}{suffix}"
    replace = Path.replace

    def refuse_new_file(source, target):
        if target == blocked_path and source.name == target.name:
            raise PermissionError("test: destination in use")
        return replace(source, target)

    monkeypatch.setattr(Path, "replace", refuse_new_file)
    assert pw.main(argv) == 2
    assert {p.name: p.read_bytes() for p in out.iterdir()} == before


@pytest.mark.parametrize("recorded", [False, True], ids=["legacy-id", "recorded-id"])
@pytest.mark.parametrize("replacement", [b"y" * 4096, b"short", None],
                         ids=["same-size", "truncated", "removed"])
def test_changed_data_after_planning_prevents_publication(tmp_path, monkeypatch, capsys, recorded, replacement):
    build = make_build(tmp_path)
    original = build / "Kamion_Data/data.unity3d"
    if recorded:
        pw.postbuild.write_build_id(build, pw.postbuild.data_manifest(build), SHA)
    out = tmp_path / "dist"
    argv = [str(build), "--out-dir", str(out)]
    assert pw.main(argv) == 0
    published = {p.name: p.read_bytes() for p in out.iterdir()}
    assert len(published) == 3
    write_package = pw.write_package

    def mutate_then_write(plan, *args):
        if replacement is None:
            original.unlink()
        else:
            original.write_bytes(replacement)
        return write_package(plan, *args)

    monkeypatch.setattr(pw, "write_package", mutate_then_write)
    assert pw.main(argv) == 2
    assert "Kamion_Data/data.unity3d" in capsys.readouterr().err
    assert {p.name: p.read_bytes() for p in out.iterdir()} == published


def test_changed_build_id_after_planning_prevents_publication(tmp_path):
    build = make_build(tmp_path)
    identity = pw.postbuild.write_build_id(build, pw.postbuild.data_manifest(build), SHA)
    plan = pw.plan_package(build)
    identity["contentHash"] = "0" * 12
    (build / "build-id.json").write_text(json.dumps(identity), encoding="utf-8")
    out = tmp_path / "dist"
    with pytest.raises(pw.PackageError, match=r"build-id\.json: .* changed after package planning"):
        pw.write_package(plan, out, pw.extras(plan))
    assert not list(out.iterdir())


@pytest.mark.parametrize("declarations", ["both", "json", "sidecar", "legacy"])
def test_b420_packages_matching_or_legacy_exe(tmp_path, capsys, declarations):
    build = make_build(tmp_path)
    digest = hashlib.sha256((build / "Kamion.exe").read_bytes()).hexdigest()
    if declarations in ("both", "json"):
        (build / "build.json").write_text(json.dumps({"exeSha256": digest.upper()}), encoding="utf-8-sig")
    if declarations in ("json", "legacy"):
        (build / "Kamion.exe.sha256").unlink()
    if declarations == "legacy":
        (build / "build.json").unlink()
    out = tmp_path / "dist"
    args = [str(build), "--out-dir", str(out)]
    warning = "Kamion.exe SHA-256 not verified against build metadata"
    assert pw.main([*args, "--dry-run"]) == 0
    assert not out.exists()
    assert (warning in capsys.readouterr().out) == (declarations == "legacy")
    assert pw.main(args) == 0
    assert (warning in capsys.readouterr().out) == (declarations == "legacy")
    zip_path, = out.glob("*.zip")
    manifest = json.loads(zip_path.with_suffix(".json").read_text(encoding="utf-8"))
    assert any(warning in msg for msg in manifest["warnings"]) == (declarations == "legacy")
    with zipfile.ZipFile(zip_path) as archive:
        assert hashlib.sha256(archive.read(f"{zip_path.stem}/Kamion.exe")).hexdigest() == digest


@pytest.mark.parametrize("recorded", [True, False], ids=["recorded-exe", "legacy-exe"])
def test_b473_rejects_empty_exe_without_touching_publication(tmp_path, capsys, recorded):
    build = make_build(tmp_path)
    pw.postbuild.write_build_id(build, pw.postbuild.data_manifest(build), SHA)
    out = tmp_path / "dist"
    assert pw.main([str(build), "--out-dir", str(out)]) == 0
    published = {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in out.iterdir()}
    assert len(published) == 3
    capsys.readouterr()

    (build / "Kamion.exe").write_bytes(b"")
    meta = build / "build.json"
    sidecar = build / "Kamion.exe.sha256"
    if recorded:
        digest = hashlib.sha256(b"").hexdigest()
        meta.write_text(json.dumps({"exeSha256": digest}), encoding="utf-8")
        sidecar.write_text(f"{digest}  Kamion.exe\n", encoding="ascii")
    else:
        meta.unlink()
        sidecar.unlink()

    fresh = tmp_path / "fresh"
    for target in (fresh, out):
        args = [str(build), "--out-dir", str(target)]
        for flags in (["--dry-run"], []):
            assert pw.main([*args, *flags]) == 2
            captured = capsys.readouterr()
            assert "Kamion.exe: empty file (0 bytes)" in captured.err
            assert not captured.out
            assert not fresh.exists()
            assert {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in out.iterdir()} == published


@pytest.mark.parametrize(("problem", "diagnostic"), [
    ("mismatch", "Kamion.exe: SHA-256 does not match"),
    ("conflict", "disagree"),
    ("json-null", "build.json: exeSha256"),
    ("json-short", "build.json: exeSha256"),
    ("sidecar-wrong-name", "Kamion.exe.sha256"),
    ("sidecar-empty", "Kamion.exe.sha256"),
    ("sidecar-not-ascii", "Kamion.exe.sha256"),
])
def test_b420_rejects_bad_exe_declarations(tmp_path, capsys, problem, diagnostic):
    build = make_build(tmp_path)
    exe = build / "Kamion.exe"
    digest = hashlib.sha256(exe.read_bytes()).hexdigest()
    meta = build / "build.json"
    sidecar = build / "Kamion.exe.sha256"
    if problem == "mismatch":
        exe.write_bytes(b"MZ bad")
    elif problem in ("conflict", "json-null", "json-short"):
        value = {"conflict": "0" * 64, "json-null": None, "json-short": "abc"}[problem]
        meta.write_text(json.dumps({"exeSha256": value}), encoding="utf-8")
    else:
        bad_sidecars = {
            "sidecar-wrong-name": f"{digest}  Other.exe\n".encode("ascii"),
            "sidecar-empty": b"",
            "sidecar-not-ascii": b"\xff",
        }
        sidecar.write_bytes(bad_sidecars[problem])
        meta.write_text(json.dumps({"exeSha256": digest}), encoding="utf-8")

    out = tmp_path / "dist"
    args = [str(build), "--out-dir", str(out)]
    for flags in (["--dry-run"], []):
        assert pw.main([*args, *flags]) == 2
        assert diagnostic in capsys.readouterr().err
        assert not out.exists()


@pytest.mark.parametrize("recorded", [True, False], ids=["recorded-exe", "legacy-exe"])
def test_b420_rejects_same_size_exe_change_after_planning(tmp_path, monkeypatch, capsys, recorded):
    build = make_build(tmp_path)
    exe = build / "Kamion.exe"
    if not recorded:
        (build / "Kamion.exe.sha256").unlink()
    replacement = b"MZ bad"
    assert len(replacement) == exe.stat().st_size
    out = tmp_path / "dist"
    args = [str(build), "--out-dir", str(out)]
    assert pw.main(args) == 0
    published = {p.name: p.read_bytes() for p in out.iterdir()}
    assert len(published) == 3
    write_package = pw.write_package

    def replace_exe_then_write(plan, *args):
        exe.write_bytes(replacement)
        return write_package(plan, *args)

    monkeypatch.setattr(pw, "write_package", replace_exe_then_write)
    assert pw.main(args) == 2
    assert "Kamion.exe: content or size changed after package planning" in capsys.readouterr().err
    assert {p.name: p.read_bytes() for p in out.iterdir()} == published


@pytest.mark.parametrize("recorded", [False, True], ids=["legacy-id", "recorded-id"])
def test_planned_data_identity_matches_published_zip(tmp_path, recorded):
    build = make_build(tmp_path)
    expected = pw.postbuild.data_manifest(build)
    if recorded:
        pw.postbuild.write_build_id(build, expected, SHA)
    out = tmp_path / "dist"
    assert pw.main([str(build), "--out-dir", str(out)]) == 0
    stem = zname(build)
    archive = out / f"{stem}.zip"
    manifest = json.loads((out / f"{stem}.json").read_bytes())
    zip_sha256 = hashlib.sha256(archive.read_bytes()).hexdigest()
    assert manifest["zipSha256"] == zip_sha256
    assert (out / f"{stem}.zip.sha256").read_text() == f"{zip_sha256}  {stem}.zip\n"
    with zipfile.ZipFile(archive) as zf:
        identity = json.loads(zf.read(f"{stem}/build-id.json"))
        sums = zf.read(f"{stem}/SHA256SUMS.txt").decode()
        data_entries = []
        for path, digest, size in expected:
            data = zf.read(f"{stem}/{path}")
            assert (hashlib.sha256(data).hexdigest(), len(data)) == (digest, size)
            assert f"{digest}  {path}" in sums.splitlines()
            assert {"path": path, "sha256": digest, "bytes": size} in manifest["entries"]
            data_entries.append(f"{digest}  {path}\n")
        full = hashlib.sha256("".join(data_entries).encode("utf-8")).hexdigest()
        assert identity["contentSha256"] == full
        assert identity["contentHash"] == manifest["contentHash"] == full[:12]
        assert identity["gitSha"] == manifest["sha"] == SHA
        assert identity["contentFiles"] == len(expected)
        assert identity["contentBytes"] == sum(size for _, _, size in expected)


def test_reproducible(tmp_path):
    b = make_build(tmp_path)
    a, c = tmp_path / "a", tmp_path / "c"
    assert pw.main([str(b), "--out-dir", str(a)]) == 0
    assert pw.main([str(b), "--out-dir", str(c)]) == 0
    za = (a / f"{zname(b)}.zip").read_bytes()
    zc = (c / f"{zname(b)}.zip").read_bytes()
    assert za == zc  # README carries today's date only; same day = identical bytes


def test_compresslevel_applies_to_every_zip_entry(tmp_path, monkeypatch):
    build = make_build(tmp_path)
    monkeypatch.setattr(pw, "extras", lambda plan, notices: {"extra.txt": b"x" * 4096})
    root = f"{zname(build)}/"
    payloads = {"Kamion_Data/data.unity3d": b"x" * 4096, "extra.txt": b"x" * 4096}
    sizes = {}
    for level in (0, 9):
        out = tmp_path / str(level)
        assert pw.main([str(build), "--out-dir", str(out), "--compresslevel", str(level)]) == 0
        archive = out / f"{zname(build)}.zip"
        digest = hashlib.sha256(archive.read_bytes()).hexdigest()
        assert archive.with_suffix(".zip.sha256").read_text() == f"{digest}  {archive.name}\n"
        manifest = json.loads(archive.with_suffix(".json").read_text(encoding="utf-8"))
        assert manifest["zipSha256"] == digest
        with zipfile.ZipFile(archive) as z:
            assert z.testzip() is None
            for name, payload in payloads.items():
                assert z.read(root + name) == payload
            sums = z.read(root + "SHA256SUMS.txt").decode("ascii")
            for entry in manifest["entries"]:
                name = entry["path"]
                actual = hashlib.sha256(z.read(root + name)).hexdigest()
                assert actual == entry["sha256"]
                assert f"{actual}  {name}" in sums.splitlines()
            sizes[level] = {info.filename: info.compress_size for info in z.infolist()}
    for name in (*payloads, "SHA256SUMS.txt"):
        assert sizes[9][root + name] < sizes[0][root + name]


@pytest.mark.parametrize("level", [-1, 10])
@pytest.mark.parametrize("dry_run", [False, True])
def test_compresslevel_out_of_range(tmp_path, capsys, level, dry_run):
    build = make_build(tmp_path)
    out = tmp_path / "dist"
    args = [str(build), "--out-dir", str(out), "--compresslevel", str(level)]
    if dry_run:
        args.append("--dry-run")
    assert pw.main(args) == 2
    assert "--compresslevel" in capsys.readouterr().err
    assert not out.exists()


def test_dev_build_refused_unless_allowed(tmp_path):
    b = make_build(tmp_path, name=f"kamion-0.1.0-{SHA}-regions-dev", dev=True)
    assert pw.main([str(b), "--out-dir", str(tmp_path / "d")]) == 2
    assert pw.main([str(b), "--out-dir", str(tmp_path / "d"), "--allow-dev"]) == 0
    assert (tmp_path / "d" / f"{zname(b, '-regions-dev')}.zip").is_file()


def test_pix_dll_marks_dev_even_without_flag(tmp_path):
    b = make_build(tmp_path, build_json={"version": "0.1.0", "sha": SHA})
    (b / "WinPixEventRuntime.dll").write_bytes(b"MZ")
    with pytest.raises(pw.PackageError):
        pw.plan_package(b)


@pytest.mark.parametrize("recorded", [False, True])
def test_dirty_refused_unless_allowed(tmp_path, recorded):
    b = make_build(tmp_path, name=f"kamion-0.1.0-{SHA}-dirty-regions", build_json={})
    if recorded:
        pw.postbuild.write_build_id(b, pw.postbuild.data_manifest(b), f"{SHA}-dirty")
    assert pw.main([str(b), "--out-dir", str(tmp_path / "d")]) == 2
    assert pw.main([str(b), "--out-dir", str(tmp_path / "d"), "--allow-dirty"]) == 0
    assert (tmp_path / "d" / f"{zname(b, '-regions-dirty')}.zip").is_file()


def test_low_variant_name(tmp_path):
    b = make_build(tmp_path, name=f"kamion-0.1.0-{SHA}-low",
                   build_json={"version": "0.1.0", "sha": SHA, "worldHigh": False, "development": False})
    assert pw.plan_package(b).name == zname(b, "-low")


def test_missing_exe_or_data(tmp_path):
    b = make_build(tmp_path)
    (b / "Kamion.exe").unlink()
    assert pw.main([str(b), "--dry-run"]) == 2
    b2 = make_build(tmp_path / "x")
    import shutil
    shutil.rmtree(b2 / "Kamion_Data")
    assert pw.main([str(b2), "--dry-run"]) == 2


@pytest.mark.parametrize("dry_run", [False, True])
def test_missing_unity_player(tmp_path, capsys, dry_run):
    build = make_build(tmp_path)
    (build / "UnityPlayer.dll").unlink()
    out = tmp_path / "dist"
    args = [str(build), "--out-dir", str(out)]
    if dry_run:
        args.append("--dry-run")
    assert pw.main(args) == 2
    assert "UnityPlayer.dll missing" in capsys.readouterr().err
    assert not out.exists()


@pytest.mark.parametrize("dry_run", [False, True])
def test_empty_unity_player_rejected_without_touching_publication(tmp_path, capsys, dry_run):
    build = make_build(tmp_path)
    out = tmp_path / "dist"
    assert pw.main([str(build), "--out-dir", str(out)]) == 0
    published = {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in out.iterdir()}
    assert len(published) == 3
    capsys.readouterr()

    (build / "UnityPlayer.dll").write_bytes(b"")
    fresh = tmp_path / "fresh"
    for target in (fresh, out):
        args = [str(build), "--out-dir", str(target)]
        if dry_run:
            args.append("--dry-run")
        assert pw.main(args) == 2
        captured = capsys.readouterr()
        assert "UnityPlayer.dll" in captured.err
        assert "0 bytes" in captured.err
        assert not captured.out

    assert not fresh.exists()
    assert {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in out.iterdir()} == published


def test_unity_player_emptied_after_planning_prevents_publication(tmp_path):
    build = make_build(tmp_path)
    plan = pw.plan_package(build)
    (build / "UnityPlayer.dll").write_bytes(b"")
    out = tmp_path / "dist"
    with pytest.raises(pw.PackageError, match=r"UnityPlayer\.dll: empty file \(0 bytes\)"):
        pw.write_package(plan, out, pw.extras(plan))
    assert not list(out.iterdir())


def test_b491_rejects_same_size_unity_player_change_after_planning(tmp_path, monkeypatch, capsys):
    build = make_build(tmp_path)
    dll = build / "UnityPlayer.dll"
    original = dll.read_bytes()
    replacement = original[:-1] + bytes([original[-1] ^ 1])
    out = tmp_path / "dist"
    fresh = tmp_path / "fresh"
    assert pw.main([str(build), "--out-dir", str(out)]) == 0
    published = {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in out.iterdir()}
    assert len(published) == 3
    capsys.readouterr()

    write_package = pw.write_package

    def replace_dll_then_write(plan, *args):
        dll.write_bytes(replacement)
        return write_package(plan, *args)

    with monkeypatch.context() as patch:
        patch.setattr(pw, "write_package", replace_dll_then_write)
        for target in (fresh, out):
            dll.write_bytes(original)
            assert pw.main([str(build), "--out-dir", str(target)]) == 2
            assert "UnityPlayer.dll: content or size changed after package planning" in capsys.readouterr().err

    assert not list(fresh.iterdir())
    assert {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in out.iterdir()} == published
    assert pw.main([str(build), "--out-dir", str(fresh)]) == 0
    assert {p.name for p in fresh.iterdir()} == published.keys()
    with zipfile.ZipFile(fresh / f"{zname(build)}.zip") as archive:
        assert archive.read(f"{zname(build)}/UnityPlayer.dll") == replacement


MONO_RUNTIME = "MonoBleedingEdge/EmbedRuntime/mono-2.0-bdwgc.dll"
IL2CPP_RUNTIME = "GameAssembly.dll"


@pytest.fixture(params=[MONO_RUNTIME, IL2CPP_RUNTIME], ids=["mono", "il2cpp"])
def backend_build(tmp_path, request):
    build = make_build(tmp_path)
    if request.param == IL2CPP_RUNTIME:
        shutil.rmtree(build / "MonoBleedingEdge")
        (build / "Kamion_Data/il2cpp_data").mkdir()
        (build / "Kamion_Data/il2cpp_data/metadata.dat").write_bytes(b"metadata")
        (build / IL2CPP_RUNTIME).write_bytes(b"MZ il2cpp")
    return build, request.param


@pytest.mark.parametrize("damage", ["missing", "empty", "directory"])
def test_b501_validates_runtime_before_packaging(backend_build, tmp_path, capsys, damage):
    build, runtime = backend_build
    out = tmp_path / "dist"
    args = [str(build), "--out-dir", str(out)]
    assert pw.main([*args, "--dry-run"]) == 0
    assert not out.exists()
    assert pw.main(args) == 0
    published = {p.name: p.read_bytes() for p in out.iterdir()}
    assert len(published) == 3
    with zipfile.ZipFile(out / f"{zname(build)}.zip") as archive:
        assert archive.read(f"{zname(build)}/{runtime}") == (build / runtime).read_bytes()

    dll = build / runtime
    if damage == "empty":
        dll.write_bytes(b"")
    else:
        dll.unlink()
        if damage == "directory":
            dll.mkdir()
    for flags in (["--dry-run"], []):
        assert pw.main([*args, *flags]) == 2
        assert runtime in capsys.readouterr().err
        assert {p.name: p.read_bytes() for p in out.iterdir()} == published


def test_b501_rejects_runtime_replacement_after_planning(backend_build, tmp_path, monkeypatch, capsys):
    build, runtime = backend_build
    out = tmp_path / "dist"
    args = [str(build), "--out-dir", str(out)]
    assert pw.main(args) == 0
    published = {p.name: p.read_bytes() for p in out.iterdir()}
    dll = build / runtime
    write_package = pw.write_package

    def replace_runtime_then_write(plan, *args):
        original = dll.read_bytes()
        dll.write_bytes(original[:-1] + bytes([original[-1] ^ 1]))
        return write_package(plan, *args)

    monkeypatch.setattr(pw, "write_package", replace_runtime_then_write)
    assert pw.main(args) == 2
    assert f"{runtime}: content or size changed after package planning" in capsys.readouterr().err
    assert {p.name: p.read_bytes() for p in out.iterdir()} == published


def test_b501_il2cpp_selected_by_game_assembly(tmp_path):
    build = make_build(tmp_path)
    shutil.rmtree(build / "MonoBleedingEdge")
    (build / IL2CPP_RUNTIME).write_bytes(b"MZ il2cpp")
    assert pw.main([str(build), "--dry-run"]) == 0


def test_b501_rejects_mixed_backend_markers(tmp_path, capsys):
    build = make_build(tmp_path)
    (build / IL2CPP_RUNTIME).write_bytes(b"MZ il2cpp")
    assert pw.main([str(build), "--dry-run"]) == 2
    error = capsys.readouterr().err
    assert "MonoBleedingEdge" in error and IL2CPP_RUNTIME in error


def test_b501_missing_mono_directory_still_requires_runtime(tmp_path, capsys):
    build = make_build(tmp_path)
    shutil.rmtree(build / "MonoBleedingEdge")
    assert pw.main([str(build), "--dry-run"]) == 2
    assert MONO_RUNTIME in capsys.readouterr().err


def test_bad_sha_rejected(tmp_path):
    b = make_build(tmp_path, name="player", build_json={})
    with pytest.raises(pw.PackageError):
        pw.plan_package(b)  # no build.json data, folder name not kamion-<ver>-<sha>
    assert pw.plan_package(b, version="0.2.0", sha="abcdef1").name == f"kamion-0.2.0-abcdef1-{content(b)}-win64"
    with pytest.raises(pw.PackageError):
        pw.plan_package(b, version="0.2.0", sha="not-a-sha")


def test_dry_run_writes_nothing(tmp_path):
    b = make_build(tmp_path)
    out = tmp_path / "dist"
    assert pw.main([str(b), "--out-dir", str(out), "--dry-run"]) == 0
    assert not out.exists()


@pytest.mark.parametrize(("metadata", "field"), [
    ([], "object"),
    (None, "object"),
    ({"sha": 123}, "sha"),
    ({"sha": False}, "sha"),
    ({"version": ["0.1.0"]}, "version"),
    ({"version": None}, "version"),
])
@pytest.mark.parametrize("mode", [[], ["--dry-run"]], ids=["package", "dry-run"])
def test_build_json_rejects_wrong_types(tmp_path, capsys, metadata, field, mode):
    b = make_build(tmp_path)
    (b / "build.json").write_text(json.dumps(metadata), encoding="utf-8-sig")
    out = tmp_path / "dist"

    assert pw.main([str(b), "--out-dir", str(out), *mode]) == 2
    result = capsys.readouterr()
    assert result.out == ""
    assert "build.json" in result.err and field in result.err
    assert not out.exists()


@pytest.mark.parametrize("has_metadata", [True, False], ids=["object", "missing"])
def test_build_json_identity_and_folder_fallback(tmp_path, capsys, has_metadata):
    b = make_build(tmp_path, build_json={"version": "0.2.0", "sha": "abcdef1"})
    if not has_metadata:
        (b / "build.json").unlink()
    out = tmp_path / "dist"
    expected = f"kamion-0.2.0-abcdef1-regions-{content(b)}-win64" if has_metadata else zname(b)

    assert pw.main([str(b), "--out-dir", str(out), "--dry-run"]) == 0
    result = capsys.readouterr()
    assert f"package  {expected}.zip" in result.out
    assert result.err == ""
    assert not out.exists()

    assert pw.main([str(b), "--out-dir", str(out)]) == 0
    assert {p.name for p in out.iterdir()} == {
        f"{expected}.zip", f"{expected}.zip.sha256", f"{expected}.json",
    }


@pytest.mark.parametrize("location", ["root", "nested", "relative"])
def test_output_inside_build_rejected_before_planning(tmp_path, monkeypatch, capsys, location):
    build = make_build(tmp_path)
    out = build if location == "root" else build / "Kamion_Data" / "dist"
    monkeypatch.chdir(tmp_path)
    if location == "relative":
        args = [build.name, "--out-dir", str(Path(build.name, "unused", "..", "Kamion_Data", "dist"))]
    else:
        args = [str(build), "--out-dir", str(out)]
    before = sorted(build.rglob("*"))

    def unexpected_plan(*args):
        pytest.fail("output validation must precede package planning")

    monkeypatch.setattr(pw, "plan_package", unexpected_plan)
    for flags in ([], [], ["--dry-run"]):
        assert pw.main([*args, *flags]) == 2
        assert "--out-dir must be outside the build directory" in capsys.readouterr().err
    assert sorted(build.rglob("*")) == before


def test_writer_rejects_output_inside_build(tmp_path):
    build = make_build(tmp_path)
    plan = pw.plan_package(build)
    out = build / "dist"
    with pytest.raises(pw.PackageError, match="--out-dir must be outside the build directory"):
        pw.write_package(plan, out, {})
    assert not out.exists()


def test_notices_from_attributions(tmp_path):
    res = tmp_path / "Resources"
    (res / "About").mkdir(parents=True)
    (res / "Fonts").mkdir()
    (res / "Fonts/Lic.txt").write_text("LICENCE BODY\nline 2\n", encoding="utf-8")
    src = res / "About/attributions.txt"
    src.write_text("# hidden comment R-P0-2\n= Mapy\n\n== OSM\n© OpenStreetMap contributors\n\n== Font\n@include Fonts/Lic\n",
                   encoding="utf-8")
    text = pw.render_notices(src, res)
    assert "hidden comment" not in text
    assert "MAPY\n====" in text and "OSM\n---" in text
    assert "© OpenStreetMap contributors" in text and "LICENCE BODY\nline 2" in text
    assert pw.licence_blockers(src)  # R-P0-2 note still present


def test_real_notices_render_and_have_core_attributions():
    text = pw.render_notices()
    for must in ("OpenStreetMap", "ODbL", "Główny Urząd Geodezji i Kartografii", "SIL Open Font License", "Apache License",
                 "Państwowy Rejestr Granic", "Geofabrik z 8 listopada 2026 r.", "Cobblestone 03", "Cobblestone Floor 08",
                 "Kościół w Radulach", pw.ODBL_ZIP):
        assert must in text, must
    assert "UNVERIFIED" not in text  # '#' comment lines stay out of the shipped notices
    internal = pw.render_notices(offer=False)
    assert pw.ODBL_ZIP not in internal
    assert pw.odbl.ATTRIBUTION in internal


def test_release_mode_blocks_on_open_licence_items(tmp_path):
    b = make_build(tmp_path)
    assert pw.main([str(b), "--out-dir", str(tmp_path / "r"), "--release", "--dry-run"]) == 3
    assert pw.main([str(b), "--release", "--allow-dev", "--dry-run"]) == 2


def test_postbuild_does_not_rebind_old_snapshot_to_changed_player(tmp_path, assets):
    b = make_build(tmp_path)
    snapshot = b / pw.postbuild.ODBL_ASSETS
    shutil.copytree(assets[0], snapshot / "Assets")
    first = pw.postbuild.build_id(pw.postbuild.data_manifest(b), SHA)
    (snapshot / ".player-content-sha256").write_text(first["contentSha256"], encoding="ascii")
    assert pw.postbuild.main([str(b), "--git-sha", SHA]) == 0
    assert "odblAssetsSha256" in pw.postbuild.read_build_id(b)

    # Keep the old snapshot while replacing the player data in the same folder.
    (b / "Kamion_Data/data.unity3d").write_bytes(b"second player")
    assert pw.postbuild.main([str(b), "--git-sha", SHA]) == 0
    second = pw.postbuild.read_build_id(b)
    assert second["contentSha256"] != first["contentSha256"]
    assert "odblAssetsSha256" not in second
    assert pw.main([str(b), "--release", "--dry-run"]) == 3


def test_variant_b_binds_offer_to_player_snapshot_and_release_review(tmp_path, assets):
    log = tmp_path / "unity-build.log"
    log.write_text(f"[BUILD] Windows x64 → C:/player/Kamion.exe (development=False, worldHigh=True) "
                   f"scenes=[{pw.WORLD_ROOT}tile/World_tile_High_Tile.unity]\n", encoding="utf-8")
    b = make_build(tmp_path, build_json={"version": "0.1.0", "sha": SHA, "log": str(log),
                                        "regionIds": ["knyszyn"]})
    (b / pw.ODBL_ZIP).write_bytes(b"old export")
    snapshot = b / pw.postbuild.ODBL_ASSETS / "Assets"
    shutil.copytree(assets[0], snapshot)
    resources = snapshot / pw.ABOUT_RESOURCES.relative_to(pw.REPO / "game/Assets")
    attribution = resources / "About/attributions.txt"
    attribution.parent.mkdir(parents=True)
    offer = f"Baza nawigacji (ODbL 1.0) jest dostępna w dołączonym pliku {pw.ODBL_ZIP}."
    attribution.write_text(f"== OpenStreetMap\n{pw.odbl.ATTRIBUTION}\n{pw.odbl.LICENSE_URL}\n\n{offer}"
                           f"\n\n== GUGiK\n{pw.odbl.BDOT_ATTRIBUTION}\n", encoding="utf-8")
    entries = pw.postbuild.data_manifest(b)
    stamp = snapshot.parent / pw.postbuild.ODBL_PLAYER_HASH
    stamp.write_text(pw.postbuild.content_sha256(entries), encoding="ascii")
    identity = pw.postbuild.write_build_id(b, entries, SHA)
    archive, _ = pw.navigation_offer(pw.plan_package(b))
    review = tmp_path / "review.json"
    receipt = {
        "contentSha256": identity["contentSha256"],
        "odblZipSha256": hashlib.sha256(archive).hexdigest(),
        "mixedDataReviewed": True,
        "derivativeScopeReviewed": True,
        "freeUnrestrictedAccess": True,
        "audioReviewed": True,
        "audioBankSha256": pw.audio_bank_sha256(),
    }
    out = tmp_path / "dist"
    args = [str(b), "--out-dir", str(out), "--release"]
    assert pw.main([*args, "--dry-run"]) == 3
    args += ["--odbl-review", str(review)]
    review.write_text(json.dumps({**receipt, "derivativeScopeReviewed": False}), encoding="utf-8")
    assert pw.main([*args, "--dry-run"]) == 3
    review.write_text(json.dumps(receipt), encoding="utf-8")
    assert pw.main([*args, "--dry-run"]) == 0
    assert not out.exists()
    assert pw.main(args) == 0
    with zipfile.ZipFile(out / (zname(b) + ".zip")) as player:
        root = zname(b) + "/"
        assert not any(p.startswith(root + pw.postbuild.ODBL_ASSETS) for p in player.namelist())
        assert offer in player.read(root + "THIRD_PARTY_NOTICES.txt").decode("utf-8-sig")
        assert player.namelist().count(root + pw.ODBL_ZIP) == 1
        assert player.read(root + pw.ODBL_ZIP) == archive
        assert receipt["odblZipSha256"] in player.read(root + "SHA256SUMS.txt").decode("ascii")
        with zipfile.ZipFile(io.BytesIO(archive)) as inner:
            assert inner.testzip() is None
    attribution.write_text("changed after the build", encoding="utf-8")
    assert pw.main([*args, "--dry-run"]) == 3


def test_release_rejects_snapshot_from_before_player_binding(tmp_path, assets):
    b = make_build(tmp_path)
    snapshot = b / pw.postbuild.ODBL_ASSETS
    shutil.copytree(assets[0], snapshot / "Assets")
    identity = pw.postbuild.build_id(pw.postbuild.data_manifest(b), SHA)
    identity["odblAssetsSha256"] = pw.postbuild.content_sha256(pw.postbuild.data_manifest(b, snapshot.name))
    (b / pw.postbuild.BUILD_ID).write_text(json.dumps(identity), encoding="utf-8")
    with pytest.raises(ValueError, match="no ODbL Assets snapshot bound"):
        pw.navigation_offer(pw.plan_package(b))


def test_readme_has_requirements_and_no_placeholders(tmp_path):
    plan = pw.plan_package(make_build(tmp_path))
    text = pw.render_readme(plan)
    assert "{" not in text
    for must in ("i5-6400", "Ryzen 3 1200", "GTX 660", "RX 460", "HD 630", "8 GB", "i5-9600", "Ryzen 5 3600",
                 "GTX 1660", "RX 590", "12 GB", "25 GB", "WORKING_VALUE", zname(make_build(tmp_path / "n")),
                 f"dane {content(make_build(tmp_path / 'n2'))}", "-NoCrashes",
                 r"AppData\LocalLow\woogitsugames\Kamion\Player.log"):
        assert must in text, must
    assert "\r\n" in text


# ---------------------------------------------------------------- region launchers (Kamion-<region>.cmd)

def _launcher(scene: str) -> bytes:
    """Same text as build-windows.ps1 writes."""
    return (f'@echo off\r\nstart "" "%~dp0Kamion.exe" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 '
            f'-scene {scene} %*\r\n').encode("ascii")


def _with_launchers(b: Path) -> Path:
    (b / "Kamion-okno.cmd").write_bytes(b'@echo off\r\nstart "" "%~dp0Kamion.exe" -screen-fullscreen 0 %*\r\n')
    (b / "Kamion-knyszyn.cmd").write_bytes(_launcher("knyszyn"))
    (b / "Kamion-knyszyn-w.cmd").write_bytes(_launcher("knyszyn-w"))
    return b


def _plan_names(b: Path) -> tuple[set[str], list[str]]:
    plan = pw.plan_package(b)
    return {f.as_posix() for f in plan.files}, plan.excluded


def test_region_launcher_left_out_when_region_not_in_build(tmp_path):
    # default build (no -Regions): Boot + DrivingLab + WorldC only -> no knyszyn-w scene
    b = _with_launchers(make_build(tmp_path, name=f"kamion-0.1.0-{SHA}",
                                   build_json={"version": "0.1.0", "sha": SHA, "regions": "", "regionsFile": ""}))
    shipped, excluded = _plan_names(b)
    assert "Kamion-okno.cmd" in shipped
    assert "Kamion-knyszyn-w.cmd" in excluded and "Kamion-knyszyn-w.cmd" not in shipped
    assert "Kamion-knyszyn.cmd" in excluded


def test_region_launcher_set_d67_has_no_knyszyn_w(tmp_path):
    # Data/build_regions.json style: set d67 (region_catalog.json) holds knyszyn but not knyszyn-w
    b = _with_launchers(make_build(tmp_path, build_json={"version": "0.1.0", "sha": SHA, "regions": "d67", "regionIds": ["knyszyn"], "regionsFile": ""}))
    shipped, excluded = _plan_names(b)
    assert "Kamion-knyszyn-w.cmd" in excluded
    # int-h3-s23 (leader): was a developer shortcut (ADR 0271 §2); now the knyszyn start for testers when knyszyn is built
    assert "Kamion-knyszyn.cmd" in shipped


def test_region_launcher_ships_when_region_in_build(tmp_path):
    # int-h3-s23 (leader): no developer-only exception any more - Kamion-knyszyn.cmd ships when knyszyn is in the build.
    b = _with_launchers(make_build(tmp_path, build_json={"version": "0.1.0", "sha": SHA, "regionIds": ["knyszyn", "knyszyn-w"]}))
    shipped, excluded = _plan_names(b)
    assert "Kamion-knyszyn-w.cmd" in shipped and "Kamion-okno.cmd" in shipped
    assert "Kamion-knyszyn.cmd" in shipped


def test_other_scene_launcher_ships_only_when_region_in_build(tmp_path):
    # ADR 0271 s23 rule still guards any other root *.cmd with -scene <x>.
    b = make_build(tmp_path / "in", build_json={"version": "0.1.0", "sha": SHA, "regionIds": ["knyszyn", "knyszyn-w"]})
    (b / "Start-knyszyn-w.cmd").write_bytes(_launcher("knyszyn-w"))
    shipped, _ = _plan_names(b)
    assert "Start-knyszyn-w.cmd" in shipped
    c = make_build(tmp_path / "out", build_json={"version": "0.1.0", "sha": SHA, "regions": "d67", "regionIds": ["knyszyn"]})
    (c / "Start-knyszyn-w.cmd").write_bytes(_launcher("knyszyn-w"))
    shipped, excluded = _plan_names(c)
    assert "Start-knyszyn-w.cmd" in excluded and "Start-knyszyn-w.cmd" not in shipped


@pytest.mark.parametrize("mode", ["full", "high", "partial", "missing", "saved"])
def test_region_launcher_zip(tmp_path, mode):
    log = tmp_path / "build-win.log"
    requested = ["knyszyn", "knyszyn-w"]
    info = {"version": "0.1.0", "sha": SHA, "regions": ",".join(requested), "log": str(log)}
    if mode in ("full", "partial", "high"):
        scenes = [pw.postbuild.scene_path(r) for r in requested]
        if mode == "partial":
            scenes.pop()
        elif mode == "high":
            scenes[1] = pw.postbuild.scene_path(requested[1], high=True)
            info["regionIds"] = requested  # conflicting metadata must lose
        log.write_text(f"[BUILD] Windows x64 → C:/a/Kamion.exe (development=False, worldHigh=True) "
                       f"scenes=[{', '.join(scenes)}]\n", encoding="utf-8")
    elif mode == "saved":
        info["regionIds"] = ["knyszyn"]
    b = _with_launchers(make_build(tmp_path, build_json=info))
    out = tmp_path / "dist"
    plan = pw.plan_package(b)
    pw.write_package(plan, out, pw.extras(plan))
    cmds = sorted(Path(n).name for n in names(out / f"{zname(b)}.zip") if n.endswith(".cmd"))
    print(mode, cmds)
    expected = ["Kamion-okno.cmd", "Zbierz-logi.cmd"]
    if mode != "missing":
        expected.append("Kamion-knyszyn.cmd")
    if mode == "full":
        expected.append("Kamion-knyszyn-w.cmd")
    assert cmds == sorted(expected)
    if mode in ("missing", "saved"):
        assert any("Kamion-knyszyn-w.cmd" in w for w in plan.warnings)


def test_region_launcher_build_log_wins(tmp_path):
    # -RegionsAllowMissing: knyszyn-w asked for but not imported -> the build log's scene list is the truth
    log = tmp_path / "build-win.log"
    log.write_text("[BUILD] Windows x64 → C:/a/Kamion.exe (development=False, worldHigh=True) scenes=["
                   "Assets/_Project/Core/Scenes/Boot.unity, Assets/_Generated/World/knyszyn/World_knyszyn.unity]\n",
                   encoding="utf-8")
    b = _with_launchers(make_build(tmp_path, build_json={"version": "0.1.0", "sha": SHA, "regions": "knyszyn,knyszyn-w",
                                                         "log": str(log)}))
    shipped, excluded = _plan_names(b)
    assert "Kamion-knyszyn-w.cmd" in excluded


def test_region_launcher_unknown_build_content(tmp_path):
    b = _with_launchers(make_build(tmp_path, build_json={"version": "0.1.0", "sha": SHA}))
    (b / "build.json").unlink()
    plan = pw.plan_package(b)
    shipped = {f.as_posix() for f in plan.files}
    assert "Kamion-okno.cmd" in shipped and "Kamion-knyszyn-w.cmd" not in shipped
    assert any("scene launchers" in w for w in plan.warnings)


def test_resolve_regions_matches_catalog_rules():
    cat = pw._catalog()
    errs: list[str] = []
    assert pw.resolve_regions(cat, "c, dojlidy", errs) == ["bialystok-industrial-c", "bialystok-dojlidy"]
    assert pw.resolve_regions(cat, "dk65-01..dk65-03", errs) == ["dk65-01", "dk65-02", "dk65-03"]
    assert pw.resolve_regions(cat, "dk65-03 ... dk65-01", errs) == ["dk65-03", "dk65-02", "dk65-01"]
    assert "knyszyn-w" not in pw.resolve_regions(cat, "d67", errs)
    assert errs == []
    pw.resolve_regions(cat, "nie-ma-takiego", errs)
    assert errs


# ---------------------------------------------------------------- ADR 0276: build identity, -regions in the name


def test_regions_flag_from_build_json_and_folder(tmp_path):
    """Review #134 P2-1: the regions build and the default build of one commit must not share a zip name."""
    plain = make_build(tmp_path / "a", name=f"kamion-0.1.0-{SHA}", build_json={"version": "0.1.0", "sha": SHA, "regions": ""})
    reg = make_build(tmp_path / "b", name=f"kamion-0.1.0-{SHA}", build_json={"version": "0.1.0", "sha": SHA, "regions": "d67-full"})
    assert pw.plan_package(plain).name == zname(plain, "")
    assert pw.plan_package(reg).name == zname(reg, "-regions")
    assert pw.plan_package(plain).name != pw.plan_package(reg).name


def test_two_builds_of_one_commit_get_different_names(tmp_path):
    """INTEGRATION s23 §8: Kamion.exe (the Unity stub) is identical, Kamion_Data is not."""
    a = make_build(tmp_path / "a")
    b = make_build(tmp_path / "b")
    (b / "Kamion_Data/data.unity3d").write_bytes(b"y" * 4096)
    assert (a / "Kamion.exe").read_bytes() == (b / "Kamion.exe").read_bytes()
    na, nb = pw.plan_package(a).name, pw.plan_package(b).name
    assert na != nb and na.endswith("-win64") and na[:-6].rsplit("-", 1)[1] == content(a)


def test_recorded_build_id_must_match_data(tmp_path):
    b = make_build(tmp_path)
    pb = pw.postbuild
    doc = pb.write_build_id(b, pb.data_manifest(b), SHA)
    plan = pw.plan_package(b)
    assert plan.content == doc["contentHash"] and plan.build_id is None   # shipped as built, not regenerated
    assert not any("build-id.json missing" in w for w in plan.warnings)
    (b / "Kamion_Data/globalgamemanagers").write_bytes(b"changed after the build")
    with pytest.raises(pw.PackageError, match="changed after the build"):
        pw.plan_package(b)


def test_missing_build_id_generated_and_shipped(tmp_path):
    b = make_build(tmp_path)
    out = tmp_path / "dist"
    assert pw.main([str(b), "--out-dir", str(out)]) == 0
    with zipfile.ZipFile(out / f"{zname(b)}.zip") as z:
        doc = json.loads(z.read(f"{zname(b)}/build-id.json"))
    assert doc["contentHash"] == content(b) and doc["gitSha"] == SHA and doc["schema"] == "kamion/build-id/1"


def test_zbierz_logi_warns_about_crash_dumps(tmp_path):
    plan = pw.plan_package(make_build(tmp_path))
    cmd = pw.extras(plan)["Zbierz-logi.cmd"].decode("ascii")
    assert "*.dmp" in cmd and "-NoCrashes" in cmd and "%*" in cmd


def test_hidden_offer(tmp_path, assets):
    build = make_build(tmp_path)
    snapshot = build / pw.postbuild.ODBL_ASSETS / "Assets"
    shutil.copytree(assets[0], snapshot)
    attr = snapshot / pw.ABOUT_RESOURCES.relative_to(pw.REPO / "game/Assets") / "About/attributions.txt"
    attr.parent.mkdir(parents=True)
    attr.write_text(f"== OpenStreetMap\n{pw.odbl.ATTRIBUTION}\n{pw.odbl.LICENSE_URL}\n# {pw.ODBL_ZIP}"
                    f"\n== GUGiK\n{pw.odbl.BDOT_ATTRIBUTION}\n", encoding="utf-8")
    entries = pw.postbuild.data_manifest(build)
    (snapshot.parent / pw.postbuild.ODBL_PLAYER_HASH).write_text(pw.postbuild.content_sha256(entries))
    pw.postbuild.write_build_id(build, entries, SHA)
    with pytest.raises(ValueError, match="OpenStreetMap section"):
        pw.navigation_offer(pw.plan_package(build))


LOOP_CMD = b'@echo off\r\nstart "" "%~dp0Kamion.exe" -scene bialystok-industrial-c -stream 1 %*\r\n'


@pytest.mark.parametrize("gap", ["complete", "start", "s8-12", "base-high", "tile-low", "tile-high",
                                 "global-high", "unknown", "no-log"])
def test_loop_launcher(tmp_path, gap):
    pb = pw.postbuild
    regions = json.loads(pb.LOOP_MANIFEST.read_text(encoding="utf-8-sig"))["regions"]
    scenes = [pb.scene_path(r, h, t) for r in regions for h in (False, True) for t in (False, True)]
    assert len(set(scenes)) == 180
    missing = {"start": pb.scene_path("bialystok-industrial-c"), "s8-12": pb.scene_path("s8-12"),
               "base-high": pb.scene_path("s8-12", True), "tile-low": pb.scene_path("s8-12", False, True),
               "tile-high": pb.scene_path("s8-12", True, True)}
    if gap in missing:
        scenes.remove(missing[gap])
    if gap == "global-high":
        scenes.append(pb.scene_path("outside", tile=True))
    log = tmp_path / "build.log"
    log.write_text("unknown" if gap == "unknown" else f"[BUILD] Windows x64 -> player scenes=[{', '.join(scenes)}]",
                   encoding="utf-8")
    meta = {"version": "0.1.0", "sha": SHA, "regionIds": regions}
    if gap != "no-log":
        meta["log"] = str(log)
    build = make_build(tmp_path, build_json=meta)
    shortcut = build / "Kamion-petla.cmd"
    shortcut.write_bytes(b"stale")
    args = [] if gap == "no-log" else ["--log", str(log)]
    assert pb.main([str(build), *args]) == (2 if gap == "unknown" else 0)
    assert shortcut.exists() == (gap == "complete")
    if shortcut.exists():
        assert shortcut.read_bytes() == LOOP_CMD
    else:
        shortcut.write_bytes(LOOP_CMD)  # simulate a leftover copied in after postbuild
    plan = pw.plan_package(build)
    assert (Path(shortcut.name) in plan.files) == (gap == "complete")
    if gap == "complete":
        shortcut.write_bytes(b"stale")
        assert Path(shortcut.name) not in pw.plan_package(build).files


def _build12_fixture(root, stage, assets):
    queues = ["artifacts/regen-wave-18-s25/queue-full.csv"]
    queues += [f"Data/Plans/d67-etap{number}/queue.csv" for number in range(1, stage + 1)]
    regions = []
    for queue in queues:
        with (REPO / queue).open(encoding="utf-8-sig", newline="") as stream:
            regions.extend(row["tile"] for row in csv.DictReader(stream))
    assert len(regions) == len(set(regions)) == {1: 68, 2: 81}[stage]

    region_scenes = []
    for region in regions:
        name = "WorldC" if region == "bialystok-industrial-c" else f"World_{region}"
        region_scenes.extend(f"Assets/_Generated/World/{region}/{name}{suffix}.unity"
                             for suffix in ("", "_High", "_Tile", "_High_Tile"))
    assert len(set(region_scenes)) == {1: 272, 2: 324}[stage]
    scenes = pw._base_scenes() + region_scenes
    root.mkdir()
    log = root / "unity-build.log"
    log.write_text(f"[BUILD] Windows x64 → C:/player/Kamion.exe (development=False, worldHigh=True) "
                   f"scenes=[{', '.join(scenes)}]\n", encoding="utf-8")
    stage1_file = REPO / "Data/build_regions.d67-etap1.json"
    stage1_tokens = json.loads(stage1_file.read_text(encoding="utf-8-sig"))["regions"]
    meta = {"version": "0.1.0", "sha": SHA, "log": str(log), "worldHigh": True, "development": False,
            "regions": ",".join(stage1_tokens) if stage == 2 else "",
            "regionsFile": str(REPO / f"Data/build_regions.d67-etap{stage}.json")}
    build = make_build(root, build_json=meta)
    (build / "Kamion_Data/data.unity3d").write_text("\n".join(scenes), encoding="utf-8", newline="\n")
    source, inputs = assets
    snapshot = build / pw.postbuild.ODBL_ASSETS
    snapshot_assets = snapshot / "Assets"
    shutil.copytree(source, snapshot_assets, ignore=shutil.ignore_patterns("tile*.bytes*"))
    for region in regions:
        (snapshot_assets / NAV / f"{region}.bytes").write_bytes(inputs[MAP_PATH])
        (snapshot_assets / NAV / f"{region}_route.bytes").write_bytes(inputs[GRAPH_PATH])
    attr = snapshot_assets / pw.ABOUT_RESOURCES.relative_to(REPO / "game/Assets") / "About/attributions.txt"
    attr.parent.mkdir(parents=True)
    attr.write_text(f"== OpenStreetMap\n{pw.odbl.ATTRIBUTION}\n{pw.odbl.LICENSE_URL}\n{pw.ODBL_ZIP}\n"
                    f"\n== GUGiK\n{pw.odbl.BDOT_ATTRIBUTION}\n", encoding="utf-8")
    pb = pw.postbuild
    stamp = pb.content_sha256(pb.data_manifest(build))
    (snapshot / pb.ODBL_PLAYER_HASH).write_text(stamp, encoding="ascii")
    assert pb.main([str(build), "--git-sha", SHA, "--log", str(log)]) == 0
    identity = pb.read_build_id(build)
    meta.update({key: identity[key] for key in ("contentHash", "contentSha256", "contentFiles", "contentBytes")})
    meta["regionIds"] = pb.regions_from_log(log.read_text(encoding="utf-8"))
    assert set(meta["regionIds"]) == set(regions)
    (build / "build.json").write_text(json.dumps(meta), encoding="utf-8-sig")
    return build, regions


ODBL_REVIEW_FLAGS = ("mixedDataReviewed", "derivativeScopeReviewed", "freeUnrestrictedAccess", "audioReviewed")
ODBL_REVIEW_HASHES = ("contentSha256", "odblZipSha256", "audioBankSha256")


@pytest.fixture
def b533_release(tmp_path, assets):
    build, _ = _build12_fixture(tmp_path / "input", 1, assets)
    plan = pw.plan_package(build)
    archive, _ = pw.navigation_offer(plan)
    receipt = {
        "contentSha256": plan.recorded_id["contentSha256"],
        "odblZipSha256": hashlib.sha256(archive).hexdigest(),
        **dict.fromkeys(ODBL_REVIEW_FLAGS, True),
        "audioBankSha256": pw.audio_bank_sha256(),
    }
    return build, receipt


@pytest.mark.parametrize(("key", "first", "last"), [
    *((key, first, last) for key in ODBL_REVIEW_FLAGS
      for first, last in ((False, True), (True, False), (True, True))),
    *((key, "0" * 64, None) for key in ODBL_REVIEW_HASHES),
])
def test_b533_release_rejects_duplicate_review_keys(b533_release, tmp_path, capsys, key, first, last):
    build, receipt = b533_release
    review = tmp_path / "odbl-review.json"
    last = receipt[key] if last is None else last
    fields = json.dumps({**receipt, key: first})
    review.write_text(fields[:-1] + f", {json.dumps(key)}: {json.dumps(last)}}}",
                      encoding="utf-8-sig")
    code = pw.main([str(build), "--release", "--odbl-review", str(review), "--dry-run"])
    error = capsys.readouterr().err
    assert (code, review.name in error, f"duplicate key {key!r}" in error) == (3, True, True)


def test_b533_release_requires_explicit_audio_review(b533_release, tmp_path, capsys):
    """Audyt Astry pkt 3: bez jawnego pola przeglądu audio (domyślnie niezatwierdzone) --release = kod 3."""
    build, receipt = b533_release
    review = tmp_path / "odbl-review.json"
    legacy = {k: v for k, v in receipt.items() if k not in ("audioReviewed", "audioBankSha256")}
    review.write_text(json.dumps(legacy), encoding="utf-8-sig")
    code = pw.main([str(build), "--release", "--odbl-review", str(review), "--dry-run"])
    assert code == 3
    assert "audio bank" in capsys.readouterr().err


@pytest.mark.parametrize("key", [None, *ODBL_REVIEW_FLAGS, *ODBL_REVIEW_HASHES])
def test_b533_release_single_review_keys(b533_release, tmp_path, key):
    build, receipt = b533_release
    review = tmp_path / "odbl-review.json"
    if key is not None:
        receipt = {**receipt, key: False if key in ODBL_REVIEW_FLAGS else "0" * 64}
    review.write_text(json.dumps(receipt), encoding="utf-8-sig")
    assert pw.main([str(build), "--release", "--odbl-review", str(review), "--dry-run"]) == (0 if key is None else 3)


def test_b533_release_refusal_preserves_published_package(b533_release, tmp_path, capsys):
    build, receipt = b533_release
    review = tmp_path / "odbl-review.json"
    out = tmp_path / "dist"
    args = [str(build), "--out-dir", str(out), "--release", "--odbl-review", str(review)]
    review.write_text(json.dumps(receipt), encoding="utf-8")
    assert pw.main(args) == 0
    capsys.readouterr()
    before = {path.name: (path.read_bytes(), path.stat().st_mtime_ns) for path in out.iterdir()}
    name = pw.plan_package(build).name
    assert set(before) == {f"{name}.zip", f"{name}.zip.sha256", f"{name}.json"}
    key = "mixedDataReviewed"
    review.write_text(json.dumps({**receipt, key: False})[:-1] + f', "{key}": true}}', encoding="utf-8")
    code = pw.main(args)
    error = capsys.readouterr().err
    after = {path.name: (path.read_bytes(), path.stat().st_mtime_ns) for path in out.iterdir()}
    assert (code, review.name in error, f"duplicate key {key!r}" in error, after == before) == (3, True, True, True)


@pytest.mark.parametrize("failure", ["notices", "draft"])
def test_b400_publishes_complete_odbl_review_after_retry(tmp_path, assets, monkeypatch, capsys, failure):
    build, _ = _build12_fixture(tmp_path / "input", 1, assets)
    output = tmp_path / "out" / "review"
    script = REPO / "scripts" / "prepare-odbl-review.py"
    monkeypatch.setitem(sys.modules, "package-windows", pw)
    monkeypatch.setattr(sys, "argv", [str(script), str(build), str(output)])
    write_text = Path.write_text

    def fail_notices(*args, **kwargs):
        raise OSError("injected notices failure")

    def fail_draft(path, *args, **kwargs):
        if path.name == "odbl-review.draft.json":
            assert not output.exists()
            write_text(path, "partial draft", encoding="utf-8")
            raise OSError("injected draft failure")
        return write_text(path, *args, **kwargs)

    with monkeypatch.context() as fault:
        if failure == "notices":
            fault.setattr(pw, "extras", fail_notices)
        else:
            fault.setattr(Path, "write_text", fail_draft)
        with pytest.raises(SystemExit) as result:
            runpy.run_path(str(script), run_name="__main__")

    assert result.value.code == 2
    assert f"injected {failure} failure" in capsys.readouterr().err
    assert not output.exists()
    assert not list(output.parent.glob(".odbl-review-*"))

    runpy.run_path(str(script), run_name="__main__")
    assert {path.name for path in output.iterdir()} == {
        pw.ODBL_ZIP, "manifest.json", "zawartosc.txt", "THIRD_PARTY_NOTICES.txt", "odbl-review.draft.json",
    }
    assert not list(output.parent.glob(".odbl-review-*"))
    plan = pw.plan_package(build)
    archive, notices = pw.navigation_offer(plan)
    assert (output / pw.ODBL_ZIP).read_bytes() == archive
    assert (output / "THIRD_PARTY_NOTICES.txt").read_bytes() == pw.extras(plan, notices)["THIRD_PARTY_NOTICES.txt"]
    with zipfile.ZipFile(io.BytesIO(archive)) as offer:
        assert (output / "manifest.json").read_bytes() == offer.read("manifest.json")
        assert (output / "zawartosc.txt").read_text(encoding="utf-8").splitlines() == offer.namelist()

    draft = output / "odbl-review.draft.json"
    review = json.loads(draft.read_text(encoding="utf-8"))
    assert review == {
        "contentSha256": plan.recorded_id["contentSha256"],
        "odblZipSha256": hashlib.sha256(archive).hexdigest(),
        "mixedDataReviewed": False,
        "derivativeScopeReviewed": False,
        "freeUnrestrictedAccess": False,
        "audioReviewed": False,
        "audioBankSha256": pw.audio_bank_sha256(),
    }
    decision = tmp_path / "odbl-review.json"
    decision.write_text(json.dumps({key: True if value is False else value for key, value in review.items()}),
                        encoding="utf-8")
    release = [str(build), "--release", "--dry-run", "--odbl-review"]
    assert pw.main([*release, str(draft)]) == 3
    assert pw.main([*release, str(decision)]) == 0


def _unpack_build12(build, regions, out):
    assert pw.main([str(build), "--out-dir", str(out), "--dry-run"]) == 0
    assert not out.exists()
    assert pw.main([str(build), "--out-dir", str(out)]) == 0
    zip_path, = out.glob("*.zip")
    zip_sha = hashlib.sha256(zip_path.read_bytes()).hexdigest()
    assert zip_path.with_suffix(".zip.sha256").read_text(encoding="ascii") == f"{zip_sha}  {zip_path.name}\n"
    manifest = json.loads(zip_path.with_suffix(".json").read_text(encoding="utf-8"))
    assert manifest["zip"] == zip_path.name and manifest["zipSha256"] == zip_sha
    assert manifest["zipBytes"] == zip_path.stat().st_size
    with zipfile.ZipFile(zip_path) as package:
        assert package.testzip() is None
        package.extractall(out / "unpacked")

    unpacked = out / "unpacked" / zip_path.stem
    identity = json.loads((unpacked / "build-id.json").read_text(encoding="utf-8"))
    assert identity == pw.postbuild.read_build_id(build)
    meta = json.loads((build / "build.json").read_text(encoding="utf-8-sig"))
    assert meta["sha"] == manifest["sha"] == identity["gitSha"]
    assert meta["contentHash"] == manifest["contentHash"] == identity["contentHash"]
    assert zip_path.stem == f"kamion-{meta['version']}-{meta['sha']}-regions-{meta['contentHash']}-win64"
    data_manifest = (build / "Kamion_Data.sha256").read_bytes()
    assert hashlib.sha256(data_manifest).hexdigest() == meta["contentSha256"] == identity["contentSha256"]
    assert pw.postbuild.main([str(unpacked), "--check"]) == 0
    assert not (unpacked / "odbl-assets").exists()
    assert not (unpacked / "build.json").exists()

    payload = {path.relative_to(unpacked).as_posix(): path.read_bytes()
               for path in unpacked.rglob("*") if path.is_file() and path.name != "SHA256SUMS.txt"}
    hashes = {name: hashlib.sha256(data).hexdigest() for name, data in payload.items()}
    sums = (unpacked / "SHA256SUMS.txt").read_text(encoding="ascii").splitlines()
    assert sorted(sums) == sorted(f"{digest}  {name}" for name, digest in hashes.items())
    assert manifest["files"] == len(payload)
    assert sorted((row["path"], row["bytes"], row["sha256"]) for row in manifest["entries"]) == sorted(
        (name, len(data), hashes[name]) for name, data in payload.items())
    assert manifest["payloadBytes"] == sum(map(len, payload.values()))
    assert {name for name in payload if name.startswith("Kamion-") and name.endswith(".cmd")} == {
        "Kamion-okno.cmd", "Kamion-d3d12.cmd", "Kamion-korytarz.cmd", "Kamion-korytarz-d3d12.cmd",
        "Kamion-petla.cmd", *(f"Kamion-{region}.cmd" for region in regions),
    }
    assert payload["Kamion-petla.cmd"] == LOOP_CMD
    for region in regions:
        assert f'Kamion.exe" -scene {region} %*' in payload[f"Kamion-{region}.cmd"].decode("ascii")
    assert pw.ODBL_ZIP in payload["THIRD_PARTY_NOTICES.txt"].decode("utf-8-sig")
    with zipfile.ZipFile(unpacked / pw.ODBL_ZIP) as offer:
        assert offer.testzip() is None
        export = json.loads(offer.read("manifest.json"))
        for kind, suffix in (("KNAV", ""), ("KRTG", "_route")):
            assert {row["path"] for row in export["files"] if row["format"] == kind} == {
                f"Assets/{NAV.as_posix()}/{region}{suffix}.bytes" for region in regions
            }
        snapshot_assets = build / pw.postbuild.ODBL_ASSETS
        for row in export["files"]:
            data = offer.read(row["path"])
            assert len(data) == row["size"]
            assert hashlib.sha256(data).hexdigest() == row["sha256"]
            source = (snapshot_assets / row["path"]).read_bytes()
            if row["format"] == "KNAV":
                assert hashlib.sha256(source).hexdigest() == row["input_sha256"]
            else:
                assert data == source
    return identity["contentSha256"], hashes[pw.ODBL_ZIP], zip_sha


def test_build12_packages_and_cross_rejects_odbl(tmp_path, assets, capsys, record_property):
    builds = {}
    hashes = {}
    for stage, foreign in ((1, "dw678-01"), (2, "outside-build12")):
        build, regions = _build12_fixture(tmp_path / f"etap{stage}", stage, assets)
        builds[stage] = build
        (build / f"Kamion-{foreign}.cmd").write_bytes(_launcher(foreign))
        hashes[stage] = _unpack_build12(build, regions, tmp_path / f"dist{stage}")
        for key, value in zip(("contentSha256", "odblZipSha256", "zipSha256"), hashes[stage]):
            record_property(f"etap{stage}.{key}", value)

    assert (builds[1] / "Kamion.exe").read_bytes() == (builds[2] / "Kamion.exe").read_bytes()
    assert all(first != second for first, second in zip(hashes[1], hashes[2]))
    review_path = tmp_path / "synthetic-review.json"
    for stage, other in ((1, 2), (2, 1)):
        build = builds[stage]
        content_sha, offer_sha, _ = hashes[stage]
        foreign_content, foreign_offer, _ = hashes[other]
        review = {"contentSha256": content_sha, "odblZipSha256": offer_sha, "mixedDataReviewed": True,
                  "derivativeScopeReviewed": True, "freeUnrestrictedAccess": True, "audioReviewed": True,
                  "audioBankSha256": pw.audio_bank_sha256()}
        args = [str(build), "--release", "--odbl-review", str(review_path), "--dry-run"]
        review_path.write_text(json.dumps(review), encoding="utf-8")
        assert pw.main(args) == 0
        for patch in ({"contentSha256": foreign_content}, {"odblZipSha256": foreign_offer},
                      {"contentSha256": foreign_content, "odblZipSha256": foreign_offer}):
            review_path.write_text(json.dumps({**review, **patch}), encoding="utf-8")
            capsys.readouterr()
            assert pw.main(args) == 3
            assert "release review does not confirm all conditions for this build, ZIP and audio bank" in capsys.readouterr().err

    snapshot_name = pw.postbuild.ODBL_ASSETS
    first, second = (builds[stage] / snapshot_name for stage in (1, 2))
    parked = tmp_path / "parked-snapshot"
    first.rename(parked)
    second.rename(first)
    parked.rename(second)
    for build in builds.values():
        capsys.readouterr()
        assert pw.main([str(build), "--dry-run"]) == 2
        assert "no ODbL Assets snapshot bound" in capsys.readouterr().err


@pytest.mark.parametrize("stage", [1, 2])
@pytest.mark.parametrize("change", ["missing", "extra", "swapped"])
def test_b322_rejects_offer_outside_built_region_roster(tmp_path, assets, capsys, stage, change):
    build, regions = _build12_fixture(tmp_path / "build12", stage, assets)
    missing = regions[-1]
    extra = "outside-build12"
    snapshot_nav = build / pw.postbuild.ODBL_ASSETS / "Assets" / NAV
    for suffix in (".bytes", "_route.bytes"):
        source = snapshot_nav / (missing + suffix)
        if change in ("extra", "swapped"):
            shutil.copyfile(source, snapshot_nav / (extra + suffix))
        if change in ("missing", "swapped"):
            source.unlink()
    entries = pw.postbuild.data_manifest(build)
    pw.postbuild.write_build_id(build, entries, SHA)
    expected_missing = [] if change == "extra" else [missing]
    expected_extra = [] if change == "missing" else [extra]
    out = tmp_path / "dist"
    for flags, exit_code in (([], 2), (["--release"], 3)):
        assert pw.main([str(build), "--out-dir", str(out), "--dry-run", *flags]) == exit_code
        err = capsys.readouterr().err
        assert f"missing region IDs: {expected_missing}" in err
        assert f"extra region IDs: {expected_extra}" in err
    assert not out.exists()


@pytest.mark.parametrize(("section", "bad_names"), [
    ("road", {"mixed_road_name": 1}),
    ("start route point", {"route_names": (0, 1)}),
])
def test_b531_packager_rejects_snapshot_with_invalid_name_index(tmp_path, assets, capsys, section, bad_names):
    build, regions = _build12_fixture(tmp_path / "build12", 1, assets)
    out = tmp_path / "dist"
    args = [str(build), "--out-dir", str(out)]
    assert pw.main(args) == 0
    capsys.readouterr()
    published = {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in out.iterdir()}

    region = regions[-1]
    map_path = build / pw.postbuild.ODBL_ASSETS / "Assets" / NAV / f"{region}.bytes"
    map_path.write_bytes(knav(2, 1, 3, 2, **bad_names))
    pw.postbuild.write_build_id(build, pw.postbuild.data_manifest(build), SHA)
    for flags, exit_code in (([], 2), (["--release"], 3)):
        assert pw.main([*args, *flags]) == exit_code
        assert (f"{region}.bytes: KNAV {section} #2 name index 1 out of range (name count: 1)"
                in capsys.readouterr().err)
        assert {p.name: hashlib.sha256(p.read_bytes()).hexdigest() for p in out.iterdir()} == published


@pytest.mark.parametrize("problem", ["no-log", "no-scene-list", "no-region-scenes", "wrong-worldc-path"])
def test_b322_rejects_bound_snapshot_without_reliable_scene_roster(tmp_path, assets, capsys, problem):
    build, _ = _build12_fixture(tmp_path / "build12", 1, assets)
    info = json.loads((build / "build.json").read_text(encoding="utf-8-sig"))
    log = Path(info["log"])
    scenes = pw._base_scenes()
    screen_only = [scene for scene in scenes if not scene.startswith(pw.WORLD_ROOT)]
    if problem == "no-log":
        log.unlink()
    elif problem == "no-scene-list":
        log.write_text("BUILD_RESULT: Succeeded\n", encoding="utf-8")
    else:
        if problem == "wrong-worldc-path":
            screen_only.append(f"{pw.WORLD_ROOT}knyszyn/WorldC_Tile.unity")
        log.write_text(f"[BUILD] Windows x64 → C:/player/Kamion.exe (development=False, worldHigh=True) "
                       f"scenes=[{', '.join(screen_only)}]\n", encoding="utf-8")
    assert pw.main([str(build), "--dry-run"]) == 2
    err = capsys.readouterr().err
    assert "cannot verify ODbL region roster" in err
    assert "build.json" in err


@pytest.mark.parametrize(("filename", "key", "value"), [
    ("build.json", "contentSha256", "0" * 64),
    ("build.json", "contentHash", "0" * 12),
    ("build-id.json", "contentHash", "0" * 12),
    ("build-id.json", "gitSha", "0" * 10),
])
def test_package_rejects_conflicting_build_metadata(tmp_path, capsys, filename, key, value):
    build = make_build(tmp_path)
    identity = pw.postbuild.write_build_id(build, pw.postbuild.data_manifest(build), SHA)
    meta = {"version": "0.1.0", "sha": SHA, "contentSha256": identity["contentSha256"],
            "contentHash": identity["contentHash"]}
    (build / "build.json").write_text(json.dumps(meta), encoding="utf-8")
    path = build / filename
    doc = json.loads(path.read_text(encoding="utf-8"))
    path.write_text(json.dumps({**doc, key: value}), encoding="utf-8")
    out = tmp_path / "dist"
    assert pw.main([str(build), "--out-dir", str(out)]) == 2
    assert f"{filename}: {key}" in capsys.readouterr().err
    assert not out.exists()
