"""Fixed-camera CPU ablations and archive crops for B-093. Run with wgpy.cmd."""

import argparse
import hashlib
import json
import struct
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw

WIDTH, HEIGHT = 460, 254
FLAT = np.s_[35:48, 110:225]
EDGE = np.s_[25:55, 5:55]
WALL = np.s_[113:184, 20:260]


def display(linear):
    return np.where(linear <= 0.0031308, 12.92 * linear, 1.055 * linear ** (1 / 2.4) - 0.055)


def fixture(samples, offset, clear):
    # Diagnostic geometry. Projection, lighting gains, and depth footprint are WORKING_VALUE.
    x, y = np.meshgrid(np.arange(WIDTH), np.arange(HEIGHT))
    coverage = np.mean([y + dy >= 30 + 0.22 * (x + dx) for dx, dy in samples], axis=0)
    front = y < 219
    real_shadow = (x > 278) & (x < 405) & (y >= 151) & (y < 201) & front
    grazing_dot = 0.09
    # One sloped depth plane, sampled at the nearest light-space texel centre.
    u = (x + y * 0.43) / 17
    slope = 0.055
    stored = (np.floor(u) + 0.5) * slope
    false_shadow = (u * slope - offset * grazing_dot > stored + 0.007) & front
    direct = 0.062 if clear else 0.0
    tint = np.array([0.40, 0.42, 0.43])
    wall = (0.50 + 0.014 * np.cos(x * 0.39))[..., None] * tint
    wall *= (0.7 + 0.3 * (y > 103))[..., None]
    wall += direct * ~(real_shadow | false_shadow)[..., None]
    wall[(y > 151) & (y < 215) & (x >= 320) & (x < 384)] *= 0.63
    wall[~front] = [0.105, 0.102, 0.096]
    sky = np.array([0.265, 0.405, 0.565] if clear else [0.51, 0.53, 0.55])
    frame = wall * coverage[..., None] + sky * (1 - coverage[..., None])
    return display(frame), coverage, false_shadow, real_shadow


def rcas(rgb, sharpness):
    # Scalar FSR1 RCAS limiter + resolve (Unity core ffx_fsr1.hlsl, denoise off).
    # Exact reciprocals and fixed display-domain input for this CPU test.
    p = np.pad(rgb, ((1, 1), (1, 1), (0, 0)), mode="edge")
    ring = np.stack((p[:-2, 1:-1], p[1:-1, :-2], p[1:-1, 2:], p[2:, 1:-1]))
    low, high = ring.min(axis=0), ring.max(axis=0)
    hit_min = np.minimum(low, rgb) / np.maximum(4 * high, 1e-12)
    hit_max = (1 - np.maximum(high, rgb)) / np.minimum(4 * low - 4, -1e-12)
    weight = np.clip(np.maximum(-hit_min, hit_max).max(axis=-1), -0.1875, 0)[..., None]
    weight *= 2 ** (-(1 - sharpness) * 2.5)
    return (rgb + weight * ring.sum(axis=0)) / (1 + 4 * weight)


def encode(rgb):
    return Image.fromarray(np.uint8(np.round(np.clip(rgb, 0, 1) * 255)))


def panel(out, name, rows):
    row_height = max(frame.height for pair in rows for _, frame in pair) + 24
    canvas = Image.new("RGB", (WIDTH * 2 + 12, row_height * len(rows)), "#20242a")
    draw = ImageDraw.Draw(canvas)
    for row, pair in enumerate(rows):
        y = row * row_height
        for col, (label, frame) in enumerate(pair):
            x = col * (WIDTH + 12)
            canvas.paste(frame, (x, y + 22))
            draw.text((x + 5, y + 5), label, fill="white")
    canvas.save(out / name)


def wall_rms(rgb):
    tile = (rgb @ np.array([0.2126, 0.7152, 0.0722]))[WALL]
    return float(np.sqrt(np.mean(np.diff(tile, axis=1) ** 2)) * 255)


