"""Verify wave inputs, dependency artifacts, restrictions and content stamps."""
import argparse
import hashlib
import json
from pathlib import Path

import yaml

from . import fetch_osm, powiaty
from .navgraph import build_route_graph as krtg
from .roads import seam_taper
from .sources import REPO_ROOT as ROOT, sha256_of
from .wave_inputs import regional_inputs, rows

REGIONS = ROOT / "Data/Regions"
MANIFESTS = ROOT / "Data/SourceManifests"
DERIVED = ROOT / "Data/raw/derived"
SCENES = ROOT / "game/Assets/_Generated/World"
NAV = ROOT / "game/Assets/_Project/UI/Resources/CabDisplay/Nav"
CATALOG = ROOT / "game/Assets/_Project/Gameplay/Resources/Regions/region_catalog.json"


def read(path):
    return json.loads(path.read_text(encoding="utf-8"))


def require(path):
    if not path.is_file() or path.stat().st_size == 0:
        raise ValueError(f"Brak pliku: {path.relative_to(ROOT)}")
    return path


def anchor_files(tile, *, verify=False):
    region = REGIONS / tile
    graph = require(region / "roads.graph.json")
    route = require(region / "route_start.json")
    require(DERIVED / tile / "world/chunk_0_0.glb")
    require(DERIVED / tile / "world/chunk_0_0.low.glb")
    if not verify:
        return
    data = read(route)
    if data["region"] != tile or len(data["points_en"]) < 2:
        raise ValueError(f"{tile}: niekompletna trasa kotwicy")
    manifest = read(require(region / "generated/world_manifest.json"))
    # Match roads/build_world.py (ADR 0173) regardless of checkout line endings.
    graph_sha = hashlib.sha256(graph.read_bytes().replace(b"\r\n", b"\n")).hexdigest()
    if manifest["sources_sha256"].get("roads.graph.json") != graph_sha:
        raise ValueError(f"{tile}: GLB z innego grafu; zintegruj spójne dane kotwicy")
    if not manifest["chunks"]:
        raise ValueError(f"{tile}: pusty manifest GLB")
    for chunk in manifest["chunks"]:
        for item in (chunk, chunk.get("low")):
            if not isinstance(item, dict):
                raise ValueError(f"{tile}: brak wariantu Low w manifeście GLB")
            file = require(ROOT / item["file"])
            if file.stat().st_size != item["bytes"] or sha256_of(file) != item["sha256"]:
                raise ValueError(f"{tile}: GLB niezgodny z manifestem: {file.name}")


def dependencies(stages, anchors, *, sources_only=False):
    accepted = {entry["id"]: entry.get("stage") for entry in read(CATALOG)["regions"]}
    for stage in stages:
        for row in rows(ROOT / f"Data/Plans/d67-etap{stage}/queue.csv"):
            tile = row["tile"]
            if accepted.get(tile) != stage:
                raise ValueError(f"Zintegruj odebrany etap {stage}: brak wpisu katalogu dla {tile}")
    for tile in anchors:
        if sources_only:
            require(REGIONS / tile / "roads.graph.json")
            require(REGIONS / tile / "route_start.json")
        else:
            anchor_files(tile, verify=True)


def counties(tiles):
    errors = []
    checked = set()
    for tile in tiles:
        data = yaml.safe_load((REGIONS / tile / "region.yaml").read_text(encoding="utf-8"))
        origin = data["origin"]
        bbox = data["bbox"]
        try:
            core = powiaty.powiaty_for_bbox(tuple(bbox[key] for key in ("xmin", "ymin", "xmax", "ymax")))
            ring = powiaty.powiaty_for_bbox(powiaty.ring_bbox((origin["x"], origin["y"])))
            registry = {str(data["teryt_powiat"]), *(str(v) for v in data.get("teryt_powiat_extra", []))}
            # Runtime readers using PRG and readers using the regional registry both need their packages.
            for county in {*core, *ring, *registry}:
                for product in ("bdot10k", "lod1-2024", "lod2-2017"):
                    manifest = MANIFESTS / f"gugik-{product}-{county}.json"
                    if manifest in checked:
                        continue
                    records = read(require(manifest))["files"]
                    if not records:
                        raise ValueError(f"Pusta paczka: {manifest.name}")
                    for record in records:
                        file = require(ROOT / record["local_path"])
                        if sha256_of(file) != record["sha256"] or file.stat().st_size != int(record["size_bytes"]):
                            raise ValueError(f"Niezgodny cache: {record['local_path']}")
                    checked.add(manifest)
            print(f"{tile}: rdzeń {','.join(core)}, pierścień {','.join(ring)}")
        except (ValueError, FileNotFoundError) as err:
            errors.append(f"{tile}: {err}")
    if errors:
        raise ValueError("\n".join(errors))


