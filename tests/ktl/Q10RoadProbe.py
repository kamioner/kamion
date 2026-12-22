"""Run after Q10RoadOffline.ps1. XZ overlap depth and vertical collider probes in metres."""
from pathlib import Path
from collections import Counter
import numpy as np
import shapely as sh

root = Path("artifacts/codex-ktl-q10-03-s25/probe")
seams = {}
failures = 0


def profiles(path):
    data = np.fromfile(path.with_suffix(".rows"), "<i4")
    while len(data):
        end = 1+3*data[0]
        yield data[1:end].reshape(-1, 5, 3)*.01
        data = data[end:]


def overlap(t, gravel):
    road = t[~gravel][:, :, [0, 2]]
    shoulder = t[gravel][:, :, [0, 2]]
    i, j = sh.STRtree(sh.polygons(road)).query(sh.polygons(shoulder))
    # Separating axes of both projected triangles. WORKING_VALUE 0.2 mm
    # covers rounding at +/-1024 m. Ignore touches and report max penetration.
    def depth(a, b):
        d = np.roll(a, -1, axis=1)-a
        x, y = (b[:, None]-a[:, :, None]).transpose(3, 0, 1, 2)
        return ((d[:, :, 1, None]*x-d[:, :, 0, None]*y).max(2)/np.linalg.norm(d, axis=2)).min(1)
    result = np.minimum(depth(road[j], shoulder[i]), depth(shoulder[i], road[j]))
    return (result > .0002).sum(), result.max(initial=0)


def cast(t, probes):
    xz = t[:, :, [0, 2]]
    i, j = sh.STRtree(sh.polygons(xz)).query(sh.points(probes), predicate="intersects")
    a, b, c = xz[j].transpose(1, 0, 2)

    def det(x, y):
        return x[:, 0]*y[:, 1]-x[:, 1]*y[:, 0]

    d = det(b-a, c-a)
    u = det(probes[i]-a, c-a)/d
    v = det(b-a, probes[i]-a)/d
    h = t[j, :, 1]
    result = np.full(len(probes), -np.inf)
    np.maximum.at(result, i, h[:, 0]+u*(h[:, 1]-h[:, 0])+v*(h[:, 2]-h[:, 0]))
    return result


for path in sorted(root.glob("podlaskie-*.bin")):
    tile = path.stem[-7:]
    raw = np.fromfile(path, "<f4").reshape(-1, 3, 4).astype(float)
    t = raw[:, :, :3]
    gravel = raw[:, 0, 3] == 1
    bad, depth = overlap(t, gravel)
    arms = [q[::direction] for q in profiles(path) for direction in (1, -1)]
    # Rebuild the original four quads per interval before adding junction caps.
    base = []
    for q in arms[::2]:
        for k in range(4):
            a, b = q[:-1, k], q[1:, k]
            c, d = q[1:, k+1], q[:-1, k+1]
            base.append(np.stack((a, b, c, a, c, d), axis=1).reshape(-1, 3, 3))
    mask = np.concatenate([np.full(len(r), i % 4 in (0, 3)) for i, r in enumerate(base)])
    original = np.concatenate(base).astype("f").astype(float)
    before, _ = overlap(original, mask)
    if tile == "092-089":
        point = sh.Point(18317*.04-1024, 51110*.04-1024)
        clearance = sh.distance(sh.polygons(t[:, :, [0, 2]]), point).min()
        print("post clearance to nearest road or shoulder (m)", round(clearance, 4))
        assert clearance > .04
        # WORKING_VALUE reject vertical slivers in detail-4.
        local = t[(abs(t[:, 0, 0]+297) < 7) & (t[:, 0, 2] > 1013)]
        delta = local-np.roll(local, 1, axis=1)
        spike = abs(delta[:, :, 1])-.5*np.hypot(delta[:, :, 0], delta[:, :, 2])
        assert spike.max() < .02
    degree = Counter(tuple(q[0, 2, [0, 2]]) for q in arms)
    drive = []
    for q in arms:
        p = q[:, 2][:, [0, 2]]
        if degree[tuple(p[0])] < 3:
            continue
        # WORKING_VALUE traverse first 10 m of each arm, along crown and two wheel paths.
        for a, b, r in zip(p[:6], p[1:7], q[:6]):
            for offset in (-.45, 0, .45):
                start = a+offset*(r[3, [0, 2]]-a)
                drive.extend(start+np.arange(.01, 1, .05)[:, None]*(b-a))
    miss = 0
    if drive:
        pts = np.array(drive)
        failed = pts[~np.isfinite(cast(t, pts))]
        miss = len(failed)
        if miss:
            tree = sh.STRtree(sh.polygons(t[:,:,[0,2]]))
            _, dist = tree.query_nearest(sh.points(failed), return_distance=True)
            print("miss max", dist.max(), "point", failed[dist.argmax()])
    print(tile, "baseline", before, "intersections", bad, "max_mm", round(depth*1000, 4),
          "junctions", sum(n >= 3 for n in degree.values()), "samples", len(drive), "MISS", miss)
    failures += bad+miss
    if tile.startswith("092-"):
        seams[int(tile[-3:])] = (t, degree)

for k in range(88, 93):
    north, a = seams[k]
    south, b = seams[k-1]
    x = sorted(x for x, z in a if z == -1024 and (x, 1024) in b)
    if not x:
        continue
    strip = np.concatenate([north, south-[0, 0, 2048]])
    v = np.array([[e+dx, -1024+dz] for e in x for dx in (-.75, 0, .75) for dz in (-.05, .05)])
    h = cast(strip, v).reshape(-1, 2)
    diff = np.abs(h[:, 0]-h[:, 1])
    bad = (~np.isfinite(diff) | (diff > .02+1e-6)).sum()
    print("seam", k, "pairs", len(h), "MISS", (~np.isfinite(h)).sum(), "max_cm", round(diff.max()*100, 4), "bad", bad)
    failures += bad
assert failures == 0, failures
