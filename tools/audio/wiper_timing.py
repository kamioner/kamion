"""Measure the shipped wiper WAV cues against an offline WiperDrive trace."""

import argparse
import csv
import hashlib
import io
from itertools import zip_longest
from pathlib import Path
from typing import NamedTuple
import wave

import numpy as np
from scipy import ndimage, signal


CLIPS = Path(__file__).resolve().parents[2] / "game/Assets/_Project/Audio/Generated/Clips/sfx"
TRACE_COLUMNS = ("scenario", "event", "t_ms", "phase", "cycle_ms")
SCENARIOS = ("Off", "Intermittent", "Slow", "Fast", "FastToOff")
# WiperDrive.SlowSeconds and FastSeconds (ADR 0355). Switching off keeps
# the duration selected at the start of the active Fast cycle.
EXPECTED_CYCLE_MS = {"Intermittent": 1200, "Slow": 1200, "Fast": 800, "FastToOff": 800}
# wiper-runner/Program.cs samples WiperDrive every 1 ms. The first sample
# at reversal or park can land one step after the nominal event time.
TRACE_STEP_MS = 1
# WiperDrive.IntermittentPause (ADR 0355) in the runner's Intermittent scenario.
INTERMITTENT_PAUSE_MS = 2400
# Half a PCM16 quantization step in normalized amplitude. Ignore residuals
# below the input resolution after filtering and RMS smoothing.
MIN_FRICTION_PEAK = 0.5 / 32768


class Event(NamedTuple):
    kind: str
    ms: float
    phase: float
    cycle_ms: float


def load_pcm(path):
    data = path.read_bytes()
    with wave.open(io.BytesIO(data), "rb") as wav:
        channels = wav.getnchannels()
        sample_width = wav.getsampwidth()
        if (channels, sample_width) != (1, 2):
            raise ValueError(f"{path}: expected mono PCM16")
        frames = wav.getnframes()
        expected = frames * channels * sample_width
        pcm = wav.readframes(frames)
        if len(pcm) != expected:
            raise ValueError(f"{path}: expected {expected} PCM bytes, read {len(pcm)}")
        samples = np.frombuffer(pcm, dtype="<i2") / 32768
        return wav.getframerate(), samples, hashlib.sha256(data).hexdigest()


def event_times(events, cycle_ms):
    """Convert the carry-over WiperDrive runner's step indices to elapsed ms."""
    if not events:
        return events
    first = events[0]
    # Legacy traces start at phase zero. The current runner calls Step before
    # sampling, except for switch_off, which it records before Step.
    if not (first.kind == "start" and first.ms == 0 and
            np.isclose(first.phase * cycle_ms, TRACE_STEP_MS, rtol=1e-6)):
        return events
    result = [first._replace(phase=0)]
    for event in events[1:]:
        if event.kind != "switch_off":
            event = event._replace(ms=event.ms + TRACE_STEP_MS)
        # Float step residual at coincident boundaries, bounded by
        # WiperDrive.BoundaryToleranceSeconds (1 microsecond).
        if event.kind in ("start", "park") and 0 <= event.phase * cycle_ms <= 0.001:
            event = event._replace(phase=0)
        result.append(event)
    return result