def restrictions(tiles, compare=False):
    manifest = fetch_osm.load_manifest()
    pbf = ROOT / manifest["local_path"]
    parking_aisles = set()
    relations = krtg.read_pbf_restrictions(str(pbf), parking_aisles=parking_aisles) if compare else None
    for tile in tiles:
        region = REGIONS / tile
        path = region / "turn_restrictions.json"
        doc = read(require(path))
        if (doc.get("schema") != "truck-sim-pl/turn-restrictions/1" or
                doc.get("source") != pbf.name or doc.get("source_sha256") != manifest["sha256"] or
                not isinstance(doc.get("restrictions"), list)):
            raise ValueError(f"{tile}: zakazy skrętu bez zgodnego przypięcia OSM")
        if compare:
            expected = krtg.filter_restrictions_for_graph(relations, read(region / "roads.graph.json"))
            if sorted(doc["restrictions"], key=lambda r: r["id"]) != expected:
                actual_ids = {row["id"] for row in doc["restrictions"]}
                expected_ids = {row["id"] for row in expected}
                raise ValueError(f"{tile}: zakazy różnią się od PBF i grafu. Brakujące {sorted(expected_ids - actual_ids)}, "
                                 f"nadmiarowe {sorted(actual_ids - expected_ids)}. Odśwież --restrictions-only --pbf {pbf}.")
            if "parking_aisle_ways" in doc:
                expected_aisles = krtg.build_restrictions_doc(pbf.name, manifest["sha256"], expected, parking_aisles)
                if doc["parking_aisle_ways"] != expected_aisles.get("parking_aisle_ways"):
                    raise ValueError(f"{tile}: alejki parkingowe relacji niezgodne z PBF")


def adjacent(tiles):
    return sorted({other for tile in tiles for other, _ in seam_taper.neighbours(tile)} - set(tiles))


def config_files(plan):
    paths = set(plan.glob("*.csv"))
    paths.update((ROOT / "Data/Admin").glob("powiaty_prg*.geojson"))
    paths.update(MANIFESTS / (pin["manifest"] + ".json") for pin in rows(plan / "cache.csv"))
    paths.update(p for p in MANIFESTS.glob("gugik-*.json")
                 if p.stem.startswith(("gugik-bdot10k-", "gugik-lod1-2024-", "gugik-lod2-2017-")))
    paths.update((fetch_osm.MANIFEST, ROOT / "art-source/world/cc0/cc0_manifest.json"))
    return paths


def region_inputs(tile):
    path = REGIONS / tile
    yield from (p for p in path.iterdir() if p.is_file() and p.suffix in (".yaml", ".json", ".geojson")
                and p.name != "route_start.json")
    generated = path / "generated"
    yield from generated.glob("*_sources.json")
    yield from generated.glob("osm_context.json")
    raw = DERIVED / tile
    yield from raw.glob("heightmap*.r16")
    yield from raw.glob("ortho_0p25m.tif")


def signature(plan, kind, tiles):
    paths = set() if kind == "anchor" else config_files(plan)
    if kind == "anchor":
        tile, = tiles
        directory = REGIONS / tile
        paths.update(require(directory / name) for name in
                     ("roads.graph.json", "route_start.json", "generated/world_manifest.json"))
    elif kind in ("prepare", "pilot"):
        for tile in tiles:
            directory = REGIONS / tile
            paths.update(directory.glob("*.authored.*"))
            paths.update(directory / name for name in ("route_endpoints.json", "overrides.yaml")
                         if (directory / name).is_file())
    else:
        tile, = tiles
        paths.update((ROOT / "tools/worldgen").rglob("*.py"))
        paths.update((ROOT / "tools/ui").glob("*.py"))
        paths.update(ROOT / name for name in ("scripts/export-route.py", "scripts/import-region.ps1"))
        paths.update(region_inputs(tile))
        for other, _ in seam_taper.neighbours(tile, REGIONS):
            paths.update(seam_taper.seam_source_files(REGIONS / other))
        anchor_files(tile)
        paths.update(p for subdir in ("world", "textures", "props") for p in (DERIVED / tile / subdir).rglob("*")
                     if p.is_file())
        paths.add(REGIONS / tile / "route_start.json")
        paths.add(require(REGIONS / tile / "generated/world_manifest.json"))
        paths.add(require(NAV / f"{tile}.bytes"))
        paths.add(require(NAV / f"{tile}_route.bytes"))
        if kind == "tile":
            paths.update(p for p in (SCENES / tile).rglob("*") if p.is_file())
    digest = hashlib.sha256()
    for file in sorted(paths):
        digest.update(f"{file.relative_to(ROOT).as_posix()}\0{sha256_of(file)}\n".encode())
    return digest.hexdigest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("action", choices=("inputs", "counties", "dependencies", "restrictions", "adjacent", "stamp"))
    parser.add_argument("plan", type=Path)
    parser.add_argument("--tiles", nargs="+", required=True)
    parser.add_argument("--stages", nargs="+", type=int, default=[])
    parser.add_argument("--write", action="store_true")
    parser.add_argument("--compare", action="store_true")
    parser.add_argument("--sources-only", action="store_true")
    parser.add_argument("--kind", choices=("prepare", "pilot", "anchor", "world", "tile"))
    args = parser.parse_args()
    if args.action == "inputs":
        if fetch_osm.cached_pbf() is None:
            raise ValueError("Brak lokalnego PBF z SHA zgodnym z manifestem")
        counties(args.tiles)
        restrictions(args.tiles)
        regional_inputs(ROOT, args.plan, args.write, args.tiles, check_indexes=args.write)
    elif args.action == "counties":
        counties(args.tiles)
    elif args.action == "dependencies":
        dependencies(args.stages, args.tiles, sources_only=args.sources_only)
    elif args.action == "restrictions":
        restrictions(args.tiles, args.compare)
    elif args.action == "adjacent":
        print("\n".join(adjacent(args.tiles)))
    elif args.action == "stamp":
        print(signature(args.plan, args.kind, args.tiles))


if __name__ == "__main__":
    try:
        main()
    except (ValueError, OSError) as exc:
        raise SystemExit(str(exc))
