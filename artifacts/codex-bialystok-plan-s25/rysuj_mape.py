"""Render audited coverage and the proposed lattice with execution ranks."""
import csv

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.lines import Line2D
from matplotlib.patches import Patch
from shapely import box, get_parts

from pokrycie import OUT, audit, read_json


def paint(ax, geometry, stroke, fill, width=1.0, style="-"):
    for polygon in get_parts(geometry):
        if polygon.geom_type != "Polygon":
            continue
        x, y = polygon.exterior.xy
        if fill:
            ax.fill(x, y, color=fill, linewidth=0)
        ax.plot(x, y, color=stroke, linewidth=width, linestyle=style)
        for hole in polygon.interiors:
            ax.plot(*hole.xy, color=stroke, linewidth=width, linestyle=style)


def main():
    city, active, covered, new = audit()
    with (OUT / "plan.csv").open(encoding="utf-8-sig", newline="") as stream:
        plan = list(csv.DictReader(stream))
    planned = {(int(row["i"]), int(row["j"])): n for n, row in enumerate(plan, 1)}
    assert set(planned) == {tuple(cell["ij"]) for cell in new} and len(planned) == len(plan)
    fig, ax = plt.subplots(figsize=(9.6, 9.6), dpi=100)
    fig.patch.set_facecolor("#faf9f5")
    ax.set_facecolor("#faf9f5")
    definition_only = set(read_json(OUT / "pokrycie.json")["definition_only_city"])
    for name, tile in active.items():
        paint(ax, tile, "#488091", "#fff2cc" if name in definition_only else "#e7f2f4", 0.8)
        label = name.removeprefix("bialystok-")
        if label.startswith(("dw", "dk")):
            prefix, rest = label.split("-", 1)
            label = f"{prefix}\n{rest}"
        ax.text(*tile.centroid.coords[0], label, ha="center", va="center",
                color="#174b60", fontsize=7.6, linespacing=0.95, zorder=5)
    for cell in new:
        tile = box(*cell["bbox"])
        paint(ax, tile, "#b57151", None, 0.85, "--")
        ax.text(*tile.centroid.coords[0], str(planned[tuple(cell["ij"])]),
                ha="center", va="center", color="#81361c", weight="bold", fontsize=9, zorder=5)
    paint(ax, covered, "#a2cad4", "#a2cad4", 0.2)
    for name in sorted(definition_only):
        paint(ax, city.intersection(active[name]), "#e8d39d", "#e8d39d", 0.2)
    paint(ax, city.difference(covered), "#edbd9e", "#edbd9e", 0.2)
    paint(ax, city, "#242423", None, 1.15)
    ax.set_aspect("equal")
    ax.set_xticks(range(772000, 786001, 2000))
    ax.set_yticks(range(586000, 602001, 2000))
    ax.ticklabel_format(style="plain", useOffset=False)
    ax.set_xlabel("E [m]   •   EPSG:2180")
    ax.set_ylabel("N [m]")
    ax.set_title("Gdzie brakuje kafli Białegostoku?", loc="left", fontsize=19, weight="bold", pad=29)
    ax.text(0, 1.012, "Granica PRG 2061011   •   kafle 2048 × 2048 m   •   numery wg kolejności zleceń",
            transform=ax.transAxes, fontsize=9.5, color="#484845")
    ax.legend(handles=[
        Line2D([], [], color="#242423", label="Granica miasta"),
        Patch(facecolor="#a2cad4", edgecolor="#488091", label="Region z produktami"),
        Patch(facecolor="#edbd9e", edgecolor="#b57151", label="Luka w granicy miasta"),
        Patch(facecolor="#e8d39d", edgecolor="#488091", label="Tylko definicja DW676"),
        Patch(facecolor="none", edgecolor="#b57151", linestyle="--", label="Proponowany kafel"),
    ], loc="upper center", bbox_to_anchor=(0.5, -0.084), ncol=3, frameon=False, fontsize=9)
    fig.text(0.5, 0.016, f"Źródła: GUGiK / PRG, Data/regions   •   {len(active) - len(definition_only)} z produktami + {len(definition_only)} definicje + {len(new)} nowe",
             ha="center", fontsize=9, color="#484845")
    fig.subplots_adjust(left=0.10, right=0.985, top=0.915, bottom=0.15)
    fig.savefig(OUT / "mapa-pokrycia.png")


if __name__ == "__main__":
    main()
