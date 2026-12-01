import csv
import json
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import Patch, Rectangle
import yaml

root = Path(__file__).resolve().parents[2]
graph = next((root / "game/Assets/_Project").rglob("tile_graph.json"))
groups = [json.loads(graph.read_text(encoding="utf-8"))["tiles"]]
for stage in range(1, 7):
    queue = root / f"Data/Plans/d67-etap{stage}/queue.csv"
    with queue.open(encoding="utf-8-sig") as stream:
        regions = [root / "Data/Regions" / row["tile"] / "region.yaml" for row in csv.DictReader(stream)]
    groups.append([yaml.safe_load(path.read_text(encoding="utf-8"))["bbox"] for path in regions])
assert list(map(len, groups)) == [54, 14, 13, 23, 8, 17, 21]

colors = ["#555f69", "#ac5526", "#a73f70", "#3276ac", "#24734c", "#b18612", "#7564a6"]
names = ["Obecna sieć", "1   Krywlany i Tykocin", "2   Łupianka Stara", "3   Grajewo", "4   Supraśl", "5   Korycin", "6   Okolice Suchowoli"]
fig, ax = plt.subplots(figsize=(7.5, 4.0))
for tiles, color in zip(groups, colors):
    for box in tiles:
        x, y = box["xmin"], box["ymin"]
        ax.add_patch(Rectangle((x, y), box["xmax"]-x, box["ymax"]-y, facecolor=color, edgecolor="white", linewidth=.3))
ax.autoscale_view()
ax.set_aspect("equal")
ax.axis("off")
ax.annotate("Białystok", (781000, 593000), (784000, 582000), fontsize=9, arrowprops=dict(arrowstyle="-", color="#555f69"))
ax.text(.95, .95, "↑ N", transform=ax.transAxes, ha="right")
ax.legend([Patch(color=c) for c in colors], names, loc="center left", bbox_to_anchor=(1, .5), frameon=False, labelspacing=.9)
fig.savefig(root / "docs/owner/nowe-drogi.png", dpi=170, bbox_inches="tight")
