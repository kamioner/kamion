"""Weryfikacja i analiza kafli KTL dla helium-ktl-reeksport59-s25.

Tryby:
  prepare  - sprawdza gotowosc 59 kafli i zapisuje tiles59.txt + diagnoze sciezek
  verify   - weryfikuje 59 wyeksportowanych kafli (SHA, wysokosc vs NMT vs stare KTL,
             szwy z sasiadami i scenami) oraz wypisuje sasiadow do dorobienia
  edge222  - ocenia pozostale 222 kafle z ktl_edge_miss_tiles w F:\\kamion-archiwum\\ktl-podlasie
"""
from __future__ import annotations

import argparse
import csv
import hashlib
import json
import os
import sys
import time
from collections import Counter
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
MAIN_REPO = Path(r"C:\Users\matma\Documents\Claude\kamion")
DEPS = MAIN_REPO / "artifacts" / "codex-ktl-q4-05-s25" / "deps"
for extra in (ROOT, ROOT / "tools" / "worldgen", ROOT / "tools" / "worldgen" / "ktl", DEPS):
    p = str(extra)
    if p not in sys.path:
        sys.path.insert(0, p)

import numpy as np

from ktl import export_batch as batch
from ktl import grid, heights, schema, seam
from terrain import mosaic_nodes, nmt_sheet

OLD_ARCHIVE = Path(r"F:\kamion-archiwum\ktl-podlasie")
NEW_ARCHIVE = Path(r"F:\kamion-archiwum\ktl-podlasie-poprawki-nmt")
REEXPORT_JSON = MAIN_REPO / "artifacts" / "helium-nmt-wybor-s25" / "reexport_list.json"
EXTRA_JSON = MAIN_REPO / "artifacts" / "codex-etap3-dane-s25" / "extra.json"
OUT_DIR = MAIN_REPO / "artifacts" / "helium-ktl-reeksport59-s25"
LOCAL_OUT_DIR = ROOT / "artifacts" / "helium-ktl-reeksport59-s25"

# Dolacz tez main artifacts/codex-ktl-q4-05-s25/nmt jesli brak go w worktree.
MAIN_EXTRA_NMT = MAIN_REPO / "artifacts" / "codex-ktl-q4-05-s25" / "nmt"
if MAIN_EXTRA_NMT.is_dir() and MAIN_EXTRA_NMT not in batch.EXTRA_NMT_ROOTS:
    batch.EXTRA_NMT_ROOTS = (*batch.EXTRA_NMT_ROOTS, MAIN_EXTRA_NMT)
    batch._NMT = None


