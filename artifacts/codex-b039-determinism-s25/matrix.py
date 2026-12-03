"""Run the B-039 matrix in fresh physical copies and compare files by SHA-256."""

import argparse
import hashlib
import itertools
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import time

REGION = 'bialystok-industrial-c'
REGION_DIR = Path('Data/Regions') / REGION
DERIVED = Path('Data/raw/derived') / REGION
TREES = (
    'tools/worldgen', 'tools/blender/world', 'docs/reports/map', 'Data/Admin', 'Data/Regions', 'Data/SourceManifests',
    'art-source/world', 'Data/raw/osm',
    'Data/raw/gugik/bdot10k-2002', 'Data/raw/gugik/bdot10k-2061',
    'Data/raw/gugik/lod1-2024-2002', 'Data/raw/gugik/lod1-2024-2061',
)
FILES = (
    DERIVED / 'heightmap_2049.r16',
)


def digest(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def inventory(root, paths):
    files = set()
    for relative in paths:
        path = root / relative
        if path.is_file():
            files.add(path)
        elif path.is_dir():
            files.update(p for p in path.rglob('*') if p.is_file())
    return {p.relative_to(root).as_posix(): digest(p) for p in sorted(files)}


def write_json(path, value):
    path.write_text(json.dumps(value, sort_keys=True, indent=2) + '\n', encoding='utf-8')


def prepare(source, target):
    target.mkdir()
    for relative in TREES:
        shutil.copytree(source / relative, target / relative,
                        ignore=shutil.ignore_patterns('.venv', '__pycache__', '.pytest_cache'))
    for relative in FILES:
        destination = target / relative
        destination.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(source / relative, destination)


def build(snapshot, far_field_only=False):
    if not snapshot.is_relative_to(Path.cwd().resolve() / 'artifacts'):
        raise ValueError('snapshot must be beneath worktree artifacts')
    os.chdir(snapshot)
    sys.path.insert(0, str(snapshot / 'tools/worldgen'))
    from roads import build_world

    assert build_world.REPO == snapshot
    if not (snapshot / 'Data/Admin/powiaty_prg.geojson').is_file():
        raise FileNotFoundError('missing administrative boundaries in snapshot')
    world = snapshot / 'exports/world'
    if far_field_only:
        from streetscape import far_field

        far_field.build_far_field(REGION, out_root=world)
        return
    # Keep KRTG and its separate inputs outside the streetscape measurement.
    build_world.build(REGION, out_root=world, route_graph=False)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--out', type=Path)
    parser.add_argument('--wgpy', type=Path)
    parser.add_argument('--snapshot', type=Path)
    parser.add_argument('--far-field-only', action='store_true')
    parser.add_argument('--resume-far-field', metavar='RUN',
                        help='finish far field in a snapshot with a completed near export')
    parser.add_argument('--seeds', nargs='+', type=int, default=[1, 42])
    args = parser.parse_args()
    if args.snapshot:
        build(args.snapshot.resolve(), args.far_field_only)
        return 0

    if not args.out or not args.wgpy:
        parser.error('--out and --wgpy are required for a matrix run')
    source = Path.cwd().resolve()
    root = args.out.resolve()
    if not root.is_relative_to(source / 'artifacts'):
        parser.error('--out must be beneath worktree artifacts')
    root.mkdir(exist_ok=True)
    template = root / 'inputs'
    if not args.resume_far_field:
        prepare(source, template)
    inputs = inventory(template, (*TREES, *FILES))
    write_json(root / 'inputs.sha256.json', inputs)
    output_paths = ('exports', REGION_DIR / 'generated', 'art-source/world',
                    f'Data/SourceManifests/{REGION}-far-field.manifest.json', DERIVED / 'world')
    initial = inventory(template, output_paths)
    runs = {}
    for seed, repeat in itertools.product(args.seeds, (1, 2)):
        name = f'seed-{seed}-run-{repeat}'
        snapshot = root / name
        resume = name == args.resume_far_field
        if resume:
            if not (snapshot / 'exports/world/terrain_conformed.npy').is_file():
                raise FileNotFoundError(f'{name}: missing completed near export')
        else:
            shutil.copytree(template, snapshot)
        env = dict(os.environ, PYTHONHASHSEED=str(seed), PYTHONUNBUFFERED='1', PYTHONDONTWRITEBYTECODE='1')
        for var in ('WORLDGEN_DUMP_WALLS', 'KAMION_SRC_TALLY'):
            env.pop(var, None)
        print(f'{name}: {"resume far field" if resume else "start"}', flush=True)
        start = time.monotonic()
        cmd = ['cmd.exe', '/d', '/c', str(args.wgpy.resolve()), str(Path(__file__).resolve()),
               '--snapshot', str(snapshot)]
        if resume:
            cmd.append('--far-field-only')
        suffix = '-far-field' if resume else ''
        with (root / f'{name}{suffix}.log').open('wb') as log:
            subprocess.run(cmd, env=env, stdout=log, stderr=subprocess.STDOUT, check=True)
        hashes = inventory(snapshot, output_paths)
        if not any(path.startswith('exports/world/chunk_') for path in hashes):
            raise RuntimeError(f'{name}: missing chunk export')
        runs[name] = hashes
        write_json(root / f'{name}.sha256.json', hashes)
        print(f'{name}: {len(hashes)} files, {time.monotonic() - start:.1f} s', flush=True)

    # Compare every output path, including outputs missing from one run.
    paths = sorted(set().union(*(h.keys() for h in runs.values()), initial))
    comparisons = []
    for (name_a, a), (name_b, b) in itertools.combinations(runs.items(), 2):
        differences = [p for p in paths if a.get(p) != b.get(p)]
        comparisons.append({'a': name_a, 'b': name_b, 'files': len(a.keys() | b.keys()),
                            'differences': differences, 'first_difference': differences[0] if differences else None})
    write_json(root / 'matrix.json', comparisons)
    return int(any(c['differences'] for c in comparisons))


if __name__ == '__main__':
    sys.exit(main())
