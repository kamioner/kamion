"""B-078: compare runner CSVs under before/ and after/ (launch-gear caps 4 and 2)."""

import argparse
import csv
from pathlib import Path

import matplotlib
import numpy as np

matplotlib.use("Agg")
import matplotlib.pyplot as plt


CASES = {
    "launch_flat_comb": "Płasko, 100% pedału",
    "launch_flat_comb_part60": "Płasko, 60% pedału",
    "launch_6pct_uphill_comb": "Podjazd 6%, 100% pedału",
}
COLORS = {4: "#235985", 2: "#af4727"}
SHIFT_RAMP, SHIFT_NEUTRAL, SHIFT_SYNC, SHIFT_ENGAGE = 3, 4, 5, 6


def load(path):
    columns = (
        "t", "throttle_in", "gear", "amt_state", "pitch_deg", "cab_pitch_deg",
        "rear_L_drive_t", "rear_R_drive_t", "front_L_comp", "front_R_comp",
        "rear_L_comp", "rear_R_comp", "speed_kmh", "a_long",
    )
    with path.open(newline="") as stream:
        rows = np.array([[float(row[k]) for k in columns] for row in csv.DictReader(stream)])
    data = dict(zip(columns, rows.T))
    pedal = np.flatnonzero(data["throttle_in"] > 0.01)[0]
    data["t"] = np.round(data["t"] - data["t"][pedal], 6)
    data["axle_torque_nm"] = data["rear_L_drive_t"] + data["rear_R_drive_t"]
    for axle in ("front", "rear"):
        comp = (data[f"{axle}_L_comp"] + data[f"{axle}_R_comp"]) * 0.5
        data[f"{axle}_mm"] = (comp - comp[pedal - 1]) * 1000
    data["frame_deg"] = data["pitch_deg"] - data["pitch_deg"][pedal - 1]
    data["cab_deg"] = data["cab_pitch_deg"][pedal - 1] - data["cab_pitch_deg"]
    data["eye_deg"] = data["frame_deg"] + data["cab_deg"]
    return data


def crossings(time, torque):
    """First 10% and 90% crossings relative to the positive peak in this phase."""
    peak = float(np.max(torque))
    if peak <= 0:
        return peak, None, None
    low, high = (time[np.flatnonzero(torque >= peak * fraction)[0]] for fraction in (0.1, 0.9))
    return peak, float(high - low), float(high)


def measure(data):
    time, state, gear, torque = (data[k] for k in ("t", "amt_state", "gear", "axle_torque_nm"))
    starts = np.flatnonzero((state[1:] == SHIFT_RAMP) & (state[:-1] != SHIFT_RAMP)) + 1
    starts = starts[time[starts] >= 0]
    pedal = np.flatnonzero(time >= 0)[0]
    launch = slice(pedal, starts[0])
    peak, rise, t90 = crossings(time[launch], torque[launch])
    accel = data["a_long"][launch]
    launch_time = time[launch]
    # 100 ms finite difference, excluding the release of the brake before pedal-on.
    earlier = np.interp(launch_time - 0.1, launch_time, accel)
    jerk = ((accel - earlier) / 0.1)[launch_time >= 0.1]
    launch_stats = {
        "gear_start": int(gear[pedal]),
        "peak_torque_nm": peak,
        "rise_10_90_s": rise,
        "pedal_to_90_s": t90,
        "max_abs_jerk_100ms_ms3": np.max(np.abs(jerk)),
        "frame_peak_deg": np.max(data["frame_deg"][launch]),
        "cab_abs_peak_deg": np.max(np.abs(data["cab_deg"][launch])),
        "eye_abs_peak_deg": np.max(np.abs(data["eye_deg"][launch])),
        "front_min_mm": np.min(data["front_mm"][launch]),
        "rear_max_mm": np.max(data["rear_mm"][launch]),
    }

    events = []
    for start, next_start in zip(starts, (*starts[1:], len(time))):
        if time[start] > 30:
            break
        window_end = np.searchsorted(time, time[start] + 1.5 + 1e-8, side="right")
        window = slice(start, window_end)
        states = state[start:next_start]
        gap = start + np.flatnonzero(np.isin(states, (SHIFT_NEUTRAL, SHIFT_SYNC)))
        engage = start + np.flatnonzero(states == SHIFT_ENGAGE)
        # A trace cut during a shift cannot provide a full interruption and recovery.
        if not len(gap) or not len(engage):
            continue
        end = gap[-1] + 1
        zero_drive = (data["rear_L_drive_t"][gap] == 0) & (data["rear_R_drive_t"][gap] == 0)
        zero_seconds = np.sum((time[gap] - time[gap - 1])[zero_drive])
        recovery = slice(engage[0], min(window_end, next_start))
        recovered, recovery_rise, _ = crossings(time[recovery], torque[recovery])
        events.append({
            "start_s": time[start],
            "from_gear": int(gear[start - 1]),
            "to_gear": int(gear[engage[0]]),
            "gap_start_s": time[gap[0]],
            "gap_end_s": time[end],
            "gap_s": time[end] - time[gap[0]],
            "zero_drive_s": zero_seconds,
            "gap_abs_peak_torque_nm": np.max(np.abs(torque[gap])),
            "gap_mean_accel_ms2": (data["speed_kmh"][end - 1] - data["speed_kmh"][gap[0] - 1])
            / (3.6 * (time[end] - time[gap[0]])),
            "recovered_peak_torque_nm": recovered,
            "recovery_10_90_s": recovery_rise,
            "frame_p2p_deg": np.ptp(data["frame_deg"][window]),
            "cab_p2p_deg": np.ptp(data["cab_deg"][window]),
            "eye_p2p_deg": np.ptp(data["eye_deg"][window]),
            "front_p2p_mm": np.ptp(data["front_mm"][window]),
            "rear_p2p_mm": np.ptp(data["rear_mm"][window]),
        })
    return launch_stats, events


