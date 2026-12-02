"""Odtwarza geometrię fali 26 z zatwierdzonego PBF, bez budowy świata."""
import csv
import hashlib
import json
import math
import sys
from pathlib import Path

from shapely.geometry import LineString, Point, box
import yaml

PLAN = Path(__file__).resolve().parent
ROOT = PLAN.parents[2]
OUT = ROOT / "artifacts/codex-etap8-plan-s25"
sys.path.insert(0, str(PLAN.with_name("d67-etap7-propozycje")))
import pomiar as osm

# Węzły po klipie produkcyjnym. Punkty pomiarowe wewnątrz ways zlewają się
# w grafie w jeden łuk i przypinały obie wizyty pod Zambrowem do obcej drogi.
ZAMBROW_ROUTE_OVERRIDES = {
    "w26-tam-24": {"end_epsg2180": [717928.758, 575339.440]},  # OSM n2012727867
    "w26-powrot-01": {"start_epsg2180": [717923.121, 575322.376]},  # OSM n2012727861
}
RAIL_TILES = {"s8-zambrow-16", "s8-zambrow-17", "s8-zambrow-18"}  # OSM w672037204


def write_json(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def write_csv(name, fields, rows):
    with (PLAN / name).open("w", encoding="utf-8", newline="") as stream:
        writer = csv.writer(stream, lineterminator="\n")
        writer.writerow(fields)
        writer.writerows(rows)


def xy(point):
    return [round(n, 6) for n in point]


def route_line(rows):
    return LineString([rows[0]["points"][0]] + [p for row in rows for p in row["points"][1:]])


def geometry():
    with osm.PBF.open("rb") as stream:
        if hashlib.file_digest(stream, "sha256").hexdigest() != osm.SHA:
            raise ValueError("Niezgodny SHA PBF")
    ways, nodes, context = osm.load()
    result = osm.evaluate(ways, nodes, context, osm.existing_tiles(), *osm.ROUTES["S8"], "S8")
    visits, back = result["visits"], result["back_visits"]
    cells = list(dict.fromkeys(tuple(v["ij"]) for v in visits + back))
    tiles = {cells[0]: "s8-12"}
    tiles.update({cell: f"s8-zambrow-{n:02}" for n, cell in enumerate(cells[1:], 1)})
    result["tiles"] = [dict(id=tiles[cell], ij=cell, bbox=osm.bounds(*cell)) for cell in cells]
    for key in ("rows", "back_rows"):
        rows = [r for r in result[key] if r["tags"].get("bridge", "no") != "no"]
        for seam in [s for s in result["seams"] if (s["direction"] == "tam") == (key == "rows")]:
            p = Point(seam["xy"])
            seam["nearest_bridge_m"] = min(LineString(r["points"]).distance(p) for r in rows)
    evaluate_corner(result)
    result["water"] = {}
    bridge_lines = [LineString(row["points"]) for row in result["rows"] + result["back_rows"]
                    if row["tags"].get("bridge", "no") != "no"]
    for tile in result["tiles"]:
        area = box(*tile["bbox"])
        result["water"][tile["id"]] = sorted({wid for wid, (tags, feature) in context.items()
            if tags.get("waterway") in {"river", "stream", "canal"} and feature.intersects(area)
            and any(line.intersects(feature.intersection(area)) for line in bridge_lines)})
    OUT.mkdir(exist_ok=True, parents=True)
    write_json(OUT / "geometria.json", result)


def evaluate_corner(result):
    west, south, east, north = osm.bounds(-26, -7)
    neighborhood = box(west, south-osm.T, east+osm.T, north)
    for key in ("rows", "back_rows"):
        line = route_line(result[key])
        rows = [r for r in result[key] if r["tags"].get("bridge", "no") != "no"]
        result[key+"_corner"] = [
            {"shift_x_m": dx, "shift_y_m": dy, "short_cell_m": round(line.intersection(
                box(west, south+dy, east+dx, north)).length, 3),
             "bridge_cuts": [r["way"] for r in rows if any(
                 LineString(r["points"]).crosses(edge) for edge in (
                     LineString([(east+dx, south-osm.T), (east+dx, north)]),
                     LineString([(west, south+dy), (east+osm.T, south+dy)])))
                 and LineString(r["points"]).intersects(neighborhood)]}
            for dx, dy in ((0, 0), (0, -128), (0, 128), (-128, 0), (128, 0),
                           (-128, -128), (-128, 128), (128, -128), (128, 128))
        ]


def definitions(data):
    from tools.worldgen import powiaty
    from tools.worldgen.regions import REGIONS
    from tools.worldgen.streaming.tile_graph import side_of

    tiles = {tuple(t["ij"]): t for t in data["tiles"]}
    visits = {}
    links = []
    corridors = []
    endpoint_rows = []
    for direction, visit_key, row_key, destination in (
            ("tam", "visits", "rows", "zambrow-s8"),
            ("powrot", "back_visits", "back_rows", "jezewo-z-s8")):
        line = route_line(data[row_key])
        paths = []
        visits[direction] = []
        for n, visit in enumerate(data[visit_key], 1):
            tile = tiles[tuple(visit["ij"])]["id"]
            start, end = xy(visit["enter"]), xy(visit["exit"])
            middle = (visit["start"]+visit["end"])/2
            joins = [row for row in data[row_key][:-1] if visit["start"]+5 < row["end"] < visit["end"]-5]
            junction = min(joins, key=lambda row: abs(row["end"]-middle), default=None)
            vias = [xy(junction["points"][-1])] if junction else []
            via = vias[0] if vias else xy(line.interpolate(middle).coords[0])
            ident = f"w26-{direction}-{n:02}"
            path = dict(start_epsg2180=start, via_epsg2180=vias, end_epsg2180=end)
            path.update(ZAMBROW_ROUTE_OVERRIDES.get(ident, {}))
            link = dict(id=ident, tile=tile, destination=destination, **path)
            if direction == "tam" and n == 1:
                # The measured itinerary starts inside Jeżewo. The playable approach
                # enters the anchor on the S8 carriageway from the s8-11 control route.
                prior = json.loads((ROOT / "Data/Regions/s8-11/route_endpoints.json").read_text(encoding="utf-8"))
                link.update(start_epsg2180=prior["end_epsg2180"], head_from="route:s8-11")
            links.append(link)
            paths.append(f"link:{ident}")
            visits[direction].append(dict(tile=tile, length=visit["end"]-visit["start"], path=path))
            endpoint_rows.append((direction, n, tile, round(visit["start"], 3), round(visit["end"], 3),
                                  *start, *via, *end))
        corridors.append(dict(id=f"w26-{destination}", destination=destination,
                              tiles=[v["tile"] for v in visits[direction]], paths=paths))

    # The two mainlines have identical tile order in opposite directions.
    # If a refreshed extract changes that, the itinerary and continuity check need review.
    forward = [v["tile"] for v in visits["tam"]]
    assert forward == [v["tile"] for v in reversed(visits["powrot"])]
    write_csv("przejazd.csv", ("kierunek", "wizyta", "region", "od_m", "do_m", "start_E",
                               "start_N", "via_E", "via_N", "koniec_E", "koniec_N"), endpoint_rows)
    seam_rows = []
    forward_seams = [s for s in data["seams"] if s["direction"] == "tam"]
    back_seams = [s for s in data["seams"] if s["direction"] == "powrot"]
    for n, (a, b) in enumerate(zip(forward_seams, reversed(back_seams), strict=True)):
        assert (a["before"], a["after"]) == (b["after"], b["before"])
        seam_rows.append((forward[n], forward[n+1],
                          " / ".join(" ".join(f"{p:.6f}" for p in s["xy"]) for s in (a, b)),
                          round(math.dist(a["xy"], b["xy"]), 3), round(a["angle"], 2), round(b["angle"], 2),
                          round(min(a["corner"], b["corner"]), 2), round(min(a["vertex"], b["vertex"]), 2),
                          " ".join(str(w) for w in a["bridge"]+b["bridge"])))
    write_csv("szwy.csv", ("z", "do", "przecięcia_EPSG2180", "rozstaw_m", "kąt_tam_deg",
                           "kąt_powrót_deg", "narożnik_min_m", "węzeł_OSM_min_m", "most_OSM"), seam_rows)
    declared = {t["id"]: t["bbox"] for t in data["tiles"]}
    bounds = {rid: r.bbox for rid, r in REGIONS.items()} | declared
    names = ("xmin", "ymin", "xmax", "ymax")
    pairs = {frozenset(row[:2]) for row in seam_rows}
    contacts = []
    for rid, extent in declared.items():
        for other, neighbor in bounds.items():
            if other == rid or (other in declared and other < rid):
                continue
            side, length = side_of(dict(zip(names, extent)), dict(zip(names, neighbor)))
            if length:
                contacts.append((rid, other, side, length, "S8" if frozenset((rid, other)) in pairs else "boczny"))
    write_csv("styki.csv", ("region", "sąsiad", "bok", "wspólny_bok_m", "przejazd"), contacts)
    write_csv("hgv.csv", ("kierunek", "way_OSM", "od_m", "do_m", "klasa", "pasy", "most", "tagi_HGV"),
              [(direction, r["way"], round(r["start"], 2), round(r["end"], 2), r["tags"]["highway"],
                r["tags"].get("lanes", "UNVERIFIED"), r["tags"].get("bridge", ""),
                json.dumps(r["limits"], ensure_ascii=False))
               for direction, key in (("tam", "rows"), ("powrot", "back_rows")) for r in data[key]])
    write_csv("mosty.csv", ("way_OSM", "od_m_w_strone_Zambrowa", "długość_m", "przecięte_obiekty_OSM"),
              [(r["way"], round(r["m"], 2), round(r["length"], 2), json.dumps(r["features"], ensure_ascii=False))
               for r in data["structures"]])
    path = PLAN / "route_links.WORKING_VALUE.yaml"
    path.write_text("# WORKING_VALUE: punkty osi OSM. Sprawdzić drogę i punkty na grafie pasów po chain.\n"
                    + yaml.safe_dump(dict(schema="truck-sim-pl/route-links/1", links=links, corridors=corridors),
                                     sort_keys=False, allow_unicode=True), encoding="utf-8")
    write_csv("queue.csv", ("chain", "tile", "build_s", "total_s", "source_wave", "fala",
                           "odsloniete_przy_plocie", "depends_on", "status"),
              [("S8", new, "", "", "", "etap8", "", prev, "definition_only")
               for prev, new in zip(forward, forward[1:])])
    base = json.loads((ROOT / "Data/build_regions.d67-etap1.json").read_text(encoding="utf-8"))["regions"]
    assert "s8-12" in base
    write_json(ROOT / "Data/build_regions.d67-etap8.json", dict(
        schema="truck-sim-pl/build-regions/1",
        note="S8 Jeżewo – Zambrów, z dojazdem do kotwicy s8-12 przez etap 1. Po imporcie i rejestracji etapu 8.",
        regions=[*base, *forward[1:]]))

    source_path = ROOT / "Data/SourceManifests/osm-geofabrik-podlaskie.json"
    osm_source = dict(id=source_path.stem, license="ODbL 1.0", attribution="© OpenStreetMap contributors",
                      manifest=source_path.relative_to(ROOT).as_posix(),
                      manifest_sha256=hashlib.sha256(source_path.read_bytes()).hexdigest())
    registry = ROOT / "tools/worldgen/regions.py"
    marker = "    # S8 Jeżewo – Zambrów, etap 8"
    entries = []
    menu = []
    for n, tile in enumerate(data["tiles"][1:], 1):
        tile_id, bounds = tile["id"], tile["bbox"]
        i, j = tile["ij"]
        a, b, c, d = bounds
        x, y = (a+c)//2, (b+d)//2
        county, *extra = powiaty.powiaty_for_bbox(bounds)
        status = f"WORKING_ASSUMPTION (etap 8, ADR 0203, komórka ({i},{j}))"
        title = f"S8 Jeżewo – Zambrów, odcinek {n}"
        use_water = bool(data["water"][tile_id]) or tile_id in {"s8-zambrow-21", "s8-zambrow-22"}
        entries.extend([f'    "{tile_id}": Region(',
                        f'        id="{tile_id}", title="{title}", candidate="S8_etap8",',
                        f'        bbox=({a}, {b}, {c}, {d}), origin=({x}, {y}), teryt_powiat="{county}",',
                        f'        status="{status}", min_route_margin_m=0.0,'])
        if extra:
            entries.append(f"        teryt_powiat_extra={tuple(extra)!r},")
        if use_water:
            entries.append("        water=True,")
        if tile_id in RAIL_TILES:
            entries.append("        rail=True,")
        entries.append("    ),")
        region = ROOT / "Data/Regions" / tile_id
        region.mkdir(parents=True, exist_ok=True)
        doc = dict(id=tile_id, title=title, status=status, candidate="S8_etap8", definition_only=True,
                   crs=dict(horizontal="EPSG:2180 (ETRF2000-PL / CS92)", vertical="PL-EVRF2007-NH (EPSG:9651)",
                            axes_unity="X = east (EPSG:2180 x), Y = up, Z = north (EPSG:2180 y)  [ADR 0003]"),
                   bbox=dict(zip(("xmin", "ymin", "xmax", "ymax", "width_m", "height_m"),
                                 (*map(float, bounds), 2048, 2048))),
                   origin=dict(x=x, y=y, z=None, note="UNVERIFIED — rzędną wyznaczy build_region z NMT"),
                   teryt_powiat=county, products={}, big_products_not_in_git=[], sources=[osm_source],
                   rebuild=[f"wgpy.cmd tools/worldgen/ingest.py --region {tile_id}",
                            f"wgpy.cmd tools/worldgen/build_region.py --region {tile_id} --offline-index"])
        if extra:
            doc["teryt_powiat_extra"] = extra
        if use_water:
            doc["water"] = {"enabled": True}
        if tile_id in RAIL_TILES:
            doc["rail"] = {"enabled": True}
        (region / "region.yaml").write_text(yaml.safe_dump(doc, sort_keys=False, allow_unicode=True), encoding="utf-8")
        fwd = visits["tam"][n]
        endpoints = dict(description=title, provenance="authored_override; OSM PBF 261108, © OpenStreetMap contributors",
                         **fwd["path"], confidence="UNVERIFIED — przejazd zestawu po imporcie")
        # ADR 0231 §5a: 90 m do startu, 300 m wolnego odcinka, 60 m do zapory.
        if fwd["length"] < 450:
            endpoints.update(no_standalone_start=True,
                             no_standalone_start_note="ADR 0231 — krótki odcinek, tylko streaming")
        if tile_id == "s8-zambrow-17":
            endpoints.update(needs_neighbour_context=True, neighbour_context_reason="Pomost przecięty dwiema krawędziami")
        write_json(region / "route_endpoints.json", endpoints)
        description = ("Krótki odcinek S8, tylko przejazd" if "no_standalone_start" in endpoints
                       else "Korytarz S8 w kierunku Zambrowa")
        menu.append((8, tile_id, title, description))
    menu_path = PLAN.parent / "region_menu.authored.csv"
    with menu_path.open(encoding="utf-8", newline="") as stream:
        rows = list(csv.reader(stream))
    with menu_path.open("w", encoding="utf-8", newline="") as stream:
        writer = csv.writer(stream, lineterminator="\n")
        writer.writerows([r for r in rows if r[0] != "8"] + menu)
    text = registry.read_text(encoding="utf-8")
    if marker in text:
        begin = text.index(marker)
        end = text.index("    # Koniec etapu 8\n", begin) + len("    # Koniec etapu 8\n")
        text = text[:begin] + text[end:]
    at = text.index("\n}", text.index("    # Koniec DW670 etap 6"))
    registry.write_text(text[:at] + "\n" + "\n".join([marker, *entries, "    # Koniec etapu 8"])
                        + text[at:], encoding="utf-8")


if __name__ == "__main__":
    if sys.argv[1:] == ["--definitions"]:
        file = OUT / "geometria.json"
        data = json.loads(file.read_text(encoding="utf-8"))
        evaluate_corner(data)
        write_json(file, data)
        definitions(data)
    else:
        geometry()
