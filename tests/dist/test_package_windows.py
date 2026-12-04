"""scripts/package-windows.py (ADR 0271) on a synthetic Windows player folder. No Unity, no real build.

    uv run --no-project --with pytest pytest tests/dist -q
"""
from __future__ import annotations

import csv
import hashlib
import importlib.util
import io
import json
import re
import shutil
import sys
import zipfile
from datetime import date
from pathlib import Path

import pytest
from test_export_odbl_derivative import GRAPH_PATH, MAP_PATH, NAV, assets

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
        "Kamion.exe.sha256": b"abc  Kamion.exe\n",
        "Kamion.content.json": b"{}",
        "Kamion.top.txt": b"top",
        "Kamion.variants.txt": b"v",
        # region launchers (build-windows.ps1); the default build.json has no regions -> both stay out (int-h3-s23 rule)
        "Kamion-knyszyn.cmd": b'@echo off\r\nstart "" "%~dp0Kamion.exe" -screen-fullscreen 0 -scene knyszyn %*\r\n',
        "Kamion-knyszyn-w.cmd": b'@echo off\r\nstart "" "%~dp0Kamion.exe" -screen-fullscreen 0 -scene knyszyn-w %*\r\n',
        "Kamion_Data.sha256": b"manifest\n",
    }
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
        sums = z.read(root + "SHA256SUMS.txt").decode("utf-8")
        lines = dict(reversed(l.split("  ", 1)) for l in sums.splitlines())
        assert hashlib.sha256(z.read(root + "Kamion.exe")).hexdigest() == lines["Kamion.exe"]
        assert z.testzip() is None
    manifest = json.loads((out / f"{zname(b)}.json").read_text(encoding="utf-8"))
    assert manifest["contentHash"] == content(b) and manifest["regions"] is True
    assert manifest["zipSha256"] in side
    assert "Kamion_BurstDebugInformation_DoNotShip/" in manifest["excluded"]
    assert "Kamion_BackUpThisFolder_ButDontShipItWithYourGame/" in manifest["excluded"]
    assert "UnityPlayer.pdb" in manifest["excluded"]


@pytest.mark.parametrize("existing", [False, True], ids=["fresh", "replace"])
@pytest.mark.parametrize("failure", ["zip-write", "sum-write", "manifest-write",
                                    "zip-publish", "sum-publish", "manifest-publish"])
def test_package_write_failure_and_retry(tmp_path, monkeypatch, existing, failure):
    build = make_build(tmp_path)
    plan = pw.plan_package(build)
    out = tmp_path / "dist"
    out.mkdir()
    extra = pw.extras(plan)
    payload = "README.txt"
    if existing:
        pw.write_package(plan, out, {**extra, payload: b"old payload"})
    before = {path.name: path.read_bytes() for path in out.iterdir()}
    extra[payload] = b"new payload"

    zip_name = f"{plan.name}.zip"
    target_names = {"zip": zip_name, "sum": f"{zip_name}.sha256", "manifest": f"{plan.name}.json"}
    kind, phase = failure.split("-")
    target = target_names[kind]
    original_writestr = zipfile.ZipFile.writestr
    original_write_text = Path.write_text
    original_replace = Path.replace
    publish_failed = False

    def fail_zip(self, entry, data, *args, **kwargs):
        original_writestr(self, entry, data, *args, **kwargs)
        if entry.filename == f"{plan.name}/{payload}":
            raise OSError("injected ZIP write failure")

    def fail_metadata(self, data, *args, **kwargs):
        if self.name == target:
            original_write_text(self, data[:7], *args, **kwargs)
            raise OSError("injected metadata write failure")
        return original_write_text(self, data, *args, **kwargs)

    def fail_publish(self, destination):
        nonlocal publish_failed
        if destination == out / target and not publish_failed:
            publish_failed = True
            raise OSError("injected publish failure")
        return original_replace(self, destination)

    with monkeypatch.context() as patch:
        if phase == "publish":
            patch.setattr(Path, "replace", fail_publish)
        elif kind == "zip":
            patch.setattr(zipfile.ZipFile, "writestr", fail_zip)
        else:
            patch.setattr(Path, "write_text", fail_metadata)
        with pytest.raises(OSError, match="injected"):
            pw.write_package(plan, out, extra)

    assert sorted(path.name for path in out.iterdir()) == sorted(before)
    assert {path.name: path.read_bytes() for path in out.iterdir()} == before

    manifest = pw.write_package(plan, out, extra)
    assert sorted(path.name for path in out.iterdir()) == sorted(target_names.values())
    zip_path = out / zip_name
    digest = hashlib.sha256(zip_path.read_bytes()).hexdigest()
    assert (out / target_names["sum"]).read_text(encoding="ascii") == f"{digest}  {zip_name}\n"
    assert json.loads((out / target_names["manifest"]).read_text(encoding="utf-8")) == manifest
    assert (manifest["zipSha256"], manifest["zipBytes"]) == (digest, zip_path.stat().st_size)
    with zipfile.ZipFile(zip_path) as archive:
        assert archive.testzip() is None
        assert archive.read(f"{plan.name}/{payload}") == extra[payload]
        listing = archive.read(f"{plan.name}/SHA256SUMS.txt").decode("ascii")
        assert f"{hashlib.sha256(extra[payload]).hexdigest()}  {payload}\n" in listing


