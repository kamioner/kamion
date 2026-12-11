#!/usr/bin/env python
"""Gate 3 photo-pair poses for the Windows player (D73) and the phone (ADR 0246, BACKLOG B-111). Stdlib only.

The poses are NOT authored here: every pose is copied from the photo-pair cameras the editor side-by-side uses
(Data/Regions/<region>/sbs_cameras.json, ADR 0103/0160/0172; rendered by scripts/sbs-gate3.ps1 through visual-qa -Gate3)
and joined with the photo metadata of sbs_references.json (photo size -> output aspect, attribution, comparison photo).
If present, sbs_p1b.authored.json appends the in-world historical P1B pairs after the original Gate 3 poses.
Output: ONE pose file, written to the data folder and byte-identical to the copy the game loads from Resources.

CLI:
  python scripts/g3_poses.py export [--region bialystok-industrial-c]   -> writes both copies, prints a summary
  python scripts/g3_poses.py check  [--region ...]                      -> exit 1 when a copy is stale or missing
  python scripts/g3_poses.py list   [--region ...] [--only <filter>]    -> "index id ref_photo comparison_photo w h" per pose
Windows player (scripts/g3-poses.ps1 -Exe; pure functions, tested by tests/gate3/test_g3_poses.py without Unity/Windows):
  python scripts/g3_poses.py winargs --run <id> --lighting <l> --tier High --out-dir <dir> --log <Player.log> [...]
        -> JSON array: the Kamion.exe command line of ONE capture run (one process renders every selected pose)
  python scripts/g3_poses.py verify --dir <dir> --log <Player.log> --run <id> --lighting <l> [--only <filter>]
        -> JSON verdict (missing / unexpected / duplicate PNG, manifest, [G3POSE] lines, exceptions); exit 0 ok, 6 not
"""
from __future__ import annotations

import argparse
import hashlib
import json
import re
import struct
import sys
import zlib
from pathlib import Path

try:
    from png_structure import unfilter_png_row
except ModuleNotFoundError:
    from scripts.png_structure import unfilter_png_row

REPO = Path(__file__).resolve().parents[1]
SCHEMA = "kamion/g3-poses/1"
DEFAULT_REGION = "bialystok-industrial-c"
# Output width of the phone frames: the same width scripts/sbs-gate3.ps1 renders the editor pairs at ($width = 1280),
# height from the photo aspect exactly as there ([int]($width * height / width)).
OUT_WIDTH = 1280
RESOURCE_REL = "game/Assets/_Project/Gameplay/Resources/g3_poses.json"


def data_paths(region: str) -> dict[str, Path]:
    d = REPO / "Data" / "Regions" / region
    return {
        "cameras": d / "sbs_cameras.json",
        "references": d / "sbs_references.json",
        "p1b": d / "sbs_p1b.authored.json",
        "data_out": d / "g3_poses.json",
        "resource_out": REPO / RESOURCE_REL,
    }


def sha256(p: Path) -> str:
    return hashlib.sha256(p.read_bytes()).hexdigest()


def rel(p: Path) -> str:
    return p.resolve().relative_to(REPO).as_posix()


def out_height(width: int, ref_w: int, ref_h: int) -> int:
    # PowerShell [int] rounds half to even; Python round() does the same.
    return int(round(width * ref_h / ref_w))


