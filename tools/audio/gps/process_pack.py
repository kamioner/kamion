"""GPS voice pack processing (ADR 0328): ElevenLabs takes -> one normalised WAV per sentence + manifest + demo sentences.

    uv run --project tools/audio python tools/audio/gps/process_pack.py [--raw <dir>] [--demo <dir>] [--only BLOCK [BLOCK ...]]

Input: art-source/audio/elevenlabs/gps/raw (gitignored; files "<take> (n).mp3" as downloaded from the owner's ElevenLabs
account). Batch takes are split per sentence (split_take.py), the sentence count must match pack.py. Clips whose batch take
was rejected (speech rate check) come from the single-sentence takes in TAKE_OVERRIDES.
Output: game/Assets/_Project/Audio/Voice/Gps/GPS_Bxx_ii.wav (44.1 kHz mono PCM16) and
game/Assets/_Project/Audio/Voice/gps_manifest.json (read by Game.Editor.Audio.GpsVoiceImporter). Loudness: every clip at TARGET_LUFS (BS.1770 integrated, own
implementation in voice_qa.py); plosive peaks above PEAK_CEIL_DBFS go through a 3 ms look-ahead limiter (gain reduction per clip in the manifest).
"""
from __future__ import annotations

import argparse
import datetime as dt
import hashlib
import json
import shutil
import sys
from collections import Counter
from pathlib import Path
from subprocess import CalledProcessError
from tempfile import TemporaryDirectory

import numpy as np
import soundfile as sf

sys.path.insert(0, str(Path(__file__).parent))
from pack import PACK, key  # noqa: E402
from split_take import cut, speech_segments  # noqa: E402
from voice_qa import ABSOLUTE_GATE_LUFS, SR, _gated_lufs, decode, integrated_lufs  # noqa: E402

REPO = Path(__file__).resolve().parents[3]
MAIN_RAW = Path(r"C:\Users\matma\Documents\Claude\kamion\art-source\audio\elevenlabs\gps\raw")
OUT_DIR = REPO / "game/Assets/_Project/Audio/Voice/Gps"
MANIFEST = REPO / "game/Assets/_Project/Audio/Voice/gps_manifest.json"

TARGET_LUFS = -16.0      # docs/08 (mobile) + prompt pack; WORKING_VALUE
PEAK_CEIL_DBFS = -1.0
MAX_LIMIT_DB = 6.0       # largest allowed limiter gain reduction on a transient; WORKING_VALUE
MAX_SYL_PER_S = 8.0      # above = words swallowed by the TTS (batch B12 #1..#8 hit 9-11 syl/s); WORKING_VALUE

VOICE = {"name": "Kamion GPS", "voice_id": "QsH1g7itRvwZbnuW1zc5", "design_model": "eleven_multilingual_ttv_v2",
         "design_seed": 2411, "design_preview": 2, "tts_model": "eleven_multilingual_v2",
         "settings": "service defaults of the voice (the MCP connector exposes no stability/similarity controls)",
         "plan": "ElevenLabs Pro (ElevenCreative Pro, owner's account, commercial use)", "date": "2026-11-23"}

