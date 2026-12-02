"""Odtwarza plan DK19 z pomiaru DK19N i przypiętego PBF, bez generowania świata."""
import argparse
import json
import math
from pathlib import Path

import osmium
import requests
import yaml
from pyproj import Transformer
from shapely import box, make_valid, set_precision, union_all
from shapely.geometry import LineString, Point, mapping

from pozyskaj import PLAN, ROOT, write_rows
from kotwica import ANCHOR, audit
from tools.worldgen import powiaty
from tools.worldgen.sources import atomic_output, sha256_of

CANDIDATE = "DK19_wasilkow_sokolka_etap9"
PRODUCTS = ("bdot10k", "lod1-2024", "lod2-2017")
KEYS = ("xmin", "ymin", "xmax", "ymax")
REGION_FILE = ROOT / "tools/worldgen/regions.py"
BEGIN = "    # BEGIN d67-etap9 (plan.py)"
END = "    # END d67-etap9"
SHORT = 450  # ADR 0231 §5a, NO_START_BELOW_M w scripts/export-region-catalog.py


def json_write(path, data):
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8", newline="\n")


def xy(point):
    return " ".join(f"{value:.6f}" for value in point)


def bbox(cell):
    i, j = cell
    x, y = 776971 + 2048 * i, 595199 + 2048 * j
    return x, y, x + 2048, y + 2048


def extend_prg(out, areas):
    base = box(*powiaty.DEFAULT_AOI)
    remainder = union_all([box(*area).difference(base) for area in areas])
    x, y, east, north = remainder.bounds
    params = {"SERVICE": "WFS", "VERSION": "2.0.0", "REQUEST": "GetFeature",
              "TYPENAMES": powiaty.LAYER, "SRSNAME": "EPSG:2180",
              "BBOX": f"{y},{x},{north},{east},urn:ogc:def:crs:EPSG::2180"}
    xml = out / "PRG.xml"
    raw = ROOT / "Data/raw/gugik/gugik-prg-d67-etap9/PRG.xml"
    if raw.is_file():
        payload = raw.read_bytes()
        if xml.is_file() and xml.read_bytes() != payload:
            raise ValueError("Odpowiedź PRG w cache i w dowodach różni się")
    elif xml.is_file():
        payload = xml.read_bytes()
    else:
        response = requests.get(powiaty.WFS, params=params,
                                headers={"User-Agent": powiaty.USER_AGENT}, timeout=120)
        response.raise_for_status()
        payload = response.content
    features = []
    for row in sorted(powiaty.parse_gml(payload), key=lambda record: record["teryt"]):
        area = set_precision(make_valid(row["geometry"]).intersection(remainder), 0.1)
        if area.area > 0:
            features.append({"type": "Feature", "properties": {"teryt": row["teryt"], "name": row["name"]},
                             "geometry": mapping(area)})
    if not features:
        raise ValueError("Pusta odpowiedź PRG dla wschodniego pierścienia")
    if not raw.is_file():
        raw.parent.mkdir(exist_ok=True)
        with atomic_output(raw) as tmp:
            tmp.write_bytes(payload)
    if not xml.is_file():
        xml.write_bytes(payload)
    target = ROOT / "Data/Admin/powiaty_prg_d67_etap9.geojson"
    doc = {"type": "FeatureCollection", "crs": {"type": "name", "properties": {"name": "EPSG:2180"}},
           "features": features}
    target.write_text(json.dumps(doc, ensure_ascii=False, separators=(",", ":")) + "\n",
                      encoding="utf8", newline="\n")
    json_write(ROOT / "Data/SourceManifests/gugik-prg-d67-etap9.json", {
        "id": "gugik-prg-d67-etap9", "product": "PRG", "index_service": powiaty.WFS,
        "request": params, "source_response_sha256": sha256_of(raw),
        "source_response_local_path": raw.relative_to(ROOT).as_posix(), "crs": "EPSG:2180",
        "license": "GUGiK open data (jak gugik-prg-powiaty.json)",
        "attribution": "Źródło danych: Główny Urząd Geodezji i Kartografii",
        "files": [{"local_path": target.relative_to(ROOT).as_posix(), "sha256": sha256_of(target),
                   "size_bytes": target.stat().st_size}],
    })


def route_line(rows):
    coordinates = []
    for row in rows:
        points = row["points"]
        if coordinates and coordinates[-1] != points[0]:
            raise ValueError("Pomiar OSM zawiera rozłączone ways")
        coordinates.extend(points[bool(coordinates):])
    return LineString(coordinates)


