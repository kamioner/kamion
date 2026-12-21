"""GRF1/KtlRoot (36d11241af) vs RegionImporter low GLB, metres along seam and into scene."""
import csv
import json
import sys
from pathlib import Path

import numpy as np
from shapely.geometry import LineString, Polygon
from shapely.ops import unary_union

from ktl import heights, schema
from qa.route_obstacles import read_glb, SURFACE_MATS


def section(tris, depth):
    return tris[(tris[:, :, 1].min(1) <= depth) & (tris[:, :, 1].max(1) >= depth)]


def ray(tris, x, y):
    a, b, c = tris.transpose(1, 0, 2)
    u, v = b-a, c-a
    det = u[:, 0]*v[:, 1]-u[:, 1]*v[:, 0]
    with np.errstate(divide="ignore", invalid="ignore"):
        s = ((x-a[:, 0])*v[:, 1]-(y-a[:, 1])*v[:, 0])/det
        t = ((y-a[:, 1])*u[:, 0]-(x-a[:, 0])*u[:, 1])/det
        ok = (s >= -1e-9) & (t >= -1e-9) & (s+t <= 1+1e-9)
        return (a[:, 2]+s*u[:, 2]+t*v[:, 2])[ok].max(initial=-np.inf)


def scene(region, north):
    ground, road, asphalt = [], [], []
    for i in range(8):
        chunk = f"{i}_7" if north else f"0_{i}"
        path = Path("Data/raw/derived")/region/"world"/f"chunk_{chunk}.low.glb"
        for name, mat, v, faces in read_glb(path, {"terrain_lod2", "road_collision"}):
            e, n, z = v.T
            x, d = (e, n) if north else (-n, e)
            tri = np.column_stack((x+1024, d+1024, z))[faces]
            tri = tri[tri[:, :, 1].min(1) < 14]
            if name == "terrain_lod2":
                ground.extend(tri)
            elif mat in SURFACE_MATS:
                road.extend(tri)
                if mat == "collision_asphalt":
                    asphalt.extend(tri)
    return np.array(ground), np.array(road).reshape(-1, 3, 3), asphalt


def tile(z, graph, north, output, replay):
    # TerrainJobs diagonal NE-SW in the north-to-south array.
    diag = [[0, 1, 2], [1, 3, 2]] if north else [[0, 1, 3], [0, 3, 2]]
    bands = []
    for j in range(7):
        grid = (z if north else z.T[::-1])[j:j+2]
        assert not grid.mask.any()
        a, b = [np.column_stack((np.arange(1025)*2, np.full(1025, -2*(i+j)), row.data/100))
                for i, row in enumerate(grid)]
        cells = np.stack((a[:-1], a[1:], b[:-1], b[1:]), axis=1)
        bands.extend(cells[:, diag].reshape(-1, 3, 3))
    ground = np.array(bands)
    road, axes, asphalt = [], [], []
    for edge in graph["edges"]:
        kind = edge["highway"]
        w = 3.5 if kind in ("primary", "trunk", "motorway") else 1.75 if kind in ("service", "track") else 3.
        points = np.array(edge["coords_cm4"], np.float32)*np.float32(.04)
        if not north:
            points = np.column_stack((2048-points[:, 1], points[:, 0]))
        points[:, 1] -= 2048
        for p, q in zip(points, points[1:]):
            length = np.linalg.norm(q-p)
            if not length or max(p[1], q[1]) < -w-.8:
                continue
            if max(p[1], q[1]) == 0:
                axes.append(float(max((p, q), key=lambda v: v[1])[0]))
            right = np.array([q[1]-p[1], p[0]-q[0]])/length
            prev = None
            for xy in np.linspace(p, q, int(np.ceil(length/2))+1):
                x, y = xy/2
                i, j = min(1023, int(x)), min(1023, int(-y))
                values = (z if north else z.T[::-1])[j:j+2, i:i+2]
                if -y > 11:
                    prev = None
                    continue
                assert not values.mask.any()
                h = np.array([1+y+j, -y-j]) @ values.data @ [1-x+i, x-i]
                row = np.round(np.column_stack((xy+np.outer([-w-.75, -w, 0, w, w+.75], right),
                                                h/100+np.array([.0425, .08, .08, .08, .0425]))), 2)
                if not north and max(p[1], q[1]) == 0:
                    end = p if p[1] == 0 else q
                    for k, (along, depth, up) in enumerate(row):
                        values = [(1024-end[0])*100, (1024+xy[1])*100, (1024-xy[0])*100,
                                  int(q[1]==0), k, (1024+depth)*100, up*100, (1024-along)*100]
                        print(*np.rint(values).astype(int), file=output)
                        if replay is not None:
                            e, h, n = next(replay)/100
                            row[k] = [1024-n, e-1024, h]
                if prev is not None:
                    for k in range(4):
                        pair = [[prev[k], row[k], row[k+1]], [prev[k], row[k+1], prev[k+1]]]
                        for tri in pair:
                            u, v = np.diff(np.array(tri)[:, :2], axis=0)
                            assert np.linalg.det([u,v]) < 0, tri
                        road.extend(pair)
                        if k in (1, 2):
                            asphalt.extend(pair)
                prev = row
    return ground, np.array(road).reshape(-1, 3, 3), axes, asphalt