def build(region: str) -> dict:
    p = data_paths(region)
    cams_doc = json.loads(p["cameras"].read_text(encoding="utf-8"))
    refs_doc = json.loads(p["references"].read_text(encoding="utf-8"))
    cams = [(c, p["cameras"], i) for i, c in enumerate(cams_doc["cameras"])]
    references = refs_doc["references"]
    reference_entries = {}
    for entry, reference in enumerate(references, 1):
        camera_id = reference["camera"]
        if camera_id in reference_entries:
            raise SystemExit(
                f"g3_poses: {rel(p['references'])}: duplicate reference for camera {camera_id!r} "
                f"(entries {reference_entries[camera_id]} and {entry}, 1-based)"
            )
        reference_entries[camera_id] = entry
    refs = {r["camera"]: (r, p["references"]) for r in references}
    inputs = [p["cameras"], p["references"]]
    poses = []
    errors = []
    if p["p1b"].is_file():
        p1b = json.loads(p["p1b"].read_text(encoding="utf-8"))
        if p1b["schema"] != "kamion/sbs-p1b/1":
            raise SystemExit(f"g3_poses: unsupported schema in {rel(p['p1b'])}")
        inputs.append(p["p1b"])
        for i, pair in enumerate(p1b["pairs"]):
            c, r = pair["camera"], pair["reference"]
            if c["id"] != r["camera"] or r["camera"] in refs:
                errors.append(f"{pair['id']}: unmatched or duplicate P1B reference")
                continue
            cams.append((c, p["p1b"], i))
            refs[r["camera"]] = (r, p["p1b"])
    seen = set()
    for c, cameras_file, i in cams:
        cid = c["id"]
        if cid in seen:
            errors.append(f"duplicate camera id {cid}")
        seen.add(cid)
        if cid not in refs:
            errors.append(f"camera {cid} has no reference")
            continue
        r, references_file = refs[cid]
        if c.get("segment") != r.get("segment"):
            errors.append(f"camera {cid}: segment {c.get('segment')} != reference {r.get('segment')}")
        w, h = int(r["width"]), int(r["height"])
        poses.append({
            "index": len(poses) + 1,
            "id": cid,
            "segment": c["segment"],
            "kind": c["kind"],
            "seat": c.get("seat", ""),
            "pos": c["pos"],
            "look_at": c["look_at"],
            "fov_deg": c["fov_deg"],
            "pose_confidence": c.get("pose_confidence", ""),
            "out_width": OUT_WIDTH,
            "out_height": out_height(OUT_WIDTH, w, h),
            "source": {
                "cameras_file": rel(cameras_file),
                "cameras_index": i,
                "references_file": rel(references_file),
                "pose_reason": c.get("pose_reason", ""),
                "note": c.get("note", ""),
            },
            "reference": {
                "photo": r.get("photo", ""),
                "comparison_photo": r.get("comparison_photo", ""),
                "source_id": str(r.get("source_id", "")),
                "page_url": r.get("page_url", ""),
                "author": r.get("author", ""),
                "license": r.get("license", ""),
                "captured_at": r.get("captured_at", ""),
                "width": w,
                "height": h,
            },
        })
    extra = sorted(set(refs) - seen)
    if extra:
        errors.append(f"references without a camera: {', '.join(extra)}")
    if errors:
        raise SystemExit("g3_poses: " + "; ".join(errors))
    return {
        "schema": SCHEMA,
        "region": region,
        "frame": cams_doc.get("frame", ""),
        "generated_by": "python scripts/g3_poses.py export --region " + region,
        "adr": "docs/adr/0246-zrzuty-a16-poz-par-zdjeciowych-g3.md",
        "inputs": {rel(path): sha256(path) for path in inputs},
        "count": len(poses),
        "count_note": "SBS Gate 3 cameras first, followed by any in-world P1B geometry references",
        "out_width_source": "scripts/sbs-gate3.ps1 ($width = 1280, height from the photo aspect)",
        "poses": poses,
    }


def render(doc: dict) -> str:
    return json.dumps(doc, indent=1, ensure_ascii=False) + "\n"


def cmd_export(a) -> int:
    p = data_paths(a.region)
    text = render(build(a.region))
    for k in ("data_out", "resource_out"):
        p[k].parent.mkdir(parents=True, exist_ok=True)
        p[k].write_text(text, encoding="utf-8", newline="\n")
    doc = json.loads(text)
    seg = {}
    for x in doc["poses"]:
        seg[x["segment"]] = seg.get(x["segment"], 0) + 1
    print(f"g3_poses: {doc['count']} poses ({', '.join(f'{k} {v}' for k, v in sorted(seg.items()))}) -> "
          f"{rel(p['data_out'])}, {rel(p['resource_out'])}")
    return 0


def cmd_check(a) -> int:
    p = data_paths(a.region)
    want = render(build(a.region))
    bad = []
    for k in ("data_out", "resource_out"):
        if not p[k].exists():
            bad.append(f"{rel(p[k])} missing")
        elif p[k].read_text(encoding="utf-8") != want:
            bad.append(f"{rel(p[k])} stale")
    if bad:
        print("g3_poses check FAIL: " + "; ".join(bad) + f" - run: python scripts/g3_poses.py export --region {a.region}")
        return 1
    print(f"g3_poses check OK ({json.loads(want)['count']} poses)")
    return 0


def is_index(t: str) -> bool:
    return 0 < len(t) <= 3 and t.isascii() and t.isdigit()


