"""Przygotuj identyczne wejście dla obu analizatorów i narysuj dowód offline B-287."""
import csv
import json
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
REPO = HERE.parents[1]
sys.path.insert(0, str(REPO / "tools/pcperf/tests"))
from test_sweep_analyze import make_report, populate


def prepare():
    for name in ("before", "after", "missing"):
        root = HERE / name
        populate(root)
        # Oryginalny analizator wymagał liczbowego CPU. Porównanie A/B ma takie samo wejście.
        report = root / "runs/grid-0__unc-Low/pc-report.json"
        data = json.loads(report.read_text(encoding="utf-8"))
        data["metrics"]["cpu_main_ms"]["p50"] = 8
        report.write_text(json.dumps(data), encoding="utf-8")
        if name != "missing":
            for i, (tris, draws) in enumerate([(1, 1), (2, 1), (1, 2)]):
                make_report(root, f"ultra-{i}", "Ultra", tris=tris, draws=draws)


def render():
    import matplotlib.pyplot as plt
    import numpy as np

    for name, title in (("before", "Przed zmianą"), ("after", "Po zmianie")):
        fit = json.loads((HERE / name / "fit.json").read_text(encoding="utf-8"))
        high = fit["High"]
        with (HERE / name / "summary.csv").open(newline="", encoding="utf-8") as file:
            rows = [row for row in csv.DictReader(file) if row["cfg"] == "unc-High"]
        valid = [row for row in rows if row["verdict"] != "INVALID"]
        bad = next(row for row in rows if row["verdict"] == "INVALID")
        x = [float(row["tris_p50"]) / 1e6 for row in valid]
        y = [float(row["draws_p50"]) / 1e3 for row in valid]
        excluded_point = (float(bad["tris_p50"]) / 1e6, float(bad["draws_p50"]) / 1e3)
        rank = high.get("rank")
        if rank is None:
            baseline_matrix = np.column_stack([np.ones(len(rows)), [*x, excluded_point[0]],
                                               [*y, excluded_point[1]]])
            rank = np.linalg.matrix_rank(baseline_matrix)
        fig, ax = plt.subplots(figsize=(7.8, 4.4), dpi=120)
        fig.subplots_adjust(left=0.15, right=0.96, top=0.78, bottom=0.27)
        fig.suptitle(f"{title}  ·  B-287 / High", x=0.15, ha="left", fontsize=17, weight="bold")
        ax.plot(x, y, color="#90a5b4", linewidth=1, linestyle="--")
        ax.scatter(x, y, color="#136f70", s=65, zorder=3)
        ax.scatter(*excluded_point, color="#a13e25", s=85, zorder=3,
                   marker="o" if name == "before" else "x")
        ax.annotate("INVALID · użyta" if name == "before" else "INVALID · wykluczona",
                    excluded_point, xytext=(12, -24), textcoords="offset points", color="#882d1c")
        ax.set(xlim=(0.7, 3.3), ylim=(0.7, 3.3), xticks=[1, 2, 3], yticks=[1, 2, 3],
               xlabel="Trójkąty p50 [mln]", ylabel="Draw calls p50 [tys.]")
        ax.grid(alpha=0.2)
        text = f"Użyte próbki: {high['n']}  |  Ranga: {rank}/3"
        status = "Opublikowano trzy współczynniki" if high["frame_ms"] else "Brak dopasowania: zbyt mała próba"
        fig.text(0.15, 0.116, f"{text}  |  {status}", fontsize=10)
        fig.text(0.15, 0.057, "Syntetyczne raporty PC. Pozycje punktów identyczne w obu próbach.", fontsize=9, color="#414954")
        fig.savefig(HERE / f"high-{name}.png")
        plt.close(fig)


if __name__ == "__main__":
    {"prepare": prepare, "render": render}[sys.argv[1]]()
