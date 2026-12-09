"""Read-only audit of WAV/OGG assets, including the serialized import policy.

Run from the repo root with the audio dependencies from tools/audio/pyproject.toml.
CSV values describe decoded source files, before Unity import and runtime mixing.
The loudness_window field reports silence for all-zero samples and below_gate for
nonzero signals with no block above the absolute gate. Both have blank lufs_i and delta_lu.
The el_manifest_status field is present, missing, unlisted, or conflict. Repeated
paths list every record location in el_manifest_locations (1-based), even if the
file is missing. Conflicts omit declaration-dependent results. Missing entries
have no audio measurements. Invalid loop or target_lufs declarations are listed
in el_manifest_field_error and suppress results that depend on the invalid field.
Clips that cannot be opened or decoded have a
decode_error flag and audio_decode_error instead of measurements. A WAV with an
integrity error has an invalid_wav flag and wav_integrity_error instead of measurements.
Strict RIFF/WAVE validation checks chunk lengths and complete integer PCM frames.
--strict writes the report and exits 1 for any of these errors, including missing
or repeated EL manifest paths and ambiguous GPS import metadata.
Repeated checked GPS fields are reported in import_check and import_meta_error
alongside the audio measurements. Other import policy mismatches are informational.
Android inherits defaultSettings when its platform override is absent. Vehicle clip
banks are expected to use that inheritance.
For generated surface clips, rms_reference gives the expected path for that perspective.
rms_comparison is compared or missing_reference. If the reference has no measurements,
rms_delta_db is blank.
"""
from __future__ import annotations

import argparse
import csv
import hashlib
import json
import math
import os
import struct
import sys
from collections.abc import Collection
from pathlib import Path

import numpy as np
import soundfile as sf

from el_analyze import db, seam
from pc_capture import NO_INTEGRATED_LOUDNESS, integrated, k_weight, true_peak


ROOT = Path(__file__).resolve().parents[2]
AUDIO = ROOT / "game/Assets/_Project/Audio"
SURFACES = ("tyre_wet", "tyre_concrete", "tyre_gravel", "tyre_cobbles", "tyre_grass")
PCM_BITS = {"PCM_U8": 8, "PCM_S8": 8, "PCM_16": 16, "PCM_24": 24, "PCM_32": 32}
# Little-endian KSDATAFORMAT_SUBTYPE_PCM for WAVE_FORMAT_EXTENSIBLE.
WAV_PCM_SUBFORMAT = bytes.fromhex("01000000 0000 1000 8000 00aa00389b71")
LEVEL_TOLERANCE = 2.0  # WORKING_VALUE, LU or dB from the applicable clip reference
RMS_WINDOW_S = 0.05  # same window as el_analyze.seam


def valid_target_lufs(value: object) -> bool:
    if type(value) not in (int, float):
        return False
    try:
        return math.isfinite(value)
    except OverflowError:
        return False


def el_entries() -> tuple[dict[str, dict], dict[str, list[str]], dict[str, list[tuple[str, str]]]]:
    manifest = json.loads((AUDIO / "ElevenLabs/el_manifest.json").read_text(encoding="utf-8"))
    entries = {}
    locations = {}
    field_errors = {}
    for section in ("clips", "sfx"):
        for position, row in enumerate(manifest[section], start=1):
            path = row["file"]
            location = f"{section}[{position}]"
            locations.setdefault(path, []).append(location)
            if section == "sfx" and "loop" in row and type(row["loop"]) is not bool:
                field_errors.setdefault(path, []).append(("loop", f"{location}.loop: expected a JSON boolean"))
            if "target_lufs" in row and not valid_target_lufs(row["target_lufs"]):
                field_errors.setdefault(path, []).append(
                    ("target_lufs", f"{location}.target_lufs: expected a finite JSON number")
                )
            entries.setdefault(path, dict(row, loop=True) if section == "clips" else row)
    conflicts = {path: records for path, records in locations.items() if len(records) > 1}
    for path in conflicts:
        del entries[path]
    return entries, conflicts, field_errors


def family(path: Path) -> str:
    name = path.stem.removeprefix("el_")
    if path.parts[0] == "Voice":
        return "gps"
    if name.startswith(("engine_", "ebrake_", "idle_clatter", "turbo_")):
        return "engine"
    if name.startswith(("tyre_", "road_roll")):
        return "tyres"
    if name.startswith(("ambient_", "forklift", "bird_", "rain")):
        return "ambient"
    if name.startswith("wiper_"):
        return "wipers"
    return "vehicle_fx"


