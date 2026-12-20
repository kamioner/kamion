"""SFX clip register: every audio file under game/Assets with source, licence, author and SHA-256.

Zadanie codex-audyt-fix-sfx-s25 (audyty 20.12: codex TOP 10 #13 / #10, helium W-08):
docs/LICENSES.md musi zamykac rejestr klipow SFX — dla kazdego pliku audio w
game/Assets podajemy zrodlo, licencje, autora i SHA-256. Braki licencji sa
wypisywane jako blokery dystrybucji.

Zakres: wszystkie pliki audio w game/Assets (wav/ogg/mp3/aiff/aif/flac), takze
spod `Generated/` (mimo ze audit.py traktuje je jako wyniki generatorow —
to one fizycznie trafiaja do buildu). Pliki LFS: jesli w worktree jest
pointer, SHA-256 bierzemy z pola `oid` pointera (to jest sha256 tresci).

Grupy i przypisanie do wpisow rejestru (ID z docs/LICENSES.md, sekcja Audio):
  voice-gps          game/Assets/_Project/Audio/Voice/Gps/*.wav
                     -> audio-elevenlabs-tts-gps-voice (sha256 krzyzowane z gps_manifest.json)
  elevenlabs-clips   game/Assets/_Project/Audio/ElevenLabs/Clips/**
                     -> audio-elevenlabs-sfx-v3 (+partia REGEN-xx wg el_manifest.json)
  generated-engine   Generated/Clips/engine|*/ebrake/**
                     -> audio-engine-r6-synth + audio-procedural-0232
  generated-sfx      Generated/Clips/sfx/* (mapowanie po prefiksie nazwy,
                     domyslnie audio-layers-synth / audio-sfx-synth)

Uruchomienie (z katalogu repo):
  uv run --project tools/licenses python tools/licenses/sfx_register.py --json artifacts/.../sfx-register.json
  uv run --project tools/licenses python tools/licenses/sfx_register.py --markdown > sekcja.md
  uv run --project tools/licenses python tools/licenses/sfx_register.py --check
      (weryfikuje, ze sekcja w docs/LICENSES.md miedzy markerami sfx-register
       zgadza sie z biezacymi plikami na dysku: sciezka + SHA-256 + liczba)
"""

from __future__ import annotations

import argparse
import hashlib
import json
import re
import subprocess
import sys
from dataclasses import dataclass, field
from datetime import datetime, timezone
from pathlib import Path

REPO = Path(__file__).resolve().parents[2]
ASSETS_AUDIO_ROOT = "game/Assets"
LICENSES = REPO / "docs" / "LICENSES.md"

AUDIO_EXTS = {".wav", ".ogg", ".mp3", ".aiff", ".aif", ".flac"}
LFS_POINTER_MAGIC = b"version https://git-lfs.github.com/spec/v1"
LFS_OID = re.compile(rb"oid sha256:([0-9a-f]{64})")

BEGIN_MARKER = "<!-- sfx-register:begin -->"
END_MARKER = "<!-- sfx-register:end -->"
ROW_RE = re.compile(r"^\| `([^`]+)` \| (\d+) \| ([0-9a-f]{64}) \| ([^|]+) \| ([^|]+) \| ([^|]+) \| ([^|]+) \|$")

LICENSE_OWN = "wlasna (projekt) — 100% synteza wlasnym kodem (numpy/scipy), bez nagran osob trzecich"
AUTHOR_PROJECT = "projekt (agent audio)"
LICENSE_EL_SFX = (
    "ElevenLabs Sound Effects v3, plan platny ElevenCreative Pro — uzytek komercyjny wg ToS §1(c), "
    "prawa do Output przy uzytkowniku §4(c)(ii); Service-Specific Terms SFX nieprzeczytane — UNVERIFIED (bloker R-P1-4)"
)
AUTHOR_EL = "wlasciciel (konto ElevenLabs, generator AI)"
LICENSE_EL_TTS = (
    "ElevenLabs TTS Eleven Multilingual v2, plan platny Pro — uzytek komercyjny wg ToS §1(c)/§4(c)(ii); "
    "Service-Specific Terms TTS / Voice Design nieprzeczytane — UNVERIFIED (bloker R-P0-2, czesc audio)"
)

