"""Compare B-244 runner CSVs and plot the braking phase of each run offline."""

import argparse
import csv
import math
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
from matplotlib import pyplot as plt


CASES = {
    "dry": ("dry", "Sucho", "#333333"),
    "wet": ("wet", "Mokro", "#765286"),
    "wet_left": ("split_wet_left", "Mokro z lewej", "#0072b2"),
    "wet_right": ("split_wet_right", "Mokro z prawej", "#d55e00"),
}
LOADS = {"empty": "Pusty zestaw", "laden40": "40 t"}
MIN_SLIP_SPEED_MS = 2.0  # WORKING_VALUE: exclude low-speed slip at standstill.


def read_trace(raw, case, load):
    scenario = f"brake_80_0_{CASES[case][0]}_abs_comb@{load}"
    with (raw / case / f"{scenario}.csv").open(newline="", encoding="utf-8") as file:
        rows = list(csv.DictReader(file, strict=True))
    return [{key: float(value) for key, value in row.items()
             if key not in {"step_us", "commit", "config_id"}} for row in rows]


def braking(rows):
    start = next(i for i, row in enumerate(rows) if row["brake_in"] > 0.05)
    stop = next(i for i in range(start, len(rows)) if abs(rows[i]["v_fwd"]) < 0.05)
    return rows[start - 1], rows[start:stop + 1]


def by_side(row, side, suffix):
    return [value for key, value in row.items() if key.endswith(f"_{side}_{suffix}")]


def slip(row, side):
    return max(0.0, -min(by_side(row, side, "slip")))


def measure(rows):
    start, phase = braking(rows)
    moving = [row for row in phase if row["v_fwd"] >= MIN_SLIP_SPEED_MS]
    stop = phase[-1]
    return {
        "stop_distance_m": math.dist([start[k] for k in "xyz"], [stop[k] for k in "xyz"]),
        "tractor_stop_x_m": stop["x"] - start["x"],
        "trailer_stop_x_m": stop["trailer_x"] - start["trailer_x"],
        "max_articulation_deg": max(abs(row["articulation_deg"]) for row in phase),
        **{f"peak_braking_slip_{side}": max(slip(row, side) for row in moving) for side in "LR"},
        **{f"abs_wheel_samples_{side}": int(sum(sum(by_side(row, side, "abs")) for row in moving))
           for side in "LR"},
    }


def plot(traces, path, title):
    fig, grid = plt.subplots(2, 3, figsize=(9.6, 6), dpi=100, layout="constrained")
    for (load, label), (track, slips, articulation) in zip(LOADS.items(), grid):
        for case, (_, name, color) in CASES.items():
            if (case, load) not in traces:
                continue
            start, phase = braking(traces[case, load])
            time = [row["t"] - start["t"] for row in phase]
            moving = [(t, row) for t, row in zip(time, phase) if row["v_fwd"] >= MIN_SLIP_SPEED_MS]
            for x, z, style in (("x", "z", "-"), ("trailer_x", "trailer_z", "--")):
                track.plot([row[z] - start["z"] for row in phase], [row[x] for row in phase],
                           style, color=color, label=name if x == "x" else None)
            for side, style in (("L", "-"), ("R", "--")):
                slips.plot([t for t, _ in moving], [slip(row, side) for _, row in moving],
                           style, color=color, linewidth=0.85)
            articulation.plot(time, [row["articulation_deg"] for row in phase], color=color)
        track.set(title=label, xlabel="Z od początku hamowania [m]", ylabel="X [m]", xlim=(-10, 60), ylim=(-5, 5))
        track.axhline(0, color="0.6", linewidth=0.7)
        track.legend(loc="upper left", fontsize=7, ncols=2)
        slips.set(xlabel="Czas od początku hamowania [s]", ylabel="Maks. −κ, v ≥ 2 m/s", xlim=(0, 6), ylim=(0, 0.20))
        articulation.set(xlabel="Czas od początku hamowania [s]", ylabel="Przegub [°]", xlim=(0, 6), ylim=(-26, 26))
        for axis in (track, slips, articulation):
            axis.grid(alpha=0.2)
    fig.suptitle(f"{title}\nTor: ciągnik / naczepa kreską · Poślizg: lewa / prawa kreską")
    fig.savefig(path)
    plt.close(fig)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("out", type=Path, help="directory with raw/przed and raw/po runner exports")
    out = parser.parse_args().out
    before = {(case, load): read_trace(out / "raw/przed", case, load)
              for case in ("dry", "wet") for load in LOADS}
    after = {(case, load): read_trace(out / "raw/po", case, load)
             for case in CASES for load in LOADS}
    for key, rows in before.items():
        if rows != after[key]:
            raise ValueError(f"{key}: uniform control changed after enabling split surfaces")
    results = [{"case": case, "load": load, **measure(rows)} for (case, load), rows in after.items()]
    for load in LOADS:
        left, right = (measure(after[case, load]) for case in ("wet_left", "wet_right"))
        for side, mirror in (("L", "R"), ("R", "L")):
            if not math.isclose(left[f"peak_braking_slip_{side}"], right[f"peak_braking_slip_{mirror}"], abs_tol=0.005):
                raise ValueError(f"{load}: peak braking slip does not mirror ({side}/{mirror})")
            # WORKING_VALUE: activation is discrete. Allow 5% variation in summed wheel samples.
            a, b = left[f"abs_wheel_samples_{side}"], right[f"abs_wheel_samples_{mirror}"]
            if min(a, b) <= 0 or not math.isclose(a, b, rel_tol=0.05):
                raise ValueError(f"{load}: missing or asymmetric ABS activity ({side}/{mirror}: {a}/{b})")
    with (out / "pomiary.csv").open("w", newline="", encoding="utf-8") as file:
        writer = csv.DictWriter(file, results[0].keys())
        writer.writeheader()
        writer.writerows(results)
    plot(before, out / "przed.png", "B-244 · Jednolity asfalt przed zmianą runnera")
    plot(after, out / "po.png", "B-244 · Jednolity i dzielony asfalt po zmianie runnera")


if __name__ == "__main__":
    main()