def sample_settings(
    lines: list[str], indent: int, key: str
) -> tuple[dict[str, str], dict[str, list[str]]] | None:
    header = " " * indent + key + ":"
    if header not in lines:
        return None
    settings = {}
    repeated = {}
    field_indent = " " * (indent + 2)
    for line in lines[lines.index(header) + 1:]:
        if not line or line.lstrip().startswith("#"):
            continue
        if not line.startswith(field_indent):
            break
        if line.startswith(field_indent + " "):
            continue
        field, separator, value = line[len(field_indent):].partition(":")
        if not separator:
            continue
        value = value.strip()
        if field in settings:
            repeated.setdefault(field, [settings[field]]).append(value)
        settings[field] = value
    return settings, repeated


def import_info(path: Path, loop: bool | None, bank: str, *, conflict: bool = False) -> dict:
    meta_path = path.with_name(path.name + ".meta")
    if not meta_path.is_file():
        return {"import_check": "missing_meta"}
    lines = [line.rstrip() for line in meta_path.read_text(encoding="utf-8").splitlines()]
    default, default_repeated = sample_settings(lines, 2, "defaultSettings") or ({}, {})
    pc, pc_repeated = sample_settings(lines, 4, "Standalone") or ({}, {})
    formats = {"ElevenLabs": "1", "Generated": "2", "Voice": "1"}
    vehicle_clip = path.relative_to(AUDIO).parts[1:2] == ("Clips",)
    gps_clip = path.relative_to(AUDIO).parts[:2] == ("Voice", "Gps")
    expected_bank = (vehicle_clip and bank in ("ElevenLabs", "Generated")) or gps_clip
    result = "manifest_conflict" if conflict else "policy_unknown"
    import_errors = []
    if expected_bank and loop is not None:
        android_override = sample_settings(lines, 4, "Android")
        android, android_repeated = (default, default_repeated) if android_override is None else android_override
        android_section = "defaultSettings" if android_override is None else "Android"
        expected_shared = {"sampleRateSetting": "0", "preloadAudioData": "1"}
        expected_android = {
            **expected_shared,
            "loadType": "1" if loop else "0",
            "compressionFormat": "2" if loop else formats[bank],
        }
        if not loop and bank in ("ElevenLabs", "Voice"):
            expected_android["quality"] = "0.7" if bank == "ElevenLabs" else "0.6"
        expected_pc = {**expected_shared, "loadType": "0", "compressionFormat": "0", "quality": "1"}
        mismatches = []
        for label, section, actual, repeated, expected in (
            ("Android", android_section, android, android_repeated, expected_android),
            ("pc", "Standalone", pc, pc_repeated, expected_pc),
        ):
            for field, value in expected.items():
                if gps_clip and field in repeated:
                    values = ", ".join(repeated[field])
                    import_errors.append(f"{meta_path.relative_to(ROOT).as_posix()}: {section}.{field} repeated: {values}")
                    del actual[field]
                elif actual.get(field) != value:
                    mismatches.append(f"{label}.{field}={actual.get(field, 'missing')} (expected {value})")
        if vehicle_clip and android_override is not None:
            mismatches.append("Android override present (expected inheritance from defaultSettings)")
        for field, value in (("forceToMono", "1"), ("loadInBackground", "0")):
            if f"  {field}: {value}" not in lines:
                mismatches.append(f"{field} (expected {value})")
        result = " | ".join(import_errors + mismatches) or "ok"
    info = {
        "import_check": result,
        "default_load_type": default.get("loadType"),
        "default_format": default.get("compressionFormat"),
        "pc_load_type": pc.get("loadType"),
        "pc_format": pc.get("compressionFormat"),
    }
    if import_errors:
        info["import_meta_error"] = " | ".join(import_errors)
    return info


