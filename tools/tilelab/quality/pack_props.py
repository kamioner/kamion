"""Pack albedo / normal / roughness for KTL lab prototypes.

Sources, in order: embedded GLB maps, local project textures, CC0 Poly Haven
scans already licensed in docs/LICENSES.md. Fab maps stay in artifacts only.
"""
from __future__ import annotations

import argparse
import hashlib
import io
import json
import struct
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[3]
MAX_SIZE = 512  # WORKING_VALUE, lab library maps
REGION_GLB = ROOT / "Data/raw/derived/knyszyn-w/props/street_props.glb"
TREES_GLB = ROOT / "art-source/world/vegetation/trees.glb"
FAB_ROOT = ROOT / "art-source/world/megascans/_generated"
CC0 = ROOT / "art-source/world/cc0/_raw"
LOCAL = {
    "vehicle_lod_details": ROOT / "art-source/world/textures/vehicle_lod_details_BaseColor.png",
    "car_tyre": ROOT / "art-source/world/textures/car_tyre.png",
    "car_tyre_dusty": ROOT / "art-source/world/textures/car_tyre.png",
    "tyre": ROOT / "art-source/world/textures/car_tyre.png",
    "field_bale": ROOT / "art-source/world/textures/field_bale_atlas.png",
    "furniture_galv": ROOT / "art-source/world/textures/furniture_galv.png",
    "furniture_grey": ROOT / "art-source/world/textures/furniture_grey.png",
    "furniture_concrete": ROOT / "art-source/world/textures/furniture_concrete.png",
    "furniture_footing": ROOT / "art-source/world/textures/furniture_footing.png",
    "sign_post_galv": ROOT / "art-source/world/textures/furniture_galv.png",
    "steel_galv": ROOT / "art-source/world/textures/furniture_galv.png",
    "concrete_pole": ROOT / "art-source/world/textures/furniture_concrete.png",
    "steel_painted": ROOT / "art-source/world/textures/furniture_bollard.png",
    "pylon_steel": ROOT / "art-source/world/textures/furniture_galv.png",
    "car_paint_white": ROOT / "art-source/world/textures/car_dirt.png",
    "car_paint_black": ROOT / "art-source/world/textures/car_dirt.png",
    "car_paint_blue": ROOT / "art-source/world/textures/car_dirt.png",
    "car_paint_grey": ROOT / "art-source/world/textures/car_dirt.png",
    "car_paint_red": ROOT / "art-source/world/textures/car_dirt.png",
    "tractor_paint_black": ROOT / "art-source/world/textures/car_dirt.png",
    "tractor_paint_blue": ROOT / "art-source/world/textures/car_dirt.png",
    "trailer_box_white": ROOT / "art-source/world/textures/car_dirt.png",
    "plate_pl": ROOT / "art-source/world/textures/plate_pl.png",
    "plate_back": ROOT / "art-source/world/textures/plate_back.png",
    "shelter_paint": ROOT / "art-source/world/textures/bus_shelter_atlas.png",
}
# Furniture atlases already carry the authored pole/lamp colour. Pylon zinc is
# intentionally darker (ADR 0127); car paints take grain from car_dirt.png.
LOCAL_TINT = {
    "pylon_steel",
    "car_paint_white", "car_paint_black", "car_paint_blue", "car_paint_grey", "car_paint_red",
    "tractor_paint_black", "tractor_paint_blue", "trailer_box_white",
}
# Lab gamma lighting clips furniture atlases near 255. Pigments from
# streetscape/materials.py, converted linear→sRGB in tint(). WORKING_VALUE.
PIGMENT = {
    "furniture_galv": [0.42, 0.43, 0.43],
    "sign_post_galv": [0.42, 0.43, 0.43],
    "steel_galv": [0.42, 0.43, 0.43],
    "concrete_pole": [0.33, 0.33, 0.31],
    "furniture_concrete": [0.33, 0.33, 0.31],
    "furniture_footing": [0.30, 0.30, 0.28],
    "steel_painted": [0.12, 0.13, 0.13],
    "furniture_bollard": [0.12, 0.13, 0.13],
    "furniture_grey": [0.22, 0.23, 0.23],
    "luminaire_housing": [0.12, 0.12, 0.13],
}
FAMILY_CC0 = {
    "concrete": "brushed_concrete",
    "metal": "corrugated_iron_03",
    "wood": "raw_plank_wall",
    "paint": "painted_plaster_wall",
    "plastic": "painted_plaster_wall",
    "ceramic": "painted_plaster_wall",
    "organic": "pine_bark",
    "rubber": "painted_plaster_wall",
    "glass": "painted_plaster_wall",
}


