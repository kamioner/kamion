"""D92 / ADR 0313: cab loudness calibration from Windows player captures.

The player records the listener mix after the cab bus gain (``-audio_capture``, ADR 0286; ``CabinBusFilter``, ADR 0313).
This script measures a capture segment (BS.1770-4 via ``pc_capture.measure``), cross-checks it with ffmpeg's ``ebur128``
filter when ffmpeg is on PATH, and prints the gain that puts the segment on the target:

    uv run python lufs_calibrate.py <capture.wav> --seg drive:8:62 --current-db 0 [--target -18] [--out dir --label x]

Within the LUFS tolerance, keep the current gain and check the measured true peak against the ceiling (-1 dBTP).
Outside the tolerance, round the proposed gain to 0.01 dB and predict true peak using that gain.
Both checks use the measured true peak at full precision.
The concatenated programme must cover at least one 400 ms integrated loudness block.
If no block clears the absolute loudness gate, exit 2 without a gain plan or report.
Exit 0 = current level and peak accepted, 1 = adjustment within the gain range and peak ceiling,
2 = no measurable integrated loudness, peak above the ceiling, gain out of range, or invalid arguments.
"""
from __future__ import annotations

import argparse
import json
import math
import re
import shutil
import subprocess
from pathlib import Path
from tempfile import TemporaryDirectory

import numpy as np
import soundfile as sf

import pc_capture

GAIN_RANGE_DB = (-12.0, 12.0)  # CabinLoudness.MinGainDb / MaxGainDb


def ffmpeg_ebur128(wav: Path, first: int, stop: int) -> dict | None:
    """Integrated loudness / true peak of frames [first, stop) by ffmpeg ebur128, or None."""
    exe = shutil.which("ffmpeg")
    if exe is None:
        return None
    cmd = [exe, "-hide_banner", "-nostats", "-i", str(wav), "-af",
           f"atrim=start_sample={first}:end_sample={stop},ebur128=peak=true:framelog=quiet", "-f", "null", "-"]
    out = subprocess.run(cmd, capture_output=True, text=True, check=False).stderr
    summary = out[out.rfind("Summary:"):] if "Summary:" in out else out
    i = re.search(r"I:\s+(-?[\d.]+) LUFS", summary)
    lra = re.search(r"LRA:\s+(-?[\d.]+) LU", summary)
    tp = re.search(r"Peak:\s+(-?[\d.inf]+) dBFS", summary)
    if i is None:
        return None
    return {"lufs_integrated": float(i.group(1)), "lra_lu": float(lra.group(1)) if lra else None,
            "true_peak_dbtp": float(tp.group(1)) if tp and tp.group(1) not in ("-inf", "inf") else None,
            "log_tail": summary.strip().splitlines()[-12:]}


def plan(measured_i: float, measured_tp: float, current_db: float, target: float, tol: float, ceiling: float) -> dict:
    """Pure decision (unit-tested): new gain, predicted level / true peak, verdict code."""
    requested_delta = target - measured_i
    if abs(requested_delta) <= tol:
        new_db = current_db
        code = 0
    else:
        new_db = round(current_db + requested_delta, 2)
        code = 1 if GAIN_RANGE_DB[0] <= new_db <= GAIN_RANGE_DB[1] else 2
    delta = new_db - current_db
    predicted_tp = measured_tp + delta
    if not predicted_tp <= ceiling:
        code = 2
    return {"delta_db": delta, "new_gain_db": new_db, "predicted_lufs": round(measured_i + delta, 2),
            "predicted_true_peak_dbtp": predicted_tp, "code": code}


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("wav", type=Path, nargs="+", help="one or more captures; several = one programme (concatenated)")
    ap.add_argument("--seg", required=True, help="name:t0:t1 (seconds, entirely inside each WAV)")
    min_gain, max_gain = GAIN_RANGE_DB
    gain_range = f"[{min_gain:g}, {max_gain:+g}]"
    ap.add_argument("--current-db", type=float, required=True, metavar=gain_range,
                    help="cab bus gain in dB the captures were made with")
    ap.add_argument("--target", type=float, default=-18.0)
    ap.add_argument("--tol", type=float, default=1.0)
    ap.add_argument("--ceiling", type=float, default=-1.0)
    ap.add_argument("--out", type=Path)
    ap.add_argument("--label", default="calib")
    a = ap.parse_args()
    if not min_gain <= a.current_db <= max_gain:
        ap.error(f"--current-db must be finite and in {gain_range} dB")
    if not math.isfinite(a.target):
        ap.error("--target must be finite")
    if not math.isfinite(a.tol) or a.tol < 0:
        ap.error("--tol must be finite and non-negative")
    if not math.isfinite(a.ceiling):
        ap.error("--ceiling must be finite")
    try:
        segment = pc_capture.parse_segment(a.seg)
    except ValueError as exc:
        ap.error(str(exc))
    name, t0, t1 = segment
    parts, fs = [], None
    for w in a.wav:
        x, r = sf.read(w, always_2d=True, dtype="float64")
        try:
            first, stop = pc_capture.segment_frames(segment, w, len(x), r)
        except ValueError as exc:
            ap.error(str(exc))
        if fs is not None and r != fs:
            raise SystemExit(f"rate mismatch: {w}")
        fs = r
        parts.append(x[first:stop])
    programme_frames = sum(len(part) for part in parts)
    block_seconds = pc_capture.INTEGRATED_BLOCK_SECONDS
    minimum_frames = math.ceil(block_seconds * fs)
    if programme_frames < minimum_frames:
        ap.error(f"programme has {programme_frames} frames ({programme_frames / fs * 1000:.6f} ms) at {fs} Hz, "
                 f"requires at least {minimum_frames} frames ({block_seconds * 1000:g} ms minimum)")
    seg = np.concatenate(parts)
    m = pc_capture.measure(seg, fs, round_true_peak=False)
    if m["lufs_integrated"] == pc_capture.NO_INTEGRATED_LOUDNESS:
        ap.error("programme has no measurable integrated loudness: no block clears the absolute loudness gate")
    if len(a.wav) == 1:
        ff = ffmpeg_ebur128(a.wav[0], first, stop)
    else:
        with TemporaryDirectory(prefix="lufs-calibrate-") as workdir:
            wav = Path(workdir) / "programme.wav"
            sf.write(wav, seg.astype(np.float32), fs, subtype="FLOAT")
            ff = ffmpeg_ebur128(wav, 0, len(seg))
    p = plan(m["lufs_integrated"], m["true_peak_dbtp"], a.current_db, a.target, a.tol, a.ceiling)
    rep = {"files": [str(w) for w in a.wav], "segment": {"name": name, "t0": t0, "t1": t1},
           "current_gain_db": a.current_db, "target_lufs": a.target, "tolerance_lu": a.tol, "ceiling_dbtp": a.ceiling,
           "bs1770": m, "ffmpeg_ebur128": ff, "plan": p}
    if a.out:
        a.out.mkdir(parents=True, exist_ok=True)
        (a.out / f"{a.label}_calib.json").write_text(json.dumps(rep, indent=2), encoding="utf-8")
    print(json.dumps({k: rep[k] for k in ("segment", "current_gain_db", "plan")}, indent=2))
    print(f"BS.1770 I={m['lufs_integrated']} LUFS TP={m['true_peak_dbtp']} dBTP LRA={m['lra_lu']} | ffmpeg "
          f"I={ff['lufs_integrated'] if ff else 'n/a'} TP={ff['true_peak_dbtp'] if ff else 'n/a'}")
    return p["code"]


if __name__ == "__main__":
    raise SystemExit(main())
