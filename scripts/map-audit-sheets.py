"""Map audit r9 helpers: 960 px copies, contact sheets, ortho crops and game|ortho|Mapillary montages.

    uv run --project tools/worldgen python scripts/map-audit-sheets.py sheets [--render-dir D] [--prefix au_f_] [--output-dir OUT]
    uv run --project tools/worldgen python scripts/map-audit-sheets.py montage <cam_id> [<cam_id> ...] [--render-dir D] [--output-dir OUT] [--tag BUG-001]
    uv run --project tools/worldgen python scripts/map-audit-sheets.py ortho <cam_id>

Inputs: artifacts/map-audit-r9/cameras/audit_cameras.index.csv (scripts/map-audit-cameras.py), the renders,
Data/raw/derived/<region>/ortho_0p25m.tif (GUGiK ortho 0.25 m, EPSG:2180), Data/raw/mapillary/<region>/manifest.jsonl
(CC BY-SA 4.0, reference only). Data/raw is read from the main checkout when the worktree has none.

Use separate output dirs for each weather, such as artifacts/map-audit-r9/High-clear and
artifacts/map-audit-r9/High-overcast. For sheets, latest.json lists the last successful run
in the output dir (default: artifacts/map-audit-r9). Each run also has its own manifest.json.
Paths to runs, sheets and thumbnails in both manifests are relative to the output dir.
Montage writes JPEGs directly to the output dir (default: artifacts/map-audit-r9/montage)
and returns 1 if a target already exists, preserving the existing file.
"""
from __future__ import annotations

import argparse
import csv
import json
import math
import sys
from io import BytesIO
from pathlib import Path
from tempfile import TemporaryDirectory
from uuid import uuid4

import numpy as np
from PIL import Image, ImageDraw, ImageFont

REPO = Path(__file__).resolve().parents[1]
MAIN = Path(r"C:\Users\matma\Documents\Claude\kamion")
REGION = "bialystok-industrial-c"
AUD = REPO / "artifacts/map-audit-r9"
OX, OY = 777995.0, 596223.0


def raw(rel):
    for b in (REPO, MAIN):
        p = b / rel
        if p.exists():
            return p
    return MAIN / rel


def index():
    with open(AUD / "cameras/audit_cameras.index.csv", encoding="utf-8") as f:
        return {r["id"]: r for r in csv.DictReader(f)}


def font(sz):
    try:
        return ImageFont.truetype("arial.ttf", sz)
    except OSError:
        return ImageFont.load_default()


def label(im, text, sz=20):
    d = ImageDraw.Draw(im)
    f = font(sz)
    w = d.textlength(text, font=f)
    d.rectangle([0, 0, w + 10, sz + 8], fill=(0, 0, 0))
    d.text((5, 3), text, fill=(255, 255, 0), font=f)
    return im


def sheets(render_dir: Path, prefix: str, cols=2, rows=3, tw=800, *, output_dir: Path | None = None) -> int:
    files = sorted(
        p for p in render_dir.glob(f"{prefix}*.png")
        if not p.name.endswith("_mask.png") and p.is_file()
    )
    if not files:
        reason = "no matching PNG frames" if render_dir.is_dir() else "render directory not found"
        print(
            f'sheets: {reason} in "{render_dir}" for prefix {prefix!r}; no new sheets created',
            file=sys.stderr,
        )
        return 1

    root = AUD if output_dir is None else output_dir
    runs = root / "runs"
    runs.mkdir(parents=True, exist_ok=True)
    run = runs / uuid4().hex

    # Publish finished images before replacing the pointer used by shared-directory readers.
    with TemporaryDirectory(prefix=".staging-", dir=root) as temp_dir:
        staging = Path(temp_dir)
        staged_run = staging / "run"
        pages = _write_sheets(files, staged_run, cols, rows, tw)
        manifest = {
            "render_dir": str(render_dir.resolve()),
            "prefix": prefix,
            "run": run.relative_to(root).as_posix(),
            "sheets": [(run / "sheets" / page).relative_to(root).as_posix() for page in pages],
            "thumbnails": [(run / "renders_960" / f"{p.stem}.jpg").relative_to(root).as_posix() for p in files],
        }
        data = json.dumps(manifest, indent=2, ensure_ascii=False) + "\n"
        (staged_run / "manifest.json").write_text(data, encoding="utf-8")
        latest = staging / "latest.json"
        latest.write_text(data, encoding="utf-8")
        staged_run.rename(run)
        latest.replace(root / "latest.json")
    print(f"{len(files)} frames -> {len(pages)} sheets and {len(files)} thumbnails in {run}")
    return 0