def test_same_package_publishers_use_separate_staging(tmp_path, monkeypatch):
    plan = pw.plan_package(make_build(tmp_path))
    out = tmp_path / "dist"
    extra = pw.extras(plan)
    original_replace = Path.replace
    zip_name = f"{plan.name}.zip"
    lock = out / f".{plan.name}.publish-lock"

    def interleave(self, destination):
        if destination == out / zip_name:
            assert lock.is_dir()
            with pytest.raises(pw.PackageError, match="publication locked"):
                pw.write_package(plan, out, {**extra, "README.txt": b"second publisher"})
            assert set(out.iterdir()) == {lock, self.parent}
            with zipfile.ZipFile(self) as archive:
                assert archive.read(f"{plan.name}/README.txt") == extra["README.txt"]
        return original_replace(self, destination)

    with monkeypatch.context() as patch:
        patch.setattr(Path, "replace", interleave)
        first = pw.write_package(plan, out, extra)

    second = pw.write_package(plan, out, {**extra, "README.txt": b"second publisher"})
    assert first["zipSha256"] != second["zipSha256"]
    assert hashlib.sha256((out / zip_name).read_bytes()).hexdigest() == second["zipSha256"]
    assert len(list(out.iterdir())) == 3


def test_failed_rollback_retains_backup(tmp_path, monkeypatch):
    plan = pw.plan_package(make_build(tmp_path))
    out = tmp_path / "dist"
    extra = pw.extras(plan)
    pw.write_package(plan, out, extra)
    zip_path = out / f"{plan.name}.zip"
    old_zip = zip_path.read_bytes()
    lock = out / f".{plan.name}.publish-lock"
    original_replace = Path.replace

    def blocked_zip(self, destination):
        if destination == zip_path:
            raise PermissionError("injected ZIP replacement and restore failure")
        return original_replace(self, destination)

    with monkeypatch.context() as patch:
        patch.setattr(Path, "replace", blocked_zip)
        with pytest.raises(pw.PackageError, match="rollback incomplete") as error:
            pw.write_package(plan, out, extra)
    stage, = out.glob(".pack-*")
    backups = stage / "previous"
    assert str(backups) in str(error.value)
    assert str(lock) in str(error.value)
    assert (backups / zip_path.name).read_bytes() == old_zip
    with pytest.raises(pw.PackageError, match="publication locked"):
        pw.write_package(plan, out, extra)
    assert list(out.glob(".pack-*")) == [stage]


