import json
import os
import runpy
import shutil
import subprocess
import sys
import time
from hashlib import sha256
from itertools import product
from pathlib import Path

import pytest


SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "cleanup-artifacts.py"


@pytest.fixture
def apk_cleanup(tmp_path):
    script = tmp_path / "scripts" / SCRIPT.name
    script.parent.mkdir()
    shutil.copyfile(SCRIPT, script)
    (tmp_path / "HANDOVER.md").write_text("Fixture", encoding="utf-8")
    subprocess.run(["git", "init", "-q"], cwd=tmp_path, check=True, capture_output=True)
    apk_dir = tmp_path / "artifacts" / "apk"
    apk_dir.mkdir(parents=True)

    def cleanup(*args):
        return subprocess.run(
            [sys.executable, "-B", str(script), *args],
            cwd=tmp_path,
            check=True,
            capture_output=True,
            text=True,
        ).stdout.strip()

    return apk_dir, cleanup


def write_build(apk_dir, stem, mtime):
    paths = [apk_dir / f"{stem}{suffix}" for suffix in (".apk", ".apk.sha256", ".content.json")]
    for path in paths:
        path.write_bytes(b"fixture")
        os.utime(path, (mtime, mtime))
    return paths


@pytest.mark.parametrize("newer_entries", ["none", "empty", "foreign", "directory", "symlink"])
def test_retention_ranks_only_nonempty_regular_apks(tmp_path, apk_cleanup, newer_entries):
    apk_dir, cleanup = apk_cleanup
    now = time.time()
    builds = [write_build(apk_dir, f"kamion-0.1.0-{i:010x}", now - 60 + i) for i in range(6)]
    link_target = tmp_path / "target.bin"
    link_target.write_bytes(b"fixture")
    for i in range(6, 11):
        path = apk_dir / f"kamion-0.1.0-{i:010x}.apk"
        if newer_entries == "empty":
            path.touch()
        elif newer_entries == "foreign":
            path = apk_dir / f"kamion-0.1.0-{i:010x}-foreign.apk"
            path.write_bytes(b"foreign")
        elif newer_entries == "directory":
            path.mkdir()
        elif newer_entries == "symlink":
            try:
                path.symlink_to(link_target if i < 10 else tmp_path / "missing.bin")
            except OSError as exc:
                if getattr(exc, "winerror", None) == 1314:
                    pytest.skip("File symlink creation requires Windows Developer Mode or privilege")
                raise

    before = {path.name for path in apk_dir.iterdir()}
    sizes = {path.name: path.lstat().st_size for path in apk_dir.iterdir()}
    plan = cleanup("--dry-run")
    assert {path.name for path in apk_dir.iterdir()} == before
    result = cleanup()

    assert [sum(path.is_file() for path in build) for build in builds] == [0, 3, 3, 3, 3, 3]
    removed = before - {path.name for path in apk_dir.iterdir()}
    expected_removed = {path.name for path in builds[0]}
    if newer_entries == "empty":
        expected_removed.update(f"kamion-0.1.0-{i:010x}.apk" for i in range(6, 11))
    assert removed == expected_removed
    assert f"apk: {len(removed)} files" in plan and "0 files (0 bytes) deleted" in plan
    assert f"{len(removed)} files ({sum(sizes[name] for name in removed)} bytes) deleted" in result
    assert "kept apk builds 5;" in result


