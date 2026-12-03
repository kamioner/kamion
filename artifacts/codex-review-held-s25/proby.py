import importlib.util
import subprocess
import sys
from pathlib import Path
import numpy as np
from PIL import Image

repo = Path.cwd()
out = Path(__file__).parent.resolve()
revisions = {line.split()[0]: line.split()[1] for line in (out / "refs.txt").read_text(encoding="utf-8").splitlines()}
sys.path.insert(0, str(repo / "tools/worldgen"))

def load(name, branch, path):
    source = subprocess.check_output(["git", "show", f"{revisions[branch]}:{path}"], cwd=repo)
    spec = importlib.util.spec_from_loader(name, loader=None, origin=path)
    module = importlib.util.module_from_spec(spec)
    module.__file__ = str(repo / path)
    sys.modules[name] = module
    exec(compile(source, module.__file__, "exec"), module.__dict__)
    return module


from roads import network as net_main
from streetscape import furniture as furniture_main
branch = "codex-b136-s25"
net_after = load("roads.review_network", branch, "tools/worldgen/roads/network.py")
furniture_after = load("streetscape.review_furniture", branch, "tools/worldgen/streetscape/furniture.py")
coords = {"z": [-60, 0], "m": [0, 0], "a": [60, 0], "b": [0, 40]}
nodes = [{"id": name, "x": xy[0], "y": xy[1]} for name, xy in coords.items()]
tags = {"highway": "primary_link", "oneway": "yes", "lanes": 1, "destination": "Ełk", "destination:ref": "669"}
edges = [
    {"id": eid, "osm_way": way, "from": first, "to": last, "geometry": [coords[first], coords[last]],
     "attrs": {k: {"v": v} for k, v in values.items()}}
    for eid, way, first, last, values in [
        ("w1:1-2", 1, "z", "m", tags), ("w1:2-3", 1, "m", "a", tags),
        ("w2:2-4", 2, "m", "b", {"highway": "service", "access": "no", "oneway": "no", "lanes": 2})
    ]
]
for label, network, furniture in [("main", net_main, furniture_main), ("B-136", net_after, furniture_after)]:
    network_instance = network.load({"nodes": nodes, "edges": edges}, (0, 0))
    network.assign_sides(network_instance, [], built_up=False)
    first = next(chain for chain in network_instance.chains if chain.id == "c:w1:1-2")
    entry = first.node_a if (first.dirn > 0).mean() >= 0.5 else first.node_b
    network_instance.nodes[entry]["boundary"] = True
    placer, report = furniture.Placer(lambda e, n: np.zeros_like(e)), {}
    furniture.direction_boards(placer, network_instance, {e["id"]: e["attrs"] for e in edges}, report, {})
    signs = [p["src"] for p in placer.items if p["p"].startswith("board_E-2_")]
    print(f"B-136 {label}: upstream entry {entry} at tile boundary; signs={signs}")
    assert len(signs) == (1 if label == "main" else 0)


root = out / "b092-synthetic"
for name in ("ground-overcast-off", "ground-overcast-ambient"):
    path = root / name
    path.mkdir(parents=True, exist_ok=True)
    gi = 0 if name.endswith("off") else 1
    # Deliberate hard mismatch: header says Clear for both folders named Overcast.
    (path / "stats.txt").write_text(
        f"tier=High lighting=clear msaa=1 renderScale=1\n"
        f"[LIGHTING] camera=sample pos=0,0,0 dir=0,0,1 vfov=60 ev=15 mapScene=World gi={gi} sunG=0 sunB=1 farSun=0\n"
    )
    Image.new("RGB", (4, 4), (90, 100, 110)).save(path / "sample.png")
metrics = load("lighting_metrics_review", "codex-b092-s25", "scripts/b092-light-metrics.py")
print("B-092: parser accepted two Clear captures in Overcast folders (result below)")
metrics.pair(root / "ground-overcast-off", root / "ground-overcast-ambient", ["sample=0,0,4,4"])
