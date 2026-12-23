"""Offline DW669 geometry and PlayMode survey (run via wgpy from repo root).

Arguments are the odbior3 evidence directory containing private/world and the
S25 evidence directory containing before2.xml and actual{0,25,-25}.csv.
The final private build lives in artifacts/final_s25. Other tiles are read only.
Local axes are east and north relative to the region origin. Yaw is clockwise
from north. Vehicle dimensions come from tractor_4x2_generic.vehicle.json,
curtainsider_tridem_13_6.trailer.json and TractorDimensions.cs. Search bounds,
trajectory sampling, controller gains and safety margins are WORKING_VALUE.
"""

import json
import re
import struct
import sys
from pathlib import Path

import matplotlib.pyplot as plt
import numpy as np
import rasterio
import shapely as sh
import yaml
from matplotlib.collections import PolyCollection
from scipy.ndimage import distance_transform_edt, map_coordinates
from scipy.optimize import least_squares
from scipy.spatial import cKDTree


def mesh(path):
    b = path.read_bytes()
    n = struct.unpack_from("<I", b, 12)[0]
    doc = json.loads(b[20 : 20 + n])

    def read(i):
        a = doc["accessors"][i]
        v = doc["bufferViews"][a["bufferView"]]
        return np.frombuffer(
            b,
            {5126: "<f4", 5125: "<u4", 5123: "<u2"}[a["componentType"]],
            a["count"] * (3 if a["type"] == "VEC3" else 1),
            28 + n + v.get("byteOffset", 0) + a.get("byteOffset", 0),
        )

    for p in next(m for m in doc["meshes"] if m.get("name") == "road_collision")["primitives"]:
        name = doc["materials"][p["material"]]["name"]
        pts = read(p["attributes"]["POSITION"]).reshape(-1, 3) * [-1, 1, 1]
        yield name, pts[read(p["indices"]).reshape(-1, 3)]


