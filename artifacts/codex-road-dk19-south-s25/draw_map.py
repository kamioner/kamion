"""Render the offline map from the measured OSM geometry and the 2048 m grid."""

import json
from pathlib import Path

import matplotlib
matplotlib.use("Agg")

import matplotlib.pyplot as plt
from matplotlib.lines import Line2D
from matplotlib.patches import Rectangle
from shapely.geometry import shape

OUT = Path(__file__).resolve().parent
COLOR = {"connector_m": "#8b5200", "dk19_m": "#a01e35", "old_m": "#246445", "s19_variant_m": "#334f9a"}
DATA = json.loads((OUT / "pomiary-osm.json").read_text(encoding="utf-8"))
PLACES = {}
for place in sorted(DATA["places"], key=lambda row: row["offset_m"], reverse=True):
    PLACES[place["name"]] = place["xy"]


def lines(geometry):
    if geometry.geom_type == "LineString":
        yield geometry.coords
    else:
        for part in getattr(geometry, "geoms", []):
            yield from lines(part)


def plot(ax, coords, **kwargs):
    x, y = zip(*coords)
    ax.plot(x, y, **kwargs)


def frame(ax, limits, seam=False):
    ax.set(xlim=limits[:2], ylim=limits[2:], aspect="equal", facecolor="#f8f8f3")
    ax.set_xticks([])
    ax.set_yticks([])
    for spine in ax.spines.values():
        spine.set_color("#b6bfbd")
    covered = {(t["i"], t["j"]): t for t in DATA["tiles"]}
    for i, j in covered:
        t = covered[i, j]
        x, y, _, _ = t["bbox"]
        ax.add_patch(Rectangle((x, y), 2048, 2048, facecolor="#eedfc8" if j == -3 else "#e4ebe5",
                               edgecolor="#98aa9d", linewidth=0.6, alpha=0.60, zorder=1))
    for x in (776971, 779019):
        ax.add_patch(Rectangle((x, 589055), 2048, 2048, facecolor="#b9d5c8",
                               edgecolor="#789a8a", linewidth=0.8, zorder=1))
    visited = set()
    for wid, geom, tags in DATA["context"]:
        if wid in visited:
            continue
        visited.add(wid)
        if tags.get("waterway"):
            color, width, style = "#69a4b6", 0.8, "-"
        elif tags.get("railway"):
            color, width, style = "#68706e", 0.6, ":"
        elif tags.get("ref") == "S19" and tags.get("highway") in {"proposed", "construction"}:
            color, width, style = "#8386a4", 0.8, (0, (7, 4))
        else:
            color, width, style = "#a6aea8", 0.58, "-"
        for coords in lines(shape(geom)):
            if len(coords) > 1:
                plot(ax, coords, color=color, linewidth=width, linestyle=style, zorder=2)
    for name, route in DATA["route_xy"].items():
        if name == "s19_variant_m":
            plot(ax, route, color=COLOR[name], linestyle=(0, (4, 2)), linewidth=2.1, zorder=5)
        else:
            plot(ax, route, color="#fffefa", linewidth=4.1, zorder=3)
            plot(ax, route, color=COLOR[name], linewidth=2.35, zorder=4)
    if seam:
        for name in ("kuronia_e", "dg_e", "dk19_s"):
            x, y = DATA["seams"][name]
            ax.scatter(x, y, s=29, ec="#132929", fc="#fffefa", lw=1, zorder=10)


def label(ax, xy, text, dx=8, dy=0, size=9, weight="normal"):
    ax.annotate(text, xy, xytext=(dx, dy), textcoords="offset points",
                ha="left" if dx > 0 else "right", va="center",
                fontsize=size, color="#203230", weight=weight, zorder=12,
                bbox={"fc": "#f8f8f3", "ec": "none", "alpha": 0.92, "pad": 1})


def place(ax, name, dx=7, dy=0, size=9):
    x, y = PLACES[name]
    ax.scatter(x, y, s=11, c="#253435", ec="white", lw=0.55, zorder=8)
    label(ax, (x, y), name, dx, dy, size, "bold" if name in {"Zabłudów", "Bielsk Podlaski"} else "normal")


def scale(ax, x, y, m):
    ax.plot([x, x + m], [y, y], c="#203230", lw=1.4, solid_capstyle="butt", zorder=8)
    ax.plot([x, x + m], [y, y], marker="|", c="#203230", lw=0, ms=6, zorder=8)
    ax.text(x + m / 2, y + (ax.get_ylim()[1] - ax.get_ylim()[0]) * 0.022,
            f"{m / 1000:g} km", ha="center", fontsize=8, color="#203230", zorder=8)


