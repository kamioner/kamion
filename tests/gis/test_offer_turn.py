"""Regression for D94 offer-only swept-path width floors (metres)."""
import json
import os
from pathlib import Path
import struct

import numpy as np
import pytest
import shapely
import yaml
from scipy.interpolate import CubicSpline

from roads import network as N, pipeline


def test_wiadukt_offer_turns():
    path = Path(__file__).parents[2] / "Data/Regions/dw669-wiadukt/overrides.yaml"
    entries = yaml.safe_load(path.read_bytes())["overrides"]
    for way in ("967906969", "1363615465", "646816239"):
        spec = next(o["set"] for o in entries
                    if o.get("target", {}).get("edge", "").startswith(f"w{way}:"))
        assert spec["offer_route"] and "offer_taper_end" not in spec
        profile = spec["offer_turn_width_m"]
        assert min(w for t, w in profile) >= 6.5
        assert max(w for t, w in profile) > 6.5


def test_resolved_turn_retains_feeder_width(monkeypatch):
    monkeypatch.setattr(N.S, 'GAMEPLAY_LANE_WIDEN_M', N.S.GAMEPLAY_LANE_WIDEN_DEFAULT_M)
    net = pipeline.build_network("dw669-wiadukt")[0]
    assert net.sections["w55801516:3245115914-6076046143"].width == 6.5
    turn = next(c for c in net.chains if c.id.startswith("c:w967906969:"))
    assert min(turn.hw) == pytest.approx(3.25)
    assert max(turn.hw) == pytest.approx(5.25)
    assert sum("offer_turn_width_m" in sec.provenance for sec in net.sections.values()) == 5


def test_turn_floor_preserves_clearance():
    prov = dict(offer_turn_width_m=[[0, 7], [1, 10]], gameplay_widen_m=1.5,
                gameplay_shift_left_m=0, gameplay_clearance_m=[None, 1.25])
    # 0.75 already spent on the right, so only another 0.50 per side.
    actual = N.offer_turn_floor(prov, np.array([0., .5, 1.]), np.array([3.25]*3))
    np.testing.assert_allclose(actual, [3.5, 3.75, 3.75])

    # A parallel road at the start must not block a bend at the far end.
    prov["offer_turn_room_m"] = [[0., 1., 1.], [1., 3., 3.]]
    actual = N.offer_turn_floor(prov, np.array([0., 1.]), np.array([3.25]*2))
    np.testing.assert_allclose(actual, [3.5, 5.])


# WORKING_VALUE low-speed front axle paths (east, south) from the feeder
# through the gate and back. The two one-way connectors differ.
INBOUND = [
    (116.85, 329), (107, 316), (98, 305), (90.1, 296), (91.95, 288), (97, 279), (102, 274),
    (110, 272), (118, 275), (129, 287), (141.72, 306), (153.38, 323), (163.0, 340), (171.4, 359),
    (182.35, 386), (190.35, 404), (196, 413), (202.8, 420), (217.6, 432.8), (227.6, 439),
    (234.5, 446.6), (239, 452), (246, 451), (252, 448), (256.7, 451.4), (264, 459), (269, 465),
]
OUTBOUND = [
    (259.5, 455), (254.6, 448.65), (249.4, 447.26), (244, 449.9), (238, 450.65), (234, 446),
    (224.65, 435), (212.8, 426), (201.55, 416.25), (192.95, 404.4), (187.1, 390.8), (176.15, 363),
    (163.7, 335.5), (148.4, 309.5), (139.8, 297.3), (130, 285.7), (119, 275.5), (108, 271.5),
    (98, 274), (87, 277), (77, 278.6), (70.7, 273.65), (63.6, 264.7), (54.5, 253),
]


def swept_bodies(points):
    """Tractrix model from helium-tor-naczepy-s25, 16.47 m tractor + curtainsider."""
    p = np.array(points) * [1, -1]
    stations = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1))]
    path = CubicSpline(stations, p, bc_type="natural")(np.arange(0, stations[-1], .05))

    def unit(v):
        return v / np.linalg.norm(v)

    def body(origin, direction, front, back, half):
        normal = np.array([-direction[1], direction[0]]) * half
        a, b = origin + front * direction, origin - back * direction
        return [a + normal, a - normal, b - normal, b + normal]

    forward = unit(path[1] - path[0])
    rear = path[0] - 3.7 * forward
    axle = rear + (.68 - 7.63) * forward
    boxes = []
    for a, b in zip(path, path[1:]):
        forward = unit(b - rear)
        assert forward @ unit(b - a) >= np.cos(np.deg2rad(40))  # maxRoadWheelAngleDeg
        rear = b - 3.7 * forward
        kingpin = rear + .68 * forward
        trailer = unit(kingpin - axle)
        axle = kingpin - 7.63 * trailer
        boxes.append([body(rear, forward, 5.15, .8, 1.245), body(kingpin, trailer, 1.6, 12., 1.275)])
    # Include the sides, not just vertices. Hull of each pair covers the intervening translation.
    poses = np.asarray(boxes)
    pairs = np.concatenate([poses[:-1], poses[1:]], axis=2)
    return shapely.convex_hull(shapely.multipoints(pairs))