def cuts(tris, d):
    line = LineString([(0, d), (2048, d)])
    hits = unary_union([Polygon(np.array(t)[:, :2]).intersection(line) for t in tris])
    if hits.is_empty:
        return
    from shapely.ops import linemerge
    if hits.geom_type == "MultiLineString":
        hits = linemerge(hits)
    for part in getattr(hits, "geoms", [hits]):
        l, _, r, _ = part.bounds
        yield from (l, (l+r)/2, r)


def run(folder, region, suffix, output, replay):
    north = region == "dw678-11"
    header, sections = schema.decode((folder/f"podlaskie-{suffix}.ktl").read_bytes())
    z = heights.unpack(sections[4][2], header.base_evrf_cm)[0]
    sg, sr, sa = scene(region, north)
    path = folder/f"podlaskie-{suffix}.ktl"
    if replay is not None:
        for i in [1, 4]:
            assert Path(str(path)+"."+str(i)).read_bytes() == sections[i][2]
    kg, kr, axes, ka = tile(z, json.loads(sections[1][2][4:]), north, output, replay)
    if replay is not None and not north:
        lips = np.loadtxt(folder/"lips.txt").reshape(-1, 3, 3)
        for t in lips:
            for v in t[[0, 2]]:
                assert np.linalg.norm(sr.reshape(-1, 3)-v, axis=1).min() < .001
        kr = np.concatenate((kr, lips))
    # Feed the exact same triangle buffers to the .NET vehicle solver.
    all_tri = np.concatenate((sg, sr, kg, kr))
    for centre in ([301] if north else [49, 1624]):
        local = all_tri[(all_tri[:, :, 0].min(1)<centre+16) & (all_tri[:, :, 0].max(1)>centre-16)]
        local.astype("<f8").tofile(folder/f"{centre}.bin")
    sg, sr, kg = section(sg, .05), section(sr, .05), section(kg, -.05)
    extra = sorted(set(axes + list(cuts(sa, .05)) + list(cuts(ka, -.05))))
    if replay is not None:
        old = np.loadtxt(Path(__file__).with_name(region+".csv"), skiprows=1, delimiter=",")
        extra = sorted(set(extra+list(old[1024:, 0])))
    print(region, "axes", axes, "cuts", extra)
    data = []
    for x in list(range(1, 2048, 2))+extra:
        a, b = ray(sg, x, .05), ray(kg, x, -.05)
        # Oblique end caps can extend into the scene.
        c, d = max(a, ray(sr, x, .05), ray(kr, x, .05)), max(b, ray(kr, x, -.05), ray(sr, x, -.05))
        data.append((x, a, b, c, d, abs(a-b), abs(c-d)))
    with open(Path(__file__).with_name(region+("-fit" if replay is not None else "")+".csv"), "w", newline="") as f:
        writer = csv.writer(f)
        writer.writerow("along,sceneTerrain,ktlTerrain,sceneTop,ktlTop,terrainDelta,topDelta".split(","))
        writer.writerows(data)
    for group in (data[:1024], data[1024:]):
        if group:
            assert np.isfinite(group).all()
            if replay is not None:
                assert max(max(r[-2:]) for r in group) <= .02
            print(len(group), "terrain", max(r[-2] for r in group), "worst", max(group, key=lambda r:r[-1]),
                  "fail", sum(r[-1] > .02 for r in group))


if __name__ == "__main__":
    folder = Path(sys.argv[1])
    replay = iter(np.loadtxt(folder/"fit.txt")) if "--fit" in sys.argv else None
    output = (folder/"rows.txt").open("w")
    for pair in [("dw678-11", "092-092"), ("knyszyn-w", "090-108")]:
        run(folder, *pair, output, replay)
    output.close()
    assert replay is None or next(replay, None) is None
