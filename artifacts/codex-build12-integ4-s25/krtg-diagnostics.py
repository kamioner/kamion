import ast
from collections import Counter
import json
import re

from integrate import BEFORE, CENTRAL, EVIDENCE, NAV, OUT, ROOT, csv_rows, save
from tools.worldgen.navgraph import build_route_graph as krtg

PRIOR = CENTRAL / "artifacts/codex-build12-integ2-s25"
REFERENCE = CENTRAL / "artifacts/codex-build12-krtg-s25"


def main():
    log = (EVIDENCE / "krtg.log").read_text(encoding="utf-8-sig")
    previous = {(r["tile"], int(r["relation"])): r for r in csv_rows(PRIOR / "krtg-local-restrictions.csv")}
    route_ids = {(r["tile"], int(r["relation"])): r for r in csv_rows(BEFORE / "krtg-via-way-ids.csv")}
    verdicts = re.findall(r"^([^:\n]+): unmapped OSM restrictions: local=(\[[^]]*\]), clipped references=(\[[^]]*\])$",
                          log, re.M)
    classification = []
    for label, marker in (
        ("parking_aisle", "OSM restrictions on excluded parking aisles"),
        ("conditional_only", "conditional-only OSM restrictions (UNVERIFIED)"),
        ("missing_pbf_member", "OSM restrictions with missing PBF members (UNVERIFIED)"),
        ("via_way_unverified", "unmapped via-way OSM restrictions (UNVERIFIED)"),
        ("clipped", ""),
        ("local", ""),
    ):
        lane = ([(tile, clipped if label == "clipped" else local) for tile, local, clipped in verdicts]
                if not marker else re.findall(rf"^([^:\n]+): {re.escape(marker)}: (.+)$", log, re.M))
        for tile, data in lane:
            entries = ast.literal_eval(data)
            for rid in entries:
                detail = entries[rid] if isinstance(entries, dict) else None
                classification.append(dict(tile=tile, relation=rid, reason=label,
                                           detail=json.dumps(detail, ensure_ascii=False) if detail else ""))
    if classification:
        save("krtg-strict-reasons.csv", classification)
    print("Strict ID classifications", Counter(r["reason"] for r in classification))
    print("Strict verdicts", len(verdicts))
    local_rows, via_rows = [], []
    path_checks = []
    for r in csv_rows(EVIDENCE / "navigation-81.csv"):
        tile = r["tile"]
        region = ROOT / f"Data/Regions/{tile}"
        restrictions = json.loads((region / "turn_restrictions.json").read_bytes())["restrictions"]
        ids = ast.literal_eval(r["local_ids"])
        via_turns = [rel for rel in restrictions if rel.get("via_is_way") or rel.get("via_ways")]
        if not ids and not via_turns:
            continue
        graph = krtg.load_graph(tile)
        closed = krtg.load_closed_edges(tile, graph)
        origin = krtg.read_origin(region)
        binary_paths = krtg.parse((ROOT / NAV / f"{tile}_route.bytes").read_bytes())["via_way_restrictions"]
        collected = set()
        for rel in via_turns:
            sequences = krtg.build(graph, origin, [rel], closed_edges=closed)["via_way_restrictions"]
            collected.update(sequences)
            ref = route_ids.get((tile, rel["id"]))
            paths = json.dumps(sequences, separators=(",", ":"))
            via_rows.append(dict(tile=tile, relation=rel["id"], kind=rel.get("restriction"),
                                 via_ways=rel.get("via_ways"), encoded=bool(sequences), directed_paths=paths,
                                 matches_base_paths=bool(ref and paths == ref["directed_paths"]),
                                 baseline_same_krtg=r["krtg_base_sha"] == r["krtg_sha"]))
        path_checks.append(sorted(collected) == binary_paths)
        for rel in restrictions:
            if rel["id"] in ids:
                p = previous.get((tile, rel["id"]), {})
                local_rows.append(dict(tile=tile, relation=rel["id"], restriction=rel.get("restriction"),
                                       via=rel.get("via_node"), from_ways=rel.get("from_ways") or [rel.get("from_way")],
                                       to_ways=rel.get("to_ways") or [rel.get("to_way")],
                                       from_reason=p.get("from_reason", "UNVERIFIED"),
                                       to_reason=p.get("to_reason", "UNVERIFIED"), previously_local=bool(p)))
    if local_rows:
        save("krtg-local-restrictions.csv", local_rows)
    save("krtg-via-way-ids.csv", via_rows)
    print("Via-way IDs", Counter(r["encoded"] for r in via_rows))
    print("Via-way pools match", sum(path_checks), "/", len(path_checks))
    for r in local_rows:
        print(r)
    is_same = all(r["matches_base_paths"] for r in via_rows) and len(via_rows) == len(route_ids)
    print("Comparison with pre-seamz path evidence", is_same)
    return not (is_same and all(path_checks))


if __name__ == "__main__":
    raise SystemExit(main())

