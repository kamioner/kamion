"""Reproduce the build #12 redo input audit without modifying world data."""
import csv
import hashlib
import json
import subprocess
from collections import Counter, deque
from functools import cache
from pathlib import Path

from tools.worldgen import wave_preflight as preflight

preflight.sha256_of = cache(preflight.sha256_of)
ROOT = preflight.ROOT
OUT = ROOT / "artifacts/codex-redo-queue-s25"
MAIN = preflight.DERIVED.resolve().parents[2]
ART = MAIN / "artifacts"
BASE = "ae1289b728ad7776bc898747f1f7cbc30c76ddac"
WAVE20 = "2529464d2"
WAVE20_ANCHORS = ("bialystok-krywlany", "dw669-wiadukt")
ANCHORS = ("monki", "dk65-monki-07", "monki-e", *WAVE20_ANCHORS,
           "bialystok-porosly", "bialystok-knyszynska", "bialystok-industrial-c",
           "bialystok-wygoda", "dk8-wasilkow-01", "dk8-korycin-01")
GENERATORS = (
    "tools/worldgen/roads", "tools/worldgen/streetscape",
    "tools/worldgen/terrain_mesh", "tools/worldgen/terrain.py",
    "tools/worldgen/build_region.py", "tools/worldgen/navgraph",
)


def git(*args):
    return subprocess.check_output(["git", "-C", str(ROOT), *args])


def table(path, delimiter=","):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream, delimiter=delimiter))


def write(path, records):
    with path.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.DictWriter(stream, fieldnames=list(records[0]))
        writer.writeheader()
        writer.writerows(records)


def signature(paths):
    # Same path+NUL+SHA256 encoding as wave_preflight.signature.
    result = hashlib.sha256()
    for path, digest in sorted(paths.items()):
        result.update(f"{path}\0{digest}\n".encode())
    return result.hexdigest()


def normal_sha(path):
    return hashlib.sha256(path.read_bytes().replace(b"\r\n", b"\n")).hexdigest()


def pinned_inputs(tile, manifest):
    recorded, current = {}, {}
    for name, digest in manifest["sources_sha256"].items():
        if name == "heightmap.r16 (Data/raw)":
            terrain = preflight.read(preflight.REGIONS / tile / "terrain.json")
            path = ROOT / terrain["encoding"]["file"]
            actual = preflight.sha256_of(path) if path.is_file() else None
        else:
            path = preflight.REGIONS / tile / name
            actual = normal_sha(path) if path.is_file() else None
        relative = path.relative_to(ROOT).as_posix()
        recorded[relative] = digest
        current[relative] = actual
    changed = [path for path in recorded if recorded[path] != current[path]]
    return signature(recorded), signature(current), changed


def check_products(manifest):
    issues = []
    for chunk in manifest["chunks"]:
        for item in (chunk, chunk.get("low"), chunk.get("instances")):
            if item is None:
                continue
            path = ROOT / item["file"]
            if not path.is_file():
                issues.append(f"{item['file']}: missing")
            elif "bytes" in item and path.stat().st_size != item["bytes"]:
                issues.append(f"{item['file']}: size")
            elif preflight.sha256_of(path) != item["sha256"]:
                issues.append(f"{item['file']}: sha256")
    return issues


