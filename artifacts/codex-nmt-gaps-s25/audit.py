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

catalog = defaultdict(list)
for manifest in sorted(Path("Data/SourceManifests").glob("gugik-nmt-*.json")):
    for rec in json.loads(manifest.read_text(encoding="utf8"))["files"]:
        path = Path(rec["local_path"])
        if path.is_file():
            catalog[rec["godlo"]].append((rec.get("akt_data",""), path))
out = Path(__file__).parent
with (out / "audit.csv").open("w", newline="", encoding="utf8") as stream:
    writer = csv.writer(stream)
    writer.writerow(["stage","tile","missing_nodes","missing_sheets","first_xy","sheets","components","largest_component","unlisted_sheets"])
    for stage in range(1,5):
        plan = Path(f"Data/Plans/d67-etap{stage}")
        selected = {k:max(v)[1] for k,v in catalog.items()}
        if (plan / "cache.csv").exists():
            selected.update({r["godlo"]:Path(r["local_path"]) for r in rows(plan/"cache.csv")
                             if r["manifest"].startswith("gugik-nmt-")})
        index = rows(plan/"arkusze.csv")
        counts = Counter()
        for entry in rows(plan/"queue.csv"):
            tile = entry["tile"]
            bb = yaml.safe_load(Path(f"Data/Regions/{tile}/region.yaml").read_text(encoding="utf8"))["bbox"]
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
                for r,c in zip(*np.nonzero(~valid)):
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
            writer.writerow([stage,tile,n," ".join(absent),coords," ".join(sheets),len(sizes),max(sizes,default=0)," ".join(sorted(unlisted))])
        print(stage,counts,flush=True)
