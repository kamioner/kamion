"""Export the streetscape material definitions used by Unity for older manifests."""

import json
import sys
from pathlib import Path

WORLDGEN = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(WORLDGEN))

from streetscape.materials import M  # noqa: E402

CATALOG = WORLDGEN.parents[1] / "art-source/world/materials/streetscape_materials.json"


def main():
    lines = [
        f"  {json.dumps(name)}: {json.dumps(definition, sort_keys=True, allow_nan=False)}"
        for name, definition in sorted(M.items())
    ]
    CATALOG.write_text("{\n" + ",\n".join(lines) + "\n}\n", encoding="utf-8", newline="\n")


if __name__ == "__main__":
    main()
