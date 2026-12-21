"""Wznawialne pobieranie etapu 3 po audit_s25.py OUT before."""
import datetime, hashlib, json, shutil, sys, time, zipfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path
import numpy as np
import requests
import rasterio
from audit_s25 import e, out
import gugik_index as gi

raw=Path('Data/raw/gugik')
man=Path('Data/SourceManifests')
endpoint,template,years=gi.INDEX_SERVICES['NMT']
def log(*args):
    line=' '.join(map(str,(datetime.datetime.now().isoformat(timespec='seconds'),*args)))
    print(line,flush=True)
    with (out/'progress.log').open('a',encoding='utf8') as f: print(line,file=f)

def index():
    urls={}
    gi.WFS_RETRIES=1
    for y in reversed(years):
        p=out/f'wfs-{y}.json'
        if not p.exists():
            layer=template.format(year=y)
            try:
                xml=gi.get_feature(gi._session(),endpoint,layer,(684811,500991,832267,728319))
                rows=[s.attrs for s in gi.parse_features('NMT',layer,xml)]
                if not rows:log(y,'empty',xml[:100]);continue
                p.write_text(json.dumps(rows))
            except Exception as ex:log(y,str(ex));continue
        for r in sorted(json.loads(p.read_text()),key=lambda r:r.get('akt_data',''),reverse=True):
            if r.get('char_przestrz')=='1.00 m' and r.get('uklad_xy')=='PL-1992' and r.get('format')=='ARC/INFO ASCII GRID':
                urls.setdefault(r['godlo'],r['url_do_pobrania'])
        log(y,len(nmt-urls.keys()),'unresolved')
        if not nmt-urls.keys():break
    (out/'unresolved.txt').write_text('\n'.join(sorted(nmt-urls.keys())))
    return {k:urls[k] for k in sorted(nmt & urls.keys())}

def fetch(pair):
    k,url=pair
    try:
        assert url.startswith('https://opendata.geoportal.gov.pl/')
        b=k.isdecimal()
        folder=raw/(f'bdot10k-{k}' if b else 'ktl-s25')
        folder.mkdir(exist_ok=True)
        dst=folder/url.split('/')[-1]
        assert dst.name.endswith(k+'_GPKG.zip' if b else '_'+k+'.asc')
        p=dst if dst.exists() else dst.with_suffix(dst.suffix+'.part-dane-s25')
        if p!=dst and not (b and p.exists() and zipfile.is_zipfile(p)):
            with requests.get(url,stream=True,timeout=90) as r:
                r.raise_for_status()
                with p.open('wb') as f:
                    for chunk in r.iter_content(1048576):f.write(chunk)
        with p.open('rb') as f:sha=hashlib.file_digest(f,'sha256').hexdigest()
        info=dict(url=url,local_path=dst.as_posix(),sha256=sha,size_bytes=p.stat().st_size,
                  downloaded_utc=datetime.datetime.fromtimestamp(p.stat().st_mtime,datetime.UTC).isoformat())
        if b:
            gp=folder/'gpkg'
            gp.mkdir(exist_ok=True)
            with zipfile.ZipFile(p) as z:
                assert z.testzip() is None
                for l in e.BDOT_LAYERS:
                    name=f'PL.PZGiK.335.BDOT10k.{k}__{l}.gpkg'
                    src=next(n for n in z.namelist() if Path(n).name.endswith(f".BDOT10k.{k}__{l}.gpkg"))
                    target=gp/name
                    if not target.exists():
                        tmp=target.with_suffix('.part.gpkg')
                        with z.open(src) as f,tmp.open('wb') as g:shutil.copyfileobj(f,g)
                        assert e.pyogrio.read_info(tmp)['crs']=='EPSG:2180'
                        tmp.rename(target)
        else:
            with rasterio.open(p) as ds:
                assert ds.res==(1.,1.)
                z=ds.read(1,masked=True)
                info.update(bounds=list(ds.bounds),valid=int(z.count()),nodata=int(z.size-z.count()))
                assert info['valid'] and np.isfinite(z).all()
        if p!=dst:p.rename(dst)
        return k,info
    except Exception as ex:return k,repr(ex)

def save(key,files):
    m=json.loads((man/'gugik-bdot10k-2002.json').read_text(encoding='utf8'))
    if key.isdecimal():
        m.update(id='gugik-bdot10k-'+key,name=m['name'].replace('2002',key),region='powiat '+key)
    else:
        m.pop('scale')
        m.update(id='gugik-nmt-ktl-s25',product='NMT',region='Podlasie',name='GUGiK NMT KTL S25',
                 format='ARC/INFO ASCII GRID',index_service=endpoint,resolution_m=1.,vertical_crs='PL-EVRF2007-NH')
    m.update(files=files,used_by=['tools/worldgen/ktl/export_batch.py'])
    p=man/(m['id']+'.json')
    p.with_suffix('.tmp').write_text(json.dumps(m,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
    p.with_suffix('.tmp').replace(p)

if __name__=='__main__':
    keys=[l.split(',')[0] for l in (out/'before.csv').read_text().splitlines()]
    nmt={k[4:] for k in keys if k.startswith('nmt:')}
    jobs={k[5:]:f'https://opendata.geoportal.gov.pl/bdot10k/schemat2021/GPKG/{k[5:7]}/{k[5:]}_GPKG.zip' for k in keys if k.startswith('bdot:')}
    if 'bdot' not in sys.argv:jobs=index()
    files={}
    manifest=man/'gugik-nmt-ktl-s25.json'
    if manifest.exists():
        for f in json.loads(manifest.read_text(encoding='utf8'))['files']:
            p=Path(f['local_path'])
            if p.exists() and p.stat().st_size==f['size_bytes']:files[p.stem.split('_',2)[2]]=f
    todo=[item for item in jobs.items() if item[0] not in files]
    if 'sample' in sys.argv:
        import random
        logs=json.loads((out/'logs.json').read_text())
        rows=json.loads((out/'before.json').read_text())
        wanted={t:set(rows[t][0][4:].split(',')) for t in sorted(logs.keys() & rows.keys())}
        sample=random.Random(20261220).sample([t for t,v in wanted.items() if v<=jobs.keys()],10)
        (out/'sample.txt').write_text('\n'.join(sample)+'\n')
        selected=set.union(*(wanted[t] for t in sample))
        todo=[item for item in todo if item[0] in selected]
    with ThreadPoolExecutor(6) as pool:
        for i in range(0,len(todo),20):
            free=shutil.disk_usage(raw).free
            if free<20_000_000_000:sys.exit('disk reserve')
            log(i,len(todo),'free',free)
            for k,f in pool.map(fetch,todo[i:i+20]):
                if isinstance(f,str):log('ERROR',k,f)
                elif k.isdecimal():save(k,[f]);log(k,f['size_bytes'])
                else:files[k]=f
            if files:save('nmt',[files[k] for k in sorted(files)])
            if 'probe' in sys.argv:break
    log('done',len(files),sum(f['size_bytes'] for f in files.values()))

