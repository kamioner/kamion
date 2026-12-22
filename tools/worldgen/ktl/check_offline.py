"""Kontrola offline plików KTL2 zapisanych przez schema.encode.

C# KtlReader ma inny katalog sekcji (<HHIIIII); te pliki czyta schema.decode.
"""
from __future__ import annotations

import argparse
import hashlib
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
WORLDGEN = ROOT / "tools" / "worldgen"
for extra in (WORLDGEN, WORLDGEN / "ktl", ROOT / "artifacts" / "codex-etap3-plan-s25" / "deps"):
    path = str(extra)
    if path not in sys.path:
        sys.path.insert(0, path)

from ktl import schema

EXPECTED = {1, 2, 3, 4, 5, 7}


def check_tile(directory: Path, tile: str) -> dict:
    path = directory / f"{tile}.ktl"
    blob = path.read_bytes()
    header, sections = schema.decode(blob)
    missing = EXPECTED - set(sections)
    if missing:
        raise ValueError(f"{tile} missing sections {sorted(missing)}")
    return {
        "tile": tile,
        "bytes": len(blob),
        "sha256": hashlib.sha256(blob).hexdigest(),
        "generator": header.generator_version,
        "library": header.library_version,
        "sections": sorted(sections),
    }


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dir", type=Path, required=True)
    parser.add_argument("tiles", nargs="+")
    args = parser.parse_args(argv)
    for tile in args.tiles:
        row = check_tile(args.dir, tile)
        print(f"{row['tile']} {row['bytes']} B {row['sha256']} sections={row['sections']}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
