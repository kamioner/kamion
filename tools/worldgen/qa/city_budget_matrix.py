"""Report catalog-wide GIS estimates and player p95 budgets from a build summary CSV."""
import argparse
import csv
import json
import re
import sys
from pathlib import Path

from city_budget_analysis import REPO, classify_tile


CAMERA = re.compile(r"^(\S+): objects=\d+ drawsEst=(\d+) shadowDrawsEst=\d+ trisK=\d+ trisExact=(\d+)", re.M)


def mesh_estimate(directory, region, tier):
    path = directory / f"{region}-{tier}.txt"
    if not path.exists():
        return "", "", "", ""
    cameras = CAMERA.findall(path.read_text(encoding="utf-8-sig"))
    if not cameras:
        raise ValueError(f"Brak kamer w raporcie {path}")
    top_dc = max(cameras, key=lambda row: int(row[1]))
    top_tris = max(cameras, key=lambda row: int(row[2]))
    return top_tris[0], int(top_tris[2]), top_dc[0], int(top_dc[1])


def matrix(summary, directory):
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
            mesh = mesh_estimate(directory, region, tier)
            runs = samples.get((region, tier), [])
            if not runs:
                yield region, kind, tier, estimate, *mesh, "", "", "", tri_limit, dc_limit, "UNVERIFIED"
            for row in runs:
                tris, dc = (float(row[k]) for k in ("tris_p95", "dc_p95"))
                status = "PASS" if 0 < tris <= tri_limit and 0 < dc <= dc_limit else "FAIL"
                yield region, kind, tier, estimate, *mesh, row["id"], tris, dc, tri_limit, dc_limit, status


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("summary", type=Path)
    parser.add_argument("--imports", type=Path, default=REPO / "artifacts/world/budgets")
    parser.add_argument("--require-pass", action="store_true")
    args = parser.parse_args()
    writer = csv.writer(sys.stdout, lineterminator="\n")
    writer.writerow("region type tier gis_tris_est mesh_tris_cam mesh_tris_est mesh_dc_cam mesh_dc_est run tris_p95 dc_p95 tris_limit dc_limit status".split())
    with args.summary.open(encoding="utf-8-sig", newline="") as source:
        rows = list(matrix(source, args.imports))
    writer.writerows(rows)
    sys.exit(int(args.require_pass and any(r[-1] != "PASS" for r in rows)))
