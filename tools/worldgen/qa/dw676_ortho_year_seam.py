"""Read-only GUGiK mask audit for DW676 stage 4, run from the repository root."""

import argparse
import csv
import hashlib
import json
from contextlib import ExitStack
from pathlib import Path

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import osmium
import rasterio
import yaml
from pyproj import Transformer
from rasterio.features import shapes
from rasterio.merge import merge
from shapely import get_parts
from shapely.geometry import LineString, box, shape
from shapely.ops import unary_union

PLAN = Path("Data/Plans/d67-etap4")
OSM_MANIFEST = Path("Data/SourceManifests/osm-geofabrik-podlaskie.json")
CORRIDOR_M = 300  # landscape band from PLAN.md, WORKING_VALUE
RETURN_WAYS = (674080044, 513377581, 674080043, 641948583, 513377579,
               350968548, 1328547584, 1324881305, 249686131)
OUTBOUND_WAYS = (1225165147, 1328547583, 1324881301, 1216802048,
                 1279869086, 640897810, 939390994, 513377576, 939390993,
                 672186808, 513377584)


def verify_sha(path, expected):
    with Path(path).open("rb") as stream:
        actual = hashlib.file_digest(stream, "sha256").hexdigest()
    if actual != expected:
        raise ValueError(f"SHA-256 mismatch: {path}")


def read_ways():
    manifest = json.loads(OSM_MANIFEST.read_text(encoding="utf-8"))
    verify_sha(manifest["local_path"], manifest["sha256"])
    project = Transformer.from_crs(4326, 2180, always_xy=True)
    ids = set(OUTBOUND_WAYS + RETURN_WAYS)
    roads = {}
    pbf = osmium.FileProcessor(manifest["local_path"]).with_locations()
    for way in pbf.with_filter(osmium.filter.IdFilter(ids)):
        if way.is_way():
            roads[way.id] = (
                [project.transform(node.lon, node.lat) for node in way.nodes],
                [node.ref for node in way.nodes],
            )
    for chain in (OUTBOUND_WAYS, RETURN_WAYS):
        for left, right in zip(chain, chain[1:]):
            if roads[left][1][-1] != roads[right][1][0]:
                raise ValueError(f"Disconnected axis: {left} -> {right}")
    return {way: LineString(coords) for way, (coords, _) in roads.items()}


def valid_area(raster):
    if raster.crs.to_epsg() != 2180 or raster.res != (0.25, 0.25) or raster.count != 3:
        raise ValueError(f"Unexpected ORTO grid: {raster.name}")
    if all(flags == [rasterio.enums.MaskFlags.all_valid] for flags in raster.mask_flag_enums):
        return box(*raster.bounds)
    valid = raster.dataset_mask() != 0
    return unary_union([shape(polygon) for polygon, _ in shapes(
        valid.astype("uint8"), mask=valid, transform=raster.transform)])


def read_tiles():
    ids = ["bialystok-wygoda", *(row["tile"] for row in csv.DictReader(
        (PLAN / "queue.csv").read_text(encoding="utf-8").splitlines()))]
    result = {}
    for tile in ids:
        region = yaml.safe_load((Path("Data/Regions") / tile / "region.yaml").read_text(encoding="utf-8"))
        b = region["bbox"]
        result[tile] = box(b["xmin"], b["ymin"], b["xmax"], b["ymax"])
    return result


def axis_intervals(axis, classes, tiles):
    rows = []
    for label, polygon in classes.items():
        for section in get_parts(axis.intersection(polygon)):
            if section.geom_type != "LineString" or section.length == 0:
                continue
            start, end = sorted(axis.project(point) for point in section.boundary.geoms)
            if end - start < 0.001:  # suppress sub-millimetre grid noise
                continue
            p, q = axis.interpolate(start), axis.interpolate(end)
            rows.append({
                "coverage": label, "start_m": round(start, 2), "end_m": round(end, 2),
                "length_m": round(end - start, 2),
                "start_e": round(p.x, 2), "start_n": round(p.y, 2),
                "end_e": round(q.x, 2), "end_n": round(q.y, 2),
                "tiles": " ".join(tile for tile, area in tiles.items()
                                  if section.intersection(area).length > 0),
            })
    return sorted(rows, key=lambda row: row["start_m"])


