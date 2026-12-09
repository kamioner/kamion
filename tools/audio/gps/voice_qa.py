"""Objective QA of speech files (GPS voice, ADR 0328): loudness, noise floor, F0, rate, clipping, spectrogram PNG.

usage: uv run --project tools/audio python tools/audio/gps/voice_qa.py <file-or-dir> [--png <dir>] [--chars-json <json>] [--out-json <file>]
Measures peak_dbfs and clip_samples on the 44.1 kHz mono analysis signal.
source_channels lists those metrics in decoded channel order before mixing and resampling.
Both sample counts use an absolute amplitude threshold of 0.999 full scale.
A silent source channel has peak_dbfs null and clip_samples 0.
With --png, each row includes the absolute spectrogram_png path to <input filename>.png.
Truncated WAV containers or data, undecodable files and files without measurable signal, a full RMS frame,
or a block above the absolute loudness gate are reported on stderr and omitted.
The audit continues with the remaining files and exits with status 1 if any file was omitted.
Invalid character counts and duplicate clip names in character metadata are reported on stderr
and also cause status 1. The affected clip is still reported without chars_per_s.
If the metadata file cannot be read or parsed as a JSON object, the audit reports all
measurable clips without chars_per_s and exits with status 1.
"""
from __future__ import annotations

import argparse
import json
import subprocess
import sys
import tempfile
from pathlib import Path

import numpy as np

SR = 44100
RMS_FRAME_S = 0.02
CLIP_THRESHOLD = 0.999
ABSOLUTE_GATE_LUFS = -70
UNKNOWN_WAV_SIZE = 0xFFFFFFFF


class NoMeasurableSignal(ValueError):
    """The decoded signal has no measurable power or gated loudness."""


class IncompleteRmsFrame(ValueError):
    """The decoded signal is shorter than one RMS analysis window."""


class TruncatedWavData(ValueError):
    """The WAV container or its data chunk extends past the physical end of the file."""


class MetadataObject(dict):
    """Keep repeated decoded keys at each JSON object level."""

    def __init__(self, pairs):
        super().__init__()
        self.duplicate_names = set()
        for name, value in pairs:
            if name in self:
                self.duplicate_names.add(name)
            self[name] = value


def check_wav_data(path: Path) -> None:
    with path.open("rb") as wav:
        header = wav.read(12)
        if header[8:12] != b"WAVE" or header[:4] not in (b"RIFF", b"RIFX"):
            return
        byte_order = "big" if header[:4] == b"RIFX" else "little"
        riff_size = int.from_bytes(header[4:8], byte_order)
        file_size = wav.seek(0, 2)
        wav.seek(12)
        while len(chunk := wav.read(8)) == 8:
            size = int.from_bytes(chunk[4:], byte_order)
            if chunk[:4] == b"data":
                available = file_size - wav.tell()
                if size != UNKNOWN_WAV_SIZE and size > available:
                    raise TruncatedWavData(
                        f"truncated WAV data: header declares {size} bytes, only {available} available"
                    )
                break
            wav.seek(size + size % 2, 1)

        # Keep the more specific data diagnostic when both lengths exceed EOF.
        # FFmpeg also accepts streamed WAVs with unspecified RIFF and data sizes.
        if riff_size != UNKNOWN_WAV_SIZE and riff_size + 8 > file_size:
            container = header[:4].decode("ascii")
            raise TruncatedWavData(f"{container} declares {riff_size + 8} bytes, file has {file_size} bytes")


def ffmpeg_input(path: Path) -> list[str]:
    command = ["ffmpeg", "-v", "error"]
    if path.suffix.lower() == ".wav":
        try:
            check_wav_data(path)
        except OSError:
            # Keep FFmpeg's diagnostics for missing or unreadable files.
            pass
        command.append("-xerror")
    return [*command, "-i", str(path)]


def decode(path: Path, sr: int = SR) -> np.ndarray:
    raw = subprocess.run([*ffmpeg_input(path), "-ac", "1", "-ar", str(sr), "-f", "f32le", "-"],
                         check=True, capture_output=True).stdout
    return np.frombuffer(raw, dtype=np.float32).astype(np.float64)


def source_channel_metrics(path: Path) -> list[dict]:
    from scipy.io import wavfile

    # A seekable float WAV carries the channel count and preserves the decoded amplitudes.
    with tempfile.TemporaryDirectory(prefix="gps-voice-qa-") as directory:
        decoded = Path(directory) / "source.wav"
        subprocess.run(
            [*ffmpeg_input(path), "-c:a", "pcm_f64le", str(decoded)],
            check=True, capture_output=True,
        )
        _, samples = wavfile.read(decoded)

    if samples.ndim == 1:
        samples = samples[:, None]
    magnitudes = np.abs(samples)
    peaks = np.max(magnitudes, axis=0)
    if not np.all(np.isfinite(peaks)):
        raise NoMeasurableSignal("non-finite sample in decoded source")
    counts = np.count_nonzero(magnitudes >= CLIP_THRESHOLD, axis=0)
    return [
        {"peak_dbfs": round(float(20 * np.log10(peak)), 2) if peak else None,
         "clip_samples": int(count)}
        for peak, count in zip(peaks, counts)
    ]