def test_cli_reports_publication_io_error(tmp_path, capsys):
    build = make_build(tmp_path)
    out = tmp_path / "dist"
    out.mkdir()
    collision = out / f"{zname(build)}.json"
    collision.mkdir()
    assert pw.main([str(build), "--out-dir", str(out)]) == 2
    assert "cannot publish package" in capsys.readouterr().err
    assert list(out.iterdir()) == [collision]


@pytest.mark.parametrize("rollback", [False, True], ids=["published", "rolled-back"])
def test_cleanup_failure_preserves_result_and_allows_retry(tmp_path, monkeypatch, capsys, rollback):
    build = make_build(tmp_path)
    out = tmp_path / "dist"
    args = [str(build), "--out-dir", str(out)]
    assert pw.main(args) == 0
    before = {path.name: path.read_bytes() for path in out.iterdir()}
    capsys.readouterr()

    original_extras = pw.extras
    original_replace = Path.replace
    original_rmtree = shutil.rmtree
    manifest_path = out / f"{zname(build)}.json"
    lock = out / f".{zname(build)}.publish-lock"
    fail_promotion = rollback
    blocked_cleanup = []

    def replace(self, destination):
        nonlocal fail_promotion
        if destination == manifest_path and fail_promotion:
            fail_promotion = False
            raise OSError("injected manifest promotion failure")
        return original_replace(self, destination)

    def rmtree(path, *args, **kwargs):
        path = Path(path)
        if path.parent == out and (path == lock or path.name.startswith(".pack-")) and not blocked_cleanup:
            blocked_cleanup.append(path)
            raise PermissionError("injected cleanup failure")
        return original_rmtree(path, *args, **kwargs)

    with monkeypatch.context() as patch:
        patch.setattr(pw, "extras", lambda *args, **kwargs: {**original_extras(*args, **kwargs), "README.txt": b"new payload"})
        patch.setattr(Path, "replace", replace)
        patch.setattr(shutil, "rmtree", rmtree)
        result = pw.main(args)
        messages = capsys.readouterr()
        after = {name: (out / name).read_bytes() for name in before}
        assert result == (2 if rollback else 0)
        assert sum(after[name] != before[name] for name in before) == (0 if rollback else 3)
        assert "WARNING" in messages.err and "injected cleanup failure" in messages.err
        if rollback:
            assert "ERROR:" in messages.err and "injected manifest promotion failure" in messages.err
        else:
            assert "ERROR:" not in messages.err
        assert len(blocked_cleanup) == 1 and blocked_cleanup[0].is_dir()
        assert not lock.exists()
        assert pw.main(args) == 0

    assert not lock.exists()
    assert set(out.iterdir()) == {blocked_cleanup[0], *(out / name for name in before)}
    zip_path = manifest_path.with_suffix(".zip")
    digest = hashlib.sha256(zip_path.read_bytes()).hexdigest()
    assert zip_path.with_suffix(".zip.sha256").read_text(encoding="ascii") == f"{digest}  {zip_path.name}\n"
    assert json.loads(manifest_path.read_text(encoding="utf-8"))["zipSha256"] == digest
    with zipfile.ZipFile(zip_path) as archive:
        assert archive.testzip() is None
        assert archive.read(f"{zname(build)}/README.txt") == b"new payload"


def test_unicode_sums_verify_literal_extracted_path(tmp_path):
    build = make_build(tmp_path)
    relative = "Kamion_Data/Zażółć gęślą/Łódź  [1].txt"
    source = build / relative
    source.parent.mkdir()
    payload = b"original file"
    source.write_bytes(payload)
    out = tmp_path / "dist"
    assert pw.main([str(build), "--out-dir", str(out)]) == 0
    zip_path, = out.glob("*.zip")
    with zipfile.ZipFile(zip_path) as package:
        package.extractall(tmp_path / "extracted")
    extracted = tmp_path / "extracted" / zip_path.stem
    assert (extracted / relative).read_bytes() == payload

    listing = (extracted / "SHA256SUMS.txt").read_bytes()
    assert not listing.startswith(b"\xef\xbb\xbf")
    assert b"\r" not in listing and listing.endswith(b"\n")
    entries = dict(reversed(line.split("  ", 1))
                   for line in listing.decode("utf-8").removesuffix("\n").split("\n"))
    assert relative in entries
    digest = entries[relative]
    manifest = json.loads(zip_path.with_suffix(".json").read_text(encoding="utf-8"))
    assert {"path": relative, "bytes": len(payload), "sha256": digest} in manifest["entries"]

    def mismatches():
        return {name for name, expected in entries.items()
                if hashlib.sha256((extracted / name).read_bytes()).hexdigest() != expected}

    assert mismatches() == set()
    (extracted / relative).write_bytes(b"replaced file")
    assert mismatches() == {relative}


