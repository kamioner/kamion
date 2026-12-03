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
PLAYER_CASES = {
    "wet_noabs": "Mokry asfalt · ABS wyłączony",
    "wet_abs": "Mokry asfalt · ABS włączony",
    "gravel_lab": "Żwir DrivingLab · ABS włączony",
    "grass_lab": "Zastępnik wyspy (Grass) · ABS włączony",
}
DRIVERS = ("timeline", "pilot")
METRICS = ("brake_start_kmh", "stop_distance_m", "mfdd_ms2", "max_abs_slip")
SAMPLE_INTERVAL_S = 0.01  # Base scenario dt and CombinationLabTests.B079_BrakeComparison.
STOP_SPEED_MS = 0.05


def player_case_id(scenario, driver):
    if scenario.startswith("wet_"):
        return f"{scenario}_{driver}@laden40"
    suffix = "_pilot" if driver == "pilot" else ""
    return f"{scenario}{suffix}@laden40"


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
        if f"{name}_lab" in PLAYER_CASES:
            add(f"{name}_lab_pilot", lab, True, pilot=True)
    return tests


def _read_samples(path, platform):
    rows = []
    try:
        with path.open(newline="", encoding="utf-8-sig") as file:
            reader = csv.DictReader(file, strict=True)
            header = reader.fieldnames
            if not header:
                raise ValueError(f"{path}: missing CSV header")
            if len(set(header)) != len(header):
                raise ValueError(f"{path}: duplicate CSV column")
            cols = ["t", "x", "y", "z", "v_fwd", "brake_in"]
            required = cols if platform is None else [*cols, "platform"]
            missing = [key for key in required if key not in header]
            if missing:
                raise ValueError(f"{path}: missing columns: {', '.join(missing)}")
            slips = [key for key in header if key.endswith("_slip")]
            if not slips:
                raise ValueError(f"{path}: missing wheel slip columns")
            numeric_cols = cols + slips

            for row in reader:
                location = f"{path}:{reader.line_num}"
                if None in row or None in row.values():
                    raise ValueError(f"{location}: expected {len(header)} columns")
                if platform is not None and row["platform"] != platform:
                    raise ValueError(f"{location}: expected runtime platform {platform}, got {row['platform']!r}")
                sample = {}
                for key in numeric_cols:
                    try:
                        value = float(row[key])
                    except ValueError as error:
                        raise ValueError(f"{location}: invalid numeric value in {key}: {row[key]!r}") from error
                    if not math.isfinite(value):
                        raise ValueError(f"{location}: non-finite value in {key}")
                    sample[key] = value
                if rows and not math.isclose(sample["t"] - rows[-1]["t"], SAMPLE_INTERVAL_S, abs_tol=1e-6):
                    raise ValueError(f"{location}: expected a {SAMPLE_INTERVAL_S:g} s step "
                                     f"from t={rows[-1]['t']:g} to t={sample['t']:g}")
                rows.append(sample)
    except (csv.Error, UnicodeError) as error:
        raise ValueError(f"{path}: invalid CSV: {error}") from error
    return rows, slips


