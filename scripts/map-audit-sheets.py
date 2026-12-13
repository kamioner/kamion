"""Map audit r9 helpers: 960 px copies, contact sheets, ortho crops and game|ortho|Mapillary montages.

    uv run --project tools/worldgen python scripts/map-audit-sheets.py sheets [--render-dir D] [--prefix au_f_] [--output-dir OUT] [--expect-camera ID ...]
    uv run --project tools/worldgen python scripts/map-audit-sheets.py montage <cam_id> [<cam_id> ...] [--render-dir D] [--output-dir OUT] [--tag BUG-001]
    uv run --project tools/worldgen python scripts/map-audit-sheets.py ortho <cam_id>

Inputs: artifacts/map-audit-r9/cameras/audit_cameras.index.csv (scripts/map-audit-cameras.py), the renders,
Data/raw/derived/<region>/ortho_0p25m.tif (GUGiK ortho 0.25 m, EPSG:2180), Data/raw/mapillary/<region>/manifest.jsonl
(CC BY-SA 4.0, reference only). Data/raw is read from the main checkout when the worktree has none.

Use separate output dirs for each weather, such as artifacts/map-audit-r9/High-clear and
artifacts/map-audit-r9/High-overcast. For sheets, latest.json lists the last successful run
in the output dir (default: artifacts/map-audit-r9). Each run also has its own manifest.json.
Paths to runs, sheets and thumbnails in both manifests are relative to the output dir.
Positional camera IDs apply only to montage and ortho. Sheets rejects them with code 2.
Repeat --expect-camera for each requested camera ID (PNG stem). The expected set must
match all frames selected by --prefix, excluding *_mask.png. Each expected camera
must have distinct native RGB samples or dimensions. A mismatch or duplicate
returns 1 before publishing any output.
Game frames must be structurally valid, fully opaque PNGs. An invalid frame aborts sheets
without publishing a new run, or is skipped in montage while the other cameras are processed.
Grayscale PNG16 samples are rounded to 8 bits for the published JPEGs.
Montage writes JPEGs directly to the output dir (default: artifacts/map-audit-r9/montage)
and returns 1 if a target already exists, preserving the existing file.
Before writing JPEGs, montage checks the native RGB samples and dimensions of valid
game frames for the selected cameras. It reports every camera in a duplicate group,
skips their montages, and returns 1 after processing the remaining cameras.
Montage and ortho reject repeated camera index headers used by the command,
reporting the index path and 1-based column positions before writing any JPEGs.
Montage and ortho skip requested camera IDs missing from the index or listed more
than once. They report the index path and duplicate line numbers, process the
remaining cameras and return 1. Montage also skips unavailable game frames.
Both commands skip cameras with missing, invalid or non-finite numeric fields,
reporting the index path, line and field. Only road montages use lat and lon.
If a selected Mapillary photo is unavailable, the montage includes the game and ortho
panels with a note, continues with the remaining cameras and returns 1.
An unavailable or invalid Mapillary manifest has the same effect on road cameras.
Conflicting records for a photo ID are excluded before matching, with manifest
line numbers reported and exit 1. Affected road cameras get a note, and other
photo IDs remain usable.
Top-down cameras do not need the manifest, and an empty manifest is valid.
Both commands accept kind=rondo_above for a centered north-up ortho and
kind=driver_eye for a heading-up ortho. Invalid kinds are reported and skipped
with exit 1. Legacy indices without kind use the road view.
Ortho panels with partial coverage show a hatched NoData area and its coverage.
Frames with zero ortho coverage are skipped and cause exit 1.
Montage and ortho require RGB8, EPSG:2180 and a north-up grid with square pixels before cropping.
"""
from __future__ import annotations

import argparse
import csv
import hashlib
import json
import math
import re
import sys
from io import BytesIO
from pathlib import Path
from tempfile import TemporaryDirectory
from uuid import uuid4

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

try:
    from png_opacity import has_transparent_pixels, is_16bit_png, native_rgb_signature
    from png_structure import validate_png_chunks
except ModuleNotFoundError:
    from scripts.png_opacity import has_transparent_pixels, is_16bit_png, native_rgb_signature
    from scripts.png_structure import validate_png_chunks

