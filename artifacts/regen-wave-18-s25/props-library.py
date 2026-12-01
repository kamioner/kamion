"""Prepare street libraries for the Win64 reimport without rebuilding any world chunks."""
from __future__ import annotations

import argparse
import csv
import json
import shutil
import struct
import sys
from copy import deepcopy
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
ART = ROOT / "art-source/world"
DERIVED = ROOT / "Data/raw/derived"
REFERENCE = "bialystok-industrial-c"
GLB_NAME = "street_props.glb"
META_NAME = "props_meta.json"


def read_json(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))


def read_glb(path, binary=False):
    with path.open("rb") as stream:
        magic, version, length, size, kind = struct.unpack("<5I", stream.read(20))
        if (magic, version, kind) != (0x46546C67, 2, 0x4E4F534A) or length != path.stat().st_size:
            raise ValueError(f"Invalid GLB: {path}")
        doc = json.loads(stream.read(size))
        if not binary:
            return doc
        size, kind = struct.unpack("<2I", stream.read(8))
        payload = stream.read(size)
        if kind != 0x004E4942 or len(payload) != size or stream.read(1):
            raise ValueError(f"Invalid BIN chunk: {path}")
        return doc, payload


def meshes(doc):
    return {node["name"]: node for node in doc.get("nodes", []) if "mesh" in node}


def tile_inventory(tile, strict):
    region = ROOT / "Data/Regions" / tile
    world = DERIVED / tile / "world"
    if not (region / "route_start.json").is_file() or not (world / "chunk_0_0.glb").is_file():
        raise ValueError(f"{tile}: missing route or anchor GLB")
    manifest = read_json(region / "generated/world_manifest.json")
    result = set()
    extended = 0
    for chunk in manifest["chunks"]:
        glb = world / Path(chunk["file"]).name
        low = glb.with_suffix(".low.glb")
        if not glb.is_file() or not low.is_file():
            raise ValueError(f"{tile}: missing GLB pair for {chunk['id']}")
        instance_file = world / Path(chunk["instances"]["file"]).name
        instances = read_json(instance_file)["instances"]
        if len(instances) != chunk["instances"]["count"]:
            message = f"{tile}: {instance_file.name} disagrees with manifest"
            if strict:
                raise ValueError(message)
            print(f"UNVERIFIED: {message}", file=sys.stderr)
        for item in instances:
            name = item["p"]
            result.add(f"{name}_{int(item.get('v', 0))}" if name.startswith("tree_") else name)
            extended += name.startswith("tree_") and item.get("ground_base_extend_m", 0) > 0
    return result, len(manifest["chunks"]), extended


def external_prototypes():
    trees = set(meshes(read_glb(ART / "vegetation/trees.glb")))
    tree_meta = read_json(ART / "vegetation/trees_meta.json")["trees"]
    trees = {name for name in trees if tree_meta.get(name, {}).get("href_m", 0) > 0}
    landmarks = set()
    for path in (ART / "landmarks").rglob("*.glb"):
        landmarks.update(meshes(read_glb(path)))
    fab = set()
    fab_root = ART / "megascans/_generated"
    manifest = fab_root / "manifest.json"
    if manifest.is_file():
        review = read_json(ROOT / "tools/worldgen/fab/review.json")["items"]
        source = read_json(ROOT / "Data/SourceManifests/fab-megascans-2026-11-10.json")
        pins = {(item["id"], item["sha256"]) for item in source["items"]}
        for item in read_json(manifest)["items"].values():
            name = item.get("prototype") or ""
            ident = name.removeprefix("fab_").replace("_", "-")
            pin = item.get("source_sha256")
            approval = review.get(ident, {})
            models = item.get("models", [])
            if (name.startswith("fab_") and item["status"] == "ready" and models
                    and (ident, pin) in pins and approval.get("status") == "approved"
                    and approval.get("source_sha256") == pin):
                path = (ROOT / models[0]["path"]).resolve()
                if path.is_relative_to(fab_root.resolve()) and path.is_file() and name in meshes(read_glb(path)):
                    fab.add(name)
    return {name for name in trees if name.startswith("tree_")} | {
        name for name in landmarks if not name.startswith("tree_")
    } | fab


def library_meta(path):
    return read_json(path / META_NAME)


