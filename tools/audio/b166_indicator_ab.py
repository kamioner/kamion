"""Render gain-only A/B relay previews. Each WAV must fit one flasher half-cycle."""
from __future__ import annotations

import argparse
import csv
import hashlib
import math
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy.io import wavfile

from pc_capture import k_weight, plt, true_peak


ROOT = Path(__file__).resolve().parents[2]
AUDIO = ROOT / "game/Assets/_Project/Audio"
PAIRS = {
    "synteza-kabina": ("Generated", "indicator_tick_cab", "indicator_tock_cab"),
    "synteza-zewnatrz": ("Generated", "indicator_tick", "indicator_tock"),
    "elevenlabs": ("ElevenLabs", "el_indicator_tick", "el_indicator_tock"),
}
IMPULSE_S = 0.010  # WORKING_VALUE: peak sliding RMS window for transients.
FLASH_HZ = 1.5  # TurnSignal.NominalHz, 50% duty cycle.
PEAK_LIMIT_DBTP = -1.10  # WORKING_VALUE for preview B, as in limit_clip_peaks.py.


def measure(samples: np.ndarray, rate: int) -> dict:
    weighted = k_weight(samples[:, None], rate)[:, 0]
    integral = np.concatenate(([0.0], np.cumsum(weighted ** 2)))
    window = round(IMPULSE_S * rate)
    if window < 1 or len(samples) < window or integral[-1] <= 0:
        raise ValueError("Expected a non-silent clip spanning at least one impulse window")
    impulse = np.max(integral[window:] - integral[:-window]) / window
    peak = max(np.max(np.abs(samples)), true_peak(samples))
    return {
        "impulse_dbfs_k": 10 * math.log10(impulse),
        "energy_dbfs2_s_k": 10 * math.log10(integral[-1] / rate),
        "true_peak_dbtp": 20 * math.log10(peak),
    }


def balance_gains(metrics: list[dict]) -> np.ndarray:
    levels = np.array([clip["energy_dbfs2_s_k"] for clip in metrics])
    target = 10 * np.log10(np.mean(10 ** (levels / 10)))
    gains = target - levels
    peaks = np.array([clip["true_peak_dbtp"] for clip in metrics])
    predicted_peak = np.max(peaks + gains)
    return gains - max(0.0, predicted_peak - PEAK_LIMIT_DBTP)


def half_cycle_samples(rate: int) -> int:
    return round(rate / (2 * FLASH_HZ))


def sequence(pair: list[np.ndarray], rate: int) -> np.ndarray:
    edge = half_cycle_samples(rate)
    return np.tile(np.concatenate([np.pad(clip, (0, edge - len(clip))) for clip in pair]), 4)


def plot(output: Path, pairs: dict, stage: int) -> None:
    fig, axes = plt.subplots(len(pairs), 2, figsize=(9.6, 5), dpi=100, sharex=True, sharey=True)
    fig.suptitle(("A · źródłowe WAV", "B · wyrównana energia K")[stage])
    for (name, (rate, versions)), row in zip(pairs.items(), axes):
        for label, clip, ax in zip(("tick", "tock"), versions[stage], row):
            ax.plot(np.arange(len(clip)) * 1000 / rate, clip, linewidth=0.7)
            ax.set_title(f"{name} · {label}", fontsize=9)
            ax.set_ylim(-1, 1)
            ax.grid(alpha=0.25)
        row[0].set_ylabel("Amplituda [FS]")
    for ax in axes[-1]:
        ax.set_xlabel("Czas od początku klipu [ms]")
    fig.tight_layout()
    fig.savefig(output)
    plt.close(fig)