REPO = Path(__file__).resolve().parents[1]
MAIN = Path(r"C:\Users\matma\Documents\Claude\kamion")
REGION = "bialystok-industrial-c"
AUD = REPO / "artifacts/map-audit-r9"
INDEX_FILE = "cameras/audit_cameras.index.csv"
OX, OY = 777995.0, 596223.0


def raw(rel):
    for b in (REPO, MAIN):
        p = b / rel
        if p.exists():
            return p
    return MAIN / rel


def index(command):
    path = AUD / INDEX_FILE
    fields = ("id", "E", "N", "heading_deg", "kind")
    if command == "montage":
        fields += ("lat", "lon")

    by_id = {}
    with path.open(encoding="utf-8-sig", newline="") as f:
        reader = csv.DictReader(f)
        positions = {}
        for column, field in enumerate(reader.fieldnames or (), start=1):
            if field in fields:
                positions.setdefault(field, []).append(column)
        duplicates = {field: columns for field, columns in positions.items() if len(columns) > 1}
        if duplicates:
            for field, columns in duplicates.items():
                locations = ", ".join(map(str, columns))
                print(
                    f'{command}: duplicate header "{field}" in camera index "{path}" '
                    f'at columns {locations}',
                    file=sys.stderr,
                )
            return None

        if "id" not in positions:
            print(f'{command}: missing header "id" in camera index "{path}"', file=sys.stderr)
            return None

        for row in reader:
            by_id.setdefault(row["id"], []).append((reader.line_num, row))
    return by_id


def _is_top_down(camera):
    return camera.get("kind") == "rondo_above"


def _camera_row(command, idx, cid):
    matches = idx.get(cid)
    if matches is None:
        print(f'{command}: unknown camera "{cid}" in index "{AUD / INDEX_FILE}"; camera skipped', file=sys.stderr)
        return None
    if len(matches) > 1:
        lines = ", ".join(str(line) for line, _ in matches)
        print(
            f'{command}: duplicate camera "{cid}" in index "{AUD / INDEX_FILE}" '
            f'at lines {lines}; camera skipped',
            file=sys.stderr,
        )
        return None
    line, row = matches[0]
    kind = row.get("kind")
    if "kind" in row and kind not in ("driver_eye", "rondo_above"):
        print(
            f'{command}: camera "{cid}" in index "{AUD / INDEX_FILE}" at line {line}: '
            f'field "kind" must be driver_eye or rondo_above (got {kind!r}); camera skipped',
            file=sys.stderr,
        )
        return None

    fields = ("E", "N", "heading_deg")
    if command == "montage" and not _is_top_down(row):
        fields += ("lat", "lon")

    camera = row.copy()
    for field in fields:
        raw_value = row.get(field)
        try:
            value = float(raw_value)
        except (TypeError, ValueError):
            value = math.nan
        if not math.isfinite(value):
            print(
                f'{command}: camera "{cid}" in index "{AUD / INDEX_FILE}" at line {line}: '
                f'field "{field}" must be a finite number (got {raw_value!r}); camera skipped',
                file=sys.stderr,
            )
            return None
        camera[field] = value
    return camera


def font(sz):
    try:
        return ImageFont.truetype("arial.ttf", sz)
    except OSError:
        return ImageFont.load_default()


def label(im, text, sz=20, *, y=0, fit=False):
    d = ImageDraw.Draw(im)
    f = font(sz)
    w = d.textlength(text, font=f)
    if fit and w + 10 > im.width:
        f = font(max(1, int(sz * max(1, im.width - 10) / w)))
        w = d.textlength(text, font=f)
    d.rectangle([0, y, w + 10, y + sz + 8], fill=(0, 0, 0))
    d.text((5, y + 3), text, fill=(255, 255, 0), font=f)
    return im


class GameFrameError(Exception):
    def __init__(self, path: Path, reason: str):
        super().__init__(reason)
        self.path = path