def matches(pose: dict, only: str) -> bool:
    """Same rule as Game.Gameplay.G3PoseSet.Matches: comma tokens; a number of at most 3 digits is the 1-based index,
    "a-b" of such numbers an index range, otherwise (also a longer number, e.g. a photo key) a case-insensitive
    substring of the id ('_' and '-' are equal)."""
    if not only or not only.strip():
        return True
    norm = pose["id"].replace("_", "-").lower()
    for t in (x.strip() for x in only.split(",")):
        if not t:
            continue
        if is_index(t):
            if int(t) == pose["index"]:
                return True
            continue
        a, dash, b = t.partition("-")
        if dash and is_index(a) and is_index(b):
            if min(int(a), int(b)) <= pose["index"] <= max(int(a), int(b)):
                return True
            continue
        if t.replace("_", "-").lower() in norm:
            return True
    return False


# ---------------------------------------------------------------- Windows player (D73, ADR 0246 "Windows")

MANIFEST_NAME = "manifest.json"                 # Game.Gameplay.G3PoseCapture.ManifestName
CAPTURE_SCHEMA = "kamion/g3-poses-capture/1"    # G3PoseRunner.Manifest.schema
WIN_SCENE = "WorldC"
# Window of the capture run: the frames are rendered off-screen at --width, so the window size does not change them;
# 1600x900 windowed is the launcher size of scripts/build-windows.ps1 (ADR 0261).
WIN_SCREEN = (1600, 900)
PNG_MAGIC = b"\x89PNG\r\n\x1a\n"
# Lines of a Unity Player.log that make a run suspicious (same idea as build-windows.ps1 -Run).
LOG_BAD = re.compile(r"\b\w*Exception\b|Crash!!!|Shader error|\bFatal error\b", re.IGNORECASE)
LIGHTING_REFUSED = ("dusk",)   # review P2-4: lamps follow the player camera, not the pose camera (ADR 0246 Konsekwencje)
LIGHTING_PRESETS = ("clear", "overcast", "lowsun", "dusk", "night")  # DrivingLabSceneBuilder.k_Presets
QUALITY_TIERS = ("Low", "Medium", "High", "Ultra")  # QualityProfile.asset


def sanitize_token(s: str, max_len: int) -> str:
    """Game.Gameplay.G3PoseArgs.SanitizeToken: keeps [A-Za-z0-9._-], at most max_len characters, no leading dot."""
    out = [c for c in (s or "") if c.isascii() and (c.isalnum() or c in "-_.")]
    return "".join(out[:max_len]).lstrip(".")


def frame_name(pose: dict, lighting: str) -> str:
    """Game.Gameplay.G3PoseCapture.FileName: '07_sbs-g3-a-1406533339711789_overcast.png'."""
    pid = sanitize_token(pose.get("id") or "pose", 96) or "pose"
    light = sanitize_token(lighting or "", 32)
    return f"{int(pose.get('index', 0)):02d}_{pid}" + (f"_{light}" if light else "") + ".png"


def select(doc: dict, only: str) -> list[dict]:
    return [x for x in doc["poses"] if matches(x, only)]


def win_player_args(*, run_id: str, lighting: str, tier: str, out_dir: str, log_file: str, only: str = "",
                    width: int = OUT_WIDTH, fps: int = 0, screen: tuple[int, int] = WIN_SCREEN, scene: str = WIN_SCENE,
                    extra: list[str] | None = None) -> list[str]:
    """Command line of one Windows capture run (everything after Kamion.exe). The game reads "-key value" pairs
    (Game.Platform.DefaultPlatformServices.GetLaunchArgument); -screen-* and -logFile are Unity player arguments."""
    if not run_id or sanitize_token(run_id, 64) != run_id:
        raise ValueError(f"run id '{run_id}' must be [A-Za-z0-9._-], at most 64 characters, no leading dot")
    if not lighting or sanitize_token(lighting, 32) != lighting:
        raise ValueError(f"lighting '{lighting}' is not a preset token")
    if lighting in LIGHTING_REFUSED:
        raise ValueError(f"lighting '{lighting}' is not supported by the pose capture (lamps follow the player camera)")
    if not out_dir or not log_file:
        raise ValueError("out_dir and log_file are required")
    if not (64 <= int(width) <= 4096):
        raise ValueError(f"width {width} outside [64, 4096] (G3PoseArgs.MinWidth/MaxWidth)")
    args = ["-screen-fullscreen", "0", "-screen-width", str(int(screen[0])), "-screen-height", str(int(screen[1])),
            "-logFile", str(log_file),
            "-scene", scene, "-tier", tier,
            "-g3pose", "1", "-g3pose_run", run_id, "-g3pose_width", str(int(width)), "-lighting", lighting,
            "-g3pose_dir", str(out_dir), "-g3pose_quit", "1"]
    if fps and int(fps) > 0:
        args += ["-fps", str(int(fps))]
    only = re.sub(r"\s", "", only or "")
    if only:
        args += ["-g3pose_only", only]
    for kv in extra or []:
        k, eq, v = kv.partition("=")
        k = k.strip().lstrip("-")
        if not k or not eq:
            raise ValueError(f"extra argument '{kv}' is not key=value")
        args += ["-" + k, v]
    return args