def survey(src, out):
    fig, ax = plt.subplots(figsize=(6, 8))
    with rasterio.open("Data/raw/derived/dw669-wiadukt/ortho_0p25m.tif") as ds:
        win = ds.window(776157, 589574, 776292, 589754)
        ax.imshow(ds.read([1, 2, 3], window=win).transpose(1, 2, 0), extent=(210, 345, -505, -325))
    obs = {}
    for k in (4, 5):
        for name, t in mesh(src / f"private/world/chunk_{k}_5.glb"):
            x, y, z = t.mean(1).T
            a = t[(x > 205) & (x < 350) & (z > -508) & (z < -320)]
            if len(a):
                obs.setdefault(name, []).extend(a)
    for name, col in dict(curb="red", building="cyan", steel="yellow", fence="orange").items():
        t = np.array(obs.get("collision_" + name, []))
        if len(t):
            ax.add_collection(
                PolyCollection(t[:, :, [0, 2]], facecolor=col, alpha=0.55, edgecolor=col, linewidth=0.5)
            )
    print(obs.keys())
    ax.set(xlim=(210, 280), ylim=(-505, -390))
    ax.grid(alpha=0.3)
    fig.tight_layout()
    fig.savefig(out / "plan.png")

    def cloud(name):
        t = np.array(obs["collision_" + name])[:, :, [0, 2]]
        return np.concatenate(
            [((1 - f) * t + f * np.roll(t, 1, 1)).reshape(-1, 2) for f in np.linspace(0, 1, 101)]
        )

    curb = cloud("curb")
    x, z = curb.T
    keep = ~((x > 234) & (x < 259) & (z > -449.5) & (z < -440))
    tree = cKDTree(np.vstack([cloud(k) for k in ("building", "steel", "fence")] + [curb[keep]]))
    grid = np.ones((1701, 2101))
    ix, iz = np.rint((tree.data - [190, -520]) * 10).astype(int).T
    grid[ix.clip(0, 1700), iz.clip(0, 2099)] = 0
    field = distance_transform_edt(grid) * 0.1

    def distances(points):
        return map_coordinates(field, np.moveaxis((points - [190, -520]) * 10, -1, 0), order=1)

    def unit(a):
        return np.stack((np.sin(a), np.cos(a)), axis=-1)

    def path(u, n=10):
        ds = u[-1] / (n * (len(u) - 1))
        k = np.repeat(u[:-1], n)
        a = np.r_[0, np.cumsum(ds * k)] - 2.3916
        v = unit(a)
        p = [250, -411] + 4.5 * v[0] + np.vstack(([0, 0], np.cumsum(ds * unit((a[1:] + a[:-1]) / 2), 0)))
        h = p + 0.68 * v
        b = [a[0]]
        for dx, dz in np.diff(h, axis=0):
            b.append(b[-1] + (dx * np.cos(b[-1]) - dz * np.sin(b[-1])) / 7.63)
        return p, v, h, unit(np.array(b)), a, np.array(b)

    def cost(u):
        p, v, h, w, a, b = path(u)
        points = np.hstack(
            (
                p[:, None] + np.arange(-0.8, 5.3, 1)[:, None] * v[:, None],
                h[:, None] + np.arange(-12, 2, 1)[:, None] * w[:, None],
            )
        )
        return np.r_[
            np.minimum(distances(points) - 2, 0).ravel(),
            (p[-1] - [219, -433]) * 2,
            10 * (a[-1] + 0.94),
            6 * (b[-1] + 0.94),
            np.maximum(abs(a - b) - 1, 0) * 5,
            3 * np.diff(u[:-1]),
        ]

    u = np.r_[
        -0.063,
        -0.047,
        -0.083,
        -0.119,
        -0.04,
        0.095,
        0.196,
        0.09,
        -0.03,
        0.21,
        0.144,
        -0.008,
        -0.032,
        -0.017,
        -0.005,
        0,
        80,
    ]
    res = least_squares(
        cost, u, bounds=(np.r_[np.full(16, -0.21), 54], np.r_[np.full(16, 0.21), 80]), max_nfev=100
    )
    print(res.cost, res.x)
    p, v, h, w, a, b = path(res.x, 20)
    print(p[::40], np.max(abs(a - b)))
    tracks = []
    for ref, vec, axles in [(p, v, [(0, 0.91), (3.7, 1.02)]), (h, w, [(-s, 1.02) for s in (6.32, 7.63, 8.94)])]:
        for s, r in axles:
            for side in (-1, 1):
                q = ref + s * vec + r * side * vec[:, ::-1] * [1, -1]
                tracks.append(sh.LineString(q))
                ax.plot(*q.T, lw=0.7)
    fig.savefig(out / "track.png")

    def rect(center, vec, lo, hi):
        return sh.polygons(
            np.stack(
                [
                    center + s * vec + r * vec[..., ::-1] * [1, -1]
                    for s, r in [(lo, -1.275), (lo, 1.275), (hi, 1.275), (hi, -1.275)]
                ],
                axis=-2,
            )
        )

    sweep = sh.union_all(np.r_[rect(p, v, -0.8, 5.15), rect(h, w, -11.98, 1.62)])
    for name, ts in obs.items():
        t = np.array(ts)
        polys = sh.convex_hull(sh.multipoints(t[:, :, [0, 2]]))
        dist = sh.distance(sweep, polys)
        print(name, dist.min())
        if name == "collision_curb":
            r = t[dist < 0.6]
            print("near", r.min((0, 1)), r.max((0, 1)), np.ptp(r[:, :, 1], axis=1).max())
        if name == "collision_asphalt":
            q = t[dist == 0]
            normal = np.cross(q[:, 1] - q[:, 0], q[:, 2] - q[:, 0])
            print(
                "grade percent",
                np.percentile(
                    100 * np.linalg.norm(normal[:, [0, 2]], axis=1) / np.maximum(abs(normal[:, 1]), 1e-8),
                    [50, 95, 100],
                ),
            )
    trips = json.loads(
        Path("game/Assets/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json").read_text(encoding="utf8")
    )["trips"]
    for trip in trips:
        if "dockYawRad" not in trip:
            continue
        root = Path("Data/Regions") / trip["goalTile"]
        site = np.array([trip["dockX"], trip["dockY"]])
        angle = trip["dockYawRad"]
        buildings = sh.STRtree(
            [
                sh.geometry.shape(f["geometry"])
                for f in json.loads((root / "buildings.geojson").read_bytes())["features"]
            ]
        )

        def clearance(g):
            return g.distance(buildings.geometries[buildings.nearest(g)])

        pose = rect(site, unit(angle), -6.8, 9.65)
        trial = sh.affinity.translate(
            sh.affinity.rotate(sweep, np.degrees(-angle - 2.3916), origin=(250, -411)), *(site - [250, -411])
        )
        print(trip["id"], *[round(clearance(g), 3) for g in (pose, rect(site, unit(angle), -6.8, 24.65), trial)])
    t = np.array(obs["collision_curb"])
    xy = t[:, :, [0, 2]]

    entry = next(
        i
        for i in yaml.safe_load(Path("Data/Regions/dw669-wiadukt/overrides.yaml").read_bytes())["overrides"]
        if i.get("kind") == "yard_kerb_drop"
    )
    centers = np.array(entry["landings_epsg2180"]) - [775947, 590079]
    close = cKDTree(centers).query(xy)[0].max(1) < 2.8
    g = sh.convex_hull(sh.multipoints(xy))
    wheel = sh.union_all(tracks)
    print(
        "threshold",
        np.max(
            np.where(
                np.linalg.norm(xy - np.roll(xy, 1, 1), axis=2) < 0.01,
                abs(t[:, :, 1] - np.roll(t[:, :, 1], 1, 1)),
                0,
            )[close]
        ),
    )
    for shape in [wheel, sweep]:
        print("before/after clearance", sh.distance(shape, g).min(), sh.distance(shape, g[~close]).min())
    ax.add_collection(PolyCollection(xy[close], facecolor="lime", edgecolor="lime", linewidth=1))
    ax.set_title("Zielony - projekt obnizenia progu - GUGiK")
    fig.savefig(out / "project.png")

    for suffix in [".glb", ".low.glb"]:
        tris = dict(mesh(Path("artifacts/final_s25/world/chunk_4_5" + suffix)))["collision_curb"]
        vertices = tris[:, :, [0, 2]]
        walls = np.linalg.norm(vertices - np.roll(vertices, 1, 1), axis=2) < 0.01
        rises = np.where(walls, abs(tris[:, :, 1] - np.roll(tris[:, :, 1], 1, 1)), 0).max(1)
        shapes = sh.convex_hull(sh.multipoints(vertices))
        near = sh.distance(wheel, shapes)
        print(
            suffix,
            "max rise on wheels",
            rises[near == 0].max(initial=0),
            "nearest high wall",
            near[rises > 0.02].min(),
        )
        if suffix == ".glb":
            ax.set_title("Po budowie • GUGiK • ślady osi • zjazd zielony")
            ax.add_collection(
                PolyCollection(
                    vertices[(rises > 0.02) & (near < 4)], facecolor="red", edgecolor="red", linewidth=1
                )
            )
            fig.savefig(out / "after.png", bbox_inches="tight")
    # Reverse feedback reference for the PlayMode probe. WORKING_VALUE weights.
    P = np.diag([0.0, 5.0, 5000.0]) + 500 * np.outer([1, 0, -4.5], [1, 0, -4.5])
    rows = []
    for i in range(len(p)):
        k = res.x[min(i // 20, 15)]
        c = np.cos(a[i] - b[i])
        f = (c - 0.68 * k * np.sin(a[i] - b[i])) / 7.63
        A = np.eye(3) + 0.25 * np.array(
            [[0, -1, 0], [k * k, 0, 0], [k * (np.sin(a[i] - b[i]) + 0.68 * k * c) / 7.63, -f, f]]
        )
        B = 0.25 * np.array([[0], [-1], [-0.68 * c / 7.63]])
        K = (B.T @ P @ A) / (14 + (B.T @ P @ B))
        P = np.diag([1.0, 2.0, 12.0]) + A.T @ P @ (A - B @ K)
        rows.append([*p[i], a[i], b[i], k, *K[0]])
    np.savetxt(out / "drive.txt", rows, fmt="%.8f")

    yard = sh.Polygon(
        np.array(
            next(
                i
                for i in yaml.safe_load(Path("Data/Regions/dw669-wiadukt/overrides.yaml").read_bytes())[
                    "overrides"
                ]
                if i.get("kind") == "paved_area" and i["id"].endswith("magazyn-plac")
            )["polygon_epsg2180"]
        )
        - [775947, 590079]
    )
    asphalt = sh.union_all(sh.polygons(np.array(obs["collision_asphalt"])[:, :, [0, 2]]))
    print(
        "yard",
        yard.is_valid,
        yard.area,
        "uncovered wheel m",
        wheel.difference(yard.union(asphalt).buffer(0.05)).length,
        "uncovered body m2",
        sweep.difference(yard.union(asphalt).buffer(0.05)).area,
    )
    print("contact inside yard", yard.contains(sh.Point(253.42, -445.52)))

    for trace in out.glob("actual*.csv"):
        _, x, z, alpha, tx, tz, beta = np.loadtxt(trace, delimiter=",").T
        tractor = np.stack([x, z], 1)
        trailer = np.stack([tx, tz], 1)
        tv = unit(np.radians(alpha))
        sv = unit(np.radians(beta))
        actual = sh.union_all(np.r_[rect(tractor, tv, -0.8, 5.15), rect(trailer, sv, -11.978, 1.622)])
        print(trace.name, "articulation", abs((alpha - beta + 180) % 360 - 180).max())
        for name in ("collision_fence", "collision_building"):
            shapes = sh.convex_hull(sh.multipoints(np.array(obs[name])[:, :, [0, 2]]))
            print(name, sh.distance(actual, shapes).min(), sh.area(sh.intersection(actual, sh.union_all(shapes))))

    # Identical local dock tests, measured on the available collision mesh of each tile.
    # Start aligned in the dock and integrate outward. Reverse time gives the backing path.
    def local_trial(center, yaw, bend):
        ds = 0.25
        distance = np.arange(0, 30 + ds, ds)
        heading = yaw + bend * np.sin(np.pi * distance / 30) ** 2
        pos = (
            center
            + 4.498 * unit(yaw)
            + np.vstack(([0, 0], np.cumsum(ds * unit((heading[1:] + heading[:-1]) / 2), 0)))
        )
        pin = pos + 0.68 * unit(heading)
        trailer_angle = [yaw]
        for dx, dz in np.diff(pin, axis=0):
            q = trailer_angle[-1]
            trailer_angle.append(q + (dx * np.cos(q) - dz * np.sin(q)) / 7.63)
        boxes = np.stack(
            [rect(pos, unit(heading), -0.8, 5.15), rect(pin, unit(np.array(trailer_angle)), -11.978, 1.622)], 1
        )
        wheels = []
        for base, direction, axles in [
            (pos, unit(heading), [(0, 0.91), (3.7, 1.02)]),
            (pin, unit(np.array(trailer_angle)), [(-s, 1.02) for s in (6.32, 7.63, 8.94)]),
        ]:
            for axle, radius in axles:
                for sign in (-1, 1):
                    wheels.append(base + axle * direction + radius * sign * direction[:, ::-1] * [1, -1])
        return boxes, np.array(wheels)

    def nearby(region, center):
        root = Path("artifacts/final_s25") if region == "dw669-wiadukt" else Path("Data/raw/derived") / region
        for i in range(8):
            for j in range(8):
                if np.any(np.abs(center - [256 * i - 896, 896 - 256 * j]) > 185):
                    continue
                path_glb = root / f"world/chunk_{i}_{j}.low.glb"
                for name, t in mesh(path_glb):
                    rel = t[:, :, [0, 2]] - center
                    hit = ((rel.min(1) < 50) & (rel.max(1) > -50)).all(1)
                    if hit.any():
                        yield name, t[hit]

    for trip in trips:
        if "dockYawRad" not in trip:
            continue
        region = trip["goalTile"]
        anchor = yaml.safe_load((Path("Data/Regions") / region / "region.yaml").read_bytes())["origin"]
        center = np.array([trip["dockX"] - anchor["x"], trip["dockY"] - anchor["y"]])
        solids = []
        lips = []
        for name, t in nearby(region, center):
            xy = t[:, :, [0, 2]]
            if name in ("collision_building", "collision_fence", "collision_steel"):
                solids.extend(sh.convex_hull(sh.multipoints(xy)))
            if name == "collision_curb":
                rises = np.where(
                    np.linalg.norm(xy - np.roll(xy, 1, 1), axis=2) < 0.01,
                    abs(t[:, :, 1] - np.roll(t[:, :, 1], 1, 1)),
                    0,
                )
                lips.extend(sh.convex_hull(sh.multipoints(xy[rises.max(1) > 0.02])))
        print("DOCK", trip["id"], center, len(solids), len(lips))
        for bend in (0, -0.3, 0.3):
            boxes, wheels = local_trial(center, trip["dockYawRad"], bend)
            d = sh.distance(boxes, sh.union_all(solids)).min(1) if solids else np.full(len(boxes), np.inf)
            obstacle = sh.union_all(lips)
            steps = sh.linestrings(np.stack([wheels[:, :-1], wheels[:, 1:]], axis=2))
            crosses = sh.intersects(steps, obstacle).any(0)
            first = np.flatnonzero((d[1:] < 0.3) | crosses)
            print(
                "  bend",
                bend,
                "pose,15m,30m,min wheel to curb,first limit",
                np.round(
                    [
                        d[0],
                        d[:61].min(),
                        d.min(),
                        sh.distance(sh.linestrings(wheels), obstacle).min(),
                        0.25 * first[0] if first.size else 30,
                    ],
                    3,
                ),
            )

    # Compare measured poses with the planned path in the same EPSG:2180 local frame.
    measured = np.loadtxt(out / "actual0.csv", delimiter=",")
    _, x, z, alpha, tx, tz, beta = measured.T
    tractor = np.stack([x, z], 1)
    trailer = np.stack([tx, tz], 1)
    tv = unit(np.radians(alpha))
    sv = unit(np.radians(beta))
    before = np.array(
        re.findall(
            r"S25 [0-9]+ [0-9]+ \(([0-9.]+), [0-9.]+, ([-0-9.]+)\)",
            (out / "before2.xml").read_text(encoding="utf8"),
        ),
        float,
    )
    compare, panels = plt.subplots(1, 2, figsize=(12, 7), layout="constrained")
    for index, panel in enumerate(panels):
        panel.imshow(ax.images[0].get_array(), extent=ax.images[0].get_extent(), alpha=0.6)
        for name, color in [("building", "#006179"), ("fence", "#923700"), ("curb", "#ce2546")]:
            xy = np.array(obs["collision_" + name])[:, :, [0, 2]]
            panel.add_collection(PolyCollection(xy, facecolor=color, edgecolor=color, alpha=0.7, linewidth=0.7))

        right = unit(-2.3916 + np.pi / 2)
        ends = np.array([250, -411]) + np.array([-8.5, 8.5])[:, None] * unit(-2.3916)
        outline = sh.Polygon(np.vstack([ends + 2 * right, ends[::-1] - 2 * right]))
        panel.plot(*outline.exterior.xy, color="black", lw=1.5, label="Dok 4 × 17 m")
        if not index:
            panel.plot(*p.T, "--", color="white", label="Plan • oś tylna")
            panel.plot(*before.T, "o-", color="#252052", ms=2, label="PlayMode • oś tylna")
            panel.scatter(*before[-1], s=95, marker="X", color="red", zorder=4, label="Postój")
        else:
            panel.fill(*yard.exterior.xy, color="#536874", alpha=0.3)
            panel.add_collection(
                PolyCollection(
                    np.array(obs["collision_curb"])[close][:, :, [0, 2]],
                    facecolor="#00ae51",
                    edgecolor="#00ae51",
                    linewidth=1.5,
                )
            )
            for base, direction, axles, color, label in [
                (tractor, tv, [(0, 0.91), (3.7, 1.02)], "#312376", "Ciągnik"),
                (trailer, sv, [(-s, 1.02) for s in (6.32, 7.63, 8.94)], "#ba4500", "Naczepa"),
            ]:
                for axle, radius in axles:
                    for side in (-1, 1):
                        q = base + axle * direction + radius * side * direction[:, ::-1] * [1, -1]
                        panel.plot(*q.T, color=color, lw=1, label=label)
                        label = None
            for g in [rect(tractor[-1], tv[-1], -0.8, 5.15), rect(trailer[-1], sv[-1], -11.978, 1.622)]:
                panel.fill(*g.exterior.xy, color="#ffc529", ec="black", lw=0.8)
        panel.set(xlim=(210, 269), ylim=(-461, -397), xlabel="E − 775947 [m]", ylabel="N − 590079 [m]")
        panel.set_title(["Przed zmianą  /  postój przy bramie", "Po zmianie  /  cofanie do doku"][index])
        panel.legend(loc="upper left", fontsize=8)
        panel.grid(alpha=0.22)
    compare.suptitle("etap2-powrot    •    PlayMode, 24 t ładunku    •    ortofotomapa GUGiK 2024", fontsize=14)
    compare.savefig(out / "przed-po.png", dpi=150)
    compare.savefig(out / "preview.png", dpi=82)
    for label, seq in [
        ("before", obs["collision_asphalt"]),
        ("final", dict(mesh(Path("artifacts/final_s25/world/chunk_4_5.low.glb")))["collision_asphalt"]),
    ]:
        t = np.array(seq)
        polys = sh.polygons(t[:, :, [0, 2]])
        selected = t[sh.intersects(polys, sh.LineString(tractor))]
        normals = np.cross(selected[:, 1] - selected[:, 0], selected[:, 2] - selected[:, 0])
        grades = np.linalg.norm(normals[:, [0, 2]], axis=1) / np.maximum(abs(normals[:, 1]), 1e-8)
        print(label, "grade rear-axis path percent", np.percentile(100 * grades, [50, 95, 100]))
    along = unit(-0.94 + np.pi / 2)
    print(
        "road section",
        sh.to_wkt(
            asphalt.buffer(0.01).intersection(sh.LineString([p[-1] - 8 * along, p[-1] + 8 * along])),
            rounding_precision=2,
        ),
    )


if __name__ == "__main__":
    survey(*map(Path, sys.argv[1:]))