def sha256_bytes(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def decode_ktl_grid(path: Path) -> tuple[schema.Header, dict, np.ndarray, np.ndarray]:
    """Decode KTL2 file -> (header, sections, masked_2m_grid_m (1025x1025), edge_dict)."""
    blob = path.read_bytes()
    header, sections = schema.decode(blob)
    _, _, nmt_raw = sections[4]
    ma_cm, _ = heights.unpack(nmt_raw, header.base_evrf_cm)
    arr_m = np.where(ma_cm.mask, np.nan, ma_cm.data.astype(np.float64) / 100.0)
    return header, sections, arr_m, ma_cm.mask


def edge_profile_from_grid(arr: np.ndarray, side: str) -> np.ndarray:
    """Return 1025 boundary samples ordered W->E (N/S) or N->S (E/W)."""
    if side == "north":
        return arr[0, :]
    if side == "south":
        return arr[-1, :]
    if side == "west":
        return arr[:, 0]
    if side == "east":
        return arr[:, -1]
    raise ValueError(side)


OPPOSITE = {"north": "south", "south": "north", "east": "west", "west": "east"}
NEIGHBOR_OFFSETS = (("north", 0, 1), ("south", 0, -1), ("west", -1, 0), ("east", 1, 0))


def diff_stats(a: np.ndarray, b: np.ndarray) -> dict:
    d = np.asarray(a, dtype=np.float64) - np.asarray(b, dtype=np.float64)
    fin = np.isfinite(d)
    n_tot = int(d.size)
    n_fin = int(fin.sum())
    if n_fin == 0:
        return {
            "n": 0, "n_total": n_tot, "nan": n_tot,
            "max_abs_m": None, "p95_abs_m": None, "med_abs_m": None, "mean_abs_m": None,
            "over_1cm": 0, "over_5cm": 0, "over_20cm": 0, "over_50cm": 0, "over_1m": 0,
        }
    ad = np.abs(d[fin])
    return {
        "n": n_fin,
        "n_total": n_tot,
        "nan": n_tot - n_fin,
        "max_abs_m": round(float(ad.max()), 4),
        "p95_abs_m": round(float(np.percentile(ad, 95)), 4),
        "med_abs_m": round(float(np.median(ad)), 4),
        "mean_abs_m": round(float(ad.mean()), 4),
        "over_1cm": int((ad > 0.01).sum()),
        "over_5cm": int((ad > 0.05).sum()),
        "over_20cm": int((ad > 0.20).sum()),
        "over_50cm": int((ad > 0.50).sum()),
        "over_1m": int((ad > 1.00).sum()),
    }


def write_tsv(path: Path, rows: list[dict], fieldnames: list[str] | None = None):
    if not rows:
        path.write_text("", encoding="utf-8")
        return
    if fieldnames is None:
        fieldnames = list(rows[0].keys())
    with path.open("w", encoding="utf-8", newline="") as f:
        w = csv.DictWriter(f, fieldnames=fieldnames, delimiter="\t")
        w.writeheader()
        w.writerows(rows)


def cmd_prepare():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    LOCAL_OUT_DIR.mkdir(parents=True, exist_ok=True)
    reexp = json.loads(REEXPORT_JSON.read_text(encoding="utf-8"))
    tiles59 = reexp["ktl_reexport_priority_union"]
    nmpt_set = set(reexp["ktl_nmpt_tiles"])
    older_set = set(reexp["ktl_older_year_tiles"])
    assert len(tiles59) == 59, len(tiles59)

    (OUT_DIR / "tiles59.txt").write_text("\n".join(tiles59) + "\n", encoding="utf-8")
    # Split into 2 balanced halves for at most 2 light processes.
    mid = (len(tiles59) + 1) // 2
    (OUT_DIR / "tiles59_part1.txt").write_text("\n".join(tiles59[:mid]) + "\n", encoding="utf-8")
    (OUT_DIR / "tiles59_part2.txt").write_text("\n".join(tiles59[mid:]) + "\n", encoding="utf-8")

    nmt_idx = batch.nmt_index()
    not_ready = []
    rows = []
    for t in tiles59:
        info = batch.availability(t)
        bb = grid.bbox_of(t)
        sheets = sorted(batch.needed_sheets(bb))
        locks = seam.scene_locks_for_tile(t, bb)
        cat = "NMPT" if t in nmpt_set else ("OLDER_YEAR" if t in older_set else "OTHER")
        rows.append({
            "tile": t,
            "category": cat,
            "ready": info["ready"],
            "reasons": ",".join(info["reasons"]),
            "sheets": ",".join(sheets),
            "sheet_dirs": ",".join(sorted({nmt_idx[s].parent.name for s in sheets if s in nmt_idx})),
            "scene_locks": ",".join(f"{l['side']}:{l['scene']}" for l in locks),
        })
        if not info["ready"]:
            not_ready.append((t, info["reasons"]))

    write_tsv(OUT_DIR / "prepare59.tsv", rows)
    summary = {
        "total": len(tiles59),
        "ready": len(tiles59) - len(not_ready),
        "not_ready": not_ready,
        "nmpt_count": sum(1 for t in tiles59 if t in nmpt_set),
        "older_count": sum(1 for t in tiles59 if t in older_set),
        "with_scene_locks": sum(1 for r in rows if r["scene_locks"]),
        "nmt_index_count": len(nmt_idx),
        "nmpt_in_index": sum(1 for p in nmt_idx.values() if "nmpt" in p.parent.name.lower()),
        "part1_count": mid,
        "part2_count": len(tiles59) - mid,
    }
    print(json.dumps(summary, indent=2, ensure_ascii=False))
    (OUT_DIR / "prepare59_summary.json").write_text(json.dumps(summary, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def cmd_verify():
    t0 = time.perf_counter()
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    reexp = json.loads(REEXPORT_JSON.read_text(encoding="utf-8"))
    tiles59 = reexp["ktl_reexport_priority_union"]
    set59 = set(tiles59)
    nmpt_set = set(reexp["ktl_nmpt_tiles"])
    older_set = set(reexp["ktl_older_year_tiles"])

    # 1. Manifest & SHA validation via export_batch.validate_export
    manifest_path = NEW_ARCHIVE / "manifest.json"
    val_errors = batch.validate_export(NEW_ARCHIVE, manifest_path, tiles59)
    new_manifest = json.loads(manifest_path.read_text(encoding="utf-8"))
    old_manifest = json.loads((OLD_ARCHIVE / "manifest.json").read_text(encoding="utf-8"))
    print(f"validate_export errors={len(val_errors)} tiles_in_new={len(new_manifest.get('tiles', {}))}", flush=True)
    if val_errors:
        for err in val_errors[:20]:
            print("  VAL_ERR:", err, flush=True)

    # Check originals untouched count & check if any tile changed in old archive manifest (read-only)
    nmt_idx = batch.nmt_index()
    height_rows = []
    edge_cache_new: dict[str, dict[str, np.ndarray]] = {}
    edge_cache_old: dict[str, dict[str, np.ndarray]] = {}
    scene_lock_rows = []

    for idx_i, tile in enumerate(tiles59, 1):
        new_path = NEW_ARCHIVE / f"{tile}.ktl"
        old_path = OLD_ARCHIVE / f"{tile}.ktl"
        cat = "NMPT" if tile in nmpt_set else ("OLDER_YEAR" if tile in older_set else "OTHER")
        bb = grid.bbox_of(tile)
        sheets_names = sorted(batch.needed_sheets(bb))
        sheets_paths = [nmt_idx[g] for g in sheets_names]
        z_nmt = mosaic_nodes(sheets_paths, bb)
        z_exp, seam_rep = seam.lock_tile(tile, z_nmt, bb)
        z_exp_2m = z_exp[::heights.FINE, ::heights.FINE]
        z_raw_2m = z_nmt[::heights.FINE, ::heights.FINE]

        h_new, sec_new, arr_new, mask_new = decode_ktl_grid(new_path)
        h_old, sec_old, arr_old, mask_old = decode_ktl_grid(old_path)

        edge_cache_new[tile] = {s: edge_profile_from_grid(arr_new, s) for s in OPPOSITE}
        edge_cache_old[tile] = {s: edge_profile_from_grid(arr_old, s) for s in OPPOSITE}

        # Valid nodes in new KTL (must match mask_new; note old and new might have slightly different fine flags if roads unchanged they match)
        valid_new = ~mask_new
        st_new_vs_exp = diff_stats(arr_new[valid_new], z_exp_2m[valid_new])
        st_new_vs_raw = diff_stats(arr_new[valid_new], z_raw_2m[valid_new])

        both_valid = (~mask_old) & (~mask_new)
        st_old_vs_new = diff_stats(arr_old[both_valid], arr_new[both_valid])
        st_old_vs_raw = diff_stats(arr_old[~mask_old], z_raw_2m[~mask_old])

        new_sha = sha256_bytes(new_path.read_bytes())
        old_sha = sha256_bytes(old_path.read_bytes())
        new_entry = new_manifest["tiles"].get(tile, {})
        old_entry = old_manifest["tiles"].get(tile, {})

        # Verify source SHA matches what export_batch puts in manifest
        src_nmt = new_entry["nmt_fill"] if "nmt_fill" in new_entry else sheets_names
        expected_src = hashlib.sha256(json.dumps({
            "tile": tile, "bbox": bb, "powiaty": list(batch.tile_powiaty(bb)),
            "nmt": src_nmt,
            "generator": batch.GENERATOR_VERSION,
        }, sort_keys=True).encode()).digest()

        row = {
            "tile": tile,
            "category": cat,
            "sha_ok": (new_sha == new_entry.get("sha256")) and (h_new.source_sha256 == expected_src),
            "used_fill_gaps": "nmt_fill" in new_entry,
            "fill_counts": json.dumps(new_entry["nmt_fill"]["counts"]) if "nmt_fill" in new_entry else "",
            "old_sha_match_manifest": old_sha == old_entry.get("sha256"),
            "new_bytes": new_path.stat().st_size,
            "old_bytes": old_path.stat().st_size,
            "n_nodes_new": int(valid_new.sum()),
            "new_vs_exp_max_m": st_new_vs_exp["max_abs_m"],
            "new_vs_exp_p95_m": st_new_vs_exp["p95_abs_m"],
            "new_vs_exp_over1cm": st_new_vs_exp["over_1cm"],
            "new_vs_exp_over5cm": st_new_vs_exp["over_5cm"],
            "new_vs_raw_max_m": st_new_vs_raw["max_abs_m"],
            "old_vs_new_max_m": st_old_vs_new["max_abs_m"],
            "old_vs_new_p95_m": st_old_vs_new["p95_abs_m"],
            "old_vs_new_med_m": st_old_vs_new["med_abs_m"],
            "old_vs_new_over5cm": st_old_vs_new["over_5cm"],
            "old_vs_new_over50cm": st_old_vs_new["over_50cm"],
            "old_vs_new_over1m": st_old_vs_new["over_1m"],
            "old_vs_raw_max_m": st_old_vs_raw["max_abs_m"],
            "old_vs_raw_over1m": st_old_vs_raw["over_1m"],
            "has_scene_lock": bool(seam_rep),
            "sheets": ",".join(sheets_names),
            "sheet_dirs": ",".join(sorted({nmt_idx[g].parent.name for g in sheets_names})),
            "new_sha256": new_sha,
            "old_sha256": old_sha,
        }
        height_rows.append(row)
        if seam_rep:
            locks = seam_rep.get("locks", [seam_rep])
            for lk in locks:
                scene_lock_rows.append({
                    "tile": tile,
                    "scene": lk["scene"],
                    "side": lk["side"],
                    "profile": lk["profile"],
                    "max_abs_m": lk["max_abs_m"],
                    "over_5cm": lk["over_5cm"],
                    "raw_max_abs_m": lk["raw_max_abs_m"],
                })
        if idx_i % 15 == 0 or idx_i == len(tiles59):
            print(f"  heights {idx_i}/{len(tiles59)} ({time.perf_counter()-t0:.1f}s)", flush=True)

    write_tsv(OUT_DIR / "verify59_heights.tsv", height_rows)
    write_tsv(OUT_DIR / "verify59_scene_locks.tsv", scene_lock_rows)

    # 2. Seams with ALL neighbors (both in 59 and unchanged in OLD_ARCHIVE, plus check stage 1-2 scenes)
    seen_pairs = set()
    seam_rows = []
    neighbors_to_redo = {}  # neighbor_tile -> list of edge reports
    scene_index = seam.built_scene_index()
    etap12_set = set(grid.etap12_ids())

    for tile in tiles59:
        i, j = grid.parse_id(tile)
        for side, dx, dy in NEIGHBOR_OFFSETS:
            nb = grid.tile_id(i + dx, j + dy)
            opp = OPPOSITE[side]
            pair_key = tuple(sorted([(tile, side), (nb, opp)]))
            if pair_key in seen_pairs:
                continue
            seen_pairs.add(pair_key)

            nb_in_59 = nb in set59
            nb_new_path = NEW_ARCHIVE / f"{nb}.ktl"
            nb_old_path = OLD_ARCHIVE / f"{nb}.ktl"

            if nb_in_59:
                kind = "both_reexported"
                new_nb_edge = edge_cache_new[nb][opp]
                old_nb_edge = edge_cache_old[nb][opp]
            elif nb_old_path.is_file():
                kind = "unchanged_ktl_neighbor"
                if nb not in edge_cache_old:
                    _, _, arr_nb, _ = decode_ktl_grid(nb_old_path)
                    edge_cache_old[nb] = {s: edge_profile_from_grid(arr_nb, s) for s in OPPOSITE}
                new_nb_edge = edge_cache_old[nb][opp]
                old_nb_edge = edge_cache_old[nb][opp]
            elif (i + dx, j + dy) in scene_index:
                kind = f"stage12_scene:{scene_index[(i + dx, j + dy)]['scene']}"
                # Already checked in scene_lock_rows; record reference here
                seam_rows.append({
                    "tile": tile, "side": side, "neighbor": scene_index[(i + dx, j + dy)]["scene"],
                    "neighbor_kind": kind,
                    "old_max_m": None, "old_p95_m": None, "old_over5cm": None, "old_over1cm": None,
                    "new_max_m": None, "new_p95_m": None, "new_over5cm": None, "new_over1cm": None,
                    "new_over20cm": None, "new_over1m": None,
                    "needs_redo": False,
                })
                continue
            elif nb in etap12_set:
                kind = "stage12_no_conformed"
                continue
            else:
                # Outside Podlaskie grid
                continue

            st_old = diff_stats(edge_cache_old[tile][side], old_nb_edge)
            st_new = diff_stats(edge_cache_new[tile][side], new_nb_edge)
            needs_redo = (
                kind == "unchanged_ktl_neighbor"
                and st_new["max_abs_m"] is not None
                and st_new["max_abs_m"] > 0.05
            )
            rec = {
                "tile": tile,
                "side": side,
                "neighbor": nb,
                "neighbor_kind": kind,
                "old_max_m": st_old["max_abs_m"],
                "old_p95_m": st_old["p95_abs_m"],
                "old_over5cm": st_old["over_5cm"],
                "old_over1cm": st_old["over_1cm"],
                "new_max_m": st_new["max_abs_m"],
                "new_p95_m": st_new["p95_abs_m"],
                "new_over5cm": st_new["over_5cm"],
                "new_over1cm": st_new["over_1cm"],
                "new_over20cm": st_new["over_20cm"],
                "new_over1m": st_new["over_1m"],
                "needs_redo": needs_redo,
            }
            seam_rows.append(rec)
            if kind == "unchanged_ktl_neighbor" and st_new["max_abs_m"] is not None and st_new["max_abs_m"] > 0.01:
                neighbors_to_redo.setdefault(nb, []).append(rec)

    write_tsv(OUT_DIR / "verify59_seams.tsv", seam_rows)

    # Summarize neighbors needing redo (both >5cm and >1cm)
    nb_rows = []
    for nb in sorted(neighbors_to_redo):
        recs = neighbors_to_redo[nb]
        max_new = max(r["new_max_m"] for r in recs)
        max_old = max(r["old_max_m"] for r in recs)
        over5 = sum(r["new_over5cm"] for r in recs)
        over1 = sum(r["new_over1cm"] for r in recs)
        over20 = sum(r["new_over20cm"] for r in recs)
        over1m = sum(r["new_over1m"] for r in recs)
        # Check neighbor's own NMT source status (why did it mismatch? NMPT? older? edge miss?)
        nb_bb = grid.bbox_of(nb)
        nb_sheets = sorted(batch.needed_sheets(nb_bb))
        nb_old_manifest = old_manifest["tiles"].get(nb, {})
        nb_has_fill = "nmt_fill" in nb_old_manifest
        nb_rows.append({
            "neighbor": nb,
            "adjacent_reexported": ",".join(f"{r['tile']}:{r['side']}" for r in recs),
            "old_seam_max_m": round(max_old, 4),
            "new_seam_max_m": round(max_new, 4),
            "new_over1cm": over1,
            "new_over5cm": over5,
            "new_over20cm": over20,
            "new_over1m": over1m,
            "severity": (
                "CRIT_>1m" if max_new > 1.0 else
                "HIGH_>20cm" if max_new > 0.20 else
                "MED_>5cm" if max_new > 0.05 else
                "LOW_1-5cm"
            ),
            "has_nmt_fill": nb_has_fill,
            "sheets": ",".join(nb_sheets),
        })
    write_tsv(OUT_DIR / "neighbors_to_redo.tsv", nb_rows)

    # Aggregate summary
    both = [r for r in seam_rows if r["neighbor_kind"] == "both_reexported"]
    unch = [r for r in seam_rows if r["neighbor_kind"] == "unchanged_ktl_neighbor"]
    summary = {
        "validate_errors": val_errors,
        "tiles_checked": len(height_rows),
        "sha_all_ok": all(r["sha_ok"] for r in height_rows),
        "old_sha_all_ok": all(r["old_sha_match_manifest"] for r in height_rows),
        "max_new_vs_exp_m": max(r["new_vs_exp_max_m"] for r in height_rows),
        "any_new_vs_exp_over1cm": sum(1 for r in height_rows if r["new_vs_exp_over1cm"] > 0),
        "any_new_vs_exp_over5cm": sum(1 for r in height_rows if r["new_vs_exp_over5cm"] > 0),
        "nmpt_tiles": sum(1 for r in height_rows if r["category"] == "NMPT"),
        "nmpt_changed_tiles": sum(1 for r in height_rows if r["category"] == "NMPT" and r["old_vs_new_max_m"] > 0.05),
        "nmpt_max_old_vs_new_m": max(r["old_vs_new_max_m"] for r in height_rows if r["category"] == "NMPT"),
        "nmpt_total_nodes_over1m": sum(r["old_vs_new_over1m"] for r in height_rows if r["category"] == "NMPT"),
        "older_tiles": sum(1 for r in height_rows if r["category"] == "OLDER_YEAR"),
        "older_changed_tiles": sum(1 for r in height_rows if r["category"] == "OLDER_YEAR" and r["old_vs_new_max_m"] > 0.05),
        "older_max_old_vs_new_m": max(r["old_vs_new_max_m"] for r in height_rows if r["category"] == "OLDER_YEAR"),
        "older_total_nodes_over1m": sum(r["old_vs_new_over1m"] for r in height_rows if r["category"] == "OLDER_YEAR"),
        "seam_both_reexported_edges": len(both),
        "seam_both_old_max_m": max((r["old_max_m"] for r in both), default=0.0),
        "seam_both_new_max_m": max((r["new_max_m"] for r in both), default=0.0),
        "seam_both_new_over5cm_edges": sum(1 for r in both if r["new_over5cm"] > 0),
        "seam_both_new_over1cm_edges": sum(1 for r in both if r["new_over1cm"] > 0),
        "seam_unchanged_edges": len(unch),
        "seam_unchanged_old_over5cm_edges": sum(1 for r in unch if r["old_over5cm"] > 0),
        "seam_unchanged_new_over5cm_edges": sum(1 for r in unch if r["new_over5cm"] > 0),
        "seam_unchanged_new_over1cm_edges": sum(1 for r in unch if r["new_over1cm"] > 0),
        "seam_unchanged_old_max_m": max((r["old_max_m"] for r in unch), default=0.0),
        "seam_unchanged_new_max_m": max((r["new_max_m"] for r in unch), default=0.0),
        "neighbors_over5cm": sum(1 for r in nb_rows if r["new_seam_max_m"] > 0.05),
        "neighbors_over1cm": len(nb_rows),
        "neighbors_by_severity": dict(Counter(r["severity"] for r in nb_rows)),
        "scene_locks": scene_lock_rows,
        "elapsed_s": round(time.perf_counter() - t0, 2),
    }
    (OUT_DIR / "verify59_summary.json").write_text(json.dumps(summary, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(json.dumps(summary, indent=2, ensure_ascii=False))


def cmd_edge222():
    """Analyze the remaining 222 edge-miss tiles (225 - 3 overlap with 59) in OLD_ARCHIVE."""
    t0 = time.perf_counter()
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    reexp = json.loads(REEXPORT_JSON.read_text(encoding="utf-8"))
    extra_map = json.loads(EXTRA_JSON.read_text(encoding="utf-8"))
    set59 = set(reexp["ktl_reexport_priority_union"])
    edge_all = reexp["ktl_edge_miss_tiles"]
    missing_disk = {d["tile"]: d["missing"] for d in reexp["ktl_edge_not_on_disk"]}
    tiles222 = [t for t in edge_all if t not in set59]
    assert len(tiles222) == 222, len(tiles222)

    old_manifest = json.loads((OLD_ARCHIVE / "manifest.json").read_text(encoding="utf-8"))
    nmt_idx = batch.nmt_index()

    rows = []
    edge_cache: dict[str, dict[str, np.ndarray]] = {}
    for idx_i, tile in enumerate(tiles222, 1):
        bb = grid.bbox_of(tile)
        old_path = OLD_ARCHIVE / f"{tile}.ktl"
        m_entry = old_manifest["tiles"].get(tile, {})
        has_fill = "nmt_fill" in m_entry
        extra_sheets = extra_map.get(tile, [])
        miss_sheets = missing_disk.get(tile, [])

        # Determine how many 1m and 2m nodes fall in each extra sheet
        x0, y0, x1, y1 = [int(round(v)) for v in bb]
        edge_nodes_in_extra_2m = 0
        edge_sides_in_extra = set()
        for k in range(0, heights.SIZE + 1, heights.FINE):
            for side, px, py in (("south", x0 + k, y0), ("north", x0 + k, y1), ("west", x0, y0 + k), ("east", x1, y0 + k)):
                if nmt_sheet(px, py) in extra_sheets:
                    edge_nodes_in_extra_2m += 1
                    edge_sides_in_extra.add(side)

        # Decode KTL from OLD_ARCHIVE
        _, secs, arr_old, mask_old = decode_ktl_grid(old_path)
        edge_cache[tile] = {s: edge_profile_from_grid(arr_old, s) for s in OPPOSITE}

        # Check roads/buildings counts from manifest
        counts = m_entry.get("counts", {})
        has_seam_lock = "seam" in counts

        # Check true NMT if all sheets exist on disk
        all_needed = sorted(batch.needed_sheets(bb))
        sheets_on_disk = [g for g in all_needed if g in nmt_idx]
        missing_now = sorted(set(all_needed) - set(sheets_on_disk))
        vs_nmt = diff_stats(np.array([]), np.array([]))
        edge_vs_nmt_max = None
        edge_vs_nmt_over5cm = 0
        nmt_status = "complete" if not missing_now else f"missing:{','.join(missing_now)}"

        if not missing_now:
            z_nmt = mosaic_nodes([nmt_idx[g] for g in all_needed], bb)
            z_exp, _ = seam.lock_tile(tile, z_nmt, bb)
            z_exp_2m = z_exp[::heights.FINE, ::heights.FINE]
            valid = ~mask_old
            vs_nmt = diff_stats(arr_old[valid], z_exp_2m[valid])
            # Specifically check edge nodes in the extra_sheets
            ev = []
            for side in ("north", "south", "west", "east"):
                a = edge_profile_from_grid(arr_old, side)
                b = edge_profile_from_grid(z_exp_2m, side)
                ev.append(np.abs(a - b))
            ev_all = np.concatenate(ev)
            ev_fin = ev_all[np.isfinite(ev_all)]
            if ev_fin.size:
                edge_vs_nmt_max = round(float(ev_fin.max()), 4)
                edge_vs_nmt_over5cm = int((ev_fin > 0.05).sum())

        # Check seam diffs against ALL existing neighbors in OLD_ARCHIVE
        i, j = grid.parse_id(tile)
        max_seam_m = 0.0
        seam_over5cm = 0
        seam_over1cm = 0
        worst_side = ""
        n_neighbors = 0
        for side, dx, dy in NEIGHBOR_OFFSETS:
            nb = grid.tile_id(i + dx, j + dy)
            nb_path = OLD_ARCHIVE / f"{nb}.ktl"
            if not nb_path.is_file():
                continue
            n_neighbors += 1
            if nb not in edge_cache:
                _, _, arr_nb, _ = decode_ktl_grid(nb_path)
                edge_cache[nb] = {s: edge_profile_from_grid(arr_nb, s) for s in OPPOSITE}
            st = diff_stats(edge_cache[tile][side], edge_cache[nb][OPPOSITE[side]])
            if st["max_abs_m"] is not None:
                if st["max_abs_m"] > max_seam_m:
                    max_seam_m = st["max_abs_m"]
                    worst_side = f"{side}:{nb}"
                seam_over5cm += st["over_5cm"]
                seam_over1cm += st["over_1cm"]

        # Read nmt_fill stats if any
        fill_counts = m_entry.get("nmt_fill", {}).get("counts") if has_fill else None
        rows.append({
            "tile": tile,
            "status": "missing_sheet_on_disk" if missing_now else "patched_by_retry",
            "extra_sheets": ",".join(extra_sheets),
            "missing_now": ",".join(missing_now),
            "edge_2m_nodes_in_extra": edge_nodes_in_extra_2m,
            "edge_sides_in_extra": ",".join(sorted(edge_sides_in_extra)),
            "has_nmt_fill": has_fill,
            "fill_counts": json.dumps(fill_counts) if fill_counts is not None else "",
            "has_seam_lock": has_seam_lock,
            "vs_nmt_max_m": vs_nmt["max_abs_m"],
            "vs_nmt_p95_m": vs_nmt["p95_abs_m"],
            "vs_nmt_over5cm": vs_nmt["over_5cm"],
            "vs_nmt_over1m": vs_nmt["over_1m"],
            "edge_vs_nmt_max_m": edge_vs_nmt_max,
            "edge_vs_nmt_over5cm": edge_vs_nmt_over5cm,
            "n_ktl_neighbors": n_neighbors,
            "max_seam_m": round(max_seam_m, 4),
            "worst_seam": worst_side,
            "seam_over1cm": seam_over1cm,
            "seam_over5cm": seam_over5cm,
            "graph_edges": counts.get("graph", 0),
            "buildings": counts.get("buildings", 0),
            "visibility": (
                "MISSING_SHEET_CHECK" if missing_now else
                "VISIBLE_>5cm" if (max_seam_m > 0.05 or (vs_nmt["max_abs_m"] or 0) > 0.05) else
                "MINOR_1-5cm" if (max_seam_m > 0.01 or (vs_nmt["max_abs_m"] or 0) > 0.01) else
                "NOT_VISIBLE_<=1cm"
            ),
        })
        if idx_i % 50 == 0 or idx_i == len(tiles222):
            print(f"  edge222 {idx_i}/{len(tiles222)} ({time.perf_counter()-t0:.1f}s)", flush=True)

    write_tsv(OUT_DIR / "edge222_analysis.tsv", rows)

    # Also copy counts summary
    vis_counts = Counter(r["visibility"] for r in rows)
    patched = [r for r in rows if r["status"] == "patched_by_retry"]
    missing = [r for r in rows if r["status"] == "missing_sheet_on_disk"]
    summary = {
        "total": len(rows),
        "patched_by_retry": len(patched),
        "missing_sheet_on_disk": len(missing),
        "visibility_counts": dict(vis_counts),
        "patched_vs_nmt_max_m": max((r["vs_nmt_max_m"] for r in patched if r["vs_nmt_max_m"] is not None), default=0.0),
        "patched_vs_nmt_over5cm_tiles": sum(1 for r in patched if (r["vs_nmt_over5cm"] or 0) > 0),
        "patched_vs_nmt_over1m_tiles": sum(1 for r in patched if (r["vs_nmt_over1m"] or 0) > 0),
        "patched_edge_vs_nmt_max_m": max((r["edge_vs_nmt_max_m"] for r in patched if r["edge_vs_nmt_max_m"] is not None), default=0.0),
        "patched_edge_vs_nmt_over5cm_tiles": sum(1 for r in patched if (r["edge_vs_nmt_over5cm"] or 0) > 0),
        "patched_max_seam_m": max((r["max_seam_m"] for r in patched), default=0.0),
        "patched_seam_over5cm_tiles": sum(1 for r in patched if r["seam_over5cm"] > 0),
        "patched_seam_over1cm_tiles": sum(1 for r in patched if r["seam_over1cm"] > 0),
        "patched_visible_tiles": [r["tile"] for r in patched if r["visibility"] == "VISIBLE_>5cm"],
        "patched_minor_tiles": [r["tile"] for r in patched if r["visibility"] == "MINOR_1-5cm"],
        "patched_has_nmt_fill": sum(1 for r in patched if r["has_nmt_fill"]),
        "missing_tiles": missing,
        "elapsed_s": round(time.perf_counter() - t0, 2),
    }
    (OUT_DIR / "edge222_summary.json").write_text(json.dumps(summary, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(json.dumps(summary, indent=2, ensure_ascii=False))


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("cmd", choices=("prepare", "verify", "edge222"))
    args = ap.parse_args()
    if args.cmd == "prepare":
        cmd_prepare()
    elif args.cmd == "verify":
        cmd_verify()
    elif args.cmd == "edge222":
        cmd_edge222()


if __name__ == "__main__":
    main()
