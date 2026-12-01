"""Cab-height visibility measurements against NMT/NMPT for the DW670 end run."""
import csv
import json
from pathlib import Path

import numpy as np
from shapely.geometry import LineString, Point

from preview_grajewo import Ground
from survey_suchowola import ROOT

ARTIFACT = ROOT / "artifacts/codex-hero-suchowola-s25"
ORIGIN = np.array([771851, 643327])
BOUNDS = (771600, 642350, 772900, 644350)
SIGHT_BOUNDS = (770815, 642350, 772900, 644355)
NMT = "gugik-nmt-2025-d67-etap6"
NMPT = "gugik-nmpt-2025-d67-etap6"
EYE_M = 2.6  # WORKING_VALUE, consistent with the region's other cab QA cameras.


def route_from_research(path):
    routes = json.loads(path.read_text(encoding="utf-8"))["routes"]
    line = LineString(next(r["point_chain"] for r in routes if r["label"] == "DW670"))
    visits = []
    with (ROOT / "Data/Plans/d67-etap6/przejazd.csv").open(encoding="utf-8", newline="") as stream:
        for tile, _, _, e0, n0, _, _, e1, n1 in csv.reader(stream):
            if tile == "dw670-20":
                start = line.project(Point(float(e0), float(n0)))
                end = line.project(Point(float(e1), float(n1)))
                dist = np.r_[np.arange(start, end, 5), end]
                stations = np.array([line.interpolate(s).coords[0] for s in dist]) - ORIGIN
                travel = np.array([line.interpolate(s - 5).coords[0] for s in dist]) - ORIGIN
                visits.append((dist, stations, stations - travel))
    if len(visits) != 2:
        raise ValueError(f"Expected two dw670-20 visits in the plan, got {len(visits)}")
    return line, visits


def clearance(nmpt, camera, target, exclude_m):
    """Minimum clearance along a ray outside the target's own survey cells."""
    length = np.linalg.norm(target[:2] - camera[:2])
    t = np.arange(5, length - exclude_m, .5) / length
    e, n, z = (camera + t[:, None] * (target - camera)).T
    return float((z - nmpt.sample(e, n)).min())


def main():
    ARTIFACT.mkdir(parents=True, exist_ok=True)
    research = Path("C:/Users/matma/Documents/Claude/kamion/artifacts/codex-road-synthesis-s25/pomiary.json")
    line, visits = route_from_research(research)
    nmt, nmpt = [Ground(ORIGIN, SIGHT_BOUNDS, d) for d in (NMT, NMPT)]
    target_xy = np.array([[771726.83, 642686.53], [771728.77, 642703.24],
                          [771758, 642629], [771758, 642615]]) - ORIGIN
    arch_ground = float(nmt.sample(*target_xy[-1]))
    targets = [
        ("church_s", *target_xy[0], 173.0, 12),
        ("church_n", *target_xy[1], 173.0, 12),
        ("stone", *target_xy[2], float(nmt.sample(*target_xy[2])) + 2.5, 6),  # generous WORKING_VALUE
        ("arch_nmpt_max", *target_xy[3], 160.95, 10),
        ("arch_working_min", *target_xy[3], arch_ground + 22, 10),
        ("arch_working_max", *target_xy[3], arch_ground + 26, 10),
    ]
    rows = []
    for visit, (chainages, stations, travel) in enumerate(visits, 1):
        for km, xy, vec in zip(chainages / 1000, stations, travel):
            camera = np.r_[xy, float(nmt.sample(*xy)) + EYE_M]
            bearings = np.degrees(np.arctan2(target_xy[:, 0] - xy[0], target_xy[:, 1] - xy[1]))
            heading = np.degrees(np.arctan2(*vec)) % 360
            rows.append({
                "visit": visit, "km": round(float(km), 5), "pos_en": xy.round(3).tolist(),
                "eye_evrf_m": round(float(camera[2]), 3), "heading_deg": round(float(heading), 2),
                "bearing_to_church_deg": round(float(bearings[0] % 360), 2),
                "bearing_to_park_deg": round(float(bearings[3] % 360), 2),
                "clearance_m": {name: round(clearance(nmpt, camera, np.array([e, n, z]), exclude), 3)
                                for name, e, n, z, exclude in targets},
            })
    summary = {}
    for name, *_ in targets:
        visible = [r for r in rows if r["clearance_m"][name] > 0]
        summary[name] = {"clear_stations": len(visible), "clear_stations_per_visit":
                         [sum(r["visit"] == i for r in visible) for i in (1, 2)],
                         "best": max(rows, key=lambda r: r["clearance_m"][name])}
    print(json.dumps({"count": len(rows), "summary": summary}, indent=2))
    nearby = np.asarray(line.coords)
    nearby = nearby[np.where(nearby[:, 1] < BOUNDS[3])[0][-45:]].tolist()
    report = {"sample_count": len(rows), "nmt": nmt.source, "nmpt": nmpt.source,
              "dk8_tail_e_n": nearby, "targets_e_n_z_exclusion_m": [
                  [name, e + ORIGIN[0], n + ORIGIN[1], z, exclude] for name, e, n, z, exclude in targets],
              "summary": summary, "stations": rows}
    (ARTIFACT / "sightlines.json").write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")


if __name__ == "__main__":
    main()
