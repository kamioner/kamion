"""Read-only audit of the accepted NMT sheets (latest local manifest if unpinned)."""
import csv
import json
import sys
from collections import defaultdict, Counter
from functools import lru_cache
from pathlib import Path
from scipy import ndimage
import numpy as np
import yaml

sys.path.insert(0, "tools/worldgen")
import terrain

def rows(path):
    with path.open(encoding="utf-8-sig", newline="") as stream:
        return list(csv.DictReader(stream))

@lru_cache(maxsize=10)
def mask(path):
    hdr, data = terrain.read_asc(path)
    return int(hdr["xllcenter"]), int(hdr["yllcenter"]), (
        np.isfinite(data) & (data > terrain.NODATA + 1) & (data != hdr["nodata_value"]))

import osm_extract
import roadgraph
import pandas as pd
import pyogrio
import shapely
from roads.network import edge_section

@lru_cache(maxsize=1)
def osm():
    return osm_extract.load_layers()

def footprints(region, bb):
    bounds = shapely.box(*bb).buffer(50).bounds
    frames = []
    for layer in ("OT_SKJZ_L", "OT_SKDR_L"):
        for county in (region["teryt_powiat"], *region.get("teryt_powiat_extra", [])):
            folder = Path(f"Data/raw/gugik/bdot10k-{county}/gpkg")
            # Czytaj warstwy z oficjalnego ZIP, jeśli nie są rozpakowane.
            path = next(folder.glob(f"*__{layer}.gpkg"), None)
            if path is None:
                import zipfile
                archive = next(folder.parent.glob("*.zip"))
                with zipfile.ZipFile(archive) as source:
                    member = next(n for n in source.namelist() if n.endswith(f"__{layer}.gpkg"))
                path = f"/vsizip/{archive.resolve().as_posix()}/{member}"
            frame = pyogrio.read_dataframe(path, bbox=bounds, columns=[
                "LOKALNYID", "KLASADROGI", "MATERIALNAWIERZCHNI", "SZEROKOSCNAWIERZCHNI", "LICZBAJEZDNIDROGI"])
            frame["layer"] = layer
            frames.append(frame)
    bdot = pd.concat(frames, ignore_index=True).sort_values(["layer", "LOKALNYID"]).drop_duplicates(["layer", "LOKALNYID"])
    graph = roadgraph.build(osm()["roads"], osm()["points"], bounds, bdot_roads=bdot)
    return shapely.STRtree([shapely.LineString(e["geometry"]).buffer(edge_section(e).width / 2)
                            for e in graph["edges"]])

catalog = defaultdict(list)
for manifest in sorted(Path("Data/SourceManifests").glob("gugik-nmt-*.json")):
    for rec in json.loads(manifest.read_text(encoding="utf8"))["files"]:
        path = Path(rec["local_path"])
        if path.is_file():
            catalog[rec["godlo"]].append((rec.get("akt_data",""), path))
out = Path(__file__).parent
with (out / "audit.csv").open("w", newline="", encoding="utf8") as stream:
    writer = csv.writer(stream)
    writer.writerow(["stage","tile","missing_nodes","missing_sheets","first_xy","sheets","components","largest_component","unlisted_sheets","before","after","reason"])
    for stage in (6,):
        plan = Path(f"Data/Plans/d67-etap{stage}")
        selected = {k:max(v)[1] for k,v in catalog.items()}
        if (plan / "cache.csv").exists():
            selected.update({r["godlo"]:Path(r["local_path"]) for r in rows(plan/"cache.csv")
                             if r["manifest"].startswith("gugik-nmt-")})
        index = rows(plan/"arkusze.csv")
        counts = Counter()
        for entry in rows(plan/"queue.csv"):
            tile = entry["tile"]
            region = yaml.safe_load(Path(f"Data/Regions/{tile}/region.yaml").read_text(encoding="utf8"))
            bb = region["bbox"]
            x,y = int(bb["xmin"])-32, int(bb["ymin"])-32
            X,Y = int(bb["xmax"])+32, int(bb["ymax"])+32
            valid = np.zeros((Y-y+1,X-x+1), bool)
            sheets = [r["godło_1_5000"] for r in index if r["region"]==tile and r["produkt"]=="NMT"]
            absent = []
            for sheet in sheets:
                if sheet not in selected:
                    absent.append(sheet)
                    continue
                sx,sy,data = mask(selected[sheet])
                top = sy+data.shape[0]-1
                left,right = max(sx,x),min(sx+data.shape[1]-1,X)
                bottom,upper = max(sy,y),min(top,Y)
                if left<=right and bottom<=upper:
                    valid[Y-upper:Y-bottom+1,left-x:right-x+1] |= data[top-upper:top-bottom+1,left-sx:right-sx+1]
            n = int(valid.size-valid.sum())
            coords = []
            sizes = []
            unlisted = set()
            if n:
                labels, _ = ndimage.label(~valid, structure=np.ones((3,3)))
                sizes = np.bincount(labels.ravel())[1:].tolist()
                # Brak arkusza rozstrzyga FAIL. Pełne skanowanie nazw ma sens przy lukach w dostępnych danych.
                for r,c in ([] if absent else zip(*np.nonzero(~valid))):
                    godlo = terrain.nmt_sheet(x+c,Y-r)
                    if godlo not in sheets:
                        unlisted.add(godlo)
                for offset in np.flatnonzero(~valid)[:3]:
                    r,c = divmod(int(offset),valid.shape[1])
                    coords.append((x+c,Y-r))
            if tile=="dw669-bacieczki":
                for px,py in coords:
                    for sheet in sheets:
                        sx,sy,data = mask(selected[sheet])
                        r,c = sy+data.shape[0]-1-py,px-sx
                        if 0<=r<data.shape[0] and 0<=c<data.shape[1]:
                            print(px,py,sheet,selected[sheet].name,"valid 3x3",data[r-1:r+2,c-1:c+2].astype(int).tolist())
            counts["absent" if absent else "large" if n>16 else "small" if n else "clean"] += 1
            before = after = "PASS"
            reason = ""
            if absent:
                before = after = "FAIL"
                reason = "missing sheets"
            elif n:
                try:
                    roads = footprints(region, (x+32,y+32,X-32,Y-32))
                    grid = np.where(valid, np.float32(0), np.float32(np.nan))
                    areas = terrain.repair_nmt(grid, (x,y,X,Y), set(sheets), lambda: roads)
                    if any(area["in_road"] for area in areas):
                        before = "FAIL"
                except ValueError as exc:
                    before = after = "FAIL"
                    reason = str(exc)
            writer.writerow([stage,tile,n," ".join(absent),coords," ".join(sheets),len(sizes),max(sizes,default=0)," ".join(sorted(unlisted)),before,after,reason])
        print(stage,counts,flush=True)



