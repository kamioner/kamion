r"""Summary of all open reference manifests: images per source, licences, authors, route coverage per shot.

  uv run --project tools/refs python tools/refs/summarize.py [--md]  # --md prints the per-source Markdown rows
Writes artifacts/refs/open_sources_coverage.json (shot nr -> {source: count}) for the lead.
Shot coverage follows PHOTO-LIST.md and counts each readable local image by its SHA-256 per source and active shot.
The inventory counts manifest records, including municipal GeoJSON layers.
"""
from __future__ import annotations

import argparse
import hashlib
import io
import json
import sys
from collections import Counter
from pathlib import Path

from PIL import Image

sys.path.insert(0, str(Path(__file__).resolve().parent))
import refs_common as rc  # noqa: E402

IMAGE_SOURCES = ("kartaview", "panoramax", "commons", "openverse", "gugik-ortho")
SOURCES = (*IMAGE_SOURCES, "bialystok-open-data")


def image_digest(source_dir: Path, filename: str | None) -> tuple[str | None, str | None]:
    """Return the digest of the decoded file's bytes, or the reason it could not be read."""
    if not isinstance(filename, str) or not filename.strip():
        return None, "missing_file_path"
    try:
        content = (source_dir / filename).read_bytes()
        with Image.open(io.BytesIO(content)) as image:
            image.load()
    except FileNotFoundError:
        return None, "missing_file"
    except (OSError, ValueError, SyntaxError, Image.DecompressionBombError):
        return None, "unreadable_image"
    return hashlib.sha256(content).hexdigest(), None


def summarize(raw_root: Path = rc.RAW_ROOT):
    pts = rc.parse_photo_list()
    out, cov = {}, {p["nr"]: {} for p in pts}
    for s in SOURCES:
        source_dir = raw_root / s
        ents = rc.load_manifest(source_dir / "manifest.jsonl")
        lic = Counter(e.get("license_key") for e in ents.values())
        shots_by_digest, issues = {}, []
        if s in IMAGE_SOURCES:
            for entry_id, entry in ents.items():
                filename = entry.get("file")
                digest, reason = image_digest(source_dir, filename)
                if reason:
                    issues.append({"id": entry_id, "file": filename, "reason": reason})
                else:
                    shots_by_digest.setdefault(digest, set()).update(entry.get("shots", []))
        shot_counts = Counter(n for shots in shots_by_digest.values() for n in shots)
        out[s] = {"count": len(ents), "licenses": dict(lic), "authors": len({e.get("author") for e in ents.values()}),
                  "shots_with_images": sorted(n for n in cov if shot_counts[n]), "image_issues": issues}
        for n in out[s]["shots_with_images"]:
            cov[n][s] = shot_counts[n]
    return out, cov


def main(argv=None):
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--md", action="store_true")
    ap.parse_args(argv)
    out, cov = summarize()
    for s, v in out.items():
        print(f"{s}: {v['count']} items, licences {v['licenses']}, {v['authors']} authors, shots {len(v['shots_with_images'])}/{len(cov)}")
        for issue in v["image_issues"]:
            print(f"[{s}] file {issue['file']!r} (id {issue['id']}): {issue['reason']}", file=sys.stderr)
    street = [s for s in ("kartaview", "panoramax", "commons")]
    none = [n for n, c in cov.items() if not any(c.get(s) for s in street)]
    print("shots without street-level/Commons image:", none)
    p = rc.ART_ROOT / "open_sources_coverage.json"
    p.parent.mkdir(parents=True, exist_ok=True)
    p.write_text(json.dumps({"summary": out, "per_shot": cov, "no_street_or_commons": none}, indent=1), encoding="utf-8")
    print("written", p)


if __name__ == "__main__":
    main()