def _write_sheets(files, run_dir, cols, rows, tw):
    out = run_dir / "sheets"
    out.mkdir(parents=True)
    small = run_dir / "renders_960"
    small.mkdir()
    per = cols * rows
    gap = 4
    caption_size = 20
    caption_height = caption_size + 8
    made = []
    for k in range(0, len(files), per):
        chunk = files[k:k + per]
        ims = []
        for p in chunk:
            with Image.open(p) as source:
                thumbnail = source.convert("RGB")
            thumbnail.thumbnail((960, 960))
            # Use this run's JPEG for the sheet and export it for standalone review.
            with BytesIO() as jpeg:
                thumbnail.save(jpeg, format="JPEG", quality=88)
                (small / f"{p.stem}.jpg").write_bytes(jpeg.getbuffer())
                jpeg.seek(0)
                with Image.open(jpeg) as frame:
                    scale = tw / max(frame.size)
                    size = tuple(max(1, round(dimension * scale)) for dimension in frame.size)
                    im = frame.resize(size)
            ims.append((p.stem, im))

        sheet_rows = [ims[i:i + cols] for i in range(0, len(ims), cols)]
        heights = [caption_height + max(im.height for _, im in row) for row in sheet_rows]
        width = cols * tw + (cols - 1) * gap
        height = sum(heights) + (len(heights) - 1) * gap
        sheet = Image.new("RGB", (width, height), (40, 40, 40))
        y = 0
        for row, row_height in zip(sheet_rows, heights):
            for col, (stem, im) in enumerate(row):
                x = col * (tw + gap)
                caption = Image.new("RGB", (tw, caption_height))
                sheet.paste(label(caption, stem, caption_size), (x, y))
                sheet.paste(im, (x + (tw - im.width) // 2, y + caption_height))
            y += row_height + gap
        name = f"sheet_{chunk[0].stem}__{chunk[-1].stem}.jpg"
        sheet.save(out / name, quality=85)
        made.append(name)
    return made


_ORTHO = None


def ortho_crop(e, n, heading_deg, ahead=70.0, behind=15.0, half_w=35.0, px_per_m=4.0):
    """Ortho window rotated so the travel direction is up; camera = red dot. Returns PIL image."""
    global _ORTHO
    import rasterio
    from rasterio.windows import from_bounds
    if _ORTHO is None:
        _ORTHO = rasterio.open(raw(f"Data/raw/derived/{REGION}/ortho_0p25m.tif"))
    ds = _ORTHO
    r = math.hypot(max(ahead, behind), half_w) + 2
    x, y = e + OX, n + OY
    win = from_bounds(x - r, y - r, x + r, y + r, ds.transform)
    a = ds.read([1, 2, 3], window=win, boundless=True, fill_value=0)
    im = Image.fromarray(np.moveaxis(a, 0, -1).astype(np.uint8))
    s = im.width / (2 * r)
    im = im.rotate(heading_deg, resample=Image.BICUBIC, center=(im.width / 2, im.height / 2))  # CCW by heading -> heading up
    cx, cy = im.width / 2, im.height / 2
    im = im.crop((int(cx - half_w * s), int(cy - ahead * s), int(cx + half_w * s), int(cy + behind * s)))
    d = ImageDraw.Draw(im)
    px, py = half_w * s, ahead * s
    d.ellipse([px - 6, py - 6, px + 6, py + 6], outline=(255, 0, 0), width=3)
    d.line([px, py, px, py - 30 * s], fill=(255, 0, 0), width=2)
    for m in (20, 40, 60):
        if m < ahead:
            d.line([px - 8, py - m * s, px + 8, py - m * s], fill=(255, 255, 0), width=2)
    return im


def ortho_top(e, n, half=45.0):
    global _ORTHO
    import rasterio
    from rasterio.windows import from_bounds
    if _ORTHO is None:
        _ORTHO = rasterio.open(raw(f"Data/raw/derived/{REGION}/ortho_0p25m.tif"))
    x, y = e + OX, n + OY
    a = _ORTHO.read([1, 2, 3], window=from_bounds(x - half * 2.17, y - half, x + half * 2.17, y + half, _ORTHO.transform), boundless=True, fill_value=0)
    return Image.fromarray(np.moveaxis(a, 0, -1).astype(np.uint8))


def mapillary_near(lat, lon, heading, max_d=40.0, tol=50.0):
    """Return the best directional match, excluding photos with unknown headings."""
    best = None
    man = raw(f"Data/raw/mapillary/{REGION}/manifest.jsonl")
    seen = set()
    for line in man.read_text(encoding="utf-8").splitlines():
        if not line.strip():
            continue
        m = json.loads(line)
        angle = m.get("compass_angle")
        if angle is None or m["id"] in seen or m.get("is_pano"):
            continue
        seen.add(m["id"])
        dy = (m["lat"] - lat) * 111320.0
        dx = (m["lon"] - lon) * 111320.0 * math.cos(math.radians(lat))
        d = math.hypot(dx, dy)
        dh = abs((angle - heading + 180) % 360 - 180)
        if d <= max_d and dh <= tol:
            score = d + dh * 0.4
            if best is None or score < best[0]:
                best = (score, m, d, dh)
    return best


def montage(ids, tag=None, render_dir=None, *, output_dir: Path | None = None) -> int:
    idx = index()
    out = (AUD / "montage" if output_dir is None else output_dir).resolve()
    out.mkdir(parents=True, exist_ok=True)
    rd = render_dir or (AUD / "renders/High-overcast")
    for cid in ids:
        r = idx[cid]
        e, n, hd = float(r["E"]), float(r["N"]), float(r["heading_deg"])
        game = Image.open(rd / f"{cid}.png").convert("RGB"); game.thumbnail((960, 960))
        H = game.height
        top = r["kind"] == "rondo_above"
        orth = ortho_top(e, n) if top else ortho_crop(e, n, hd)
        orth = orth.resize((round(orth.width * H / orth.height), H))
        parts = [label(game, f"GRA {cid}", 16), label(orth, "GUGiK orto 2024 (kierunek jazdy w gore)" if not top else "GUGiK orto 2024 (N w gore)", 14)]
        cap = ""
        if not top:
            b = mapillary_near(float(r["lat"]), float(r["lon"]), hd)
            if b:
                _, m, d, dh = b
                mi = Image.open(raw(f"Data/raw/mapillary/{REGION}/{m['file']}")).convert("RGB")
                mi = mi.resize((round(mi.width * H / mi.height), H))
                parts.append(label(mi, f"Mapillary {m['id']} {m['captured_at']} d={d:.0f}m dh={dh:.0f} CC BY-SA {m['author']}", 14))
                cap = f"mapillary={m['id']} ({m['file']}, d={d:.0f} m, dh={dh:.0f} deg)"
        W = sum(p.width for p in parts) + 4 * (len(parts) - 1)
        sheet = Image.new("RGB", (W, H), (30, 30, 30)); x = 0
        for p in parts:
            sheet.paste(p, (x, 0)); x += p.width + 4
        name = out / f"{(tag + '_') if tag else ''}{cid}.jpg"
        try:
            target = name.open("xb")
        except FileExistsError:
            print(f'montage: output already exists: "{name}"; use another --output-dir or --tag', file=sys.stderr)
            return 1
        try:
            with target:
                sheet.save(target, format="JPEG", quality=85)
        except Exception:
            name.unlink()
            raise
        print(name.relative_to(REPO) if name.is_relative_to(REPO) else name, cap)
    return 0


def main():
    ap = argparse.ArgumentParser(
        epilog="Use separate --output-dir paths for clear and overcast. "
        "For sheets, latest.json lists the last successful run. "
        "Montage preserves existing JPEGs and reports collisions."
    )
    ap.add_argument("cmd", choices=["sheets", "montage", "ortho"])
    ap.add_argument("ids", nargs="*")
    ap.add_argument("--render-dir")
    ap.add_argument("--prefix", default="au_")
    ap.add_argument("--output-dir", type=Path, help="output directory for sheets or montage")
    ap.add_argument("--tag")
    a = ap.parse_args()
    if a.output_dir is not None and a.cmd == "ortho":
        ap.error("--output-dir applies only to sheets and montage")
    rd = Path(a.render_dir) if a.render_dir else AUD / "renders/High-overcast"
    if a.cmd == "sheets":
        return sheets(rd, a.prefix, output_dir=a.output_dir)
    elif a.cmd == "montage":
        return montage(a.ids, a.tag, rd, output_dir=a.output_dir)
    else:
        idx = index()
        for cid in a.ids:
            r = idx[cid]
            im = ortho_crop(float(r["E"]), float(r["N"]), float(r["heading_deg"]))
            p = AUD / "ortho" / f"{cid}.jpg"; p.parent.mkdir(parents=True, exist_ok=True); im.save(p, quality=88); print(p)


if __name__ == "__main__":
    raise SystemExit(main())
