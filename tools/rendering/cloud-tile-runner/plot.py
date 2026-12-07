"""Plot the measured C# tile phase and coverage against the virtual wall clock."""
import csv
import sys
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt


def plot(output: Path) -> None:
    with (output / "przebiegi.csv").open(newline="", encoding="utf-8") as source:
        rows = list(csv.DictReader(source))

    fig, panels = plt.subplots(
        4, 2, figsize=(9.6, 6.7), dpi=100, layout="constrained",
        sharex=True, gridspec_kw={"height_ratios": [2, 1, 2, 1]},
    )
    phases = {959: 0, 958: 1, 960: 2}
    for column, (half, label) in enumerate((
        ("first", "przed środkiem A → B"),
        ("second", "po środku A → B"),
    )):
        for pair, route in enumerate(("ABC", "ABA")):
            samples = [row for row in rows if row["route"] == route and row["half"] == half]
            weight_ax, phase_ax = panels[pair * 2:pair * 2 + 2, column]
            wall = [float(row["wall_s"]) for row in samples]
            weights = [float(row["coverage"]) for row in samples]
            phase = [phases[int(row["phase"])] for row in samples]
            rebases = [row for row in samples if row["event"] == "after"]
            rebase_time = float(rebases[-1]["wall_s"])
            rebase_weight = float(rebases[-1]["coverage"])
            before_weight = next((
                float(row["coverage"]) for row in samples
                if row["event"] == "before" and float(row["wall_s"]) == rebase_time
            ), rebase_weight)
            pause, resume = (
                float(row["wall_s"]) for row in samples if row["event"] in ("pause", "resume")
            )
            switch = next(
                float(row["wall_s"]) for row in samples
                if float(row["wall_s"]) > rebase_time and float(row["coverage"]) == 0
            )
            for ax in (weight_ax, phase_ax):
                ax.axvspan(pause, resume, color="#e5e9f1", zorder=0)
                for rebase in rebases:
                    ax.axvline(float(rebase["wall_s"]), color="#6a7180", linestyle=":", linewidth=1)
                ax.grid(axis="y", alpha=0.25)
            weight_ax.set_title(f"{' → '.join(route)}, {label}")
            weight_ax.plot(wall, weights, color="#007674", linewidth=2)
            weight_ax.scatter([rebase_time, switch], [rebase_weight, 0], color="#007674", zorder=3)
            if before_weight != rebase_weight:
                weight_ax.scatter(rebase_time, before_weight, facecolors="white",
                                  edgecolors="#007674", zorder=4)
            weight_ax.text((pause + resume) / 2, 0.85, "pauza", ha="center", color="#3f4b60")
            weight_ax.set(ylim=(-0.08, 1.08), yticks=[0, 0.5, 1])
            phase_ax.step(wall, phase, where="post", color="#775191", linewidth=1.6)
            phase_ax.set(ylim=(-0.35, 2.35), yticks=[0, 1, 2], yticklabels=["A", "B", "C"])
            if column == 0:
                weight_ax.set_ylabel("Waga")
                phase_ax.set_ylabel("Faza")
    panels[-1, 0].set(xlim=(0, 11), xticks=range(12))
    for ax in panels[-1]:
        ax.set_xlabel("Czas wirtualny z pauzą [s]")
    fig.suptitle("B-182 · Waga i faza chmur przy ponownej zmianie kafla", fontsize=14)
    fig.savefig(output / "przejscia.png", facecolor="white")


if __name__ == "__main__":
    plot(Path(sys.argv[1]))
