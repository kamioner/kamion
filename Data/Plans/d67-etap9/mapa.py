"""Mapa kontrolna planu, w EPSG:2180."""
import argparse
import csv
import json
from contextlib import ExitStack
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import rasterio
from matplotlib.patches import Rectangle
from rasterio.merge import merge
from rasterio.transform import array_bounds

from plan import ANCHOR, PLAN, route_line
from pozyskaj import ROOT, _as_epsg2180, rows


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


def draw_bridge(out):
    measurement = json.loads((out / "osm-pomiar.json").read_text("utf-8-sig"))
    seam = next(row for row in measurement["seams"] if 269075493 in row["bridge"])
    x, y = seam["xy"]
    bounds = (x - 130, y - 100, x + 125, y + 100)  # WORKING_VALUE, kadr do kontroli
    files = {r["godlo"]: ROOT / r["local_path"] for r in rows("cache.csv")
             if r["manifest"].startswith("gugik-orto-")}
    relevant = sorted({r["godło_1_5000"] for r in rows("arkusze.csv") if r["produkt"] == "ORTO"
                       and r["region"] in {"dk19-sokolka-02", "dk19-sokolka-03"}})
    with ExitStack() as stack:
        sources = [stack.enter_context(rasterio.open(files[key])) for key in relevant]
        vrts = []
        aligned = _as_epsg2180(sources, vrts)
        for vrt in vrts:
            stack.enter_context(vrt)
        rgb, transform = merge(aligned, bounds=bounds, indexes=[1, 2, 3], res=0.25)
    x0, y0, x1, y1 = array_bounds(rgb.shape[1], rgb.shape[2], transform)
    fig, axis = plt.subplots(figsize=(8, 6), layout="constrained")
    axis.imshow(rgb.transpose(1, 2, 0), extent=(x0, x1, y0, y1))
    for key, color, label in (("rows", "#f7c66c", "W stronę Sokółki"), ("back_rows", "#74e4f0", "Powrót")):
        axis.plot(*route_line(measurement[key]).xy, color=color, linewidth=1.5, label=label)
    axis.axhline(y, color="white", linestyle="--", linewidth=1.2, label="Szew 02–03")
    axis.set(title="DK19 · wiadukt OSM 269075493 i obie jezdnie", xlim=(x0, x1), ylim=(y0, y1),
             xlabel="E [m]", ylabel="N [m]")
    axis.ticklabel_format(style="plain", useOffset=False)
    axis.legend(loc="upper left", fontsize=8)
    fig.text(0.98, 0.008, "Ortofoto GUGiK · © OpenStreetMap contributors, ODbL 1.0", ha="right", fontsize=7)
    fig.savefig(out / "ortofoto-wiadukt-02-03.png", dpi=120)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dowody", type=Path)
    parser.add_argument("--ortofoto", action="store_true", help="Dodaj zbliżenie szwu na rastrze GUGiK")
    args = parser.parse_args()
    draw(args.dowody)
    if args.ortofoto:
        draw_bridge(args.dowody)