def _load_game_frame(path: Path, *, identify_frame=False):
    try:
        with path.open("rb") as stream:
            validate_png_chunks(stream)
            stream.seek(0)
            with Image.open(stream, formats=("PNG",)) as source:
                if has_transparent_pixels(source, stream, path):
                    raise GameFrameError(path, "game frame must be fully opaque (contains transparent pixels)")
                if source.mode == "I;16":
                    # Pillow clips grayscale PNG16 samples during direct RGB conversion.
                    native = np.asarray(source, dtype=np.uint32)
                    gray = ((native + 128) // 257).astype(np.uint8)
                    rgb = Image.fromarray(gray).convert("RGB")
                else:
                    rgb = source.convert("RGB")
                signature = native_rgb_signature(rgb, path, is_16bit_png(stream)) if identify_frame else None
                return rgb, signature
    except (OSError, EOFError, SyntaxError, ValueError, Image.DecompressionBombError) as error:
        raise GameFrameError(path, f"{type(error).__name__}: {error}") from error


class DuplicateFrameError(ValueError):
    def __init__(self, path: Path, first: Path):
        super().__init__(f'identical native RGB and dimensions as camera "{first.stem}": "{first}"')
        self.path = path


def sheets(
    render_dir: Path, prefix: str, cols=2, rows=3, tw=800, *,
    output_dir: Path | None = None, expected_cameras: list[str] | None = None,
) -> int:
    files = sorted(
        p for p in render_dir.glob(f"{prefix}*.png")
        if not p.name.endswith("_mask.png") and p.is_file()
    )
    if expected_cameras is not None:
        expected = set(expected_cameras)
        actual = {p.stem for p in files}
        missing = sorted(expected - actual)
        unexpected = sorted(actual - expected)
        if missing or unexpected:
            print(
                f'sheets: camera IDs differ in "{render_dir}" for prefix {prefix!r}; '
                f'missing: {missing}; unexpected: {unexpected}; no new sheets created',
                file=sys.stderr,
            )
            return 1
    if not files:
        reason = "no matching PNG frames" if render_dir.is_dir() else "render directory not found"
        print(
            f'sheets: {reason} in "{render_dir}" for prefix {prefix!r}; no new sheets created',
            file=sys.stderr,
        )
        return 1

    root = AUD if output_dir is None else output_dir
    runs = root / "runs"
    root.mkdir(parents=True, exist_ok=True)
    run = runs / uuid4().hex

    # Publish finished images before replacing the pointer used by shared-directory readers.
    with TemporaryDirectory(prefix=".staging-", dir=root) as temp_dir:
        staging = Path(temp_dir)
        staged_run = staging / "run"
        try:
            pages = _write_sheets(files, staged_run, cols, rows, tw, require_distinct=expected_cameras is not None)
        except (GameFrameError, DuplicateFrameError) as error:
            print(f'sheets: camera "{error.path.stem}": "{error.path}": {error}; no new sheets created',
                  file=sys.stderr)
            return 1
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
        runs.mkdir(exist_ok=True)
        staged_run.rename(run)
        latest.replace(root / "latest.json")
    print(f"{len(files)} frames -> {len(pages)} sheets and {len(files)} thumbnails in {run}")
    return 0


def _write_sheets(files, run_dir, cols, rows, tw, *, require_distinct):
    out = run_dir / "sheets"
    out.mkdir(parents=True)
    small = run_dir / "renders_960"
    small.mkdir()
    per = cols * rows
    gap = 4
    caption_size = 20
    caption_height = caption_size + 8
    made = []
    seen_frames = {}
    for k in range(0, len(files), per):
        chunk = files[k:k + per]
        ims = []
        for p in chunk:
            thumbnail, signature = _load_game_frame(p, identify_frame=require_distinct)
            if signature is not None:
                first = seen_frames.setdefault(signature, p)
                if first != p:
                    raise DuplicateFrameError(p, first)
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


class OrthoValidationError(ValueError):
    pass


def _read_ortho(bounds):
    global _ORTHO
    import rasterio
    from rasterio.crs import CRS
    from rasterio.enums import ColorInterp
    from rasterio.windows import from_bounds

    if _ORTHO is None:
        path = raw(f"Data/raw/derived/{REGION}/ortho_0p25m.tif")
        dataset = rasterio.open(path)
        expected = CRS.from_epsg(2180)
        actual = dataset.crs
        if actual != expected:
            dataset.close()
            raise OrthoValidationError(f'GeoTIFF "{path}" has CRS {actual or "missing"}; expected {expected}')
        a, b, c, d, e, f = tuple(dataset.transform)[:6]
        if not (all(math.isfinite(value) for value in (a, b, c, d, e, f))
                and a > 0 and a == -e and b == d == 0):
            dataset.close()
            raise OrthoValidationError(
                f'GeoTIFF "{path}" has affine transform (a, b, c, d, e, f) = {(a, b, c, d, e, f)}; '
                'expected a north-up grid with square pixels and no rotation or shear '
                '(a > 0, e = -a, b = d = 0, finite coefficients)'
            )
        dtypes = dataset.dtypes
        colors = dataset.colorinterp
        if dtypes != ("uint8",) * 3 or colors != (ColorInterp.red, ColorInterp.green, ColorInterp.blue):
            dataset.close()
            raise OrthoValidationError(
                f'GeoTIFF "{path}" has band dtypes {dtypes} and color interpretation '
                f'{tuple(color.name for color in colors)}; expected RGB8 (three uint8 bands in RGB order)'
            )
        _ORTHO = dataset
    win = from_bounds(*bounds, _ORTHO.transform)
    bands = [1, 2, 3]
    rgb = _ORTHO.read(bands, window=win, boundless=True, fill_value=0)
    valid = np.all(_ORTHO.read_masks(bands, window=win, boundless=True) != 0, axis=0)
    return Image.fromarray(np.moveaxis(rgb, 0, -1)), Image.fromarray(valid)


def _mark_nodata(im, valid):
    coverage = np.count_nonzero(valid) / (valid.width * valid.height)
    if 0 < coverage < 1:
        y, x = np.ogrid[:im.height, :im.width]
        hatch = Image.fromarray(np.where((x + y) % 16 < 5, 255, 0).astype(np.uint8))
        fill = Image.new("RGB", im.size, (75, 55, 87))
        fill.paste((225, 194, 237), mask=hatch)
        im.paste(fill, mask=valid.point(lambda bit: 255 - bit))
    return coverage


def _rotate_ortho(im, valid, heading, center, box):
    def rotate(layer, resample):
        return layer.rotate(heading, resample=resample, center=center).crop(box)

    panel = rotate(im, Image.BICUBIC)
    panel_valid = rotate(valid, Image.NEAREST)
    if heading % 360 == 0 or valid.getextrema()[0] != 0:
        return panel, panel_valid

    # A bicubic footprint can reach two pixels from the nearest source sample.
    safe = rotate(valid.convert("L").filter(ImageFilter.MinFilter(5)), Image.NEAREST)
    edge = np.asarray(panel_valid, dtype=bool) & (np.asarray(safe) == 0)
    if not edge.any():
        return panel, panel_valid

    # At mask edges, normalize positive bilinear weights over valid samples only.
    # A valid nearest sample guarantees a positive weight.
    weights = np.asarray(valid, dtype=np.float32)
    weight_sum = np.asarray(rotate(Image.fromarray(weights), Image.BILINEAR))[edge]
    rgb = np.array(panel)
    for channel, band in enumerate(im.split()):
        weighted_band = Image.fromarray(np.asarray(band, dtype=np.float32) * weights)
        color_sum = np.asarray(rotate(weighted_band, Image.BILINEAR))[edge]
        rgb[edge, channel] = np.rint(color_sum / weight_sum)
    return Image.fromarray(rgb), panel_valid


def ortho_crop(e, n, heading_deg, ahead=70.0, behind=15.0, half_w=35.0, px_per_m=4.0):
    """Return the rotated image with camera marker and the valid fraction of its final window."""
    r = math.hypot(max(ahead, behind), half_w) + 2
    x, y = e + OX, n + OY
    im, valid = _read_ortho((x - r, y - r, x + r, y + r))
    s = im.width / (2 * r)
    cx, cy = im.width / 2, im.height / 2
    box = (int(cx - half_w * s), int(cy - ahead * s), int(cx + half_w * s), int(cy + behind * s))
    im, valid = _rotate_ortho(im, valid, heading_deg, (cx, cy), box)
    coverage = _mark_nodata(im, valid)
    d = ImageDraw.Draw(im)
    px, py = half_w * s, ahead * s
    d.ellipse([px - 6, py - 6, px + 6, py + 6], outline=(255, 0, 0), width=3)
    d.line([px, py, px, py - 30 * s], fill=(255, 0, 0), width=2)
    for m in (20, 40, 60):
        if m < ahead:
            d.line([px - 8, py - m * s, px + 8, py - m * s], fill=(255, 255, 0), width=2)
    return im, coverage


def ortho_top(e, n, half=45.0):
    x, y = e + OX, n + OY
    im, valid = _read_ortho((x - half * 2.17, y - half, x + half * 2.17, y + half))
    return im, _mark_nodata(im, valid)


def _ortho_for_camera(camera):
    e, n = camera["E"], camera["N"]
    if _is_top_down(camera):
        return ortho_top(e, n)
    return ortho_crop(e, n, camera["heading_deg"])


def _coverage_caption(cmd, cid, coverage):
    if coverage == 0:
        print(f'{cmd}: camera "{cid}" has 0% ortho coverage in "{_ORTHO.name}"; frame skipped', file=sys.stderr)
        return None
    if coverage == 1:
        return "100%"
    percent = 100 * coverage
    if percent < 0.1:
        return "<0.1%"
    if percent > 99.9:
        return ">99.9%"
    return f"{percent:.1f}%"


class MapillaryManifestError(ValueError):
    pass


def _unique_mapillary_object(pairs):
    record = {}
    for key, value in pairs:
        if key in record:
            raise ValueError(f"duplicate key {key!r}")
        record[key] = value
    return record


def _read_mapillary_manifest():
    path = raw(f"Data/raw/mapillary/{REGION}/manifest.jsonl")
    by_id = {}
    invalid_pano_ids = set()
    diagnostics = []
    try:
        with path.open("rb") as source:
            for line_number, line in enumerate(source, 1):
                if not line.strip():
                    continue
                try:
                    record = json.loads(line.decode("utf-8"), object_pairs_hook=_unique_mapillary_object)
                    if not isinstance(record, dict):
                        raise ValueError("expected a JSON object")
                    photo_id = record.get("id")
                    if "is_pano" in record and not isinstance(record["is_pano"], bool):
                        diagnostics.append(
                            f'"{path}" at line {line_number}: Mapillary ID "{photo_id}": '
                            "is_pano must be a JSON boolean"
                        )
                        if type(photo_id) in (str, int):
                            invalid_pano_ids.add(str(photo_id))
                        continue
                    directional = _mapillary_directional(record)
                    if not directional and type(photo_id) not in (str, int):
                        continue
                    if type(photo_id) not in (str, int):
                        raise ValueError("invalid or missing id")
                    record["id"] = str(photo_id)
                    if not directional:
                        by_id.setdefault(record["id"], []).append((line_number, record))
                        continue
                    for field in ("lat", "lon", "compass_angle"):
                        value = record.get(field)
                        if type(value) not in (int, float) or not math.isfinite(value):
                            raise ValueError(f"{field} must be a finite number")
                    if not isinstance(record.get("file"), str) or not record["file"]:
                        raise ValueError("invalid or missing file")
                    for field in ("captured_at", "author"):
                        if field not in record or not isinstance(record[field], (str, type(None))):
                            raise ValueError(f"{field} must be a string or null")
                except json.JSONDecodeError as error:
                    raise MapillaryManifestError(
                        f'"{path}" at line {line_number}, column {error.colno}: {error.msg}'
                    ) from error
                except (ValueError, OverflowError, RecursionError) as error:
                    raise MapillaryManifestError(f'"{path}" at line {line_number}: {error}') from error
                by_id.setdefault(record["id"], []).append((line_number, record))
    except OSError as error:
        raise MapillaryManifestError(f'"{path}": {error.strerror or error}') from error
    references, excluded = [], []
    for photo_id, entries in by_id.items():
        if photo_id in invalid_pano_ids:
            continue
        _, first = entries[0]
        if any(record != first for _, record in entries[1:]):
            lines = ", ".join(str(line_number) for line_number, _ in entries)
            diagnostics.append(f'"{path}": conflicting Mapillary ID "{photo_id}" at lines {lines}')
            excluded.extend(record for _, record in entries if _mapillary_directional(record))
        elif _mapillary_directional(first):
            references.append(first)
    return references, excluded, diagnostics


def _mapillary_directional(record):
    return record.get("compass_angle") is not None and not record.get("is_pano")


def _near_mapillary(records, lat, lon, heading, max_d=40.0, tol=50.0):
    for m in records:
        angle = m["compass_angle"]
        dy = (m["lat"] - lat) * 111320.0
        dx = (m["lon"] - lon) * 111320.0 * math.cos(math.radians(lat))
        d = math.hypot(dx, dy)
        dh = abs((angle - heading + 180) % 360 - 180)
        if d <= max_d and dh <= tol:
            yield d + dh * 0.4, m, d, dh


def mapillary_near(records, lat, lon, heading, max_d=40.0, tol=50.0):
    """Return the best directional match from eligible, deduplicated records."""
    return min(_near_mapillary(records, lat, lon, heading, max_d, tol),
               key=lambda match: (match[0], match[1]["id"]), default=None)


def montage(ids, tag=None, render_dir=None, *, output_dir: Path | None = None) -> int:
    idx = index("montage")
    if idx is None:
        return 1
    out = (AUD / "montage" if output_dir is None else output_dir).resolve()
    out.mkdir(parents=True, exist_ok=True)
    rd = render_dir or (AUD / "renders/High-overcast")
    status = 0
    prepared = []
    frames_by_signature = {}
    for cid in ids:
        r = _camera_row("montage", idx, cid)
        if r is None:
            status = 1
            continue
        frame = rd / f"{cid}.png"
        try:
            game, signature = _load_game_frame(frame, identify_frame=True)
        except GameFrameError as error:
            print(
                f'montage: camera "{cid}": game frame "{frame}" unavailable '
                f'({error}); montage skipped',
                file=sys.stderr,
            )
            status = 1
            continue
        game.thumbnail((960, 960))
        prepared.append((cid, r, game))
        frames_by_signature.setdefault(signature, {})[cid] = frame

    conflicts = sorted(sorted(group.items()) for group in frames_by_signature.values() if len(group) > 1)
    skipped = set()
    for group in conflicts:
        cameras = ", ".join(f'camera "{cid}": "{frame}"' for cid, frame in group)
        print(f"montage: identical native RGB and dimensions for {cameras}; montages skipped", file=sys.stderr)
        skipped.update(cid for cid, _ in group)
        status = 1

    references = None
    excluded = []
    manifest_unavailable = False
    for cid, r, game in prepared:
        if cid in skipped:
            continue
        top = _is_top_down(r)
        try:
            orth, coverage = _ortho_for_camera(r)
        except OrthoValidationError as error:
            print(f"montage: {error}", file=sys.stderr)
            return 1
        coverage_text = _coverage_caption("montage", cid, coverage)
        if coverage_text is None:
            status = 1
            continue
        H = game.height
        orth = orth.resize((round(orth.width * H / orth.height), H))
        orientation = "N w gore" if top else "kierunek jazdy w gore"
        label(orth, f"GUGiK orto 2024 ({orientation})", 14, fit=True)
        if coverage < 1:
            label(orth, f"Pokrycie {coverage_text} | Kreski: brak danych", 14, y=22, fit=True)
        parts = [label(game, f"GRA {cid}", 16), orth]
        cap = ""
        if not top:
            if references is None:
                try:
                    references, excluded, diagnostics = _read_mapillary_manifest()
                    for diagnostic in diagnostics:
                        print(f"montage: {diagnostic}; ignoring this ID", file=sys.stderr)
                        status = 1
                except MapillaryManifestError as error:
                    print(
                        f"montage: Mapillary manifest unavailable: {error}; writing game and ortho panels",
                        file=sys.stderr,
                    )
                    references = []
                    manifest_unavailable = True
                    status = 1
            if manifest_unavailable:
                label(game, "Indeks Mapillary niedostępny", 14, y=24, fit=True)
            location = r["lat"], r["lon"], r["heading_deg"]
            conflict_nearby = next(_near_mapillary(excluded, *location), None) is not None
            if conflict_nearby:
                label(game, "Sprzeczna referencja Mapillary pominięta", 14, y=24, fit=True)
            b = mapillary_near(references, *location)
            if b:
                _, m, d, dh = b
                photo = raw(f"Data/raw/mapillary/{REGION}/{m['file']}")
                try:
                    payload = photo.read_bytes()
                    with Image.open(BytesIO(payload)) as source:
                        mi = source.convert("RGB")
                except (OSError, SyntaxError, ValueError, Image.DecompressionBombError) as error:
                    reason = f"unavailable ({type(error).__name__})"
                else:
                    expected = m.get("sha256")
                    reason = None
                    if "sha256" not in m:
                        reason = "missing SHA-256"
                    elif not isinstance(expected, str) or not re.fullmatch(r"[0-9a-fA-F]{64}", expected):
                        reason = "invalid SHA-256"
                    else:
                        actual = hashlib.sha256(payload).hexdigest()
                        if actual != expected.lower():
                            reason = f"SHA-256 mismatch: expected {expected}, actual {actual}"
                if reason:
                    print(
                        f'montage: camera "{cid}": Mapillary photo "{m["id"]}" ({photo}) '
                        f'{reason}; writing game and ortho panels',
                        file=sys.stderr,
                    )
                    label(game, "Referencja Mapillary niedostępna", 14,
                          y=46 if conflict_nearby else 24, fit=True)
                    status = 1
                else:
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
        print(name.relative_to(REPO) if name.is_relative_to(REPO) else name, f"coverage={coverage_text}", cap)
    return status


def main():
    ap = argparse.ArgumentParser(
        epilog="Use separate --output-dir paths for clear and overcast. "
        "For sheets, latest.json lists the last successful run. "
        "Montage preserves existing JPEGs and reports collisions."
    )
    ap.add_argument("cmd", choices=["sheets", "montage", "ortho"])
    ap.add_argument("ids", nargs="*", help="camera IDs for montage and ortho")
    ap.add_argument("--render-dir")
    ap.add_argument("--prefix", default="au_")
    ap.add_argument(
        "--expect-camera", action="append", metavar="ID",
        help="require an exact set of cameras with distinct frames (repeat for each ID matching --prefix)",
    )
    ap.add_argument("--output-dir", type=Path, help="output directory for sheets or montage")
    ap.add_argument("--tag")
    a = ap.parse_args()
    if a.cmd == "sheets" and a.ids:
        ap.error("sheets does not accept positional camera IDs; use --expect-camera ID for each camera")
    if a.output_dir is not None and a.cmd == "ortho":
        ap.error("--output-dir applies only to sheets and montage")
    if a.expect_camera is not None and a.cmd != "sheets":
        ap.error("--expect-camera applies only to sheets")
    rd = Path(a.render_dir) if a.render_dir else AUD / "renders/High-overcast"
    if a.cmd == "sheets":
        return sheets(rd, a.prefix, output_dir=a.output_dir, expected_cameras=a.expect_camera)
    elif a.cmd == "montage":
        return montage(a.ids, a.tag, rd, output_dir=a.output_dir)
    else:
        idx = index("ortho")
        if idx is None:
            return 1
        status = 0
        for cid in a.ids:
            r = _camera_row("ortho", idx, cid)
            if r is None:
                status = 1
                continue
            try:
                im, coverage = _ortho_for_camera(r)
            except OrthoValidationError as error:
                print(f"ortho: {error}", file=sys.stderr)
                return 1
            coverage_text = _coverage_caption("ortho", cid, coverage)
            if coverage_text is None:
                status = 1
                continue
            if coverage < 1:
                label(im, f"Pokrycie {coverage_text} | Kreski: brak danych", 14, fit=True)
            p = AUD / "ortho" / f"{cid}.jpg"; p.parent.mkdir(parents=True, exist_ok=True); im.save(p, quality=88); print(p)
        return status


if __name__ == "__main__":
    raise SystemExit(main())
