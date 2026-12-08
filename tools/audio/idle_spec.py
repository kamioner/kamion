"""ADR 0148: fine spectrogram (0-600 Hz) and WAV envelope for idle diagnosis."""
import argparse
import math

import matplotlib
import numpy as np
import soundfile as sf
from scipy import signal

matplotlib.use("Agg")
import matplotlib.pyplot as plt


FFT_WINDOW = 8192
FFT_OVERLAP = FFT_WINDOW - 480


def main():
    parser = argparse.ArgumentParser(
        description=__doc__, usage="%(prog)s wav out.png [t0 t1]"
    )
    parser.add_argument("wav", help="input WAV")
    parser.add_argument("output", help="output PNG")
    parser.add_argument("bounds", nargs=argparse.REMAINDER, metavar="SECONDS",
                        help="optional start and end on the WAV clock, in seconds")
    args = parser.parse_args()
    if args.bounds:
        if len(args.bounds) != 2:
            parser.error("provide both t0 and t1, or omit both to analyze the whole WAV")
        try:
            start, end = map(float, args.bounds)
        except ValueError:
            parser.error(f"t0 and t1 must be numbers in seconds (got {args.bounds})")
        if not (math.isfinite(start) and math.isfinite(end)):
            parser.error(f"t0 and t1 must be finite (got {start} and {end})")

    frames, fs = sf.read(args.wav, always_2d=True)
    if args.bounds:
        duration = len(frames) / fs
        if not 0 <= start < end <= duration:
            parser.error(f"expected t0 < t1 within the WAV (0 to {duration!r} s, "
                         f"got {start!r} to {end!r} s)")
        # An end at EOF must include the last sample even if duration * fs rounds down.
        stop = len(frames) if end == duration else int(end * fs)
        frames = frames[int(start * fs):stop]

    # SciPy requires the window to be longer than its overlap.
    min_samples = FFT_OVERLAP + 1
    if len(frames) < min_samples:
        parser.error(f"selected audio has {len(frames)} samples; spectrogram requires at least "
                     f"{min_samples} samples ({min_samples / fs:.6f} s at {fs} Hz)")

    samples = frames.mean(axis=1)
    f, t, spectrum = signal.spectrogram(
        samples, fs, nperseg=min(FFT_WINDOW, len(samples)), noverlap=FFT_OVERLAP
    )
    band = f <= 600
    fig, ax = plt.subplots(2, 1, figsize=(12, 7), sharex=True, gridspec_kw={"height_ratios": [3, 1]})
    ax[0].pcolormesh(
        t, f[band], 10 * np.log10(spectrum[band] + 1e-14), shading="auto",
        vmin=10 * np.log10(spectrum[band].max()) - 60, cmap="magma",
    )
    ax[0].set_ylabel("Hz")
    bandpass = signal.butter(4, [20, 400], btype="band", fs=fs, output="sos")
    envelope = np.abs(signal.hilbert(signal.sosfiltfilt(bandpass, samples)))
    lowpass = signal.butter(2, 60, fs=fs, output="sos")
    envelope = signal.sosfiltfilt(lowpass, envelope)
    time = np.arange(len(envelope)) / fs
    ax[1].plot(time[::48], 20 * np.log10(envelope[::48] + 1e-6), lw=.5)
    ax[1].set_ylabel("env dB (20-400 Hz)")
    ax[1].set_xlabel("s")
    fig.tight_layout()
    fig.savefig(args.output, dpi=80)
    plt.close(fig)


if __name__ == "__main__":
    main()
