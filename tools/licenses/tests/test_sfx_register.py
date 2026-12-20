r"""Rejestr klipow SFX (codex-audyt-fix-sfx-s25, audyty 20.12: codex TOP 10, helium W-08).

Kazdy plik audio w game/Assets musi miec wiersz w sekcji rejestru SFX w
docs/LICENSES.md (miedzy markerami sfx-register:begin/end) z aktualnym
SHA-256 i rozmiarem — sekcja jest generowana przez tools/licenses/sfx_register.py.

Uruchomienie (z katalogu repo, D107 — offline):
    cmd //c C:\Users\matma\Documents\Claude\kamion\scripts\cli-jobs\wgpy.cmd -m pytest -q tools/licenses/tests/test_sfx_register.py
"""

from __future__ import annotations

import pytest

import sfx_register as S

REPO = S.REPO
LICENSES = S.LICENSES

# Zmierzony stan na 2026-12-20 (codex-audyt-fix-sfx-s25): 398 plikow audio w game/Assets.
SNAPSHOT_FILE_COUNT = 398
SNAPSHOT_BYTES = 119_698_852


@pytest.fixture(scope="module")
def reg() -> S.Register:
    return S.build_register()


@pytest.fixture(scope="module")
def embedded_rows() -> list[tuple[str, int, str, str, str, str, str]]:
    return S.parse_embedded_section(LICENSES.read_text(encoding="utf-8"))


def test_register_covers_exactly_the_audio_files_in_game_assets(reg):
    tracked = set(S.tracked_audio_files())
    on_disk = set(S.on_disk_audio_files())
    assert on_disk == tracked, f"untracked: {sorted(on_disk - tracked)}, missing: {sorted(tracked - on_disk)}"
    assert {c.path for c in reg.files} == tracked
    assert not reg.checks["untracked_audio_files"]
    assert not reg.checks["tracked_missing_on_disk"]
    # snapshot 2026-12-20 — zmiana liczby plikow audio wymaga regeneracji sekcji w LICENSES.md
    assert len(reg.files) == SNAPSHOT_FILE_COUNT
    assert reg.total_bytes == SNAPSHOT_BYTES


def test_every_audio_file_has_source_license_author(reg):
    for c in reg.files:
        assert c.source and c.source != "BRAK-WPISU", c.path
        assert c.license and not c.license.startswith("UNKNOWN"), c.path
        assert c.author and c.author != "UNKNOWN", c.path
        assert len(c.sha256) == 64 and all(ch in "0123456789abcdef" for ch in c.sha256), c.path


def test_gps_manifest_sha256_crosscheck(reg):
    gps = reg.checks["gps_manifest"]
    assert gps["mismatches"] == []
    voice = [c for c in reg.files if c.group == "voice-gps"]
    assert len(voice) == gps["register_voice_files"] == gps["manifest_clips"]
    assert gps["sha256_ok"] == len(voice)


def test_el_manifest_grid_crosscheck(reg):
    el = reg.checks["el_manifest"]
    assert el["grid_missing_in_manifest"] == []
    assert el["grid_missing_on_disk"] == []
    grid = [c for c in reg.files if c.group == "elevenlabs-clips" and ("/engine/" in c.path or "/ebrake/" in c.path)]
    assert len(grid) == el["register_el_grid_files"] == el["manifest_clips"]


def test_licenses_md_section_exists_once():
    text = LICENSES.read_text(encoding="utf-8")
    assert text.count(S.BEGIN_MARKER) == 1
    assert text.count(S.END_MARKER) == 1


def test_licenses_md_section_matches_disk(reg, embedded_rows):
    assert len(embedded_rows) == len(reg.files) == SNAPSHOT_FILE_COUNT
    embedded = {r[0]: (int(r[1]), r[2], r[3]) for r in embedded_rows}
    assert set(embedded) == {c.path for c in reg.files}
    bad = []
    for c in reg.files:
        e = embedded[c.path]
        if e[0] != c.bytes or e[1] != c.sha256 or e[2] != c.group:
            bad.append(c.path)
    assert not bad, f"wiersze niezgodne z dyskiem (sciezka/rozmiar/SHA/grupa): {bad[:10]}"


def test_licenses_md_section_groups_cover_all_files(reg, embedded_rows):
    groups_in_md = {r[3] for r in embedded_rows}
    groups_on_disk = {c.group for c in reg.files}
    assert groups_in_md == groups_on_disk
    assert "inne" not in groups_on_disk, "sa pliki audio bez przypisanej grupy — bloker"
