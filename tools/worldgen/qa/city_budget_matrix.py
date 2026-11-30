"""Report catalog-wide GIS estimates and player p95 budgets from a build summary CSV."""
import argparse
import csv
import json
import sys
from pathlib import Path

from city_budget_analysis import REPO, classify_tile


def matrix(summary):
    samples = {}
    for row in csv.DictReader(summary):
        if not row["id"].startswith(("city-", "cab-")) or row["tier"] not in ("High", "Low"):
            continue
        scene = row["scene"].removesuffix("_High")
        region = "bialystok-industrial-c" if scene == "WorldC" else scene.removeprefix("World_")
        if row["dc_p95"] and row["tris_p95"]:
            samples.setdefault((region, row["tier"]), []).append(row)
    catalog = REPO / "game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json"
    for entry in json.loads(catalog.read_text(encoding="utf8"))["regions"]:
        region = entry["id"]
        path = REPO / "Data/Regions" / region / "generated/streetscape_qa.json"
        qa = json.loads(path.read_text(encoding="utf8"))
        kind = classify_tile(region, sum(qa["buildings"]["subtypes"].values()))
        for tier in ("High", "Low"):
            frames = qa["mesh_budget"]["frame_estimate"]
            estimate = max(f["tris_" + tier.lower()] for f in frames)
            tri_limit = 2_000_000 if tier == "Low" else 6_000_000
            dc_limit = 2800 if region in ("bialystok-bojary", "bialystok-wygoda") else 4000
            if tier == "Low":
                dc_limit = 1600
            runs = samples.get((region, tier), [])
            if not runs:
                yield region, kind, tier, estimate, "", "", "", tri_limit, dc_limit, "UNVERIFIED"
            for row in runs:
                tris, dc = (float(row[k]) for k in ("tris_p95", "dc_p95"))
                status = "PASS" if 0 < tris <= tri_limit and 0 < dc <= dc_limit else "FAIL"
                yield region, kind, tier, estimate, row["id"], tris, dc, tri_limit, dc_limit, status


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("summary", type=Path)
    parser.add_argument("--require-pass", action="store_true")
    args = parser.parse_args()
    writer = csv.writer(sys.stdout, lineterminator="\n")
    writer.writerow("region type tier gis_tris_est run tris_p95 dc_p95 tris_limit dc_limit status".split())
    with args.summary.open(encoding="utf-8-sig", newline="") as source:
        rows = list(matrix(source))
    writer.writerows(rows)
    sys.exit(int(args.require_pass and any(r[-1] != "PASS" for r in rows)))