def run(output: Path) -> None:
    output = output.resolve()
    if not output.is_relative_to(ROOT / "artifacts"):
        raise ValueError("Expected an output directory under worktree artifacts/")
    rows = []
    plots = {}
    for name, (bank, *stems) in PAIRS.items():
        paths = [AUDIO / bank / "Clips/sfx" / f"{stem}.wav" for stem in stems]
        inputs = [sf.read(path, dtype="float64") for path in paths]
        rates = {rate for _, rate in inputs}
        if len(rates) != 1 or any(clip.ndim != 1 or not np.isfinite(clip).all() for clip, _ in inputs):
            raise ValueError(f"{name}: expected mono finite samples at a common rate")
        rate = rates.pop()
        original = [clip for clip, _ in inputs]
        limit = half_cycle_samples(rate)
        for path, clip in zip(paths, original):
            if len(clip) > limit:
                raise ValueError(
                    f"{name}: {path.name} has {len(clip)} samples; maximum is {limit} "
                    f"for one flasher half-cycle at {rate} Hz"
                )
        before = [measure(clip, rate) for clip in original]
        gains = balance_gains(before)
        # Float WAV keeps the preview gain without an additional PCM16 quantization.
        balanced = [(clip * 10 ** (gain / 20)).astype(np.float32) for clip, gain in zip(original, gains)]
        after = [measure(clip.astype(np.float64), rate) for clip in balanced]
        if (abs(after[0]["energy_dbfs2_s_k"] - after[1]["energy_dbfs2_s_k"]) > 0.001
                or max(row["true_peak_dbtp"] for row in after) > PEAK_LIMIT_DBTP + 0.001):
            raise ValueError(f"{name}: preview B failed energy or true-peak check")
        plots[name] = (rate, (original, balanced))
        for index, (edge, path) in enumerate(zip(("tick", "tock"), paths)):
            for variant, metrics, gain in (("A", before[index], 0.0), ("B", after[index], gains[index])):
                rows.append({
                    "pair": name,
                    "edge": edge,
                    "variant": variant,
                    "source": path.relative_to(ROOT).as_posix(),
                    "source_sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
                    "rate_hz": rate,
                    "frames": len(original[index]),
                    "gain_db": gain,
                    **metrics,
                })
    output.mkdir(parents=True, exist_ok=True)
    for name, (rate, (original, balanced)) in plots.items():
        ab = np.concatenate([sequence(original, rate), np.zeros(rate), sequence(balanced, rate)])
        wavfile.write(output / f"{name}-AB.wav", rate, ab.astype(np.float32))
    with (output / "pomiary.csv").open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)
    plot(output / "przed.png", plots, 0)
    plot(output / "po.png", plots, 1)


def cabin_preview(output: Path) -> None:
    """Offline proxy only. Replay identical background samples before and after."""
    rate = 48000
    edge = half_cycle_samples(rate)
    frames = 8 * edge

    def layer(path: Path) -> np.ndarray:
        samples, fs = sf.read(path.with_suffix(".wav"))
        if fs != rate or samples.ndim != 1 or len(samples) < frames:
            raise ValueError(f"Expected mono 48 kHz layer spanning four cycles: {path}")
        return samples[:frames]

    sfx = AUDIO / "Generated/Clips/sfx"
    # WORKING_VALUE: simplified 80 km/h cruise using cab_mix.py layer gains.
    speed = 80 / 3.6 / 25
    rows = []
    for name in ("synteza-kabina", "elevenlabs"):
        bank, tick, tock = PAIRS[name]
        clips = AUDIO / bank / "Clips"
        recorded = name == "elevenlabs"
        prefix = "el_" if recorded else ""
        ce, cr, cw, cb = (0.7, 1.35, 1.45, 0.35) if recorded else (1, .55, .35, .50)
        bed = layer(sfx / "ambient_bed_cab_loop") * .30 * cb
        drive = (bed * .45 + layer(sfx / "road_roll_cab_loop") * .45 * cr * speed**1.6
                 + layer(sfx / "wind_cab_loop") * .30 * cw * speed**2.2
                 + layer(clips / "engine/cab" / f"{prefix}engine_cab_on_1200") * ce)
        pair = [sf.read(clips / "sfx" / f"{stem}.wav") for stem in (tick, tock)]
        if any(fs != rate for _, fs in pair):
            raise ValueError("Cabin preview requires 48 kHz relay clips")
        for condition, background in (("silnik-off", bed), ("jazda", drive)):
            for stage in ("przed", "po"):
                # Mirror TruckAudioController defaults, independent of energy-matched B.
                gain = 1.5 if recorded and stage == "po" else 1.0
                relay = .55 * sequence([pair[0][0], pair[1][0] * gain], rate)
                mix = (background + relay).astype(np.float32)
                filename = f"{name}-{condition}-{stage}.wav"
                if not np.isfinite(mix).all() or measure(mix, rate)["true_peak_dbtp"] >= 0:
                    raise ValueError(f"Invalid or clipped mix: {filename}")
                wavfile.write(output / filename, rate, mix)
                for i in range(8):
                    window = slice(i * edge, (i + 1) * edge)
                    row = dict(file=filename, index=i, edge=("tick", "tock")[i % 2])
                    for label, signal in (("relay", relay), ("background", background), ("mix", mix)):
                        for key, value in measure(signal[window], rate).items():
                            row[f"{label}_{key}"] = value
                    rows.append(row)
    with (output / "kabina.csv").open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(rows[0]))
        writer.writeheader()
        writer.writerows(rows)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, required=True)
    try:
        parser.add_argument("--cabin", action="store_true", help="Also render offline cabin comparisons")
        args = parser.parse_args()
        run(args.output)
        if args.cabin:
            cabin_preview(args.output)
    except ValueError as exc:
        parser.exit(2, f"{exc}\n")
