"""Export the navigation Resources staged for a Kamion build. No Unity or network."""

import argparse
import hashlib
import importlib.util
import io
import json
import math
import re
import struct
import sys
import tempfile
import zipfile
from pathlib import Path

SCRIPT_DIR = Path(__file__).resolve().parent
ROUTE_GRAPH_SOURCE = SCRIPT_DIR.parent / "tools/worldgen/navgraph/build_route_graph.py"
graph_spec = importlib.util.spec_from_file_location("kamion_route_graph", ROUTE_GRAPH_SOURCE)
route_graph = importlib.util.module_from_spec(graph_spec)
sys.modules[graph_spec.name] = route_graph
graph_spec.loader.exec_module(route_graph)

NAV_DIR = Path("_Project/UI/Resources/CabDisplay/Nav")
STREAM_DIR = Path("_Project/World/Runtime/Streaming/Resources/WorldStreaming")
JSON_ASSETS = {
    Path("_Project/Gameplay/Resources/Nav/nav_trips.json"): "nav-trips",
    Path("_Project/Gameplay/Resources/Regions/region_catalog.json"): "region-catalog",
    STREAM_DIR / "route_links.json": "route-links",
    STREAM_DIR / "tile_graph.json": "tile-graph",
}
ATTRIBUTION = "© OpenStreetMap contributors"
LICENSE_URL = "https://opendatacommons.org/licenses/odbl/1-0/"
LICENSE_NAME = "ODbL-1.0.txt"
BDOT_ATTRIBUTION = "Źródło danych: Główny Urząd Geodezji i Kartografii (https://www.geoportal.gov.pl/) — BDOT10k."
KNAV_SOURCES = {1: "osm", 2: "bdot", 3: "mixed"}
README = """Kamion — dane nawigacji / Navigation data

© OpenStreetMap contributors — https://www.openstreetmap.org/copyright
Open Database License (ODbL) 1.0 — https://opendatacommons.org/licenses/odbl/1-0/
Pełny tekst / Full text: ODbL-1.0.txt
""" + BDOT_ATTRIBUTION + """

KNAV zachowuje drogi i trasę startową, w tym rekordy łączące OSM z BDOT10k.
Z obrysów eksportuje geometrię OSM. Samodzielna warstwa obrysów BDOT10k
pozostaje w grze.

KNAV retains roads, the start route and OSM building footprints.
Standalone BDOT10k footprints are omitted. KRTG and JSON are copied as-is.
manifest.json lists file hashes and the source breakdown of KNAV records.
FORMAT.txt describes the binary layouts. JSON files use UTF-8.
"""
FORMAT = """Kamion navigation file formats

Numbers are little-endian, packed without padding. u8/u16/u32 are unsigned;
f32 is IEEE 754. Coordinates (e, n) are metres east and north of the tile's
EPSG:2180 anchor (see tile_graph.json). Name, point, node and edge indexes
are zero-based. Name index 0 is the empty string. Each name entry consists
of a u16 byte length followed by that many UTF-8 bytes.

KNAV (map, <region>.bytes)
  4 ASCII bytes KNAV, u16 version (2)
  f32 minE, minN, maxE, maxN
  u16 name count, then name entries
  u16 road count, then for each road:
    u8 source, u8 class, u8 flags, f32 width (m), u16 name index, u16 point count
    point count pairs of f32 e, n
  u16 building count, then for each building:
    u8 source, u16 point count, point count pairs of f32 e, n
    u16 triangle count, triangle count triples of u16 point indexes
  u8 start-route source, u32 start-route point count, then for each point:
    f32 e, n, u16 name index, u16 speed limit (km/h; 0 if missing)
  Flags from bit 0: one-way, link.
  Source values: 1 OSM (including authored edits and defaults),
  2 standalone BDOT10k, 3 mixed. Bounds cover roads and route.

KRTG (routing graph, <region>_route.bytes)
  4 ASCII bytes KRTG, u16 version (1, 2 or 3)
  u16 name count, then name entries
  u32 node count, then for each node: f32 e, n, u8 flags
  u32 edge count, then for each edge:
    u32 from node, u32 to node, f32 length (m), u8 class, u8 flags
    u16 name index, u8 speed limit (km/h), u8 speed source (0 default, 1 OSM)
    u16 point count
    v2/v3: u16 maxweight (0.01 t), u16 maxaxleload (0.01 t),
    u16 maxheight (cm), u16 maxlength (cm); 0 if no limit stored
    point count pairs of f32 e, n
  u16 restriction count, then tuples of:
    u32 from edge, u32 via node, u32 to edge, u8 kind (0 no_*, 1 only_*)
  v2/v3: u32 lane block count, then for each block:
    u32 edge index, u8 forward count, u8 backward count
    forward count then backward count u8 masks, leftmost lane first
    Mask bits from bit 0: left, slight left, through, slight right,
    right, merge to left, merge to right, reverse.
  v3 only: u32 via-way restriction count, then for each sequence:
    u8 kind (0 no_*, 1 only_*), u16 directed edge count,
    directed edge count u32 directed edge indexes
    At least 3 edges: one from edge, one or more via edges, one to edge.
    Each directed edge index is 2 × edge index + reverse direction bit
    (0 for travel from the stored from node to the to node, 1 for reverse travel).
  Node flags from bit 0: boundary, off-reach.
  Edge flags from bit 0: one-way, roundabout, no trucks, restricted access,
  link, HGV destination only, off-reach, timed HGV restriction (informational).

Road classes in both formats: 0 service/living street/track and others of
similar importance, 1 residential/unclassified/tertiary, 2 secondary,
3 primary/trunk and, for KNAV, motorway.
"""


