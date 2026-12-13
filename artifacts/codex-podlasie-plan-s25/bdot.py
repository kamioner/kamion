from pathlib import Path
import pyogrio.raw as raw, shapely as s, numpy as np, zipfile
D=Path(__file__).parent
data={}
for f in sorted(Path('Data/raw/gugik').glob('bdot10k-20*/*.zip')):
    name,=[n for n in zipfile.ZipFile(f).namelist() if 'BUBD_A.gpkg' in n]
    a=raw.read('/vsizip/'+f.as_posix()+'/'+name,columns=[])
    assert a[0]['crs']=='EPSG:2180'
    data[f.stem[:4]]=s.get_coordinates(s.centroid(s.from_wkb(a[2])))
print({k:len(v) for k,v in data.items()})
np.savez(D/'bdot.npz',**data)
