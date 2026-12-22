#!/usr/bin/env python
"""Gate 3 evidence report (docs/06 section 5, docs/plan/STAGE-3.md E8).  Tooling only - no visuals are changed here.

Inputs (all produced by scripts/gate3-evidence.ps1):
  <out>/audit_raw.json            Unity export of Game.Editor.VisualQA.Gate3Audit (corridor materials, textures, meshes, ground probes)
  <out>/renders/<Tier>-<light>/   editor renders of every gate3 camera (+ reused control cameras)
  <phone-dir>/**                  phone screencaps (default artifacts/gate3/final/), matched by camera id in the file name
  Data/Regions/<region>/gate3_cameras.json, gate3_reference_map.json
Outputs in <out>: gate3-evidence.json, gate3-evidence.md, sheets/<camera>.png, albedo_histogram.png
Missing or unreadable audit input, including a required albedo map, fails the report.
Render diagnostics and sheets are still generated.

Every threshold below is a WORKING_VALUE (docs/06 asks for a texel-density ADR; there is none yet): they are written here
so a change is a visible diff.  Verdicts are tooling output; the owner decides the gate.
"""
from __future__ import annotations

import argparse
import json
import math
import re
import subprocess
import sys
from contextlib import contextmanager
from decimal import Decimal
from pathlib import Path, PureWindowsPath

import numpy as np
from PIL import Image, ImageDraw, ImageFont

try:
    from png_opacity import alpha_minimum, frame_rgb8, is_16bit_png, native_rgb_signature
    from png_structure import validate_png_chunks
except ModuleNotFoundError:
    from scripts.png_opacity import alpha_minimum, frame_rgb8, is_16bit_png, native_rgb_signature
    from scripts.png_structure import validate_png_chunks

# ---------------------------------------------------------------- thresholds (WORKING_VALUE)
ALBEDO_LO, ALBEDO_HI = 30, 240          # docs/06 section 2: sRGB albedo range (no pure black / pure white)
ALBEDO_FAIL_FRAC, ALBEDO_WARN_FRAC = 0.05, 0.01   # share of texels outside the range per material
TEXEL_BAND = (100.0, 1500.0)            # texels per metre of any corridor material (mean, area weighted)
# Gate3Audit.F exports 0.###. Allow one last-place unit for the accumulated weighted mean.
TEXEL_EXPORT_STEP = Decimal("0.001")
TEXEL_STAT_FIELDS = ("texel_per_m_min", "texel_per_m_mean", "texel_per_m_max")
TEX_MAX_DIM = 2048                      # no world texture larger than this after the Android max-size override
UNCOMPRESSED_BPP, UNCOMPRESSED_MIN_DIM = 24, 256   # a >= 24 bpp texture larger than 256 px on Android = not compressed
# Gate3Audit exports Unity's TextureImporterFormat or GraphicsFormat enum names.
ASTC_BLOCK_SIDES = {"4", "5", "6", "8", "10", "12"}
ASTC_IMPORT_FORMAT = re.compile(r"ASTC_(?:(?:HDR|RGB|RGBA)_)?([0-9]+)x([0-9]+)")
ASTC_GRAPHICS_FORMAT = re.compile(r"(?:RGBA_ASTC_?|ASTC_)([0-9]+)[xX]([0-9]+)_(?:SRGB|UNorm|UFloat)")
# Prototypes whose origin is not at their base on purpose (mounted on a pole / facade / gantry / hanging): a floating
# origin is expected for them.  Everything else must touch the ground (0.30 m) and not be buried (0.60 m).
ELEVATED_BY_DESIGN = re.compile(
    r"^(signal_head|board_|facade_sign|plate_|sign_face|banner|wire|cable|lamp_head|luminaire|mirror_|gantry_|bracket|camera_|clock|flag)", re.I)
# Documented exemptions (each is listed in the report, never silent):
ALBEDO_EXEMPT = re.compile(r"^M_(sign|plate)_|^M_car_plate$|^M_contact_|^M_(booth_|car_|door_|noise_)?glass(_tint)?$", re.I)
# sign/plate faces: retroreflective white and black print by design (M_car_plate added r7);
# M_contact_*: multiplicative contact-shadow patches (ADR 0050), _BaseColor is not albedo;
# glass (M_glass, M_booth_glass, M_car_glass, M_door_glass, M_noise_glass, M_car_glass_tint): transmissive / reflective,
# the opaque-albedo range does not apply (review r7, 6 glass materials). Dark solid materials stay audited.
# Shader-procedural albedo: _BaseColor is white (drain_grate, gate_boom), the real albedo is in the shader / importer.
# Constants (linear) from WorldPBR.shader (_DECAL_GRATE iron) and WorldPbrMaterials.Stripes (boom_red_white).
PROCEDURAL_LINEAR = {
    "M_drain_grate": [(0.035, 0.033, 0.03), (0.07 * 1.25, 0.045 * 1.25, 0.03 * 1.25)],   # cast-iron frame/bars; slots are deliberate near-black holes (0.006) = water below
    "M_gate_boom": [(0.45, 0.025, 0.02), (0.68, 0.68, 0.66)],                              # red / white bands, 0.5 m each
}
LINEAR_BASECOLOR_SHADERS = ("Kamion/World Wire",)   # importer writes the linear value with SetVector, the shader reads it as linear
TEXEL_EXEMPT = re.compile(r"^M_impostor_|^M_marking_white$", re.I)  # impostors: low density by design; road paint: dense tiling, over the upper bound harms nothing (review r7)
VEGETATION = re.compile(r"^(tree|shrub|bush|hedge)_", re.I)   # planted: trunk base may sit below the terrain
VEGETATION_SUNK_OK_M = 1.0
# Frame exposure (r6 W-N10 / section 8 #1): a frame inside geometry or with a black hole is not evidence.
FRAME_P50_MIN = 0.15        # median luma (sRGB Rec.709, 0..1) must be above this
FRAME_DARK_LUMA = 0.03      # a pixel below this luma is "black"
FRAME_DARK_MAX_FRAC = 0.20  # at most this share of black pixels
# Cab interior views (cab-dash ...) are dark by nature: the median rule does not apply, they carry their own criterion
# (r6 L1-r5): at most 8 % of pixels below 3 % luma.
FRAME_INTERIOR = re.compile(r"(^|[ _-])cab-", re.I)
FRAME_INTERIOR_DARK_MAX_FRAC = 0.08
TIER_ORDER = ["Low", "Medium", "High", "Ultra"]
CC_OK = re.compile(r"^(CC0|PD|public domain|domena publiczna)", re.I)

FONT = None

sys.path.insert(0, str(Path(__file__).resolve().parent))
import gate3_meta  # noqa: E402  (APK identity + duplicate frames, shared with gate3-run.ps1)


# ---------------------------------------------------------------- APK identity + unique frames (r7 section 7 / 14 #1)
def discover_apk_info(phone_dir: Path, apk_arg: str | None, repo: Path) -> dict:
    """Which APK do the phone frames come from? --apk wins; else the apkFile/apk.path of the gate3-result*.json found under phone_dir.
    git sha = the sha in the APK name (build HEAD), never `git rev-parse HEAD` now."""
    head = gate3_meta.head_sha(repo)
    if apk_arg:
        m = gate3_meta.apk_meta(apk_arg, repo, head)
        return {"source": "--apk", "apks": [m], "git_sha": m["gitSha"], "warnings": list(m["warnings"]), "conflicts": [],
                "unreadable_results": []}
    files, warnings = {}, []
    unreadable = []
    if phone_dir.exists():
        for rj in sorted(phone_dir.rglob("gate3-result*.json")):
            rel = rj.relative_to(phone_dir).as_posix()
            try:
                r = json.loads(rj.read_text(encoding="utf-8-sig"))
                if not isinstance(r, dict):
                    raise ValueError("expected a JSON object")
            except Exception as exc:
                # GR-L: an unreadable result must not pass silently - it can hide which APK was measured.
                unreadable.append(rel)
                warnings.append(f"{rel}: unreadable gate3-result JSON ({type(exc).__name__}: {exc}); APK identity unknown")
                continue
            # PureWindowsPath splits on both \ and / (results written on Windows, read on Linux CI; ADR 0245)
            name = r.get("apkFile") or PureWindowsPath((r.get("apk") or {}).get("path", "") or "").name
            if not name:
                continue
            result_path = rj.relative_to(phone_dir).as_posix()
            hashes = (r.get("apkSha256"), (r.get("apk") or {}).get("sha256"))
            sha256 = next((h.strip().lower() for h in hashes
                           if isinstance(h, str) and re.fullmatch(r"[a-fA-F0-9]{64}", h.strip())), None)
            identity = files.setdefault(name, {}).setdefault(sha256, {"results": [], "legacy": False})
            identity["results"].append(result_path)
            if not r.get("apkFile"):
                identity["legacy"] = True
            rs = r.get("gitSha")
            nsha = (gate3_meta.parse_apk_name(name) or {}).get("sha")
            if rs and nsha and not nsha.startswith(rs[:len(nsha)]) and not rs.startswith(nsha):
                warnings.append(f"{result_path}: result gitSha {rs[:10]} is not the APK's build sha {nsha} (HEAD at measurement time, not the build)")
    apks, conflicts = [], []
    for name, identities in files.items():
        i = gate3_meta.parse_apk_name(name)
        w = []
        if i is None:
            w.append(f"APK name '{name}' unparseable")
        else:
            if i["dirty"]:
                w.append(f"APK {name} is -dirty: not valid gate evidence")
            if head and not head.startswith(i["sha"]):
                w.append(f"APK {name} was built from {i['sha']}, repo HEAD is {head[:10]}")
        warnings += w
        known_hashes = [sha256 for sha256 in identities if sha256 is not None]
        if len(known_hashes) > 1:
            conflicts.append({"apkFile": name, "sha256": known_hashes})
        for sha256, identity in identities.items():
            identity_warnings = list(w)
            if identity["legacy"]:
                legacy_warning = f"{name}: result has no apkFile (old format) - apk.path was the newest file in artifacts/apk then, not necessarily the installed one"
                identity_warnings.append(legacy_warning)
                if legacy_warning not in warnings:
                    warnings.append(legacy_warning)
            apks.append({"apkFile": name, "apkSha256": sha256, "gitSha": (i or {}).get("sha"), "dirty": (i or {}).get("dirty"),
                         "results": identity["results"], "warnings": identity_warnings})
    if len(files) > 1:
        warnings.append(f"phone frames have {len(files)} different APK names: {', '.join(files)}")
    if not apks:
        warnings.append("no gate3-result*.json with APK info under the phone dir and no --apk: git sha of the phone frames unknown")
    shas = sorted({a["gitSha"] for a in apks if a["gitSha"]})
    return {"source": "gate3-result*.json" if apks else None, "apks": apks, "git_sha": ",".join(shas) if shas else None,
            "warnings": warnings, "conflicts": conflicts, "unreadable_results": unreadable}