@pytest.mark.parametrize("handover_line", [
    "Test APK: `artifacts/apk/{name}`",
    "Zachowaj {name}.",
    "Zachowaj paczkę z metadanymi {name}.sha256.",
])
def test_retention_counts_android_variants_and_keeps_handover_build(tmp_path, apk_cleanup, handover_line):
    apk_dir, cleanup = apk_cleanup
    now = time.time()
    variants = ["".join(flags) for flags in product(
        ("", "-dirty"), ("", "-high"), ("", "-regions"), ("", "-dev"),
    )]
    builds = [write_build(apk_dir, f"kamion-0.1.0-123456789a{suffix}", now - 60 + i)
              for i, suffix in enumerate(variants)]
    pinned = builds[2]
    (tmp_path / "HANDOVER.md").write_text(handover_line.format(name=pinned[0].name), encoding="utf-8")
    tracked = builds[4][1]
    subprocess.run(
        ["git", "add", "-f", "--", tracked.relative_to(tmp_path).as_posix()],
        cwd=tmp_path, check=True, capture_output=True,
    )

    expected = {*pinned, tracked, *(path for build in builds[-5:] for path in build)}
    before = set(apk_dir.iterdir())
    plan = cleanup("--dry-run")
    assert set(apk_dir.iterdir()) == before
    result = cleanup()

    assert set(apk_dir.iterdir()) == expected
    assert all(path.read_bytes() == b"fixture" for path in expected)
    count = len(before - expected)
    assert f"apk: {count} files" in plan and "0 files (0 bytes) deleted" in plan
    assert f"{count} files ({count * 7} bytes) deleted" in result
    assert "kept apk builds 6;" in result


@pytest.mark.parametrize("quote_path", ["true", "false"])
def test_cleanup_preserves_tracked_artifact_paths(tmp_path, quote_path):
    def git(*args):
        subprocess.run(["git", *args], cwd=tmp_path, check=True, capture_output=True)

    def cleanup(*args):
        return subprocess.run(
            [sys.executable, "-B", str(script), *args],
            cwd=tmp_path,
            check=True,
            capture_output=True,
            text=True,
        ).stdout

    def artifact(name, mtime):
        path = tmp_path / "artifacts" / name
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(b"fixture")
        os.utime(path, (mtime, mtime))
        return path

    script = tmp_path / "scripts" / SCRIPT.name
    script.parent.mkdir()
    shutil.copyfile(SCRIPT, script)
    (tmp_path / "HANDOVER.md").write_text("Fixture", encoding="utf-8")
    git("init", "-q")
    git("config", "--local", "core.quotePath", quote_path)

    now = time.time()
    old = now - 7 * 86400
    tracked = [
        artifact("qa/uj\u0119cie.png", old),
        artifact("qa/driver.png", old),
        artifact("qa/cab dash.png", old),
        artifact("apk/kamion-0.1.0-a.apk", old),
        artifact("apk/kamion-0.1.0-a uj\u0119cie.sha256", old),
    ]
    newest = [artifact(f"apk/kamion-0.1.0-b{i}.apk", now) for i in range(5)]
    removable = [
        artifact("qa/old.png", old),
        artifact("apk/kamion-0.1.0-a.content.json", old),
    ]
    git("add", "-f", "--", *(path.relative_to(tmp_path).as_posix() for path in tracked))

    plan = cleanup("--dry-run")
    assert "apk: 1 files" in plan and "other: 1 files" in plan
    assert "DRY RUN" in plan
    assert all(path.is_file() for path in tracked + newest + removable)

    cleanup()
    assert all(path.read_bytes() == b"fixture" for path in tracked + newest)
    assert all(not path.exists() for path in removable)


