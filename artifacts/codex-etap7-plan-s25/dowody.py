"""Read-only evidence for pre-build lane geometry and the planned crossings."""
import csv
import json
from itertools import pairwise
from math import dist
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import Rectangle
import yaml

from tools.worldgen.regions import REGIONS
from tools.worldgen.streaming.route_links import _blend, lane_path
from tools.worldgen.sources import REPO_ROOT

PROOF = Path(__file__).parent
PLAN = REPO_ROOT / "Data/Plans/d67-etap7"
LATER = {"dk65-05", "dk65-06", "s19-krynice-01", "s19-krynice-02"}


def map_route(proposal):
    measure = json.loads((PROOF / "slad-s19.json").read_bytes())
    fig, ax = plt.subplots(figsize=(7.8, 8.6), layout="constrained")
    regions = dict.fromkeys(tile for c in proposal["corridors"] for tile in c["tiles"])
    for tile in regions:
        x, y, xx, yy = REGIONS[tile].bbox
        fill = "#f4e3ba" if tile.startswith("s19-") else "#e2d9ec" if tile in LATER else "#edf1f3"
        ax.add_patch(Rectangle((x, y), xx - x, yy - y, fc=fill, ec="#76838e", lw=.65))
        ax.annotate(tile, (x + 85, yy - 125), fontsize=7, va="top", color="#182837")
    for key, label, color, line in (
            ("rows", "W stronę Krynic", "#9d3e21", "-"),
            ("back_rows", "W stronę S8", "#114c7f", "--")):
        points = [pt for row in measure[key] for pt in row["points"]]
        ax.plot(*zip(*points), line, color=color, lw=1.6, label=label)
    seams = [row for row in measure["seams"] if row["direction"] == "tam"]
    ax.scatter(*zip(*(row["xy"] for row in seams)), s=15, color="#242e35", zorder=5, label="Przecięcia tam")
    ax.annotate("Ponowna wizyta w dk65-01\n119,50 m w Jeronikach",
                seams[2]["xy"], (766200, 594250), fontsize=8, arrowprops={"arrowstyle": "->"})
    ax.set_aspect("equal")
    ax.set_xlim(764450, 771100)
    ax.set_ylim(593020, 605650)
    ax.ticklabel_format(useOffset=False, style="plain")
    ax.set(xlabel="E [m] (EPSG:2180)", ylabel="N [m] (EPSG:2180)", title="S8 – S19 – DK65 · etap 7")
    ax.legend(loc="upper left", fontsize=8)
    fig.savefig(PROOF / "mapa-s19.png", dpi=110)
    plt.close(fig)


def lane_audit(proposal):
    edges = {}
    unadjusted = {}
    checks = {r["id"]: r for r in json.loads((PROOF / "kontrola-grafu.json").read_bytes())}
    for link in proposal["links"]:
        if link["tile"] in LATER:
            continue
        path = lane_path(link["tile"], None, link["start_epsg2180"], link["end_epsg2180"],
                         vias=link["via_epsg2180"])
        assert path["nodes"] == checks[link["id"]]["nodes"], link["id"]
        key = "link:" + link["id"]
        world = [[a + b for a, b in zip(point, path["origin"])] for point in path["points"]]
        unadjusted[key] = (world[0][:], world[-1][:])
        if link.get("head_from"):
            _blend(world, edges[link["head_from"]][1], head=True)
        edges[key] = (world[0], world[-1])
    with (PROOF / "szwy-pasy-kotwic.csv").open("w", encoding="utf-8", newline="") as stream:
        writer = csv.writer(stream, lineterminator="\n")
        writer.writerow(("kierunek", "z_link", "do_link", "odleglosc_surowa_m", "odleglosc_po_dopasowaniu_m"))
        for corridor in proposal["corridors"]:
            for a, b in pairwise(corridor["paths"]):
                if a in edges and b in edges:
                    gap = dist(edges[a][1], edges[b][0])
                    before = dist(unadjusted[a][1], unadjusted[b][0])
                    writer.writerow((corridor["id"], a, b, round(before, 3), round(gap, 3)))
    print(f"Przeliczono pasy dla {len(edges)} wizyt w istniejących grafach.")


if __name__ == "__main__":
    data = yaml.safe_load((PLAN / "route_links.WORKING_VALUE.yaml").read_text(encoding="utf-8"))
    map_route(data)
    lane_audit(data)
