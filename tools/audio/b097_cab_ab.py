"""OD-043 offline A/B from locally imported cab banks.

Run from the repo root: python tools/audio/b097_cab_ab.py --output-dir <directory>
The WAVs share a single export gain and carry only the unloaded cab engine.
The octave and line-loss flags are diagnostic results, so both banks are exported.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import re
import struct
from pathlib import Path

import numpy as np
import soundfile as sf
from scipy import signal

import runtime_sim as rs
from el_analyze import db, lufs, welch_db
from el_regen04_ab import EL_CAB_SCALE, FS, ROOT, line_db, plt, render, rms_db
from el_verify import octave_metrics

AUDIO = ROOT / "game/Assets/_Project/Audio"
GENERATED = AUDIO / "Generated"
LIBRARY = GENERATED / "Resources/VehicleAudio"
FIXED = (1500, 1800, 2100)
RAMP_START, RAMP_END, DURATION = 1.0, 13.0, 14.0  # ADR 0156 timing, applied to this rpm range
WINDOW_S, HOP_S = 0.5, 0.25
LINE_MIN_DB = 8.0  # WORKING_VALUE: prominence above the local spectral floor
HALF_OCTAVE_RATIO = (0.45, 0.55)  # WORKING_VALUE: report even when YIN confidence is low


def serialized_field(path: Path, field: str) -> str:
    # Unity writes these fields as a single scalar or a same-indent block sequence.
    contents = path.read_text(encoding="utf-8-sig")
    match = re.search(rf"^  {field}:([^\n]*(?:\n  - [^\n]*)*)$", contents, re.M)
    if match is None:
        raise ValueError(f"{path}: missing {field}")
    return match[1].strip()


def guid(path: Path) -> str:
    meta = path.with_suffix(path.suffix + ".meta")
    match = re.search(r"^guid: ([0-9a-f]{32})$", meta.read_text(encoding="utf-8-sig"), re.M)
    if match is None:
        raise ValueError(f"{meta}: missing GUID")
    return match[1]


def bank_data(library_field: str, bank_name: str, directory: Path, manifest: dict | None) -> tuple:
    library = LIBRARY / "VehicleAudioLibrary.asset"
    bank = LIBRARY / f"{bank_name}.asset"
    bank_guid = guid(bank)
    if f"guid: {bank_guid}," not in serialized_field(library, library_field):
        raise ValueError(f"{library}: {library_field} does not reference {bank}")

    def numbers(field, convert):
        return [convert(line.strip().removeprefix("- ")) for line in serialized_field(bank, field).splitlines()]

    rpms = numbers("rpmPoints", int)
    loads = numbers("loadPoints", float)
    exact = numbers("clipRpmExact", float)
    cycles = [value for (value,) in struct.iter_unpack("<I", bytes.fromhex(serialized_field(bank, "clipCycles")))]
    refs = re.findall(r"fileID: 8300000, guid: ([0-9a-f]{32})", serialized_field(bank, "clips"))
    if (rpms != sorted(set(rpms)) or not set(FIXED).issubset(rpms) or not loads or loads[0] != 0
            or not len(refs) == len(exact) == len(cycles) == len(rpms) * len(loads)):
        raise ValueError(f"{bank}: incomplete or invalid imported engine grid")

    paths = {guid(path): path for path in directory.glob("*.wav")}
    source_entries = {c["file"]: c for c in manifest["clips"]} if manifest else {}
    clips, rows, sweep_rpms = [], [], []
    for i, rpm in enumerate(rpms):
        if not FIXED[0] <= rpm <= FIXED[-1]:
            continue
        path = paths.get(refs[i])
        if path is None or not path.stem.endswith(f"_off_{rpm:04d}"):
            raise ValueError(f"{bank}: invalid cab/off reference for {rpm} rpm, GUID {refs[i]}")
        audio, fs = sf.read(path)
        if (fs != FS or audio.ndim != 1 or len(audio) < FS // 2 or not np.isfinite(audio).all()
                or not np.any(audio) or not (cycles[i] > 0 and np.isfinite(exact[i]) and exact[i] > 0)):
            raise ValueError(f"{path}: expected a mono 48 kHz loop with valid cycle metadata")
        file = path.relative_to(ROOT).as_posix()
        entry = source_entries.get(file, {})
        if manifest is not None and (
            (entry.get("kind"), entry.get("perspective"), entry.get("load"), entry.get("rpm"),
             entry.get("samples"), entry.get("cycles")) != ("engine", "cab", 0, rpm, len(audio), cycles[i])
            or abs(exact[i] - entry["rpm_exact"]) > 0.001
        ):
            raise ValueError(f"{path}: imported clip metadata differs from the ElevenLabs manifest")
        clips.append(rs.Clip(audio, exact[i], cycles[i]))
        sweep_rpms.append(rpm)
        rows.append({"rpm": rpm, "file": file, "guid": refs[i], "sha256": hashlib.sha256(path.read_bytes()).hexdigest(),
                     "rpm_exact": exact[i], "cycles": cycles[i], "samples": len(audio), "source": entry.get("source")})
    incoherent = int(serialized_field(bank, "incoherent"))
    report = {"library_field": library_field, "bank": bank_name, "bank_guid": bank_guid,
              "incoherent": bool(incoherent), "clips": rows, "fixed": {}}
    return sweep_rpms, clips, report


def coast_rpm(t):
    return np.interp(t, [0.0, RAMP_START, RAMP_END, DURATION], [2100, 2100, 1500, 1500])


def fixed_metrics(audio: np.ndarray, rpm: int, playback_rpm: float) -> dict:
    octave = octave_metrics(audio, FS, playback_rpm / 20)
    near_half = HALF_OCTAVE_RATIO[0] <= octave["yin_ratio"] <= HALF_OCTAVE_RATIO[1]
    return {"firing_hz": playback_rpm / 20, "line_db": line_db(np.tile(audio, 2), playback_rpm / 20),
            "rms_dbfs": rms_db(audio), "lufs": lufs(audio, FS), "rpm": rpm,
            "half_octave_candidate": near_half, **octave}


def coast_windows(audio: np.ndarray) -> list[dict]:
    """Measure complete ramp windows using the expected firing line at their midpoint."""
    if len(audio) != int(DURATION * FS):
        raise ValueError(f"Expected a {DURATION:g} s coast render at {FS} Hz")
    w, hop = int(WINDOW_S * FS), int(HOP_S * FS)
    rows = []
    for start in range(int(RAMP_START * FS), int(RAMP_END * FS) - w + 1, hop):
        mid = (start + w / 2) / FS
        rpm = float(coast_rpm(mid))
        segment = audio[start:start + w]
        prominence = line_db(segment, rpm / 20, nper=w)
        rows.append({"time_s": mid, "rpm": rpm, "line_db": prominence, "rms_dbfs": rms_db(segment),
                     "line_loss": prominence < LINE_MIN_DB})
    return rows


def render_bank(rpms, clips, report, gain):
    old_coherence = rs.XFADE_COHERENCE
    rs.XFADE_COHERENCE = 0.0 if report["incoherent"] else 0.9
    try:
        for rpm in FIXED:
            clip = clips[rpms.index(rpm)]
            fixed = render(rs.LayerGrid(rpms, [0.0], clips), lambda _, rpm=rpm: rpm, 4.0, gain)[FS // 2:]
            report["fixed"][rpm] = {
                "clip": fixed_metrics(clip.data, rpm, clip.rpm),
                "mix": fixed_metrics(fixed, rpm, rpm),
            }
        return render(rs.LayerGrid(rpms, [0.0], clips), coast_rpm, DURATION, gain)
    finally:
        rs.XFADE_COHERENCE = old_coherence


def plot_spectra(out, data, sweeps):
    fig, axes = plt.subplots(len(FIXED), 1, figsize=(9.5, 7.5), sharex=True, sharey=True)
    for rpm, ax in zip(FIXED, axes):
        for label, (rpms, clips, _) in data.items():
            clip = clips[rpms.index(rpm)]
            f, power = welch_db(np.tile(clip.data, 2), FS)
            ax.plot(f, power, label=label, lw=1)
        for order, style in ((0.5, "--"), (1, ":"), (2, ":")):
            ax.axvline(order * rpm / 20, color="0.35", lw=0.8, ls=style)
        ax.set(title=f"{rpm} obr/min", ylabel="dBFS/Hz", xlim=(25, 350))
        ax.grid(alpha=0.2)
    axes[0].legend()
    axes[-1].set_xlabel("Częstotliwość [Hz]")
    fig.suptitle("Pętle kabiny bez obciążenia • ½×, 1× i 2× linia zapłonów R6")
    fig.tight_layout()
    fig.savefig(out / "widma.png", dpi=100)
    plt.close(fig)

    fig, axes = plt.subplots(3, 1, figsize=(9.5, 8.0), sharex=True, layout="constrained")
    spectra = {label: signal.spectrogram(audio, FS, nperseg=8192, noverlap=7168)
               for label, audio in sweeps.items()}
    ceiling = max(10 * np.log10(power[f <= 350].max()) for f, _, power in spectra.values())
    for ax, (label, (f, t, power)) in zip(axes, spectra.items()):
        mask = f <= 350
        heat = ax.pcolormesh(t, f[mask], 10 * np.log10(power[mask] + 1e-20),
                             vmin=ceiling - 65, vmax=ceiling, cmap="magma", shading="auto")
        for order, style in ((0.5, "--"), (1, ":"), (2, ":")):
            ax.plot(t, order * coast_rpm(t) / 20, color="#8ce5ff", lw=1, ls=style)
        ax.set(title=label, ylabel="Hz", ylim=(25, 350))
        rows = data[label][2]["coast"]["windows"]
        curve, = axes[-1].plot([r["time_s"] for r in rows], [r["line_db"] for r in rows], label=label)
        flagged = [r for r in rows if r["line_loss"]]
        axes[-1].scatter([r["time_s"] for r in flagged], [r["line_db"] for r in flagged],
                         color=curve.get_color(), marker="x")
    axes[-1].axhline(LINE_MIN_DB, color="0.4", ls=":", label="Próg roboczy")
    axes[-1].set(xlabel="Czas [s]", ylabel="Linia nad tłem [dB]", xlim=(0, DURATION))
    axes[-1].legend()
    fig.colorbar(heat, ax=axes[:2], label="dBFS/Hz")
    fig.suptitle("Kabina bez obciążenia • zjazd 2100 → 1500 obr/min")
    fig.savefig(out / "zjazd.png", dpi=100)
    plt.close(fig)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output-dir", type=Path, default=ROOT / "artifacts/audio-b097/ab")
    out = parser.parse_args().output_dir
    el = AUDIO / "ElevenLabs"
    manifest_path = el / "el_manifest.json"
    manifest_bytes = manifest_path.read_bytes()
    data = {
        "Nagrania": bank_data("elCabEngine", "EngineBank_el_cab", el / "Clips/engine/cab", json.loads(manifest_bytes)),
        "Synteza": bank_data("cabEngine", "EngineBank_cab", GENERATED / "Clips/engine/cab", None),
    }
    data["Nagrania"][2]["manifest_sha256"] = hashlib.sha256(manifest_bytes).hexdigest()
    data["Synteza"][2]["synthesis_model"] = "UNVERIFIED"  # the imported bank has no model field
    cab_gains = {"Nagrania": EL_CAB_SCALE, "Synteza": 1.0}
    sweeps = {label: render_bank(*bank, cab_gains[label]) for label, bank in data.items()}
    peak = max(float(np.max(np.abs(audio))) for audio in sweeps.values())
    if peak == 0:
        raise ValueError("Both bank renders are silent")
    gain = 0.5 / peak
    out.mkdir(parents=True, exist_ok=True)
    for label, audio in sweeps.items():
        rows = coast_windows(audio)
        wav = f"zjazd_{label.lower()}.wav"
        export = audio * gain
        fade = np.linspace(0, 1, FS // 50)
        export[:len(fade)] *= fade
        export[-len(fade):] *= fade[::-1]
        sf.write(out / wav, export, FS, subtype="PCM_16")
        data[label][2]["cab_gain"] = cab_gains[label]
        data[label][2]["coast"] = {"wav": wav, "rms_dbfs": rms_db(audio), "lufs": lufs(audio, FS),
                                   "line_db_min": min(r["line_db"] for r in rows),
                                   "line_loss_windows": sum(r["line_loss"] for r in rows), "windows": rows}
    result = {"sample_rate": FS, "load": 0.0, "rpm_start": 2100, "rpm_end": 1500,
              "ramp_start_s": RAMP_START, "ramp_end_s": RAMP_END, "duration_s": DURATION,
              "window_s": WINDOW_S, "hop_s": HOP_S, "line_min_db_working_value": LINE_MIN_DB,
              "half_octave_ratio_working_value": HALF_OCTAVE_RATIO,
              "export_gain_db": db(gain), "banks": {label: bank[2] for label, bank in data.items()}}
    (out / "pomiary.json").write_text(json.dumps(result, indent=2, allow_nan=False) + "\n", encoding="utf-8")
    plot_spectra(out, data, sweeps)
    print(out / "pomiary.json")


if __name__ == "__main__":
    main()