# Mapowanie nazw plikow Generated/Clips/sfx na ID wpisu rejestru (kolejnosc = pierwszy pasujacy prefiks).
SFX_SOURCE_RULES: list[tuple[str, str]] = [
    ("horn_air", "audio-horn-rattle-0355"),
    ("trailer_rattle", "audio-horn-rattle-0355"),
    ("wiper_", "audio-cab-mechanisms-0355"),
    ("brake_service_squeal", "audio-cab-mechanisms-0355"),
    ("retarder_", "audio-procedural-driveline-0176"),
    ("amt_", "audio-procedural-driveline-0176"),
    ("air_dryer_purge_v2", "audio-procedural-driveline-0176"),
    ("ebrake_engage", "audio-procedural-driveline-0176"),
    ("ebrake_release", "audio-procedural-driveline-0176"),
    ("turbo_whistle_loop", "audio-procedural-0232"),
    ("turbo_liftoff", "audio-procedural-0232"),
    ("turbo_", "audio-procedural-turbo2"),
    ("tyre_squeal", "audio-procedural-tyre-slip-v2"),
    ("tyre_scrub", "audio-procedural-tyre-slip-v2"),
]


@dataclass
class Clip:
    path: str  # repo-relative
    bytes: int
    sha256: str
    lfs_pointer: bool  # True gdy w worktree jest tylko pointer LFS (sha = oid tresci)
    group: str
    source: str  # ID wpisu w docs/LICENSES.md
    license: str
    author: str
    detail: str = ""  # np. prompt_id / klucz manifestu


@dataclass
class Register:
    files: list[Clip] = field(default_factory=list)
    checks: dict = field(default_factory=dict)

    @property
    def total_bytes(self) -> int:
        return sum(c.bytes for c in self.files)


def tracked_audio_files() -> list[str]:
    out = subprocess.run(
        ["git", "ls-files", "-z", ASSETS_AUDIO_ROOT], cwd=REPO, capture_output=True, check=True
    ).stdout
    paths = [p.decode("utf-8") for p in out.split(b"\0") if p]
    return sorted(p for p in paths if Path(p).suffix.lower() in AUDIO_EXTS)


def on_disk_audio_files() -> list[str]:
    root = REPO / ASSETS_AUDIO_ROOT
    return sorted(
        p.relative_to(REPO).as_posix() for p in root.rglob("*") if p.is_file() and p.suffix.lower() in AUDIO_EXTS
    )


def sha256_of(path: Path) -> tuple[str, int, bool]:
    """Zwraca (sha256, rozmiar, czy_plik_jest_pointerem_lfs)."""
    data_head = path.open("rb").read(128)
    if data_head.startswith(LFS_POINTER_MAGIC):
        m = LFS_OID.search(data_head)
        if not m:
            raise ValueError(f"LFS pointer bez oid sha256: {path}")
        return m.group(1).decode(), path.stat().st_size, True
    h = hashlib.sha256()
    size = 0
    with path.open("rb") as fh:
        while chunk := fh.read(1024 * 1024):
            h.update(chunk)
            size += len(chunk)
    return h.hexdigest(), size, False


def group_of(path: str) -> tuple[str, str, str, str, str]:
    """(grupa, zrodlo-ID, licencja, autor, detail) dla sciezki repo-relative."""
    name = Path(path).name
    if path.startswith("game/Assets/_Project/Audio/Voice/Gps/"):
        return "voice-gps", "audio-elevenlabs-tts-gps-voice", LICENSE_EL_TTS, AUTHOR_EL, name
    if path.startswith("game/Assets/_Project/Audio/ElevenLabs/Clips/"):
        return "elevenlabs-clips", "audio-elevenlabs-sfx-v3", LICENSE_EL_SFX, AUTHOR_EL, name
    if path.startswith("game/Assets/_Project/Audio/Generated/Clips/engine/") or path.startswith(
        "game/Assets/_Project/Audio/Generated/Clips/ebrake/"
    ):
        return "generated-engine", "audio-engine-r6-synth + audio-procedural-0232", LICENSE_OWN, AUTHOR_PROJECT, name
    if path.startswith("game/Assets/_Project/Audio/Generated/Clips/sfx/"):
        stem = name[: -len(Path(name).suffix)]
        for prefix, src in SFX_SOURCE_RULES:
            if stem.startswith(prefix):
                return "generated-sfx", src, LICENSE_OWN, AUTHOR_PROJECT, name
        src = "audio-layers-synth" if stem.endswith("_loop") or stem.startswith(("ambient_", "bird_")) else "audio-sfx-synth"
        return "generated-sfx", src, LICENSE_OWN, AUTHOR_PROJECT, name
    # Nieznany plik audio w game/Assets — jawnie oznaczony, zeby nie zniknal.
    return "inne", "BRAK-WPISU", "UNKNOWN — bloker dystrybucji", "UNKNOWN", name


