"""Append one triangle to a copy of each shipped LOD0 FBX, preserving existing node data.

Run with Blender -b --python-exit-code 1 --python this_file -- <output directory>.
"""
import json
from pathlib import Path
import sys

from io_scene_fbx import encode_bin, parse_fbx

REPO = Path(__file__).resolve().parents[2]
NAME = "COL_B290_EXTRA"  # A collider-looking name must not bypass manifest membership.
PROPERTY_TYPES = {
    "Z": "int8", "Y": "int16", "B": "bool", "C": "char", "I": "int32", "D": "float64", "L": "int64",
    "F": "float32", "R": "bytes", "S": "string", "f": "float32_array",
    "d": "float64_array", "i": "int32_array", "l": "int64_array",
    "b": "bool_array", "c": "byte_array",
}


def element(parent, name, types, *values):
    node = encode_bin.FBXElem(name)
    if parent is not None:
        parent.elems.append(node)
    for kind, value in zip(types, values):
        getattr(node, "add_" + PROPERTY_TYPES[kind])(value)
    return node


def copy_tree(parent, parsed):
    node = element(parent, parsed.id, parsed.props_type.decode(), *parsed.props)
    for child in parsed.elems:
        copy_tree(node, child)
    return node


def add_mesh(source, target, root_name, name):
    parsed, version = parse_fbx.parse(str(source))
    tree = copy_tree(None, parsed)
    objects_in = next(node for node in parsed.elems if node.id == b"Objects")
    root_id = next(node.props[0] for node in objects_in.elems
                   if node.id == b"Model" and node.props[1].split(b"\x00")[0].decode() == root_name)
    used_ids = {node.props[0] for node in objects_in.elems}
    mesh_id = max(used_ids) + 1
    object_id = mesh_id + 1
    objects = next(node for node in tree.elems if node.id == b"Objects")
    connections = next(node for node in tree.elems if node.id == b"Connections")
    name = name.encode()
    geometry = element(objects, b"Geometry", "LSS", mesh_id, name + b"\x00\x01Geometry", b"Mesh")
    element(geometry, b"GeometryVersion", "I", 124)
    element(geometry, b"Vertices", "d", (0, 0, 0, 1, 0, 0, 0, 1, 0))
    element(geometry, b"PolygonVertexIndex", "i", (0, 1, -3))
    model = element(objects, b"Model", "LSS", object_id, name + b"\x00\x01Model", b"Mesh")
    element(model, b"Version", "I", 232)
    element(connections, b"C", "SLL", b"OO", mesh_id, object_id)
    element(connections, b"C", "SLL", b"OO", object_id, root_id)
    encode_bin.write(str(target), tree, version)


def main(output):
    output.mkdir(parents=True, exist_ok=True)
    for part, name, omitted in (
        ("exterior", "truck_exterior_manifest.json", "CAB_Body_LOD0"),
        ("trailer", "trailer_manifest.json", "CHASSIS_LOD0"),
    ):
        source_manifest = REPO / "art-source" / "truck" / part / "export" / name
        manifest = json.loads(source_manifest.read_text(encoding="utf-8"))
        lod = manifest["lods"]["LOD0"]
        source = REPO / lod["file"]
        removed = lod["objects"].pop(omitted)
        lod["tris_total"] -= removed["tris"]
        (output / f"{part}-omitted.json").write_text(json.dumps(manifest), encoding="utf-8")
        lod["objects"][omitted] = removed
        lod["tris_total"] += removed["tris"]
        target = output / source.name
        add_mesh(source, target, lod["root"], NAME)
        lod["file"] = str(target)
        (output / f"{part}-extra.json").write_text(json.dumps(manifest), encoding="utf-8")


if __name__ == "__main__":
    main(Path(sys.argv[sys.argv.index("--") + 1]).resolve())
