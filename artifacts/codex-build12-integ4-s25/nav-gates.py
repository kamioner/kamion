import ast
from collections import Counter
import hashlib
import json
import re
from unittest.mock import patch

from integrate import BEFORE, EVIDENCE, LANES, NAV, ROOT, RUN
from integrate import csv_rows, git, manifest_entries, ownership, save, sha
from tools.ui import build_nav_map as knav
from tools.worldgen.navgraph import build_route_graph as krtg

OLD_GENERATOR = "e46d3f5cfe6c8d67826ef6721c8080cbf73af906"


def legacy_dp():
    source = git(ROOT, "show", f"{OLD_GENERATOR}:tools/ui/build_nav_map.py").decode()
    tree = ast.parse(source)
    dp = next(node for node in tree.body if isinstance(node, ast.FunctionDef) and node.name == "dp")
    scope = {"math": knav.math}
    exec(compile(ast.Module(body=[dp], type_ignores=[]), "<build12-redo2 dp>", "exec"), scope)
    return scope["dp"]


def main():
    owner = ownership()
    manifest_rows = csv_rows(BEFORE / "inventory-81.csv")
    inventory, rows = [], []
    log = (EVIDENCE / "krtg.log").read_text(encoding="utf-8-sig")
    audit = {tile: (ast.literal_eval(local), ast.literal_eval(clipped))
             for tile, local, clipped in re.findall(
                 r"^([^:\n]+): unmapped OSM restrictions: local=(\[[^]]*\]), clipped references=(\[[^]]*\])",
                 log, re.M)}
    old_dp = legacy_dp()
    old_nav = {r["tile"]: r for r in csv_rows(BEFORE / "navigation-81.csv")}
    for previous in manifest_rows:
        tile = previous["tile"]
        is_seamfix = tile in owner
        archive = RUN if is_seamfix else RUN.parent / previous["run_id"]
        knav_snapshot = archive / "knav" / tile / f"{tile}.bytes"
        n_path = ROOT / NAV / knav_snapshot.name
        r_path = ROOT / NAV / f"{tile}_route.bytes"
        n_sha, r_sha = sha(n_path), sha(r_path)
        strict_path = EVIDENCE / "krtg" / r_path.name
        raw = r_path.read_bytes()
        prior = old_nav[tile]
        r_parsed = krtg.parse(raw)
        result = knav.main(["--region", tile, "--out-dir", str(EVIDENCE / "knav")])
        n_current = sha(EVIDENCE / "knav" / n_path.name)
        n_replayed = n_current
        if n_current != n_sha and previous["run_id"] == "build12-redo2" and not is_seamfix:
            with patch.object(knav, "dp", old_dp):
                result = knav.main(["--region", tile, "--out-dir", str(EVIDENCE / "knav-redo2")])
            n_replayed = sha(EVIDENCE / "knav-redo2" / n_path.name)
        local, clipped = audit.get(tile, ([], []))
        n_meta = sha(n_path.with_suffix(".bytes.meta"))
        r_meta = sha(r_path.with_suffix(".bytes.meta"))
        assert n_meta and r_meta
        rows.append(dict(tile=tile, krtg_version=r_parsed["version"], krtg_sha=r_sha,
                         krtg_strict_sha=sha(strict_path), krtg_strict_match=r_sha == sha(strict_path),
                         krtg_base_sha=prior["krtg_sha"],
                         via_way=len(r_parsed["via_way_restrictions"]),
                         via_way_base=int(prior["via_way"]),
                         local_ids=local, clipped_ids=clipped, krtg_meta_sha=r_meta,
                         knav_version=int.from_bytes(n_path.read_bytes()[4:6], "little"),
                         knav_sha=n_sha, knav_runner_sha=sha(knav_snapshot), knav_current_sha=n_current,
                         knav_replayed_sha=n_replayed, knav_meta_sha=n_meta,
                         knav_match=int.from_bytes(n_path.read_bytes()[4:6], "little") == 2 and result == 0 and n_sha == n_replayed == sha(knav_snapshot)))
        manifest_name = f"Data/Regions/{tile}/generated/world_manifest.json"
        raw = git(ROOT, "show", f"HEAD:{manifest_name}")
        world = json.loads(raw)
        original_sha = previous["runner_or_previous_manifest_sha"]
        if is_seamfix:
            original_sha = sha(LANES[owner[tile]] / manifest_name)
        inventory.append(dict(tile=tile, run_id=RUN.name if is_seamfix else previous["run_id"],
                              lane=owner[tile] if is_seamfix else previous["lane"],
                              revision=json.loads((RUN / "plan.json").read_bytes())["revision"] if is_seamfix else previous["revision"],
                              committed_manifest_sha=hashlib.sha256(raw).hexdigest(),
                              runner_or_previous_manifest_sha=original_sha,
                              products=len(list(manifest_entries(world))),
                              far_high_sha=world["far_field"]["High"]["sha256"],
                              far_low_sha=world["far_field"]["Low"]["sha256"]))
    save("navigation-81.csv", rows)
    save("inventory-81.csv", inventory)
    for field in ("krtg_strict_match", "knav_match"):
        print(field, Counter(r[field] for r in rows))
    print("via-way", sum(r["via_way_base"] for r in rows), "->", sum(r["via_way"] for r in rows))
    print("local", sum(len(r["local_ids"]) for r in rows), "clipped", sum(len(r["clipped_ids"]) for r in rows))
    return any(not r["knav_match"] or not r["krtg_strict_match"] for r in rows)


if __name__ == "__main__":
    raise SystemExit(main())