def main():
    tracked = git("ls-tree", "-r", "--name-only", BASE, "--", "Data/Regions").decode().splitlines()
    manifests = {Path(p).parts[2]: ROOT / p for p in tracked if p.endswith("/generated/world_manifest.json")}
    catalog = preflight.read(preflight.CATALOG)
    membership = {"d67-full": set(next(s["regions"] for s in catalog["sets"] if s["name"] == "d67-full"))}
    for stage in (1, 2):
        key = f"d67-etap{stage}"
        tokens = set(preflight.read(ROOT / f"Data/build_regions.{key}.json")["regions"])
        membership[key] = (tokens - {"d67-full"}) | membership["d67-full"]
    build = set.union(*membership.values())
    rows = table(ART / "codex-gen-integration2-s25/redo.csv")
    integration = {row["tile"]: row for row in rows}
    signals = {row["region"] for row in table(ART / "codex-b008-signals-s25/kafle.tsv", "\t")
               if row["redo"] == "redo"}
    roofs = set((ART / "codex-b011-roofs-s25/redo.txt").read_text(encoding="utf-8-sig").split())
    thuja = {row["region"] for row in table(ART / "codex-b019-thuja-s25/kafle-do-redo.csv")}
    lists = {"integration": set(integration), "B-008": signals, "B-011": roofs, "B-019": thuja}
    declared = set.union(*lists.values())

    # Compare production code present at wave 20 acceptance, the newest world
    # generation in this base. The manifest has a generator label, not a code SHA.
    changed = git("diff", "--name-only", WAVE20, BASE, "--", *GENERATORS).decode().splitlines()
    code = [p for p in changed if p.endswith(".py") and "/tests/" not in p]
    previous_paths = set(git("ls-tree", "-r", "--name-only", WAVE20, "--", *GENERATORS).decode().splitlines())
    before_code = {p: hashlib.sha256(git("show", f"{WAVE20}:{p}")).hexdigest()
                   for p in code if p in previous_paths}
    after_code = {p: normal_sha(ROOT / p) for p in code if (ROOT / p).is_file()}
    code_changes = [p for p in code if before_code.get(p) != after_code.get(p)]
    assert signature(before_code) != signature(after_code)

    neighbours = {tile: {other for other, _ in preflight.seam_taper.neighbours(tile)}
                  for tile in manifests}
    changed_regions = git("diff", "--name-only", WAVE20, BASE, "--", "Data/Regions").decode().splitlines()
    old_regions = set(git("ls-tree", "-r", "--name-only", WAVE20, "--", "Data/Regions").decode().splitlines())
    old_region_hashes = {p: hashlib.sha256(git("show", f"{WAVE20}:{p}")).hexdigest()
                         for p in changed_regions if p in old_regions}
    pending = deque((tile, 0) for tile in ANCHORS)
    distances = {}
    while pending:
        tile, distance = pending.popleft()
        if tile not in distances:
            distances[tile] = distance
            pending.extend((other, distance + 1) for other in sorted(neighbours[tile] & manifests.keys()))
    ordered = sorted(manifests, key=lambda tile: (
        tile not in build, tile not in ANCHORS,
        ANCHORS.index(tile) if tile in ANCHORS else distances.get(tile, float("inf")),
        int(integration.get(tile, {}).get("order", 999)), tile,
    ))
    queue, audit, issues = [], [], []
    issue_log = OUT / "produkty-niezgodne.txt"
    for tile in ordered:
        manifest = preflight.read(manifests[tile])
        past, now, changed_inputs = pinned_inputs(tile, manifest)
        source_paths = set(preflight.region_inputs(tile))
        for other in neighbours[tile]:
            source_paths.update(preflight.seam_taper.seam_source_files(preflight.REGIONS / other))
        local_delta = sorted(
            name for path in source_paths
            if (name := path.relative_to(ROOT).as_posix()) in changed_regions
            and old_region_hashes.get(name) != normal_sha(path)
        )
        existing_sources = {p.relative_to(ROOT).as_posix(): preflight.sha256_of(p)
                            for p in source_paths if p.is_file()}
        products = check_products(manifest)
        issues.extend(products)
        maize = manifest.get("field_crops", {})
        stage = 2 if tile.startswith("dw678-") or tile in WAVE20_ANCHORS else 1
        plan = ROOT / f"Data/Plans/d67-etap{stage}"
        try:
            anchor_stamp = preflight.signature(plan, "anchor", [tile])
            stamp_error = ""
        except (ValueError, OSError) as exc:
            anchor_stamp, stamp_error = "", str(exc)
        row = integration.get(tile, {})
        full_estimate = int(row.get("estimate_seconds", 1193))
        estimate = full_estimate if full_estimate > 7 else 1193
        queue.append(dict(order=len(queue) + 1, phase="kotwice" if tile in ANCHORS else "build12" if tile in build else "pozostale",
                          tile=tile, estimate_seconds=estimate))
        audit.append(dict(tile=tile, build12=tile in build, lists=";".join(k for k, v in lists.items() if tile in v),
                          manifest_input_signature=past, actual_input_signature=now,
                          changed_manifest_inputs=";".join(changed_inputs),
                          changed_local_and_seam_inputs_since_wave20=";".join(local_delta),
                          current_region_and_seam_signature=signature(existing_sources),
                          seam_neighbours=";".join(sorted(neighbours[tile])),
                          field_crops=json.dumps(maize, separators=(",", ":")),
                          current_anchor_stamp=anchor_stamp, stamp_error=stamp_error,
                          products_checked_ok=not products, product_issues=len(products)))

    destination = ROOT / "artifacts/lead-s25/redo-runner/queue-build12.csv"
    destination.parent.mkdir(parents=True, exist_ok=True)
    write(destination, queue)
    write(OUT / "odciski.csv", audit)
    write(OUT / "kafle-build12.csv", [dict(tile=tile, **{k: tile in v for k, v in membership.items()})
                                    for tile in sorted(build)])
    metadata = dict(
        base=BASE, accepted_wave=WAVE20,
        input_manifest_changes=Counter(p.split("/")[-1] for row in audit for p in row["changed_manifest_inputs"].split(";") if p),
        tiles_with_manifest_input_changes=sum(bool(row["changed_manifest_inputs"]) for row in audit),
        tiles_with_local_or_seam_changes=sum(bool(row["changed_local_and_seam_inputs_since_wave20"]) for row in audit),
        manifest_count=len(manifests), build_counts={k: len(v) for k, v in membership.items()},
        build_union=len(build), build_missing_manifests=sorted(build - manifests.keys()),
        lists_counts={k: len(v) for k, v in lists.items()}, list_union=len(declared),
        listed_without_manifest=sorted(declared - manifests.keys()),
        built_without_list=sorted(manifests.keys() - declared),
        derived_with_glb_without_manifest=sorted(
            p.name for p in preflight.DERIVED.iterdir()
            if p.name not in manifests and (p / "world/chunk_0_0.glb").is_file()
        ),
        world_product_issue_count=len(issues),
        world_product_issue_tiles=[row["tile"] for row in audit if row["product_issues"]],
        exact_anchor_stamps=sum(bool(row["current_anchor_stamp"]) for row in audit),
        stamp_failures={row["tile"]: row["stamp_error"] for row in audit if row["stamp_error"]},
        accepted_code_signature=signature(before_code), current_code_signature=signature(after_code),
        code_changes=code_changes,
    )
    issue_log.write_text("\n".join(issues), encoding="utf-8")
    (OUT / "audyt.json").write_text(json.dumps(metadata, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(metadata, indent=2))


if __name__ == "__main__":
    main()