def append_prototypes(glb, source, selected):
    """Copy dynamic boards/assemblies from PR.export GLBs, retaining UVs, extras and embedded PNGs."""
    doc, payload = read_glb(source / GLB_NAME, binary=True)
    cache = {}

    def transfer(table, index):
        key = table, index
        if key in cache:
            return cache[key]
        item = deepcopy(doc[table][index])
        if table == "bufferViews":
            offset = item.get("byteOffset", 0)
            target = glb._view(payload[offset:offset + item["byteLength"]], item.get("target"), item.get("byteStride"))
        else:
            target_table = getattr(glb, {"materials": "gmats"}.get(table, table))
            if table == "accessors":
                item["bufferView"] = transfer("bufferViews", item["bufferView"])
            elif table == "images":
                item["bufferView"] = transfer("bufferViews", item["bufferView"])
            elif table == "textures":
                item["source"] = transfer("images", item["source"])
                item["sampler"] = 0  # PR.export uses the single sampler from GLB.bytes().
            elif table == "materials":
                texture = item["pbrMetallicRoughness"].get("baseColorTexture")
                if texture:
                    texture["index"] = transfer("textures", texture["index"])
            elif table == "meshes":
                for primitive in item["primitives"]:
                    primitive["attributes"] = {k: transfer("accessors", v) for k, v in primitive["attributes"].items()}
                    primitive["indices"] = transfer("accessors", primitive["indices"])
                    primitive["material"] = transfer("materials", primitive["material"])
            target = len(target_table)
            target_table.append(item)
        cache[key] = target
        return target

    for name, node in meshes(doc).items():
        prototype, _, suffix = name.rpartition(".")
        if name in selected or (suffix in {"lod1", "lod2", "col", "contact"} and prototype in selected):
            glb.nodes.append({**node, "mesh": transfer("meshes", node["mesh"])})


def write_library(base, dest, sources, needed):
    from terrain_mesh.gltf import GLB

    doc, payload = base
    glb = GLB({})
    glb.bin = bytearray(payload)
    for table, attr in (("bufferViews", "views"), ("materials", "gmats"), ("nodes", "nodes"),
                        ("meshes", "meshes"), ("accessors", "accessors"), ("images", "images"), ("textures", "textures")):
        setattr(glb, attr, list(doc.get(table, [])))
    meta = library_meta(dest)
    for source, names in sources:
        if not names:
            continue
        append_prototypes(glb, source, names)
        previous = library_meta(source)
        meta["prototypes"].update({name: previous["prototypes"][name] for name in sorted(names)})
        materials = {mat for name in names for mat in previous["prototypes"][name]["materials"]}
        for code, dimensions in previous["boards_m"].items():
            if f"sign_{code}" in materials:
                meta["boards_m"].setdefault(code, dimensions)
    dest.joinpath(GLB_NAME).write_bytes(glb.bytes(doc["scenes"][0]["extras"]))
    dest.joinpath(META_NAME).write_text(json.dumps(meta, sort_keys=True, indent=1) + "\n", encoding="utf-8")
    # Re-open the published pair to check the same node names that GlbReader.Find uses.
    missing = needed - (set(meshes(read_glb(dest / GLB_NAME))) & set(library_meta(dest)["prototypes"]))
    if missing:
        raise ValueError(f"{dest}: missing prototypes {sorted(missing)}")