def camera(area, ident, target, offset, eye, pitch, note):
    east, north = offset
    position = (target[0] + east, target[1] + north)
    if not box(*area).contains(Point(position)):
        raise ValueError(f"{ident}: kamera poza kaflem")
    return {"id": ident, "pos_en": [position[0] - area[0] - 1024, position[1] - area[1] - 1024],
            "heading_deg": math.degrees(math.atan2(-east, -north)) % 360, "eye_m": eye,
            "pitch_deg": pitch, "fov_deg": 60, "note": note}


def generate(measurement, out):
    forward, reverse = measurement["visits"], measurement["back_visits"]
    cells = [tuple(row["ij"]) for row in forward]
    if cells != [tuple(row["ij"]) for row in reversed(reverse)] or len(cells) != len(set(cells)):
        raise ValueError("Zmiana kolejności lub powtórne wizyty wymagają dopasowania obu list szwów")
    tiles = dict(zip(cells, [ANCHOR, *(f"dk19-sokolka-{i:02}" for i in range(1, len(cells)))], strict=True))
    for tile in tiles.values():
        if tile != ANCHOR and (ROOT / "Data/Regions" / tile / "roads.graph.json").exists():
            raise ValueError(f"{tile}: odtwarzanie definicji etapu 9 wymaga worktree sprzed budowy fali 27")
    boxes = {tiles[cell]: bbox(cell) for cell in cells}
    origins = {tile: (area[0]+1024, area[1]+1024) for tile, area in boxes.items()}
    rings = {tile: powiaty.ring_bbox(origin) for tile, origin in origins.items()}
    extend_prg(out, list(rings.values()))
    manifest = ROOT / "Data/SourceManifests/osm-geofabrik-podlaskie.json"
    osm = json.loads(manifest.read_text("utf8"))
    if sha256_of(ROOT / osm["local_path"]) != osm["sha256"]:
        raise ValueError("PBF niezgodny z manifestem")
    source = {"id": osm["id"], "license": osm["license"], "attribution": osm["attribution"],
              "manifest": manifest.relative_to(ROOT).as_posix(), "manifest_sha256": sha256_of(manifest)}
    line = route_line(measurement["rows"])
    backward = route_line(measurement["back_rows"])
    bridge_rows = []
    water, rail = set(), set()
    for bridge in measurement["structures"]:
        start = bridge["m"]
        end = start + bridge["length"]
        touched = [tiles[tuple(v["ij"])] for v in forward if start < v["end"] and end > v["start"]]
        for feature in bridge["features"]:
            if feature["kind"] in {"river", "stream", "canal"}:
                water.update(touched)
        bridge_rows.append((bridge["way"], f"{start:.3f}", f"{bridge['length']:.3f}",
                            " / ".join(touched), " / ".join(f"{f['kind']} {f['name'] or f['way']}"
                                                           for f in bridge["features"])))
    crossing_ids = {node for node, tags in measurement["node_tags"] if tags.get("railway") == "level_crossing"}
    crossings = []
    project = Transformer.from_crs(4326, 2180, always_xy=True)
    for node in osmium.FileProcessor(str(ROOT / osm["local_path"])).with_filter(
        osmium.filter.EntityFilter(osmium.osm.NODE)
    ):
        if node.id in crossing_ids:
            crossing_ids.remove(node.id)
            point = project.transform(node.lon, node.lat)
            tile = next(tile for tile, area in boxes.items() if box(*area).covers(Point(point)))
            rail.add(tile)
            crossings.append((node.id, tile, xy(point), f"{line.project(Point(point)):.3f}"))
        if not crossing_ids:
            break
    if crossing_ids:
        raise ValueError(f"Brak współrzędnych przejazdów: {crossing_ids}")
    critical_seam = next(s for s in measurement["seams"] if 269075493 in s["bridge"])
    short_entry = forward[-2]["enter"]
    short_exit = forward[-2]["exit"]
    short_middle = [(a + b) / 2 for a, b in zip(short_entry, short_exit, strict=True)]
    cameras = {
        "dk19-sokolka-02": [
            ("wiadukt-od-poludnia", critical_seam["xy"], (45, -50), 8, -6, "Wiadukt i oba przekroje jezdni"),
        ],
        "dk19-sokolka-03": [
            ("wiadukt-od-polnocy", critical_seam["xy"], (50, 42), 8, -6, "Przyczółki i połączenie obu części"),
            ("wiadukt-skrajnia", critical_seam["xy"], (-42, 30), 1.7, 0, "Widok od poziomu gruntu"),
        ],
        "dk19-sokolka-20": [
            ("naroznik-dk19", short_middle, (-70, 50), 8, -7, "Oba brzegi krótkiego kafla i zapory"),
        ],
    }

    registry = [BEGIN]
    queue, packages, coverage, menu = [], [], [], []
    for index, cell in enumerate(cells):
        tile = tiles[cell]
        area = boxes[tile]
        origin = origins[tile]
        core = powiaty.powiaty_for_bbox(area)
        ring = powiaty.powiaty_for_bbox(rings[tile])
        for county in dict.fromkeys((*core, *ring)):
            scope = "kafel i far_field" if county in core and county in ring else "far_field"
            for product in PRODUCTS:
                packages.append((tile, county, scope, product, "LOKALNIE"))
        if index == 0:
            continue
        title = f"DK19 Wasilków – Sokółka, odcinek {index}"
        status = f"WORKING_ASSUMPTION (etap 9, ADR 0203, komórka {cell})"
        registry.extend([
            f'    "{tile}": Region(',
            f'        id="{tile}", title="{title}", candidate="{CANDIDATE}",',
            f"        bbox={area}, origin={origin},",
            f'        teryt_powiat="{core[0]}", teryt_powiat_extra={core[1:]!r},',
            f"        water={tile in water}, rail={tile in rail},",
            f'        status="{status}",',
            "    ),",
        ])
        folder = ROOT / "Data/Regions" / tile
        folder.mkdir(parents=True, exist_ok=True)
        data = {"id": tile, "title": title, "status": status, "candidate": CANDIDATE,
                "definition_only": True, "crs": {"horizontal": "EPSG:2180", "vertical": "PL-EVRF2007-NH (EPSG:9651)"},
                "bbox": {**dict(zip(KEYS, area, strict=True)), "width_m": 2048, "height_m": 2048},
                "origin": dict(x=origin[0], y=origin[1], z=None),
                "teryt_powiat": core[0], "products": {}, "big_products_not_in_git": [], "sources": [source],
                "rebuild": [f"wgpy.cmd tools/worldgen/build_region.py --region {tile} --offline-index"]}
        if core[1:]:
            data["teryt_powiat_extra"] = list(core[1:])
        if tile in water:
            data["water"] = {"enabled": True}
        if tile in rail:
            data["rail"] = {"enabled": True}
        (folder / "region.yaml").write_text(yaml.safe_dump(data, sort_keys=False, allow_unicode=True),
                                           encoding="utf8", newline="\n")
        visit, back = forward[index], reverse[-index-1]
        length = visit["end"] - visit["start"]
        short = min(length, back["end"] - back["start"]) < SHORT
        json_write(folder / "route_endpoints.json", {
            "description": title, "provenance": "authored_override: pomiar OSM DK19N, © OpenStreetMap contributors, ODbL 1.0",
            "start_epsg2180": visit["enter"], "end_epsg2180": visit["exit"],
            "via_epsg2180": [list(line.interpolate((visit["start"] + visit["end"]) / 2).coords[0])],
            "no_standalone_start": short, "confidence": "UNVERIFIED — odbiór grafu pasów i jazdy po imporcie",
        })
        json_write(folder / "sources.authored.json", {"provenance": "authored_override, ADR 0209/0212",
                   "pins": {"nmt_year": "2025"}, "reason": "Wspólny cykl NMT 2025 z kotwicą dk8-wasilkow-03."})
        if tile in cameras:
            json_write(folder / "control_cameras_place.authored.json", {
                "provenance": "authored_override, WORKING_VALUE, punkty szwów OSM i odsunięcia kamer",
                "cameras": [camera(area, *spec) for spec in cameras[tile]],
            })
        queue.append((index, tile, cell[0], cell[1], tiles[cells[index-1]], "DK19", "pilot" if index <= 3 else "chain",
                      "tak" if short else "nie"))
        menu.append((9, tile, title, "Przejazd DK19 w stronę Sokółki."))

    registry.append(END)
    original = REGION_FILE.read_text("utf8")
    start = original.find(BEGIN)
    if start >= 0:
        original = original[:start] + original[original.index(END, start) + len(END) + 1:]
    marker = "\n}\n"
    end = original.index(marker, original.index("REGIONS: dict"))
    REGION_FILE.write_text(original[:end] + "\n" + "\n".join(registry) + original[end:],
                           encoding="utf8", newline="\n")
    write_rows("queue.csv", ("kolejność", "tile", "i", "j", "depends_on", "chain", "fala", "no_standalone_start"), queue)
    write_rows("region_menu.authored.csv", ("stage", "id", "label", "description"), menu)
    write_rows("paczki-powiatowe.csv", ("region", "teryt", "zasięg", "paczka", "status"), packages)
    write_rows("mosty.csv", ("way", "od_m", "długość_m", "kafle", "przecinane_obiekty"), bridge_rows)
    write_rows("kolej.csv", ("węzeł_OSM", "region", "punkt_epsg2180", "od_m"), crossings)
    json_write(ROOT / "Data/build_regions.d67-etap9.json", {
        "schema": "truck-sim-pl/build-regions/1", "note": "Fala 27, po odbiorze i rejestracji scen.",
        "regions": ["d67-full", *(r[1] for r in queue)],
    })
    anchor = audit(measurement)
    json_write(out / "kotwica.json", anchor)
    build_navigation(measurement, tiles, line, backward, anchor["approaches"])
    for tile in boxes:
        coverage.append((tile, *boxes[tile], *rings[tile]))
    write_rows("obwiednie.csv", ("region", *KEYS, *(f"ring_{key}" for key in KEYS)), coverage)
    print(f"{len(queue)} nowych kafli, {line.length:.3f} / {backward.length:.3f} m")