def apk_identity_check(apk_info: dict) -> dict:
    """One known SHA-256 per APK file name; every gate3-result*.json under the phone dir must be readable
    (GR-L: an unreadable result used to be skipped silently and the report could pass with unknown identity)."""
    unreadable = apk_info.get("unreadable_results") or []
    return {
        "verdict": "FAIL" if apk_info["conflicts"] or unreadable else "PASS",
        "rule": "one known SHA-256 per APK file name in the phone results; every gate3-result*.json must be readable",
        "conflicts": apk_info["conflicts"],
        "unreadable_results": unreadable,
    }


@contextmanager
def open_evidence_frame(path: Path):
    with path.open("rb") as stream, Image.open(stream) as im:
        # Preserve decoder errors, then check PNG chunks Pillow can skip during load.
        im.load()
        if im.format == "PNG":
            stream.seek(0)
            validate_png_chunks(stream)
        yield stream, im


def check_unique_frames(files: dict[str, Path], read_errors: dict[Path, str] | None = None) -> dict:
    """Group phone frames by native dimensions and decoded RGB samples."""
    if read_errors is None:
        read_errors = {}
    groups: dict[tuple[tuple[int, int], int, bytes], list[str]] = {}
    errors = []
    for label, path in sorted(files.items()):
        if path not in read_errors:
            try:
                with open_evidence_frame(path) as (stream, im):
                    signature = native_rgb_signature(frame_rgb8(im), path, is_16bit_png(stream))
                groups.setdefault(signature, []).append(label)
            except (OSError, EOFError, ValueError, SyntaxError, Image.DecompressionBombError) as exc:
                read_errors[path] = f"{type(exc).__name__}: {exc}"
        if path in read_errors:
            errors.append({"path": label.removeprefix("phone "), "error": read_errors[path]})
    duplicates = [
        {"size": list(size), "rgb_sha256": digest.hex(), "frames": labels}
        for (size, _, digest), labels in groups.items() if len(labels) > 1
    ]
    return {"verdict": "FAIL" if duplicates or errors else "PASS",
            "rule": "all phone frames must be readable and differ in native dimensions or decoded RGB samples",
            "frames_checked": sum(len(labels) for labels in groups.values()),
            "duplicate_groups": len(duplicates), "duplicates": duplicates[:40], "read_errors": errors}


def font(size: int):
    global FONT
    try:
        return ImageFont.truetype("arial.ttf", size)
    except OSError:
        return ImageFont.load_default(size)


def norm(s: str) -> str:
    return s.replace("_", "-").lower()


def srgb_luma(rgb: np.ndarray) -> np.ndarray:
    """Rec.709 luma of sRGB values (0..255), weights applied to the encoded values (what the docs/06 range means)."""
    return rgb[..., 0] * 0.2126 + rgb[..., 1] * 0.7152 + rgb[..., 2] * 0.0722


def valid_albedo_color(color: object) -> bool:
    if not isinstance(color, list) or len(color) != 3:
        return False
    try:
        return all(type(component) in (int, float) and math.isfinite(component) for component in color)
    except OverflowError:
        return False  # An integer outside the float range cannot be measured.


def material_area_error(material: dict) -> dict | None:
    field = "area_m2"
    area = material.get(field)
    if field not in material:
        reason = "missing required field"
    elif type(area) not in (int, float):
        reason = "expected a JSON number"
    else:
        try:
            if math.isfinite(area):
                return None
        except OverflowError:
            pass
        reason = "expected a finite number"
    return {"name": material["name"], "path": material.get("path", ""), "field": field, "reason": reason}


# ---------------------------------------------------------------- checks
def check_albedo(audit: dict, repo: Path, out: Path) -> dict:
    mats = audit["materials"]
    rows, glob_hist, glob_w = [], np.zeros(256), 0.0
    texture_errors, color_errors, area_errors = [], [], []
    # A common scale preserves relative weights and keeps their sum finite.
    weight_scale = 2 ** len(mats).bit_length()
    def enc(x):
        return np.where(x <= 0.0031308, x * 12.92, 1.055 * np.power(np.maximum(x, 1e-9), 1 / 2.4) - 0.055) * 255
    for m in mats:
        if error := material_area_error(m):
            area_errors.append(error)
            continue
        if m["name"] in PROCEDURAL_LINEAR:                     # evaluate the shader's own colours, not the white _BaseColor
            e = enc(np.array(PROCEDURAL_LINEAR[m["name"]]))
            lum = srgb_luma(e)
            ok = bool(lum.min() >= ALBEDO_LO and lum.max() <= ALBEDO_HI)
            rows.append({"name": m["name"], "shader": m["shader"], "textured": False, "procedural": True, "mean_srgb": round(float(lum.mean()), 1),
                         "p1": round(float(lum.min()), 1), "p99": round(float(lum.max()), 1), "outside_frac": 0.0, "status": "PASS" if ok else "FAIL"})
            continue
        color = m.get("base_color_srgb")
        if not valid_albedo_color(color):
            color_errors.append({"name": m["name"], "path": m.get("path", ""), "field": "base_color_srgb",
                                 "reason": "expected an array of three finite JSON numbers"})
            continue
        base = np.array(color, dtype=np.float64)
        if m["shader"] in LINEAR_BASECOLOR_SHADERS:            # stored value is linear: encode (0.11 linear = sRGB 92)
            base = enc(base / 255)
        weight = max(float(m["area_m2"]), 1.0) / weight_scale
        exempt = bool(ALBEDO_EXEMPT.search(m["name"]))
        if m["base_map"]:
            p = repo / "game" / m["base_map"]
            try:
                with Image.open(p) as im:
                    # Measure source texels before any filtering of colour or alpha.
                    a = np.asarray(im.convert("RGBA"))
            except (OSError, ValueError, SyntaxError, Image.DecompressionBombError) as exc:
                if exempt:
                    rows.append({"name": m["name"], "status": "EXEMPT"})
                else:
                    reason = "missing" if isinstance(exc, FileNotFoundError) else "unreadable"
                    texture_errors.append({"name": m["name"], "path": m["base_map"], "reason": reason})
                continue
            keep = a[..., 3] >= 128                      # cutout / decal texels only
            rgb = a[..., :3][keep] * (base / 255.0)
            if rgb.size == 0:
                rows.append({"name": m["name"], "status": "SKIP", "why": "fully transparent"})
                continue
        else:
            rgb = base.reshape(1, 3)
        luma = srgb_luma(rgb)
        outside = float(np.mean((luma < ALBEDO_LO) | (luma > ALBEDO_HI)))
        mean = float(luma.mean())
        p1, p99 = float(np.percentile(luma, 1)), float(np.percentile(luma, 99))
        status = "PASS"
        if exempt:
            status = "EXEMPT"
        elif mean < ALBEDO_LO or mean > ALBEDO_HI or outside > ALBEDO_FAIL_FRAC:
            status = "FAIL"
        elif outside > ALBEDO_WARN_FRAC:
            status = "WARN"
        rows.append({"name": m["name"], "shader": m["shader"], "textured": bool(m["base_map"]), "mean_srgb": round(mean, 1),
                     "p1": round(p1, 1), "p99": round(p99, 1), "outside_frac": round(outside, 4), "status": status})
        h, _ = np.histogram(luma, bins=256, range=(0, 256))
        glob_hist += h / max(1, h.sum()) * weight
        glob_w += weight
    draw_histogram(glob_hist / max(glob_w, 1e-9), out / "albedo_histogram.png")
    fails = [r for r in rows if r["status"] == "FAIL"]
    warns = [r for r in rows if r["status"] == "WARN"]
    return {"verdict": "FAIL" if fails or texture_errors or color_errors or area_errors else "PASS",
            "exempt": [r["name"] for r in rows if r["status"] == "EXEMPT"],
            "exempt_rule": ALBEDO_EXEMPT.pattern,
            "texture_errors": texture_errors,
            "color_errors": color_errors,
            "area_errors": area_errors,
            "rule": f"material albedo (source texel x base colour, sRGB luma) mean inside [{ALBEDO_LO},{ALBEDO_HI}] and <= {ALBEDO_FAIL_FRAC:.0%} of texels outside it (WARN above {ALBEDO_WARN_FRAC:.0%}); source alpha below 128 of 255 ignored",
            "materials_checked": len([r for r in rows if r["status"] not in ("SKIP", "EXEMPT")]), "fail": len(fails), "warn": len(warns),
            "failing": sorted(fails, key=lambda r: -r["outside_frac"])[:25], "warning": sorted(warns, key=lambda r: -r["outside_frac"])[:15],
            "histogram_png": "albedo_histogram.png"}


