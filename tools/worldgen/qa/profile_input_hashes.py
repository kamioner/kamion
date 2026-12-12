"""Profile read-only inputs in a dedicated process. Run with -m tools.worldgen.qa.profile_input_hashes."""
import argparse
import json
import sys
from contextlib import redirect_stdout
from pathlib import Path
from unittest.mock import patch

from .. import wave_inputs, wave_preflight


def _summary(reads):
    seen = set()
    total = redundant = 0
    for path, size in reads:
        total += size
        if path in seen:
            redundant += size
        seen.add(path)
    return dict(calls=len(reads), bytes=total, unique_paths=len(seen), redundant_bytes=redundant)


def _observe(original, reads):
    def measure(path):
        digest = original(path)
        reads.append((path.resolve(), path.stat().st_size))
        return digest

    return measure


def profile_inputs(plan, tiles):
    """Count complete SHA reads of stable files. Patches are process-wide."""
    counties = []
    regional = []
    argv = ["wave_preflight", "inputs", str(plan), "--tiles", *tiles]
    if any(arg.startswith("-") for arg in argv[4:]):
        raise ValueError("Expected tile names only")
    with (
        patch.object(sys, "argv", argv),
        patch.object(wave_preflight, "sha256_of", _observe(wave_preflight.sha256_of, counties)),
        patch.object(wave_inputs, "sha256_of", _observe(wave_inputs.sha256_of, regional)),
        redirect_stdout(sys.stderr),
    ):
        wave_preflight.main()
    return dict(counties=_summary(counties), regional_inputs=_summary(regional),
                total=_summary(counties + regional))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("plan", type=Path)
    parser.add_argument("--tiles", nargs="+", required=True)
    args = parser.parse_args()
    print(json.dumps(profile_inputs(args.plan, args.tiles), indent=2))


if __name__ == "__main__":
    main()
