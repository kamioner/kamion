"""Compare pinned branch edits and exercise the real wave signature on a fixture."""
import itertools
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

from tools.worldgen import wave_preflight as wave


HERE = Path(__file__).resolve().parent


def git(*args):
    return subprocess.check_output(["git", *args])


def put(path, data):
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_bytes(data)


def read(ref, path):
    return git("show", f"{ref}:{path}")


def compared_files(main, ref):
    return set(git("diff", "--name-only", f"{main}...{ref}").decode().splitlines())


def merge_conflicts(root, pairs, files):
    for (a, ar, _), (b, br, _) in pairs:
        right_files = (set(git("diff", "--name-only", f"{ar}...{br}").decode().splitlines())
                       if b == "main" else files[b])
        common = sorted((files[a] & right_files) - {"STATUS.md"})
        if not common:
            continue
        base = git("merge-base", ar, br).decode().strip()
        for path in common:
            for name, ref in zip(("left", "base", "right"), (ar, base, br)):
                put(root / name, read(ref, path))
            result = subprocess.run(
                ["git", "merge-file", "-p", "left", "base", "right"],
                cwd=root, capture_output=True, check=False,
            )
            if result.returncode not in range(128):
                raise RuntimeError(result.stderr.decode(errors="replace"))
            state = "CONFLICT" if result.returncode else "CLEAN"
            print(f"{a} {b} {state:8} {path}")


def signatures(root, refs, files):
    wave.ROOT = root
    wave.REGIONS = root / "Data/Regions"
    wave.DERIVED = root / "fixture-output"
    wave.NAV = root / "nav"
    wave.SCENES = root / "scenes"
    wave.MANIFESTS = root / "manifests"
    wave.fetch_osm.MANIFEST = root / "osm.json"
    wave.seam_taper.neighbours = lambda *_: []
    plan = root / "plan"
    kinds = ("prepare", "pilot", "anchor", "world", "tile")
    fixtures = ("bialystok-industrial-c", "dk65-04", "s8-09", "dw671-tykocin-01", "control")
    for p in ("osm.json", "art-source/world/cc0/cc0_manifest.json", "scripts/export-route.py",
              "scripts/import-region.ps1"):
        put(root / p, b"fixed")
    put(plan / "cache.csv", b"manifest\n")
    for tile in fixtures:
        for p in ("roads.graph.json", "route_start.json", "generated/world_manifest.json"):
            put(wave.REGIONS / tile / p, b"fixed")
        for p in (wave.NAV / f"{tile}.bytes", wave.NAV / f"{tile}_route.bytes",
                  wave.SCENES / tile / "world.unity", wave.DERIVED / tile / "world/chunk_0_0.glb",
                  wave.DERIVED / tile / "world/chunk_0_0.low.glb"):
            put(p, b"fixed")
    print("\nWave stamp changed (1=yes), branch deltas over fixed products:")
    print("branch tile prepare pilot anchor world tile")
    for name, ref, base in refs:
        paths = sorted(p for p in files[name] if p.startswith(("Data/Regions/", "tools/worldgen/", "art-source/")))
        for p in paths:
            if subprocess.run(["git", "cat-file", "-e", f"{base}:{p}"], capture_output=True).returncode == 0:
                put(root / p, read(base, p))
        before = [[wave.signature(plan, k, [tile]) for k in kinds] for tile in fixtures]
        for p in paths:
            put(root / p, read(ref, p))
        for tile, old in zip(fixtures, before):
            after = [wave.signature(plan, k, [tile]) for k in kinds]
            print(name, tile, *(int(a != b) for a, b in zip(old, after)))
        for p in paths:
            (root / p).unlink()
    print("\nSingle inputs with all products unchanged (world/tile):")
    for path, tile in (
        ("Data/Regions/dk65-04/forest_chm.png", "dk65-04"),
        ("Data/Regions/dk65-04/forest_chm.json", "dk65-04"),
        ("art-source/world/landmarks/radule_church/radule_church.glb", "s8-09"),
        ("plan/terrain-seam.json", "control"),
        ("plan/terrain-lighting.json", "control"),
    ):
        put(root / path, b"A")
        before = [wave.signature(plan, k, [tile]) for k in ("world", "tile")]
        put(root / path, b"B")
        after = [wave.signature(plan, k, [tile]) for k in ("world", "tile")]
        print(path, *(int(a != b) for a, b in zip(before, after)))
        (root / path).unlink()


def main():
    lines = [line.split() for line in (HERE / "refs.txt").read_text().splitlines()]
    main_ref = lines[0][1]
    refs = [(name.split("-")[1], ref, base) for name, ref, base in lines[2:]]
    files = {name: compared_files(main_ref, ref) for name, ref, _ in refs}
    print(f"{len(refs)} branch heads pinned against main {main_ref}")
    print("Already ancestors of pinned main:", [
        name for name, ref, _ in refs
        if subprocess.run(["git", "merge-base", "--is-ancestor", ref, main_ref]).returncode == 0
    ])
    with TemporaryDirectory(dir=HERE) as tmp:
        print("Pairwise three-way merge by path (real pair merge base, excluding STATUS.md):")
        merge_conflicts(Path(tmp), itertools.combinations(refs, 2), files)
        print("\nOverlapping paths against pinned main:")
        merge_conflicts(Path(tmp), ((ref, ("main", main_ref, None)) for ref in refs), files)
        signatures(Path(tmp), refs, files)


if __name__ == "__main__":
    main()
