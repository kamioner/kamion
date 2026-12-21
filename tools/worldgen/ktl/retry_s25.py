"""Uruchamiaj przez wgpy.cmd z katalogu worktree partii KTL2."""
import csv
import functools
import json
import msvcrt
import sys
from pathlib import Path

here = Path(__file__).resolve().parent
if not (here/'extended.csv').exists():
    here = Path(r'C:\Users\matma\Documents\Claude\kamion\artifacts\codex-etap3-dane-s25')
root = Path.cwd()
sys.path[:0] = [str(root/'tools/worldgen/ktl'), str(here.parent/'codex-ktl-q4-05-s25/deps')]
import export_batch as batch

with (here/'extended.csv').open() as f:
    coverage = {r['tile']:r for r in csv.DictReader(f)}
extras = {tuple(batch.grid.bbox_of(t)):set(ids)
          for t,ids in json.loads((here/'extra.json').read_text()).items()}
original = batch.needed_sheets
availability = batch.availability
write = batch.write_manifest

def sheets(bbox):
    return original(bbox) | extras.get(tuple(bbox),set())

def checked(tile):
    info = availability(tile)
    count = int(coverage[tile]['nodata_nodes'])
    if count:
        info['ready'] = False
        info['reasons'].append(f'nodata:{count}')
    return info

def locked(directory,reports):
    with (directory/'.ktl2-manifest.lock').open('a+b') as lock:
        lock.seek(0)
        msvcrt.locking(lock.fileno(),msvcrt.LK_LOCK,1)
        try:
            return write(directory,reports)
        finally:
            lock.seek(0)
            msvcrt.locking(lock.fileno(),msvcrt.LK_UNLCK,1)

if __name__=='__main__':
    batch.cached_pbf=functools.cache(batch.cached_pbf)
    batch.needed_sheets=sheets
    batch.availability=checked
    batch.write_manifest=locked
    raise SystemExit(batch.main())