def build_navigation(measurement, tiles, line, backward, approaches):
    visits, links, corridors = [], [], []
    for direction, path, axis, destination in (
        ("tam", measurement["visits"], line, "sokolka-dk19"),
        ("powrot", measurement["back_visits"], backward, "wasilkow-dk19"),
    ):
        ordered, paths = [], []
        for index, visit in enumerate(path, 1):
            tile = tiles[tuple(visit["ij"])]
            link = f"etap9-{direction}-{index:02}"
            start, end = visit["enter"], visit["exit"]
            via = list(axis.interpolate((visit["start"] + visit["end"]) / 2).coords[0])
            ordered.append(tile)
            paths.append(f"link:{link}")
            authored = {"start_epsg2180": start, "via_epsg2180": [via], "end_epsg2180": end}
            if tile == ANCHOR:
                approach = approaches["DK8_do_DK19" if direction == "tam" else "DK19_do_DK8"]
                authored = {key: approach[key] for key in authored}
            links.append({"id": link, "tile": tile, "destination": destination, **authored})
            visits.append((direction, index, tile, f"{visit['start']:.6f}", f"{visit['end']:.6f}",
                           *start, *end))
        corridors.append({"id": f"etap9-dk19-{direction}", "destination": destination,
                          "tiles": ordered, "paths": paths})
    write_rows("przejazd.csv", ("kierunek", "wizyta", "region", "od_m", "do_m", "start_E",
                               "start_N", "koniec_E", "koniec_N"), visits)
    source_seams = measurement["seams"]
    forward = [s for s in source_seams if s["direction"] == "tam"]
    reverse = [s for s in source_seams if s["direction"] == "powrot"]
    seams = []
    for s, r in zip(forward, reversed(reverse), strict=True):
        a, b = tuple(s["before"]), tuple(s["after"])
        if (b, a) != (tuple(r["before"]), tuple(r["after"])):
            raise ValueError("Różne krawędzie DK19 w obu kierunkach")
        delta = Point(s["xy"]).distance(Point(r["xy"]))
        crosses = xy(s["xy"]) if delta < 0.001 else f"{xy(s['xy'])} / {xy(r['xy'])}"
        seams.append(("dk19-sokolka", tiles[a], tiles[b], crosses, f"{delta:.3f}",
                      f"{s['angle']:.2f}", f"{r['angle']:.2f}", f"{min(s['corner'], r['corner']):.3f}",
                      " ".join(map(str, s["bridge"])), " ".join(map(str, r["bridge"]))))
    write_rows("szwy.csv", ("korytarz", "z", "do", "przecięcia_EPSG2180", "rozstaw_m", "kąt_tam_deg",
                           "kąt_powrót_deg", "narożnik_m", "most_tam", "most_powrót"), seams)
    (PLAN / "route_links.WORKING_VALUE.yaml").write_text(
        yaml.safe_dump({"links": links, "corridors": corridors}, sort_keys=False, allow_unicode=True),
        encoding="utf8", newline="\n")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("dowody", type=Path)
    args = parser.parse_args()
    args.dowody.mkdir(parents=True, exist_ok=True)
    generate(json.loads((args.dowody / "osm-pomiar.json").read_text("utf-8-sig")), args.dowody)
