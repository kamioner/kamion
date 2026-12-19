"""Build first derived products for a region tile (Stage 4 groundwork).

Usage (from repo root, after ingest.py):
    uv run --project tools/worldgen tools/worldgen/build_region.py --region bialystok-industrial-c

Outputs (committed, small)            Data/Regions/<id>/
    region.yaml           id, bbox, CRS, floating-origin anchor, sources (+ manifest sha256)
    roads.graph.json      OSM road graph clipped to the tile, per-field provenance/confidence
    buildings.geojson     footprints (BDOT10k + OSM-only) with height + height_source per building
    terrain.json          heightmap metadata (+ sha256 of the raw heightmap)
    ortho.json            clipped orthophoto metadata (+ sha256)
    build_manifest.json   sha256 of every output (idempotence check)
Outputs (NOT committed, big)          Data/raw/derived/<id>/
    heightmap_<n>.r16     uint16 little-endian, n x n, row 0 = north; z = offset + v * scale
    heightmap_<n>.png     same, 16-bit greyscale PNG
    ortho_0p25m.tif       RGB GeoTIFF EPSG:2180, 0.25 m, JPEG-in-TIFF (reference only, never a game texture)

Deterministic: same inputs -> byte-identical outputs (tests/gis/test_build_idempotence.py).
"""

from __future__ import annotations

import argparse
import hashlib
import json
import os
from dataclasses import replace
from pathlib import Path

import numpy as np
import pyogrio
import shapely
import yaml
from PIL import Image

import buildings as bld
import osm_extract
import regions
import podlasie_gaps as gaps
import roadgraph
import terrain
from sources import MANIFEST_DIR, RAW_ROOT, REPO_ROOT, atomic_output, load_manifest, sha256_of, write_if_changed

REGIONS_DIR = REPO_ROOT / "Data" / "Regions"
DERIVED = RAW_ROOT / "derived"


def sha_bytes(b: bytes) -> str:
    return hashlib.sha256(b).hexdigest()


def write_json(path: Path, obj, compact=False) -> str:
    text = (json.dumps(obj, ensure_ascii=False, separators=(",", ":"), sort_keys=True, allow_nan=False) if compact
            else json.dumps(obj, ensure_ascii=False, indent=1, sort_keys=True, allow_nan=False)) + "\n"
    write_if_changed(path, text)
    return sha_bytes(text.encode("utf-8"))


def manifest_files(ds_id: str) -> list[Path]:
    m = load_manifest(ds_id)
    if not m:
        raise SystemExit(f"missing manifest {ds_id}; run ingest.py first")
    return [REPO_ROOT / f["local_path"] for f in m["files"]]


def find_manifest(prefix: str, suffix: str = "") -> str:
    ids = sorted(p.stem for p in MANIFEST_DIR.glob(f"{prefix}*{suffix}.json"))
    if not ids:
        raise SystemExit(f"no manifest matching {prefix}*{suffix}; run ingest.py first")
    return ids[-1]  # latest year sorts last


def extract_from_zip(zpath: Path, member_substr: str, out_dir: Path) -> Path:
    import shutil
    import zipfile

    with zipfile.ZipFile(zpath) as zf:
        name = next(n for n in zf.namelist() if member_substr in n)
        dest = out_dir / Path(name).name
        if dest.is_file() and dest.stat().st_size == zf.getinfo(name).file_size:
            # Compare actual bytes in bounded chunks, including layers from older builds.
            with zf.open(name) as src, dest.open("rb") as cached:
                while chunk := src.read(1024 * 1024):
                    if cached.read(len(chunk)) != chunk:
                        break
                else:
                    return dest

        out_dir.mkdir(parents=True, exist_ok=True)
        with atomic_output(dest) as tmp, zf.open(name) as src, tmp.open("wb") as stream:
            shutil.copyfileobj(src, stream)
    return dest