def export_knav(data):
    """Remove independent BDOT footprints while preserving the derivative records byte for byte."""
    stream = io.BytesIO(data)

    def read(size):
        block = stream.read(size)
        if len(block) != size:
            raise ValueError("truncated KNAV")
        return block

    def unpack(fmt):
        return struct.unpack(fmt, read(struct.calcsize(fmt)))

    def source_name(value):
        if value not in KNAV_SOURCES:
            raise ValueError(f"invalid KNAV source {value}")
        return KNAV_SOURCES[value]

    counts = {"roads": dict.fromkeys(KNAV_SOURCES.values(), 0),
              "buildings": dict.fromkeys(KNAV_SOURCES.values(), 0)}

    read(22)  # magic, version and bounds
    (name_count,) = unpack("<H")
    for _ in range(name_count):
        (size,) = unpack("<H")
        read(size)

    (road_count,) = unpack("<H")
    for road_number in range(1, road_count + 1):
        source, _, _, _, name_index, points = unpack("<BBBfHH")
        name = source_name(source)
        if name == "bdot":
            raise ValueError("standalone BDOT road in KNAV")
        if name_index >= name_count:
            raise ValueError(f"KNAV road #{road_number} name index {name_index} "
                             f"out of range (name count: {name_count})")
        counts["roads"][name] += 1
        read(8 * points)

    prefix_end = stream.tell()
    (building_count,) = unpack("<H")
    buildings = []
    for building_number in range(1, building_count + 1):
        start = stream.tell()
        source, points = unpack("<BH")
        name = source_name(source)
        read(8 * points)
        (triangles,) = unpack("<H")
        indices = read(6 * triangles)
        counts["buildings"][name] += 1
        if name != "bdot":
            for (index,) in struct.iter_unpack("<H", indices):
                if index >= points:
                    raise ValueError(f"KNAV building #{building_number} triangle index {index} "
                                     f"out of range for {points} vertices")
            buildings.append(data[start:stream.tell()])

    route_start = stream.tell()
    route_source, route_points = unpack("<BI")
    route_source = source_name(route_source)
    if route_source == "bdot":
        raise ValueError("standalone BDOT route in KNAV")
    route_format = struct.Struct("<ffHH")
    route_records = route_format.iter_unpack(read(route_format.size * route_points))
    for point_number, (_, _, name_index, _) in enumerate(route_records, start=1):
        if name_index >= name_count:
            raise ValueError(f"KNAV start route point #{point_number} name index {name_index} "
                             f"out of range (name count: {name_count})")
    if stream.read(1):
        raise ValueError("KNAV trailing bytes")

    counts["start_route"] = {"source": route_source, "point_count": route_points}
    omitted = counts["buildings"]["bdot"]
    counts["buildings"]["bdot"] = 0
    exported = data[:prefix_end] + struct.pack("<H", len(buildings)) + b"".join(buildings) + data[route_start:]
    return exported, {"exported_sources": counts, "omitted_bdot_buildings": omitted,
                      "input_sha256": hashlib.sha256(data).hexdigest()}


def is_number(value):
    return type(value) is int or (type(value) is float and math.isfinite(value))


def unique_json_object(pairs):
    record = {}
    for key, value in pairs:
        if key in record:
            raise ValueError(f"duplicate key {key!r}")
        record[key] = value
    return record


def json_field(record, key, kind, location):
    value = record.get(key)
    if not isinstance(value, kind):
        raise ValueError(f"{location}{key}: expected {kind.__name__}")
    return value