def quote_windows(args: list[str]) -> str:
    """One command-line string for Start-Process (quotes arguments with whitespace; no argument may hold a quote)."""
    for a in args:
        if '"' in a:
            raise ValueError(f"argument with a double quote: {a}")
    return " ".join(f'"{a}"' if (a == "" or re.search(r"\s", a)) else a for a in args)


def parse_player_log(text: str, run_id: str) -> dict:
    """[G3POSE] lines and suspicious lines of a Player.log (or logcat). Nothing here decides pass/fail alone."""
    lines = (text or "").splitlines()
    done = None
    first_done = None
    done_conflicts = []
    done_pattern = re.compile(r"\[G3POSE\] DONE run=" + re.escape(run_id)
                              + r" captured=(\d+) failed=(\d+) timeout=(\d+) dir=(.*)$")
    for line_no, ln in enumerate(lines, start=1):
        m = done_pattern.search(ln)
        if not m:
            continue
        done = {"captured": int(m.group(1)), "failed": int(m.group(2)), "timeout": int(m.group(3)),
                "dir": m.group(4).strip()}
        if first_done is None:
            first_done = done
            first_done_line = line_no
            continue
        for field in ("captured", "failed", "timeout"):
            if first_done[field] != done[field]:
                done_conflicts.append(f"player log: conflicting DONE run={run_id} {field}: "
                                      f"line {first_done_line} has {first_done[field]}, line {line_no} has {done[field]}")
    pick = lambda pat: [ln.strip() for ln in lines if re.search(pat, ln)]
    first = lambda pat: next(iter(pick(pat)), None)
    fails = pick(r"\[G3POSE\] FAIL ")
    begin = first(r"\[G3POSE\] BEGIN run=" + re.escape(run_id) + r"(?=\s|$)")
    # The output path is free text and can contain strings that look like fields.
    tier = re.search(r"\stier=(\S*)", begin.partition(" dir=")[0]) if begin else None
    return {
        "done": done,
        "doneConflicts": done_conflicts,
        "refused": first(r"\[G3POSE\] REFUSED"),
        "begin": begin,
        "beginTier": tier.group(1) if tier else None,
        "captureLine": first(r"\[G3POSE\] build="),
        "bootLine": first(r"\[BOOT\] Kamion "),
        "shots": len(pick(r"\[G3POSE\] SHOT ")),
        "failLines": fails,
        "unknownLighting": bool(pick(r"lighting=\S+: no such preset")),
        # A [G3POSE] FAIL line may quote an exception type: it is already counted as a failed frame, not twice.
        "suspiciousLines": [ln.strip() for ln in lines if LOG_BAD.search(ln) and "[G3POSE] FAIL" not in ln][:40],
    }


def png_row_rgba(row: bytearray, width: int, channels: int, transparent: bytes | None) -> bytearray:
    if channels == 4:
        return row
    rgba = bytearray(width * 4)
    if channels == 3:
        rgba[0::4] = row[0::3]
        rgba[1::4] = row[1::3]
        rgba[2::4] = row[2::3]
    else:
        gray = row[::channels]
        rgba[0::4] = rgba[1::4] = rgba[2::4] = gray
    rgba[3::4] = row[1::2] if channels == 2 else b"\xff" * width
    if transparent is not None:
        for i in range(0, len(rgba), 4):
            if rgba[i:i + 3] == transparent:
                rgba[i + 3] = 0
    return rgba