def generate(stage, street):
    sys.path.insert(0, str(ROOT / "tools/worldgen"))
    from streetscape import export as PR, signs as SG

    source_shared = ART / "props"
    shared = stage / "shared"
    codes = set(SG.KNOWN) | {name.removeprefix("plate_") for names in street.values()
                            for name in names if name.startswith("plate_")}
    # Boards are tile-dependent, including dimension variants with the same name. Preserve the original
    # compiled nodes and PNGs below, since passing baked faces to PR.export would weather them twice.
    PR.export(codes, {}, shared / "props")
    base = read_glb(shared / "props" / GLB_NAME, binary=True)
    static = set(library_meta(shared / "props")["prototypes"])
    dynamic_sources = {}
    shared_needed = set().union(*street.values(), {"lamp_heritage_4m"})
    for tile, needed in street.items():
        source = source_shared if tile == REFERENCE else DERIVED / tile / "props"
        if not (source / GLB_NAME).is_file():
            source = source_shared
        dynamic = needed - static
        if not dynamic:
            continue
        available = set(library_meta(source)["prototypes"])
        if dynamic - available:
            raise ValueError(f"{tile}: missing dynamic prototypes in {source}: {sorted(dynamic - available)}")
        dynamic_sources[tile] = (source, dynamic)

    # Shared chooses the C geometry on name collisions. Each non-C import keeps its local geometry
    # and sign faces, matching ADR 0174. Used geometry in that tile must never depend on union order.
    seen = set()
    union = []
    for source, dynamic in (dynamic_sources[tile] for tile in [REFERENCE, *sorted(street.keys() - {REFERENCE})]
                            if tile in dynamic_sources):
        union.append((source, dynamic - seen))
        seen.update(dynamic)

    for tile, needed in street.items():
        if tile == REFERENCE:
            continue
        if tile not in dynamic_sources:
            continue
        dest = stage / "regions" / tile / "props"
        dest.mkdir(parents=True, exist_ok=True)
        shutil.copy2(shared / "props" / META_NAME, dest / META_NAME)
        write_library(base, dest, [dynamic_sources[tile]], needed | {"lamp_heritage_4m"})
    write_library(base, shared / "props", union, shared_needed)
    for source, names in union:
        if not names:
            continue
        prototypes = library_meta(source)["prototypes"]
        for material in sorted({m for name in names for m in prototypes[name]["materials"]}):
            if material.startswith("sign_"):
                png = material.removeprefix("sign_") + ".png"
                original = source.parent / "signs" / png
                target = shared / "signs" / png
                if original.is_file() and not target.exists():
                    shutil.copy2(original, target)
    print(f"PR.export: {len(codes)} sign codes, {len(static)} generated prototypes, "
          f"{len(seen)} preserved dynamic prototypes, {len(dynamic_sources.keys() - {REFERENCE})} local variants.")


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--stage", type=Path)
    parser.add_argument("--inventory-only", action="store_true")
    parser.add_argument("--queue-file", type=Path, help="Jawny inwentarz pełnego importu #12.")
    args = parser.parse_args()
    if not args.stage and not args.inventory_only:
        parser.error("supply --stage or --inventory-only")
    queue_file = args.queue_file or HERE / "queue-full.csv"
    with queue_file.open(encoding="utf-8-sig", newline="") as source:
        tiles = [entry["tile"] for entry in csv.DictReader(source)]
    if not tiles or len(set(tiles)) != len(tiles) or (args.queue_file is None and len(tiles) != 54):
        raise ValueError(f"{queue_file}: invalid tile inventory.")
    external = external_prototypes()
    street = {}
    all_names = set()
    chunks = 0
    bases = {}
    for tile in tiles:
        names, count, bases[tile] = tile_inventory(tile, strict=not args.inventory_only)
        chunks += count
        all_names.update(names)
        if missing_trees := {name for name in names - external if name.startswith("tree_")}:
            raise ValueError(f"{tile}: missing vegetation prototypes: {sorted(missing_trees)}")
        street[tile] = names - external
    before = set(meshes(read_glb(ART / "props" / GLB_NAME))) & set(library_meta(ART / "props")["prototypes"])
    needed = set().union(*street.values(), {"lamp_heritage_4m"})
    print(f"Inventory: {len(tiles)} tiles, {chunks} chunks, {len(all_names)} unique instance IDs, "
          f"{len(all_names & external)} external, {len(set().union(*street.values()))} street. "
          f"Shared before: {len(needed & before)}/{len(needed)} required street IDs; "
          f"lamp_heritage_4m={'yes' if 'lamp_heritage_4m' in before else 'no'}.")
    print(f"Plant base input: {sum(bases.values())} instances in {sum(count > 0 for count in bases.values())} tiles.")
    if not args.inventory_only:
        stage = args.stage.resolve()
        generate(stage, street)
        (stage / "plant-bases.json").write_text(json.dumps(bases, indent=2) + "\n", encoding="utf-8")
        print(f"Shared after: {len(needed)}/{len(needed)} required street IDs; validated all {len(tiles)} tiles.")


if __name__ == "__main__":
    main()