def k_weight(x: np.ndarray, sr: int) -> np.ndarray:
    """ITU-R BS.1770-4 K-weighting (shelf + RLB high-pass), coefficients re-derived for sr."""
    from scipy.signal import lfilter
    import math
    # stage 1: high shelf
    f0, G, Q = 1681.974450955533, 3.999843853973347, 0.7071752369554196
    K = math.tan(math.pi * f0 / sr)
    Vh, Vb = 10 ** (G / 20), (10 ** (G / 20)) ** 0.4996667741545416
    a0 = 1 + K / Q + K * K
    b = [(Vh + Vb * K / Q + K * K) / a0, 2 * (K * K - Vh) / a0, (Vh - Vb * K / Q + K * K) / a0]
    a = [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0]
    y = lfilter(b, a, x)
    # stage 2: high-pass
    f0, Q = 38.13547087602444, 0.5003270373238773
    K = math.tan(math.pi * f0 / sr)
    a0 = 1 + K / Q + K * K
    b = [1, -2, 1]
    a = [1, 2 * (K * K - 1) / a0, (1 - K / Q + K * K) / a0]
    return lfilter(b, a, y)


def _gated_lufs(x: np.ndarray, sr: int) -> float | None:
    y = k_weight(x, sr)
    blk, hop = int(0.4 * sr), int(0.1 * sr)
    if len(y) < blk:
        y = np.pad(y, (0, blk - len(y)))
    ms = np.array([np.mean(y[i:i + blk] ** 2) for i in range(0, len(y) - blk + 1, hop)])
    lk = -0.691 + 10 * np.log10(ms + 1e-20)
    above_absolute_gate = lk > ABSOLUTE_GATE_LUFS
    g = ms[above_absolute_gate]
    if len(g) == 0:
        return None
    rel = -0.691 + 10 * np.log10(np.mean(g)) - 10
    g2 = ms[above_absolute_gate & (lk > rel)]
    return float(-0.691 + 10 * np.log10(np.mean(g2)))


def integrated_lufs(x: np.ndarray, sr: int = SR) -> float:
    """Return integrated loudness or the legacy -99.0 fallback for pack processing."""
    lufs = _gated_lufs(x, sr)
    return -99.0 if lufs is None else lufs


def frame_rms_db(x: np.ndarray, sr: int = SR, win: float = RMS_FRAME_S) -> np.ndarray:
    n = int(win * sr)
    frames, remainder = divmod(len(x), n)
    full_end = frames * n
    mean_square = np.mean(x[:full_end].reshape(frames, n) ** 2, axis=1)
    if remainder:
        mean_square = np.append(mean_square, np.mean(x[full_end:] ** 2))
    return 20 * np.log10(np.sqrt(mean_square) + 1e-12)


def f0_track(x: np.ndarray, sr: int = SR) -> np.ndarray:
    """Autocorrelation F0 (75-400 Hz) on voiced 40 ms frames."""
    n, hop = int(0.04 * sr), int(0.01 * sr)
    lo, hi = int(sr / 400), int(sr / 75)
    peak = np.max(np.abs(x)) + 1e-9
    out = []
    for i in range(0, len(x) - n + 1, hop):
        f = x[i:i + n] * np.hanning(n)
        if np.sqrt(np.mean(f ** 2)) < 0.05 * peak:
            continue
        ac = np.correlate(f, f, "full")[n - 1:]
        if ac[0] <= 0:
            continue
        seg = ac[lo:hi]
        k = int(np.argmax(seg)) + lo
        if ac[k] / ac[0] > 0.45:
            out.append(sr / k)
    return np.array(out)