# ---------------------------------------------------------------------------------------------
def apply_seam_profile(tile, bbox, z):
    """Use one measured EPSG:2180 profile for both sides of a road crossing."""
    path = REPO_ROOT / "Data/Overrides/nmt_seams.authored.json"
    applied = []
    for row in json.loads(path.read_bytes()) if path.exists() else []:
        if tile not in row["tiles"]:
            continue
        j = bbox[3] - row["northing"]
        i = row["easting"] - bbox[0]
        heights = row["heights_m"]
        if j not in (0, len(z) - 1) or i < 0 or i + len(heights) > z.shape[1]:
            raise ValueError(f"{tile}: invalid seam profile {row['way']}")
        z[int(j), int(i):int(i) + len(heights)] = heights
        applied.append(row["way"])
    return applied


def build_terrain(region, out_dir: Path, raw_dir: Path, nmt_id: str, margin: int = 0,
                  road_footprints=None, fallback_nmt_id: str | None = None) -> tuple[dict, np.ndarray]:
    sheets = manifest_files(nmt_id)
    x0, y0, x1, y1 = region.bbox
    bounds = (x0 - margin, y0 - margin, x1 + margin, y1 + margin)
    if margin:
        files = load_manifest(nmt_id)["files"]
        for record, path in zip(files, sheets):
            if not path.is_file():
                raise ValueError(f"Missing NMT sheet {record['godlo']}; acquire sheet")
    z = terrain.mosaic_nodes(sheets, bounds)
    core_slice = slice(margin, -margin) if margin else slice(None)
    core = z[core_slice, core_slice]
    if fallback_nmt_id:
        fallback_paths = manifest_files(fallback_nmt_id)
        for record, path in zip(load_manifest(fallback_nmt_id)["files"], fallback_paths):
            if not path.is_file() or sha256_of(path) != record["sha256"]:
                raise ValueError(f"NMT fallback missing or SHA-256 mismatch: {path}")
        core_valid_before = int(np.count_nonzero(np.isfinite(core)))
        source_fills = terrain.fill_nmt_from_sheets(z, bounds, fallback_paths)
        core_fills = int(np.count_nonzero(np.isfinite(core))) - core_valid_before
    spec = gaps.policy(region.id)
    if spec:
        gaps.apply(z, bounds, spec)
    if margin:
        fills = terrain.repair_nmt(z, bounds, {f["godlo"] for f in files}, road_footprints)
    z = core
    profiles = apply_seam_profile(region.id, region.bbox, z)
    missing = int(np.isnan(z).sum())
    if fallback_nmt_id and missing:
        raise ValueError(f"{region.id}: {missing} missing NMT nodes after applying {fallback_nmt_id}")
    q, enc = terrain.encode_u16(z)
    n = z.shape[0]
    raw_dir.mkdir(parents=True, exist_ok=True)
    r16 = raw_dir / f"heightmap_{n}.r16"
    data = q.tobytes()
    if not r16.exists() or r16.read_bytes() != data:
        r16.write_bytes(data)
    png = raw_dir / f"heightmap_{n}.png"
    if not png.exists() or r16.stat().st_mtime > png.stat().st_mtime:
        Image.fromarray(q.astype(np.uint16)).save(png)  # PNG mode I;16 written by Pillow
    meta = {
        "source_manifest": nmt_id, "source_crs": "EPSG:2180", "height_datum": "PL-EVRF2007-NH (EPSG:9651)",
        "bbox": list(region.bbox), "samples": [z.shape[1], z.shape[0]], "spacing_m": 1.0,
        "sampling": "exact: tile nodes coincide with NMT cell centres (xllcenter at integer metres); no interpolation",
        "node_ij_to_xy": "x = bbox.xmin + i, y = bbox.ymax - j  (row 0 = north edge)",
        "encoding": {"file": f"Data/raw/derived/{region.id}/{r16.name}", "dtype": "uint16 little-endian",
                     **enc, "decode": "z_m = offset_m + value * scale_m_per_unit"},
        "unity_hint": "Unity Terrain RAW import: 16-bit, Windows byte order, flip vertically (Unity row 0 = south); "
                      "terrain size x/z = bbox width/height, y = span_m, position y = offset_m - origin_z",
        "stats_m": {"min": round(float(np.nanmin(z)), 3), "max": round(float(np.nanmax(z)), 3),
                    "mean": round(float(np.nanmean(z)), 3)},
        "missing_samples": missing,
        "sha256_r16": sha_bytes(data),
    }
    if spec:
        meta["adr0960"] = spec["counts"]
        meta["sampling"] = "GRID1, recorded IDW and PRG continuation per ADR 0960"
    if fallback_nmt_id:
        meta["nmt_fallback"] = {"source_manifest": fallback_nmt_id, "samples": core_fills,
                                "margin_samples": source_fills - core_fills, "margin_m": margin}
    if margin and fills:
        meta["nmt_gap_fill"] = {"method": "IDW, original 8-connected perimeter", "margin_m": margin,
                                "samples": sum(f["samples"] for f in fills), "areas": fills}
        meta["sampling"] = "Exact NMT nodes except recorded NMT gap fills (including margin)."
    if profiles:
        meta['seam_profiles'] = profiles
        meta['sampling'] += '; road seam exceptions in Data/Overrides/nmt_seams.authored.json'
    return meta, z