def capture_png_signature(data: bytes) -> tuple[tuple[int, int], bytes] | None:
    """Validate a player PNG and fingerprint its dimensions and unfiltered RGBA pixels."""
    if not data.startswith(PNG_MAGIC):
        return None
    view = memoryview(data)
    inflater = zlib.decompressobj()
    pixels = hashlib.sha256()
    previous = b""
    filtered = bytearray()
    transparent = None
    offset = len(PNG_MAGIC)
    stride = expected = decoded = 0
    in_idat = after_idat = False
    block_size = 64 * 1024
    while offset + 12 <= len(data):
        length, kind = struct.unpack_from(">I4s", view, offset)
        end = offset + 8 + length
        if end + 4 > len(data) or zlib.crc32(view[offset + 4:end]) != struct.unpack_from(">I", view, end)[0]:
            return None
        payload = view[offset + 8:end]
        if offset == len(PNG_MAGIC):
            if kind != b"IHDR" or length != 13:
                return None
            width, height, depth, color, compression, filtering, interlace = struct.unpack(">IIBBBBB", payload)
            channels = {0: 1, 2: 3, 4: 2, 6: 4}.get(color)
            if not (0 < width < 2**31 and 0 < height < 2**31 and channels and depth == 8):
                return None
            if (compression, filtering, interlace) != (0, 0, 0):
                return None
            stride = 1 + width * channels
            expected = stride * height
        elif kind == b"tRNS":
            if in_idat or transparent is not None or channels not in (1, 3) or length != 2 * channels:
                return None
            samples = struct.unpack(">" + "H" * channels, payload)
            if max(samples) > 255:
                return None
            transparent = bytes(samples) * (3 if channels == 1 else 1)
        elif kind == b"IDAT":
            if after_idat:
                return None
            in_idat = True
            pending = payload
            try:
                while True:
                    block = inflater.decompress(pending, min(block_size, expected - decoded + 1))
                    if inflater.unused_data or decoded + len(block) > expected:
                        return None
                    # A scanline can span inflate blocks or IDAT chunks. Hash it once it is complete.
                    start = 0
                    while start < len(block):
                        end_of_row = min(start + stride - len(filtered), len(block))
                        filtered.extend(block[start:end_of_row])
                        start = end_of_row
                        if len(filtered) == stride:
                            row = unfilter_png_row(filtered, previous or bytes(stride - 1), channels)
                            if row is None:
                                return None
                            pixels.update(png_row_rgba(row, width, channels, transparent))
                            previous = row
                            filtered.clear()
                    decoded += len(block)
                    pending = inflater.unconsumed_tail
                    if not pending and (len(block) < block_size or inflater.eof):
                        break
            except zlib.error:
                return None
        elif kind == b"IEND":
            if length == 0 and end + 4 == len(data) and inflater.eof and decoded == expected:
                return (width, height), pixels.digest()
            return None
        else:
            if not kind.isalpha() or not kind[2:3].isupper() or not kind[:1].islower():
                return None
            after_idat = in_idat
        offset = end + 4
    return None