def load_glb(path: Path):
    data = path.read_bytes()
    if data[:4] != b"glTF":
        raise ValueError(f"not a GLB: {path}")
    json_len = struct.unpack_from("<I", data, 12)[0]
    doc = json.loads(data[20:20 + json_len])
    blob = b""
    bin_start = 20 + json_len
    if bin_start + 8 <= len(data):
        bin_len = struct.unpack_from("<I", data, bin_start)[0]
        blob = data[bin_start + 8:bin_start + 8 + bin_len]
    images = []
    for image in doc.get("images", []):
        view = doc["bufferViews"][image["bufferView"]]
        start = view.get("byteOffset", 0)
        images.append(blob[start:start + view["byteLength"]])
    return doc, images


def image_of(doc, images, texture_index):
    source = doc["textures"][texture_index]["source"]
    return Image.open(io.BytesIO(images[source])).convert("RGBA")


def family_of(name: str) -> str:
    n = name.lower()
    if any(k in n for k in ("tyre", "tire", "rubber")):
        return "rubber"
    if "glass" in n:
        return "glass"
    if any(k in n for k in ("concrete", "footing", "plinth", "pole")):
        return "concrete"
    if any(k in n for k in ("galv", "steel", "pylon", "rim", "alu", "metal",
                            "frame", "housing", "chassis", "strap")):
        return "metal"
    if any(k in n for k in ("wood", "plank", "bark")):
        return "wood"
    if "insulator" in n:
        return "ceramic"
    if any(k in n for k in ("bale", "leaves", "grass", "boxwood", "elder")):
        return "organic"
    if any(k in n for k in ("paint", "plastic", "bin_", "container", "trailer",
                            "sign", "plate", "shelter", "lamp")):
        return "paint"
    return "paint"


def fit(image: Image.Image) -> Image.Image:
    image = image.convert("RGBA")
    w, h = image.size
    scale = min(1.0, MAX_SIZE / max(w, h))
    if scale < 1:
        image = image.resize((max(1, round(w * scale)), max(1, round(h * scale))),
                             Image.Resampling.LANCZOS)
    return image


def linear_to_srgb(channel):
    value = max(0.0, min(1.0, float(channel)))
    if value <= 0.0031308:
        return 12.92 * value
    return 1.055 * (value ** (1.0 / 2.4)) - 0.055


def srgb_to_linear(channel):
    value = max(0.0, min(1.0, float(channel)))
    if value <= 0.04045:
        return value / 12.92
    return ((value + 0.055) / 1.055) ** 2.4


def factor_srgb(factor):
    return [linear_to_srgb(c) for c in (factor or [1, 1, 1])[:3]]


def tint(image: Image.Image, factor) -> Image.Image:
    """Keep scan contrast; recentre luminance on the sRGB material colour.

    glTF baseColorFactor is linear. PNG albedo is sRGB.
    """
    if not factor:
        return image
    color = np.array(factor_srgb(factor), dtype=np.float32)
    arr = np.asarray(image.convert("RGB")).astype(np.float32) / 255.0
    luma = arr.mean(axis=2, keepdims=True)
    mean = float(luma.mean()) or 1.0
    detail = np.clip(luma / mean, 0.35, 1.65)
    rgb = np.clip(detail * color, 0.0, 1.0)
    alpha = np.asarray(image.convert("RGBA"))[:, :, 3:4].astype(np.float32) / 255.0
    out = np.concatenate([rgb, alpha], axis=2)
    return Image.fromarray((out * 255.0).astype(np.uint8), "RGBA")