def _as_epsg2180(srcs: list, vrts: list) -> list:
    """krywlany-s24: GUGiK ORTO 2024 sheets N-34-107-C-b-3-1/-3-3 carry a WKT "ETRF2000-PL / CS92" without an EPSG code
    on the datum (rasterio: to_epsg() None, CRS != EPSG:2180) while the neighbour sheets say EPSG:2180; rasterio.merge
    refuses the mix. Checked 2026-11-20: same datum (ETRF2000 Poland, GRS 1980), same Transverse Mercator parameters
    (lon_0 19, k 0.9993, x_0 500000, y_0 -5300000) and the WKT ends with AUTHORITY["EPSG","2180"]. Such a source is
    re-labelled EPSG:2180 through a WarpedVRT (same grid, no reprojection); anything else still fails in merge."""
    from pyproj import CRS
    from rasterio.vrt import WarpedVRT
    e = CRS.from_epsg(2180)
    out = []
    for s in srcs:
        c = CRS.from_wkt(s.crs.to_wkt())
        same = (s.crs.to_epsg() != 2180 and c.datum.name == e.datum.name and c.ellipsoid.name == e.ellipsoid.name
                and c.coordinate_operation is not None
                and {p.name: round(p.value, 9) for p in c.coordinate_operation.params}
                == {p.name: round(p.value, 9) for p in e.coordinate_operation.params})
        if same:
            v = WarpedVRT(s, src_crs="EPSG:2180", crs="EPSG:2180", transform=s.transform, width=s.width,
                          height=s.height)
            vrts.append(v)
            out.append(v)
        else:
            out.append(s)
    return out


def ortho_mask_coverage(sources, bounds, resolution=0.25, country=None):
    from rasterio.merge import merge

    def copy_valid(merged, new, merged_mask, new_mask, **_):
        # Use the source mask for every RGB band, including valid black pixels.
        valid = ~np.broadcast_to(new_mask, new.shape).any(axis=0)
        merged[0, valid] = 1

    coverage, transform = merge(sources, indexes=[1, 2, 3], output_count=1, bounds=bounds,
                        res=resolution, nodata=0, dtype="uint8", method=copy_valid)
    if country is not None:
        from rasterio.features import rasterize
        pl = rasterize([country], out_shape=coverage.shape[1:], transform=transform).astype(bool)
        return int(np.count_nonzero(pl & (coverage[0] == 0))), int(pl.sum())
    return int(coverage.size - np.count_nonzero(coverage)), coverage.size


# Bump when alignment, merge or GeoTIFF encoding settings change.
ORTHO_MOSAIC_VERSION = 1


