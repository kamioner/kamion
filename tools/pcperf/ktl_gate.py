"""ADR 0546 — bramka migracji KTL względem playera #12.

  python tools/pcperf/ktl_gate.py ab.json [--out artifacts/ktl-20] [--loop 12]

Manifest (ścieżki względem katalogu pliku):
{"class":"zalecany","loop":"12","route":["a","b","a"],"classes":{"a":"town","b":"rural"},
 "baseline":{"player":"12/Kamion.exe","run":"old","weather":"clear",
             "tiles":{"a":"old/a","b":"old/b"},"library":"old/shared",
             "visited":["a","b","a"],"enter_s":[0,25,60],
             "cameras":{"dk65_polna":{"pose":[0,0,0,0,0,60],"png":"old/p.png"}}},
 "candidate":{... te same pola, inny player i katalog pc-metrics ...},
 "review":{"dk65_polna":{"approved":true,"difference":"...","pair":["sha-old","sha-new"]}}}

Dwa osobne playery Windows, ta sama pogoda, zamknięta trasa, kamery, GC, RAM, VRAM,
FPS i rozmiar kafli z biblioteką. Raport JSON i Markdown: pc-budgets, p95 per klasa
kafla, lista różnic względem #12. Wydanie wymaga gate_eligible obu pomiarów.
Kod 0 = PASS, 1 = blokada wydania, 2 = wejście nieważne.
Limit 2 000 000 B/kafel i progi pc-budgets są WORKING_VALUE.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import math
import struct
import sys
from collections import defaultdict
from pathlib import Path

HERE = Path(__file__).resolve().parent
if __package__:
    from . import pc_metrics as pc
else:
    if str(HERE) not in sys.path:
        sys.path.insert(0, str(HERE))
    import pc_metrics as pc  # noqa: E402

TILE_MAX_BYTES = 2_000_000  # WORKING_VALUE, karty jakości KTL / ADR 0546
LOOP_CAMERAS = ("dk65_polna", "dk65_fields_nw", "goniadzka_above")
BUDGET_PATH = HERE / "budgets" / "pc-budgets.json"
MACHINES_PATH = HERE / "budgets" / "pc-machines.json"
PETLA_PATH = HERE.parents[1] / "Data" / "build_regions.petla.json"
HIGHER_BETTER = frozenset({"fps"})


def require(ok, message):
    if not ok:
        raise ValueError(message)


def is_number(value):
    return isinstance(value, (int, float)) and not isinstance(value, bool) and math.isfinite(value)


def fmt_num(value):
    if isinstance(value, float):
        text = f"{value:.4f}".rstrip("0").rstrip(".")
        return "0" if text in ("", "-0") else text
    return str(value)


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def size(path):
    files = [path] if path.is_file() else path.rglob("*")
    value = sum(f.stat().st_size for f in files if f.is_file())
    require(value > 0, f"empty or missing {path}")
    return value


def loop12_route():
    require(PETLA_PATH.is_file(), f"missing {PETLA_PATH}")
    regions = json.loads(PETLA_PATH.read_text(encoding="utf-8"))["regions"]
    require(isinstance(regions, list) and len(regions) >= 2, "loop 12 regions")
    require(len(regions) == len(set(regions)), "loop 12 duplicate")
    return [*regions, regions[0]]


def png_info(path):
    with path.open("rb") as stream:
        header = stream.read(24)
        require(len(header) == 24, f"truncated png {path}")
        require(header[:8] == b"\x89PNG\r\n\x1a\n", str(path))
        require(header[8:16] == bytes.fromhex("0000000d49484452"), "missing IHDR")
        dimensions = header[16:24]
        width, height = struct.unpack(">II", dimensions)
        require(width > 0 and height > 0, f"invalid png dimensions {path}")
        stream.seek(-12, 2)
        require(stream.tell() >= 24, f"truncated png {path}")
        require(stream.read() == bytes.fromhex("0000000049454e44ae426082"), "truncated png")
    return dimensions


def player_sha(path, run_dir):
    sha = digest(path)
    meta_path = run_dir / pc.PROCESS_META_NAME
    if meta_path.is_file():
        meta = json.loads(meta_path.read_text(encoding="utf-8-sig"))
        declared = meta.get("exeSha256")
        if declared is not None and declared != "":
            require(isinstance(declared, str) and declared.lower() == sha, f"player hash mismatch {path}")
    return sha


def measure(root, spec, side, budget, machines):
    data = spec[side]
    route = spec["route"]
    times = data["enter_s"]
    require(len(route) >= 2 and route[0] == route[-1] and route == data["visited"] and len(times) == len(route)
            and set(route) == set(data["tiles"]) == set(spec["classes"]), "route coverage")
    require(all(isinstance(spec["classes"][tile], str) and spec["classes"][tile] for tile in route), "tile class")
    require(all(is_number(t) and t >= 0 for t in times)
            and all(a < b for a, b in zip(times, times[1:])), "visit times")
    run_dir = root / data["run"]
    run = pc.load_run(run_dir)
    report = pc.evaluate(run, budget, spec["class"], machines=machines, budget_path=BUDGET_PATH)
    require(report["verdict"] != "INVALID", f"{side} pc-metrics INVALID: {'; '.join(report['invalid_reasons'])}")
    metrics = report["metrics"]
    require(metrics and metrics.get("frame_ms"), "missing frame metrics")
    samples = defaultdict(list)
    visit = 0
    require(times[0] <= metrics["warmup_s"], "route starts after warmup")
    require(run.frames and run.frames[-1]["t_s"] >= times[-1], "route ends after recording")
    seen = set()
    for frame in run.frames:
        if frame["t_s"] < times[0]:
            continue
        while visit + 1 < len(times) and frame["t_s"] >= times[visit + 1]:
            visit += 1
        seen.add(visit)
        if frame["t_s"] >= metrics["warmup_s"]:
            samples[spec["classes"][route[visit]]].append(frame["frame_ms"])
    require(len(seen) == len(route) and set(samples) == set(spec["classes"].values()), "missing samples")
    paths = [root / value for value in [*data["tiles"].values(), data["library"]]]
    resolved = {path.resolve() for path in paths}
    require(len(resolved) == len(paths) and not any(resolved.intersection(path.parents) for path in resolved),
            "overlapping tile/library paths")
    player = root / data["player"]
    require(player.is_file() and player.stat().st_size > 0, "empty player")
    tiles = {key: size(root / value) for key, value in data["tiles"].items()}
    shared = size(root / data["library"])
    values = {
        "bytes": shared + sum(tiles.values()),
        "fps": metrics["mean_fps"],
        "gc": metrics["gc"]["collections_in_window"],
        "private_mb": metrics["process"]["private_mb"]["peak"],
        "ram_mb": metrics["process"]["working_set_mb"]["peak"],
        "vram_mb": metrics["process"]["gpu_dedicated_mb"]["peak"],
    }
    values.update({key: metrics["frame_ms"][key] for key in ("p50", "p95", "p99")})
    values.update({f"p95_ms/{key}": pc.summarize(series)["p95"] for key, series in samples.items()})
    require(all(is_number(value) for value in values.values()),
            "missing metrics")
    class_p95 = {key: {"samples": len(series), "p95": pc.summarize(series)["p95"]}
                 for key, series in samples.items()}
    return dict(player=player_sha(player, run_dir), pc=report, tiles=tiles,
                library_bytes=shared, values=values, class_p95=class_p95)


def differences(old, new):
    rows = []
    for key, candidate in new["values"].items():
        baseline = old["values"][key]
        delta = candidate - baseline
        worse = delta < 0 if key in HIGHER_BETTER else delta > 0
        rows.append({"metric": key, "baseline": baseline, "candidate": candidate,
                     "delta": delta, "regression": worse})
    return rows


def render_md(result):
    lines = [
        "# Bramka migracji KTL (ADR 0546)",
        "",
        f"**Werdykt: {result['verdict']}**",
        f"Klasa `{result['class']}` · pogoda `{result['weather']}` · pętla `{result['loop']}`",
        "Progi pc-budgets i limit 2 000 000 B/kafel są `WORKING_VALUE`.",
        "",
        "## Budżet PC",
        "",
        "| Player | SHA-256 | Werdykt | gate_eligible | rodzaj |",
        "|---|---|---|---|---|",
    ]
    for name, side in (("#12", result["baseline"]), ("KTL", result["candidate"])):
        report = side["pc"]
        lines.append(
            f"| {name} | `{side['player'][:12]}` | {report['verdict']} | {report.get('gate_eligible')} | {report.get('measurement_kind')} |"
        )
    lines += ["", "### Kontrole klasy", ""]
    for name, side in (("#12", result["baseline"]), ("KTL", result["candidate"])):
        lines.append(f"**{name}**")
        for check in side["pc"].get("checks") or []:
            eff = f" (eff {check['max_effective']})" if "max_effective" in check else ""
            lines.append(f"- {check['metric']}: {check['value']} / {check['max']}{eff} → {check['status']}")
        lines.append("")
    lines += ["## p95 per klasa kafla", "",
              "| Klasa | #12 p95 ms | KTL p95 ms | #12 próbki | KTL próbki |",
              "|---|---:|---:|---:|---:|"]
    classes = sorted(set(result["baseline"]["class_p95"]) | set(result["candidate"]["class_p95"]))
    for key in classes:
        old = result["baseline"]["class_p95"].get(key) or {}
        new = result["candidate"]["class_p95"].get(key) or {}
        lines.append(
            f"| {key} | {old.get('p95')} | {new.get('p95')} | {old.get('samples')} | {new.get('samples')} |"
        )
    lines += ["", "## Różnice względem #12", "",
              "| Metryka | #12 | KTL | delta | regresja |",
              "|---|---:|---:|---:|---|"]
    for row in result["differences"]:
        flag = "TAK" if row["regression"] else "nie"
        lines.append(
            f"| {row['metric']} | {fmt_num(row['baseline'])} | {fmt_num(row['candidate'])} | {fmt_num(row['delta'])} | {flag} |"
        )
    lines += ["", "## Rozmiar z biblioteką", "",
              f"- #12: {result['baseline']['values']['bytes']} B "
              f"(biblioteka {result['baseline']['library_bytes']} B)",
              f"- KTL: {result['candidate']['values']['bytes']} B "
              f"(biblioteka {result['candidate']['library_bytes']} B)",
              f"- limit kafla: {result['tile_max_bytes']} B (`WORKING_VALUE`)",
              f"- limit dysku: {result['disk_limit_bytes']} B",
              ""]
    lines.append("| Kafel | #12 B | KTL B | limit |")
    lines.append("|---|---:|---:|---|")
    for tile in result["baseline"]["tiles"]:
        ktl_size = result["candidate"]["tiles"][tile]
        status = "FAIL" if ktl_size > result["tile_max_bytes"] else "OK"
        lines.append(
            f"| {tile} | {result['baseline']['tiles'][tile]} | {ktl_size} | {status} |"
        )
    lines += ["", "## Kamery", ""]
    for key, camera in result["cameras"].items():
        review = camera.get("difference") or "brak opisu"
        lines.append(f"- `{key}`: {review} · para `{camera['pair'][0][:12]}` / `{camera['pair'][1][:12]}`")
    lines += ["", "## Blokady wydania", ""]
    if result["blocked"]:
        lines.extend(f"- {item}" for item in result["blocked"])
    else:
        lines.append("- brak")
    lines.append("")
    return "\n".join(lines)


def gate(path, loop=None):
    root = path.parent
    spec = json.loads(path.read_bytes())
    budget = pc.load_budget(BUDGET_PATH)
    machines = pc.load_machines(MACHINES_PATH) if MACHINES_PATH.is_file() else None
    wanted = loop or spec.get("loop")
    if wanted:
        require(wanted == "12", "unknown loop")
        require(spec["route"] == loop12_route(), "loop 12 route")
        cameras = spec["baseline"]["cameras"]
        require(all(name in cameras for name in LOOP_CAMERAS), "loop 12 cameras")
    baseline, candidate = spec["baseline"], spec["candidate"]
    require((root / baseline["run"]).resolve() != (root / candidate["run"]).resolve(), "same run")
    require(baseline["weather"] == candidate["weather"] and baseline["weather"], "weather")
    old, new = (measure(root, spec, side, budget, machines) for side in ("baseline", "candidate"))
    require(not any(item["pc"]["run"]["isEditor"] or item["pc"]["run"]["development"]
                    or item["pc"]["run"]["platform"] != "WindowsPlayer" for item in (old, new)),
            "release players")
    require((root / baseline["player"]).resolve() != (root / candidate["player"]).resolve(), "same player")
    for key in ("system", "display"):
        require(old["pc"][key] and old["pc"][key] == new["pc"][key], key)
    blocked = [name for name, result in (("#12", old), ("KTL", new)) if result["pc"]["verdict"] != "PASS"]
    blocked.extend(f"{name}-ineligible" for name, result in (("#12", old), ("KTL", new))
                   if not result["pc"].get("gate_eligible"))
    delta = {key: value - old["values"][key] for key, value in new["values"].items()}
    blocked.extend(key for key, change in delta.items() if (change < 0 if key in HIGHER_BETTER else change > 0))
    blocked.extend(key for key, size_b in new["tiles"].items() if size_b > TILE_MAX_BYTES)
    disk_max = budget["diskGB"]["max"]
    require(is_number(disk_max) and disk_max > 0, "invalid diskGB.max")
    disk_limit = disk_max * 10**9
    if new["values"]["bytes"] > disk_limit:
        blocked.append("disk")
    require(baseline["cameras"] and baseline["cameras"].keys() == candidate["cameras"].keys(), "camera coverage")
    reviews = spec.get("review")
    if reviews is None:
        require("review" not in spec, "review")
        reviews = {}
    require(isinstance(reviews, dict), "review")
    cameras = {}
    for key, camera in baseline["cameras"].items():
        other = candidate["cameras"][key]
        require(camera["pose"] == other["pose"] and len(camera["pose"]) == 6, key)
        require(all(is_number(value) for value in camera["pose"])
                and all(is_number(value) for value in other["pose"]), "invalid camera")
        require((root / camera["png"]).resolve() != (root / other["png"]).resolve(), "same image")
        pair = []
        dimensions = []
        for shot in (camera, other):
            png = root / shot["png"]
            dimensions.append(png_info(png))
            pair.append(digest(png))
        require(dimensions[0] == dimensions[1], "camera resolution")
        review = reviews.get(key, {})
        require(isinstance(review, dict), "review entry")
        diff = review.get("difference")
        cameras[key] = dict(pair=pair, difference=diff)
        if review.get("pair") != pair or review.get("approved") is not True or not isinstance(diff, str) or not diff.strip():
            blocked.append(key)
    verdict = "FAIL" if blocked else "PASS"
    result = {
        "verdict": verdict, "blocked": blocked, "delta": delta, "differences": differences(old, new),
        "cameras": cameras, "baseline": old, "candidate": new, "weather": baseline["weather"],
        "class": spec["class"], "loop": wanted or "closed", "disk_limit_bytes": disk_limit,
        "tile_max_bytes": TILE_MAX_BYTES,
    }
    result["report_md"] = render_md(result)
    return result


def write_out(directory, result):
    directory.mkdir(parents=True, exist_ok=True)
    payload = {key: value for key, value in result.items() if key != "report_md"}
    (directory / "gate.json").write_text(json.dumps(payload, indent=2, allow_nan=False), encoding="utf-8")
    (directory / "gate.md").write_text(result["report_md"], encoding="utf-8")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("manifest", type=Path)
    parser.add_argument("--out", type=Path)
    parser.add_argument("--loop", choices=["12"])
    args = parser.parse_args()
    try:
        result = gate(args.manifest, loop=args.loop)
        printable = {key: value for key, value in result.items() if key != "report_md"}
        print(json.dumps(printable, indent=2, allow_nan=False))
        if args.out:
            write_out(args.out, result)
    except (OSError, ValueError, TypeError, KeyError, IndexError, AttributeError) as exc:
        print(json.dumps(dict(verdict="INVALID", reason=str(exc))))
        raise SystemExit(2)
    raise SystemExit(int(bool(result["blocked"])))
