import json,pathlib,collections,csv
p=pathlib.Path('artifacts/research-podlasie-lomza-s25')
p.mkdir(parents=True,exist_ok=True)
rows=json.loads((p/'osm.json').read_text())
d=pathlib.Path('research/podlasie/lomza')
def city(pt):return 22.00<pt[0]<22.11 and 53.14<pt[1]<53.205
stats=collections.defaultdict(collections.Counter)
with (d/'limits.csv').open('w',encoding='utf8',newline='') as f:
 w=csv.writer(f);w.writerow(['osm','lon','lat','name','highway','tags'])
 for k,i,t,g in rows:
  x,y=g[0];name=t.get('name','')
  if t.get('ref') and t.get('highway') in ('primary','secondary','trunk','motorway','tertiary'):stats[t['ref']][name]+=1
  if not city(g[0]):continue
  if t.get('building'):stats['build'][t['building']]+=1
  if t.get('building:levels'):stats['b'+str(t.get('building'))][t['building:levels']]+=1
  tags={a:b for a,b in t.items() if a.startswith(('maxheight','maxweight','hgv','access','except'))}
  if any(a.startswith(('maxheight','maxweight','hgv')) for a in tags):
   w.writerow([f'https://www.openstreetmap.org/{k}/{i}',x,y,name,t.get('highway'),json.dumps(tags,ensure_ascii=False)])
   stats['limits'].update(tags.keys())
  if t.get('amenity')=='fuel' or t.get('man_made')=='works' or (name and t.get('landuse')=='industrial') or (name and 'magazyn' in name.lower()):print(i,name,t.get('addr:street',''),t.get('addr:housenumber',''),round(x,4),round(y,4))
for a,b in stats.items():
 if sum(b.values())>3 or not a.startswith('b'):print(a,b.most_common(9))
