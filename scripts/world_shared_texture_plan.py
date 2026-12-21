#!/usr/bin/env python3
"""Offline planner and dry-run GUID remap simulator for shared world textures.

Reads Unity region folders (Assets/_Generated/World/<region>) in READ-ONLY mode and:
  1. Computes SHA-256 and normalized TextureImporter .meta signature for every texture.
  2. Maps every (region, rel_path) texture to a canonical path under
     Assets/_Generated/World/_Shared/Textures/<bucket>/...
     - Identical (sha256, meta_sig) collapse to ONE shared path and ONE deterministic GUID.
     - Same filename with DIFFERENT sha256 (e.g. signs/E-2_27981.png) or DIFFERENT meta_sig
       never collide: they receive deterministic content-addressed paths (<stem>__<key12><ext>).
  3. Optionally writes remapped COPIES of .mat and .unity text assets into --stage-out
     (never mutates source regions, Data/, or .meta files in place), then verifies:
     - zero dangling texture GUID references,
     - zero path/GUID collisions,
     - idempotence of remapping.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import re
from collections import defaultdict
from dataclasses import dataclass
from pathlib import Path

SHARED_PREFIX = "Assets/_Generated/World/_Shared/Textures"
GUID_RE = re.compile(r"guid:\s*([0-9a-f]{32})")
META_GUID_RE = re.compile(r"^guid:\s*([0-9a-f]{32})\s*$", re.MULTILINE)


@dataclass(frozen=True)
class TextureRecord:
    region: str
    rel: str          # relative to <region>/, POSIX, e.g. Textures/PBR/facade_atlas/T_facade_atlas_BaseColor.png
    bucket: str       # PBR | Fab | Root
    size: int
    sha256: str
    old_guid: str
    meta_sig: str


def classify_bucket(rel: str) -> str:
    parts = rel.split("/")
    if len(parts) > 2 and parts[1] == "PBR":
        return "PBR"
    if len(parts) > 2 and parts[1] == "Fab":
        return "Fab"
    return "Root"


def sha256_file(path: Path) -> str:
    h = hashlib.sha256()
    with path.open("rb") as f:
        while buf := f.read(4 * 1024 * 1024):
            h.update(buf)
    return h.hexdigest()


def parse_meta(meta_path: Path) -> tuple[str, str]:
    txt = meta_path.read_text(encoding="utf-8", errors="replace")
    m = META_GUID_RE.search(txt)
    if not m:
        raise ValueError(f"Missing guid in {meta_path}")
    guid = m.group(1)
    keep = []
    for line in txt.splitlines():
        s = line.strip()
        if s.startswith(("guid:", "fileFormatVersion:", "externalObjects:")):
            continue
        keep.append(line.rstrip())
    sig = hashlib.sha256("\n".join(keep).encode("utf-8")).hexdigest()[:16]
    return guid, sig


def deterministic_guid(canonical_path: str, content_sha256: str, meta_sig: str) -> str:
    payload = f"kamion-shared-tex/v1|{canonical_path}|{content_sha256}|{meta_sig}".encode("utf-8")
    return hashlib.sha256(payload).hexdigest()[:32]


def suffixed_rel(sub_rel: str, tag: str) -> str:
    p = Path(sub_rel)
    parent = p.parent.as_posix()
    name = f"{p.stem}__{tag}{p.suffix}"
    return name if parent == "." else f"{parent}/{name}"


def scan_region_textures(world_root: Path, region: str) -> list[TextureRecord]:
    rdir = world_root / region
    tdir = rdir / "Textures"
    if not tdir.is_dir():
        return []
    recs: list[TextureRecord] = []
    for fp in sorted(tdir.rglob("*")):
        if not fp.is_file() or fp.suffix == ".meta":
            continue
        meta_path = Path(str(fp) + ".meta")
        if not meta_path.exists():
            continue
        rel = fp.relative_to(rdir).as_posix()
        old_guid, msig = parse_meta(meta_path)
        recs.append(
            TextureRecord(
                region=region,
                rel=rel,
                bucket=classify_bucket(rel),
                size=fp.stat().st_size,
                sha256=sha256_file(fp),
                old_guid=old_guid,
                meta_sig=msig,
            )
        )
    return recs


def build_shared_plan(records: list[TextureRecord], tier: str = "Medium") -> dict:
    """Build deterministic shared-library plan from scanned TextureRecords."""
    # Group by exact content identity: (bucket, sha256, meta_sig)
    by_identity: dict[tuple[str, str, str], list[TextureRecord]] = defaultdict(list)
    for rec in records:
        by_identity[(rec.bucket, rec.sha256, rec.meta_sig)].append(rec)

    # First pick preferred relative path (alphabetically smallest subpath after bucket prefix)
    def preferred_subrel(bucket: str, rel: str) -> str:
        prefix = f"Textures/{bucket}/" if bucket != "Root" else "Textures/"
        return rel[len(prefix):] if rel.startswith(prefix) else rel

    # Count how many distinct identities compete for each (bucket, subrel)
    competing: dict[tuple[str, str], list[tuple[str, str, str]]] = defaultdict(list)
    identity_pref: dict[tuple[str, str, str], str] = {}
    for ident in sorted(by_identity):
        bucket, _sha, _msig = ident
        sub = sorted(preferred_subrel(bucket, r.rel) for r in by_identity[ident])[0]
        identity_pref[ident] = sub
        competing[(bucket, sub)].append(ident)

    shared_entries: dict[str, dict] = {}
    remap_by_region: dict[str, dict[str, dict]] = defaultdict(dict)
    conflicts: list[dict] = []
    used_paths: dict[str, tuple[str, str, str]] = {}
    used_guids: dict[str, tuple[str, str, str]] = {}

    for ident in sorted(by_identity):
        bucket, sha, msig = ident
        group = sorted(by_identity[ident], key=lambda r: (r.region, r.rel))
        sub = identity_pref[ident]
        needs_suffix = len(competing[(bucket, sub)]) > 1
        if needs_suffix:
            tag = hashlib.sha256(f"{sha}|{msig}".encode("utf-8")).hexdigest()[:12]
            sub_final = suffixed_rel(sub, tag)
            conflicts.append({
                "bucket": bucket,
                "preferred_subrel": sub,
                "assigned_subrel": sub_final,
                "sha256": sha,
                "meta_sig": msig,
                "regions": sorted({r.region for r in group}),
                "competing_count": len(competing[(bucket, sub)]),
            })
        else:
            sub_final = sub

        bucket_dir = f"{bucket}/{tier}" if bucket in ("PBR", "Fab") else bucket
        canonical_path = f"{SHARED_PREFIX}/{bucket_dir}/{sub_final}"
        guid = deterministic_guid(canonical_path, sha, msig)

        if canonical_path in used_paths and used_paths[canonical_path] != ident:
            raise RuntimeError(f"Canonical path collision: {canonical_path}")
        if guid in used_guids and used_guids[guid] != ident:
            raise RuntimeError(f"Canonical GUID collision: {guid}")
        used_paths[canonical_path] = ident
        used_guids[guid] = ident

        # Track if multiple distinct rel paths collapsed into this identity (intra-region dups)
        collapsed_rels = sorted({r.rel for r in group})
        shared_entries[canonical_path] = {
            "bucket": bucket,
            "canonical_path": canonical_path,
            "guid": guid,
            "sha256": sha,
            "meta_sig": msig,
            "size": group[0].size,
            "source_copies": len(group),
            "source_regions": sorted({r.region for r in group}),
            "collapsed_rels": collapsed_rels,
        }
        for r in group:
            remap_by_region[r.region][r.old_guid] = {
                "old_rel": r.rel,
                "new_path": canonical_path,
                "new_guid": guid,
            }

    total_bytes = sum(r.size for r in records)
    unique_bytes = sum(e["size"] for e in shared_entries.values())
    intra_collapsed = [e for e in shared_entries.values() if len(e["collapsed_rels"]) > 1]

    return {
        "schema": "kamion/world-shared-texture-plan/1",
        "tier": tier,
        "regions": sorted({r.region for r in records}),
        "stats": {
            "source_files": len(records),
            "unique_shared_assets": len(shared_entries),
            "source_bytes": total_bytes,
            "unique_bytes": unique_bytes,
            "excess_bytes": total_bytes - unique_bytes,
            "conflict_entries": len(conflicts),
            "intra_or_alias_collapsed_groups": len(intra_collapsed),
        },
        "conflicts": conflicts,
        "collapsed_groups": [
            {
                "canonical_path": e["canonical_path"],
                "size": e["size"],
                "collapsed_rels": e["collapsed_rels"],
            }
            for e in intra_collapsed
        ],
        "shared_assets": [shared_entries[k] for k in sorted(shared_entries)],
        "remap_by_region": {k: remap_by_region[k] for k in sorted(remap_by_region)},
    }


def remap_text_guids(text: str, guid_map: dict[str, str]) -> tuple[str, int]:
    hits = 0

    def repl(m: re.Match[str]) -> str:
        nonlocal hits
        g = m.group(1)
        if g in guid_map:
            hits += 1
            return f"guid: {guid_map[g]}"
        return m.group(0)

    return GUID_RE.sub(repl, text), hits


def stage_remap_region(world_root: Path, region: str, plan: dict, stage_out: Path) -> dict:
    """Copy .mat and .unity files from source region to stage_out and remap texture GUIDs."""
    rdir = world_root / region
    out_rdir = stage_out / region
    old_to_new = {old: info["new_guid"] for old, info in plan["remap_by_region"].get(region, {}).items()}
    valid_new_guids = {info["new_guid"] for info in plan["remap_by_region"].get(region, {}).values()}

    files_checked = 0
    files_changed = 0
    refs_rewritten = 0
    dangling_old_guids = 0
    non_idempotent = 0

    targets = sorted(list((rdir / "Materials").rglob("*.mat")) + list(rdir.glob("*.unity")))
    for fp in targets:
        rel = fp.relative_to(rdir)
        txt = fp.read_text(encoding="utf-8", errors="replace")
        remapped, n = remap_text_guids(txt, old_to_new)
        # Idempotence check: second pass must rewrite 0 refs (unless a new guid somehow equals an old guid)
        remapped2, n2 = remap_text_guids(remapped, {k: v for k, v in old_to_new.items() if k != v})
        if remapped2 != remapped or n2 != 0:
            non_idempotent += 1
        # Verify no old (unshared) texture GUID remains unless it already equaled a new canonical GUID
        leftover = [g for g in GUID_RE.findall(remapped) if g in old_to_new and g not in valid_new_guids]
        dangling_old_guids += len(leftover)
        files_checked += 1
        if n > 0:
            files_changed += 1
            refs_rewritten += n
        dst = out_rdir / rel
        dst.parent.mkdir(parents=True, exist_ok=True)
        dst.write_text(remapped, encoding="utf-8")

    return {
        "region": region,
        "files_checked": files_checked,
        "files_changed": files_changed,
        "refs_rewritten": refs_rewritten,
        "dangling_old_guids": dangling_old_guids,
        "non_idempotent_files": non_idempotent,
    }


def main() -> None:
    ap = argparse.ArgumentParser()
    ap.add_argument("--world-root", type=Path, required=True)
    ap.add_argument("--regions", required=True, help="Comma-separated region ids")
    ap.add_argument("--tier", default="Medium")
    ap.add_argument("--out", type=Path, required=True, help="Output directory for plan JSON & staged remap")
    ap.add_argument("--stage-remap", action="store_true")
    args = ap.parse_args()

    regions = [x.strip() for x in args.regions.split(",") if x.strip()]
    all_recs: list[TextureRecord] = []
    for r in regions:
        recs = scan_region_textures(args.world_root, r)
        print(f"SCANNED {r}: {len(recs)} textures")
        all_recs.extend(recs)

    plan = build_shared_plan(all_recs, tier=args.tier)
    args.out.mkdir(parents=True, exist_ok=True)
    (args.out / "shared_plan.json").write_text(json.dumps(plan, indent=2, ensure_ascii=False), encoding="utf-8")

    if args.stage_remap:
        stage_dir = args.out / "staged"
        reports = [stage_remap_region(args.world_root, r, plan, stage_dir) for r in regions]
        (args.out / "remap_report.json").write_text(json.dumps(reports, indent=2, ensure_ascii=False), encoding="utf-8")
        for rep in reports:
            print(
                f"REMAPPED {rep['region']}: files={rep['files_checked']} changed={rep['files_changed']} "
                f"refs={rep['refs_rewritten']} dangling={rep['dangling_old_guids']} non_idemp={rep['non_idempotent_files']}"
            )

    st = plan["stats"]
    print(
        f"PLAN: regions={len(regions)} source_files={st['source_files']} uniq_shared={st['unique_shared_assets']} "
        f"source={st['source_bytes']/1048576:.2f} MiB uniq={st['unique_bytes']/1048576:.2f} MiB "
        f"excess={st['excess_bytes']/1048576:.2f} MiB conflicts={st['conflict_entries']} "
        f"collapsed_groups={st['intra_or_alias_collapsed_groups']}"
    )


if __name__ == "__main__":
    main()
