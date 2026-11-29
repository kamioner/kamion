import csv
import json
import struct
from pathlib import Path

repo = Path.cwd()
proof = repo / "artifacts/codex-knav-v2-s25"
production = repo / "game/Assets/_Project/UI/Resources/CabDisplay/Nav"
catalog = json.loads((repo / "game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json").read_text(encoding="utf-8"))
regions = next(row["regions"] for row in catalog["sets"] if row["name"] == "d67-full")

def read(path):
    data = path.read_bytes()
    magic, version = struct.unpack_from("<4sH", data)
    assert magic == b"KNAV" and version in (1, 2), path
    offset = 22
    def take(size):
        nonlocal offset
        start = offset
        offset += size
        assert offset <= len(data), path
        return data[start:offset]
    def unpack(fmt):
        return struct.unpack(fmt, take(struct.calcsize(fmt)))
    names = [take(unpack("<H")[0]) for _ in range(unpack("<H")[0])]
    roads = []
    for _ in range(unpack("<H")[0]):
        source = take(1) if version == 2 else b""
        header = take(10)
        points, = struct.unpack_from("<H", header, 8)
        roads.append((source, header, take(points * 8)))
    buildings = []
    for _ in range(unpack("<H")[0]):
        source = take(1) if version == 2 else b""
        points = take(unpack("<H")[0] * 8)
        tris = take(unpack("<H")[0] * 6)
        buildings.append((source, points, tris))
    route_offset = offset
    source = take(1) if version == 2 else b""
    count, = unpack("<I")
    route = take(count * 12)
    assert offset == len(data), path
    return dict(data=data, bounds=data[6:22], names=names, roads=roads, buildings=buildings,
                route_offset=route_offset, route=(source, route), points=count)

if __name__ == "__main__":
    import sys
    target = proof / ("knav-generated" if len(sys.argv) == 1 else sys.argv[1])
    rows = []
    for region in regions:
        path = region + ".bytes"
        if not (target / path).is_file():
            continue
        a = read(proof / "knav-v1" / path)
        b = read(target / path)
        rows.append([region, len(a["roads"]), len(b["roads"]), len(a["buildings"]), len(b["buildings"]),
                     a["points"], b["points"],
                     [r[1:] for r in a["roads"]] == [r[1:] for r in b["roads"]],
                     [r[1:] for r in a["buildings"]] == [r[1:] for r in b["buildings"]],
                     a["route"][1] == b["route"][1], a["bounds"] == b["bounds"], a["names"] == b["names"],
                     len(a["data"]), len(b["data"])])
    with (proof / ("porownanie-" + target.name + ".csv")).open("w", encoding="utf-8", newline="") as f:
        out = csv.writer(f)
        out.writerow(["region", "drogi_v1", "drogi_v2", "obrysy_v1", "obrysy_v2", "punkty_v1", "punkty_v2",
                      "bajty_drog_zgodne", "bajty_obrysow_zgodne", "bajty_trasy_zgodne", "granice_zgodne",
                      "slownik_zgodny", "bajty_v1", "bajty_v2"])
        out.writerows(rows)
    print("regiony", len(rows), "sumy", [sum(r[i] for r in rows) for i in (1,2,3,4,5,6,12,13)])
    for row in rows:
        if row[1] != row[2] or row[3] != row[4] or row[5] != row[6] or not all(row[7:12]):
            print(*row[:-2])
