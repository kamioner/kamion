"""Reproduce B-079 with the physics runner and render the measured traces offline."""

import argparse
import csv
import json
import math
import subprocess
from copy import deepcopy
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
from matplotlib import pyplot as plt


ROOT = Path(__file__).resolve().parents[2]
BASE = ROOT / "tests/physics/scenarios/brake_80_0_wet_noabs_comb.json"
SURFACES = {
    "cobbles": ("cobblestone", "lab_cobbles", "Kostka"),
    "gravel": ("gravel", "lab_gravel", "Żwir"),
    "grass": ("grass", "lab_grass", "Trawa"),
}
COLORS = ("#0072b2", "#d55e00", "#009e73")


def build_scenarios(directory):
    baseline = json.loads(BASE.read_text(encoding="utf-8"))
    brake_key = baseline["driver"]["keys"][1]
    tests = []

    def add(name, surface, abs_on, pilot=False, check_baseline=False):
        test = deepcopy(baseline)
        test["id"] = name
        test["description"] = f"B-079: {surface}, ABS {abs_on}, autopilot {pilot}"
        test["ground"]["surface"] = surface
        test["overrides"]["absEnabled"] = abs_on
        if pilot:
            test["driver"] = {
                "type": "straightrun", "brakeAt": brake_key["t"], "brakeLevel": brake_key["brake"]
            }
        if not check_baseline:
            test["checks"] = test["checks"][:1]
        for metric in ("brake_start_speed_kmh", "stop_distance_m", "mfdd_ms2"):
            test["checks"].append({
                "metric": metric, "status": "WORKING_VALUE",
                "source": "B-079: diagnostic measurement, no calibration band",
            })
        (directory / f"{name}.json").write_text(json.dumps(test, indent=2) + "\n", encoding="utf-8")
        for variant in test["variants"]:
            tests.append((f"{name}@{variant}", variant, surface, abs_on, pilot))

    for mode in ("noabs", "abs"):
        abs_on = mode == "abs"
        add(f"wet_{mode}_timeline", "wet_asphalt", abs_on, check_baseline=not abs_on)
        add(f"wet_{mode}_pilot", "wet_asphalt", abs_on, pilot=True, check_baseline=not abs_on)
    add("dry_ref", "dry_asphalt", True)
    for name, (runner, lab, _) in SURFACES.items():
        add(f"{name}_runner", runner, True)
        add(f"{name}_lab", lab, True)
    return tests


def measure(path):
    with path.open(newline="", encoding="utf-8") as file:
        reader = csv.DictReader(file)
        cols = ["t", "x", "y", "z", "v_fwd", "brake_in"]
        slips = [key for key in reader.fieldnames if key.endswith("_slip")]
        rows = [{key: float(row[key]) for key in cols + slips} for row in reader]
    start = next(i for i, row in enumerate(rows) if row["brake_in"] > 0) - 1
    entry = rows[start]
    speed = abs(entry["v_fwd"])
    brake = rows[start + 1:]
    stop = next(i for i, row in enumerate(brake) if abs(row["v_fwd"]) < 0.05)
    a = next(row for row in brake[:stop + 1] if abs(row["v_fwd"]) <= 0.8 * speed)
    e = next(row for row in brake[:stop + 1] if abs(row["v_fwd"]) <= 0.1 * speed)

    def distance(first, last):
        return math.dist([first[k] for k in "xyz"], [last[k] for k in "xyz"])

    trace = [
        (row["t"] - entry["t"], abs(row["v_fwd"]) * 3.6, distance(entry, row),
         max(abs(row[k]) for k in slips))
        for row in [entry] + brake[:stop + 1]
    ]
    mfdd = (a["v_fwd"] ** 2 - e["v_fwd"] ** 2) / (2 * distance(a, e))
    return trace, (entry["t"], speed * 3.6, trace[-1][2], mfdd, max(row[3] for row in trace[1:]))


def plot(out, title, labels_and_traces, x_max=None, distance_max=None, overlay=False):
    fig, axes = plt.subplots(3, 1, figsize=(9.6, 6), dpi=100, sharex=True, layout="constrained")
    for i, (color, (label, trace)) in enumerate(zip(COLORS, labels_and_traces)):
        t, *data = zip(*trace)
        for ax, series in zip(axes, data):
            ax.plot(t, series, label=label, color=color, alpha=0.85,
                    linestyle="--" if overlay and i else "-")
    for ax, label in zip(axes, ("Prędkość [km/h]", "Droga [m]", "Maks. |κ| koła")):
        ax.set_ylabel(label)
        ax.grid(alpha=0.25)
    axes[0].legend(loc="upper right")
    axes[-1].set_xlabel("Czas od polecenia hamowania [s]")
    if x_max is not None:
        axes[-1].set_xlim(0, x_max)
        axes[1].set_ylim(0, distance_max)
        axes[2].set_ylim(0, 1.05)
    fig.suptitle(title)
    fig.savefig(out)
    plt.close(fig)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("out", type=Path)
    out = parser.parse_args().out.resolve()
    scenarios = out / "scenarios"
    raw = out / "raw"
    scenarios.mkdir(parents=True, exist_ok=True)
    tests = build_scenarios(scenarios)
    with (out / "runner.log").open("w", encoding="utf-8") as log:
        subprocess.run(
            ["dotnet", "run", "-c", "Release", "--project", "tools/physics-runner/Runner",
             "--", "--no-multi", "--scenarios", str(scenarios), "--out", str(raw)],
            cwd=ROOT, stdout=log, stderr=subprocess.STDOUT, check=True,
        )
    traces = {}
    with (out / "pomiary.csv").open("w", newline="", encoding="utf-8") as file:
        writer = csv.writer(file)
        writer.writerow(["scenario", "variant", "surface", "abs", "pilot", "brake_at_s",
                         "brake_start_kmh", "stop_distance_m", "mfdd_ms2", "max_abs_slip"])
        for test in tests:
            name, *_ = test
            trace, metrics = measure(raw / f"{name}.csv")
            traces[name] = trace
            writer.writerow([*test, *(f"{value:.6f}" for value in metrics)])
    final_points = [trace[-1] for name, trace in traces.items()
                    if name.endswith("@laden40") and ("_runner@" in name or "_lab@" in name)]
    x_max = math.ceil(max(point[0] for point in final_points))
    distance_max = 10 * math.ceil(max(point[2] for point in final_points) / 10)
    for profile, suffix, title in (
        ("runner", "przed", "Nastawy dotychczasowych prób runnera"),
        ("lab", "po", "Nastawy DrivingLab odtworzone w runnerze"),
    ):
        plot(out / f"{suffix}.png", f"{title} · 40 t · ABS włączony",
             [(label, traces[f"{name}_{profile}@laden40"]) for name, (_, _, label) in SURFACES.items()],
             x_max, distance_max)
    for mode, label in (("noabs", "wyłączony"), ("abs", "włączony")):
        plot(out / f"mokry-{mode}.png", f"Mokry asfalt · 40 t · ABS {label}",
             [(driver, traces[f"wet_{mode}_{name}@laden40"]) for driver, name in
              (("Kierowca testowy", "timeline"), ("Autopilot", "pilot"))], overlay=True)


if __name__ == "__main__":
    main()