@pytest.mark.parametrize("collision", [
    "README.txt", "readme.TXT", "SHA256SUMS.txt", "sha256sums.TXT",
    "Zbierz-logi.cmd", "COLLECT-LOGS.PS1", "README.txt/template",
])
@pytest.mark.parametrize("dry_run", [False, True])
def test_b173_rejects_colliding_output_paths(tmp_path, capsys, collision, dry_run):
    build = make_build(tmp_path)
    source = build / collision
    source.parent.mkdir(parents=True, exist_ok=True)
    source.write_bytes(b"old build file")
    out = tmp_path / "dist"
    args = [str(build), "--out-dir", str(out)]
    if dry_run:
        args.append("--dry-run")

    assert pw.main(args) == 2
    error = capsys.readouterr().err
    assert "conflicting ZIP paths" in error
    assert collision in error
    assert not out.exists()
    assert source.read_bytes() == b"old build file"


def test_b173_payload_paths_match_across_outputs(tmp_path):
    build = make_build(tmp_path)
    (build / "Kamion_Data/README.txt").write_bytes(b"build notes")
    out = tmp_path / "dist"
    assert pw.main([str(build), "--out-dir", str(out)]) == 0
    archive = zname(build)
    manifest = json.loads((out / f"{archive}.json").read_text(encoding="utf-8"))
    with zipfile.ZipFile(out / f"{archive}.zip") as z:
        sums_name = f"{archive}/SHA256SUMS.txt"
        names = z.namelist()
        assert names.count(sums_name) == 1
        assert len(names) == len({name.casefold() for name in names})
        payload = {name.removeprefix(f"{archive}/"): hashlib.sha256(z.read(name)).hexdigest()
                   for name in names if name != sums_name}
        sums = z.read(sums_name).decode("ascii").splitlines()
    assert "README.txt" in payload and "Kamion_Data/README.txt" in payload
    assert manifest["files"] == len(manifest["entries"]) == len(payload)
    assert {row["path"]: row["sha256"] for row in manifest["entries"]} == payload
    assert sorted(sums) == sorted(f"{digest}  {name}" for name, digest in payload.items())


@pytest.mark.parametrize("name", ["README.txt.", "README.txt "])
def test_b173_writer_rejects_windows_alias_before_opening_zip(tmp_path, name):
    plan = pw.plan_package(make_build(tmp_path))
    plan.files.append(Path(name))
    out = tmp_path / "dist"
    with pytest.raises(pw.PackageError, match="conflicting ZIP paths"):
        pw.write_package(plan, out, pw.extras(plan))
    assert not out.exists()


