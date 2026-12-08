"""Correct PCM16 WAV one-shots above -1 dBTP using a fresh clip_audit.py CSV."""
from __future__ import annotations

import argparse
import csv
import hashlib
import io
import json
import shutil
import sys
from contextlib import ExitStack
from pathlib import Path
from tempfile import mkdtemp

import numpy as np
import soundfile as sf
from scipy.ndimage import minimum_filter1d, uniform_filter1d
from scipy.signal import resample_poly

from clip_audit import AUDIO, db, integrated, k_weight, true_peak


CEILING_DBTP = -1.0
PROCESS_DBTP = -1.10  # Margin for PCM quantization and differences between interpolators.
GPS_MIN_LUFS = -16.5  # ADR 0328 target minus 0.5 LU.
GPS_REPAIR_LUFS = -16.45  # Small margin above the lower bound for existing quiet clips.
GPS_MAX_TRIM_DB = 0.15
LOOKAHEAD_S = 0.003
RELEASE_S = 0.030


def amplitude(db_value: float) -> float:
    return 10 ** (db_value / 20)


def measure_peaks(samples: np.ndarray) -> tuple[float, float]:
    peak_4x = db(max(np.abs(samples).max(), true_peak(samples)))
    peak_16x = db(np.abs(resample_poly(samples, 16, 1, axis=0)).max())
    return peak_4x, peak_16x


def lookahead_gain(oversampled: np.ndarray, rate: int, ceiling: float) -> np.ndarray:
    # Each group covers the interval from one source sample to the next.
    peaks = np.abs(oversampled).reshape(-1, 16, oversampled.shape[1]).max(axis=(1, 2))
    required = ceiling / np.maximum(ceiling, peaks)
    lookahead = round(LOOKAHEAD_S * rate)
    envelope = minimum_filter1d(required, size=2 * lookahead + 1, mode="nearest")
    release = np.exp(-1 / (RELEASE_S * rate))
    previous = 1.0
    for i, needed in enumerate(envelope):
        previous = min(needed, 1 - (1 - previous) * release)
        envelope[i] = previous
    # The minimum filter holds attenuation across the peak while this smooths the onset.
    return uniform_filter1d(envelope, size=lookahead, mode="nearest")


def apply_ceiling(samples: np.ndarray, rate: int, gps: bool) -> tuple[np.ndarray, str, float]:
    oversampled = resample_poly(samples, 16, 1, axis=0)
    before = max(float(np.abs(samples).max()), true_peak(samples), float(np.abs(oversampled).max()))
    ceiling = amplitude(PROCESS_DBTP)
    trim = ceiling / before
    loudness = integrated(k_weight(samples, rate), rate)
    gain, method = np.full(len(samples), trim), "gain"
    if gps and (db(trim) < -GPS_MAX_TRIM_DB or loudness + db(trim) < GPS_MIN_LUFS):
        gain, method = lookahead_gain(oversampled, rate, ceiling), "lookahead"
    corrected = samples * gain[:, None]
    # Gain modulation may move a reconstructed peak. Check the result and trim any residual.
    peak = max(true_peak(corrected), float(np.abs(resample_poly(corrected, 16, 1, axis=0)).max()))
    trim = min(1.0, ceiling / peak)
    pcm = np.rint(corrected * trim * 32768).astype("<i2")
    return pcm, method, -db(gain.min() * trim)


def correct(samples: np.ndarray, rate: int, gps: bool) -> tuple[np.ndarray, dict]:
    input_gain_db = 0.0
    for _ in range(4):
        pcm, method, attenuation = apply_ceiling(samples * amplitude(input_gain_db), rate, gps)
        decoded = pcm.astype(np.float64) / 32768
        final_lufs = integrated(k_weight(decoded, rate), rate)
        if not gps or final_lufs >= GPS_MIN_LUFS:
            break
        input_gain_db += GPS_REPAIR_LUFS - final_lufs
    else:
        raise ValueError(f"GPS loudness below target range: {final_lufs:.4f} LUFS")
    sample_peak = db(np.abs(decoded).max())
    peak_4x, peak_16x = measure_peaks(decoded)
    if max(peak_4x, peak_16x) > CEILING_DBTP:
        raise ValueError(f"PCM verification failed: {peak_4x:.4f}/{peak_16x:.4f} dBTP, {final_lufs:.4f} LUFS")
    return pcm, {
        "method": method, "input_gain_db": input_gain_db, "max_attenuation_db": attenuation,
        "lufs_i": final_lufs, "sample_peak_dbfs": sample_peak,
        "true_peak_dbtp": peak_4x, "true_peak_16x_dbtp": peak_16x,
    }