# batch take per block: (raw file, ElevenLabs generation id)
TAKES = {
    1: ("GPS_B01 (1).mp3", "xh6Sg3G7mZvaQCtcP4gs"), 2: ("GPS_B02 (1).mp3", "kGbzmAlbEXxMkKhwo1eO"),
    3: ("GPS_B03 (1).mp3", "8jv7dsXCXh3vwaEPCeMI"), 4: ("GPS_B04 (1).mp3", "jAZC8Pg127Wv8QCGlsWN"),
    5: ("GPS_B05 (1).mp3", "Cb19J1KXRJJH2zW5RIV2"), 6: ("GPS_B06 (1).mp3", "u2vjao4dVlJfPq7V12t5"),
    7: ("GPS_B07 (1).mp3", "Q2Kreg6FMxxn0Hd4lVUJ"), 8: ("GPS_B08 (1).mp3", "kHzyjLtz4FRkHjtPXHyV"),
    9: ("GPS_B09 (1).mp3", "k6nX1hKAiunOidcuEES1"), 10: ("GPS_B10 (1).mp3", "LvbM98sP8uh9j8nozaKM"),
    12: ("GPS_B12 (1).mp3", "UQOAHECIfCe554e0GgjB"), 13: ("GPS_B13 (1).mp3", "DyOqtPlLPRDam1KaVm8o"),
    14: ("GPS_B14 (1).mp3", "QDCSu0gfHkvuQ0I3WCc3"),
}
# clip key -> (raw file, generation id, segment index in that take (0-based), number of sentences in the take)
TAKE_OVERRIDES = {
    "GPS_B12_01": ("GPS_TEST (1).mp3", "OnygSV0bnXZCTbE5YxLy", 3, 4),
    "GPS_B12_02": ("GPS_B12_02 (2).mp3", "b75LCRJ4KnIGVALhB6as", 0, 1),
    "GPS_B12_03": ("GPS_B12_03 (2).mp3", "F3uCGWuQneWXaMri4M2D", 0, 1),
    "GPS_B12_04": ("GPS_B12_04 (2).mp3", "WaCtEyxyp4B10WYHTb9s", 0, 1),
    "GPS_B12_05": ("GPS_B12_05 (2).mp3", "wtU7UtlGoqmPcedhB3pj", 0, 1),
    "GPS_B12_06": ("GPS_B12_06 (2).mp3", "d1WL2wC6U0SWXOKkAIkC", 0, 1),
    "GPS_B12_07": ("GPS_B12_07 (2).mp3", "IKva5MZdRWmcDh08Khhu", 0, 1),
    "GPS_B12_08": ("GPS_B12_08 (2).mp3", "5m7piXRxu5cupugTUwY3", 0, 1),
    "GPS_B12_09": ("GPS_B12_09 (2).mp3", "tTPFsHn6QG4PJtN1P7iV", 0, 1),
    # B15 (ADR 0329 addendum): ring names in the nominative, two single-sentence takes, voice Kamion GPS, eleven_multilingual_v2
    "GPS_B15_01": ("GPS_B15_01 (1).mp3", "zu1PKMApKUX6yqBbZket", 0, 1),
    "GPS_B15_02": ("GPS_B15_02 (1).mp3", "nZI6TQI6g5gkDrDd5yUb", 0, 1),
    "GPS_B15_03": ("GPS_B15_03 (1).mp3", "fEc10YgtpHptsewVlKur", 0, 1),
    "GPS_B15_04": ("GPS_B15_04 (1).mp3", "ebsm0Yus1QCBR8zGNVHM", 0, 1),
}

DEMO_GAP_S = 0.08   # = NavVoicePlayer.ClipGapS
DEMOS = [
    ("demo1_300m_prawo_andersa", ["GPS_B04_01", "GPS_B12_01"]),
    ("demo2_200m_rondo_2zjazd_putry", ["GPS_B03_08", "GPS_B07_02", "GPS_B15_01"]),
    ("demo3_teraz_lewo_nastepnie_prawo_pas", ["GPS_B01_02", "GPS_B08_01", "GPS_B09_01"]),
    ("demo4_1km_prawo_wilenska", ["GPS_B06_01", "GPS_B12_10"]),
    ("demo5_500m_lewo_cel", ["GPS_B05_02", "GPS_B13_05", "GPS_B08_07"]),
]


def syllables(t: str) -> int:
    v, t, n = "aąeęioóuy", t.lower(), 0
    for i, c in enumerate(t):
        if c in v and not (c == "i" and i + 1 < len(t) and t[i + 1] in v):
            n += 1
    return n


def limit(y: np.ndarray, ceil_dbfs: float, look_s: float = 0.003, release_s: float = 0.06) -> tuple[np.ndarray, float]:
    """Look-ahead peak limiter: gain = running min of ceil/|x| over the look-ahead, attack within it, exponential release.
    Returns the limited signal and the largest gain reduction [dB]."""
    from scipy.ndimage import minimum_filter1d, uniform_filter1d
    c = 10 ** (ceil_dbfs / 20)
    need = np.minimum(1.0, c / (np.abs(y) + 1e-12))
    la = max(1, int(look_s * SR))
    g = minimum_filter1d(need, size=2 * la + 1, mode="nearest")
    rel = np.exp(-1.0 / (release_s * SR))
    out = np.empty_like(g)
    cur = 1.0
    for i, v in enumerate(g):
        cur = v if v < cur else v + (cur - v) * rel
        out[i] = cur
    # attack smoothing: symmetric moving average over the look-ahead, then re-clamp to the requirement
    sm = np.minimum(uniform_filter1d(out, size=la, mode="nearest"), out)
    y2 = y * sm
    y2 = np.clip(y2, -c, c)
    return y2, float(-20 * np.log10(np.min(sm)))


def sha256(p: Path) -> str:
    return hashlib.sha256(p.read_bytes()).hexdigest()


