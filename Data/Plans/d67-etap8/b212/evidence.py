"""Prepare and plot the B-212 offline rehearsal using the worktree plan and pinned OSM."""

import argparse
import csv
import hashlib
import json
import math
import shutil
import sys
from pathlib import Path

import matplotlib.pyplot as plt
import osmium
import yaml
from pyproj import Transformer
from shapely.geometry import LineString

PLAN = Path(__file__).resolve().parents[1]
ROOT = PLAN.parents[2]
sys.path.insert(0, str(ROOT))
from tools.worldgen.streaming import tile_graph

DIRECTIONS = {"tam": (16, 18, 372723840), "powrot": (18, 16, 372723841)}
RAIL = 672037204
PBF = ROOT / "Data/raw/osm/podlaskie-261108.osm.pbf"
PBF_SHA = "0ff26cd42f175a5711c69b6d3087a9dcd3bb93367eda16809c75a11ce6c3869d"
SETBACK = 60.0  # ADR 0169 and WorldEdgeBuilder.ClosureSetbackM


def tile_id(n):
    return f"s8-zambrow-{n:02}"


def read_csv(path):
    with path.open(encoding="utf-8", newline="") as stream:
        return list(csv.DictReader(stream))


def write_json(path, data):
    path.write_text(json.dumps(data, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")


def ways_from_pbf():
    with PBF.open("rb") as stream:
        if hashlib.file_digest(stream, "sha256").hexdigest() != PBF_SHA:
            raise ValueError("Niezgodny SHA przypiętego PBF")
    wanted = {RAIL, *(way for _, _, way in DIRECTIONS.values())}
    project = Transformer.from_crs(4326, 2180, always_xy=True)
    ways = {}
    for way in osmium.FileProcessor(str(PBF)).with_locations().with_filter(
        osmium.filter.EntityFilter(osmium.osm.WAY)
    ):
        if way.id in wanted:
            ways[way.id] = [(x, y) for x, y in (project.transform(n.lon, n.lat) for n in way.nodes)]
            if ways.keys() == wanted:
                return ways
    raise ValueError(f"Brak OSM ways: {wanted - ways.keys()}")


def prepare(out):
    visits_file = shutil.copyfile(PLAN / "przejazd.csv", out / "przejazd.csv")
    visits = read_csv(visits_file)
    hgv = read_csv(PLAN / "hgv.csv")
    ways = ways_from_pbf()
    tiles = []
    for n in range(15, 20):
        tile = tile_id(n)
        path = ROOT / "Data/Regions" / tile / "region.yaml"
        data = yaml.safe_load(path.read_text(encoding="utf-8"))
        tiles.append(dict(id=tile, **{key: data["bbox"][key] for key in ("xmin", "ymin", "xmax", "ymax")},
                          worldMemoryMB=tile_graph.UNKNOWN_MEMORY_MB,
                          worldMemoryHighMB=tile_graph.UNKNOWN_MEMORY_HIGH_MB))
    for tile in tiles:
        tile["neighbors"] = []
        for neighbor in tiles:
            if tile is neighbor:
                continue
            side, length = tile_graph.side_of(tile, neighbor)
            if side:
                tile["neighbors"].append(dict(id=neighbor["id"], side=side, seamM=length))

    routes = []
    for name, (approach, departure, way) in DIRECTIONS.items():
        ordered = [next(row for row in visits if row["kierunek"] == name and row["region"] == tile_id(i))
                   for i in (approach, 17, departure)]
        axis = []
        for visit in ordered:
            start, through, end = [
                (float(visit[f"{prefix}_E"]), float(visit[f"{prefix}_N"]))
                for prefix in ("start", "via", "koniec")
            ]
            s0, s1 = float(visit["od_m"]), float(visit["do_m"])
            if axis and (s0, *start) != tuple(axis[-1][key] for key in ("S", "X", "Y")):
                raise ValueError("Oś planu nie jest ciągła")
            first = math.dist(start, through)
            middle = s0 + (s1 - s0) * first / (first + math.dist(through, end))
            if not axis:
                axis.append(dict(S=s0, X=start[0], Y=start[1]))
            axis.extend(dict(S=s, X=x, Y=y) for s, (x, y) in ((middle, through), (s1, end)))

        bridge = next(row for row in hgv if row["kierunek"] == name and int(row["way_OSM"]) == way)
        bridge_start, bridge_end = float(bridge["od_m"]), float(bridge["do_m"])
        seam_in, seam_out = float(ordered[1]["od_m"]), float(ordered[1]["do_m"])
        crossing = LineString(ways[way]).intersection(LineString(ways[RAIL]))
        if crossing.geom_type != "Point" or crossing.is_empty:
            raise ValueError(f"Niejednoznaczne przecięcie OSM: {way}/{RAIL}")
        owner = next(t["id"] for t in tiles if t["xmin"] < crossing.x < t["xmax"]
                     and t["ymin"] < crossing.y < t["ymax"])
        routes.append(dict(Name=name, Approach=tile_id(approach), Departure=tile_id(departure),
                           Limit=min(bridge_start, seam_in - SETBACK, seam_out - SETBACK),
                           BridgeStart=bridge_start, BridgeEnd=bridge_end, SeamIn=seam_in, SeamOut=seam_out,
                           Crossing=dict(E=round(crossing.x, 3), N=round(crossing.y, 3), tile=owner, way=way),
                           Axis=axis))
    write_json(out / "input.json", dict(Graph=dict(tiles=tiles), Routes=routes))
    plot_crossings(out, ways, routes, tiles)


def plot_crossings(out, ways, routes, tiles):
    figure, panel = plt.subplots(figsize=(8, 6), layout="constrained")
    for tile in tiles[1:4]:
        panel.add_patch(plt.Rectangle((tile["xmin"], tile["ymin"]), 2048, 2048,
                                      fill=False, edgecolor="#667b88"))
    rail = LineString(ways[RAIL])
    panel.plot(*rail.xy, color="#414952", label=f"Tor OSM {RAIL}")
    for route, color in zip(routes, ("#ac4e31", "#15658a"), strict=True):
        cross = route["Crossing"]
        panel.plot(*zip(*ways[cross["way"]]), color=color, label=f"Pomost OSM {cross['way']}")
        panel.scatter(cross["E"], cross["N"], color=color, zorder=4)
        offset = (-30, 27) if route["Name"] == "tam" else (16, -26)
        panel.annotate(f"Punkt w {cross['tile'][-2:]}", (cross["E"], cross["N"]), xytext=offset,
                       textcoords="offset points", arrowprops={"arrowstyle": "-", "color": color})
    for e, n, label in ((725724, 580931, "17"), (725704, 580827, "18"), (725809, 580928, "16")):
        panel.text(e, n, label, fontsize=11, color="#414952")
    panel.set(xlim=(725678, 725857), ylim=(580813, 580947), xlabel="Wschód [m], EPSG:2180",
              ylabel="Północ [m]", title="Przekroje skrajni do sprawdzenia w Unity")
    panel.ticklabel_format(style="plain", useOffset=False)
    panel.set_aspect("equal")
    panel.legend(loc="lower right", fontsize=8)
    figure.text(.02, .014, "© OpenStreetMap contributors · ODbL 1.0", fontsize=8)
    figure.savefig(out / "skrajnia.png", dpi=100)
    plt.close(figure)


def analyze(out):
    data = json.loads((out / "input.json").read_text(encoding="utf-8"))
    trace = read_csv(out / "trace.csv")
    summary = {}
    for route in data["Routes"]:
        name, limit = route["Name"], route["Limit"]
        scenarios = {}
        for scenario in ("nominal", "delayed_baseline", "delayed_guard"):
            rows = [r for r in trace if r["direction"] == name and r["scenario"] == scenario]
            ready = [r for r in rows if r["ready_all"] == "True"]
            first_load = next(r for r in rows if r["commands"] == f"Load:{tile_id(17)}")
            second_load = next(r for r in rows if r["commands"] == f"Load:{route['Departure']}")
            stop = next((r for r in rows if r["action"] == "hold"), None)
            intervals = []
            start = None
            for row in rows:
                if row["ready_all"] == "True" and start is None:
                    start = row
                if row["ready_all"] == "False" and start is not None:
                    intervals.append((start, row))
                    start = None
            if start is not None:
                intervals.append((start, None))
            scenarios[scenario] = dict(
                middle_load_m=float(first_load["station_m"]), middle_load_s=float(first_load["t_s"]),
                departure_load_m=float(second_load["station_m"]), departure_load_s=float(second_load["t_s"]),
                all_ready_m=float(ready[0]["station_m"]), all_ready_s=float(ready[0]["t_s"]),
                ready_margin_m=round(limit - float(ready[0]["station_m"]), 3),
                ready_windows=[dict(from_m=float(lo["station_m"]), from_s=float(lo["t_s"]),
                                    to_m=float(hi["station_m"]) if hi else None,
                                    to_s=float(hi["t_s"]) if hi else None) for lo, hi in intervals],
                stop_m=float(stop["station_m"]) if stop else None,
                hold_s=round(sum(r["action"] == "hold" for r in rows) * .25, 2),
            )
        summary[name] = dict(short_visit_m=round(route["SeamOut"] - route["SeamIn"], 3),
                             short_visit_s=round((route["SeamOut"] - route["SeamIn"]) / 25, 3),
                             limit_m=limit, crossing=route["Crossing"], scenarios=scenarios)
    write_json(out / "summary.json", summary)

    for scenario, title, filename in (
        ("delayed_baseline", "Przed · opóźnienie, jazda bez bramki", "przed.png"),
        ("delayed_guard", "Po · to samo opóźnienie, zatrzymanie i wznowienie", "po.png"),
    ):
        figure, panels = plt.subplots(2, 1, figsize=(9.6, 5.8), layout="constrained")
        for route, panel in zip(data["Routes"], panels, strict=True):
            entry = route["SeamIn"]
            rows = [r for r in trace if r["scenario"] == scenario and r["direction"] == route["Name"]
                    and entry - 600 <= float(r["station_m"]) <= entry + 320]
            t0 = float(rows[0]["t_s"])
            clock = [float(r["t_s"]) - t0 for r in rows]
            distance = [float(r["station_m"]) - entry for r in rows]
            ready = [r["ready_all"] == "True" for r in rows]
            panel.fill_between(clock, 0, 1, where=ready, step="post", transform=panel.get_xaxis_transform(),
                               color="#dceedd", label="Trzy kafle Ready")
            panel.axhspan(route["BridgeStart"] - entry, route["BridgeEnd"] - entry,
                          color="#e5c7aa", alpha=.55, label="Pomost w planie")
            panel.axhline(route["Limit"] - entry, color="#a84239", linestyle="--", label="Granica przejazdu")
            panel.plot(clock, distance, color="#173a59", label="Pozycja na osi")
            panel.set_title("Jeżewo → Zambrów" if route["Name"] == "tam" else "Zambrów → Jeżewo")
            panel.set_ylabel("Metry od wjazdu w 17")
            panel.set_ylim(-600, 320)
        panels[0].legend(loc="lower right", ncol=2, fontsize=8)
        panels[-1].set_xlabel("Czas od początku wykresu [s]")
        figure.suptitle(title)
        figure.savefig(out / filename, dpi=100)
        plt.close(figure)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("mode", choices=("prepare", "analyze"))
    parser.add_argument("output", type=Path)
    args = parser.parse_args()
    args.output.mkdir(parents=True, exist_ok=True)
    {"prepare": prepare, "analyze": analyze}[args.mode](args.output)