def multiply_factor(image: Image.Image, factor) -> Image.Image:
    """glTF: albedo_linear * baseColorFactor, then store sRGB PNG."""
    if not factor or max(float(c) for c in factor[:3]) >= 0.999:
        return image.convert("RGBA")
    rgba = np.asarray(image.convert("RGBA")).astype(np.float32) / 255.0
    linear = np.vectorize(srgb_to_linear)(rgba[:, :, :3])
    scale = np.array([max(0.0, min(1.0, float(c))) for c in factor[:3]], dtype=np.float32)
    out_lin = np.clip(linear * scale, 0.0, 1.0)
    out_srgb = np.vectorize(linear_to_srgb)(out_lin)
    out = np.concatenate([out_srgb, rgba[:, :, 3:4]], axis=2)
    return Image.fromarray((out * 255.0).astype(np.uint8), "RGBA")


def solid(color, size=64) -> Image.Image:
    srgb = factor_srgb(color) + [float((color or [1, 1, 1, 1])[3] if color and len(color) > 3 else 1)]
    rgba = tuple(int(max(0.0, min(1.0, c)) * 255) for c in srgb)
    return Image.new("RGBA", (size, size), rgba)


def cc0_maps(asset: str):
    folder = CC0 / asset
    diff = next(folder.glob("*_diff_2k.jpg"))
    nor = next(folder.glob("*_nor_gl_2k.jpg"))
    rough = next(folder.glob("*_rough_2k.jpg"))
    return (fit(Image.open(diff)),
            fit(Image.open(nor).convert("RGB")),
            fit(Image.open(rough).convert("L")))


def maps_from_albedo(albedo: Image.Image, roughness: float):
    """WORKING_VALUE: missing normal/rough come from albedo luminance, not a foreign scan."""
    rgb = np.asarray(albedo.convert("RGB")).astype(np.float32) / 255.0
    luma = rgb.mean(axis=2)
    dx = np.zeros_like(luma)
    dy = np.zeros_like(luma)
    dx[:, 1:-1] = luma[:, 2:] - luma[:, :-2]
    dy[1:-1, :] = luma[2:, :] - luma[:-2, :]
    strength = 2.4  # WORKING_VALUE
    nx = -dx * strength
    ny = -dy * strength
    nz = np.ones_like(luma)
    inv = 1.0 / np.sqrt(nx * nx + ny * ny + nz * nz)
    packed = np.stack([(nx * inv) * 0.5 + 0.5, (ny * inv) * 0.5 + 0.5, (nz * inv) * 0.5 + 0.5], axis=2)
    normal = Image.fromarray((np.clip(packed, 0, 1) * 255.0).astype(np.uint8), "RGB")
    rough_v = np.clip(float(roughness) + (0.5 - luma) * 0.18, 0.04, 0.98)
    rough = Image.fromarray((rough_v * 255.0).astype(np.uint8), "L")
    return normal, rough


def curtain_albedo(factor, size=512) -> Image.Image:
    """WORKING_VALUE folds from curtain_folds tile counts; pigment stays the GLB linear factor."""
    yy, xx = np.mgrid[0:size, 0:size]
    u = xx / float(size)
    v = yy / float(size)
    folds = (0.55 * np.sin(2 * np.pi * (u * 13)) +
             0.30 * np.sin(2 * np.pi * (u * 7)) +
             0.15 * np.sin(2 * np.pi * (u * 23)))
    sag = np.sin(np.pi * v)
    lum = 1.0 + 0.10 * folds * sag
    lum *= 1.0 - 0.28 * np.clip(1.0 - v, 0, 1) ** 1.4
    pigment = np.array([linear_to_srgb(c) for c in factor[:3]], dtype=np.float32)
    # Authored curtain pigments are linear GPU values near zero (ADR 0086). Keep
    # the hue, lift display luminance so folds stay readable in the gamma lab.
    lift = max(float(pigment.max()), 0.22)  # WORKING_VALUE floor for lab readability
    color = pigment / max(float(pigment.max()), 1e-6) * lift
    rgb = np.clip(lum[..., None] * color, 0.0, 1.0)
    alpha = np.ones((size, size, 1), dtype=np.float32)
    return Image.fromarray((np.concatenate([rgb, alpha], axis=2) * 255.0).astype(np.uint8), "RGBA")