def verify_capture(out_dir: Path, poses: list[dict], lighting: str, log_text: str, run_id: str, timed_out: bool = False,
                   exit_code: int | None = None) -> dict:
    """Verdict of one Windows capture run: every planned frame present, a real PNG, no two frames identical, manifest
    consistent, DONE marker clean, no exception in the log. ok=False => scripts/g3-poses.ps1 exits 6."""
    out_dir = Path(out_dir)
    expected = {frame_name(p, lighting): p for p in poses}
    found = sorted(f.name for f in out_dir.glob("*.png")) if out_dir.is_dir() else []
    problems: list[str] = []
    warnings: list[str] = []
    missing = [n for n in expected if n not in found]
    unexpected = [n for n in found if n not in expected]
    bad_png, dups, seen = [], [], {}
    png_sizes = {}
    for n in found:
        try:
            data = (out_dir / n).read_bytes()
        except OSError:
            bad_png.append(n)
            continue
        signature = capture_png_signature(data)
        if signature is None:
            bad_png.append(n)
            continue
        png_sizes[n] = signature[0]
        if signature in seen:
            dups.append(f"{n} == {seen[signature]}")
        else:
            seen[signature] = n
    log = parse_player_log(log_text, run_id)
    manifest = None
    mpath = out_dir / MANIFEST_NAME
    if mpath.is_file():
        try:
            payload = json.loads(mpath.read_text(encoding="utf-8-sig"))
        except (ValueError, OSError) as e:
            problems.append(f"{MANIFEST_NAME} unreadable: {e}")
        else:
            if isinstance(payload, dict):
                manifest = payload
            else:
                problems.append(f"{MANIFEST_NAME}: expected a JSON object at the root")
    else:
        problems.append(f"{MANIFEST_NAME} missing")
    settle_timeouts = 0
    if manifest is not None:
        current_schema = manifest.get("schema") == CAPTURE_SCHEMA
        if not current_schema:
            problems.append(f"manifest schema {manifest.get('schema')!r} != {CAPTURE_SCHEMA}")
        else:
            manifest_tier = manifest.get("tier")
            begin_tier = log["beginTier"]
            manifest_value = repr(manifest_tier) if "tier" in manifest else "<missing>"
            begin_value = repr(begin_tier) if begin_tier is not None else "<missing>"
            tiers = f"run={run_id}: {MANIFEST_NAME} tier={manifest_value}, player log BEGIN tier={begin_value}"
            if manifest_tier not in QUALITY_TIERS:
                problems.append(f"{tiers} (invalid or missing manifest tier)")
            elif log["begin"] is None:
                warnings.append(f"UNVERIFIED {tiers} (no BEGIN marker for this run)")
            elif begin_tier not in QUALITY_TIERS:
                problems.append(f"{tiers} (invalid or missing BEGIN tier)")
            elif manifest_tier != begin_tier:
                problems.append(f"{tiers} (tier mismatch)")
            manifest_lighting = manifest.get("lighting")
            if manifest_lighting is None or manifest_lighting == "":
                problems.append(f"manifest lighting missing (expected {lighting!r})")
            elif (not isinstance(manifest_lighting, str)
                  or manifest_lighting.lower().removeprefix("lp_") not in LIGHTING_PRESETS):
                problems.append(f"manifest lighting unknown: got {manifest_lighting!r}, expected {lighting!r}")
            elif manifest_lighting != lighting:
                problems.append(f"manifest lighting mismatch: got {manifest_lighting!r}, expected {lighting!r}")
        if manifest.get("run") != run_id:
            problems.append(f"manifest run {manifest.get('run')!r} != {run_id!r} (stale folder?)")
        shots = manifest.get("shots")
        if not isinstance(shots, list):
            problems.append(f"{MANIFEST_NAME}: shots must be a JSON array")
            shots = []
        ok_shots = []
        failed_shots = 0
        for index, shot in enumerate(shots):
            if not isinstance(shot, dict):
                problems.append(f"{MANIFEST_NAME}: shots[{index}] must be a JSON object")
                continue
            status = shot.get("status")
            if status == "FAIL":
                failed_shots += 1
                continue
            row = f"{MANIFEST_NAME}: shots[{index}]"
            if status not in ("OK", "TIMEOUT"):
                value = repr(status) if "status" in shot else "<missing>"
                problems.append(f"{row}.status={value}, expected 'OK', 'TIMEOUT' or 'FAIL'")
                continue
            name = shot.get("file")
            if not isinstance(name, str) or not name.lower().endswith(".png"):
                value = repr(name) if "file" in shot else "<missing>"
                problems.append(f"{row}.file={value}, expected a PNG filename")
                continue
            ok_shots.append(shot)
        ok_files = sorted(s["file"] for s in ok_shots)
        if ok_files != sorted(png_sizes):
            problems.append(f"manifest lists {len(ok_files)} frame(s), folder holds {len(png_sizes)} PNG")
        if current_schema:
            done = log["done"]
            done_captured = done["captured"] if done is not None else None
            recorded_shots = len(ok_files)
            verified_pngs = len(png_sizes)
            manifest_captured = manifest.get("captured")
            captured_value = repr(manifest_captured) if "captured" in manifest else "<missing>"
            done_value = str(done_captured) if done is not None else "<missing>"
            capture_counts = (f"run={run_id}: {MANIFEST_NAME}: captured={captured_value}, "
                              f"OK/TIMEOUT shots={recorded_shots}, verified PNGs={verified_pngs}, "
                              f"DONE captured={done_value}")
            if type(manifest_captured) is not int or manifest_captured < 0:
                problems.append(f"{capture_counts} (expected a non-negative JSON integer in the manifest)")
            elif (manifest_captured != recorded_shots or manifest_captured != verified_pngs
                  or (done is not None and manifest_captured != done_captured)):
                problems.append(f"{capture_counts} (capture counts disagree)")
            settle_timeouts = sum(shot["status"] == "TIMEOUT" for shot in ok_shots)
            manifest_timeout = manifest.get("timeout")
            if "timeout" not in manifest:
                problems.append(f"{MANIFEST_NAME}: missing timeout (expected {settle_timeouts} TIMEOUT shot(s))")
            elif type(manifest_timeout) is not int or manifest_timeout < 0:
                problems.append(f"{MANIFEST_NAME}: invalid timeout {manifest_timeout!r}, expected a non-negative JSON integer")
            elif manifest_timeout != settle_timeouts:
                problems.append(f"{MANIFEST_NAME}: timeout={manifest_timeout}, but shots list {settle_timeouts} TIMEOUT frame(s)")
            if done is not None and done["timeout"] != settle_timeouts:
                problems.append(f"player log: DONE run={run_id} timeout={done['timeout']}, "
                                f"but {MANIFEST_NAME} shots list {settle_timeouts} TIMEOUT frame(s)")
            errors = manifest.get("errors")
            run_errors = [error for error in errors if isinstance(error, str)] if isinstance(errors, list) else []
            # The runner includes both per-shot failures and run-level errors in the failed counter.
            expected_failed = failed_shots + len(run_errors)
            failure_counts = f"shots list {failed_shots} FAIL frame(s) and errors list {len(run_errors)} run error(s)"
            manifest_failed = manifest.get("failed")
            if "failed" not in manifest:
                problems.append(f"{MANIFEST_NAME}: missing failed (expected a non-negative JSON integer)")
            elif type(manifest_failed) is not int or manifest_failed < 0:
                problems.append(f"{MANIFEST_NAME}: invalid failed {manifest_failed!r}, expected a non-negative JSON integer")
            else:
                if manifest_failed > 0:
                    details = "; ".join(run_errors)[:300]
                    problems.append(f"{MANIFEST_NAME}: failed={manifest_failed}" + (f": {details}" if details else ""))
                if manifest_failed != expected_failed:
                    problems.append(f"{MANIFEST_NAME}: failed={manifest_failed}, but {failure_counts}")
                if done is not None and manifest_failed != done["failed"]:
                    problems.append(f"{MANIFEST_NAME}: failed={manifest_failed}, "
                                    f"but player log DONE run={run_id} failed={done['failed']}")
            if done is not None and done["failed"] != expected_failed:
                problems.append(f"player log: DONE run={run_id} failed={done['failed']}, "
                                f"but {MANIFEST_NAME} {failure_counts}")
            for shot in ok_shots:
                name = shot["file"]
                if name in expected:
                    pose = expected[name]
                    for field, value_type, json_type in (("id", str, "string"), ("index", int, "integer")):
                        planned = pose[field]
                        recorded = shot.get(field)
                        if field not in shot:
                            problems.append(f"{name}: manifest shot {field} missing (expected {planned!r})")
                        elif type(recorded) is not value_type:
                            problems.append(f"{name}: invalid manifest shot {field}: got {recorded!r}, "
                                            f"expected {planned!r} (JSON {json_type})")
                        elif recorded != planned:
                            problems.append(f"{name}: manifest shot {field} mismatch: got {recorded!r}, expected {planned!r}")
                width, height = shot.get("width"), shot.get("height")
                if "width" not in shot or "height" not in shot:
                    problems.append(f"{name}: manifest shot dimensions missing (width and height required)")
                elif any(type(value) is not int or not 0 < value < 2**31 for value in (width, height)):
                    problems.append(f"{name}: invalid manifest shot dimensions (width={width!r}, height={height!r}; "
                                    "expected positive PNG integers below 2^31)")
                elif name in png_sizes and png_sizes[name] != (width, height):
                    actual_width, actual_height = png_sizes[name]
                    problems.append(f"{name}: PNG dimensions mismatch: expected {width}x{height}, "
                                    f"read {actual_width}x{actual_height}")
    if timed_out:
        problems.append("TIMEOUT: the player was killed before the DONE marker")
    if log["refused"]:
        problems.append(log["refused"])
    problems.extend(log["doneConflicts"])
    if log["done"] is None:
        problems.append("no [G3POSE] DONE line for this run in the player log")
    else:
        d = log["done"]
        if d["failed"] > 0:
            problems.append(f"DONE failed={d['failed']}")
        if d["captured"] != len(expected):
            problems.append(f"DONE captured={d['captured']}, planned {len(expected)}")
    if missing:
        problems.append(f"{len(missing)} PNG missing: {', '.join(missing[:5])}{' ...' if len(missing) > 5 else ''}")
    if unexpected:
        problems.append(f"{len(unexpected)} unexpected PNG: {', '.join(unexpected[:5])}")
    if bad_png:
        problems.append(f"invalid or unreadable capture PNG: {', '.join(bad_png[:5])}")
    if dups:
        problems.append(f"duplicate frames (not evidence of distinct poses): {'; '.join(dups[:5])}")
    if log["failLines"]:
        problems.append(f"{len(log['failLines'])} [G3POSE] FAIL line(s)")
    if log["suspiciousLines"]:
        problems.append(f"{len(log['suspiciousLines'])} exception/crash line(s) in the player log: {log['suspiciousLines'][0][:200]}")
    if exit_code not in (None, 0) and not timed_out:
        problems.append(f"player exit code {exit_code}")
    return {
        "ok": not problems, "problems": problems, "warnings": warnings, "planned": len(expected), "pngs": len(found),
        "missing": missing, "unexpected": unexpected, "badPng": bad_png, "duplicateFrames": dups,
        "settleTimeouts": settle_timeouts, "manifest": manifest is not None, "log": log,
    }


