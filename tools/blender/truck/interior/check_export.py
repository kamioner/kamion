"""Track A6 — validate the exported cab-interior FBX files against the import manifest (round trip in Blender).

    blender -b --factory-startup --python-exit-code 1 --python tools/blender/truck/interior/check_export.py -- \
        [--manifest art-source/truck/interior/export/cab_interior_manifest.json] [--textures-only]

Checks per LOD: file exists; every manifest object is present with the same triangle count and material slots;
UV sets UVMap/Bake/Data0/Data1 and vertex colours exist on every mesh; LOD0 <= 120k, LOD1 <= 45k,
LOD2 <= 22k triangles; empties (EYE_POINT, ...) land where the manifest says (re-imported with the same axis
settings; compared in raw FBX space = Unity with X negated). Texture checks cover manifest paths, PNG
channel layouts and power-of-two square sizes, including AO. Each exported LOD must reproduce the LOD0 anchors
in cab-local space, within 1 mm on each axis. Exit code 1 on any failure.
"""
import argparse
import hashlib
import json
import re
import os
from pathlib import Path
import sys

import bpy

REPO = os.path.abspath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "..", ".."))
LIMIT = {"LOD0": 120000, "LOD1": 45000, "LOD2": 22000}
ANCHOR_TOLERANCE_M = 1e-3
TIERS = ("High", "Medium", "Low")
OPAQUE_SLOTS = ("Plastic", "Leather", "Fabric", "Rubber", "Metal")
PNG_LAYOUTS = {0: "grayscale (1 channel)", 2: "RGB (3 channels)", 3: "indexed",
               4: "grayscale + alpha (2 channels)", 6: "RGBA (4 channels)"}


def compare_anchors(anchors_by_lod, reference_names):
    reference = anchors_by_lod.get("LOD0")
    if reference is None:
        return ["Cross-LOD anchors: LOD0 reference FBX is required"]
    if not reference_names:
        return ["Cross-LOD anchors: LOD0 must declare the shared anchors"]

    errors = []
    print(f"Cross-LOD anchors vs LOD0 (Unity cab-local, tolerance {ANCHOR_TOLERANCE_M * 1000:g} mm per axis)")
    print(f"{'LOD':<5} {'Anchor':<20} {'dX [mm]':>10} {'dY [mm]':>10} {'dZ [mm]':>10} {'Max [mm]':>10}  Result")
    for lod, anchors in anchors_by_lod.items():
        if lod == "LOD0":
            continue
        for name in sorted(reference_names):
            if name not in reference or name not in anchors:
                missing_lod = "LOD0" if name not in reference else lod
                print(f"{lod:<5} {name:<20} {'-':>10} {'-':>10} {'-':>10} {'-':>10}  MISSING ({missing_lod})")
                errors.append(f"Cross-LOD anchors: {missing_lod} lacks {name}")
                continue
            dx, dy, dz = (a - b for a, b in zip(anchors[name], reference[name]))
            maximum = max(abs(dx), abs(dy), abs(dz))
            passed = maximum <= ANCHOR_TOLERANCE_M
            print(f"{lod:<5} {name:<20} {dx * 1000:10.6f} {dy * 1000:10.6f} {dz * 1000:10.6f} "
                  f"{maximum * 1000:10.6f}  {'PASS' if passed else 'FAIL'}")
            if not passed:
                errors.append(f"Cross-LOD anchors: {lod} {name} differs from LOD0 by "
                              f"{maximum * 1000:.6f} mm (maximum axis)")
    return errors


def cab_png_hashes():
    # Keep one pinned reference outside the export being validated, including for custom manifests.
    builder = Path(REPO) / "game/Assets/_Project/Editor/Setup/TruckAssetBuilder.cs"
    table = builder.read_text(encoding="utf-8").split(" CabPngHashes =", 1)[1].split("};", 1)[0]
    return dict(re.findall(r'\["([^"]+)"\]\s*=\s*"([0-9a-f]{64})"', table))


def check_texture(label, path, size, expected, layouts, errors, hashes, *, allow_missing_size=False):
    if not isinstance(path, str) or not path:
        errors.append(f"{label}: missing or invalid path; expected {expected}")
        return False
    source = Path(REPO) / path
    if source.resolve() != expected.resolve() or source.name != expected.name or source.parent.name != expected.parent.name:
        errors.append(f"{label}: {path}: expected path {expected}")
    try:
        with source.open("rb") as stream:
            header = stream.read(29)
            digest = hashlib.sha256(header)
            for block in iter(lambda: stream.read(65536), b""):
                digest.update(block)
            key = f"{expected.parent.name}/{expected.name}"
            if digest.hexdigest() != hashes.get(key):
                errors.append(f"{label}: {path}: SHA-256 differs from pinned source {key}")
    except OSError as exc:
        errors.append(f"{label}: {path}: {exc.strerror}")
        return False
    if len(header) != 29 or header[:16] != b"\x89PNG\r\n\x1a\n\x00\x00\x00\x0dIHDR":
        errors.append(f"{label}: {path}: expected PNG with an IHDR header")
        return False
    # Blender expands source channels when decoding. IHDR stores the channel layout on disk.
    depth, layout = header[24:26]
    if depth != 8 or layout not in layouts:
        wanted = " or ".join(PNG_LAYOUTS[code] for code in layouts)
        errors.append(f"{label}: {path}: PNG {depth}-bit {PNG_LAYOUTS.get(layout, layout)}; expected 8-bit {wanted}")
    try:
        image = bpy.data.images.load(str(source))
    except RuntimeError as exc:
        errors.append(f"{label}: {path}: could not load image ({exc})")
        return False
    try:
        w, h = image.size
        if not w or w != h or w & (w - 1):
            errors.append(f"{label}: {path}: texture not a power-of-two square: {w}x{h}")
        elif w != size and (size is not None or not allow_missing_size):
            errors.append(f"{label}: {path}: image is {w}x{h}; manifest size is {size!r}")
    finally:
        bpy.data.images.remove(image)
    return True