def wav_integrity_error(path: Path) -> str | None:
    with path.open("rb") as stream:
        header = stream.read(12)
        if len(header) < 12:
            if b"RIFF".startswith(header) or (
                header.startswith(b"RIFF") and b"WAVE".startswith(header[8:])
            ):
                return f"RIFF/WAVE header requires 12 bytes, found {len(header)} bytes"
            return None
        if header[:4] != b"RIFF" or header[8:] != b"WAVE":
            return None

        file_size = os.fstat(stream.fileno()).st_size
        riff_end = struct.unpack_from("<I", header, 4)[0] + 8
        errors = []
        if riff_end > file_size:
            errors.append(f"RIFF declares {riff_end} bytes including its header, file has {file_size} bytes")

        # Walk chunk headers and read only the fixed portion of the format chunk.
        # Odd-sized chunks are followed by a pad byte outside their declared size.
        chunk_offset = 12
        riff_available = min(riff_end, file_size)
        pcm_frame_size = None
        while chunk_offset + 8 <= riff_available:
            stream.seek(chunk_offset)
            chunk_id, size = struct.unpack("<4sI", stream.read(8))
            payload = chunk_offset + 8
            available = riff_available - payload
            if size > available:
                label = chunk_id.decode("ascii", errors="backslashreplace")
                errors.append(f"{label} chunk declares {size} bytes, {available} bytes available in RIFF")
                break
            if chunk_id == b"fmt " and size >= 16:
                fmt = stream.read(min(size, 40))
                format_tag, channels, _, _, block_align, bits = struct.unpack_from("<HHIIHH", fmt)
                if format_tag == 1 or (format_tag == 0xFFFE and fmt[24:40] == WAV_PCM_SUBFORMAT):
                    # In extensible PCM, wBitsPerSample is the container width.
                    expected_size = channels * ((bits + 7) // 8)
                    if not expected_size or block_align != expected_size:
                        errors.append(
                            f"fmt chunk declares a PCM frame size of {block_align} bytes, "
                            f"expected {expected_size} bytes for {channels} channels at {bits} bits"
                        )
                    else:
                        pcm_frame_size = expected_size
            elif chunk_id == b"data":
                if pcm_frame_size and size % pcm_frame_size:
                    errors.append(
                        f"data chunk declares {size} bytes, not a multiple of PCM frame size {pcm_frame_size} bytes"
                    )
                break
            chunk_offset = payload + size + size % 2
        else:
            if not errors:
                errors.append("RIFF/WAVE has no complete data chunk header")
        return " | ".join(errors) if errors else None


class ClipReadError(Exception):
    label = "Audio decode error"
    flag = "decode_error"
    field = "audio_decode_error"


class WavIntegrityError(ClipReadError):
    label = "WAV integrity error"
    flag = "invalid_wav"
    field = "wav_integrity_error"


def read_clip(path: Path, strict: bool):
    try:
        if strict and path.suffix.lower() == ".wav":
            error = wav_integrity_error(path)
            if error:
                raise WavIntegrityError(error)
        info = sf.info(path)
        samples, rate = sf.read(path, always_2d=True)
        with path.open("rb") as stream:
            sha256 = hashlib.file_digest(stream, "sha256").hexdigest()
    except OSError as error:
        raise ClipReadError(error.strerror or str(error)) from error
    except sf.LibsndfileError as error:
        raise ClipReadError(error.error_string) from error
    except sf.SoundFileError as error:
        raise ClipReadError(str(error)) from error
    if not len(samples) or not np.isfinite(samples).all() or samples.shape[1] > 2:
        raise ClipReadError("expected nonempty finite mono/stereo audio")
    return info, samples, rate, sha256


def audit(
    path: Path, manifest: dict, conflict: bool = False, *,
    invalid_fields: Collection[str] = (), strict: bool = False,
) -> dict:
    rel = path.relative_to(AUDIO)
    name = rel.stem
    bank = rel.parts[0]
    group = family(rel)
    manifest_path = path.relative_to(ROOT).as_posix()
    entry = manifest.get(manifest_path, {})
    loop = None if conflict or "loop" in invalid_fields else entry.get(
        "loop", name.endswith("_loop") or rel.parts[2:3] in (("engine",), ("ebrake",))
    )
    cab = "cab" in name.split("_")
    info, samples, rate, sha256 = read_clip(path, strict)
    frames, channels = samples.shape
    peak = np.abs(samples).max()
    bits = PCM_BITS.get(info.subtype)
    rail = 1 - 2 ** (1 - bits) if bits else 1
    rails = np.count_nonzero((samples >= rail) | (samples <= -1))
    tp = db(max(peak, true_peak(samples)))
    dc = samples.mean(axis=0)
    max_dc = db(np.abs(dc).max())
    measured_loudness = integrated(k_weight(samples, rate), rate)
    if measured_loudness == NO_INTEGRATED_LOUDNESS:
        loudness = None
        loudness_window = "silence" if peak == 0 else "below_gate"
    else:
        loudness = measured_loudness
        loudness_window = "short_estimate" if frames < 0.4 * rate else "400ms"
    flags = ["el_manifest_conflict"] if conflict else []
    if rails:
        flags.append("sample_at_full_scale")
    if tp >= 0:
        flags.append("true_peak_at_or_above_0")
    if max_dc >= -50:  # WORKING_VALUE, review threshold
        flags.append("dc_review")
    target, source = entry.get("target_lufs"), ""
    peak_limit = None
    if group == "gps":
        target, source, peak_limit = -16.0, "ADR 0328 (WORKING_VALUE)", -1.0
    elif name.removeprefix("el_").startswith(("tyre_squeal_", "tyre_scrub_")):
        target = (-16 if "squeal" in name else -18) - (4 if cab else 0)
        source = "ADR 0145"
    elif bank == "ElevenLabs":
        source = ("manifest EL / ADR 0137" if rel.parts[2:3] in (("engine",), ("ebrake",))
                  else "manifest EL / ADR 0142") if target is not None else ""
    if "target_lufs" in invalid_fields:
        target, source = None, ""
    if bank == "ElevenLabs":
        peak_limit = -1.0 if rel.parts[2:3] in (("engine",), ("ebrake",)) else -1.5
    if peak_limit is not None and db(peak) > peak_limit + 0.01:
        flags.append("sample_peak_over_reference")
    delta = loudness - target if loudness is not None and target is not None else None
    if delta is not None and abs(delta) > LEVEL_TOLERANCE:
        flags.append("lufs_high" if delta > 0 else "lufs_low")
    row = {
        "path": rel.as_posix(), "bank": bank, "family": group, "perspective": "cab" if cab else "ext" if group != "gps" else "ui",
        "playback": None if loop is None else "loop" if loop else "cycle_one_shot" if group == "wipers" else "one_shot",
        "format": info.subtype, "rate_hz": rate, "channels": channels, "frames": frames, "duration_s": frames / rate,
        "lufs_i": loudness, "loudness_window": loudness_window,
        "target_lufs": target, "target_source": source, "delta_lu": delta,
        "sample_peak_dbfs": db(peak), "sample_peak_limit_dbfs": peak_limit, "true_peak_dbtp": tp,
        "samples_at_full_scale": int(rails),
        "dc_per_channel_fs": ";".join(f"{value:+.9f}" for value in dc), "dc_max_dbfs": max_dc,
        "rms_dbfs": db(np.sqrt(np.mean(samples ** 2))),
        "sha256": sha256,
        **import_info(path, loop, bank, conflict=conflict),
        "flags": flags,
        "el_manifest_status": "conflict" if conflict else "present" if manifest_path in manifest else "unlisted",
    }
    if loop or group == "wipers":
        n = max(1, min(frames, round(RMS_WINDOW_S * rate)))
        head, tail = [db(np.sqrt(np.mean(edge ** 2))) for edge in (samples[:n], samples[-n:])]
        row.update(rms_window_ms=1000 * n / rate, rms_head_dbfs=head, rms_tail_dbfs=tail, rms_head_minus_tail_db=head - tail)
    if loop and rate > 8000 and frames >= max(32, rate // 20):
        seams = [seam(channel, rate) for channel in samples.T]
        jump = float(np.abs(samples[0] - samples[-1]).max())
        ratio = max(s["seam_jump_ratio"] for s in seams)
        hf = max(s["seam_hf_spike_db"] for s in seams)
        row.update(seam_jump_fs=jump, seam_jump_dbfs=db(jump), seam_jump_ratio=ratio, seam_hf_spike_db=hf)
        if ratio >= 1 or hf >= 6:  # ADR 0138 / 0142
            flags.append("loop_seam_review")
        if abs(head - tail) >= 3:  # WORKING_VALUE, may be intentional modulation
            flags.append("loop_rms_step_review")
    elif loop:
        flags.append("loop_seam_unverified")
    if group == "wipers":
        row.update(start_sample_dbfs=db(np.abs(samples[0]).max()), end_sample_dbfs=db(np.abs(samples[-1]).max()))
    return row


def compare_surfaces(rows: list[dict]) -> None:
    by_path = {row["path"]: row for row in rows}
    for row in rows:
        path = Path(row["path"])
        if row["bank"] != "Generated" or not path.stem.startswith(SURFACES):
            continue
        reference_stem = "road_roll_cab_loop" if row["perspective"] == "cab" else "road_roll_loop"
        reference = path.with_name(reference_stem + path.suffix).as_posix()
        row["rms_reference"] = reference
        if reference not in by_path:
            row.update(rms_comparison="missing_reference", rms_delta_db=None)
            row["flags"].append("surface_rms_missing_reference")
            continue
        delta = row["rms_dbfs"] - by_path[reference]["rms_dbfs"]
        row.update(rms_comparison="compared", rms_delta_db=delta)
        if abs(delta) > LEVEL_TOLERANCE:
            row["flags"].append("surface_rms_high" if delta > 0 else "surface_rms_low")


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", required=True, type=Path)
    parser.add_argument("--strict", action="store_true",
                        help="exit 1 for EL manifest, audio decode, RIFF/WAVE integrity, or ambiguous GPS import "
                             "metadata errors after writing the CSV")
    args = parser.parse_args()
    paths = sorted(p for p in AUDIO.rglob("*") if p.is_file() and p.suffix.lower() in (".wav", ".ogg"))
    entries, conflicts, field_errors = el_entries()
    conflict_locations = {path: ", ".join(records) for path, records in sorted(conflicts.items())}
    for path, records in conflict_locations.items():
        print(f"EL manifest conflict: {path} (1-based records: {records})", file=sys.stderr)
    field_diagnostics = {}
    for path, errors in sorted(field_errors.items()):
        diagnostics = [f"{path}: {message}" for _, message in errors]
        for diagnostic in diagnostics:
            print(f"EL manifest field error: {diagnostic}", file=sys.stderr)
        field_diagnostics[path] = " | ".join(diagnostics)
    path_keys = {path.relative_to(ROOT).as_posix(): path for path in paths}
    rows = []
    measured_rows = []
    import_errors = False
    for key, path in path_keys.items():
        conflict = key in conflicts
        invalid_fields = {field for field, _ in field_errors.get(key, ())}
        try:
            row = audit(path, entries, conflict=conflict, invalid_fields=invalid_fields, strict=args.strict)
        except ClipReadError as error:
            rel = path.relative_to(AUDIO)
            print(f"{error.label}: {key}: {error}", file=sys.stderr)
            row = {
                "path": rel.as_posix(), "bank": rel.parts[0], "playback": None,
                "flags": [error.flag],
                "el_manifest_status": "conflict" if conflict else "present" if key in entries else "unlisted",
                error.field: str(error),
            }
            if conflict:
                row["flags"].append("el_manifest_conflict")
        else:
            measured_rows.append(row)
            if error := row.get("import_meta_error"):
                print(f"GPS import metadata error: {error}", file=sys.stderr)
                import_errors = True
        if conflict:
            row["el_manifest_locations"] = conflict_locations[key]
        rows.append(row)
    required = entries.keys() | conflicts.keys()
    missing = sorted(required - path_keys.keys())
    if not rows and not missing:
        parser.error(f"No clips found in {AUDIO}")
    compare_surfaces(measured_rows)
    counts = {key: sum(row["playback"] == key for row in measured_rows) for key in ("loop", "cycle_one_shot", "one_shot")}
    audio_root = AUDIO.relative_to(ROOT)
    for path in missing:
        row = {
            "path": Path(path).relative_to(audio_root).as_posix(),
            "bank": "ElevenLabs",
            "flags": ["missing_el_manifest_file"],
            "el_manifest_status": "missing",
        }
        if path in conflicts:
            row["flags"].append("el_manifest_conflict")
            row["el_manifest_locations"] = conflict_locations[path]
        rows.append(row)
    for row in rows:
        key = (audio_root / row["path"]).as_posix()
        if key in field_diagnostics:
            row["flags"].append("el_manifest_field_error")
            row["el_manifest_field_error"] = field_diagnostics[key]
    fields = list(dict.fromkeys(key for row in rows for key in row))
    args.output.parent.mkdir(parents=True, exist_ok=True)
    with args.output.open("w", encoding="utf-8-sig", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=fields)
        writer.writeheader()
        for row in rows:
            row["flags"] = ";".join(row["flags"])
            writer.writerow({key: f"{value:.6f}" if isinstance(value, (float, np.floating)) else value
                             for key, value in row.items()})
    print(f"{len(paths)} clips: {counts}; {args.output}")
    coverage = f"EL manifest: {len(required) - len(missing)}/{len(required)} present, {len(missing)} missing"
    print(f"{coverage}, {len(conflicts)} conflicting paths" if conflicts else coverage)
    if args.strict and (missing or conflicts or field_errors or import_errors or len(measured_rows) != len(paths)):
        raise SystemExit(1)


if __name__ == "__main__":
    main()
