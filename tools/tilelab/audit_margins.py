from pathlib import Path
from ktl.road_profiles import load, width
import struct, sys
import shapely as sh
import numpy as np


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
          len(pieces)-len(set(p.normalize().wkb for p in pieces)),
          shared.length/25, len(water),len(roads))
    if pieces:
        from shapely.ops import nearest_points
        axis = sh.union_all([sh.LineString(e["coords_cm4"]) for e in graph["edges"]])
        print("nearest road and margin in local metres", [(p.x/25-1024,p.y/25-1024) for p in nearest_points(axis,shared)])
        print("chains", [p.length/25 for p in sh.get_parts(shared)])
    if len(sys.argv) > 2:
        # Compare KtlMargins ink after road exclusion with exact texel centres.
        indices = np.loadtxt(Path(sys.argv[2]) / (path.stem[-7:] + ".txt"), dtype=int, ndmin=1) if pieces else []
        if len(indices):
            x, y = (indices % 1024)*50+25, (indices // 1024)*50+25
            field = sh.union_all([sh.build_area(line) for _, line in fields])
            keep = sh.intersects_xy(field, x, y)
            print("ink, water, outside field", len(indices), sh.intersects_xy(sh.union_all(water), x, y).sum(), (~keep).sum())
            painted = sh.union_all(sh.box(x[keep]-25, y[keep]-25, x[keep]+25, y[keep]+25))
            support = sh.union_all(sh.box(x[keep]-50, y[keep]-50, x[keep]+50, y[keep]+50))
            print("outside bilinear support m", shared.difference(support).length/25)
            gaps = shared.difference(painted)
            print("uncovered segments, metres", len(sh.get_parts(gaps)), gaps.length/25)
            if gaps.length:
                print(gaps.wkt, "distance m to chain end, water, road buffer",
                      [gaps.distance(m)/25 for m in (shared.boundary, sh.union_all(water), sh.union_all(roads))])
    for name, mask in (("water", water), ("roads", roads)):
        cut = shared.intersection(sh.union_all(mask))
        print(name, len([p for p in sh.get_parts(cut) if p.length]), cut.length/25)


for tile in ("109-078", "082-085", "087-063", "080-080"):
    audit(Path(sys.argv[1])/f"podlaskie-{tile}.ktl")
