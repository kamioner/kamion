from pathlib import Path
from ktl.road_profiles import load, width
import struct, sys
import shapely as sh
from collections import Counter


def audit(path):
    _, sections, graph = load(path)
    data = sections[3][2]
    offset = 0

    def read(fmt):
        nonlocal offset
        result = struct.unpack_from("<"+fmt, data, offset)
        offset += struct.calcsize("<"+fmt)
        return result

    fields = []
    water = []
    for _ in range(read("I")[0]):
        source, kind, _, _, n = read("QBBHI")
        rings = [[read("HH") for _ in range(read("I")[0])] for _ in range(n)]
        polygon = sh.Polygon(rings[0], rings[1:])
        if kind == 1 and source:
            fields.append((source, polygon.boundary))
        if kind == 5:
            water.append(polygon)
    assert offset == len(data)
    roads = []
    for edge in graph["edges"]:
        half = edge.get("half_width_cm", width(edge["highway"])) / 100
        roads.append(sh.LineString(edge["coords_cm4"]).buffer((half+.75+2**.5)*25))
    pieces = []
    for i, (a, line) in enumerate(fields):
        for b, other in fields[:i]:
            if a != b:
                pieces.extend(p for p in sh.get_parts(line.intersection(other)) if p.length)
    shared = sh.line_merge(sh.union_all(pieces))
    print(path.stem, len(fields), len(set(a for a,_ in fields)), len(pieces),
          sum(Counter(p.normalize().wkb for p in pieces).values())-len(set(p.normalize().wkb for p in pieces)),
          shared.length/25, len(water),len(roads))
    if pieces:
        from shapely.ops import nearest_points
        axis = sh.union_all([sh.LineString(e["coords_cm4"]) for e in graph["edges"]])
        print("nearest road and margin in local metres", [(p.x/25-1024,p.y/25-1024) for p in nearest_points(axis,shared)])
        print("chains", [p.length/25 for p in sh.get_parts(shared)])
    for mask in (water, roads):
        cut = shared.intersection(sh.union_all(mask))
        print(len([p for p in sh.get_parts(cut) if p.length]), cut.length/25)


for tile in ("109-078", "082-085", "087-063", "080-080"):
    audit(Path(sys.argv[1])/f"podlaskie-{tile}.ktl")

