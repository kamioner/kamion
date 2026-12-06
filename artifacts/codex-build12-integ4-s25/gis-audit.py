from collections import Counter
import json
import traceback

from integrate import EVIDENCE, csv_rows, save, OLD
from tools.worldgen.validate import run




def main():
    rows, errors = [], []

    tiles = [r["tile"] for r in csv_rows(OLD / "progress.csv")]
    folder = "gis"
    for tile in tiles:
        try:
            result = run.run(tile, EVIDENCE / folder / tile)
        except Exception as exc:
            rows.append(dict(tile=tile, errors=0, warnings=0, info=0, seconds=""))
            errors.append(dict(tile=tile, category="validator_exception", detail=str(exc)))
            traceback.print_exc()
            continue
        count = result["summary"]["by_severity"]
        rows.append(dict(tile=tile, errors=count.get("error", 0), warnings=count.get("warn", 0),
                         info=count.get("info", 0), seconds=round(result["runtime_s"], 3)))
        for finding in result["findings"]:
            if finding.severity == "error":
                errors.append(dict(tile=tile, **finding.as_dict()))
        print(rows[-1], flush=True)
    save("gis-81.csv", rows)
    (EVIDENCE / f"{folder}-errors.json").write_text(json.dumps(errors, indent=1), encoding="utf-8")
    print("error counts by category", Counter(r["category"] for r in errors))
    return bool(errors)


if __name__ == "__main__":
    raise SystemExit(main())




