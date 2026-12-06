import json
from integrate import CENTRAL, ROOT, csv_rows, git, save

BASE = "a9ceb93d4"
OLD = CENTRAL / "artifacts/codex-redo-runner-s25/runs/build12-redo2"


def flags(data):
    return {c["id"]: c for c in data.get("chains", [])
            if "grade_limit" in c and "max_grade" in c and c["max_grade"] > c["grade_limit"]}


def main():
    before_count, after_count, changes, missing = 0, 0, [], []
    for r in csv_rows(OLD / "progress.csv"):
        tile = r["tile"]
        path = f"Data/Regions/{tile}/generated/roads_qa.json"
        if not (ROOT / path).exists():
            missing.append(tile)
            continue
        a, b = [flags(json.loads(git(ROOT, "show", f"{ref}:{path}"))) for ref in (BASE, "HEAD")]
        before_count += len(a)
        after_count += len(b)
        for key in sorted(a.keys() ^ b.keys()):
            previous, latest = a.get(key), b.get(key)
            selected = previous or latest
            changes.append(dict(tile=tile, chain=key, state="removed" if previous else "added",
                                max_grade=(previous or latest)["max_grade"], limit=selected["grade_limit"],
                                length_m=selected["length_m"]))
    if changes:
        save("roads-qa-grade-changes.csv", changes)
    print("Raw threshold rows without validator filters", before_count, "->", after_count, "missing", missing)
    for row in changes:
        print(row)


if __name__ == "__main__":
    main()