def draw_histogram(h: np.ndarray, path: Path):
    W, H = 768, 260
    im = Image.new("RGB", (W + 40, H + 50), (24, 24, 24))
    d = ImageDraw.Draw(im)
    mx = h.max() or 1
    for i, v in enumerate(h):
        x = 20 + i * 3
        d.rectangle([x, 10 + H - int(v / mx * H), x + 2, 10 + H], fill=(170, 170, 170) if ALBEDO_LO <= i <= ALBEDO_HI else (200, 70, 60))
    for edge in (ALBEDO_LO, ALBEDO_HI):
        d.line([20 + edge * 3, 10, 20 + edge * 3, 10 + H], fill=(240, 200, 60))
    d.text((20, H + 20), f"corridor albedo, sRGB luma 0..255, area-weighted over materials; yellow = {ALBEDO_LO}..{ALBEDO_HI} (docs/06)", fill=(220, 220, 220), font=font(13))
    im.save(path)


def check_texel(audit: dict) -> dict:
    rows, exempt, coverage_errors, statistic_errors, area_errors = [], [], [], [], []
    for m in audit["materials"]:
        if not m["base_map"]:
            continue
        if TEXEL_EXEMPT.search(m["name"]):
            exempt.append(m["name"])
            continue
        if error := material_area_error(m):
            area_errors.append(error)
            continue
        material = {"name": m["name"], "path": m.get("path", ""), "base_map": m["base_map"]}
        if m["area_m2"] <= 0:
            row = dict(material, reason="no_measurement_area")
            # Gate3Audit exports the shader name but does not export the World PBR UV keywords.
            if m.get("shader") == "Kamion/World Surface":
                row["projection"] = "world_planar"
            elif m.get("shader") == "Kamion/World PBR":
                row["projection"] = "undetermined"
            coverage_errors.append(row)
            continue
        invalid_fields = []
        for field in TEXEL_STAT_FIELDS:
            value = m.get(field)
            if (type(value) not in (int, float) or value < 0
                    or (type(value) is float and not math.isfinite(value))):
                invalid_fields.append(field)
        if invalid_fields:
            statistic_errors.append(dict(material, fields=invalid_fields, reason="expected finite nonnegative JSON numbers"))
            continue
        minimum, mean, maximum = (m[field] for field in TEXEL_STAT_FIELDS)
        if (minimum > maximum
                or (minimum > mean and Decimal(str(minimum)) - Decimal(str(mean)) > TEXEL_EXPORT_STEP)
                or (mean > maximum and Decimal(str(mean)) - Decimal(str(maximum)) > TEXEL_EXPORT_STEP)):
            statistic_errors.append(dict(material, fields=list(TEXEL_STAT_FIELDS),
                                         reason="expected min <= mean <= max within exporter precision",
                                         min=minimum, mean=mean, max=maximum))
            continue
        rows.append({"name": m["name"], "mean": round(mean, 1), "min": round(minimum, 1), "max": round(maximum, 1),
                     "area_m2": round(m["area_m2"], 1), "status": "PASS" if TEXEL_BAND[0] <= mean <= TEXEL_BAND[1] else "FAIL"})
    fails = [r for r in rows if r["status"] == "FAIL"]
    fail_count = len(fails) + len(coverage_errors) + len(statistic_errors) + len(area_errors)
    return {"verdict": "FAIL" if fail_count else "PASS",
            "rule": f"each non-exempt corridor material with a base map requires a measurement area, finite nonnegative min/mean/max in order (mean tolerance: {TEXEL_EXPORT_STEP} texels/m), and an area-weighted mean inside {TEXEL_BAND} texels/m (WORKING_VALUE; mesh UV area, material tiling and base map size)",
            "materials_measured": len(rows), "fail": fail_count, "range_failures": len(fails),
            "coverage_errors": coverage_errors, "statistic_errors": statistic_errors, "area_errors": area_errors,
            "exempt": exempt, "exempt_rule": TEXEL_EXEMPT.pattern,
            "failing": sorted(fails, key=lambda r: r["mean"])[:25],
            "all": sorted(rows, key=lambda r: -r["area_m2"])[:40],
            "untextured_materials": len([m for m in audit["materials"] if not m["base_map"]])}


def texture_bpp(fmt: object) -> tuple[float | None, str | None]:
    if not isinstance(fmt, str):
        return None, "expected a format string"
    if "ASTC" in fmt.upper():
        name = fmt[len("Automatic("):-1] if fmt.startswith("Automatic(") and fmt.endswith(")") else fmt
        block = ASTC_IMPORT_FORMAT.fullmatch(name) or ASTC_GRAPHICS_FORMAT.fullmatch(name)
        if block is None:
            return None, "expected a Unity ASTC format with a complete block size"
        width, height = block.groups()
        if width != height or width not in ASTC_BLOCK_SIDES:
            return None, "unsupported Unity ASTC block size (expected 4x4, 5x5, 6x6, 8x8, 10x10 or 12x12)"
        return 128.0 / int(width)**2, None
    if re.search(r"ETC2_RGB$|DXT1|ETC_RGB4", fmt):
        return 4, None
    if re.search(r"ETC2_RGBA8|DXT5|BC7", fmt):
        return 8, None
    return 32, None


def check_texture_budget(audit: dict) -> dict:
    tex = audit["textures"]
    path_indices = {}
    for index, texture in enumerate(tex):
        path_indices.setdefault(texture["path"], []).append(index)
    duplicate_paths = {path: indices for path, indices in path_indices.items() if len(indices) > 1}
    missing_base_maps = [
        {"name": m["name"], "path": m["base_map"]}
        for m in audit["materials"]
        if m["base_map"] and m["base_map"] not in path_indices
    ]
    valid_sizes = []
    big = []
    raw = []
    texture_byte_errors = []
    texture_dimension_errors = []
    texture_format_errors = []
    for index, texture in enumerate(tex):
        fmt = texture.get("format")
        bpp, format_error = texture_bpp(fmt)
        if format_error:
            texture_format_errors.append({"index": index, "path": texture["path"],
                                          "format": fmt, "reason": format_error})

        error_count = len(texture_dimension_errors)
        for field in ("eff_w", "eff_h"):
            dimension = texture.get(field)
            if type(dimension) is not int or dimension <= 0:
                texture_dimension_errors.append({"index": index, "path": texture["path"],
                                                 "field": field, "reason": "expected a positive integer"})
        size_label = "invalid dimensions"
        if len(texture_dimension_errors) == error_count:
            size_label = f"{texture['eff_w']}x{texture['eff_h']}"
            max_dim = max(texture["eff_w"], texture["eff_h"])
            if max_dim > TEX_MAX_DIM:
                big.append({"path": texture["path"], "size": size_label})
            if bpp is not None and bpp >= UNCOMPRESSED_BPP and max_dim > UNCOMPRESSED_MIN_DIM:
                raw.append({"path": texture["path"], "format": fmt, "size": size_label})

        size = texture.get("est_android_bytes")
        # Gate3Audit exports a C# long. JSON booleans are not byte counts.
        if type(size) is int and 0 <= size < 2**63:
            if texture["path"] not in duplicate_paths:
                valid_sizes.append((texture, size_label))
        else:
            texture_byte_errors.append({"index": index, "path": texture["path"],
                                        "field": "est_android_bytes", "reason": "expected a nonnegative Int64"})
    total = sum(t["est_android_bytes"] for t, _ in valid_sizes) / 1e6
    tier_errors = []
    tier_indices = {name: [] for name in TIER_ORDER}
    budgets = {}
    for index, entry in enumerate(audit["tiers"]):
        if not isinstance(entry, dict):
            tier_errors.append(f"tiers[{index}]: expected an object")
            continue
        name = entry.get("name")
        if not isinstance(name, str) or name not in tier_indices:
            tier_errors.append(f"tiers[{index}]: unknown or missing tier name {name!r}")
            continue
        tier_indices[name].append(index)
        limit = entry.get("budgetTextureMB")
        if (type(limit) not in (int, float) or limit <= 0
                or (isinstance(limit, float) and not math.isfinite(limit))):
            tier_errors.append(f"tiers[{index}] ({name}): budgetTextureMB must be a positive finite number")
        else:
            budgets[name] = limit

    per_tier = []
    for name, indices in tier_indices.items():
        if not indices:
            tier_errors.append(f"Missing tier: {name}")
        elif len(indices) > 1:
            entries = ", ".join(f"tiers[{index}]" for index in indices)
            tier_errors.append(f"Duplicate tier {name}: {entries}")
        elif name in budgets:
            limit = budgets[name]
            per_tier.append({"tier": name, "budget_mb": limit, "corridor_textures_mb": round(total, 1),
                             "status": "FAIL" if duplicate_paths or total > limit else "PASS"})
    top = sorted(valid_sizes, key=lambda entry: -entry[0]["est_android_bytes"])[:12]
    bad = (duplicate_paths or missing_base_maps or texture_byte_errors or texture_dimension_errors or texture_format_errors or tier_errors or
           any(r["status"] == "FAIL" for r in per_tier) or big or raw)
    return {"verdict": "FAIL" if bad else "PASS",
            "rule": "one positive finite budgetTextureMB per QualityProfile.asset tier (Low, Medium, High, Ultra); "
                    "every nonempty material base-map path must be present in the texture inventory; "
                    "each texture inventory path must occur once; "
                    "every est_android_bytes value must be a nonnegative Int64; "
                    "eff_w and eff_h must be positive JSON integers; "
                    "ASTC formats must name a block size supported by Unity; "
                    "unique textures of corridor materials, estimated Android memory (importer max size and format, mips) vs each tier's budget (the same world texture set serves every tier); no texture above "
                    f"{TEX_MAX_DIM} px; no uncompressed texture above {UNCOMPRESSED_MIN_DIM} px. Scope: corridor only, not the whole region and not the truck",
            "textures": len(tex), "estimated_mb": round(total, 1), "per_tier": per_tier, "tier_errors": tier_errors,
            "estimated_mb_complete": not (duplicate_paths or missing_base_maps or texture_byte_errors),
            "duplicate_texture_paths": [{"path": path, "indices": indices} for path, indices in duplicate_paths.items()],
            "missing_base_maps": missing_base_maps, "texture_byte_errors": texture_byte_errors,
            "texture_dimension_errors": texture_dimension_errors,
            "texture_format_errors": texture_format_errors,
            "over_max_dim": big,
            "uncompressed_large": raw[:20], "uncompressed_large_count": len(raw),
            "largest": [{"path": t["path"], "size": size_label, "format": t.get("format"),
                         "mb": round(t["est_android_bytes"] / 1e6, 2)} for t, size_label in top]}


