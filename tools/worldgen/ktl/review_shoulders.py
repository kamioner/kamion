"""Build the Q7 lab overlay from a staged Q5-20 snapshot."""
import argparse
import json
import math
from dataclasses import replace
from hashlib import sha256
from pathlib import Path

from .road_profiles import load, generate, encode, terrain, SIZE


# authored_overrides: EPSG:2180 cm, Q5-20 edge-3 and photos/road.txt.
SEAM = complex(76060220, 57676700)


def clearance(tiles, divisions, repair=False, verify=False):
    """Sample both TileGeometry.Quad triangles. Share corrections across tile origins."""
    sample = terrain(tiles)
    lift = {}
    vertices = []
    stats = {}
    for h, _, graph in tiles:
        origin = complex(h.east_cm, h.north_cm)
        center = origin + complex(SIZE//2, SIZE//2)
        for edge in graph["edges"]:
            for rows in edge["profiles_cm"]:
                village = h.east_cm == 73601100
                target = center + complex(15000, 57500) if village else SEAM
                radius = 2000 if village else 3000  # WORKING_VALUE cm
                fixed = set()
                for row in rows:
                    if not village and center + complex(row[2][0], row[2][2]) == SEAM:
                        fixed.update(center + complex(x, z) for x, _, z in row)
                    for point in row:
                        vertices.append((center + complex(point[0], point[2]), point))
                for a, b in zip(rows, rows[1:]):
                    for k in range(4):
                        for tri in ((a[k], b[k], b[k+1]), (a[k], b[k+1], a[k+1])):
                            points = [center + complex(x, z) for x, _, z in tri]
                            u, v, w = points
                            if abs(u-target) >= radius + (500 if repair else 0):
                                continue
                            label = (h.east_cm, "shoulder" if k in (0, 3) else "asphalt")
                            counts = stats.setdefault(label, [0, 0, 999])
                            y, r, s = [p[1] for p in tri]
                            minimum = 999
                            extra = 0
                            for i in range(divisions+1):
                                for j in range(divisions+1-i):
                                    p = u + ((v-u)*i+(w-u)*j)/divisions
                                    gap = y + ((r-y)*i+(s-y)*j)/divisions - sample(p, origin)
                                    counts[0] += 1
                                    counts[1] += gap <= 0
                                    minimum = min(minimum, gap)
                                    if repair:
                                        # Preserve the measured seam within 1 cm. Distribute
                                        # remaining clearance to the adjoining station.
                                        weight = sum(n for q, n in zip(points, (divisions-i-j, i, j))
                                                     if q in fixed) / divisions
                                        if weight < 1:
                                            extra = max(extra, (2-gap-weight)/(1-weight))
                            counts[2] = min(counts[2], minimum)
                            if repair:
                                for p in points:
                                    # WORKING_VALUE 2 cm above sampled NMT, including rounding.
                                    lift[p] = max(lift.get(p, 0), 1 if p in fixed else math.ceil(extra))
    if repair:
        for p, point in vertices:
            point[1] += lift.get(p, 0)
    else:
        print(stats, flush=True)
        if verify and (len(stats) != 4 or any(row[1] for row in stats.values())):
            raise ValueError("Missing or obstructed review corridor")


def restore_profiles(graph):
    """Retain Q5 heights at every station outside the clearance correction."""
    for edge in graph["edges"]:
        segments = edge.pop("profiles_delta_cm")
        for rows in segments:
            for prev, row in zip(rows, rows[1:]):
                for point, base in zip(row, prev, strict=True):
                    point[:] = [x+y for x, y in zip(point, base, strict=True)]
        edge["profiles_cm"] = segments


def build(snapshot, output):
    paths = [snapshot/f"podlaskie-{tile}.ktl" for tile in
             ("092-090", "092-091", "080-080", "109-078")]
    tiles = [load(p) for p in paths]
    for _, _, graph in tiles[:2]:
        restore_profiles(graph)
    # Legacy roads need one common bisector at each bend (including 26973304).
    generate(tiles[2:])
    for _, _, graph in tiles[2:]:
        for edge in graph["edges"]:
            for rows in edge["profiles_cm"]:
                for row in rows:
                    for outer, inner in ((0, 1), (4, 3)):
                        # WORKING_VALUE 5% over 75 cm, rounded to cm.
                        row[outer][1] = max(row[outer][1], row[inner][1]-4)
    print("Shared joins, before clearance (samples, nonpositive, min cm)")
    clearance(tiles[:3], 10)
    clearance(tiles[:3], 4, True)
    print("After clearance")
    clearance(tiles[:3], 10, verify=True)
    manifest = json.loads((snapshot/"manifest.json").read_text())
    manifest["tiles"] = {p.stem: manifest["tiles"][p.stem] for p in paths}
    output.mkdir(parents=True, exist_ok=False)
    for path, (h, sections, graph) in zip(paths, tiles, strict=True):
        digest = sha256(h.overrides_sha256 + json.dumps(graph, sort_keys=True).encode()).digest()
        data = encode((replace(h, overrides_sha256=digest), sections, graph))
        (output/path.name).write_bytes(data)
        item = manifest["tiles"][path.stem]
        item.update(bytes=len(data), sha256=sha256(data).hexdigest(), over_target=len(data)>2000000)
        item.pop("seconds", None)
        print(path.name, path.stat().st_size, len(data))
    (output/"manifest.json").write_text(json.dumps(manifest, indent=2))


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    for name in ("snapshot", "output"):
        parser.add_argument(name, type=Path)
    build(**vars(parser.parse_args()))

