"""Prepare inputs for the isolated KTL vegetation lab (codex-ktl-q4-03-s25).

Does NOT touch detail.ktl, Data/raw/derived, or Data/Regions/*/generated.
Splits prototypes into:
  - veg_props.txt : non-tree props (48 prototypes, textured via quality/pack_props.py)
  - veg_trees.txt : all 27 tree prototypes present in detail.ktl (incl. tree_floor_0/1)
  - tree_meta_lab.json : href_m, impostor_frame_m, impostor_views, foliage_tint (linear)
"""
from __future__ import annotations

import hashlib
import json
import struct
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[3]
SRC_DETAIL = Path(r"C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-jakosc3-s25\detail.ktl")
SRC_PROPS = Path(r"C:\Users\matma\Documents\Claude\kamion\artifacts\codex-ktl-jakosc3-s25\props.txt")
EXPECTED_SHA = "ba695506e2936302048a7ff149915997f3f1e8cd751c2fb4124fb859d0e8d27a"
TREES_META = ROOT / "art-source/world/vegetation/trees_meta.json"
OUT = ROOT / "artifacts/codex-ktl-q4-03-s25"


def read_point_counts(data: bytes) -> tuple[Counter, int]:
    assert data[:4] == b"KTLR", f"unexpected magic {data[:4]!r}"
    # Walk KTLR layout exactly as TileProbe / check.py does.
    off = 4
    edges = struct.unpack_from("<I", data, off)[0]
    off += 4
    for _ in range(edges):
        flags = data[off]
        off += 1
        if (flags & 3) == 1:
            off += 2
        off += 6  # node pair (4) + half width (2)
        count = struct.unpack_from("<H", data, off)[0]
        off += 2 + 6 * count
    # junctions
    junctions = struct.unpack_from("<H", data, off)[0]
    off += 2
    for _ in range(junctions):
        rings = struct.unpack_from("<H", data, off)[0]
        off += 2
        for _ in range(rings):
            cnt = struct.unpack_from("<H", data, off)[0]
            off += 2 + 10 * cnt
    # islands
    islands = struct.unpack_from("<H", data, off)[0]
    off += 2
    for _ in range(islands):
        rings = struct.unpack_from("<H", data, off)[0]
        off += 2
        for _ in range(rings):
            cnt = struct.unpack_from("<H", data, off)[0]
            off += 2 + 10 * cnt
    # dashes
    dashes = struct.unpack_from("<H", data, off)[0]
    off += 2
    for _ in range(dashes):
        rings = struct.unpack_from("<H", data, off)[0]
        off += 2
        for _ in range(rings):
            cnt = struct.unpack_from("<H", data, off)[0]
            off += 2 + 10 * cnt
    # parcel mask
    plen = struct.unpack_from("<I", data, off)[0]
    off += 4 + plen
    # NMT patches
    sample_count = 0
    for _ in range(1024):
        step = data[off]
        assert step in (2, 8), f"bad step {step}"
        w = 64 // step + 1
        sample_count += w * w
        off += 1 + w * w * 2
    # cover bytes
    off += sample_count
    # houses
    houses = struct.unpack_from("<I", data, off)[0]
    off += 4 + 15 * houses
    # instance groups
    groups = struct.unpack_from("<I", data, off)[0]
    off += 4
    counts: Counter = Counter()
    total = 0
    for _ in range(groups):
        _, _, mlen, n = struct.unpack_from("<BBBH", data, off)
        off += 5
        model = data[off:off + mlen].decode("utf-8")
        off += mlen + 10 * n
        counts[model] += n
        total += n
    assert off + 72 == len(data), f"trailing mismatch: {off + 72} != {len(data)}"
    return counts, total


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    data = SRC_DETAIL.read_bytes()
    sha = hashlib.sha256(data).hexdigest()
    assert sha == EXPECTED_SHA, f"detail.ktl SHA mismatch: {sha}"
    assert len(data) <= 2_000_000, f"budget exceeded: {len(data)}"

    # Copy detail.ktl to local artifacts for Unity player input.
    (OUT / "detail.ktl").write_bytes(data)

    counts, total = read_point_counts(data)
    all_props = [l.strip() for l in SRC_PROPS.read_text(encoding="utf-8").splitlines() if l.strip()]

    # Every tree_* prototype (including tree_floor_0/1) goes through real trees.glb pipeline.
    veg_trees = sorted(k for k in counts if k.startswith("tree_"))
    veg_props = sorted(k for k in all_props if not k.startswith("tree_"))

    # Verify zero gap: every prototype in detail.ktl is in veg_trees or veg_props.
    covered = set(veg_trees) | set(veg_props)
    missing = sorted(set(counts) - covered)
    assert not missing, f"uncovered prototypes: {missing}"

    meta = json.loads(TREES_META.read_text(encoding="utf-8"))
    tints = meta.get("foliage_tint", {})
    trees_meta = {}
    for name in veg_trees:
        rec = meta["trees"][name]
        species = rec["species"]
        tint = tints.get(species, [1.0, 1.0, 1.0])
        has_imp = (
            "impostor_frame_m" in rec
            and (ROOT / f"art-source/world/vegetation/impostor_{name}.png").exists()
            and (ROOT / f"art-source/world/vegetation/impostor_{name}_n.png").exists()
        )
        trees_meta[name] = {
            "href_m": float(rec["href_m"]),
            "species": species,
            "impostor_frame_m": float(rec.get("impostor_frame_m", 0.0)),
            "impostor_views": int(rec.get("impostor_views", 6)),
            "tint": [float(c) for c in tint],
            "has_impostor": has_imp,
            "count": int(counts[name]),
        }

    (OUT / "veg_props.txt").write_text("\n".join(veg_props) + "\n", encoding="utf-8")
    (OUT / "veg_trees.txt").write_text("\n".join(veg_trees) + "\n", encoding="utf-8")
    (OUT / "tree_meta_lab.json").write_text(json.dumps(trees_meta, indent=2, sort_keys=True), encoding="utf-8")

    # Summary check
    report = {
        "detail_bytes": len(data),
        "detail_sha256": sha,
        "total_instances": total,
        "tree_instances": sum(counts[k] for k in veg_trees),
        "tree_floor_instances": sum(counts[k] for k in veg_trees if k.startswith("tree_floor")),
        "shrub_instances": sum(counts[k] for k in veg_trees if k.startswith("tree_shrub")),
        "prop_instances": sum(counts[k] for k in veg_props),
        "tree_prototypes": len(veg_trees),
        "tree_with_impostor": sum(1 for v in trees_meta.values() if v["has_impostor"]),
        "prop_prototypes": len(veg_props),
        "missing_prototypes": missing,
        "far_field_glb_bytes": (ROOT / "Data/raw/derived/knyszyn-w/world/far_field.glb").stat().st_size,
        "trees_glb_bytes": (ROOT / "art-source/world/vegetation/trees.glb").stat().st_size,
        "trees_lod2_glb_bytes": (ROOT / "art-source/world/vegetation/trees_lod2.glb").stat().st_size,
        "verge_tufts_png_bytes": (ROOT / "art-source/world/textures/verge_tufts.png").stat().st_size,
    }
    (OUT / "prepare.json").write_text(json.dumps(report, indent=2, sort_keys=True), encoding="utf-8")
    print(json.dumps(report, indent=2))


if __name__ == "__main__":
    main()
