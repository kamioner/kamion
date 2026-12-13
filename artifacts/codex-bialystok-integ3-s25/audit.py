"""Z katalogu worktree przez wgpy.cmd, po qa.seams dla regions + candidates."""
from pathlib import Path
import json,csv,yaml,hashlib,datetime
out=Path(__file__).parent.resolve()
base=out.parents[1]
common=base.parents[2]
def read(p):
    return json.loads(p.read_bytes())
plan=read(base/'Data/build_regions.bialystok-full.json')
ids=sorted(plan['candidates'])
assert len(ids)==25
csvrows=list(csv.DictReader(open('Data/Streaming/route_links.bialystok-candidates.csv',encoding='utf8')))
pairs={frozenset([r['tile'],r['neighbor']]) for r in csvrows}
seams=read(out/'seams.json')['main']['seams']
seen={frozenset([s['a'],s['b']]) for s in seams}
assert pairs=={p for p in seen if p.intersection(ids)}
links=yaml.safe_load(Path('Data/Streaming/route_links.yaml').read_bytes())['links']
runtime=read(base/'game/Assets/_Project/World/Runtime/Streaming/Resources/WorldStreaming/route_links.json')['links']
print(len(pairs),len(links),len(runtime),set(r['route_status'] for r in csvrows),sum(bool(r['missing_graphs']) for r in csvrows))
files='region.yaml sources.authored.json overrides.yaml roads.graph.json route_start.json route_endpoints.json buildings.geojson terrain.json ortho.json turn_restrictions.json build_manifest.json control_cameras_place.authored.json junction_checks.authored.json'.split()
def check(root,r):
    g=root/'Data/Regions'/r/'generated'
    d=root/'Data/raw/derived'/r
    m=g/'world_manifest.json'
    chunks=read(m)['chunks'] if m.exists() else []
    return dict(generated=len(list(g.glob('*.json'))),manifest=m.exists(),qa=(g/'roads_qa.json').exists(),chunks=len(chunks),
        derived=d.exists(),height=(d/'heightmap_2049.r16').exists(),ortho=(d/'ortho_0p25m.tif').exists(),
        glb=len(list((d/'world').glob('chunk_*.glb'))),
        verified_size=sum((root/c['file']).exists() and (root/c['file']).stat().st_size==c['bytes'] for c in chunks))
data={}
for r in ids:
    p=base/'Data/Regions'/r
    missing=[f for f in files if not (p/f).is_file() or not (p/f).stat().st_size]
    for f in ['terrain','ortho']:
        src=read(p/(f+'.json'))['source_manifest']
        if not (base/'Data/SourceManifests'/(src+'.json')).exists(): missing.append(src)
    rt=read(p/'route_start.json')
    assert rt['region']==r and rt['length_m']>0 and len(rt['points_en'])>1
    rec=common/'artifacts'/('odbior-'+r+'-s25')
    verdict=(rec/'WYNIKI.md').read_text(encoding='utf-8-sig').splitlines()[0] if (rec/'WYNIKI.md').exists() else 'brak'
    row=data[r]=dict(missing=missing,products=check(base,r),length=rt['length_m'],pairs=sum(r in q for q in pairs),
        warnings=sum(s['warn'] for s in seams if r in [s['a'],s['b']]),yaml=sum(x['tile']==r for x in links),
        runtime=sum(x['tile']==r for x in runtime),verdict=verdict,status=(rec/'cli.status').read_text().splitlines()[-1].split()[0])
    if r.endswith('dojlidy-gorne'):
        stage=common/'.claude/worktrees/tile-bialystok-dojlidy-gorne-s25/artifacts'/r/'staging'
        row['stage']=check(stage,r)
        row['height_sha_ok']=hashlib.sha256((stage/'Data/raw/derived'/r/'heightmap_2049.r16').read_bytes()).hexdigest()==read(p/'terrain.json')['sha256_r16']
        print(row['stage'],row['height_sha_ok'])
    x=row['products']
    print(r,missing,x['generated'],x['chunks'],x['derived'],row['pairs'],row['warnings'],row['yaml'],row['runtime'],verdict[:10])
(out/'stan.json').write_text(json.dumps(dict(time=datetime.datetime.now().astimezone().isoformat(),tiles=data),ensure_ascii=False,indent=2),encoding='utf8')
