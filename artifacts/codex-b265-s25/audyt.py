"""Reproduce the A/B from worktree-local generators and read-only sources."""

import json
import subprocess
import sys
from pathlib import Path
from types import ModuleType, SimpleNamespace
from unittest.mock import patch

import matplotlib
import numpy as np

matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import Rectangle

OUT = Path(__file__).resolve().parent
ROOT = OUT.parents[1]
sys.path.insert(0, str(ROOT / "tools/blender/world/landmarks"))
import preview_biebrza as shared
import preview_narew as bokiny
from roads import meshing, pipeline
from streetscape import beam_bridge

BASE = "18edbd96a"
BEFORE = ModuleType("streetscape.beam_bridge_before")
source = subprocess.check_output(
    ["git", "show", f"{BASE}:tools/worldgen/streetscape/beam_bridge.py"], cwd=ROOT
)
exec(compile(source, f"{BASE}:beam_bridge.py", "exec"), BEFORE.__dict__)


def audit(module, deck, joints, depth, ground, style):
    boxes = []
    real_box = module._level_box

    def record(acc, layer, material, center, along, north, half_l, half_w, bottom, top):
        if layer == "buildings":
            boxes.append((material, center.copy(), along, north, half_l, half_w, bottom, top))
        real_box(acc, layer, material, center, along, north, half_l, half_w, bottom, top)

    buf = meshing.MeshBuf()
    with patch.object(module, "_level_box", record):
        module._supports(module.BM.Acc(), buf, deck, joints, depth, ground, "audit", style)
    # The crop uses Bokiny's standard abutments and the authored damp plinths.
    bearing_parts = [b for b in boxes if b[0] == "bridge_concrete_damp" or b[4] in (.82, 1.50)]
    measurements = []
    for box in bearing_parts:
        _, c, a, n, hl, hw, bottom, _ = box
        x, y = np.meshgrid(np.linspace(-hl, hl, int(np.ceil(2 * hl / .025)) + 1),
                           np.linspace(-hw, hw, int(np.ceil(2 * hw / .025)) + 1))
        xy = c[:2] + x[..., None] * a[:2] + y[..., None] * n[:2]
        z = ground(xy[..., 0], xy[..., 1])
        iy, ix = np.unravel_index(z.argmin(), z.shape)
        coverage = np.full(z.shape, np.inf)
        for collider in buf.parts:
            vertices = collider.V
            px, py = (vertices[:, :2] - c[:2]) @ a[:2], (vertices[:, :2] - c[:2]) @ n[:2]
            inside = ((x >= px.min() - 1e-8) & (x <= px.max() + 1e-8) &
                      (y >= py.min() - 1e-8) & (y <= py.max() + 1e-8))
            coverage[inside] = np.minimum(coverage[inside], vertices[:, 2].min())
        visible_gap = float(bottom - z.min())
        covered = np.isfinite(coverage)
        collision_gap = float(np.max((coverage - z)[covered])) if covered.any() else None
        measurements.append({"material": box[0], "xy": c[:2].tolist(), "bottom_m": bottom,
                             "ground_m": float(z.min()), "lateral_at_min_m": float(y[iy, ix]),
                             "visual_gap_m": visible_gap, "covered_fraction": float(covered.mean()),
                             "collision_gap_m": collision_gap})
    return bearing_parts, measurements, buf.parts


def crop():
    region = pipeline.load_region(bokiny.REGION)
    origin = np.array([region["origin"]["x"], region["origin"]["y"]])
    hf = bokiny.ground(origin)
    graph, paths = bokiny.roads(origin)
    overrides = pipeline.load_overrides(bokiny.REGION)
    measurements = {}
    for label, module in (("przed", BEFORE), ("po", beam_bridge)):
        with patch.object(shared, "beam_bridge", module):
            w, report, _, terrain, _ = shared.world(
                graph, origin, hf, overrides, foot=paths, built_up=True, clamp_decks=True
            )
        targets, _ = module.plan(w.net, overrides)
        chain = next(c for c in w.net.chains if c.id in targets)
        override, ends = targets[chain.id]
        deck = module.Deck(chain, ends)
        spans = np.asarray(override["spans_m"])
        joints = np.r_[0., spans.cumsum() / spans.sum()] * deck.length
        depth = meshing.bridge_style(chain)["deck_depth_m"]
        boxes, rows, colliders = audit(module, deck, joints, depth, terrain.sample, override["set"])
        measurements[label] = (boxes, rows, colliders, terrain.sample, report[0])
    return measurements