@pytest.mark.parametrize("pinned", [False, True], ids=["default", "pinned"])
def test_reproducible(tmp_path, monkeypatch, record_property, pinned):
    b = make_build(tmp_path)
    package_name = zname(b)
    pinned_date = "2026-11-30"
    args = ["--package-date", pinned_date] if pinned else []
    archives = []
    headers = []

    class SimulatedDate(date):
        @classmethod
        def today(cls):
            return simulated_day

    monkeypatch.setattr(pw, "date", SimulatedDate)
    for simulated_day in (date(2026, 12, 3), date(2026, 12, 4)):
        out = tmp_path / simulated_day.isoformat()
        assert pw.main([str(b), "--out-dir", str(out), *args]) == 0
        data = (out / f"{package_name}.zip").read_bytes()
        archives.append(data)
        with zipfile.ZipFile(io.BytesIO(data)) as archive:
            readme = archive.read(f"{package_name}/README.txt").decode("utf-8-sig")
            headers.append(readme.splitlines()[1])
            assert {entry.date_time for entry in archive.infolist()} == {pw.ZIP_DATE}
        record_property(f"{simulated_day}.sha256", hashlib.sha256(data).hexdigest())
        record_property(f"{simulated_day}.bytes", len(data))
        record_property(f"{simulated_day}.readme", headers[-1])

    assert archives[0] == archives[1]
    if pinned:
        assert all(f"data paczki {pinned_date}" in header for header in headers)
    else:
        assert all("data paczki" not in header and "spakowano" not in header for header in headers)


@pytest.mark.parametrize("value", ["2026-02-29", "20261203", "2026-12-03T00:00:00"])
def test_package_date_rejects_invalid_input(tmp_path, capsys, value):
    with pytest.raises(SystemExit) as error:
        pw.main([str(tmp_path / "missing-build"), "--package-date", value])
    assert error.value.code == 2
    assert "expected a valid date in YYYY-MM-DD format" in capsys.readouterr().err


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
    b = make_build(tmp_path)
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
        assert receipt["odblZipSha256"] in player.read(root + "SHA256SUMS.txt").decode("utf-8")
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
    assert not re.search(r"\{[a-z]+\}", text)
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


def test_legacy_region_request_is_not_proof_of_shipping(tmp_path):
    # d67 requests knyszyn, but old build metadata without a log cannot confirm it.
    b = _with_launchers(make_build(tmp_path, build_json={"version": "0.1.0", "sha": SHA, "regions": "d67", "regionsFile": ""}))
    shipped, excluded = _plan_names(b)
    assert {"Kamion-knyszyn.cmd", "Kamion-knyszyn-w.cmd"} <= set(excluded)
    assert "Kamion-okno.cmd" in shipped


def _record_scenes(build: Path, *scenes: str) -> None:
    pb = pw.postbuild
    pb.write_build_id(build, pb.data_manifest(build), SHA, list(scenes))


def test_region_launcher_ships_when_region_in_build(tmp_path):
    # int-h3-s23 (leader): no developer-only exception any more - Kamion-knyszyn.cmd ships when knyszyn is in the build.
    b = _with_launchers(make_build(tmp_path, build_json={"version": "0.1.0", "sha": SHA, "regions": "d67,knyszyn-w"}))
    _record_scenes(b, pw.WORLD_ROOT + "knyszyn/World_knyszyn.unity", pw.WORLD_ROOT + "knyszyn-w/World_knyszyn-w.unity")
    shipped, excluded = _plan_names(b)
    assert "Kamion-knyszyn-w.cmd" in shipped and "Kamion-okno.cmd" in shipped
    assert "Kamion-knyszyn.cmd" in shipped


def test_other_scene_launcher_ships_only_when_region_in_build(tmp_path):
    # ADR 0271 s23 rule still guards any other root *.cmd with -scene <x>.
    b = make_build(tmp_path / "in", build_json={"version": "0.1.0", "sha": SHA, "regions": "d67,knyszyn-w"})
    _record_scenes(b, pw.WORLD_ROOT + "knyszyn-w/World_knyszyn-w.unity")
    (b / "Start-knyszyn-w.cmd").write_bytes(_launcher("knyszyn-w"))
    shipped, _ = _plan_names(b)
    assert "Start-knyszyn-w.cmd" in shipped
    c = make_build(tmp_path / "out", build_json={"version": "0.1.0", "sha": SHA, "regions": "d67"})
    _record_scenes(c, pw.WORLD_ROOT + "knyszyn-w/World_knyszyn-w_Tile.unity")
    (c / "Start-knyszyn-w.cmd").write_bytes(_launcher("knyszyn-w"))
    shipped, excluded = _plan_names(c)
    assert "Start-knyszyn-w.cmd" in excluded and "Start-knyszyn-w.cmd" not in shipped