def main():
    plt.rcParams.update({"font.family": "DejaVu Sans", "figure.facecolor": "#fcfbf6"})
    fig = plt.figure(figsize=(9.6, 9.6), dpi=100)
    fig.text(0.05, 0.948, "DK19 na południe od Białegostoku", size=23, weight="bold", color="#173331")
    fig.text(0.05, 0.918, "Dojlidy → Zabłudów → Narew → Chraboły → Bielsk Podlaski", size=11, color="#3e5d58")

    overview = fig.add_axes([0.049, 0.083, 0.45, 0.81])
    frame(overview, (775250, 794800, 551500, 592000), seam=True)
    overview.annotate("N", xy=(792900, 591250), xytext=(792900, 588950),
                      fontsize=10, weight="bold", ha="center",
                      arrowprops={"arrowstyle": "-|>", "color": "#203230"}, color="#203230")
    for name, dx, dy in [
        ("Dojlidy Górne", -5, -8), ("Kuriany", 6, 0), ("Protasy", 6, 0), ("Zwierki", -7, 0),
        ("Zabłudów", -7, 6), ("Koźliki", 7, 0), ("Laszki", 7, 0), ("Ryboły", 7, 0),
        ("Chraboły", 7, -2), ("Haćki", 7, 0), ("Proniewicze", 7, 0), ("Bielsk Podlaski", 7, 0),
    ]:
        place(overview, name, dx, dy)
    for name, at, dx in [("Narew", 26170.6, 9), ("węzeł S19", 29620.9, 9)]:
        e = min(DATA["events"]["dk19"], key=lambda row: abs(row["at_m"] - at))
        label(overview, e["xy"], name, dx, 3, 8)
    scale(overview, 776100, 552550, 5000)

    north = fig.add_axes([0.515, 0.60, 0.434, 0.265])
    frame(north, (778750, 785320, 588400, 591580), seam=True)
    fig.text(0.52, 0.872, "Styk z Białymstokiem", fontsize=13, weight="bold", color="#173331")
    for xy, title in [
        ((780860, 590920), "Dojlidy\nistniejący kafel"),
        ((783020, 590920), "Dojlidy Górne\nkafel z planu"),
        ((785060, 590920), "Komórka (3, −3)\ndo dodania"),
    ]:
        label(north, xy, title, -1, 0, 8)
    label(north, DATA["seams"]["kuronia_e"], "Kuronia", -6, -11, 8)
    label(north, DATA["seams"]["dk19_s"], "km 0", 7, 0, 8, "bold")
    scale(north, 779000, 588600, 1000)

    south = fig.add_axes([0.515, 0.346, 0.434, 0.215])
    frame(south, (781150, 784275, 563900, 566450))
    fig.text(0.52, 0.575, "DK19 przy węźle S19", fontsize=13, weight="bold", color="#173331")
    label(south, (782745, 565075), "wschodnie rondo\nkm 29,62", 8, -7, 8)
    label(south, (782615, 565220), "zachodnie rondo", -5, 6, 8)
    label(south, (782450, 564630), "S19", -10, -4, 8)
    label(south, (782968, 564235), "dawny ślad", 6, 0, 8)
    scale(south, 781300, 564130, 500)

    items = [
        (COLOR["connector_m"], "-", "Kuronia i wylot z miasta"),
        (COLOR["dk19_m"], "-", "DK19 według lokalnego OSM"),
        (COLOR["old_m"], "-", "Dawny ślad do Bielska"),
        (COLOR["s19_variant_m"], (0, (4, 2)), "Wariant dojazdu przez S19"),
        ("#8386a4", (0, (7, 4)), "S19 proponowana w wyciągu"),
        ("#69a4b6", "-", "Rzeki"),
    ]
    fig.legend(
        handles=[Line2D([], [], color=c, lw=2.1, ls=ls, label=txt) for c, ls, txt in items],
        loc="upper left", bbox_to_anchor=(0.523, 0.33), frameon=False,
        fontsize=9.2, labelcolor="#203230",
    )
    fig.text(0.526, 0.149, "Siatka 2 048 × 2 048 m", fontsize=9, color="#3e5d58")
    fig.text(0.526, 0.126, "Ciemnozielone pola · istniejące kafle", fontsize=8, color="#3e5d58")
    fig.text(0.526, 0.105, "Komórki planu obejmują również wariant przez S19.", fontsize=8, color="#3e5d58")
    fig.text(0.05, 0.045, "© OpenStreetMap contributors · lokalny wyciąg Podlaskie 261108 · ODbL · układ EPSG:2180",
             fontsize=8, color="#3e5d58")
    fig.savefig(OUT / "mapa-dk19.png")


if __name__ == "__main__":
    main()