def synthetic():
    a = np.array([.8, .6, 0.])
    n = np.array([-.6, .8, 0.])

    def ground(e, north):
        x, y = a[0] * e + a[1] * north, n[0] * e + n[1] * north
        ditch = np.maximum(0., 1. - np.abs(x - 10.6) / .55 - np.abs(y - 1.2) / .70)
        bank = np.maximum(0., 1. - np.abs(x + 2.85) / .75 - np.abs(y + 3.9) / .6)
        return 2. + .10 * x + .08 * y - 2.4 * ditch - 2. * bank

    def section(x):
        center = a * x + [0., 0., 9.]
        return center, a, n, center - 4. * n, center + 4. * n

    style = {"pier_footing": {"water_level_m": 2., "rise_m": .32}}
    return {label: (*audit(mod, SimpleNamespace(at=section), [0., 10., 20.], .48, ground, style), ground, {})
            for label, mod in (("przed", BEFORE), ("po", beam_bridge))}


def section(data, index, ax, label, title):
    boxes, rows, colliders, ground, _ = data[label]
    _, center, along, north, hl, _, bottom, top = boxes[index]
    lateral = data["przed"][1][index]["lateral_at_min_m"]
    x = np.linspace(-hl - .7, hl + .7, 400)
    xy = center[:2] + x[:, None] * along[:2] + lateral * north[:2]
    z = ground(*xy.T)
    lower = min(data["przed"][1][index]["ground_m"], data["po"][1][index]["bottom_m"]) - .25
    higher = max(data["przed"][0][index][-1], data["po"][0][index][-1], z.max()) + .25
    ax.add_patch(Rectangle((-hl, bottom), 2 * hl, top - bottom, facecolor="#a5a9ae",
                           edgecolor="#404751", label="Beton"))
    ax.fill_between(x, lower, z, color="#a28d63", alpha=.75, label="Teren")
    ax.plot(x, z, color="#56472c", linewidth=1)
    collision_floor = np.full(x.shape, np.inf)
    for collider in colliders:
        p = collider.V - center
        if not (min(p @ north) <= lateral <= max(p @ north)):
            continue
        cx = p @ along
        left, right = max(-hl, cx.min()), min(hl, cx.max())
        inside = (x >= left - 1e-8) & (x <= right + 1e-8)
        collision_floor[inside] = np.minimum(collision_floor[inside], collider.V[:, 2].min())
    collision_floor[~np.isfinite(collision_floor)] = np.nan
    ax.plot(x, collision_floor, color="#174eae", linestyle="--", linewidth=1.8)
    ax.set(title=f"{title} · {label}", xlim=(x[0], x[-1]), ylim=(lower, higher),
           xlabel="Wzdłuż pomostu względem środka podstawy [m]", ylabel="Rzędna [m]")


def save(name, data, indices):
    fig, axes = plt.subplots(len(indices), 2, figsize=(9.6, 3.0 * len(indices)), squeeze=False,
                             layout="constrained")
    for (index, title), pair in zip(indices, axes):
        for label, ax in zip(data, pair):
            section(data, index, ax, label, title)
    fig.suptitle("Przekroje przez minimum terenu przed zmianą · niebieska kreska: spód kolizji")
    fig.savefig(OUT / f"przekroj-{name}.png", dpi=100)
    plt.close(fig)
    return {label: {"fundamenty": rows, "most": report} for label, (_, rows, _, _, report) in data.items()}


def main():
    site = crop()
    fixture = synthetic()
    worst = max(range(len(site["przed"][1])), key=lambda i: site["przed"][1][i]["visual_gap_m"])
    result = {
        "Bokiny": save("bokiny", site, [(worst, f"Bokiny · podstawa {worst + 1}")]),
        "syntetyczny": save("syntetyczny", fixture, [(1, "Skrzydło południowe"), (3, "Stopa filara")]),
    }
    for case in result.values():
        for foundation in case["po"]["fundamenty"]:
            assert foundation["covered_fraction"] == 1.
            assert foundation["visual_gap_m"] < 0 and foundation["collision_gap_m"] < 0
    (OUT / "pomiary.json").write_text(json.dumps(result, indent=2, ensure_ascii=False), encoding="utf-8")
    # Give Blender the same measured pier and the same cut through its ditch.
    model = {}
    cut = fixture["przed"][1][3]["lateral_at_min_m"]
    for label, (boxes, _, _, ground, _) in fixture.items():
        _, c, a, n, hl, hw, bottom, top = boxes[3]
        x, y = np.meshgrid(np.linspace(-1.6, 1.6, 81), np.linspace(cut, hw + .3, 81))
        xy = c[:2] + x[..., None] * a[:2] + y[..., None] * n[:2]
        model[label] = {"terrain": np.stack((x, y, ground(xy[..., 0], xy[..., 1])), axis=-1).tolist(),
                        "foot": [-hl, hl, cut, hw, bottom, top]}
    (OUT / "model-przekroju.json").write_text(json.dumps(model), encoding="utf-8")


if __name__ == "__main__":
    main()