def _write_windows_build_log(log: Path, build: Path, scenes: list[str]) -> None:
    exe = build / "Kamion.exe"
    log.write_text(f"[BUILD] Windows x64 → {exe.as_posix()} (development=False, worldHigh=True) "
                   f"scenes=[{', '.join(scenes)}]\n"
                   f"BUILD_RESULT: Succeeded errors=0 warnings=0 size=42 time=1s output={exe}\n",
                   encoding="utf-8")


def test_region_launcher_build_log_wins(tmp_path):
    # -RegionsAllowMissing: knyszyn-w asked for but not imported -> the build log's scene list is the truth
    log = tmp_path / "build-win.log"
    b = _with_launchers(make_build(tmp_path, build_json={"version": "0.1.0", "sha": SHA, "regions": "knyszyn,knyszyn-w",
                                                         "log": str(log)}))
    _write_windows_build_log(log, b, ["Assets/_Project/Core/Scenes/Boot.unity", pw.WORLD_ROOT + "knyszyn/World_knyszyn.unity"])
    shipped, excluded = _plan_names(b)
    assert "Kamion-knyszyn.cmd" in shipped
    assert "Kamion-knyszyn-w.cmd" in excluded


@pytest.mark.parametrize("retry", [False, True])
def test_package_regions_allow_missing_without_build_log(tmp_path, retry):
    log = tmp_path / "build-win.log"
    scenes = ["Assets/_Project/Core/Scenes/Boot.unity", pw.WORLD_ROOT + "knyszyn/World_knyszyn.unity"]
    meta = {"version": "0.1.0", "sha": SHA, "regions": "knyszyn,knyszyn-w", "log": str(log)}
    b = _with_launchers(make_build(tmp_path, build_json=meta))
    _write_windows_build_log(log, b, scenes)
    pb = pw.postbuild
    assert pb.main([str(b), "--log", str(log), "--git-sha", SHA]) == 0
    assert pb.read_build_id(b)["scenePaths"] == scenes
    log.unlink()
    if retry:
        identity = pb.read_build_id(b)
        assert pb.main([str(b)]) == 0
        assert pb.read_build_id(b) == identity

    out = tmp_path / "zip"
    assert pw.main([str(b), "--out", str(out)]) == 0
    with zipfile.ZipFile(next(out.glob("*.zip"))) as archive:
        commands = {Path(p).name: archive.read(p) for p in archive.namelist()
                    if Path(p).name.startswith("Kamion-") and p.endswith(".cmd")}
        assert set(commands) == {"Kamion-okno.cmd", "Kamion-d3d12.cmd", "Kamion-knyszyn.cmd"}
        assert commands["Kamion-okno.cmd"] == (
            b'@echo off\r\nstart "" "%~dp0Kamion.exe" -screen-fullscreen 0 -screen-width 1600 -screen-height 900 %*\r\n'
        )


def test_foreign_successful_log_cannot_supply_scene_launchers(tmp_path):
    log = tmp_path / "build-win.log"
    a = make_build(tmp_path / "build-a")
    b = _with_launchers(make_build(tmp_path / "build-b", build_json={"version": "0.1.0", "sha": SHA, "log": str(log)}))
    (a / "Kamion_Data/data.unity3d").write_bytes(b"other player")
    _write_windows_build_log(log, a, [pw.WORLD_ROOT + "knyszyn-w/World_knyszyn-w.unity"])

    shipped, excluded = _plan_names(b)  # legacy fallback must reject the same foreign log
    assert "Kamion-knyszyn-w.cmd" not in shipped and "Kamion-knyszyn-w.cmd" in excluded
    pb = pw.postbuild
    assert pb.main([str(b), "--log", str(log)]) == 2
    assert not (b / pb.BUILD_ID).exists()
    log.unlink()
    assert "Kamion-knyszyn-w.cmd" not in _plan_names(b)[0]


