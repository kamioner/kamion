"""Run via wgpy.cmd with tools/worldgen and private psutil on PYTHONPATH."""
import cProfile

import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import threading
import time

import psutil
import build_region as build

tile, mode = sys.argv[1:]
if mode not in ("cpu", "gpu") or tile not in ("bialystok-bojary", "dk65-01"):
    raise ValueError("expected tile and cpu/gpu")
os.environ["KAMION_OFFLINE"] = "1"

if mode == "gpu" and os.name == "nt" and Path(".gpu/lib/nvidia/cuda_nvrtc/bin").exists():
    dll = os.add_dll_directory(str(Path(".gpu/lib/nvidia/cuda_nvrtc/bin").resolve()))
evidence = Path("artifacts/codex-gpu-generator-s25")
prefix = evidence / f"{tile}-{mode}"
root = Path(".gpu") / prefix.name
root.mkdir(parents=True, exist_ok=False)
from streetscape import rail, water
rail.sources_path = lambda name: dest / "generated/rail_sources.json"
water.sources_path = lambda name: dest / "generated/water_sources.json"
protected = Path("Data").resolve()


def guard(event, args):
    if event == "open" and isinstance(args[0], (str, bytes)):
        if args[2] & (os.O_WRONLY | os.O_RDWR | os.O_CREAT | os.O_TRUNC):
            if Path(os.fsdecode(args[0])).resolve().is_relative_to(protected):
                raise PermissionError(args[0])


sys.addaudithook(guard)
encoding = []
cpu = build.terrain.encode_u16


def encode(z):
    start = time.perf_counter()
    if mode == "gpu":
        from gpu_height import checked_encode
        q, meta, used = checked_encode(cpu, z)
    else:
        q, meta = cpu(z)
        used = False
    encoding.append([used, time.perf_counter() - start])
    return q, meta


build.terrain.encode_u16 = encode
build.RAW_ROOT = root / "inputs"
build.osm_extract.CACHE_DIR = root / "osm"
build.osm_extract.CACHE_DIR.mkdir()
for src in build.DERIVED.glob("bialystok_layers*.pkl"):
    shutil.copyfile(src, build.osm_extract.CACHE_DIR / src.name)
region = Path("Data/Regions") / tile
dest = root / region
dest.mkdir(parents=True)
authored = region / "graph_filter.authored.json"
if authored.exists():
    shutil.copy(authored, dest)
sys.argv = ["build_region", "--region", tile, "--output-root", str(root)]
process = psutil.Process()
stop = threading.Event()
stages = []


def sample():
    while not stop.wait(.025):
        row = stages[-1]
        row[2] = max(row[2], process.memory_info().rss)


def mark(message, *args, **kwargs):
    if message.startswith("[build]"):
        stages.append([message[8:], time.perf_counter(), process.memory_info().rss])
    print(message, *args, **kwargs, flush=True)


build.print = mark
profile = cProfile.Profile()
with prefix.with_suffix(".dmon").open("w") as log:
    monitor = subprocess.Popen(["nvidia-smi", "dmon", "-s", "um", "-o", "T"], stdout=log)
    sampler = threading.Thread(target=sample)
    mark("[build] init")
    sampler.start()
    try:
        profile.runcall(build.main)
    finally:
        end = time.perf_counter()
        stop.set()
        sampler.join()
        monitor.terminate()
        monitor.wait()
        profile.dump_stats(str(root / "cpu.prof"))
rows = [[name, round(t2-t, 4), round(mem/2**20, 1)]
        for (name,t,mem), (_,t2,_) in zip(stages, stages[1:] + [["", end, 0]])]
hashes = {}
for path in (root / "Data").rglob("*"):
    if path.is_file() and "cache" not in path.parts:
        rel = path.relative_to(root)
        hashes[str(rel)] = [build.sha256_of(path), build.sha256_of(rel) if rel.exists() else None]
result = dict(encoding=encoding, seconds=end-stages[0][1], stages=rows, sha256=hashes)
prefix.with_suffix(".json").write_text(json.dumps(result, indent=2))
print(rows)
