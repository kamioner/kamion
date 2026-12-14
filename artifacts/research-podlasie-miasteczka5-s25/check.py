import json,pathlib,zipfile,pyogrio as pg
a=pathlib.Path(__file__).parent
z='Data/raw/gugik/bdot10k-2011/2011_GPKG.zip'
for n in zipfile.ZipFile(z).namelist():
 if 'AD' in n or 'BUBD' in n: print(n,pg.read_info('/vsizip/'+z+'/'+n)['fields'] if 'ADMS' in n else '')
r=json.loads((a/'osm.json').read_text())
for id,t,g in r:
 if 'teryt:simc' not in t or t.get('name') not in ['Suchowola','Dąbrowa Białostocka','Janów','Korycin','Sztabin']:continue
 x,y=g[0];print(t['name'],id)
 roads=set()
 for i,u,h in r:
  X,Y=h[0]
  if ((X-x)*66)**2+((Y-y)*111)**2>4:continue
  if u.get('highway') and 'ref' in u:roads.add((u['ref'],u.get('name','')))
  if u.get('amenity') in ['fuel','place_of_worship'] or u.get('landuse')=='industrial' or u.get('industrial') or u.get('craft') or u.get('building') in ['industrial','warehouse'] and 'name' in u:print(i,round(X,5),round(Y,5),u.get('name',''),u.get('amenity',u.get('industrial',u.get('craft',''))))
 print(roads)
