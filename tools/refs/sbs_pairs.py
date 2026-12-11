"""ADR 0140: SBS review pairs (photo | render, <= 960 px) and a world-freshness preflight.

  preflight  - refuse to render when the Unity-imported world or the derived GLBs are stale against the committed
               world manifest (ADR 0140 found a worktree whose Data/raw/derived still had the pre-0127 16 m portal).
  pairs      - photo | render (or photo | before over photo | after) per SBS camera, attributed (CC BY-SA), <= 960 px.

Light work (PIL on ~42 images); no heavy slot needed. Renders come from scripts/sbs-gate3.ps1 -RenderOnly."""
from __future__ import annotations

import argparse
import hashlib
import io
import json
import re
import sys
from pathlib import Path
from tempfile import TemporaryDirectory

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
REGION = 'bialystok-industrial-c'
MAX_W = 960


def _sha(path: Path, normalise_eol: bool = False) -> str:
    if normalise_eol:
        return hashlib.sha256(path.read_bytes().replace(b'\r\n', b'\n')).hexdigest()
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def preflight(root: Path = ROOT, region: str = REGION) -> list[str]:
    """Return a list of problems (empty = world on disk matches the committed manifest and the Unity import)."""
    problems = []
    manifest_path = root / f'Data/Regions/{region}/generated/world_manifest.json'
    manifest = json.loads(manifest_path.read_text(encoding='utf-8'))
    newest = 0.0
    for chunk in manifest['chunks']:
        f = root / chunk['file']
        if not f.exists():
            problems.append(f'missing derived chunk {chunk["file"]}')
            continue
        stat = f.stat()
        same_size = stat.st_size == chunk['bytes']
        if not same_size:
            problems.append(f'derived chunk {f.name}: {stat.st_size} B on disk, manifest {chunk["bytes"]} B '
                            '(Data/raw/derived is from another build: run build_world or copy the matching derived world)')
        digest = chunk.get('sha256')
        if 'sha256' not in chunk:
            problems.append(f'derived chunk {f.name}: missing SHA-256 in world_manifest')
        elif not isinstance(digest, str) or not re.fullmatch(r'[0-9a-fA-F]{64}', digest):
            problems.append(f'derived chunk {f.name}: invalid SHA-256 in world_manifest (expected 64 hex digits)')
        elif same_size:
            actual = _sha(f)
            if actual != digest.lower():
                problems.append(f'derived chunk {f.name}: SHA-256 on disk {actual}, manifest {digest}')
        newest = max(newest, stat.st_mtime)
    for name, digest in manifest.get('sources_sha256', {}).items():
        if name == 'overrides.yaml':
            f = root / f'Data/Regions/{region}/overrides.yaml'
            if f.exists() and digest not in (_sha(f), _sha(f, True)):
                problems.append('overrides.yaml changed after the committed world build (world_manifest sources_sha256)')
    instances = root / f'game/Assets/_Generated/World/{region}/Instances.asset'
    if not instances.exists():
        problems.append(f'no Unity import: {instances.relative_to(root)} (run scripts/import-region.ps1)')
    elif newest and instances.stat().st_mtime + 1 < newest:
        problems.append('Unity import older than the derived chunks (run scripts/import-region.ps1 -SkipCopy)')
    return problems


def _font(size: int):
    for name in ('arial.ttf', 'DejaVuSans.ttf'):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def _label(im: Image.Image, text: str, font) -> None:
    d = ImageDraw.Draw(im, 'RGBA')
    box = d.textbbox((4, 3), text, font=font)
    d.rectangle((box[0] - 3, box[1] - 2, box[2] + 3, box[3] + 2), fill=(0, 0, 0, 160))
    d.text((4, 3), text, fill=(255, 255, 255, 255), font=font)


def _fit(source: Path | io.BytesIO, w: int, h: int) -> Image.Image:
    with Image.open(source) as image:
        return image.convert('RGB').resize((w, h), Image.LANCZOS)


def _capture_index(directory: Path) -> dict[str, tuple[str | None, str | None]]:
    cameras = {}
    commits = set()
    for path in sorted(directory.glob('capture-*.json')):
        try:
            capture = json.loads(path.read_text(encoding='utf-8-sig'))
            if not isinstance(capture, dict):
                raise ValueError('expected a JSON object')
            ids = capture.get('cameras', [])
            hashes = capture.get('render_sha256', {})
            if not isinstance(ids, list) or not all(isinstance(cam, str) for cam in ids):
                raise ValueError('invalid cameras')
            if not isinstance(hashes, dict):
                raise ValueError('invalid render_sha256')
            sha = capture.get('git_sha')
            if capture.get('status') == 'OK' and isinstance(sha, str) and re.fullmatch(r'[0-9a-f]{40}', sha, re.I):
                sha = sha.lower()
                commits.add(sha)
            else:
                sha = None
            for cam in ids:
                if cam in cameras:
                    raise ValueError(f'duplicate camera capture: {cam}')
                digest = hashes.get(cam)
                if digest is not None and (not isinstance(digest, str) or not re.fullmatch(r'[0-9a-f]{64}', digest, re.I)):
                    raise ValueError(f'invalid PNG SHA-256: {cam}')
                cameras[cam] = (sha, digest)
        except ValueError as exc:
            raise ValueError(f'{path}: {exc}') from exc
    if len(commits) > 1:
        raise ValueError(f'{directory}: mixed render captures: git_sha ({", ".join(sorted(commits))})')
    return cameras


