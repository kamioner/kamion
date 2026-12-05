import os
import shutil
import subprocess
import sys
import time
from pathlib import Path

import pytest


SCRIPT = Path(__file__).resolve().parents[2] / "scripts" / "cleanup-artifacts.py"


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


def test_cleanup_preserves_pngs_linked_from_retained_markdown(tmp_path):
    script = tmp_path / "scripts" / SCRIPT.name
    script.parent.mkdir()
    shutil.copyfile(SCRIPT, script)
    (tmp_path / "HANDOVER.md").write_text("Fixture", encoding="utf-8")
    subprocess.run(["git", "init", "-q"], cwd=tmp_path, check=True, capture_output=True)

    report = tmp_path / "artifacts/qa/WYNIKI.md"
    linked = [report.parent / name for name in (
        "clear.png", "frames/over cast.png", "frames/ujęcie kabiny.PNG", "frames/rear view.png",
    )]
    unlinked = [report.parent / "old.png", report.parent / "frames/other.png"]
    old = time.time() - 4 * 86400
    for path in linked + unlinked:
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(b"fixture")
        os.utime(path, (old, old))
    report.write_text(
        "![Clear](clear.png)\n"
        "![Overcast](<frames/over cast.png>)\n"
        '[Kabina](./frames/uj%C4%99cie%20kabiny.PNG "Kadr")\n'
        "![Tył](frames/rear view.png)\n"
        "![Zdalne](https://example.com/old.png)\n"
        "![Inny katalog](frames/missing/other.png)\n",
        encoding="utf-8",
    )
    os.utime(report, (old, old))

    def cleanup(*args):
        return subprocess.run(
            [sys.executable, "-B", str(script), "--days", "3", *args],
            cwd=tmp_path, check=True, capture_output=True, text=True,
        ).stdout

    assert "other: 2 files" in cleanup("--dry-run")
    assert all(path.is_file() for path in [report, *linked, *unlinked])
    assert "other: 2 files" in cleanup()
    assert report.is_file()
    assert all(path.read_bytes() == b"fixture" for path in linked)
    assert all(not path.exists() for path in unlinked)
