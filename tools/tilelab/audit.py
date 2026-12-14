"""Rozłączne bajty plików i bufferViews GLB, bez dekodowania siatek."""
from collections import Counter
import json
from pathlib import Path
import struct
import re

OUT = Path("artifacts/codex-swiat-runtime-s25")
ROOT = Path("C:/Users/matma/Documents/Claude/kamion/artifacts")
BUILD = Path("E:/kamion-wt/build12-s25")
WORLD = BUILD / "game/Assets/_Generated/World"


def glb(file, totals):
    with file.open("rb") as stream:
        magic, version, size, length, kind = struct.unpack("<4sIIII", stream.read(20))
        assert magic == b"glTF" and version == 2 and size == file.stat().st_size
        data = json.loads(stream.read(length))
    seen = set()
    tier = "Low" if ".low." in file.name else "High"
    for mesh in data["meshes"]:
        label = mesh.get("name", "").lower()
        group = next((key for key, pattern in [
            ("collision", "colli"), ("terrain", "terrain"), ("buildings", "building|roof|facade"),
            ("roads", "road|marking|junction|curb"), ("vegetation", "tree|forest|veget|grass")
        ] if re.search(pattern, label)), "other")
        for prim in mesh["primitives"]:
            for index in [*prim["attributes"].values(), prim.get("indices")]:
                if index is None:
                    continue
                view = data["accessors"][index]["bufferView"]
                if view not in seen:
                    seen.add(view)
                    n = data["bufferViews"][view]["byteLength"]
                    totals[tier + "/" + group] += n
                    size -= n
    totals[tier + "/overhead"] += size


def audit(folder):
    totals = Counter()
    size = 0
    for f in folder.rglob("*"):
        if not f.is_file() or f.suffix == ".meta":
            continue
        n = f.stat().st_size
        size += n
        if f.suffix == ".glb" and f.parent.name == "world":
            glb(f, totals)
            continue
        key = f.relative_to(folder).parts[0]
        if f.suffix == ".unity":
            key = "scene/" + ("High" if "_High" in f.name else "Low")
        elif key == "Meshes":
            key += "/" + f.parent.name
        elif key.startswith("instances_") or f.name.startswith("instances_"):
            key = "instances"
        elif f.name.startswith(("ortho", "heightmap")):
            key = f.name.split("_")[0]
        totals[key] += n
    assert size == sum(totals.values()) and size
    return dict(total=size, **totals)


if __name__ == "__main__":
    graph = json.loads(Path("game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming/tile_graph.json").read_bytes())
    result = {}
    for tile in ["bialystok-bojary", "bialystok-wygoda", "knyszyn-w"]:
        entry = next(x for x in graph["tiles"] if x["id"] == tile)
        result[tile] = dict(products=audit(Path("Data/raw/derived") / tile), unity=audit(WORLD / tile),
                            memory={k: v for k, v in entry.items() if "Memory" in k})
    for path in [ROOT / "produkty-podlasie/podlaskie-102-083/Data/raw/derived/podlaskie-102-083",
                 ROOT / "codex-bialystok-produkty2-s25/produkty/Data/raw/derived/bialystok-bagnowka-sowlany"]:
        result[path.name] = dict(products=audit(path))
    (OUT / "audit.json").write_text(json.dumps(result, indent=2))