def load_cycles(path):
    events = {scenario: [] for scenario in SCENARIOS}
    with path.open(newline="", encoding="utf-8") as trace:
        reader = csv.DictReader(trace)
        columns = reader.fieldnames or []
        for column in TRACE_COLUMNS:
            count = columns.count(column)
            if count != 1:
                raise ValueError(f"expected exactly one trace column {column!r}, found {count}")
        for row in reader:
            events[row["scenario"]].append(Event(row["event"], float(row["t_ms"]),
                                                float(row["phase"]), float(row["cycle_ms"])))
    if events["Off"]:
        raise ValueError("Off emitted events")
    cycles = {}
    for scenario in SCENARIOS[1:]:
        timeline = event_times(events[scenario], EXPECTED_CYCLE_MS[scenario])
        switches = [event for event in timeline if event.kind == "switch_off"]
        phases = [event for event in timeline if event.kind != "switch_off"]
        complete = []
        for start, reverse, park in zip(phases[::3], phases[1::3], phases[2::3]):
            if ((start.kind, reverse.kind, park.kind) != ("start", "reverse", "park")
                    or park.phase != 0
                    or not start.ms < reverse.ms < park.ms
                    or not start.cycle_ms == reverse.cycle_ms == park.cycle_ms):
                raise ValueError(f"{scenario}: invalid cycle {start, reverse, park}")
            declared_ms = start.cycle_ms
            observed_ms = park.ms - start.ms
            if not (declared_ms > 0 and abs(declared_ms - observed_ms) <= TRACE_STEP_MS):
                raise ValueError(
                    f"{scenario} at {start.ms:g} ms: declared cycle {declared_ms:g} ms, "
                    f"observed start-to-park {observed_ms:g} ms "
                    f"(trace tolerance {TRACE_STEP_MS:g} ms)"
                )
            complete.append((start, reverse, park))
        if len(complete) < (1 if scenario == "FastToOff" else 2):
            raise ValueError(f"{scenario}: missing complete cycles")
        tail = [event.kind for event in phases[3 * len(complete):]]
        if tail not in ([], ["start"], ["start", "reverse"]):
            raise ValueError(f"{scenario}: unexpected final events {tail}")
        expected_cycle_ms = EXPECTED_CYCLE_MS[scenario]
        for offset, event in enumerate(phases):
            if event.cycle_ms != expected_cycle_ms:
                raise ValueError(
                    f"{scenario} cycle {offset // 3 + 1}: declared cycle {event.cycle_ms:g} ms, "
                    f"expected {expected_cycle_ms:g} ms"
                )
        # Check the events present even if the runner stopped before park.
        for index, (start, reverse) in enumerate(zip_longest(phases[::3], phases[1::3]), start=1):
            if start.phase != 0:
                raise ValueError(
                    f"{scenario} cycle {index}: start at {start.ms:g} ms "
                    f"(phase {start.phase:g}), expected phase 0"
                )
            if reverse is None:
                continue
            # The runner records the first sample at or above phase 0.5.
            midpoint_ms = start.ms + expected_cycle_ms / 2
            latest_reverse_ms = midpoint_ms + TRACE_STEP_MS
            latest_reverse_phase = 0.5 + TRACE_STEP_MS / expected_cycle_ms
            if not (midpoint_ms <= reverse.ms <= latest_reverse_ms
                    and 0.5 <= reverse.phase <= latest_reverse_phase and reverse.phase < 1):
                raise ValueError(
                    f"{scenario} cycle {index}: reverse at {reverse.ms:g} ms "
                    f"(phase {reverse.phase:g}), expected [{midpoint_ms:g}, "
                    f"{latest_reverse_ms:g}] ms at the half-cycle crossing "
                    f"(phase 0.5 to {latest_reverse_phase:g}, below 1) "
                    f"(trace step {TRACE_STEP_MS:g} ms)"
                )
        if scenario == "FastToOff":
            if len(switches) != 1 or len(phases) != 3:
                raise ValueError(f"{scenario} switch_off: expected one marker and one completed cycle")
            switch, = switches
            start, reverse, _ = complete[0]
            if not start.ms < switch.ms < reverse.ms:
                raise ValueError(
                    f"{scenario} switch_off: at {switch.ms:g} ms, expected a time strictly "
                    f"between start ({start.ms:g} ms) and reverse ({reverse.ms:g} ms)"
                )
            if not 0 < switch.phase < 0.5:
                raise ValueError(
                    f"{scenario} switch_off: phase {switch.phase:g}, expected 0 < phase < 0.5 "
                    "on the outbound stroke"
                )
            if switch.cycle_ms != start.cycle_ms:
                raise ValueError(
                    f"{scenario} switch_off: declared cycle {switch.cycle_ms:g} ms, "
                    f"expected {start.cycle_ms:g} ms from the active cycle"
                )
        elif switches:
            raise ValueError(f"{scenario}: unexpected mode change")
        expected_dwell_ms, tolerance_ms = (
            (INTERMITTENT_PAUSE_MS, TRACE_STEP_MS) if scenario == "Intermittent" else (0, 0)
        )
        # Both endpoints are available even if the following cycle has not parked.
        for index, (park, start) in enumerate(zip(phases[2::3], phases[3::3]), start=1):
            dwell_ms = start.ms - park.ms
            if not abs(dwell_ms - expected_dwell_ms) <= tolerance_ms:
                raise ValueError(
                    f"{scenario} cycles {index}->{index + 1}: observed dwell {dwell_ms:.12g} ms, "
                    f"expected {expected_dwell_ms} ms (tolerance {tolerance_ms} ms)"
                )
        cycles[scenario] = complete
    return cycles


