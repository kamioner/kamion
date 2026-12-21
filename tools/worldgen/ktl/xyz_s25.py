"""Przepisanie całkowitych węzłów XYZ 1 m do ASC bez interpolacji."""
from fetch_s25 import *
from rasterio.transform import from_origin

def convert(pair):
    k,url=pair
    try:
        assert url.startswith('https://opendata.geoportal.gov.pl/') and url.endswith('_'+k+'.xyz.zip')
        p=raw/'ktl-s25-xyz'/url.split('/')[-1]
        p.parent.mkdir(exist_ok=True)
        dst=p.with_suffix('').with_suffix('.asc')
        if not p.exists():
            r=requests.get(url,timeout=120)
            r.raise_for_status()
            tmp=p.with_suffix('.tmp')
            tmp.write_bytes(r.content)
            tmp.rename(p)
        with zipfile.ZipFile(p) as z:
            x,y,h=np.fromstring(z.read(p.stem),sep=' ').reshape(-1,3).T
        assert np.isfinite(h).all() and (x==x.round()).all() and (y==y.round()).all()
        w=int(x.max()-x.min()+1)
        n=int(y.max()-y.min()+1)
        assert w*n<10000000
        grid=np.full((n,w),-9999.,dtype='float64')
        i,j=(y.max()-y).astype(int),(x-x.min()).astype(int)
        grid[i,j]=h
        assert (grid[i,j]==h).all()
        if not dst.exists():
            tmp=dst.with_suffix('.tmp')
            with rasterio.open(tmp,'w',driver='AAIGrid',width=w,height=n,count=1,dtype='float64',nodata=-9999,
                    transform=from_origin(x.min()-.5,y.max()+.5,1,1),DECIMAL_PRECISION=4) as ds:
                ds.write(grid,1)
            with rasterio.open(tmp) as ds:
                assert np.allclose(ds.read(1),grid,rtol=0,atol=0.00005)
            tmp.rename(dst)
        return dict(url=url,local_path=p.as_posix(),sha256=hashlib.sha256(p.read_bytes()).hexdigest(),
                    size_bytes=p.stat().st_size,downloaded_utc=datetime.datetime.fromtimestamp(p.stat().st_mtime,datetime.UTC).isoformat(),
                    asc=dst.as_posix(),asc_sha256=hashlib.sha256(dst.read_bytes()).hexdigest(),nodata=int((grid==-9999).sum()))
    except Exception as ex:log('XYZ ERROR',k,repr(ex))

if __name__=='__main__':
    urls={}
    for file in sorted(out.glob('wfs-*.json')):
        for r in json.loads(file.read_text()):
            if r['godlo'] in (out/'unresolved.txt').read_text().split() and r['format']=='ASCII XYZ GRID' and r['char_przestrz']=='1.00 m' and r['uklad_xy']=='PL-1992':
                urls[r['godlo']]=r['url_do_pobrania']
    m=json.loads((man/'gugik-nmt-ktl-s25.json').read_text(encoding='utf8'))
    m.update(id='gugik-nmt-ktl-xyz-s25',format='ASCII XYZ GRID in ZIP',files=[])
    with ThreadPoolExecutor(3) as pool:
        for i in range(0,len(urls),10):
            free=shutil.disk_usage(raw).free
            assert free>20_000_000_000
            log('XYZ',i,len(urls),free)
            m['files'].extend(filter(None,pool.map(convert,list(urls.items())[i:i+10])))
            (man/(m['id']+'.json')).write_text(json.dumps(m,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
            if 'probe' in sys.argv:break
