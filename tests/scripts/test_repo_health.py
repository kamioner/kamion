"""Test scripts/repo-health.ps1 (audyt P-03) na syntetycznym repozytorium."""

import subprocess
import sys
from pathlib import Path

import pytest

pytestmark = pytest.mark.skipif(sys.platform != "win32", reason="PowerShell + git for Windows")
ROOT = Path(__file__).resolve().parents[2]
SCRIPT = ROOT / "scripts" / "repo-health.ps1"

GUID_1 = "11111111111111111111111111111111"
GUID_2 = "22222222222222222222222222222222"
SECRET_VALUE = "abcd1234efgh5678"


def git(root, *args):
    subprocess.run(["git", "-C", str(root), *args], check=True, capture_output=True)


def write(root, rel, content):
    path = root / rel
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(content, encoding="utf-8")


def meta(guid):
    return f"fileFormatVersion: 2\nguid: {guid}\n"


def make_repo(tmp_path, dirty):
    root = tmp_path / "repo"
    root.mkdir()
    git(root, "init", "-q")
    git(root, "config", "user.email", "test@example.com")
    git(root, "config", "user.name", "test")

    write(root, "docs/adr/README.md", "# Indeks ADR\n")
    write(root, "docs/adr/0002-ok.md", "# ADR 0002\nStatus: Accepted\n")
    write(root, "docs/adr/DRAFT-szkic.md", "# DRAFT\n")
    if dirty:
        write(root, "docs/adr/0001-pierwszy.md", "# ADR 0001\nStatus: Accepted\n")
        write(root, "docs/adr/0001-duplikat.md", "# ADR 0001 kopia\nStatus: Proposed\n")

    write(root, "tools/exists.py", "# ok\n")
    write(root, "tools/worldgen/nested/thing.py", "# ok\n")
    licenses = [
        "# LICENSES",
        "",
        "- istnieje: `tools/exists.py`",
        "- wzgledna do podkatalogu: `nested/thing.py`",
        "- url: [x](https://example.com/x.json) i `https://example.com/y`",
        "- wzorzec: `Data/Regions/<id>/generated/x.json` oraz `game/.../GPS_Bxx_ii.wav`",
    ]
    if dirty:
        licenses.append("- brak: `Data/SourceManifests/gone.json`")
    write(root, "docs/LICENSES.md", "\n".join(licenses) + "\n")

    write(root, "game/Assets/A.cs", "class A {}\n")
    write(root, "game/Assets/A.cs.meta", meta(GUID_1))
    write(root, "game/Assets/.gitkeep", "")
    if dirty:
        write(root, "game/Assets/B.cs", "class B {}\n")  # brak .meta
        write(root, "game/Assets/C.cs.meta", meta(GUID_2))  # sierota .meta
        write(root, "game/Assets/D.cs", "class D {}\n")
        write(root, "game/Assets/D.cs.meta", meta(GUID_1))  # duplikat GUID z A.cs.meta
        write(root, "big.bin", "x" * 2048)  # > limit 1 KB
        # sekret składany w runtime, żeby źródło testu samo nie pasowało do wzorca
        write(root, "config.txt", "api_key = " + chr(34) + SECRET_VALUE + chr(34) + "\n")
    else:
        write(root, "game/Assets/D.cs", "class D {}\n")
        write(root, "game/Assets/D.cs.meta", meta(GUID_2))

    git(root, "add", "-A")
    git(root, "commit", "-qm", "init")
    return root


def run_health(root, *extra):
    cmd = [
        "pwsh", "-NoProfile", "-File", str(SCRIPT),
        "-RepoRoot", str(root), "-LargeFileMB", "0.001", *extra,
    ]
    return subprocess.run(cmd, capture_output=True, timeout=600, encoding="utf-8", errors="replace")


def test_repo_health_reports_all_findings(tmp_path):
    root = make_repo(tmp_path, dirty=True)
    proc = run_health(root)
    out = proc.stdout

    assert proc.returncode == 1, out
    assert "[FAIL] adr-numery" in out
    assert "ADR 0001: 0001-duplikat.md, 0001-pierwszy.md" in out
    assert "[FAIL] duze-pliki" in out and "big.bin" in out
    assert "brak .meta: game/Assets/B.cs" in out
    assert "sierota .meta" in out and "game/Assets/C.cs.meta" in out
    assert "[FAIL] guidy" in out and GUID_1 in out and "A.cs.meta" in out and "D.cs.meta" in out
    assert "gone.json" in out
    assert "nested/thing.py" not in out  # ścieżka względna rozwiązana po sufiksie
    assert "config.txt:1" in out
    # wartość sekretu nigdy nie może się pojawić w raporcie
    assert SECRET_VALUE not in out and SECRET_VALUE not in proc.stderr
    # dotfile bez .meta i DRAFT nie są ustaleniami
    assert ".gitkeep" not in out
    assert "DRAFT" not in out
    assert "SUMMARY" in out and "EXIT: 1" in out


def test_repo_health_clean_repo_exit_0(tmp_path):
    root = make_repo(tmp_path, dirty=False)
    proc = run_health(root)
    out = proc.stdout

    assert proc.returncode == 0, out
    assert "[FAIL]" not in out
    assert out.count("[ OK ]") == 6
    assert "EXIT: 0" in out


def test_repo_health_not_a_repo_exit_2(tmp_path):
    empty = tmp_path / "empty"
    empty.mkdir()
    proc = run_health(empty)
    assert proc.returncode == 2