def archive(out, archives):
    captures = archives / "codex-redo-runner-s25/runs/build12-redo/vqa/after"
    hashes = {}
    rows = []
    for region, camera in (("bialystok-industrial-c", "stretch-05-docks"),
                           ("bialystok-dojlidy", "photo-P11-094")):
        row = []
        for weather in ("clear", "overcast"):
            path = captures / region / weather / f"{camera}.png"
            hashes[str(path.relative_to(archives))] = hashlib.sha256(path.read_bytes()).hexdigest()
            with Image.open(path) as capture:
                image = capture.convert("RGB")
                image.thumbnail((WIDTH, HEIGHT), Image.Resampling.LANCZOS)
            row.append((f"{camera} / High / {weather}", image))
        rows.append(row)
    panel(out, "kadry-high-archiwum.png", rows)
    return hashes


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--archives", type=Path, required=True)
    args = parser.parse_args()
    out = Path(__file__).parent
    rng = np.random.default_rng(93)
    dither = rng.uniform(-0.5, 0.5, (HEIGHT, WIDTH, 1)) / 255
    one = [(0.5, 0.5)]
    four = [(0.375, 0.125), (0.875, 0.375), (0.125, 0.625), (0.625, 0.875)]
    dot = 0.09
    bias = 0.03 + 0.22 * np.clip(1 - dot * 3, 0, 1)
    pairs = {key: [] for key in ("msaa", "rcas", "dither", "cien")}
    metrics = {"archive_sha256": archive(out, args.archives), "fixture": {}, "material_manifests": {}}
    for weather in ("clear", "overcast"):
        clear = weather == "clear"
        base, coverage_4, after, real = fixture(four, bias, clear)
        aa_off, coverage_1, _, _ = fixture(one, bias, clear)
        shadow_off, _, before, _ = fixture(four, 0, clear)
        sharp = rcas(base + dither, 0.75)
        sharp_clean = rcas(base, 0.75)
        cases = {
            "msaa": (("1 probka", aa_off), ("4 probki", base)),
            "rcas": (("dither ON / RCAS OFF", base + dither), ("dither ON / RCAS 0.75", sharp)),
            "dither": (("RCAS OFF / dither OFF", base), ("RCAS OFF / dither ON", base + dither)),
            "cien": (("offset 0 m", shadow_off), (f"offset {bias:.4f} m", base)),
        }
        for key, pair in cases.items():
            pairs[key].append([(f"{weather} | {label}", encode(image)) for label, image in pair])
        flat_residuals = (dither[FLAT], (sharp - sharp_clean)[FLAT])
        metrics["fixture"][weather] = {
            "subpixel_edge_pixels_1x_4x": [int(np.count_nonzero((c[EDGE] > 0) & (c[EDGE] < 1)))
                                           for c in (coverage_1, coverage_4)],
            "flat_dither_rms_display_levels_without_with_rcas": [
                float(np.sqrt(np.mean(residual ** 2)) * 255) for residual in flat_residuals],
            "incorrect_shadow_pixels_without_with_offset": [int(np.count_nonzero(s[WALL])) if clear else 0
                                                             for s in (before, after)],
            "wall_horizontal_rms_display_levels_without_with_offset": [wall_rms(shadow_off), wall_rms(base)],
            "awning_shadow_pixels": int(np.count_nonzero(real)) if clear else 0,
            "offset_m": float(bias),
        }
    for key, rows in pairs.items():
        panel(out, f"{key}-offline-ab.png", rows)

    for region in ('bialystok-industrial-c', 'bialystok-dojlidy'):
        manifest = Path('Data/Regions') / region / 'generated/world_manifest.json'
        materials = json.loads(manifest.read_text(encoding='utf-8-sig'))['materials']
        metrics['material_manifests'][region] = {
            name: {'texture_set': material.get('texture_set'), 'panel_m': material.get('panel_m')}
            for name, material in materials.items()
            if name == 'kp_wall' or name.startswith(('hall_wall_', 'cladding_vertical_grey'))
        }

        world = Path('Data/raw/derived') / region / 'world'
        chunks = sorted(world.glob('chunk_*.glb'))
        usage = {name: [] for name in metrics['material_manifests'][region]}
        for chunk in chunks:
            if chunk.name.endswith('.low.glb'):
                continue
            with chunk.open('rb') as glb:
                tag, _, _, json_size, json_tag = struct.unpack('<4sIII4s', glb.read(20))
                if tag != b'glTF' or json_tag != b'JSON':
                    raise ValueError(f'Cannot read GLB header: {chunk}')
                names = {m.get('name') for m in json.loads(glb.read(json_size)).get('materials', [])}
            for name in names.intersection(usage):
                usage[name].append(chunk.stem)
        for name, material in metrics['material_manifests'][region].items():
            material['high_chunks'] = usage[name]

    probe = json.loads((args.archives / "tint-gamma-r1/tint-probe.json").read_text(encoding="utf-8-sig"))
    samples = probe["samples"]
    metrics["tint_archive_probe"] = {
        "unity": probe["unityVersion"], "gpu": probe["graphicsDevice"], "color": probe["colorSpace"],
        "max_gamma_roundtrip_abs_error": max(abs(s["gpu"] - s["input"]) for s in samples
                                             if s["encoding"] == "linear.gamma"),
        "samples": samples,
    }
    rows = []
    for value in (0.08, 0.5):
        pair = []
        for encoding in ("raw linear", "linear.gamma"):
            result = next(s["gpu"] for s in samples if s["setter"] == "SetColor"
                          and s["encoding"] == encoding and abs(s["input"] - value) < 1e-6)
            rgb = int(round(255 * display(np.asarray(result))))
            pair.append((f"{value:.2f} | {encoding} -> GPU {result:.6f}",
                         Image.new("RGB", (WIDTH, 80), (rgb, rgb, rgb))))
        rows.append(pair)
    panel(out, "tint-ab.png", rows)
    (out / "offline-results.json").write_text(json.dumps(metrics, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