def build_ortho(region, raw_dir: Path, orto_id: str, audit_coverage: bool = False) -> dict:
    import rasterio
    from rasterio.merge import merge
    files = manifest_files(orto_id)
    out = raw_dir / "ortho_0p25m.tif"
    stamp = raw_dir / "ortho_0p25m.src"
    src_sha = sha256_of(MANIFEST_DIR / f"{orto_id}.json")
    srcs = [rasterio.open(p) for p in sorted(files)]
    crs = {str(s.crs) for s in srcs}
    res = {s.res for s in srcs}
    vrts = []
    try:
        stamp_value = json.dumps({
            "manifest_sha256": src_sha,
            "bbox": list(map(float, region.bbox)),
            "bbox_crs": "EPSG:2180",
            "source_crs": sorted(crs),
            "mosaic_version": ORTHO_MOSAIC_VERSION,
            "mask": "full-mask-v1" if audit_coverage else "none",
        }, sort_keys=True, allow_nan=False)
        if not out.exists() or not stamp.exists() or stamp.read_text() != stamp_value:
            aligned = _as_epsg2180(srcs, vrts)
            if audit_coverage:
                missing, total = ortho_mask_coverage(aligned, region.bbox,
                                                     country=gaps.boundary(gaps.policy(region.id)))
                if missing:
                    raise ValueError(f"{region.id}: ORTO mask leaves {missing}/{total} pixels uncovered")
            mosaic, transform = merge(aligned, bounds=region.bbox, res=0.25, nodata=0)
            prof = {"driver": "GTiff", "height": mosaic.shape[1], "width": mosaic.shape[2], "count": 3,
                    "dtype": mosaic.dtype, "crs": aligned[0].crs, "transform": transform, "tiled": True,
                    "blockxsize": 512, "blockysize": 512, "compress": "JPEG", "photometric": "YCBCR",
                    "jpeg_quality": 90}
            with atomic_output(out) as tmp, rasterio.open(tmp, "w", **prof) as dst:
                dst.write(mosaic[:3])
            stamp.write_text(stamp_value)
        with rasterio.open(out) as o:
            shape, bounds = (o.width, o.height), list(o.bounds)
    finally:
        for s in vrts + srcs:
            s.close()
    return {"source_manifest": orto_id, "source_crs": sorted(crs), "source_res_m": sorted(res),
            "file": f"Data/raw/derived/{region.id}/{out.name}", "size_px": list(shape), "bounds": bounds,
            "res_m": 0.25, "sha256": sha256_of(out), "in_git": False,
            **({"source_mask": {"missing_pixels": 0, "total_pixels": shape[0] * shape[1]}}
               if audit_coverage else {}),
            "use": "visual reference + alignment QA only (docs/05 §3); never a game texture"}


def buildings_geojson(feats: list[dict]) -> dict:
    def ring(c):
        return [[round(x, 2), round(y, 2)] for x, y in c]

    out = []
    for f in sorted(feats, key=lambda f: f["id"]):
        g = f["geometry"]
        polys = list(g.geoms) if g.geom_type == "MultiPolygon" else [g]
        coords = [[ring(p.exterior.coords)] + [ring(i.coords) for i in p.interiors] for p in polys]
        props = {k: v for k, v in f.items() if k != "geometry"}
        props["area_m2"] = round(g.area, 1)
        out.append({"type": "Feature", "id": f["id"], "properties": props,
                    "geometry": {"type": "MultiPolygon", "coordinates": coords}})
    return {"type": "FeatureCollection", "name": "buildings",
            "crs": {"type": "name", "properties": {"name": "urn:ogc:def:crs:EPSG::2180"}}, "features": out}