def measure(path, platform=None):
    rows, slips = _read_samples(path, platform)
    first_brake = next((i for i, row in enumerate(rows) if row["brake_in"] > 0), None)
    if first_brake is None:
        raise ValueError(f"{path}: no braking command")
    if first_brake == 0:
        raise ValueError(f"{path}: missing sample before braking")
    entry = rows[first_brake - 1]
    speed = abs(entry["v_fwd"])
    if speed < STOP_SPEED_MS:
        raise ValueError(f"{path}: vehicle already stopped before braking")
    stop = next((i for i in range(first_brake, len(rows)) if abs(rows[i]["v_fwd"]) < STOP_SPEED_MS), None)
    if stop is None:
        raise ValueError(f"{path}: no stop sample (|v_fwd| < {STOP_SPEED_MS:g} m/s)")
    brake = rows[first_brake:stop + 1]
    a = next((row for row in brake if abs(row["v_fwd"]) <= 0.8 * speed), None)
    e = next((row for row in brake if abs(row["v_fwd"]) <= 0.1 * speed), None)
    if a is None or e is None:
        raise ValueError(f"{path}: missing MFDD samples at 80% and 10% of entry speed")

    def distance(first, last):
        return math.dist([first[k] for k in "xyz"], [last[k] for k in "xyz"])

    mfdd_distance = distance(a, e)
    if not math.isfinite(mfdd_distance) or mfdd_distance <= 0:
        raise ValueError(f"{path}: invalid MFDD distance between the 80% and 10% samples")

    trace = [
        (row["t"] - entry["t"], abs(row["v_fwd"]) * 3.6, distance(entry, row),
         max(abs(row[k]) for k in slips))
        for row in [entry] + brake
    ]
    mfdd = (a["v_fwd"] ** 2 - e["v_fwd"] ** 2) / (2 * mfdd_distance)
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


def compare_player(runner_raw, player_raw, out):
    comparisons = []
    driver_differences = []
    for scenario, label in PLAYER_CASES.items():
        by_driver = {}
        curves = []
        for driver in DRIVERS:
            name = player_case_id(scenario, driver)
            runner_path = runner_raw / f"{name}.csv"
            player_path = player_raw / f"{scenario}_{driver}@laden40.csv"
            runner_trace, (runner_start, *runner) = measure(runner_path)
            player_trace, (player_start, *player) = measure(player_path, "WindowsPlayer")
            for path, start in ((runner_path, runner_start), (player_path, player_start)):
                if not math.isclose(start, 0.5, abs_tol=1e-6):
                    raise ValueError(f"{path}: expected pre-brake sample at t = 0.50 s, got {start:g} s")
            by_driver[driver] = (runner, player)
            curves.append((driver, runner_trace, player_trace))
            for metric, ref, actual in zip(METRICS, runner, player):
                comparisons.append((scenario, driver, metric, ref, actual, actual - ref))
        timeline, pilot = (by_driver[driver] for driver in DRIVERS)
        for metric, rt, rp, wt, wp in zip(METRICS, timeline[0], pilot[0], timeline[1], pilot[1]):
            driver_differences.append((scenario, metric, rp - rt, wp - wt, (wp - wt) - (rp - rt)))
        for driver, runner_trace, player_trace in curves:
            plot(out / f"win64-{scenario}-{driver}.png", f"{label} · 40 t · {driver}",
                 [("Runner", runner_trace), ("Win64", player_trace)], overlay=True)

    for filename, header, rows in (
        ("win64-vs-runner.csv", ("scenario", "driver", "metric", "runner", "win64", "win64_minus_runner"),
         comparisons),
        ("win64-pilot-vs-timeline.csv", ("scenario", "metric", "runner_delta", "win64_delta", "delta_difference"),
         driver_differences),
    ):
        with (out / filename).open("w", newline="", encoding="utf-8") as file:
            writer = csv.writer(file)
            writer.writerow(header)
            writer.writerows(rows)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("out", type=Path)
    parser.add_argument("--player-csv", type=Path, help="compare Win64 telemetry with existing out/raw")
    args = parser.parse_args()
    out = args.out.resolve()
    scenarios = out / "scenarios"
    raw = out / "raw"
    if args.player_csv:
        compare_player(raw, args.player_csv.resolve(), out)
        return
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
                         *METRICS])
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
    proxy = ("Żwir DrivingLab", "Zastępnik wyspy (Grass)")
    for driver, title in (("timeline", "Kierowca testowy"), ("pilot", "Autopilot")):
        plot(out / f"zwir-{driver}.png", f"{title} · 40 t · ABS włączony · runner",
             [(label, traces[player_case_id(scenario, driver)])
              for label, scenario in zip(proxy, ("gravel_lab", "grass_lab"))],
             x_max, distance_max)


if __name__ == "__main__":
    main()