def friction(samples, rate):
    highpass = signal.butter(4, 700, "highpass", fs=rate, output="sos")
    band = signal.sosfiltfilt(highpass, samples)
    window = 2 * round(rate * 0.010) + 1
    return np.sqrt(np.maximum(0, ndimage.uniform_filter1d(band ** 2, window, mode="constant")))


def sweep_envelope(samples, rate):
    middle = len(samples) // 2
    strokes = (("outbound", slice(None, middle)), ("return", slice(middle, None)))
    for name, stroke in strokes:
        # Filtering and RMS smoothing can bleed across the reversal.
        if not np.any(samples[stroke]):
            raise ValueError(f"{name} stroke has no measurable friction peak (no non-zero PCM samples)")
    envelope = friction(samples, rate)
    for name, stroke in strokes:
        peak = np.max(envelope[stroke])
        if not (np.isfinite(peak) and peak >= MIN_FRICTION_PEAK):
            raise ValueError(f"{name} stroke has no measurable friction peak (below PCM16 resolution or non-finite)")
    return envelope


def friction_marks(envelope):
    middle = len(envelope) // 2
    neighborhood = len(envelope) // 20
    outbound = int(np.argmax(envelope[:middle]))
    returning = middle + int(np.argmax(envelope[middle:]))
    low = middle - neighborhood
    trough = low + int(np.argmin(envelope[low:middle + neighborhood + 1]))
    return outbound, trough, returning


def measure(cycle, sweep, park_clip):
    start, reverse, park = cycle
    rate, envelope = sweep
    click_rate, click = park_clip
    outbound, trough, returning = friction_marks(envelope)
    click_peak = int(np.argmax(np.abs(click)))
    source_ms = 1000 * len(envelope) / rate
    pitch = source_ms / start.cycle_ms
    outbound_ms, trough_ms, returning_ms = (
        start.ms + 1000 * index / (rate * pitch) for index in (outbound, trough, returning)
    )
    trough_level = envelope[trough]
    quieter_peak = min(envelope[outbound], envelope[returning])
    return {
        "pitch": pitch,
        "start_ms": start.ms,
        "reverse_ms": reverse.ms,
        "park_ms": park.ms,
        "out_after_start_ms": outbound_ms - start.ms,
        "out_from_reverse_ms": outbound_ms - reverse.ms,
        "trough_from_reverse_ms": trough_ms - reverse.ms,
        "return_from_reverse_ms": returning_ms - reverse.ms,
        "return_from_park_ms": returning_ms - park.ms,
        "click_after_park_ms": 1000 * click_peak / click_rate,
        # CSV leaves this field empty when the minimum is exactly zero.
        "trough_vs_quieter_peak_db": (
            20 * np.log10(trough_level / quieter_peak) if trough_level > 0 else None
        ),
    }