def analyse(path: Path, chars: int | None = None) -> dict:
    x = decode(path)
    if not np.any(x):
        raise NoMeasurableSignal("no measurable signal")
    frame_samples = int(RMS_FRAME_S * SR)
    if len(x) < frame_samples:
        raise IncompleteRmsFrame("no complete RMS frame (20 ms)")
    db = frame_rms_db(x)
    from scipy.signal import welch
    fr, p = welch(x, SR, nperseg=4096)
    power = np.sum(p)
    if not np.isfinite(power) or power <= 0:
        raise NoMeasurableSignal("no measurable signal")
    lufs = _gated_lufs(x, SR)
    if lufs is None:
        raise NoMeasurableSignal(f"no mono block above the absolute loudness gate ({ABSOLUTE_GATE_LUFS} LUFS)")
    centroid = float(np.sum(fr * p) / power)
    hf = float(10 * np.log10(np.sum(p[fr > 8000]) / power + 1e-12))
    idx = np.flatnonzero(db > np.max(db) - 35)
    if not idx.size:
        raise NoMeasurableSignal("no measurable signal")
    start = idx[0] * frame_samples
    end = min((idx[-1] + 1) * frame_samples, len(x))
    f0 = f0_track(x)
    r = {
        "file": path.name,
        "dur_s": round(len(x) / SR, 3),
        "lufs": round(lufs, 2),
        "peak_dbfs": round(20 * np.log10(np.max(np.abs(x)) + 1e-12), 2),
        "clip_samples": int(np.sum(np.abs(x) >= CLIP_THRESHOLD)),
        "source_channels": source_channel_metrics(path),
        "noise_floor_db": round(float(np.percentile(db, 5)), 1),
        "lead_sil_s": round(start / SR, 3),
        "tail_sil_s": round((len(x) - end) / SR, 3),
        "f0_median_hz": round(float(np.median(f0)), 1) if len(f0) else None,
        "f0_iqr_hz": round(float(np.subtract(*np.percentile(f0, [75, 25]))), 1) if len(f0) else None,
        "centroid_hz": round(centroid, 0),
        "hf_above_8k_db": round(hf, 1),
    }
    if chars:
        speech = (end - start) / SR
        r["chars_per_s"] = round(chars / speech, 2)
    return r


def spectrogram_png(path: Path, out: Path) -> None:
    import matplotlib
    matplotlib.use("Agg")
    import matplotlib.pyplot as plt
    x = decode(path)
    fig, ax = plt.subplots(2, 1, figsize=(9.6, 5), sharex=True, gridspec_kw={"height_ratios": [1, 3]})
    t = np.arange(len(x)) / SR
    ax[0].plot(t, x, lw=0.4, color="#333")
    ax[0].set_ylim(-1, 1)
    ax[0].set_title(path.name, fontsize=9)
    ax[1].specgram(x, NFFT=1024, Fs=SR, noverlap=768, cmap="magma", vmin=-140)
    ax[1].set_ylim(0, 12000)
    ax[1].set_xlabel("s")
    ax[1].set_ylabel("Hz")
    fig.tight_layout()
    out.parent.mkdir(parents=True, exist_ok=True)
    fig.savefig(out, dpi=100)
    plt.close(fig)


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("path")
    ap.add_argument("--png", help="write <input filename>.png and report its path as spectrogram_png")
    ap.add_argument("--chars-json", help="JSON {file name: positive integer char count} for optional chars/s")
    ap.add_argument("--out-json")
    a = ap.parse_args()
    p = Path(a.path)
    files = sorted([f for f in p.iterdir() if f.suffix.lower() in (".wav", ".mp3")]) if p.is_dir() else [p]
    png_dir = Path(a.png).absolute() if a.png else None
    rows = []
    exit_code = 0
    chars = {}
    if a.chars_json is not None:
        try:
            metadata = json.loads(Path(a.chars_json).read_text(encoding="utf-8"), object_pairs_hook=MetadataObject)
            if not isinstance(metadata, MetadataObject):
                raise ValueError("expected a top-level JSON object")
        except (OSError, ValueError, RecursionError) as exc:
            print(f"{a.chars_json}: invalid character metadata: {exc}", file=sys.stderr)
            exit_code = 1
        else:
            chars = metadata
            for name in sorted(metadata.duplicate_names):
                print(f"{a.chars_json}: {name}: duplicate clip name", file=sys.stderr)
                del chars[name]
                exit_code = 1
    for f in files:
        char_count = chars.get(f.name)
        if f.name in chars and (type(char_count) is not int or char_count <= 0):
            value = json.dumps(char_count, ensure_ascii=False)
            print(f"{a.chars_json}: {f.name}: expected a positive JSON integer, got {value}", file=sys.stderr)
            char_count = None
            exit_code = 1
        try:
            r = analyse(f, char_count)
            if png_dir is not None:
                output = png_dir / f"{f.name}.png"
                spectrogram_png(f, output)
                r["spectrogram_png"] = str(output)
        except subprocess.CalledProcessError as exc:
            reason = (exc.stderr or b"").decode("utf-8", errors="replace").strip()
            print(f"{f.name}: ffmpeg decode failed: {reason or f'exit code {exc.returncode}'}", file=sys.stderr)
            exit_code = 1
            continue
        except (NoMeasurableSignal, IncompleteRmsFrame, TruncatedWavData) as exc:
            print(f"{f.name}: {exc}", file=sys.stderr)
            exit_code = 1
            continue
        rows.append(r)
        print(json.dumps(r, ensure_ascii=False, allow_nan=False))
    if a.out_json:
        Path(a.out_json).write_text(json.dumps(rows, ensure_ascii=False, allow_nan=False, indent=1), encoding="utf-8")
    return exit_code


if __name__ == "__main__":
    sys.exit(main())