def _render_panel(path: Path, w: int, h: int, label: str, font,
                  captures: dict[str, tuple[str | None, str | None]] | None) -> Image.Image:
    if captures is None:
        panel = _fit(path, w, h)
    else:
        sha, digest = captures.get(path.stem, (None, None))
        png = path.read_bytes()
        if digest is not None:
            actual = hashlib.sha256(png).hexdigest()
            if actual != digest.lower():
                raise ValueError(f'{path}: PNG SHA-256 mismatch (capture {digest}, disk {actual})')
        label += ' ' + (sha[:10] if sha and digest else 'UNVERIFIED')
        panel = _fit(io.BytesIO(png), w, h)
    _label(panel, f'{label} {path.stem}', font)
    return panel


def compose_pairs(renders: Path, out: Path, before: Path | None = None, segment: str | None = None,
                  cameras: list[str] | None = None, label: str = 'render', before_label: str = 'before',
                  width: int = MAX_W, root: Path = ROOT, region: str = REGION) -> list[Path]:
    written, _ = _compose_pairs(renders, out, before, segment, cameras, label, before_label, width, root, region)
    return written


def _compose_pairs(renders: Path, out: Path, before: Path | None, segment: str | None,
                   cameras: list[str] | None, label: str, before_label: str,
                   width: int, root: Path, region: str, capture_labels: bool = False) -> tuple[list[Path], list[str]]:
    if width > MAX_W:
        raise ValueError(f'pair width {width} > {MAX_W}')
    refs = json.loads((root / f'Data/Regions/{region}/sbs_references.json').read_text(encoding='utf-8'))['references']
    captures = _capture_index(renders) if capture_labels else None
    before_captures = _capture_index(before) if capture_labels and before is not None else None
    font = _font(13)
    out.mkdir(parents=True, exist_ok=True)
    half = width // 2
    written, missing = [], []
    # Encode all selected pairs before replacing any published sheet.
    with TemporaryDirectory(prefix='.compose-', dir=out) as directory:
        staging = Path(directory)
        for r in refs:
            cam = r['camera']
            if segment and r.get('segment') != segment:
                continue
            if cameras and not any(c in cam for c in cameras):
                continue
            photo = root / (r.get('comparison_photo') or r['photo'])
            after = renders / f'{cam}.png'
            prior = before / f'{cam}.png' if before else None
            if not photo.exists() or not after.exists() or (prior is not None and not prior.exists()):
                missing.append(cam)
                continue
            h = round(half * r['height'] / r['width'])
            credit = f"{r.get('author', '?')} {r.get('captured_at', '')} {r.get('license', '')} ({r.get('source_id', '')})"
            p = _fit(photo, half, h); _label(p, 'photo ' + credit, font)
            a = _render_panel(after, half, h, label, font, captures)
            rows = [(p, a)]
            if prior is not None:
                b = _render_panel(prior, half, h, before_label, font, before_captures)
                p2 = _fit(photo, half, h)
                rows = [(p, b), (p2, a)]
            sheet = Image.new('RGB', (width, h * len(rows)))
            for i, (left, right) in enumerate(rows):
                sheet.paste(left, (0, i * h)); sheet.paste(right, (half, i * h))
            dest = out / f'{cam}.jpg'
            sheet.save(staging / dest.name, quality=88)
            written.append(dest)
        for sheet in staging.iterdir():
            sheet.replace(out / sheet.name)
    if missing:
        print(f'pairs: {len(missing)} cameras without photo/render: {", ".join(missing)}', file=sys.stderr)
    return written, missing


def main(argv=None) -> int:
    ap = argparse.ArgumentParser(description=__doc__)
    sub = ap.add_subparsers(dest='cmd', required=True)
    sub.add_parser('preflight')
    p = sub.add_parser('pairs')
    p.add_argument('--renders', type=Path, required=True)
    p.add_argument('--output', type=Path, required=True)
    p.add_argument('--before', type=Path)
    p.add_argument('--segment')
    p.add_argument('--cameras', help='comma-separated id substrings')
    p.add_argument('--label', default='render')
    p.add_argument('--before-label', default='before')
    p.add_argument('--capture-labels', action='store_true', help='append the verified capture SHA or UNVERIFIED')
    p.add_argument('--require-all', action='store_true', help='exit 1 unless all selected references have a pair')
    a = ap.parse_args(argv)
    if a.cmd == 'preflight':
        problems = preflight()
        for line in problems:
            print('STALE:', line)
        print('preflight', 'FAIL' if problems else 'OK')
        return 1 if problems else 0
    cams = a.cameras.split(',') if a.cameras else None
    try:
        written, missing = _compose_pairs(a.renders, a.output, a.before, a.segment, cams, a.label, a.before_label,
                                          MAX_W, ROOT, REGION, a.capture_labels)
    except (OSError, ValueError) as exc:
        print(f'pairs: {exc}', file=sys.stderr)
        return 1
    print(f'{len(written)} pairs -> {a.output}')
    if not written or (a.require_all and missing):
        return 1
    return 0


if __name__ == '__main__':
    sys.exit(main())
