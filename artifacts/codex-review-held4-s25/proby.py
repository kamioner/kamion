import ast
import hashlib
import os
import subprocess
from pathlib import Path
from tempfile import TemporaryDirectory
from zipfile import ZipFile

from tools.worldgen import wave_preflight as wave
from tools.worldgen.sources import atomic_output, sha256_of

BASE = "d58acb6d8"
BRANCHES = (186, 191, 192, 193, 194, 195, 196, 197, 198, 199, 201, 206, 203, 183, 180)

def git(*args):
    return subprocess.check_output(["git", *args])

def read(ref, path):
    return git("show", f"{ref}:{path}")

def function(ref, path, name, namespace):
    tree = ast.parse(read(ref, path))
    node = next(n for n in tree.body if isinstance(n, ast.FunctionDef) and n.name == name)
    exec(compile(ast.Module(body=[node], type_ignores=[]), path, "exec"), namespace)
    return namespace[name]

def stamps(root):
    print("B-186..B-180 | prepare pilot anchor world tile | changed worldgen Python paths")
    wave.ROOT = root
    wave.REGIONS = root / "regions"
    wave.DERIVED = root / "external"
    wave.NAV = root / "nav"
    wave.SCENES = root / "scenes"
    wave.MANIFESTS = root / "manifest"
    wave.fetch_osm.MANIFEST = root / "osm.json"
    wave.seam_taper.neighbours = lambda *_: []
    plan = root / "plan"
    tile = "fixture"
    def put(path, data):
        path.parent.mkdir(parents=True, exist_ok=True)
        path.write_bytes(data)
    for path in ("plan/cache.csv", "osm.json", "art-source/world/cc0/cc0_manifest.json",
                 "scripts/export-route.py", "scripts/import-region.ps1", "regions/fixture/roads.graph.json",
                 "regions/fixture/route_start.json", "regions/fixture/generated/world_manifest.json",
                 "external/fixture/world/chunk_0_0.glb", "external/fixture/world/chunk_0_0.low.glb",
                 "nav/fixture.bytes", "nav/fixture_route.bytes", "scenes/fixture/fixture.unity"):
        put(root / path, b"fixture")
    put(plan / "cache.csv", b"manifest\n")
    kinds = ("prepare", "pilot", "anchor", "world", "tile")
    observe = lambda: [wave.signature(plan, kind, [tile]) for kind in kinds]
    for n in BRANCHES:
        ref = f"codex-b{n}-s25"
        paths = git("diff", "--name-status", f"{BASE}...{ref}", "--", "tools/worldgen").decode().splitlines()
        paths = [line.split("\t") for line in paths if line.endswith(".py")]
        for action, path in paths:
            if action == "M":
                put(root / path, read(BASE, path))
        before = observe()
        for action, path in paths:
            put(root / path, read(ref, path))
        after = observe()
        print(f"B-{n} | {' '.join(str(int(a != b)) for a, b in zip(before, after))} | {len(paths)}")
        for _, path in paths:
            (root / path).unlink()

def caches(root):
    path = root / "record"
    path.write_bytes(b"old")
    verify = function("codex-b199-s25", "tools/worldgen/wave_inputs.py", "verify_cache_file",
                      {"sha256_of": sha256_of})
    record = {"local_path": path.name, "sha256": sha256_of(path), "size_bytes": 3}
    cache = {}
    verify(path, record, cache)
    info = path.stat()
    path.write_bytes(b"new")
    os.utime(path, ns=(info.st_atime_ns, info.st_mtime_ns))
    def accepted(hashes):
        try:
            verify(path, record, hashes)
        except ValueError:
            return False
        return True
    print(f"B-199 | SHA changed={sha256_of(path) != record['sha256']} | "
          f"shared cache accepted={accepted(cache)} | cold accepted={accepted({})}")
    assert sha256_of(path) != record["sha256"] and accepted(cache) and not accepted({})

    import shutil
    import zipfile
    ns = dict(Path=Path, atomic_output=atomic_output, hashlib=hashlib, shutil=shutil, zipfile=zipfile)
    core = function("codex-b195-s25", "tools/worldgen/build_region.py", "extract_from_zip", ns)
    out = root / "Data" / "raw" / "gugik" / "bdot10k-9999" / "gpkg"
    out.mkdir(parents=True)
    name = "fixtureBDOT10k.9999__OT_BUBD_A.gpkg"
    (out / name).write_bytes(b"old")
    archive = root / "input.zip"
    with ZipFile(archive, "w") as stream:
        stream.writestr(name, b"new")
    class Packages:
        def package_files(self, *_):
            return [archive]
    ring = function("codex-b195-s25", "tools/worldgen/streetscape/far_field.py", "_bdot_layer_file",
                    dict(Path=Path, REPO=root, PW=Packages()))
    actual_core = core(archive, "__OT_BUBD_A.gpkg", out).read_bytes()
    actual_ring = ring("9999", "OT_BUBD_A").read_bytes()
    print(f"B-195 | core={actual_core!r} | ring={actual_ring!r}")
    assert actual_core == b"new" and actual_ring == b"old"

artifacts = Path("artifacts/codex-review-held4-s25").resolve()
with TemporaryDirectory(dir=artifacts) as tmp:
    stamps(Path(tmp))
with TemporaryDirectory(dir=artifacts) as tmp:
    caches(Path(tmp))
