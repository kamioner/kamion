import pathlib,json,zipfile,pyogrio.raw as pg,shapely as s,pyproj,csv
a=pathlib.Path(__file__).parent
d=pathlib.Path('research/podlasie/miasteczka')
r=json.loads((a/'osm.json').read_text())
tr=pyproj.Transformer.from_crs(4326,2180,always_xy=True).transform
for code in ['2011','2001']:
 z=f'Data/raw/gugik/bdot10k-{code}/{code}_GPKG.zip'
 def read(k,cols):
  n=next(n for n in zipfile.ZipFile(z).namelist() if k+'.gpkg' in n)
  v=pg.read('/vsizip/'+z+'/'+n,columns=cols)
  return s.from_wkb(v[2]),v[3]
 b=s.centroid(read('BUBD_A',[])[0])
 polys,fields=read('ADMS_A',['IDENTYFIKATORSIMC'])
 for simc,slug in zip('0041312 0032253 0030350 0922923 0769960'.split(),'suchowola korycin janow dabrowa-bialostocka sztabin'.split()):
  if simc not in fields[0]:continue
  p=s.union_all(polys[fields[0]==simc]);s.prepare(p)
  print(slug,s.contains(p,b).sum(),p.area)
  folder=d/slug;folder.mkdir(exist_ok=True)
  roads={}
  with (folder/'osm.csv').open('w',encoding='utf8',newline='') as f:
   w=csv.writer(f);w.writerow(['osm','ref','name','highway','restrictions','lon','lat','inside'])
   for i,t,h in r:
    tags={k:v for k,v in t.items() if k.split(':')[0] in ['hgv','maxheight','maxweight']}
    if not tags and not (t.get('ref','') in ['8','8;671','670','671','673','670;673'] and i.startswith('w') and t.get('highway')):continue
    line=s.LineString([tr(*v) for v in h]) if len(h)>1 else s.Point(tr(*h[0]))
    if s.distance(p,line)>1000:continue
    x,y=h[len(h)//2];inside=s.intersects(p,line)
    w.writerow([i,t.get('ref'),t.get('name'),t.get('highway'),json.dumps(tags),x,y,int(inside)])
    if tags:print(i,t.get('name'),tags,inside)
    else:roads.setdefault(t['ref'],[]).extend(h)
  for k,v in roads.items():print(k,min(v),max(v))


