"""Plot the two numerical traces from the B-184 .NET runner."""

import argparse
import csv
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.ticker import FuncFormatter


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    with (args.output / "timeline.csv").open(newline="", encoding="utf-8") as source:
        rows = list(csv.DictReader(source))
    wall = [int(row["wall_s"]) / 3600 for row in rows]
    events = {row["event"]: t for row, t in zip(rows, wall) if row["event"]}

    for mode, title, first, second in (
        ("before", "Przed · bieżący kod", "Kabina", "Godzina biur z presetu"),
        ("contract", "Po · kontrakt długiej jazdy", "Kabina i biura · jeden zegar", None),
    ):
        figure, (clock, windows) = plt.subplots(2, 1, figsize=(9.6, 5.4), dpi=100, sharex=True)
        cab = [float(row[f"cab_{mode}_min"]) / 60 for row in rows]
        # Break the polyline at midnight instead of drawing a backward jump through the day.
        cuts = [0] + [i for i in range(1, len(cab)) if cab[i] < cab[i - 1] - 12] + [len(cab)]
        for start, end in zip(cuts, cuts[1:]):
            clock.plot(wall[start:end], cab[start:end], color="#145b85", lw=2, label=first if start == 0 else None)
            if start != 0:
                clock.scatter(wall[start], cab[start], color="#145b85", s=18, zorder=3)
        if second:
            clock.step(wall, [float(row["office_before_hour"]) for row in rows], where="post",
                       color="#905602", ls="--", label=second)
        clock.set(ylim=(-1, 25), ylabel="Czas lokalny", title=title)
        clock.set_yticks([0, 6, 12, 18, 24])
        clock.yaxis.set_major_formatter(FuncFormatter(lambda value, _: f"{value:02.0f}:00"))
        clock.legend(loc="lower left", frameon=False)
        windows.plot(wall, [100 * float(row[f"base_{mode}"]) for row in rows], color="#905602",
                     ls="--", label="Udział bazowy wg godziny")
        windows.plot(wall, [100 * float(row[f"effective_{mode}"]) for row in rows], color="#25624b",
                     lw=2, label="Udział po uwzględnieniu słońca")
        windows.set(xlabel="Czas od startu próby [h]", ylabel="Okna biurowe [%]", ylim=(-2, 56), xlim=(0, 12.3))
        windows.legend(loc="upper right", frameon=False)
        for axis in (clock, windows):
            axis.axvline(events["switch"], color="#676767", ls=":")
            axis.axvspan(events["pause_start"], events["pause_end"], color="#82919c", alpha=.22)
            axis.grid(axis="y", alpha=.23)
        clock.text(events["switch"] - .1, 2, "Zmiana presetu", ha="right", va="bottom", fontsize=9)
        clock.text(events["pause_end"] + .1, 2, "Pauza", va="bottom", fontsize=9)
        figure.tight_layout()
        figure.savefig(args.output / f"{mode}.png")
        plt.close(figure)


if __name__ == "__main__":
    main()
