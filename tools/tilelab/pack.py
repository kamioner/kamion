"""Laboratoryjny KTL1. Wyłącznie odczyt danych GIS."""
import json
from pathlib import Path
import math
import struct
import numpy as np
from shapely.geometry import shape
from PIL import Image, ImageDraw

OUT = Path("artifacts/codex-swiat-runtime-s25")
TILE = "knyszyn-w"
REG = Path("Data/Regions") / TILE
WORLD = Path("Data/raw/derived") / TILE / "world"


def read(path):
    return json.loads(path.read_bytes())


def export():
    graph = read(REG / "roads.graph.json")
    x0, y0, x1, y1 = graph["bbox"]
    assert x1 - x0 == y1 - y0 == 2048
    z = np.load(WORLD / "terrain_conformed.npy")
    assert z.shape == (2049, 2049) and np.isfinite(z).all()
    data = bytearray(b"KTL1")
    sections = {}

    def put(fmt, *args):
        data.extend(struct.pack("<" + fmt, *args))

    def point(e, n, h):
        put("HHH", round((e + 1024) * 25), round((n + 1024) * 25), round(h * 100))

    def height(e, n):
        return z[round(1024 - n), round(1024 + e)]

    def end(name):
        sections[name] = len(data) - sum(sections.values())

    mask = Image.new("L", (2049, 2049))
    draw = ImageDraw.Draw(mask)
    edges = sorted(graph["edges"], key=lambda edge: edge["id"])
    nodes = sorted({edge[k] for edge in edges for k in ("from", "to")})
    ids = {key: i for i, key in enumerate(nodes)}
    put("I", len(edges))
    for edge in edges:
        coords = [(x - x0, y1 - y) for x, y in edge["geometry"]]
        draw.line(coords, fill=1, width=48)
        pts = []
        for a, b in zip(coords, coords[1:]):
            count = max(1, math.ceil(math.dist(a, b) / 3))
            pts.extend((a[0]+(b[0]-a[0])*i/count, a[1]+(b[1]-a[1])*i/count) for i in range(count))
        pts.append(coords[-1])
        lanes = edge["attrs"].get("lanes", {}).get("v") or 2
        put("HHHH", ids[edge["from"]], ids[edge["to"]], int(320 * min(6, max(1, float(lanes)))), len(pts))
        for x, y in pts:
            point(x-1024, 1024-y, height(x-1024, 1024-y))
    end("graph")
    near = np.asarray(mask)
    for j in range(0, 2048, 64):
        for i in range(0, 2048, 64):
            step = 2 if near[j:j+65, i:i+65].any() else 8
            put("B", step)
            data.extend(np.rint(z[j:j+65:step, i:i+65:step]*100).astype("<u2").tobytes())
    end("terrain")
    houses = []
    for feature in sorted(read(REG / "buildings.geojson")["features"], key=lambda f: f["id"]):
        p = feature["properties"]
        geom = shape(feature["geometry"])
        for poly in getattr(geom, "geoms", [geom]):
            box = poly.minimum_rotated_rectangle
            a, b, c = list(box.exterior.coords)[:3]
            e, n = box.centroid.x-x0-1024, box.centroid.y-y0-1024
            if max(abs(e), abs(n)) > 1024:
                continue
            h = p.get("height_m") or 6
            angle = math.atan2(b[1]-a[1], b[0]-a[0])
            houses.append((e, n, h, math.dist(a,b), math.dist(b,c), angle, int(h < 7)))
    put("I", len(houses))
    for e, n, h, w, d, angle, roof in houses:
        point(e, n, height(e,n))
        put("HHHhB", round(w*100), round(d*100), round(h*100), round(angle*10000), roof)
    end("houses")
    groups = {}
    for file in sorted(WORLD.glob("instances_*.json")):
        for pt in read(file)["instances"]:
            e, n = pt["e"], pt["n"]
            if max(abs(e), abs(n)) <= 1024:
                model = pt["p"]
                if model.startswith("tree_"):
                    model += "_" + str(pt.get("v", 0))
                groups.setdefault((int((e+1024)//64), int((n+1024)//64), model), []).append(pt)
    put("I", len(groups))
    for (x, y, name), points in sorted(groups.items()):
        raw = name.encode()
        put("BBBH", x, y, len(raw), len(points))
        data.extend(raw)
        for pt in points:
            point(pt["e"], pt["n"], pt["z"])
            put("HH", round((pt["yaw"] % math.tau)*10000), round(pt.get("h", 0)*100))
    end("instances")
    for cam in read(REG / "control_cameras_place.authored.json")["cameras"]:
        if cam["id"] in ("dk65_polna", "dk65_fields_nw", "goniadzka_above"):
            e, n = cam["pos_en"]
            put("6f", e, height(e,n)+cam["eye_m"], n, cam["heading_deg"], cam["pitch_deg"], cam["fov_deg"])
    end("cameras")
    assert sections["cameras"] == 72
    (OUT / "knyszyn-w.ktl").write_bytes(data)
    print(sections, len(data), len(edges), len(houses), sum(map(len, groups.values())))


if __name__ == "__main__":
    export()