@pytest.mark.parametrize("match_short_hash", [False, True])
def test_postbuild_without_log_discards_scenes_after_data_changes(tmp_path, match_short_hash):
    b = _with_launchers(make_build(tmp_path))
    _record_scenes(b, pw.WORLD_ROOT + "knyszyn/World_knyszyn.unity")
    pb = pw.postbuild
    old = pb.read_build_id(b)
    (b / "Kamion_Data/data.unity3d").write_bytes(b"changed player")
    if match_short_hash:
        old["contentHash"] = content(b)
        (b / pb.BUILD_ID).write_text(json.dumps(old), encoding="utf-8")
    assert pb.main([str(b), "--git-sha", SHA]) == 0
    new = pb.read_build_id(b)
    assert new["contentSha256"] != old["contentSha256"]
    assert "scenePaths" not in new
    assert "Kamion-knyszyn.cmd" not in _plan_names(b)[0]


def test_malformed_recorded_scenes_omit_scene_launchers(tmp_path):
    b = _with_launchers(make_build(tmp_path))
    _record_scenes(b, pw.WORLD_ROOT + "knyszyn/World_knyszyn.unity")
    pb = pw.postbuild
    identity = pb.read_build_id(b)
    identity["scenePaths"].append(None)
    (b / pb.BUILD_ID).write_text(json.dumps(identity), encoding="utf-8")
    plan = pw.plan_package(b)
    assert "Kamion-knyszyn.cmd" in plan.excluded
    assert Path("Kamion-okno.cmd") in plan.files
    assert any("invalid build-id.json scenePaths" in w for w in plan.warnings)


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
    assert "tekstowe raporty awarii bez zrzutow: Zbierz-logi.cmd -NoCrashes" in cmd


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
    stage1_file = REPO / "Data/build_regions.d67-etap1.json"
    stage1_tokens = json.loads(stage1_file.read_text(encoding="utf-8-sig"))["regions"]
    meta = {"version": "0.1.0", "sha": SHA, "log": str(log), "worldHigh": True, "development": False,
            "regions": ",".join(stage1_tokens) if stage == 2 else "",
            "regionsFile": str(REPO / f"Data/build_regions.d67-etap{stage}.json")}
    build = make_build(root, build_json=meta)
    _write_windows_build_log(log, build, scenes)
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
    sums = (unpacked / "SHA256SUMS.txt").read_text(encoding="utf-8").splitlines()
    assert sorted(sums) == sorted(f"{digest}  {name}" for name, digest in hashes.items())
    assert manifest["files"] == len(payload)
    assert sorted((row["path"], row["bytes"], row["sha256"]) for row in manifest["entries"]) == sorted(
        (name, len(data), hashes[name]) for name, data in payload.items())
    assert manifest["payloadBytes"] == sum(map(len, payload.values()))
    assert {name for name in payload if name.startswith("Kamion-") and name.endswith(".cmd")} == {
        "Kamion-okno.cmd", "Kamion-d3d12.cmd", "Kamion-korytarz.cmd", "Kamion-korytarz-d3d12.cmd",
        *(f"Kamion-{region}.cmd" for region in regions),
    }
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
                  "derivativeScopeReviewed": True, "freeUnrestrictedAccess": True}
        args = [str(build), "--release", "--odbl-review", str(review_path), "--dry-run"]
        review_path.write_text(json.dumps(review), encoding="utf-8")
        assert pw.main(args) == 0
        for patch in ({"contentSha256": foreign_content}, {"odblZipSha256": foreign_offer},
                      {"contentSha256": foreign_content, "odblZipSha256": foreign_offer}):
            review_path.write_text(json.dumps({**review, **patch}), encoding="utf-8")
            capsys.readouterr()
            assert pw.main(args) == 3
            assert "review does not confirm all conditions for this build and ZIP" in capsys.readouterr().err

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
