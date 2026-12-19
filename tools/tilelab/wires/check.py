"""Validate the laboratory wire sidecar against KTL supports and the tile budget."""
import json
import struct
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
out = Path(sys.argv[1])
report = json.loads((out / "wires.json").read_bytes())
blob = (out / "wires.bin").read_bytes()
assert blob[:4] == b"WIR1"
version, verts, indices, spans, skipped = struct.unpack_from("<5I", blob, 4)
assert version == 1
assert verts == report["vertices"] and indices == report["indices"]
assert spans == report["spans"] and skipped == len(report["skipped_clearance"])
assert report["dangling_ends"] == 0
assert report["spans"] > 0
assert report["min_road_gap_m"] is None or report["min_road_gap_m"] >= report["clearance_m"]
tile = out / "detail.ktl"
assert tile.exists() and tile.stat().st_size <= 2_000_000
assert tile.read_bytes()[:4] == b"KTLR"
print("PASS wires", spans, "spans", verts, "verts", "tile", tile.stat().st_size,
      "sidecar", len(blob), "min_gap", report["min_road_gap_m"])
