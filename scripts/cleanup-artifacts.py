"""Housekeeping for artifacts/ (owner decision s16, 2026-11-12).

- APK: keep the 5 newest builds + every build named in HANDOVER.md (owner's test APKs); delete the rest
  (apk + .sha256 + .content.json siblings). Tracked files are never touched.
- Other artifacts: delete UNTRACKED files older than --days (default 3), except reports and evidence:
  *.md/*.txt/*.json/*.csv/*.xml/*.log, local PNG/JPEG images linked inline from Markdown under artifacts/, and
  anything under live/, locks/, owner-feedback/, apk/, or a path containing 'pairs', 'gate3', 'sbs',
  'REPORT'.  Paths used by active worktrees are not under artifacts/.

Usage: uv run --project tools/worldgen python scripts/cleanup-artifacts.py [--days 3] [--dry-run]
"""
import argparse
import os
import re
import subprocess
import time
from pathlib import Path
from urllib.parse import unquote, urlsplit

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "artifacts"
STEM = re.compile(r"(kamion-0\.1\.0-[0-9a-f]+(?:-dirty)?)")
KEEP_EXT = {".md", ".txt", ".json", ".csv", ".xml", ".log", ".ps1", ".py"}
LINKED_IMAGE_EXT = {".png", ".jpg", ".jpeg"}
KEEP_TOP = {"live", "locks", "owner-feedback", "apk"}
KEEP_SUB = ("pairs", "gate3", "sbs", "REPORT")
INLINE_LINK = re.compile(
    r"""\[[^\]\r\n]*\]\([ \t]*(?:<(?P<angle>[^<>\r\n]+)>|(?P<bare>(?:\\[()]|[^<>\r\n()])+?))"""
    r"""(?:[ \t]+(?:"[^"\r\n]*"|'[^'\r\n]*'))?[ \t]*\)"""
)


def tracked() -> set[str]:
    out = subprocess.run(
        ["git", "ls-files", "-z", "--", "artifacts"], cwd=ROOT, capture_output=True, check=True
    )
    return {path for path in out.stdout.decode("utf-8", errors="surrogateescape").split("\0") if path}


def linked_images(report: Path) -> set[Path]:
    links = set()
    for match in INLINE_LINK.finditer(report.read_text(encoding="utf-8-sig", errors="replace")):
        destination = match["angle"] or re.sub(r"\\([()])", r"\1", match["bare"])
        try:
            url = urlsplit(destination)
        except ValueError:
            continue
        path = Path(unquote(url.path))
        if url.scheme or url.netloc or path.anchor or path.suffix.lower() not in LINKED_IMAGE_EXT:
            continue
        target = Path(os.path.abspath(report.parent / path))
        if target.is_relative_to(ART):
            links.add(target)
    return links


def retention_plan(cutoff: float, tr: set[str]) -> tuple[set[Path], list[tuple[Path, int]]]:
    evidence = set()
    candidates = []
    for dirpath, _dirs, files in os.walk(ART):
        d = Path(dirpath)
        parts = d.relative_to(ART).parts
        keep_dir = (parts and parts[0] in KEEP_TOP) or any(k in d.as_posix() for k in KEEP_SUB)
        for f in files:
            p = d / f
            ext = p.suffix.lower()
            if ext == ".md":
                evidence.update(linked_images(p))
            if keep_dir or ext in KEEP_EXT or "REPORT" in f:
                continue
            try:
                st = p.stat()
            except OSError:
                continue
            if st.st_mtime < cutoff and p.relative_to(ROOT).as_posix() not in tr:
                candidates.append((p, st.st_size))
    return evidence, candidates


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--days", type=float, default=3.0)
    ap.add_argument("--dry-run", action="store_true")
    a = ap.parse_args()
    tr = tracked()
    evidence, candidates = retention_plan(time.time() - a.days * 86400, tr)

    # APK
    keep = set(STEM.findall((ROOT / "HANDOVER.md").read_text(encoding="utf-8")))
    apks = sorted((ART / "apk").glob("*.apk"), key=lambda p: p.stat().st_mtime, reverse=True)
    keep |= {STEM.match(p.name).group(1) for p in apks[:5] if STEM.match(p.name)}
    apk_n = apk_b = 0
    for p in (ART / "apk").glob("*"):
        m = STEM.match(p.name)
        if not p.is_file() or not m or m.group(1) in keep or p.relative_to(ROOT).as_posix() in tr or p in evidence:
            continue
        apk_b += p.stat().st_size
        apk_n += 1
        if not a.dry_run:
            p.unlink()

    # other artifacts
    n = b = 0
    for p, size in candidates:
        if p in evidence:
            continue
        b += size
        n += 1
        if not a.dry_run:
            try:
                p.unlink()
            except OSError:
                pass
    print(f"apk: {apk_n} files {apk_b / 1e9:.2f} GB; other: {n} files {b / 1e9:.2f} GB; kept apk builds {len(keep)};"
          f" {'DRY RUN' if a.dry_run else 'deleted'}")


if __name__ == "__main__":
    main()