def stage_clips(raw: Path, only: set[int] | None, staging: Path) -> tuple[list[dict], list[str]]:
    cache: dict[str, tuple[np.ndarray, list] | None] = {}
    clips, errors = [], []

    def segments(fname: str):
        if fname not in cache:
            cache[fname] = None
            try:
                x = decode(raw / fname)
            except CalledProcessError as exc:
                errors.append(f"{fname}: could not decode (FFmpeg exit {exc.returncode})")
            else:
                if x.size == 0:
                    errors.append(f"{fname}: no audio samples")
                elif not (segs := speech_segments(x, SR)):
                    errors.append(f"{fname}: no speech segments")
                else:
                    cache[fname] = (x, segs)
        return cache[fname]

    for b in sorted(PACK if only is None else only):
        if b in TAKES:
            fname, gen = TAKES[b]
            take = segments(fname)
            if take is None:
                continue
            x, segs = take
        else:   # every clip of the block comes from TAKE_OVERRIDES
            fname, gen, x, segs = None, None, None, [None] * len(PACK[b])
        if len(segs) != len(PACK[b]):
            errors.append(f"B{b:02d}: {len(segs)} segments, want {len(PACK[b])}")
            continue
        for n, (idx, text) in enumerate(PACK[b]):
            k = key(b, idx)
            src, sgen, si = fname, gen, n
            if k in TAKE_OVERRIDES:
                src, sgen, si, want = TAKE_OVERRIDES[k]
                take = segments(src)
                if take is None:
                    continue
                ox, osegs = take
                if len(osegs) != want:
                    errors.append(f"{k}: override take {src} has {len(osegs)} segments, want {want}")
                    continue
                y = cut(ox, SR, osegs[si])
                speech_s = (osegs[si][1] - osegs[si][0]) / SR
            else:
                y = cut(x, SR, segs[si])
                speech_s = (segs[si][1] - segs[si][0]) / SR
            lufs = _gated_lufs(y, SR)
            if lufs is None or not np.isfinite(lufs):
                errors.append(f"{k}: {raw / src}: no measurable input LUFS "
                              f"(absolute loudness gate at {ABSOLUTE_GATE_LUFS} LUFS)")
                continue
            rate = syllables(text) / speech_s
            if rate > MAX_SYL_PER_S:
                errors.append(f"{k}: {rate:.1f} syl/s > {MAX_SYL_PER_S} (swallowed words?) '{text}'")
                continue
            gain_db = TARGET_LUFS - lufs
            y = y * 10 ** (gain_db / 20)
            y, gr_db = limit(y, PEAK_CEIL_DBFS)
            if gr_db > MAX_LIMIT_DB:
                errors.append(f"{k}: limiter {gr_db:.1f} dB > {MAX_LIMIT_DB}")
                continue
            out = staging / f"{k}.wav"
            sf.write(out, y, SR, subtype="PCM_16")
            clips.append({
                "key": k, "block": b, "index": idx, "text": text, "file": f"Gps/{k}.wav", "sha256": sha256(out),
                "duration_s": round(len(y) / SR, 3), "lufs": round(integrated_lufs(y, SR), 2),
                "peak_dbfs": round(float(20 * np.log10(np.max(np.abs(y)) + 1e-12)), 2), "gain_db": round(gain_db, 2), "limiter_gr_db": round(gr_db, 2),
                "syllables_per_s": round(rate, 2), "source_take": src, "source_segment": si,
                "elevenlabs_generation_id": sgen,
            })
    return clips, errors


def publish_bank(staging: Path, clips: list[dict], only: set[int] | None) -> int:
    # Keep the partial manifest merge and the file replacements under the same lock.
    lock = MANIFEST.parent / ".gps-pack-publishing"
    lock.mkdir()
    try:
        return replace_bank_files(staging, clips, only)
    finally:
        lock.rmdir()


