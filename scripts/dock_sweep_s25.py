"""Compare straight S25 approaches against archived Low GLBs and GUGiK orthophotos.

Run via wgpy from the repository root. Coordinates are relative to the old
dock centre (EPSG:2180). Start distances and offsets are WORKING_VALUE.
This screening does not model the curved approach through the gate.
"""

import json
from pathlib import Path

import matplotlib.pyplot as plt
import numpy as np
import rasterio
import shapely as sh
import yaml

from yard_s25 import mesh

OUT = Path("artifacts/codex-latwe-rampy-s25")
CATALOG = Path("game/Assets/_Project/Gameplay/Resources/Nav/cargo_trips.authored.json")
OLD = {
    "dw669-palety": (775567, 589614),
    "jezewo-materialy": (751360, 599640),
    "etap2-tam": (769679, 584285),
    "etap2-powrot": (776197, 589668),
}


def obstacles(root, center):
    walls, lips = [], []
    for i in range(8):
        for j in range(8):
            if np.any(abs(center - [256 * i - 896, 896 - 256 * j]) > 195):
                continue
            for name, triangles in mesh(root / f"world/chunk_{i}_{j}.low.glb"):
                xy = triangles[:, :, [0, 2]] - center
                if name in ("collision_building", "collision_fence", "collision_steel"):
                    walls.extend(sh.convex_hull(sh.multipoints(xy)))
                if name == "collision_curb":
                    edge = np.linalg.norm(xy - np.roll(xy, 1, 1), axis=2) < 0.01
                    rise = abs(triangles[:, :, 1] - np.roll(triangles[:, :, 1], 1, 1))
                    high = (edge & (rise > 0.02)).any(1)
                    lips.extend(sh.convex_hull(sh.multipoints(xy[high])))

    def near(items):
        shapes = np.array(items, dtype=object)
        return sh.union_all(shapes[sh.dwithin(shapes, sh.Point(0, 0), 65)])

    return near(walls), near(lips)


def compare(trip):
    tile = trip["goalTile"]
    job = trip["id"]
    root = Path("Data/raw/derived") / tile
    origin = yaml.safe_load(Path(f"Data/Regions/{tile}/region.yaml").read_bytes())["origin"]
    x, y = OLD[job]
    wall, lip = obstacles(root, np.array([x - origin["x"], y - origin["y"]]))
    yaw = trip["dockYawRad"]
    forward = np.array([np.sin(yaw), np.cos(yaw)])
    right = forward[::-1] * [1, -1]
    fig, ax = plt.subplots(figsize=(7, 7))
    with rasterio.open(root / "ortho_0p25m.tif") as ds:
        window = ds.window(x - 50, y - 50, x + 50, y + 50)
        ax.imshow(ds.read([1, 2, 3], window=window).transpose(1, 2, 0), extent=(-50, 50, -50, 50))
    for obj, color in [(lip, "red"), (wall, "cyan")]:
        for part in sh.get_parts(obj):
            ax.plot(*sh.get_coordinates(part).T, color, lw=0.8)
    variants = {"przed": np.zeros(2), "po": np.array([trip["dockX"] - x, trip["dockY"] - y])}
    if job == "dw669-palety":
        variants["18 m"] = 18 * forward
    if job == "jezewo-materialy":
        variants["24 m"] = -24 * forward
    for label, shift in variants.items():
        def sweep(length):
            # 2.55 m width plus 0.25 m on each side for the three starts.
            corners = [(-6.8, 1), (-6.8, -1), (9.65 + length, -1), (9.65 + length, 1)]
            return sh.Polygon([shift + a * forward + b * 1.525 * right for a, b in corners])

        print(job, label, [round(wall.distance(sweep(n)), 3) for n in (0, 10, 15)])
        ax.plot(*sweep(15).exterior.xy, label=label, lw=2)
    ax.set(xlim=(-46, 35), ylim=(-49, 22), title=f"{job} • 15 m • Low przed • GUGiK 2024")
    ax.legend()
    fig.savefig(OUT / f"{job}-porownanie.png")
    plt.close(fig)


if __name__ == "__main__":
    OUT.mkdir(exist_ok=True, parents=True)
    for entry in json.loads(CATALOG.read_bytes())["trips"]:
        if entry["id"] in OLD:
            compare(entry)
