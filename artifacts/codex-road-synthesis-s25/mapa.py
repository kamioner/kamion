"""Rysuje przegląd Podlaskiego oraz detal planu na tej samej mapie."""
import json
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.patheffects as pe
import matplotlib.pyplot as plt
from matplotlib.collections import LineCollection
from matplotlib.lines import Line2D
from matplotlib.patches import Patch, Rectangle
from shapely.geometry import shape

OUT = Path(__file__).parent
DATA = json.loads((OUT / "pomiary.json").read_text(encoding="utf8"))
STYLES = {
    "S8 W": ("#174db6", "-"), "DW669": ("#9a47a2", "-"), "DW678": ("#027b81", "-"),
    "DK65 N": ("#ad5621", "-"), "DW676": ("#077146", "-"), "DK8 N": ("#a67b05", "-"),
    "DW670": ("#6260a4", "--"), "DK19 S": ("#bc3456", "--"),
}
TILE_COLOR = "#263645"
DETAIL = (721000, 550000, 795500, 652700)
LABELS = [
    ("Grajewo", 728271, 648008, 6, -7), ("Suchowola", 772773, 642498, 7, -4),
    ("Goniądz", 747515, 631400, 4, 8), ("Mońki", 752380, 622445, -6, -5),
    ("Korycin", 771731, 627856, 7, -4), ("Knyszyn", 761037, 612399, -6, 9),
    ("Tykocin", 751889, 600263, -7, 6), ("Jeżewo", 749535, 592123, -8, -5),
    ("Białystok", 778117, 593314, 8, 4), ("Supraśl", 789414, 602645, 5, 5),
    ("Łupianka Stara", 758832, 582264, -6, -6), ("Zabłudów", 790883, 580959, -5, -8),
    ("Bielsk Podlaski", 782694, 552995, -7, 4),
]


def map_content(ax, detail):
    border = shape(DATA["boundary"])
    for g in getattr(border, "geoms", [border]):
        xs, ys = g.exterior.xy
        ax.fill(xs, ys, fc="#f1f3eb", ec="#a7b9ab", lw=0.75)
    ox, oy, width = DATA["lattice"]
    for route in DATA["routes"]:
        color, _ = STYLES[route["label"]]
        if detail:
            for rec in route["cells"]:
                if rec["existing"]:
                    continue
                i, j = rec["ij"]
                ax.add_patch(Rectangle((ox+i*width, oy+j*width), width, width, fc=color, ec=color, alpha=0.15, lw=0.35))
    for tile in DATA["tiles"].values():
        ax.add_patch(Rectangle((tile["xmin"], tile["ymin"]), width, width, fc=TILE_COLOR, ec="white" if detail else TILE_COLOR,
                               lw=0.33 if detail else 0.15, zorder=3))
    for label in STYLES:
        route = next(r for r in DATA["routes"] if r["label"] == label)
        color, style = STYLES[label]
        x, y = zip(*route["point_chain"])
        lw = 2.2 if detail else 1.2
        ax.plot(x, y, style, color=color, lw=lw, solid_capstyle="round", zorder=4,
                path_effects=[pe.Stroke(linewidth=lw + 1.0, foreground="white"), pe.Normal()])
        if detail and route["blocked_segments"]:
            ax.add_collection(LineCollection(route["blocked_segments"], colors="#3b1521", linewidths=3.3, zorder=5))
    ax.set_aspect("equal")
    ax.set_axis_off()
    return border


def scale(ax, x, y, length):
    ax.plot([x, x+length], [y, y], color=TILE_COLOR, lw=1.8)
    ax.vlines([x, x+length], y-300, y+300, color=TILE_COLOR, lw=1)
    ax.annotate(f"{length//1000} km", (x+length/2, y), xytext=(0, 4), textcoords="offset points",
                ha="center", fontsize=8, color=TILE_COLOR)


fig = plt.figure(figsize=(15.5, 10), facecolor="#fbfcf9")
fig.text(.055, .945, "Podlaskie | kierunki rozbudowy świata", fontsize=28, fontweight="bold", color="#17252c")
fig.text(.057, .908, "54 istniejące kafle i osiem badanych korytarzy • lokalny OSM z 8 listopada 2026", fontsize=12, color="#465d65")
overview = fig.add_axes([.04, .155, .37, .7])
detail = fig.add_axes([.43, .105, .53, .77])
border = map_content(overview, detail=False)
map_content(detail, detail=True)
a, b, c, d = DETAIL
overview.add_patch(Rectangle((a,b),c-a,d-b,fc="none",ec="#72878e",ls="--",lw=0.9))
overview.set_xlim(border.bounds[0]-9000,border.bounds[2]+9000)
overview.set_ylim(border.bounds[1]-7000,border.bounds[3]+5000)
detail.set_xlim(a,c)
detail.set_ylim(b,d)
fig.text(.06, .878, "WOJEWÓDZTWO PODLASKIE", fontsize=10, color="#395667", fontweight="bold")
fig.text(.45, .878, "SIEĆ I KAFLE KANDYDUJĄCE", fontsize=10, color="#395667", fontweight="bold")
for name, x, y, dx, dy in LABELS:
    detail.scatter(x, y, s=7, color="#263645", zorder=6)
    detail.annotate(name, (x, y), xytext=(dx,dy), textcoords="offset points", fontsize=8.8,
                    ha="left" if dx > 0 else "right", va="center", zorder=7, color="#182b34",
                    path_effects=[pe.withStroke(linewidth=2.3, foreground="#fbfcf9")])
detail.scatter(751883, 600314, marker="o", s=68, facecolors="none", edgecolors="#3b1521", linewidths=1.3, zorder=8)
detail.annotate("N", (793200, 649000), xytext=(793200, 644000), ha="center", va="center", fontsize=9,
                arrowprops={"arrowstyle": "-|>", "color": TILE_COLOR, "lw": 0.9})
scale(detail, 726000, 553000, 10000)
scale(overview, border.bounds[0]+4000, border.bounds[1]+7000, 30000)
handles = [Patch(facecolor=TILE_COLOR, label="Kafle w grafie"),
           Patch(facecolor="#d7e3ef", edgecolor="#a8bac7", label="Kafle badane"),
           *[Line2D([0],[0],color=color,ls=style,lw=2.3,label=label) for label,(color,style) in STYLES.items()],
           Line2D([0],[0],color="#3b1521",lw=3,label="DK19: limit HGV"),
           Line2D([0],[0],color="#3b1521",marker="o",mfc="none",ls="none",label="Most z limitem HGV")]
fig.legend(handles=handles, loc="lower center", bbox_to_anchor=(.5,.058), ncol=6, frameon=False,
           columnspacing=1.8, fontsize=9)
fig.text(.055,.036,"Źródło geometrii: © OpenStreetMap contributors (ODbL). Kafle: repozytorium Kamion. Układ EPSG:2180.",
         fontsize=8.5,color="#465d65")
fig.savefig(OUT / "mapa-podlaskie.png", dpi=160)
fig.savefig(OUT / "mapa-podlaskie-podglad.png", dpi=61)
