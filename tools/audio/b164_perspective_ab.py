"""Offline PCM measurement of PerspectiveLoop using the checked-in TyreScrub pair."""

import argparse
import csv
import hashlib
import json
import wave
from pathlib import Path

import matplotlib
import numpy as np

matplotlib.use("Agg")
import matplotlib.pyplot as plt


ROOT = Path(__file__).resolve().parents[2]
CLIPS = ROOT / "game/Assets/_Project/Audio/ElevenLabs/Clips/sfx"
START = 0.25  # Fixed draw after multiplication by 0.99 in Rephase.
BLENDS = (0.0, 0.5, 1.0)


def read_pcm(path):
    with wave.open(str(path), "rb") as wav:
        if (wav.getnchannels(), wav.getsampwidth()) != (1, 2):
            raise ValueError(f"{path}: expected mono PCM16")
        return np.frombuffer(wav.readframes(wav.getnframes()), "<i2") / 32768, wav.getframerate()


def write_pcm(path, samples, rate):
    quantized = np.rint(samples * 32768)
    if quantized.min() < -32768 or quantized.max() > 32767:
        raise ValueError(f"{path}: clipping at unity gain")
    with wave.open(str(path), "wb") as wav:
        wav.setparams((1, 2, rate, 0, "NONE", "not compressed"))
        wav.writeframes(quantized.astype("<i2").tobytes())


def db_power(power):
    return 10 * np.log10(np.maximum(power, 1e-30))


def mix(ext, cab, blend, shared=False, cab_gain=1.0):
    # Isolate Set's law at fixed gain and pitch 1, before Unity spatialisation.
    if shared:
        return ext * (1 + (cab_gain - 1) * blend)
    angle = np.asarray(blend, dtype=np.float32) * np.float32(1.5707964)
    return ext * np.cos(angle) + cab * cab_gain * np.sin(angle)


def blend_name(blend):
    return {0.0: "ext", 0.5: "mid", 1.0: "cab"}[blend]


