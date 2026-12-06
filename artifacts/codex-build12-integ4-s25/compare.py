from collections import Counter
import json
import sys

from integrate import BEFORE, EVIDENCE, csv_rows, save


def status_counts(rows, key):
    return dict(Counter(r[key] for r in rows))


def geo_key(row):
    return (tuple(sorted((row["a"], row["b"]))), row["osm_way"], tuple(row["xy"]))


def seam_compare():
    before, after = [json.loads((folder / "seam-z-registry.json").read_bytes()) for folder in (BEFORE, EVIDENCE)]
    old, new = [{geo_key(r): r for r in rows} for rows in (before, after)]
    assert len(old) == len(before) and len(new) == len(after)
    print("Primary rows before/after", status_counts(before, "status"), status_counts(after, "status"))
    print("Pair-level before/after",
          *[status_counts(csv_rows(folder / "seam-z-coverage.csv"), "status") for folder in (BEFORE, EVIDENCE)])
    changes = []
    for key in sorted(old.keys() | new.keys()):
        a, b = [m.get(key, {}) for m in (old, new)]
        if a.get("status") != b.get("status"):
            changes.append(dict(pair=":".join(key[0]), way=key[1], xy=key[2],
                                before=a.get("status"), after=b.get("status"),
                                before_lod0=a.get("dz"), after_lod0=b.get("dz"),
                                before_collision=a.get("collision_dz"), after_collision=b.get("collision_dz")))
    save("seam-z-status-changes.csv", changes)
    print("Status changes", dict(Counter((r["before"], r["after"]) for r in changes)))


def gis_compare():
    focus = {r["tile"] for r in csv_rows(BEFORE / "gis-before-20.csv")}
    for label, rows in (("integ3", csv_rows(BEFORE / "gis-81.csv")), ("integ4", csv_rows(EVIDENCE / "gis-81.csv"))):
        for label_scope, scope in (("81", rows), ("20", [r for r in rows if r["tile"] in focus])):
            reports = [r for r in scope if r["seconds"]]
            print(label, label_scope, "reports", len(reports), "skipped", len(scope) - len(reports),
                  "tiles with errors", sum(int(r["errors"]) > 0 for r in reports),
                  {metric: sum(int(r[metric]) for r in reports) for metric in ("errors", "warnings", "info")})
    data = [json.loads((folder / "gis-errors.json").read_bytes()) for folder in (BEFORE, EVIDENCE)]
    def key(r):
        detail = r.get("detail")
        if r["category"] == "validator_exception" and "plot_canopy.json" in detail:
            detail = "missing plot_canopy.json"
        return json.dumps([r.get(k) for k in ("tile", "category", "id", "e", "n")] + [detail], ensure_ascii=False)

    old, new = [Counter(map(key, rows)) for rows in data]
    changes = []
    for state, group, counts in (("added", data[1], new-old), ("removed", data[0], old-new)):
        for row in group:
            code = key(row)
            if counts[code]:
                changes.append(dict(change=state, **row))
                counts[code] -= 1
    print("GIS changes", dict(Counter((r["change"], r["category"]) for r in changes)))
    (EVIDENCE / "gis-differences.json").write_text(json.dumps(changes, indent=2, ensure_ascii=False), encoding="utf-8")


if __name__ == "__main__":
    if not sys.argv[1:] or "seams" in sys.argv[1:]:
        seam_compare()
    if not sys.argv[1:] or "gis" in sys.argv[1:]:
        gis_compare()


