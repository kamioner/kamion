"""KTL texture catalogue. Input JSON maps relative PNG paths to verified license keys.

Run library.py catalogue.json > manifest.json (paths relative to catalogue).
Only identical IDs may alias. Distinct variants remain available for independent
packing. Invalid records have no ID and cause CLI exit 1.
"""
import argparse
import hashlib
import json
from pathlib import Path
import struct
import sys

import yaml
from PIL import Image


def digest(value):
    data = json.dumps(value, sort_keys=True, separators=(",", ":"), allow_nan=False)
    return hashlib.sha256(data.encode()).hexdigest()


def unique_pairs(pairs):
    result = {}
    for key, value in pairs:
        if not isinstance(key, str) or key in result:
            raise ValueError(f"invalid or duplicate key {key!r}")
        result[key] = value
    return result


class ImporterLoader(yaml.SafeLoader):
    # Preserve Unity scalar spellings, including numeric-looking GUIDs.
    yaml_implicit_resolvers = {}


def mapping(loader, node):
    return unique_pairs(loader.construct_pairs(node, deep=True))


ImporterLoader.add_constructor("tag:yaml.org,2002:map", mapping)


def fingerprint(path, license_key):
    if (not isinstance(license_key, str) or not license_key.strip()
            or license_key.strip().lower() in {"unknown", "unverified", "none", "noassertion"}):
        raise ValueError("missing verified license")
    meta = yaml.load(Path(str(path) + ".meta").read_text("utf-8-sig"), Loader=ImporterLoader)
    importer = meta["TextureImporter"]
    srgb = importer["mipmaps"]["sRGBTexture"]
    kind = importer["textureType"]
    bump = importer["bumpmap"]
    if (srgb not in ("0", "1") or kind not in ("0", "1")
            or bump["convertToNormalMap"] not in ("0", "1")):
        raise ValueError("unsupported texture settings")

    with path.open("rb") as stream, Image.open(stream, formats=["PNG"]) as image:
        # Pillow can silently reduce 16-bit RGB to 8 bits.
        stream.seek(0)
        header = stream.read(29)
        if header[24] != 8 or image.mode not in ("RGB", "RGBA") or image.is_animated:
            raise ValueError("expected static RGB8 or RGBA8 PNG")
        pixels = hashlib.sha256(struct.pack("<II", *image.size))
        pixels.update(image.tobytes())
        # Preserve source alpha presence and colour interpretation at import.
        colour = {k: v for k, v in image.info.items()
                  if k in ("gamma", "srgb", "chromaticity", "transparency")}
        colour["icc"] = hashlib.sha256(image.info.get("icc_profile") or b"").hexdigest()
        return dict(pixels=pixels.hexdigest(), mode=image.mode, colour=digest(colour),
                    importer=digest(importer), srgb=int(srgb), normal_map=kind == "1",
                    bump=digest(bump), license=license_key)


def build_manifest(root, licenses):
    """Choose the lexicographically first owner per exact fingerprint."""
    root = Path(root).resolve()
    textures, rejected, owners = {}, {}, {}
    for name in sorted(licenses):
        try:
            path = root / name
            if (Path(name).anchor or not path.resolve().is_relative_to(root)
                    or not Path(str(path) + ".meta").resolve().is_relative_to(root)):
                raise ValueError("expected a relative path inside the catalogue")
            key = fingerprint(path, licenses[name])
        except (OSError, KeyError, TypeError, ValueError, yaml.YAMLError,
                Image.DecompressionBombError) as exc:
            rejected[name] = str(exc)
            continue
        texture_id = digest(key)
        owner = owners.setdefault(texture_id, name)
        textures[name] = dict(id=texture_id, owner=owner, **key)
    return dict(version=1, library_sha256=digest(sorted(owners)), textures=textures,
                rejected=rejected)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("catalogue", type=Path)
    path = parser.parse_args().catalogue
    licenses = json.loads(path.read_text("utf-8-sig"), object_pairs_hook=unique_pairs)
    manifest = build_manifest(path.parent, licenses)
    json.dump(manifest, sys.stdout, indent=2, sort_keys=True)
    return int(bool(manifest["rejected"]))


if __name__ == "__main__":
    sys.exit(main())