def flat_normal(size) -> Image.Image:
    return Image.new("RGB", size, (128, 128, 255))


def rough_from_factor(factor, size) -> Image.Image:
    value = int(max(0.0, min(1.0, float(factor if factor is not None else 0.7))) * 255)
    return Image.new("L", size, value)


def sha256_bytes(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def save_png(image: Image.Image, path: Path) -> str:
    path.parent.mkdir(parents=True, exist_ok=True)
    buf = io.BytesIO()
    image.save(buf, format="PNG")
    data = buf.getvalue()
    path.write_bytes(data)
    return sha256_bytes(data)


def fab_path(name: str) -> Path:
    matches = sorted(FAB_ROOT.rglob(f"{name}.glb"))
    if not matches:
        raise FileNotFoundError(name)
    return matches[0]


def library_paths(props):
    paths = [REGION_GLB, TREES_GLB]
    for name in props:
        if name.startswith("fab_"):
            paths.append(fab_path(name))
    return paths


def node_key(name: str) -> str:
    return name[:-5] if name.endswith(".lod1") else name


def collect_nodes(props):
    wanted = set(props)
    found = {}
    for path in library_paths(props):
        doc, images = load_glb(path)
        for node in doc.get("nodes", []):
            if "mesh" not in node or not node.get("name"):
                continue
            key = node_key(node["name"])
            if key in wanted and key not in found:
                found[key] = (path, doc, images, node)
            lod = node["name"]
            if lod.endswith(".lod1") and node_key(lod) in wanted:
                found[node_key(lod)] = (path, doc, images, node)
    missing = sorted(wanted - set(found))
    if missing:
        raise SystemExit("missing prototypes: " + ",".join(missing))
    return found


def material_maps(doc, images, material, cache):
    name = material.get("name") or "unnamed"
    if name in cache:
        return cache[name]
    pbr = material.get("pbrMetallicRoughness") or {}
    factor = pbr.get("baseColorFactor") or [1, 1, 1, 1]
    rough_f = pbr.get("roughnessFactor", 0.7)
    metal_f = pbr.get("metallicFactor", 0.0)
    family = family_of(name)
    license_key = "project"
    source = "factor"
    albedo = None
    normal = None
    rough = None

    if "baseColorTexture" in pbr:
        albedo = multiply_factor(fit(image_of(doc, images, pbr["baseColorTexture"]["index"])), factor)
        source = "glb"
        if name.startswith("fab_"):
            license_key = "Fab Standard"
    if "normalTexture" in material:
        normal = fit(image_of(doc, images, material["normalTexture"]["index"]).convert("RGB"))
        source = "glb" if source == "factor" else source
    if "metallicRoughnessTexture" in pbr:
        mr = fit(image_of(doc, images, pbr["metallicRoughnessTexture"]["index"]))
        rough = mr.convert("L")
        source = "glb" if source == "factor" else source

    if albedo is None and name in LOCAL and LOCAL[name].exists():
        albedo = fit(Image.open(LOCAL[name]))
        source = "local"
        license_key = "project"

    cc0_id = FAMILY_CC0[family]
    if albedo is None and name.startswith("trailer_curtain"):
        albedo = curtain_albedo(factor)
        source = "generated"
        license_key = "project"
        cc0_id = ""
    if albedo is None:
        cc0_albedo, _, _ = cc0_maps(cc0_id)
        albedo = tint(cc0_albedo, factor)
        source = "cc0"
        license_key = "CC0 1.0"
    elif source == "local" and name in LOCAL_TINT:
        albedo = tint(albedo, factor)
    if name in PIGMENT:
        albedo = tint(albedo, PIGMENT[name])

    derived_normal, derived_rough = maps_from_albedo(albedo, float(rough_f if rough_f is not None else 0.7))
    if normal is None:
        normal = derived_normal
    if rough is None:
        rough = derived_rough

    if family == "glass":
        rough = rough_from_factor(rough_f, albedo.size)
        normal = flat_normal(albedo.size)

    record = dict(
        name=name,
        family=family,
        source=source,
        license=license_key,
        roughness=float(rough_f if rough_f is not None else 0.7),
        metallic=float(metal_f if metal_f is not None else 0.0),
        alpha_mode=material.get("alphaMode", "OPAQUE"),
        alpha_cutoff=float(material.get("alphaCutoff", 0.5)),
        double_sided=bool(material.get("doubleSided")),
        base_color=[float(c) for c in factor],
        cc0=cc0_id,
    )
    cache[name] = (record, albedo, normal, rough)
    return cache[name]


def pack(props_txt: Path, out_dir: Path):
    props = [line.strip() for line in props_txt.read_text(encoding="utf-8").splitlines() if line.strip()]
    nodes = collect_nodes(props)
    cache = {}
    coverage = []
    materials = {}
    out_dir.mkdir(parents=True, exist_ok=True)
    maps_dir = out_dir / "maps"
    maps_dir.mkdir(exist_ok=True)

    for prop in props:
        path, doc, images, node = nodes[prop]
        mesh = doc["meshes"][node["mesh"]]
        mats = []
        textured = 0
        for prim in mesh["primitives"]:
            mi = prim.get("material")
            material = doc["materials"][mi] if mi is not None else {"name": prop + "_default"}
            record, albedo, normal, rough = material_maps(doc, images, material, cache)
            key = record["name"]
            if key not in materials:
                stem = "".join(ch if ch.isalnum() or ch in "-_" else "_" for ch in key)
                albedo_path = maps_dir / f"{stem}_albedo.png"
                normal_path = maps_dir / f"{stem}_normal.png"
                rough_path = maps_dir / f"{stem}_rough.png"
                materials[key] = dict(record,
                                      albedo=str(albedo_path.relative_to(out_dir)).replace("\\", "/"),
                                      normal=str(normal_path.relative_to(out_dir)).replace("\\", "/"),
                                      rough=str(rough_path.relative_to(out_dir)).replace("\\", "/"),
                                      albedo_sha256=save_png(albedo, albedo_path),
                                      normal_sha256=save_png(normal, normal_path),
                                      rough_sha256=save_png(rough.convert("L"), rough_path))
            mats.append(key)
            textured += 1
        if textured == 0:
            raise SystemExit(f"{prop} has no materials")
        coverage.append(dict(prototype=prop, glb=str(path.relative_to(ROOT)).replace("\\", "/"),
                             materials=mats, maps=textured))

    missing = [row["prototype"] for row in coverage if row["maps"] < 1]
    manifest = dict(
        version=1,
        max_size=MAX_SIZE,
        prototypes=coverage,
        materials=materials,
        missing=missing,
        library_sha256=hashlib.sha256(
            json.dumps({k: materials[k]["albedo_sha256"] for k in sorted(materials)},
                       separators=(",", ":")).encode()).hexdigest(),
    )
    (out_dir / "manifest.json").write_text(json.dumps(manifest, indent=2, sort_keys=True), encoding="utf-8")
    print(f"prototypes={len(coverage)} materials={len(materials)} missing={len(missing)}")
    print(f"library_sha256={manifest['library_sha256']}")
    return manifest


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("props", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    pack(args.props, args.output)


if __name__ == "__main__":
    main()