def check_meshes(audit: dict) -> dict:
    s = audit["mesh_summary"]
    checked = s.get("checked")
    coverage_error = None
    if type(checked) is not int or checked <= 0:
        coverage_error = "No mesh audit coverage: mesh_summary.checked must be a positive integer."
    missing_uv0 = s.get("missing_uv0")
    missing_uv0_error = None
    if "missing_uv0" not in s:
        missing_uv0_error = "mesh_summary.missing_uv0: required field is missing"
    elif type(missing_uv0) is not int:
        missing_uv0_error = "mesh_summary.missing_uv0: must be a JSON integer"
    elif coverage_error is None and not 0 <= missing_uv0 <= checked:
        missing_uv0_error = f"mesh_summary.missing_uv0: must be between 0 and mesh_summary.checked ({checked})"
    probs = audit["meshes"]
    hard = [m for m in probs if (not m["has_normals"]) or m["nan_vertices"] > 0 or m.get("textured_without_uv0")]
    soft = [m for m in probs if not m["has_uv0"] and not m.get("textured_without_uv0")]
    # Each summary counter counts affected meshes, including meshes missing from the detail list.
    detail_counts = {
        "missing_normals": sum(not m["has_normals"] for m in hard),
        "nan": sum(m["nan_vertices"] > 0 for m in hard),
    }
    missing_detail_rows = {
        field: s[field] - count for field, count in detail_counts.items() if s[field] > count
    }
    bad = (coverage_error or missing_uv0_error or hard or s["unreadable_by_api"]
           or s["missing_normals"] > 0 or s["nan"] > 0)
    return {"verdict": "FAIL" if bad else "PASS",
            "rule": "Meshes used in the corridor (scene renderers, prop/tree LODs, HLOD) require normals and no NaN vertices. "
                    "Positive summary counts for either defect fail the check. UV0 is required wherever a material with a "
                    "base map uses the mesh. Meshes without UV0 that only carry flat-colour materials are listed as notes. "
                    "mesh_summary.missing_uv0 must be a JSON integer between zero and mesh_summary.checked.",
            "meshes_checked": checked, "coverage_error": coverage_error,
            "missing_normals": s["missing_normals"], "nan": s["nan"],
            "missing_uv0_total": missing_uv0 if missing_uv0_error is None else None,
            "missing_uv0_error": missing_uv0_error,
            "missing_detail_rows": missing_detail_rows,
            "failing": hard[:25], "note_flat_colour_without_uv0": [m["name"] for m in soft][:25], "note_flat_colour_without_uv0_count": len(soft)}


def ground_defect_count_errors(record, fields, path) -> dict:
    errors = {}
    for field in fields:
        value = record.get(field)
        if type(value) is not int or value < 0:
            errors[f"{path}.{field}"] = {"value": value} if field in record else {}
    return errors


def check_ground(audit: dict) -> dict:
    g = audit["ground_check"]
    rows = audit.get("prototype_ground", [])
    renderer_errors = ground_defect_count_errors(g, ("renderers_floating", "renderers_sunk"), "ground_check")
    instance_errors = ground_defect_count_errors(g, ("instances_floating", "instances_sunk"), "ground_check")
    for index, row in enumerate(rows):
        errors = ground_defect_count_errors(row, ("floating", "sunk"), f"prototype_ground[{index}]")
        for error in errors.values():
            if isinstance(row.get("name"), str) and row["name"]:
                error["prototype"] = row["name"]
        instance_errors.update(errors)

    defect_count_errors = {**renderer_errors, **instance_errors}
    instance_count_mismatches = {}
    if not instance_errors:
        for kind in ("floating", "sunk"):
            counter = f"instances_{kind}"
            prototype_sum = sum(row[kind] for row in rows)
            if prototype_sum != g[counter]:
                instance_count_mismatches[counter] = {
                    "audit_total": g[counter], "prototype_sum": prototype_sum,
                    "difference": prototype_sum - g[counter],
                }
    probe_count_errors, ground_hits = {}, {}
    uncovered_groups = []
    for group, attempts_field, misses_field in (
        ("renderers", "renderers_checked", "renderers_no_ground"),
        ("instances", "instances_probed", "instances_no_ground"),
    ):
        fields = (attempts_field, misses_field)
        attempts, misses = (g.get(field) for field in fields)
        invalid = [field for field in fields if type(g.get(field)) is not int or g[field] < 0]
        if invalid:
            reason = ", ".join(invalid) + " must be present as nonnegative JSON integers"
        elif misses > attempts:
            reason = f"{misses_field} exceeds {attempts_field}"
        else:
            ground_hits[group] = attempts - misses
            if attempts > 0 and ground_hits[group] == 0:
                uncovered_groups.append(group)
            continue
        probe_count_errors[group] = {"reason": reason, "counts": {field: g[field] for field in fields if field in g}}
    instance_hits = ground_hits.get("instances")
    instance_defect_count_error = None
    # Gate3Audit classifies each instance at most once, after a ground hit.
    if (instance_hits is not None and not instance_errors
            and g["instances_floating"] + g["instances_sunk"] > instance_hits):
        instance_defect_count_error = {
            "instances_floating": g["instances_floating"], "instances_sunk": g["instances_sunk"],
            "instances_probed": g["instances_probed"], "instances_no_ground": g["instances_no_ground"],
            "instances_ground_hits": instance_hits,
        }
    bad_protos, exempt = [], []
    if instance_hits is not None and not (instance_errors or instance_count_mismatches or instance_defect_count_error):
        for r in rows:
            if r["floating"] + r["sunk"] == 0:
                continue
            mounted = ELEVATED_BY_DESIGN.search(r["name"]) and r["sunk"] == 0
            planted = VEGETATION.search(r["name"]) and r["floating"] == 0 and r.get("max_sunk_depth_m", 99) <= VEGETATION_SUNK_OK_M
            (exempt if mounted or planted else bad_protos).append(r)
    ren_bad = [o for o in audit["offenders"] if o["kind"].startswith("renderer_")]
    exempt_names = {r["name"] for r in exempt}
    inst_bad = [o for o in audit["offenders"] if o["kind"].startswith("instance_") and o["name"] not in exempt_names]
    # The audit shares a capped example list between renderers and instances.
    renderer_placement_failed = not renderer_errors and (g["renderers_floating"] > 0 or g["renderers_sunk"] > 0)
    fail = bool(defect_count_errors or instance_count_mismatches or instance_defect_count_error or bad_protos
                or renderer_placement_failed or probe_count_errors or uncovered_groups)
    return {"verdict": "FAIL" if fail else "PASS",
            "rule": "ground = terrain + road-surface colliders (cooked like the player does); floating = lowest point > 0.30 m above the surface below it (renderers: no probe of 5 touches); sunk = ground above the lowest point by > 0.60 m with nothing below. "
                    "All placement counts in ground_check and prototype_ground must be nonnegative JSON integers. "
                    "Before exemptions, instance defect totals must match the full prototype list, "
                    "and the sum of floating and sunk instances must not exceed the number of instance ground hits. "
                    "Exempt: prototypes mounted by design (" + ELEVATED_BY_DESIGN.pattern + f") from 'floating'; planted vegetation sunk <= {VEGETATION_SUNK_OK_M} m. Chunk-wide merged meshes (> 60 m) cannot be tested per building and are skipped. "
                    "Renderer placement uses the full audit counts. The audit caps the shared list of examples. "
                    "Probe attempts and misses must be nonnegative JSON integers, with misses no greater than attempts. "
                    "Coverage fails if any sampled group (renderers or instances) has zero ground hits.",
            "renderers_merged_skipped": g.get("renderers_merged_skipped", 0),
            "probe": g.get("probe"), "renderers_checked": g.get("renderers_checked"), "renderers_floating": g.get("renderers_floating"), "renderers_sunk": g.get("renderers_sunk"),
            "renderers_no_ground": g.get("renderers_no_ground"), "instances_probed": g.get("instances_probed"), "instances_floating": g.get("instances_floating"),
            "instances_sunk": g.get("instances_sunk"), "instances_no_ground": g.get("instances_no_ground"),
            "instances_ground_hits": instance_hits, "probe_count_errors": probe_count_errors,
            "defect_count_errors": defect_count_errors, "instance_defect_count_error": instance_defect_count_error,
            "uncovered_groups": uncovered_groups, "instance_count_mismatches": instance_count_mismatches,
            "failing_prototypes": bad_protos[:25], "exempt_prototypes": [{"name": r["name"], "floating": r["floating"], "sunk": r["sunk"], "max_above_m": r["max_bottom_above_ground_m"], "max_sunk_m": r.get("max_sunk_depth_m", 0)} for r in exempt][:40],
            "failing_renderers": ren_bad[:25], "failing_instance_examples": inst_bad[:15]}