def plot(views, title, output):
    fig, axes = plt.subplots(5, 1, figsize=(9.6, 8.6), sharex=True, layout="constrained")
    right = max(events[min(1, len(events) - 1)]["start_s"] for _, _, events in views) + 1.5
    max_gear = 0
    for cap, data, events in views:
        visible = (data["t"] >= -0.3) & (data["t"] <= right)
        data = {k: values[visible] for k, values in data.items()}
        color = COLORS[cap]
        t = data["t"]
        max_gear = max(max_gear, int(np.max(data["gear"])))
        axes[0].plot(t, data["axle_torque_nm"] / 1000, color=color, label=f"Limit {cap}")
        axes[1].step(t, data["gear"], where="post", color=color)
        axes[2].plot(t, data["eye_deg"], color=color)
        axes[3].plot(t, data["frame_deg"], color=color)
        axes[3].plot(t, data["cab_deg"], color=color, linestyle="--")
        axes[4].plot(t, data["rear_mm"], color=color)
        axes[4].plot(t, data["front_mm"], color=color, linestyle="--")
        for event in events:
            if event["gap_start_s"] < right:
                axes[0].axvspan(event["gap_start_s"], event["gap_end_s"], color=color, alpha=0.15)
    labels = (
        "Moment napędowy [kNm]", "Bieg", "Pochylenie oka [°]",
        "Rama / kabina [°]", "Ugięcie osi [mm]",
    )
    for axis, label in zip(axes, labels):
        axis.set_ylabel(label)
        axis.axhline(0, color="0.6", linewidth=0.5)
        axis.grid(alpha=0.25)
    axes[0].legend(loc="upper right")
    axes[1].set_yticks(range(max_gear + 1))
    axes[3].set_title("Rama linią ciągłą, kabina względem ramy linią przerywaną", fontsize=9)
    axes[4].set_title("Tył linią ciągłą, przód linią przerywaną", fontsize=9)
    axes[4].set_xlabel("Czas od wciśnięcia pedału [s]")
    axes[4].set_xlim(-0.3, right)
    fig.suptitle(title + " | kolorowe pasma: fazy Neutral + Sync")
    fig.savefig(output, dpi=100)
    plt.close(fig)


def write_rows(path, rows):
    with path.open("w", newline="", encoding="utf-8") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0]))
        writer.writeheader()
        for row in rows:
            writer.writerow({k: f"{v:.6g}" if isinstance(v, (float, np.floating)) else v for k, v in row.items()})


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("evidence", type=Path)
    root = parser.parse_args().evidence
    launches, shifts = [], []
    for case, description in CASES.items():
        for load_id, mass in (("empty", "pusty"), ("laden40", "40 t")):
            views = []
            scenario = f"{case}@{load_id}"
            for cap, folder in ((4, "before"), (2, "after")):
                data = load(root / folder / case / f"{scenario}.csv")
                launch, events = measure(data)
                config = {"scenario": scenario, "max_launch_gear": cap}
                launches.append({**config, **launch})
                shifts.extend({**config, **event} for event in events)
                views.append((cap, data, events))
            plot(views, f"{description}, {mass}", root / f"{scenario}.png")
    write_rows(root / "launch.csv", launches)
    write_rows(root / "shifts.csv", shifts)


if __name__ == "__main__":
    main()
