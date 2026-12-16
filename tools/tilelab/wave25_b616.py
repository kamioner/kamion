"""B-616. CSV na stdout, delta = GLB - KTL1. Para o wspólnym rdzeniu nazwy.

Opcjonalne --ids to JSON eksportera, np. {"houses:0":"h7"} (indeksy od
zera w kolejności pack.py, graph/houses/instances/cameras, instancje
numerowane globalnie). KTL1 nie przechowuje ID. Używać wyłącznie mapy
z tego samego eksportu. GLB wymaga unikalnego node.extras.id.
Jednostką rozliczenia geometrii jest bufferView, także przy przeplocie.
"""
import argparse
from collections import Counter, defaultdict
import csv
import json
from pathlib import Path
import struct
import sys


class Reader:
    def __init__(self, data):
        self.data = memoryview(data)
        self.pos = 0

    def take(self, n):
        start = self.pos
        if n < 0 or start + n > len(self.data):
            raise ValueError(f"ucięty plik przy {start}")
        self.pos += n
        return self.data[start:self.pos]

    def read(self, fmt):
        spec = struct.Struct("<" + fmt)
        return spec.unpack(self.take(spec.size))


def identifier(value):
    return str(value) if type(value) in (str, int) and str(value).strip() else None


def ktl(data, ids):
    r = Reader(data)
    if r.take(4) != b"KTL1":
        raise ValueError("oczekiwano KTL1")
    out = Counter({"header": 4})
    pending = dict(ids)
    counts = Counter(map(identifier, ids.values()))

    def count():
        out["header"] += 4
        return r.read("I")[0]

    def record(section, i, size):
        r.take(size)
        key = identifier(pending.pop(f"{section}:{i}", None))
        label = "object/" + key if key and counts[key] == 1 else "unassigned/" + section
        out[label] += size

    for i in range(count()):
        points = r.read("4H")[3]
        out["header"] += 8
        record("graph", i, points * 6)
    for _ in range(32 * 32):
        step, = r.read("B")
        if step not in (2, 8):
            raise ValueError("błędny krok terenu")
        out["header"] += 1
        out["unassigned/terrain"] += len(r.take(2 * (64 // step + 1)**2))
    for i in range(count()):
        record("houses", i, 15)
    index = 0
    for _ in range(count()):
        _, _, length, points = r.read("BBBH")
        out["header"] += 5
        out["shared/models"] += len(r.take(length))
        for _ in range(points):
            record("instances", index, 10)
            index += 1
    for i in range(3):
        record("cameras", i, 24)
    if pending or r.pos != len(data):
        raise ValueError("nadmiarowe ID lub bajty KTL1")
    return out


def geometry(doc, size):
    nodes = doc.get("nodes", [])
    keys = [identifier((n.get("extras") or {}).get("id")) for n in nodes]
    counts = Counter(keys)
    owners = defaultdict(list)
    for node, key in zip(nodes, keys):
        if "mesh" in node:
            owners[node["mesh"]].append(key)
    usage = defaultdict(set)
    for i, mesh in enumerate(doc.get("meshes", [])):
        refs = owners[i]
        key = refs[0] if len(refs) == 1 else None
        label = "shared/geometry" if len(refs) > 1 else "unassigned/geometry"
        if key and counts[key] == 1:
            label = "object/" + key
        for prim in mesh["primitives"]:
            indices = list(prim["attributes"].values())
            if "indices" in prim:
                indices.append(prim["indices"])
            for target in prim.get("targets", []):
                indices.extend(target.values())
            for index in indices:
                acc = doc["accessors"][index]
                if "bufferView" in acc:
                    usage[acc["bufferView"]].add((i, label))
                for part in ("indices", "values"):
                    if "sparse" in acc:
                        usage[acc["sparse"][part]["bufferView"]].add((i, label))
    for image in doc.get("images", []):
        if "bufferView" in image:
            usage[image["bufferView"]].add((-1, "shared/images"))

    # Sweep po granicach widoków. Ten sam mesh może używać kilku aliasów.
    events = defaultdict(list)
    for i, view in enumerate(doc.get("bufferViews", [])):
        if view["buffer"] != 0:
            continue
        a = view.get("byteOffset", 0)
        b = a + view["byteLength"]
        if not 0 <= a < b <= size:
            raise ValueError("bufferView poza BIN")
        for owner in usage[i] or {(None, "unassigned/geometry")}:
            events[a].append((owner, 1))
            events[b].append((owner, -1))
    out = Counter()
    active = Counter()
    last = 0
    events[size]
    for pos in sorted(events):
        if active:
            label = next(iter(active))[1] if len(active) == 1 else "shared/geometry"
        else:
            label = "unassigned/bin"
        out[label] += pos - last
        for owner, delta in events[pos]:
            active[owner] += delta
            if not active[owner]:
                del active[owner]
        last = pos
    return out


def glb(data):
    r = Reader(data)
    if r.read("4sII") != (b"glTF", 2, len(data)):
        raise ValueError("błędny nagłówek lub długość GLB")
    out = Counter(header=12)
    doc = None
    binary = False
    while r.pos < len(data):
        n, kind = r.read("I4s")
        out["header"] += 8
        chunk = r.take(n)
        if n % 4:
            raise ValueError("brak wyrównania GLB")
        if doc is None:
            if kind != b"JSON":
                raise ValueError("brak JSON")
            raw = bytes(chunk).rstrip(b" ")
            doc = json.loads(raw)
            out["unassigned/json"] += len(raw)
            out["alignment"] += n - len(raw)
        elif kind == b"BIN\0":
            if binary:
                raise ValueError("drugi BIN")
            binary = True
            size = doc["buffers"][0]["byteLength"]
            if not 0 <= n - size <= 3:
                raise ValueError("błędna długość BIN")
            out["alignment"] += n - size
            out.update(geometry(doc, size))
        else:
            out["unassigned/chunks"] += n
    if doc is None or (not binary and any("uri" not in b for b in doc.get("buffers", []))):
        raise ValueError("niepełny GLB")
    return out


def compare(scene, tile, ids=None):
    if scene.stem != tile.stem:
        raise ValueError("różne nazwy wycinków")
    a, b = scene.read_bytes(), tile.read_bytes()
    left, right = glb(a), ktl(b, ids or {})
    if sum(left.values()) != len(a) or sum(right.values()) != len(b):
        raise ValueError("niezgodny bilans")
    rows = [(k, left[k], right[k], left[k] - right[k]) for k in left + right]
    return sorted(rows, key=lambda row: (-abs(row[3]), row[0]))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("scene", type=Path)
    parser.add_argument("tile", type=Path)
    parser.add_argument("--ids", type=Path)
    args = parser.parse_args()
    try:
        rows = compare(args.scene, args.tile, json.loads(args.ids.read_bytes()) if args.ids else {})
    except (OSError, ValueError, KeyError, IndexError, TypeError, AttributeError) as exc:
        parser.error(str(exc))
    writer = csv.writer(sys.stdout, lineterminator="\n")
    writer.writerow(["category", "glb_bytes", "ktl_bytes", "delta_bytes"])
    writer.writerows(rows)


if __name__ == "__main__":
    main()