def cross_checks(reg: Register) -> dict:
    checks: dict = {"gps_manifest": {}, "el_manifest": {}}
    gps_manifest = REPO / "game/Assets/_Project/Audio/Voice/gps_manifest.json"
    if gps_manifest.is_file():
        man = json.loads(gps_manifest.read_text(encoding="utf-8"))
        man_by_file = {}
        for c in man.get("clips", []):
            f = c.get("file", "")
            man_by_file["game/Assets/_Project/Audio/Voice/" + f] = (c.get("sha256"), c.get("key"))
        mismatches, ok = [], 0
        for clip in reg.files:
            if clip.group != "voice-gps":
                continue
            entry = man_by_file.get(clip.path)
            if entry is None:
                mismatches.append({"path": clip.path, "problem": "brak wpisu w gps_manifest.json"})
            elif entry[0] and not clip.lfs_pointer and entry[0] != clip.sha256:
                mismatches.append({"path": clip.path, "problem": f"sha256 rozni sie od gps_manifest ({entry[0]} != {clip.sha256})"})
            else:
                ok += 1
        checks["gps_manifest"] = {
            "manifest_clips": len(man_by_file),
            "register_voice_files": sum(1 for c in reg.files if c.group == "voice-gps"),
            "sha256_ok": ok,
            "mismatches": mismatches,
        }
    el_manifest = REPO / "game/Assets/_Project/Audio/ElevenLabs/el_manifest.json"
    if el_manifest.is_file():
        man = json.loads(el_manifest.read_text(encoding="utf-8"))
        # el_manifest.json pokrywa siatki engine/ebrake; klipy SFX (partia B–G + REGEN-01..04)
        # maja prompty w docs/owner/ELEVENLABS-*.md, a surowe generacje sa poza gitem
        # (art-source/audio/elevenlabs/ w .gitignore) — patrz wpisy audio-elevenlabs-sfx-v3*.
        man_files = {c.get("file") for c in man.get("clips", [])}
        reg_el = {c.path for c in reg.files if c.group == "elevenlabs-clips"}
        reg_el_grid = {p for p in reg_el if "/engine/" in p or "/ebrake/" in p}
        checks["el_manifest"] = {
            "manifest_clips": len(man_files),
            "register_el_files": len(reg_el),
            "register_el_grid_files": len(reg_el_grid),
            "register_el_sfx_files": len(reg_el - reg_el_grid),
            "grid_missing_in_manifest": sorted(reg_el_grid - man_files),
            "grid_missing_on_disk": sorted(man_files - reg_el_grid),
        }
        # dopisz prompt_id do detail dla klipow z el_manifest
        prompt_by_file = {c.get("file"): c.get("source_prompt_id") for c in man.get("clips", [])}
        for clip in reg.files:
            if clip.group == "elevenlabs-clips" and clip.path in prompt_by_file:
                clip.detail = f"prompt {prompt_by_file[clip.path]} (el_manifest.json)"
    return checks


def build_register() -> Register:
    reg = Register()
    tracked = set(tracked_audio_files())
    on_disk = on_disk_audio_files()
    all_paths = sorted(tracked | set(on_disk))
    reg.checks["untracked_audio_files"] = sorted(set(on_disk) - tracked)
    reg.checks["tracked_missing_on_disk"] = sorted(tracked - set(on_disk))
    for path in all_paths:
        p = REPO / path
        sha, size, is_pointer = sha256_of(p)
        group, source, lic, author, detail = group_of(path)
        reg.files.append(Clip(path, size, sha, is_pointer, group, source, lic, author, detail))
    reg.checks.update(cross_checks(reg))
    return reg


