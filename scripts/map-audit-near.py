"""Map audit r9: OSM road-graph edges within R m of a region-local point (E N [R]).

    python scripts/map-audit-near.py -81 -340 30
"""
import json
import math
import sys
from pathlib import Path

import numpy as np


def argument_error(message):
    print("usage: map-audit-near.py E N [R]", file=sys.stderr)
    print(f"map-audit-near.py: error: {message}", file=sys.stderr)
    sys.exit(2)


def finite_number(field, raw):
    try:
        value = float(raw)
    except ValueError:
        argument_error(f"{field}: expected a finite number, got {raw!r}")
    if not math.isfinite(value):
        argument_error(f"{field}: expected a finite number, got {raw!r}")
    return value


args = sys.argv[1:]
if len(args) < 2:
    missing = " and ".join(("E", "N")[len(args):])
    argument_error(f"missing required argument(s): {missing}")
if len(args) > 3:
    argument_error(f"unexpected argument(s) after R: {' '.join(args[3:])}")
e0 = finite_number("E", args[0])
n0 = finite_number("N", args[1])
R = finite_number("R", args[2]) if len(args) == 3 else 30.0
if R <= 0:
    argument_error("R: expected a radius greater than zero")

REPO = Path(__file__).resolve().parents[1]
g = json.loads((REPO / "Data/Regions/bialystok-industrial-c/roads.graph.json").read_text(encoding="utf-8"))
ox, oy = 777995.0, 596223.0
q = np.array([e0, n0])
out = []
for e in g["edges"]:
    P = np.array(e["geometry"]) - [ox, oy]
    best = 1e9
    for a, b in zip(P[:-1], P[1:]):
        ab = b - a
        t = np.clip(np.dot(q - a, ab) / max(ab @ ab, 1e-9), 0, 1)
        best = min(best, float(np.hypot(*(q - (a + t * ab)))))
    if best < R:
        at = e["attrs"]
        out.append((round(best, 1), e["id"], {k: at[k]["v"] for k in ("highway", "name", "lanes", "oneway", "turn:lanes", "width", "layer", "bridge", "junction") if k in at}))
for o in sorted(out, key=lambda x: x[0]):
    print(*o)
