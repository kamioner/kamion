"""Verify exported chunk hashes and measure the control route on built surfaces."""

import json
import sys
from pathlib import Path

from audit_region import ROOT, TILE, read, sha256

sys.path.insert(0, str(ROOT / "tools" / "worldgen" / "qa"))
import combo_lane_check as combo


def main():
    manifest = read("generated/world_manifest.json")
    chunks = manifest["chunks"]
    expected_ids = {f"{i}_{j}" for i in range(8) for j in range(8)}
    assert len(chunks) == len(expected_ids) and {chunk["id"] for chunk in chunks} == expected_ids
    sizes = {"High": 0, "Low": 0, "instances": 0}
    for chunk in chunks:
        for tier, item in (("High", chunk), ("Low", chunk["low"]), ("instances", chunk["instances"])):
            path = ROOT / item["file"]
            size = path.stat().st_size
            assert size == item.get("bytes", size), path
            assert sha256(path) == item["sha256"], path
            sizes[tier] += size
    route = read("route_start.json")
    assert len(route["points_en"]) == len(route["edge"]) == len(route["maxspeed_kmh"])
    frames = read("generated/streetscape_qa.json")["mesh_budget"]["frame_estimate"]
    print(f"{TILE}: 64 High + 64 Low + 64 instances, bytes {sizes}", flush=True)
    print(f"Route: {route['length_m']} m, {len(route['points_en'])} points", flush=True)
    combo_path = combo.densify(route["points_en"])
    truck = combo.Combination()
    sweep = combo.evaluate(TILE, combo_path, 0.0, combo.LaneModel(TILE), keep_s0=truck.L1 + truck.kp_rear)
    report = {
        "chunk_files": {"High": len(chunks), "Low": len(chunks), "instances": len(chunks)},
        "bytes": sizes, "route_m": route["length_m"], "route_points": len(route["points_en"]),
        "worst_frame": {key: max(frames, key=lambda frame: frame[key]) for key in ("tris_high", "tris_low")},
        "swept_path": sweep,
    }
    Path(sys.argv[1]).write_text(json.dumps(report, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"Sweep: {sweep}", flush=True)


if __name__ == "__main__":
    main()
