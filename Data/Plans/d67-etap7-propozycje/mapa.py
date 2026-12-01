"""Draw the planning map and generate the non-executable stage 7 queue."""
import csv
import json

import matplotlib
matplotlib.use("Agg")
import matplotlib.patheffects as effects
import matplotlib.pyplot as plt
from matplotlib.patches import Patch, Rectangle
from matplotlib.lines import Line2D

from pomiar import FWD, OUT, PLAN, ROOT, T, bounds, existing_tiles

TITLES = {
    "S19": "7 · S19: Białystok Zachód – Krynice",
    "S8": "8 · S8: Jeżewo – Zambrów",
    "DK19N": "9 · DK19: Wasilków – Sokółka",
    "DK19S": "Rezerwa · DK19/S19: Dojlidy – Bielsk Podlaski",
}
COLORS = {"S19": "#006e61", "S8": "#8e5700", "DK19N": "#225499", "DK19S": "#a02244"}
BACKGROUND = "#f4f3ee"
INK = "#263237"
PLACES = (
    ("Białystok", 23.166, 53.133, (5, 6)),
    ("Mońki", 22.799, 53.404, (-6, 8)),
    ("Grajewo", 22.453, 53.647, (6, -1)),
    ("Tykocin", 22.773, 53.205, (-9, 6)),
    ("Supraśl", 23.342, 53.206, (6, 6)),
    ("Sokółka", 23.503, 53.397, (6, 7)),
    ("Wasilków", 23.202, 53.202, (4, -11)),
    ("Krynice", 22.985, 53.237, (-6, 7)),
    ("Jeżewo", 22.735, 53.139, (-7, 9)),
    ("Zambrów", 22.253, 52.982, (1, -3)),
    ("Zabłudów", 23.338, 53.015, (7, 1)),
    ("Bielsk Podlaski", 23.190, 52.765, (4, 2)),
    ("Suchowola", 23.105, 53.579, (7, 5)),
    ("Korycin", 23.093, 53.392, (6, 5)),
)

def display_grid(ax, old_tiles, routes):
    for ij, entries in old_tiles.items():
        stages = [stage for _, stage in entries if stage is not None]
        if stages:
            x, y, _, _ = bounds(*ij)
            face = "#c5c9c4" if min(stages) == 0 else "#dfdcd2"
            ax.add_patch(Rectangle((x, y), T, T, fc=face, ec=BACKGROUND, lw=0.4))
    for code, result in routes.items():
        color = COLORS[code]
        for ij in result["new"]:
            x, y, _, _ = bounds(*ij)
            ax.add_patch(Rectangle((x, y), T, T, fc=color, alpha=0.17, ec=color, lw=0.7))
        for collection in (result["rows"], result["back_rows"]):
            line = [point for row in collection for point in row["points"]]
            x, y = zip(*line)
            ax.plot(x, y, color=color, lw=1.8, ls="--" if code == "DK19S" else "-",
                    solid_capstyle="round", zorder=4)
        for point in (result["rows"][0]["points"][0], result["rows"][-1]["points"][-1]):
            ax.scatter(*point, s=12, ec=color, fc=BACKGROUND, lw=1.25, zorder=5)


def render(routes):
    fig, ax = plt.subplots(figsize=(8, 8))
    fig.patch.set_facecolor(BACKGROUND)
    ax.set_facecolor(BACKGROUND)
    fig.subplots_adjust(left=.085, right=.95, top=.865, bottom=.2)
    fig.text(.087, .944, "Podlasie · kolejne drogi", color=INK, fontsize=22, weight="bold")
    fig.text(.089, .909, "Etapy 7–9 i wariant południowy", color=INK, fontsize=11)
    display_grid(ax, existing_tiles(), routes)
    for name, lon, lat, offset in PLACES:
        x, y = FWD.transform(lon, lat)
        label = ax.annotate(name, (x, y), xytext=offset, textcoords="offset points",
                            ha="left" if offset[0] >= 0 else "right", va="center",
                            color=INK, fontsize=8.5, zorder=6)
        label.set_path_effects([effects.withStroke(linewidth=2.8, foreground=BACKGROUND)])
    ax.set(xlim=(710500, 806500), ylim=(546500, 656800), aspect="equal")
    ax.axis("off")
    ax.annotate("N", xy=(.96, .93), xytext=(.96, .99), xycoords="axes fraction",
                ha="center", va="center", color=INK, fontsize=10,
                arrowprops=dict(arrowstyle="<|-", lw=1.2, color=INK))
    ax.hlines(550000, 713000, 723000, color=INK, linewidth=1.5)
    ax.vlines((713000, 723000), 549500, 550500, color=INK, linewidth=1)
    ax.text(718000, 551000, "10 km", ha="center", color=INK, fontsize=8)
    handles = [
        Patch(fc="#c5c9c4", label="Sieć d67-full"),
        Patch(fc="#dfdcd2", label="Etapy 1–6"),
        *(Line2D([0], [0], color=COLORS[code], lw=2,
                 ls="--" if code == "DK19S" else "-", label=title)
          for code, title in TITLES.items()),
    ]
    fig.legend(handles=handles, loc="lower left", bbox_to_anchor=(.08, .069),
               ncol=2, fontsize=9, frameon=False, handlelength=2.1, columnspacing=2.1)
    fig.text(.089, .039, "Kolorowe pola · nowe kafle 2048 m   |   © OpenStreetMap contributors · ODbL",
             color=INK, fontsize=8)
    fig.savefig(ROOT / "docs/owner/kolejne-drogi.png", dpi=120)
    plt.close(fig)


def write_queue(route):
    existing = existing_tiles()
    fields = ("chain", "tile", "build_s", "total_s", "source_wave", "fala",
              "odsloniete_przy_plocie", "depends_on", "status")
    new_cells = [tuple(ij) for ij in route["new"]]
    names = {ij: f"s19-krynice-{n:02}" for n, ij in enumerate(new_cells, 1)}
    for ij, entries in existing.items():
        for name, stage in entries:
            if stage is not None:
                names.setdefault(ij, name)
    visited = [tuple(v["ij"]) for v in route["visits"]]
    with (PLAN / "queue.csv").open("w", encoding="utf-8", newline="") as file:
        writer = csv.DictWriter(file, fieldnames=fields, lineterminator="\n")
        writer.writeheader()
        for ij in new_cells:
            idx = visited.index(ij)
            predecessor, successor = visited[idx-1], visited[idx+1]
            deps = [names[predecessor]]
            if successor not in new_cells and names[successor] not in deps:
                deps.append(names[successor])
            writer.writerow(dict(chain="S19", tile=names[ij], fala="etap7",
                                 depends_on=" ".join(deps), status="szkic_preflight"))


if __name__ == "__main__":
    routes = json.loads((OUT / "osm-pomiar.json").read_text(encoding="utf-8"))["routes"]
    render(routes)
    write_queue(routes["S19"])