def publish_corrections(audio: Path, pending: dict[Path, bytes]) -> None:
    staging = Path(mkdtemp(prefix=".clip-peaks-", dir=audio))
    retain_backups = False
    try:
        pairs = []
        for index, (target, contents) in enumerate(pending.items()):
            entry = staging / str(index)
            source = entry / target.name
            backup = entry / "original"
            try:
                # Honor write restrictions even on filesystems that allow replacing a read-only file.
                with target.open("r+b"):
                    pass
                entry.mkdir()
                source.write_bytes(contents)
                shutil.copymode(target, source)
                shutil.copy2(target, backup)
            except OSError as exc:
                raise OSError(f"{target}: cannot prepare correction: {exc}") from exc
            pairs.append((source, target, backup))

        replaced = []
        try:
            for source, target, backup in pairs:
                source.replace(target)
                replaced.append((target, backup))
        except OSError as exc:
            failed_target = target
            rollback_errors = []
            for target, backup in reversed(replaced):
                try:
                    backup.replace(target)
                except OSError as error:
                    rollback_errors.append(f"{target}: {error} (backup: {backup})")
            message = f"{failed_target}: cannot replace with correction: {exc}"
            if rollback_errors:
                retain_backups = True
                message += "\nCannot restore original files:\n" + "\n".join(rollback_errors)
            raise OSError(message) from exc
    finally:
        if not retain_backups:
            shutil.rmtree(staging)


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("audit_csv", type=Path)
    args = parser.parse_args()
    try:
        with ExitStack() as cleanup:
            correct_audit(args.audit_csv, parser, cleanup)
    except OSError as exc:
        print(f"Peak correction: {exc}", file=sys.stderr)
        return 1
    return 0


def correct_audit(audit_csv: Path, parser: argparse.ArgumentParser, cleanup: ExitStack) -> None:
    audio = AUDIO.resolve()
    manifest_path = audio / "Voice/gps_manifest.json"
    gps_records = None
    targets = {}
    with audit_csv.open(encoding="utf-8-sig", newline="") as stream:
        for row in csv.DictReader(stream):
            if row.get("el_manifest_status") == "missing" or row["playback"] != "one_shot":
                continue
            if Path(row["path"]).suffix.lower() != ".wav" or row.get("format", "PCM_16") != "PCM_16":
                continue
            path = (audio / row["path"]).resolve()
            if not path.is_relative_to(audio):
                raise ValueError(f"{row['path']}: expected a one-shot inside the audio asset directory")
            if gps_records is None:
                # Serialize with gps/process_pack.py before reading any bank data.
                lock = manifest_path.parent / ".gps-pack-publishing"
                lock.mkdir()
                cleanup.callback(lock.rmdir)
                manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
                gps_records = {(manifest_path.parent / clip["file"]).resolve(): clip for clip in manifest["clips"]}
            gps_record = gps_records.get(path)
            audit_family = row.get("family")
            if (audit_family == "gps") != (gps_record is not None):
                bank_family = "gps" if gps_record is not None else "non-gps (no GPS manifest record)"
                parser.error(f"{row['path']!r}: audit family={audit_family!r} conflicts with manifest family={bank_family}")
            original = path.read_bytes()
            if hashlib.sha256(original).hexdigest() != row["sha256"]:
                raise ValueError(f"{path}: clip differs from input audit")
            with sf.SoundFile(io.BytesIO(original)) as wav:
                if (wav.format, wav.subtype) != ("WAV", "PCM_16"):
                    raise ValueError(f"{path}: expected a PCM16 WAV")
                samples, rate = wav.read(always_2d=True), wav.samplerate
            if max(measure_peaks(samples)) <= CEILING_DBTP:
                continue
            if path in targets:
                first_row, *_ = targets[path]
                parser.error(f"duplicate correction target: {row['path']!r} matches {first_row['path']!r}")
            targets[path] = row, original, samples, rate, gps_record
    if not targets:
        print("No clips above -1 dBTP")
        return

    pending = {}
    summaries = []
    manifest_updated = False
    for path, (row, original, samples, rate, gps_record) in targets.items():
        if original[36:40] != b"data" or len(original) != 44 + 2 * samples.size:
            raise ValueError(f"{path}: expected a 44-byte PCM16 WAV header with no extra chunks")
        pcm, metrics = correct(samples, rate, gps_record is not None)
        corrected = original[:44] + pcm.tobytes()
        pending[path] = corrected
        summaries.append({"path": row["path"], **metrics})
        if gps_record is not None:
            gps_record.update(
                sha256=hashlib.sha256(corrected).hexdigest(),
                lufs=round(metrics["lufs_i"], 2),
                peak_dbfs=round(metrics["sample_peak_dbfs"], 2),
                true_peak_dbtp=round(metrics["true_peak_dbtp"], 4),
            )
            manifest_updated = True
    if manifest_updated:
        # Publish the manifest only after every corrected WAV is in place.
        pending[manifest_path] = (json.dumps(manifest, ensure_ascii=False, indent=1) + "\n").encode("utf-8")
    publish_corrections(audio, pending)
    writer = csv.DictWriter(sys.stdout, fieldnames=list(summaries[0]), lineterminator="\n")
    writer.writeheader()
    writer.writerows(summaries)


if __name__ == "__main__":
    sys.exit(main())