def measure(out, ext, cab, rate, name, envelope_axis, spectrum_axis, shared, cab_gain):
    ext_fft = np.fft.rfft(ext)
    cab_fft = np.fft.rfft(cab * cab_gain)
    phase = np.angle(cab_fft * ext_fft.conj(), deg=True)
    freq = np.fft.rfftfreq(len(ext), 1 / rate)
    # At midpoint the uncorrelated reference power is the mean of the endpoints.
    reference = (np.mean(ext**2) + np.mean((cab * cab_gain)**2)) / 2
    spectrum_reference = (abs(ext_fft)**2 + abs(cab_fft)**2) / 2
    rows = []
    for blend in BLENDS:
        samples = mix(ext, cab, blend, shared, cab_gain)
        path = out / f"{name}_{blend_name(blend)}.wav"
        write_pcm(path, samples, rate)
        # Report the actual exported PCM.
        samples, _ = read_pcm(path)
        if shared:
            expected = ext * ((1 - blend) + blend * cab_gain)
            np.testing.assert_array_equal(samples * 32768, np.rint(expected * 32768))
        power = np.mean(samples**2)
        rows.append({
            "blend": blend,
            "rms_dbfs": float(db_power(power)),
            "peak_dbfs": float(db_power(np.max(samples**2))),
            "delta_vs_incoherent_mid_db": float(db_power(power / reference)) if blend == 0.5 else None,
        })
        if blend == 0.5:
            mid_fft = np.fft.rfft(samples)

    band = (freq >= 300) & (freq <= 320)
    spectrum_delta = db_power(abs(mid_fft)**2 / np.maximum(spectrum_reference, 1e-30))
    band_delta = spectrum_delta[band]
    spectrum_axis.plot(freq[band], band_delta, ".-", lw=0.7, ms=2)
    spectrum_axis.axhline(0, color="0.5", lw=0.6)
    spectrum_axis.set(ylabel="Wzgl. sumy mocy [dB]", xlabel="Częstotliwość [Hz]")

    # One period per fixed point plus one period per ramp. Paired starts are identical
    # in both variants, and period boundaries preserve source continuity.
    n = len(ext)
    ramp = np.linspace(0, 0.5, n, endpoint=False)
    blend = np.concatenate((np.zeros(n), ramp, np.full(n, 0.5), 0.5 + ramp, np.ones(n)))
    transition = mix(np.tile(ext, 5), np.tile(cab, 5), blend, shared, cab_gain)
    transition_path = out / f"{name}_przejscie.wav"
    write_pcm(transition_path, transition, rate)
    transition, _ = read_pcm(transition_path)
    if shared:
        expected = np.tile(ext, 5) * ((1 - blend) + blend * cab_gain)
        np.testing.assert_array_equal(transition * 32768, np.rint(expected * 32768))
    block = rate // 20  # 50 ms RMS windows.
    powers = np.mean(transition[:len(transition) // block * block].reshape(-1, block)**2, axis=1)
    envelopes = db_power(powers)
    envelope_axis.plot((np.arange(len(powers)) + 0.5) * block / rate, envelopes, lw=0.8)
    for boundary in range(1, 5):
        envelope_axis.axvline(boundary * n / rate, color="0.75", lw=0.7)
    envelope_axis.set(ylabel="RMS 50 ms [dBFS]", xlabel="Czas [s]")
    return {
        "points": rows,
        "correlation_at_start_offsets": float(np.corrcoef(ext, cab)[0, 1]),
        "spectrum_points": [
            {"hz": float(freq[index]), "relative_phase_deg": float(phase[index]),
             "mid_delta_db": float(spectrum_delta[index])}
            for index in (np.argmin(abs(freq - f)) for f in (300, 1850 / 6))
        ],
        "mid_vs_ext_db": rows[1]["rms_dbfs"] - rows[0]["rms_dbfs"],
        "mid_vs_cab_db": rows[1]["rms_dbfs"] - rows[2]["rms_dbfs"],
        "spectrum_300_320_hz_min_max_db": [float(band_delta.min()), float(band_delta.max())],
    }


def main(output):
    ext_path = CLIPS / "el_tyre_scrub_loop.wav"
    cab_path = CLIPS / "el_tyre_scrub_cab_loop.wav"
    ext, rate = read_pcm(ext_path)
    cab, cab_rate = read_pcm(cab_path)
    if rate != cab_rate or len(ext) != len(cab):
        raise ValueError("This comparison expects a matched pair of loops")
    output.mkdir(parents=True, exist_ok=True)
    start_ext = int(START * len(ext))
    start_cab = int(((START + 0.37) % 0.99) * len(cab))
    ext_started = np.roll(ext, -start_ext)

    # Equal files at arbitrary offsets (Make/Restart). Scan all relative integer
    # offsets in one FFT; this is a range, independent of Unity's seek distribution.
    autocorrelation = np.fft.irfft(abs(np.fft.rfft(ext))**2, n=len(ext))
    power_ratios = 1 + autocorrelation / autocorrelation[0]
    metrics = {
        "sources": {p.relative_to(ROOT).as_posix(): hashlib.sha256(p.read_bytes()).hexdigest()
                    for p in (ext_path, cab_path)},
        "rate_hz": rate,
        "frames_per_loop": len(ext),
        "rephase_start_frames": [start_ext, start_cab],
        "legacy_shared_wav_all_offsets_mid_vs_endpoint_db": {
            "min": float(db_power(power_ratios.min())),
            "min_offset_frames": int(np.argmin(power_ratios)),
            "aligned": float(db_power(power_ratios[0])),
            "max_nonzero_offset": float(db_power(power_ratios[1:].max())),
            "max_nonzero_offset_frames": int(np.argmax(power_ratios[1:]) + 1),
        },
    }
    cases = (
        ("przed", np.roll(ext, -start_cab), "Przed · wspólny WAV", False, 1.0),
        ("wspolny", ext_started, "Po · wspólny WAV", True, 1.0),
        ("para", np.roll(cab, -start_cab), "Para nagrań", False, 1.0),
        ("fallback", ext_started, "Brak kabiny · gain 0,5", True, 0.5),
    )
    fig, axes = plt.subplots(len(cases), 2, figsize=(9.6, 9.6), dpi=100, layout="constrained",
                             sharey="col")
    for row, (name, cab_clip, title, shared, cab_gain) in enumerate(cases):
        envelope, spectrum = axes[row]
        envelope.set_title(title + " | obwiednia", loc="left")
        spectrum.set_title(title + " | środek przejścia", loc="left")
        metrics[name] = measure(output, ext_started, cab_clip, rate,
                                name, envelope, spectrum, shared, cab_gain)
    fig.savefig(output / "przed-po.png")
    plt.close(fig)
    with (output / "pcm.csv").open("w", encoding="utf-8", newline="") as stream:
        rows = [{"case": name, **row} for name, *_ in cases for row in metrics[name]["points"]]
        writer = csv.DictWriter(stream, fieldnames=rows[0])
        writer.writeheader()
        writer.writerows(rows)
    (output / "pomiary.json").write_text(json.dumps(metrics, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output-dir", required=True, type=Path)
    main(parser.parse_args().output_dir)
