"""ADR 0546. python tools/pcperf/ktl_gate.py ab.json > gate.json

Paths relative to manifest. Required example (extend route to the full #12 loop):
{"class":"zalecany","route":["a","b","a"],"classes":{"a":"town","b":"rural"},
 "baseline":{"player":"12/Game.exe","run":"old","weather":"clear",
             "tiles":{"a":"old/a","b":"old/b"},"library":"old/shared",
             "visited":["a","b","a"],"enter_s":[0,25,60],
             "cameras":{"polna":{"pose":[0,0,0,0,0,60],"png":"old/p.png"}}},
 "candidate":{...same fields, different player and pc-metrics run...},
 "review":{"polna":{"approved":true,"difference":"...","pair":["old sha256","new sha256"]}}}
Tile and library paths are disjoint files/directories of packed content.
enter_s uses frames.csv clock. Exit 2 invalid, 1 blocked, 0 pass.
"""
import argparse
import hashlib
import json
import math
from collections import defaultdict
from pathlib import Path

if __package__:
    from . import pc_metrics as pc
else:
    import pc_metrics as pc


def require(ok, message):
    if not ok:
        raise ValueError(message)


def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest()


def size(path):
    files = [path] if path.is_file() else path.rglob("*")
    value = sum(f.stat().st_size for f in files if f.is_file())
    require(value > 0, f"empty or missing {path}")
    return value


def measure(root, spec, side, budget):
    data = spec[side]
    route = spec["route"]
    times = data["enter_s"]
    require(len(route) >= 2 and route[0] == route[-1] and route == data["visited"] and len(times) == len(route)
            and set(route) == set(data["tiles"]) == set(spec["classes"]), "route coverage")
    require(all(math.isfinite(t) and t >= 0 for t in times)
            and all(a < b for a, b in zip(times, times[1:])), "visit times")
    run = pc.load_run(root / data["run"])
    report = pc.evaluate(run, budget, spec["class"])
    metrics = report["metrics"]
    samples = defaultdict(list)
    visit = 0
    require(times[0] <= metrics["warmup_s"], "route starts after warmup")
    seen = set()
    for f in run.frames:
        if f["t_s"] < times[0]:
            continue
        while visit + 1 < len(times) and f["t_s"] >= times[visit + 1]:
            visit += 1
        seen.add(visit)
        if f["t_s"] >= metrics["warmup_s"]:
            samples[spec["classes"][route[visit]]].append(f["frame_ms"])
    require(len(seen) == len(route) and set(samples) == set(spec["classes"].values()), "missing samples")
    paths = [root / v for v in [*data["tiles"].values(), data["library"]]]
    resolved = {p.resolve() for p in paths}
    require(len(resolved) == len(paths) and not any(resolved.intersection(p.parents) for p in resolved),
            "overlapping tile/library paths")
    require((root / data["player"]).stat().st_size > 0, "empty player")
    tiles = {k: size(root / v) for k, v in data["tiles"].items()}
    shared = size(root / data["library"])
    values = {"bytes": shared + sum(tiles.values()), "fps": metrics["mean_fps"],
              "gc": metrics["gc"]["collections_in_window"],
              "private_mb": metrics["process"]["private_mb"]["peak"],
              "ram_mb": metrics["process"]["working_set_mb"]["peak"],
              "vram_mb": metrics["process"]["gpu_dedicated_mb"]["peak"]}
    values.update({p: metrics["frame_ms"][p] for p in ("p50", "p95", "p99")})
    values.update({f"p95_ms/{k}": pc.summarize(v)["p95"] for k, v in samples.items()})
    require(all(math.isfinite(v) for v in values.values()), "missing metrics")
    return dict(player=digest(root / data["player"]), pc=report, tiles=tiles,
                library_bytes=shared, values=values)


def gate(path):
    root = path.parent
    spec = json.loads(path.read_bytes())
    budget = pc.load_budget(Path(__file__).parent / "budgets/pc-budgets.json")
    a, b = spec["baseline"], spec["candidate"]
    require((root / a["run"]).resolve() != (root / b["run"]).resolve(), "same run")
    require(a["weather"] == b["weather"] and a["weather"], "weather")
    old, new = (measure(root, spec, side, budget) for side in ("baseline", "candidate"))
    require(not any(m["pc"]["run"]["isEditor"] or m["pc"]["run"]["development"]
                    or m["pc"]["run"]["platform"] != "WindowsPlayer" for m in (old, new)), "release players")
    require((root / a["player"]).resolve() != (root / b["player"]).resolve(), "same player")
    for key in ("system", "display"):
        require(old["pc"][key] and old["pc"][key] == new["pc"][key], key)
    blocked = [name for name, result in (("#12", old), ("KTL", new)) if result["pc"]["verdict"] != "PASS"]
    delta = {k: v - old["values"][k] for k, v in new["values"].items()}
    blocked.extend(k for k, d in delta.items() if (d < 0 if k == "fps" else d > 0))
    blocked.extend(k for k, n in new["tiles"].items() if n > 2_000_000)
    if new["values"]["bytes"] > budget["diskGB"]["max"] * 10**9:
        blocked.append("disk")
    require(a["cameras"] and a["cameras"].keys() == b["cameras"].keys(), "camera coverage")
    cameras = {}
    for key, cam in a["cameras"].items():
        other = b["cameras"][key]
        require(cam["pose"] == other["pose"] and len(cam["pose"]) == 6, key)
        require(all(math.isfinite(x) for x in cam["pose"]), "invalid camera")
        pair = []
        dimensions = []
        require((root / cam["png"]).resolve() != (root / other["png"]).resolve(), "same image")
        for shot in (cam, other):
            png = root / shot["png"]
            with png.open("rb") as f:
                require(f.read(8) == b"\x89PNG\r\n\x1a\n", str(png))
                require(f.read(8) == bytes.fromhex("0000000d49484452"), "missing IHDR")
                dimensions.append(f.read(8))
                f.seek(-12, 2)
                require(f.read() == bytes.fromhex("0000000049454e44ae426082"), "truncated png")
            pair.append(digest(png))
        require(dimensions[0] == dimensions[1], "camera resolution")
        review = spec.get("review", {}).get(key, {})
        cameras[key] = dict(pair=pair, difference=review.get("difference"))
        if review.get("pair") != pair or review.get("approved") is not True or not review.get("difference"):
            blocked.append(key)
    return dict(verdict="FAIL" if blocked else "PASS", blocked=blocked, delta=delta,
                cameras=cameras, baseline=old, candidate=new)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("manifest", type=Path)
    try:
        result = gate(parser.parse_args().manifest)
        print(json.dumps(result, indent=2, allow_nan=False))
    except (OSError, ValueError, TypeError, KeyError, IndexError, AttributeError) as exc:
        print(json.dumps(dict(verdict="INVALID", reason=str(exc))))
        raise SystemExit(2)
    raise SystemExit(int(bool(result["blocked"])))