def json_records(document, key, parent):
    for index, record in enumerate(json_field(document, key, list, parent)):
        location = f"{parent}{key}[{index}]"
        if not isinstance(record, dict):
            raise ValueError(f"{location}: expected object")
        yield record, f"{location}."


def require_tile(tile, tile_ids, field):
    if not isinstance(tile, str) or tile not in tile_ids:
        raise ValueError(f"{field}: unknown tile {tile!r}")


def validate_tile_graph(graph, filename):
    root = f"{filename}: "
    tiles = list(json_records(graph, "tiles", root))
    if not tiles:
        raise ValueError(f"{filename}: tiles: expected at least one tile")
    tile_ids = set()
    for tile, location in tiles:
        tile_id = json_field(tile, "id", str, location)
        if not tile_id.strip() or tile_id in tile_ids:
            raise ValueError(f"{location}id: expected a nonempty, unique tile ID")
        tile_ids.add(tile_id)
        for field in ("xmin", "ymin", "xmax", "ymax", "anchorX", "anchorY", "anchorZ"):
            if not is_number(tile.get(field)):
                raise ValueError(f"{location}{field}: expected finite number")
        for low, high in (("xmin", "xmax"), ("ymin", "ymax")):
            if tile[low] >= tile[high]:
                raise ValueError(f"{location}{high}: must be greater than {low}")

    for tile, location in tiles:
        for neighbor, field in json_records(tile, "neighbors", location):
            require_tile(neighbor.get("id"), tile_ids, f"{field}id")
            if neighbor.get("side") not in ("N", "E", "S", "W", "NE", "SE", "SW", "NW"):
                raise ValueError(f"{field}side: expected a tile side")
    for portal, location in json_records(graph, "portals", root):
        for field in ("from", "to"):
            require_tile(portal.get(field), tile_ids, f"{location}{field}")
        if portal.get("side") not in ("N", "E", "S", "W"):
            raise ValueError(f"{location}side: expected a tile edge")
        for field in ("x", "y", "gapM"):
            if not is_number(portal.get(field)):
                raise ValueError(f"{location}{field}: expected finite number")
    for corridor, location in json_records(graph, "corridors", root):
        for index, tile in enumerate(json_field(corridor, "tiles", list, location)):
            require_tile(tile, tile_ids, f"{location}tiles[{index}]")
    return tile_ids


def validate_route_links(document, tile_ids, filename):
    root = f"{filename}: "
    for link, location in json_records(document, "links", root):
        require_tile(link.get("tile"), tile_ids, f"{location}tile")
        for field in ("afterRoute", "replacesRoute"):
            if link.get(field, "") != "":
                require_tile(link[field], tile_ids, f"{location}{field}")
        east = json_field(link, "e", list, location)
        if len(east) < 2:
            raise ValueError(f"{location}e: expected at least two points")
        for field in ("e", "n", "maxspeedKmh"):
            values = json_field(link, field, list, location)
            if len(values) != len(east) or not all(is_number(value) for value in values):
                raise ValueError(f"{location}{field}: expected {len(east)} finite numbers")
    for corridor, location in json_records(document, "corridors", root):
        tiles = json_field(corridor, "tiles", list, location)
        for index, tile in enumerate(tiles):
            require_tile(tile, tile_ids, f"{location}tiles[{index}]")
        corridor_tiles = set(tiles)
        for join, join_location in json_records(corridor, "joins", location):
            for field in ("from", "to"):
                require_tile(join.get(field), corridor_tiles, f"{join_location}{field}")


