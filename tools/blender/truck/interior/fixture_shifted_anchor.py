"""Generate the B-179 negative fixture from the shipped A6 export.

    blender -b --factory-startup --python-exit-code 1 --python \
        tools/blender/truck/interior/fixture_shifted_anchor.py -- <new output directory>

Only the LOD1 FBX and the manifest are copied. The other paths still point to
the shipped assets. The eye is translated by +25 mm on the cab-local Y axis
in both copies, so the LOD1 FBX still agrees with its own manifest.
"""

import json
from pathlib import Path
import sys

from io_scene_fbx import encode_bin, parse_fbx


def translation_bytes(labels, position):
    property_node = encode_bin.FBXElem(b"P")
    for label in labels:
        property_node.add_string(label)
    for coordinate in position:
        property_node.add_float64(coordinate)
    return b"".join(kind.to_bytes(1, "little") + value
                    for kind, value in zip(property_node.props_type, property_node.props))


def main(output):
    repo = Path(__file__).resolve().parents[4]
    manifest_path = repo / "art-source/truck/interior/export/cab_interior_manifest.json"
    manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    lod = manifest["lods"]["LOD1"]
    source = repo / lod["file"]
    tree, _ = parse_fbx.parse(source)
    objects = next(node for node in tree.elems if node.id == b"Objects")
    anchor = next(node for node in objects.elems
                  if node.id == b"Model" and node.props[1] == b"EYE_POINT_LOD1\x00\x01Model")
    properties = next(node for node in anchor.elems if node.id == b"Properties70")
    translation = next(node for node in properties.elems if node.props[0] == b"Lcl Translation")
    if translation.props_type != b"SSSSDDD":
        raise ValueError("Unexpected EYE_POINT_LOD1 translation format")

    shift_m = 0.025
    labels = translation.props[:4]
    x, y, z = translation.props[4:]
    original = translation_bytes(labels, (x, y, z))
    shifted = translation_bytes(labels, (x, y + shift_m, z))
    data = source.read_bytes()
    if data.count(original) != 1:
        raise ValueError("EYE_POINT_LOD1 translation is not unique in the FBX")

    # Equal-sized edit leaves all other FBX properties and node offsets intact.
    output.mkdir(parents=True, exist_ok=False)
    fixture = output / source.name
    fixture.write_bytes(data.replace(original, shifted, 1))
    lod["file"] = fixture.as_posix()
    lod["empties_unity_local"]["EYE_POINT"][1] += shift_m
    (output / manifest_path.name).write_text(json.dumps(manifest, indent=1) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main(Path(sys.argv[sys.argv.index("--") + 1]).resolve())
