"""Housekeeping for artifacts/ (owner decision s16, 2026-11-12).

- APK: keep the 5 newest nonempty regular build APKs + every build named in HANDOVER.md
  (owner's test APKs); delete other recognized build files and their sidecars. Tracked files are never touched.
- Other artifacts: delete UNTRACKED files older than --days (default 3), except reports and evidence:
  *.md/*.txt/*.json/*.csv/*.xml/*.log, local PNG/JPEG/WAV evidence linked inline from Markdown under
  artifacts/, PNG/JPEG images listed in the latest.json of a map audit, and
  anything under live/, locks/, owner-feedback/, apk/, or a path containing 'pairs', 'gate3', 'sbs',
  'REPORT'.  Paths used by active worktrees are not under artifacts/.

Usage: uv run --project tools/worldgen python scripts/cleanup-artifacts.py [--days 3] [--dry-run]
Exit 1 if any planned removal fails. Files already gone at execution time are reported separately.
"""
import argparse
import json
import os
import re
import stat
import subprocess
import sys
import time
from pathlib import Path
from urllib.parse import unquote, urlsplit

ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "artifacts"
# Suffix order follows build-android.ps1.
APK_STEM = r"kamion-[0-9]+(?:\.[0-9]+)+-[0-9a-f]+(?:-dirty)?(?:-high)?(?:-regions)?(?:-dev)?"
APK_SUFFIX = r"\.apk|(?:\.apk)?\.(?:sha256|content\.json|top\.txt|variants\.txt)"
APK_ARTIFACT = re.compile(rf"({APK_STEM})({APK_SUFFIX})")
HANDOVER_APK = re.compile(rf"(?<![\w-])({APK_STEM})(?:{APK_SUFFIX})?(?![\w/-]|\.[\w.])")
KEEP_EXT = {".md", ".txt", ".json", ".csv", ".xml", ".log", ".ps1", ".py"}
LINKED_IMAGE_EXT = {".png", ".jpg", ".jpeg"}
MARKDOWN_EVIDENCE_EXT = LINKED_IMAGE_EXT | {".wav"}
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


def linked_evidence(report: Path) -> set[Path]:
    links = set()
    for match in INLINE_LINK.finditer(report.read_text(encoding="utf-8-sig", errors="replace")):
        destination = match["angle"] or re.sub(r"\\([()])", r"\1", match["bare"])
        try:
            url = urlsplit(destination)
        except ValueError:
            continue
        path = Path(unquote(url.path))
        if url.scheme or url.netloc or path.anchor or path.suffix.lower() not in MARKDOWN_EVIDENCE_EXT:
            continue
        target = Path(os.path.abspath(report.parent / path))
        if target.is_relative_to(ART):
            links.add(target)
    return links


def latest_audit_images(registry: Path) -> set[Path]:
    try:
        if not registry.resolve().is_relative_to(ART):
            return set()
        manifest = json.loads(registry.read_text(encoding="utf-8"))
    except (OSError, ValueError, RuntimeError):
        return set()
    if not isinstance(manifest, dict):
        return set()

    images = set()
    for field in ("sheets", "thumbnails"):
        entries = manifest.get(field)
        if not isinstance(entries, list):
            continue
        for entry in entries:
            if not isinstance(entry, str):
                continue
            path = Path(entry)
            if path.anchor or path.suffix.lower() not in LINKED_IMAGE_EXT:
                continue
            target = Path(os.path.abspath(registry.parent / path))
            if not target.is_relative_to(ART):
                continue
            try:
                if target.resolve().is_relative_to(ART):
                    images.add(target)
            except (OSError, ValueError, RuntimeError):
                continue
    return images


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
                evidence.update(linked_evidence(p))
            elif f == "latest.json":
                evidence.update(latest_audit_images(p))
            if keep_dir or ext in KEEP_EXT or "REPORT" in f:
                continue
            try:
                st = p.stat()
            except OSError:
                continue
            if st.st_mtime < cutoff and p.relative_to(ROOT).as_posix() not in tr:
                candidates.append((p, st.st_size))
    return evidence, candidates


def apk_retention_plan(tr: set[str], evidence: set[Path]) -> tuple[set[str], list[tuple[Path, int]]]:
    keep = set(HANDOVER_APK.findall((ROOT / "HANDOVER.md").read_text(encoding="utf-8")))
    ranked = []
    artifacts = []
    for path in (ART / "apk").glob("*"):
        match = APK_ARTIFACT.fullmatch(path.name)
        if not match:
            continue
        try:
            info = path.lstat()
        except FileNotFoundError:
            continue
        if not stat.S_ISREG(info.st_mode):
            continue
        stem, suffix = match.groups()
        if suffix == ".apk" and info.st_size > 0:
            ranked.append((info.st_mtime_ns, stem))
        if path.relative_to(ROOT).as_posix() not in tr and path not in evidence:
            artifacts.append((path, stem, info.st_size))

    keep.update(stem for _, stem in sorted(ranked, reverse=True)[:5])
    return keep, [(path, size) for path, stem, size in artifacts if stem not in keep]


def clean_group(label: str, candidates: list[tuple[Path, int]], dry_run: bool) -> int:
    removed = removed_bytes = missing = errors = 0
    if not dry_run:
        for path, size in candidates:
            try:
                path.unlink()
            except FileNotFoundError:
                missing += 1
            except OSError as exc:
                errors += 1
                print(f"Cannot delete {path.relative_to(ROOT)}: {exc.strerror or exc}", file=sys.stderr)
            else:
                removed += 1
                removed_bytes += size

    planned_bytes = sum(size for _, size in candidates)
    print(f"{label}: {len(candidates)} files ({planned_bytes} bytes) planned; "
          f"{removed} files ({removed_bytes} bytes) deleted; {missing} already absent; {errors} errors")
    return errors


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--days", type=float, default=3.0)
    ap.add_argument("--dry-run", action="store_true")
    a = ap.parse_args()
    tr = tracked()
    evidence, candidates = retention_plan(time.time() - a.days * 86400, tr)
    keep, apk_candidates = apk_retention_plan(tr, evidence)
    other_candidates = [(path, size) for path, size in candidates if path not in evidence]

    errors = clean_group("apk", apk_candidates, a.dry_run)
    errors += clean_group("other", other_candidates, a.dry_run)
    print(f"kept apk builds {len(keep)}; {'DRY RUN' if a.dry_run else 'EXECUTED'}")
    return int(errors > 0)


if __name__ == "__main__":
    raise SystemExit(main())