def check_textures(manifest, errors):
    hashes = cab_png_hashes()
    root = Path(REPO) / manifest["textures_root"]
    materials = manifest.get("materials", {})
    slots = {
        **{f"MI_Cab_{slot}": {"detail": (f"T_Cab_{slot}_Detail.png", (6,)),
                             "normal": (f"T_Cab_{slot}_Normal.png", (2, 6))} for slot in OPAQUE_SLOTS},
        "MI_Cab_Decal": {"atlas": ("T_Cab_Decal.png", (6,))},
        "MI_Cab_Glass": {"grime": ("T_Cab_GlassGrime.png", (6,))},
    }
    count = 0
    for slot, channels in slots.items():
        textures = materials.get(slot, {}).get("textures", {})
        for tier in TIERS:
            entry = textures.get(tier, {})
            for role, (name, layouts) in channels.items():
                expected = root / tier / name
                # Unity loads the canonical grime file even when the manifest omits its entry.
                implicit_grime = role == "grime" and role not in entry
                path = str(expected) if implicit_grime else entry.get(role)
                count += check_texture(f"{slot}/{tier}/{role}", path, entry.get("size"),
                                       expected, layouts, errors, hashes, allow_missing_size=implicit_grime)
    for lod, info in sorted(manifest["lods"].items()):
        for tier in TIERS:
            entry = info.get("ao_atlas", {}).get(tier, {})
            count += check_texture(f"{lod}/{tier}/ao_atlas", entry.get("path"), entry.get("size"),
                                   root / tier / f"T_Cab_AO_{lod}.png", (0, 2), errors, hashes)
    print(f"CHECK textures: {count} PNG files read")


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    parser = argparse.ArgumentParser()
    parser.add_argument("--manifest", type=Path, default=Path(REPO) / "art-source/truck/interior/export/cab_interior_manifest.json")
    parser.add_argument("--textures-only", action="store_true", help="Validate the PNGs without importing FBX files")
    args = parser.parse_args(argv)
    with args.manifest.open(encoding="utf-8") as stream:
        m = json.load(stream)
    errors = []
    if not args.textures_only:
        check_geometry(m, errors)
    check_textures(m, errors)
    if errors:
        print("CHECK FAIL\n  " + "\n  ".join(errors))
        sys.exit(1)
    print("CHECK PASS")


def check_geometry(m, errors):
    anchors_by_lod = {}
    for lod, info in sorted(m["lods"].items()):
        bpy.ops.wm.read_factory_settings(use_empty=True)
        path = os.path.join(REPO, info["file"])
        if not os.path.exists(path):
            errors.append(f"{lod}: missing {info['file']} (regenerate with a6_export.py)")
            continue
        bpy.ops.import_scene.fbx(filepath=path, axis_forward="Z", axis_up="Y")
        objs = {o.name: o for o in bpy.data.objects}
        total = 0
        for name, oi in info["objects"].items():
            o = objs.get(name)
            if o is None or o.type != "MESH":
                errors.append(f"{lod}: object {name} missing")
                continue
            me = o.data
            me.calc_loop_triangles()
            t = len(me.loop_triangles)
            total += t
            if t != oi["tris"]:
                errors.append(f"{lod}: {name} has {t} tris, manifest {oi['tris']}")
            uvs = [u.name for u in me.uv_layers]
            for need in ("UVMap", "Bake", "Data0", "Data1"):
                if need not in uvs:
                    errors.append(f"{lod}: {name} lacks UV set {need} ({uvs})")
            if not me.color_attributes:
                errors.append(f"{lod}: {name} has no vertex colours")
            mats = [x.name.split(".")[0] for x in me.materials]
            if mats != oi["materials"]:
                errors.append(f"{lod}: {name} materials {mats} != {oi['materials']}")
        if total > LIMIT[lod]:
            errors.append(f"{lod}: {total} tris > budget {LIMIT[lod]}")
        root = objs.get(info["root"])
        anchors = anchors_by_lod[lod] = {}
        for e, upos in info["empties_unity_local"].items():
            nm = e if lod == "LOD0" else f"{e}_{lod}"
            o = objs.get(nm)
            if o is None or o.type != "EMPTY" or root is None:
                errors.append(f"{lod}: empty {nm} missing")
                continue
            # FBX space (raw, axis conversion baked at export): (fx, fy, fz) = (-ux, uy, uz), because Unity negates
            # X when it converts the right-handed FBX into its left-handed frame
            loc = root.matrix_world.inverted() @ o.matrix_world.translation   # local to the root = FBX space
            exp = (-upos[0], upos[1], upos[2])
            if max(abs(a - b) for a, b in zip(loc, exp)) > ANCHOR_TOLERANCE_M:
                errors.append(f"{lod}: {nm} at {tuple(round(v, 4) for v in loc)} expected {exp}")
            anchors[e] = (-loc.x, loc.y, loc.z)
        print(f"CHECK {lod}: {total} tris, {len(info['objects'])} meshes OK" if not errors else f"CHECK {lod}: done")
    reference_names = m["lods"].get("LOD0", {}).get("empties_unity_local", {})
    errors.extend(compare_anchors(anchors_by_lod, reference_names))


if __name__ == "__main__":
    main()
