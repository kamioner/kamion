"""Zlicz komórki NMPT w rdzeniu i marginesie na wspólnej siatce 1 m."""
from collections import defaultdict
import json
import numpy as np
import rasterio
from rasterio.features import rasterize
from rasterio.warp import reproject, Resampling
from rasterio.transform import from_origin
from shapely.geometry import Polygon
import gugik_index as gi

def measure(out, sources, sheets, coverage, regions, verify):
    shapes={}
    for path in sorted(out.glob("NMT-*.xml")):
        for sheet in gi.parse_features("NMT",path.stem,path.read_bytes()):
            if sheet.ring:
                shapes[sheet.attrs["godlo"]]=Polygon(sheet.ring)
    footprint_file=out/"nmpt-obrysy.json"
    if shapes:
        needed={r["godło_1_5000"] for r in sheets if r["produkt"]=="NMPT"}
        rings={g:list(shapes[g].exterior.coords) for g in sorted(needed)}
        footprint_file.write_text(json.dumps(rings,separators=(",",":"))+"\n","utf8")
    else:
        shapes={g:Polygon(ring) for g,ring in json.loads(footprint_file.read_text("utf8")).items()}
    blocks=defaultdict(list)
    kron_blocks=defaultdict(list)
    models={}
    for path in sorted(sources.glob("gugik-nmpt-*-d67-etap6.json")):
        manifest=json.loads(path.read_text("utf8"))
        for rec in manifest["files"]:
            source=verify(manifest,rec)
            if "tile" in rec:
                group=kron_blocks if "PL-KRON86-NH" in manifest["crs"] else blocks
                group[rec["tile"]].append((rec,source))
            else:
                models[rec["godlo"]]=source
    result=[]
    for region in coverage:
        tile=region["region"]
        a,b,c,d=map(int,regions[tile].bbox)
        shape=(d-b+64,c-a+64)
        transform=from_origin(a-32,d+32,1,1)
        wcs=np.zeros(shape,bool)
        for rec,src in blocks[tile]:
            x,y,X,Y=rec["bbox"]
            with np.load(src) as data:
                wcs[d+32-Y:d+32-y,x-a+32:X-a+32]=np.isfinite(data["dsm"])
        kron=np.zeros(shape,bool)
        for rec,src in kron_blocks[tile]:
            x,y,X,Y=rec["bbox"]
            with np.load(src) as data:
                kron[d+32-Y:d+32-y,x-a+32:X-a+32]=np.isfinite(data["dsm"])
        region["NMPT_KRON86_proc_bbox"]=round(100*kron[32:-32,32:-32].mean(),2) if kron_blocks[tile] else ""
        valid=wcs.copy()
        requested=[r for r in sheets if r["region"]==tile and r["produkt"]=="NMPT"]
        for row in requested:
            godlo=row["godło_1_5000"]
            if godlo not in models:continue
            with rasterio.open(models[godlo]) as ds:
                grid=np.full(shape,np.nan,"float32")
                reproject(rasterio.band(ds,1),grid,src_crs="EPSG:2180",src_transform=ds.transform,
                          src_nodata=ds.nodata,dst_nodata=np.nan,dst_transform=transform,
                          dst_crs="EPSG:2180",resampling=Resampling.nearest)
                valid |= np.isfinite(grid) & (grid!=0)
        for row in requested:
            godlo=row["godło_1_5000"]
            part=rasterize([(shapes[godlo],1)],out_shape=shape,transform=transform,dtype="uint8").astype(bool)
            needed=int(part.sum())
            missing=int((part & ~valid).sum())
            row["status"]=("LOKALNIE" if not missing else "BRAK_POKRYCIA" if missing==needed else "CZESCIOWO")
            if missing and not (part & ~kron).any():
                row["status"]="LOKALNIE_KRON86"
            result.append(dict(region=tile,godlo=godlo,komorki_1m=needed,brak=missing,
                               poprawne_KRON86=int((part & kron).sum()),poprawne_WCS=int((part & wcs).sum()),arkusz_NMPT=godlo in models))
        region["NMPT_proc_bbox"]=round(100*valid[32:-32,32:-32].mean(),2)
        print(tile,"NMPT rdzeń",region["NMPT_proc_bbox"],"braki z marginesem",int((~valid).sum()),flush=True)
    return result
