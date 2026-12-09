"""ADR 0286: SIMULATION of the mobile ADPCM import on representative vehicle clips (why Standalone gets PCM).

    uv run python pc_adpcm_sim.py <out_dir>

Unity's ADPCM is a 4-bit IMA-style codec (3.5:1 per the Unity manual). This script runs the reference IMA ADPCM
algorithm (step table + index table of the IMA/DVI spec, one predictor per clip, no block resets) on the 16-bit
sources and reports the signal-to-noise ratio and the error spectrum. It is NOT Unity's encoder - the numbers show the
order of magnitude of the quantisation noise, not the exact Unity output.

In adpcm_sim.json and stdout, snr_db and snr_above_4k_db are numbers in dB or null
when signal power is zero in the measured band (including an empty band).
Only mono PCM16 WAV sources are accepted. Unsupported, empty, truncated or undecodable clips are reported as invalid.
The script writes both report files and exits with status 1 if any clip is invalid.
"""
from __future__ import annotations

import json
import sys
from pathlib import Path

import matplotlib

matplotlib.use("Agg")
import matplotlib.pyplot as plt  # noqa: E402
import numpy as np  # noqa: E402
import soundfile as sf  # noqa: E402
from scipy import signal  # noqa: E402

import dsp  # noqa: E402
from wav_integrity import wav_integrity_error  # noqa: E402

ROOT = Path(__file__).resolve().parents[2]
GEN = ROOT / "game/Assets/_Project/Audio/Generated/Clips"
EL = ROOT / "game/Assets/_Project/Audio/ElevenLabs/Clips"
CLIPS = {
    "turbo_whistle_loop (synteza)": GEN / "sfx/turbo_whistle_loop.wav",
    "engine cab mid 1300 (synteza)": next(iter(sorted((GEN / "engine/cab").glob("*mid*1300*.wav"))), None),
    "engine ext on 1800 (synteza)": next(iter(sorted((GEN / "engine/ext").glob("*on*1800*.wav"))), None),
    "el_turbo_whine_cab_loop (EL)": next(iter(sorted(EL.rglob("el_turbo_whine_cab_loop.wav"))), None),
    "el_tyre_wet_cab_loop (EL)": next(iter(sorted(EL.rglob("el_tyre_wet_cab_loop.wav"))), None),
    "wind_cab_loop (synteza)": GEN / "sfx/wind_cab_loop.wav",
}

STEP = [7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107,
        118, 130, 143, 157, 173, 190, 209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963,
        1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894,
        6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794,
        32767]
IDX = [-1, -1, -1, -1, 2, 4, 6, 8]


def ima_roundtrip(x16: np.ndarray) -> np.ndarray:
    pred, idx = int(x16[0]), 0
    out = np.empty_like(x16)
    for i, s in enumerate(x16.tolist()):
        step = STEP[idx]
        diff = s - pred
        code = 0
        if diff < 0:
            code, diff = 8, -diff
        d = step >> 3
        if diff >= step: code |= 4; diff -= step; d += step  # noqa: E702
        step >>= 1
        if diff >= step: code |= 2; diff -= step; d += step  # noqa: E702
        step >>= 1
        if diff >= step: code |= 1; d += step  # noqa: E702
        pred = pred - d if code & 8 else pred + d
        pred = max(-32768, min(32767, pred))
        idx = max(0, min(88, idx + IDX[code & 7]))
        out[i] = pred
    return out


def snr_db(signal_power: float, noise_power: float, noise_floor: float) -> float | None:
    if signal_power == 0:
        return None
    return round(float(10 * np.log10(signal_power / max(noise_power, noise_floor))), 1)


def main() -> int:
    out = Path(sys.argv[1] if len(sys.argv) > 1 else ROOT / "artifacts/audio-pc-s23/adpcm")
    out.mkdir(parents=True, exist_ok=True)
    rep = {"note": "SIMULATION: reference IMA ADPCM, not Unity's encoder", "clips": {}}
    fig, axes = plt.subplots(len(CLIPS), 1, figsize=(10, 2.2 * len(CLIPS)), sharex=True, squeeze=False)
    has_invalid_clip = False
    for ax, (name, path) in zip(axes[:, 0], CLIPS.items()):
        if path is None or not Path(path).exists():
            rep["clips"][name] = "missing"
            continue
        path = Path(path)
        report_path = str(path.relative_to(ROOT) if path.is_relative_to(ROOT) else path)
        try:
            reason = wav_integrity_error(path)
            if reason is None:
                with sf.SoundFile(path) as source:
                    if source.format not in {"WAV", "WAVEX"} or source.subtype != "PCM_16":
                        reason = f"Wymagany WAV PCM16; wykryto {source.format} / {source.subtype}"
                    elif source.channels != 1:
                        reason = f"Wymagany WAV mono (1 kanał); wykryto {source.channels} kanałów"
                    else:
                        fs = source.samplerate
                        x = source.read(dtype="int16")
                        reason = "WAV ma 0 ramek" if x.size == 0 else None
        except sf.LibsndfileError as error:
            reason = error.error_string
        except OSError as error:
            reason = str(error)
        if reason is not None:
            has_invalid_clip = True
            print(f"{name} ({path}): {reason}", file=sys.stderr)
            rep["clips"][name] = {"status": "invalid", "file": report_path, "error": reason}
            ax.set_title(f"{name}: nieprawidłowy WAV", fontsize=9)
            ax.set_yticks([])
            continue
        x = x.astype(np.int64)[: fs * 4]
        y = ima_roundtrip(x)
        e = (y - x).astype(np.float64) / 32768
        xs = x.astype(np.float64) / 32768
        signal_power = np.mean(xs ** 2)
        noise_power = np.mean(e ** 2)
        snr = snr_db(signal_power, noise_power, 1e-20)
        f, px = signal.welch(xs, fs, nperseg=4096)
        _, pe = signal.welch(e, fs, nperseg=4096)
        hf = f > 4000
        rep["clips"][name] = {
            "file": report_path,
            "snr_db": snr,
            "signal_rms_dbfs": round(dsp.db(np.sqrt(signal_power)), 1),
            "noise_rms_dbfs": round(dsp.db(np.sqrt(noise_power)), 1),
            "snr_above_4k_db": snr_db(np.sum(px[hf]), np.sum(pe[hf]), 1e-30),
        }
        ax.semilogx(f[1:], 10 * np.log10(px[1:] + 1e-20), lw=0.8, label="sygnał")
        ax.semilogx(f[1:], 10 * np.log10(pe[1:] + 1e-20), lw=0.8, label="błąd ADPCM (sym.)")
        snr_label = "brak pomiaru" if snr is None else f"{snr:.1f} dB"
        ax.set_title(f"{name}: SNR {snr_label}", fontsize=9)
        ax.set_ylim(-160, -30)
        ax.legend(fontsize=7, loc="lower left")
    axes[-1, 0].set_xlabel("Hz")
    fig.tight_layout()
    dsp.save_png_small(fig, out / "adpcm_sim_spectra.png", dpi=80)
    plt.close(fig)
    report_json = json.dumps(rep, indent=2, ensure_ascii=False, allow_nan=False)
    (out / "adpcm_sim.json").write_text(report_json, encoding="utf-8")
    print(report_json)
    return int(has_invalid_clip)


if __name__ == "__main__":
    raise SystemExit(main())
