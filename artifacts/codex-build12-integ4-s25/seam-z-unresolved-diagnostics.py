import json

from integrate import EVIDENCE, csv_rows, save


def side(section):
    axis = [r for r in section if r["lateral_m"] == 0]
    near = [r for r in axis if r["inside_m"] <= 0.30]
    return dict(lod0_near=sum(bool(p["lod0_candidates"]) for p in near),
                collision_near=sum(bool(p["collision_candidates"]) for p in near),
                observed_layers_near=sorted({k for r in near for k in r["hits"]}),
                nearest_lod0_m=next((r["inside_m"] for r in axis if r["lod0_candidates"]), None),
                nearest_collision_m=next((r["inside_m"] for r in axis if r["collision_candidates"]), None))


def main():
    report = json.loads((EVIDENCE / "seam-z-registry.json").read_bytes())
    lookup = {(frozenset((r["a"], r["b"])), r["osm_way"], tuple(r["xy"])): r for r in report}
    result = []
    for r in csv_rows(EVIDENCE / "seam-z-unresolved.csv"):
        key = frozenset(r["pair"].split(":")), int(r["way"]), tuple(json.loads(r["xy"]))
        match = lookup[key]
        a, b = [side(match["sections"][match[t]]) for t in ("a", "b")]
        reason = "overlapping candidate heights span threshold"
        if min(a["lod0_near"], b["lod0_near"], a["collision_near"], b["collision_near"]) < 2:
            reason = "insufficient matching near-edge elevations"
        result.append(dict(**r, raw_a=match["a"], raw_b=match["b"], reason=reason,
                           side_a=json.dumps(a), side_b=json.dumps(b)))
    save("seam-z-unresolved-diagnostics.csv", result)
    print("Unresolved records diagnosed", len(result))


if __name__ == "__main__":
    main()