def collision_triangles(path):
    """Read the generator's tightly packed, chunk-local GLB accessors in Unity east/north."""
    data = path.read_bytes()
    end = 20 + struct.unpack_from("<I", data, 12)[0]
    doc = json.loads(data[20:end])

    def read(index):
        a = doc["accessors"][index]
        view = doc["bufferViews"][a["bufferView"]]
        dtype = {5126: "<f4", 5125: "<u4", 5123: "<u2"}[a["componentType"]]
        assert not view.get("byteStride")
        count = a["count"] * {"VEC3": 3, "SCALAR": 1}[a["type"]]
        return np.frombuffer(data, dtype, count, end + 8 + view.get("byteOffset", 0) + a.get("byteOffset", 0))

    for mesh in doc["meshes"]:
        for part in mesh["primitives"]:
            name = doc["materials"][part["material"]]["name"]
            if name in {"collision_asphalt", "collision_building", "collision_fence", "collision_steel",
                        "collision_curb", "barrier_steel", "curb_concrete"}:
                v = read(part["attributes"]["POSITION"]).reshape(-1, 3)[:, [0, 2]] * [-1, 1]
                yield name, v[read(part["indices"]).reshape(-1, 3)]


def test_private_offer_corridor():
    """Point WIADUKT_WORLD at the private dw669-wiadukt/world folder after build_world."""
    if not os.environ.get("WIADUKT_WORLD"):
        pytest.skip("needs private dw669-wiadukt High GLBs")
    world = Path(os.environ["WIADUKT_WORLD"])
    runs = [swept_bodies(path) for path in (INBOUND, OUTBOUND)]
    bodies = np.concatenate(runs).ravel()
    extent = shapely.box(*shapely.total_bounds(bodies)).buffer(5)
    parts = {}
    props = []
    instances = sorted(world.glob("instances_*.json"))
    assert len(instances) == 64
    for path in instances:
        for item in json.loads(path.read_bytes())["instances"]:
            point = shapely.Point(item["e"], item["n"])
            if extent.contains(point):
                props.append((item["p"], point))
        for name, triangles in collision_triangles(path.with_name("chunk_" + path.stem[10:] + ".glb")):
            # Vertical faces can have a degenerate projection, retain them as line segments.
            near = shapely.intersects_xy(extent, *triangles.mean(axis=1).T)
            if near.any():
                parts.setdefault(name, []).extend(shapely.convex_hull(shapely.polygons(triangles[near])))
    # Same 4 mm crack closure as codex-pomiar-bez-zdjec-s25/geom.py.
    road = shapely.union_all(parts.pop("collision_asphalt"), grid_size=.001).buffer(.004).buffer(-.004)
    shapely.prepare(road)
    for name, run in zip(("powrot", "tam"), runs):
        margins = shapely.distance(run, road.boundary).min(axis=0)
        print(name, "tractor, trailer", margins, "outside", np.count_nonzero(~shapely.contains(road, run)))
        assert shapely.contains(road, run).all() and margins.min() >= .3
    tree = shapely.STRtree(bodies)
    for name, geometries in parts.items():
        _, distance = tree.query_nearest(geometries, return_distance=True, all_matches=False)
        print(name, distance.min())
        assert distance.min() > 0, name
    # WORKING_VALUE 0.5 m clear of supports. Include the 0.25 m half-side
    # of lamp footings (props.lamp) in every orientation and a sign face allowance.
    assert any(name == "lamp_8m" for name, _ in props)
    gaps = []
    for name, point in props:
        radius = .25 * np.sqrt(2) if name.startswith("lamp_") else .5
        gap = point.distance(bodies[tree.nearest(point)]) - radius
        gaps.append((gap, name, point.x, point.y))
    print("nearest props", sorted(gaps)[:5])
    assert min(gaps)[0] >= .5, min(gaps)

def test_remaining_tile_furniture():
    """Compare the same full-tile Helium tracks outside the redesigned approach.

    A 2-D projection also sees the road below the viaduct. Use a paired comparison
    here, while the actual warehouse manoeuvre above has absolute clearance limits.
    """
    required = ("WIADUKT_WORLD", "WIADUKT_BASE_WORLD", "WIADUKT_TRACKS")
    if not all(os.environ.get(key) for key in required):
        pytest.skip("needs both private GLB exports and baseline Helium rectangle arrays")
    world, base, tracks = (Path(os.environ[key]) for key in required)
    poses = np.concatenate([np.load(tracks / f"etap2-{name}.npy") for name in ("tam", "powrot")])
    bodies = shapely.polygons(poses.reshape(-1, 4, 2))
    local = shapely.box(43, -481, 285, -238)
    tree = shapely.STRtree(bodies[~shapely.intersects(local, bodies)])
    assert len(tree)

    def contacts(folder):
        hits = {}
        chunks = sorted(folder.glob("instances_*.json"))
        assert len(chunks) == 64
        for path in chunks:
            items = json.loads(path.read_bytes())["instances"]
            if items:
                points = shapely.points([(i["e"], i["n"]) for i in items])
                # Same conservative support allowance as for signs in the approach.
                indices, poses_hit = tree.query(points, predicate="dwithin", distance=1.)
                for i, j in zip(indices, poses_hit):
                    hits.setdefault(items[i]["p"], set()).add(int(j))
            for name, triangles in collision_triangles(path.with_name("chunk_" + path.stem[10:] + ".glb")):
                if name == "collision_asphalt":
                    continue
                faces = shapely.convex_hull(shapely.polygons(triangles))
                indices = tree.query(faces, predicate="intersects")[1]
                hits.setdefault(name, set()).update(indices.tolist())
        return hits

    before, after = contacts(base), contacts(world)
    added = {k: len(v - before.get(k, set())) for k, v in after.items() if v - before.get(k, set())}
    print("outside approach, baseline 2D contacts", {k: len(v) for k, v in before.items()})
    assert not added, added
