"""Mapa kontrolna planu, w EPSG:2180."""
import argparse
import csv
import json
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import Rectangle

from plan import ANCHOR, PLAN, route_line


def draw(out):
    measurement = json.loads((out / "osm-pomiar.json").read_text("utf-8-sig"))
    fig, axis = plt.subplots(figsize=(8, 8), layout="constrained")
    with (PLAN / "obwiednie.csv").open(encoding="utf-8", newline="") as stream:
        for row in csv.DictReader(stream):
            x, y = float(row["xmin"]), float(row["ymin"])
            anchor = row["region"] == ANCHOR
            axis.add_patch(Rectangle((x, y), 2048, 2048, linewidth=0.7,
                                     facecolor="#e8e4d8" if anchor else "#e4ece8", edgecolor="#687d74"))
            axis.text(x + 1024, y + 280, "Kotwica" if anchor else row["region"][-2:],
                      ha="center", color="#43584f", fontsize=8)
    for key, style, color, label in (
        ("rows", "-", "#224a63", "W stronę Sokółki"), ("back_rows", "--", "#afc3d1", "Powrót"),
    ):
        line = route_line(measurement[key])
        axis.plot(*line.xy, style, color=color, linewidth=1.6, label=label)
    seam = next(row for row in measurement["seams"] if 269075493 in row["bridge"])
    axis.annotate("Wiadukt na szwie 02–03", xy=seam["xy"], xytext=(782900, 600500),
                  arrowprops={"arrowstyle": "->", "color": "#78562d"}, color="#78562d", fontsize=9)
    axis.annotate("Narożnik 20 · 99 m", xy=(797440, 623925), xytext=(788600, 625000),
                  arrowprops={"arrowstyle": "->", "color": "#78562d"}, color="#78562d", fontsize=9)
    axis.set(title="DK19 Wasilków – Czarna Białostocka – Sokółka", xlabel="E [m]", ylabel="N [m]",
             aspect="equal")
    axis.ticklabel_format(style="plain", useOffset=False)
    axis.legend(loc="upper left", frameon=False, fontsize=8, title="EPSG:2180 · siatka 2048 m")
    fig.text(0.98, 0.008, "© OpenStreetMap contributors · ODbL 1.0", ha="right", fontsize=7)
    fig.savefig(out / "mapa-etap9.png", dpi=120)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dowody", type=Path)
    draw(parser.parse_args().dowody)