def group_summary(reg: Register) -> list[dict]:
    groups: dict[str, dict] = {}
    for c in reg.files:
        g = groups.setdefault(
            c.group,
            {"group": c.group, "files": 0, "bytes": 0, "sources": set(), "licenses": set(), "authors": set(), "lfs_pointers": 0},
        )
        g["files"] += 1
        g["bytes"] += c.bytes
        g["sources"].add(c.source)
        g["licenses"].add(c.license)
        g["authors"].add(c.author)
        g["lfs_pointers"] += 1 if c.lfs_pointer else 0
    out = []
    for g in sorted(groups.values(), key=lambda x: x["group"]):
        out.append(
            {
                "group": g["group"],
                "files": g["files"],
                "bytes": g["bytes"],
                "sources": sorted(g["sources"]),
                "licenses": sorted(g["licenses"]),
                "authors": sorted(g["authors"]),
                "lfs_pointers": g["lfs_pointers"],
            }
        )
    return out


def markdown_section(reg: Register, stamp: str) -> str:
    lines: list[str] = []
    lines.append(BEGIN_MARKER)
    lines.append("")
    lines.append(f"### Rejestr klipow SFX — spis per plik (zamkniety {stamp}, codex-audyt-fix-sfx-s25)")
    lines.append("")
    lines.append(
        f"Zakres: **kazdy plik audio w `game/Assets`** — {len(reg.files)} plikow, "
        f"{reg.total_bytes} bajtow ({reg.total_bytes / 1024 / 1024:.1f} MB). Tabela ponizej jest generowana "
        "skryptem `tools/licenses/sfx_register.py` (SHA-256 liczone z tresci plikow; dla niesmudge'owanych "
        "plikow LFS bierzemy `oid` z pointera = SHA-256 tresci) i weryfikowana testem "
        "`tools/licenses/tests/test_sfx_register.py` (`--check` porownuje z biezacym stanem repo). "
        "Odswiezenie: `uv run --project tools/licenses python tools/licenses/sfx_register.py --markdown`, "
        "po zmianie plikow audio — nowa tabela miedzy markerami `sfx-register:begin/end`."
    )
    lines.append("")
    lines.append("| Grupa | Pliki | Bajty | Zrodlo (ID wpisu wyzej) | Licencja | Autor |")
    lines.append("|---|---|---|---|---|---|")
    for g in group_summary(reg):
        src = "; ".join(f"`{s}`" for s in g["sources"])
        lic = "; ".join(g["licenses"])
        auth = "; ".join(g["authors"])
        lines.append(f"| `{g['group']}` | {g['files']} | {g['bytes']} | {src} | {lic} | {auth} |")
    lines.append("")
    chk = reg.checks
    gps = chk.get("gps_manifest", {})
    el = chk.get("el_manifest", {})
    lines.append(
        f"Krzyzowanie z manifestami: `gps_manifest.json` — {gps.get('sha256_ok', 0)}/{gps.get('register_voice_files', 0)} "
        f"klipow GPS ma SHA-256 zgodne z wygenerowanym manifestem (rozbieznosci: {len(gps.get('mismatches', []))}); "
        f"`el_manifest.json` — {el.get('register_el_grid_files', 0)}/{el.get('manifest_clips', 0)} klipow siatki engine/ebrake "
        f"ma wpis z prompt_id (braki: {len(el.get('grid_missing_in_manifest', []))} w manifeście / {len(el.get('grid_missing_on_disk', []))} na dysku); "
        f"klipy SFX ElevenLabs ({el.get('register_el_sfx_files', 0)} plikow, partie B–G + REGEN-01..04) sa poza el_manifest — "
        "prompty w `docs/owner/ELEVENLABS-PROMPTS.md` / `ELEVENLABS-REGEN-0x.md`, surowe generacje poza gitem (`art-source/audio/elevenlabs/` w .gitignore)."
    )
    lines.append("")
    lines.append("| Plik | Bajty | SHA-256 | Grupa | Zrodlo | Licencja | Autor |")
    lines.append("|---|---|---|---|---|---|---|")
    for c in reg.files:
        lic = c.license if c.group != "inne" else c.license
        lines.append(f"| `{c.path}` | {c.bytes} | {c.sha256} | {c.group} | `{c.source}` | {lic} | {c.author} |")
    lines.append("")
    lines.append(END_MARKER)
    lines.append("")
    return "\n".join(lines)


def parse_embedded_section(text: str) -> list[tuple[str, int, str, str, str, str, str]]:
    """Wiersze tabeli per-plik z sekcji LICENSES.md miedzy markerami."""
    if text.count(BEGIN_MARKER) != 1 or text.count(END_MARKER) != 1:
        raise ValueError(f"markery sfx-register w LICENSES.md musza wystepowac dokladnie raz: begin={text.count(BEGIN_MARKER)} end={text.count(END_MARKER)}")
    section = text.split(BEGIN_MARKER, 1)[1].split(END_MARKER, 1)[0]
    rows = []
    for line in section.splitlines():
        m = ROW_RE.match(line.strip())
        if m:
            rows.append(m.groups())
    return rows