def collect_assets(assets_root, *, expected_regions=None):
    assets = {}
    regions = {"KNAV": set(), "KRTG": set()}
    for source in sorted((assets_root / NAV_DIR).iterdir()):
        if source.is_file() and source.suffix == ".meta":
            continue
        if not source.is_file() or not re.fullmatch(r"[a-z0-9_-]+\.bytes", source.name):
            raise ValueError(f"unexpected navigation asset: {source.name}")
        data = source.read_bytes()
        is_route = source.stem.endswith("_route")
        kind = "KRTG" if is_route else "KNAV"
        version = struct.unpack_from("<H", data, 4)[0] if len(data) >= 6 else 0
        if not is_route and data[:4] == b"KNAV" and version == 1:
            raise ValueError(f"KNAV v1 has no source markers: {source.name}; regenerate with tools/ui/build_nav_map.py")
        if data[:4] != kind.encode("ascii") or version not in (route_graph.SUPPORTED_VERSIONS if is_route else (2,)):
            raise ValueError(f"unexpected {kind} header/version: {source.name}")
        if is_route:
            try:
                route_graph.parse(data)
            except ValueError as exc:
                raise ValueError(f"{source.name}: {exc}") from exc
        regions[kind].add(source.stem.removesuffix("_route") if is_route else source.stem)
        assets[NAV_DIR / source.name] = (data, kind, version)
    if expected_regions is not None:
        missing = expected_regions - (regions["KNAV"] & regions["KRTG"])
        extra = (regions["KNAV"] | regions["KRTG"]) - expected_regions
        if missing or extra:
            raise ValueError(f"KNAV/KRTG roster differs from built scenes: "
                             f"missing region IDs: {sorted(missing)}; extra region IDs: {sorted(extra)}")
    if not regions["KNAV"] or regions["KNAV"] != regions["KRTG"]:
        unpaired = sorted(regions["KNAV"] ^ regions["KRTG"])
        raise ValueError(f"expected complete KNAV/KRTG pairs; unmatched regions: {unpaired}")

    documents = {}
    for path, schema in JSON_ASSETS.items():
        data = (assets_root / path).read_bytes()
        try:
            document = json.loads(data, object_pairs_hook=unique_json_object)
        except ValueError as exc:
            raise ValueError(f"{path.name}: invalid JSON: {exc}") from exc
        if not isinstance(document, dict) or document.get("schema") != f"truck-sim-pl/{schema}/1":
            raise ValueError(f"unexpected JSON schema: {path.as_posix()}")
        documents[schema] = document
        assets[path] = (data, "JSON", 1)
    tile_ids = validate_tile_graph(documents["tile-graph"], "tile_graph.json")
    validate_route_links(documents["route-links"], tile_ids, "route_links.json")
    return assets


def write_archive(assets_root, target, *, expected_regions=None):
    entries = {
        "FORMAT.txt": FORMAT.encode("utf-8"),
        LICENSE_NAME: (SCRIPT_DIR / "licenses" / LICENSE_NAME).read_text(encoding="utf-8").encode("utf-8"),
        "README.txt": README.encode("utf-8"),
    }
    files = []
    for path, (data, kind, version) in sorted(collect_assets(assets_root, expected_regions=expected_regions).items()):
        metadata = {}
        if kind == "KNAV":
            try:
                data, metadata = export_knav(data)
            except ValueError as exc:
                raise ValueError(f"{path.name}: {exc}") from exc
        name = f"Assets/{path.as_posix()}"
        entries[name] = data
        files.append({
            "path": name,
            "format": kind,
            "version": version,
            "size": len(data),
            "sha256": hashlib.sha256(data).hexdigest(),
            **metadata,
        })
    manifest = {
        "schema": "kamion/odbl-navigation-export/2",
        "attribution": ATTRIBUTION,
        "additional_attributions": {"bdot10k": BDOT_ATTRIBUTION},
        "license": LICENSE_URL,
        "license_file": LICENSE_NAME,
        "knav_policy": "Keep OSM and mixed derivative records. Omit standalone BDOT10k footprints.",
        "files": files,
    }
    entries["manifest.json"] = (json.dumps(manifest, ensure_ascii=False, indent=2) + "\n").encode("utf-8")

    # Store entries without compression so the ZIP bytes do not depend on zlib version.
    with zipfile.ZipFile(target, "w") as archive:
        for name, data in sorted(entries.items()):
            info = zipfile.ZipInfo(name)
            info.create_system = 3
            info.external_attr = 0o100644 << 16
            archive.writestr(info, data)
    return len(files)


def export(assets_root, output):
    if output.resolve().is_relative_to(assets_root.resolve()):
        raise ValueError("the output ZIP must be outside the Assets directory")

    output.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.NamedTemporaryFile(dir=output.parent, suffix=".tmp", delete=False) as tmp:
        temp_path = Path(tmp.name)
    try:
        count = write_archive(assets_root, temp_path)
        temp_path.replace(output)
    finally:
        temp_path.unlink(missing_ok=True)
    return count


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--assets-root", type=Path, default=SCRIPT_DIR.parent / "game/Assets",
                        help="Assets directory or a saved copy from the build (default: game/Assets)")
    parser.add_argument("--output", required=True, type=Path, help="destination ZIP")
    args = parser.parse_args()
    try:
        count = export(args.assets_root, args.output)
    except (OSError, ValueError) as exc:
        parser.exit(1, f"Export failed: {exc}\n")
    print(f"{args.output}: {count} data files, {args.output.stat().st_size} bytes")


if __name__ == "__main__":
    main()