def replace_bank_files(staging: Path, clips: list[dict], only: set[int] | None) -> int:
    wav_names = [f"{c['key']}.wav" for c in clips]
    if only is not None:
        old = json.loads(MANIFEST.read_text(encoding="utf-8"))
        expected = {key(block, index): ((block, index), text)
                    for block, items in PACK.items() for index, text in items}
        # A retry replaces all old keys in the selected blocks, including obsolete indices.
        selected_blocks = {key(block, 0).rpartition("_")[0] for block in only}
        keep = [c for c in old["clips"] if c["key"].rpartition("_")[0] not in selected_blocks]
        clips = keep + clips
        counts = Counter(clip["key"] for clip in clips)
        problems = []
        for label, keys in (
            ("missing", expected.keys() - counts.keys()),
            ("duplicate", {k for k, count in counts.items() if count > 1}),
            ("unexpected", counts.keys() - expected.keys()),
        ):
            if keys:
                problems.append(f"{label} keys: {', '.join(sorted(keys))}")
        if problems:
            raise OSError("merged manifest does not match PACK: " + "; ".join(problems))

        for clip in keep:
            address = (clip.get("block"), clip.get("index"))
            expected_address, expected_text = expected[clip["key"]]
            if address != expected_address or any(type(value) is not int for value in address):
                raise OSError(f"{clip['key']}: retained playback address {address!r}, expected {expected_address!r}")
            actual_text = clip.get("text")
            if not isinstance(actual_text, str) or not actual_text.strip() or actual_text != expected_text:
                found = repr(actual_text) if "text" in clip else "<missing>"
                raise OSError(f"{clip['key']}: retained text {found}, expected {expected_text!r}")
            expected_file = f"Gps/{clip['key']}.wav"
            actual_file = clip.get("file")
            if actual_file != expected_file:
                raise OSError(f"{clip['key']}: retained WAV path {actual_file!r}, expected {expected_file!r}")
            path = MANIFEST.parent / expected_file
            try:
                digest = sha256(path)
            except FileNotFoundError as exc:
                raise OSError(f"{clip['key']}: retained WAV missing: {path}") from exc
            except OSError as exc:
                raise OSError(f"{clip['key']}: cannot read retained WAV {path}: {exc}") from exc
            if digest != clip["sha256"]:
                raise OSError(f"{clip['key']}: retained WAV SHA-256 mismatch: {path} "
                              f"(expected {clip['sha256']}, got {digest})")
        clips.sort(key=lambda c: (c["block"], c["index"]))
    manifest = {
        "generator": "tools/audio/gps/process_pack.py (ADR 0328)", "pack": "docs/owner/ELEVENLABS-GPS-VOICE.md",
        "voice": VOICE, "target_lufs": TARGET_LUFS, "peak_ceiling_dbfs": PEAK_CEIL_DBFS, "sample_rate": SR,
        "processed": dt.date.today().isoformat(), "clip_count": len(clips), "clips": clips,
    }
    staged_manifest = staging / MANIFEST.name
    staged_manifest.write_text(json.dumps(manifest, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    # Back up only the files being replaced, then publish the manifest last.
    pairs = [(staging / name, OUT_DIR / name) for name in wav_names]
    pairs.append((staged_manifest, MANIFEST))
    backups = staging / "previous"
    backups.mkdir()
    for source, target in pairs:
        if target.exists():
            shutil.copy2(target, backups / source.name)
    replaced = []
    try:
        for source, target in pairs:
            source.replace(target)
            replaced.append((source, target))
    except OSError:
        for source, target in reversed(replaced):
            backup = backups / source.name
            if backup.exists():
                backup.replace(target)
            else:
                target.unlink()
        raise
    return len(clips)


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--raw", default=str(MAIN_RAW))
    ap.add_argument("--demo")
    ap.add_argument("--only", type=int, nargs="+", action="extend", metavar="BLOCK",
                    help="process only these blocks and merge them into the existing manifest (repeatable)")
    a = ap.parse_args()
    selected = None if a.only is None else set(a.only)
    if selected is not None:
        unknown = sorted(selected - PACK.keys())
        if unknown:
            ap.error(f"--only: unknown GPS block(s): {', '.join(map(str, unknown))}")

    try:
        MANIFEST.parent.mkdir(parents=True, exist_ok=True)
        with TemporaryDirectory(prefix=".gps-pack-", dir=MANIFEST.parent) as tmp:
            staging = Path(tmp)
            clips, errors = stage_clips(Path(a.raw), selected, staging)
            if errors:
                print("ERRORS:\n  " + "\n  ".join(errors))
                return 1
            clip_count = publish_bank(staging, clips, selected)
    except OSError as exc:
        print(f"GPS bank: {exc}", file=sys.stderr)
        return 1

    print(f"{clip_count} clips -> {OUT_DIR}; manifest {MANIFEST}")
    if a.demo:
        d = Path(a.demo)
        d.mkdir(parents=True, exist_ok=True)
        gap = np.zeros(int(DEMO_GAP_S * SR))
        for name, keys in DEMOS:
            parts = []
            for k in keys:
                y, _ = sf.read(OUT_DIR / f"{k}.wav")
                parts += [y, gap]
            sf.write(d / f"{name}.wav", np.concatenate([np.zeros(int(0.2 * SR))] + parts[:-1] + [np.zeros(int(0.3 * SR))]),
                     SR, subtype="PCM_16")
        print(f"{len(DEMOS)} demo sentences -> {d}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