def plot_detail(out, rasters, classes, axes, tiles, crossings):
    xmin = min(p.x for _, p, _ in crossings) - 100
    xmax = max(p.x for _, p, _ in crossings) + 100
    ymin = min(p.y for _, p, _ in crossings) - 100
    ymax = max(p.y for _, p, _ in crossings) + 100
    rgb, grid = merge(rasters, bounds=(xmin, ymin, xmax, ymax), res=0.5,
                      masked=True, method="first")
    extent = (grid.c, grid.c + grid.a * rgb.shape[2],
              grid.f + grid.e * rgb.shape[1], grid.f)
    for annotated in (False, True):
        fig, ax = plt.subplots(figsize=(9.6, 7.2), layout="constrained")
        ax.imshow(rgb.filled(0).transpose(1, 2, 0), extent=extent)
        ax.set(xlim=(xmin, xmax), ylim=(ymin, ymax), xlabel="E [m]", ylabel="N [m]",
               title="DW676 · ORTO 0,25 m" + (" z pomiarem masek" if annotated else ""))
        ax.ticklabel_format(useOffset=False, style="plain")
        if annotated:
            for geometry, label, color, style in (
                (classes["2022+2024"].boundary, "Brzegi nakładki", "#fdc83e", "-"),
                (axes["do_suprasla"], "Oś do Supraśla", "#6cecff", "-"),
                (axes["do_wygody"], "Oś do Wygody", "#ff9fea", "-"),
                (unary_union([poly.boundary for poly in tiles.values()]), "Szwy kafli", "white", ":"),
            ):
                for i, line in enumerate(get_parts(geometry.intersection(box(xmin, ymin, xmax, ymax)))):
                    if line.geom_type == "LineString":
                        ax.plot(*line.xy, style, color=color, lw=1.5, label=label if i == 0 else None)
            for name, point, cross in crossings:
                ax.plot(*cross.xy, "--", color="white", lw=1.5)
                ax.annotate(name, point.coords[0], xytext=(8, 8), textcoords="offset points",
                            color="white", bbox={"facecolor": "#222222", "pad": 2})
            ax.legend(loc="upper left")
        fig.text(0.5, 0.005, "Źródło danych: GUGiK (geoportal.gov.pl) · © OpenStreetMap contributors",
                 ha="center", fontsize=8)
        fig.savefig(out / ("orto-po.png" if annotated else "orto-przed.png"), dpi=100)
        plt.close(fig)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--pilot", type=Path, required=True, help="korytarze-pomiar.json from codex-road-dw-local-s25")
    parser.add_argument("--out", type=Path, required=True, help="evidence directory")
    args = parser.parse_args()
    args.out.mkdir(parents=True, exist_ok=True)
    ways = read_ways()
    pilot_xy = json.loads(args.pilot.read_text(encoding="utf-8"))["676_suprasl"]["xy"]
    axes = {
        "do_suprasla": LineString(pilot_xy),
        "do_wygody": LineString([*ways[RETURN_WAYS[0]].coords, *(
            coord for way in RETURN_WAYS[1:] for coord in list(ways[way].coords)[1:])]),
    }
    corridor = unary_union([axis.buffer(CORRIDOR_M) for axis in axes.values()])
    tiles = read_tiles()
    rows = list(csv.DictReader((PLAN / "cache.csv").read_text(encoding="utf-8").splitlines()))
    with ExitStack() as stack:
        rasters = {year: [] for year in (2022, 2024)}
        valid = {year: [] for year in rasters}
        inventory = []
        for row in rows:
            for year in rasters:
                if f"-orto-{year}-" in row["manifest"]:
                    verify_sha(row["local_path"], row["sha256"])
                    raster = stack.enter_context(rasterio.open(row["local_path"]))
                    rasters[year].append(raster)
                    area = valid_area(raster)
                    valid[year].append(area)
                    inventory.append({"sheet": row["godlo"], "year": year, "sha256": row["sha256"],
                                      "mask_flags": [[f.name for f in flags] for flags in raster.mask_flag_enums],
                                      "valid_m2": area.area})
        old, new = (unary_union(valid[year]) for year in rasters)
        classes = {"2022": old.difference(new), "2022+2024": old.intersection(new),
                   "2024": new.difference(old), "NoData": corridor.difference(old.union(new))}
        intervals = []
        camera_points = []
        crossings = []
        for name, axis in axes.items():
            segments = axis_intervals(axis, classes, tiles)
            intervals.extend({"axis": name, **row} for row in segments)
            chain = OUTBOUND_WAYS if name == "do_suprasla" else RETURN_WAYS
            for left, right in zip(segments, segments[1:]):
                if "2022" not in (left["coverage"], right["coverage"]):
                    continue
                if abs(left["end_m"] - right["start_m"]) > 0.01:
                    raise ValueError(f"Non-adjacent coverage intervals: {left}, {right}")
                s = (left["end_m"] + right["start_m"]) / 2
                p = axis.interpolate(s)
                a, b = axis.interpolate(s - 1), axis.interpolate(s + 1)
                dx, dy = b.x - a.x, b.y - a.y
                scale = 15 / (dx * dx + dy * dy) ** 0.5  # ±15 m, WORKING_VALUE
                cross = LineString([(p.x + dy * scale, p.y - dx * scale),
                                    (p.x - dy * scale, p.y + dx * scale)])
                camera = axis.interpolate(s - 35)  # WORKING_VALUE, before the edge along travel
                ident = f"dw676-orto-{len(crossings) + 1:02d}"
                crossings.append((ident, p, cross))
                xy = lambda point: [round(point.x, 2), round(point.y, 2)]
                camera_points.append({
                    "id": ident, "axis": name, "chainage_m": round(s, 2), "target_en": xy(p),
                    "mask_from": left["coverage"], "mask_to": right["coverage"],
                    "way": min(chain, key=lambda way: ways[way].distance(p)),
                    "tiles": [tile for tile, area in tiles.items() if area.covers(p)],
                    "section_right_left_en": [[round(x, 2), round(y, 2)] for x, y in cross.coords],
                    "cab_en": xy(camera), "cab_height_agl_m_working_value": 2.5,
                    "top_en": xy(p), "top_height_agl_m_working_value": 60,
                })
        with (args.out / "osie.csv").open("w", encoding="utf-8", newline="") as out:
            writer = csv.DictWriter(out, fieldnames=list(intervals[0]), lineterminator="\n")
            writer.writeheader()
            writer.writerows(intervals)
        stats = {tile: {key: round(corridor.intersection(area).intersection(poly).area, 2)
                        for key, poly in classes.items()} for tile, area in tiles.items()}
        data = {"corridor_buffer_m_working_value": CORRIDOR_M, "inventory": inventory,
                "pilot_sha256": hashlib.sha256(args.pilot.read_bytes()).hexdigest(),
                "tile_coverage_m2": stats, "sections_and_cameras": camera_points}
        (args.out / "pomiar.json").write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")
        geometries = {**{f"mask_{key}": poly.intersection(corridor) for key, poly in classes.items()},
                      "edge_2024_preferred": new.boundary.intersection(old).intersection(corridor),
                      "edge_2022_preferred": old.boundary.intersection(new).intersection(corridor),
                      **axes, **{name: cross for name, _, cross in crossings}}
        geo = {"type": "FeatureCollection", "crs": {"type": "name", "properties": {"name": "EPSG:2180"}},
               "features": [{"type": "Feature", "properties": {"id": key}, "geometry": poly.__geo_interface__}
                            for key, poly in geometries.items()]}
        (args.out / "maski.geojson").write_text(json.dumps(geo) + "\n", encoding="utf-8")
        plot_detail(args.out, rasters[2024] + rasters[2022], classes, axes, tiles, crossings)


if __name__ == "__main__":
    main()