@pytest.mark.parametrize(("extension", "alternate"), [
    ("png", "png"),
    ("jpg", "jpeg"),
    ("jpeg", "jpg"),
    ("wav", "wav"),
])
def test_cleanup_preserves_evidence_linked_from_retained_markdown(tmp_path, extension, alternate):
    script = tmp_path / "scripts" / SCRIPT.name
    script.parent.mkdir()
    shutil.copyfile(SCRIPT, script)
    (tmp_path / "HANDOVER.md").write_text("Fixture", encoding="utf-8")
    subprocess.run(["git", "init", "-q"], cwd=tmp_path, check=True, capture_output=True)

    report = tmp_path / "artifacts/qa/WYNIKI.md"
    linked = [report.parent / name for name in (
        f"clear.{extension}", f"frames/over cast.{alternate}",
        f"frames/ujęcie kabiny.{extension.upper()}", f"frames/rear view.{alternate.upper()}",
    )]
    unlinked = [report.parent / name for name in (
        "old.png", f"remote.{extension}", f"outside.{alternate}",
    )]
    outside = tmp_path / f"outside.{alternate}"
    old = time.time() - 4 * 86400
    for path in [*linked, *unlinked, outside]:
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(b"fixture")
        os.utime(path, (old, old))
    report.write_text(
        f"[Pierwszy dowód](clear.{extension})\n"
        f"[Drugi dowód](<frames/over cast.{alternate}>)\n"
        f'[Kabina](./frames/uj%C4%99cie%20kabiny.{extension.upper()} "Kadr")\n'
        f"![Tył](frames/rear view.{alternate.upper()})\n"
        f"![Zdalne](https://example.com/remote.{extension})\n"
        f"![Poza artefaktami](%2e%2e/%2e%2e/outside.{alternate})\n",
        encoding="utf-8",
    )
    os.utime(report, (old, old))
    protected = [report, *linked, outside]
    hashes = [sha256(path.read_bytes()).hexdigest() for path in protected]

    def cleanup(*args):
        return subprocess.run(
            [sys.executable, "-B", str(script), "--days", "3", *args],
            cwd=tmp_path, check=True, capture_output=True, text=True,
        ).stdout

    assert "other: 3 files" in cleanup("--dry-run")
    assert all(path.is_file() for path in [*protected, *unlinked])
    assert "other: 3 files" in cleanup()
    assert [sha256(path.read_bytes()).hexdigest() for path in protected] == hashes
    assert all(not path.exists() for path in unlinked)


def test_cleanup_preserves_latest_map_audit_images_for_both_weathers(tmp_path, apk_cleanup):
    _, cleanup = apk_cleanup
    old = time.time() - 4 * 86400

    def artifact(path, content=b"fixture"):
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(content)
        os.utime(path, (old, old))
        return path

    protected = []
    removable = []
    for weather in ("High-clear", "High-overcast"):
        output = tmp_path / "artifacts" / "map-audit" / weather
        run = "runs/123abc"
        manifest = {
            "render_dir": str(tmp_path / "frames" / weather),
            "prefix": "au_",
            "run": run,
            "sheets": [f"{run}/sheets/sheet_au_1__au_2.jpg"],
            "thumbnails": [f"{run}/renders_960/au_{i}.jpg" for i in (1, 2)],
        }
        protected.extend(artifact(output / name) for name in manifest["sheets"] + manifest["thumbnails"])
        data = json.dumps(manifest).encode("utf-8")
        protected.append(artifact(output / "latest.json", data))
        protected.append(artifact(output / run / "manifest.json", data))
        removable.append(artifact(output / "unrelated.jpg"))

    output = tmp_path / "artifacts" / "map-audit"
    historical_image = "runs/previous/sheets/old.jpg"
    removable.append(artifact(output / historical_image))
    protected.append(artifact(output / "runs/previous/manifest.json",
                              json.dumps({"sheets": [historical_image]}).encode("utf-8")))
    before = {path: path.read_bytes() for path in protected + removable}
    plan = cleanup("--days", "3", "--dry-run")
    assert "other: 3 files" in plan
    assert all(path.read_bytes() == data for path, data in before.items())
    result = cleanup("--days", "3")
    assert "other: 3 files (21 bytes) planned; 0 files (0 bytes) deleted" in plan
    assert "other: 3 files (21 bytes) planned; 3 files (21 bytes) deleted" in result
    assert all(path.read_bytes() == before[path] for path in protected)
    assert all(not path.exists() for path in removable)


@pytest.mark.parametrize("registry", [None, b"{", b"\xff", b"[]", b'{"sheets": 1, "thumbnails": "old.jpg"}'])
def test_cleanup_handles_missing_or_invalid_latest_registry(apk_cleanup, registry):
    apk_dir, cleanup = apk_cleanup
    image = apk_dir.parent / "old.jpg"
    image.touch()
    old = time.time() - 4 * 86400
    os.utime(image, (old, old))
    latest = image.with_name("latest.json")
    if registry is not None:
        latest.write_bytes(registry)

    assert "other: 1 files" in cleanup()
    assert not image.exists()
    if registry is not None:
        assert latest.read_bytes() == registry