def cmd_winargs(a) -> int:
    try:
        args = win_player_args(run_id=a.run, lighting=a.lighting, tier=a.tier, out_dir=a.out_dir, log_file=a.log,
                               only=a.only, width=a.width, fps=a.fps, screen=(a.screen_width, a.screen_height),
                               extra=[x for x in (a.extra or "").split(",") if x])
        line = quote_windows(args)
    except ValueError as e:
        print(f"g3_poses winargs: {e}", file=sys.stderr)
        return 2
    print(json.dumps({"args": args, "line": line}))
    return 0


def cmd_verify(a) -> int:
    doc = json.loads(data_paths(a.region)["data_out"].read_text(encoding="utf-8"))
    log = Path(a.log)
    text = log.read_text(encoding="utf-8-sig", errors="replace") if log.is_file() else ""
    v = verify_capture(Path(a.dir), select(doc, a.only), a.lighting, text, a.run, timed_out=a.timed_out,
                       exit_code=a.exit_code)
    if not log.is_file():
        v["ok"] = False
        v["problems"].insert(0, f"player log missing: {log}")
    print(json.dumps(v))
    return 0 if v["ok"] else 6


def cmd_list(a) -> int:
    p = data_paths(a.region)
    doc = json.loads(p["data_out"].read_text(encoding="utf-8"))
    for x in doc["poses"]:
        if matches(x, a.only):
            r = x["reference"]
            print(f"{x['index']}\t{x['id']}\t{r['photo']}\t{r['comparison_photo']}\t{x['out_width']}\t{x['out_height']}")
    return 0


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = ap.add_subparsers(dest="cmd", required=True)
    for name in ("export", "check", "list", "winargs", "verify"):
        s = sub.add_parser(name)
        s.add_argument("--region", default=DEFAULT_REGION)
        if name in ("list", "winargs", "verify"):
            s.add_argument("--only", default="")
        if name in ("winargs", "verify"):
            s.add_argument("--run", required=True)
            s.add_argument("--lighting", required=True)
            s.add_argument("--log", required=True)
        if name == "winargs":
            s.add_argument("--tier", default="High")
            s.add_argument("--out-dir", required=True)
            s.add_argument("--width", type=int, default=OUT_WIDTH)
            s.add_argument("--fps", type=int, default=0)
            s.add_argument("--screen-width", type=int, default=WIN_SCREEN[0])
            s.add_argument("--screen-height", type=int, default=WIN_SCREEN[1])
            s.add_argument("--extra", default="", help="key=value[,key=value] extra game arguments")
        if name == "verify":
            s.add_argument("--dir", required=True)
            s.add_argument("--timed-out", action="store_true")
            s.add_argument("--exit-code", type=int, default=None)
    a = ap.parse_args(argv)
    return {"export": cmd_export, "check": cmd_check, "list": cmd_list, "winargs": cmd_winargs, "verify": cmd_verify}[a.cmd](a)


if __name__ == "__main__":
    sys.exit(main())
