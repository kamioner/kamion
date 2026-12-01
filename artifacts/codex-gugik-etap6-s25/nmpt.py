"""Pobierz NMPT WCS dla rdzenia i marginesu. Jednostką wznowienia jest blok."""
import csv
import hashlib
import http.client
import json
import os
import shutil
import sys
import urllib.request
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import time
import numpy as np

sys.path.insert(0, "tools/worldgen")
from regions import REGIONS
from sources import now_utc, sha256_of
from streetscape.forest_chm import WCS, UA, parse_aaigrid

out = Path(__file__).parent
records = Path("Data/SourceManifests")
base = json.loads((records/"gugik-nmt-2025-s8-05.json").read_text("utf8"))
manifest = {k:base[k] for k in ("provider","license","license_status","attribution")}
kron="--kron86" in sys.argv
datum="PL-KRON86-NH" if kron else "PL-EVRF2007-NH"
endpoint=WCS.replace("PL-EVRF2007-NH",datum)
ident = "gugik-nmpt-wcs-kron86-d67-etap6" if kron else "gugik-nmpt-wcs-d67-etap6"
manifest.update(id=ident, product="NMPT", region="d67-etap6", crs="EPSG:2180 + "+datum,
                resolution_m=1, files=[], used_by=["Data/Plans/d67-etap6"])
folder = Path("Data/raw/gugik")/ident
folder.mkdir(exist_ok=True)

def fetch(job):
    tile,x,y,w,h = job
    url = f"{endpoint}&SUBSET=x({x},{x+w})&SUBSET=y({y},{y+h})&SCALEFACTOR=0.5"
    path = folder/f"{tile}_{x}_{y}.npz"
    if not path.exists() and "--tylko-lokalne" in sys.argv:
        return None
    if not path.exists():
        for attempt in range(4):
            try:
                if shutil.disk_usage(".").free < 151_000_000_000:
                    raise RuntimeError("rezerwa miejsca C:")
                with urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent":UA}),timeout=120) as r:
                    raw = r.read()
                header, grid = parse_aaigrid(raw)
                assert grid.shape == (h,w) and header["cellsize"] == 1
                assert (header["xllcorner"],header["yllcorner"]) == (x,y)
                if "nodata_value" in header:
                    grid[grid == header["nodata_value"]] = np.nan
                # WCS oddaje też zera bez znacznika NoData. Wyłączamy je z odbioru wysokości na trasie DW670.
                grid[grid == 0] = np.nan
                part = out/(path.name+".part")
                with part.open("wb") as stream:
                    np.savez_compressed(stream,dsm=grid,bbox=[x,y,x+w,y+h],url=url,
                                        fetched=now_utc(),raw_sha256=hashlib.sha256(raw).hexdigest())
                os.link(part,path)
                part.unlink()
                break
            except (OSError,ValueError,http.client.IncompleteRead) as err:
                if attempt==3: raise
                print(tile,repr(err),flush=True)
                time.sleep(2**attempt)
    with np.load(path) as data:
        assert str(data["url"])==url
        return dict(tile=tile,url=url,bbox=list(map(int,data["bbox"])),downloaded_utc=str(data["fetched"]),
                    response_sha256=str(data["raw_sha256"]),sha256=sha256_of(path),local_path=path.as_posix(),
                    size_bytes=path.stat().st_size,valid_cells=int(np.isfinite(data["dsm"]).sum()))

with ThreadPoolExecutor(3) as pool:
    for row in csv.DictReader(open("Data/Plans/d67-etap6/queue.csv",encoding="utf8")):
        tile=row["tile"]
        if kron and tile not in ("dw670-01","dw670-02"): continue
        a,b,c,d=map(int,REGIONS[tile].bbox)
        jobs=[(tile,x,y,min(704,c+32-x),min(704,d+32-y))
              for x in range(a-32,c+32,704) for y in range(b-32,d+32,704)]
        manifest["files"].extend(record for record in pool.map(fetch,jobs) if record is not None)
        print(tile,len([r for r in manifest["files"] if r["tile"]==tile]),flush=True)
(records/(ident+".json")).write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+"\n","utf8")