def check_licenses_md(reg: Register) -> list[str]:
    problems: list[str] = []
    rows = parse_embedded_section(LICENSES.read_text(encoding="utf-8"))
    embedded = {r[0]: (int(r[1]), r[2]) for r in rows}
    for c in reg.files:
        e = embedded.get(c.path)
        if e is None:
            problems.append(f"brak wiersza w LICENSES.md: {c.path}")
        elif e[0] != c.bytes or e[1] != c.sha256:
            problems.append(f"niezgodnosc SHA/rozmiar w LICENSES.md: {c.path} (md: {e}, dysk: {c.bytes}/{c.sha256})")
    for path in embedded:
        if path not in {c.path for c in reg.files}:
            problems.append(f"w LICENSES.md jest wiersz bez pliku na dysku: {path}")
    return problems


def main() -> int:
    ap = argparse.ArgumentParser(description="Rejestr klipow SFX (game/Assets) z SHA-256 per plik")
    ap.add_argument("--json", type=Path, default=None, help="zapisz pelny rejestr JSON pod ta sciezka")
    ap.add_argument("--markdown", action="store_true", help="wypisz sekcje markdown do wklejenia w docs/LICENSES.md")
    ap.add_argument("--check", action="store_true", help="zweryfikuj sekcje w docs/LICENSES.md vs dysk; exit 1 przy rozbieznosci")
    ap.add_argument("--stamp", default=datetime.now(timezone.utc).strftime("%Y-%m-%d"), help="data w naglowku sekcji")
    args = ap.parse_args()

    reg = build_register()
    print(f"audio files under {ASSETS_AUDIO_ROOT}: {len(reg.files)}  ({reg.total_bytes} bytes)")
    for g in group_summary(reg):
        print(f"  {g['group']:<20} {g['files']:>4} files  {g['bytes']:>12} bytes  sources={g['sources']}")
    gps = reg.checks.get("gps_manifest", {})
    if gps:
        print(f"  gps_manifest cross-check: sha ok {gps['sha256_ok']}/{gps['register_voice_files']}, mismatches {len(gps['mismatches'])}")
    el = reg.checks.get("el_manifest", {})
    if el:
        print(
            f"  el_manifest cross-check: grid {el['register_el_grid_files']}/{el['manifest_clips']} "
            f"(braki {len(el['grid_missing_in_manifest'])}/{len(el['grid_missing_on_disk'])}), sfx {el['register_el_sfx_files']} poza manifestem"
        )
    if reg.checks.get("untracked_audio_files"):
        print(f"  UWAGA untracked audio files: {reg.checks['untracked_audio_files']}")
    blockers = sorted({c.path for c in reg.files if c.license.startswith("UNKNOWN")})
    if blockers:
        print(f"  BLOKERY LICENCJI (pliki bez licencji): {len(blockers)}")
        for b in blockers:
            print("   ", b)

    if args.json:
        args.json.parent.mkdir(parents=True, exist_ok=True)
        payload = {
            "generated": datetime.now(timezone.utc).isoformat(timespec="seconds"),
            "generator": "tools/licenses/sfx_register.py",
            "root": ASSETS_AUDIO_ROOT,
            "total_files": len(reg.files),
            "total_bytes": reg.total_bytes,
            "groups": group_summary(reg),
            "checks": reg.checks,
            "files": [c.__dict__ for c in reg.files],
        }
        args.json.write_text(json.dumps(payload, indent=2, ensure_ascii=False), encoding="utf-8")
        print(f"JSON: {args.json}")
    if args.markdown:
        sys.stdout.write(markdown_section(reg, args.stamp))
    if args.check:
        problems = check_licenses_md(reg)
        if problems:
            print(f"CHECK FAILED: {len(problems)} problemow")
            for p in problems[:50]:
                print("  ", p)
            return 1
        print(f"CHECK OK: {len(reg.files)} plikow audio w game/Assets zgodnych z sekcja LICENSES.md (sciezka+SHA-256)")
    return 0


if __name__ == "__main__":
    sys.exit(main())