# ---------------------------------------------------------------- frame exposure (W-N10)
def frame_exposure(im, interior: bool = False) -> dict:
    """p50 luma and share of pixels < FRAME_DARK_LUMA of one frame (PIL image or HxWx3/4 array, sRGB 0..255)."""
    a = np.asarray(frame_rgb8(im) if isinstance(im, Image.Image) else im, dtype=np.float64)[..., :3]
    y = srgb_luma(a) / 255.0
    p50 = float(np.median(y))
    dark = float(np.mean(y < FRAME_DARK_LUMA))
    if interior:
        ok = dark <= FRAME_INTERIOR_DARK_MAX_FRAC
    else:
        ok = p50 > FRAME_P50_MIN and dark <= FRAME_DARK_MAX_FRAC
    return {"p50": round(p50, 4), "dark_frac": round(dark, 4), "ok": bool(ok), "interior": interior}


def check_frame_exposure(files: dict, read_errors: dict | None = None, *, phone_cameras: dict | None = None) -> dict:
    """files: label -> Path of a png/jpg frame. FAIL when any frame has p50 <= 15 % or > 20 % of pixels < 3 % luma."""
    read_errors = read_errors or {}
    phone_cameras = phone_cameras or {}
    rows, bad = [], []
    for label, f in sorted(files.items()):
        if f in read_errors:
            r = {"p50": None, "dark_frac": None, "ok": False, "error": read_errors[f]}
        else:
            try:
                with open_evidence_frame(f) as (_, im):
                    # Phone subdirectories identify captures but do not describe the camera.
                    camera_label = label.rsplit("/", 1)[-1] if label.startswith("phone ") else norm(label)
                    r = frame_exposure(im, interior=bool(FRAME_INTERIOR.search(camera_label)))
            except Exception as e:  # unreadable frame is a failure, never silently skipped
                r = {"p50": None, "dark_frac": None, "ok": False, "error": f"{type(e).__name__}: {e}"}
        if "error" in r and label.startswith("phone "):
            r["relative_path"] = label.removeprefix("phone ")
            r["cameras"] = phone_cameras.get(f, [])
        r["frame"] = label
        r["path"] = str(f)
        rows.append(r)
        if not r["ok"]:
            bad.append(r)
    return {"verdict": "PASS" if rows and not bad else "FAIL",
            "rule": f"every editor render and phone frame: p50 luma > {FRAME_P50_MIN:.0%} and <= {FRAME_DARK_MAX_FRAC:.0%} of pixels below {FRAME_DARK_LUMA:.0%} luma (camera inside geometry / black hole = FAIL; r6 W-N10); cab-* interior frames: only <= {FRAME_INTERIOR_DARK_MAX_FRAC:.0%} of pixels below {FRAME_DARK_LUMA:.0%} luma (r6 L1-r5)",
            "frames_checked": len(rows), "failing_count": len(bad), "failing": bad[:60],
            "worst_p50": sorted(rows, key=lambda r: (r["p50"] is None, r["p50"] if r["p50"] is not None else 0))[:5]}


# ---------------------------------------------------------------- sheets
def collect_editor_renders(out: Path, cams, tiers, lights):
    """Match one PNG to each required camera in each requested render directory."""
    camera_ids = {}
    for camera in cams:
        camera_ids.setdefault(norm(camera), []).append(camera)
    camera_id_collisions = [ids for ids in camera_ids.values() if len(ids) > 1]
    combinations = dict.fromkeys((tier, light) for tier in tiers for light in lights)
    render_root = out / "renders"
    renders, missing, extras, collisions = {}, [], [], []
    for tier, light in combinations:
        folder = render_root / f"{tier}-{light}"
        files = {}
        for path in sorted(folder.glob("*.png"), key=lambda path: path.name):
            if path.is_file():
                files.setdefault(norm(path.stem), []).append(path)
        for camera, ids in camera_ids.items():
            paths = files.pop(camera, [])
            label = f"{ids[0]}:{tier}-{light}"
            if not paths:
                missing.append(label)
            elif len(paths) > 1:
                collisions.append({"key": label, "files": [p.relative_to(render_root).as_posix() for p in paths]})
            elif len(ids) == 1:
                renders.setdefault(camera, {})[(tier, light)] = paths[0]
        extras.extend(p.relative_to(render_root).as_posix() for paths in files.values() for p in paths)

    expected = len(camera_ids) * len(combinations)
    return renders, {
        "verdict": "PASS" if expected and not (missing or collisions or camera_id_collisions) else "FAIL",
        "rule": "one unambiguous render for every required camera x tier x lighting",
        "expected": expected,
        "rendered": sum(len(matches) for matches in renders.values()),
        "missing": missing,
        "extras": extras,
        "collisions": collisions,
        "camera_id_collisions": camera_id_collisions,
    }


def check_unique_editor_frames(cams, renders, signatures, render_root: Path) -> dict:
    """Find frame reuse across cameras within a tier, including across lightings."""
    groups = {}
    tier_groups = {}
    for camera in cams:
        for (tier, light), path in renders.get(norm(camera), {}).items():
            if path in signatures:
                signature = signatures[path]
                frame = {
                    "camera": camera, "path": path.relative_to(render_root).as_posix(),
                }
                groups.setdefault((tier, light, signature), []).append(frame)
                tier_groups.setdefault((tier, signature), []).append(dict(frame, lighting=light))
    duplicates = [
        {"tier": tier, "lighting": light, "size": list(size), "frames": frames}
        for (tier, light, (size, _, _)), frames in groups.items() if len(frames) > 1
    ]
    # A group spanning multiple cameras and lightings contains at least one pair
    # differing on both axes. Single-camera weather copies are reported separately.
    cross_lighting_duplicates = [
        {"tier": tier, "size": list(size), "frames": frames}
        for (tier, (size, _, _)), frames in tier_groups.items()
        if len({frame["camera"] for frame in frames}) > 1
        and len({frame["lighting"] for frame in frames}) > 1
    ]
    return {
        "verdict": "FAIL" if duplicates or cross_lighting_duplicates else "PASS",
        "rule": "different required cameras must have different frames within each tier "
                "(native dimensions and RGB samples)",
        "frames_checked": len(signatures),
        "duplicates": duplicates,
        "cross_lighting_duplicates": cross_lighting_duplicates,
    }


def check_editor_weather_pairs(cams, renders, tiers, render_root: Path, signatures) -> dict:
    """Require matching native dimensions before comparing clear/overcast RGB pixels."""
    pairs_checked = 0
    duplicates = []
    dimension_mismatches = []
    for camera in cams:
        matches = renders.get(norm(camera), {})
        for tier in dict.fromkeys(tiers):
            clear = matches.get((tier, "clear"))
            overcast = matches.get((tier, "overcast"))
            if clear not in signatures or overcast not in signatures:
                continue
            pair = {
                "camera": camera,
                "tier": tier,
                "clear": clear.relative_to(render_root).as_posix(),
                "overcast": overcast.relative_to(render_root).as_posix(),
            }
            clear_signature = signatures[clear]
            overcast_signature = signatures[overcast]
            clear_size = clear_signature[0]
            overcast_size = overcast_signature[0]
            if clear_size != overcast_size:
                dimension_mismatches.append(dict(pair, clear_size=list(clear_size),
                                                 overcast_size=list(overcast_size)))
                continue
            pairs_checked += 1
            if clear_signature == overcast_signature:
                duplicates.append(pair)
    return {
        "verdict": "FAIL" if dimension_mismatches or duplicates else "PASS",
        "rule": "clear and overcast must have matching native dimensions and different RGB samples "
                "for the same camera and tier",
        "pairs_checked": pairs_checked,
        "duplicates": duplicates,
        "dimension_mismatches": dimension_mismatches,
    }


def find_phone(phone_dir: Path, cam_id: str):
    if not phone_dir.exists():
        return []
    n = norm(cam_id)
    # the id may be preceded by a device/tier prefix (a16_low_<id>.png, s24_high_<id>.png) and followed by a suffix (_<lighting>, _1024)
    pat = re.compile(r"(^|-)" + re.escape(n) + r"($|-)")
    hits = [f for f in sorted(phone_dir.rglob("*")) if f.suffix.lower() in (".png", ".jpg", ".jpeg") and "small" not in f.parts and pat.search(norm(f.stem))]
    return hits


def resolve_photos_root(arg: str | None, repo: Path) -> Path | None:
    cands = [Path(arg)] if arg else []
    cands.append(repo / "data" / "photos")
    try:
        common = subprocess.run(["git", "-C", str(repo), "rev-parse", "--git-common-dir"], capture_output=True, text=True, check=True).stdout.strip()
        cands.append((Path(common) if Path(common).is_absolute() else repo / common).resolve().parent / "data" / "photos")
    except Exception:
        pass
    return next((c for c in cands if c.exists()), None)


def caption(im: Image.Image, text: str, sub: str = "", color=(230, 230, 230)) -> Image.Image:
    bar = 44 if sub else 28
    out = Image.new("RGB", (im.width, im.height + bar), (22, 22, 22))
    out.paste(im, (0, bar))
    d = ImageDraw.Draw(out)
    d.text((6, 4), text, fill=color, font=font(15))
    if sub:
        d.text((6, 24), sub, fill=(160, 160, 160), font=font(12))
    return out


