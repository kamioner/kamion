import csv, json, sys
from pathlib import Path
import yaml
from shapely.geometry import LineString, box
sys.path.insert(0, 'tools/worldgen')
from powiaty import powiaty_for_bbox
from regions import REGIONS
src=Path('C:/Users/matma/Documents/Claude/kamion/artifacts')
plan=Path('Data/Plans/d67-etap5')
def load(path):
    return json.loads(path.read_text(encoding='utf8'))
def save(path,obj):
    path.write_text(json.dumps(obj,indent=2,ensure_ascii=False)+'\n',encoding='utf8')
def table(name,rows):
    with (plan/name).open('w',newline='',encoding='utf8') as f:
        w=csv.DictWriter(f,rows[0],lineterminator='\n')
        w.writeheader()
        w.writerows(rows)
from shapely.ops import substring
pilot=load(src/'codex-road-dk8-north-s25/pomiar.json')
finish=next(r['stations_m'][0] for r in pilot['side_roads'] if r['way']==250634875)
axis=substring(LineString(pilot['route_2180']),0,finish)
cells=[(r['ij'][0],r['ij'][1]+4) for r in pilot['tile_parts'] if r['from_m']<finish]
ids=['d67-full']
prev='dk8-korycin-01'
queue=[]; seams=[]; entries=[]
template=yaml.safe_load(Path('Data/Regions/dw669-bacieczki/region.yaml').read_text(encoding='utf8'))
for n,(i,j) in enumerate(cells,1):
    rid=f'dk8-korycin-{n+1:02}'
    x,y=776971+i*2048,595199+j*2048
    bounds=(x,y,x+2048,y+2048)
    assert not any(r.bbox==bounds and r.id!=rid for r in REGIONS.values())
    cut=axis.intersection(box(*bounds))
    assert cut.geom_type=='LineString'
    start,end=([round(v,1) for v in point] for point in (cut.coords[0],cut.coords[-1]))
    assert n==1 or start==last
    last=end
    folder=Path('Data/Regions')/rid
    folder.mkdir(exist_ok=True)
    counties=powiaty_for_bbox(bounds)
    title=f'DK8 — Katrynka → Korycin, odcinek {n}'
    status=f'WORKING_ASSUMPTION (etap 5, ADR 0203, komórka ({i},{j}))'
    meta=dict(template,id=rid,title=title,status=status,candidate='DK8_etap5',bbox=dict(zip(template['bbox'],(*bounds,2048,2048))),origin=dict(template['origin'],x=x+1024,y=y+1024),teryt_powiat=counties[0],rebuild=[s.replace('uv run --project tools/worldgen','wgpy.cmd').replace('dw669-bacieczki',rid) for s in template['rebuild']])
    if counties[1:]:
        meta['teryt_powiat_extra']=list(counties[1:])
    water=any(r['tags'].get('bridge')=='yes' and r['from_m'] < pilot['tile_parts'][n-1]['to_m'] and r['to_m'] > pilot['tile_parts'][n-1]['from_m'] for r in pilot['segments'])
    if water:
        meta['water']={'enabled':True}
    (folder/'region.yaml').write_text(yaml.safe_dump(meta,allow_unicode=True,sort_keys=False),encoding='utf8')
    entries.append(f'    "{rid}": Region(\n        id="{rid}", title="{title}", candidate="DK8_etap5",\n        bbox={bounds}, origin={(x+1024,y+1024)},\n        teryt_powiat="{counties[0]}", teryt_powiat_extra={tuple(counties[1:])},\n        status="{status}", water={water},\n    ),\n')
    save(folder/'route_endpoints.json',dict(description=f'DK8 w kierunku Augustowa, odcinek {n} do Korycina z rozjazdem DW671.',provenance='authored_override; OSM 2026-11-08 © OpenStreetMap contributors ODbL 1.0; codex-road-dk8-north-s25/pomiar.json',start_epsg2180=start,via_epsg2180=[list(cut.interpolate(t,normalized=True).coords[0]) for t in (.25,.5,.75)],end_epsg2180=end,confidence='UNVERIFIED — odbiór pasa i zestawu po imporcie'))
    queue.append(dict(chain='DK8',tile=rid,build_s='',total_s='',source_wave='',fala='etap5',odsloniete_przy_plocie='',depends_on=prev,status='czeka_na_dane'))
    seams.append({'z':prev,'do':rid,'przecięcia_EPSG2180':' '.join(map(str,start)),'kierunek':'do Korycina'})
    ids.append(rid); prev=rid
reg=Path('tools/worldgen/regions.py')
s=reg.read_text(encoding='utf8')
if ids[1] not in s:
    reg.write_text(s.replace("    # Koniec DW678 etap 2\n}", "    # Koniec DW678 etap 2\n"+"".join(entries)+"}"),encoding='utf8')
save(Path('Data/build_regions.d67-etap5.json'),dict(schema='truck-sim-pl/build-regions/1',regions=ids))
table('szwy.csv',seams)
table('queue.csv',queue)