def test_cleanup_filters_invalid_latest_image_paths(tmp_path, apk_cleanup):
    apk_dir, cleanup = apk_cleanup
    output = apk_dir.parent / "map-audit"
    output.mkdir()
    outside = tmp_path / "outside.jpg"
    kept = output / "ujęcie #100%.jpg"
    unrelated = output / "unrelated.jpg"
    binary = output / "binary.bin"
    wav = output / "unrelated.wav"
    paths = [outside, kept, unrelated, binary, wav]
    old = time.time() - 4 * 86400
    for path in paths:
        path.write_bytes(b"fixture")
        os.utime(path, (old, old))
    (output / "latest.json").write_text(json.dumps({
        "sheets": [kept.name, None, 1, "", "bad\x00.jpg", binary.name, wav.name],
        "thumbnails": ["../../outside.jpg", str(unrelated), outside.as_uri()],
    }), encoding="utf-8")

    assert "other: 3 files" in cleanup()
    assert outside.read_bytes() == kept.read_bytes() == b"fixture"
    assert all(not path.exists() for path in (unrelated, binary, wav))


@pytest.mark.skipif(sys.platform != "win32", reason="Windows open handles prevent unlink")
@pytest.mark.parametrize("group", ["other", "apk"])
def test_cleanup_reports_locked_file_and_continues(tmp_path, apk_cleanup, group):
    apk_dir, _ = apk_cleanup
    old = time.time() - 4 * 86400
    locked = apk_dir.parent / "locked.bin"
    if group == "apk":
        locked = apk_dir / "kamion-0.1.0-a.apk"
        for i in range(5):
            (apk_dir / f"kamion-0.1.0-b{i}.apk").write_bytes(b"new apk")

    control = apk_dir.parent / "control.bin"
    locked.write_bytes(b"synthetic content")
    control.write_bytes(b"control")
    for path in (locked, control):
        os.utime(path, (old, old))
    digest = sha256(locked.read_bytes()).hexdigest()

    def run(*args):
        return subprocess.run(
            [sys.executable, "-X", "utf8", "-B", str(tmp_path / "scripts" / SCRIPT.name), *args],
            cwd=tmp_path, capture_output=True, encoding="utf-8",
        )

    with locked.open("rb"):
        dry = run("--dry-run")
        assert dry.returncode == 0 and not dry.stderr
        assert locked.is_file() and control.is_file()
        execution = run()

    assert execution.returncode == 1
    prefix = f"Cannot delete {locked.relative_to(tmp_path)}: "
    assert execution.stderr.startswith(prefix)
    assert execution.stderr.removeprefix(prefix).strip()
    assert sha256(locked.read_bytes()).hexdigest() == digest
    assert not control.exists()
    if group == "other":
        assert "other: 2 files (24 bytes) planned; 0 files (0 bytes) deleted; 0 already absent; 0 errors" in dry.stdout
        assert "other: 2 files (24 bytes) planned; 1 files (7 bytes) deleted; 0 already absent; 1 errors" in execution.stdout
    else:
        assert "apk: 1 files (17 bytes) planned; 0 files (0 bytes) deleted; 0 already absent; 1 errors" in execution.stdout
        assert "other: 1 files (7 bytes) planned; 1 files (7 bytes) deleted; 0 already absent; 0 errors" in execution.stdout

    retry = run()
    assert retry.returncode == 0 and not retry.stderr
    assert f"{group}: 1 files (17 bytes) planned; 1 files (17 bytes) deleted; 0 already absent; 0 errors" in retry.stdout
    assert not locked.exists()


def test_cleanup_counts_disappearing_candidate_separately(tmp_path, capsys):
    clean_group = runpy.run_path(str(SCRIPT))["clean_group"]
    gone = tmp_path / "gone.bin"
    control = tmp_path / "control.bin"
    gone.write_bytes(b"gone")
    control.write_bytes(b"control")
    candidates = [(path, path.stat().st_size) for path in (gone, control)]
    gone.unlink()

    assert clean_group("other", candidates, dry_run=False) == 0
    captured = capsys.readouterr()
    assert "other: 2 files (11 bytes) planned; 1 files (7 bytes) deleted; 1 already absent; 0 errors" in captured.out
    assert not captured.err
    assert not control.exists()