def plot_fast(path, cycle, sweeps, clicks, apply_pitch):
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt

    start, reverse, park = cycle
    fig, axes = plt.subplots(5, 1, sharex=True, figsize=(9.6, 6), dpi=100, layout="constrained")
    title = "Po: czasy klipów po przeliczeniu pitch (tryb 2)" if apply_pitch else (
        "Przed przeliczeniem pitch: czasy źródłowych WAV na osi trybu 2")
    fig.suptitle(title, fontweight="bold")
    for ax, (key, (rate, envelope)) in zip(axes, sweeps.items()):
        scale = start.cycle_ms / len(envelope) if apply_pitch else 1000 / rate
        time = np.arange(len(envelope)) * scale
        ax.plot(time, envelope, color="#164d72", linewidth=1)
        marks = list(friction_marks(envelope))
        ax.scatter(time[marks], envelope[marks], color="#164d72", s=18, zorder=4)
        weather, perspective = key
        ax.set_ylabel(f"{'Suchy' if weather == 'dry' else 'Mokry'}\n"
                      f"{'kabina' if perspective else 'zewn.'}")
    for suffix, (rate, click) in clicks.items():
        time = park.ms + np.arange(len(click)) * 1000 / rate
        peak = int(np.argmax(np.abs(click)))
        line, = axes[-1].plot(time, click, label="kabina" if suffix else "zewn.", linewidth=1)
        axes[-1].scatter(time[peak], click[peak], color=line.get_color(), s=18, zorder=4)
    axes[-1].legend(loc="upper right")
    axes[-1].set_ylabel("Stuk")
    axes[-1].set_xlabel("Czas od startu [ms]")
    axes[-1].set_xlim(-30, 1230)
    for ax in axes:
        for event, color in zip(cycle, ("#555555", "#a24a00", "#34704c")):
            ax.axvline(event.ms, color=color, linestyle="--", linewidth=1)
        ax.spines[["top", "right"]].set_visible(False)
    for event, label in zip(cycle, ("start", "nawrót", "park")):
        axes[0].text(event.ms + 8, 1.03, f"{label} {event.ms:g} ms",
                     transform=axes[0].get_xaxis_transform(), va="bottom", fontsize=9)
    fig.savefig(path)
    plt.close(fig)


def write_rows(path, rows):
    with path.open("w", newline="", encoding="utf-8") as output:
        writer = csv.DictWriter(output, fieldnames=rows[0].keys())
        writer.writeheader()
        writer.writerows(rows)


def main():
    parser = argparse.ArgumentParser(
        description=__doc__,
        epilog="In wav-timing.csv, an empty trough_vs_quieter_peak_db means an exactly zero envelope minimum.",
    )
    parser.add_argument("trace", type=Path)
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    try:
        cycles = load_cycles(args.trace)
    except ValueError as exc:
        parser.exit(1, f"{args.trace}: {exc}\n")
    inputs = []

    def read(name):
        try:
            rate, samples, sha256 = load_pcm(CLIPS / (name + ".wav"))
        except ValueError as exc:
            parser.exit(1, f"{exc}\n")
        inputs.append({"wav": name + ".wav", "rate_hz": rate, "samples": len(samples),
                       "sha256": sha256})
        return rate, samples

    sweeps = {}
    clicks = {}
    for suffix in ("", "_cab"):
        name = "wiper_park" + suffix
        rate, samples = read(name)
        if not np.any(samples):
            parser.exit(1, f"{CLIPS / (name + '.wav')}: silent park clip (no non-zero PCM samples)\n")
        clicks[suffix] = rate, samples
        for weather in ("dry", "wet"):
            name = f"wiper_{weather}{suffix}"
            rate, samples = read(name)
            try:
                sweeps[weather, suffix] = rate, sweep_envelope(samples, rate)
            except ValueError as exc:
                parser.exit(1, f"{CLIPS / (name + '.wav')}: {exc}\n")

    rows = []
    for scenario, complete in cycles.items():
        for index, cycle in enumerate(complete, start=1):
            for (weather, suffix), sweep in sweeps.items():
                row = measure(cycle, sweep, clicks[suffix])
                rows.append(dict(scenario=scenario, cycle=index, weather=weather,
                                 perspective="cab" if suffix else "ext",
                                 **{key: round(value, 6) if value is not None else None
                                    for key, value in row.items()}))
    args.output.mkdir(parents=True, exist_ok=True)
    write_rows(args.output / "wav-inputs.csv", inputs)
    write_rows(args.output / "wav-timing.csv", rows)
    plot_fast(args.output / "01-przed-pitch.png", cycles["Fast"][0], sweeps, clicks, False)
    plot_fast(args.output / "02-po-pitch.png", cycles["Fast"][0], sweeps, clicks, True)


if __name__ == "__main__":
    main()