def main() -> None:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--region", required=True)
    ap.add_argument("--skip-ortho", action="store_true")
    ap.add_argument("--offline-index", action="store_true", help="use accepted regional datasets and check the 32 m plan margin")
    ap.add_argument("--output-root", type=Path, help="Separate output tree for region files and derived products")
    a = ap.parse_args()
    if a.offline_index:
        os.environ["KAMION_OFFLINE"] = "1"
    region = regions.get(a.region)
    if a.offline_index:
        from powiaty import powiaty_for_bbox

        # Keep the primary county and add any extra county actually intersecting the tile.
        extra = tuple(c for c in powiaty_for_bbox(region.bbox) if c not in region.powiaty)
        if extra:
            region = replace(region, teryt_powiat_extra=(*region.teryt_powiat_extra, *extra))
    derived = a.output_root / "Data/raw/derived" if a.output_root else DERIVED
    out_dir = (a.output_root / "Data/Regions" if a.output_root else REGIONS_DIR) / region.id
    raw_dir = derived / region.id
    out_dir.mkdir(parents=True, exist_ok=True)
    t = region.teryt_powiat
    tile = shapely.box(*region.bbox)
    hashes: dict[str, str] = {}

    if a.offline_index:
        index = json.loads((MANIFEST_DIR / f"{region.id}.gugik-availability.json").read_text(encoding="utf8"))
        nmt_id, orto_id = (index["datasets"][product] for product in ("NMT", "ORTO"))
    else:
        nmt_pin = regions.source_pins(region.id).get("nmt_year")    # ADR 0209: authored survey-year pin (seam match)
        nmt_id = f"gugik-nmt-{nmt_pin}-{region.id}" if nmt_pin else find_manifest("gugik-nmt-", f"-{region.id}")
        orto_id = find_manifest("gugik-orto-", f"-{region.id}")
    src_ids = ["osm-geofabrik-podlaskie", nmt_id, orto_id, f"gugik-bdot10k-{t}", f"gugik-lod1-2024-{t}",
               f"gugik-lod2-2017-{t}"]
    fallback_nmt_id = regions.authored_sources(region.id).get("nmt_fallback_manifest")
    if fallback_nmt_id:
        src_ids.append(fallback_nmt_id)
    for tx in region.teryt_powiat_extra:      # ADR 0208: tile across a powiat boundary
        src_ids += [f"gugik-bdot10k-{tx}", f"gugik-lod1-2024-{tx}", f"gugik-lod2-2017-{tx}"]

    # --- OSM layers
    print("[build] OSM layers")
    osm_bbox = regions.authored_sources(region.id).get("osm_bbox_wgs84")
    layers = osm_extract.load_layers(osm_bbox) if osm_bbox else osm_extract.load_layers()

    # --- BDOT10k
    bdot_zip = manifest_files(f"gugik-bdot10k-{t}")[0]
    gpkg_dir = RAW_ROOT / "gugik" / f"bdot10k-{t}" / "gpkg"
    bdot_src = [(bdot_zip, gpkg_dir)] + [(manifest_files(f"gugik-bdot10k-{tx}")[0],
                                          RAW_ROOT / "gugik" / f"bdot10k-{tx}" / "gpkg")
                                         for tx in region.teryt_powiat_extra]
    bdot_cols = ["LOKALNYID", "KLASADROGI", "MATERIALNAWIERZCHNI", "SZEROKOSCNAWIERZCHNI", "LICZBAJEZDNIDROGI"]
    bdot_roads = []
    for L in ("OT_SKJZ_L", "OT_SKDR_L"):
        for bz, gd in bdot_src:
            p = extract_from_zip(bz, f"__{L}.gpkg", gd)
            df = pyogrio.read_dataframe(p, columns=bdot_cols, bbox=tuple(tile.buffer(50).bounds))
            df["layer"] = L
            bdot_roads.append(df)
    import pandas as pd
    bdot_roads = pd.concat(bdot_roads, ignore_index=True).sort_values(["layer", "LOKALNYID"]).reset_index(drop=True)
    if region.teryt_powiat_extra:             # a feature on the powiat boundary may be in both packages
        bdot_roads = bdot_roads.drop_duplicates(["layer", "LOKALNYID"]).reset_index(drop=True)

    # --- road graph
    print("[build] road graph")
    gf_path = out_dir / "graph_filter.authored.json"      # ADR 0204: authored_override, optional per region
    gf = json.loads(gf_path.read_text(encoding="utf-8")) if gf_path.exists() else {}
    authored_speeds = roadgraph.load_authored_speeds()
    country = gaps.boundary(gaps.policy(region.id))
    osm_area = country.buffer(200) if country is not None else None
    graph = roadgraph.build(layers["roads"], layers["points"], region.bbox, bdot_roads=bdot_roads,
                            clip_area=osm_area, drop_service=gf.get("drop_service", ()), drop_ways=gf.get("drop_osm_ways", ()),
                            authored_speeds=authored_speeds, authored_truck_access=roadgraph.load_authored_truck_access())
    def road_footprints():
        from roads.network import edge_section
        # Include roads on the far side of the plan margin, before clipping the final tile.
        nearby = roadgraph.build(layers["roads"], layers["points"], tile.buffer(50).bounds,
                                 bdot_roads=bdot_roads, clip_area=osm_area)
        return shapely.STRtree([shapely.LineString(e["geometry"]).buffer(edge_section(e).width / 2)
                               for e in nearby["edges"]])

    print("[build] terrain")
    tmeta, z = build_terrain(region, out_dir, raw_dir, nmt_id, margin=32 if a.offline_index else 0,
                             road_footprints=road_footprints, fallback_nmt_id=fallback_nmt_id)
    hashes["terrain.json"] = write_json(out_dir / "terrain.json", tmeta)
    for n in graph["nodes"]:
        zz = terrain.sample(z, region.bbox, n["x"], n["y"])
        n["z_terrain"] = None if np.isnan(zz) else round(zz, 2)
    graph["sources"] = {"osm": "osm-geofabrik-podlaskie", "width_fallback": f"gugik-bdot10k-{t}",
                        "z_terrain": nmt_id}
    if fallback_nmt_id:
        graph["sources"]["z_terrain_fallback"] = fallback_nmt_id
    graph["notes"] = ["z_terrain is NMT ground height at the node; on bridges/overpasses it is the ground "
                      "BELOW the deck, not the road surface (see edge attrs bridge/layer).",
                      "Database derived from OSM: ODbL 1.0, © OpenStreetMap contributors (docs/LICENSES.md)."]
    hashes["roads.graph.json"] = write_json(out_dir / "roads.graph.json", graph, compact=True)

    # --- buildings
    print("[build] buildings")
    bubd = pyogrio.read_dataframe(extract_from_zip(bdot_zip, "__OT_BUBD_A.gpkg", gpkg_dir),
                                  bbox=tuple(region.bbox))
    cache = derived / "cache"
    l1m, l2m = load_manifest(f"gugik-lod1-2024-{t}"), load_manifest(f"gugik-lod2-2017-{t}")
    lod1 = bld.cached_citygml(REPO_ROOT / l1m["files"][0]["local_path"], region.bbox, 1, cache, l1m["files"][0]["sha256"])
    lod2 = bld.cached_citygml(REPO_ROOT / l2m["files"][0]["local_path"], region.bbox, 2, cache, l2m["files"][0]["sha256"])
    if region.teryt_powiat_extra:             # ADR 0208: footprints and 3D models of every powiat of the tile
        parts = [bubd]
        for (bz, gd), tx in zip(bdot_src[1:], region.teryt_powiat_extra):
            parts.append(pyogrio.read_dataframe(extract_from_zip(bz, "__OT_BUBD_A.gpkg", gd), bbox=tuple(region.bbox)))
            for lod, d in ((1, lod1), (2, lod2)):
                mx = load_manifest(f"gugik-lod{lod}-{'2024' if lod == 1 else '2017'}-{tx}")
                for k, v in bld.cached_citygml(REPO_ROOT / mx["files"][0]["local_path"], region.bbox, lod, cache,
                                               mx["files"][0]["sha256"]).items():
                    d.setdefault(k, v)
        bubd = pd.concat(parts, ignore_index=True).drop_duplicates("LOKALNYID").reset_index(drop=True)
    feats = bld.merge(bubd, lod1, lod2, layers["buildings"], region.bbox)
    if country is not None:
        feats = [f for f in feats if (osm_area if f["footprint_source"] == "osm" else country)
                 .covers(f["geometry"])]
    gj = buildings_geojson(feats)
    gj["sources"] = {"footprints": f"gugik-bdot10k-{t}", "heights": [f"gugik-lod1-2024-{t}", f"gugik-lod2-2017-{t}"],
                     **({"powiaty": list(region.powiaty)} if region.teryt_powiat_extra else {}),
                     "osm_only": "osm-geofabrik-podlaskie",
                     "citygml_srs": {"lod1": sorted({s for r in lod1.values() for s in r.get("srs", [])}),
                                     "lod2": sorted({s for r in lod2.values() for s in r.get("srs", [])})}}
    hashes["buildings.geojson"] = write_json(out_dir / "buildings.geojson", gj, compact=True)

    # --- ortho
    if not a.skip_ortho:
        print("[build] ortho")
        ometa = build_ortho(region, raw_dir, orto_id, audit_coverage=a.offline_index)
        hashes["ortho.json"] = write_json(out_dir / "ortho.json", ometa)

    # --- region.yaml
    srcs = []
    for sid in src_ids:
        m = load_manifest(sid)
        srcs.append({"id": sid, "license": m.get("license"), "attribution": m.get("attribution"),
                     "manifest": f"Data/SourceManifests/{sid}.json",
                     "manifest_sha256": sha256_of(MANIFEST_DIR / f"{sid}.json")})
    ry = {
        "id": region.id, "title": region.title, "status": region.status, "candidate": region.candidate,
        "crs": {"horizontal": "EPSG:2180 (ETRF2000-PL / CS92)", "vertical": "PL-EVRF2007-NH (EPSG:9651)",
                "axes_unity": "X = east (EPSG:2180 x), Y = up, Z = north (EPSG:2180 y)  [ADR 0003]"},
        "bbox": {"xmin": region.bbox[0], "ymin": region.bbox[1], "xmax": region.bbox[2], "ymax": region.bbox[3],
                 "width_m": region.width, "height_m": region.height},
        "origin": {"x": region.origin[0], "y": region.origin[1],
                   "z": round(terrain.sample(z, region.bbox, *region.origin), 2),
                   "note": "floating-origin anchor: Unity (0,0,0) = this point; z = NMT height at the point (EVRF2007)"},
        "teryt_powiat": t,
        **({"teryt_powiat_extra": list(region.teryt_powiat_extra)} if region.teryt_powiat_extra else {}),
        "products": {k: f"Data/Regions/{region.id}/{k}" for k in sorted(hashes)},
        "big_products_not_in_git": [tmeta["encoding"]["file"], f"Data/raw/derived/{region.id}/ortho_0p25m.tif"],
        "sources": srcs,
        "rebuild": [f"uv run --project tools/worldgen tools/worldgen/ingest.py --region {region.id}",
                    f"uv run --project tools/worldgen tools/worldgen/build_region.py --region {region.id}"],
    }
    if getattr(region, "water", False):
        # ADR 0210: opt-in surface-water stage; the key (and the sources file) exist only in regions that enable it
        ry["water"] = {"enabled": True, "sources": f"Data/Regions/{region.id}/generated/water_sources.json",
                       "note": "BDOT10k OT_PTWP_A / OT_SWRS_L + OSM waterway / natural=water (ADR 0210)"}
        if getattr(region, "water_material", ()):
            ry["water"]["material"] = {k: list(v) if isinstance(v, (tuple, list)) else v for k, v in region.water_material}
        import sys
        sys.path.insert(0, str(Path(__file__).resolve().parent))
        from streetscape import water as WT
        print("[build] water sources")
        WT.write(region.id, WT.extract(ry))
    if getattr(region, "rail", False):
        # ADR 0217: opt-in railway stage; the key (and the sources file) exist only in regions that enable it
        ry["rail"] = {"enabled": True, "sources": f"Data/Regions/{region.id}/generated/rail_sources.json",
                      "note": "OSM railway=rail + railway=level_crossing (ADR 0217)"}
        import sys
        sys.path.insert(0, str(Path(__file__).resolve().parent))
        from streetscape import rail as RL
        print("[build] rail sources")
        RL.write(region.id, RL.extract(ry))
    text = yaml.safe_dump(ry, allow_unicode=True, sort_keys=False, width=120)
    write_if_changed(out_dir / "region.yaml", text)
    hashes["region.yaml"] = sha_bytes(text.encode("utf-8"))
    hashes["heightmap.r16 (not in git)"] = tmeta["sha256_r16"]
    write_json(out_dir / "build_manifest.json", {"region": region.id, "sha256": hashes})
    print(f"[build] done: {len(graph['nodes'])} nodes, {len(graph['edges'])} edges, {len(feats)} buildings")
    for k, v in sorted(hashes.items()):
        print(f"  {v[:16]}  {k}")


if __name__ == "__main__":
    main()