def placeholder(w: int, h: int, text: str) -> Image.Image:
    im = Image.new("RGB", (w, h), (40, 40, 40))
    d = ImageDraw.Draw(im)
    d.line([0, 0, w, h], fill=(70, 70, 70))
    d.line([0, h, w, 0], fill=(70, 70, 70))
    d.text((12, h // 2 - 10), text, fill=(200, 160, 90), font=font(16))
    return im


def fit(im: Image.Image, w: int, h: int) -> Image.Image:
    if im.mode != "RGB":
        im = im.convert("RGB")
    s = min(w / im.width, h / im.height)
    r = im.resize((max(1, int(im.width * s)), max(1, int(im.height * s))), Image.LANCZOS)
    canvas = Image.new("RGB", (w, h), (12, 12, 12))
    canvas.paste(r, ((w - r.width) // 2, (h - r.height) // 2))
    return canvas


def editor_panel(path, w, h, title, read_errors, non_opaque, signatures, sub=""):
    if path not in read_errors and path not in non_opaque:
        try:
            with open_evidence_frame(path) as (stream, im):
                min_alpha, full_alpha = alpha_minimum(im, stream, path)
                if min_alpha == full_alpha:
                    rgb = frame_rgb8(im)
                    panel = caption(fit(rgb, w, h), title, sub)
                    if path not in signatures:
                        signatures[path] = native_rgb_signature(rgb, path, full_alpha == 65535)
                    return panel
                signatures.pop(path, None)
                non_opaque[path] = min_alpha, full_alpha
        except (OSError, EOFError, ValueError, SyntaxError, Image.DecompressionBombError) as exc:
            signatures.pop(path, None)
            read_errors[path] = f"{type(exc).__name__}: {exc}"
    message = "Non-opaque editor render" if path in non_opaque else "Unreadable editor render"
    return caption(placeholder(w, h, message), title, sub, (230, 120, 100))


def make_sheets(cams, renders, phone_dir, phone_matches, refs, photos_root, out: Path, tiers, lights, meta) -> tuple[dict, dict, dict, dict]:
    sdir = out / "sheets"
    sdir.mkdir(exist_ok=True)
    TW, TH = 760, 351
    SW, SH = 372, 172
    primary = ("Medium", "overcast")
    report = {}
    read_errors = {}
    non_opaque = {}
    signatures = {}
    for cid in cams:
        n = norm(cid)
        r = renders.get(n, {})
        row1 = []
        prim = r.get(primary) or (next(iter(r.values())) if r else None)
        pkey = primary if primary in r else (next(iter(r.keys())) if r else None)
        if prim:
            row1.append(editor_panel(prim, TW, TH, f"EDITOR render, {pkey[0]} / {pkey[1]}", read_errors,
                                     non_opaque, signatures, meta["editor"]))
        else:
            row1.append(caption(placeholder(TW, TH, "EDITOR render missing"), "EDITOR render", "not produced", (230, 120, 100)))
        ph = phone_matches[cid]
        if ph:
            path = ph[0]
            rel = path.relative_to(phone_dir).as_posix()
            sub = rel + (f"  (+{len(ph) - 1} more)" if len(ph) > 1 else "")
            try:
                with open_evidence_frame(path) as (_, im):
                    preview = fit(im, TW, TH)
                row1.append(caption(preview, "PHONE screencap", sub))
            except (OSError, EOFError, ValueError, SyntaxError, Image.DecompressionBombError) as exc:
                read_errors[path] = f"{type(exc).__name__}: {exc}"
                row1.append(caption(placeholder(TW, TH, "Unreadable phone screencap"),
                                    "PHONE screencap", sub, (230, 120, 100)))
        else:
            row1.append(caption(placeholder(TW, TH, "no phone screencap yet"), "PHONE screencap",
                                f"no unambiguous match for '{cid}' under {phone_dir.name}/", (230, 120, 100)))
        ref = refs.get(n)
        refstat = "none mapped"
        if ref and photos_root and CC_OK.match(ref.get("license", "")) and (photos_root / ref["file"]).exists():
            row1.append(caption(fit(Image.open(photos_root / ref["file"]), TW, TH), f"REFERENCE photo ({ref['license']}, {ref.get('author', '?')})",
                                f"{ref['file'].split('/')[-1][:70]}  framing: {ref.get('framing', 'approximate')}"))
            refstat = ref["file"]
        else:
            why = "no CC0 photo mapped for this camera" if not ref else ("licence not CC0/PD, not embedded" if not CC_OK.match(ref.get("license", "")) else "photo file not found")
            row1.append(caption(placeholder(TW, TH, why), "REFERENCE photo", "gate3_reference_map.json", (160, 160, 160)))
            refstat = why
        row2 = []
        for t in tiers:
            for l in lights:
                f = r.get((t, l))
                title = f"EDITOR {t} / {l}"
                row2.append(editor_panel(f, SW, SH, title, read_errors, non_opaque, signatures) if f else
                            caption(placeholder(SW, SH, "missing"), title, color=(230, 120, 100)))
        W = max(sum(t.width for t in row1), sum(t.width for t in row2)) + 20
        H = max(t.height for t in row1) + max(t.height for t in row2) + 62
        sheet = Image.new("RGB", (W, H), (10, 10, 10))
        ImageDraw.Draw(sheet).text((10, 6), f"{cid}   {meta['title']}", fill=(255, 255, 255), font=font(18))
        x, y = 10, 32
        for t in row1:
            sheet.paste(t, (x, y)); x += t.width + 0
        x, y = 10, 32 + max(t.height for t in row1) + 14
        for t in row2:
            sheet.paste(t, (x, y)); x += t.width
        sheet.save(sdir / f"{cid}.png")
        report[cid] = {"sheet": f"sheets/{cid}.png", "editor_renders": len(r), "phone": [str(p) for p in ph[:3]], "reference": refstat}
    return report, read_errors, non_opaque, signatures


def unique_audit_object(pairs: list[tuple[str, object]]) -> dict[str, object]:
    # The decoder supplies decoded keys and calls this separately for each object.
    result = {}
    for key, value in pairs:
        if key in result:
            raise ValueError(f"duplicate key {key!r}")
        result[key] = value
    return result


def load_audit(path: Path) -> tuple[dict | None, dict | None]:
    try:
        audit = json.loads(path.read_text(encoding="utf-8-sig"), object_pairs_hook=unique_audit_object)
        sections = {"materials": list, "textures": list, "tiers": list, "mesh_summary": dict,
                    "meshes": list, "ground_check": dict, "offenders": list}
        if not isinstance(audit, dict):
            raise ValueError("expected a JSON object")
        for key, section_type in sections.items():
            if not isinstance(audit.get(key), section_type):
                raise ValueError(f"missing or invalid section: {key}")
        return audit, None
    except FileNotFoundError:
        status, detail = "missing", "no audit export found"
    except OSError as exc:
        status, detail = "unreadable", str(exc)
    except ValueError as exc:
        status, detail = "invalid", str(exc)

    return None, {
        "verdict": "FAIL",
        "rule": "The full report requires the Unity audit export to check geometry and materials.",
        "status": status, "path": str(path), "detail": detail,
    }


# ---------------------------------------------------------------- main
def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--region", default="bialystok-industrial-c")
    ap.add_argument("--repo", required=True)
    ap.add_argument("--out", required=True)
    ap.add_argument("--phone-dir", required=True)
    ap.add_argument("--photos-root")
    ap.add_argument("--tiers", default="Low,Medium,High")
    ap.add_argument("--lightings", default="overcast,lowsun")
    ap.add_argument("--git-sha", default="", help="sha of the repo the EDITOR renders were made from (not the phone APK)")
    ap.add_argument("--apk", help="the installed APK (default: from gate3-result*.json under --phone-dir)")
    a = ap.parse_args()
    repo, out, phone_dir = Path(a.repo), Path(a.out), Path(a.phone_dir)
    tiers, lights = a.tiers.split(","), a.lightings.split(",")
    out.mkdir(parents=True, exist_ok=True)

    cam_spec = json.loads((repo / "Data/Regions" / a.region / "gate3_cameras.json").read_text(encoding="utf-8"))
    cams = [c["id"] for c in cam_spec["cameras"]] + list(cam_spec.get("reuse_from_control_cameras", []))
    ref_file = repo / "Data/Regions" / a.region / "gate3_reference_map.json"
    refs = {}
    if ref_file.exists():
        for r in json.loads(ref_file.read_text(encoding="utf-8"))["references"]:
            refs[norm(r["camera"])] = r
    photos_root = resolve_photos_root(a.photos_root, repo)

    audit_path = out / "audit_raw.json"
    checks = {}
    audit, audit_error = load_audit(audit_path)
    if audit_error:
        checks["audit_input"] = audit_error
        print(f"{audit_path}: {audit_error['status']} ({audit_error['detail']}); "
              "run scripts/gate3-evidence.ps1 without -SkipAudit", file=sys.stderr)
    else:
        checks["albedo_histogram"] = check_albedo(audit, repo, out)
        checks["texel_density"] = check_texel(audit)
        checks["textures_within_budget"] = check_texture_budget(audit)
        checks["meshes_normals_uv"] = check_meshes(audit)
        checks["objects_vs_terrain"] = check_ground(audit)

    renders, checks["editor_renders_complete"] = collect_editor_renders(out, cams, tiers, lights)
    meta = {"title": f"gate 3, region {a.region}, repo {a.git_sha}", "editor": f"Unity editor batchmode, repo {a.git_sha} (not a phone)"}
    phone_matches = {cid: find_phone(phone_dir, cid) for cid in cams}
    phone_cameras: dict[Path, list[str]] = {}
    for cid, captures in phone_matches.items():
        for path in captures:
            phone_cameras.setdefault(path, []).append(cid)
    ambiguous_paths = {path for path, cameras in phone_cameras.items() if len(cameras) > 1}
    for cid, captures in phone_matches.items():
        phone_matches[cid] = [path for path in captures if path not in ambiguous_paths]
    sheets, read_errors, non_opaque, signatures = make_sheets(
        cams, renders, phone_dir, phone_matches, refs, photos_root, out, tiers, lights, meta)
    render_root = out / "renders"
    opacity_failures = []
    frames = {}
    for cid in cams:
        for (tier, light), path in renders.get(norm(cid), {}).items():
            if path in non_opaque:
                min_alpha, full_alpha = non_opaque[path]
                failure = {
                    "camera": cid, "tier": tier, "lighting": light,
                    "path": path.relative_to(render_root).as_posix(),
                    "reason": "non-opaque editor render",
                    "min_alpha": min_alpha,
                }
                if full_alpha != 255:
                    failure["max_alpha"] = full_alpha
                opacity_failures.append(failure)
            else:
                frames[f"editor {tier}-{light} {cid}"] = path
    checks["editor_renders_opaque"] = {
        "verdict": "FAIL" if opacity_failures else "PASS",
        "rule": "every required editor render must be fully opaque",
        "failures": opacity_failures,
    }
    checks["unique_editor_frames"] = check_unique_editor_frames(cams, renders, signatures, render_root)
    if "clear" in lights and "overcast" in lights:
        checks["editor_weather_pairs"] = check_editor_weather_pairs(
            cams, renders, tiers, render_root, signatures)
    missing_phone = [c for c, v in sheets.items() if not v["phone"]]
    if phone_dir.exists():   # every phone frame in the folder, also truck-34 / cab-dash ones that are not gate3 cameras
        for f in sorted(phone_dir.rglob("*")):
            if f.suffix.lower() in (".png", ".jpg", ".jpeg") and "small" not in f.parts:
                frames[f"phone {f.relative_to(phone_dir).as_posix()}"] = f
    phone_frames = {k: v for k, v in frames.items() if k.startswith("phone ")}
    if phone_frames:
        checks["unambiguous_phone_assignments"] = {
            "verdict": "FAIL" if ambiguous_paths else "PASS",
            "rule": "each phone capture path may match at most one required camera",
            "conflicts": [
                {"path": path.relative_to(phone_dir).as_posix(), "cameras": sorted(phone_cameras[path])}
                for path in sorted(ambiguous_paths)
            ],
        }
        checks["unique_phone_frames"] = check_unique_frames(phone_frames, read_errors)
    checks["frame_exposure"] = check_frame_exposure(frames, read_errors, phone_cameras=phone_cameras)
    apk_info = discover_apk_info(phone_dir, a.apk, repo)
    for w in apk_info["warnings"]:
        print(f"WARNING: {w}", file=sys.stderr)
    if apk_info["source"] == "gate3-result*.json" or apk_info["unreadable_results"]:
        checks["phone_apk_identity"] = apk_identity_check(apk_info)

    verdicts = {k: v["verdict"] for k, v in checks.items()}
    overall = "PASS" if all(v == "PASS" for v in verdicts.values()) and checks else "FAIL"
    result = {"schema": "truck-sim-pl/gate3-evidence/1", "region": a.region, "git_sha": apk_info["git_sha"] or a.git_sha,
              "git_sha_source": "apk" if apk_info["git_sha"] else "editor_repo_head (no APK info found)", "editor_git_sha": a.git_sha,
              "apk": apk_info["apks"], "warnings": apk_info["warnings"], "overall": overall, "checks": checks, "verdicts": verdicts,
              "cameras": len(cams), "phone_screencaps_missing_for": missing_phone, "phone_dir": str(phone_dir),
              "references_embedded": [c for c, v in sheets.items() if v["reference"].endswith((".jpg", ".png", ".jpeg"))],
              "photos_root": str(photos_root) if photos_root else None, "sheets": sheets,
              "scope_note": "Editor-side data in the route corridor (G3-A/G3-B s ranges, 30 m). Not a phone measurement; visual-critic review (E8/T8) is a separate, human-agent step."}
    (out / "gate3-evidence.json").write_text(json.dumps(result, indent=1, ensure_ascii=False), encoding="utf-8")
    write_md(result, out)
    print(f"gate3 evidence: {overall}  " + "  ".join(f"{k}={v}" for k, v in verdicts.items()))
    print(f"  {out / 'gate3-evidence.md'}")
    sys.exit(0 if overall == "PASS" else 1)


def write_md(res: dict, out: Path):
    L = [f"# Gate 3 evidence (editor side), {res['region']}, repo {res['git_sha']}", "",
         f"Overall: **{res['overall']}**. {res['scope_note']}", "",
         "| Check | Verdict |", "|---|---|"]
    for k, v in res["verdicts"].items():
        L.append(f"| {k} | **{v}** |")
    L += ["", f"Phone screencaps: {res['cameras'] - len(res['phone_screencaps_missing_for'])}/{res['cameras']} cameras have one in `{res['phone_dir']}`. "
          f"References embedded for {len(res['references_embedded'])} cameras (CC0/PD only). Sheets: `sheets/<camera>.png`.", ""]
    apks = res.get("apk", [])
    L += ["Phone APK(s)" if apks else "Phone APK(s): unknown", ""]
    for apk in apks:
        sha256 = apk.get("apkSha256") or "unknown"
        results = ", ".join(f"`{path}`" for path in apk.get("results", []))
        L.append(f"- `{apk['apkFile']}`, SHA-256: `{sha256}`" + (f" — {results}" if results else ""))
    L += ["", f"git_sha ({res.get('git_sha_source')}): `{res['git_sha']}`; editor renders: `{res.get('editor_git_sha')}`.", ""]
    L += [f"- WARNING: {w}" for w in res.get("warnings", [])] + [""]
    for k, c in res["checks"].items():
        L += [f"## {k}: {c['verdict']}", "", c.get("rule", ""), ""]
        if k == "unambiguous_phone_assignments":
            for conflict in c["conflicts"]:
                cameras = ", ".join(f"`{cid}`" for cid in conflict["cameras"])
                L.append(f"- FAIL phone frame `{conflict['path']}` matches cameras {cameras}.")
        elif k == "unique_phone_frames":
            L.append(f"{c['frames_checked']} readable phone frames, {c['duplicate_groups']} duplicate group(s), "
                     f"{len(c['read_errors'])} unreadable.")
            for group in c["duplicates"]:
                width, height = group["size"]
                L.append(f"- FAIL identical RGB pixels ({width} × {height}): {', '.join(group['frames'])}")
            for error in c["read_errors"]:
                L.append(f"- FAIL unreadable phone frame `{error['path']}` ({error['error']})")
        if k == "audit_input":
            L += [f"- `{c['path']}`: **{c['status']}** ({c['detail']}).",
                  "- Geometry and material checks were not run.", ""]
        elif k == "albedo_histogram":
            L += [f"{c['materials_checked']} materials measured, {c['fail']} outside the limit, {c['warn']} WARN, "
                  f"{len(c['texture_errors'])} required maps unavailable, {len(c['exempt'])} exempt (`{c['exempt_rule']}`). "
                  f"{len(c['color_errors'])} invalid material colours. Histogram: `{c['histogram_png']}`.", ""]
            for r in c["texture_errors"]:
                L.append(f"- FAIL {r['name']}: {r['reason']} albedo texture `{r['path']}`")
            for r in c["color_errors"]:
                L.append(f"- FAIL {r['name']} (`{r['path'] or '(no asset path)'}`), field `{r['field']}`: {r['reason']}.")
            for r in c["failing"][:12]:
                L.append(f"- FAIL {r['name']}: mean {r['mean_srgb']}, p1 {r['p1']}, p99 {r['p99']}, {r['outside_frac']:.1%} outside")
        elif k == "texel_density":
            L += [f"{c['materials_measured']} textured materials measured, {c['untextured_materials']} without a base map, "
                  f"{len(c['exempt'])} exempt, {c['range_failures']} outside the band, "
                  f"{len(c['coverage_errors'])} without measurement area, "
                  f"{len(c['statistic_errors'])} with invalid statistics.", ""]
            for r in c["coverage_errors"]:
                projection = f" (projection: `{r['projection']}`)" if "projection" in r else ""
                L.append(f"- FAIL {r['name']}: {r['reason']} for material `{r['path'] or '(no asset path)'}` "
                         f"with base map `{r['base_map']}`{projection}")
            for r in c["statistic_errors"]:
                fields = ", ".join(r["fields"])
                L.append(f"- FAIL {r['name']} (`{r['path'] or '(no asset path)'}`), fields `{fields}`: {r['reason']}.")
            L.extend(f"- EXEMPT {name} (`{c['exempt_rule']}`)" for name in c["exempt"])
            for r in c["failing"][:12]:
                L.append(f"- FAIL {r['name']}: {r['mean']} texel/m (min {r['min']}, max {r['max']}, {r['area_m2']} m2)")
            L += ["", "Largest by area:"] + [f"- {r['name']}: {r['mean']} texel/m, {r['area_m2']} m2" for r in c["all"][:8]]
        elif k == "textures_within_budget":
            estimate = "estimated" if c["estimated_mb_complete"] else "incomplete estimate:"
            L += [f"{c['textures']} textures, {estimate} {c['estimated_mb']} MB on Android.", ""]
            for r in c["duplicate_texture_paths"]:
                entries = ", ".join(f"textures[{index}]" for index in r["indices"])
                L.append(f"- FAIL duplicate texture path `{r['path']}`: {entries}. All rows excluded from the byte estimate.")
            for r in c["missing_base_maps"]:
                L.append(f"- FAIL {r['name']}: base map `{r['path']}` missing from texture inventory.")
            for r in c["texture_byte_errors"]:
                L.append(f"- FAIL textures[{r['index']}] (`{r['path']}`): `{r['field']}` {r['reason']}. "
                         "Excluded from the byte estimate.")
            for r in c["texture_dimension_errors"]:
                L.append(f"- FAIL textures[{r['index']}] (`{r['path']}`): `{r['field']}` {r['reason']}.")
            for r in c["texture_format_errors"]:
                L.append(f"- FAIL textures[{r['index']}] (`{r['path']}`): `format` `{r['format']!r}`: {r['reason']}.")
            L += [f"- FAIL {error}" for error in c["tier_errors"]]
            if c["duplicate_texture_paths"]:
                L += [f"- {t['tier']}: {t['status']} due to duplicate texture paths "
                      f"(budget {t['budget_mb']} MB)." for t in c["per_tier"]]
            else:
                L += [f"- {t['tier']}: {t['corridor_textures_mb']} MB vs budget {t['budget_mb']} MB: {t['status']}" for t in c["per_tier"]]
            L.append(f"- over {TEX_MAX_DIM} px: {len(c['over_max_dim'])}; uncompressed large: {c['uncompressed_large_count']}")
            L += [f"- FAIL `{t['path']}`: {t['size']} exceeds {TEX_MAX_DIM} px." for t in c["over_max_dim"]]
            L += [f"- FAIL `{t['path']}`: uncompressed {t['size']} {t['format']} exceeds {UNCOMPRESSED_MIN_DIM} px."
                  for t in c["uncompressed_large"]]
            L += ["", "Largest:"]
            L += [f"- {t['path'].split('/')[-1]}: {t['size']} {t['format']} {t['mb']} MB" for t in c["largest"][:6]]
        elif k == "meshes_normals_uv":
            uv0_total = "unavailable" if c["missing_uv0_error"] else c["missing_uv0_total"]
            L += [f"{c['meshes_checked']} meshes: missing normals {c['missing_normals']}, NaN {c['nan']}, missing UV0 {uv0_total} (flat-colour only: {c['note_flat_colour_without_uv0_count']}).", ""]
            if c["coverage_error"]:
                L.append(f"- FAIL {c['coverage_error']}")
            if c["missing_uv0_error"]:
                L.append(f"- FAIL {c['missing_uv0_error']}.")
            for field, count in c["missing_detail_rows"].items():
                L.append(f"- FAIL `mesh_summary.{field}` reports {count} affected mesh(es) without matching detail rows.")
            L += [f"- FAIL {m['name']} ({m['path'].split('/')[-1]})" for m in c["failing"][:12]]
        elif k == "objects_vs_terrain":
            L += [f"Probe: `{c['probe']}`", ""]
            renderer_coverage = "coverage unavailable" if "renderers" in c["probe_count_errors"] else (
                f"{c['renderers_checked']} checked, {c['renderers_no_ground']} without ground")
            instance_coverage = "coverage unavailable" if "instances" in c["probe_count_errors"] else (
                f"{c['instances_ground_hits']}/{c['instances_probed']} ground hits, {c['instances_no_ground']} without ground")
            L += [f"Renderers: {renderer_coverage}, {c['renderers_merged_skipped']} merged chunk meshes skipped, "
                  f"{c['renderers_floating']} floating, {c['renderers_sunk']} sunk.",
                  f"Instances: {instance_coverage}, {c['instances_floating']} floating, {c['instances_sunk']} sunk.", ""]
            for group, error in c["probe_count_errors"].items():
                counts = json.dumps(error["counts"], ensure_ascii=True)
                L.append(f"- FAIL {group} probe counts: {error['reason']}. Raw counts: `{counts}`.")
            for field, error in c["defect_count_errors"].items():
                prototype = f" (prototype `{error['prototype']}`)" if "prototype" in error else ""
                detail = f"raw value `{json.dumps(error['value'])}`" if "value" in error else "missing field"
                L.append(f"- FAIL placement count `{field}`{prototype}: {detail}. Expected a nonnegative JSON integer.")
            for group in c["uncovered_groups"]:
                L.append(f"- FAIL {group} coverage: no ground hit in any probe.")
            if c["instance_defect_count_error"]:
                counts = c["instance_defect_count_error"]
                L.append(f"- FAIL instance defect counts: {counts['instances_floating']} floating + "
                         f"{counts['instances_sunk']} sunk exceed {counts['instances_ground_hits']} ground hits "
                         f"({counts['instances_probed']} attempts, {counts['instances_no_ground']} misses).")
            for counter, counts in c["instance_count_mismatches"].items():
                L.append(f"- FAIL instance count mismatch `{counter}`: audit total {counts['audit_total']}, "
                         f"`prototype_ground` sum {counts['prototype_sum']}, "
                         f"difference (prototype sum − audit total) {counts['difference']:+d}.")
            L += [f"- FAIL prototype {r['name']}: floating {r['floating']}, sunk {r['sunk']}, max above ground {r['max_bottom_above_ground_m']} m" for r in c["failing_prototypes"][:12]]
            L += [f"- FAIL renderer {r['name']}: {r['detail']}" for r in c["failing_renderers"][:12]]
            if c["exempt_prototypes"]:
                L += ["", "Exempt (mounted by design): " + ", ".join(r["name"] for r in c["exempt_prototypes"][:15])]
        elif k == "frame_exposure":
            L.append(f"{c['frames_checked']} frames checked, {c['failing_count']} FAIL.")
            for r in c["failing"][:25]:
                if "error" in r:
                    camera_names = ", ".join(f"`{cid}`" for cid in r.get("cameras", []))
                    camera_note = f" (camera: {camera_names})" if camera_names else ""
                    path = r.get("relative_path", r["path"])
                    L.append(f"- FAIL {r['frame']}{camera_note}: unreadable frame `{path}` ({r['error']})")
                else:
                    L.append(f"- FAIL {r['frame']}: p50 {r['p50']}, dark {r['dark_frac']} (`{r['path']}`)")
            L += ["", "Lowest p50: " + ", ".join(f"{r['frame']} ({r['p50']})" for r in c["worst_p50"])]
        elif k == "editor_renders_complete":
            L += [f"{c['rendered']}/{c['expected']} required renders."]
            L += [f"- missing `{key}`" for key in c["missing"]]
            L += [f"- extra PNG `{path}`" for path in c["extras"]]
            for collision in c["collisions"]:
                paths = ", ".join(f"`{path}`" for path in collision["files"])
                L.append(f"- render name collision for `{collision['key']}` ({paths})")
            for ids in c["camera_id_collisions"]:
                L.append("- camera ID collision (" + ", ".join(f"`{camera}`" for camera in ids) + ")")
        elif k == "editor_renders_opaque":
            L.append(f"{len(c['failures'])} non-opaque editor renders.")
            for frame in c["failures"]:
                full_alpha = frame.get("max_alpha", 255)
                L.append(f"- FAIL `{frame['camera']}:{frame['tier']}-{frame['lighting']}`: "
                         f"{frame['reason']} `{frame['path']}` (minimum alpha {frame['min_alpha']}/{full_alpha}).")
        elif k == "editor_weather_pairs":
            L.append(f"{c['pairs_checked']} readable clear/overcast pairs compared.")
            for pair in c["dimension_mismatches"]:
                clear_w, clear_h = pair["clear_size"]
                overcast_w, overcast_h = pair["overcast_size"]
                L.append(f"- FAIL `{pair['camera']}:{pair['tier']}`: different native dimensions in "
                         f"`{pair['clear']}` ({clear_w} × {clear_h}) and "
                         f"`{pair['overcast']}` ({overcast_w} × {overcast_h}).")
            for pair in c["duplicates"]:
                L.append(f"- FAIL `{pair['camera']}:{pair['tier']}`: identical RGB pixels in "
                         f"`{pair['clear']}` and `{pair['overcast']}`; no independent weather evidence.")
        elif k == "unique_editor_frames":
            L.append(f"{c['frames_checked']} readable, opaque editor renders checked for duplicates.")
            for group in c["duplicates"]:
                width, height = group["size"]
                frames = ", ".join(f"`{frame['camera']}` (`{frame['path']}`)" for frame in group["frames"])
                L.append(f"- FAIL `{group['tier']}-{group['lighting']}`: identical RGB pixels "
                         f"({width} × {height}) across cameras {frames}.")
            for group in c["cross_lighting_duplicates"]:
                width, height = group["size"]
                frames = ", ".join(
                    f"`{frame['camera']}` / `{frame['lighting']}` (`{frame['path']}`)"
                    for frame in group["frames"]
                )
                L.append(f"- FAIL `{group['tier']}`: identical RGB pixels "
                         f"({width} × {height}) across cameras and lightings {frames}.")
        elif k == "phone_apk_identity":
            for conflict in c["conflicts"]:
                hashes = ", ".join(f"`{sha256}`" for sha256 in conflict["sha256"])
                L.append(f"- conflicting SHA-256 for `{conflict['apkFile']}` ({hashes})")
        for r in c.get("area_errors", []):
            L.append(f"- FAIL {r['name']} (`{r['path'] or '(no asset path)'}`), field `{r['field']}`: {r['reason']}.")
        L.append("")
    (out / "gate3-evidence.md").write_text("\n".join(L), encoding="utf-8")


if __name__ == "__main__":
    main()
